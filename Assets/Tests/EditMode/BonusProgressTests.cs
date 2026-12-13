using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class BonusProgressTests
    {
        private const string Birthday = "birthday";

        [Test]
        public void Cleared_UnknownSet_IsZero() => Assert.AreEqual(0, BonusProgress.Cleared(new SaveData(), Birthday));

        [Test]
        public void RecordWin_FirstWin_ClearsOne()
        {
            var save = new SaveData();
            BonusProgress.RecordWin(save, Birthday, 0);
            Assert.AreEqual(1, BonusProgress.Cleared(save, Birthday));
        }

        [Test]
        public void RecordWin_KeepsHighest()
        {
            var save = new SaveData();
            BonusProgress.RecordWin(save, Birthday, 4);
            BonusProgress.RecordWin(save, Birthday, 1);
            Assert.AreEqual(5, BonusProgress.Cleared(save, Birthday));
        }

        [Test]
        public void RecordWin_TwoSets_KeptApart()
        {
            var save = new SaveData();
            BonusProgress.RecordWin(save, Birthday, 2);
            BonusProgress.RecordWin(save, "lab", 0);
            Assert.AreEqual(3, BonusProgress.Cleared(save, Birthday));
            Assert.AreEqual(1, BonusProgress.Cleared(save, "lab"));
        }

        [Test]
        public void IsUnlocked_AtBoundary()
        {
            Assert.IsFalse(BonusProgress.IsUnlocked(new SaveData { levelIndex = 49 }, Birthday, 50));
            Assert.IsTrue(BonusProgress.IsUnlocked(new SaveData { levelIndex = 50 }, Birthday, 50));
        }

        [Test]
        public void IsUnlocked_WithProgress_EvenIfIndexLower()
        {
            var save = new SaveData();
            BonusProgress.RecordWin(save, Birthday, 1);
            Assert.IsTrue(BonusProgress.IsUnlocked(save, Birthday, 50));
        }

        [Test]
        public void PlayIndex_FirstUnbeaten() => Assert.AreEqual(3, BonusProgress.PlayIndex(3, 10));

        [Test]
        public void PlayIndex_Done_ReplaysFromZero() => Assert.AreEqual(0, BonusProgress.PlayIndex(10, 10));
    }
}
