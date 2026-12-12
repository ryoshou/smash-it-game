using System.Collections;
using Game.Levels;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §2: breakable props break where a hard enough hit lands, not only on the floor.</summary>
    public sealed class ImpactBreakPlayTests
    {
        private const string CatalogPath = "Assets/_Game/Config/PropCatalog.asset";
        private const float DeskTop = 1f;

        private GameBootstrap bootstrap;
        private LevelSpawner spawner;
        private DebrisPool debris;
        private BallPool balls;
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
            balls = Object.FindAnyObjectByType<BallPool>();
            catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(CatalogPath);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (level != null) Object.Destroy(level);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Tomato_DroppedOntoAPlate_FromHalfAMetre_Breaks()
        {
            Load(At(PropKind.Plate, 0f, 0f, 0f), At(PropKind.Tomato, 0.6f, 0f, 0f));
            var plate = spawner.Spawned[0];
            var tomato = spawner.Spawned[1];
            Teleport(tomato, new Vector3(0f, DeskTop + catalog.Get(PropKind.Plate).size.y + 0.5f, 0f));

            yield return WaitSeconds(1f);

            Assert.IsTrue(tomato.IsBroken, "the tomato should splat on the plate");
            Assert.IsFalse(plate.IsBroken, "a falling tomato is too soft to break the plate");
        }

        [UnityTest]
        public IEnumerator ToyBlock_DroppedTheSameWay_StaysWhole()
        {
            Load(At(PropKind.Plate, 0f, 0f, 0f), At(PropKind.ToyBlock, 0.6f, 0f, 0f));
            var block = spawner.Spawned[1];
            Teleport(block, new Vector3(0f, DeskTop + catalog.Get(PropKind.Plate).size.y + 0.5f, 0f));

            yield return WaitSeconds(1f);

            Assert.IsFalse(block.IsBroken);
        }

        [UnityTest]
        public IEnumerator Mug_HitByAFullPowerBall_StaysWhole()
        {
            Load(At(PropKind.Mug, 0f, 0f, -0.3f));
            var mug = spawner.Spawned[0];

            yield return FireAt(mug);

            Assert.IsFalse(mug.IsBroken, $"china needs a fall, not just the yarn ball");
        }

        [UnityTest]
        public IEnumerator WineGlass_HitByAFullPowerBall_Breaks()
        {
            Load(At(PropKind.WineGlass, 0f, 0f, -0.3f));
            var glass = spawner.Spawned[0];

            yield return FireAt(glass);

            Assert.IsTrue(glass.IsBroken);
        }

        [UnityTest]
        public IEnumerator TargetBreakingOnTheDesk_CountsOnce()
        {
            Load(At(PropKind.WineGlass, 0f, 0f, -0.3f), At(PropKind.WineGlass, 0.8f, 0f, -0.3f));
            Assert.AreEqual(2, spawner.TargetsRemaining);

            yield return FireAt(spawner.Spawned[0]);
            yield return WaitSeconds(1.5f);

            Assert.AreEqual(1, spawner.TargetsRemaining);
        }

        [UnityTest]
        public IEnumerator StackedLevel_LeftAlone_TwoSeconds_NothingBreaks()
        {
            float plate = catalog.Get(PropKind.DinnerPlate).size.y;
            float book = catalog.Get(PropKind.Book).size.y;
            // True-to-size props (a dinner plate is 0.8 m wide), spaced so none overlaps another at spawn.
            Load(At(PropKind.DinnerPlate, -0.5f, 0f, 0f), At(PropKind.DinnerPlate, -0.5f, plate, 0f),
                At(PropKind.Cheese, -0.5f, 2f * plate, 0f), At(PropKind.Book, 0.5f, 0f, 0f),
                At(PropKind.Cupcake, 0.5f, book, 0f), At(PropKind.WineGlass, 0.5f, 0f, -0.5f),
                At(PropKind.Tomato, 0f, 0f, -0.55f), At(PropKind.Egg, 0f, 0f, 0.5f));

            yield return WaitSeconds(2f);

            foreach (var prop in spawner.Spawned)
                Assert.IsFalse(prop.IsBroken, $"{prop.Kind} broke with nothing touching it");
        }

        [UnityTest]
        public IEnumerator WineGlass_HitByAFlyingShard_StaysWhole()
        {
            Load(At(PropKind.WineGlass, 0f, 0f, -0.3f));
            var glass = spawner.Spawned[0];
            var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.transform.localScale = Vector3.one * 0.04f;
            var target = glass.Body.worldCenterOfMass;
            shard.transform.position = new Vector3(target.x, target.y, target.z - 0.3f);
            var body = shard.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.useGravity = false;
            body.linearVelocity = Vector3.forward * 8f;

            yield return WaitSeconds(0.1f);
            Object.Destroy(shard);

            Assert.IsFalse(glass.IsBroken, "a shard is too light to break a glass, however fast it flies");
        }

        /// <summary>A full-power ball straight at the prop from 0.3 m, then 0.1 s: long enough to hit, too short to reach a desk edge.</summary>
        private IEnumerator FireAt(DeskObject prop)
        {
            var target = prop.Body.worldCenterOfMass;
            var origin = new Vector3(target.x, target.y, target.z - 0.3f);
            var ball = balls.Get();
            ball.Launch(origin, Vector3.forward * bootstrap.Tuning.maxSpeed, bootstrap.Tuning, bootstrap.Events);
            yield return WaitSeconds(0.1f);
        }

        private static PropPlacement At(PropKind kind, float x, float y, float z) =>
            new PropPlacement { kind = kind, basePosition = new Vector3(x, y, z), isTarget = true };

        private void Load(params PropPlacement[] props)
        {
            level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "ImpactBreak";
            level.props = props;
            debris.Prewarm(catalog, level, bootstrap.Tuning);
            spawner.Load(level, catalog, bootstrap.Tuning, debris, bootstrap.Events);
        }

        private static void Teleport(DeskObject prop, Vector3 position)
        {
            prop.transform.position = position;
            prop.Body.position = position;
            prop.Body.linearVelocity = Vector3.zero;
            prop.Body.angularVelocity = Vector3.zero;
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }
    }
}
