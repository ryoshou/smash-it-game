using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class StarLedgerTests
    {
        private const string Level = "R1_L01";

        [Test]
        public void RecordWin_FirstWin_AddsAllStars()
        {
            var s = new SaveData();

            int added = StarLedger.RecordWin(s, Level, 2);

            Assert.AreEqual(2, added);
            Assert.AreEqual(2, s.stars);
            Assert.AreEqual(2, StarLedger.Best(s, Level));
        }

        [Test]
        public void RecordWin_Improve_AddsOnlyDifference()
        {
            var s = new SaveData();
            StarLedger.RecordWin(s, Level, 1);

            int added = StarLedger.RecordWin(s, Level, 3);

            Assert.AreEqual(2, added);
            Assert.AreEqual(3, s.stars);
        }

        [Test]
        public void RecordWin_Worse_AddsNothingKeepsBest()
        {
            var s = new SaveData();
            StarLedger.RecordWin(s, Level, 3);

            int added = StarLedger.RecordWin(s, Level, 1);

            Assert.AreEqual(0, added);
            Assert.AreEqual(3, StarLedger.Best(s, Level));
            Assert.AreEqual(3, s.stars);
        }

        [Test]
        public void RecordWin_ReplayAfterWrap_AddsOnlyDifference()
        {
            var s = new SaveData();
            StarLedger.RecordWin(s, Level, 2);

            int added = StarLedger.RecordWin(s, Level, 2);

            Assert.AreEqual(0, added);
            Assert.AreEqual(2, s.stars);
        }

        [TestCase(0, 1)]
        [TestCase(-3, 1)]
        [TestCase(7, 3)]
        public void RecordWin_ClampsStarsTo1To3(int given, int recorded)
        {
            var s = new SaveData();

            StarLedger.RecordWin(s, Level, given);

            Assert.AreEqual(recorded, StarLedger.Best(s, Level));
            Assert.AreEqual(recorded, s.stars);
        }

        [Test]
        public void RecordWin_KeepsLevelsApart()
        {
            var s = new SaveData();
            StarLedger.RecordWin(s, "R1_L01", 3);
            StarLedger.RecordWin(s, "birthday_01", 2);

            Assert.AreEqual(3, StarLedger.Best(s, "R1_L01"));
            Assert.AreEqual(2, StarLedger.Best(s, "birthday_01"));
            Assert.AreEqual(5, s.stars);
        }

        [Test]
        public void Best_UnknownLevel_IsZero() => Assert.AreEqual(0, StarLedger.Best(new SaveData(), "nope"));

        [Test]
        public void Add_CapsAtMaxStars()
        {
            var s = new SaveData { stars = SaveCodec.MaxStars - 1 };

            StarLedger.Add(s, 10);

            Assert.AreEqual(SaveCodec.MaxStars, s.stars);
        }

        [Test]
        public void TrySpend_Enough_Deducts()
        {
            var s = new SaveData { stars = 10 };

            Assert.IsTrue(StarLedger.TrySpend(s, 4));
            Assert.AreEqual(6, s.stars);
        }

        [Test]
        public void TrySpend_NotEnough_ReturnsFalseUnchanged()
        {
            var s = new SaveData { stars = 3 };

            Assert.IsFalse(StarLedger.TrySpend(s, 4));
            Assert.AreEqual(3, s.stars);
        }

        [Test]
        public void Total_SumsBestOfGivenIds()
        {
            var s = new SaveData();
            StarLedger.RecordWin(s, "a", 3);
            StarLedger.RecordWin(s, "b", 2);
            StarLedger.RecordWin(s, "c", 1);

            Assert.AreEqual(5, StarLedger.Total(s, new[] { "a", "b", "unknown" }));
        }

        [Test]
        public void Profile_RecordStars_SavesAndReturnsAdded()
        {
            var store = new FakeStore();
            var profile = new Profile(store);

            int added = profile.RecordStars(Level, 3);
            profile.AddStars(2);

            Assert.AreEqual(3, added);
            var reloaded = new Profile(store);
            Assert.AreEqual(5, reloaded.Data.stars);
            Assert.AreEqual(3, StarLedger.Best(reloaded.Data, Level));
        }

        [Test]
        public void Profile_ResetStars_ClearsBalanceAndBests()
        {
            var store = new FakeStore();
            var profile = new Profile(store);
            profile.RecordStars(Level, 3);

            profile.ResetStars();

            var reloaded = new Profile(store);
            Assert.AreEqual(0, reloaded.Data.stars);
            Assert.AreEqual(0, StarLedger.Best(reloaded.Data, Level));
        }

        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }
    }
}
