using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Game.Monetization;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Device builds for playtesting. Android is deferred until release (owner has no Android phone).</summary>
    public static class BuildScripts
    {
        public const string IosOutput = "Builds/iOS";

        /// <summary>Development Xcode project for the Game scene, with Google's test ads. Signing happens in Xcode.</summary>
        [MenuItem("Smash/Build iOS (development)")]
        public static void BuildIos() => Build(BuildOptions.Development);

        /// <summary>Release Xcode project: live AdMob ads, so it refuses to build without the live ids in AppConfig.</summary>
        [MenuItem("Smash/Build iOS (release)")]
        public static void BuildIosRelease() => Build(BuildOptions.None);

        private static void Build(BuildOptions buildOptions)
        {
            UiSprites.RequirePack();  // the UI pack is not in git: without it the build would ship white boxes
            ReleaseSettings.Apply();
            AdMobSetup.Apply(isRelease: (buildOptions & BuildOptions.Development) == 0, AdPlatform.Ios);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { PrototypeSceneBuilder.ScenePath },
                locationPathName = IosOutput,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = buildOptions,
            };
            Report(BuildPipeline.BuildPlayer(options));
        }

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
