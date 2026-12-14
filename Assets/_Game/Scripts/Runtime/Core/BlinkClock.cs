using System;

namespace Game.Core
{
    /// <summary>
    /// When the cat's eyes are shut (owner 2026-12-13): a blink of <c>closedSeconds</c> after a random gap
    /// between <c>minGapSeconds</c> and <c>maxGapSeconds</c>, and shut throughout while <see cref="HoldClosed"/>
    /// (dozing). Seeded, so a test or a replay blinks the same way.
    /// </summary>
    public sealed class BlinkClock
    {
        private readonly float minGapSeconds;
        private readonly float maxGapSeconds;
        private readonly float closedSeconds;
        private readonly Random random;
        private float untilChange;
        private bool isBlinking;
        private bool holdClosed;

        public BlinkClock(float minGapSeconds, float maxGapSeconds, float closedSeconds, int seed)
        {
            if (minGapSeconds <= 0f)
                throw new ArgumentException("minGapSeconds must be positive", nameof(minGapSeconds));
            if (maxGapSeconds < minGapSeconds)
                throw new ArgumentException("maxGapSeconds must be at least minGapSeconds", nameof(maxGapSeconds));
            if (closedSeconds <= 0f || closedSeconds >= minGapSeconds)
                throw new ArgumentException("closedSeconds must be positive and shorter than the gap", nameof(closedSeconds));
            this.minGapSeconds = minGapSeconds;
            this.maxGapSeconds = maxGapSeconds;
            this.closedSeconds = closedSeconds;
            random = new Random(seed);
            untilChange = NextGap();
        }

        /// <summary>Eyes shut for as long as this is set (the cat dozes); on release a fresh gap starts.</summary>
        public bool HoldClosed
        {
            get => holdClosed;
            set
            {
                if (holdClosed && !value)
                {
                    isBlinking = false;
                    untilChange = NextGap();
                }
                holdClosed = value;
            }
        }

        /// <summary>Advances the clock; true while the eyes are shut.</summary>
        public bool Tick(float deltaSeconds)
        {
            if (holdClosed) return true;
            untilChange -= deltaSeconds;
            if (untilChange <= 0f)
            {
                isBlinking = !isBlinking;
                untilChange += isBlinking ? closedSeconds : NextGap();
            }
            return isBlinking;
        }

        private float NextGap() => minGapSeconds + (float)random.NextDouble() * (maxGapSeconds - minGapSeconds);
    }
}
