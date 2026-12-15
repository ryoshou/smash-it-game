"""Keycap legends are built in the UI's font, Lilita One (owner, 2026-12-15), and stay inside the dished face."""
import os
import sys
import unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import export  # noqa: E402
from props import keycap  # noqa: E402


def extent(obj):
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    return [(min(p[i] for p in pts), max(p[i] for p in pts)) for i in range(3)]


class KeycapLegendTests(unittest.TestCase):
    def setUp(self):
        export.reset()

    def test_legends_use_lilita_one(self):
        self.assertTrue(keycap.font().filepath.endswith("LilitaOne-Regular.ttf"))
        keycap.legend("A")
        fonts = [f for f in keycap.bpy.data.fonts if f.filepath.endswith("LilitaOne-Regular.ttf")]
        self.assertEqual(1, len(fonts), "loaded once")

    def test_missing_font_fails_loudly(self):
        with mock.patch.object(keycap, "FONT_PATH", "no/such/font.ttf"):
            with self.assertRaises(FileNotFoundError):
                keycap.font()

    def test_word_legends_fit_the_face(self):
        for name in ("Keycap2u", "KeycapEnter"):
            width, text = keycap.SIZES[name]
            (x0, x1), _, (z0, z1) = extent(keycap.legend(text))
            rim = min(width, keycap.TALL) * 0.12
            face = width * keycap.FACE_SCALE - 2 * rim
            self.assertLess(x1 - x0, face, name)
            self.assertLess(z1 - z0, keycap.TALL - 2 * rim, name)
            self.assertGreater(x1 - x0, face * 0.55, f"{name}: readable from the slingshot")

    def test_single_letter_fits_and_is_bigger(self):
        _, _, (z0, z1) = extent(keycap.legend("A"))
        rim = keycap.TALL * 0.12
        self.assertGreater(z1 - z0, 0.42 * keycap.TALL * 0.7, "bigger than the old letter")
        self.assertLess(z1 - z0, keycap.TALL - 2 * rim, "inside the face")

    def test_legend_stands_proud(self):
        _, (y0, _), _ = extent(keycap.legend("S"))
        self.assertAlmostEqual(-keycap.DEEP / 2 - keycap.LEGEND_PROUD, y0, delta=0.001)


if __name__ == "__main__":
    unittest.main()
