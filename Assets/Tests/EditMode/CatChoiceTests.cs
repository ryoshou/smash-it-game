using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CatChoiceTests
    {
        [Test]
        public void Next_MovesToFollowingCat()
        {
            Assert.AreEqual(1, CatChoice.Next(0, 3));
        }

        [Test]
        public void Next_WrapsToFirst()
        {
            Assert.AreEqual(0, CatChoice.Next(2, 3));
        }

        [Test]
        public void Next_SingleCat_Stays()
        {
            Assert.AreEqual(0, CatChoice.Next(0, 1));
        }

        [Test]
        public void Next_RejectsBadInput()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CatChoice.Next(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CatChoice.Next(3, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => CatChoice.Next(-1, 3));
        }
    }
}
