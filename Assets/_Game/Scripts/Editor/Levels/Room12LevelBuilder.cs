using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 12 (Farmers' Market, levels 276–300; rooms 9–12 spec §5): the level assets and their list (layouts in
    /// Room12Layouts). Written through LevelAssetWriter, so each is validated. Safe to re-run. After changing a
    /// layout, re-run SMASH_BOT_ROOMS=12 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room12LevelBuilder
    {
        private const int Room = 12;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;
        private const Difficulty F = Difficulty.Feast;

        [MenuItem("Smash/Build Room 12 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(MarketBuilder.ThemePath) ?? MarketBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R12_L276", room, 8, N, Room12Layouts.Crates()),
                Write("R12_L277", room, 5, N, Room12Layouts.Carrots()),
                Write("R12_L278", room, 6, N, Room12Layouts.OnionPyramids()),
                Write("R12_L279", room, 8, N, Room12Layouts.OnionsOnTheBackDesk(), backDesk: true),
                Write("R12_L280", room, 5, H, Room12Layouts.CrateStack()),
                Write("R12_L281", room, 6, N, Room12Layouts.Potatoes()),
                Write("R12_L282", room, 6, N, Room12Layouts.Lettuces()),
                Write("R12_L283", room, 5, N, Room12Layouts.VeggieStand()),
                Write("R12_L284", room, 9, N, Room12Layouts.PotatoesOnTheBackDesk(), backDesk: true),
                Write("R12_L285", room, 5, H, Room12Layouts.PotatoPyramid()),
                Write("R12_L286", room, 6, N, Room12Layouts.GrapeBunches()),
                Write("R12_L287", room, 7, N, Room12Layouts.FruitStall()),
                Write("R12_L288", room, 8, N, Room12Layouts.GrapesOnTheBackDesk(), backDesk: true),
                Write("R12_L289", room, 5, N, Room12Layouts.CarrotLines()),
                Write("R12_L290", room, 5, H, Room12Layouts.MarketWall()),
                Write("R12_L291", room, 7, N, Room12Layouts.Coolers()),
                Write("R12_L292", room, 6, N, Room12Layouts.Picnic()),
                Write("R12_L293", room, 10, N, Room12Layouts.ApplesOnTheBackDesk(), backDesk: true),
                Write("R12_L294", room, 5, N, Room12Layouts.Harvest()),
                Write("R12_L295", room, 6, H, Room12Layouts.CoolerFort()),
                Write("R12_L296", room, 6, N, Room12Layouts.WineAndCheese()),
                Write("R12_L297", room, 8, N, Room12Layouts.CarrotsOnTheBackDesk(), backDesk: true),
                Write("R12_L298", room, 7, N, Room12Layouts.MarketDay()),
                Write("R12_L299", room, 6, N, Room12Layouts.EverythingFresh()),
                Write("R12_L300", room, 10, H, Room12Layouts.GrandFinale(), backDesk: true),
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
