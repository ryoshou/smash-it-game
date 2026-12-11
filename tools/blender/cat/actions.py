"""The cat's five takes (spec §12.3): Idle loop, Aim pose ramp (sampled by pull), Release, Celebrate, Annoyed.

Rotations are pose-bone Euler degrees about each bone's own axes (bones point up/along their chain, so X bends
forwards/backwards and Z twists/sways). 24 fps.
"""
import math

import bpy

FPS = 24


def _key(rig, frame, pose):
    """pose: {bone: (rx, ry, rz)} in degrees, or {"root.loc": (x, y, z)}."""
    for bone_name, value in pose.items():
        if bone_name == "root.loc":
            pb = rig.pose.bones["root"]
            pb.location = value
            pb.keyframe_insert("location", frame=frame)
            continue
        pb = rig.pose.bones[bone_name]
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = [math.radians(v) for v in value]
        pb.keyframe_insert("rotation_euler", frame=frame)


def _reset(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0, 0, 0)
        pb.location = (0, 0, 0)


ALL = ["root", "spine", "chest", "neck", "head", "ear.L", "ear.R", "tail.1", "tail.2", "tail.3", "tail.4",
       "arm.L", "forearm.L", "paw.L", "arm.R", "forearm.R", "paw.R"]
REST = {b: (0, 0, 0) for b in ALL}


def _action(rig, name, keys):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    _reset(rig)
    for frame, pose in keys:
        full = dict(REST)
        full.update(pose)
        full.setdefault("root.loc", (0, 0, 0))
        _key(rig, frame, full)
    return action


def build(rig):
    # arms lift 25° (was 45°): the Meshy cat's short legs otherwise cover its muzzle at full pull (owner 2026-12-10)
    aim = {"spine": (-12, 0, 0), "chest": (-8, 0, 0), "head": (10, 0, 0), "arm.L": (-25, 0, 0),
           "arm.R": (-25, 0, 0), "forearm.L": (20, 0, 0), "forearm.R": (20, 0, 0), "tail.1": (25, 0, 0)}
    forward = {"spine": (8, 0, 0), "chest": (6, 0, 0), "arm.L": (30, 0, 0), "arm.R": (30, 0, 0), "tail.1": (-15, 0, 0)}
    smug = {"head": (-16, 0, 6), "neck": (-6, 0, 0), "ear.L": (-10, 0, 0), "ear.R": (-10, 0, 0),
            "tail.1": (-25, 0, 0), "tail.2": (-20, 0, 0), "tail.3": (-15, 0, 0), "tail.4": (-10, 0, 0)}
    flat = {"ear.L": (45, 0, -20), "ear.R": (45, 0, 20)}

    def sway(deg):
        return {"tail.1": (0, 0, deg), "tail.2": (0, 0, deg * 1.3), "tail.3": (0, 0, deg * 1.6), "tail.4": (0, 0, deg * 2)}

    actions = [
        _action(rig, "Idle", [
            (0, {"chest": (0, 0, 0), **sway(-8)}),
            (12, {"chest": (3, 0, 0), "head": (0, 0, 3), **sway(0)}),
            (24, {"chest": (0, 0, 0), **sway(8)}),
            (36, {"chest": (3, 0, 0), "head": (0, 0, -3), **sway(0)}),
            (48, {"chest": (0, 0, 0), **sway(-8)}),
        ]),
        _action(rig, "Aim", [(0, {}), (FPS, aim)]),
        _action(rig, "Release", [(0, aim), (3, forward), (7, {})]),
        _action(rig, "Celebrate", [
            (0, {}), (5, {**smug, "root.loc": (0, 0, 0.05)}), (10, {**smug, "root.loc": (0, 0, 0)}),
            (15, {**smug, "root.loc": (0, 0, 0.03)}), (20, {**smug, "root.loc": (0, 0, 0)}), (29, {}),
        ]),
        _action(rig, "Annoyed", [
            (0, {}), (3, {**flat, "head": (0, 0, 12), **sway(25)}), (7, {**flat, "head": (0, 0, -12), **sway(-25)}),
            (11, {**flat, "head": (0, 0, 10), **sway(20)}), (15, {**flat, "head": (0, 0, -8)}), (24, {}),
        ]),
        *_fidgets(rig, sway),
    ]
    rig.animation_data.action = actions[0]
    return actions


def _mirror(pose):
    """Swaps .L/.R bones and flips the sideways (Z) and twist (Y) angles: the other paw doing the same."""
    out = {}
    for bone, (rx, ry, rz) in pose.items():
        side = bone.replace(".L", ".#").replace(".R", ".L").replace(".#", ".R")
        out[side] = (rx, -ry, -rz)
    return out


def _fidgets(rig, sway):
    """The sitting extras (owner 2026-12-10): Cheer loops while the ball flies (a bouncy two-paw wave), Box and Lick
    are idle fidgets, Doze loops after a long idle. Arm X < 0 lifts a paw forward, arm Z > 0 swings arm.L outward."""
    perky = {"ear.L": (-10, 0, 0), "ear.R": (-10, 0, 0)}
    curl = {"forearm.L": (-40, 0, 0), "forearm.R": (-40, 0, 0)}
    wave_l = {"arm.L": (-100, 0, 70), "arm.R": (-90, 0, -30), "head": (0, 0, 8), **curl, **perky}
    wave_r = {**_mirror(wave_l), **curl, **perky, "head": (0, 0, -8)}
    wave_mid = {"arm.L": (-95, 0, 50), "arm.R": (-95, 0, -50), **curl, **perky}
    hop = 0.035

    guard = {"arm.L": (-70, 0, 15), "arm.R": (-70, 0, -15), "forearm.L": (-70, 0, 0), "forearm.R": (-70, 0, 0),
             "spine": (4, 0, 0), "ear.L": (15, 0, -10), "ear.R": (15, 0, 10)}
    jab_l = {**guard, "arm.L": (-95, 0, -5), "forearm.L": (-5, 0, 0), "chest": (0, -12, 0), "head": (0, 0, -4)}
    jab_r = {**guard, "arm.R": (-95, 0, 5), "forearm.R": (-5, 0, 0), "chest": (0, 12, 0), "head": (0, 0, 4)}

    lick = {"arm.R": (-100, 0, 20), "forearm.R": (-90, 0, 0), "head": (15, 0, -15)}
    lick_in = {**lick, "head": (21, 0, -15)}

    doze = {"head": (15, 0, 6), "neck": (8, 0, 0), "spine": (5, 0, 0), "ear.L": (15, 0, 8), "ear.R": (15, 0, -8)}
    doze_in = {**doze, "chest": (3, 0, 0), "head": (18, 0, 6)}

    return [
        _action(rig, "Cheer", [
            (0, wave_l), (4, {**wave_mid, "root.loc": (0, 0, hop)}), (8, wave_r),
            (12, {**wave_mid, "root.loc": (0, 0, hop)}), (16, wave_l),
        ]),
        _action(rig, "Box", [
            (0, {}), (4, guard), (8, jab_l), (12, guard), (16, jab_r), (20, guard), (24, jab_l), (28, guard), (36, {}),
        ]),
        _action(rig, "Lick", [
            (0, {}), (8, lick), (12, lick_in), (16, lick), (20, lick_in), (24, lick), (28, lick_in), (32, lick),
            (36, lick_in), (40, lick), (48, {}),
        ]),
        _action(rig, "Doze", [(0, {**doze, **sway(-3)}), (36, {**doze_in, **sway(3)}), (72, {**doze, **sway(-3)})]),
    ]
