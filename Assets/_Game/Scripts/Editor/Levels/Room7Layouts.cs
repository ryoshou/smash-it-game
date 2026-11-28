using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using UnityEngine;
using static Game.Editor.LayoutKit;

namespace Game.Editor
{
    /// <summary>
    /// Room 7 (Game Night) layouts, levels 151–162 (rooms 6–8 spec §5): the die arrives at 151, the domino at 153, the
    /// meeple at 156, the pawn at 161. Dominoes stand thin side to the player, so a hit topples a lane away from you and
    /// its last tile drops off the back; dice stack into towers and pyramids. Every 5th level is Hard; every prop a target.
    /// </summary>
    internal static partial class Room7Layouts
    {
        private const float LanePitch = 0.3f;     // under a domino's height, so each one reaches the next
        private const float DicePitch = 0.2f;
        private const float WallPitch = 0.26f;    // dominoes side by side in a wall

        internal static PropPlacement Piece(PropKind kind, float x, float z, float y = 0f, int variant = 0, float yaw = 0f) =>
            Prop(kind, x, y, z, variant, yaw);

        /// <summary>A lane of dominoes from z0 towards the back, each a tile's reach from the last.</summary>
        internal static IEnumerable<PropPlacement> Lane(float x, float z0, int count) =>
            Enumerable.Range(0, count).Select(i => Piece(PropKind.Domino, x, z0 + i * LanePitch, 0f, i % 4));

        /// <summary>Dominoes side by side across x, a wall that falls one tile at a time.</summary>
        internal static IEnumerable<PropPlacement> DominoWall(int count, float z) =>
            Enumerable.Range(0, count).Select(i => Piece(PropKind.Domino, (i - (count - 1) / 2f) * WallPitch, z, 0f, i % 4));

        internal static IEnumerable<PropPlacement> DiceTower(int count, float x, float z, float y0 = 0f) =>
            Enumerable.Range(0, count).Select(i => Piece(PropKind.Die, x, z, y0 + i * Die, i % 4));

        /// <summary>A dice pyramid, rows of count, count-1, ... 1 across x.</summary>
        internal static IEnumerable<PropPlacement> DicePyramid(int count, float x, float z)
        {
            for (int row = 0; row < count; row++)
                for (int i = 0; i < count - row; i++)
                    yield return Piece(PropKind.Die, x + (i - (count - 1 - row) / 2f) * DicePitch, z, row * Die, (i + row) % 4);
        }

        internal static IEnumerable<PropPlacement> Row(PropKind kind, float z, params float[] xs) =>
            xs.Select((x, i) => Piece(kind, x, z, 0f, i % 4));

        /// <summary>Each piece standing on a two-dice pedestal.</summary>
        internal static IEnumerable<PropPlacement> OnPedestals(PropKind kind, float z, params float[] xs) =>
            xs.SelectMany((x, i) => DiceTower(2, x, z).Append(Piece(kind, x, z, 2f * Die, i % 4)));

        /// <summary>An S of dominoes from the front to the back, each turned along the curve.</summary>
        internal static IEnumerable<PropPlacement> SCurve(float x, float width, int count)
        {
            const float z0 = -0.55f, z1 = 0.6f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float z = Mathf.Lerp(z0, z1, t);
                float dx = width * Mathf.Sin(2f * Mathf.PI * t);
                float slope = width * 2f * Mathf.PI * Mathf.Cos(2f * Mathf.PI * t) / (z1 - z0);
                yield return Piece(PropKind.Domino, x + dx, z, 0f, i % 4, Mathf.Atan(slope) * Mathf.Rad2Deg);
            }
        }

        /// <summary>New: the die. Two dice pyramids at the back.</summary>
        public static PropPlacement[] DicePyramids() => DicePyramid(3, -0.5f, 0.3f).Concat(DicePyramid(3, 0.5f, 0.3f)).ToArray();

        /// <summary>Five dice towers across the back.</summary>
        public static PropPlacement[] DiceTowers() =>
            new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f }.SelectMany(x => DiceTower(3, x, 0.35f)).ToArray();

        /// <summary>New: the domino. Three lanes, each ending at a die it pushes off the back.</summary>
        public static PropPlacement[] DominoLanes() =>
            new[] { -0.6f, 0f, 0.6f }.SelectMany(x => Lane(x, -0.5f, 4).Append(Piece(PropKind.Die, x, 0.66f))).ToArray();

        /// <summary>Dice along the back desk; domino lanes at the main desk's sides, a dice tower in front.</summary>
        public static PropPlacement[] DiceOnTheBackDesk() =>
            Row(PropKind.Die, 0f, -0.6f, -0.3f, 0f, 0.3f, 0.6f).Select(OnBack)
                .Concat(Lane(-0.78f, -0.45f, 4)).Concat(Lane(0.78f, -0.45f, 4))
                .Concat(DiceTower(2, 0f, -0.3f)).ToArray();

        /// <summary>Hard: a domino wall across the desk, dice towers behind it.</summary>
        public static PropPlacement[] DominoWallTowers() =>
            DominoWall(7, -0.1f).Concat(new[] { -0.5f, 0f, 0.5f }.SelectMany(x => DiceTower(3, x, 0.45f))).ToArray();

        /// <summary>New: the meeple. Two ranks of meeples at the back, dice towers in front.</summary>
        public static PropPlacement[] MeepleRanks() =>
            Row(PropKind.Meeple, 0.25f, -0.72f, -0.36f, 0f, 0.36f, 0.72f).Concat(Row(PropKind.Meeple, 0.55f, -0.72f, -0.36f, 0f, 0.36f, 0.72f))
                .Concat(DiceTower(2, -0.6f, -0.3f)).Concat(DiceTower(2, 0.6f, -0.3f)).ToArray();

        /// <summary>Meeples on dice pedestals.</summary>
        public static PropPlacement[] MeeplePedestals() =>
            OnPedestals(PropKind.Meeple, 0.35f, -0.8f, -0.4f, 0f, 0.4f, 0.8f).ToArray();

        /// <summary>Meeples on the back desk; domino lanes at the main desk's sides, a small dice pyramid between.</summary>
        public static PropPlacement[] MeeplesOnTheBackDesk() =>
            Row(PropKind.Meeple, 0f, -0.6f, -0.3f, 0f, 0.3f, 0.6f).Select(OnBack)
                .Concat(Lane(-0.8f, -0.45f, 4)).Concat(Lane(0.8f, -0.45f, 4))
                .Concat(DicePyramid(2, 0f, 0.1f)).ToArray();

        /// <summary>The long chain: three lanes of five from the front edge to the back, meeples waiting in front.</summary>
        public static PropPlacement[] LongChains() =>
            new[] { -0.55f, 0f, 0.55f }.SelectMany(x => Lane(x, -0.6f, 5))
                .Concat(Row(PropKind.Meeple, -0.6f, -0.82f, -0.28f, 0.28f, 0.82f).Take(3)).ToArray();

        /// <summary>Hard: the meeple fortress, two ranks of meeples behind a domino wall.</summary>
        public static PropPlacement[] MeepleFortress() =>
            DominoWall(7, -0.2f)
                .Concat(Row(PropKind.Meeple, 0.25f, -0.6f, -0.2f, 0.2f, 0.6f)).Concat(Row(PropKind.Meeple, 0.55f, -0.6f, -0.2f, 0.2f, 0.6f)).ToArray();

        /// <summary>New: the pawn. Two ranks of pawns like a chessboard's, dice towers in front.</summary>
        public static PropPlacement[] PawnRanks() =>
            Row(PropKind.Pawn, 0.25f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f)
                .Concat(Row(PropKind.Pawn, 0.55f, -0.75f, -0.45f, -0.15f, 0.15f, 0.45f, 0.75f))
                .Concat(DiceTower(2, -0.5f, -0.3f)).Concat(DiceTower(2, 0.5f, -0.3f)).ToArray();

        /// <summary>Pawns on dice pedestals, two meeples guarding the front.</summary>
        public static PropPlacement[] PawnPedestals() =>
            OnPedestals(PropKind.Pawn, 0.35f, -0.8f, -0.4f, 0f, 0.4f, 0.8f)
                .Concat(Row(PropKind.Meeple, -0.3f, -0.3f, 0.3f)).ToArray();
    }
}
