using System;
using System.IO;
using Game.Monetization;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Device builds. Development builds use Google's test ads; release builds use the live AdMob ids and refuse to build
    /// without them. Android release bundles are signed with the upload key from the environment (AndroidSigning).
    /// </summary>
    public static class BuildScripts
    {
        public const string IosOutput = "Builds/iOS";
        public const string AndroidOutputFolder = "Builds/Android";
        public const string AndroidDevelopmentApk = AndroidOutputFolder + "/smashit-dev.apk";
        /// <summary>Firebase's Android config (crash reports and play events); release builds refuse without it.</summary>
        public const string FirebaseConfigPath = "Assets/google-services.json";

        /// <summary>Development Xcode project for the Game scene, with Google's test ads. Signing happens in Xcode.</summary>
        [MenuItem("Smash/Build iOS (development)")]
        public static void BuildIos() => BuildIosProject(BuildOptions.Development);

        /// <summary>Release Xcode project: live AdMob ads, so it refuses to build without the live ids in AppConfig.</summary>
        [MenuItem("Smash/Build iOS (release)")]
        public static void BuildIosRelease() => BuildIosProject(BuildOptions.None);

        /// <summary>Development APK for the emulator: test ads, Unity's debug key.</summary>
        [MenuItem("Smash/Build Android (development)")]
        public static void BuildAndroid()
        {
            PrepareAndroid(isRelease: false);
            AndroidSigning.UseDebugKey();
            EditorUserBuildSettings.buildAppBundle = false;
            Report(Build(AndroidDevelopmentApk, BuildTarget.Android, BuildTargetGroup.Android, BuildOptions.Development));
        }

        /// <summary>
        /// Signed App Bundle for Google Play: live ads, the upload key, and the current version code, which then moves on
        /// so the next upload gets a new one (commit ProjectSettings after a release build).
        /// </summary>
        [MenuItem("Smash/Build Android (release)")]
        public static void BuildAndroidRelease()
        {
            if (!File.Exists(FirebaseConfigPath))
                throw new InvalidOperationException(
                    $"[BuildScripts] {FirebaseConfigPath} is missing: download it from the Firebase console (Android app).");
            PrepareAndroid(isRelease: true);
            AndroidSigning.Apply(Environment.GetEnvironmentVariable, File.Exists);
            EditorUserBuildSettings.buildAppBundle = true;
            IncludeNativeSymbols();
            int code = PlayerSettings.Android.bundleVersionCode;
            string output = $"{AndroidOutputFolder}/smashit-{PlayerSettings.bundleVersion}-{code}.aab";
            try
            {
                var report = Build(output, BuildTarget.Android, BuildTargetGroup.Android, BuildOptions.None);
                if (report.summary.result == BuildResult.Succeeded)
                    PlayerSettings.Android.bundleVersionCode = ReleaseSettings.NextVersionCode(code);
                Report(report);
            }
            finally
            {
                AndroidSigning.UseDebugKey(); // the passwords never stay in the editor session
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Native symbol tables (IL2CPP + Unity) go inside the bundle, so Play symbolicates native crashes and ANRs on its
        /// own, and also into a .symbols.zip beside it for Crashlytics. No deobfuscation file: minify (R8) stays off.
        /// </summary>
        private static void IncludeNativeSymbols()
        {
#if UNITY_ANDROID
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format =
                Unity.Android.Types.DebugSymbolFormat.IncludeInBundle | Unity.Android.Types.DebugSymbolFormat.Zip;
#else
            throw new InvalidOperationException("[BuildScripts] switch the editor to Android before a release build.");
#endif
        }

        private static void BuildIosProject(BuildOptions buildOptions)
        {
            ReleaseSettings.Apply();
            AdMobSetup.Apply(isRelease: (buildOptions & BuildOptions.Development) == 0, AdPlatform.Ios);
            Report(Build(IosOutput, BuildTarget.iOS, BuildTargetGroup.iOS, buildOptions));
        }

        private static void PrepareAndroid(bool isRelease)
        {
            ReleaseSettings.Apply();
            ReleaseSettings.TargetSdk(ReleaseSettings.InstalledApiLevels());
            AdMobSetup.Apply(isRelease, AdPlatform.Android);
            Directory.CreateDirectory(AndroidOutputFolder);
        }

        private static BuildReport Build(string output, BuildTarget target, BuildTargetGroup group, BuildOptions options) =>
            BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { PrototypeSceneBuilder.ScenePath },
                locationPathName = output,
                target = target,
                targetGroup = group,
                options = options,
            });

        private static void Report(BuildReport report)
        {
            var summary = report.summary;
            Debug.Log($"[BuildScripts] {summary.platform} {summary.result}: {summary.outputPath}, " +
                      $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalErrors} errors, {summary.totalTime:mm\\:ss}");
            if (summary.result == BuildResult.Succeeded) return;
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException($"{summary.platform} build {summary.result} with {summary.totalErrors} errors.");
        }
    }
}
