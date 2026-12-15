using System;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Bonus-set progress in the save (bonus sets spec, goals 2 and 4): how many of a set's levels are beaten, and
    /// whether the set is open. A set opens once the main path is past the room it follows, or once it has progress.
    /// </summary>
    public static class BonusProgress
    {
        public static int Cleared(SaveData save, string setId)
        {
            int i = IndexOf(save, setId);
            return i < 0 ? 0 : save.bonusCleared[i];
        }

        /// <summary>Keeps the highest: replaying an early level never lowers progress.</summary>
        public static void RecordWin(SaveData save, string setId, int levelInSet)
        {
            int cleared = Mathf.Clamp(levelInSet + 1, 0, SaveCodec.MaxBonusCleared);
            int i = IndexOf(save, setId);
            if (i >= 0)
            {
                save.bonusCleared[i] = Mathf.Max(save.bonusCleared[i], cleared);
                return;
            }
            int n = save.bonusIds.Length;
            Array.Resize(ref save.bonusIds, n + 1);
            Array.Resize(ref save.bonusCleared, n + 1);
            save.bonusIds[n] = setId;
            save.bonusCleared[n] = cleared;
        }

        public static bool IsUnlocked(SaveData save, string setId, int unlockIndex) =>
            save.levelIndex >= unlockIndex || Cleared(save, setId) > 0;

        /// <summary>The first unbeaten level; a finished set replays from its first.</summary>
        public static int PlayIndex(int cleared, int count) => cleared >= count ? 0 : Mathf.Max(0, cleared);

        private static int IndexOf(SaveData save, string setId)
        {
            if (save.bonusIds == null || save.bonusCleared == null) return -1;
            int count = Mathf.Min(save.bonusIds.Length, save.bonusCleared.Length);
            for (int i = 0; i < count; i++)
                if (save.bonusIds[i] == setId) return i;
            return -1;
        }
    }
}
