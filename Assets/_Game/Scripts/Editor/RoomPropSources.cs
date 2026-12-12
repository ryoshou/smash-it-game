using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Rooms 6–8's kinds (rooms 6–8 spec §4). Garden treats and Haunted Hall things are true to size against the mug
    /// (0.35 tall, a real 10 cm mug, so 1 real cm is 0.035); Game Night's pieces are party-size, all at one scale. Only
    /// the glass (wine bottle, lantern) shatters; the rest pops whole. Round things that must stack get boxes, as the
    /// tomato did. Masses follow the material, kept light (bot-tuned) so a hit sends them off the desk rather than tipping them over on it; tune on device.
    /// </summary>
    internal static class RoomPropSources
    {
        private const string TinyTreats = "TinyTreats";
        private const string BakedGoods = "TinyTreatsBakedGoods";
        private const string BoardGame = "KayKitBoardGame";
        private const string Halloween = "KayKitHalloween";
        private const string Art = PropPrefabBuilder.Art;
        private static readonly string[] PieceColours = { "red", "blue", "green", "yellow" };

        // Garden
        private const float PieScale = 0.603f;          // 1.16 across → 0.70 (a 20 cm pie)
        private const float BaguetteScale = 0.729f;     // 1.23 long → 0.90 (26 cm, a short one)
        private const float WaffleScale = 0.578f;       // 0.69 across → 0.40 (11 cm)
        private const float WineBottleScale = 1.05f;    // 0.95 tall → 1.00 (29 cm)
        private const float ThermosScale = 1.214f;      // 0.70 tall → 0.85 (24 cm)
        private const float BasketScale = 0.743f;       // 1.21 across → 0.90 (26 cm)
        private const float BreadScale = 0.833f;        // 0.84 long → 0.70 (20 cm loaf)
        private const float MuffinScale = 0.714f;       // 0.35 tall → 0.25 (7 cm)
        // Game Night: one party-size scale (a 0.75 die → 0.18)
        private const float PieceScale = 0.24f;
        // Haunted Hall
        private const float PumpkinScale = 0.667f;      // 0.60 across → 0.40 (11 cm)
        private const float JackScale = 0.467f;         // 1.50 across → 0.70 (20 cm)
        private const float SkullScale = 0.49f;         // 0.92 across → 0.45 (13 cm prop skull)
        private const float SkullCandleScale = 0.463f;  // 1.19 tall → 0.55
        private const float CandleTrioScale = 0.89f;    // 0.79 tall → 0.70
        private const float LanternScale = 0.757f;     // 0.93 tall → 0.70 (20 cm)
        // A domino lies flat in the pack; stood on end, its pips to the player.
        private static readonly Vector3 OnEnd = new Vector3(-90f, 0f, 0f);
        // The Halloween faces look away from the camera in the pack; turned round to face the player.
        private static readonly Vector3 FacingPlayer = new Vector3(0f, 180f, 0f);

        internal static IEnumerable<PropPrefabBuilder.Source> All()
        {
            var food = PropPrefabBuilder.WritePhysicsMaterial("Food", 0.45f, 0.55f, 0.02f);
            var glass = PropPrefabBuilder.WritePhysicsMaterial("Glass", 0.3f, 0.4f, 0.05f);
            var tin = PropPrefabBuilder.WritePhysicsMaterial("Tin", 0.4f, 0.5f, 0.1f);
            var wicker = PropPrefabBuilder.WritePhysicsMaterial("Wicker", 0.55f, 0.65f, 0.05f);
            var wood = PropPrefabBuilder.WritePhysicsMaterial("PieceWood", 0.45f, 0.55f, 0.1f);
            var gourd = PropPrefabBuilder.WritePhysicsMaterial("Gourd", 0.5f, 0.6f, 0.05f);
            var wax = PropPrefabBuilder.WritePhysicsMaterial("Wax", 0.5f, 0.6f, 0.05f);

            yield return Pops(PropKind.Pie, BakedGoods, Models(BakedGoods, "pie_apple", "pie_cherry"), 0.15f, food, PieScale, PropColliderShape.Box);
            yield return Pops(PropKind.Baguette, BakedGoods, Models(BakedGoods, "baguette"), 0.12f, food, BaguetteScale, PropColliderShape.Box);
            yield return Pops(PropKind.WaffleStack, BakedGoods, Models(BakedGoods, "waffle_stacked"), 0.12f, food, WaffleScale, PropColliderShape.Box);
            yield return Glass(PropKind.WineBottle, TinyTreats, "wine_bottle", 0.2f, glass, WineBottleScale);
            yield return Pops(PropKind.Thermos, TinyTreats, Models(TinyTreats, "thermos"), 0.15f, tin, ThermosScale);
            yield return Pops(PropKind.PicnicBasket, TinyTreats, Models(TinyTreats, "picnic_basket_round"), 0.25f, wicker, BasketScale, PropColliderShape.Box);
            yield return Pops(PropKind.Bread, BakedGoods, Models(BakedGoods, "bread"), 0.08f, food, BreadScale, PropColliderShape.Box);
            yield return Pops(PropKind.Muffin, BakedGoods, Models(BakedGoods, "muffin"), 0.06f, food, MuffinScale);

            yield return Pops(PropKind.Die, BoardGame, Coloured("D6_A_{0}"), 0.06f, wood, PieceScale, PropColliderShape.Box);
            yield return Pops(PropKind.Meeple, BoardGame, Coloured("meeple_{0}"), 0.05f, wood, PieceScale);
            yield return Pops(PropKind.Pawn, BoardGame, Coloured("pawn_B_{0}"), 0.06f, wood, PieceScale);
            var domino = Pops(PropKind.Domino, BoardGame,
                Models(BoardGame, "domino_tile_6-6", "domino_tile_3-5", "domino_tile_1-2", "domino_tile_0-4"), 0.05f, wood, PieceScale,
                PropColliderShape.Box);
            domino.visualEuler = OnEnd;
            yield return domino;
            yield return Pops(PropKind.BoardHouse, BoardGame, Coloured("building_{0}"), 0.05f, wood, PieceScale, PropColliderShape.Box);

            // Honest-stacks spec §3: pumpkins are big enough to split into real chunks when they break.
            yield return Splits(Pops(PropKind.Pumpkin, Halloween, Models(Halloween, "pumpkin_orange_small", "pumpkin_yellow_small"), 0.12f, gourd,
                PumpkinScale, PropColliderShape.Box), "Pumpkin");
            yield return Facing(Splits(Pops(PropKind.JackOLantern, Halloween,
                Models(Halloween, "pumpkin_orange_jackolantern", "pumpkin_yellow_jackolantern"), 0.3f, gourd, JackScale, PropColliderShape.Box),
                "JackOLantern"));
            yield return Facing(Pops(PropKind.Skull, Halloween, Models(Halloween, "skull"), 0.12f, gourd, SkullScale, PropColliderShape.Box));
            yield return Facing(Pops(PropKind.SkullCandle, Halloween, Models(Halloween, "skull_candle"), 0.12f, wax, SkullCandleScale));
            yield return Pops(PropKind.CandleTrio, Halloween, Models(Halloween, "candle_triple"), 0.12f, wax, CandleTrioScale);
            yield return Glass(PropKind.Lantern, Halloween, "lantern_standing", 0.15f, glass, LanternScale);
        }

        private static PropPrefabBuilder.Source Facing(PropPrefabBuilder.Source source)
        {
            source.visualEuler = FacingPlayer;
            return source;
        }

        private static string[] Models(string pack, params string[] names) => names.Select(n => Art + $"Packs/{pack}/{n}.fbx").ToArray();

        private static string[] Coloured(string pattern) =>
            Models(BoardGame, PieceColours.Select(c => string.Format(pattern, c)).ToArray());

        /// <summary>Keeps its shape: a puff in its colour, then it shrinks away whole like a book.</summary>
        private static PropPrefabBuilder.Source Pops(PropKind kind, string atlas, string[] models, float mass, PhysicsMaterial physics,
            float scale, PropColliderShape collider = PropColliderShape.ConvexMesh) => new PropPrefabBuilder.Source
        {
            kind = kind, atlas = atlas, collider = collider, mass = mass, physics = physics, breakMode = BreakMode.Pop,
            variants = models, visualScale = scale,
        };

        /// <summary>Breaks into its pre-cut chunks, one set per colour (Generated/{name}_{orange|yellow}_broken.fbx).</summary>
        private static PropPrefabBuilder.Source Splits(PropPrefabBuilder.Source source, string name)
        {
            source.breakMode = BreakMode.Shatter;
            source.broken = new[] { Art + $"Generated/{name}_orange_broken.fbx", Art + $"Generated/{name}_yellow_broken.fbx" };
            return source;
        }

        private static PropPrefabBuilder.Source Glass(PropKind kind, string atlas, string model, float mass, PhysicsMaterial physics,
            float scale) => new PropPrefabBuilder.Source
        {
            kind = kind, atlas = atlas, collider = PropColliderShape.ConvexMesh, mass = mass, physics = physics,
            breakMode = BreakMode.Shatter, variants = Models(atlas, model), visualScale = scale,
            broken = new[] { Art + $"Generated/{kind}_broken.fbx" },
        };
    }
}
