using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The owner's call: nothing stays stuck between the desks, nor between a desk and the room's walls. A prop pushed off
    /// a desk's edge can lean on the other desk or on a wall and never fall. Nothing out there can hold a prop up but such
    /// a wedge, so one resting with its centre over no desk top is stuck and gets let through.
    /// </summary>
    public static class WedgeRule
    {
        /// <summary>Metres past an edge that still count as over the desk: a prop set down on the edge itself settles a hair past it.</summary>
        private const float EdgeSlack = 0.005f;

        /// <summary>Whether the centre is over this desk's top (edges included), at any height.</summary>
        /// <param name="size">The desk top's width (x) and depth (z).</param>
        public static bool IsOver(Vector3 centre, Vector3 deskTop, Vector2 size) =>
            Mathf.Abs(centre.x - deskTop.x) <= size.x / 2f + EdgeSlack && Mathf.Abs(centre.z - deskTop.z) <= size.y / 2f + EdgeSlack;

        public static bool IsStuck(float restedOffDesksSeconds, float stuckSeconds) => restedOffDesksSeconds >= stuckSeconds;
    }
}
