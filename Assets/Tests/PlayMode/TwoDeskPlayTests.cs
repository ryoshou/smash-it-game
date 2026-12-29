using System.Collections;
using Game.Core;
using Game.Levels;
using Game.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Levels with the raised back desk: props spawn on it, rest there, and are cleared once they reach the floor.</summary>
    public sealed class TwoDeskPlayTests
    {
        private const float StayPutMetres = 0.01f;
        private const float BackEdgeZ = 0.75f; // the main desk's back edge: the prop starts half over the gap
        private const float PushSpeed = 0.5f;
        private const float OutermostX = 0.93f; // no level stands a prop further out
        private static readonly PropKind[] PushedBack =
        {
            PropKind.Book, PropKind.Mug, PropKind.CactusPot, PropKind.DeskLamp, PropKind.MilkBottle, PropKind.Candle,
            PropKind.DinnerPlate, PropKind.Bowl, PropKind.Teapot, PropKind.WineGlass, PropKind.KetchupBottle,
            PropKind.Burger, PropKind.Croissant, PropKind.Sandwich, PropKind.GameController,
        };

        private GameBootstrap bootstrap;
        private LevelSpawner spawner;
        private LevelList list;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            spawner = Object.FindAnyObjectByType<LevelSpawner>();
            list = ScriptableObject.CreateInstance<LevelList>();
            list.levels = new[] { TwoDeskLevel(), OneDeskLevel() };
            var so = new UnityEditor.SerializedObject(bootstrap);
            so.FindProperty("levels").objectReferenceValue = list;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var level in list.levels) Object.Destroy(level);
            Object.Destroy(list);
        }

        private static LevelDef TwoDeskLevel()
        {
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "two-desk";
            level.hasBackDesk = true;
            level.props = new[]
            {
                new PropPlacement { kind = PropKind.Keycap1u, basePosition = new Vector3(-0.3f, 0f, 0f), isTarget = true, desk = 1 },
                new PropPlacement { kind = PropKind.Mug, basePosition = new Vector3(0.3f, 0f, 0f), isTarget = true, desk = 1 },
                new PropPlacement { kind = PropKind.Keycap1u, basePosition = Vector3.zero, isTarget = true },
            };
            return level;
        }

        private static LevelDef OneDeskLevel()
        {
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "one-desk";
            level.props = new[] { new PropPlacement { kind = PropKind.Mug, isTarget = true } };
            return level;
        }

        private static GameObject BackDesk() => GameObject.Find("Back Desk");

        [UnityTest]
        public IEnumerator BackDeskProps_SpawnOnTheBackDesk_AndStayPut()
        {
            bootstrap.LoadLevel(0);
            yield return new WaitForFixedUpdate();
            var start = new Vector3[spawner.Spawned.Count];
            for (int i = 0; i < start.Length; i++) start[i] = spawner.Spawned[i].Body.position;

            yield return new WaitForSeconds(2f);

            Assert.Greater(start[0].y, LevelSpawner.BackDeskTop.y, "back-desk keycap should stand on the back desk");
            Assert.Less(start[2].y, LevelSpawner.BackDeskTop.y, "main-desk keycap should stand on the main desk");
            for (int i = 0; i < start.Length; i++)
                Assert.Less(Vector3.Distance(start[i], spawner.Spawned[i].Body.position), StayPutMetres, spawner.Spawned[i].Kind.ToString());
            Assert.AreEqual(3, spawner.TargetsRemaining);
        }

        [UnityTest]
        public IEnumerator BackDesk_HiddenWhenLevelHasNone()
        {
            bootstrap.LoadLevel(0);
            yield return null;
            Assert.IsNotNull(BackDesk(), "back desk should show on a two-desk level");

            bootstrap.LoadLevel(1);
            yield return null;

            Assert.IsNull(BackDesk(), "back desk should hide on a one-desk level");
        }

        [UnityTest]
        public IEnumerator PropKnockedOffBackOfBackDesk_IsCleared()
        {
            bootstrap.LoadLevel(0);
            yield return new WaitForFixedUpdate();
            var mug = spawner.Spawned[1].Body;

            mug.position = LevelSpawner.BackDeskTop + new Vector3(0.3f, 0.1f, 0.5f); // behind the back desk's rear edge
            yield return new WaitForSeconds(2f);

            Assert.IsTrue(spawner.Spawned[1].IsCleared);
            Assert.AreEqual(2, spawner.TargetsRemaining);
        }

        /// <summary>
        /// The owner's call: nothing may stay stuck between the desks. A prop pushed off the main desk's back edge used to
        /// lean against the back desk's top and never clear.
        /// </summary>
        [UnityTest]
        public IEnumerator PropPushedOffTheBackEdge_NeverStaysStuckBetweenTheDesks([ValueSource(nameof(PushedBack))] PropKind kind,
            [Values(-0.3f, 0f, 0.3f)] float x)
        {
            var level = SingleProp(kind, new Vector3(x, 0f, BackEdgeZ), true);
            list.levels = new[] { list.levels[0], list.levels[1], level };
            bootstrap.LoadLevel(2);
            yield return new WaitForFixedUpdate();
            var prop = spawner.Spawned[0];

            prop.Body.linearVelocity = new Vector3(0f, 0f, PushSpeed);
            yield return new WaitForSeconds(4f);

            // Either it fell and cleared, or it never went over and still stands on the main desk.
            Assert.IsTrue(prop.IsCleared || prop.Body.position.z <= BackEdgeZ, $"{kind} is stuck between the desks at {prop.Body.position}");
        }

        /// <summary>
        /// The same call for the desk's sides: a tall prop tipped off the edge used to lean between the desk and the room's
        /// wall, never clear, and lose the round. Poses are where the playtest bot's lost rounds left them.
        /// </summary>
        [UnityTest]
        public IEnumerator PropLeaningBetweenTheDeskAndTheWall_FallsAndClears(
            [Values(PropKind.WineBottle, PropKind.Thermos, PropKind.KetchupBottle, PropKind.Bread)] PropKind kind,
            [Values(-1f, 1f)] float side)
        {
            var level = SingleProp(kind, Vector3.zero, false);
            list.levels = new[] { list.levels[0], list.levels[1], level };
            bootstrap.LoadLevel(2);
            yield return new WaitForFixedUpdate();
            var prop = spawner.Spawned[0];

            LeanOnTheWall(prop, side);
            yield return new WaitForSeconds(4f);

            Assert.IsTrue(prop.IsCleared, $"{kind} is stuck beside the desk at {prop.Body.position}");
        }

        /// <summary>The round must wait for the drop: it is judged after the same 0.6 s of quiet that frees the prop.</summary>
        [UnityTest]
        public IEnumerator LastTargetLeaningOnTheWall_NoShotsLeft_WinsInsteadOfLosing(
            [Values(PropKind.WineBottle, PropKind.Thermos, PropKind.KetchupBottle)] PropKind kind, [Values(-1f, 1f)] float side)
        {
            var level = SingleProp(kind, Vector3.zero, false);
            list.levels = new[] { list.levels[0], list.levels[1], level };
            bootstrap.LoadLevel(2);
            yield return new WaitForFixedUpdate();
            LeanOnTheWall(spawner.Spawned[0], side);
            bootstrap.Budget.ResetAttempt(0);

            float deadline = Time.time + 10f;
            while (bootstrap.State == RoundState.Playing && Time.time < deadline) yield return null;

            Assert.AreEqual(RoundState.Won, bootstrap.State);
        }

        /// <summary>Foot on the desk's edge, head on the wall.</summary>
        private static void LeanOnTheWall(DeskObject prop, float side)
        {
            prop.Body.position = new Vector3(side * 1.27f, 1.35f, 0.1f);
            prop.Body.rotation = Quaternion.Euler(0f, 0f, side * -50f);
        }

        [UnityTest]
        public IEnumerator PropStandingAtTheDesksSideEdge_IsLeftAlone()
        {
            var level = SingleProp(PropKind.Mug, new Vector3(OutermostX, 0f, 0f), false);
            list.levels = new[] { list.levels[0], list.levels[1], level };
            bootstrap.LoadLevel(2);
            yield return new WaitForSeconds(2f);

            Assert.IsFalse(spawner.Spawned[0].IsCleared);
            Assert.Greater(spawner.Spawned[0].Body.position.y, LevelSpawner.DeskTopY);
        }

        private static LevelDef SingleProp(PropKind kind, Vector3 basePosition, bool hasBackDesk)
        {
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "R1_L01";  // an id the star table knows, so a win here finds its thresholds
            level.hasBackDesk = hasBackDesk;
            level.props = new[] { new PropPlacement { kind = kind, basePosition = basePosition, isTarget = true } };
            return level;
        }

        [UnityTest]
        public IEnumerator PropFallingOntoMainDesk_IsNotCleared()
        {
            bootstrap.LoadLevel(0);
            yield return new WaitForFixedUpdate();
            var mug = spawner.Spawned[1].Body;

            mug.position = new Vector3(0.3f, LevelSpawner.DeskTopY + 0.2f, 0.4f);
            yield return new WaitForSeconds(2f);

            Assert.IsFalse(spawner.Spawned[1].IsCleared);
        }
    }
}
