using System.Linq;
using Game.Meta;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The Closet: what a star balance can buy, what is worn, and the shipped catalog.</summary>
    public sealed class ClosetTests
    {
        private const string CatalogPath = "Assets/_Game/Config/CosmeticCatalog.asset";

        private CosmeticCatalog catalog;
        private CosmeticItem calico;
        private CosmeticItem happy;
        private CosmeticItem party;
        private CosmeticItem chef;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            calico = Item("Cat_Calico", CosmeticKind.Cat, 80, "Cat_Calico");
            happy = Item("Cat_Happy", CosmeticKind.Cat, 140, "Cat_Happy");
            party = Item("PartyHat", CosmeticKind.Hat, 30);
            chef = Item("ChefHat", CosmeticKind.Hat, 35);
            catalog.items = new[]
            {
                Item(CosmeticCatalog.DefaultCat, CosmeticKind.Cat, 0, CosmeticCatalog.DefaultCat), calico, happy, party, chef,
            };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(catalog);

        private static CosmeticItem Item(string id, CosmeticKind kind, int price, string skin = "") =>
            new CosmeticItem { id = id, kind = kind, price = price, catSkin = skin };

        private static SaveData Save(int stars) => new SaveData { stars = stars };

        [Test]
        public void StateOf_DefaultCat_WornAtStart()
        {
            var save = Save(0);

            Assert.AreEqual(ItemState.Worn, Closet.StateOf(save, catalog.Find(CosmeticCatalog.DefaultCat)));
        }

        [Test]
        public void StateOf_PriceAboveBalance_CantAfford() =>
            Assert.AreEqual(ItemState.CantAfford, Closet.StateOf(Save(79), calico));

        [Test]
        public void StateOf_PriceWithinBalance_Buyable() =>
            Assert.AreEqual(ItemState.Buyable, Closet.StateOf(Save(80), calico));

        [Test]
        public void TryBuy_Enough_SpendsOwnsWears()
        {
            var save = Save(100);

            bool bought = Closet.TryBuy(save, calico);

            Assert.IsTrue(bought);
            Assert.AreEqual(20, save.stars);
            CollectionAssert.Contains(save.owned, "Cat_Calico");
            Assert.AreEqual("Cat_Calico", save.wornCat);
            Assert.AreEqual(ItemState.Worn, Closet.StateOf(save, calico));
        }

        [Test]
        public void TryBuy_Hat_WearsTheHatAndKeepsTheCat()
        {
            var save = Save(100);

            Closet.TryBuy(save, party);

            Assert.AreEqual("PartyHat", save.wornHat);
            Assert.AreEqual(CosmeticCatalog.DefaultCat, save.wornCat);
        }

        [Test]
        public void TryBuy_OwnedItem_ReturnsFalseAndKeepsBalance()
        {
            var save = Save(100);
            Closet.TryBuy(save, calico);

            bool again = Closet.TryBuy(save, calico);

            Assert.IsFalse(again);
            Assert.AreEqual(20, save.stars);
            Assert.AreEqual(1, save.owned.Count(id => id == "Cat_Calico"));
        }

        [Test]
        public void TryBuy_WornFreeCat_ReturnsFalse() =>
            Assert.IsFalse(Closet.TryBuy(Save(100), catalog.Find(CosmeticCatalog.DefaultCat)));

        [Test]
        public void TryBuy_NotEnough_False()
        {
            var save = Save(79);

            Assert.IsFalse(Closet.TryBuy(save, calico));
            Assert.AreEqual(79, save.stars);
            Assert.AreEqual(0, save.owned.Length);
        }

        [Test]
        public void TryBuy_Null_False() => Assert.IsFalse(Closet.TryBuy(Save(100), null));

        [Test]
        public void Wear_Unowned_False()
        {
            var save = Save(500);

            Assert.IsFalse(Closet.Wear(save, calico));
            Assert.AreEqual(CosmeticCatalog.DefaultCat, save.wornCat);
        }

        [Test]
        public void Wear_OwnedCat_SwitchesBackToOrangeAndBack()
        {
            var save = Save(100);
            Closet.TryBuy(save, calico);

            Assert.IsTrue(Closet.Wear(save, catalog.Find(CosmeticCatalog.DefaultCat)));
            Assert.AreEqual(CosmeticCatalog.DefaultCat, save.wornCat);
            Assert.AreEqual(ItemState.Owned, Closet.StateOf(save, calico));
            Assert.IsTrue(Closet.Wear(save, calico));
            Assert.AreEqual("Cat_Calico", save.wornCat);
        }

        [Test]
        public void Wear_OwnedHat_ReplacesTheOldHat()
        {
            var save = Save(100);
            Closet.TryBuy(save, party);
            Closet.TryBuy(save, chef);

            Assert.IsTrue(Closet.Wear(save, party));

            Assert.AreEqual("PartyHat", save.wornHat);
        }

        [Test]
        public void Wear_AlreadyWorn_TrueAndUnchanged()
        {
            var save = Save(100);
            Closet.TryBuy(save, party);

            Assert.IsTrue(Closet.Wear(save, party));
            Assert.AreEqual("PartyHat", save.wornHat);
            Assert.AreEqual(1, save.owned.Length);
        }

        [Test]
        public void TakeOffHat_ClearsHat()
        {
            var save = Save(100);
            Closet.TryBuy(save, party);

            Closet.TakeOffHat(save);

            Assert.AreEqual("", save.wornHat);
            CollectionAssert.Contains(save.owned, "PartyHat");
            Assert.AreEqual(ItemState.Owned, Closet.StateOf(save, party));
        }

        [Test]
        public void WornCat_UnknownId_FallsBackToDefault()
        {
            var save = Save(0);
            save.wornCat = "Cat_Removed";

            Assert.AreEqual(CosmeticCatalog.DefaultCat, Closet.WornCat(save, catalog).id);
        }

        [Test]
        public void WornCat_UnownedButKnown_FallsBackToDefault()
        {
            var save = Save(0);
            save.wornCat = "Cat_Happy";

            Assert.AreEqual(CosmeticCatalog.DefaultCat, Closet.WornCat(save, catalog).id);
        }

        [Test]
        public void WornCat_Owned_ReturnsIt()
        {
            var save = Save(100);
            Closet.TryBuy(save, calico);

            Assert.AreEqual("Cat_Calico", Closet.WornCat(save, catalog).id);
        }

        [Test]
        public void WornHat_UnknownId_IsNull()
        {
            var save = Save(0);
            save.wornHat = "Hat_Removed";

            Assert.IsNull(Closet.WornHat(save, catalog));
        }

        [Test]
        public void WornHat_NoHat_IsNull() => Assert.IsNull(Closet.WornHat(Save(0), catalog));

        [Test]
        public void WornHat_Owned_ReturnsIt()
        {
            var save = Save(100);
            Closet.TryBuy(save, party);

            Assert.AreEqual("PartyHat", Closet.WornHat(save, catalog).id);
        }

        [Test]
        public void NearestUnowned_PicksCheapestNotOwned()
        {
            var save = Save(0);
            Closet.TryBuy(Save(100), party); // a different save: nothing owned here

            Assert.AreEqual("PartyHat", Closet.NearestUnowned(save, catalog).id);

            save.stars = 100;
            Closet.TryBuy(save, party);
            Assert.AreEqual("ChefHat", Closet.NearestUnowned(save, catalog).id);
        }

        [Test]
        public void NearestUnowned_TieGoesToCatalogOrder()
        {
            var save = Save(0);
            catalog.items = new[] { Item("A", CosmeticKind.Hat, 40), Item("B", CosmeticKind.Hat, 40) };

            Assert.AreEqual("A", Closet.NearestUnowned(save, catalog).id);
        }

        [Test]
        public void NearestUnowned_EverythingOwned_IsNull()
        {
            var save = Save(1000);
            foreach (var item in catalog.items) Closet.TryBuy(save, item);

            Assert.IsNull(Closet.NearestUnowned(save, catalog));
        }

        [Test]
        public void Find_UnknownOrEmpty_IsNull()
        {
            Assert.IsNull(catalog.Find("Nope"));
            Assert.IsNull(catalog.Find(""));
            Assert.IsNull(catalog.Find(null));
        }

        [Test]
        public void DefaultCat_IsTheSaveDefault()
        {
            Assert.AreEqual(CosmeticCatalog.DefaultCat, new SaveData().wornCat);
            Assert.AreEqual(CosmeticCatalog.DefaultCat, SaveCodec.DefaultCat);
        }

        [Test]
        public void Profile_BuyWearTakeOff_WritesThrough()
        {
            var store = new FakeStore();
            var profile = new Profile(store);
            profile.AddStars(100);

            Assert.IsTrue(profile.BuyItem(party));
            Assert.IsFalse(profile.BuyItem(party));
            Assert.AreEqual(70, new Profile(store).Data.stars);
            Assert.AreEqual("PartyHat", new Profile(store).Data.wornHat);

            profile.TakeOffHat();
            Assert.AreEqual("", new Profile(store).Data.wornHat);
            Assert.IsTrue(profile.WearItem(party));
            Assert.AreEqual("PartyHat", new Profile(store).Data.wornHat);
        }

        [Test]
        public void Profile_OwnAll_AddsEachIdOnceAndWritesThrough()
        {
            var store = new FakeStore();
            var profile = new Profile(store);
            profile.OwnAll(new[] { "PartyHat", "Cat_Calico" });
            profile.OwnAll(new[] { "PartyHat", "ChefHat", null, "" });

            var owned = new Profile(store).Data.owned;
            CollectionAssert.AreEquivalent(new[] { "PartyHat", "Cat_Calico", "ChefHat" }, owned);
        }

        [Test]
        public void Analytics_ClosetEvents_CarryItemPriceAndBalance()
        {
            var buy = AnalyticsEvents.ClosetBuy("Cat_Calico", 80, 20);
            var wear = AnalyticsEvents.ClosetWear("PartyHat");

            Assert.AreEqual("closet_buy", buy.Name);
            Assert.AreEqual(80, buy.Ints.Single(p => p.key == "price").value);
            Assert.AreEqual(20, buy.Ints.Single(p => p.key == "balance_after").value);
            Assert.AreEqual("Cat_Calico", buy.Strings.Single(p => p.key == "item").value);
            Assert.AreEqual("closet_wear", wear.Name);
            Assert.AreEqual("PartyHat", wear.Strings.Single(p => p.key == "item").value);
        }

        [Test]
        public void Strings_CosmeticName_KnownAndUnknown()
        {
            var strings = ScriptableObject.CreateInstance<UiStrings>();
            try
            {
                Assert.AreEqual("Orange Cat", strings.CosmeticName("Cat"));
                Assert.AreEqual("Party Hat", strings.CosmeticName("PartyHat"));
                Assert.AreEqual("Mystery", strings.CosmeticName("Mystery"));
            }
            finally { Object.DestroyImmediate(strings); }
        }

        [Test]
        public void Asset_HasTheShippedItemsAndPrices()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);

            Assert.IsNotNull(shipped, CatalogPath);
            var expected = new (string id, CosmeticKind kind, int price)[]
            {
                ("Cat", CosmeticKind.Cat, 0), ("Cat_Calico", CosmeticKind.Cat, 80), ("Cat_Happy", CosmeticKind.Cat, 140),
                ("PartyHat", CosmeticKind.Hat, 30), ("ChefHat", CosmeticKind.Hat, 35), ("Beret", CosmeticKind.Hat, 40),
                ("StrawHat", CosmeticKind.Hat, 45), ("WizardHat", CosmeticKind.Hat, 50), ("Crown", CosmeticKind.Hat, 60),
            };
            Assert.AreEqual(expected.Length, shipped.items.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].id, shipped.items[i].id);
                Assert.AreEqual(expected[i].kind, shipped.items[i].kind, expected[i].id);
                Assert.AreEqual(expected[i].price, shipped.items[i].price, expected[i].id);
            }
            Assert.AreEqual(CosmeticCatalog.DefaultCat, shipped.items[0].catSkin);
            Assert.AreEqual("Cat_Calico", shipped.Find("Cat_Calico").catSkin);
            Assert.AreEqual("Cat_Happy", shipped.Find("Cat_Happy").catSkin);
        }

        [Test]
        public void Asset_EveryItemHasAUniqueIdAndAName()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            var strings = AssetDatabase.LoadAssetAtPath<UiStrings>("Assets/_Game/Config/UiStrings_en.asset");

            CollectionAssert.AllItemsAreUnique(shipped.items.Select(i => i.id));
            foreach (var item in shipped.items)
                CollectionAssert.Contains(strings.cosmeticIds, item.id, $"{item.id} has no display name");
        }

        [Test]
        public void Shelf_Cats_ListsEveryCatInCatalogOrder()
        {
            var ids = Closet.Shelf(catalog, CosmeticKind.Cat).Select(i => i.id);

            CollectionAssert.AreEqual(new[] { CosmeticCatalog.DefaultCat, "Cat_Calico", "Cat_Happy" }, ids);
        }

        [Test]
        public void Shelf_Hats_HidesAHatWithoutAModel()
        {
            var model = new GameObject("model");
            party.hatPrefab = model;

            var ids = Closet.Shelf(catalog, CosmeticKind.Hat).Select(i => i.id).ToArray();
            Object.DestroyImmediate(model);

            CollectionAssert.AreEqual(new[] { "PartyHat" }, ids);
        }

        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }
    }
}
