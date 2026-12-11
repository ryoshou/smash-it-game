using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 9 (Diner, levels 201–225; rooms 9–12 spec §5): the level assets and their list (layouts in
    /// Room9Layouts). Written through LevelAssetWriter, so each is validated. Safe to re-run. After changing a
    /// layout, re-run SMASH_BOT_ROOMS=9 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room9LevelBuilder
    {
        private const int Room = 9;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;
        private const Difficulty F = Difficulty.Feast;

        [MenuItem("Smash/Build Room 9 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(DinerBuilder.ThemePath) ?? DinerBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R9_L201", room, 5, N, Room9Layouts.CondimentRow()),
                Write("R9_L202", room, 6, N, Room9Layouts.BurgerBar()),
                Write("R9_L203", room, 5, N, Room9Layouts.SpiceTowers()),
                Write("R9_L204", room, 8, N, Room9Layouts.SpicesOnTheBackDesk(), backDesk: true),
                Write("R9_L205", room, 6, H, Room9Layouts.SpicePyramid()),
                Write("R9_L206", room, 7, N, Room9Layouts.SoupBowls()),
                Write("R9_L207", room, 7, N, Room9Layouts.LunchRush()),
                Write("R9_L208", room, 5, N, Room9Layouts.MenuLines()),
                Write("R9_L209", room, 9, N, Room9Layouts.MenusOnTheBackDesk(), backDesk: true),
                Write("R9_L210", room, 5, H, Room9Layouts.OrderWindow()),
                Write("R9_L211", room, 6, N, Room9Layouts.StockPots()),
                Write("R9_L212", room, 6, N, Room9Layouts.StackedPots()),
                Write("R9_L213", room, 9, N, Room9Layouts.BowlsOnTheBackDesk(), backDesk: true),
                Write("R9_L214", room, 5, N, Room9Layouts.BluePlates()),
                Write("R9_L215", room, 5, H, Room9Layouts.BluePlatePyramid()),
                Write("R9_L216", room, 7, N, Room9Layouts.SoupKitchen()),
                Write("R9_L217", room, 6, N, Room9Layouts.CondimentTowers()),
                Write("R9_L218", room, 9, N, Room9Layouts.MustardOnTheBackDesk(), backDesk: true),
                Write("R9_L219", room, 6, N, Room9Layouts.DinerCounter()),
                Write("R9_L220", room, 5, H, Room9Layouts.BigOrder()),
                Write("R9_L221", room, 5, N, Room9Layouts.MilkshakeBar()),
                Write("R9_L222", room, 6, N, Room9Layouts.JarsOnTheBackDesk(), backDesk: true),
                Write("R9_L223", room, 6, N, Room9Layouts.EverythingOnTheMenu()),
                Write("R9_L224", room, 6, N, Room9Layouts.SpiceWall()),
                Write("R9_L225", room, 10, H, Room9Layouts.DinerFinale(), backDesk: true),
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
