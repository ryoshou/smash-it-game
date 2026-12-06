using System;
using System.Collections.Generic;
using Game.Meta;
using Game.Monetization;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Copies the AdMob App ID of the build's platform (AppConfig) and, for iOS, Apple's tracking prompt text (UiStrings)
    /// into the plugin's settings asset, which its post-build steps write into Info.plist or AndroidManifest.xml. Runs
    /// before every build. The plugin's settings class is internal, so its fields are set through SerializedObject.
    /// </summary>
    public static class AdMobSetup
    {
        private const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string SettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        private const string IosAppIdField = "adMobIOSAppId";
        private const string AndroidAppIdField = "adMobAndroidAppId";
        private const string TrackingField = "userTrackingUsageDescription";

        [MenuItem("Smash/Apply AdMob settings")]
        public static void ApplyFromMenu() => Apply(isRelease: false, AdUnitIds.Current);

        /// <summary>A release build without valid live ids for its platform stops here instead of shipping without ads.</summary>
        public static void Apply(bool isRelease, AdPlatform platform)
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(MetaAssetBuilder.AppConfigPath);
            var strings = AssetDatabase.LoadAssetAtPath<UiStrings>(MetaAssetBuilder.StringsPath);
            if (config == null || strings == null)
                throw new InvalidOperationException("[AdMobSetup] AppConfig or UiStrings is missing; run Smash/Rebuild first.");

            var problems = Problems(config, isRelease, platform);
            if (problems.Count > 0)
                throw new InvalidOperationException("[AdMobSetup] " + string.Join(" ", problems));

            bool isAndroid = platform == AdPlatform.Android;
            string liveAppId = isAndroid ? config.androidAdMobAppId : config.iosAdMobAppId;
            string testAppId = isAndroid ? AdUnitIds.TestAppIdAndroid : AdUnitIds.TestAppIdIos;
            string appId = AdUnitIds.IsAppId(liveAppId) ? liveAppId.Trim() : testAppId;
            var settings = new SerializedObject(LoadOrCreateSettings());
            Field(settings, isAndroid ? AndroidAppIdField : IosAppIdField).stringValue = appId;
            if (!isAndroid) Field(settings, TrackingField).stringValue = strings.trackingUsageDescription;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdMobSetup] {platform} App ID {(appId == testAppId ? "(Google test)" : appId)}, " +
                      $"{(isRelease ? "live" : "test")} ad units.");
        }

        /// <summary>Every id of the platform that is set must be well formed; a release build needs all three.</summary>
        public static List<string> Problems(AppConfig config, bool isRelease, AdPlatform platform)
        {
            var problems = new List<string>();
            if (platform == AdPlatform.Android)
            {
                CheckId(problems, "androidAdMobAppId", config.androidAdMobAppId, AdUnitIds.IsAppId(config.androidAdMobAppId),
                    isRelease);
                CheckId(problems, "androidInterstitialAdUnit", config.androidInterstitialAdUnit,
                    AdUnitIds.IsUnitId(config.androidInterstitialAdUnit), isRelease);
                CheckId(problems, "androidRewardedAdUnit", config.androidRewardedAdUnit,
                    AdUnitIds.IsUnitId(config.androidRewardedAdUnit), isRelease);
                return problems;
            }
            CheckId(problems, "iosAdMobAppId", config.iosAdMobAppId, AdUnitIds.IsAppId(config.iosAdMobAppId), isRelease);
            CheckId(problems, "iosInterstitialAdUnit", config.iosInterstitialAdUnit,
                AdUnitIds.IsUnitId(config.iosInterstitialAdUnit), isRelease);
            CheckId(problems, "iosRewardedAdUnit", config.iosRewardedAdUnit, AdUnitIds.IsUnitId(config.iosRewardedAdUnit),
                isRelease);
            return problems;
        }

        private static void CheckId(List<string> problems, string field, string value, bool isValid, bool isRequired)
        {
            bool isEmpty = string.IsNullOrWhiteSpace(value);
            if (isEmpty && isRequired) problems.Add($"AppConfig.{field} is empty (needed for a release build).");
            else if (!isEmpty && !isValid) problems.Add($"AppConfig.{field} \"{value}\" is not an AdMob id of the right kind.");
        }

        private static SerializedProperty Field(SerializedObject settings, string name) =>
            settings.FindProperty(name) ?? throw new InvalidOperationException(
                $"[AdMobSetup] The Google Mobile Ads settings have no '{name}' field; the plugin changed, update AdMobSetup.");

        private static ScriptableObject LoadOrCreateSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SettingsPath);
            if (existing != null) return existing;
            var type = Type.GetType(SettingsType)
                ?? throw new InvalidOperationException("[AdMobSetup] The Google Mobile Ads package is not installed.");
            var created = ScriptableObject.CreateInstance(type);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsPath));
            AssetDatabase.CreateAsset(created, SettingsPath);
            return created;
        }
    }
}
