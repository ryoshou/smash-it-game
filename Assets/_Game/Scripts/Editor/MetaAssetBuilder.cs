using System;
using System.Collections.Generic;
using Game.Levels;
using Game.Meta;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Creates AppConfig and the English UiStrings; fills a display name for every PropKind.</summary>
    public static class MetaAssetBuilder
    {
        public const string AppConfigPath = PrototypeAssetBuilder.ConfigFolder + "/AppConfig.asset";
        public const string CosmeticCatalogPath = PrototypeAssetBuilder.ConfigFolder + "/CosmeticCatalog.asset";
        private const string LegacyShotsFormat = "Shots: {0}";
        private const string LegacyContinueAd = "+3 shots";
        private const string LegacyBuyConfirm = "Buy {0} for {1} stars?";
        public const string StringsPath = PrototypeAssetBuilder.ConfigFolder + "/UiStrings_en.asset";

        private static readonly Dictionary<PropKind, string> PropNames = new Dictionary<PropKind, string>
        {
            { PropKind.Keycap1u, "Keycap" },
            { PropKind.Keycap2u, "Wide Keycap" },
            { PropKind.KeycapSpace, "Spacebar" },
            { PropKind.KeycapEnter, "Enter Key" },
            { PropKind.Mug, "Coffee Mug" },
            { PropKind.Book, "Book" },
            { PropKind.CactusPot, "Cactus" },
            { PropKind.PaperCup, "Paper Cup" },
            { PropKind.DeskLamp, "Desk Lamp" },
            { PropKind.Plate, "Plate" },
            { PropKind.Donut, "Donut" },
            { PropKind.MilkBottle, "Milk Bottle" },
            { PropKind.Candle, "Candle" },
            { PropKind.Hourglass, "Hourglass" },
            { PropKind.PencilCup, "Pencil Cup" },
            { PropKind.SodaCan, "Soda Can" },
            { PropKind.GameController, "Game Controller" },
            { PropKind.FizzySoda, "Fizzy Soda" },
            { PropKind.DinnerPlate, "Dinner Plate" },
            { PropKind.Bowl, "Bowl" },
            { PropKind.Teapot, "Teapot" },
            { PropKind.WineGlass, "Wine Glass" },
            { PropKind.JamJar, "Jam Jar" },
            { PropKind.KetchupBottle, "Ketchup" },
            { PropKind.DrinkCan, "Drink Can" },
            { PropKind.Apple, "Apple" },
            { PropKind.Tomato, "Tomato" },
            { PropKind.Cheese, "Cheese" },
            { PropKind.Burger, "Burger" },
            { PropKind.Cupcake, "Cupcake" },
            { PropKind.Croissant, "Croissant" },
            { PropKind.Sandwich, "Sandwich" },
            { PropKind.Pie, "Pie" },
            { PropKind.Baguette, "Baguette" },
            { PropKind.WaffleStack, "Waffles" },
            { PropKind.WineBottle, "Wine Bottle" },
            { PropKind.Thermos, "Thermos" },
            { PropKind.PicnicBasket, "Picnic Basket" },
            { PropKind.Bread, "Bread Loaf" },
            { PropKind.Muffin, "Muffin" },
            { PropKind.Die, "Die" },
            { PropKind.Meeple, "Meeple" },
            { PropKind.Pawn, "Pawn" },
            { PropKind.Domino, "Domino" },
            { PropKind.BoardHouse, "Little House" },
            { PropKind.Pumpkin, "Pumpkin" },
            { PropKind.JackOLantern, "Jack-o'-Lantern" },
            { PropKind.Skull, "Skull" },
            { PropKind.SkullCandle, "Skull Candle" },
            { PropKind.CandleTrio, "Candle Trio" },
            { PropKind.Lantern, "Lantern" },
            { PropKind.Mustard, "Mustard" },
            { PropKind.SpiceJar, "Spice Jar" },
            { PropKind.SoupBowl, "Soup Bowl" },
            { PropKind.StockPot, "Stock Pot" },
            { PropKind.MenuCard, "Menu" },
            { PropKind.DinerMeal, "Blue-Plate Special" },
            { PropKind.Macaron, "Macaron" },
            { PropKind.CreamPuff, "Cream Puff" },
            { PropKind.Egg, "Egg" },
            { PropKind.CookieTin, "Cookie Tin" },
            { PropKind.FlourSack, "Flour Sack" },
            { PropKind.MixingBowl, "Mixing Bowl" },
            { PropKind.CinnamonRoll, "Cinnamon Roll" },
            { PropKind.ToyBlock, "Toy Block" },
            { PropKind.GemDie, "Gem Die" },
            { PropKind.Pillow, "Pillow" },
            { PropKind.Parcel, "Parcel" },
            { PropKind.Crate, "Crate" },
            { PropKind.Carrot, "Carrot" },
            { PropKind.Onion, "Onion" },
            { PropKind.Potato, "Potato" },
            { PropKind.Lettuce, "Lettuce" },
            { PropKind.Grapes, "Grapes" },
            { PropKind.Cooler, "Cooler" },
            { PropKind.GiftBoxSmall, "Gift Box" },
            { PropKind.GiftBoxTall, "Tall Gift" },
            { PropKind.CakeBig, "Birthday Cake" },
            { PropKind.CakeSmall, "Little Cake" },
            { PropKind.PartyCup, "Party Cup" },
            { PropKind.PartyHat, "Party Hat" },
            { PropKind.Pinata, "Piñata" },
        };

        [MenuItem("Smash/Build Meta Assets")]
        public static void Build()
        {
            var config = LoadOrCreate<AppConfig>(AppConfigPath);
            EditorUtility.SetDirty(config);
            var strings = LoadOrCreate<UiStrings>(StringsPath);
            var kinds = (PropKind[])Enum.GetValues(typeof(PropKind));
            var names = new string[kinds.Length];
            foreach (var kind in kinds)
            {
                string existing = strings.propNames != null && (int)kind < strings.propNames.Length ? strings.propNames[(int)kind] : null;
                names[(int)kind] = !string.IsNullOrEmpty(existing) ? existing
                    : PropNames.TryGetValue(kind, out string name) ? name
                    : throw new InvalidOperationException($"No display name for {kind}; add one to MetaAssetBuilder.");
            }
            strings.propNames = names;
            // Rooms added later (rooms 6–8) join the shipped names; names already there are kept.
            if (strings.roomNames == null || strings.roomNames.Length < UiStrings.DefaultRoomNames.Length)
            {
                var rooms = (string[])UiStrings.DefaultRoomNames.Clone();
                for (int i = 0; strings.roomNames != null && i < strings.roomNames.Length; i++) rooms[i] = strings.roomNames[i];
                strings.roomNames = rooms;
            }
            // Owner feedback (2026-12-10): the shipped "Shots: N" became the bare number under a "Shots" tab.
            if (strings.shotsFormat == LegacyShotsFormat) strings.shotsFormat = "{0}";
            MigrateStarFormats(strings);
            // UI/UX polish (2026-12-27): the button plays an ad, so its label says so, like the win screen's.
            if (strings.continueAd == LegacyContinueAd) strings.continueAd = "Watch for +3 shots";
            // UI/UX polish (2026-12-28): the price starts the second line, so "stars?" is never left there alone.
            if (strings.buyConfirmFormat == LegacyBuyConfirm) strings.buyConfirmFormat = "Buy {0}\nfor {1} stars?";
            if (string.IsNullOrEmpty(strings.shotsTitle)) strings.shotsTitle = "Shots";
            if (strings.cosmeticIds == null || strings.cosmeticIds.Length == 0)
            {
                var fresh = ScriptableObject.CreateInstance<UiStrings>();
                strings.cosmeticIds = fresh.cosmeticIds;
                strings.cosmeticNames = fresh.cosmeticNames;
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            EditorUtility.SetDirty(strings);
            AssetDatabase.SaveAssets();
            BuildCosmeticCatalog();
        }

        /// <summary>The UI font has no star or arrow glyph: formats that shipped with them become the plain ones (the icon is drawn).</summary>
        private static void MigrateStarFormats(UiStrings strings)
        {
            var fresh = ScriptableObject.CreateInstance<UiStrings>();
            if (strings.starsAddedFormat.Contains("\u2605")) strings.starsAddedFormat = fresh.starsAddedFormat;
            if (strings.starBalanceFormat.Contains("\u2605")) strings.starBalanceFormat = fresh.starBalanceFormat;
            if (strings.roomStarsFormat.Contains("\u2605")) strings.roomStarsFormat = fresh.roomStarsFormat;
            if (strings.doubleStarsFormat.Contains("\u2605")) strings.doubleStarsFormat = fresh.doubleStarsFormat;
            if (strings.buyConfirmFormat.Contains("\u2605")) strings.buyConfirmFormat = fresh.buyConfirmFormat;
            if (strings.reminderNearItemFormat.Contains("\u2605")) strings.reminderNearItemFormat = fresh.reminderNearItemFormat;
            UnityEngine.Object.DestroyImmediate(fresh);
        }

        /// <summary>Creates the Closet catalog if missing; an existing one keeps its tuned prices; each hat's prefab is rebuilt from its model.</summary>
        [MenuItem("Smash/Build Cosmetic Catalog")]
        public static void BuildCosmeticCatalog()
        {
            var catalog = LoadOrCreate<CosmeticCatalog>(CosmeticCatalogPath);
            var items = new List<CosmeticItem>();
            foreach (var wanted in CatalogItems())
            {
                var existing = catalog.Find(wanted.id);
                if (wanted.kind == CosmeticKind.Hat) wanted.hatPrefab = HatPrefabBuilder.Build(wanted.id);
                else if (existing != null) wanted.hatPrefab = existing.hatPrefab;
                items.Add(wanted);
            }
            catalog.items = items.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static IEnumerable<CosmeticItem> CatalogItems()
        {
            yield return Cat(CosmeticCatalog.DefaultCat, 0, CosmeticCatalog.DefaultCat);
            yield return Cat("Cat_Calico", 80, "Cat_Calico");
            yield return Cat("Cat_Happy", 140, "Cat_Happy");
            yield return Hat("PartyHat", 30);
            yield return Hat("ChefHat", 35);
            yield return Hat("Beret", 40);
            yield return Hat("StrawHat", 45);
            yield return Hat("WizardHat", 50);
            yield return Hat("Crown", 60);
        }

        private static CosmeticItem Cat(string id, int price, string skin) =>
            new CosmeticItem { id = id, kind = CosmeticKind.Cat, price = price, catSkin = skin };

        private static CosmeticItem Hat(string id, int price) =>
            new CosmeticItem { id = id, kind = CosmeticKind.Hat, price = price, catSkin = "" };

        public static AppConfig LoadAppConfig() => AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);
        public static UiStrings LoadStrings() => AssetDatabase.LoadAssetAtPath<UiStrings>(StringsPath);

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
