using System.Collections.Generic;
using System.IO;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Spec §6.3 gate: every level of every room has a playtest-bot result for its current layout, inside its band. Moving a
    /// prop changes the fingerprint, so this fails until tools/unity/playtest-bot.sh is re-run.
    /// </summary>
    public sealed class PlaytestReportTests
    {
        private const int LevelsPerRoom = 25;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        public void PlaytestReport_CoversEveryLevelWithCurrentLayout(int room)
        {
            string path = Path.Combine(Application.dataPath, "..", PlaytestReport.PathFor(room));
            Assert.IsTrue(File.Exists(path), $"no playtest report at {PlaytestReport.PathFor(room)}: run tools/unity/playtest-bot.sh");
            var report = JsonUtility.FromJson<PlaytestReport>(File.ReadAllText(path));
            var rows = new Dictionary<string, PlaytestReport.Row>();
            foreach (var row in report.rows) rows[row.id] = row;
            var list = AssetDatabase.LoadAssetAtPath<LevelList>(Game.Editor.GameLevelListBuilder.RoomListPath(room));
            var problems = new List<string>();

            for (int i = 0; i < list.Count; i++)
            {
                var level = list.At(i);
                var band = ClearRateBand.For(level.difficulty, (room - 1) * LevelsPerRoom + i + 1);
                if (!rows.TryGetValue(level.id, out var found)) problems.Add($"{level.id}: not in the report");
                else if (found.fingerprint != LevelFingerprint.Of(level)) problems.Add($"{level.id}: layout changed since the bot ran");
                else if (!band.Accepts(found.clearRate))
                    problems.Add($"{level.id}: clear rate {found.clearRate:0.00} outside {band.Name} band {band.Min:0.00}–{band.Max:0.00}");
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// Bonus sets spec: each set level has a fresh bot result inside its band. Set levels are never teaching levels, so
        /// the band is read as if past the teaching levels.
        /// </summary>
        [TestCase(Game.Editor.BirthdayBashLevelBuilder.SetId, Game.Editor.BirthdayBashLevelBuilder.SetPath)]
        public void SetReports_FreshAndInBand(string id, string setPath)
        {
            string path = Path.Combine(Application.dataPath, "..", PlaytestReport.PathForSet(id));
            Assert.IsTrue(File.Exists(path), $"no playtest report at {PlaytestReport.PathForSet(id)}: run SMASH_BOT_SETS={id} tools/unity/playtest-bot.sh");
            var rows = new Dictionary<string, PlaytestReport.Row>();
            foreach (var row in JsonUtility.FromJson<PlaytestReport>(File.ReadAllText(path)).rows) rows[row.id] = row;
            var set = AssetDatabase.LoadAssetAtPath<BonusSet>(setPath);
            var problems = new List<string>();

            foreach (var level in set.levels)
            {
                var band = ClearRateBand.For(level.difficulty, SetBandNumber);
                if (!rows.TryGetValue(level.id, out var found)) problems.Add($"{level.id}: not in the report");
                else if (found.fingerprint != LevelFingerprint.Of(level)) problems.Add($"{level.id}: layout changed since the bot ran");
                else if (!band.Accepts(found.clearRate))
                    problems.Add($"{level.id}: clear rate {found.clearRate:0.00} outside {band.Name} band {band.Min:0.00}–{band.Max:0.00}");
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        private const int SetBandNumber = ClearRateBand.LastTeachingLevel + 1; // set levels are never teaching levels
    }
}
