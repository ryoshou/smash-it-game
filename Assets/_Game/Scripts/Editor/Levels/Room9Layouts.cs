using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 9 (Diner) layouts, levels 201–213 (rooms 9–12 spec §5): mustard arrives at 201, spice jars at 203, the soup
    /// bowl at 206, the menu card at 208, the stock pot at 211. Order-up stacks, condiment rows and menu cards that
    /// topple one into the next. Every 5th level is Hard; every prop is a target.
    /// </summary>
    internal static partial class Room9Layouts
    {
        private const float JarPitch = 0.34f;

        /// <summary>New: mustard. Mustard bottles along the back, mugs and cans in front.</summary>
        public static PropPlacement[] CondimentRow() =>
            Row(PropKind.Mustard, 0.35f, -0.6f, -0.2f, 0.2f, 0.6f)
                .Concat(Row(PropKind.Mug, -0.2f, -0.33f, 0.33f))
                .Concat(Row(PropKind.DrinkCan, -0.25f, -0.85f, 0.85f))
                .Concat(Row(PropKind.DrinkCan, -0.58f, -0.5f, 0f, 0.5f)).ToArray();

        /// <summary>The burger bar: burgers on two dinner plates and one between, mustard and cans in front.</summary>
        public static PropPlacement[] BurgerBar() =>
            new[] { -0.48f, 0.48f }.SelectMany(x => new[] { P(PropKind.DinnerPlate, x, 0.3f), P(PropKind.Burger, x, 0.3f, DinnerPlate) })
                .Append(P(PropKind.Burger, 0f, -0.05f))
                .Concat(Row(PropKind.Mustard, -0.25f, -0.3f, 0.3f))
                .Concat(Row(PropKind.DrinkCan, -0.3f, -0.8f, 0.8f)).ToArray();

        /// <summary>New: the spice jar. Four spice-jar towers along the back, mustard in front.</summary>
        public static PropPlacement[] SpiceTowers() =>
            new[] { -0.6f, -0.2f, 0.2f, 0.6f }.SelectMany(x => Stack(PropKind.SpiceJar, SpiceJar, 2, x, 0.35f))
                .Concat(Row(PropKind.Mustard, -0.25f, -0.45f, 0.45f)).ToArray();

        /// <summary>Spice jars along the back desk; ketchup at the main desk's sides, mugs and cans between.</summary>
        public static PropPlacement[] SpicesOnTheBackDesk() =>
            Row(PropKind.SpiceJar, 0f, -0.465f, -0.155f, 0.155f, 0.465f).Select(OnBack)
                .Concat(Row(PropKind.KetchupBottle, 0.3f, -0.8f, 0.8f))
                .Concat(Row(PropKind.Mug, -0.2f, -0.3f, 0.3f))
                .Concat(Row(PropKind.DrinkCan, -0.35f, -0.8f, 0.8f)).ToArray();

        /// <summary>Hard: the spice rack, a four-row spice-jar pyramid, mustard sentries at the ends.</summary>
        public static PropPlacement[] SpicePyramid() =>
            Pyramid(PropKind.SpiceJar, SpiceJar, JarPitch, 4, 0f, 0.35f)
                .Concat(Row(PropKind.Mustard, -0.05f, -0.85f, 0.85f)).ToArray();

        /// <summary>New: the soup bowl. Two rows of soup bowls, mustard in front.</summary>
        public static PropPlacement[] SoupBowls() =>
            Row(PropKind.SoupBowl, 0.35f, -0.72f, -0.24f, 0.24f, 0.72f)
                .Concat(Row(PropKind.SoupBowl, -0.15f, -0.48f, 0f, 0.48f))
                .Concat(Row(PropKind.Mustard, -0.5f, -0.3f, 0.3f)).ToArray();

        /// <summary>The lunch rush: plate towers topped with burgers, condiments and a soup bowl between.</summary>
        public static PropPlacement[] LunchRush() =>
            new[] { -0.6f, 0.6f }.SelectMany(x => Stack(PropKind.DinnerPlate, DinnerPlate, 3, x, 0.3f).Append(P(PropKind.Burger, x, 0.3f, 3 * DinnerPlate)))
                .Concat(new[] { P(PropKind.Mustard, -0.15f, 0f), P(PropKind.KetchupBottle, 0.15f, 0f) })
                .Append(P(PropKind.SoupBowl, 0f, -0.4f)).ToArray();

        /// <summary>New: the menu card. Two lines of menus one behind another, spice jars between, mustard and cans at the corners.</summary>
        public static PropPlacement[] MenuLines() =>
            Chain(PropKind.MenuCard, -0.5f, 0.5f, 0.25f, 0f, -0.25f).Concat(Chain(PropKind.MenuCard, 0.5f, 0.5f, 0.25f, 0f, -0.25f))
                .Concat(Chain(PropKind.SpiceJar, 0f, 0.4f, 0f))
                .Append(P(PropKind.Mustard, 0f, -0.4f))
                .Concat(Row(PropKind.Mustard, 0.45f, -0.85f, 0.85f))
                .Concat(Row(PropKind.DrinkCan, -0.5f, -0.5f, 0.5f))
                .Concat(Row(PropKind.DrinkCan, 0.05f, -0.85f, 0.85f)).ToArray();

        /// <summary>Menu cards along the back desk; soup bowls and burgers at the main desk's sides, a spice jar between.</summary>
        public static PropPlacement[] MenusOnTheBackDesk() =>
            Row(PropKind.MenuCard, 0f, -0.48f, -0.16f, 0.16f, 0.48f).Select(OnBack)
                .Concat(Row(PropKind.SoupBowl, 0.3f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Burger, -0.2f, -0.75f, 0.75f))
                .Append(P(PropKind.SpiceJar, 0f, -0.3f)).ToArray();

        /// <summary>Hard: the order window, a wall of menus guarding the condiments behind it.</summary>
        public static PropPlacement[] OrderWindow() =>
            Row(PropKind.MenuCard, -0.1f, -0.8f, -0.48f, -0.16f, 0.16f, 0.48f, 0.8f)
                .Concat(new[] { P(PropKind.Mustard, -0.66f, 0.35f), P(PropKind.Mustard, -0.22f, 0.35f), P(PropKind.Mustard, 0.22f, 0.35f),
                    P(PropKind.Mustard, 0.66f, 0.35f) })
                .Concat(Row(PropKind.SpiceJar, -0.45f, -0.5f, 0.5f)).Concat(Row(PropKind.Mustard, -0.45f, -0.85f, -0.17f, 0.17f, 0.85f)).ToArray();

        /// <summary>New: the stock pot. Two pots with spice jars on their lids, mugs in front.</summary>
        public static PropPlacement[] StockPots() =>
            new[] { -0.55f, 0.55f }.SelectMany(x => new[] { P(PropKind.StockPot, x, 0.3f) }
                    .Concat(RowOn(PropKind.SpiceJar, StockPot, 0.3f, x - 0.16f, x + 0.16f)))
                .Concat(Row(PropKind.Mug, -0.3f, -0.62f, 0f, 0.62f)).ToArray();

        /// <summary>Stacked pots with a soup bowl on top in the middle; a mustard line in front, cans at the back corners.</summary>
        public static PropPlacement[] StackedPots() =>
            Stack(PropKind.StockPot, StockPot, 2, 0f, 0.3f).Append(P(PropKind.SoupBowl, 0f, 0.3f, 2 * StockPot))
                .Concat(Row(PropKind.Mustard, -0.25f, -0.75f, -0.25f, 0.25f, 0.75f))
                .Concat(Row(PropKind.DrinkCan, 0.35f, -0.8f, 0.8f)).ToArray();

        /// <summary>Soup bowls along the back desk; pots with spice jars at the main desk's sides, mustard between.</summary>
        public static PropPlacement[] BowlsOnTheBackDesk() =>
            Row(PropKind.SoupBowl, 0f, -0.47f, 0f, 0.47f).Select(OnBack)
                .Concat(new[] { -0.62f, 0.62f }.SelectMany(x => new[] { P(PropKind.StockPot, x, 0.3f), P(PropKind.SpiceJar, x, 0.3f, StockPot) }))
                .Concat(Row(PropKind.Mustard, -0.25f, -0.4f, 0.4f)).ToArray();
    }
}
