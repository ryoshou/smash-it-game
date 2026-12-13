using System.IO;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Writes bonus set Birthday Bash (bonus sets spec): ten level assets (layouts in BirthdayBashLayouts) and the set,
    /// which opens once the main path is past room 2 (Kitchen). Written through LevelAssetWriter, so each is validated.
    /// Safe to re-run. After changing a layout, re-run SMASH_BOT_SETS=birthday tools/unity/playtest-bot.sh.
    /// </summary>
    public static class BirthdayBashLevelBuilder
    {
        public const string Folder = "Assets/_Game/Levels/Bonus/Birthday";
        public const string SetPath = Folder + "/BirthdayBash.asset";
        public const string SetId = "birthday";
        private const int AfterRoom = 2;
        private const Difficulty N = Difficulty.Normal;
        private const Difficulty H = Difficulty.Hard;

        [MenuItem("Smash/Build Birthday Bash Levels")]
        public static BonusSet BuildAll()
        {
            Directory.CreateDirectory(Folder);
            var room = AssetDatabase.LoadAssetAtPath<RoomTheme>(BirthdayBashBuilder.ThemePath) ?? BirthdayBashBuilder.Build();
            var set = LevelAssetWriter.LoadOrCreate<BonusSet>(SetPath);
            set.id = SetId;
            set.afterRoom = AfterRoom;
            set.theme = room;
            set.levels = new[]
            {
                Write("BB_L01", room, 6, N, BirthdayBashLayouts.Presents()),
                Write("BB_L02", room, 6, N, BirthdayBashLayouts.Cakes()),
                Write("BB_L03", room, 7, N, BirthdayBashLayouts.GiftTowers()),
                Write("BB_L04", room, 7, N, BirthdayBashLayouts.Pinatas()),
                Write("BB_L05", room, 8, N, BirthdayBashLayouts.PartyTable()),
                Write("BB_L06", room, 8, N, BirthdayBashLayouts.TallGifts()),
                Write("BB_L07", room, 8, N, BirthdayBashLayouts.GiftWall()),
                Write("BB_L08", room, 7, H, BirthdayBashLayouts.GiftPyramid()),
                Write("BB_L09", room, 7, H, BirthdayBashLayouts.CakeTowers()),
                Write("BB_L10", room, 9, H, BirthdayBashLayouts.BirthdayTower()),
            };
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        private static LevelDef Write(string id, RoomTheme room, int shots, Difficulty difficulty, PropPlacement[] props) =>
            LevelAssetWriter.Write(Folder, id, room, shots, difficulty, props, false);
    }
}
