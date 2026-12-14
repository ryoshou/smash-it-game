import unittest

import numpy as np

from cat import blink

ORANGE = (1.0, 0.5, 0.05)
BLACK_FUR = (0.08, 0.08, 0.08)
EYE = (0.06, 0.04, 0.03)
SHINE = (1.0, 1.0, 1.0)
WHITE_FUR = (0.95, 0.92, 0.85)


def _disc(colors, cx, cy, r, color):
    h, w, _ = colors.shape
    ys, xs = np.mgrid[0:h, 0:w]
    colors[(xs - cx) ** 2 + (ys - cy) ** 2 <= r * r] = color


def _face(calico=False, rim=True):
    """A front view, rows top to bottom: orange fur, two eyes, each with a white shine spot."""
    colors = np.zeros((200, 300, 3), dtype=np.float32)
    colors[:] = ORANGE
    if calico:
        colors[:, 170:] = BLACK_FUR      # a black patch around the right eye
        if rim:
            _disc(colors, 210, 100, 34, SHINE)  # the white rim that outlines the eye on the patch
    for cx in (90, 210):
        _disc(colors, cx, 100, 30, EYE)
        _disc(colors, cx - 8, 90, 7, SHINE)
    return colors


class FindEyesTests(unittest.TestCase):
    def test_finds_both_eyes(self):
        eyes = blink.find_eyes(_face())
        self.assertEqual(len(eyes), 2)
        centres = sorted(np.argwhere(mask).mean(0)[1] for mask in eyes)
        self.assertAlmostEqual(centres[0], 90, delta=4)
        self.assertAlmostEqual(centres[1], 210, delta=4)

    def test_eye_on_a_black_patch_is_found_and_the_patch_is_not(self):
        eyes = blink.find_eyes(_face(calico=True))
        self.assertEqual(len(eyes), 2)
        for mask in eyes:
            self.assertLess(mask.sum(), 0.1 * mask.size, "a fur patch was taken for an eye")

    def test_eye_merged_into_a_black_patch_is_mirrored_from_the_other(self):
        """No rim: the right eye joins the patch, so the left eye is mirrored across the face's middle."""
        eyes = blink.find_eyes(_face(calico=True, rim=False), centre_col=150)
        self.assertEqual(len(eyes), 2)
        self.assertAlmostEqual(np.argwhere(eyes[1]).mean(0)[1], 210, delta=4)

    def test_mirror_needs_an_eye_there(self):
        colors = _face()
        colors[:, 150:] = ORANGE  # one eye only: nothing dark where the mirror lands
        with self.assertRaisesRegex(ValueError, "eyes"):
            blink.find_eyes(colors, centre_col=150)

    def test_no_eyes_fails_clearly(self):
        colors = np.zeros((200, 300, 3), dtype=np.float32)
        colors[:] = ORANGE
        with self.assertRaisesRegex(ValueError, "eyes"):
            blink.find_eyes(colors)


class LidBlendTests(unittest.TestCase):
    def test_lid_on_a_border_takes_the_fur_on_each_side(self):
        """An eye on the orange/white border: the lid's top is orange, its bottom white, like the face around it."""
        colors = np.zeros((200, 300, 3), dtype=np.float32)
        colors[:100] = ORANGE
        colors[100:] = WHITE_FUR
        for cx in (90, 210):
            _disc(colors, cx, 100, 30, EYE)
            _disc(colors, cx - 8, 90, 7, SHINE)
        closed = blink.close_eyes(colors, blink.find_eyes(colors))
        self.assertTrue(np.allclose(closed[75, 90], ORANGE, atol=0.08))
        self.assertTrue(np.allclose(closed[125, 90], WHITE_FUR, atol=0.08))


class CloseEyesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.open = _face(calico=True)
        cls.eyes = blink.find_eyes(cls.open)
        cls.closed = blink.close_eyes(cls.open, cls.eyes)

    def test_no_shine_left_in_the_eyes(self):
        for mask in self.eyes:
            self.assertLess(self.closed[mask].min(axis=1).max(), 0.9)

    def test_lids_take_the_fur_above_each_eye(self):
        self.assertTrue(np.allclose(self.closed[85, 90], ORANGE, atol=0.05))     # left eye under orange fur
        self.assertTrue(np.allclose(self.closed[85, 210], BLACK_FUR, atol=0.05))  # right eye under the patch

    def test_lash_line_drawn_across_each_eye(self):
        for cx in (90, 210):
            column = self.closed[60:140, cx].sum(axis=1)
            self.assertLess(column.min(), 0.4, f"no dark lash in the eye at x={cx}")

    def test_outside_the_eyes_unchanged(self):
        outside = ~(self.eyes[0] | self.eyes[1])
        grown = blink.grow(self.eyes[0] | self.eyes[1], blink.RIM_PIXELS + 1)
        keep = outside & ~grown
        self.assertTrue(np.array_equal(self.closed[keep], self.open[keep]))
