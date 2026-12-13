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
    def test_puts_the_ties_just_under_the_band_anchors(self):
        # Seen from the player's camera above, a cord leaving the arm at the tie's centre shows below the tie, so the
        # ties sit 0.015 under the anchors: the cords come out of them.
        left, right = np.array([-2.0, 0.4, 5.0]), np.array([2.0, 0.4, 5.0])

        scale, offset = fit.slingshot_fit(left, right)

        np.testing.assert_allclose(scale * left + offset, (-0.13, 0, 0.177), atol=1e-6)
        np.testing.assert_allclose(scale * right + offset, (0.13, 0, 0.177), atol=1e-6)


class BallFitTest(unittest.TestCase):
    def test_centres_the_ball_and_makes_it_018_across(self):
        lo, hi = np.array([1.0, 1.0, 1.0]), np.array([3.0, 2.8, 3.1])

        scale, offset = fit.ball_fit(lo, hi)

        np.testing.assert_allclose(scale * (lo + hi) / 2 + offset, (0, 0, 0), atol=1e-6)
        self.assertAlmostEqual(scale * 2.1, 0.18, places=6)


class YarnCoreTest(unittest.TestCase):
    def test_core_sits_just_under_the_innermost_strands(self):
        rng = np.random.default_rng(1)
        directions = rng.normal(size=(500, 3))
        directions /= np.linalg.norm(directions, axis=1, keepdims=True)
        radii = np.linspace(0.06, 0.09, 500)
        points = directions * radii[:, None]

        radius = fit.core_radius(points)

        self.assertGreater(radius, 0.06)
        self.assertLess(radius, 0.065)

    def test_core_colour_is_a_shaded_texel_of_the_yarn(self):
        pixels = np.zeros((4, 4, 4), dtype=np.float32)
        pixels[..., :3] = (1.0, 0.3, 0.35)
        pixels[2, 1, :3] = (0.85, 0.2, 0.24)

        u, v = fit.shaded_texel_uv(pixels, quantile=0.0)

        self.assertAlmostEqual(u, 1.5 / 4)
        self.assertAlmostEqual(v, 2.5 / 4)
