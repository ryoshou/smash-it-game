using Game.Core;
using Game.Editor;
using Game.Juice;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Rooms 6–8 spec §4: the Garden, Game Night and Haunted Hall kinds — their sizes, breaks and feel.</summary>
    public sealed class RoomKindsCatalogTests
    {
        private static readonly PropKind[] RoomKinds =
        {
            PropKind.Pie, PropKind.Baguette, PropKind.WaffleStack, PropKind.WineBottle, PropKind.Thermos,
            PropKind.PicnicBasket, PropKind.Bread, PropKind.Muffin, PropKind.Die, PropKind.Meeple, PropKind.Pawn,
            PropKind.Domino, PropKind.BoardHouse, PropKind.Pumpkin, PropKind.JackOLantern, PropKind.Skull,
            PropKind.SkullCandle, PropKind.CandleTrio, PropKind.Lantern,
        };

        private PropCatalog catalog;
        private PropFeelLibrary library;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            library = AssetDatabase.LoadAssetAtPath<PropFeelLibrary>(VfxBuilder.LibraryPath);
        }

        /// <summary>True to the mug (0.35 = 10 cm, so 1 cm is 0.035); Game Night's pieces are party-size, one scale for all.
        /// "h" is the height, "w" the widest side across the top.</summary>
        [TestCase(PropKind.Pie, "w", 0.70f)]
        [TestCase(PropKind.Baguette, "w", 0.90f)]
        [TestCase(PropKind.WaffleStack, "w", 0.40f)]
        [TestCase(PropKind.WineBottle, "h", 1.00f)]
        [TestCase(PropKind.Thermos, "h", 0.85f)]
        [TestCase(PropKind.PicnicBasket, "w", 0.90f)]
        [TestCase(PropKind.Bread, "w", 0.70f)]
        [TestCase(PropKind.Muffin, "h", 0.25f)]
        [TestCase(PropKind.Die, "w", 0.18f)]
        [TestCase(PropKind.Meeple, "h", 0.30f)]
        [TestCase(PropKind.Pawn, "h", 0.29f)]
        [TestCase(PropKind.Domino, "h", 0.48f)]
        [TestCase(PropKind.BoardHouse, "h", 0.24f)]
        [TestCase(PropKind.Pumpkin, "w", 0.40f)]
        [TestCase(PropKind.JackOLantern, "w", 0.70f)]
        [TestCase(PropKind.Skull, "w", 0.45f)]
        [TestCase(PropKind.SkullCandle, "h", 0.55f)]
        [TestCase(PropKind.CandleTrio, "h", 0.70f)]
        [TestCase(PropKind.Lantern, "h", 0.70f)]
        public void RoomKind_IsTrueToSize(PropKind kind, string axis, float target)
        {
            var size = catalog.Get(kind).size;
            float measured = axis == "h" ? size.y : Mathf.Max(size.x, size.z);

            Assert.AreEqual(target, measured, target * 0.1f, $"{kind} {axis}");
        }

        /// <summary>A domino stands on end, thin side to the player, so a hit topples it into the next one.</summary>
        [Test]
        public void Domino_StandsOnEnd_FacingThePlayer()
        {
            var size = catalog.Get(PropKind.Domino).size;

            Assert.Greater(size.y, size.x, "taller than wide");
            Assert.Greater(size.x, size.z, "wider than deep");
        }

        /// <summary>The glass and the pumpkins (honest-stacks spec §3) shatter; soft food splats; everything else pops whole.</summary>
        [Test]
        public void OnlyTheGlassShatters()
        {
            foreach (var kind in RoomKinds)
            {
                var expected = kind == PropKind.WineBottle || kind == PropKind.Lantern
                    || kind == PropKind.Pumpkin || kind == PropKind.JackOLantern ? BreakMode.Shatter
                    : catalog.Get(kind).propMaterial == PropMaterial.SoftFood ? BreakMode.Splash : BreakMode.Pop;
                Assert.AreEqual(expected, catalog.Get(kind).breakMode, kind.ToString());
                Assert.Greater(catalog.Get(kind).mass, 0f, kind.ToString());
            }
        }

        /// <summary>Like the M4 and Kitchen kinds, each sounds like itself and breaks with its own effect.</summary>
        [Test]
        public void EachKind_HasItsOwnSoundsAndEffect()
        {
            foreach (var kind in RoomKinds)
            {
                Assert.IsTrue(library.TryGet(kind, out var mine), $"{kind} has no feel");
                Assert.IsNotNull(mine.hit, $"{kind} hit");
                Assert.IsNotNull(mine.breakSound, $"{kind} break");
                Assert.IsNotNull(mine.breakVfx, $"{kind} effect");
                foreach (var other in library.feels)
                {
                    if (other.kind == kind) continue;
                    Assert.AreNotSame(mine.hit, other.hit, $"{kind} hit is shared with {other.kind}");
                    Assert.AreNotSame(mine.breakSound, other.breakSound, $"{kind} break is shared with {other.kind}");
                    Assert.AreNotSame(mine.breakVfx, other.breakVfx, $"{kind} effect is shared with {other.kind}");
                }
            }
        }

        /// <summary>Every kind stays inside the per-prop art budget (ArtCheck: 1,500 triangles).</summary>
        [Test]
        public void EachKind_IsWithinTheTriangleBudget()
        {
            foreach (var kind in RoomKinds)
                foreach (var variant in catalog.Get(kind).variants)
                {
                    int triangles = 0;
                    foreach (var filter in variant.prefab.GetComponentsInChildren<MeshFilter>(true))
                        triangles += filter.sharedMesh.triangles.Length / 3;
                    Assert.LessOrEqual(triangles, 1500, $"{kind} {variant.prefab.name}");
                }
        }
    }
}
