using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>Room 11 (Toy Room) layouts, levels 264–275: walls, castles and the room's finale.</summary>
    internal static partial class Room11Layouts
    {
        /// <summary>The toy box: a block wall four wide and three high, meeples and a gem die in front.</summary>
        public static PropPlacement[] ToyBox() =>
            Wall(PropKind.ToyBlock, ToyBlock, BlockPitch, 4, 3, 0f, 0.35f)
                .Concat(Row(PropKind.Meeple, -0.25f, -0.7f, 0.7f))
                .Append(P(PropKind.GemDie, 0f, -0.25f)).ToArray();

        /// <summary>Hard: the block castle, a wall five wide with pawns on its battlements, gem dice outside.</summary>
        public static PropPlacement[] BlockCastle() =>
            Wall(PropKind.ToyBlock, ToyBlock, BlockPitch, 5, 2, 0f, 0.35f)
                .Concat(RowOn(PropKind.Pawn, 2 * ToyBlock, 0.35f, -0.58f, 0f, 0.58f))
                .Concat(Row(PropKind.GemDie, -0.2f, -0.75f, 0.75f)).ToArray();

        /// <summary>A domino wall at the back, gem dice on blocks before it, pawns in front.</summary>
        public static PropPlacement[] DominoWall() =>
            Room7Layouts.DominoWall(6, 0.3f)
                .Concat(Row(PropKind.ToyBlock, -0.1f, -0.5f, 0f, 0.5f))
                .Concat(RowOn(PropKind.GemDie, ToyBlock, -0.1f, -0.5f, 0f, 0.5f))
                .Concat(Row(PropKind.Pawn, -0.45f, -0.25f, 0.25f)).ToArray();

        /// <summary>The sleepover: meeples asleep on pillows, block-topped parcels, a gem die and dice in front.</summary>
        public static PropPlacement[] Sleepover() =>
            Row(PropKind.Pillow, 0.35f, -0.6f, 0f, 0.6f)
                .Concat(RowOn(PropKind.Meeple, Pillow, 0.35f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.Parcel, -0.15f, -0.5f, 0.5f))
                .Concat(RowOn(PropKind.ToyBlock, Parcel, -0.15f, -0.5f, 0.5f))
                .Append(P(PropKind.GemDie, 0f, -0.15f))
                .Concat(Row(PropKind.Die, -0.5f, -0.3f, 0.3f)).ToArray();

        /// <summary>Gem dice along the back desk; parcel piles at the main desk's sides, blocks and meeples between.</summary>
        public static PropPlacement[] ParcelsBesideTheBackDesk() =>
            Row(PropKind.GemDie, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.74f, 0.74f }.SelectMany(x => Stack(PropKind.Parcel, Parcel, 2, x, 0.3f)))
                .Concat(Row(PropKind.ToyBlock, -0.2f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Meeple, -0.5f, -0.6f, 0.6f)).ToArray();

        /// <summary>Game night in the toy room: board houses at the back, two dice towers, pawns in front.</summary>
        public static PropPlacement[] GameNight() =>
            Row(PropKind.BoardHouse, 0.35f, -0.6f, -0.2f, 0.2f, 0.6f)
                .Concat(Room7Layouts.DiceTower(3, -0.4f, 0f)).Concat(Room7Layouts.DiceTower(3, 0.4f, 0f))
                .Concat(Row(PropKind.Pawn, -0.35f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Hard: the big tower, five blocks and a gem die between parcel piles, meeples in front.</summary>
        public static PropPlacement[] BigTower() =>
            Stack(PropKind.ToyBlock, ToyBlock, 5, 0f, 0.3f).Append(P(PropKind.GemDie, 0f, 0.3f, 5 * ToyBlock))
                .Concat(new[] { -0.6f, 0.6f }.SelectMany(x => Stack(PropKind.Parcel, Parcel, 3, x, 0.3f)))
                .Concat(Row(PropKind.Meeple, -0.3f, -0.3f, 0.3f)).ToArray();

        /// <summary>Toys everywhere: a block pyramid, a pillow pile with a meeple, gem dice and pawns.</summary>
        public static PropPlacement[] ToysEverywhere() =>
            Pyramid(PropKind.ToyBlock, ToyBlock, BlockPitch, 3, -0.5f, 0.35f)
                .Concat(Stack(PropKind.Pillow, Pillow, 2, 0.55f, 0.3f)).Append(P(PropKind.Meeple, 0.55f, 0.3f, 2 * Pillow))
                .Concat(Row(PropKind.GemDie, -0.15f, -0.2f, 0.2f))
                .Concat(Row(PropKind.Pawn, -0.4f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Meeples along the back desk; gem-topped block towers at the main desk's sides, a parcel and pawns between.</summary>
        public static PropPlacement[] MeeplesOnTheBackDesk() =>
            Row(PropKind.Meeple, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.ToyBlock, ToyBlock, 2, x, 0.3f)
                    .Append(P(PropKind.GemDie, x, 0.3f, 2 * ToyBlock))))
                .Append(P(PropKind.Parcel, 0f, -0.3f))
                .Concat(Row(PropKind.Pawn, -0.3f, -0.45f, 0.45f)).ToArray();

        /// <summary>The block bridge: a pillow laid across two block towers, a gem die on it, blocks and meeples around.</summary>
        public static PropPlacement[] BlockBridge() =>
            Stack(PropKind.ToyBlock, ToyBlock, 2, -0.3f, 0.35f).Concat(Stack(PropKind.ToyBlock, ToyBlock, 2, 0.3f, 0.35f))
                .Append(P(PropKind.Pillow, 0f, 0.35f, 2 * ToyBlock))
                .Append(P(PropKind.GemDie, 0f, 0.35f, 2 * ToyBlock + Pillow))
                .Concat(Row(PropKind.ToyBlock, 0.35f, -0.8f, 0.8f))
                .Concat(Row(PropKind.Meeple, -0.25f, -0.5f, 0f, 0.5f)).ToArray();

        /// <summary>The toy shelf: parcels each with a block and a gem die on top, pawns and dice in front.</summary>
        public static PropPlacement[] ToyShelf() =>
            Row(PropKind.Parcel, 0.35f, -0.5f, 0f, 0.5f)
                .Concat(RowOn(PropKind.ToyBlock, Parcel, 0.35f, -0.5f, 0f, 0.5f))
                .Concat(RowOn(PropKind.GemDie, Parcel + ToyBlock, 0.35f, -0.5f, 0f, 0.5f))
                .Concat(Row(PropKind.Pawn, -0.2f, -0.75f, -0.25f, 0.25f, 0.75f))
                .Concat(Row(PropKind.Die, -0.5f, -0.4f, 0.4f)).ToArray();

        /// <summary>Hard finale: blocks along the back desk; meeples on pillow piles at the sides, gem dice, pawns, dice.</summary>
        public static PropPlacement[] ToyRoomFinale() =>
            Row(PropKind.ToyBlock, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.Pillow, Pillow, 2, x, 0.3f)
                    .Append(P(PropKind.Meeple, x, 0.3f, 2 * Pillow))))
                .Concat(Row(PropKind.GemDie, 0.3f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Pawn, -0.3f, -0.4f, 0f, 0.4f))
                .Concat(Row(PropKind.Die, -0.55f, -0.2f, 0.2f)).ToArray();
    }
}
