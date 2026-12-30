using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 8 (Haunted Hall) layouts, levels 176–187 (rooms 6–8 spec §5): the pumpkin arrives at 176, the skull at 178,
    /// the candle trio at 181, the jack-o'-lantern at 186. Pumpkins and skulls never rest on each other: they stand in front rows
    /// and on book plinths (honest-stacks spec §1). Candle
    /// trios stand in rows, jack-o'-lanterns are heavy anchors. Every 5th level is Hard; every prop is a target.
    /// </summary>
    internal static partial class Room8Layouts
    {
        private const float PumpkinPitch = 0.42f;
        private const float SkullPitch = 0.47f;
        private const float PyramidDepth = 0.45f;     // front row to plinth, centre to centre
        private const float SkullPyramidDepth = 0.48f; // skulls are deeper than pumpkins
        private const float JackPitch = 0.71f;        // a jack-o'-lantern is 0.70 across
        private const float PyramidBackLimit = 0.52f; // keeps the plinth's book on the desk
        private const float BookAcross = 90f;

        internal static PropPlacement Spook(PropKind kind, float x, float z, float y = 0f, int variant = 0, float yaw = 0f) =>
            Prop(kind, x, y, z, variant, yaw);

        internal static IEnumerable<PropPlacement> Row(PropKind kind, float z, params float[] xs) =>
            xs.Select((x, i) => Spook(kind, x, z, 0f, i % 2));

        /// <summary>
        /// What was a pyramid of round things (pumpkins or skulls), now honest (honest-stacks spec §1): round things never
        /// rest on each other, so the top of the pyramid stands on a book plinth behind a front row on the desk. Same count
        /// as the old pyramid: count(count+1)/2.
        /// </summary>
        internal static IEnumerable<PropPlacement> Pyramid(PropKind kind, float height, float pitch, int count, float x, float z,
            float depth = PyramidDepth)
        {
            int front = count * (count - 1) / 2;
            float towerZ = UnityEngine.Mathf.Min(z + depth / 2f, PyramidBackLimit);
            float frontZ = towerZ - depth;
            for (int i = 0; i < front; i++) yield return Spook(kind, x + (i - (front - 1) / 2f) * pitch, frontZ, 0f, i % 2);
            foreach (var prop in Plinth(kind, count - 1, x, towerZ)) yield return prop;
        }

        internal static IEnumerable<PropPlacement> Pumpkins(int count, float x, float z) => Pyramid(PropKind.Pumpkin, Pumpkin, PumpkinPitch, count, x, z);

        internal static IEnumerable<PropPlacement> Stack(PropKind kind, float height, int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => Spook(kind, x, z, y0 + i * height, i % 2));

        /// <summary>What was a tower of count round things: count-1 books (turned narrow side out) and the round thing on top.</summary>
        internal static IEnumerable<PropPlacement> Tower(PropKind kind, int count, float x, float z) => Plinth(kind, count - 1, x, z);

        /// <summary>A narrow plinth of books (turned so they fit a 0.42 m pitch) with something on top.</summary>
        internal static IEnumerable<PropPlacement> Plinth(PropKind kind, int books, float x, float z) =>
            Enumerable.Range(0, books).Select(i => Spook(PropKind.Book, x, z, i * Book, 0, BookAcross))
                .Append(Spook(kind, x, z, books * Book));

        /// <summary>A plinth of books with something on top.</summary>
        internal static IEnumerable<PropPlacement> OnBooks(PropKind kind, int books, float x, float z) =>
            Stack(PropKind.Book, Book, books, x, z).Append(Spook(kind, x, z, books * Book));

        /// <summary>A jack-o'-lantern raised on a book (it used to wear a small pumpkin, which can't stay on its round head).</summary>
        internal static IEnumerable<PropPlacement> CrownedJack(float x, float z, int variant = 0)
        {
            yield return Spook(PropKind.Book, x, z);
            yield return Spook(PropKind.JackOLantern, x, z, Book, variant);
        }

        /// <summary>New: the pumpkin. A pumpkin pyramid, two more in front, candles at the sides.</summary>
        public static PropPlacement[] PumpkinPyramid() =>
            Pumpkins(3, 0f, 0.35f).Concat(Row(PropKind.Pumpkin, -0.34f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Candle, 0.35f, -0.85f, -0.7f, 0.7f, 0.85f)).ToArray();

        /// <summary>Four pumpkin towers, candles in front.</summary>
        public static PropPlacement[] PumpkinTowers() =>
            new[] { -0.72f, -0.24f, 0.24f, 0.72f }.SelectMany(x => Tower(PropKind.Pumpkin, 2, x, 0.35f))
                .Concat(Row(PropKind.Candle, -0.25f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>New: the skull. Skulls on book plinths, two pumpkins in front.</summary>
        public static PropPlacement[] SkullPlinths() =>
            new[] { -0.765f, -0.255f, 0.255f, 0.765f }.SelectMany(x => OnBooks(PropKind.Skull, 1, x, 0.4f))
                .Concat(Row(PropKind.Pumpkin, -0.3f, -0.45f, 0.45f)).ToArray();

        /// <summary>Candles along the back desk; pumpkin towers at the main desk's sides, skulls between.</summary>
        public static PropPlacement[] CandlesOnTheBackDesk() =>
            Row(PropKind.Candle, 0f, -0.5f, -0.25f, 0f, 0.25f, 0.5f).Select(OnBack)
                .Concat(Tower(PropKind.Pumpkin, 2, -0.8f, 0.3f)).Concat(Tower(PropKind.Pumpkin, 2, 0.8f, 0.3f))
                .Concat(Row(PropKind.Skull, -0.1f, -0.28f, 0.28f)).ToArray();

        /// <summary>Hard: a skull pyramid behind a row of pumpkins, candles at the corners.</summary>
        public static PropPlacement[] SkullPyramid() =>
            Pyramid(PropKind.Skull, Skull, SkullPitch, 3, 0f, 0.4f, SkullPyramidDepth)
                .Concat(Row(PropKind.Pumpkin, -0.39f, -0.615f, -0.205f, 0.205f, 0.615f))
                .Concat(Row(PropKind.Candle, 0.55f, -0.85f, 0.85f)).Concat(Row(PropKind.Candle, -0.6f, -0.9f, 0.9f)).ToArray();

        /// <summary>New: the candle trio. Five candle trios along the back, a pumpkin pyramid in front.</summary>
        public static PropPlacement[] CandleTrios() =>
            Row(PropKind.CandleTrio, 0.45f, -0.8f, -0.4f, 0f, 0.4f, 0.8f).Concat(Pumpkins(2, 0f, -0.25f))
                .Concat(Row(PropKind.Candle, -0.45f, -0.75f, 0.75f)).ToArray();

        /// <summary>Two rows of candle trios, skulls in front of them.</summary>
        public static PropPlacement[] CandleRows() =>
            Row(PropKind.CandleTrio, 0.5f, -0.66f, -0.22f, 0.22f, 0.66f).Concat(Row(PropKind.CandleTrio, 0.1f, -0.66f, -0.22f, 0.22f, 0.66f))
                .Concat(Row(PropKind.Skull, -0.4f, -0.4f, 0.4f)).Concat(Row(PropKind.Candle, -0.5f, -0.85f, 0f, 0.85f)).ToArray();

        /// <summary>The altar: a skull on a tall book plinth, candle trios either side, pumpkins before it.</summary>
        public static PropPlacement[] Altar() =>
            OnBooks(PropKind.Skull, 3, 0f, 0.4f)
                .Concat(new[] { -0.75f, -0.42f, 0.42f, 0.75f }.Select(x => Spook(PropKind.CandleTrio, x, 0.4f, yaw: BookAcross))) // end on, or they don't fit
                .Concat(Row(PropKind.Pumpkin, -0.2f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Candles on the back desk; candle trios at the main desk's sides, three pumpkins between.</summary>
        public static PropPlacement[] SkullsOnTheBackDesk() =>
            Row(PropKind.Candle, 0f, -0.58f, -0.34f, 0.34f, 0.58f).Select(OnBack)
                .Concat(Row(PropKind.CandleTrio, 0.3f, -0.82f, 0.82f))
                .Concat(Row(PropKind.Pumpkin, 0.25f, -0.3f, 0.3f)).ToArray(); // a row, not a plinth: a book pushed onto the back desk was out of reach

        /// <summary>Hard: a pumpkin wall two high across the desk, candle trios hiding behind it.</summary>
        public static PropPlacement[] PumpkinWall() =>
            new[] { -0.84f, -0.42f, 0f, 0.42f, 0.84f }.SelectMany(x => Tower(PropKind.Pumpkin, 2, x, -0.1f))
                .Concat(Row(PropKind.CandleTrio, 0.5f, -0.5f, 0f, 0.5f)).Concat(Row(PropKind.Candle, 0.55f, -0.85f, 0.85f)).ToArray();

        /// <summary>New: the jack-o'-lantern. Three crowned jack-o'-lanterns at the back, candles in front.</summary>
        public static PropPlacement[] Jacks() =>
            CrownedJack(-JackPitch, 0.38f).Concat(CrownedJack(0f, 0.38f, 1)).Concat(CrownedJack(JackPitch, 0.38f))
                .Concat(Row(PropKind.Candle, -0.3f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Jack-o'-lantern totems (a jack-o'-lantern on two books), candle trios and pumpkins in front.</summary>
        public static PropPlacement[] JackTotems() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => CrownedJack(x, 0.38f))
                .Concat(Row(PropKind.CandleTrio, -0.24f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.Pumpkin, -0.6f, -0.45f, 0.45f)).ToArray();
    }
}
