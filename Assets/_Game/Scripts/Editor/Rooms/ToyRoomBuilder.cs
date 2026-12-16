using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 11 (Toy Room, levels 251–275; rooms 9–12 spec §6): a bright toy room, sky walls over a butter floor, a
    /// yellow play table with blue legs and a red band. An oval rug, a little bed along the left wall, a cactus stand and
    /// a cabinet with two flags on the back wall, an armchair at the right. Daylight.
    /// </summary>
    public static class ToyRoomBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/ToyRoom.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/ToyRoomBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_3_bpm108.ogg"; // shared with the Gaming Den until rooms 9–12 get tracks
        private static readonly Color Background = new Color(0.85f, 0.92f, 1f);
        private static readonly Color Accent = CandyLook.Hex(0x3D8BF2);
        private const string KayKit = RoomKit.KayKit;
        private const string BoardGame = "KayKitBoardGame";
        private const string Furniture = "Packs/KayKitFurniture/";
        private const string Pieces = "Packs/KayKitBoardGame/";
        private static readonly Color Daylight = new Color(1f, 0.97f, 0.9f);
        private const float RugScale = 0.8f;
        private const float BedScale = 0.55f;
        private const float ShelfScale = 0.8f;
        private const float ChairScale = 0.55f;
        private const float FlagScale = 0.3f;
        private const float FlagDx = 0.2f;   // flags either side of the cabinet top's centre …
        private const float FlagDz = -0.28f; // … at its front, clear of the frame and book along the back
        private const float BedZ = 2.4f;
        private const float ChairZ = 2.5f;

        [MenuItem("Smash/Build Toy Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("ToyRoomBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Toy.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/ToyDesk.fbx", TinyTreats);

            RoomKit.PlaceRug(root, Furniture + "rug_oval_B.fbx", KayKit, new Vector3(0f, 0.002f, 0.3f), RugScale);
            // A little stand with a potted cactus on the back wall; a cabinet beside it with two flags on the free front
            // of its top (the cactus has no flat top to stand them on).
            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Furniture + "shelf_B_small_decorated.fbx", KayKit, Vector3.zero, 0f, ShelfScale), 0.55f));
            var cabinet = RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Furniture + "cabinet_small_decorated.fbx", KayKit, Vector3.zero, 0f, ShelfScale), -0.6f));
            RoomKit.OnTopOf(root, cabinet, Pieces + "flag_B_blue.fbx", BoardGame, -FlagDx, FlagDz, 0f, FlagScale);
            RoomKit.OnTopOf(root, cabinet, Pieces + "flag_A_yellow.fbx", BoardGame, FlagDx, FlagDz, 0f, FlagScale);
            // A little bed along the left wall, an armchair turned to the table at the right.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Furniture + "bed_single_A.fbx", KayKit, Vector3.zero, 0f, BedScale), -1f, BedZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Furniture + "armchair.fbx", KayKit, Vector3.zero, -90f, ChairScale), 1f, ChairZ));

            RoomKit.AddLight(root, "Daylight", new Vector3(-0.85f, 2.4f, 2.8f), Daylight, 2f, 6f);
            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Daylight, 1.6f, 6f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
