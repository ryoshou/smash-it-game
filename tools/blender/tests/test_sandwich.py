"""The sandwich comes apart into its layers when it breaks (owner 2026-12-17), like the burger."""
import os
import sys
import tempfile
import unittest

import bmesh  # noqa: E402

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import export  # noqa: E402
from props import sandwich  # noqa: E402


def _span(part):
    zs = [v.co.z for v in part.data.vertices]
    return min(zs), max(zs)


class SandwichTests(unittest.TestCase):
    def setUp(self):
        export.reset()

    def test_comes_apart_into_six_layers(self):
        self.assertEqual(6, len(sandwich.layers()))

    def test_toothpick_and_olive_stay_together_on_top(self):
        top = sandwich.layers()[-1]
        self.assertEqual("toothpick", top.name)
        self.assertGreater(_span(top)[1] - _span(top)[0], 0.1, "the toothpick with its olive, standing up")

    def test_layers_rest_on_each_other_without_sinking_in(self):
        parts = sandwich.layers()
        for below, above in zip(parts, parts[1:]):
            self.assertGreaterEqual(_span(above)[0], _span(below)[1] - 0.001, msg=above.name)

    def test_every_piece_is_closed_so_no_hole_shows_once_it_comes_apart(self):
        for piece in sandwich.layers():
            bm = bmesh.new()
            bm.from_mesh(piece.data)
            open_edges = sum(1 for e in bm.edges if e.is_boundary)
            bm.free()
            self.assertEqual(0, open_edges, piece.name)

    def test_build_writes_the_broken_set(self):
        with tempfile.TemporaryDirectory() as out:
            sandwich.build(out)
            self.assertTrue(os.path.isfile(os.path.join(out, "Sandwich_broken.fbx")))


if __name__ == "__main__":
    unittest.main()
