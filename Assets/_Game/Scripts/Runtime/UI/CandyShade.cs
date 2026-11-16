using UnityEngine;

namespace Game.UI
{
    /// <summary>The dark shade a candy colour's rim, lip and text stroke take: same hue, a little more saturated, much darker.</summary>
    public static class CandyShade
    {
        public const float SaturationBoost = 1.25f;
        public const float ValueScale = 0.45f;

        public static Color Rim(Color top)
        {
            Color.RGBToHSV(top, out float h, out float s, out float v);
            return Color.HSVToRGB(h, Mathf.Min(1f, s * SaturationBoost), v * ValueScale);
        }
    }
}
