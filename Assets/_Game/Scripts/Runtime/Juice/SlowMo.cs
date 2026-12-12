using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// A short slow-motion moment (honest-stacks spec §4). Scales time only: the physics step stays the same, so what
    /// happens is exactly what would have happened, just slower. The pause screen owns a stopped clock (timeScale 0): on
    /// ending, time goes back to 1 only if it is still at the scale this set.
    /// </summary>
    public sealed class SlowMo : MonoBehaviour
    {
        private float scaleSet = 1f;
        private float endsAt;

        public bool IsActive { get; private set; }

        public void Play(float seconds, float scale)
        {
            if (IsActive || !Mathf.Approximately(Time.timeScale, 1f)) return; // already slow, or paused
            scaleSet = scale;
            Time.timeScale = scale;
            endsAt = Time.unscaledTime + seconds;
            IsActive = true;
        }

        public void Cancel()
        {
            if (!IsActive) return;
            IsActive = false;
            if (Mathf.Approximately(Time.timeScale, scaleSet)) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (IsActive && Time.unscaledTime >= endsAt) Cancel();
        }

        private void OnDestroy() => Cancel();
    }
}
