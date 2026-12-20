using Game.Meta;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class SaveTests
    {
        private sealed class FakeStore : ISaveStore
        {
            public string Json;
            public string Load() => Json;
            public void Save(string json) => Json = json;
        }

        [Test]
        public void RoundTrip_KeepsEveryField()
        {
            var data = new SaveData
            {
                levelIndex = 7, sound = false, music = false, haptics = false, removeAds = true, firstRunDone = true,
            };

            var read = SaveCodec.Read(SaveCodec.Write(data));

            Assert.AreEqual(SaveCodec.Version, read.version);
            Assert.AreEqual(7, read.levelIndex);
            Assert.IsFalse(read.sound);
            Assert.IsFalse(read.music);
            Assert.IsFalse(read.haptics);
            Assert.IsTrue(read.removeAds);
            Assert.IsTrue(read.firstRunDone);
        }

        [TestCase(null)]
        [TestCase("")]
        public void Read_NullOrEmpty_ReturnsDefaults(string json) => AssertDefaults(SaveCodec.Read(json));

        [Test]
        public void Read_CorruptJson_ReturnsDefaults()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("save"));

            AssertDefaults(SaveCodec.Read("{not json"));
        }

        [Test]
        public void Read_NegativeLevel_ClampsToZero() =>
            Assert.AreEqual(0, SaveCodec.Read("{\"levelIndex\":-4}").levelIndex);

        [Test]
        public void Read_HugeLevel_ClampsToMax() =>
            Assert.AreEqual(SaveCodec.MaxLevelIndex, SaveCodec.Read("{\"levelIndex\":2147483647}").levelIndex);

        [Test]
        public void Read_UnknownFields_KeepsKnownOnes() =>
            Assert.AreEqual(3, SaveCodec.Read("{\"version\":9,\"levelIndex\":3,\"future\":1}").levelIndex);

        [Test]
        public void RecordWin_AdvancesOnlyForward()
        {
            var profile = new Profile(new FakeStore());

            profile.RecordWin(4);
            profile.RecordWin(2);

            Assert.AreEqual(5, profile.Data.levelIndex);
        }

        [Test]
        public void Setters_WriteThroughToStore()
        {
            var store = new FakeStore();
            var profile = new Profile(store);

            profile.SetMusic(false);
            profile.SetSound(false);
            profile.SetHaptics(false);
            profile.SetRemoveAds(true);
            profile.MarkFirstRunDone();
            profile.MarkCoachDone();
            var reloaded = new Profile(store).Data;

            Assert.IsFalse(reloaded.music);
            Assert.IsFalse(reloaded.sound);
            Assert.IsFalse(reloaded.haptics);
            Assert.IsTrue(reloaded.removeAds);
            Assert.IsTrue(reloaded.firstRunDone);
            Assert.IsTrue(reloaded.coachDone);
        }

        [Test]
        public void Read_SaveFromBeforeTheGuide_IsNotCoached() =>
            Assert.IsFalse(SaveCodec.Read("{\"version\":1,\"levelIndex\":0,\"firstRunDone\":true}").coachDone);

        [Test]
        public void ResetAll_RestoresDefaults()
        {
            var store = new FakeStore();
            var profile = new Profile(store);
            profile.RecordWin(9);
            profile.SetSound(false);

            profile.ResetAll();

            AssertDefaults(profile.Data);
            AssertDefaults(new Profile(store).Data);
        }

        [Test]
        public void PlayerPrefsStore_SavesAndLoadsUnderItsKey()
        {
            bool had = PlayerPrefs.HasKey(PlayerPrefsSaveStore.Key);
            string before = PlayerPrefs.GetString(PlayerPrefsSaveStore.Key, "");
            try
            {
                var store = new PlayerPrefsSaveStore();
                store.Save("{\"levelIndex\":12}");

                Assert.AreEqual("{\"levelIndex\":12}", store.Load());
                Assert.AreEqual(12, new Profile(store).Data.levelIndex);
            }
            finally
            {
                if (had) PlayerPrefs.SetString(PlayerPrefsSaveStore.Key, before);
                else PlayerPrefs.DeleteKey(PlayerPrefsSaveStore.Key);
            }
        }

        private static void AssertDefaults(SaveData data)
        {
            Assert.AreEqual(0, data.levelIndex);
            Assert.IsTrue(data.sound);
            Assert.IsTrue(data.music);
            Assert.IsTrue(data.haptics);
            Assert.IsFalse(data.removeAds);
            Assert.IsFalse(data.firstRunDone);
            Assert.IsFalse(data.coachDone);
        }

        [Test]
        public void Read_V1Save_HasEmptyBonusProgress()
        {
            var read = SaveCodec.Read("{\"version\":1,\"levelIndex\":60}");
            Assert.AreEqual(60, read.levelIndex);
            Assert.AreEqual(SaveCodec.Version, read.version);
            Assert.IsNotNull(read.bonusIds);
            Assert.IsNotNull(read.bonusCleared);
            Assert.AreEqual(0, read.bonusIds.Length);
            Assert.AreEqual(0, read.bonusCleared.Length);
        }

        [Test]
        public void RoundTrip_KeepsBonusProgress()
        {
            var data = new SaveData { bonusIds = new[] { "birthday" }, bonusCleared = new[] { 4 } };
            var read = SaveCodec.Read(SaveCodec.Write(data));
            CollectionAssert.AreEqual(new[] { "birthday" }, read.bonusIds);
            CollectionAssert.AreEqual(new[] { 4 }, read.bonusCleared);
        }

        [Test]
        public void Read_MismatchedBonusArrays_TrimsToShorter()
        {
            var data = new SaveData { bonusIds = new[] { "birthday", "lab" }, bonusCleared = new[] { 3 } };
            var read = SaveCodec.Read(SaveCodec.Write(data));
            Assert.AreEqual(1, read.bonusIds.Length);
            Assert.AreEqual(1, read.bonusCleared.Length);
            Assert.AreEqual(3, BonusProgress.Cleared(read, "birthday"));
        }

        [Test]
        public void Read_NegativeCleared_ClampsToZero()
        {
            var data = new SaveData { bonusIds = new[] { "birthday" }, bonusCleared = new[] { -5 } };
            Assert.AreEqual(0, SaveCodec.Read(SaveCodec.Write(data)).bonusCleared[0]);
        }

        [Test]
        public void Read_V2Save_GetsDefaults()
        {
            var read = SaveCodec.Read("{\"version\":2,\"levelIndex\":40,\"bonusIds\":[\"birthday\"],\"bonusCleared\":[2]}");

            Assert.AreEqual(3, read.version);
            Assert.AreEqual(40, read.levelIndex);
            Assert.AreEqual(0, read.stars);
            Assert.AreEqual(0, read.starIds.Length);
            Assert.AreEqual(0, read.starBest.Length);
            Assert.AreEqual(0, read.owned.Length);
            Assert.AreEqual("Cat", read.wornCat);
            Assert.AreEqual("", read.wornHat);
            Assert.IsTrue(read.reminders);
            Assert.IsFalse(read.reminderAsked);
        }

        [Test]
        public void RoundTrip_KeepsStarsAndCloset()
        {
            var data = new SaveData
            {
                stars = 12, starIds = new[] { "a", "b" }, starBest = new[] { 3, 1 },
                owned = new[] { "Cat_Calico", "Hat_Party" }, wornCat = "Cat_Calico", wornHat = "Hat_Party",
                reminders = false, reminderAsked = true,
            };

            var read = SaveCodec.Read(SaveCodec.Write(data));

            Assert.AreEqual(12, read.stars);
            CollectionAssert.AreEqual(new[] { "a", "b" }, read.starIds);
            CollectionAssert.AreEqual(new[] { 3, 1 }, read.starBest);
            CollectionAssert.AreEqual(new[] { "Cat_Calico", "Hat_Party" }, read.owned);
            Assert.AreEqual("Cat_Calico", read.wornCat);
            Assert.AreEqual("Hat_Party", read.wornHat);
            Assert.IsFalse(read.reminders);
            Assert.IsTrue(read.reminderAsked);
        }

        [Test]
        public void Read_TamperedStars_TrimsAndClamps()
        {
            var data = new SaveData
            {
                stars = -5,
                starIds = new[] { "a", "b", "c" }, starBest = new[] { 9, -1 },
                owned = new[] { "Hat_A", "", "Hat_A", "Hat_B" },
            };

            var read = SaveCodec.Read(SaveCodec.Write(data));

            Assert.AreEqual(0, read.stars);
            CollectionAssert.AreEqual(new[] { "a" }, read.starIds);
            CollectionAssert.AreEqual(new[] { 3 }, read.starBest);
            CollectionAssert.AreEqual(new[] { "Hat_A", "Hat_B" }, read.owned);
        }

        [Test]
        public void Read_HugeBalance_ClampsToMax()
        {
            var read = SaveCodec.Read("{\"stars\":2000000000}");
            Assert.AreEqual(SaveCodec.MaxStars, read.stars);
        }

        [Test]
        public void Read_NullOwnedAndEmptyWorn_FallsBackToDefaults()
        {
            var read = SaveCodec.Read("{\"owned\":null,\"wornCat\":\"\",\"wornHat\":null}");
            Assert.AreEqual(0, read.owned.Length);
            Assert.AreEqual("Cat", read.wornCat);
            Assert.AreEqual("", read.wornHat);
        }
    }
}
