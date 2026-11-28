using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Room 8 (Haunted Hall, levels 176–200; rooms 6–8 spec §6): a dusky stone hall, slate walls and a dark floor, a dark
    /// wood table with an orange band as the desk look, stone pillars in the back corners, a gravestone and a dead tree,
    /// melted candles and a candle plaque, a hanging lantern. An orange candle glow and a violet moonlight.
    /// </summary>
    public static class HauntedHallBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/HauntedHall.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/HauntedHallBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Halloween = "KayKitHalloween";
        private const string Spooky = "Packs/KayKitHalloween/";
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_2_bpm90.ogg"; // shared with the Home Office until rooms 6–8 get tracks
        private static readonly Color Background = new Color(0.55f, 0.5f, 0.7f);
        private static readonly Color Accent = CandyLook.Hex(0xC2459E);
        private static readonly Color Candle = new Color(1f, 0.6f, 0.25f);
        private static readonly Color Moon = new Color(0.65f, 0.55f, 1f);
        private const float PillarScale = 0.6f;
        private const float TreeScale = 0.55f;
        private const float GraveScale = 0.5f;
        private const float CandleScale = 0.9f;
        private const float PlaqueScale = 0.45f;
        private const float LanternScale = 0.6f;
        private const float PillarZ = 3.05f;

        [MenuItem("Smash/Build Haunted Hall Room")]
        public static RoomTheme Build()
        {
            var root = new GameObject("HauntedHallBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Haunted.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/HauntedDesk.fbx", TinyTreats);

            // Stone pillars in the back corners; a candle plaque against the back wall between them.
            foreach (float side in new[] { -1f, 1f })
                RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Spooky + "pillar.fbx", Halloween, Vector3.zero, 0f, PillarScale), side, PillarZ));
            RoomKit.Solid(RoomKit.FlushBackWall(RoomKit.Place(root, Spooky + "plaque_candles.fbx", Halloween, Vector3.zero, 0f, PlaqueScale), 0.45f));
            // A dead tree against the left wall, a gravestone on the right; melted candles at their feet.
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Spooky + "tree_dead_medium.fbx", Halloween, Vector3.zero, 90f, TreeScale), -1f, 2.1f));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Spooky + "gravestone.fbx", Halloween, Vector3.zero, -90f, GraveScale), 1f, 2.0f));
            RoomKit.FlushSideWall(RoomKit.Place(root, Spooky + "candle_melted.fbx", Halloween, Vector3.zero, 0f, CandleScale), 1f, 1.4f);
            RoomKit.FlushSideWall(RoomKit.Place(root, Spooky + "candle_melted.fbx", Halloween, Vector3.zero, 50f, CandleScale), -1f, 1.3f);
            // A lantern hanging from the ceiling by the window.
            RoomKit.FlushBackWall(RoomKit.Place(root, Spooky + "lantern_hanging.fbx", Halloween, new Vector3(0f, 2.2f, 0f), 0f, LanternScale), -0.85f);

            // Candlelight over the table, moonlight through the window (no shadows).
            RoomKit.AddLight(root, "Candle Glow", new Vector3(0f, 2.2f, 1.2f), Candle, 2.2f, 6f);
            RoomKit.AddLight(root, "Moonlight", new Vector3(-0.85f, 2.4f, 2.8f), Moon, 2.0f, 5f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
