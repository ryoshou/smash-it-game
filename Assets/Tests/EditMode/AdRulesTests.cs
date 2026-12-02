using Game.Monetization;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The device ad service's plain rules: which unit ids to use, load retry backoff, and one callback per Show.</summary>
    public sealed class AdRulesTests
    {
        private const string Live = "ca-app-pub-1111111111111111/2222222222";
        private const string Test = "ca-app-pub-3940256099942544/4411468910";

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

        [TestCase(1, 2f)]
        [TestCase(2, 4f)]
        [TestCase(3, 8f)]
        [TestCase(6, 60f)]
        [TestCase(40, 60f)]
        public void Retry_DoublesUpToTheCap(int failures, float expected) =>
            Assert.AreEqual(expected, AdRetry.DelaySeconds(failures, 2f, 60f), 1e-4f);

        [TestCase(0f, 60f)]
        [TestCase(-5f, 60f)]
        [TestCase(2f, 0f)]
        public void Retry_NeverUnderASecond(float baseSeconds, float maxSeconds) =>
            Assert.AreEqual(AdRetry.MinSeconds, AdRetry.DelaySeconds(1, baseSeconds, maxSeconds), 1e-4f);

        [Test]
        public void Retry_BeforeAnyFailure_IsTheBase() => Assert.AreEqual(2f, AdRetry.DelaySeconds(0, 2f, 60f), 1e-4f);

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
