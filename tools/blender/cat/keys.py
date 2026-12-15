"""Reading and rewriting a take's rotation keys in place, on the frames Meshy keyed them (often fractional)."""
import math

import bpy

from lib.actions import fcurves


def rotation_curves(action, bone):
    """The bone's w/x/y/z rotation curves, in that order ([] when the take does not turn it)."""
    path = f'pose.bones["{bone}"].rotation_quaternion'
    curves = sorted((c for c in fcurves(action) if c.data_path == path), key=lambda c: c.array_index)
    if curves and (len(curves) != 4 or len({len(c.keyframe_points) for c in curves}) != 1):
        raise ValueError(f"{bone}: rotation needs w/x/y/z keys on the same frames")
    return curves


def set_frame(frame):
    whole = math.floor(frame)
    bpy.context.scene.frame_set(int(whole), subframe=frame - whole)


def write_key(armature, pose_bone, moved, curves, k, previous):
    """Sets key k so the bone sits at `moved` (armature space), kept on the same side as the previous key."""
    local = armature.convert_space(pose_bone=pose_bone, matrix=moved, from_space='POSE', to_space='LOCAL')
    q = local.to_quaternion()
    if previous is not None and q.dot(previous) < 0:
        q.negate()
    for curve, value in zip(curves, q):
        point = curve.keyframe_points[k]
        shift = value - point.co.y
        point.co.y += shift
        point.handle_left.y += shift
        point.handle_right.y += shift
    return q
