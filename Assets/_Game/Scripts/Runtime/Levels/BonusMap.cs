using System.Collections.Generic;
using Game.Meta;

namespace Game.Levels
{
    public enum MapEntryKind { Room, Bonus }

    public enum BonusState { Locked, Open, Done }

    public readonly struct BonusEntry
    {
        public readonly BonusSet Set;
        public readonly int Cleared;
        public readonly BonusState State;

        public BonusEntry(BonusSet set, int cleared, BonusState state)
        {
            Set = set;
            Cleared = cleared;
            State = state;
        }

        public int AfterRoom => Set.afterRoom;
        public bool CanPlay => State != BonusState.Locked;
    }

    /// <summary>A room-map row: a room or a bonus set.</summary>
    public readonly struct MapEntry
    {
        public readonly MapEntryKind Kind;
        public readonly RoomEntry Room;
        public readonly BonusEntry Bonus;

        private MapEntry(MapEntryKind kind, RoomEntry room, BonusEntry bonus)
        {
            Kind = kind;
            Room = room;
            Bonus = bonus;
        }

        public static MapEntry ForRoom(RoomEntry room) => new MapEntry(MapEntryKind.Room, room, default);
        public static MapEntry ForBonus(BonusEntry bonus) => new MapEntry(MapEntryKind.Bonus, default, bonus);
    }

    /// <summary>The room map's rows (bonus sets spec, goal 3): the rooms, each set right below the room it follows.</summary>
    public static class BonusMap
    {
        /// <summary>The main level index at which the set opens: the first level after its room.</summary>
        public static int UnlockIndex(LevelList list, BonusSet set) => RoomProgress.LastIndexOfRoom(list, set.afterRoom) + 1;

        /// <param name="unlockAll">Debug panel: every set reads Open (or Done).</param>
        public static List<MapEntry> Entries(LevelList list, BonusSetList sets, SaveData save, bool unlockAll = false)
        {
            var entries = new List<MapEntry>();
            foreach (var room in RoomProgress.Rooms(list, save.levelIndex))
            {
                entries.Add(MapEntry.ForRoom(room));
                if (sets == null) continue;
                foreach (var set in sets.sets)
                    if (set != null && set.afterRoom == room.Number)
                        entries.Add(MapEntry.ForBonus(Entry(list, set, save, unlockAll)));
            }
            return entries;
        }

        private static BonusEntry Entry(LevelList list, BonusSet set, SaveData save, bool unlockAll)
        {
            int cleared = System.Math.Min(BonusProgress.Cleared(save, set.id), set.Count);
            bool open = unlockAll || BonusProgress.IsUnlocked(save, set.id, UnlockIndex(list, set));
            var state = !open ? BonusState.Locked : cleared >= set.Count ? BonusState.Done : BonusState.Open;
            return new BonusEntry(set, cleared, state);
        }
    }
}
