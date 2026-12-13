import unittest

import numpy as np

from meshy import fit

RED = (0.85, 0.1, 0.12)
WOOD = (0.8, 0.5, 0.2)


class TieCentresTest(unittest.TestCase):
    def test_finds_the_red_tie_on_each_side(self):
        points = np.array([[-2, 0, 5], [-2, 0, 6], [2, 0, 5], [2, 0, 6], [0, 0, 0], [-1, 0, 3]], dtype=np.float32)
        colours = np.array([RED, RED, RED, RED, WOOD, WOOD], dtype=np.float32)

        left, right = fit.tie_centres(points, colours)

        np.testing.assert_allclose(left, (-2, 0, 5.5))
        np.testing.assert_allclose(right, (2, 0, 5.5))

    def test_refuses_a_model_without_ties_on_both_sides(self):
        points = np.array([[-2, 0, 5], [2, 0, 5]], dtype=np.float32)
        colours = np.array([RED, WOOD], dtype=np.float32)

        with self.assertRaises(ValueError):
            fit.tie_centres(points, colours)


class SlingshotFitTest(unittest.TestCase):
    def test_puts_the_ties_on_the_band_anchors(self):
        left, right = np.array([-2.0, 0.4, 5.0]), np.array([2.0, 0.4, 5.0])

        scale, offset = fit.slingshot_fit(left, right)

        np.testing.assert_allclose(scale * left + offset, (-0.13, 0, 0.192), atol=1e-6)
        np.testing.assert_allclose(scale * right + offset, (0.13, 0, 0.192), atol=1e-6)


class BallFitTest(unittest.TestCase):
    def test_centres_the_ball_and_makes_it_018_across(self):
        lo, hi = np.array([1.0, 1.0, 1.0]), np.array([3.0, 2.8, 3.1])

        scale, offset = fit.ball_fit(lo, hi)

        np.testing.assert_allclose(scale * (lo + hi) / 2 + offset, (0, 0, 0), atol=1e-6)
        self.assertAlmostEqual(scale * 2.1, 0.18, places=6)
