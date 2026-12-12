using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes Room 8 (Haunted Hall, levels 176–200; rooms 6–8 spec §5): the level assets and their list (layouts in
    /// Room8Layouts). Level 200 is the game's grand finale. Written through LevelAssetWriter, so each is validated. Safe
    /// to re-run. After changing a layout, re-run SMASH_BOT_ROOMS=8 tools/unity/playtest-bot.sh.
    /// </summary>
    public static class Room8LevelBuilder
    {
        private const int Room = 8;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;

        [MenuItem("Smash/Build Room 8 Levels")]
        public static LevelList BuildAll()
        {
            Directory.CreateDirectory(GameLevelListBuilder.RoomFolder(Room));
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(HauntedHallBuilder.ThemePath) ?? HauntedHallBuilder.Build();
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(GameLevelListBuilder.RoomListPath(Room));
            list.levels = new[]
            {
                Write("R8_L176", room, 6, N, Room8Layouts.PumpkinPyramid()),
                Write("R8_L177", room, 10, N, Room8Layouts.PumpkinTowers()),
                Write("R8_L178", room, 8, N, Room8Layouts.SkullPlinths()),
                Write("R8_L179", room, 10, N, Room8Layouts.CandlesOnTheBackDesk(), backDesk: true),
                Write("R8_L180", room, 6, H, Room8Layouts.SkullPyramid()),
                Write("R8_L181", room, 7, N, Room8Layouts.CandleTrios()),
                Write("R8_L182", room, 6, N, Room8Layouts.CandleRows()),
                Write("R8_L183", room, 8, N, Room8Layouts.Altar()),
                Write("R8_L184", room, 10, N, Room8Layouts.SkullsOnTheBackDesk(), backDesk: true),
                Write("R8_L185", room, 10, H, Room8Layouts.PumpkinWall()),
                Write("R8_L186", room, 9, N, Room8Layouts.Jacks()),
                Write("R8_L187", room, 7, N, Room8Layouts.JackTotems()),
                Write("R8_L188", room, 10, N, Room8Layouts.PumpkinsOnTheBackDesk(), backDesk: true),
                Write("R8_L189", room, 10, N, Room8Layouts.Graveyard()),
                Write("R8_L190", room, 10, H, Room8Layouts.JackFortress()),
                Write("R8_L191", room, 7, N, Room8Layouts.Lanterns()),
                Write("R8_L192", room, 10, N, Room8Layouts.LanternAlley()),
                Write("R8_L193", room, 10, N, Room8Layouts.LanternsBesideTheBackDesk(), backDesk: true),
                Write("R8_L194", room, 7, N, Room8Layouts.SkullCandles()),
                Write("R8_L195", room, 7, H, Room8Layouts.HauntedShelf()),
                Write("R8_L196", room, 7, N, Room8Layouts.PumpkinPatch()),
                Write("R8_L197", room, 10, N, Room8Layouts.TriosOnTheBackDesk(), backDesk: true),
                Write("R8_L198", room, 5, N, Room8Layouts.Seance()),
                Write("R8_L199", room, 10, N, Room8Layouts.EverythingHaunted()),
                Write("R8_L200", room, 10, H, Room8Layouts.GrandFinale(), backDesk: true),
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
