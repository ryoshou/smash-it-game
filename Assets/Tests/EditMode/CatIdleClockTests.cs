using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CatIdleClockTests
    {
        private const float SitDelay = 3f;
        private const float Doze = 25f;

        private static CatIdleClock NewClock() => new CatIdleClock(SitDelay, Doze);

        [Test]
        public void NewClock_IsSitting()
        {
            var clock = NewClock();

            Assert.IsTrue(clock.IsSitting);
            Assert.IsFalse(clock.IsDozing);
        }

        [Test]
        public void Tick_WhileStandingAndIdle_SitsDownAfterDelay()
        {
            var clock = NewClock();
            clock.Stand();

            Assert.AreEqual(CatIdleAction.None, clock.Tick(SitDelay - 0.1f));
            Assert.AreEqual(CatIdleAction.SitDown, clock.Tick(0.2f));
            Assert.IsTrue(clock.IsSitting);
        }

        [Test]
        public void Tick_WhileBusy_NeverSits()
        {
            var clock = NewClock();
            clock.Stand();
            clock.SetBusy(true);

            Assert.AreEqual(CatIdleAction.None, clock.Tick(100f));
            Assert.IsFalse(clock.IsSitting);
        }

        [Test]
        public void Tick_PullReleasedWithoutShot_SitsAfterDelay()
        {
            var clock = NewClock();
            clock.Stand();
            clock.SetBusy(true);
            clock.Tick(10f);
            clock.SetBusy(false);

            Assert.AreEqual(CatIdleAction.None, clock.Tick(SitDelay - 0.1f));
            Assert.AreEqual(CatIdleAction.SitDown, clock.Tick(0.2f));
        }

        [Test]
        public void Tick_SittingLongEnough_DozesOnce()
        {
            var clock = NewClock();

            Assert.AreEqual(CatIdleAction.None, clock.Tick(Doze - 0.1f));
            Assert.AreEqual(CatIdleAction.Doze, clock.Tick(0.2f));
            Assert.AreEqual(CatIdleAction.None, clock.Tick(100f));
            Assert.IsTrue(clock.IsDozing);
        }

        [Test]
        public void Tick_DozeCountsFromSittingDown()
        {
            var clock = NewClock();
            clock.Stand();
            clock.Tick(SitDelay + 0.1f);

            Assert.AreEqual(CatIdleAction.None, clock.Tick(Doze - 0.2f));
            Assert.AreEqual(CatIdleAction.Doze, clock.Tick(0.2f));
        }

        [Test]
        public void Tick_AfterStandWhileDozing_RestartsFromStanding()
        {
            var clock = NewClock();
            clock.Tick(Doze + 0.1f);
            clock.Stand();

            Assert.IsFalse(clock.IsSitting);
            Assert.IsFalse(clock.IsDozing);
            Assert.AreEqual(CatIdleAction.SitDown, clock.Tick(SitDelay + 0.1f));
        }

        [Test]
        public void Constructor_RejectsSitDelayNotBelowDoze() =>
            Assert.Throws<ArgumentException>(() => new CatIdleClock(Doze, Doze));

        [Test]
        public void Constructor_RejectsNonPositiveSitDelay() =>
            Assert.Throws<ArgumentException>(() => new CatIdleClock(0f, Doze));
    }
}
