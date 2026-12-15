"""Takes the roll out of a take's arms, so raised arms do not wring the armpits.

Meshy's moves roll the upper arm up to ~180° about its own length (Celebrate, Dance, Cheer; even Idle ~50°). Skinned
the way Unity skins, a roll like that twists the skin between the arm and the shoulder like a sweet wrapper: the
crumpled armpits. On these cats' round, stubby arms the roll shows nothing else. So on every key, the upper arm and
the forearm keep the direction Meshy gave them but lose their roll, and the paw keeps its own turn: elbows and paws
stay exactly where the take put them.
"""
import bpy

from cat import keys

SIDES = ("Left", "Right")
ROLL_FREE = ("Arm", "ForeArm")  # the bones whose roll goes; the Hand below them keeps its turn


def remove_arm_roll(armature, action) -> None:
    for side in SIDES:
        _remove_side(armature, action, side)


def _remove_side(armature, action, side):
    names = [f"{side}{bone}" for bone in ROLL_FREE] + [f"{side}Hand"]
    curves = {name: keys.rotation_curves(action, name) for name in names}
    if not curves[names[0]]:
        return
    frames = [p.co.x for p in curves[names[0]][0].keyframe_points]
    for name in names:
        if not curves[name] or [p.co.x for p in curves[name][0].keyframe_points] != frames:
            raise ValueError(f"take {action.name}: {name} needs a rotation key on every {names[0]} key "
                             "to take the roll out of the arm")
        if armature.pose.bones[name].rotation_mode != 'QUATERNION':
            raise ValueError(f"take {action.name}: {name} must rotate by quaternion")
    animation = armature.animation_data_create()
    animation.action = action
    if getattr(action, "slots", None):
        animation.action_slot = action.slots[0]
    previous = {}
    for k, frame in enumerate(frames):
        keys.set_frame(frame)
        taken = {name: armature.pose.bones[name].matrix.copy() for name in names}
        for name in names:
            pose_bone = armature.pose.bones[name]
            moved = _without_roll(pose_bone, taken[name]) if name != names[-1] else _at_joint(pose_bone, taken[name])
            q = keys.write_key(armature, pose_bone, moved, curves[name], k, previous.get(name))
            pose_bone.rotation_quaternion = q
            bpy.context.view_layer.update()
            previous[name] = q
    for bone_curves in curves.values():
        for curve in bone_curves:
            curve.update()


def _without_roll(pose_bone, taken):
    """The bone turned from its unrotated pose straight onto the take's direction: no turn about its own length."""
    kept = pose_bone.rotation_quaternion.copy()
    pose_bone.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    still = pose_bone.matrix.copy()
    pose_bone.rotation_quaternion = kept
    turn = still.col[1].xyz.normalized().rotation_difference(taken.col[1].xyz.normalized())
    moved = turn.to_matrix().to_4x4() @ still
    moved.translation = still.translation
    return moved


def _at_joint(pose_bone, taken):
    """The take's own turn, placed on the bone's joint as its parent now carries it."""
    moved = taken.copy()
    moved.translation = pose_bone.matrix.translation
    return moved
