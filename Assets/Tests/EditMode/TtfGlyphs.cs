using System;
using System.Collections.Generic;

namespace Game.Tests
{
    /// <summary>
    /// Which characters a .ttf file maps to a glyph (its cmap, formats 4 and 12). Font.HasCharacter can't say: the editor
    /// answers yes for a character the OS draws through its own fallback, which a phone does not have.
    /// </summary>
    public sealed class TtfGlyphs
    {
        private readonly HashSet<int> codes = new HashSet<int>();

        public TtfGlyphs(byte[] ttf)
        {
            int tables = U16(ttf, 4);
            for (int i = 0; i < tables; i++)
            {
                int entry = 12 + i * 16;
                if (Tag(ttf, entry) != "cmap") continue;
                ReadCmap(ttf, (int)U32(ttf, entry + 8));
                return;
            }
            throw new ArgumentException("no cmap table");
        }

        public bool Has(int codePoint) => codes.Contains(codePoint);

        private void ReadCmap(byte[] d, int cmap)
        {
            int records = U16(d, cmap + 2);
            for (int i = 0; i < records; i++)
            {
                int sub = cmap + (int)U32(d, cmap + 4 + i * 8 + 4);
                int format = U16(d, sub);
                if (format == 4) ReadFormat4(d, sub);
                else if (format == 12) ReadFormat12(d, sub);
            }
        }

        private void ReadFormat4(byte[] d, int sub)
        {
            int segments = U16(d, sub + 6) / 2;
            int ends = sub + 14, starts = ends + segments * 2 + 2, deltas = starts + segments * 2, offsets = deltas + segments * 2;
            for (int s = 0; s < segments; s++)
            {
                int start = U16(d, starts + s * 2), end = U16(d, ends + s * 2);
                int delta = (short)U16(d, deltas + s * 2), rangeOffset = U16(d, offsets + s * 2);
                for (int c = start; c <= end && c < 0xFFFF; c++)
                {
                    int glyph = rangeOffset == 0
                        ? (c + delta) & 0xFFFF
                        : U16(d, offsets + s * 2 + rangeOffset + (c - start) * 2);
                    if (rangeOffset != 0 && glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                    if (glyph != 0) codes.Add(c);
                }
            }
        }

        private void ReadFormat12(byte[] d, int sub)
        {
            long groups = U32(d, sub + 12);
            for (int g = 0; g < groups; g++)
            {
                int at = sub + 16 + g * 12;
                long start = U32(d, at), end = U32(d, at + 4), glyph = U32(d, at + 8);
                for (long c = start; c <= end; c++) if (glyph + (c - start) != 0) codes.Add((int)c);
            }
        }

        private static int U16(byte[] d, int at) => (d[at] << 8) | d[at + 1];

        private static long U32(byte[] d, int at) => ((long)d[at] << 24) | ((long)d[at + 1] << 16) | ((long)d[at + 2] << 8) | d[at + 3];

        private static string Tag(byte[] d, int at) => new string(new[] { (char)d[at], (char)d[at + 1], (char)d[at + 2], (char)d[at + 3] });
    }
}
