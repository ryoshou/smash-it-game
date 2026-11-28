using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 6 (Garden, levels 126–150; rooms 6–8 spec §6): a sunlit garden room with a grass floor and sky walls, a white
    /// garden table as the desk look, hedges under the window, a tree and a street lantern in the back corners, a bench
    /// and bushes along the side walls, flowers at their feet. Everything clear of the desks and the shot corridor.
    /// </summary>
    public static class GardenBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/Garden.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/GardenBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Park = "Packs/TinyTreats/";
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_stage_select_bpm100.ogg"; // shared with the Library until rooms 6–8 get tracks
        private static readonly Color Background = new Color(0.8f, 0.92f, 1f);
        private static readonly Color Accent = CandyLook.Hex(0x3FA2E0);
        private static readonly Color Sun = new Color(1f, 0.9f, 0.7f);
        private static readonly Color SkyFill = new Color(0.75f, 0.88f, 1f);
        // Pretty Park is built at park scale (a hedge is 1.5 tall); these bring it into the room.
        private const float HedgeScale = 0.55f;
        private const float TreeScale = 0.7f;
        private const float LanternScale = 0.5f;
        private const float BenchScale = 0.55f;
        private const float BushScale = 0.6f;
        private const float FlowerScale = 1f;
        private const float HedgeX = 1.0f;
        private const float TreeZ = 2.75f;
        private const float LanternZ = 2.9f;
        private const float BenchZ = 2.0f;

        [MenuItem("Smash/Build Garden Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("GardenBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Garden.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/GardenDesk.fbx", TinyTreats);

            // A low hedge along the back wall, either side of the middle.
            foreach (float x in new[] { -HedgeX, HedgeX })
                RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Park + "hedge_straight.fbx", TinyTreats, Vector3.zero, 0f, HedgeScale), x));
            // A tree in the back-right corner, a street lantern in the back-left.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Park + "tree.fbx", TinyTreats, Vector3.zero, 0f, TreeScale), 1f, TreeZ));
            RoomKit.Solid(RoomKit.FlushSideWall(
                RoomKit.Place(root, Park + "street_lantern.fbx", TinyTreats, Vector3.zero, 0f, LanternScale), -1f, LanternZ));
            // A bench against the left wall, a bush beside it; bushes and flowers on the right.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Park + "bench.fbx", TinyTreats, Vector3.zero, 90f, BenchScale), -1f, BenchZ));
            RoomKit.FlushSideWall(RoomKit.Place(root, Park + "bush.fbx", TinyTreats, Vector3.zero, 0f, BushScale), -1f, 1.1f);
            RoomKit.FlushSideWall(RoomKit.Place(root, Park + "bush_large.fbx", TinyTreats, Vector3.zero, 30f, BushScale), 1f, 1.6f);
            RoomKit.FlushSideWall(RoomKit.Place(root, Park + "flower_A.fbx", TinyTreats, Vector3.zero, 0f, FlowerScale), 1f, 0.6f);
            RoomKit.FlushSideWall(RoomKit.Place(root, Park + "flower_B.fbx", TinyTreats, Vector3.zero, 40f, FlowerScale), -1f, 0.5f);
            RoomKit.FlushBackWall(RoomKit.Place(root, Park + "flower_A.fbx", TinyTreats, Vector3.zero, 70f, FlowerScale), 0f);

            // Sunlight through the window, a soft sky fill over the table (no shadows).
            RoomKit.AddLight(root, "Sun", new Vector3(-0.85f, 2.4f, 2.6f), Sun, 2.4f, 6f);
            RoomKit.AddLight(root, "Sky Fill", new Vector3(0.8f, 2.2f, 1.0f), SkyFill, 1.4f, 5f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
