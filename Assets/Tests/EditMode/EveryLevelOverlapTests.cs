using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>No level spawns box props inside each other, except the listed ones still waiting for a new layout.</summary>
    public sealed class EveryLevelOverlapTests
    {
        /// <summary>
        /// Levels built before this check. Fix a layout, re-run the playtest bot on it, then take it off this list;
        /// never add to it.
        /// </summary>
        private static readonly string[] WaitingForANewLayout =
        {
            "R2_L31", "R2_L41",
            "R6_L128", "R6_L129",
            "R8_L176", "R8_L178", "R8_L180", "R8_L186", "R8_L190", "R8_L192", "R8_L200",
            "R12_L285", "R12_L299",
        };

        [Test]
        public void EveryLevel_SpawnsNoBoxPropInsideAnother()
        {
            var found = Overlaps();

            var problems = found.Where(pair => !WaitingForANewLayout.Contains(pair.Key)).Select(pair => $"{pair.Key}: {pair.Value}");

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void WaitingList_HoldsOnlyLevelsThatStillOverlap()
        {
            var found = Overlaps();

            var done = WaitingForANewLayout.Where(name => !found.ContainsKey(name));

            Assert.IsEmpty(done, "fixed, take off the list: " + string.Join(", ", done));
        }

        /// <summary>Level name → its deepest overlap, across the twelve rooms and the bonus set.</summary>
        private static Dictionary<string, string> Overlaps()
        {
            var catalog = Load<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            var levels = Load<LevelList>(GameLevelListBuilder.ListPath).levels
                .Concat(Load<BonusSet>(BirthdayBashLevelBuilder.SetPath).levels);
            var found = new Dictionary<string, string>();
            foreach (var level in levels)
            {
                var overlaps = SpawnOverlapRule.Find(level.props, catalog.Get);
                if (overlaps.Count == 0) continue;
                var worst = overlaps.OrderByDescending(o => o.depth).First();
                found[level.name] = $"{level.props[worst.firstIndex].kind} in {level.props[worst.secondIndex].kind}, " +
                    $"{worst.depth:0.000} m ({overlaps.Count} pairs)";
            }
            return found;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new AssertionException($"no {typeof(T).Name} at {path}");
    }
}
