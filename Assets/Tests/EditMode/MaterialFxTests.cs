using Game.Core;
using Game.Editor;
using Game.Juice;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §3: every material reacts its own way to hits and breaks.</summary>
    public sealed class MaterialFxTests
    {
        private const string ChunksName = "Chunks";

        private static PropFeelLibrary Library() =>
            AssetDatabase.LoadAssetAtPath<PropFeelLibrary>(VfxBuilder.LibraryPath)
            ?? throw new AssertionException($"no feel library at {VfxBuilder.LibraryPath}");

        private static PropCatalog Catalog() => AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);

        /// <summary>Hard things chip, dent, scrape or tick when hit hard; food reacts only when it breaks.</summary>
        [TestCase(PropMaterial.Ceramic)] [TestCase(PropMaterial.Glass)] [TestCase(PropMaterial.Paper)]
        [TestCase(PropMaterial.Toy)] [TestCase(PropMaterial.Wood)] [TestCase(PropMaterial.Metal)]
        public void HardMaterial_HasAHitReaction(PropMaterial material)
        {
            Assert.IsTrue(Library().TryGetMaterial(material, out var feel), material.ToString());
            Assert.IsNotNull(feel.hitVfx, material.ToString());
            Assert.Greater(feel.minSpeed, 0f);
        }

        [Test]
        public void SoftFood_BreaksIntoASplatWithAStain()
        {
            foreach (var spec in Catalog().specs)
            {
                if (spec.propMaterial != PropMaterial.SoftFood || spec.breakMode != BreakMode.Splash) continue;
                Assert.IsTrue(Library().TryGet(spec.kind, out var feel), spec.kind.ToString());
                Assert.IsNotNull(feel.breakVfx.transform.Find(PropFeedback.SplatName), $"{spec.kind} leaves no stain");
            }
        }

        /// <summary>Soft food that comes apart into its layers (burger, sandwich) throws crumbs and chunks, no juice stain.</summary>
        [Test]
        public void LayeredFood_BreaksIntoCrumbsAndChunksWithoutAStain([Values(PropKind.Burger, PropKind.Sandwich)] PropKind kind)
        {
            Assert.IsTrue(Library().TryGet(kind, out var feel));
            Assert.IsNotNull(feel.breakVfx.transform.Find(ChunksName), $"the {kind} throws no chunks");
            Assert.IsNull(feel.breakVfx.transform.Find(PropFeedback.SplatName), $"the {kind} should leave no juice stain");
        }

        [Test]
        public void FirmFood_BreaksIntoCrumbsAndChunks()
        {
            foreach (var spec in Catalog().specs)
            {
                if (spec.propMaterial != PropMaterial.FirmFood) continue;
                Assert.IsTrue(Library().TryGet(spec.kind, out var feel), spec.kind.ToString());
                Assert.IsNotNull(feel.breakVfx.transform.Find(ChunksName), $"{spec.kind} throws no chunks");
            }
        }

        [TestCase(PropKind.Pumpkin)]
        [TestCase(PropKind.JackOLantern)]
        public void Pumpkins_SplitIntoPieces(PropKind kind)
        {
            var spec = Catalog().Get(kind);
            Assert.AreEqual(BreakMode.Shatter, spec.breakMode);
            foreach (var variant in spec.variants)
                Assert.IsNotNull(variant.brokenPrefab, $"{kind} {variant.prefab.name} has no pieces");
        }
    }
}
