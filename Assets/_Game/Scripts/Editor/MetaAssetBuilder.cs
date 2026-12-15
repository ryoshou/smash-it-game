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
        private const string LegacyShotsFormat = "Shots: {0}";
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
            LoadOrCreate<AppConfig>(AppConfigPath);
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
            if (string.IsNullOrEmpty(strings.shotsTitle)) strings.shotsTitle = "Shots";
            EditorUtility.SetDirty(strings);
            AssetDatabase.SaveAssets();
        }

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
