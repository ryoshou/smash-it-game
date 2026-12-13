using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Bonus sets spec, Birthday Bash: ten levels after the Kitchen, honest stacks, the party's own props.</summary>
    public sealed class BonusSetLevelTests
    {
        private static readonly HashSet<PropKind> BirthdayKinds = new HashSet<PropKind>
        {
            PropKind.GiftBoxSmall, PropKind.GiftBoxTall, PropKind.CakeBig, PropKind.CakeSmall,
            PropKind.PartyCup, PropKind.PartyHat, PropKind.Pinata,
        };

        private static BonusSet Birthday() =>
            AssetDatabase.LoadAssetAtPath<BonusSet>(BirthdayBashLevelBuilder.SetPath)
            ?? throw new AssertionException($"no Birthday Bash set at {BirthdayBashLevelBuilder.SetPath}");

        [Test]
        public void BirthdayBash_HasTenLevels()
        {
            var set = Birthday();

            Assert.AreEqual("birthday", set.id);
            Assert.AreEqual(10, set.Count);
            Assert.IsNotNull(set.theme, "the set has its party look");
            Assert.IsTrue(set.levels.All(l => l != null && l.room == set.theme), "every level uses the party look");
        }

        [Test]
        public void BonusLevels_Validate()
        {
            foreach (var level in Birthday().levels)
                Assert.IsTrue(level.Validate(out string error), $"{level.name}: {error}");
        }

        [Test]
        public void BonusLevels_PassStackRule()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PropCatalog>(PrototypeAssetBuilder.CatalogPath);
            var found = new List<string>();
            foreach (var level in Birthday().levels)
                foreach (var violation in StackRule.FindRoundSupports(level.props, catalog.Get))
                    found.Add($"{level.name}: {level.props[violation.topIndex].kind} on {level.props[violation.baseIndex].kind}");

            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void BonusLevels_ShotsFiveToTen_HardFinale()
        {
            var levels = Birthday().levels;

            Assert.IsTrue(levels.All(l => l.shots >= 5 && l.shots <= 10), "shots stay 5–10");
            Assert.AreEqual(Difficulty.Hard, levels[levels.Length - 1].difficulty, "the finale is Hard");
            Assert.AreEqual(Difficulty.Normal, levels[0].difficulty, "the set starts easy");
        }

        [Test]
        public void BonusLevels_UseBirthdayProps()
        {
            foreach (var level in Birthday().levels)
            {
                int kinds = level.props.Select(p => p.kind).Where(BirthdayKinds.Contains).Distinct().Count();
                Assert.GreaterOrEqual(kinds, 2, $"{level.name} uses at least two Birthday Bash props");
            }
        }

        [Test]
        public void BonusSetList_HasBirthdayAfterRoom2()
        {
            var list = AssetDatabase.LoadAssetAtPath<BonusSetList>(BonusSetListBuilder.ListPath)
                ?? throw new AssertionException($"no bonus set list at {BonusSetListBuilder.ListPath}");

            Assert.AreEqual(1, list.sets.Length);
            Assert.AreEqual("birthday", list.sets[0].id);
            Assert.AreEqual(2, list.sets[0].afterRoom);
        }
    }
}
