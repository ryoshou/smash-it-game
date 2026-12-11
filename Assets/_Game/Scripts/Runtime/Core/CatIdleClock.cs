using System;

namespace Game.Core
{
    /// <summary>
    /// When the player leaves the cat alone (owner 2026-12-10): every <c>fidgetSeconds</c> it licks a paw or
    /// shadow-boxes, taking turns; at <c>dozeSeconds</c> it falls asleep until woken. While a shot is in play it is busy.
    /// </summary>
    public sealed class CatIdleClock
    {
        private readonly float fidgetSeconds;
        private readonly float dozeSeconds;
        private float idleSeconds;
        private float nextFidget;
        private int fidgets;
        private bool isBusy;

        public CatIdleClock(float fidgetSeconds, float dozeSeconds)
        {
            if (fidgetSeconds <= 0f) throw new ArgumentException("fidgetSeconds must be positive", nameof(fidgetSeconds));
            if (dozeSeconds <= fidgetSeconds)
                throw new ArgumentException("dozeSeconds must come after fidgetSeconds", nameof(dozeSeconds));
            this.fidgetSeconds = fidgetSeconds;
            this.dozeSeconds = dozeSeconds;
            Wake();
        }

        public bool IsDozing { get; private set; }

        /// <summary>The player did something: wake up and start waiting again.</summary>
        public void Wake()
        {
            idleSeconds = 0f;
            nextFidget = fidgetSeconds;
            IsDozing = false;
        }

        /// <summary>A shot is in play (busy) or over; either way the wait starts again.</summary>
        public void SetBusy(bool busy)
        {
            isBusy = busy;
            Wake();
        }

        public CatIdleAction Tick(float deltaSeconds)
        {
            if (isBusy || IsDozing) return CatIdleAction.None;
            idleSeconds += deltaSeconds;
            if (idleSeconds >= dozeSeconds)
            {
                IsDozing = true;
                return CatIdleAction.Doze;
            }
            if (idleSeconds < nextFidget) return CatIdleAction.None;
            nextFidget += fidgetSeconds;
            return fidgets++ % 2 == 0 ? CatIdleAction.Lick : CatIdleAction.Box;
        }
    }
}
