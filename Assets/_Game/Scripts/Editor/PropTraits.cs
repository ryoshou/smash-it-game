using System.Collections.Generic;
using Game.Core;
using Game.Levels;

namespace Game.Editor
{
    /// <summary>
    /// Every kind's material and whether its top is flat enough to rest a prop on (honest-stacks spec §1–2), in one
    /// table so a new kind can't be added without deciding both.
    /// </summary>
    public static class PropTraits
    {
        private static readonly Dictionary<PropKind, (PropMaterial material, bool flatTop)> Traits =
            new Dictionary<PropKind, (PropMaterial, bool)>
            {
                // Home Office
                { PropKind.Keycap1u, (PropMaterial.Toy, true) }, { PropKind.Keycap2u, (PropMaterial.Toy, true) },
                { PropKind.KeycapSpace, (PropMaterial.Toy, true) }, { PropKind.KeycapEnter, (PropMaterial.Toy, true) },
                { PropKind.Mug, (PropMaterial.Ceramic, true) }, { PropKind.Book, (PropMaterial.Paper, true) },
                { PropKind.CactusPot, (PropMaterial.Ceramic, false) }, { PropKind.PaperCup, (PropMaterial.Paper, true) },
                { PropKind.DeskLamp, (PropMaterial.Metal, false) },
                // Café, Library, Gaming Den
                { PropKind.Plate, (PropMaterial.Ceramic, true) }, { PropKind.Donut, (PropMaterial.FirmFood, true) },
                { PropKind.MilkBottle, (PropMaterial.Glass, false) }, { PropKind.Candle, (PropMaterial.Wood, false) },
                { PropKind.Hourglass, (PropMaterial.Glass, false) }, { PropKind.PencilCup, (PropMaterial.Ceramic, false) },
                { PropKind.SodaCan, (PropMaterial.Metal, true) }, { PropKind.GameController, (PropMaterial.Toy, false) },
                { PropKind.FizzySoda, (PropMaterial.Metal, false) },
                // Kitchen
                { PropKind.DinnerPlate, (PropMaterial.Ceramic, true) }, { PropKind.Bowl, (PropMaterial.Ceramic, true) },
                { PropKind.Teapot, (PropMaterial.Ceramic, false) }, { PropKind.WineGlass, (PropMaterial.Glass, false) },
                { PropKind.JamJar, (PropMaterial.Glass, true) }, { PropKind.KetchupBottle, (PropMaterial.Glass, false) },
                { PropKind.DrinkCan, (PropMaterial.Metal, true) }, { PropKind.Apple, (PropMaterial.FirmFood, false) },
                { PropKind.Tomato, (PropMaterial.SoftFood, false) }, { PropKind.Cheese, (PropMaterial.FirmFood, true) },
                { PropKind.Burger, (PropMaterial.SoftFood, false) }, { PropKind.Cupcake, (PropMaterial.SoftFood, false) },
                { PropKind.Croissant, (PropMaterial.FirmFood, false) }, { PropKind.Sandwich, (PropMaterial.SoftFood, true) },
                // Garden
                { PropKind.Pie, (PropMaterial.SoftFood, true) }, { PropKind.Baguette, (PropMaterial.FirmFood, false) },
                { PropKind.WaffleStack, (PropMaterial.FirmFood, true) }, { PropKind.WineBottle, (PropMaterial.Glass, false) },
                { PropKind.Thermos, (PropMaterial.Metal, false) }, { PropKind.PicnicBasket, (PropMaterial.Wood, true) },
                { PropKind.Bread, (PropMaterial.FirmFood, false) }, { PropKind.Muffin, (PropMaterial.SoftFood, false) },
                // Game Night
                { PropKind.Die, (PropMaterial.Toy, true) }, { PropKind.Meeple, (PropMaterial.Wood, false) },
                { PropKind.Pawn, (PropMaterial.Toy, false) }, { PropKind.Domino, (PropMaterial.Toy, false) },
                { PropKind.BoardHouse, (PropMaterial.Wood, false) },
                // Haunted Hall
                { PropKind.Pumpkin, (PropMaterial.FirmFood, false) }, { PropKind.JackOLantern, (PropMaterial.FirmFood, false) },
                { PropKind.Skull, (PropMaterial.Ceramic, false) }, { PropKind.SkullCandle, (PropMaterial.Ceramic, false) },
                { PropKind.CandleTrio, (PropMaterial.Wood, false) }, { PropKind.Lantern, (PropMaterial.Metal, false) },
                // Diner
                { PropKind.Mustard, (PropMaterial.Toy, false) }, { PropKind.SpiceJar, (PropMaterial.Glass, true) },
                { PropKind.SoupBowl, (PropMaterial.Ceramic, false) }, { PropKind.StockPot, (PropMaterial.Metal, true) },
                { PropKind.MenuCard, (PropMaterial.Paper, false) }, { PropKind.DinerMeal, (PropMaterial.Ceramic, false) },
                // Bakery
                { PropKind.Macaron, (PropMaterial.SoftFood, true) }, { PropKind.CreamPuff, (PropMaterial.SoftFood, false) },
                { PropKind.Egg, (PropMaterial.SoftFood, false) }, { PropKind.CookieTin, (PropMaterial.Metal, true) },
                { PropKind.FlourSack, (PropMaterial.Paper, false) }, { PropKind.MixingBowl, (PropMaterial.Ceramic, false) },
                { PropKind.CinnamonRoll, (PropMaterial.FirmFood, true) },
                // Toy Room
                { PropKind.ToyBlock, (PropMaterial.Wood, true) }, { PropKind.GemDie, (PropMaterial.Toy, true) },
                { PropKind.Pillow, (PropMaterial.Toy, true) }, { PropKind.Parcel, (PropMaterial.Paper, true) },
                // Farmers' Market
                { PropKind.Crate, (PropMaterial.Wood, true) }, { PropKind.Carrot, (PropMaterial.FirmFood, false) },
                { PropKind.Onion, (PropMaterial.FirmFood, false) }, { PropKind.Potato, (PropMaterial.FirmFood, false) },
                { PropKind.Lettuce, (PropMaterial.SoftFood, false) }, { PropKind.Grapes, (PropMaterial.SoftFood, false) },
                { PropKind.Cooler, (PropMaterial.Toy, true) },
                // Birthday Bash: the gift boxes' bows are trimmed off (tools/blender/meshy), cakes have flat frosted tops;
                // the plastic cup counts as a toy (there is no plastic material).
                { PropKind.GiftBoxSmall, (PropMaterial.Paper, true) }, { PropKind.GiftBoxTall, (PropMaterial.Paper, true) },
                { PropKind.CakeBig, (PropMaterial.SoftFood, true) }, { PropKind.CakeSmall, (PropMaterial.SoftFood, true) },
                { PropKind.PartyCup, (PropMaterial.Toy, false) }, { PropKind.PartyHat, (PropMaterial.Paper, false) },
                { PropKind.Pinata, (PropMaterial.Paper, false) },
            };

        public static PropMaterial Material(PropKind kind) => Get(kind).material;

        public static bool HasFlatTop(PropKind kind) => Get(kind).flatTop;

        /// <summary>
        /// Soft food built from separate layers comes apart into them instead of splashing (owner 2026-12-17: the
        /// burger splits into bun, patty, cheese, tomato and lettuce; the sandwich into its breads, fillings and the
        /// toothpick with its olive). Its pieces are in Generated/{kind}_broken.fbx.
        /// </summary>
        public static bool ComesApart(PropKind kind) => kind == PropKind.Burger || kind == PropKind.Sandwich;

        private static (PropMaterial material, bool flatTop) Get(PropKind kind) =>
            Traits.TryGetValue(kind, out var traits)
                ? traits
                : throw new KeyNotFoundException($"PropTraits has no material/flat-top entry for {kind}.");
    }
}
