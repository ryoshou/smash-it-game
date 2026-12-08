using System;

namespace Game.Monetization
{
    /// <summary>
    /// Interstitial and rewarded ads. SimulatedAdService in the editor, AdMobAdService on device. Each Show calls
    /// back exactly once, also when no ad is ready or it fails to show (closed() / finished(false)); a call made while
    /// an ad is already showing is ignored.
    /// </summary>
    public interface IAdService
    {
        bool InterstitialReady { get; }
        /// <summary>True while a full-screen ad covers the game (the app's pause events then belong to the ad).</summary>
        bool IsShowing { get; }
        bool RewardedReady { get; }
        void ShowInterstitial(Action closed);
        /// <summary>finished(true) only when the ad was watched to the end.</summary>
        void ShowRewarded(Action<bool> finished);
        /// <summary>The player must be able to change their ad consent (GDPR): settings then shows a Privacy choices link.</summary>
        bool PrivacyOptionsRequired { get; }
        /// <summary>The consent form again; closed() once it is dismissed (or at once when there is none).</summary>
        void ShowPrivacyOptions(Action closed);
        /// <summary>
        /// Raised (main thread) whenever the consent flow settles: at launch once the form is done or not needed, and after
        /// the privacy options form closes. true = ads may be requested, which also allows play analytics (AnalyticsGate).
        /// </summary>
        event Action<bool> ConsentResolved;
    }
}
