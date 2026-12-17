"""The burger is one mesh whole, and comes apart into its six layers when it breaks (owner 2026-12-17)."""
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import export  # noqa: E402
from props import burger  # noqa: E402


def _span(part):
    zs = [v.co.z for v in part.data.vertices]
    return min(zs), max(zs)


class BurgerTests(unittest.TestCase):
    def setUp(self):
        export.reset()

    def test_layers_stack_bottom_to_top(self):
        self.assertEqual(list(burger.LAYERS), [p.name for p in burger.stack()])

    def test_broken_layers_rest_on_each_other_without_sinking_in(self):
        parts = burger.stack(overlap=0.0)
        for below, above in zip(parts, parts[1:]):
            self.assertAlmostEqual(_span(below)[1], _span(above)[0], delta=0.001, msg=above.name)

    def test_build_writes_the_whole_burger_and_its_layers(self):
        with tempfile.TemporaryDirectory() as out:
            burger.build(out)
            self.assertTrue(os.path.isfile(os.path.join(out, "Burger.fbx")))
            self.assertTrue(os.path.isfile(os.path.join(out, "Burger_broken.fbx")))


if __name__ == "__main__":
    unittest.main()
