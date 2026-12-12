using Game.Core;
using Game.Editor;
using Game.Juice;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Rooms 9–12 spec §4: the Diner, Bakery, Toy Room and Farmers' Market kinds — sizes, breaks and feel.</summary>
    public sealed class MoreKindsCatalogTests
    {
        private static readonly PropKind[] MoreKinds =
        {
            PropKind.Mustard, PropKind.SpiceJar, PropKind.SoupBowl, PropKind.StockPot, PropKind.MenuCard, PropKind.DinerMeal,
            PropKind.Macaron, PropKind.CreamPuff, PropKind.Egg, PropKind.CookieTin, PropKind.FlourSack, PropKind.MixingBowl,
            PropKind.CinnamonRoll, PropKind.ToyBlock, PropKind.GemDie, PropKind.Pillow, PropKind.Parcel, PropKind.Crate,
            PropKind.Carrot, PropKind.Onion, PropKind.Potato, PropKind.Lettuce, PropKind.Grapes, PropKind.Cooler,
        };

        private PropCatalog catalog;
        private PropFeelLibrary library;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            library = AssetDatabase.LoadAssetAtPath<PropFeelLibrary>(VfxBuilder.LibraryPath);
        }

        /// <summary>Appended after the Haunted Hall's last kind, so saved levels keep their numbers.</summary>
        [Test]
        public void MoreKinds_AreAppendedAfterTheLantern()
        {
            Assert.AreEqual((int)PropKind.Lantern + 1, (int)PropKind.Mustard);
            Assert.AreEqual((int)PropKind.Lantern + MoreKinds.Length, (int)PropKind.Cooler);
        }

        /// <summary>True to the mug (0.35 = 10 cm); toys at toy size. "h" is the height, "w" the widest side across.</summary>
        [TestCase(PropKind.Mustard, "h", 0.60f)]
        [TestCase(PropKind.SpiceJar, "h", 0.30f)]
        [TestCase(PropKind.SoupBowl, "w", 0.45f)]
        [TestCase(PropKind.StockPot, "w", 0.70f)]
        [TestCase(PropKind.MenuCard, "h", 0.50f)]
        [TestCase(PropKind.DinerMeal, "w", 0.60f)]
        [TestCase(PropKind.Macaron, "w", 0.18f)]
        [TestCase(PropKind.CreamPuff, "w", 0.24f)]
        [TestCase(PropKind.Egg, "h", 0.20f)]
        [TestCase(PropKind.CookieTin, "w", 0.40f)]
        [TestCase(PropKind.FlourSack, "h", 0.55f)]
        [TestCase(PropKind.MixingBowl, "w", 0.55f)]
        [TestCase(PropKind.CinnamonRoll, "w", 0.25f)]
        [TestCase(PropKind.ToyBlock, "h", 0.25f)]
        [TestCase(PropKind.GemDie, "h", 0.20f)]
        [TestCase(PropKind.Pillow, "w", 0.52f)]
        [TestCase(PropKind.Parcel, "w", 0.45f)]
        [TestCase(PropKind.Crate, "w", 0.50f)]
        [TestCase(PropKind.Carrot, "h", 0.50f)]
        [TestCase(PropKind.Onion, "w", 0.26f)]
        [TestCase(PropKind.Potato, "w", 0.23f)]
        [TestCase(PropKind.Lettuce, "w", 0.44f)]
        [TestCase(PropKind.Grapes, "w", 0.43f)]
        [TestCase(PropKind.Cooler, "w", 0.65f)]
        public void MoreKind_IsTrueToSize(PropKind kind, string axis, float target)
        {
            var size = catalog.Get(kind).size;
            float measured = axis == "h" ? size.y : Mathf.Max(size.x, size.z);

            Assert.AreEqual(target, measured, target * 0.1f, $"{kind} {axis}");
        }

        /// <summary>All of them pop whole (spec §4: no new chunk sets).</summary>
        [Test]
        public void MoreKinds_AllPop()
        {
            foreach (var kind in MoreKinds)
            {
                var expected = catalog.Get(kind).propMaterial == PropMaterial.SoftFood ? BreakMode.Splash : BreakMode.Pop;
                Assert.AreEqual(expected, catalog.Get(kind).breakMode, kind.ToString());
                Assert.Greater(catalog.Get(kind).mass, 0f, kind.ToString());
            }
        }

        /// <summary>Each sounds like itself and breaks with its own effect, shared with no other kind.</summary>
        [Test]
        public void EachKind_HasItsOwnSoundsAndEffect()
        {
            foreach (var kind in MoreKinds)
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

        [Test]
        public void EachKind_IsWithinTheTriangleBudget()
        {
            foreach (var kind in MoreKinds)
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
