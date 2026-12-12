using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 11 (Toy Room, levels 251–275; rooms 9–12 spec §5): the level assets and their list (layouts in
    /// Room11Layouts). Written through LevelAssetWriter, so each is validated. Safe to re-run. After changing a
    /// layout, re-run SMASH_BOT_ROOMS=11 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room11LevelBuilder
    {
        private const int Room = 11;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;
        private const Difficulty F = Difficulty.Feast;

        [MenuItem("Smash/Build Room 11 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(ToyRoomBuilder.ThemePath) ?? ToyRoomBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R11_L251", room, 6, N, Room11Layouts.BlockRow()),
                Write("R11_L252", room, 8, N, Room11Layouts.BlockTowers()),
                Write("R11_L253", room, 7, N, Room11Layouts.GemDice()),
                Write("R11_L254", room, 10, N, Room11Layouts.GemsOnTheBackDesk(), backDesk: true),
                Write("R11_L255", room, 6, H, Room11Layouts.BlockPyramid()),
                Write("R11_L256", room, 6, N, Room11Layouts.Pillows()),
                Write("R11_L257", room, 8, N, Room11Layouts.PillowFort()),
                Write("R11_L258", room, 7, N, Room11Layouts.DominoRuns()),
                Write("R11_L259", room, 9, N, Room11Layouts.BlocksOnTheBackDesk(), backDesk: true),
                Write("R11_L260", room, 5, H, Room11Layouts.PillowFortress()),
                Write("R11_L261", room, 7, N, Room11Layouts.Parcels()),
                Write("R11_L262", room, 7, N, Room11Layouts.ParcelPiles()),
                Write("R11_L263", room, 9, N, Room11Layouts.PawnsOnTheBackDesk(), backDesk: true),
                Write("R11_L264", room, 7, N, Room11Layouts.ToyBox()),
                Write("R11_L265", room, 6, H, Room11Layouts.BlockCastle()),
                Write("R11_L266", room, 6, N, Room11Layouts.DominoWall()),
                Write("R11_L267", room, 7, N, Room11Layouts.Sleepover()),
                Write("R11_L268", room, 10, N, Room11Layouts.ParcelsBesideTheBackDesk(), backDesk: true),
                Write("R11_L269", room, 7, N, Room11Layouts.GameNight()),
                Write("R11_L270", room, 5, H, Room11Layouts.BigTower()),
                Write("R11_L271", room, 8, N, Room11Layouts.ToysEverywhere()),
                Write("R11_L272", room, 10, N, Room11Layouts.MeeplesOnTheBackDesk(), backDesk: true),
                Write("R11_L273", room, 7, N, Room11Layouts.BlockBridge()),
                Write("R11_L274", room, 9, N, Room11Layouts.ToyShelf()),
                Write("R11_L275", room, 10, H, Room11Layouts.ToyRoomFinale(), backDesk: true),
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
