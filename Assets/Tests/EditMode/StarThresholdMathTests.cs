using Game.Levels;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class StarThresholdMathTests
    {
        [TestCase(6, 4f, 2, 2, 1)]
        [TestCase(10, 3f, 2, 7, 3)]
        [TestCase(6, 6f, 2, 2, 1)]
        [TestCase(3, 1f, 2, 2, 1)]
        [TestCase(2, 1f, 2, 1, 0)]
        [TestCase(1, 1f, 2, 0, 0)]
        public void From_GivesThresholds(int shots, float median, int floor, int three, int two)
        {
            var t = StarThresholdMath.From(shots, median, floor);
            Assert.AreEqual(three, t.threeStarShotsLeft);
            Assert.AreEqual(two, t.twoStarShotsLeft);
        }

        [Test]
        public void From_RoundsMedianLikeMathfRoundToInt()
        {
            // 4.5 rounds to 4 (to even), 5.5 rounds to 6: three = 10 - round(median)
            Assert.AreEqual(6, StarThresholdMath.From(10, 4.5f, 2).threeStarShotsLeft);
            Assert.AreEqual(4, StarThresholdMath.From(10, 5.5f, 2).threeStarShotsLeft);
        }

        [Test]
        public void OneStarReachable_ForEveryShotCount_3To30()
        {
            for (int shots = 3; shots <= 30; shots++)
                for (int median = 1; median <= shots; median++)
                {
                    var t = StarThresholdMath.From(shots, median, 2);
                    Assert.GreaterOrEqual(t.twoStarShotsLeft, 1, $"shots {shots} median {median}");
                    Assert.IsTrue(StarThresholdMath.IsValid(t, shots), $"shots {shots} median {median}");
                }
        }

        [Test]
        public void IsValid_OneShotLevel_AcceptsOnlyZeroZero()
        {
            Assert.IsTrue(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 0, twoStarShotsLeft = 0 }, 1));
            Assert.IsFalse(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 1, twoStarShotsLeft = 0 }, 1));
        }

        [Test]
        public void IsValid_MultiShotLevel_NeedsThreeAboveTwoAndBelowShots()
        {
            Assert.IsTrue(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 2, twoStarShotsLeft = 1 }, 3));
            Assert.IsFalse(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 0, twoStarShotsLeft = 0 }, 3));
            Assert.IsFalse(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 3, twoStarShotsLeft = 1 }, 3));
            Assert.IsFalse(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 2, twoStarShotsLeft = 2 }, 4));
            Assert.IsFalse(StarThresholdMath.IsValid(new StarThresholds { threeStarShotsLeft = 2, twoStarShotsLeft = -1 }, 4));
        }
    }
}
