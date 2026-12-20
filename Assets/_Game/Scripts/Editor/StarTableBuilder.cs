using System;
using System.Collections.Generic;
using System.IO;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Builds StarTable.asset from the playtest bot's reports (docs/playtest). Run it after tools/unity/playtest-bot.sh;
    /// a level without a report row stops the build.
    /// </summary>
    public static class StarTableBuilder
    {
        public const string TablePath = "Assets/_Game/Levels/StarTable.asset";

        [MenuItem("Smash/Build Star Table")]
        public static void Rebuild()
        {
            var config = MetaAssetBuilder.LoadAppConfig();
            if (config == null) throw new InvalidOperationException("No AppConfig: run Smash/Build Meta Assets first.");
            var entries = new List<StarTable.Entry>();
            var missing = new List<string>();

            var levels = AssetDatabase.LoadAssetAtPath<LevelList>(GameLevelListBuilder.ListPath).levels;
            var roomRows = new Dictionary<int, Dictionary<string, PlaytestReport.Row>>();
            for (int i = 0; i < levels.Length; i++)
            {
                int room = i / LevelsPerRoom + 1;
                if (!roomRows.TryGetValue(room, out var rows)) roomRows[room] = rows = LoadRows(PlaytestReport.PathFor(room));
                AddLevel(entries, missing, levels[i], rows, config.threeStarFloor);
            }
            foreach (var set in AssetDatabase.LoadAssetAtPath<BonusSetList>(BonusSetListBuilder.ListPath).sets)
            {
                var rows = LoadRows(PlaytestReport.PathForSet(set.id));
                foreach (var level in set.levels) AddLevel(entries, missing, level, rows, config.threeStarFloor);
            }

            if (missing.Count > 0)
                throw new InvalidOperationException($"Star table not written, no playtest row for: {string.Join(", ", missing)}");

            var table = LevelAssetWriter.LoadOrCreate<StarTable>(TablePath);
            table.entries = entries.ToArray();
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"Star table: {entries.Count} levels");
        }

        private const int LevelsPerRoom = 25;

        private static void AddLevel(List<StarTable.Entry> entries, List<string> missing, LevelDef level,
            Dictionary<string, PlaytestReport.Row> rows, int floor)
        {
            if (!rows.TryGetValue(level.id, out var row)) { missing.Add(level.id); return; }
            entries.Add(new StarTable.Entry
            {
                id = level.id,
                fingerprint = row.fingerprint,
                thresholds = StarThresholdMath.From(level.shots, row.medianShotsOnWin, floor),
            });
        }

        private static Dictionary<string, PlaytestReport.Row> LoadRows(string relativePath)
        {
            var rows = new Dictionary<string, PlaytestReport.Row>();
            string path = Path.Combine(Application.dataPath, "..", relativePath);
            if (!File.Exists(path)) return rows; // every level of it is then reported missing
            foreach (var row in JsonUtility.FromJson<PlaytestReport>(File.ReadAllText(path)).rows) rows[row.id] = row;
            return rows;
        }
    }
}
