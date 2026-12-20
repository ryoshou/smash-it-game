using Game.Levels;
using Game.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class LevelPickerTests
    {
        private LevelList list;
        private RoomEntry kitchen;

        /// <summary>Two rooms of four levels (ids L0..L7); the second is the one under test.</summary>
        [SetUp]
        public void SetUp()
        {
            var themes = new[] { ScriptableObject.CreateInstance<RoomTheme>(), ScriptableObject.CreateInstance<RoomTheme>() };
            list = ScriptableObject.CreateInstance<LevelList>();
            list.levels = new LevelDef[8];
            for (int i = 0; i < 8; i++)
            {
                list.levels[i] = ScriptableObject.CreateInstance<LevelDef>();
                list.levels[i].id = "L" + i;
                list.levels[i].room = themes[i / 4];
            }
            kitchen = RoomProgress.Rooms(list, 0)[1];
        }

        [Test]
        public void RoomCells_OneCellPerLevel_WithGlobalNumbers()
        {
            var cells = LevelPicker.RoomCells(list, kitchen, new SaveData { levelIndex = 5 });
            Assert.AreEqual(4, cells.Count);
            Assert.AreEqual(4, cells[0].Index);
            Assert.AreEqual(5, cells[0].Number);
            Assert.AreEqual(7, cells[3].Index);
            Assert.AreEqual(8, cells[3].Number);
        }

        [Test]
        public void RoomCells_Current_IsUnlockedAndMarked()
        {
            var cells = LevelPicker.RoomCells(list, kitchen, new SaveData { levelIndex = 5 });
            Assert.IsTrue(cells[1].IsCurrent);
            Assert.IsFalse(cells[1].Locked);
            Assert.IsFalse(cells[0].IsCurrent);
            Assert.IsFalse(cells[2].IsCurrent);
        }

        [Test]
        public void RoomCells_PastSaved_Locked()
        {
            var cells = LevelPicker.RoomCells(list, kitchen, new SaveData { levelIndex = 5 });
            Assert.IsFalse(cells[0].Locked);
            Assert.IsTrue(cells[2].Locked);
            Assert.IsTrue(cells[3].Locked);
        }

        [Test]
        public void RoomCells_ShowBestStars()
        {
            var save = new SaveData { levelIndex = 7 };
            StarLedger.RecordWin(save, "L4", 3);
            StarLedger.RecordWin(save, "L5", 2);
            var cells = LevelPicker.RoomCells(list, kitchen, save);
            Assert.AreEqual(3, cells[0].Stars);
            Assert.AreEqual(2, cells[1].Stars);
            Assert.AreEqual(0, cells[2].Stars);
        }

        [Test]
        public void Cells_AfterWrap_AllOpen()
        {
            var save = new SaveData { levelIndex = 305 };
            foreach (var room in RoomProgress.Rooms(list, save.levelIndex))
                foreach (var cell in LevelPicker.RoomCells(list, room, save))
                {
                    Assert.IsFalse(cell.Locked, $"level {cell.Number}");
                    Assert.IsFalse(cell.IsCurrent, $"level {cell.Number}");
                }
        }

        [Test]
        public void SetCells_LockedPastCleared()
        {
            var set = ScriptableObject.CreateInstance<BonusSet>();
            set.id = "party";
            set.levels = new LevelDef[4];
            for (int i = 0; i < 4; i++)
            {
                set.levels[i] = ScriptableObject.CreateInstance<LevelDef>();
                set.levels[i].id = "P" + i;
            }
            var save = new SaveData();
            BonusProgress.RecordWin(save, "party", 1); // two beaten
            StarLedger.RecordWin(save, "P1", 3);
            var cells = LevelPicker.SetCells(set, save);
            Assert.AreEqual(4, cells.Count);
            Assert.AreEqual(1, cells[0].Number);
            Assert.AreEqual(4, cells[3].Number);
            Assert.IsFalse(cells[2].Locked); // the next unbeaten level is open
            Assert.IsTrue(cells[2].IsCurrent);
            Assert.IsTrue(cells[3].Locked);
            Assert.AreEqual(3, cells[1].Stars);
        }

        [Test]
        public void SetCells_FinishedSet_NothingLockedNothingCurrent()
        {
            var set = ScriptableObject.CreateInstance<BonusSet>();
            set.id = "party";
            set.levels = new[] { ScriptableObject.CreateInstance<LevelDef>(), ScriptableObject.CreateInstance<LevelDef>() };
            var save = new SaveData();
            BonusProgress.RecordWin(save, "party", 1);
            var cells = LevelPicker.SetCells(set, save);
            Assert.IsTrue(cells.TrueForAll(c => !c.Locked && !c.IsCurrent));
        }
    }
}
