using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Rooms 9–12's kinds (rooms 9–12 spec §4). Diner, Bakery and Market things are true to size against the mug (0.35
    /// tall, a real 10 cm mug, so 1 real cm is 0.035); the Toy Room's toys are toy-size. All of them pop whole, so no
    /// chunk sets. Things that must stack (blocks, tins, crates, macarons, pillows) get boxes. Masses follow the
    /// material, kept light like rooms 6–8 so a hit sends things off the desk; tune on device.
    /// </summary>
    internal static class MorePropSources
    {
        private const string TinyTreats = "TinyTreats";
        private const string BakedGoods = "TinyTreatsBakedGoods";
        private const string Restaurant = "KayKitRestaurant";
        private const string BoardGame = "KayKitBoardGame";
        private const string Furniture = "KayKitFurniture";
        private const string Art = PropPrefabBuilder.Art;
        private static readonly string[] PieceColours = { "red", "blue", "green", "yellow" };

        // Diner (pack sizes measured in Blender → in game)
        private const float MustardScale = 0.769f;      // 0.78 tall → 0.60 (17 cm)
        private const float SpiceJarScale = 0.545f;     // 0.55 tall → 0.30 (9 cm)
        private const float SoupBowlScale = 0.57f;      // 0.79 across → 0.45 (13 cm)
        private const float StockPotScale = 0.5f;       // 1.40 across with handles → 0.70
        private const float MenuScale = 0.625f;         // 0.80 tall → 0.50 (a menu in its stand)
        private const float DinerMealScale = 0.577f;    // 1.04 across → 0.60 (a plated meal)
        // Bakery
        private const float MacaronScale = 0.72f;       // 0.25 across → 0.18 (5 cm)
        private const float CreamPuffScale = 0.8f;      // 0.30 → 0.24
        private const float EggScale = 0.645f;          // 0.31 tall → 0.20 (6 cm)
        private const float CookieTinScale = 1f;        // 0.40 across, 0.30 tall
        private const float FlourSackScale = 1f;        // 0.55 tall
        private const float MixingBowlScale = 1f;       // 0.55 across
        private const float CinnamonRollScale = 0.595f; // 0.42 across → 0.25
        // Toy Room
        private const float BlockScale = 0.5f;          // 0.50 cube → 0.25
        private const float GemDieScale = 0.2f;         // 1.0 → 0.20
        private const float PillowScale = 0.8f;         // 0.65 wide → 0.52
        private const float ParcelScale = 0.45f;        // 1.0 wide → 0.45
        // Farmers' Market
        private const float CrateScale = 0.25f;         // 2.0 across → 0.50
        private const float CarrotScale = 0.394f;       // 1.27 tall → 0.50
        private const float OnionScale = 0.347f;        // 0.75 across → 0.26
        private const float PotatoScale = 0.338f;       // 0.68 → 0.23
        private const float LettuceScale = 0.39f;       // 1.13 → 0.44
        private const float GrapesScale = 1f;           // 0.43 across
        private const float CoolerScale = 0.399f;       // 1.63 wide → 0.65

        internal static IEnumerable<PropPrefabBuilder.Source> All()
        {
            var food = PropPrefabBuilder.WritePhysicsMaterial("Food", 0.45f, 0.55f, 0.02f);
            var tin = PropPrefabBuilder.WritePhysicsMaterial("Tin", 0.4f, 0.5f, 0.1f);
            var wood = PropPrefabBuilder.WritePhysicsMaterial("PieceWood", 0.45f, 0.55f, 0.1f);
            var ceramic = PropPrefabBuilder.WritePhysicsMaterial("Ceramic", 0.35f, 0.45f, 0.05f);
            var paper = PropPrefabBuilder.WritePhysicsMaterial("Card", 0.6f, 0.7f, 0.02f);
            var cloth = PropPrefabBuilder.WritePhysicsMaterial("Cloth", 0.75f, 0.85f, 0f);

            yield return Pops(PropKind.Mustard, Restaurant, Models(Restaurant, "mustard"), 0.1f, tin, MustardScale);
            yield return Pops(PropKind.SpiceJar, Restaurant, Models(Restaurant, "jar_A_small", "jar_B_small", "jar_C_small", "jar_D_small"),
                0.08f, ceramic, SpiceJarScale, PropColliderShape.Box);
            yield return Pops(PropKind.SoupBowl, Restaurant, Models(Restaurant, "stew_bowl"), 0.12f, ceramic, SoupBowlScale);
            yield return Pops(PropKind.StockPot, Restaurant, Models(Restaurant, "pot_A"), 0.3f, tin, StockPotScale, PropColliderShape.Box);
            yield return Pops(PropKind.MenuCard, Restaurant, Models(Restaurant, "menu"), 0.04f, paper, MenuScale, PropColliderShape.Box);
            yield return Pops(PropKind.DinerMeal, Restaurant, Models(Restaurant, "food_dinner"), 0.15f, food, DinerMealScale, PropColliderShape.Box);

            yield return Pops(PropKind.Macaron, TinyTreats, Models(TinyTreats, "macaron_pink", "macaron_blue", "macaron_yellow"), 0.02f, food,
                MacaronScale, PropColliderShape.Box);
            yield return Pops(PropKind.CreamPuff, TinyTreats, Models(TinyTreats, "cream_puff"), 0.03f, food, CreamPuffScale, PropColliderShape.Box);
            yield return Pops(PropKind.Egg, TinyTreats, Models(TinyTreats, "egg_A", "egg_B"), 0.05f, ceramic, EggScale, PropColliderShape.Box);
            yield return Pops(PropKind.CookieTin, TinyTreats, Models(TinyTreats, "tin_B_beige", "tin_B_brown", "tin_B_grey"), 0.08f, tin,
                CookieTinScale, PropColliderShape.Box);
            yield return Pops(PropKind.FlourSack, TinyTreats, Models(TinyTreats, "flour_sack_closed"), 0.3f, cloth, FlourSackScale, PropColliderShape.Box);
            yield return Pops(PropKind.MixingBowl, TinyTreats, Models(TinyTreats, "mixing_bowl"), 0.15f, ceramic, MixingBowlScale);
            yield return Pops(PropKind.CinnamonRoll, BakedGoods, Models(BakedGoods, "cinnamon_roll"), 0.04f, food, CinnamonRollScale,
                PropColliderShape.Box);

            yield return Pops(PropKind.ToyBlock, BoardGame, Coloured("cube_{0}"), 0.05f, wood, BlockScale, PropColliderShape.Box);
            yield return Pops(PropKind.GemDie, BoardGame, Coloured("D8_{0}"), 0.04f, wood, GemDieScale);
            yield return Pops(PropKind.Pillow, Furniture, Models(Furniture, "pillow_A", "pillow_B"), 0.04f, cloth, PillowScale, PropColliderShape.Box);
            yield return Pops(PropKind.Parcel, TinyTreats, Models(TinyTreats, "package"), 0.08f, paper, ParcelScale, PropColliderShape.Box);

            yield return Pops(PropKind.Crate, Restaurant, Models(Restaurant, "crate", "crate_potatoes"), 0.2f, wood, CrateScale, PropColliderShape.Box);
            yield return Pops(PropKind.Carrot, Restaurant, Models(Restaurant, "food_ingredient_carrot"), 0.05f, food, CarrotScale,
                PropColliderShape.Box); // stands up: a convex hull tips over on the carrot's point
            yield return Pops(PropKind.Onion, Restaurant, Models(Restaurant, "food_ingredient_onion"), 0.05f, food, OnionScale, PropColliderShape.Box);
            yield return Pops(PropKind.Potato, Restaurant, Models(Restaurant, "food_ingredient_potato"), 0.05f, food, PotatoScale, PropColliderShape.Box);
            yield return Pops(PropKind.Lettuce, Restaurant, Models(Restaurant, "food_ingredient_lettuce"), 0.06f, food, LettuceScale, PropColliderShape.Box);
            yield return Pops(PropKind.Grapes, TinyTreats, Models(TinyTreats, "grapes"), 0.05f, food, GrapesScale, PropColliderShape.Box);
            yield return Pops(PropKind.Cooler, TinyTreats, Models(TinyTreats, "cooler"), 0.3f, tin, CoolerScale, PropColliderShape.Box);
        }

        private static string[] Models(string pack, params string[] names) => names.Select(n => Art + $"Packs/{pack}/{n}.fbx").ToArray();

        private static string[] Coloured(string pattern) =>
            Models(BoardGame, PieceColours.Select(c => string.Format(pattern, c)).ToArray());

        /// <summary>Keeps its shape: a puff in its colour, then it shrinks away whole.</summary>
        private static PropPrefabBuilder.Source Pops(PropKind kind, string atlas, string[] models, float mass, PhysicsMaterial physics,
            float scale, PropColliderShape collider = PropColliderShape.ConvexMesh) => new PropPrefabBuilder.Source
        {
            kind = kind, atlas = atlas, collider = collider, mass = mass, physics = physics, breakMode = BreakMode.Pop,
            variants = models, visualScale = scale,
        };
    }
}
