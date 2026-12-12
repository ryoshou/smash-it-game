using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 10 (Bakery) layouts, levels 226–238 (rooms 9–12 spec §5): macarons arrive at 226, cinnamon rolls at 227,
    /// cream puffs at 231, eggs at 232, the mixing bowl at 233, the cookie tin at 236. Feasts at 228 and 238. Every 5th
    /// level is Hard; every prop is a target.
    /// </summary>
    internal static partial class Room10Layouts
    {
        private const float MacaronPitch = 0.22f;
        private const float PuffPitch = 0.28f;

        /// <summary>
        /// Cream puffs in a pyramid, made honest: a front row, the top puff on a plinth of cinnamon rolls (flat, and in the
        /// room from level 227, before the puff) behind it.
        /// </summary>
        internal static IEnumerable<PropPlacement> PuffPyramid(int count, float x, float z) =>
            RoundPyramid(PropKind.CreamPuff, PuffPitch, count, x, z, PropKind.CinnamonRoll, CinnamonRoll);
        private const float TinPitch = 0.44f;

        /// <summary>New: the macaron. Two rows of macarons, cupcakes in front.</summary>
        public static PropPlacement[] MacaronRows() =>
            Row(PropKind.Macaron, 0.35f, -0.78f, -0.52f, -0.26f, 0f, 0.26f, 0.52f, 0.78f)
                .Concat(Row(PropKind.Macaron, 0f, -0.52f, -0.26f, 0f, 0.26f, 0.52f))
                .Concat(Row(PropKind.Cupcake, -0.35f, -0.5f, 0f, 0.5f)).ToArray();

        /// <summary>New: the cinnamon roll. Four two-roll stacks along the back, macarons in front.</summary>
        public static PropPlacement[] CinnamonStacks() =>
            new[] { -0.6f, -0.2f, 0.2f, 0.6f }.SelectMany(x => Stack(PropKind.CinnamonRoll, CinnamonRoll, 2, x, 0.35f))
                .Concat(Row(PropKind.Donut, -0.3f, -0.45f, 0.45f))
                .Concat(Row(PropKind.Macaron, -0.3f, -0.15f, 0.15f)).ToArray();

        /// <summary>Feast: the pastry case, donut towers at the back, macarons, cupcakes and cinnamon rolls in front.</summary>
        public static PropPlacement[] PastryCase() =>
            new[] { -0.66f, -0.22f, 0.22f, 0.66f }.SelectMany(x => DonutStack(3, x, 0.4f))
                .Concat(Row(PropKind.Macaron, 0.05f, -0.77f, -0.55f, -0.33f, -0.11f, 0.11f, 0.33f, 0.55f, 0.77f))
                .Concat(Row(PropKind.Cupcake, -0.3f, -0.64f, -0.32f, 0f, 0.32f, 0.64f))
                .Concat(Row(PropKind.CinnamonRoll, -0.58f, -0.4f, 0.4f)).ToArray();

        /// <summary>Macarons along the back desk; cinnamon stacks at the main desk's sides, cupcakes and macarons between.</summary>
        public static PropPlacement[] MacaronsOnTheBackDesk() =>
            Row(PropKind.Macaron, 0f, -0.5f, -0.3f, -0.1f, 0.1f, 0.3f, 0.5f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.CinnamonRoll, CinnamonRoll, 2, x, 0.3f)))
                .Concat(Row(PropKind.Cupcake, -0.3f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Macaron, -0.3f, -0.75f, 0.75f)).ToArray();

        /// <summary>Hard: the macaron tower, a five-row pyramid, cinnamon rolls at the ends.</summary>
        public static PropPlacement[] MacaronTower() =>
            Pyramid(PropKind.Macaron, Macaron, MacaronPitch, 5, 0f, 0.35f)
                .Concat(Row(PropKind.CinnamonRoll, -0.2f, -0.8f, 0.8f)).ToArray();

        /// <summary>New: the cream puff. Two little cream-puff pyramids, macarons in front.</summary>
        public static PropPlacement[] CreamPuffs() =>
            PuffPyramid(3, -0.45f, 0.35f).Concat(PuffPyramid(3, 0.45f, 0.35f))
                .Concat(Row(PropKind.Macaron, -0.3f, -0.4f, 0f, 0.4f)).ToArray();

        /// <summary>New: the egg. Two rows of eggs, cream puffs at the front corners.</summary>
        public static PropPlacement[] EggRows() =>
            Row(PropKind.Egg, 0.4f, -0.66f, -0.44f, -0.22f, 0f, 0.22f, 0.44f, 0.66f)
                .Concat(Row(PropKind.Egg, 0.1f, -0.55f, -0.33f, -0.11f, 0.11f, 0.33f, 0.55f))
                .Concat(Row(PropKind.CreamPuff, -0.3f, -0.5f, 0.5f)).ToArray();

        /// <summary>New: the mixing bowl. Two bowls with eggs between, cinnamon rolls and macarons in front.</summary>
        public static PropPlacement[] MixingBowls() =>
            Row(PropKind.MixingBowl, 0.3f, -0.55f, 0.55f)
                .Concat(Row(PropKind.Egg, 0.3f, -0.12f, 0.12f))
                .Concat(Row(PropKind.CinnamonRoll, -0.15f, -0.6f, -0.2f, 0.2f, 0.6f))
                .Concat(Row(PropKind.Macaron, -0.45f, -0.3f, 0f, 0.3f)).ToArray();

        /// <summary>Cream puffs along the back desk; mixing bowls at the main desk's sides, eggs and macarons between.</summary>
        public static PropPlacement[] PuffsOnTheBackDesk() =>
            Row(PropKind.CreamPuff, 0f, -0.42f, -0.14f, 0.14f, 0.42f).Select(OnBack)
                .Concat(Row(PropKind.MixingBowl, 0.3f, -0.65f, 0.65f))
                .Concat(Row(PropKind.Egg, -0.2f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Macaron, -0.45f, -0.7f, 0.7f)).ToArray();

        /// <summary>Hard: the croquembouche, a four-row cream-puff pyramid, eggs and macarons guarding it.</summary>
        public static PropPlacement[] Croquembouche() =>
            PuffPyramid(4, 0f, 0.3f)
                .Concat(Row(PropKind.Egg, -0.2f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Macaron, -0.4f, -0.3f, 0.3f)).ToArray();

        /// <summary>New: the cookie tin. Two-tin towers at the sides, macarons between, rolls and puffs in front.</summary>
        public static PropPlacement[] CookieTins() =>
            new[] { -0.55f, 0.55f }.SelectMany(x => Stack(PropKind.CookieTin, CookieTin, 2, x, 0.3f))
                .Concat(Row(PropKind.Macaron, 0.3f, -0.12f, 0.12f))
                .Concat(Row(PropKind.CinnamonRoll, -0.25f, -0.5f, 0f, 0.5f))
                .Concat(Row(PropKind.CreamPuff, -0.25f, -0.85f, 0.85f)).ToArray();

        /// <summary>Three tin towers, each topped with a macaron; eggs in front.</summary>
        public static PropPlacement[] TinTowers() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => Stack(PropKind.CookieTin, CookieTin, 3, x, 0.35f)
                    .Append(P(PropKind.Macaron, x, 0.35f, 3 * CookieTin)))
                .Concat(Row(PropKind.Egg, -0.25f, -0.3f, 0.3f)).ToArray();

        /// <summary>Feast: the tea party, cupcakes at the back, tins topped with cream puffs, rolls and eggs in front.</summary>
        public static PropPlacement[] TeaParty() =>
            Row(PropKind.Cupcake, 0.45f, -0.8f, -0.48f, -0.16f, 0.16f, 0.48f, 0.8f)
                .Concat(new[] { -0.6f, 0f, 0.6f }.SelectMany(x => new[] { P(PropKind.CookieTin, x, 0.05f), P(PropKind.CreamPuff, x, 0.05f, CookieTin) }))
                .Concat(Row(PropKind.Macaron, 0.05f, -0.3f, 0.3f))
                .Concat(Row(PropKind.CinnamonRoll, -0.3f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f))
                .Concat(Row(PropKind.Egg, -0.55f, -0.6f, -0.36f, -0.12f, 0.12f, 0.36f, 0.6f)).ToArray();
    }
}
