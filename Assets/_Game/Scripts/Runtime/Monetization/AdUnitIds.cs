using System.Text.RegularExpressions;

namespace Game.Monetization
{
    /// <summary>
    /// Which AdMob unit a build requests. Development builds always use Google's test units, so tapping an ad on a test
    /// phone can never count as invalid traffic on the live account; release builds use the live ids from AppConfig.
    /// </summary>
    public static class AdUnitIds
    {
        /// <summary>Google's public iOS test units (developers.google.com/admob/ios/test-ads).</summary>
        public const string TestInterstitialIos = "ca-app-pub-3940256099942544/4411468910";
        public const string TestRewardedIos = "ca-app-pub-3940256099942544/1712485313";

        /// <summary>Google's public iOS test App ID, for development builds before the live one is set.</summary>
        public const string TestAppIdIos = "ca-app-pub-3940256099942544~1458002511";

        /// <summary>Google's public Android test units (developers.google.com/admob/android/test-ads).</summary>
        public const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>Google's public Android test App ID, for development builds before the live one is set.</summary>
        public const string TestAppIdAndroid = "ca-app-pub-3940256099942544~3347511713";

        /// <summary>The active build target: Android when building for it, iOS for every other target.</summary>
#if UNITY_ANDROID
        public const AdPlatform Current = AdPlatform.Android;
#else
        public const AdPlatform Current = AdPlatform.Ios;
#endif

        private static readonly Regex UnitPattern = new Regex(@"^ca-app-pub-\d{16}/\d{10}$");
        private static readonly Regex AppPattern = new Regex(@"^ca-app-pub-\d{16}~\d{10}$");

        /// <summary>ca-app-pub-(16 digits)/(10 digits); surrounding spaces from a paste are allowed.</summary>
        public static bool IsUnitId(string id) => id != null && UnitPattern.IsMatch(id.Trim());

        /// <summary>ca-app-pub-(16 digits)~(10 digits): the App ID uses a tilde where a unit has a slash.</summary>
        public static bool IsAppId(string id) => id != null && AppPattern.IsMatch(id.Trim());

        /// <summary>The unit to request, or null when a release build has no live id (no ads rather than test ads).</summary>
        public static string Pick(bool isDevelopmentBuild, string liveId, string testId)
        {
            if (isDevelopmentBuild) return testId;
            return string.IsNullOrWhiteSpace(liveId) ? null : liveId.Trim();
        }
    }
}
