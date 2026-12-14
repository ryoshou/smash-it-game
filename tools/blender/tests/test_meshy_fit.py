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


class TrimTest(unittest.TestCase):
    def test_trimming_a_seam_split_mesh_leaves_no_holes(self):
        # glTF splits vertices along texture seams; trimming without welding them first tore holes that showed the
        # floor through the yarn ball (owner, 2026-12-14).
        import bmesh
        import bpy
        from lib import export
        export.reset()
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=1.0)
        sphere = bpy.context.active_object
        shape = bmesh.new()
        shape.from_mesh(sphere.data)
        seam = [e for e in shape.edges if all(abs(v.co.x) < 1e-6 and v.co.y >= -1e-6 for v in e.verts)]
        bmesh.ops.split_edges(shape, edges=seam)
        shape.to_mesh(sphere.data)
        shape.free()
        self.assertGreater(fit.open_edges(sphere), 0, "the seam split should open the sphere")

        fit.trim(sphere, 300)

        self.assertEqual(0, fit.open_edges(sphere))
        self.assertLessEqual(fit.triangles(sphere), 320)
