using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 7 (Game Night, levels 151–175; rooms 6–8 spec §6): a warm living room at night, terracotta walls and a brown
    /// floor, a game table with a green felt inlay as the desk look, a couch against the back wall, a cabinet with board
    /// game flags on it at the left, a standing lamp and a chair at the right, a rug. A warm lamp glow and a pendant.
    /// </summary>
    public static class GameNightBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/GameNight.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/GameNightBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string KayKit = RoomKit.KayKit;
        private const string BoardGame = "KayKitBoardGame";
        private const string Furniture = "Packs/KayKitFurniture/";
        private const string Pieces = "Packs/KayKitBoardGame/";
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_1_bpm118.ogg"; // shared with the Café until rooms 6–8 get tracks
        private static readonly Color Background = new Color(0.95f, 0.82f, 0.75f);
        private static readonly Color Accent = CandyLook.Hex(0xD93F4B);
        private static readonly Color Lamp = new Color(1f, 0.75f, 0.45f);
        private static readonly Color Warm = new Color(1f, 0.84f, 0.65f);
        private const float CouchScale = 0.55f;
        private const float CabinetScale = 0.55f;
        private const float LampScale = 0.9f;
        private const float ChairScale = 0.75f;
        private const float RugScale = 0.8f;
        private const float FlagScale = 0.3f;
        private const float FlagDx = 0.145f;
        private const float FlagDz = -0.4f;
        private const float FacingTheRoom = 180f; // KayKit furniture is modelled facing the back wall
        private const float CouchX = 0.05f;       // its right arm stays clear of the lamp's foot
        private const float CabinetZ = 2.4f;
        private const float LampZ = 2.9f;
        private const float ChairZ = 1.7f;

        [MenuItem("Smash/Build Game Night Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("GameNightBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_GameNight.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/GameNightDesk.fbx", TinyTreats);

            RoomKit.PlaceRug(root, Furniture + "rug_oval_A.fbx", KayKit, new Vector3(0f, 0.002f, 0.3f), RugScale);
            // The couch with its back to the wall, facing the table; a cabinet side-on at the left with a flag on it.
            RoomKit.Solid(RoomKit.FlushBackWall(
                RoomKit.Place(root, Furniture + "couch_pillows.fbx", KayKit, Vector3.zero, FacingTheRoom, CouchScale), CouchX));
            var cabinet = RoomKit.Solid(RoomKit.FlushSideWall(
                RoomKit.Place(root, Furniture + "cabinet_medium_decorated.fbx", KayKit, Vector3.zero, 90f, CabinetScale), -1f, CabinetZ));
            // One flag, its cloth square to the player: the cabinet's top has a frame, a book and a potted cactus, and only
            // this corner in front of the frame has room for the flag's whole foot.
            RoomKit.OnTopOf(root, cabinet, Pieces + "flag_A_red.fbx", BoardGame, FlagDx, FlagDz, 180f, FlagScale);
            // A standing lamp in the back-right corner, a chair turned to the table on the right.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Furniture + "lamp_standing.fbx", KayKit, Vector3.zero, 0f, LampScale), 1f, LampZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Furniture + "chair_A_wood.fbx", KayKit, Vector3.zero, -90f, ChairScale), 1f, ChairZ));

            // A lamp glow from the corner, a warm pendant over the table (no shadows).
            RoomKit.AddLight(root, "Lamp Glow", new Vector3(1.2f, 1.7f, 2.8f), Lamp, 2.4f, 5f);
            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Warm, 1.8f, 6f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
