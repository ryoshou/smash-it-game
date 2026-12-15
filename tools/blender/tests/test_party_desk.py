"""The Birthday Bash desk: same top height and footprint as every desk, a check cloth on top that drapes over the edges."""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import export  # noqa: E402
from props import office_desk  # noqa: E402


class PartyDeskTests(unittest.TestCase):
    def setUp(self):
        export.reset()
        self.desk = office_desk.desk("PartyDesk", *office_desk.STYLES["PartyDesk"])
        self.world = [self.desk.matrix_world @ v.co for v in self.desk.data.vertices]

    def test_cloth_top_sits_at_the_play_surface(self):
        top = max(p.z for p in self.world)
        self.assertAlmostEqual(office_desk.SURFACE_Z, top, delta=0.006)

    def test_cloth_drapes_over_the_edges(self):
        xs = [p.x for p in self.world]
        self.assertGreater(max(xs), office_desk.TOP[0] / 2)
        low = [p.z for p in self.world if abs(p.x) > office_desk.TOP[0] / 2]
        self.assertLess(min(low), office_desk.SURFACE_Z - office_desk.CLOTH_DROP + 0.01)

    def test_cloth_is_red_and_white_check(self):
        from lib import atlas
        from lib.palette import CELLS
        uvs = [l.uv for l in self.desk.data.uv_layers.active.data]
        for cell in ("red", "white"):
            u0, v0, u1, v1 = atlas.cell_rect(*CELLS[cell])
            self.assertTrue(any(u0 < uv.x < u1 and v0 < uv.y < v1 for uv in uvs), cell)

if __name__ == "__main__":
    unittest.main()
