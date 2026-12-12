using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §4: breaks close together during a shot form one chain.</summary>
    public sealed class ChainCounterTests
    {
        private const float Window = 0.6f;
        private const int SlowMoAt = 4;

        private static ChainCounter Running()
        {
            var chain = new ChainCounter(Window, SlowMoAt);
            chain.BeginShot();
            return chain;
        }

        [Test]
        public void FirstBreak_IsChainOfOne() => Assert.AreEqual(1, Running().OnBreak(10f));

        [Test]
        public void BreakWithinWindow_Extends()
        {
            var chain = Running();
            chain.OnBreak(10f);
            Assert.AreEqual(2, chain.OnBreak(10.5f));
        }

        [Test]
        public void BreakAfterWindow_StartsAgainAtOne()
        {
            var chain = Running();
            chain.OnBreak(10f);
            chain.OnBreak(10.5f);
            Assert.AreEqual(1, chain.OnBreak(11.2f));
        }

        [Test]
        public void NoShotRunning_ReturnsZero()
        {
            var chain = new ChainCounter(Window, SlowMoAt);
            Assert.AreEqual(0, chain.OnBreak(1f));
            chain.BeginShot();
            chain.OnBreak(2f);
            chain.EndShot();
            Assert.AreEqual(0, chain.OnBreak(2.1f), "round-end pops after the shot don't chain");
        }

        [Test]
        public void SlowMo_FiresOncePerShot_AtTheThreshold()
        {
            var chain = Running();
            for (int i = 0; i < SlowMoAt - 1; i++) chain.OnBreak(10f + i * 0.1f);
            Assert.IsFalse(chain.TakeSlowMo(), "not yet");
            chain.OnBreak(10.3f);
            Assert.IsTrue(chain.TakeSlowMo());
            chain.OnBreak(10.4f);
            Assert.IsFalse(chain.TakeSlowMo(), "only once per shot");
            chain.EndShot();
            chain.BeginShot();
            for (int i = 0; i < SlowMoAt; i++) chain.OnBreak(20f + i * 0.1f);
            Assert.IsTrue(chain.TakeSlowMo(), "a new shot can earn it again");
        }

        [Test]
        public void EndShot_ResetsLength()
        {
            var chain = Running();
            chain.OnBreak(10f);
            chain.OnBreak(10.1f);
            chain.EndShot();
            Assert.AreEqual(0, chain.Length);
        }
    }
}
