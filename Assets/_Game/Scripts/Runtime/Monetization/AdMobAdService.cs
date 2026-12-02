using System;
using System.Collections;
using Game.Meta;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Game.Monetization
{
    /// <summary>
    /// AdMob on device. At Start: ask for consent (UMP: the GDPR form and Apple's tracking prompt, as set up in AdMob's
    /// Privacy &amp; messaging), then initialize the SDK and keep one interstitial and one rewarded ad loaded. Every SDK
    /// callback is moved onto the main thread before it touches Unity. AppController disables this in the editor.
    /// </summary>
    public sealed class AdMobAdService : MonoBehaviour, IAdService
    {
        [SerializeField] private AppConfig config;

        private readonly AdCompletion completion = new AdCompletion();
        private InterstitialAd interstitial;
        private RewardedAd rewarded;
        private string interstitialUnit;
        private string rewardedUnit;
        private int interstitialFailures;
        private int rewardedFailures;
        private bool isInitialized;
        private bool isConsentInFlight;
        private bool isPrivacyFormOpen;
        private bool isRewardEarned;

        public bool IsShowing => completion.IsPending;
        public bool InterstitialReady => !IsShowing && interstitial != null && interstitial.CanShowAd();
        public bool RewardedReady => !IsShowing && rewarded != null && rewarded.CanShowAd();
        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowInterstitial(Action closed)
        {
            if (IsShowing) return;
            if (!InterstitialReady)
            {
                closed?.Invoke();
                return;
            }
            var ad = interstitial;
            interstitial = null;
            completion.Begin(_ => closed?.Invoke());
            bool isDone = false;
            void Finish()
            {
                if (isDone) return; // the SDK may raise Failed then Closed, or Closed twice
                isDone = true;
                ad.Destroy();
                LoadInterstitial();
                completion.Finish(true);
            }
            ad.OnAdFullScreenContentClosed += () => OnMainThread(Finish);
            ad.OnAdFullScreenContentFailed += error =>
            {
                string message = error?.GetMessage();
                OnMainThread(() =>
                {
                    Debug.LogWarning($"[Ads] Interstitial failed to show: {message}");
                    Finish();
                });
            };
            ShowGuarded(ad.Show, Finish);
        }

        public void ShowRewarded(Action<bool> finished)
        {
            if (IsShowing) return;
            if (!RewardedReady)
            {
                finished?.Invoke(false);
                return;
            }
            var ad = rewarded;
            rewarded = null;
            isRewardEarned = false;
            completion.Begin(finished);
            bool isDone = false;
            void Finish()
            {
                if (isDone) return;
                isDone = true;
                ad.Destroy();
                LoadRewarded();
                completion.Finish(isRewardEarned); // the reward event is queued ahead of the close on the same queue
            }
            ad.OnAdFullScreenContentClosed += () => OnMainThread(Finish);
            ad.OnAdFullScreenContentFailed += error =>
            {
                string message = error?.GetMessage();
                OnMainThread(() =>
                {
                    Debug.LogWarning($"[Ads] Rewarded failed to show: {message}");
                    Finish();
                });
            };
            ShowGuarded(() => ad.Show(_ => OnMainThread(() => isRewardEarned = true)), Finish);
        }

        public void ShowPrivacyOptions(Action closed)
        {
            if (isPrivacyFormOpen || IsShowing) return; // a double tap would ask the SDK to present twice
            isPrivacyFormOpen = true;
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                string message = error?.Message;
                OnMainThread(() =>
                {
                    isPrivacyFormOpen = false;
                    if (message != null) Debug.LogWarning($"[Ads] Privacy options form: {message}");
                    if (!isInitialized && ConsentInformation.CanRequestAds()) InitializeSdk();
                    closed?.Invoke();
                });
            });
        }

        private void Start()
        {
            MobileAdsEventExecutor.Initialize(); // the plugin also does this at load; UMP callbacks need it before Initialize
            interstitialUnit = AdUnitIds.Pick(Debug.isDebugBuild, config.iosInterstitialAdUnit, AdUnitIds.TestInterstitialIos);
            rewardedUnit = AdUnitIds.Pick(Debug.isDebugBuild, config.iosRewardedAdUnit, AdUnitIds.TestRewardedIos);
            if (interstitialUnit == null || rewardedUnit == null)
                Debug.LogError("[Ads] Release build without live AdMob unit ids in AppConfig: those ads stay off.");
            // A full-screen ad pauses the game (and its audio) like going to the background; IsShowing tells them apart.
            MobileAds.SetiOSAppPauseOnBackground(true);
            GatherConsent();
        }

        /// <summary>
        /// Back in the app: retry a consent check that failed (offline first launch), and replace ads that went stale
        /// (AdMob ads expire after about an hour, and CanShowAd turns false).
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused || IsShowing) return;
            if (!isInitialized && !isConsentInFlight) GatherConsent();
            if (interstitial != null && !interstitial.CanShowAd())
            {
                interstitial.Destroy();
                interstitial = null;
                LoadInterstitial();
            }
            if (rewarded != null && !rewarded.CanShowAd())
            {
                rewarded.Destroy();
                rewarded = null;
                LoadRewarded();
            }
        }

        private void OnDestroy()
        {
            interstitial?.Destroy();
            rewarded?.Destroy();
        }

        /// <summary>UMP on every launch: it decides whether a form is due (new player, expired or changed consent).</summary>
        private void GatherConsent()
        {
            // Ads consented to in an earlier session can start loading while the update runs.
            if (ConsentInformation.CanRequestAds()) InitializeSdk();
            isConsentInFlight = true;
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                string updateMessage = updateError?.Message;
                OnMainThread(() =>
                {
                    if (updateMessage != null)
                    {
                        isConsentInFlight = false;
                        Debug.LogWarning($"[Ads] Consent update failed (retried on resume): {updateMessage}");
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        string formMessage = formError?.Message;
                        OnMainThread(() =>
                        {
                            isConsentInFlight = false;
                            if (formMessage != null) Debug.LogWarning($"[Ads] Consent form failed: {formMessage}");
                            if (ConsentInformation.CanRequestAds()) InitializeSdk();
                        });
                    });
                });
            });
        }

        private void InitializeSdk()
        {
            if (isInitialized) return;
            isInitialized = true;
            MobileAds.Initialize(_ => OnMainThread(() =>
            {
                LoadInterstitial();
                LoadRewarded();
            }));
        }

        private void LoadInterstitial()
        {
            if (interstitialUnit == null) return;
            InterstitialAd.Load(interstitialUnit, new AdRequest(), (ad, error) =>
            {
                string message = error?.GetMessage();
                OnMainThread(() =>
                {
                    if (error != null || ad == null)
                    {
                        interstitialFailures++;
                        Debug.LogWarning($"[Ads] Interstitial load failed ({interstitialFailures}): {message}");
                        StartCoroutine(RetryAfter(interstitialFailures, LoadInterstitial));
                        return;
                    }
                    interstitialFailures = 0;
                    interstitial?.Destroy(); // never two loaded at once
                    interstitial = ad;
                });
            });
        }

        private void LoadRewarded()
        {
            if (rewardedUnit == null) return;
            RewardedAd.Load(rewardedUnit, new AdRequest(), (ad, error) =>
            {
                string message = error?.GetMessage();
                OnMainThread(() =>
                {
                    if (error != null || ad == null)
                    {
                        rewardedFailures++;
                        Debug.LogWarning($"[Ads] Rewarded load failed ({rewardedFailures}): {message}");
                        StartCoroutine(RetryAfter(rewardedFailures, LoadRewarded));
                        return;
                    }
                    rewardedFailures = 0;
                    rewarded?.Destroy(); // never two loaded at once
                    rewarded = ad;
                });
            });
        }

        /// <summary>If Show throws, the caller still hears back once and later ads aren't refused forever.</summary>
        private static void ShowGuarded(Action show, Action finish)
        {
            try
            {
                show();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                finish();
            }
        }

        /// <summary>Real time: the game may be paused (timeScale 0) while an ad is missing.</summary>
        private IEnumerator RetryAfter(int failures, Action load)
        {
            yield return new WaitForSecondsRealtime(
                AdRetry.DelaySeconds(failures, config.adRetryBaseSeconds, config.adRetryMaxSeconds));
            load();
        }

        private static void OnMainThread(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);
    }
}
