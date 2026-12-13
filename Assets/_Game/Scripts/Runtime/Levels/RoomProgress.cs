using System.Collections.Generic;

namespace Game.Levels
{
    public enum RoomState { Done, Current, Locked }

    /// <summary>One room on the room map: where its levels sit in the list and how far the save has got through them.</summary>
    public readonly struct RoomEntry
    {
        public readonly int Number;
        public readonly int FirstIndex;
        public readonly int Count;
        public readonly int Cleared;
        public readonly RoomState State;
        public readonly RoomTheme Theme;

        public RoomEntry(int number, int firstIndex, int count, int cleared, RoomState state, RoomTheme theme)
        {
            Number = number;
            FirstIndex = firstIndex;
            Count = count;
            Cleared = cleared;
            State = state;
            Theme = theme;
        }

        public int LastIndex => FirstIndex + Count - 1;
        public bool CanPlay => State != RoomState.Locked;
    }

    /// <summary>
    /// The room map's rule: a room is a run of consecutive levels with the same RoomTheme. Rooms before the saved level
    /// are Done, the one holding it is Current, later ones are Locked. Replaying a Done room starts at its first level;
    /// the save keeps the highest level reached (Profile.RecordWin).
    /// </summary>
    public static class RoomProgress
    {
        public static List<RoomEntry> Rooms(LevelList list, int savedIndex)
        {
            var rooms = new List<RoomEntry>();
            int first = 0;
            while (first < list.Count)
            {
                int next = list.NextRoomStart(first);
                int end = next > first ? next : list.Count; // NextRoomStart wraps to 0 after the last room
                int count = end - first;
                int cleared = System.Math.Max(0, System.Math.Min(count, savedIndex - first));
                var state = savedIndex >= end ? RoomState.Done : savedIndex >= first ? RoomState.Current : RoomState.Locked;
                rooms.Add(new RoomEntry(rooms.Count + 1, first, count, cleared, state, list.levels[first].room));
                first = end;
            }
            return rooms;
        }

        /// <summary>The last level index of 1-based room `room` (the last room's if `room` is past the end).</summary>
        public static int LastIndexOfRoom(LevelList list, int room)
        {
            var rooms = Rooms(list, 0);
            return rooms[System.Math.Clamp(room, 1, rooms.Count) - 1].LastIndex;
        }

        /// <summary>The level a tap on the room plays: the saved level in the current room, else the room's first.</summary>
        public static int PlayIndex(RoomEntry room, int savedIndex) =>
            room.State == RoomState.Current ? savedIndex : room.FirstIndex;

        /// <summary>The 1-based room holding the level (index wrapped like LevelList.NextRoomStart).</summary>
        public static int RoomNumberOf(LevelList list, int index)
        {
            int target = Wrap(list, index);
            int number = 1;
            int first = 0;
            while (true)
            {
                int next = list.NextRoomStart(first);
                if (next <= first || target < next) return number;
                first = next;
                number++;
            }
        }

        /// <summary>True on a room's last level: the next level starts another room, or there is none.</summary>
        public static bool IsLastInRoom(LevelList list, int index)
        {
            int i = Wrap(list, index);
            int next = list.NextRoomStart(i);
            return next == i + 1 || (next == 0 && i == list.Count - 1);
        }

        private static int Wrap(LevelList list, int index) => ((index % list.Count) + list.Count) % list.Count;
    }
}
