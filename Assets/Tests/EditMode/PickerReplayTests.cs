using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class PickerReplayTests
    {
        private const int ListCount = 300;
        private PickerReplay replay;

        [SetUp]
        public void SetUp() => replay = new PickerReplay();

        [Test]
        public void Fresh_IsNotActive() => Assert.IsFalse(replay.IsActive);

        [Test]
        public void PickRoomLevel_BelowSaved_StartsReplayOfThatRoom()
        {
            replay.PickRoomLevel(2, 30, 60, ListCount);
            Assert.IsTrue(replay.IsActive);
            Assert.AreEqual(2, replay.RoomNumber);
        }

        [Test]
        public void PickRoomLevel_AtSaved_PlaysNormally()
        {
            replay.PickRoomLevel(2, 60, 60, ListCount);
            Assert.IsFalse(replay.IsActive);
        }

        [Test]
        public void PickRoomLevel_ReachingSaved_ClearsEarlierReplay()
        {
            replay.PickRoomLevel(2, 30, 60, ListCount);
            replay.PickRoomLevel(3, 60, 60, ListCount);
            Assert.IsFalse(replay.IsActive);
        }

        [Test]
        public void PickRoomLevel_NewPick_ReplacesTheTarget()
        {
            replay.PickRoomLevel(2, 30, 60, ListCount);
            replay.PickRoomLevel(1, 3, 60, ListCount);
            Assert.AreEqual(1, replay.RoomNumber);
        }

        [Test]
        public void PickRoomLevel_AfterWrap_PlaysNormally()
        {
            replay.PickRoomLevel(1, 3, 305, ListCount);
            Assert.IsFalse(replay.IsActive);
        }

        [Test]
        public void PickSetLevel_BeatenLevel_StartsReplayOfThatSet()
        {
            var set = ScriptableObject.CreateInstance<BonusSet>();
            replay.PickSetLevel(set, 2, 5);
            Assert.IsTrue(replay.IsActive);
            Assert.AreSame(set, replay.Set);
            Assert.AreEqual(0, replay.RoomNumber);
        }

        [Test]
        public void PickSetLevel_NextUnbeaten_PlaysNormally()
        {
            replay.PickSetLevel(ScriptableObject.CreateInstance<BonusSet>(), 5, 5);
            Assert.IsFalse(replay.IsActive);
        }

        [Test]
        public void Clear_EndsTheReplay()
        {
            replay.PickRoomLevel(2, 30, 60, ListCount);
            replay.Clear();
            Assert.IsFalse(replay.IsActive);
            Assert.AreEqual(0, replay.RoomNumber);
        }
    }
}
