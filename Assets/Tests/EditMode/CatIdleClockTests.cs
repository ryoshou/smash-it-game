using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CatIdleClockTests
    {
        private const float Fidget = 6f;
        private const float Doze = 20f;

        private static CatIdleClock NewClock() => new CatIdleClock(Fidget, Doze);

        [Test]
        public void Tick_BeforeFidgetTime_DoesNothing()
        {
            var clock = NewClock();

            Assert.AreEqual(CatIdleAction.None, clock.Tick(Fidget - 0.1f));
        }

        [Test]
        public void Tick_FidgetTimes_AlternateLickThenBox()
        {
            var clock = NewClock();

            var first = clock.Tick(Fidget);
            var second = clock.Tick(Fidget);
            var third = clock.Tick(Fidget);

            Assert.AreEqual(CatIdleAction.Lick, first);
            Assert.AreEqual(CatIdleAction.Box, second);
            Assert.AreEqual(CatIdleAction.Lick, third);
        }

        [Test]
        public void Tick_DozeTime_DozesOnceAndStaysAsleep()
        {
            var clock = NewClock();
            clock.Tick(Doze - 0.1f);

            var doze = clock.Tick(0.2f);
            var after = clock.Tick(Doze);

            Assert.AreEqual(CatIdleAction.Doze, doze);
            Assert.IsTrue(clock.IsDozing);
            Assert.AreEqual(CatIdleAction.None, after);
        }

        [Test]
        public void Wake_WhileDozing_WakesAndRestartsTheWait()
        {
            var clock = NewClock();
            clock.Tick(Doze);

            clock.Wake();

            Assert.IsFalse(clock.IsDozing);
            Assert.AreEqual(CatIdleAction.None, clock.Tick(Fidget - 0.1f));
            Assert.AreEqual(CatIdleAction.Lick, clock.Tick(0.2f));
        }

        [Test]
        public void Tick_WhileBusy_DoesNothing()
        {
            var clock = NewClock();
            clock.SetBusy(true);

            Assert.AreEqual(CatIdleAction.None, clock.Tick(Doze * 2f));
            Assert.IsFalse(clock.IsDozing);
        }

        [Test]
        public void SetBusy_False_StartsTheWaitFromZero()
        {
            var clock = NewClock();
            clock.Tick(Fidget - 1f);
            clock.SetBusy(true);

            clock.SetBusy(false);

            Assert.AreEqual(CatIdleAction.None, clock.Tick(Fidget - 0.1f));
        }

        [Test]
        public void Constructor_DozeNotAfterFidget_Throws() =>
            Assert.Throws<ArgumentException>(() => new CatIdleClock(Fidget, Fidget));

        [Test]
        public void Constructor_NonPositiveFidget_Throws() =>
            Assert.Throws<ArgumentException>(() => new CatIdleClock(0f, Doze));
    }
}
