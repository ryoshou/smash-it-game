using System;
using System.Collections.Generic;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// The list the game plays: every room's 25 levels in room order (rooms 9–12 spec §2: 12 rooms, 300 levels — Home
    /// Office, Kitchen, Café, Library, Gaming Den, Garden, Game Night, Haunted Hall, Diner, Bakery, Toy Room, Farmers' Market). Save indices 0–24 stay Room 1, so saves from before the later rooms
    /// carry over. A room joins once its levels builder exists.
    /// </summary>
    public static class GameLevelListBuilder
    {
        public const string ListPath = "Assets/_Game/Levels/GameLevelList.asset";
        /// <summary>Rooms with levels in the game list (rooms 9–12 spec: twelve once all are built).</summary>
        public static int RoomCount => RoomLevels.Length;

        /// <summary>Each room's theme and backdrop builder, in room order (room N at index N-1).</summary>
        private static readonly (string ThemePath, Func<RoomTheme> Build)[] Rooms =
        {
            (HomeOfficeBuilder.ThemePath, HomeOfficeBuilder.Build),
            (KitchenBuilder.ThemePath, KitchenBuilder.Build),
            (CafeBuilder.ThemePath, CafeBuilder.Build),
            (LibraryBuilder.ThemePath, LibraryBuilder.Build),
            (GamingDenBuilder.ThemePath, GamingDenBuilder.Build),
            (GardenBuilder.ThemePath, GardenBuilder.Build),
            (GameNightBuilder.ThemePath, GameNightBuilder.Build),
            (HauntedHallBuilder.ThemePath, HauntedHallBuilder.Build),
            (DinerBuilder.ThemePath, DinerBuilder.Build),
            (BakeryBuilder.ThemePath, BakeryBuilder.Build),
            (ToyRoomBuilder.ThemePath, ToyRoomBuilder.Build),
            (MarketBuilder.ThemePath, MarketBuilder.Build),
        };

        /// <summary>Each room's levels builder; a room joins the game list once its levels exist.</summary>
        private static readonly Func<LevelList>[] RoomLevels =
        {
            Room1LevelBuilder.BuildAll,
            Room2LevelBuilder.BuildAll,
            Room3LevelBuilder.BuildAll,
            Room4LevelBuilder.BuildAll,
            Room5LevelBuilder.BuildAll,
            Room6LevelBuilder.BuildAll,
            Room7LevelBuilder.BuildAll,
            Room8LevelBuilder.BuildAll,
            Room9LevelBuilder.BuildAll,
            Room10LevelBuilder.BuildAll,
            Room11LevelBuilder.BuildAll,
            Room12LevelBuilder.BuildAll,
        };

        public static string RoomFolder(int room) => $"Assets/_Game/Levels/Room{room}";

        public static string RoomListPath(int room) => $"{RoomFolder(room)}/Room{room}LevelList.asset";

        public static string ThemePath(int room) => Rooms[room - 1].ThemePath;

        public static bool HasRoom(int room) => room >= 1 && room <= Rooms.Length;

        /// <summary>Rebuilds every room's backdrop prefab and theme.</summary>
        [MenuItem("Smash/Build All Rooms")]
        public static void BuildRooms()
        {
            foreach (var room in Rooms) room.Build();
        }

        [MenuItem("Smash/Build All Levels")]
        public static LevelList BuildAll()
        {
            var levels = new List<LevelDef>();
            foreach (var build in RoomLevels) levels.AddRange(build().levels);
            var list = LevelAssetWriter.LoadOrCreate<LevelList>(ListPath);
            list.levels = levels.ToArray();
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            return list;
        }
    }
}
