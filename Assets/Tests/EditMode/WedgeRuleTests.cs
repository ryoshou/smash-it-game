using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The owner's call: nothing stays stuck between the desks, nor between a desk and the room's walls.</summary>
    public sealed class WedgeRuleTests
    {
        private static readonly Vector3 MainTop = new Vector3(0f, 1f, 0f);
        private static readonly Vector2 MainSize = new Vector2(2f, 1.5f);
        private static readonly Vector3 BackTop = new Vector3(0f, 1.3f, 1.2f);
        private static readonly Vector2 BackSize = new Vector2(1.2f, 0.5f);

        [TestCase(0f, 0f, true)]        // the middle
        [TestCase(1f, 0.75f, true)]     // on the corner: still standing on the desk
        [TestCase(1.01f, 0f, false)]    // past the right edge
        [TestCase(-1.29f, 0.3f, false)] // leaning on the left wall
        [TestCase(0.3f, 0.76f, false)]  // past the back edge
        [TestCase(0.3f, -0.76f, false)] // past the front edge
        public void IsOver_MainDesk(float x, float z, bool expected) =>
            Assert.AreEqual(expected, WedgeRule.IsOver(new Vector3(x, 1.2f, z), MainTop, MainSize));

        [TestCase(0f, 1.2f, true)]      // on the back desk
        [TestCase(0.3f, 0.85f, false)]  // over the gap between the desks
        [TestCase(0.3f, 0.94f, false)]  // just short of the back desk's front edge
        [TestCase(0.6003f, 1.2f, true)] // set down on the side edge, settled a hair past it (R7_L154)
        [TestCase(0.61f, 1.2f, false)]  // clearly past the side edge
        [TestCase(0.7f, 1.2f, false)]   // beside the back desk, which is narrower than the main one
        public void IsOver_BackDesk(float x, float z, bool expected) =>
            Assert.AreEqual(expected, WedgeRule.IsOver(new Vector3(x, 1.5f, z), BackTop, BackSize));

        [Test]
        public void IsOver_AnyHeight() =>
            Assert.IsFalse(WedgeRule.IsOver(new Vector3(1.25f, 1.6f, 0f), MainTop, MainSize));

        [TestCase(0.59f, false)]
        [TestCase(0.6f, true)]
        public void IsStuck_AfterRestingOffTheDesksLongEnough(float restedSeconds, bool expected) =>
            Assert.AreEqual(expected, WedgeRule.IsStuck(restedSeconds, 0.6f));
    }
}
