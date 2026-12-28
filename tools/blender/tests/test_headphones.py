"""The Gaming Den headphones: one unbroken band from ear cup to ear cup, its ends hidden inside the cups."""
import math
import os
import sys
import unittest

from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import export  # noqa: E402
from props import headphones  # noqa: E402

ARCH_CENTRE = Vector((0.0, 0.0, headphones.CUP_RADIUS))


class HeadphonesTests(unittest.TestCase):
    def setUp(self):
        export.reset()
        obj = headphones.headphones()
        self.points = [obj.matrix_world @ v.co for v in obj.data.vertices]
        self.tree = BVHTree.FromPolygons(self.points, [tuple(p.vertices) for p in obj.data.polygons])

    def test_band_has_no_gaps(self):
        gaps = [degrees for degrees in range(181) if not self._band_at(math.radians(degrees))]
        self.assertEqual([], gaps, "nothing of the band at these angles along the arch")

    def test_band_ends_stay_inside_the_ear_cups(self):
        outer_face = headphones.SPAN + headphones.CUP_DEPTH / 2
        self.assertLessEqual(max(abs(p.x) for p in self.points), outer_face + 0.0005)

    def _band_at(self, angle):
        outwards = Vector((math.cos(angle), 0.0, math.sin(angle)))
        hit = self.tree.ray_cast(ARCH_CENTRE, outwards)
        return hit[0] is not None


if __name__ == "__main__":
    unittest.main()
