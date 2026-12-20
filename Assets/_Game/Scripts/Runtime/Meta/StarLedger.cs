using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Stars in the save: the best per level id and the balance to spend. A win adds only what beats the old best, so
    /// replaying a level (even after the 300 → 1 wrap) never earns twice.
    /// </summary>
    public static class StarLedger
    {
        public static int Best(SaveData save, string levelId)
        {
            int i = IndexOf(save, levelId);
            return i < 0 ? 0 : save.starBest[i];
        }

        /// <summary>Records a win (1–3 stars) and returns how many stars it added to the balance.</summary>
        public static int RecordWin(SaveData save, string levelId, int stars)
        {
            stars = Mathf.Clamp(stars, 1, SaveCodec.MaxStarsPerLevel);
            int i = IndexOf(save, levelId);
            int previous = i < 0 ? 0 : save.starBest[i];
            int gain = Mathf.Max(0, stars - previous);
            if (gain == 0) return 0;
            if (i >= 0) save.starBest[i] = stars;
            else Append(save, levelId, stars);
            Add(save, gain);
            return gain;
        }

        public static void Add(SaveData save, int amount) =>
            save.stars = Mathf.Clamp(save.stars + amount, 0, SaveCodec.MaxStars);

        public static bool TrySpend(SaveData save, int price)
        {
            if (price < 0 || save.stars < price) return false;
            save.stars -= price;
            return true;
        }

        /// <summary>Best stars summed over the given level ids (unknown ids count 0).</summary>
        public static int Total(SaveData save, IEnumerable<string> levelIds)
        {
            int total = 0;
            foreach (var id in levelIds) total += Best(save, id);
            return total;
        }

        private static void Append(SaveData save, string levelId, int stars)
        {
            int n = save.starIds.Length;
            Array.Resize(ref save.starIds, n + 1);
            Array.Resize(ref save.starBest, n + 1);
            save.starIds[n] = levelId;
            save.starBest[n] = stars;
        }

        private static int IndexOf(SaveData save, string levelId)
        {
            if (save.starIds == null || save.starBest == null) return -1;
            int count = Mathf.Min(save.starIds.Length, save.starBest.Length);
            for (int i = 0; i < count; i++)
                if (save.starIds[i] == levelId) return i;
            return -1;
        }
    }
}
