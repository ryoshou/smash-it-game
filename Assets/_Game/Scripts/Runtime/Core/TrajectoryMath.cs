using UnityEngine;

namespace Game.Core
{
    /// <summary>Aim-preview dots integrated exactly like PhysX (semi-implicit Euler), so the preview equals the flight.</summary>
    public static class TrajectoryMath
    {
        /// <summary>One dot per physics step, enough to cover <paramref name="previewSeconds"/>: close enough to read as a line.</summary>
        public static int DotCount(float previewSeconds, float fixedDt) =>
            Mathf.Max(1, Mathf.CeilToInt(previewSeconds / fixedDt - 1e-3f));

        /// <summary>Dot <paramref name="index"/>'s size: full at the pouch, shrinking to <paramref name="tipScale"/> at the far end, so the line points the way the ball goes.</summary>
        public static float DotScale(int index, int count, float tipScale) =>
            count <= 1 ? 1f : Mathf.Lerp(1f, tipScale, index / (count - 1f));

        public static int StepsPerDot(float previewSeconds, int dots, float fixedDt) =>
            Mathf.Max(1, Mathf.RoundToInt(previewSeconds / dots / fixedDt));

        /// <summary>Fills every slot of <paramref name="dots"/>; the caller owns the buffer.</summary>
        public static void Sample(Vector3 origin, Vector3 velocity, Vector3 gravity, float fixedDt, int stepsPerDot,
            Vector3[] dots)
        {
            var p = origin;
            var v = velocity;
            for (int i = 0; i < dots.Length; i++)
            {
                for (int s = 0; s < stepsPerDot; s++)
                {
                    v += gravity * fixedDt;
                    p += v * fixedDt;
                }
                dots[i] = p;
            }
        }
    }
}
