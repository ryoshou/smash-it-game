using System.Linq;
using Game.Levels;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 7 (Game Night) layouts, levels 163–175: the little house arrives at 166. S-curves of dominoes, villages on dice
    /// and the domino field; level 175 is the room finale on two desks (Hard).
    /// </summary>
    internal static partial class Room7Layouts
    {
        /// <summary>Pawns along the back desk; dice towers at the main desk's sides, a domino lane between.</summary>
        public static PropPlacement[] PawnsOnTheBackDesk() =>
            Row(PropKind.Pawn, 0f, -0.6f, -0.3f, 0f, 0.3f, 0.6f).Select(OnBack)
                .Concat(DiceTower(3, -0.8f, 0.3f)).Concat(DiceTower(3, 0.8f, 0.3f))
                .Concat(Lane(0f, -0.5f, 4)).ToArray();

        /// <summary>Two S-curves of dominoes, a pawn waiting at each end.</summary>
        public static PropPlacement[] DominoCurves() =>
            SCurve(-0.5f, 0.22f, 7).Concat(SCurve(0.5f, -0.22f, 7))
                .Concat(Row(PropKind.Pawn, 0.65f, -0.36f, 0.36f)).Concat(Row(PropKind.Pawn, 0f, -0.88f, 0.88f)).ToArray();

        /// <summary>Hard: a line of pawns guards three dice towers.</summary>
        public static PropPlacement[] PawnGuard() =>
            Row(PropKind.Pawn, -0.3f, -0.78f, -0.52f, -0.26f, 0f, 0.26f, 0.52f, 0.78f)
                .Concat(new[] { -0.5f, 0f, 0.5f }.SelectMany(x => DiceTower(3, x, 0.45f))).ToArray();

        /// <summary>New: the little house. A village of houses in two rows, dice in front.</summary>
        public static PropPlacement[] Village() =>
            Row(PropKind.BoardHouse, 0.2f, -0.72f, -0.36f, 0f, 0.36f, 0.72f).Concat(Row(PropKind.BoardHouse, 0.5f, -0.72f, -0.36f, 0f, 0.36f, 0.72f))
                .Concat(Row(PropKind.Die, -0.3f, -0.4f, 0f, 0.4f)).ToArray();

        /// <summary>Houses on dice pedestals at the back; two domino lanes run up to them.</summary>
        public static PropPlacement[] VillageOnDice() =>
            OnPedestals(PropKind.BoardHouse, 0.45f, -0.8f, -0.4f, 0f, 0.4f, 0.8f)
                .Concat(Lane(-0.4f, -0.6f, 3)).Concat(Lane(0.4f, -0.6f, 3)).ToArray();

        /// <summary>Houses along the back desk; hourglasses at the main desk's sides, domino lanes between.</summary>
        public static PropPlacement[] HousesOnTheBackDesk() =>
            Row(PropKind.BoardHouse, 0f, -0.6f, -0.3f, 0f, 0.3f, 0.6f).Select(OnBack)
                .Concat(Row(PropKind.Hourglass, 0.3f, -0.82f, 0.82f))
                .Concat(Lane(-0.3f, -0.45f, 4)).Concat(Lane(0.3f, -0.45f, 4)).ToArray();

        /// <summary>The game shelf: book stacks with dice towers on them, meeples in front.</summary>
        public static PropPlacement[] GameShelf() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => new[] { Prop(PropKind.Book, x, 0f, 0.35f), Prop(PropKind.Book, x, Book, 0.35f) }
                    .Concat(DiceTower(2, x, 0.35f, 2f * Book)))
                .Concat(Row(PropKind.Meeple, -0.3f, -0.6f, 0f, 0.6f)).ToArray();

        /// <summary>Hard: a single lane runs into a dice pyramid; pawns stand at the sides.</summary>
        public static PropPlacement[] ChainIntoThePyramid() =>
            Lane(0f, -0.6f, 3).Concat(DicePyramid(3, 0f, 0.45f))
                .Concat(Row(PropKind.Pawn, 0f, -0.75f, 0.75f)).Concat(Row(PropKind.Pawn, 0.45f, -0.75f, 0.75f)).ToArray();

        /// <summary>Board game night: houses, meeples, pawns and dice on the board.</summary>
        public static PropPlacement[] BoardGameNight() =>
            Row(PropKind.BoardHouse, 0.5f, -0.7f, -0.35f, 0.35f, 0.7f)
                .Concat(Row(PropKind.Meeple, 0.2f, -0.7f, -0.35f, 0.35f, 0.7f))
                .Concat(DiceTower(3, 0f, 0.4f))
                .Concat(Row(PropKind.Pawn, -0.25f, -0.5f, 0f, 0.5f))
                .Concat(Row(PropKind.Die, -0.55f, -0.25f, 0.25f)).ToArray();

        /// <summary>Dice and meeples on the back desk; domino lanes at the main desk's sides.</summary>
        public static PropPlacement[] PiecesOnTheBackDesk() =>
            Row(PropKind.Die, -0.15f, -0.6f, -0.3f, 0f, 0.3f, 0.6f).Concat(Row(PropKind.Meeple, 0.2f, -0.45f, 0f, 0.45f)).Select(OnBack)
                .Concat(Lane(-0.8f, -0.45f, 4)).Concat(Lane(0.8f, -0.45f, 4)).ToArray();

        /// <summary>The domino field: five lanes of five, front edge to back.</summary>
        public static PropPlacement[] DominoField() =>
            new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f }.SelectMany(x => Lane(x, -0.6f, 5)).ToArray();

        /// <summary>The greatest pieces: an S of dominoes, a village, pawns on pedestals and a dice pyramid.</summary>
        public static PropPlacement[] GreatestPieces() =>
            SCurve(0f, 0.2f, 6)
                .Concat(OnPedestals(PropKind.Pawn, 0.4f, -0.8f, 0.8f))
                .Concat(DicePyramid(2, -0.65f, -0.35f)).Concat(DicePyramid(2, 0.65f, -0.35f))
                .Concat(Row(PropKind.BoardHouse, 0.62f, -0.45f, 0.45f)).ToArray();

        /// <summary>Hard, the room finale on two desks: houses and meeples across the back desk, domino lanes at the main
        /// desk's sides and a dice pyramid with pawns between.</summary>
        public static PropPlacement[] GameNightFinale() =>
            Row(PropKind.BoardHouse, -0.1f, -0.5f, 0f, 0.5f).Concat(Row(PropKind.Meeple, 0.2f, -0.5f, 0f, 0.5f)).Select(OnBack)
                .Concat(Lane(-0.82f, -0.6f, 5)).Concat(Lane(0.82f, -0.6f, 5))
                .Concat(DicePyramid(3, 0f, 0.25f))
                .Concat(Row(PropKind.Pawn, -0.35f, -0.3f, 0.3f)).ToArray();
    }
}
