using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>Shots left a win needs for the 3rd and the 2nd star (any win is 1 star).</summary>
    [Serializable]
    public struct StarThresholds
    {
        public int threeStarShotsLeft;
        public int twoStarShotsLeft;
    }

    public static class StarThresholdMath
    {
        /// <summary>
        /// From the bot's median shots on a win: three = shots - median, kept between the floor and shots - 1; two = three / 2.
        /// Two-shot levels are (1, 0); one-shot levels (0, 0), where any win is 3 stars.
        /// </summary>
        public static StarThresholds From(int shots, float medianShotsOnWin, int threeStarFloor)
        {
            if (shots <= 1) return new StarThresholds();
            if (shots == 2) return new StarThresholds { threeStarShotsLeft = 1, twoStarShotsLeft = 0 };
            int three = Mathf.Clamp(shots - Mathf.RoundToInt(medianShotsOnWin), threeStarFloor, shots - 1);
            return new StarThresholds { threeStarShotsLeft = three, twoStarShotsLeft = three / 2 };
        }

        public static bool IsValid(StarThresholds t, int shots)
        {
            if (shots == 1) return t.threeStarShotsLeft == 0 && t.twoStarShotsLeft == 0;
            return t.twoStarShotsLeft >= 0 && t.threeStarShotsLeft > t.twoStarShotsLeft && t.threeStarShotsLeft <= shots - 1;
        }
    }
}
