using Game.Core;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §1–2: which props have a flat top to rest things on, and what each is made of.</summary>
    public sealed class PropMaterialCatalogTests
    {
        private static PropCatalog Catalog() =>
            AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath)
            ?? throw new AssertionException($"no prop catalog at {PrototypeAssetBuilder.CatalogPath}");

        [TestCase(PropKind.Tomato, false)] [TestCase(PropKind.Apple, false)] [TestCase(PropKind.Onion, false)]
        [TestCase(PropKind.Potato, false)] [TestCase(PropKind.Lettuce, false)] [TestCase(PropKind.Grapes, false)]
        [TestCase(PropKind.Pumpkin, false)] [TestCase(PropKind.JackOLantern, false)] [TestCase(PropKind.Skull, false)]
        [TestCase(PropKind.CreamPuff, false)] [TestCase(PropKind.Egg, false)] [TestCase(PropKind.Muffin, false)]
        [TestCase(PropKind.Cupcake, false)] [TestCase(PropKind.Bread, false)] [TestCase(PropKind.Baguette, false)]
        [TestCase(PropKind.Croissant, false)] [TestCase(PropKind.GameController, false)] [TestCase(PropKind.Burger, false)]
        [TestCase(PropKind.Keycap1u, true)] [TestCase(PropKind.Book, true)] [TestCase(PropKind.Die, true)]
        [TestCase(PropKind.ToyBlock, true)] [TestCase(PropKind.Crate, true)] [TestCase(PropKind.Plate, true)]
        [TestCase(PropKind.Bowl, true)] [TestCase(PropKind.CookieTin, true)] [TestCase(PropKind.WaffleStack, true)]
        [TestCase(PropKind.Cheese, true)] [TestCase(PropKind.Donut, true)] [TestCase(PropKind.Macaron, true)]
        [TestCase(PropKind.SodaCan, true)] [TestCase(PropKind.Mug, true)] [TestCase(PropKind.Pillow, true)]
        public void Kind_HasFlatTop_AsTheSpecLists(PropKind kind, bool flat) =>
            Assert.AreEqual(flat, Catalog().Get(kind).hasFlatTop);

        [TestCase(PropKind.Mug, PropMaterial.Ceramic)] [TestCase(PropKind.WineGlass, PropMaterial.Glass)]
        [TestCase(PropKind.Tomato, PropMaterial.SoftFood)] [TestCase(PropKind.Cupcake, PropMaterial.SoftFood)]
        [TestCase(PropKind.CreamPuff, PropMaterial.SoftFood)] [TestCase(PropKind.Bread, PropMaterial.FirmFood)]
        [TestCase(PropKind.Pumpkin, PropMaterial.FirmFood)] [TestCase(PropKind.Book, PropMaterial.Paper)]
        [TestCase(PropKind.MenuCard, PropMaterial.Paper)] [TestCase(PropKind.Keycap1u, PropMaterial.Toy)]
        [TestCase(PropKind.ToyBlock, PropMaterial.Wood)] [TestCase(PropKind.Crate, PropMaterial.Wood)]
        [TestCase(PropKind.SodaCan, PropMaterial.Metal)] [TestCase(PropKind.StockPot, PropMaterial.Metal)]
        public void Kind_HasMaterial(PropKind kind, PropMaterial material) =>
            Assert.AreEqual(material, Catalog().Get(kind).propMaterial);
    }
}
