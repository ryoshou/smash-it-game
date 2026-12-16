using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Bonus set Birthday Bash (bonus sets spec): a pink party room with butter side walls; the play desk wears a red-and-
    /// white check tablecloth (same top height and footprint as every desk). Bunting across the back wall, a bunch of
    /// balloons in the back corner, a pile of gifts against the left wall. Meshy-made decor from Generated/Bonus/.
    /// </summary>
    public static class BirthdayBashBuilder
    {
        public const string ThemePath = PrototypeAssetBuilder.ConfigFolder + "/Rooms/BirthdayBashTheme.asset";
        public const string BackdropPath = "Assets/_Game/Prefabs/BirthdayBashBackdrop.prefab";
        private const string TinyTreats = RoomKit.TinyTreats;
        private const string Bonus = "Generated/Bonus/";
        private const string Music = "Assets/_Game/Audio/Music/cozy_puzzle_in-game_1_bpm118.ogg"; // shared until sets get tracks
        private static readonly Color Background = new Color(1f, 0.9f, 0.93f);
        private static readonly Color Accent = CandyLook.Hex(0xF25C8A);
        private static readonly Color Daylight = new Color(1f, 0.96f, 0.92f);
        private const float BuntingY = 2.3f;
        private const float BuntingScale = 1.8f;
        private const float BalloonScale = 1.8f;
        private const float BalloonX = 1.2f;
        private const float GiftScale = 2.2f;
        private const float GiftYaw = 15f;
        private const float HatScale = 0.5f; // of GiftScale: the hat's brim fits inside the tall gift's top
        private const float GiftZ = 2.3f;

        [MenuItem("Smash/Build Birthday Bash")]
        public static RoomTheme Build()
        {
            var root = new GameObject("BirthdayBashBackdrop");
            RoomKit.Place(root, "Generated/RoomShell_Party.fbx", TinyTreats, Vector3.zero, 0f);
            RoomKit.PlaceDesk(root, "Generated/PartyDesk.fbx", TinyTreats);

            // Bunting hung across the back wall, two strings side by side.
            for (int side = -1; side <= 1; side += 2)
            {
                var bunting = RoomKit.Place(root, Bonus + "Bunting.fbx", TinyTreats, new Vector3(side * 0.75f, BuntingY, 0f), 0f, BuntingScale);
                RoomKit.FlushBackWall(bunting, side * 0.75f);
            }
            // Balloons in the back-right corner; a pile of gifts against the left wall, out of the pieces' way.
            RoomKit.FlushBackWall(RoomKit.Place(root, Bonus + "BalloonCluster.fbx", TinyTreats, Vector3.zero, 0f, BalloonScale), BalloonX);
            var tall = RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Bonus + "GiftBoxTall.fbx", TinyTreats, Vector3.zero, GiftYaw, GiftScale), -1f, GiftZ));
            RoomKit.Solid(RoomKit.FlushSideWall(RoomKit.Place(root, Bonus + "GiftBoxSmall.fbx", TinyTreats, Vector3.zero, -10f, GiftScale), -1f, GiftZ - 0.55f));
            RoomKit.OnTopOf(root, tall, Bonus + "PartyHat.fbx", TinyTreats, 0f, 0f, GiftYaw, GiftScale * HatScale);

            RoomKit.AddLight(root, "Daylight", new Vector3(-0.85f, 2.4f, 2.8f), Daylight, 2f, 6f);
            RoomKit.AddLight(root, "Pendant Light", new Vector3(0f, 2.4f, 1.2f), Daylight, 1.6f, 6f);
            var prefab = RoomKit.SaveBackdrop(root, BackdropPath);
            return RoomKit.WriteTheme(ThemePath, prefab, Music, Background, Accent);
        }
    }
}
