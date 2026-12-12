using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 6 (Garden, levels 126–150; rooms 6–8 spec §5): the level assets and their list (layouts in Room6Layouts).
    /// Feasts get extra shots, as in the Kitchen. Written through LevelAssetWriter, so each is validated. Safe to re-run.
    /// After changing a layout, re-run SMASH_BOT_ROOMS=6 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room6LevelBuilder
    {
        private const int Room = 6;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;
        private const Difficulty F = Difficulty.Feast;

        [MenuItem("Smash/Build Room 6 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(GardenBuilder.ThemePath) ?? GardenBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R6_L126", room, 5, N, Room6Layouts.MuffinPies()),
                Write("R6_L127", room, 14, F, Room6Layouts.BakeSale()),
                Write("R6_L128", room, 5, N, Room6Layouts.LoafRow()),
                Write("R6_L129", room, 10, N, Room6Layouts.MuffinsOnTheBackDesk(), backDesk: true),
                Write("R6_L130", room, 6, H, Room6Layouts.PieFortress()),
                Write("R6_L131", room, 6, N, Room6Layouts.BaguetteBridge()),
                Write("R6_L132", room, 6, N, Room6Layouts.WaffleTowers()),
                Write("R6_L133", room, 14, F, Room6Layouts.Brunch()),
                Write("R6_L134", room, 9, N, Room6Layouts.WafflesOnTheBackDesk(), backDesk: true),
                Write("R6_L135", room, 5, H, Room6Layouts.BreadWall()),
                Write("R6_L136", room, 7, N, Room6Layouts.Thermoses()),
                Write("R6_L137", room, 5, N, Room6Layouts.PicnicRows()),
                Write("R6_L138", room, 15, F, Room6Layouts.GardenParty()),
                Write("R6_L139", room, 9, N, Room6Layouts.CroissantsOnTheBackDesk(), backDesk: true),
                Write("R6_L140", room, 5, H, Room6Layouts.ThermosGuards()),
                Write("R6_L141", room, 5, N, Room6Layouts.BottleBowling()),
                Write("R6_L142", room, 5, N, Room6Layouts.WineAndBread()),
                Write("R6_L143", room, 15, F, Room6Layouts.WineAndCheese()),
                Write("R6_L144", room, 9, N, Room6Layouts.BottlesBesideTheBackDesk(), backDesk: true),
                Write("R6_L145", room, 5, H, Room6Layouts.BottleWall()),
                Write("R6_L146", room, 7, N, Room6Layouts.PicnicBaskets()),
                Write("R6_L147", room, 9, N, Room6Layouts.BasketsBesideTheBackDesk(), backDesk: true),
                Write("R6_L148", room, 16, F, Room6Layouts.GrandPicnic()),
                Write("R6_L149", room, 5, N, Room6Layouts.EverythingGarden()),
                Write("R6_L150", room, 6, H, Room6Layouts.GardenFinale(), backDesk: true),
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
