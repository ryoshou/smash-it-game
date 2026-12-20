using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Notifications;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Player settings as code (Play soft-launch spec §5): BuildScripts applies them before every build, so a build never
    /// depends on settings edited by hand.
    /// </summary>
    public static class ReleaseSettings
    {
        /// <summary>The launcher label: short enough not to be cut off under the icon.</summary>
        public const string ProductName = "Kitty KO";
        /// <summary>The name players see in the game and the store.</summary>
        public const string GameTitle = "Kitty Knockout";
        public const string Version = "1.0.0";
        /// <summary>Google Play's floor for new apps' target API level.</summary>
        public const int MinimumTargetSdk = 35;

        private const string SdkPlatformPrefix = "android-";

        [MenuItem("Smash/Apply Release Settings")]
        public static void Apply()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // "Auto" is the highest installed platform; Android builds check it is at least MinimumTargetSdk.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            ApplyIcons();
            ApplyNotifications();
        }

        /// <summary>
        /// The notifications package's own settings (ProjectSettings/NotificationsSettings.asset): the reminder icon,
        /// reminders surviving a phone restart, and no permission pop-up at launch on iOS (reminders ask after the first win).
        /// </summary>
        private static void ApplyNotifications()
        {
            NotificationIcon.Ensure();
            if (!NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart)
                NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
            if (NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch)
                NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;
        }

        /// <summary>
        /// AppIconBuilder's renders: Android adaptive (background, foreground) at every size, and every iOS icon from the
        /// 1024 master. Refuses when the renders are missing, so a build never ships Unity's default icon.
        /// </summary>
        private static void ApplyIcons()
        {
            var master = LoadIcon(AppIconBuilder.MasterPath);
            var foreground = LoadIcon(AppIconBuilder.AdaptiveForegroundPath);
            var background = LoadIcon(AppIconBuilder.AdaptiveBackgroundPath);
            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(background, foreground);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (var icon in icons) icon.SetTexture(master);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
        }

        private static Texture2D LoadIcon(string path) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new InvalidOperationException(
                $"[ReleaseSettings] {path} is missing: run Smash/Render App Icon (AppIconBuilder).");

        /// <summary>Every Play upload needs a new code: a release build uses the current one, then moves to the next.</summary>
        public static int NextVersionCode(int current) => Math.Max(current, 0) + 1;

        /// <summary>The API level "Auto" will target: the highest installed, refused below Play's floor.</summary>
        public static int TargetSdk(IEnumerable<int> installedLevels)
        {
            int highest = installedLevels.DefaultIfEmpty(-1).Max();
            if (highest < MinimumTargetSdk)
                throw new InvalidOperationException(
                    $"[ReleaseSettings] Highest installed Android platform is {highest}; Google Play needs {MinimumTargetSdk}+. " +
                    "Install it with Unity Hub or the Android SDK manager.");
            return highest;
        }

        /// <summary>"android-36" or "android-37.0" → its API level; anything else → -1.</summary>
        public static int ApiLevelOf(string platformFolder)
        {
            if (platformFolder == null || !platformFolder.StartsWith(SdkPlatformPrefix)) return -1;
            string level = platformFolder.Substring(SdkPlatformPrefix.Length).Split('.')[0];
            return int.TryParse(level, out int api) ? api : -1;
        }

        /// <summary>API levels in the SDK Unity builds with (its own copy, installed by Unity Hub).</summary>
        public static IEnumerable<int> InstalledApiLevels()
        {
            string platforms = Path.Combine(
                BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "SDK", "platforms");
            if (!Directory.Exists(platforms)) return Enumerable.Empty<int>();
            return Directory.GetDirectories(platforms).Select(dir => ApiLevelOf(Path.GetFileName(dir))).Where(l => l > 0);
        }
    }
}
