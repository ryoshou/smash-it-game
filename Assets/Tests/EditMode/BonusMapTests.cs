using Game.Levels;
using Game.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class BonusMapTests
    {
        private LevelList list;
        private BonusSetList sets;
        private BonusSet set;

        [SetUp]
        public void SetUp()
        {
            var themes = new[] { Theme(), Theme(), Theme() };
            list = ScriptableObject.CreateInstance<LevelList>();
            list.levels = new LevelDef[6];
            for (int i = 0; i < 6; i++) list.levels[i] = Level(themes[i / 2]);
            set = ScriptableObject.CreateInstance<BonusSet>();
            set.id = "birthday";
            set.afterRoom = 2;
            set.levels = new[] { Level(Theme()), Level(Theme()), Level(Theme()) };
            sets = ScriptableObject.CreateInstance<BonusSetList>();
            sets.sets = new[] { set };
        }

        [Test]
        public void Entries_InsertsSetAfterItsRoom()
        {
            var entries = BonusMap.Entries(list, sets, new SaveData());
            Assert.AreEqual(4, entries.Count);
            Assert.AreEqual(MapEntryKind.Room, entries[0].Kind);
            Assert.AreEqual(MapEntryKind.Room, entries[1].Kind);
            Assert.AreEqual(MapEntryKind.Bonus, entries[2].Kind);
            Assert.AreEqual(MapEntryKind.Room, entries[3].Kind);
            Assert.AreSame(set, entries[2].Bonus.Set);
            Assert.AreEqual(3, entries[3].Room.Number);
        }

        [Test]
        public void Entries_LockedBeforeRoomDone() =>
            Assert.AreEqual(BonusState.Locked, Bonus(new SaveData { levelIndex = 3 }).State);

        [Test]
        public void Entries_OpenAtUnlockIndex()
        {
            var bonus = Bonus(new SaveData { levelIndex = 4 });
            Assert.AreEqual(BonusState.Open, bonus.State);
            Assert.AreEqual(0, bonus.Cleared);
            Assert.IsTrue(bonus.CanPlay);
        }

        [Test]
        public void Entries_DoneWhenAllCleared()
        {
            var save = new SaveData { levelIndex = 4 };
            BonusProgress.RecordWin(save, "birthday", 2);
            Assert.AreEqual(BonusState.Done, Bonus(save).State);
            Assert.AreEqual(3, Bonus(save).Cleared);
        }

        [Test]
        public void Entries_UnlockAll_OpensLockedSet() =>
            Assert.AreEqual(BonusState.Open, BonusMap.Entries(list, sets, new SaveData(), unlockAll: true)[2].Bonus.State);

        [Test]
        public void Entries_NullSets_RoomsOnly()
        {
            var entries = BonusMap.Entries(list, null, new SaveData());
            Assert.AreEqual(3, entries.Count);
            Assert.IsTrue(entries.TrueForAll(e => e.Kind == MapEntryKind.Room));
        }

        [Test]
        public void UnlockIndex_IsFirstLevelAfterRoom() => Assert.AreEqual(4, BonusMap.UnlockIndex(list, set));

        [Test]
        public void At_ClampsWithoutWrapping() => Assert.AreSame(set.levels[2], set.At(7));

        private BonusEntry Bonus(SaveData save) => BonusMap.Entries(list, sets, save)[2].Bonus;

        private static RoomTheme Theme() => ScriptableObject.CreateInstance<RoomTheme>();

        private static LevelDef Level(RoomTheme room)
        {
            var level = ScriptableObject.CreateInstance<LevelDef>();
            level.room = room;
            return level;
        }
    }
}
