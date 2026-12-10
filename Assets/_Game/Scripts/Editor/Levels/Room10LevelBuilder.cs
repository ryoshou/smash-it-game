using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 10 (Bakery, levels 226–250; rooms 9–12 spec §5): the level assets and their list (layouts in
    /// Room10Layouts). Written through LevelAssetWriter, so each is validated. Safe to re-run. After changing a
    /// layout, re-run SMASH_BOT_ROOMS=10 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room10LevelBuilder
    {
        private const int Room = 10;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;
        private const Difficulty F = Difficulty.Feast;

        [MenuItem("Smash/Build Room 10 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(BakeryBuilder.ThemePath) ?? BakeryBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R10_L226", room, 6, N, Room10Layouts.MacaronRows()),
                Write("R10_L227", room, 6, N, Room10Layouts.CinnamonStacks()),
                Write("R10_L228", room, 13, F, Room10Layouts.PastryCase()),
                Write("R10_L229", room, 8, N, Room10Layouts.MacaronsOnTheBackDesk(), backDesk: true),
                Write("R10_L230", room, 6, H, Room10Layouts.MacaronTower()),
                Write("R10_L231", room, 7, N, Room10Layouts.CreamPuffs()),
                Write("R10_L232", room, 7, N, Room10Layouts.EggRows()),
                Write("R10_L233", room, 7, N, Room10Layouts.MixingBowls()),
                Write("R10_L234", room, 10, N, Room10Layouts.PuffsOnTheBackDesk(), backDesk: true),
                Write("R10_L235", room, 6, H, Room10Layouts.Croquembouche()),
                Write("R10_L236", room, 7, N, Room10Layouts.CookieTins()),
                Write("R10_L237", room, 8, N, Room10Layouts.TinTowers()),
                Write("R10_L238", room, 14, F, Room10Layouts.TeaParty()),
                Write("R10_L239", room, 9, N, Room10Layouts.RollsOnTheBackDesk(), backDesk: true),
                Write("R10_L240", room, 6, H, Room10Layouts.TinPyramid()),
                Write("R10_L241", room, 7, N, Room10Layouts.FlourSacks()),
                Write("R10_L242", room, 7, N, Room10Layouts.SacksOnGuard()),
                Write("R10_L243", room, 9, N, Room10Layouts.SacksBesideTheBackDesk(), backDesk: true),
                Write("R10_L244", room, 7, N, Room10Layouts.BreadBoard()),
                Write("R10_L245", room, 5, H, Room10Layouts.WeddingCake()),
                Write("R10_L246", room, 14, F, Room10Layouts.BakeSale()),
                Write("R10_L247", room, 9, N, Room10Layouts.CupcakesOnTheBackDesk(), backDesk: true),
                Write("R10_L248", room, 8, N, Room10Layouts.EggsAndBowls()),
                Write("R10_L249", room, 8, N, Room10Layouts.EverythingInTheCase()),
                Write("R10_L250", room, 10, H, Room10Layouts.BakeryFinale(), backDesk: true),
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
