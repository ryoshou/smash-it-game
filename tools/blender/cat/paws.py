"""Keeps a take's paws beside the eyes instead of over them.

Meshy's Cheer holds both paws on the cheeks; on our big-headed cats they cover the eyes. For every key of the take
the upper arm swings outward, about the face's forward axis through the shoulder joint, by the least angle that puts
the paw beside the eyes; the angles are eased over neighbouring keys so the push never snaps, and the rest of the
move (the bounce, the wave) plays as Meshy made it.
"""
import math
from dataclasses import dataclass

import bpy
from mathutils import Matrix, Quaternion, Vector

from cat import blink
from lib.actions import fcurves

FACE_MARGIN = 0.02              # metres of fur kept clear around the eyes
PAW_WEIGHT = 0.5                # a point is part of the paw when its Hand weight is over this
PAW_REACH = 0.9                 # the paw's size: 90% of its points lie this close to its centre (the tips are
                                # inside FACE_MARGIN)
FORWARD = Vector((0, -1, 0))    # Meshy's cats face -Y
MAX_SWING = math.radians(90)    # the chibi cats need up to 88°; past this the build stops: not a cheer any more
SWING_STEP = math.radians(0.5)
SMOOTH_KEYS = 6                 # keys on each side the push is eased over (0.2 s at 30 keys a second)
SIDES = ("Left", "Right")


@dataclass(frozen=True)
class Zone:
    """A rectangle of the rest-pose face seen from the front, in world metres (x across, z up)."""
    x_lo: float
    x_hi: float
    z_lo: float
    z_hi: float


@dataclass(frozen=True)
class _Paw:
    side: str
    centre: Vector   # in the Hand bone's rest space (armature units)
    radius: float    # world metres


def around(eyes) -> Zone:
    """The rectangle holding every eye, grown by FACE_MARGIN."""
    return Zone(min(e.x_lo for e in eyes) - FACE_MARGIN, max(e.x_hi for e in eyes) + FACE_MARGIN,
                min(e.z_lo for e in eyes) - FACE_MARGIN, max(e.z_hi for e in eyes) + FACE_MARGIN)


def face_zone(mesh, pixels, head_z: float) -> Zone:
    """Where the painted eyes are, in the rest pose, from the texture's front view above the Head joint."""
    front = blink.front_view(mesh, pixels, head_z)
    eyes = blink.find_eyes(front.colors, centre_col=-front.x0 / front.res)
    return around([Zone(*blink.bounds(front, eye)) for eye in eyes])


def keep_paws_clear(armature, mesh, action, zone: Zone) -> None:
    """Swings each upper arm outward, key by key, so its paw never covers the zone; untouched where it doesn't."""
    animation = armature.animation_data_create()
    before = animation.action
    animation.action = action
    if getattr(action, "slots", None):
        animation.action_slot = action.slots[0]
    try:
        for side in SIDES:
            _clear_side(armature, action, _paw(armature, mesh, side), zone)
    finally:
        animation.action = before


def _paw(armature, mesh, side):
    group = mesh.vertex_groups[f"{side}Hand"].index
    points = [mesh.matrix_world @ v.co for v in mesh.data.vertices
              if any(g.group == group and g.weight > PAW_WEIGHT for g in v.groups)]
    if not points:
        raise ValueError(f"no mesh points follow {side}Hand")
    centre = sum(points, Vector()) / len(points)
    distances = sorted((p - centre).length for p in points)
    radius = distances[min(len(distances) - 1, int(PAW_REACH * len(distances)))]
    to_hand = armature.data.bones[f"{side}Hand"].matrix_local.inverted() @ armature.matrix_world.inverted()
    return _Paw(side, to_hand @ centre, radius)


def _clear_side(armature, action, paw, zone):
    bone = f"{paw.side}Arm"
    curves = _rotation_curves(action, bone)
    frames = ([p.co.x for p in curves[0].keyframe_points] if curves
              else list(range(int(action.frame_range[0]), int(action.frame_range[1]) + 1)))
    swings = [_swing_needed(armature, paw, zone, frame, action.name) for frame in frames]
    if not any(swings):
        return
    if not curves:
        raise ValueError(f"take {action.name}: {bone} has no rotation keys to swing the {paw.side} paw clear")
    if armature.pose.bones[bone].rotation_mode != 'QUATERNION':
        raise ValueError(f"take {action.name}: {bone} must rotate by quaternion")
    _apply(armature, bone, curves, frames, _ease(swings), paw, zone)


def _rotation_curves(action, bone):
    path = f'pose.bones["{bone}"].rotation_quaternion'
    curves = sorted((c for c in fcurves(action) if c.data_path == path), key=lambda c: c.array_index)
    if curves and (len(curves) != 4 or len({len(c.keyframe_points) for c in curves}) != 1):
        raise ValueError(f"{bone}: rotation needs w/x/y/z keys on the same frames")
    return curves


def _set_frame(frame):
    whole = math.floor(frame)
    bpy.context.scene.frame_set(int(whole), subframe=frame - whole)


def _swing_needed(armature, paw, zone, frame, take):
    """The signed outward swing that clears the paw at this frame (0 when it is clear already)."""
    _set_frame(frame)
    if _gap(armature, paw, zone, 0.0) >= 0:
        return 0.0
    direction = 1.0 if _outward(armature, paw, SWING_STEP) > _outward(armature, paw, -SWING_STEP) else -1.0
    angle = SWING_STEP
    while angle <= MAX_SWING:
        if _gap(armature, paw, zone, direction * angle) >= 0:
            return direction * angle
        angle += SWING_STEP
    raise ValueError(f"take {take}: the {paw.side} paw still covers the eyes at frame {frame:.1f} "
                     f"after a {math.degrees(MAX_SWING):.0f}° swing")


def _swing(armature, side, angle):
    """The swing about the face's forward axis through the shoulder joint, as an armature-space matrix."""
    head = armature.pose.bones["Head"].matrix.to_3x3() @ armature.data.bones["Head"].matrix_local.to_3x3().inverted()
    axis = (head @ (armature.matrix_world.to_3x3().inverted() @ FORWARD)).normalized()
    joint = armature.pose.bones[f"{side}Arm"].head
    return Matrix.Translation(joint) @ Matrix.Rotation(angle, 4, axis) @ Matrix.Translation(-joint)


def _face_point(armature, paw, angle):
    """The paw centre after the swing, carried back to the rest-pose face (world metres), so the zone applies."""
    hand = armature.pose.bones[f"{paw.side}Hand"].matrix @ paw.centre
    point = _swing(armature, paw.side, angle) @ hand
    to_rest = armature.data.bones["Head"].matrix_local @ armature.pose.bones["Head"].matrix.inverted()
    return armature.matrix_world @ (to_rest @ point)


def _outward(armature, paw, angle):
    """How far the paw sits from the face's middle, on its own side."""
    rest = armature.matrix_world @ (armature.data.bones[f"{paw.side}Hand"].matrix_local @ paw.centre)
    return math.copysign(1.0, rest.x) * _face_point(armature, paw, angle).x


def _gap(armature, paw, zone, angle):
    """Front-view distance from the paw's sphere to the zone: below 0 it covers it; a paw behind the face is clear."""
    point = _face_point(armature, paw, angle)
    head = armature.matrix_world @ armature.data.bones["Head"].head_local
    if (point - head).dot(FORWARD) <= 0:
        return math.inf
    dx = max(zone.x_lo - point.x, 0.0, point.x - zone.x_hi)
    dz = max(zone.z_lo - point.z, 0.0, point.z - zone.z_hi)
    return math.hypot(dx, dz) - paw.radius


def _ease(swings):
    """Each key takes the largest swing near it, then the average of those, so the push eases in and out.

    The take loops: the ease wraps around, and the last key repeats the first.
    """
    if len(swings) < 3:
        return list(swings)
    ring = list(swings[:-1])
    ring[0] = max(ring[0], swings[-1], key=abs)
    n = len(ring)
    reach = min(SMOOTH_KEYS, (n - 1) // 2)
    widest = [max((ring[(i + d) % n] for d in range(-reach, reach + 1)), key=abs) for i in range(n)]
    eased = [sum(widest[(i + d) % n] for d in range(-reach, reach + 1)) / (2 * reach + 1) for i in range(n)]
    return eased + [eased[0]]


def _apply(armature, bone, curves, frames, swings, paw, zone):
    pose_bone = armature.pose.bones[bone]
    previous = None
    for k, (frame, angle) in enumerate(zip(frames, swings)):
        _set_frame(frame)
        moved = _swing(armature, paw.side, angle) @ pose_bone.matrix
        local = armature.convert_space(pose_bone=pose_bone, matrix=moved, from_space='POSE', to_space='LOCAL')
        q = local.to_quaternion()
        if previous is not None and q.dot(previous) < 0:
            q.negate()
        previous = q
        for curve, value in zip(curves, q):
            point = curve.keyframe_points[k]
            shift = value - point.co.y
            point.co.y += shift
            point.handle_left.y += shift
            point.handle_right.y += shift
    for curve in curves:
        curve.update()
