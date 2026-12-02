using System;
using System.Collections.Generic;
using Game.Meta;
using Game.Monetization;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Copies the AdMob App ID (AppConfig) and Apple's tracking prompt text (UiStrings) into the plugin's settings asset,
    /// which its iOS post-build step writes into Info.plist. Runs before every iOS build. The plugin's settings class is
    /// internal, so its fields are set through SerializedObject.
    /// </summary>
    public static class AdMobSetup
    {
        private const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string SettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        private const string IosAppIdField = "adMobIOSAppId";
        private const string TrackingField = "userTrackingUsageDescription";

        [MenuItem("Smash/Apply AdMob settings")]
        public static void ApplyFromMenu() => Apply(isRelease: false);

        /// <summary>A release build without valid live ids stops here instead of shipping without ads.</summary>
        public static void Apply(bool isRelease)
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(MetaAssetBuilder.AppConfigPath);
            var strings = AssetDatabase.LoadAssetAtPath<UiStrings>(MetaAssetBuilder.StringsPath);
            if (config == null || strings == null)
                throw new InvalidOperationException("[AdMobSetup] AppConfig or UiStrings is missing; run Smash/Rebuild first.");

            var problems = Problems(config, isRelease);
            if (problems.Count > 0)
                throw new InvalidOperationException("[AdMobSetup] " + string.Join(" ", problems));

            string appId = AdUnitIds.IsAppId(config.iosAdMobAppId) ? config.iosAdMobAppId.Trim() : AdUnitIds.TestAppIdIos;
            var settings = new SerializedObject(LoadOrCreateSettings());
            Field(settings, IosAppIdField).stringValue = appId;
            Field(settings, TrackingField).stringValue = strings.trackingUsageDescription;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdMobSetup] iOS App ID {(appId == AdUnitIds.TestAppIdIos ? "(Google test)" : appId)}, " +
                      $"{(isRelease ? "live" : "test")} ad units.");
        }

        /// <summary>Every id that is set must be well formed; a release build needs all three.</summary>
        private static List<string> Problems(AppConfig config, bool isRelease)
        {
            var problems = new List<string>();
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
