using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 12 (Farmers' Market) layouts, levels 276–288 (rooms 9–12 spec §5): crates arrive at 276, carrots at 277,
    /// onions at 278, potatoes at 281, lettuce at 282, grapes at 286. Every 5th level is Hard; every prop is a target.
    /// </summary>
    internal static partial class Room12Layouts
    {
        private const float CratePitch = 0.54f;
        private const float OnionPitch = 0.3f;
        private const float PotatoPitch = 0.27f;
        private const int PotatoCrate = 1; // the taller crate look, the one others rest on

        /// <summary>The potato crate (the taller look), so whatever rests on it sits at y + Crate.</summary>
        /// <summary>Onions in a pyramid of three, made honest: a front row, the top onion on a crate plinth behind it.</summary>
        internal static IEnumerable<PropPlacement> OnionPyramid(float x, float z) =>
            RoundPyramid(PropKind.Onion, OnionPitch, 3, x, z, PropKind.Crate, Crate, PotatoCrate);

        private static PropPlacement TallCrate(float x, float z, float y = 0f) => P(PropKind.Crate, x, z, y, PotatoCrate);

        /// <summary>New: the crate. Three crates with apples on them, tomatoes and apples in front.</summary>
        public static PropPlacement[] Crates() =>
            new[] { -0.6f, 0f, 0.6f }.Select(x => TallCrate(x, 0.3f))
                .Concat(RowOn(PropKind.Apple, Crate, 0.3f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.Tomato, -0.25f, -0.45f, 0f, 0.45f))
                .Concat(Row(PropKind.Apple, -0.25f, -0.85f, 0.85f)).ToArray();

        /// <summary>New: the carrot. Two rows of carrots standing up, tomatoes in front.</summary>
        public static PropPlacement[] Carrots() =>
            Row(PropKind.Carrot, 0.35f, -0.6f, -0.3f, 0f, 0.3f, 0.6f)
                .Concat(Row(PropKind.Carrot, 0f, -0.45f, -0.15f, 0.15f, 0.45f))
                .Concat(Row(PropKind.Tomato, -0.35f, -0.4f, 0.4f)).ToArray();

        /// <summary>New: the onion. Two onion pyramids, carrots in front.</summary>
        public static PropPlacement[] OnionPyramids() =>
            OnionPyramid(-0.45f, 0.35f).Concat(OnionPyramid(0.45f, 0.35f))
                .Concat(Row(PropKind.Carrot, -0.25f, -0.3f, 0.3f)).ToArray();

        /// <summary>Onions along the back desk; tomato-topped crates at the main desk's sides, carrots and an apple between.</summary>
        public static PropPlacement[] OnionsOnTheBackDesk() =>
            Row(PropKind.Onion, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.72f, 0.72f }.SelectMany(x => new[] { TallCrate(x, 0.3f), P(PropKind.Tomato, x, 0.3f, Crate) }))
                .Concat(Row(PropKind.Carrot, -0.25f, -0.3f, 0.3f))
                .Append(P(PropKind.Apple, 0f, -0.25f)).ToArray();

        /// <summary>Hard: the crate stack, three, two and one, onions, carrots and tomatoes before it.</summary>
        public static PropPlacement[] CrateStack() =>
            new[] { -CratePitch, 0f, CratePitch }.Select(x => TallCrate(x, 0.35f))
                .Concat(new[] { -CratePitch / 2f, CratePitch / 2f }.Select(x => TallCrate(x, 0.35f, Crate)))
                .Append(P(PropKind.Crate, 0f, 0.35f, 2 * Crate))
                .Concat(Row(PropKind.Onion, -0.3f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.Carrot, -0.3f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Tomato, -0.58f, -0.3f, 0.3f)).ToArray();

        /// <summary>New: the potato. A row of potatoes, two potato-topped crates, an onion between.</summary>
        public static PropPlacement[] Potatoes() =>
            Row(PropKind.Potato, 0.35f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f)
                .Concat(new[] { -0.45f, 0.45f }.SelectMany(x => new[] { TallCrate(x, -0.15f), P(PropKind.Potato, x, -0.15f, Crate) }))
                .Append(P(PropKind.Onion, 0f, -0.45f)).ToArray();

        /// <summary>New: lettuce. Three heads at the back, potatoes, carrots and tomatoes in front.</summary>
        public static PropPlacement[] Lettuces() =>
            Row(PropKind.Lettuce, 0.35f, -0.55f, 0f, 0.55f)
                .Concat(Row(PropKind.Potato, 0f, -0.6f, -0.2f, 0.2f, 0.6f))
                .Concat(Row(PropKind.Carrot, -0.35f, -0.4f, 0f, 0.4f))
                .Concat(Row(PropKind.Tomato, -0.6f, -0.7f, -0.2f, 0.2f, 0.7f)).ToArray();

        /// <summary>The veggie stand: crates topped with lettuce and an onion, potatoes and carrots in front.</summary>
        public static PropPlacement[] VeggieStand() =>
            new[] { -0.55f, 0f, 0.55f }.Select(x => TallCrate(x, 0.35f))
                .Concat(new[] { P(PropKind.Lettuce, -0.55f, 0.35f, Crate), P(PropKind.Onion, 0f, 0.35f, Crate), P(PropKind.Lettuce, 0.55f, 0.35f, Crate) })
                .Concat(Row(PropKind.Potato, -0.15f, -0.45f, 0f, 0.45f))
                .Concat(Row(PropKind.Carrot, -0.45f, -0.6f, 0.6f)).ToArray();

        /// <summary>Potatoes along the back desk; lettuce at the main desk's sides, onions, carrots and a tomato between.</summary>
        public static PropPlacement[] PotatoesOnTheBackDesk() =>
            Row(PropKind.Potato, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(Row(PropKind.Lettuce, 0.3f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Onion, -0.1f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Carrot, -0.45f, -0.6f, 0.6f))
                .Append(P(PropKind.Tomato, 0f, -0.45f)).ToArray();

        /// <summary>Hard: the potato pyramid, four rows, lettuce at the ends, carrots in front.</summary>
        public static PropPlacement[] PotatoPyramid() =>
            RoundPyramid(PropKind.Potato, PotatoPitch, 4, 0f, 0.35f, PropKind.Crate, Crate, PotatoCrate)
                .Concat(Row(PropKind.Lettuce, 0.35f, -0.78f, 0.78f))
                .Concat(Row(PropKind.Carrot, -0.3f, -0.4f, 0.4f)).ToArray();

        /// <summary>New: grapes. Three bunches at the back, two more on crates, an apple and tomatoes in front.</summary>
        public static PropPlacement[] GrapeBunches() =>
            Row(PropKind.Grapes, 0.35f, -0.6f, 0f, 0.6f)
                .Concat(new[] { -0.5f, 0.5f }.SelectMany(x => new[] { TallCrate(x, -0.15f), P(PropKind.Grapes, x, -0.15f, Crate) }))
                .Append(P(PropKind.Apple, 0f, -0.15f))
                .Concat(Row(PropKind.Tomato, -0.55f, -0.5f, 0.5f)).ToArray();

        /// <summary>The fruit stall: a picnic basket between grapes, apples and tomatoes in front.</summary>
        public static PropPlacement[] FruitStall() =>
            new[] { P(PropKind.PicnicBasket, 0f, 0.3f) }
                .Concat(Row(PropKind.Grapes, 0.3f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Apple, -0.2f, -0.6f, -0.3f, 0f, 0.3f, 0.6f))
                .Concat(Row(PropKind.Tomato, -0.5f, -0.45f, 0f, 0.45f)).ToArray();

        /// <summary>Grapes and potatoes along the back desk; lettuce-topped crates at the main desk's sides, carrots between.</summary>
        public static PropPlacement[] GrapesOnTheBackDesk() =>
            Row(PropKind.Grapes, 0f, -0.23f, 0.23f).Concat(Row(PropKind.Potato, 0f, -0.55f, 0.55f)).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => new[] { TallCrate(x, 0.3f), P(PropKind.Lettuce, x, 0.3f, Crate) }))
                .Concat(Row(PropKind.Carrot, -0.2f, -0.3f, 0.3f))
                .Append(P(PropKind.Onion, 0f, -0.2f)).ToArray();
    }
}
