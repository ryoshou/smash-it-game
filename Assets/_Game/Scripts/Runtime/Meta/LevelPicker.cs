using System.Collections.Generic;
using Game.Levels;

namespace Game.Meta
{
    /// <summary>One level in the picker's grid: where it sits, what to show on it and whether it can be played.</summary>
    public readonly struct PickerCell
    {
        /// <summary>The level's index in the main list, or inside its bonus set.</summary>
        public readonly int Index;
        /// <summary>What the player reads: the global level number in a room, 1–10 in a set.</summary>
        public readonly int Number;
        public readonly int Stars;
        public readonly bool Locked;
        /// <summary>The level Play continues with (the first one not beaten yet).</summary>
        public readonly bool IsCurrent;

        public PickerCell(int index, int number, int stars, bool locked, bool isCurrent)
        {
            Index = index;
            Number = number;
            Stars = stars;
            Locked = locked;
            IsCurrent = isCurrent;
        }
    }

    /// <summary>
    /// The level picker's cells (stars spec, goal 1.5): a room's levels or a bonus set's, each with its best stars. Levels
    /// past the saved one are locked; a player past the last level (the 300 → 1 wrap) has every level open.
    /// </summary>
    public static class LevelPicker
    {
        public static List<PickerCell> RoomCells(LevelList list, RoomEntry room, SaveData save)
        {
            var cells = new List<PickerCell>(room.Count);
            bool isWrapped = save.levelIndex >= list.Count;
            for (int i = room.FirstIndex; i <= room.LastIndex; i++)
            {
                bool locked = !isWrapped && i > save.levelIndex;
                cells.Add(new PickerCell(i, list.NumberOf(i), StarLedger.Best(save, list.levels[i].id), locked,
                    i == save.levelIndex));
            }
            return cells;
        }

        public static List<PickerCell> SetCells(BonusSet set, SaveData save)
        {
            var cells = new List<PickerCell>(set.Count);
            int cleared = BonusProgress.Cleared(save, set.id);
            for (int i = 0; i < set.Count; i++)
                cells.Add(new PickerCell(i, i + 1, StarLedger.Best(save, set.levels[i].id), i > cleared, i == cleared));
            return cells;
        }
    }
}
