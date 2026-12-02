using UnityEngine;

namespace Game.Meta
{
    /// <summary>App, ad and purchase numbers (spec §8). Gameplay numbers stay in ShotTuning.</summary>
    [CreateAssetMenu(menuName = "Smash/App Config")]
    public sealed class AppConfig : ScriptableObject
    {
        public float splashSeconds = 1.2f;
        [Tooltip("After a win, the confetti and the cat's celebration play this long before the result panel opens.")]
        public float winPanelDelaySeconds = 1.3f;
        [Tooltip("The cream flash-in after the splash and whenever a level loads from a screen.")]
        public float screenFadeSeconds = 0.3f;
        [Tooltip("Hidden in settings while empty.")]
        public string privacyPolicyUrl = "";

        [Header("Interstitials (spec §8)")]
        [Tooltip("1-based: none after levels 1–5.")]
        public int firstInterstitialLevel = 6;
        public int minLevelsBetweenInterstitials = 2;
        public float minSecondsBetweenInterstitials = 90f;

        [Header("AdMob (iOS)")]
        [Tooltip("ca-app-pub-…~… from AdMob → Apps → App settings. Required for release builds; development builds fall back to Google's test App ID.")]
        public string iosAdMobAppId = "";
        [Tooltip("Live interstitial unit (ca-app-pub-…/…). Release builds only; development builds use Google's test units.")]
        public string iosInterstitialAdUnit = "";
        [Tooltip("Live rewarded unit (ca-app-pub-…/…). Release builds only; development builds use Google's test units.")]
        public string iosRewardedAdUnit = "";
        [Tooltip("First retry after a failed ad load; each further failure doubles it, up to the max.")]
        public float adRetryBaseSeconds = 2f;
        public float adRetryMaxSeconds = 60f;

        [Header("Simulated services (M3)")]
        public float simulatedAdSeconds = 3f;
        public string removeAdsProductId = "remove_ads";
        public string simulatedPrice = "$3.99";
    }
}
