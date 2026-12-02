using UnityEngine;

namespace Game.Monetization
{
    /// <summary>After a failed ad load, wait base·2^(failures−1) seconds, capped (and never under a second), so no fill or no network isn't hammered.</summary>
    public static class AdRetry
    {
        private const int MaxDoublings = 16;
        /// <summary>A zero or negative base in AppConfig must not retry every frame.</summary>
        public const float MinSeconds = 1f;

        public static float DelaySeconds(int failures, float baseSeconds, float maxSeconds)
        {
            int doublings = Mathf.Clamp(failures - 1, 0, MaxDoublings);
            return Mathf.Max(MinSeconds, Mathf.Min(maxSeconds, baseSeconds * (1 << doublings)));
        }
    }
}
