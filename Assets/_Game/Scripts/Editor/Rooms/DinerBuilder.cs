using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 9 (Diner, levels 201–225; rooms 9–12 spec §6): a retro diner, a red back wall over a white floor, a white
    /// counter-top desk with chrome legs and a red band. A decorated kitchen counter and a paper-towel shelf on the back
    /// wall, the fridge side-on at the left, the stove at the right with a little table in front of it. A warm pendant
    /// and a red neon glow.
    /// </summary>
    public static class DinerBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/Diner.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/DinerBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_1_bpm118.ogg"; // shared with the Café until rooms 9–12 get tracks
        private static readonly Color Background = new Color(0.98f, 0.86f, 0.8f);
        private static readonly Color Accent = CandyLook.Hex(0xE2463B);
        private const string Restaurant = "KayKitRestaurant";
        private const string Diner = "Packs/KayKitRestaurant/";
        private static readonly Color Pendant = new Color(1f, 0.86f, 0.6f);
        private static readonly Color Neon = new Color(1f, 0.35f, 0.35f);
        private const float FurnitureScale = 0.6f;
        private const float TableScale = 0.5f;
        private const float FridgeZ = 2.6f;
        private const float StoveZ = 2.6f;
        private const float TableZ = 1.55f;

        [MenuItem("Smash/Build Diner Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("DinerBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Diner.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/DinerDesk.fbx", TinyTreats);

            // A decorated counter on the back wall, a paper-towel shelf beside it.
            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Diner + "kitchencounter_straight_decorated.fbx", Restaurant, Vector3.zero, 0f, FurnitureScale), 0.55f));
            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Diner + "shelf_papertowel_decorated.fbx", Restaurant, Vector3.zero, 0f, FurnitureScale), -0.85f));
            // The fridge side-on at the left; the stove at the right, a small table in front of it.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Diner + "fridge_B.fbx", Restaurant, Vector3.zero, 90f, FurnitureScale), -1f, FridgeZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Diner + "stove_single.fbx", Restaurant, Vector3.zero, -90f, FurnitureScale), 1f, StoveZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Diner + "table_round_A_small_decorated.fbx", Restaurant, Vector3.zero, 0f, TableScale), 1f, TableZ));

            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Pendant, 2f, 6f);
            RoomKit.AddLight(root, "Neon Glow", new Vector3(0f, 2.2f, 3.2f), Neon, 1.6f, 4f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
