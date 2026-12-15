"""Builds every cat in CATS (Generated/<name>.fbx + <name>.png) from Meshy's rigged cats and the bought takes (owner's
Meshy files: untrusted data).

1. import rigged.glb: keep the armature and its skinned mesh (drops Meshy's stray marker meshes and clips)
2. import each take_<Name>.glb, keep its action on our armature under the take's name, drop its objects. A coat
   variant plays its own take when its folder has one; otherwise it reuses the orange cat's take, made for the
   orange skeleton, so each bone copies the take's world rotation and the result is baked onto the variant's own
   skeleton (its shorter limbs stay short, but its paws can reach into its bigger head)
3. every take's upper arms and forearms keep their direction but lose their roll about their own length, which
   wrung the armpits (cat/roll.py); then Cheer swings each arm out just enough that the paw stays beside the eyes, the shoulder taking most of the turn (cat/paws.py)
4. every take plays in place: the root bone keeps its first sideways/forward position; and every frame rests on the
   floor (Meshy's lie-down sinks into it; no take jumps)
5. Meshy's mesh stays whole (no weld, no decimation: both broke its shading) under the cat triangle budget, and its
   painted texture (eyes, eye shine, mouth, coat patches) is saved beside the FBX at TEXTURE_SIZE; Unity gives each
   cat its own material from it (spec 2026-12-13-cat-looks-design)

Height stays Meshy's (rigged at 1.0 m); Unity sizes the cat with CatAnimatorBuilder.CatScale.

Usage: build.sh cat-rig  (every cat; or build_rigged.py --out DIR --cat Cat_Calico)
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

from cat import blink, paws, roll  # noqa: E402
from lib import export, shapes  # noqa: E402
from lib.actions import fcurves  # noqa: E402

ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
TAKES = ("Guard", "Cheer", "Celebrate", "Dance", "Annoyed", "Idle", "Doze")
PAWS_CLEAR_TAKES = ("Cheer",)  # Meshy's Cheer holds the paws on the cheeks, over our cats' eyes: cat/paws.py
TRIANGLE_BUDGET = 12000  # AssetBudget.CatTriangles; Meshy's cats are about 10,400
TEXTURE_SIZE = 1024      # Meshy paints 2048 px; the cat is a few hundred pixels tall on a phone

CAT_SOURCES = os.path.join(ROOT, "download-assets", "ai", "cat")
ORANGE_FOLDER = "2026-12-12"
# cat name (= FBX and Unity skin name) → folder holding its rigged.glb (and any takes of its own); the rest of its
# takes come from the orange cat's folder
CATS = {"Cat": ORANGE_FOLDER, "Cat_Calico": "2026-12-12-calico", "Cat_Happy": "2026-12-12-happy"}


def sources(name: str, root: str = CAT_SOURCES) -> tuple:
    """(rig folder, takes folder) for a cat; fails naming the missing folder."""
    if name not in CATS:
        raise ValueError(f"unknown cat {name!r}; known: {', '.join(CATS)}")
    rig_dir, takes_dir = os.path.join(root, CATS[name]), os.path.join(root, ORANGE_FOLDER)
    for folder in (rig_dir, takes_dir):
        if not os.path.isdir(folder):
            raise FileNotFoundError(f"{name}: no Meshy folder {folder} (see tools/blender/cat/PROMPT.md)")
    return rig_dir, takes_dir


def build(src_dir: str, out_fbx: str, takes_dir: str = None) -> None:
    takes_dir = takes_dir or src_dir
    paths = _take_paths(src_dir, takes_dir)
    export.reset()
    armature, mesh = _import_rig(os.path.join(src_dir, "rigged.glb"))
    tris = shapes.triangles(mesh)
    if tris > TRIANGLE_BUDGET:
        raise ValueError(f"{src_dir}: {tris} triangles, over the cat budget of {TRIANGLE_BUDGET}")
    keep_head_rigid(armature, mesh)
    texture, pixels = _scaled_texture(_texture(mesh))
    head_z = (armature.matrix_world @ armature.data.bones["Head"].head_local).z
    face = paws.face_zone(mesh, pixels, head_z)
    for take, glb in paths.items():
        own = os.path.dirname(glb) == os.path.normpath(src_dir)
        action = _import_take(glb, take) if own else _retarget_take(armature, glb, take)
        roll.remove_arm_roll(armature, action)
        if take in PAWS_CLEAR_TAKES:
            paws.keep_paws_clear(armature, mesh, action, face)
        _play_in_place(armature, action)
        _ground(armature, mesh, action)
    armature.animation_data_create().action = None
    name = os.path.splitext(os.path.basename(out_fbx))[0]
    _save_textures(texture, pixels, mesh, head_z, os.path.join(os.path.dirname(out_fbx), name))
    for poly in mesh.data.polygons:
        poly.use_smooth = True
    export.fbx([armature], out_fbx, with_animation=True, material=name, authored=False)


ARM_BONES = ("Shoulder", "Arm", "Hand")  # LeftShoulder, LeftArm, LeftForeArm, LeftHand and the right side


def keep_head_rigid(armature, mesh):
    """Gives the arms' share of every head point to the Head bone.

    Meshy's skinning lets the shoulders pull on a big head's cheeks, so raised arms squash the face.
    Above the Head joint only the head moves the mesh; from the neck joint up to it the arms' share
    fades out, so the join does not crease.
    """
    bones = armature.data.bones
    low = (armature.matrix_world @ bones["Head"].parent.head_local).z  # the neck joint
    high = (armature.matrix_world @ bones["Head"].head_local).z
    groups = {g.index: g for g in mesh.vertex_groups}
    arms = {i for i, g in groups.items() if any(part in g.name for part in ARM_BONES)}
    head = mesh.vertex_groups["Head"]
    for v in mesh.data.vertices:
        z = (mesh.matrix_world @ v.co).z
        if z <= low:
            continue
        share = min(1.0, (z - low) / (high - low))
        moved = 0.0
        for g in v.groups:
            if g.group in arms and g.weight > 0:
                taken = g.weight * share
                groups[g.group].add([v.index], g.weight - taken, 'REPLACE')
                moved += taken
        if moved:
            head.add([v.index], moved, 'ADD')
        for g in list(v.groups):
            if g.group in arms and g.weight <= 1e-6:
                groups[g.group].remove([v.index])


def _take_paths(src_dir, takes_dir):
    """Each take's glb: the cat's own when its folder has one, else the orange cat's."""
    paths, missing = {}, []
    for take in TAKES:
        for folder in (src_dir, takes_dir):
            glb = os.path.normpath(os.path.join(folder, f"take_{take}.glb"))
            if os.path.isfile(glb):
                paths[take] = glb
                break
        else:
            missing.append(os.path.join(takes_dir, f"take_{take}.glb"))
    if not os.path.isfile(os.path.join(src_dir, "rigged.glb")):
        missing.insert(0, os.path.join(src_dir, "rigged.glb"))
    if missing:
        raise FileNotFoundError(f"missing: {', '.join(missing)}")
    return paths


def _import(glb):
    objects, actions = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=glb)
    return ([o for o in bpy.data.objects if o not in objects],
            [a for a in bpy.data.actions if a not in actions])


def _import_rig(glb):
    objects, actions = _import(glb)
    armatures = [o for o in objects if o.type == 'ARMATURE']
    if len(armatures) != 1:
        raise ValueError(f"{glb}: expected one armature, found {len(armatures)}")
    armature = armatures[0]
    skinned = [o for o in objects if o.type == 'MESH' and o.vertex_groups]
    if not skinned:
        raise ValueError(f"{glb}: no skinned mesh")
    mesh = max(skinned, key=lambda o: len(o.data.polygons))
    for o in objects:
        if o not in (armature, mesh) and o.type == 'MESH':
            bpy.data.objects.remove(o)
    for action in actions:
        bpy.data.actions.remove(action)
    return armature, mesh


def _import_take(glb, name):
    objects, actions = _import(glb)
    if not actions:
        raise ValueError(f"{glb}: no animation")
    action = max(actions, key=lambda a: len(fcurves(a)))
    for extra in actions:
        if extra is not action:
            bpy.data.actions.remove(extra)
    action.name = name
    action.use_fake_user = True
    for o in objects:
        bpy.data.objects.remove(o)
    return action


def _retarget_take(armature, glb, name):
    """Plays a take made for another Meshy skeleton: every bone copies the take's world rotation, baked per frame."""
    objects, actions = _import(glb)
    sources = [o for o in objects if o.type == 'ARMATURE']
    if len(sources) != 1 or not actions:
        raise ValueError(f"{glb}: expected one animated armature")
    source = sources[0]
    action = max(actions, key=lambda a: len(fcurves(a)))
    animation = source.animation_data_create()
    animation.action = action
    if getattr(action, "slots", None):
        animation.action_slot = action.slots[0]
    for bone in armature.pose.bones:
        if bone.name in source.pose.bones:
            copy = bone.constraints.new('COPY_ROTATION')
            copy.target, copy.subtarget = source, bone.name
    start, end = action.frame_range
    # whole frames inside the take, as the FBX export rounds the orange cat's own takes: a longer bake would hold
    # its last pose at every loop seam
    baked = _bake(armature, round(start), round(end))
    for o in objects:
        bpy.data.objects.remove(o)
    for a in actions:
        bpy.data.actions.remove(a)
    baked.name = name
    baked.use_fake_user = True
    return baked


def _bake(armature, start, end):
    """Bakes the armature's constrained pose into a new action, one key per frame, and drops the constraints."""
    bpy.ops.object.select_all(action='DESELECT')
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    animation = armature.animation_data_create()
    animation.action = None
    bpy.ops.nla.bake(frame_start=start, frame_end=end, only_selected=False, visual_keying=True,
                     clear_constraints=True, use_current_action=False, bake_types={'POSE'})
    bpy.ops.object.mode_set(mode='OBJECT')
    baked = animation.action
    animation.action = None
    return baked


def _root_bone(armature):
    roots = [b for b in armature.data.bones if not b.parent]
    if len(roots) != 1:
        raise ValueError(f"expected one root bone, found {[b.name for b in roots]}")
    return roots[0]


def _play_in_place(armature, action):
    """Pins the root bone's world x/y to its first key; keeps z (sitting, jumping)."""
    root = _root_bone(armature)
    path = f'pose.bones["{root.name}"].location'
    by_key = {(c.data_path, c.array_index): c for c in fcurves(action)}
    curves = [by_key.get((path, i)) for i in range(3)]
    if not all(curves) or len({len(c.keyframe_points) for c in curves}) != 1:
        return
    to_world = armature.matrix_world.to_3x3() @ root.matrix_local.to_3x3()
    to_bone = to_world.inverted()
    first = to_world @ Vector([c.keyframe_points[0].co.y for c in curves])
    for k in range(len(curves[0].keyframe_points)):
        world = to_world @ Vector([c.keyframe_points[k].co.y for c in curves])
        world.x, world.y = first.x, first.y
        local = to_bone @ world
        for i, curve in enumerate(curves):
            point = curve.keyframe_points[k]
            point.co.y = point.handle_left.y = point.handle_right.y = local[i]
    for curve in curves:
        curve.update()


def _ground(armature, mesh, action):
    """Moves the root bone up or down at each of its keys so the body's lowest point sits at z = 0."""
    root = _root_bone(armature)
    path = f'pose.bones["{root.name}"].location'
    by_key = {(c.data_path, c.array_index): c for c in fcurves(action)}
    curves = [by_key.get((path, i)) for i in range(3)]
    if not all(curves) or len({len(c.keyframe_points) for c in curves}) != 1:
        raise ValueError(f"take {action.name}: root {root.name} needs x/y/z location keys on the same frames")
    to_world = armature.matrix_world.to_3x3() @ root.matrix_local.to_3x3()
    to_bone = to_world.inverted()
    animation = armature.animation_data_create()
    animation.action = action
    if getattr(action, "slots", None):
        animation.action_slot = action.slots[0]
    scene = bpy.context.scene
    for k in range(len(curves[0].keyframe_points)):
        frame = curves[0].keyframe_points[k].co.x  # Meshy keys at 30 fps land between Blender's frames
        scene.frame_set(int(frame), subframe=frame - int(frame))
        drop = to_bone @ Vector((0.0, 0.0, -_lowest_z(mesh)))
        for i, curve in enumerate(curves):
            point = curve.keyframe_points[k]
            point.co.y += drop[i]
            point.handle_left.y += drop[i]
            point.handle_right.y += drop[i]
    for curve in curves:
        curve.update()
    animation.action = None


def _lowest_z(mesh):
    evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    data = evaluated.to_mesh()
    co = np.empty(len(data.vertices) * 3, dtype=np.float32)
    data.vertices.foreach_get("co", co)
    evaluated.to_mesh_clear()
    world = np.asarray(mesh.matrix_world)
    z = co.reshape(-1, 3) @ world[2, :3] + world[2, 3]
    return float(z.min())


def _texture(mesh):
    """The image feeding Base Color, else the first image."""
    images = []
    for material in mesh.data.materials:
        if not (material and material.node_tree):
            continue
        for link in material.node_tree.links:
            if link.to_socket.name == "Base Color" and link.from_node.type == 'TEX_IMAGE' and link.from_node.image:
                return link.from_node.image
        images += [n.image for n in material.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
    if images:
        return images[0]
    raise ValueError("the rigged mesh has no base-colour texture to sample")


def _scaled_texture(image):
    """A TEXTURE_SIZE copy of the base-colour image and its pixels (rows bottom-up, RGBA)."""
    copy = image.copy()
    copy.scale(TEXTURE_SIZE, TEXTURE_SIZE)
    return copy, np.array(copy.pixels[:], dtype=np.float32).reshape(TEXTURE_SIZE, TEXTURE_SIZE, 4)


def _save_textures(copy, pixels, mesh, head_z, path_stem):
    """Writes the scaled texture as <stem>.png, and <stem>_Blink.png with the eyes shut.

    Rest pose, before any take plays: the eyes are found in the front view above the Head joint.
    """
    _write_png(copy, f"{path_stem}.png")
    copy.pixels = blink.closed_texture(mesh, pixels, head_z).ravel()
    _write_png(copy, f"{path_stem}_Blink.png")
    bpy.data.images.remove(copy)


def _write_png(image, path):
    image.filepath_raw = path
    image.file_format = 'PNG'
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.save()


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--cat", action="append", choices=list(CATS), help="build only these cats (default: all)")
    args = parser.parse_args(argv)
    for name in args.cat or CATS:
        rig_dir, takes_dir = sources(name)
        build(rig_dir, os.path.join(args.out, f"{name}.fbx"), takes_dir)


if __name__ == "__main__":
    main()
