namespace Game.Core
{
    /// <summary>
    /// Burst food stains only the surface it burst on or just over (owner 2026-12-16): a tomato hit in mid-air sprays
    /// juice but leaves no stain, because there is nothing under it for the juice to land on.
    /// </summary>
    public static class StainRule
    {
        /// <param name="drop">How far below the burst the nearest surface lies (infinity: nothing below).</param>
        /// <param name="reach">How far below a burst its juice still reaches a surface.</param>
        public static bool LeavesStain(float drop, float reach) => drop >= 0f && drop <= reach;
    }
}
