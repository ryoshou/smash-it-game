namespace Game.Core
{
    /// <summary>Stars for a win: 3 at or above the three-star shots left, 2 at or above the two-star shots left, else 1.</summary>
    public static class StarRule
    {
        public static int StarsFor(int shotsLeft, int threeStarShotsLeft, int twoStarShotsLeft)
        {
            if (shotsLeft >= threeStarShotsLeft) return 3;
            if (shotsLeft >= twoStarShotsLeft) return 2;
            return 1;
        }
    }
}
