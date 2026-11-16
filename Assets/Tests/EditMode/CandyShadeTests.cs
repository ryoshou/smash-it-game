using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The dark rim, lip and stroke for any candy colour: same hue, a little more saturated, much darker.</summary>
    public sealed class CandyShadeTests
    {
        [Test]
        public void Rim_KeepsHue_DarkensAndSaturates()
        {
            Color top = new Color32(0xE8, 0x64, 0x7C, 255);

            Color rim = CandyShade.Rim(top);

            Color.RGBToHSV(top, out float h, out float s, out float v);
            Color.RGBToHSV(rim, out float rh, out float rs, out float rv);
            Assert.AreEqual(h, rh, 0.01f, "hue");
            Assert.AreEqual(Mathf.Min(1f, s * CandyShade.SaturationBoost), rs, 0.01f, "saturation");
            Assert.AreEqual(v * CandyShade.ValueScale, rv, 0.01f, "value");
            Assert.AreEqual(1f, rim.a);
        }

        [Test]
        public void Rim_OfGrey_StaysGrey()
        {
            Color rim = CandyShade.Rim(new Color(0.7f, 0.7f, 0.7f));

            Assert.AreEqual(rim.r, rim.g, 0.001f);
            Assert.AreEqual(rim.g, rim.b, 0.001f);
            Assert.Less(rim.r, 0.7f);
        }
    }
}
