using System;
using Game.Meta;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Game.Monetization
{
    /// <summary>
    /// AdMob on device. At Start: ask for consent (UMP: the GDPR form and, on iOS, Apple's tracking prompt, as set up in AdMob's
    /// Privacy &amp; messaging), then initialize the SDK and start AdMob's preloaders for one interstitial and one
    /// rewarded unit. The SDK keeps their buffers full: it refills after each show, retries failed loads and replaces
    /// expired ads. Every SDK callback is moved onto the main thread before it touches Unity. AppController disables
    /// this in the editor.
    /// </summary>
    public sealed class AdMobAdService : MonoBehaviour, IAdService
    {
        // One fixed preload id per format: never empty, never started twice (see isPreloading).
        private const string InterstitialPreloadId = "smash-interstitial";
        private const string RewardedPreloadId = "smash-rewarded";

        [SerializeField] private AppConfig config;

        private readonly AdCompletion completion = new AdCompletion();
        private string interstitialUnit;
        private string rewardedUnit;
        private bool isInitialized;
        private bool isPreloading;
        private bool isConsentInFlight;
        private bool isPrivacyFormOpen;
        private bool isRewardEarned;

        public bool IsShowing => completion.IsPending;
        // Asked only when a level ends or the lose screen opens, never per frame.
        public bool InterstitialReady => !IsShowing && IsAvailable(interstitialUnit, InterstitialAdPreloader.IsAdAvailable,
            InterstitialPreloadId);
        public bool RewardedReady => !IsShowing && IsAvailable(rewardedUnit, RewardedAdPreloader.IsAdAvailable,
            RewardedPreloadId);
        public event Action<bool> ConsentResolved;

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowInterstitial(Action closed)
        {
            if (IsShowing) return;
            // Dequeue and show in one go: a dequeued ad is never held, and dequeuing starts the next load.
            var ad = InterstitialReady ? InterstitialAdPreloader.DequeueAd(InterstitialPreloadId) : null;
            if (ad == null)
            {
                closed?.Invoke();
                return;
            }
            completion.Begin(_ => closed?.Invoke());
            bool isDone = false;
            void Finish()
            {
                if (isDone) return; // the SDK may raise Failed then Closed, or Closed twice
                isDone = true;
                ad.Destroy();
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
            var ad = RewardedReady ? RewardedAdPreloader.DequeueAd(RewardedPreloadId) : null;
            if (ad == null)
            {
                finished?.Invoke(false);
                return;
            }
            isRewardEarned = false;
            completion.Begin(finished);
            bool isDone = false;
            void Finish()
            {
                if (isDone) return;
                isDone = true;
                ad.Destroy();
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
                    ConsentResolved?.Invoke(ConsentInformation.CanRequestAds());
                    closed?.Invoke();
                });
            });
        }

        private void Start()
        {
            MobileAdsEventExecutor.Initialize(); // the plugin also does this at load; UMP callbacks need it before Initialize
            bool isAndroid = AdUnitIds.Current == AdPlatform.Android;
            interstitialUnit = AdUnitIds.Pick(Debug.isDebugBuild,
                isAndroid ? config.androidInterstitialAdUnit : config.iosInterstitialAdUnit,
                isAndroid ? AdUnitIds.TestInterstitialAndroid : AdUnitIds.TestInterstitialIos);
            rewardedUnit = AdUnitIds.Pick(Debug.isDebugBuild,
                isAndroid ? config.androidRewardedAdUnit : config.iosRewardedAdUnit,
                isAndroid ? AdUnitIds.TestRewardedAndroid : AdUnitIds.TestRewardedIos);
            if (interstitialUnit == null || rewardedUnit == null)
                Debug.LogError("[Ads] Release build without live AdMob unit ids in AppConfig: those ads stay off.");
            // A full-screen ad pauses the game (and its audio) like going to the background; IsShowing tells them apart.
            MobileAds.SetiOSAppPauseOnBackground(true);
            GatherConsent();
        }

        /// <summary>Back in the app: retry a consent check that failed (offline first launch).</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused || IsShowing) return;
            if (!isInitialized && !isConsentInFlight) GatherConsent();
        }

        private void OnDestroy()
        {
            if (!isPreloading) return;
            InterstitialAdPreloader.Destroy(InterstitialPreloadId);
            RewardedAdPreloader.Destroy(RewardedPreloadId);
        }

        /// <summary>UMP on every launch: it decides whether a form is due (new player, expired or changed consent).</summary>
        private void GatherConsent()
        {
            // Consent from an earlier session counts at once: ads start loading and play events flow even when the
            // update below fails (offline launch). A later result is raised again; the analytics gate is idempotent.
            if (ConsentInformation.CanRequestAds())
            {
                InitializeSdk();
                ConsentResolved?.Invoke(true);
            }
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
                            ConsentResolved?.Invoke(ConsentInformation.CanRequestAds());
                        });
                    });
                });
            });
        }

        private void InitializeSdk()
        {
            if (isInitialized) return;
            isInitialized = true;
            MobileAds.Initialize(_ => OnMainThread(StartPreloading));
        }

        /// <summary>Once per app run, after Initialize; never from a preload callback.</summary>
        private void StartPreloading()
        {
            if (isPreloading) return;
            isPreloading = true;
            if (interstitialUnit != null)
                Check(InterstitialAdPreloader.Preload(InterstitialPreloadId, Configuration(interstitialUnit),
                    onAdFailedToPreload: LogPreloadFailure), InterstitialPreloadId);
            if (rewardedUnit != null)
                Check(RewardedAdPreloader.Preload(RewardedPreloadId, Configuration(rewardedUnit),
                    onAdFailedToPreload: LogPreloadFailure), RewardedPreloadId);
        }

        private static PreloadConfiguration Configuration(string unitId) =>
            new PreloadConfiguration { AdUnitId = unitId, Request = new AdRequest() };

        private static void Check(bool isStarted, string preloadId)
        {
            if (!isStarted) Debug.LogError($"[Ads] AdMob refused to start preloading {preloadId}.");
        }

        /// <summary>Only logs: the SDK retries on its own, and starting or stopping a preloader here is not allowed.</summary>
        private static void LogPreloadFailure(string preloadId, AdError error)
        {
            string message = error?.GetMessage();
            OnMainThread(() => Debug.LogWarning($"[Ads] {preloadId} failed to preload: {message}"));
        }

        private bool IsAvailable(string unit, Func<string, bool> isAdAvailable, string preloadId) =>
            isPreloading && unit != null && isAdAvailable(preloadId);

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

        private static void OnMainThread(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);
    }
}
