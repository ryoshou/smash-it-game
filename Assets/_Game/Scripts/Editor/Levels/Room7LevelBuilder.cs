using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 7 (Game Night, levels 151–175; rooms 6–8 spec §5): the level assets and their list (layouts in
    /// Room7Layouts). Written through LevelAssetWriter, so each is validated. Safe to re-run. After changing a layout,
    /// re-run SMASH_BOT_ROOMS=7 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room7LevelBuilder
    {
        private const int Room = 7;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;

        [MenuItem("Smash/Build Room 7 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(GameNightBuilder.ThemePath) ?? GameNightBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R7_L151", room, 5, N, Room7Layouts.DicePyramids()),
                Write("R7_L152", room, 8, N, Room7Layouts.DiceTowers()),
                Write("R7_L153", room, 6, N, Room7Layouts.DominoLanes()),
                Write("R7_L154", room, 9, N, Room7Layouts.DiceOnTheBackDesk(), backDesk: true),
                Write("R7_L155", room, 5, H, Room7Layouts.DominoWallTowers()),
                Write("R7_L156", room, 6, N, Room7Layouts.MeepleRanks()),
                Write("R7_L157", room, 7, N, Room7Layouts.MeeplePedestals()),
                Write("R7_L158", room, 8, N, Room7Layouts.MeeplesOnTheBackDesk(), backDesk: true),
                Write("R7_L159", room, 7, N, Room7Layouts.LongChains()),
                Write("R7_L160", room, 5, H, Room7Layouts.MeepleFortress()),
                Write("R7_L161", room, 6, N, Room7Layouts.PawnRanks()),
                Write("R7_L162", room, 8, N, Room7Layouts.PawnPedestals()),
                Write("R7_L163", room, 10, N, Room7Layouts.PawnsOnTheBackDesk(), backDesk: true),
                Write("R7_L164", room, 5, N, Room7Layouts.DominoCurves()),
                Write("R7_L165", room, 6, H, Room7Layouts.PawnGuard()),
                Write("R7_L166", room, 6, N, Room7Layouts.Village()),
                Write("R7_L167", room, 5, N, Room7Layouts.VillageOnDice()),
                Write("R7_L168", room, 9, N, Room7Layouts.HousesOnTheBackDesk(), backDesk: true),
                Write("R7_L169", room, 9, N, Room7Layouts.GameShelf()),
                Write("R7_L170", room, 5, H, Room7Layouts.ChainIntoThePyramid()),
                Write("R7_L171", room, 7, N, Room7Layouts.BoardGameNight()),
                Write("R7_L172", room, 8, N, Room7Layouts.PiecesOnTheBackDesk(), backDesk: true),
                Write("R7_L173", room, 6, N, Room7Layouts.DominoField()),
                Write("R7_L174", room, 8, N, Room7Layouts.GreatestPieces()),
                Write("R7_L175", room, 10, H, Room7Layouts.GameNightFinale(), backDesk: true),
            };
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            return list;
        }

        private static LevelDef Write(string id, RoomTheme room, int shots, Difficulty difficulty, PropPlacement[] props,
            bool backDesk = false) =>
            LevelAssetWriter.Write(GameLevelListBuilder.RoomFolder(Room), id, room, shots, difficulty, props, backDesk);
    }
}
