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
        /// <summary>The best stars summed over the row's levels, and the most they could add up to (3 each).</summary>
        public readonly int StarsEarned;
        public readonly int StarsMax;

        private MapEntry(MapEntryKind kind, RoomEntry room, BonusEntry bonus, int starsEarned, int starsMax)
        {
            Kind = kind;
            Room = room;
            Bonus = bonus;
            StarsEarned = starsEarned;
            StarsMax = starsMax;
        }

        public static MapEntry ForRoom(RoomEntry room, int starsEarned, int starsMax) =>
            new MapEntry(MapEntryKind.Room, room, default, starsEarned, starsMax);

        public static MapEntry ForBonus(BonusEntry bonus, int starsEarned, int starsMax) =>
            new MapEntry(MapEntryKind.Bonus, default, bonus, starsEarned, starsMax);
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
                var roomIds = new List<string>(room.Count);
                for (int i = room.FirstIndex; i <= room.LastIndex; i++) roomIds.Add(list.levels[i].id);
                entries.Add(MapEntry.ForRoom(room, StarLedger.Total(save, roomIds), room.Count * SaveCodec.MaxStarsPerLevel));
                if (sets == null) continue;
                foreach (var set in sets.sets)
                    if (set != null && set.afterRoom == room.Number)
                        entries.Add(MapEntry.ForBonus(Entry(list, set, save, unlockAll), SetStars(set, save),
                            set.Count * SaveCodec.MaxStarsPerLevel));
            }
            return entries;
        }

        private static int SetStars(BonusSet set, SaveData save)
        {
            var ids = new List<string>(set.Count);
            foreach (var level in set.levels) ids.Add(level.id);
            return StarLedger.Total(save, ids);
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
