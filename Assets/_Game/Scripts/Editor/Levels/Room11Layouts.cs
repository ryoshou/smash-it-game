using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;
using static Game.Editor.MoreLayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 11 (Toy Room) layouts, levels 251–263 (rooms 9–12 spec §5): toy blocks arrive at 251, gem dice at 253,
    /// pillows at 256, parcels at 261. Block towers, pillow forts and the game-night pieces. Every 5th level is Hard;
    /// every prop is a target.
    /// </summary>
    internal static partial class Room11Layouts
    {
        private const float BlockPitch = 0.29f;

        /// <summary>New: the toy block. A row of blocks, two little towers, meeples in front.</summary>
        public static PropPlacement[] BlockRow() =>
            Row(PropKind.ToyBlock, 0.35f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f)
                .Concat(Stack(PropKind.ToyBlock, ToyBlock, 2, -0.3f, 0f)).Concat(Stack(PropKind.ToyBlock, ToyBlock, 2, 0.3f, 0f))
                .Concat(Row(PropKind.Meeple, -0.35f, -0.5f, 0f, 0.5f)).ToArray();

        /// <summary>Three block towers, pawns and dice in front.</summary>
        public static PropPlacement[] BlockTowers() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => Stack(PropKind.ToyBlock, ToyBlock, 3, x, 0.35f))
                .Concat(Row(PropKind.Pawn, -0.2f, -0.3f, 0.3f))
                .Concat(Row(PropKind.Die, -0.2f, -0.75f, 0.75f)).ToArray();

        /// <summary>New: the gem die. Two rows of gem dice, three more on blocks in front.</summary>
        public static PropPlacement[] GemDice() =>
            Row(PropKind.GemDie, 0.4f, -0.6f, -0.3f, 0f, 0.3f, 0.6f)
                .Concat(Row(PropKind.GemDie, 0.05f, -0.45f, -0.15f, 0.15f, 0.45f))
                .Concat(Row(PropKind.ToyBlock, -0.3f, -0.6f, 0f, 0.6f))
                .Concat(RowOn(PropKind.GemDie, ToyBlock, -0.3f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Gem dice along the back desk; block towers at the main desk's sides, meeples and a die between.</summary>
        public static PropPlacement[] GemsOnTheBackDesk() =>
            Row(PropKind.GemDie, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.ToyBlock, ToyBlock, 2, x, 0.3f)))
                .Concat(Row(PropKind.Meeple, -0.25f, -0.3f, 0.3f))
                .Append(P(PropKind.Die, 0f, -0.25f)).ToArray();

        /// <summary>Hard: the block pyramid, four rows with a gem die on top, pawns at the ends.</summary>
        public static PropPlacement[] BlockPyramid() =>
            Pyramid(PropKind.ToyBlock, ToyBlock, BlockPitch, 4, 0f, 0.35f)
                .Append(P(PropKind.GemDie, 0f, 0.35f, 4 * ToyBlock))
                .Concat(Row(PropKind.Pawn, -0.1f, -0.8f, 0.8f)).ToArray();

        /// <summary>New: the pillow. Three pillows each with a gem die on it, blocks and pawns in front.</summary>
        public static PropPlacement[] Pillows() =>
            Row(PropKind.Pillow, 0.3f, -0.6f, 0f, 0.6f)
                .Concat(RowOn(PropKind.GemDie, Pillow, 0.3f, -0.6f, 0f, 0.6f))
                .Concat(Row(PropKind.ToyBlock, -0.25f, -0.45f, 0f, 0.45f))
                .Concat(Row(PropKind.Pawn, -0.5f, -0.7f, 0.7f)).ToArray();

        /// <summary>The pillow fort: pillow piles at the sides, a block tower between, dice and meeples in front.</summary>
        public static PropPlacement[] PillowFort() =>
            new[] { -0.55f, 0.55f }.SelectMany(x => Stack(PropKind.Pillow, Pillow, 3, x, 0.3f))
                .Concat(Stack(PropKind.ToyBlock, ToyBlock, 2, 0f, 0.35f))
                .Concat(Row(PropKind.Die, -0.25f, -0.3f, 0f, 0.3f))
                .Concat(Row(PropKind.Meeple, -0.25f, -0.8f, 0.8f)).ToArray();

        /// <summary>Domino runs at the sides, a block tower between, pawns in front and gem dice at the back corners.</summary>
        public static PropPlacement[] DominoRuns() =>
            Room7Layouts.Lane(-0.5f, -0.3f, 3).Concat(Room7Layouts.Lane(0.5f, -0.3f, 3))
                .Concat(Stack(PropKind.ToyBlock, ToyBlock, 3, 0f, 0.3f))
                .Concat(Row(PropKind.Pawn, -0.4f, -0.15f, 0.15f))
                .Concat(Row(PropKind.GemDie, 0.5f, -0.85f, 0.85f)).ToArray();

        /// <summary>Blocks along the back desk; pillows with gem dice at the main desk's sides, pawns between.</summary>
        public static PropPlacement[] BlocksOnTheBackDesk() =>
            Row(PropKind.ToyBlock, 0f, -0.45f, -0.15f, 0.15f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.72f, 0.72f }.SelectMany(x => new[] { P(PropKind.Pillow, x, 0.3f), P(PropKind.GemDie, x, 0.3f, Pillow) }))
                .Concat(Row(PropKind.Pawn, -0.2f, -0.3f, 0f, 0.3f)).ToArray();

        /// <summary>Hard: the pillow fortress, four-pillow piles, a meeple on a block keep between, gem dice in front.</summary>
        public static PropPlacement[] PillowFortress() =>
            new[] { -0.6f, 0.6f }.SelectMany(x => Stack(PropKind.Pillow, Pillow, 4, x, 0.3f))
                .Concat(Stack(PropKind.ToyBlock, ToyBlock, 2, 0f, 0.35f)).Append(P(PropKind.Meeple, 0f, 0.35f, 2 * ToyBlock))
                .Concat(Row(PropKind.GemDie, -0.3f, -0.3f, 0.3f)).ToArray();

        /// <summary>New: the parcel. Three parcels, blocks on the outer two, meeples and gem dice in front.</summary>
        public static PropPlacement[] Parcels() =>
            Row(PropKind.Parcel, 0.3f, -0.55f, 0f, 0.55f)
                .Concat(RowOn(PropKind.ToyBlock, Parcel, 0.3f, -0.55f, 0.55f))
                .Concat(Row(PropKind.Meeple, -0.2f, -0.6f, -0.2f, 0.2f, 0.6f))
                .Concat(Row(PropKind.GemDie, -0.5f, -0.3f, 0.3f)).ToArray();

        /// <summary>Parcel piles at the sides, a block pyramid between, dice in front.</summary>
        public static PropPlacement[] ParcelPiles() =>
            Stack(PropKind.Parcel, Parcel, 3, -0.55f, 0.3f).Concat(Stack(PropKind.Parcel, Parcel, 3, 0.55f, 0.3f))
                .Concat(Pyramid(PropKind.ToyBlock, ToyBlock, BlockPitch, 2, 0f, 0.35f))
                .Concat(Row(PropKind.Die, -0.3f, -0.4f, 0f, 0.4f)).ToArray();

        /// <summary>Pawns along the back desk; parcel piles at the main desk's sides, blocks and a gem die between.</summary>
        public static PropPlacement[] PawnsOnTheBackDesk() =>
            Row(PropKind.Pawn, 0f, -0.45f, -0.27f, -0.09f, 0.09f, 0.27f, 0.45f).Select(OnBack)
                .Concat(new[] { -0.75f, 0.75f }.SelectMany(x => Stack(PropKind.Parcel, Parcel, 2, x, 0.3f)))
                .Concat(Row(PropKind.ToyBlock, -0.2f, -0.3f, 0.3f))
                .Append(P(PropKind.GemDie, 0f, -0.2f)).ToArray();
    }
}
