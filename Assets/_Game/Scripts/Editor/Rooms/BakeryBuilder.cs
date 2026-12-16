using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 10 (Bakery, levels 226–250; rooms 9–12 spec §6): a pastel bakery, pink walls over a tan floor, a cream
    /// pastry table with a pink band. A closet counter and a bread shelf on the back wall, the bread oven side-on at the
    /// left, the display case at the right with an open flour sack by it. Warm oven light.
    /// </summary>
    public static class BakeryBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/Bakery.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/BakeryBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_stage_select_bpm100.ogg"; // shared with the Library until rooms 9–12 get tracks
        private static readonly Color Background = new Color(0.99f, 0.88f, 0.9f);
        private static readonly Color Accent = CandyLook.Hex(0xEC5A96);
        private const string Bakery = "Packs/TinyTreats/";
        private static readonly Color Oven = new Color(1f, 0.7f, 0.4f);
        private static readonly Color Pendant = new Color(1f, 0.9f, 0.8f);
        private const float CounterScale = 0.8f;
        private const float OvenScale = 0.65f;
        private const float ShelfScale = 0.5f;
        private const float ShelfY = 2.45f; // well above the oven, so the shelf plainly hangs on the wall
        private const float OvenZ = 2.6f;
        private const float CaseZ = 2.0f;   // in front of the hutch, behind the back desk
        private static readonly Vector3 SackPosition = new Vector3(0f, 0f, 2.1f);

        [MenuItem("Smash/Build Bakery Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("BakeryBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Bakery.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/BakeryDesk.fbx", TinyTreats);

            // A closet counter and a wall shelf on the back wall.
            // The closet is a counter hutch: its legs start at counter height, so it is lowered to stand on the floor.
            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.OnFloor(RoomKit.Place(root, Bakery + "countertop_closet_A_large.fbx", TinyTreats, Vector3.zero, 180f, CounterScale)), 0.6f));
            RoomKit.FlushBackWall(RoomKit.Place(root, Bakery + "wall_shelf_bakery_A.fbx", TinyTreats, new Vector3(0f, ShelfY, 0f), 180f, ShelfScale), -0.75f);
            // The bread oven side-on at the left; the display case at the right, an open flour sack in front of it.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Bakery + "bread_oven.fbx", TinyTreats, Vector3.zero, 90f, OvenScale), -1f, OvenZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Bakery + "display_case_short.fbx", TinyTreats, Vector3.zero, -90f, CounterScale), 1f, CaseZ));
            RoomKit.Place(root, Bakery + "flour_sack_open.fbx", TinyTreats, SackPosition, -60f); // in front of the hutch

            RoomKit.AddLight(root, "Oven Glow", new Vector3(-1.2f, 1.2f, 2.6f), Oven, 2f, 4f);
            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Pendant, 1.8f, 6f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
