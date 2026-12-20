using Game.Levels;

namespace Game
{
    /// <summary>
    /// "Replaying from the level picker" (stars spec, goal 1.5): picking a level below the player's saved one plays it
    /// as a replay, and its win goes back to that picker instead of on to the next level. Picking the saved level (or
    /// later, or any level once play has wrapped past 300) is normal play and clears it. Plain C#, owned by AppController.
    /// </summary>
    public sealed class PickerReplay
    {
        /// <summary>The 1-based room whose picker a win returns to; 0 for none.</summary>
        public int RoomNumber { get; private set; }

        /// <summary>The bonus set whose picker a win returns to; null for none.</summary>
        public BonusSet Set { get; private set; }

        public bool IsActive => RoomNumber > 0 || Set != null;

        /// <summary>Home, or any level not picked from a picker.</summary>
        public void Clear()
        {
            RoomNumber = 0;
            Set = null;
        }

        public void PickRoomLevel(int roomNumber, int index, int savedIndex, int listCount)
        {
            Clear();
            if (savedIndex < listCount && index < savedIndex) RoomNumber = roomNumber;
        }

        /// <param name="cleared">How many of the set's levels are beaten.</param>
        public void PickSetLevel(BonusSet set, int index, int cleared)
        {
            Clear();
            if (index < cleared) Set = set;
        }
    }
}
