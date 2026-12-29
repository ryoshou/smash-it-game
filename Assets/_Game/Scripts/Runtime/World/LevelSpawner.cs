using System;
using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.World
{
    /// <summary>Spawns a level's props on the desk and counts targets as they are cleared.</summary>
    public sealed class LevelSpawner : MonoBehaviour
    {
        public const float DeskTopY = 1.0f;
        /// <summary>Top centre of the raised back desk (LevelDef.hasBackDesk).</summary>
        public static readonly Vector3 BackDeskTop = new Vector3(0f, 1.3f, 1.2f);
        public static readonly Bounds PlayVolume = new Bounds(new Vector3(0f, 2f, 0f), new Vector3(8f, 6f, 8f));

        [SerializeField] private GameObject mainDesk;
        [Tooltip("Shown only on levels that use it.")]
        [SerializeField] private GameObject backDesk;

        public static Vector3 DeskTop(int desk) => desk == LevelDef.BackDesk ? BackDeskTop : new Vector3(0f, DeskTopY, 0f);

        /// <summary>Where a placed prop's centre goes so that its own look, not just its kind, rests on its base.</summary>
        public static Vector3 Centre(PropPlacement placement, PropSpec spec) =>
            DeskTop(placement.desk) + placement.basePosition + Vector3.up * (spec.Height(placement.variant) / 2f);

        private readonly List<DeskObject> spawned = new List<DeskObject>();
        /// <summary>Per spawned prop: seconds it has rested with its centre over no desk top (WedgeRule).</summary>
        private readonly List<float> restedOffDesks = new List<float>();
        /// <summary>Per spawned prop: already let through the desks (once is enough; the desks stay ignored).</summary>
        private readonly List<bool> letThrough = new List<bool>();
        private readonly List<Collider> propColliders = new List<Collider>();
        private readonly List<Collider> deskColliders = new List<Collider>();
        private bool hasBackDesk;
        private Vector2 mainDeskSize;
        private Vector2 backDeskSize;

        /// <summary>Targets remaining.</summary>
        public event Action<int> TargetCleared;

        public IReadOnlyList<DeskObject> Spawned => spawned;
        public int TargetsRemaining { get; private set; }

        /// <summary>
        /// True while any prop still on the desk is moving, or rests stuck off the desks and is about to be let through:
        /// the round must wait for that drop. Cleared props no longer count.
        /// </summary>
        public bool AnyMoving()
        {
            for (int i = 0; i < spawned.Count; i++)
                if (!spawned[i].IsCleared && (spawned[i].IsMoving() || restedOffDesks[i] > 0f)) return true;
            return false;
        }

        private DebrisPool debris;
        private ShotTuning tuning;

        private void Awake()
        {
            if (mainDesk != null) deskColliders.AddRange(mainDesk.GetComponentsInChildren<Collider>(true));
            if (backDesk != null) deskColliders.AddRange(backDesk.GetComponentsInChildren<Collider>(true));
        }

        /// <param name="debrisPool">May be null (tests): shattering props then just disappear.</param>
        /// <param name="events">May be null (tests): props then raise no impact or break events.</param>
        public void Load(LevelDef level, PropCatalog catalog, ShotTuning t, DebrisPool debrisPool, GameEvents events)
        {
            Clear();
            debris = debrisPool;
            tuning = t;
            if (backDesk != null) backDesk.SetActive(level.hasBackDesk);
            hasBackDesk = level.hasBackDesk;
            mainDeskSize = level.deskSize;
            backDeskSize = level.backDeskSize;
            foreach (var placement in level.props)
            {
                var spec = catalog.Get(placement.kind);
                var position = Centre(placement, spec);
                var rotation = Quaternion.Euler(0f, placement.yawDegrees, 0f);
                var instance = Instantiate(spec.Variant(placement.variant).prefab, position, rotation, transform);
                spawned.Add(Configure(instance, spec, placement, t, events));
                restedOffDesks.Add(0f);
                letThrough.Add(false);
                if (placement.isTarget) TargetsRemaining++;
            }
        }

        /// <summary>
        /// Pops the props still on the desk (supports, decorations), so a cleared desk really is empty. Props already
        /// off the desk keep falling and break on the floor as usual.
        /// </summary>
        public void PopRemaining()
        {
            for (int i = 0; i < spawned.Count; i++)
                if (!spawned[i].IsCleared && spawned[i].gameObject.activeSelf) spawned[i].Pop();
        }

        public void Clear()
        {
            foreach (var prop in spawned)
            {
                prop.Cleared -= OnCleared;
                prop.Broken -= OnBroken;
                // Out of physics now: Destroy waits for the frame's end, and several physics steps can run before it.
                prop.gameObject.SetActive(false);
                Destroy(prop.gameObject);
            }
            spawned.Clear();
            restedOffDesks.Clear();
            letThrough.Clear();
            TargetsRemaining = 0;
        }

        private void FixedUpdate()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (letThrough[i]) continue;
                var prop = spawned[i];
                bool resting = !prop.IsBroken && !prop.IsMoving() && prop.gameObject.activeSelf;
                restedOffDesks[i] = resting && !IsOverADesk(prop.Body.position)
                    ? restedOffDesks[i] + Time.fixedDeltaTime
                    : 0f;
                if (!WedgeRule.IsStuck(restedOffDesks[i], tuning.wedgeStuckSeconds)) continue;
                LetThrough(prop);
                letThrough[i] = true;
                restedOffDesks[i] = 0f;
            }
        }

        private bool IsOverADesk(Vector3 centre) =>
            WedgeRule.IsOver(centre, DeskTop(LevelDef.MainDesk), mainDeskSize)
            || (hasBackDesk && WedgeRule.IsOver(centre, BackDeskTop, backDeskSize));

        /// <summary>
        /// Frees a prop wedged against a desk: it passes through the desks, tips off the edge and falls to the floor,
        /// where it breaks as usual. Props are destroyed with their level, so the ignored pairs never outlive it.
        /// </summary>
        private void LetThrough(DeskObject prop)
        {
            prop.GetComponentsInChildren(propColliders);
            foreach (var mine in propColliders)
                foreach (var desk in deskColliders)
                    Physics.IgnoreCollision(mine, desk);
            prop.Body.WakeUp();
        }

        private DeskObject Configure(GameObject instance, PropSpec spec, PropPlacement placement, ShotTuning t, GameEvents events)
        {
            var prop = instance.GetComponent<DeskObject>();
            prop.Body.mass = spec.mass;
            // Load time only: convex props keep their colliders on the visual's children.
            if (spec.material != null)
                foreach (var collider in instance.GetComponentsInChildren<Collider>()) collider.sharedMaterial = spec.material;
            prop.Init(placement.isTarget, DeskTopY, PlayVolume, t, spec.kind, spec.VariantIndex(placement.variant), spec.breakMode, spec.propMaterial, spec.splashesOnTouch, events);
            prop.Cleared += OnCleared;
            prop.Broken += OnBroken;
            return prop;
        }

        private void OnBroken(DeskObject prop, BreakMode mode)
        {
            if (mode == BreakMode.Burst || mode == BreakMode.Splash)
            {
                prop.gameObject.SetActive(false); // gone in the burst: food explodes into juice and chunks (PropFeedback)
                return;
            }
            if (BreakRule.HasPieces(mode))
            {
                debris?.Spawn(prop.Kind, prop.Variant, prop.Body.position, prop.Body.rotation,
                    prop.Body.linearVelocity, prop.Body.angularVelocity);
                prop.gameObject.SetActive(false);
                return;
            }
            if (prop.TryGetComponent(out FadeOut fade)) fade.Begin(tuning.debrisHoldSeconds, tuning.debrisFadeSeconds);
            else prop.gameObject.SetActive(false);
        }

        private void OnCleared(DeskObject prop)
        {
            if (!prop.IsTarget) return;
            TargetsRemaining--;
            TargetCleared?.Invoke(TargetsRemaining);
        }
    }
}
