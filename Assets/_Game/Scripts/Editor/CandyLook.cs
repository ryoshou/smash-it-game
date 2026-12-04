using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// A piece's colour: which Vector UI Pack variant it uses (Pack), plus Top (the face colour, for text drawn in
    /// it) and Rim (the dark label stroke). The pack has no orange, so Orange uses the yellow pieces.
    /// </summary>
    public readonly struct CandyLook
    {
        public static readonly CandyLook Green = new CandyLook(PackColour.Green, 0x7BE35A, 0x1F6B14);
        public static readonly CandyLook Blue = new CandyLook(PackColour.Blue, 0x5FB8FF, 0x17457E);
        public static readonly CandyLook Red = new CandyLook(PackColour.Red, 0xFF6B6B, 0x7A1414);
        public static readonly CandyLook Yellow = new CandyLook(PackColour.Yellow, 0xFFD84A, 0x8A4B00);
        public static readonly CandyLook Purple = new CandyLook(PackColour.Purple, 0x5B4BD6, 0x241A6E);
        public static readonly CandyLook Orange = new CandyLook(PackColour.Yellow, 0xFF9A3C, 0x7A2E00);
        public static readonly CandyLook Cream = new CandyLook(PackColour.Cream, 0xFFF6E6, 0x8A4B00);
        public static readonly CandyLook Black = new CandyLook(PackColour.Black, 0x2A2A3A, 0x111118);

        public readonly PackColour Pack;
        public readonly Color Top;
        public readonly Color Rim;

        private CandyLook(PackColour pack, int top, int rim)
        {
            Pack = pack;
            Top = Hex(top);
            Rim = Hex(rim);
        }

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
