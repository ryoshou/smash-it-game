using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>SaveData ⇄ JSON. Never throws: a missing or corrupt save reads as defaults.</summary>
    public static class SaveCodec
    {
        public const int Version = 3;
        /// <summary>A set has 10 levels; a ceiling keeps a tampered save sane.</summary>
        public const int MaxBonusCleared = 99;
        /// <summary>Ceiling for the star balance, so a tampered save can't overflow it.</summary>
        public const int MaxStars = 999999;
        /// <summary>Most stars one level can give.</summary>
        public const int MaxStarsPerLevel = 3;
        public const string DefaultCat = CosmeticCatalog.DefaultCat;
        /// <summary>A sane ceiling for a saved level (a tampered save can't overflow the level number).</summary>
        public const int MaxLevelIndex = 99999;

        public static string Write(SaveData data) => JsonUtility.ToJson(data);

        public static SaveData Read(string json)
        {
            if (string.IsNullOrEmpty(json)) return new SaveData();
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Unreadable save, starting fresh: {e.Message}");
                return new SaveData();
            }
            data.levelIndex = Mathf.Clamp(data.levelIndex, 0, MaxLevelIndex);
            ReadBonus(data);
            ReadStars(data);
            ReadCloset(data);
            data.version = Version;
            return data;
        }

        /// <summary>v1 saves have no bonus arrays; a tampered save may have them out of step. Trims to the shorter.</summary>
        private static void ReadBonus(SaveData data)
        {
            var ids = data.bonusIds ?? new string[0];
            var cleared = data.bonusCleared ?? new int[0];
            int count = Mathf.Min(ids.Length, cleared.Length);
            data.bonusIds = new string[count];
            data.bonusCleared = new int[count];
            for (int i = 0; i < count; i++)
            {
                data.bonusIds[i] = ids[i] ?? "";
                data.bonusCleared[i] = Mathf.Clamp(cleared[i], 0, MaxBonusCleared);
            }
        }

        /// <summary>v2 saves have no stars. Out-of-step arrays trim to the shorter; entries with no stars are dropped.</summary>
        private static void ReadStars(SaveData data)
        {
            data.stars = Mathf.Clamp(data.stars, 0, MaxStars);
            var ids = data.starIds ?? new string[0];
            var best = data.starBest ?? new int[0];
            int count = Mathf.Min(ids.Length, best.Length);
            var keptIds = new List<string>(count);
            var keptBest = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                int stars = Mathf.Min(best[i], MaxStarsPerLevel);
                if (string.IsNullOrEmpty(ids[i]) || stars < 1) continue;
                keptIds.Add(ids[i]);
                keptBest.Add(stars);
            }
            data.starIds = keptIds.ToArray();
            data.starBest = keptBest.ToArray();
        }

        /// <summary>Owned ids lose empties and duplicates; an empty cat id falls back to the orange cat.</summary>
        private static void ReadCloset(SaveData data)
        {
            var seen = new HashSet<string>();
            var owned = new List<string>();
            foreach (var id in data.owned ?? new string[0])
                if (!string.IsNullOrEmpty(id) && seen.Add(id)) owned.Add(id);
            data.owned = owned.ToArray();
            if (string.IsNullOrEmpty(data.wornCat)) data.wornCat = DefaultCat;
            data.wornHat = data.wornHat ?? "";
        }
    }
}
