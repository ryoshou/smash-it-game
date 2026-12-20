import os
import unittest

import bpy

from lib import shapes
from meshy import build_hats
from meshy.props import HAT_WIDTH, HATS

WIDTH_TOLERANCE = 0.01 * HAT_WIDTH  # +-1% of the standard width
BASE_TOLERANCE = 0.001  # the lowest point sits on z = 0 within 1 mm
CENTRE_TOLERANCE = 0.002  # centred on the origin within 2 mm


def fresh_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def bounds(mesh):
    coords = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    return [(min(c[i] for c in coords), max(c[i] for c in coords)) for i in range(3)]


def assert_fits(case, mesh, budget):
    (x0, x1), (y0, y1), (z0, _) = bounds(mesh)
    case.assertAlmostEqual(max(x1 - x0, y1 - y0), HAT_WIDTH, delta=WIDTH_TOLERANCE, msg="widest extent")
    case.assertAlmostEqual(z0, 0.0, delta=BASE_TOLERANCE, msg="lowest point")
    case.assertAlmostEqual((x0 + x1) / 2, 0.0, delta=CENTRE_TOLERANCE, msg="centred x")
    case.assertAlmostEqual((y0 + y1) / 2, 0.0, delta=CENTRE_TOLERANCE, msg="centred y")
    case.assertLessEqual(shapes.triangles(mesh), budget, "triangles")


class HatFitTests(unittest.TestCase):
    def setUp(self):
        fresh_scene()

    def test_fit_scales_centres_and_grounds_an_offcentre_hat(self):
        brim = shapes.rounded_cylinder("Brim", 1.5, 0.2, verts=32)
        crown = shapes.rounded_cylinder("Crown", 0.7, 1.0, verts=32)
        crown.location.z = 0.2
        hat = shapes.join("Hat", [brim, crown])
        hat.location = (3.0, -2.0, 5.0)
        mesh = build_hats.prepare([hat], budget=800)
        assert_fits(self, mesh, 800)

    def test_fit_decimates_to_budget(self):
        mesh = build_hats.prepare([shapes.uv_sphere("Ball", 1.0, segments=64, rings=48)], budget=300)
        assert_fits(self, mesh, 300)

    def test_every_hat_row_is_complete(self):
        self.assertEqual({"PartyHat", "ChefHat", "Beret", "StrawHat", "WizardHat", "Crown"}, set(HATS))
        for name, row in HATS.items():
            self.assertGreater(row.budget, 0, name)

    def test_every_hat_export_fits_the_standard_size(self):
        missing = [n for n, row in HATS.items() if not os.path.isfile(os.path.join(build_hats.SOURCES, row.glb))]
        if missing:
            self.skipTest(f"Meshy sources not on this machine (git-ignored): {missing}")
        for name, row in HATS.items():
            fresh_scene()
            mesh = build_hats.prepare(build_hats.import_glb(os.path.join(build_hats.SOURCES, row.glb)), row.budget)
            with self.subTest(hat=name):
                assert_fits(self, mesh, row.budget)


if __name__ == "__main__":
    unittest.main()
