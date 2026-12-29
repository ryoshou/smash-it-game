using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 6 (Garden) layouts, levels 138–150: the wine bottle arrives at 141 (bowling pins of glass), the picnic basket
    /// at 146 (a platform for pies). Feasts at 138, 143 and 148; level 150 is the room finale on two desks (Hard).
    /// </summary>
    internal static partial class Room6Layouts
    {
        private const float PinRow = 0.35f; // with the 0.44 pitch, bottles (0.41 across) stand just clear of each other

        /// <summary>Six bottles as bowling pins: one in front, then two, then three, tip towards the player.</summary>
        internal static System.Collections.Generic.IEnumerable<PropPlacement> Pins(float x, float z, float pitch = 0.44f)
        {
            yield return Treat(PropKind.WineBottle, x, z);
            for (int i = 0; i < 2; i++) yield return Treat(PropKind.WineBottle, x + (i - 0.5f) * pitch, z + PinRow);
            for (int i = 0; i < 3; i++) yield return Treat(PropKind.WineBottle, x + (i - 1f) * pitch, z + 2f * PinRow);
        }

        /// <summary>Feast: the garden party. Pie towers with muffins, croissants and cupcakes round them, apples down the front.</summary>
        public static PropPlacement[] GardenParty() =>
            MuffinPies(2, -0.6f, 0.38f).Concat(MuffinPies(2, 0.6f, 0.38f))
                .Concat(Waffles(2, 0f, 0.4f)).Append(Treat(PropKind.Muffin, 0f, 0.4f, 2f * WaffleStack))
                .Concat(Row(PropKind.Croissant, -0.1f, -0.75f, -0.25f, 0.25f, 0.75f)) // clear of the pies' front edge
                .Concat(Row(PropKind.Cupcake, -0.32f, -0.84f, -0.5f, -0.17f, 0.17f, 0.5f, 0.84f))
                .Concat(Row(PropKind.Apple, -0.6f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Croissants and muffins on the back desk; thermoses at the main desk's sides, a muffin pie between.</summary>
        public static PropPlacement[] CroissantsOnTheBackDesk() =>
            Row(PropKind.Croissant, -0.12f, -0.34f, 0.34f).Concat(Row(PropKind.Muffin, 0.11f, -0.36f, 0f, 0.36f)).Select(OnBack)
                .Concat(Row(PropKind.Thermos, 0.3f, -0.8f, 0.8f))
                .Concat(MuffinPies(2, 0f, 0.05f)).ToArray();

        /// <summary>Hard: three thermoses guard two pie towers crowned with muffins.</summary>
        public static PropPlacement[] ThermosGuards() =>
            Row(PropKind.Thermos, -0.15f, -0.68f, 0f, 0.68f)
                .Concat(MuffinPies(2, -0.42f, 0.45f)).Concat(MuffinPies(2, 0.42f, 0.45f))
                .Concat(Row(PropKind.Muffin, -0.55f, -0.85f, 0.85f))
                .Concat(Row(PropKind.Cupcake, 0.62f, -0.87f, 0.87f)).Append(Treat(PropKind.Muffin, 0f, -0.6f)).ToArray();

        /// <summary>New: the wine bottle. Bottles set up like bowling pins; pies of muffins at the sides.</summary>
        public static PropPlacement[] BottleBowling() =>
            Pins(0f, -0.16f)
                .Concat(MuffinPies(1, -0.66f, -0.38f).Take(2)).Concat(MuffinPies(1, 0.66f, -0.38f).Take(2)).ToArray();

        /// <summary>Wine and bread: a row of bottles at the back, wine glasses before them with a cheese stack at each side, loaves laid
        /// crosswise in front.</summary>
        public static PropPlacement[] WineAndBread() =>
            Row(PropKind.WineBottle, 0.52f, -0.66f, -0.22f, 0.22f, 0.66f)
                .Concat(Row(PropKind.WineGlass, -0.05f, -0.47f, 0f, 0.47f))
                .Concat(new[] { -0.5f, 0.5f }.Select(x => Treat(PropKind.Bread, x, -0.55f, 0f, 0, 90f)))
                .Append(Treat(PropKind.Muffin, 0f, -0.55f))
                .Concat(new[] { -0.82f, 0.82f }.SelectMany(x => Enumerable.Range(0, 3).Select(i => Treat(PropKind.Cheese, x, -0.05f, i * Cheese)))).ToArray();

        /// <summary>Feast: wine and cheese. Bottles at the back, cheese stacks at the sides (apples on two), wine glasses,
        /// waffles with muffins and a muffin pie tower in front.</summary>
        public static PropPlacement[] WineAndCheese() =>
            Row(PropKind.WineBottle, 0.55f, -0.42f, 0f, 0.42f)
                .Concat(new[] { -0.82f, 0.82f }.SelectMany(x => Enumerable.Range(0, 3).Select(i => Treat(PropKind.Cheese, x, 0.55f, i * Cheese))))
                .Concat(new[] { -0.82f, 0.82f }.SelectMany(x => Enumerable.Range(0, 2).Select(i => Treat(PropKind.Cheese, x, 0.15f, i * Cheese))
                    .Append(Treat(PropKind.Apple, x, 0.15f, 2f * Cheese))))
                .Concat(Row(PropKind.WineGlass, 0.15f, -0.25f, 0.25f))
                .Concat(new[] { -0.6f, 0.6f }.SelectMany(x => new[] { Treat(PropKind.WaffleStack, x, -0.42f), Treat(PropKind.Muffin, x, -0.42f, WaffleStack) }))
                .Concat(MuffinPies(2, 0f, -0.44f)).ToArray();

        /// <summary>Waffles with muffins on the back desk; bottles at the main desk's sides outside its span, pies between.</summary>
        public static PropPlacement[] BottlesBesideTheBackDesk() =>
            new[] { -0.5f, 0f, 0.5f }.SelectMany(x => new[] { Treat(PropKind.WaffleStack, x, 0f), Treat(PropKind.Muffin, x, 0f, WaffleStack) }).Select(OnBack)
                .Concat(new[] { -0.8f, 0.8f }.SelectMany(x => new[] { Treat(PropKind.WineBottle, x, 0.45f), Treat(PropKind.WineBottle, x, 0.0f) }))
                .Concat(MuffinPies(1, 0f, 0.2f))
                .Concat(Row(PropKind.Muffin, -0.4f, -0.3f, 0.3f)).ToArray();

        /// <summary>Hard: a zigzag of bottles shields a waffle and two muffin pies at the back; a muffin in each front corner.</summary>
        public static PropPlacement[] BottleWall() =>
            Row(PropKind.WineBottle, -0.2f, -0.72f, 0f, 0.72f).Concat(Row(PropKind.WineBottle, -0.42f, -0.36f, 0.36f)) // zigzag: clear of each other and of the desk's sides
                .Concat(Waffles(1, 0f, 0.5f))
                .Concat(MuffinPies(2, -0.6f, 0.38f)).Concat(MuffinPies(2, 0.6f, 0.38f))
                .Concat(Row(PropKind.Muffin, -0.58f, -0.82f, 0.82f)).ToArray();

        /// <summary>New: the picnic basket. Two baskets as platforms, a pie of muffins on each; waffles in front.</summary>
        public static PropPlacement[] PicnicBaskets() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => new[] { Treat(PropKind.PicnicBasket, x, 0.35f), Treat(PropKind.Pie, x, 0.35f, PicnicBasket) }
                    .Concat(On(PropKind.Muffin, x, 0.35f, PicnicBasket + Pie, ThreeOnPie)))
                .Concat(Waffles(2, -0.45f, -0.4f)).Concat(Waffles(2, 0.45f, -0.4f))
                .Concat(Row(PropKind.Cupcake, -0.55f, -0.85f, 0f, 0.85f)).ToArray();

        /// <summary>Muffins on the back desk; a basket at each side of the main desk with bottles, croissants between.</summary>
        public static PropPlacement[] BasketsBesideTheBackDesk() =>
            Row(PropKind.Muffin, 0f, -0.42f, -0.14f, 0.14f, 0.42f).Select(OnBack)
                .Concat(new[] { -0.55f, 0.55f }.SelectMany(x => new[] { Treat(PropKind.PicnicBasket, x, 0.38f), Treat(PropKind.Muffin, x, 0.38f, PicnicBasket) }))
                .Concat(Row(PropKind.WineBottle, -0.25f, -0.8f, 0.8f))
                .Concat(Row(PropKind.Croissant, -0.3f, -0.3f, 0.3f)).ToArray();

        /// <summary>Feast: the grand picnic. Two baskets topped with muffin pies, waffles, croissants and cupcakes.</summary>
        public static PropPlacement[] GrandPicnic() =>
            new[] { -0.545f, 0.545f }.SelectMany(x => new[] { Treat(PropKind.PicnicBasket, x, 0.38f), Treat(PropKind.Pie, x, 0.38f, PicnicBasket) }
                    .Concat(On(PropKind.Muffin, x, 0.38f, PicnicBasket + Pie, ThreeOnPie)))
                .Concat(new[] { -0.6f, -0.2f, 0.2f, 0.6f }.SelectMany(x => Waffles(1, x, -0.25f).Append(Treat(PropKind.Muffin, x, -0.25f, WaffleStack))))
                .Concat(Row(PropKind.Croissant, -0.6f, -0.75f, -0.25f, 0.25f, 0.75f))
                .Append(Treat(PropKind.Cupcake, 0f, 0.05f)).Concat(Row(PropKind.Cupcake, -0.25f, -0.9f, 0.9f)).ToArray();

        /// <summary>Everything in the garden: a bottle triangle, a basket, a pie bridge and waffles.</summary>
        public static PropPlacement[] EverythingGarden() =>
            Pins(-0.58f, 0f).Take(3)
                .Concat(new[] { Treat(PropKind.PicnicBasket, 0.52f, 0.4f), Treat(PropKind.Muffin, 0.52f, 0.4f, PicnicBasket) })
                .Concat(PieBridge(0f, -0.35f, PropKind.Muffin, 2))
                .Concat(Waffles(2, 0.78f, -0.3f))
                .Append(Treat(PropKind.Cupcake, -0.04f, 0.35f)).Append(Treat(PropKind.Cupcake, -0.04f, 0.62f, 0f, 1))
                .Append(Treat(PropKind.Cupcake, 0.46f, -0.55f, 0f, 2)).ToArray();

        /// <summary>Hard, the room finale on two desks: muffins and waffles across the back desk, bottle pins at the main
        /// desk's sides, a muffin pie tower in the middle.</summary>
        public static PropPlacement[] GardenFinale() =>
            new[] { -0.4f, 0f, 0.4f }.SelectMany(x => new[] { Treat(PropKind.WaffleStack, x, 0f), Treat(PropKind.Muffin, x, 0f, WaffleStack) }).Select(OnBack)
                .Concat(new[] { -0.8f, 0.8f }.SelectMany(x => new[] { Treat(PropKind.WineBottle, x, 0.52f), Treat(PropKind.WineBottle, x, 0.1f) }))
                .Concat(MuffinPies(2, 0f, -0.2f)).ToArray();
    }
}
