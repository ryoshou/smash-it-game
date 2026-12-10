using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 12 (Farmers' Market, levels 276–300; rooms 9–12 spec §6): a market stall under a pine awning, butter walls
    /// over a brown floor, a tan stall table with a red band. A picket fence along the back wall, a tree in the left
    /// corner with a cheese crate in front, a bench and a bin at the right. Sunshine.
    /// </summary>
    public static class MarketBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/Market.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/MarketBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_2_bpm90.ogg"; // shared with the Home Office (never the Kitchen's) until rooms 9–12 get tracks
        private static readonly Color Background = new Color(0.95f, 0.93f, 0.78f);
        private static readonly Color Accent = CandyLook.Hex(0x5BAF3C);
        private const string Restaurant = "KayKitRestaurant";
        private const string Market = "Packs/TinyTreats/";
        private const string Crates = "Packs/KayKitRestaurant/";
        private static readonly Color Sun = new Color(1f, 0.93f, 0.75f);
        private const float FenceScale = 0.7f;
        private const float TreeScale = 0.55f;
        private const float CrateScale = 0.3f;
        private const float BenchScale = 0.6f;
        private const float BinScale = 0.5f;
        private const float TreeZ = 2.9f;
        private const float CrateZ = 1.6f;
        private const float BenchZ = 2.6f;
        private const float BinZ = 1.5f;

        [MenuItem("Smash/Build Farmers Market Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("MarketBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Market.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/MarketDesk.fbx", TinyTreats);

            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Market + "fence_straight_long.fbx", TinyTreats, Vector3.zero, 180f, FenceScale), 0f));
            // A tree in the back-left corner, a cheese crate in front of it.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Market + "tree_large.fbx", TinyTreats, Vector3.zero, 0f, TreeScale), -1f, TreeZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Crates + "crate_cheese.fbx", Restaurant, Vector3.zero, 20f, CrateScale), -1f, CrateZ));
            // A bench along the right wall, a bin in front of it.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Market + "bench_A.fbx", TinyTreats, Vector3.zero, -90f, BenchScale), 1f, BenchZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Market + "trashcan.fbx", TinyTreats, Vector3.zero, 0f, BinScale), 1f, BinZ));

            RoomKit.AddLight(root, "Sunshine", new Vector3(0f, 2.5f, 2.6f), Sun, 2.2f, 6f);
            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Sun, 1.6f, 6f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
