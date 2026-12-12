using System.Collections;
using Game.Core;
using Game.Juice;
using Game.Levels;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §4: breaks that follow each other in a shot form a chain; four earns a short slow-motion.</summary>
    public sealed class ComboPlayTests
    {
        private const string CatalogPath = "Assets/_Game/Config/PropCatalog.asset";
        private const float DropFrom = 1.9f; // the glass base falls ~0.6 m: lands at ~3.5 m/s, over glass's break speed

        private GameBootstrap bootstrap;
        private LevelSpawner spawner;
        private DebrisPool debris;
        private ComboFeedback combo;
        private SlowMo slowMo;
        private PropCatalog catalog;
        private LevelDef level;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            spawner = Object.FindAnyObjectByType<LevelSpawner>();
            debris = Object.FindAnyObjectByType<DebrisPool>();
            combo = Object.FindAnyObjectByType<ComboFeedback>();
            slowMo = Object.FindAnyObjectByType<SlowMo>();
            Assert.IsNotNull(combo, "scene has no ComboFeedback");
            Assert.IsNotNull(slowMo, "scene has no SlowMo");
            catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(CatalogPath);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (level != null) Object.Destroy(level);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ToppledStackOfThree_ShowsAChainOfThree()
        {
            var glasses = LoadGlasses(3);
            StartShot();
            for (int i = 0; i < glasses.Length; i++)
                Teleport(glasses[i], new Vector3(glasses[i].Body.position.x, DropFrom + 0.05f * i, 0f));

            yield return WaitRealSeconds(1.5f);

            foreach (var glass in glasses) Assert.IsTrue(glass.IsBroken, "every dropped glass breaks");
            Assert.AreEqual(3, combo.Longest);
        }

        [UnityTest]
        public IEnumerator RoundEndPops_DoNotChain()
        {
            var glasses = LoadGlasses(3);
            bootstrap.Events.RaiseFired(Vector3.forward);
            bootstrap.Events.RaiseShotResolved(0);
            spawner.PopRemaining();

            yield return WaitRealSeconds(0.5f);

            Assert.AreEqual(0, combo.Longest);
        }

        [UnityTest]
        public IEnumerator PauseDuringSlowMo_StaysPaused_AndResumesAtFullSpeed()
        {
            slowMo.Play(0.4f, 0.5f);
            Assert.AreEqual(0.5f, Time.timeScale, 1e-4f);
            Time.timeScale = 0f; // the pause panel stops time

            yield return WaitRealSeconds(0.7f);
            Assert.AreEqual(0f, Time.timeScale, "slow-motion ending must not unpause");
            Assert.IsFalse(slowMo.IsActive);

            Time.timeScale = 1f; // resume
            yield return WaitRealSeconds(0.2f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartDuringSlowMo_LeavesTimeAtOne()
        {
            slowMo.Play(0.4f, 0.5f);
            bootstrap.LoadLevel(0);

            yield return WaitRealSeconds(0.7f);

            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(slowMo.IsActive);
        }

        private DeskObject[] LoadGlasses(int count)
        {
            level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "Combo";
            level.props = new PropPlacement[count];
            for (int i = 0; i < count; i++)
                level.props[i] = new PropPlacement { kind = PropKind.WineGlass, basePosition = new Vector3(-0.6f + 0.6f * i, 0f, 0f), isTarget = true };
            debris.Prewarm(catalog, level, bootstrap.Tuning);
            spawner.Load(level, catalog, bootstrap.Tuning, debris, bootstrap.Events);
            var props = new DeskObject[count];
            for (int i = 0; i < count; i++) props[i] = spawner.Spawned[i];
            return props;
        }

        /// <summary>A shot in play: the fired event and a ball in the air off to the side, so the shot stays open.</summary>
        private void StartShot()
        {
            bootstrap.Events.RaiseFired(Vector3.forward);
            var ball = Object.FindAnyObjectByType<BallPool>().Get();
            ball.Launch(new Vector3(-1.6f, 1.2f, -1.2f), Vector3.up * 4f, bootstrap.Tuning, bootstrap.Events);
        }

        private static void Teleport(DeskObject prop, Vector3 position)
        {
            prop.transform.position = position;
            prop.Body.position = position;
            prop.Body.linearVelocity = Vector3.zero;
            prop.Body.angularVelocity = Vector3.zero;
        }

        private static IEnumerator WaitRealSeconds(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
        }
    }
}
