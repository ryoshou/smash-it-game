using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 8 (Haunted Hall) layouts, levels 188–200: the lantern arrives at 191, the skull candle at 194. Level 200 is the
    /// game's grand finale (rooms 6–8 spec §5): the biggest two-desk level, something from every room, Hard.
    /// </summary>
    internal static partial class Room8Layouts
    {
        /// <summary>Small pumpkins on the back desk; jack-o'-lanterns at the main desk's sides, candles and skulls between.</summary>
        public static PropPlacement[] PumpkinsOnTheBackDesk() =>
            Row(PropKind.Pumpkin, 0f, -0.42f, 0f, 0.42f).Select(OnBack)
                .Concat(Row(PropKind.JackOLantern, 0.35f, -0.66f, 0.66f))
                .Concat(Row(PropKind.Candle, -0.05f, -0.2f, 0f, 0.2f))
                .Concat(Row(PropKind.Skull, -0.45f, -0.5f, 0.5f)).ToArray();

        /// <summary>The graveyard: skulls on plinths in a row, two rows of candles before them.</summary>
        public static PropPlacement[] Graveyard() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => OnBooks(PropKind.Skull, 1, x, 0.45f))
                .Concat(Row(PropKind.Candle, 0.05f, -0.75f, -0.3f, 0.3f, 0.75f))
                .Concat(Row(PropKind.Candle, -0.35f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Hard: a front line of jack-o'-lanterns on books shields a skull on a book plinth and two candle trios.</summary>
        public static PropPlacement[] JackFortress() =>
            CrownedJack(-JackPitch, -0.17f).Concat(CrownedJack(0f, -0.17f, 1)).Concat(CrownedJack(JackPitch, -0.17f)) // any nearer and the screen edge cuts the outer two
                .Concat(OnBooks(PropKind.Skull, 2, 0f, 0.5f)) // one footprint: a pyramid's front skull overlapped the jacks
                .Concat(Row(PropKind.CandleTrio, 0.55f, -0.75f, 0.75f)).Concat(Row(PropKind.Candle, 0.24f, -0.88f, 0.88f)).ToArray();

        /// <summary>New: the lantern. Four lanterns along the back, a pumpkin pyramid and candles in front.</summary>
        public static PropPlacement[] Lanterns() =>
            Row(PropKind.Lantern, 0.45f, -0.75f, -0.25f, 0.25f, 0.75f)
                .Concat(Pumpkins(2, 0f, -0.28f)).Concat(Row(PropKind.Candle, -0.25f, -0.75f, -0.5f, 0.5f, 0.75f)).ToArray();

        /// <summary>Lantern alley: lanterns down both sides, skulls and pumpkins in the middle.</summary>
        public static PropPlacement[] LanternAlley() =>
            new[] { -0.78f, 0.78f }.SelectMany(x => new[] { Spook(PropKind.Lantern, x, 0.49f), Spook(PropKind.Lantern, x, 0f), Spook(PropKind.Lantern, x, -0.49f) })
                .Concat(Row(PropKind.Skull, 0.43f, -0.25f, 0.25f)).Append(Spook(PropKind.Pumpkin, 0f, 0f))
                .Concat(Row(PropKind.Pumpkin, -0.55f, -0.2f, 0.2f)).ToArray();

        /// <summary>Candles on the back desk; lanterns at the main desk's sides, a pumpkin pyramid between.</summary>
        public static PropPlacement[] LanternsBesideTheBackDesk() =>
            Row(PropKind.Candle, 0f, -0.5f, -0.25f, 0.25f, 0.5f).Select(OnBack)
                .Concat(new[] { -0.8f, 0.8f }.SelectMany(x => new[] { Spook(PropKind.Lantern, x, 0.4f), Spook(PropKind.Lantern, x, -0.1f) }))
                .Concat(Row(PropKind.Pumpkin, -0.25f, -0.22f, 0.22f)).ToArray(); // a row: a plinth book pushed onto the back desk was out of reach

        /// <summary>New: the skull candle. Skull candles along the back, lanterns at the ends, pumpkins in front.</summary>
        public static PropPlacement[] SkullCandles() =>
            Row(PropKind.SkullCandle, 0.45f, -0.43f, 0f, 0.43f).Concat(Row(PropKind.Lantern, 0.45f, -0.85f, 0.85f))
                .Concat(Row(PropKind.SkullCandle, 0f, -0.7f, -0.25f, 0.25f, 0.7f))
                .Concat(Row(PropKind.Pumpkin, -0.42f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Hard: the haunted shelf, skull candles on book plinths, a line of lanterns guarding them.</summary>
        public static PropPlacement[] HauntedShelf() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => OnBooks(PropKind.SkullCandle, 2, x, 0.45f))
                .Concat(Row(PropKind.Lantern, -0.2f, -0.75f, -0.25f, 0.25f, 0.75f)).ToArray();

        /// <summary>The pumpkin patch: two pumpkin pyramids, crowned jack-o'-lanterns at the back corners.</summary>
        public static PropPlacement[] PumpkinPatch() =>
            Row(PropKind.Pumpkin, -0.2f, -0.72f, -0.3f).Concat(Row(PropKind.Pumpkin, -0.2f, 0.3f, 0.72f))
                .Concat(CrownedJack(-0.62f, 0.4f)).Concat(CrownedJack(0.62f, 0.4f, 1))
                .Concat(Row(PropKind.SkullCandle, 0.45f, 0f)).ToArray();

        /// <summary>Candle trios and skulls on the back desk; crowned jack-o'-lanterns at the main desk's sides, candles between.</summary>
        public static PropPlacement[] TriosOnTheBackDesk() =>
            Row(PropKind.CandleTrio, 0f, -0.4f, 0f, 0.4f).Select(OnBack)
                .Concat(CrownedJack(-0.66f, 0.35f)).Concat(CrownedJack(0.66f, 0.35f, 1))
                .Concat(Row(PropKind.Candle, 0.1f, -0.15f, 0.15f)).ToArray();

        /// <summary>The séance: a skull on a plinth in the middle, a ring of candles and skull candles around it.</summary>
        public static PropPlacement[] Seance() =>
            OnBooks(PropKind.Skull, 2, 0f, 0.1f)
                .Concat(Enumerable.Range(0, 8).Select(i =>
                {
                    float angle = i * UnityEngine.Mathf.PI / 4f;
                    var kind = i % 2 == 0 ? PropKind.SkullCandle : PropKind.CandleTrio;
                    return Spook(kind, 0.62f * UnityEngine.Mathf.Sin(angle), 0.1f + 0.535f * UnityEngine.Mathf.Cos(angle));
                })).ToArray();

        /// <summary>
        /// Everything haunted: a jack-o'-lantern on a book between lanterns; a skull and a pumpkin on two-book plinths; candle
        /// trios, a skull candle and a pumpkin in front. (Its skull and pumpkin pyramids are now plinths, honest-stacks §1.)
        /// </summary>
        public static PropPlacement[] EverythingHaunted() =>
            CrownedJack(0f, 0.45f)
                .Concat(Row(PropKind.Lantern, 0.45f, -0.75f, 0.75f))
                .Concat(OnBooks(PropKind.Skull, 1, -0.62f, -0.02f)).Concat(OnBooks(PropKind.Pumpkin, 1, 0.62f, -0.02f))
                .Concat(Row(PropKind.CandleTrio, -0.5f, -0.78f, 0.78f))
                .Append(Spook(PropKind.SkullCandle, -0.3f, -0.53f)).Append(Spook(PropKind.Pumpkin, 0.3f, -0.53f)).ToArray();

        /// <summary>
        /// Hard, the game's grand finale on two desks: something from every room. Two rows across the back desk (a
        /// keycap, a donut and a candle; an apple, a soda can and a muffin); on the main desk, kept low so the back desk
        /// shows, pumpkin towers at the sides, two skulls in the middle, a die and a meeple in front.
        /// </summary>
        public static PropPlacement[] GrandFinale() =>
            new[]
                {
                    Spook(PropKind.Keycap1u, -0.4f, -0.13f), Spook(PropKind.Donut, 0f, -0.13f), Spook(PropKind.Candle, 0.4f, -0.13f),
                    Spook(PropKind.Apple, -0.4f, 0.13f), Spook(PropKind.SodaCan, 0f, 0.13f), Spook(PropKind.Muffin, 0.4f, 0.13f),
                }.Select(OnBack)
                .Concat(new[] { Spook(PropKind.Pumpkin, -0.66f, 0f), Spook(PropKind.Pumpkin, 0.66f, 0f) })
                .Concat(Row(PropKind.Skull, 0.35f, -0.23f, 0.23f))
                .Concat(new[] { Spook(PropKind.Die, -0.4f, -0.62f), Spook(PropKind.Meeple, 0.4f, -0.62f) }).ToArray();
    }
}
