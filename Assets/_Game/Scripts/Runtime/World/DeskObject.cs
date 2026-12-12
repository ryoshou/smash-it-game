using System;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A prop on the desk: caps its speeds, latches "cleared" once it falls off or leaves the play volume, raises
    /// impact events, and breaks on the first hit hard enough for its material (honest-stacks spec §2) or the first time
    /// it touches the floor.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DeskObject : MonoBehaviour
    {
        private const float GroundProbeDistance = 3f;

        private float deskTopY;
        private bool splashesOnTouch;
        private Bounds playVolume;
        private ShotTuning tuning;
        private GameEvents events;

        public event Action<DeskObject> Cleared;

        /// <summary>The prop broke, with how it should disappear (leaving the play volume always pops).</summary>
        public event Action<DeskObject, BreakMode> Broken;

        public bool IsTarget { get; private set; }
        public bool IsCleared { get; private set; }
        public bool IsBroken { get; private set; }
        public PropKind Kind { get; private set; }
        public int Variant { get; private set; }
        public BreakMode BreakMode { get; private set; }
        public PropMaterial Material { get; private set; }
        /// <summary>Touched the floor (or furniture that counts as floor) since it spawned.</summary>
        public bool HasTouchedFloor { get; private set; }
        /// <summary>Where it broke: for food, the ground its stain lies on and where it squashes.</summary>
        public Vector3 BrokeAt { get; private set; }
        public ShotTuning Tuning => tuning;
        public Rigidbody Body { get; private set; }

        public void Init(bool isTarget, float deskTopY, Bounds playVolume, ShotTuning t, PropKind kind, int variant,
            BreakMode mode, PropMaterial material, bool splashOnTouch, GameEvents gameEvents)
        {
            IsTarget = isTarget;
            IsCleared = false;
            IsBroken = false;
            HasTouchedFloor = false;
            this.deskTopY = deskTopY;
            this.playVolume = playVolume;
            tuning = t;
            Kind = kind;
            Variant = variant;
            BreakMode = mode;
            Material = material;
            splashesOnTouch = splashOnTouch;
            events = gameEvents;
        }

        public bool IsMoving() =>
            SettleMath.IsMoving(Body.linearVelocity, Body.angularVelocity,
                tuning.settleLinearThreshold, tuning.settleAngularThreshold);

        /// <summary>Puffs the prop away where it stands (e.g. props that didn't count, once the desk is cleared).</summary>
        public void Pop()
        {
            if (!IsBroken) Break(BreakMode.Pop, raiseEvent: true);
        }

        /// <summary>The fizzy soda's burst (FizzFuse): counts as cleared and vanishes with its own sound and effect.</summary>
        public void Burst()
        {
            if (!IsBroken) Break(BreakMode.Burst, raiseEvent: true);
        }

        private void Awake() => Body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            if (tuning == null || IsBroken) return;
            // Write only when over the cap: any velocity write wakes the body, and settled props must be able to sleep.
            var linear = Body.linearVelocity;
            if (linear.sqrMagnitude > tuning.objectMaxLinearSpeed * tuning.objectMaxLinearSpeed)
                Body.linearVelocity = ImpactMath.CapMagnitude(linear, tuning.objectMaxLinearSpeed);
            var angular = Body.angularVelocity;
            if (angular.sqrMagnitude > tuning.objectMaxAngularSpeed * tuning.objectMaxAngularSpeed)
                Body.angularVelocity = ImpactMath.CapMagnitude(angular, tuning.objectMaxAngularSpeed);

            if (!IsCleared && ClearRule.IsCleared(Body.position, deskTopY, tuning.clearMargin, playVolume)) LatchCleared();
            if (!playVolume.Contains(Body.position)) Break(BreakMode.Pop, raiseEvent: false);
            // Soft food only splats on what it lands on, so a glancing touch lets it fall on; but once it has touched the
            // floor (or furniture that counts as floor) and come to rest, it is lying there: splat it, never leave it wedged.
            else if (BreakMode == BreakMode.Splash && HasTouchedFloor && !IsMoving())
                Break(BreakMode, raiseEvent: true, GroundUnder());
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (tuning == null || IsBroken) return;
            float speed = collision.relativeVelocity.magnitude;
            var contact = collision.GetContact(0);
            if (events != null && speed >= tuning.propImpactMinSpeed)
                events.RaisePropImpact(Kind, Material, contact.point, speed);
            bool byBall = collision.rigidbody != null && collision.rigidbody.TryGetComponent(out YarnBall _);
            if (BreakRule.TouchBreaks(splashesOnTouch, byBall, speed, tuning.propImpactMinSpeed))
            {
                Break(BreakMode, raiseEvent: true, GroundUnder());
                return;
            }
            float hit = BreakRule.EffectiveSpeed(speed, HitBy(collision.rigidbody, byBall), tuning.ballHitWeight);
            if (BreakRule.ImpactBreaks(BreakMode, IsBroken, hit, tuning.BreakSpeed(Material), tuning.propImpactMinSpeed))
            {
                // A splat lies where the food was hit; anything else breaks where it stands.
                Break(BreakMode, raiseEvent: true, BreakMode == BreakMode.Splash ? contact.point : Body.position);
                return;
            }
            bool touchedFloor = BreakMode != BreakMode.None && collision.collider.TryGetComponent(out FloorSurface _);
            if (touchedFloor) HasTouchedFloor = true;
            if (!BreakRule.ShouldBreak(BreakMode, IsBroken, touchedFloor && BreakRule.Lands(BreakMode, contact.normal.y))) return;
            // A splash leaves its splat where the food landed, which may be a counter top rather than the floor.
            Break(BreakMode, raiseEvent: true, BreakMode == BreakMode.Splash ? contact.point : Body.position);
        }

        /// <summary>A moving body that is neither the ball nor a prop is a debris shard; no body is the desk or floor.</summary>
        private static Hitter HitBy(Rigidbody other, bool byBall)
        {
            if (byBall) return Hitter.Ball;
            if (other == null || other.TryGetComponent(out DeskObject _)) return Hitter.Prop;
            return Hitter.Debris;
        }

        private void Break(BreakMode mode, bool raiseEvent) => Break(mode, raiseEvent, Body.position);

        /// <summary>
        /// The first surface straight below the prop, where a splat lies. The ray starts inside the prop's own collider,
        /// which raycasts ignore; with nothing below, the prop's own position.
        /// </summary>
        private Vector3 GroundUnder() =>
            Physics.Raycast(Body.position, Vector3.down, out var hit, GroundProbeDistance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.point : Body.position;

        private void Break(BreakMode mode, bool raiseEvent, Vector3 at)
        {
            IsBroken = true;
            BrokeAt = at;
            // A prop can reach the floor in the same step it would have been marked cleared: count it exactly once.
            if (!IsCleared) LatchCleared();
            if (raiseEvent) events?.RaiseBroke(Kind, at, mode);
            Broken?.Invoke(this, mode);
        }

        private void LatchCleared()
        {
            IsCleared = true;
            Cleared?.Invoke(this);
        }
    }
}
