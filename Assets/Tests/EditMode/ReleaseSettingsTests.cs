using System;
using Game.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.iOS;

namespace Game.Tests
{
    /// <summary>Player settings are code (Play soft-launch spec §5.0, §5.2): every build applies them first.</summary>
    public sealed class ReleaseSettingsTests
    {
        [Test]
        public void ReleaseSettings_ApplySetsIdentity()
        {
            ReleaseSettings.Apply();

            Assert.AreEqual("Kitty KO", PlayerSettings.productName);
            Assert.AreEqual("1.0.0", PlayerSettings.bundleVersion);
        }

        [Test]
        public void Apply_SetsAppIcons()
        {
            ReleaseSettings.Apply();

            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            Assert.IsNotEmpty(adaptive);
            foreach (var icon in adaptive)
            {
                var layers = icon.GetTextures();
                Assert.AreEqual(2, layers.Length);
                Assert.IsNotNull(layers[0], "adaptive background");
                Assert.IsNotNull(layers[1], "adaptive foreground");
            }
            var marketing = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, iOSPlatformIconKind.Marketing);
            Assert.IsNotEmpty(marketing);
            Assert.IsNotNull(marketing[0].GetTexture(), "iOS marketing icon");
        }


        [TestCase(1, 2)]
        [TestCase(0, 1)]
        [TestCase(41, 42)]
        public void NextVersionCode_Increments(int current, int next) =>
            Assert.AreEqual(next, ReleaseSettings.NextVersionCode(current));

        [Test]
        public void TargetSdk_PicksHighest() => Assert.AreEqual(37, ReleaseSettings.TargetSdk(new[] { 34, 36, 37 }));

        [Test]
        public void TargetSdk_Below35_Throws() =>
            Assert.Throws<InvalidOperationException>(() => ReleaseSettings.TargetSdk(new[] { 33, 34 }));

        [Test]
        public void TargetSdk_NoneInstalled_Throws() =>
            Assert.Throws<InvalidOperationException>(() => ReleaseSettings.TargetSdk(new int[0]));

        [TestCase("android-36", 36)]
        [TestCase("android-37.0", 37)]
        [TestCase("android-34", 34)]
        [TestCase("build-tools", -1)]
        [TestCase("android-TiramisuPrivacySandbox", -1)]
        public void SdkPlatformFolder_ParsesApiLevel(string folder, int level) =>
            Assert.AreEqual(level, ReleaseSettings.ApiLevelOf(folder));

        [Test]
        public void Apply_SetsAndroidRules()
        {
            ReleaseSettings.Apply();

            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.AreEqual(AndroidSdkVersions.AndroidApiLevel26, PlayerSettings.Android.minSdkVersion);
            Assert.AreEqual(AndroidSdkVersions.AndroidApiLevelAuto, PlayerSettings.Android.targetSdkVersion);
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
        }
    }
}
