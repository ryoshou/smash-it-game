"""Builds every cat in CATS (Generated/<name>.fbx) from Meshy's rigged cats and the bought takes (owner's Meshy
files: untrusted data).

1. import rigged.glb: keep the armature and its skinned mesh (drops Meshy's stray marker meshes and clips)
2. import each take_<Name>.glb, keep its action on our armature under the take's name, drop its objects. A coat
   variant reuses the orange cat's takes: they were made for the orange skeleton, so each bone copies the take's
   world rotation and the result is baked onto the variant's own skeleton (its shorter limbs stay short)
3. every take plays in place: the root bone keeps its first sideways/forward position; and every frame rests on the
   floor (Meshy's sits and lies were made for longer legs and sink into it; no take jumps)
4. SitDown = StandUp played backwards (Meshy has no sit-down onto the floor)
5. weld glTF seams, decimate to the cat budget keeping skin weights, colour each face from Meshy's texture →
   nearest atlas cell (stripes plain orange), smooth stray faces, re-UV into the cells; export with every take

Height stays Meshy's (rigged at 1.0 m); Unity sizes the cat with CatAnimatorBuilder.CatScale.

Usage: build.sh cat-rig  (every cat; or build_rigged.py --out DIR --cat Cat_Calico)
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

from lib import atlas, colors, export, palette, shapes  # noqa: E402

ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
BOUGHT_TAKES = ("Sit", "StandUp", "Guard", "Cheer", "Celebrate", "Dance", "Annoyed", "Idle", "Doze")
TAKES = BOUGHT_TAKES + ("SitDown",)
TRIANGLE_BUDGET = 7500  # under the 8,000 cat budget, leaving room for rounding in the decimator
WELD_DISTANCE = 1e-5    # metres
SMOOTH_PASSES = 2
GLASS_CELLS = ((6, 0), (7, 0))
# stripes can't stay crisp at one atlas cell per face: plain orange instead (owner, 2026-12-10)
RECOLOUR = {palette.CELLS["red"]: palette.CELLS["orange"], palette.CELLS["terracotta"]: palette.CELLS["orange"]}


CAT_SOURCES = os.path.join(ROOT, "download-assets", "ai", "cat")
ORANGE_FOLDER = "2026-12-12"
# cat name (= FBX and Unity skin name) → folder holding its rigged.glb; takes come from the orange cat's folder
CATS = {"Cat": ORANGE_FOLDER, "Cat_Calico": "2026-12-12-calico", "Cat_Happy": "2026-12-12-happy"}


# per-coat clean-up on top of RECOLOUR: the happy coat's thin tabby stripes can't stay crisp at one cell per face,
# so its stripes become the plain grey of its patches, and dark stripe specks (smaller than an eye) take the colour
# around them (eye pieces are 39+ faces, specks 1–2)
COATS = {
    "Cat_Happy": {"recolour": {palette.CELLS["slate"]: palette.CELLS["gray"]},
                  "min_island": {palette.CELLS["charcoal"]: 10}},
}


def sources(name: str, root: str = CAT_SOURCES) -> tuple:
    """(rig folder, takes folder) for a cat; fails naming the missing folder."""
    if name not in CATS:
        raise ValueError(f"unknown cat {name!r}; known: {', '.join(CATS)}")
    rig_dir, takes_dir = os.path.join(root, CATS[name]), os.path.join(root, ORANGE_FOLDER)
    for folder in (rig_dir, takes_dir):
        if not os.path.isdir(folder):
            raise FileNotFoundError(f"{name}: no Meshy folder {folder} (see tools/blender/cat/PROMPT.md)")
    return rig_dir, takes_dir


def build(src_dir: str, out_fbx: str, takes_dir: str = None, coat: dict = None) -> None:
    takes_dir = takes_dir or src_dir
    retarget = os.path.realpath(takes_dir) != os.path.realpath(src_dir)
    _check_sources(src_dir, takes_dir)
    export.reset()
    armature, mesh = _import_rig(os.path.join(src_dir, "rigged.glb"))
    for take in BOUGHT_TAKES:
        glb = os.path.join(takes_dir, f"take_{take}.glb")
        action = _retarget_take(armature, glb, take) if retarget else _import_take(glb, take)
        _play_in_place(armature, action)
        _ground(armature, mesh, action)
    _reversed(bpy.data.actions["StandUp"], "SitDown")
    armature.animation_data_create().action = None
    _prepare_mesh(mesh, coat or {})
    export.fbx([armature], out_fbx, with_animation=True, authored=False)


def _check_sources(src_dir, takes_dir):
    wanted = [(src_dir, "rigged.glb")] + [(takes_dir, f"take_{t}.glb") for t in BOUGHT_TAKES]
    missing = [os.path.join(d, n) for d, n in wanted if not os.path.isfile(os.path.join(d, n))]
    if missing:
        raise FileNotFoundError(f"missing: {', '.join(missing)}")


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


def fcurves(action):
    """An action's F-curves: Blender 5 keeps them in layers → strips → channel bags."""
    if hasattr(action, "fcurves"):
        return list(action.fcurves)
    return [c for layer in action.layers for strip in layer.strips for bag in strip.channelbags for c in bag.fcurves]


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


def _reversed(source, name):
    action = source.copy()
    action.name = name
    action.use_fake_user = True
    start, end = source.frame_range
    for curve in fcurves(action):
        keys = sorted((start + end - p.co.x, p.co.y) for p in curve.keyframe_points)
        curve.keyframe_points.clear()
        curve.keyframe_points.add(len(keys))
        for point, (frame, value) in zip(curve.keyframe_points, keys):
            point.co = (frame, value)
            point.interpolation = 'LINEAR'
        curve.update()
    return action


def _prepare_mesh(mesh, coat):
    _weld(mesh)
    _decimate(mesh)
    cells = recolour(_sample_cells(mesh))
    extra = coat.get("recolour", {})
    cells = {face: extra.get(cell, cell) for face, cell in cells.items()}
    cells = smooth_cells(mesh, cells)
    cells = merge_small_islands(mesh, cells, coat.get("min_island", {}))
    _repaint(mesh, cells)
    mesh.data.materials.clear()
    for poly in mesh.data.polygons:
        poly.use_smooth = True


def _weld(mesh):
    """Merges the vertices glTF splits at UV/normal seams, so seams can't tear when skinned."""
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=WELD_DISTANCE)
    bm.to_mesh(mesh.data)
    bm.free()


def _decimate(mesh):
    tris = shapes.triangles(mesh)
    if tris <= TRIANGLE_BUDGET:
        return
    modifier = mesh.modifiers.new("Decimate", 'DECIMATE')
    modifier.ratio = TRIANGLE_BUDGET / tris
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.modifier_move_to_index(modifier=modifier.name, index=0)  # before the skin, on the rest mesh
    bpy.ops.object.modifier_apply(modifier=modifier.name)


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


class _Sampler:
    """Nearest atlas cell for a UV on a texture; pixels read once through numpy."""

    def __init__(self, image):
        self.width, self.height = image.size
        self.pixels = np.empty(self.width * self.height * 4, dtype=np.float32)
        image.pixels.foreach_get(self.pixels)
        atlas_image = bpy.data.images.load(palette.ATLAS_PATH)
        self.palette = colors.atlas_palette(atlas_image, exclude=GLASS_CELLS)
        bpy.data.images.remove(atlas_image)

    def cell(self, u, v):
        x = min(max(int((u % 1.0) * self.width), 0), self.width - 1)
        y = min(max(int((v % 1.0) * self.height), 0), self.height - 1)
        i = (y * self.width + x) * 4
        return colors.nearest_cell(tuple(float(c) for c in self.pixels[i:i + 3]), self.palette)


def _sample_cells(mesh):
    sampler = _Sampler(_texture(mesh))
    uv = mesh.data.uv_layers.active.data
    cells = {}
    for poly in mesh.data.polygons:
        u = sum(uv[li].uv.x for li in poly.loop_indices) / poly.loop_total
        v = sum(uv[li].uv.y for li in poly.loop_indices) / poly.loop_total
        cells[poly.index] = sampler.cell(u, v)
    return cells


def recolour(cells):
    """Returns a copy of cells with RECOLOUR's cells replaced."""
    return {face: RECOLOUR.get(cell, cell) for face, cell in cells.items()}


def _neighbours(mesh):
    faces_by_edge = {}
    for poly in mesh.data.polygons:
        for key in poly.edge_keys:
            faces_by_edge.setdefault(key, []).append(poly.index)
    return {poly.index: [f for key in poly.edge_keys for f in faces_by_edge[key] if f != poly.index]
            for poly in mesh.data.polygons}


def merge_small_islands(mesh, cells, min_faces):
    """Returns a copy of cells where each edge-connected island of a cell in min_faces smaller than its minimum
    takes the cell most common around its border."""
    result = dict(cells)
    if not min_faces:
        return result
    neighbours = _neighbours(mesh)
    seen = set()
    for start, cell in cells.items():
        if cell not in min_faces or start in seen:
            continue
        island, stack = [], [start]
        seen.add(start)
        while stack:
            face = stack.pop()
            island.append(face)
            for f in neighbours[face]:
                if f not in seen and cells[f] == cell:
                    seen.add(f)
                    stack.append(f)
        if len(island) >= min_faces[cell]:
            continue
        border = [cells[f] for face in island for f in neighbours[face] if cells[f] != cell]
        if border:
            best = max(set(border), key=border.count)
            for face in island:
                result[face] = best
    return result


def smooth_cells(mesh, cells, passes=SMOOTH_PASSES):
    """Returns a copy of cells where a face takes the cell held by more than half of its edge neighbours."""
    neighbours = _neighbours(mesh)
    result = dict(cells)
    for _ in range(passes):
        current = dict(result)
        for face, around in neighbours.items():
            others = [current[f] for f in around if current[f] != current[face]]
            if not others:
                continue
            best = max(set(others), key=others.count)
            if others.count(best) * 2 > len(around):
                result[face] = best
    return result


def _repaint(mesh, cells):
    zs = [v.co.z for v in mesh.data.vertices]
    height_range = (min(zs), max(zs))
    for cell in set(cells.values()):
        atlas.paint(mesh, cell, height_range=height_range, face_filter=lambda p, c=cell: cells[p.index] == c)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--cat", action="append", choices=list(CATS), help="build only these cats (default: all)")
    args = parser.parse_args(argv)
    for name in args.cat or CATS:
        rig_dir, takes_dir = sources(name)
        build(rig_dir, os.path.join(args.out, f"{name}.fbx"), takes_dir, COATS.get(name))


if __name__ == "__main__":
    main()
