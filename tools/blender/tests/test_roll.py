import math
import unittest

import bpy
from mathutils import Quaternion

from cat import roll
from lib import export
from lib.actions import fcurves

STEP = 0.8                          # Meshy's takes come in keyed every 0.8 frame (30 keys a second on a 24 fps scene)
KEYS = 16
CHAIN = ("Shoulder", "Arm", "ForeArm", "Hand")


def _rig():
    """Two arms like Meshy's: Spine → Shoulder → Arm → ForeArm → Hand, the arms hanging out and down."""
    export.reset()
    bpy.ops.object.armature_add(location=(0, 0, 0))
    armature = bpy.context.object
    bpy.ops.object.mode_set(mode='EDIT')
    bones = armature.data.edit_bones
    spine = bones[0]
    spine.name, spine.head, spine.tail = "Spine", (0, 0, 0), (0, 0, 0.4)
    for side, s in (("Left", 1), ("Right", -1)):
        joints = [(0.02 * s, 0, 0.4), (0.12 * s, 0, 0.4), (0.2 * s, 0, 0.32), (0.26 * s, 0, 0.26), (0.29 * s, 0, 0.23)]
        parent = spine
        for name, head, tail in zip(CHAIN, joints, joints[1:]):
            bone = bones.new(f"{side}{name}")
            bone.head, bone.tail, bone.parent = head, tail, parent
            parent = bone
    bpy.ops.object.mode_set(mode='OBJECT')
    for pose_bone in armature.pose.bones:
        pose_bone.rotation_mode = 'QUATERNION'
    return armature


def _roll(angle):
    """A turn about the bone's own length (its local Y)."""
    return Quaternion((0, 1, 0), angle)


def _raise_and_roll(armature):
    """Each upper arm rises and rolls up to 150° about its own length; the forearm bends and rolls 60°; the paw turns.

    Every chain bone holds a key on the same fractional frames, like Meshy's takes.
    """
    action = bpy.data.actions.new("Celebrate")
    armature.animation_data_create().action = action
    for k in range(KEYS):
        t = k / (KEYS - 1)
        frame = 1 + k * STEP
        for side, s in (("Left", 1), ("Right", -1)):
            poses = {
                "Shoulder": Quaternion((0, 1, 0), 0.3 * s * t),
                "Arm": Quaternion((0, 0, 1), 1.2 * s * t) @ _roll(math.radians(150) * t),
                "ForeArm": Quaternion((1, 0, 0), 1.0 * t) @ _roll(math.radians(-60) * t),
                "Hand": Quaternion((1, 0, 0), 0.5 * t),
            }
            for name, q in poses.items():
                pose_bone = armature.pose.bones[f"{side}{name}"]
                pose_bone.rotation_quaternion = q
                pose_bone.keyframe_insert("rotation_quaternion", frame=frame)
    armature.animation_data.action = None
    return action


def _frames(action, bone):
    path = f'pose.bones["{bone}"].rotation_quaternion'
    curve = next(c for c in fcurves(action) if c.data_path == path and c.array_index == 0)
    return [p.co.x for p in curve.keyframe_points]


def _pose(armature, action, frame):
    armature.animation_data_create().action = action
    if getattr(action, "slots", None):
        armature.animation_data.action_slot = action.slots[0]
    whole = math.floor(frame)
    bpy.context.scene.frame_set(int(whole), subframe=frame - whole)
    return {b.name: b.matrix.copy() for b in armature.pose.bones}


def _roll_degrees(basis):
    """The twist part of a local rotation, about the bone's own Y, in degrees."""
    q = basis.to_quaternion()
    twist = Quaternion((q.w, 0, q.y, 0))
    if twist.magnitude < 1e-9:
        return 180.0
    twist.normalize()
    return math.degrees(2 * math.acos(min(1.0, abs(twist.w))))


def _angle(a, b):
    return math.degrees(a.angle(b))


class RemoveArmRollTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.armature = _rig()
        cls.action = _raise_and_roll(cls.armature)
        cls.frames = _frames(cls.action, "LeftArm")
        cls.before = [_pose(cls.armature, cls.action, f) for f in cls.frames]
        roll.remove_arm_roll(cls.armature, cls.action)
        cls.after = [_pose(cls.armature, cls.action, f) for f in cls.frames]
        cls.basis = []
        for f in cls.frames:
            _pose(cls.armature, cls.action, f)
            cls.basis.append({b.name: b.matrix_basis.copy() for b in cls.armature.pose.bones})

    def test_the_take_rolls_the_arms_before(self):
        rolls = [_roll_degrees(b) for b in self._basis_before("LeftArm")]
        self.assertGreater(max(rolls), 140)

    def test_upper_arm_and_forearm_no_longer_roll(self):
        for side in ("Left", "Right"):
            for bone in (f"{side}Arm", f"{side}ForeArm"):
                for k, basis in enumerate(self.basis):
                    with self.subTest(bone=bone, key=k):
                        self.assertLess(_roll_degrees(basis[bone]), 1.0)

    def test_each_arm_bone_still_points_where_the_take_put_it(self):
        for side in ("Left", "Right"):
            for bone in (f"{side}Arm", f"{side}ForeArm", f"{side}Hand"):
                for k, (old, new) in enumerate(zip(self.before, self.after)):
                    with self.subTest(bone=bone, key=k):
                        self.assertLess(_angle(old[bone].col[1].xyz, new[bone].col[1].xyz), 0.5)
                        self.assertLess((old[bone].translation - new[bone].translation).length, 1e-4)

    def test_the_paw_keeps_its_turn(self):
        for side in ("Left", "Right"):
            for k, (old, new) in enumerate(zip(self.before, self.after)):
                with self.subTest(side=side, key=k):
                    q_old, q_new = old[f"{side}Hand"].to_quaternion(), new[f"{side}Hand"].to_quaternion()
                    self.assertLess(math.degrees(q_old.rotation_difference(q_new).angle), 0.5)

    def test_shoulders_and_spine_are_left_alone(self):
        for bone in ("Spine", "LeftShoulder", "RightShoulder"):
            for k, (old, new) in enumerate(zip(self.before, self.after)):
                with self.subTest(bone=bone, key=k):
                    self.assertLess(math.degrees(old[bone].to_quaternion().rotation_difference(
                        new[bone].to_quaternion()).angle), 1e-3)

    def test_keys_stay_on_their_frames(self):
        for side in ("Left", "Right"):
            for bone in ("Arm", "ForeArm", "Hand"):
                with self.subTest(bone=f"{side}{bone}"):
                    self.assertEqual(_frames(self.action, f"{side}{bone}"), self.frames)

    def test_rewritten_keys_never_flip_sign(self):
        for side in ("Left", "Right"):
            for bone in ("Arm", "ForeArm", "Hand"):
                path = f'pose.bones["{side}{bone}"].rotation_quaternion'
                curves = sorted((c for c in fcurves(self.action) if c.data_path == path), key=lambda c: c.array_index)
                keys = [Quaternion([c.keyframe_points[k].co.y for c in curves]) for k in range(KEYS)]
                for k in range(1, KEYS):
                    with self.subTest(bone=f"{side}{bone}", key=k):
                        self.assertGreaterEqual(keys[k].dot(keys[k - 1]), 0)

    def _basis_before(self, bone):
        rest = self.armature.data.bones[bone]
        parent = rest.parent
        out = []
        for pose in self.before:
            parent_pose = pose[parent.name]
            relative = parent.matrix_local.inverted() @ rest.matrix_local
            out.append((parent_pose @ relative).inverted() @ pose[bone])
        return out


class MissingKeysTests(unittest.TestCase):
    def test_arm_without_rotation_keys_on_every_forearm_key_fails_clearly(self):
        armature = _rig()
        action = _raise_and_roll(armature)
        path = 'pose.bones["LeftForeArm"].rotation_quaternion'
        for curve in [c for c in fcurves(action) if c.data_path == path]:
            curve.keyframe_points.remove(curve.keyframe_points[3])
        with self.assertRaisesRegex(ValueError, "LeftForeArm"):
            roll.remove_arm_roll(armature, action)

    def test_euler_bones_fail_clearly(self):
        armature = _rig()
        action = _raise_and_roll(armature)
        armature.pose.bones["RightArm"].rotation_mode = 'XYZ'
        with self.assertRaisesRegex(ValueError, "RightArm"):
            roll.remove_arm_roll(armature, action)


if __name__ == "__main__":
    unittest.main()
