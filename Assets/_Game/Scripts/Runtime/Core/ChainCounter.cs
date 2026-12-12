namespace Game.Core
{
    /// <summary>
    /// Groups breaks that follow each other within a window during one shot into a chain (honest-stacks spec §4).
    /// Breaks outside a shot (round-end pops) never count. Slow motion is earned once per shot at slowMoAt.
    /// </summary>
    public sealed class ChainCounter
    {
        private readonly float windowSeconds;
        private readonly int slowMoAt;
        private bool shotRunning;
        private bool slowMoPending;
        private bool slowMoTaken;
        private float lastBreakTime;

        public ChainCounter(float windowSeconds, int slowMoAt)
        {
            this.windowSeconds = windowSeconds;
            this.slowMoAt = slowMoAt;
        }

        public int Length { get; private set; }

        public void BeginShot()
        {
            shotRunning = true;
            Length = 0;
            slowMoPending = false;
            slowMoTaken = false;
        }

        public void EndShot()
        {
            shotRunning = false;
            Length = 0;
            slowMoPending = false;
        }

        /// <summary>Counts a break at time (seconds); returns the chain length after it, or 0 when no shot is running.</summary>
        public int OnBreak(float time)
        {
            if (!shotRunning) return 0;
            Length = Length > 0 && time - lastBreakTime <= windowSeconds ? Length + 1 : 1;
            lastBreakTime = time;
            if (Length >= slowMoAt && !slowMoTaken) slowMoPending = true;
            return Length;
        }

        /// <summary>True once per shot, the first time the chain reaches slowMoAt.</summary>
        public bool TakeSlowMo()
        {
            if (!slowMoPending) return false;
            slowMoPending = false;
            slowMoTaken = true;
            return true;
        }
    }
}
