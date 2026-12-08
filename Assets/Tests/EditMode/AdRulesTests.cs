using Game.Editor;
using Game.Meta;
using Game.Monetization;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The device ad service's plain rules: which unit ids to use and one callback per Show.</summary>
    public sealed class AdRulesTests
    {
        private const string Live = "ca-app-pub-1111111111111111/2222222222";
        private const string Test = "ca-app-pub-3940256099942544/4411468910";

        private const string LiveApp = "ca-app-pub-1111111111111111~2222222222";

        private static AppConfig Config(bool hasIos, bool hasAndroid)
        {
            var config = ScriptableObject.CreateInstance<AppConfig>();
            if (hasIos)
            {
                config.iosAdMobAppId = LiveApp;
                config.iosInterstitialAdUnit = Live;
                config.iosRewardedAdUnit = Live;
            }
            if (hasAndroid)
            {
                config.androidAdMobAppId = LiveApp;
                config.androidInterstitialAdUnit = Live;
                config.androidRewardedAdUnit = Live;
            }
            return config;
        }

        [Test]
        public void AndroidTestIds_AreWellFormed()
        {
            Assert.IsTrue(AdUnitIds.IsUnitId(AdUnitIds.TestInterstitialAndroid));
            Assert.IsTrue(AdUnitIds.IsUnitId(AdUnitIds.TestRewardedAndroid));
            Assert.IsTrue(AdUnitIds.IsAppId(AdUnitIds.TestAppIdAndroid));
        }

        [Test]
        public void Problems_ReleaseAndroid_RequiresAndroidIds()
        {
            var config = Config(hasIos: true, hasAndroid: false);

            var problems = AdMobSetup.Problems(config, isRelease: true, AdPlatform.Android);

            Assert.AreEqual(3, problems.Count);
            foreach (string problem in problems) StringAssert.Contains("android", problem);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Problems_ReleaseAndroid_IgnoresMissingIosIds()
        {
            var config = Config(hasIos: false, hasAndroid: true);

            CollectionAssert.IsEmpty(AdMobSetup.Problems(config, isRelease: true, AdPlatform.Android));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Problems_ReleaseIos_Unchanged()
        {
            var config = Config(hasIos: false, hasAndroid: true);

            var problems = AdMobSetup.Problems(config, isRelease: true, AdPlatform.Ios);

            Assert.AreEqual(3, problems.Count);
            foreach (string problem in problems) StringAssert.Contains("ios", problem);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Problems_Development_AllowsEmpty()
        {
            var config = Config(hasIos: false, hasAndroid: false);

            CollectionAssert.IsEmpty(AdMobSetup.Problems(config, isRelease: false, AdPlatform.Android));
            CollectionAssert.IsEmpty(AdMobSetup.Problems(config, isRelease: false, AdPlatform.Ios));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void DevelopmentBuild_UsesTestUnit() => Assert.AreEqual(Test, AdUnitIds.Pick(true, Live, Test));

        [Test]
        public void ReleaseBuild_UsesLiveUnit() => Assert.AreEqual(Live, AdUnitIds.Pick(false, Live, Test));

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void ReleaseBuild_WithoutLiveUnit_HasNone(string live) => Assert.IsNull(AdUnitIds.Pick(false, live, Test));

        [Test]
        public void ReleaseBuild_TrimsLiveUnit() => Assert.AreEqual(Live, AdUnitIds.Pick(false, "  " + Live + "\n", Test));

        [TestCase("ca-app-pub-3940256099942544/4411468910", true)]
        [TestCase(" ca-app-pub-1234567890123456/1234567890 ", true)]
        [TestCase("ca-app-pub-3940256099942544~1458002511", false)] // an App ID, not a unit
        [TestCase("pub-3940256099942544/4411468910", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void UnitId_Format(string id, bool valid) => Assert.AreEqual(valid, AdUnitIds.IsUnitId(id));

        [TestCase("ca-app-pub-3940256099942544~1458002511", true)]
        [TestCase("ca-app-pub-3940256099942544/1458002511", false)] // a unit, not an App ID
        [TestCase("ca-app-pub-394025609994254~1458002511", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void AppId_Format(string id, bool valid) => Assert.AreEqual(valid, AdUnitIds.IsAppId(id));

        [Test]
        public void Completion_FinishCallsBackOnce()
        {
            var completion = new AdCompletion();
            int calls = 0;
            bool result = false;
            completion.Begin(r => { calls++; result = r; });

            completion.Finish(true);
            completion.Finish(false);

            Assert.AreEqual(1, calls);
            Assert.IsTrue(result);
            Assert.IsFalse(completion.IsPending);
        }

        [Test]
        public void Completion_IgnoresASecondBeginWhilePending()
        {
            var completion = new AdCompletion();
            int firstCalls = 0, secondCalls = 0;

            Assert.IsTrue(completion.Begin(_ => firstCalls++));
            Assert.IsFalse(completion.Begin(_ => secondCalls++));
            completion.Finish(false);

            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(0, secondCalls);
        }

        [Test]
        public void Completion_AcceptsANullCallback()
        {
            var completion = new AdCompletion();

            Assert.IsTrue(completion.Begin(null));
            Assert.IsTrue(completion.IsPending);
            Assert.DoesNotThrow(() => completion.Finish(true));
            Assert.IsFalse(completion.IsPending);
        }
    }
}
