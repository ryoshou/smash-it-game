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

        [Header("AdMob (Android)")]
        [Tooltip("ca-app-pub-…~… from AdMob → Apps → App settings. Required for Android release builds.")]
        public string androidAdMobAppId = "";
        [Tooltip("Live interstitial unit (ca-app-pub-…/…). Release builds only.")]
        public string androidInterstitialAdUnit = "";
        [Tooltip("Live rewarded unit (ca-app-pub-…/…). Release builds only.")]
        public string androidRewardedAdUnit = "";

        [Header("Purchases")]
        [Tooltip("v1 ships without purchases: hides No Ads and Restore purchases.")]
        public bool purchasesEnabled;

        [Header("Stars")]
        [Tooltip("Fewest shots left a 3-star win may ask for on a level of 3 or more shots.")]
        public int threeStarFloor = 2;
        [Tooltip("Seconds between one star filling in on the win panel and the next (unscaled time).")]
        public float starFillSeconds = 0.25f;

        [Header("Reminders")]
        [Tooltip("Hours after the player leaves: about 24 h, 3 days and 7 days, then none until they return.")]
        public int[] reminderDelayHours = { 24, 72, 168 };
        [Tooltip("A reminder landing from this local hour on moves to quietMoveToHour (the next day's).")]
        public int quietStartHour = 22;
        [Tooltip("A reminder landing before this local hour moves to quietMoveToHour (the same day's).")]
        public int quietEndHour = 9;
        public int quietMoveToHour = 10;
        [Tooltip("The reminder names a Closet item only when the player is at most this many stars short of it.")]
        public int reminderReachStars = 30;

        [Header("Simulated services (M3)")]
        public float simulatedAdSeconds = 3f;
        public string removeAdsProductId = "remove_ads";
        public string simulatedPrice = "$3.99";
    }
}
