using System.Collections.Generic;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Gate: every level of the game and of every bonus set has a star entry for its current layout, inside the rules.
    /// </summary>
    public sealed class StarTableTests
    {
        private const string Fix = "re-run tools/unity/playtest-bot.sh, then Smash/Build Star Table";

        [Test]
        public void StarTable_CoversEveryLevelWithCurrentLayout()
        {
            var table = AssetDatabase.LoadAssetAtPath<StarTable>(Game.Editor.StarTableBuilder.TablePath);
            Assert.IsNotNull(table, $"no star table at {Game.Editor.StarTableBuilder.TablePath}: {Fix}");
            var levels = new List<LevelDef>(AssetDatabase.LoadAssetAtPath<LevelList>(Game.Editor.GameLevelListBuilder.ListPath).levels);
            foreach (var set in AssetDatabase.LoadAssetAtPath<BonusSetList>(Game.Editor.BonusSetListBuilder.ListPath).sets)
                levels.AddRange(set.levels);

            var problems = new List<string>();
            foreach (var level in levels)
            {
                var entry = table.Find(level.id);
                if (entry == null) problems.Add($"{level.id}: no star entry");
                else if (entry.fingerprint != LevelFingerprint.Of(level)) problems.Add($"{level.id}: layout changed since the table was built");
                else if (!StarThresholdMath.IsValid(entry.thresholds, level.shots))
                    problems.Add($"{level.id}: thresholds ({entry.thresholds.threeStarShotsLeft},{entry.thresholds.twoStarShotsLeft}) invalid for {level.shots} shots");
            }

            Assert.IsEmpty(problems, Fix + "\n" + string.Join("\n", problems));
        }
    }
}
