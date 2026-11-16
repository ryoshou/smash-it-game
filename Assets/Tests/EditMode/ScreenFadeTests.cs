using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The flash-in's curve: opaque the frame a screen appears, gone after the fade; a zero fade is no fade.</summary>
    public sealed class ScreenFadeTests
    {
        [TestCase(0f, 0.3f, 1f)]
        [TestCase(0.15f, 0.3f, 0.5f)]
        [TestCase(0.3f, 0.3f, 0f)]
        [TestCase(1f, 0.3f, 0f)]
        [TestCase(0f, 0f, 0f)]
        public void Alpha_FallsToZeroOverTheFade(float elapsed, float seconds, float alpha) =>
            Assert.AreEqual(alpha, ScreenFade.Alpha(elapsed, seconds), 0.001f);
    }
}
