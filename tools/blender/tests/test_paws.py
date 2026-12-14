import math
import unittest

import bpy
from mathutils import Quaternion, Vector

from cat import paws
from lib import export
from lib.actions import fcurves

PAW = 0.06                          # the fake paw: a cube this wide, so its sphere's radius is PAW * sqrt(3) / 2
FACE = paws.Zone(-0.15, 0.15, 0.7, 0.85)  # both eyes, in rest coordinates (x across, z up)
KEYS = 21                           # one key per frame, like the baked takes; the last repeats the first (a loop)


def _rig_with_paws():
    """A cat facing -Y whose raised paws rest in front of its eyes, each skinned to its Hand bone."""
    export.reset()
    bpy.ops.object.armature_add(location=(0, 0, 0))
    armature = bpy.context.object
    bpy.ops.object.mode_set(mode='EDIT')
    bones = armature.data.edit_bones
    spine = bones[0]
    spine.name, spine.head, spine.tail = "Spine", (0, 0, 0), (0, 0, 0.5)
    head = bones.new("Head")
    head.head, head.tail, head.parent = (0, 0, 0.5), (0, 0, 1.0), spine
    for side, s in (("Left", 1), ("Right", -1)):
        shoulder = bones.new(f"{side}Shoulder")
        shoulder.head, shoulder.tail, shoulder.parent = (0.02 * s, 0, 0.45), (0.12 * s, 0, 0.45), spine
        arm = bones.new(f"{side}Arm")
        arm.head, arm.tail, arm.parent = (0.12 * s, 0, 0.45), (0.1 * s, -0.25, 0.75), shoulder
        hand = bones.new(f"{side}Hand")
        hand.head, hand.tail, hand.parent = (0.1 * s, -0.25, 0.75), (0.1 * s, -0.3, 0.78), arm
    bpy.ops.object.mode_set(mode='OBJECT')
    parts = [("Head", (0, 0, 0.75), 0.5)] + [(f"{side}Hand", (0.1 * s, -0.25, 0.75), PAW)
                                             for side, s in (("Left", 1), ("Right", -1))]
    meshes = []
    for bone, centre, size in parts:
        bpy.ops.mesh.primitive_cube_add(size=size, location=centre)
        part = bpy.context.object
        bpy.ops.object.transform_apply(location=True, scale=True)
        part.vertex_groups.new(name=bone).add([v.index for v in part.data.vertices], 1.0, 'REPLACE')
        meshes.append(part)
    bpy.ops.object.select_all(action='DESELECT')
    for part in meshes:
        part.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    mesh = bpy.context.object
    mesh.parent = armature
    mesh.modifiers.new("Armature", 'ARMATURE').object = armature
    return armature, mesh


def _wave(armature, name="Cheer", shoulders=True):
    """Both arms sway a little about their own length, every frame; the last key repeats the first.

    Like Meshy's baked takes, the shoulders hold a key on every frame too (unless shoulders is False).
    """
    action = bpy.data.actions.new(name)
    armature.animation_data_create().action = action
    for side in ("Left", "Right"):
        if shoulders:
            shoulder = armature.pose.bones[f"{side}Shoulder"]
            shoulder.rotation_mode = 'QUATERNION'
            for step in range(KEYS):
                shoulder.keyframe_insert("rotation_quaternion", frame=step + 1)
        bone = armature.pose.bones[f"{side}Arm"]
        bone.rotation_mode = 'QUATERNION'
        for step in range(KEYS):
            sway = 0.15 * math.sin(2 * math.pi * step / (KEYS - 1))
            bone.rotation_quaternion = Quaternion((0, 1, 0), sway)
            bone.keyframe_insert("rotation_quaternion", frame=step + 1)
    armature.animation_data.action = None
    return action


def _keys(action, bone):
    path = f'pose.bones["{bone}"].rotation_quaternion'
    curves = sorted((c for c in fcurves(action) if c.data_path == path), key=lambda c: c.array_index)
    return [Quaternion([c.keyframe_points[k].co.y for c in curves]) for k in range(len(curves[0].keyframe_points))]


def _paw_centres(armature, mesh, action, frame):
    """Each paw's centre (mean of its points) at a frame, in world space; the head does not move here."""
    armature.animation_data_create().action = action
    if getattr(action, "slots", None):
        armature.animation_data.action_slot = action.slots[0]
    bpy.context.scene.frame_set(frame)
    evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    data = evaluated.to_mesh()
    centres = {}
    for side in ("Left", "Right"):
        group = mesh.vertex_groups[f"{side}Hand"].index
        points = [mesh.matrix_world @ data.vertices[v.index].co for v in mesh.data.vertices
                  if any(g.group == group for g in v.groups)]
        centres[side] = sum(points, Vector()) / len(points)
    evaluated.to_mesh_clear()
    armature.animation_data.action = None
    return centres


def _gap(centre, zone):
    """Distance from a paw sphere's surface to the face zone in the front view (x, z): below 0 they overlap."""
    dx = max(zone.x_lo - centre.x, 0.0, centre.x - zone.x_hi)
    dz = max(zone.z_lo - centre.z, 0.0, centre.z - zone.z_hi)
    return math.hypot(dx, dz) - PAW * math.sqrt(3) / 2


class KeepPawsClearTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.armature, cls.mesh = _rig_with_paws()
        cls.action = _wave(cls.armature)
        cls.before = _paw_centres(cls.armature, cls.mesh, cls.action, 1)
        cls.arm_before = {side: _keys(cls.action, f"{side}Arm") for side in ("Left", "Right")}
        paws.keep_paws_clear(cls.armature, cls.mesh, cls.action, FACE)

    def test_paws_start_over_the_eyes(self):
        for side, centre in self.before.items():
            self.assertLess(_gap(centre, FACE), 0, f"{side} paw should start over the face")

    def test_paws_never_cover_the_eyes(self):
        for frame in range(1, KEYS + 1):
            for side, centre in _paw_centres(self.armature, self.mesh, self.action, frame).items():
                self.assertGreaterEqual(_gap(centre, FACE), -0.002, f"{side} paw on the face at frame {frame}")

    def test_paws_move_only_to_the_side_of_the_eyes(self):
        for frame in range(1, KEYS + 1):
            for side, centre in _paw_centres(self.armature, self.mesh, self.action, frame).items():
                self.assertLess(_gap(centre, FACE), 0.04, f"{side} paw flung away at frame {frame}")
                self.assertGreater(abs(centre.x), FACE.x_hi, f"{side} paw should go outward at frame {frame}")

    def test_loop_seam_kept(self):
        for side in ("Left", "Right"):
            for bone in (f"{side}Shoulder", f"{side}Arm"):
                keys = _keys(self.action, bone)
                self.assertAlmostEqual(keys[0].rotation_difference(keys[-1]).angle, 0.0, places=4, msg=bone)

    def test_shoulder_carries_its_share_of_the_swing(self):
        """The arm rises out of a turning shoulder: a turn of the upper arm alone crumples the joint."""
        share = paws.SHOULDER_SHARE
        for side in ("Left", "Right"):
            shoulder = [Quaternion().rotation_difference(q).angle for q in _keys(self.action, f"{side}Shoulder")]
            arm = [b.rotation_difference(a).angle for b, a in zip(self.arm_before[side], _keys(self.action, f"{side}Arm"))]
            self.assertGreater(max(shoulder), math.radians(5), f"{side} shoulder never turned")
            for k, (s, a) in enumerate(zip(shoulder, arm)):
                self.assertAlmostEqual(s * (1 - share), a * share, delta=math.radians(0.5),
                                       msg=f"{side} key {k}: shoulder {math.degrees(s):.1f}°, arm {math.degrees(a):.1f}°")


class ClearPawsUntouchedTests(unittest.TestCase):
    def test_take_unchanged_when_paws_already_clear(self):
        armature, mesh = _rig_with_paws()
        action = _wave(armature)
        before = {side: _keys(action, f"{side}Arm") for side in ("Left", "Right")}
        paws.keep_paws_clear(armature, mesh, action, paws.Zone(2.0, 3.0, 0.7, 0.85))
        for side in ("Left", "Right"):
            for old, new in zip(before[side], _keys(action, f"{side}Arm")):
                self.assertAlmostEqual(old.rotation_difference(new).angle, 0.0, places=5)

    def test_unanimated_arm_needing_a_push_fails_clearly(self):
        armature, mesh = _rig_with_paws()
        action = bpy.data.actions.new("Still")
        armature.animation_data_create().action = action
        armature.pose.bones["Head"].keyframe_insert("rotation_quaternion", frame=1)
        armature.animation_data.action = None
        with self.assertRaisesRegex(ValueError, "LeftArm"):
            paws.keep_paws_clear(armature, mesh, action, FACE)

    def test_unanimated_shoulder_needing_a_push_fails_clearly(self):
        armature, mesh = _rig_with_paws()
        action = _wave(armature, shoulders=False)
        with self.assertRaisesRegex(ValueError, "LeftShoulder"):
            paws.keep_paws_clear(armature, mesh, action, FACE)


class FaceZoneTests(unittest.TestCase):
    def test_zone_spans_both_eyes_and_a_margin(self):
        eyes = [paws.Zone(-0.14, -0.05, 0.72, 0.82), paws.Zone(0.05, 0.14, 0.72, 0.82)]
        zone = paws.around(eyes)
        m = paws.FACE_MARGIN
        self.assertEqual(zone, paws.Zone(-0.14 - m, 0.14 + m, 0.72 - m, 0.82 + m))


if __name__ == "__main__":
    unittest.main()
