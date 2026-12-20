using Game.Levels;
using Game.Meta;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class WinStarsTests
    {
        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }

        private static LevelDef Level(string id)
        {
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = id;
            return level;
        }

        private static StarTable Table(string id, int three, int two)
        {
            var table = ScriptableObject.CreateInstance<StarTable>();
            table.entries = new[]
            {
                new StarTable.Entry { id = id, thresholds = new StarThresholds { threeStarShotsLeft = three, twoStarShotsLeft = two } },
            };
            return table;
        }

        [Test]
        public void Record_ShotsLeftMeetThree_GivesThreeStarsAndSaves()
        {
            var profile = new Profile(new FakeStore());
            var wins = new WinStars(Table("L1", 3, 1), profile);

            var result = wins.Record(Level("L1"), 4);

            Assert.AreEqual(3, result.Stars);
            Assert.AreEqual(3, result.Added);
            Assert.AreEqual(3, result.Balance);
            Assert.AreEqual(3, profile.Data.stars);
            Assert.AreEqual(result.Stars, wins.Last.Stars);
        }

        [Test]
        public void Record_ReplayWithSameStars_AddsNothing()
        {
            var wins = new WinStars(Table("L1", 3, 1), new Profile(new FakeStore()));
            wins.Record(Level("L1"), 2);

            var again = wins.Record(Level("L1"), 2);

            Assert.AreEqual(2, again.Stars);
            Assert.AreEqual(0, again.Added);
            Assert.AreEqual(2, again.Balance);
        }

        [Test]
        public void Record_LevelMissingFromTable_CountsOneStarAndLogsOnce()
        {
            var wins = new WinStars(Table("L1", 3, 1), new Profile(new FakeStore()));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("no star thresholds for level 'zzz'"));

            var first = wins.Record(Level("zzz"), 5);
            var second = wins.Record(Level("zzz"), 5);

            Assert.AreEqual(1, first.Stars);
            Assert.AreEqual(1, second.Stars);
        }
    }
}
