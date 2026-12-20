using Game.Controls;
using Game.Core;
using Game.Juice;
using Game.Levels;
using Game.UI;
using Game.View;
using Game.World;
using System;
using UnityEngine;

namespace Game
{
    /// <summary>Owns the round: shot budget, judge, gesture and events. Wires input, world, view and UI together.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 60;
        private const int TestTouchId = 0;

        [SerializeField] private ShotTuning tuningAsset;
        [SerializeField] private LevelList levels;
        [SerializeField] private BonusSetList bonusSets;
        [SerializeField] private PropCatalog catalog;
        [SerializeField] private LevelSpawner spawner;
        [SerializeField] private BallPool pool;
        [SerializeField] private Transform pouch;
        [SerializeField] private Camera cam;
        [SerializeField] private SlingshotInput input;
        [SerializeField] private SlingshotView view;
        [SerializeField] private Hud hud;
        [SerializeField] private JuiceConfig juice;
        [SerializeField] private SfxPlayer sfx;
        [SerializeField] private CameraShake shake;
        [SerializeField] private ShotFeedback shotFeedback;
        [SerializeField] private ImpactFeedback impactFeedback;
        [SerializeField] private DebrisPool debris;
        [SerializeField] private PropFeelLibrary propFeel;
        [SerializeField] private VfxPool vfx;
        [SerializeField] private PropFeedback propFeedback;
        [SerializeField] private WinFeedback winFeedback;
        [SerializeField] private ParticleSystem confetti;
        [SerializeField] private Transform confettiAnchor;
        [SerializeField] private RoomPresenter roomPresenter;
        [SerializeField] private CatReactions catReactions;
        [SerializeField] private CatRoster catRoster;
        [SerializeField] private ComboFeedback comboFeedback;
        [SerializeField] private SlowMo slowMo;

        private CatWardrobe wardrobe;
        private ShotTally tally;
        private RoundJudge judge;
        private SlingshotGesture gesture;
        private int levelIndex;
        private float lastFireTime = float.NegativeInfinity;
        private float lastPower = -1f;
        private bool inputEnabled = true;

        /// <summary>The runtime clone of the tuning asset; the debug panel edits this, never the asset.</summary>
        public ShotTuning Tuning { get; private set; }
        public JuiceConfig Juice => juice;
        public GameEvents Events { get; private set; }
        public ShotBudget Budget { get; private set; }
        public RoundState State { get; private set; }
        public int ActiveDebrisSets => debris.ActiveSets;
        public LevelList Levels => levels;
        public BonusSetList BonusSets => bonusSets;
        /// <summary>The bonus set being played; null on the main path. LevelIndex is then the index within it.</summary>
        public BonusSet CurrentSet { get; private set; }
        public LevelDef Level { get; private set; }
        /// <summary>The player's level index; it can run past the list, which wraps (LevelList.At).</summary>
        public int LevelIndex => levelIndex;
        /// <summary>Off behind the home and pause screens; ANDed into the grab check. Turning it off drops a held pull.</summary>
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                inputEnabled = value;
                if (!value) gesture?.Cancel();
            }
        }
        public bool IsHoldingPull => gesture.IsHolding;
        /// <summary>No ball in flight and nothing on the desk moving.</summary>
        public bool IsDeskQuiet => !pool.AnyActive && !spawner.AnyMoving();

        /// <summary>Won or Lost, once per round end; the app shows the result panel.</summary>
        public event Action<RoundState> RoundFinished;
        /// <summary>A level's props and room are in place (every LoadLevel, including Next and Retry).</summary>
        public event Action LevelLoaded;

        /// <summary>A main-path level (index wraps after the last room).</summary>
        public void LoadLevel(int index)
        {
            CurrentSet = null;
            Load(index, levels.At(index));
            hud.SetLevel(index + 1, Level.difficulty);
            LevelLoaded?.Invoke();
        }

        /// <summary>A bonus set's level: Next and Retry stay in the set (bonus sets spec, goal 5).</summary>
        public void LoadSetLevel(BonusSet set, int indexInSet)
        {
            CurrentSet = set;
            Load(indexInSet, set.At(indexInSet));
            hud.SetSetLevel(set.id, indexInSet + 1);
            LevelLoaded?.Invoke();
        }

        private void Load(int index, LevelDef level)
        {
            levelIndex = index;
            Level = level;
            roomPresenter.Apply(level.room);
            pool.DespawnAll();
            vfx.StopAll();
            gesture.Cancel();
            debris.Prewarm(catalog, level, Tuning);
            spawner.Load(level, catalog, Tuning, debris, Events);
            Budget.ResetAttempt(level.shots);
            judge.Reset();
            tally.Reset();
            State = RoundState.Playing;
            lastFireTime = float.NegativeInfinity;
            hud.SetShots(Budget.Remaining);
            catReactions.ResetRound();
        }

        /// <summary>Same path as a real release.</summary>
        /// <summary>Tests: a bonus-set list without building the real one.</summary>
        public void SetBonusSetsForTest(BonusSetList sets) => bonusSets = sets;

        public void FireForTest(Vector2 pull) => OnReleased(SlingshotMath.Compute(pull, Tuning));

        /// <summary>A finger grabs the pouch and holds this pull (screen-height units), as SlingshotInput would.</summary>
        public void HoldForTest(Vector2 pull)
        {
            const float screenHeight = 1000f;
            Vector2 grab = cam.WorldToScreenPoint(pouch.position);
            if (gesture.TryBegin(TestTouchId, grab, grab, screenHeight, CanGrab()))
                gesture.Move(TestTouchId, grab + pull * screenHeight);
        }

        /// <summary>The test finger lifts, through the same path as a real lift.</summary>
        public void ReleaseHoldForTest() => OnReleased(gesture.End(TestTouchId, false));

        public void Next() => Reload(levelIndex + 1);

        public void Retry() => Reload(levelIndex);

        private void Reload(int index)
        {
            if (CurrentSet != null) LoadSetLevel(CurrentSet, index);
            else LoadLevel(index);
        }

        /// <summary>
        /// Shows that cat wearing that hat (null: bare). A different cat starts at rest, whatever the last was doing.
        /// </summary>
        public void DressCat(string catSkin, GameObject hatPrefab)
        {
            string before = catRoster.CurrentName;
            wardrobe.Apply(catSkin, hatPrefab);
            if (catRoster.CurrentName != before) catReactions.UseAnimator(catRoster.CurrentAnimator);
        }

        public void Continue()
        {
            if (State != RoundState.Lost || !Budget.TryContinue(Tuning.continueShots)) return;
            judge.Reset();
            tally.Reset();
            State = RoundState.Playing;
            hud.SetShots(Budget.Remaining);
        }

        private void Awake()
        {
            Tuning = tuningAsset.Clone();
            Physics.gravity = new Vector3(0f, Tuning.gravityY, 0f);
            Application.targetFrameRate = TargetFrameRate;

            Events = new GameEvents();
            Budget = new ShotBudget(0);
            judge = new RoundJudge(Tuning.settleHoldSeconds, Tuning.settleMaxWaitSeconds);
            tally = new ShotTally(Tuning.settleHoldSeconds, Tuning.settleMaxWaitSeconds);
            gesture = new SlingshotGesture(Tuning);

            input.Bind(gesture, CanGrab, pouch, cam);
            input.Released += OnReleased;
            view.Bind(gesture, Tuning);
            spawner.TargetCleared += Events.RaiseTargetCleared;
            spawner.TargetCleared += OnTargetCleared;
            shotFeedback.Bind(Events, juice, sfx);
            impactFeedback.Bind(Events, juice, sfx, shake);
            comboFeedback.Bind(Events, juice, slowMo, catReactions);
            propFeedback.Bind(Events, juice, propFeel, sfx, vfx, comboFeedback);
            winFeedback.Bind(Events, vfx, confetti, confettiAnchor);
            wardrobe = catRoster.GetComponent<CatWardrobe>();
            catReactions.Bind(Events, catRoster.Show(catRoster.Current), juice);
        }

        private void OnDestroy()
        {
            input.Released -= OnReleased;
            spawner.TargetCleared -= Events.RaiseTargetCleared;
            spawner.TargetCleared -= OnTargetCleared;
            if (Tuning != null) Destroy(Tuning);
        }

        private void Update()
        {
            RaisePullChanges();
            if (State != RoundState.Playing) return;

            State = judge.Evaluate(Time.time, spawner.TargetsRemaining, Budget.Remaining, pool.AnyActive, spawner.AnyMoving());
            if (State == RoundState.Playing)
            {
                if (tally.TryResolve(Time.time, pool.AnyActive, spawner.AnyMoving(), out int cleared))
                    Events.RaiseShotResolved(cleared);
                return;
            }

            tally.Reset();
            gesture.Cancel();
            Events.RaiseRoundEnded(State);
            if (State == RoundState.Won) spawner.PopRemaining();
            RoundFinished?.Invoke(State);
        }

        private void OnTargetCleared(int remaining) => tally.TargetCleared();

        private bool CanGrab() =>
            InputEnabled && State == RoundState.Playing && Budget.Remaining > 0 && Time.time - lastFireTime >= Tuning.reloadSeconds;

        private void RaisePullChanges()
        {
            float power = gesture.Power01;
            if (Mathf.Approximately(power, lastPower)) return;
            lastPower = power;
            Events.RaisePullChanged(power);
        }

        private void OnReleased(LaunchResult result)
        {
            if (!result.Fired || State != RoundState.Playing || !Budget.TryConsume()) return;
            lastFireTime = Time.time;
            pool.Get().Launch(pouch.position, result.Velocity, Tuning, Events);
            tally.Fired();
            Events.RaiseFired(result.Velocity);
            hud.SetShots(Budget.Remaining);
        }
    }
}
