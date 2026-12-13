using System;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>SaveData ⇄ JSON. Never throws: a missing or corrupt save reads as defaults.</summary>
    public static class SaveCodec
    {
        public const int Version = 2;
        /// <summary>A set has 10 levels; a ceiling keeps a tampered save sane.</summary>
        public const int MaxBonusCleared = 99;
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
    }
}
