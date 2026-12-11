import os
import tempfile
import unittest

import bpy

from cat import blockout, cleanup
from lib import export, palette, shapes

HERE = os.path.dirname(os.path.abspath(__file__))
LANDMARKS = os.path.join(os.path.dirname(HERE), "cat", "landmarks_blockout.json")


def fake_ai_glb(path, textured=True):
    """The blockout, textured with the atlas, exported as a glb: stands in for an AI tool's output.

    textured=False exports the same shape with a plain grey material (an AI tool's untextured low-poly)."""
    export.reset()
    parts = [p for group in blockout.build().values() for p in group]
    mesh = shapes.join("AICat", parts)
    # AI textures don't follow our cell rule: grow each face's UV island around its centre so it straddles cells
    # (the colour at the centre, which cleanup samples, is unchanged).
    uv = mesh.data.uv_layers.active.data
    for poly in mesh.data.polygons:
        cu = sum(uv[li].uv.x for li in poly.loop_indices) / poly.loop_total
        cv = sum(uv[li].uv.y for li in poly.loop_indices) / poly.loop_total
        for li in poly.loop_indices:
            uv[li].uv = (cu + (uv[li].uv.x - cu) * 8 + 0.07 * (li % 2), cv + (uv[li].uv.y - cv) * 8 + 0.15 * (li % 2))
    material = bpy.data.materials.new("AITexture")
    nodes = material.node_tree.nodes
    if textured:
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(palette.ATLAS_PATH)
        material.node_tree.links.new(tex.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
    mesh.data.materials.append(material)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True)


class CleanupTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.mkdtemp()
        cls.glb = os.path.join(cls.tmp, "cat.glb")
        fake_ai_glb(cls.glb)
        cls.mesh, cls.armature = cleanup.prepare(cls.glb, LANDMARKS)

    def test_under_cat_budget(self):
        self.assertLessEqual(shapes.triangles(self.mesh), 8000)

    def test_every_face_inside_one_atlas_cell(self):
        uv = self.mesh.data.uv_layers.active.data
        for poly in self.mesh.data.polygons:
            cells = {(int(uv[li].uv.x * 8), int(uv[li].uv.y * 4)) for li in poly.loop_indices}
            self.assertEqual(len(cells), 1, f"face {poly.index} spans {cells}")

    def test_scaled_to_blockout_height_on_the_floor(self):
        zs = [v.co.z for v in self.mesh.data.vertices]
        self.assertAlmostEqual(min(zs), 0.0, places=3)
        self.assertAlmostEqual(max(zs) - min(zs), cleanup.TARGET_HEIGHT, places=3)

    def test_rigged_with_the_shared_bones_and_all_takes(self):
        self.assertEqual(self.mesh.parent, self.armature)
        self.assertEqual(len(self.armature.data.bones), 17)
        for take in ("Idle", "Aim", "Release", "Celebrate", "Annoyed", "Cheer", "Box", "Lick", "Doze"):
            self.assertIn(take, bpy.data.actions)

    def test_orange_body_maps_to_orange_cell(self):
        uv = self.mesh.data.uv_layers.active.data
        cells = [(int(uv[li].uv.x * 8), int(uv[li].uv.y * 4)) for p in self.mesh.data.polygons for li in p.loop_indices]
        self.assertEqual(max(set(cells), key=cells.count), palette.CELLS["orange"])

    def test_head_region_moves_only_with_head_and_ears(self):
        """AI heads come in separate pieces (muzzle, eyes): automatic weights would tear them apart."""
        names = {g.index: g.name for g in self.mesh.vertex_groups}
        inside = [v for v in self.mesh.data.vertices if cleanup.in_head_region(v.co, cleanup.head_region(LANDMARKS))]
        self.assertGreater(len(inside), 100)
        for v in inside:
            groups = {names[g.group] for g in v.groups if g.weight > 0}
            self.assertTrue(groups and groups <= {"head", "ear.L", "ear.R"}, f"vertex {v.index} in {groups}")


class RecolourTests(unittest.TestCase):
    def test_stripe_cells_become_body_orange(self):
        cells = {0: palette.CELLS["red"], 1: palette.CELLS["terracotta"], 2: palette.CELLS["cream"]}
        self.assertEqual(cleanup.recolour(cells), {0: palette.CELLS["orange"], 1: palette.CELLS["orange"],
                                                   2: palette.CELLS["cream"]})


class ImportTests(unittest.TestCase):
    def test_uv_seams_are_welded(self):
        """glTF splits vertices at UV seams; a split mesh gets weights per piece and cracks when posed."""
        export.reset()
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8)
        sphere = bpy.context.active_object
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project()
        bpy.ops.object.mode_set(mode='OBJECT')
        welded = len(sphere.data.vertices)
        path = os.path.join(tempfile.mkdtemp(), "sphere.glb")
        bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True)
        export.reset()
        mesh = cleanup._import(path, "Sphere")
        self.assertEqual(len(mesh.data.vertices), welded)


class SmoothCellsTests(unittest.TestCase):
    def setUp(self):
        export.reset()
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=6, y_subdivisions=6)
        self.grid = bpy.context.active_object

    def test_lone_face_takes_its_neighbours_cell(self):
        cells = {p.index: (0, 0) for p in self.grid.data.polygons}
        lone = next(p.index for p in self.grid.data.polygons if p.center.length < 0.3)
        cells[lone] = (5, 1)
        smoothed = cleanup.smooth_cells(self.grid, cells)
        self.assertEqual(set(smoothed.values()), {(0, 0)})

    def test_half_and_half_keeps_both_cells(self):
        cells = {p.index: (0, 0) if p.center.x < 0 else (5, 1) for p in self.grid.data.polygons}
        smoothed = cleanup.smooth_cells(self.grid, cells)
        self.assertEqual(smoothed, cells)


class ColourSourceTests(unittest.TestCase):
    """An untextured low-poly shape coloured from a separate textured model (Meshy's low-poly + textured pair)."""

    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.mkdtemp()
        cls.shape = os.path.join(cls.tmp, "cat.glb")
        cls.colour = os.path.join(cls.tmp, "cat_textured.glb")
        fake_ai_glb(cls.shape, textured=False)
        fake_ai_glb(cls.colour)
        cls.mesh, cls.armature = cleanup.prepare(cls.shape, LANDMARKS, colour_glb=cls.colour)

    def test_orange_body_maps_to_orange_cell(self):
        uv = self.mesh.data.uv_layers.active.data
        cells = [(int(uv[li].uv.x * 8), int(uv[li].uv.y * 4)) for p in self.mesh.data.polygons for li in p.loop_indices]
        self.assertEqual(max(set(cells), key=cells.count), palette.CELLS["orange"])

    def test_colour_model_is_removed(self):
        meshes = [o for o in bpy.data.objects if o.type == 'MESH']
        self.assertEqual(meshes, [self.mesh])


if __name__ == "__main__":
    unittest.main()
