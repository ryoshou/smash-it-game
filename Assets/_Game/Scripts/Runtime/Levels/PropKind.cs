namespace Game.Levels
{
    /// <summary>Every spawnable desk prop. Level assets store this as a number: append new kinds, never reorder.</summary>
    public enum PropKind
    {
        Keycap1u,
        Keycap2u,
        KeycapSpace,
        KeycapEnter,
        Mug,
        Book,
        CactusPot,
        PaperCup,
        DeskLamp,
        // M4a, Café (levels 51–75)
        Plate,
        Donut,
        MilkBottle,
        // M4a, Library (levels 76–100)
        Candle,
        Hourglass,
        PencilCup,
        // M4a, Gaming Den (levels 101–125)
        SodaCan,
        GameController,
        FizzySoda,
        // Kitchen (levels 26–50; Kitchen spec §5): dishes shatter, food splashes, all true to size
        DinnerPlate,
        Bowl,
        Teapot,
        WineGlass,
        JamJar,
        KetchupBottle,
        DrinkCan,
        Apple,
        Tomato,
        Cheese,
        Burger,
        Cupcake,
        Croissant,
        Sandwich,
        // Garden (levels 126–150; rooms 6–8 spec §4): treats and picnic things, true to size
        Pie,
        Baguette,
        WaffleStack,
        WineBottle,
        Thermos,
        PicnicBasket,
        Bread,
        Muffin,
        // Game Night (levels 151–175): party-size game pieces, all at one scale
        Die,
        Meeple,
        Pawn,
        Domino,
        BoardHouse,
        // Haunted Hall (levels 176–200)
        Pumpkin,
        JackOLantern,
        Skull,
        SkullCandle,
        CandleTrio,
        Lantern,
        // Diner (levels 201–225; rooms 9–12 spec §4)
        Mustard,
        SpiceJar,
        SoupBowl,
        StockPot,
        MenuCard,
        DinerMeal,
        // Bakery (levels 226–250)
        Macaron,
        CreamPuff,
        Egg,
        CookieTin,
        FlourSack,
        MixingBowl,
        CinnamonRoll,
        // Toy Room (levels 251–275): toys at toy size
        ToyBlock,
        GemDie,
        Pillow,
        Parcel,
        // Farmers' Market (levels 276–300)
        Crate,
        Carrot,
        Onion,
        Potato,
        Lettuce,
        Grapes,
        Cooler,
    }
}
