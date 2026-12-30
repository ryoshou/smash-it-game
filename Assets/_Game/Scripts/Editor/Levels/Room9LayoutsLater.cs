using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 9 (Diner) layouts, levels 214–225: the plated meal arrives at 214. Level 225 is the room finale (Hard, back desk).
    /// </summary>
    internal static partial class Room9Layouts
    {
        /// <summary>New: the blue-plate special. Three plated meals at the back, menus before them to knock into them.</summary>
        public static PropPlacement[] BluePlates() =>
            Row(PropKind.DinerMeal, 0.3f, -0.62f, 0f, 0.62f)
                .Concat(Row(PropKind.MenuCard, -0.15f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.SpiceJar, -0.45f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Mustard, -0.45f, -0.85f, 0.85f)).Append(P(PropKind.Mustard, 0f, -0.65f)).ToArray();

        /// <summary>Hard: meals on plates at the sides, a spice-jar stack between, a menu line and mustard in front.</summary>
        public static PropPlacement[] BluePlatePyramid() =>
            new[] { -0.64f, 0.64f }.SelectMany(x => new[] { P(PropKind.DinnerPlate, x, 0.35f), P(PropKind.DinerMeal, x, 0.35f, DinnerPlate) })
                .Concat(Stack(PropKind.SpiceJar, SpiceJar, 2, 0f, 0.4f))
                .Concat(Row(PropKind.MenuCard, -0.2f, -0.48f, -0.16f, 0.16f, 0.48f))
                .Concat(Row(PropKind.Mustard, -0.45f, -0.85f, 0.85f)).Append(P(PropKind.Mustard, 0f, -0.55f)).ToArray();

        /// <summary>The soup kitchen: two pots each with a soup bowl, more bowls and mustard in front.</summary>
        public static PropPlacement[] SoupKitchen() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => new[] { P(PropKind.StockPot, x, 0.3f), P(PropKind.SoupBowl, x, 0.3f, StockPot) })
                .Concat(Row(PropKind.SoupBowl, -0.2f, -0.48f, 0f, 0.48f))
                .Concat(Row(PropKind.Mustard, -0.5f, -0.7f, 0.7f)).ToArray();

        /// <summary>Condiment towers: mustard standing on spice jars, mugs in front.</summary>
        public static PropPlacement[] CondimentTowers() =>
            new[] { -0.66f, -0.22f, 0.22f, 0.66f }.SelectMany(x => new[] { P(PropKind.SpiceJar, x, 0.35f), P(PropKind.Mustard, x, 0.35f, SpiceJar) })
                .Concat(Row(PropKind.Mug, -0.25f, -0.45f, 0.45f)).ToArray();

        /// <summary>Mustard along the back desk; menu lines at the main desk's sides, spice jars between.</summary>
        public static PropPlacement[] MustardOnTheBackDesk() =>
            Row(PropKind.Mustard, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(Chain(PropKind.MenuCard, -0.78f, 0.45f, 0.2f, -0.05f)).Concat(Chain(PropKind.MenuCard, 0.78f, 0.45f, 0.2f, -0.05f))
                .Concat(Row(PropKind.SpiceJar, -0.4f, -0.3f, 0.3f)).ToArray();

        /// <summary>The diner counter: condiments at the back, soup bowls in the middle, spice jars in front.</summary>
        public static PropPlacement[] DinerCounter() =>
            new[] { P(PropKind.Mustard, -0.75f, 0.4f), P(PropKind.KetchupBottle, -0.25f, 0.4f), P(PropKind.Mustard, 0.25f, 0.4f), P(PropKind.KetchupBottle, 0.75f, 0.4f) }
                .Concat(Row(PropKind.SoupBowl, 0f, -0.5f, 0f, 0.5f))
                .Concat(Row(PropKind.SpiceJar, -0.4f, -0.75f, -0.25f, 0.25f, 0.75f)).ToArray();

        /// <summary>Hard: the big order, two towers of pots topped with soup, a spice pyramid between, menus in front.</summary>
        public static PropPlacement[] BigOrder() =>
            new[] { -0.62f, 0.62f }.SelectMany(x => Stack(PropKind.StockPot, StockPot, 2, x, 0.3f).Append(P(PropKind.SoupBowl, x, 0.3f, 2 * StockPot)))
                .Concat(Pyramid(PropKind.SpiceJar, SpiceJar, JarPitch, 2, 0f, -0.11f))
                .Concat(Row(PropKind.MenuCard, -0.5f, -0.6f, -0.2f, 0.2f, 0.6f)).Concat(Row(PropKind.Mustard, -0.5f, -0.9f, 0.9f)).ToArray();

        /// <summary>The milkshake bar: paper cups along the back, mugs in the middle, mustard and a soup bowl in front.</summary>
        public static PropPlacement[] MilkshakeBar() =>
            Row(PropKind.PaperCup, 0.35f, -0.6f, -0.2f, 0.2f, 0.6f)
                .Concat(Row(PropKind.Mug, -0.05f, -0.32f, 0.32f))
                .Concat(Row(PropKind.Mustard, -0.4f, -0.6f, 0.6f))
                .Append(P(PropKind.SoupBowl, 0f, -0.52f)).ToArray();

        /// <summary>Spice jars two high along the back desk; menu lines at the main desk's sides.</summary>
        public static PropPlacement[] JarsOnTheBackDesk() =>
            Row(PropKind.SpiceJar, 0f, -0.48f, -0.16f, 0.16f, 0.48f).Concat(RowOn(PropKind.SpiceJar, SpiceJar, 0f, -0.48f, -0.16f, 0.16f, 0.48f)).Select(OnBack)
                .Concat(Chain(PropKind.MenuCard, -0.78f, 0.3f, 0.05f)).Concat(Chain(PropKind.MenuCard, 0.78f, 0.3f, 0.05f)).ToArray();

        /// <summary>Everything on the menu: a meal at the back, pots with mustard on them, bowls, a jar and menus.</summary>
        public static PropPlacement[] EverythingOnTheMenu() =>
            new[] { P(PropKind.DinerMeal, 0f, 0.4f) }
                .Concat(new[] { -0.65f, 0.65f }.SelectMany(x => new[] { P(PropKind.StockPot, x, 0.35f), P(PropKind.Mustard, x, 0.35f, StockPot) }))
                .Concat(Row(PropKind.SoupBowl, -0.15f, -0.5f, 0.5f)).Append(P(PropKind.SpiceJar, 0f, -0.15f))
                .Concat(Row(PropKind.MenuCard, -0.5f, -0.3f, 0.3f)).ToArray();

        /// <summary>The spice wall: spice jars three high and four wide, mustard in front.</summary>
        public static PropPlacement[] SpiceWall() =>
            Wall(PropKind.SpiceJar, SpiceJar, JarPitch, 4, 3, 0f, 0.3f)
                .Concat(Row(PropKind.Mustard, -0.3f, -0.5f, 0.5f)).ToArray();

        /// <summary>
        /// Hard, the Diner finale on two desks: mustard, spice jars and menus across the back desk; pots topped with soup at
        /// the main desk's sides, spice jars and burgers in front.
        /// </summary>
        public static PropPlacement[] DinerFinale() =>
            new[]
                {
                    P(PropKind.Mustard, -0.45f, -0.1f), P(PropKind.SpiceJar, -0.155f, -0.1f), P(PropKind.SpiceJar, 0.155f, -0.1f, 0f, 1),
                    P(PropKind.Mustard, 0.45f, -0.1f), P(PropKind.MenuCard, -0.3f, 0.15f), P(PropKind.MenuCard, 0.3f, 0.15f),
                }.Select(OnBack)
                .Concat(new[] { -0.7f, 0.7f }.SelectMany(x => new[] { P(PropKind.StockPot, x, 0.3f), P(PropKind.SoupBowl, x, 0.3f, StockPot) }))
                .Concat(Row(PropKind.SpiceJar, -0.3f, -0.25f, 0.25f))
                .Concat(Row(PropKind.Burger, -0.35f, -0.75f, 0.75f)).ToArray();
    }
}
