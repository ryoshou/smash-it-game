using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class StarRuleTests
    {
        [TestCase(5, 2, 1, 3)]
        [TestCase(2, 2, 1, 3)]
        [TestCase(1, 2, 1, 2)]
        [TestCase(0, 2, 1, 1)]
        [TestCase(0, 0, 0, 3)]
        public void StarsFor_ReadsShotsLeftAgainstThresholds(int left, int three, int two, int expected)
        {
            Assert.AreEqual(expected, StarRule.StarsFor(left, three, two));
        }
    }
}
