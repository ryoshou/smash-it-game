using UnityEngine;

namespace Game.Core
{
    /// <summary>Every gameplay number. GameBootstrap clones the asset at runtime so the debug panel never edits it.</summary>
    [CreateAssetMenu(menuName = "Smash/Shot Tuning")]
    public sealed class ShotTuning : ScriptableObject
    {
        [Header("Pull and aim (pull lengths in screen heights)")]
        public float maxPull = 0.25f;
        public float minPull = 0.03f;
        public float grabRadius = 0.08f;
        public float minSpeed = 3f;
        public float maxSpeed = 11f;
        public float minElevationDeg = 8f;
        public float maxElevationDeg = 22f;
        public float maxYawDeg = 25f;
        [Tooltip("Drags further than this from straight down (e.g. almost sideways) cancel instead of firing.")]
        public float maxDragAngleDeg = 80f;
        public float reloadSeconds = 0.5f;
        public float gravityY = -9.81f;

        [Header("Preview")]
        [Tooltip("How far ahead the aim dots reach, in seconds of flight. The scene gets one dot per physics step to cover it.")]
        public float previewSeconds = 0.35f;

        [Header("Ball")]
        public float ballRadius = 0.09f;
        public float ballMass = 0.25f;

        [Header("Impact")]
        public float impactSpeedMultiplier = 1.6f;
        public float burstStrength = 0.6f;
        public float burstRadius = 0.35f;
        public float objectMaxLinearSpeed = 6f;
        public float objectMaxAngularSpeed = 20f;

        [Header("Settling and clearing")]
        public float settleLinearThreshold = 0.05f;
        public float settleAngularThreshold = 0.25f;
        public float settleHoldSeconds = 0.6f;
        public float settleMaxWaitSeconds = 5f;
        public float clearMargin = 0.15f;
        [Tooltip("Seconds a prop rests with its centre over the gap between the desks before it is let through to fall (WedgeRule).")]
        public float wedgeStuckSeconds = 0.6f;

        [Header("Ball despawn")]
        public float ballLifetimeSeconds = 4f;
        public float ballRestSpeed = 0.15f;
        public float ballRestMinAge = 1f;
        public float ballKillY = -1f;

        [Header("Breaking and debris")]
        [Tooltip("Seconds broken pieces (or a popped prop) stay full size before shrinking away.")]
        public float debrisHoldSeconds = 1.2f;
        public float debrisFadeSeconds = 0.6f;
        [Tooltip("Squashed food's height as a fraction of its own: food squashes whole instead of breaking, then holds and shrinks like debris.")]
        [Range(0.1f, 1f)] public float squashFlatten = 0.3f;
        [Tooltip("Seconds food takes to squash flat when it lands or is touched.")]
        public float squashSeconds = 0.08f;
        [Tooltip("Most shattered sets on screen at once; the oldest is recycled first. Lower on weak devices.")]
        public int maxDebrisSets = 6;
        [Tooltip("Most shattered sets on screen at once on a Feast level (Kitchen spec §4), where far more props land.")]
        public int feastDebrisSets = 12;
        [Tooltip("Outward impulse (N·s) on each piece when a prop shatters.")]
        public float breakScatterImpulse = 0.6f;
        [Tooltip("Relative speed (m/s) below which prop collisions raise no impact event.")]
        public float propImpactMinSpeed = 0.4f;

        [Header("Impact breaking (honest-stacks spec §2): relative hit speed that breaks each material")]
        [Tooltip("Glass breaks on a hit at least this fast (m/s).")]
        [Min(0f)] public float glassBreakSpeed = 3f;
        [Tooltip("Plates, mugs and other china.")]
        [Min(0f)] public float ceramicBreakSpeed = 4.5f;
        [Tooltip("Tomatoes, cupcakes, cream puffs: splat.")]
        [Min(0f)] public float softFoodBreakSpeed = 2.5f;
        [Tooltip("Bread, cheese, apples, pumpkins: burst into crumbs and chunks.")]
        [Min(0f)] public float firmFoodBreakSpeed = 4.5f;
        [Tooltip("The yarn ball is soft: its hits count at this share of their speed (props hitting props count in full).")]
        [Range(0f, 1f)] public float ballHitWeight = 0.35f;

        [Header("Continue")]
        public int continueShots = 3;

        [Header("Fizzy soda (spec §6.2)")]
        [Tooltip("Tilt from upright (degrees) that arms the fuse; reaching the floor arms it too.")]
        public float fizzTiltDegrees = 55f;
        public float fizzFuseSeconds = 0.25f;
        public float fizzBurstRadius = 0.7f;
        [Tooltip("Impulse at the burst centre, falling off to zero at the radius.")]
        public float fizzBurstStrength = 2.5f;

        public static ShotTuning CreateDefault() => CreateInstance<ShotTuning>();

        public ShotTuning Clone() => Instantiate(this);

        /// <summary>The hit speed that breaks a material; paper, toys, wood and metal never break on a hit, only on the floor.</summary>
        public float BreakSpeed(PropMaterial material)
        {
            switch (material)
            {
                case PropMaterial.Glass: return glassBreakSpeed;
                case PropMaterial.Ceramic: return ceramicBreakSpeed;
                case PropMaterial.SoftFood: return softFoodBreakSpeed;
                case PropMaterial.FirmFood: return firmFoodBreakSpeed;
                default: return float.PositiveInfinity;
            }
        }
    }
}
