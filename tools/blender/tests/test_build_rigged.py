import os
import shutil
import tempfile
import unittest

import bpy
from mathutils import Vector

from cat import build_rigged
from lib import export, palette

ROOT_DRIFT = Vector((0.3, 0.3, -0.6))  # a take's Hips travel: sideways + forward (dropped), down into the floor
HEAD_TURN = 1.0                         # radians the Head bone turns over a take: tells start from end
KEYS = 13


def _fake_rig(hips_z=0.4):
    """A Meshy-like rig: armature 'Armature' (Hips up, Head on top) skinning a textured, finely divided box."""
    export.reset()
    bpy.ops.object.armature_add(location=(0, 0, 0))
    armature = bpy.context.object
    armature.name = "Armature"
    bpy.ops.object.mode_set(mode='EDIT')
    bones = armature.data.edit_bones
    hips = bones[0]
    hips.name, hips.head, hips.tail = "Hips", (0, 0, hips_z), (0, 0, 0.6)
    head = bones.new("Head")
    head.head, head.tail, head.parent = (0, 0, 0.6), (0, 0, 1.0), hips
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.5))
    mesh = bpy.context.object
    mesh.name = "char1"
    bpy.ops.object.transform_apply(location=True, scale=True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.subdivide(number_cuts=40)
    bpy.ops.object.mode_set(mode='OBJECT')
    material = bpy.data.materials.new("Tex")
    tex = material.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(palette.ATLAS_PATH)
    material.node_tree.links.new(tex.outputs["Color"], material.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    mesh.data.materials.append(material)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    return armature, mesh


def _key_hips(armature, name):
    action = bpy.data.actions.new(name)
    armature.animation_data_create().action = action
    hips = armature.pose.bones["Hips"]
    head = armature.pose.bones["Head"]
    head.rotation_mode = 'XYZ'
    for step in range(KEYS):  # Meshy bakes a key every 0.8 frame (30 fps against Blender's 24)
        t = step / (KEYS - 1)
        frame = 0.8 * (step + 1)
        hips.location = armature.data.bones["Hips"].matrix_local.inverted().to_3x3() @ (ROOT_DRIFT * t)
        hips.keyframe_insert("location", frame=frame)
        head.rotation_euler = (HEAD_TURN * t, 0, 0)
        head.keyframe_insert("rotation_euler", frame=frame)
    for curve in build_rigged.fcurves(action):
        for point in curve.keyframe_points:
            point.interpolation = 'LINEAR'  # like Meshy's baked takes: steady motion right up to each key
    return action


def _write(path, armature, mesh):
    bpy.ops.object.select_all(action='DESELECT')
    armature.select_set(True)
    mesh.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True,
                              export_animations=True, export_animation_mode='ACTIVE_ACTIONS',
                              export_force_sampling=False)


def fake_meshy_folder(folder, takes=build_rigged.BOUGHT_TAKES, hips_z=0.4):
    armature, mesh = _fake_rig(hips_z)
    _write(os.path.join(folder, "rigged.glb"), armature, mesh)
    for take in takes:
        armature, mesh = _fake_rig()
        _key_hips(armature, take)
        _write(os.path.join(folder, f"take_{take}.glb"), armature, mesh)


def _import_fbx(path):
    export.reset()
    bpy.ops.import_scene.fbx(filepath=path)
    armatures = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    return armatures, meshes


class BuildRiggedTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.src = tempfile.mkdtemp()
        cls.out = os.path.join(tempfile.mkdtemp(), "Cat.fbx")
        fake_meshy_folder(cls.src)
        build_rigged.build(cls.src, cls.out)
        cls.armatures, cls.meshes = _import_fbx(cls.out)
        cls.actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}

    def test_all_takes_on_one_armature(self):
        self.assertEqual(len(self.armatures), 1)
        self.assertEqual(sorted(self.actions), sorted(build_rigged.TAKES))

    def test_one_mesh_within_triangle_budget(self):
        self.assertEqual(len(self.meshes), 1)
        tris = sum(len(p.vertices) - 2 for p in self.meshes[0].data.polygons)
        self.assertLessEqual(tris, build_rigged.TRIANGLE_BUDGET)

    def test_uvs_in_atlas_cells(self):
        uv = self.meshes[0].data.uv_layers.active.data
        for poly in self.meshes[0].data.polygons:
            cells = {(int(uv[li].uv.x * 8), int(uv[li].uv.y * 4)) for li in poly.loop_indices}
            self.assertEqual(len(cells), 1, f"face {poly.index} spans {cells}")

    def _pose(self, action, frame):
        armature = self.armatures[0]
        armature.animation_data_create().action = action
        if getattr(action, "slots", None):
            armature.animation_data.action_slot = action.slots[0]
        bpy.context.scene.frame_set(frame)
        mesh = self.meshes[0]
        evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        low = min((mesh.matrix_world @ v.co).z for v in evaluated.to_mesh().vertices)
        evaluated.to_mesh_clear()
        hips = armature.matrix_world @ armature.pose.bones["Hips"].head
        head = armature.matrix_world @ armature.pose.bones["Head"].tail
        return hips, head, low

    def test_takes_play_in_place(self):
        for name, action in self.actions.items():
            start, end = (int(f) for f in action.frame_range)
            first, _, _ = self._pose(action, start)
            last, _, _ = self._pose(action, end)
            self.assertAlmostEqual(last.x, first.x, places=3, msg=f"{name} drifts sideways")
            self.assertAlmostEqual(last.y, first.y, places=3, msg=f"{name} drifts forwards")

    def test_takes_rest_on_the_floor(self):
        for name, action in self.actions.items():
            start, end = (int(f) for f in action.frame_range)
            for frame in (start, (start + end) // 2, end):
                _, _, low = self._pose(action, frame)
                self.assertAlmostEqual(low, 0.0, delta=0.005, msg=f"{name} frame {frame}: lowest point at {low:.3f}")

    def test_sit_down_is_stand_up_backwards(self):
        def ends(name):
            action = self.actions[name]
            start, end = (int(f) for f in action.frame_range)
            return self._pose(action, start)[1], self._pose(action, end)[1]
        up_start, up_end = ends("StandUp")
        down_start, down_end = ends("SitDown")
        motion = (up_start - up_end).length
        self.assertGreater(motion, 0.05, "the fake StandUp must move the head")
        tolerance = 0.25 * motion  # FBX bakes whole frames and Meshy keys between them (~8%); not reversed = 100%
        self.assertLess((down_start - up_end).length, tolerance, "SitDown must start where StandUp ends")
        self.assertLess((down_end - up_start).length, tolerance, "SitDown must end where StandUp starts")

    def test_rest_height_kept_from_meshy(self):
        zs = [(self.meshes[0].matrix_world @ v.co).z for v in self.meshes[0].data.vertices]
        self.assertAlmostEqual(max(zs) - min(zs), 1.0, delta=0.02)


class MissingTakeTests(unittest.TestCase):
    def test_missing_take_fails_clearly(self):
        src = tempfile.mkdtemp()
        fake_meshy_folder(src, takes=[t for t in build_rigged.BOUGHT_TAKES if t != "Dance"])
        with self.assertRaisesRegex(FileNotFoundError, "Dance"):
            build_rigged.build(src, os.path.join(tempfile.mkdtemp(), "Cat.fbx"))
        shutil.rmtree(src)


if __name__ == "__main__":
    unittest.main()


class SourcesTests(unittest.TestCase):
    def setUp(self):
        self.root = tempfile.mkdtemp()
        for folder in ("2026-12-12", "2026-12-12-calico", "2026-12-12-happy"):
            os.makedirs(os.path.join(self.root, folder))

    def tearDown(self):
        shutil.rmtree(self.root)

    def test_orange_uses_its_own_folder(self):
        rig, takes = build_rigged.sources("Cat", self.root)
        self.assertEqual(rig, os.path.join(self.root, "2026-12-12"))
        self.assertEqual(takes, rig)

    def test_variant_reads_takes_from_orange(self):
        rig, takes = build_rigged.sources("Cat_Calico", self.root)
        self.assertEqual(rig, os.path.join(self.root, "2026-12-12-calico"))
        self.assertEqual(takes, os.path.join(self.root, "2026-12-12"))

    def test_missing_folder_names_it(self):
        shutil.rmtree(os.path.join(self.root, "2026-12-12-happy"))
        with self.assertRaisesRegex(FileNotFoundError, "2026-12-12-happy"):
            build_rigged.sources("Cat_Happy", self.root)

    def test_unknown_cat_lists_known_ones(self):
        with self.assertRaisesRegex(ValueError, "Cat_Calico"):
            build_rigged.sources("Cat_Tiger", self.root)


class RetargetTests(unittest.TestCase):
    """A cat with shorter legs (Hips lower) playing the takes made for the orange rig."""

    @classmethod
    def setUpClass(cls):
        cls.takes_dir, cls.rig_dir = tempfile.mkdtemp(), tempfile.mkdtemp()
        fake_meshy_folder(cls.takes_dir)
        fake_meshy_folder(cls.rig_dir, takes=(), hips_z=0.25)
        orange = os.path.join(tempfile.mkdtemp(), "Cat.fbx")
        build_rigged.build(cls.takes_dir, orange)
        _import_fbx(orange)
        cls.orange_ranges = {a.name.split("|")[-1]: tuple(a.frame_range) for a in bpy.data.actions}
        shutil.rmtree(os.path.dirname(orange))
        cls.out = os.path.join(tempfile.mkdtemp(), "Cat_Short.fbx")
        build_rigged.build(cls.rig_dir, cls.out, takes_dir=cls.takes_dir)
        cls.armatures, cls.meshes = _import_fbx(cls.out)
        cls.actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}

    @classmethod
    def tearDownClass(cls):
        for folder in (cls.takes_dir, cls.rig_dir, os.path.dirname(cls.out)):
            shutil.rmtree(folder, ignore_errors=True)

    def _pose(self, action, frame):
        return BuildRiggedTests._pose(self, action, frame)

    def test_every_take_reaches_the_short_rig(self):
        self.assertEqual(len(self.armatures), 1)
        self.assertEqual(sorted(self.actions), sorted(build_rigged.TAKES))

    def test_takes_last_as_long_as_the_orange_cats(self):
        """A longer baked take would hold its last pose at every loop seam (a hitch the orange cat doesn't have)."""
        for name, action in self.actions.items():
            self.assertEqual(tuple(action.frame_range), self.orange_ranges[name], msg=name)

    def test_short_rig_keeps_its_own_hips(self):
        rest = self.armatures[0].data.bones["Hips"].head_local
        self.assertAlmostEqual(rest.z, 0.25, delta=0.01)

    def test_head_turns_as_in_the_take(self):
        armature = self.armatures[0]
        action = self.actions["Guard"]
        start, end = (int(f) for f in action.frame_range)
        self._pose(action, start)
        first = (armature.matrix_world.to_3x3() @ armature.pose.bones["Head"].matrix.to_3x3()).to_quaternion()
        self._pose(action, end)
        last = (armature.matrix_world.to_3x3() @ armature.pose.bones["Head"].matrix.to_3x3()).to_quaternion()
        self.assertAlmostEqual(first.rotation_difference(last).angle, HEAD_TURN, delta=0.15)

    def test_takes_rest_on_the_floor(self):
        for name, action in self.actions.items():
            start, end = (int(f) for f in action.frame_range)
            for frame in (start, (start + end) // 2, end):
                _, _, low = self._pose(action, frame)
                self.assertAlmostEqual(low, 0.0, delta=0.005, msg=f"{name} frame {frame}: lowest point at {low:.3f}")


class SmallIslandTests(unittest.TestCase):
    """A 6×6 grid of quads coloured white, with a big charcoal patch (an eye) and a lone charcoal face (a stripe bit)."""

    WHITE, DARK = palette.CELLS["white"], palette.CELLS["charcoal"]

    def setUp(self):
        export.reset()
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=6, y_subdivisions=6, size=6)
        self.mesh = bpy.context.object
        self.cells = {p.index: self.WHITE for p in self.mesh.data.polygons}
        self.eye = [p.index for p in self.mesh.data.polygons if p.center.x < -1 and p.center.y < -1]  # 2×2 corner
        self.speck = next(p.index for p in self.mesh.data.polygons if 1.4 < p.center.x < 1.6 and 1.4 < p.center.y < 1.6)
        for face in self.eye + [self.speck]:
            self.cells[face] = self.DARK

    def test_small_island_takes_the_colour_around_it(self):
        result = build_rigged.merge_small_islands(self.mesh, self.cells, {self.DARK: 3})
        self.assertEqual(result[self.speck], self.WHITE)

    def test_big_island_stays(self):
        result = build_rigged.merge_small_islands(self.mesh, self.cells, {self.DARK: 3})
        self.assertTrue(all(result[face] == self.DARK for face in self.eye))

    def test_other_colours_untouched(self):
        cells = dict(self.cells)
        cells[self.speck] = palette.CELLS["pink"]  # a nose: small, but not a colour we clean up
        result = build_rigged.merge_small_islands(self.mesh, cells, {self.DARK: 3})
        self.assertEqual(result[self.speck], palette.CELLS["pink"])

    def test_input_not_changed(self):
        before = dict(self.cells)
        build_rigged.merge_small_islands(self.mesh, self.cells, {self.DARK: 3})
        self.assertEqual(self.cells, before)
