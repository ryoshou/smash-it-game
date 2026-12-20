using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>Star thresholds per level id, generated from the playtest bot's reports (StarTableBuilder).</summary>
    public sealed class StarTable : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            public string fingerprint;
            public StarThresholds thresholds;
        }

        public Entry[] entries = new Entry[0];

        public Entry Find(string levelId)
        {
            foreach (var entry in entries)
                if (entry.id == levelId) return entry;
            return null;
        }

        public bool TryGet(string levelId, out StarThresholds thresholds)
        {
            var entry = Find(levelId);
            thresholds = entry != null ? entry.thresholds : default;
            return entry != null;
        }
    }
}
