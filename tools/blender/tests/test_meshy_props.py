import unittest

import bpy

from lib import atlas, palette, recolour, shapes
from meshy import build_props


def fresh_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def textured(obj, rgb):
    """A Meshy-like mesh: one material whose Base Color is an image texture of one colour."""
    image = bpy.data.images.new("Tex", 4, 4)
    image.pixels = [*rgb, 1.0] * 16
    material = bpy.data.materials.new("Meshy")
    material.use_nodes = True
    tex = material.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = image
    bsdf = material.node_tree.nodes["Principled BSDF"]
    material.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    obj.data.materials.append(material)
    if not obj.data.uv_layers:
        obj.data.uv_layers.new()
    return obj


class MeshyPropTests(unittest.TestCase):
    def setUp(self):
        fresh_scene()

    def test_grounds_and_scales(self):
        obj = textured(shapes.rounded_box("Box", (2.0, 2.0, 2.0), base_at_origin=False), (0.9, 0.1, 0.1))
        prop = build_props.prepare([obj], height=0.3, budget=500)
        zs = [(prop.matrix_world @ v.co).z for v in prop.data.vertices]
        xs = [(prop.matrix_world @ v.co).x for v in prop.data.vertices]
        self.assertAlmostEqual(min(zs), 0.0, places=4)
        self.assertAlmostEqual(max(zs), 0.3, places=3)
        self.assertAlmostEqual((min(xs) + max(xs)) / 2, 0.0, places=4)

    def test_decimates_to_budget(self):
        obj = textured(shapes.uv_sphere("Ball", 1.0, segments=64, rings=48), (0.2, 0.4, 0.9))
        prop = build_props.prepare([obj], height=0.3, budget=300)
        self.assertLessEqual(shapes.triangles(prop), 300)

    def test_faces_land_in_atlas_cells(self):
        obj = textured(shapes.rounded_box("Box", (1.0, 1.0, 1.0)), (0.9, 0.1, 0.1))
        prop = build_props.prepare([obj], height=0.3, budget=500)
        cols, rows = palette.GRID
        uv = prop.data.uv_layers.active.data
        for poly in prop.data.polygons:
            cells = {(int(uv[li].uv.x * cols), int(uv[li].uv.y * rows)) for li in poly.loop_indices}
            self.assertEqual(1, len(cells), "a face stays inside one atlas cell")

    def test_red_texture_becomes_red_cell(self):
        obj = textured(shapes.rounded_box("Box", (1.0, 1.0, 1.0)), (0.85, 0.12, 0.12))
        prop = build_props.prepare([obj], height=0.3, budget=500)
        uv = prop.data.uv_layers.active.data
        cols, rows = palette.GRID
        loop = prop.data.polygons[0].loop_indices[0]
        self.assertEqual(palette.CELLS["red"], (int(uv[loop].uv.x * cols), int(uv[loop].uv.y * rows)))

    def test_drops_meshy_material(self):
        obj = textured(shapes.rounded_box("Box", (1.0, 1.0, 1.0)), (0.5, 0.5, 0.5))
        prop = build_props.prepare([obj], height=0.3, budget=500)
        self.assertEqual(0, len([m for m in prop.data.materials if m and m.name == "Meshy"]))

    def test_trim_cuts_the_bow_off_flat(self):
        box = shapes.rounded_box("Box", (1.0, 1.0, 1.0))
        bow = shapes.uv_sphere("Bow", 0.3)
        bow.location.z = 1.1
        obj = textured(shapes.join("Gift", [box, bow]), (0.2, 0.4, 0.9))
        prop = build_props.prepare([obj], height=0.3, budget=1500, keep=0.75)
        top = max(v.co.z for v in prop.data.vertices)
        self.assertAlmostEqual(0.3, top, places=3)
        flat = [p for p in prop.data.polygons if p.normal.z > 0.99 and abs(p.center.z - top) < 1e-4]
        self.assertTrue(flat, "the cut leaves a flat cap")
        xs = [v.co.x for v in prop.data.vertices]
        self.assertGreater(max(xs) - min(xs), 0.3 * 0.9, "the cut kept the box's full width")

    def test_rows_are_complete(self):
        for name, row in build_props.PROPS.items():
            self.assertGreater(row.height, 0, name)
            self.assertGreater(row.budget, 0, name)
            self.assertGreaterEqual(row.pieces, 0, name)
            self.assertTrue(0 < row.keep <= 1, name)


if __name__ == "__main__":
    unittest.main()
