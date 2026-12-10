using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 12 (Farmers' Market) layouts, levels 289–300: the cooler arrives at 291; level 300, the last of the game,
    /// brings back a piece of every new room.
    /// </summary>
    internal static partial class Room12Layouts
    {
        /// <summary>Three lines of carrots one behind another, potatoes in front.</summary>
        public static PropPlacement[] CarrotLines() =>
            new[] { -0.5f, 0f, 0.5f }.SelectMany(x => Chain(PropKind.Carrot, x, 0.45f, 0.15f, -0.15f))
                .Concat(Row(PropKind.Potato, -0.45f, -0.25f, 0.25f)).ToArray();

        /// <summary>Hard: the market wall, two rows of crates with potatoes on top, onions at the ends.</summary>
        public static PropPlacement[] MarketWall() =>
            new[] { -CratePitch, 0f, CratePitch }.SelectMany(x => new[] { TallCrate(x, 0.35f), TallCrate(x, 0.35f, Crate) })
                .Concat(RowOn(PropKind.Potato, 2 * Crate, 0.35f, -CratePitch, 0f, CratePitch))
                .Concat(Row(PropKind.Onion, -0.2f, -0.75f, 0.75f)).ToArray();

        /// <summary>New: the cooler. Two coolers with grapes on them, lettuce, apples and carrots in front.</summary>
        public static PropPlacement[] Coolers() =>
            Row(PropKind.Cooler, 0.3f, -0.5f, 0.5f)
                .Concat(RowOn(PropKind.Grapes, Cooler, 0.3f, -0.5f, 0.5f))
                .Append(P(PropKind.Lettuce, 0f, -0.2f))
                .Concat(Row(PropKind.Apple, -0.25f, -0.75f, -0.4f, 0.4f, 0.75f))
                .Concat(Row(PropKind.Carrot, -0.55f, -0.2f, 0.2f)).ToArray();

        /// <summary>The picnic: a basket, a cooler with grapes, a wine bottle, cheese and tomatoes.</summary>
        public static PropPlacement[] Picnic() =>
            new[]
            {
                P(PropKind.PicnicBasket, 0f, 0.3f), P(PropKind.Cooler, -0.55f, -0.2f), P(PropKind.Grapes, -0.55f, -0.2f, Cooler),
                P(PropKind.WineBottle, 0.6f, -0.2f),
            }
                .Concat(Row(PropKind.Cheese, 0.3f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Tomato, -0.5f, 0.1f, 0.35f)).ToArray();

        /// <summary>Apples along the back desk; onion-topped crates at the main desk's sides, potatoes and carrots between.</summary>
        public static PropPlacement[] ApplesOnTheBackDesk() =>
            Row(PropKind.Apple, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.72f, 0.72f }.SelectMany(x => new[] { TallCrate(x, 0.3f), P(PropKind.Onion, x, 0.3f, Crate) }))
                .Concat(Row(PropKind.Potato, -0.2f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Carrot, -0.5f, -0.5f, 0.5f)).ToArray();

        /// <summary>The harvest: pumpkins at the back, onions, then potatoes.</summary>
        public static PropPlacement[] Harvest() =>
            Row(PropKind.Pumpkin, 0.35f, -0.6f, 0f, 0.6f)
                .Concat(Row(PropKind.Onion, 0f, -0.45f, -0.15f, 0.15f, 0.45f))
                .Concat(Row(PropKind.Potato, -0.35f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Hard: the cooler fort, two-cooler towers crowned with grapes, a carrot between, tomatoes and apples in front.</summary>
        public static PropPlacement[] CoolerFort() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => Stack(PropKind.Cooler, Cooler, 2, x, 0.3f))
                .Concat(RowOn(PropKind.Grapes, 2 * Cooler, 0.3f, -0.5f, 0.5f))
                .Append(P(PropKind.Carrot, 0f, 0.3f))
                .Concat(Row(PropKind.Tomato, -0.25f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Apple, -0.25f, -0.8f, 0.8f)).ToArray();

        /// <summary>Wine and cheese: two tall bottles, cheese between, grapes, a loaf and apples in front.</summary>
        public static PropPlacement[] WineAndCheese() =>
            Row(PropKind.WineBottle, 0.35f, -0.6f, 0.6f)
                .Concat(Row(PropKind.Cheese, 0.35f, -0.2f, 0.2f))
                .Concat(Row(PropKind.Grapes, 0f, -0.35f, 0.35f))
                .Append(P(PropKind.Bread, 0f, -0.4f))
                .Concat(Row(PropKind.Apple, -0.45f, -0.75f, 0.75f)).ToArray();

        /// <summary>Carrots along the back desk; pumpkins at the main desk's sides, lettuce and onions between.</summary>
        public static PropPlacement[] CarrotsOnTheBackDesk() =>
            Row(PropKind.Carrot, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(Row(PropKind.Pumpkin, 0.3f, -0.75f, 0.75f))
                .Concat(Row(PropKind.Lettuce, -0.1f, -0.35f, 0.35f))
                .Concat(Row(PropKind.Onion, -0.45f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Market day: grape-topped crates, a cooler between, lettuce, a carrot and potatoes in front.</summary>
        public static PropPlacement[] MarketDay() =>
            new[] { -0.66f, 0.66f }.SelectMany(x => new[] { TallCrate(x, 0.35f), P(PropKind.Grapes, x, 0.35f, Crate) })
                .Append(P(PropKind.Cooler, 0f, 0.35f))
                .Concat(Row(PropKind.Lettuce, 0f, -0.5f, 0.5f))
                .Append(P(PropKind.Carrot, 0f, 0f))
                .Concat(Row(PropKind.Potato, -0.4f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Everything fresh: an onion pyramid, a lettuce-topped crate, carrots, grapes and a potato.</summary>
        public static PropPlacement[] EverythingFresh() =>
            Pyramid(PropKind.Onion, Onion, OnionPitch, 3, -0.5f, 0.35f)
                .Concat(new[] { TallCrate(0.55f, 0.35f), P(PropKind.Lettuce, 0.55f, 0.35f, Crate) })
                .Concat(Row(PropKind.Carrot, -0.1f, -0.15f, 0.15f))
                .Concat(Row(PropKind.Grapes, -0.4f, -0.6f, 0.6f))
                .Append(P(PropKind.Potato, 0f, -0.4f)).ToArray();

        /// <summary>
        /// Hard grand finale, the game's last level: a piece of each new room along the back desk (a macaron, a gem die,
        /// a cinnamon roll, an egg, a toy block); pumpkin-topped crates at the main desk's sides, grapes, a soup bowl,
        /// potatoes and onions before it.
        /// </summary>
        public static PropPlacement[] GrandFinale() =>
            new[]
            {
                P(PropKind.Macaron, -0.5f, 0f), P(PropKind.GemDie, -0.25f, 0f), P(PropKind.CinnamonRoll, 0f, 0f),
                P(PropKind.Egg, 0.25f, 0f), P(PropKind.ToyBlock, 0.5f, 0f),
            }.Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => new[] { TallCrate(x, 0.3f), P(PropKind.Pumpkin, x, 0.3f, Crate) }))
                .Concat(Row(PropKind.Grapes, 0.3f, -0.3f, 0.3f))
                .Append(P(PropKind.SoupBowl, 0f, -0.15f))
                .Concat(Row(PropKind.Potato, -0.4f, -0.6f, -0.2f, 0.2f, 0.6f))
                .Concat(Row(PropKind.Onion, -0.15f, -0.5f, 0.5f)).ToArray();
    }
}
