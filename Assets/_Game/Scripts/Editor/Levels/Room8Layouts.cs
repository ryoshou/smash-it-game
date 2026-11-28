using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 8 (Haunted Hall) layouts, levels 176–187 (rooms 6–8 spec §5): the pumpkin arrives at 176, the skull at 178,
    /// the candle trio at 181, the jack-o'-lantern at 186. Pumpkins stack into pyramids, skulls sit on book plinths, candle
    /// trios stand in rows, jack-o'-lanterns are heavy anchors. Every 5th level is Hard; every prop is a target.
    /// </summary>
    internal static partial class Room8Layouts
    {
        private const float PumpkinPitch = 0.42f;
        private const float SkullPitch = 0.47f;

        internal static PropPlacement Spook(PropKind kind, float x, float z, float y = 0f, int variant = 0, float yaw = 0f) =>
            Prop(kind, x, y, z, variant, yaw);

        internal static IEnumerable<PropPlacement> Row(PropKind kind, float z, params float[] xs) =>
            xs.Select((x, i) => Spook(kind, x, z, 0f, i % 2));

        /// <summary>A pyramid of round things (pumpkins or skulls), rows of count, count-1, ... 1 across x.</summary>
        internal static IEnumerable<PropPlacement> Pyramid(PropKind kind, float height, float pitch, int count, float x, float z)
        {
            for (int row = 0; row < count; row++)
                for (int i = 0; i < count - row; i++)
                    yield return Spook(kind, x + (i - (count - 1 - row) / 2f) * pitch, z, row * height, (i + row) % 2);
        }

        internal static IEnumerable<PropPlacement> Pumpkins(int count, float x, float z) => Pyramid(PropKind.Pumpkin, Pumpkin, PumpkinPitch, count, x, z);

        internal static IEnumerable<PropPlacement> Stack(PropKind kind, float height, int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => Spook(kind, x, z, y0 + i * height, i % 2));

        /// <summary>A plinth of books with something on top.</summary>
        internal static IEnumerable<PropPlacement> OnBooks(PropKind kind, int books, float x, float z) =>
            Stack(PropKind.Book, Book, books, x, z).Append(Spook(kind, x, z, books * Book));

        /// <summary>A jack-o'-lantern with a small pumpkin on its head.</summary>
        internal static IEnumerable<PropPlacement> CrownedJack(float x, float z, int variant = 0)
        {
            yield return Spook(PropKind.JackOLantern, x, z, 0f, variant);
            yield return Spook(PropKind.Pumpkin, x, z, JackOLantern, 1 - variant);
        }

        /// <summary>New: the pumpkin. A pumpkin pyramid, two more in front, candles at the sides.</summary>
        public static PropPlacement[] PumpkinPyramid() =>
            Pumpkins(3, 0f, 0.35f).Concat(Row(PropKind.Pumpkin, -0.3f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Candle, 0.35f, -0.85f, -0.7f, 0.7f, 0.85f)).ToArray();

        /// <summary>Four pumpkin towers, candles in front.</summary>
        public static PropPlacement[] PumpkinTowers() =>
            new[] { -0.72f, -0.24f, 0.24f, 0.72f }.SelectMany(x => Stack(PropKind.Pumpkin, Pumpkin, 2, x, 0.35f))
                .Concat(Row(PropKind.Candle, -0.25f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>New: the skull. Skulls on book plinths, two pumpkins in front.</summary>
        public static PropPlacement[] SkullPlinths() =>
            new[] { -0.72f, -0.24f, 0.24f, 0.72f }.SelectMany(x => OnBooks(PropKind.Skull, 1, x, 0.4f))
                .Concat(Row(PropKind.Pumpkin, -0.3f, -0.45f, 0.45f)).ToArray();

        /// <summary>Candles along the back desk; pumpkin towers at the main desk's sides, skulls between.</summary>
        public static PropPlacement[] CandlesOnTheBackDesk() =>
            Row(PropKind.Candle, 0f, -0.5f, -0.25f, 0f, 0.25f, 0.5f).Select(OnBack)
                .Concat(Stack(PropKind.Pumpkin, Pumpkin, 3, -0.8f, 0.3f)).Concat(Stack(PropKind.Pumpkin, Pumpkin, 3, 0.8f, 0.3f))
                .Concat(Row(PropKind.Skull, -0.1f, -0.28f, 0.28f)).ToArray();

        /// <summary>Hard: a skull pyramid behind a row of pumpkins, candles at the corners.</summary>
        public static PropPlacement[] SkullPyramid() =>
            Pyramid(PropKind.Skull, Skull, SkullPitch, 3, 0f, 0.4f)
                .Concat(Row(PropKind.Pumpkin, -0.25f, -0.63f, -0.21f, 0.21f, 0.63f))
                .Concat(Row(PropKind.Candle, 0.55f, -0.85f, 0.85f)).Concat(Row(PropKind.Candle, -0.6f, -0.85f, 0.85f)).ToArray();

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
                .Concat(Row(PropKind.CandleTrio, 0.4f, -0.75f, -0.45f, 0.45f, 0.75f))
                .Concat(Row(PropKind.Pumpkin, -0.2f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Candles on the back desk; candle trios at the main desk's sides, a pumpkin pyramid between.</summary>
        public static PropPlacement[] SkullsOnTheBackDesk() =>
            Row(PropKind.Candle, 0f, -0.58f, -0.34f, 0.34f, 0.58f).Select(OnBack)
                .Concat(Row(PropKind.CandleTrio, 0.3f, -0.82f, 0.82f))
                .Concat(Pumpkins(2, 0f, 0.25f)).ToArray();

        /// <summary>Hard: a pumpkin wall two high across the desk, candle trios hiding behind it.</summary>
        public static PropPlacement[] PumpkinWall() =>
            new[] { -0.84f, -0.42f, 0f, 0.42f, 0.84f }.SelectMany(x => Stack(PropKind.Pumpkin, Pumpkin, 2, x, -0.1f))
                .Concat(Row(PropKind.CandleTrio, 0.5f, -0.5f, 0f, 0.5f)).Concat(Row(PropKind.Candle, 0.55f, -0.85f, 0.85f)).ToArray();

        /// <summary>New: the jack-o'-lantern. Three crowned jack-o'-lanterns at the back, candles in front.</summary>
        public static PropPlacement[] Jacks() =>
            CrownedJack(-0.66f, 0.38f).Concat(CrownedJack(0f, 0.38f, 1)).Concat(CrownedJack(0.66f, 0.38f))
                .Concat(Row(PropKind.Candle, -0.3f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>Jack-o'-lantern totems (jack, pumpkin, skull), candle trios and pumpkins in front.</summary>
        public static PropPlacement[] JackTotems() =>
            new[] { -0.5f, 0.5f }.SelectMany(x => CrownedJack(x, 0.38f).Append(Spook(PropKind.Skull, x, 0.38f, JackOLantern + Pumpkin)))
                .Concat(Row(PropKind.CandleTrio, -0.25f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.Pumpkin, -0.6f, -0.45f, 0.45f)).ToArray();
    }
}
