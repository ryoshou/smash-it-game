using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The win's sunburst turns slowly, clockwise, on unscaled time (so it keeps turning while time is paused).</summary>
    public sealed class SpinTests
    {
        [Test]
        public void Spin_TurnsClockwiseAtItsRate()
        {
            var rays = new GameObject("Rays", typeof(RectTransform));
            var spin = rays.AddComponent<Spin>();

            spin.Step(0.5f);

            Assert.AreEqual(350f, rays.transform.localEulerAngles.z, 0.1f, "-10° at 20°/s");
            Object.DestroyImmediate(rays);
        }
    }
}
