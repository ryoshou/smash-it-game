import math
import os
import shutil
import tempfile
import unittest

import bpy
import numpy as np
from mathutils import Quaternion, Vector

from cat import build_rigged
from lib import export, palette  # noqa: F401

ROOT_DRIFT = Vector((0.3, 0.3, -0.6))  # a take's Hips travel: sideways + forward (dropped), down into the floor
HEAD_TURN = 1.0                         # radians the Head bone turns over a take: tells start from end
ARM_ROLL = 2.0                          # radians each upper arm rolls about its own length over a take, like Meshy's
KEYS = 13


EYE_UVS = ((0.32, 0.8), (0.68, 0.8))  # above the Head joint at z 0.6
FUR = (1.0, 0.5, 0.05)


def _eye_texture(size=256):
    """Orange fur with two dark eyes, each with a white shine spot, like Meshy's painted eyes."""
    rows, cols = np.mgrid[0:size, 0:size] + 0.5
    pixels = np.ones((size, size, 4), dtype=np.float32)
    pixels[..., :3] = FUR
    for u, v in EYE_UVS:
        pixels[(cols - u * size) ** 2 + (rows - v * size) ** 2 <= 15 ** 2, :3] = (0.05, 0.03, 0.03)
        pixels[(cols - u * size + 4) ** 2 + (rows - v * size - 4) ** 2 <= 4 ** 2, :3] = 1.0
    image = bpy.data.images.new("FakeMeshy", size, size)
    image.pixels = pixels.ravel()
    return image


def _texel(image, u, v):
    w, h = image.size
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)
    return pixels[int(v * h), int(u * w), :3]


def _fake_rig(hips_z=0.4, cuts=30):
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
    for side, s in (("Left", 1), ("Right", -1)):  # arms low behind the back (under the neck): their paws never cover the face
        shoulder = bones.new(f"{side}Shoulder")
        shoulder.head, shoulder.tail, shoulder.parent = (0.1 * s, 0.3, 0.15), (0.2 * s, 0.3, 0.15), hips
        arm = bones.new(f"{side}Arm")
        arm.head, arm.tail, arm.parent = (0.2 * s, 0.3, 0.15), (0.28 * s, 0.3, 0.15), shoulder
        forearm = bones.new(f"{side}ForeArm")
        forearm.head, forearm.tail, forearm.parent = (0.28 * s, 0.3, 0.15), (0.35 * s, 0.3, 0.15), arm
        hand = bones.new(f"{side}Hand")
        hand.head, hand.tail, hand.parent = (0.35 * s, 0.3, 0.15), (0.45 * s, 0.3, 0.15), forearm
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.5))
    mesh = bpy.context.object
    mesh.name = "char1"
    bpy.ops.object.transform_apply(location=True, scale=True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.subdivide(number_cuts=cuts)  # 30 cuts: 11,532 triangles, like a Meshy cat under the budget
    bpy.ops.object.mode_set(mode='OBJECT')
    for loop in mesh.data.loops:  # front projection: the eye texture shows on the -Y face
        co = mesh.data.vertices[loop.vertex_index].co
        mesh.data.uv_layers.active.data[loop.index].uv = (co.x + 0.5, co.z)
    material = bpy.data.materials.new("Tex")
    tex = material.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = _eye_texture()
    material.node_tree.links.new(tex.outputs["Color"], material.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    mesh.data.materials.append(material)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    for side, s in (("Left", 1), ("Right", -1)):  # a paw on the back of the box, around each Hand bone
        paw = [v.index for v in mesh.data.vertices
               if v.co.y > 0.45 and v.co.x * s > 0.3 and 0.05 < v.co.z < 0.22]
        for group in mesh.vertex_groups:  # the paw follows its hand alone, as Meshy skins a paw
            group.remove(paw)
        mesh.vertex_groups[f"{side}Hand"].add(paw, 1.0, 'REPLACE')
    return armature, mesh


def _key_hips(armature, name, head_turn=HEAD_TURN):
    action = bpy.data.actions.new(name)
    armature.animation_data_create().action = action
    hips = armature.pose.bones["Hips"]
    head = armature.pose.bones["Head"]
    head.rotation_mode = 'XYZ'
    chain = [armature.pose.bones[f"{side}{bone}"] for side in ("Left", "Right") for bone in ("Arm", "ForeArm", "Hand")]
    for step in range(KEYS):  # Meshy bakes a key every 0.8 frame (30 fps against Blender's 24)
        t = step / (KEYS - 1)
        frame = 0.8 * (step + 1)
        for bone in chain:  # Meshy keys every arm bone; the upper arm rolls about its own length
            bone.rotation_mode = 'QUATERNION'
            bone.rotation_quaternion = Quaternion((0, 1, 0), ARM_ROLL * t) if bone.name.endswith("Arm") and \
                not bone.name.endswith("ForeArm") else Quaternion()
            bone.keyframe_insert("rotation_quaternion", frame=frame)
        hips.location = armature.data.bones["Hips"].matrix_local.inverted().to_3x3() @ (ROOT_DRIFT * t)
        hips.keyframe_insert("location", frame=frame)
        head.rotation_euler = (head_turn * t, 0, 0)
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


def fake_meshy_folder(folder, takes=build_rigged.TAKES, hips_z=0.4, head_turn=HEAD_TURN, cuts=30):
    armature, mesh = _fake_rig(hips_z, cuts)
    _write(os.path.join(folder, "rigged.glb"), armature, mesh)
    for take in takes:
        armature, mesh = _fake_rig(hips_z, cuts=2)
        _key_hips(armature, take, head_turn)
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

    def test_arms_lose_their_roll(self):
        """Meshy's upper arms roll about their own length; built, they keep their direction without the roll."""
        armature = self.armatures[0]
        for name, action in self.actions.items():
            start, end = (int(f) for f in action.frame_range)
            turns = []
            for frame in (start, end):
                self._pose(action, frame)
                turns.append(armature.pose.bones["LeftArm"].matrix.to_quaternion())
            with self.subTest(take=name):
                self.assertLess(math.degrees(turns[0].rotation_difference(turns[1]).angle), 1.0)

    def test_meshy_mesh_kept_whole(self):
        """No weld and no decimation: every Meshy triangle (and its shading) reaches Unity."""
        self.assertEqual(len(self.meshes), 1)
        tris = sum(len(p.vertices) - 2 for p in self.meshes[0].data.polygons)
        self.assertEqual(tris, 11532)

    def test_blink_texture_has_the_eyes_shut(self):
        image = bpy.data.images.load(os.path.splitext(self.out)[0] + ".png")
        blink = bpy.data.images.load(os.path.splitext(self.out)[0] + "_Blink.png")
        self.assertEqual(tuple(blink.size), tuple(image.size))
        for u, v in EYE_UVS:
            self.assertLess(_texel(image, u, v + 0.03).sum(), 0.5)            # open: dark eye
            self.assertTrue(np.allclose(_texel(blink, u, v + 0.03), FUR, atol=0.08))  # shut: fur lid
        self.assertTrue(np.allclose(_texel(blink, 0.5, 0.3), _texel(image, 0.5, 0.3)))

    def test_texture_written_beside_the_fbx(self):
        image = bpy.data.images.load(os.path.splitext(self.out)[0] + ".png")
        self.assertEqual(tuple(image.size), (build_rigged.TEXTURE_SIZE, build_rigged.TEXTURE_SIZE))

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

    def test_rest_height_kept_from_meshy(self):
        zs = [(self.meshes[0].matrix_world @ v.co).z for v in self.meshes[0].data.vertices]
        self.assertAlmostEqual(max(zs) - min(zs), 1.0, delta=0.02)


class MissingTakeTests(unittest.TestCase):
    def test_missing_take_fails_clearly(self):
        src = tempfile.mkdtemp()
        fake_meshy_folder(src, takes=[t for t in build_rigged.TAKES if t != "Dance"])
        with self.assertRaisesRegex(FileNotFoundError, "Dance"):
            build_rigged.build(src, os.path.join(tempfile.mkdtemp(), "Cat.fbx"))
        shutil.rmtree(src)

    def test_mesh_over_budget_fails_clearly(self):
        src = tempfile.mkdtemp()
        fake_meshy_folder(src, cuts=40)  # 20,172 triangles
        with self.assertRaisesRegex(ValueError, "budget"):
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


class OwnTakeTests(unittest.TestCase):
    """A coat whose folder holds its own Meshy take plays that one; the rest still come from the orange cat."""

    OWN_TURN = 0.5

    @classmethod
    def setUpClass(cls):
        cls.takes_dir, cls.rig_dir = tempfile.mkdtemp(), tempfile.mkdtemp()
        fake_meshy_folder(cls.takes_dir)
        fake_meshy_folder(cls.rig_dir, takes=(), hips_z=0.25)
        armature, mesh = _fake_rig(0.25, cuts=2)
        _key_hips(armature, "Cheer", cls.OWN_TURN)
        _write(os.path.join(cls.rig_dir, "take_Cheer.glb"), armature, mesh)
        cls.out = os.path.join(tempfile.mkdtemp(), "Cat_Own.fbx")
        build_rigged.build(cls.rig_dir, cls.out, takes_dir=cls.takes_dir)
        cls.armatures, cls.meshes = _import_fbx(cls.out)
        cls.actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}

    @classmethod
    def tearDownClass(cls):
        for folder in (cls.takes_dir, cls.rig_dir, os.path.dirname(cls.out)):
            shutil.rmtree(folder, ignore_errors=True)

    def _head_turn(self, take):
        armature = self.armatures[0]
        action = self.actions[take]
        start, end = (int(f) for f in action.frame_range)
        BuildRiggedTests._pose(self, action, start)
        first = (armature.matrix_world.to_3x3() @ armature.pose.bones["Head"].matrix.to_3x3()).to_quaternion()
        BuildRiggedTests._pose(self, action, end)
        last = (armature.matrix_world.to_3x3() @ armature.pose.bones["Head"].matrix.to_3x3()).to_quaternion()
        return first.rotation_difference(last).angle

    def test_own_take_played(self):
        self.assertAlmostEqual(self._head_turn("Cheer"), self.OWN_TURN, delta=0.1)

    def test_missing_own_takes_come_from_orange(self):
        self.assertAlmostEqual(self._head_turn("Guard"), HEAD_TURN, delta=0.15)


def _rig_with_shoulder():
    """Meshy's skinning on a big head: shoulder weight reaches up into the cheeks."""
    export.reset()
    bpy.ops.object.armature_add(location=(0, 0, 0))
    armature = bpy.context.object
    bpy.ops.object.mode_set(mode='EDIT')
    bones = armature.data.edit_bones
    spine = bones[0]
    spine.name, spine.head, spine.tail = "Spine", (0, 0, 0), (0, 0, 0.4)
    for name, head, tail, parent in (("neck", (0, 0, 0.4), (0, 0, 0.5), "Spine"),
                                     ("Head", (0, 0, 0.5), (0, 0, 1.0), "neck"),
                                     ("LeftShoulder", (0, 0, 0.38), (0.3, 0, 0.38), "Spine")):
        bone = bones.new(name)
        bone.head, bone.tail, bone.parent = head, tail, bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.5))
    mesh = bpy.context.object
    bpy.ops.object.transform_apply(location=True, scale=True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.subdivide(number_cuts=10)
    bpy.ops.object.mode_set(mode='OBJECT')
    head = mesh.vertex_groups.new(name="Head")
    shoulder = mesh.vertex_groups.new(name="LeftShoulder")
    spine_group = mesh.vertex_groups.new(name="Spine")
    for v in mesh.data.vertices:
        if v.co.z >= 0.4:
            head.add([v.index], 0.8, 'REPLACE')
            shoulder.add([v.index], 0.2, 'REPLACE')
        else:
            spine_group.add([v.index], 0.6, 'REPLACE')
            shoulder.add([v.index], 0.4, 'REPLACE')
    mesh.parent = armature
    mesh.modifiers.new("Armature", 'ARMATURE').object = armature
    return armature, mesh


def _weights(mesh, v):
    names = {g.index: g.name for g in mesh.vertex_groups}
    return {names[g.group]: g.weight for g in v.groups if g.weight > 0}


class HeadWeightTests(unittest.TestCase):
    """Raised arms must not drag the face: above the neck only the head bones move the mesh."""

    @classmethod
    def setUpClass(cls):
        cls.armature, cls.mesh = _rig_with_shoulder()
        build_rigged.keep_head_rigid(cls.armature, cls.mesh)

    def test_head_points_take_no_arm_weight(self):
        for v in self.mesh.data.vertices:
            if v.co.z >= 0.5:
                weights = _weights(self.mesh, v)
                self.assertNotIn("LeftShoulder", weights, f"vertex at z={v.co.z:.2f}")
                self.assertAlmostEqual(weights["Head"], 1.0, places=4)

    def test_body_points_keep_their_weights(self):
        for v in self.mesh.data.vertices:
            if v.co.z < 0.4:
                self.assertAlmostEqual(_weights(self.mesh, v)["LeftShoulder"], 0.4, places=4)

    def test_neck_blends_between(self):
        """Between the neck joint and the head joint the arm weight fades out, so the join doesn't crease."""
        mid = [v for v in self.mesh.data.vertices if 0.42 < v.co.z < 0.48]
        self.assertTrue(mid)
        for v in mid:
            shoulder = _weights(self.mesh, v).get("LeftShoulder", 0.0)
            self.assertGreater(shoulder, 0.0)
            self.assertLess(shoulder, 0.2)
