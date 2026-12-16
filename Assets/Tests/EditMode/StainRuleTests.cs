using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class StainRuleTests
    {
        private const float Reach = 0.2f;

        [TestCase(0f, true, TestName = "Stains_WhenItBurstsOnTheSurface")]
        [TestCase(0.15f, true, TestName = "Stains_WhenTheSurfaceIsJustBelow")]
        [TestCase(0.21f, false, TestName = "NoStain_WhenTheSurfaceIsFarBelow")]
        [TestCase(-0.01f, false, TestName = "NoStain_WhenTheSurfaceIsAboveIt")]
        public void LeavesStain(float drop, bool expected)
        {
            Assert.AreEqual(expected, StainRule.LeavesStain(drop, Reach));
        }

        [Test]
        public void NoStain_WhenNothingIsBelow()
        {
            Assert.IsFalse(StainRule.LeavesStain(float.PositiveInfinity, Reach));
        }
    }
}
