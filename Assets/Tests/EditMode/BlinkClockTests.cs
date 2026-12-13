using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class BlinkClockTests
    {
        private const float MinGap = 2.5f;
        private const float MaxGap = 5.5f;
        private const float Closed = 0.12f;
        private const float Step = 0.01f;

        private static BlinkClock NewClock(int seed = 7) => new BlinkClock(MinGap, MaxGap, Closed, seed);

        /// <summary>Seconds of ticking until the eyes next change to <paramref name="closed"/>.</summary>
        private static float TimeUntil(BlinkClock clock, bool closed)
        {
            for (float t = Step; t < 60f; t += Step)
                if (clock.Tick(Step) == closed) return t;
            Assert.Fail($"eyes never became {(closed ? "closed" : "open")}");
            return 0f;
        }

        [Test]
        public void NewClock_EyesOpen()
        {
            Assert.IsFalse(NewClock().Tick(Step));
        }

        [Test]
        public void Blinks_AfterAGapBetweenMinAndMax()
        {
            var clock = NewClock();

            float gap = TimeUntil(clock, closed: true);

            Assert.That(gap, Is.InRange(MinGap, MaxGap + Step));
        }

        [Test]
        public void Blink_StaysShutForClosedSecondsThenOpens()
        {
            var clock = NewClock();
            TimeUntil(clock, closed: true);

            float shut = TimeUntil(clock, closed: false);

            Assert.That(shut, Is.EqualTo(Closed).Within(Step * 1.5f));
        }

        [Test]
        public void Gaps_Vary()
        {
            var clock = NewClock();
            float first = TimeUntil(clock, closed: true);
            TimeUntil(clock, closed: false);

            float second = TimeUntil(clock, closed: true);

            Assert.That(second, Is.InRange(MinGap, MaxGap + Step));
            Assert.That(Math.Abs(first - second), Is.GreaterThan(0.05f), "every blink came after the same gap");
        }

        [Test]
        public void HoldClosed_KeepsEyesShutUntilReleased()
        {
            var clock = NewClock();
            clock.HoldClosed = true;

            for (int i = 0; i < 1000; i++) Assert.IsTrue(clock.Tick(Step));

            clock.HoldClosed = false;
            Assert.IsFalse(clock.Tick(Step));
            Assert.That(TimeUntil(clock, closed: true), Is.GreaterThanOrEqualTo(MinGap - Step));
        }

        [TestCase(0f, 5f, 0.1f)]
        [TestCase(3f, 2f, 0.1f)]
        [TestCase(2f, 5f, 0f)]
        [TestCase(2f, 5f, 2f)]
        public void Constructor_RejectsBadTimings(float minGap, float maxGap, float closed)
        {
            Assert.Throws<ArgumentException>(() => new BlinkClock(minGap, maxGap, closed, 1));
        }
    }
}
