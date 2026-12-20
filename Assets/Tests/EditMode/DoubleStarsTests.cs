using Game.Levels;
using Game.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The "watch an ad to double this win's stars" offer: when it shows, and what applying it does.</summary>
    public sealed class DoubleStarsTests
    {
        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }

        private static WinStars NewWins(out Profile profile)
        {
            profile = new Profile(new FakeStore());
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "L1";
            var table = ScriptableObject.CreateInstance<StarTable>();
            table.entries = new[]
            {
                new StarTable.Entry { id = "L1", thresholds = new StarThresholds { threeStarShotsLeft = 3, twoStarShotsLeft = 1 } },
            };
            var wins = new WinStars(table, profile);
            wins.Record(level, 4);
            return wins;
        }

        [Test]
        public void Offer_WhenAddedAndReady_True() => Assert.IsTrue(DoubleStars.IsOffered(2, true, false));

        [Test]
        public void Offer_ZeroAdded_False() => Assert.IsFalse(DoubleStars.IsOffered(0, true, false));

        [Test]
        public void Offer_NotReady_False() => Assert.IsFalse(DoubleStars.IsOffered(2, false, false));

        [Test]
        public void Offer_AlreadyUsed_False() => Assert.IsFalse(DoubleStars.IsOffered(2, true, true));

        [Test]
        public void Offer_AfterUnfinishedAd_StillOffered()
        {
            var wins = NewWins(out var profile);

            // The ad was closed early: the app never calls ApplyDouble.

            Assert.IsTrue(DoubleStars.IsOffered(wins.Last.Added, true, wins.DoubleUsed));
            Assert.AreEqual(3, profile.Data.stars);
        }

        [Test]
        public void ApplyDouble_AddsThisWinsStarsOnce()
        {
            var wins = NewWins(out var profile);

            int first = wins.ApplyDouble();
            int second = wins.ApplyDouble();

            Assert.AreEqual(3, first);
            Assert.AreEqual(0, second);
            Assert.AreEqual(6, profile.Data.stars);
            Assert.AreEqual(6, wins.Last.Balance);
            Assert.IsTrue(wins.DoubleUsed);
            Assert.IsFalse(DoubleStars.IsOffered(wins.Last.Added, true, wins.DoubleUsed));
        }

        [Test]
        public void ApplyDouble_NothingAdded_DoesNothing()
        {
            var wins = NewWins(out var profile);
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "L1";
            wins.Record(level, 4);

            int added = wins.ApplyDouble();

            Assert.AreEqual(0, added);
            Assert.AreEqual(3, profile.Data.stars);
        }

        [Test]
        public void Record_ResetsDoubleUsed()
        {
            var wins = NewWins(out _);
            wins.ApplyDouble();
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.id = "L1";

            wins.Record(level, 4);

            Assert.IsFalse(wins.DoubleUsed);
        }
    }
}
