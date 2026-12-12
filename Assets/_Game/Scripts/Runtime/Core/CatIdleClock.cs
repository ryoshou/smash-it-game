using System;

namespace Game.Core
{
    /// <summary>
    /// The cat's posture when the player leaves it alone (owner 2026-12-12): it starts sitting; once stood up it sits
    /// back down <c>sitDelaySeconds</c> after the last activity, and dozes <c>dozeSeconds</c> after sitting down
    /// (or after the clock started). While aiming or a shot is in play it is busy and never sits.
    /// </summary>
    public sealed class CatIdleClock
    {
        private readonly float sitDelaySeconds;
        private readonly float dozeSeconds;
        private float waitedSeconds;
        private bool isBusy;

        public CatIdleClock(float sitDelaySeconds, float dozeSeconds)
        {
            if (sitDelaySeconds <= 0f)
                throw new ArgumentException("sitDelaySeconds must be positive", nameof(sitDelaySeconds));
            if (dozeSeconds <= sitDelaySeconds)
                throw new ArgumentException("dozeSeconds must exceed sitDelaySeconds", nameof(dozeSeconds));
            this.sitDelaySeconds = sitDelaySeconds;
            this.dozeSeconds = dozeSeconds;
            IsSitting = true;
        }

        public bool IsSitting { get; private set; }
        public bool IsDozing { get; private set; }

        /// <summary>The player pulled or fired: the cat stands (waking if asleep) and the wait starts again.</summary>
        public void Stand()
        {
            IsSitting = false;
            IsDozing = false;
            waitedSeconds = 0f;
        }

        /// <summary>Aiming or a shot in play (busy), or over; either way the wait starts again.</summary>
        public void SetBusy(bool busy)
        {
            isBusy = busy;
            waitedSeconds = 0f;
        }

        public CatIdleAction Tick(float deltaSeconds)
        {
            if (isBusy || IsDozing) return CatIdleAction.None;
            waitedSeconds += deltaSeconds;
            if (!IsSitting)
            {
                if (waitedSeconds < sitDelaySeconds) return CatIdleAction.None;
                IsSitting = true;
                waitedSeconds = 0f;
                return CatIdleAction.SitDown;
            }
            if (waitedSeconds < dozeSeconds) return CatIdleAction.None;
            IsDozing = true;
            return CatIdleAction.Doze;
        }
    }
}
