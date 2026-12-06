using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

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
        }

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
