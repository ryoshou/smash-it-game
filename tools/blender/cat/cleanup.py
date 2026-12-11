"""Turns an AI-generated cat (glb from the owner's tool run, untrusted data) into Generated/Cat.fbx (spec §12.3).

1. import, bake transforms, join; assumes the model faces glTF +Z (Blender -Y), like the blockout
2. decimate to the cat budget
3. sample the AI texture at each face's UV centroid → nearest atlas cell; re-UV each face into its cell by height.
   With a separate colour model (Meshy's untextured low-poly + its textured high-poly), each face instead takes the
   colour at the nearest point on the colour model's surface
4. drop the AI material (the atlas material is assigned in Unity), smooth shading, scale to the blockout's height
5. rig from a landmarks JSON with automatic weights, add the five takes, export like build_cat

Usage: build.sh cat-ai  (newest download-assets/ai/cat/*/cat.glb, its cat_textured.glb if present, landmarks_ai.json)
"""
import argparse
import glob
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector, bvhtree, geometry  # noqa: E402

from cat import actions, rig  # noqa: E402
from lib import atlas, colors, export, palette, shapes  # noqa: E402

ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
TRIANGLE_BUDGET = 7500  # under the 8,000 cat budget, leaving room for rounding in the decimator
TARGET_HEIGHT = 0.8     # the blockout's height (ear tips)
GLASS_CELLS = ((6, 0), (7, 0))
WELD_DISTANCE = 1e-5    # metres, in the glb's own units (before scaling)
SMOOTH_PASSES = 2
# tabby stripes can't stay crisp at the cat's triangle budget (one atlas cell per face): plain orange instead (owner)
RECOLOUR = {palette.CELLS["red"]: palette.CELLS["orange"], palette.CELLS["terracotta"]: palette.CELLS["orange"]}       # majority passes over per-face cells: removes stray triangles and saw-tooth stripe edges


def newest_glb():
    found = sorted(glob.glob(os.path.join(ROOT, "download-assets", "ai", "cat", "*", "cat.glb")))
    if not found:
        raise FileNotFoundError("no download-assets/ai/cat/<date>/cat.glb yet (the owner's Meshy export)")
    return found[-1]


HEAD_BONES = ("head", "ear.L", "ear.R")


def head_region(landmarks_path):
    """The head's column from a landmarks JSON: (centre_xy, radii_xy, min_z). Everything above the chin line inside
    the head's footprint is head: a region that curves up at the cheeks leaves the muzzle on the chest's weights."""
    with open(landmarks_path) as f:
        region = json.load(f)["head_region"]
    return Vector(region["center_xy"]), Vector(region["radii_xy"]), region["min_z"]


def in_head_region(co, region):
    centre, radii, min_z = region
    return co.z >= min_z and ((co.x - centre.x) / radii.x) ** 2 + ((co.y - centre.y) / radii.y) ** 2 <= 1.0


def _rigid_head(mesh, region):
    """Inside the head region, vertices follow only the head and ears (AI muzzles and eyes are separate pieces
    that automatic weights bind to the neck or chest, so they tear away when the head turns)."""
    groups = {g.name: g for g in mesh.vertex_groups}
    for name in HEAD_BONES:
        groups.setdefault(name, mesh.vertex_groups.new(name=name))
    keep = {groups[name].index for name in HEAD_BONES}
    for v in mesh.data.vertices:
        if not in_head_region(v.co, region):
            continue
        for g in [g.group for g in v.groups if g.group not in keep]:
            mesh.vertex_groups[g].remove([v.index])
        if sum(g.weight for g in v.groups) < 1e-3:
            groups["head"].add([v.index], 1.0, 'REPLACE')


def colour_glb_beside(glb):
    """The textured twin Meshy exports next to an untextured low-poly, or None."""
    twin = os.path.join(os.path.dirname(glb), "cat_textured.glb")
    return twin if os.path.exists(twin) else None


def prepare(glb, landmarks, colour_glb=None):
    """Imports and cleans the mesh, rigs it; returns (mesh, armature). Leaves the scene ready to export.

    colour_glb: a textured model of the same shape to take colours from, when glb itself is untextured."""
    export.reset()
    bpy.context.scene.render.fps = actions.FPS
    mesh = _import(glb, "Cat")
    _decimate(mesh)
    if colour_glb:
        source = _import(colour_glb, "CatColour")
        cells = _transfer_cells(mesh, source)
        _remove(source)
    else:
        cells = _sample_cells(mesh)
    cells = smooth_cells(mesh, recolour(cells))
    _repaint(mesh, cells)
    mesh.data.materials.clear()
    shapes.smooth(mesh)
    _fit(mesh)
    armature = rig.armature(landmarks)
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    _rigid_head(mesh, head_region(landmarks))
    actions.build(armature)
    return mesh, armature


def _import(glb, name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=glb)
    meshes = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    for o in [o for o in bpy.data.objects if o not in before and o.type != 'MESH']:
        bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mesh = shapes.join(name, meshes) if len(meshes) > 1 else meshes[0]
    mesh.name = name
    _weld(mesh)
    return mesh


def _weld(mesh):
    """Merges the vertices glTF splits at UV/normal seams (UVs live on loops, so they survive)."""
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=WELD_DISTANCE)
    bm.to_mesh(mesh.data)
    bm.free()


def _remove(obj):
    materials = [m for m in obj.data.materials if m]
    images = [n.image for m in materials if m.node_tree for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
    data = obj.data
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)
    for image in images:
        bpy.data.images.remove(image)


def _decimate(mesh):
    tris = shapes.triangles(mesh)
    if tris <= TRIANGLE_BUDGET:
        return
    modifier = mesh.modifiers.new("Decimate", 'DECIMATE')
    modifier.ratio = TRIANGLE_BUDGET / tris
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def _texture(mesh):
    """The image feeding Base Color (AI exports also carry normal/roughness maps), else the first image."""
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
    raise ValueError("the AI mesh has no base-colour texture to sample")


class _Sampler:
    """Nearest atlas cell for a UV on a texture; pixels read once through numpy (4K textures)."""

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


def _transfer_cells(mesh, source):
    """Each face of mesh takes the cell of the source's texture at the nearest point on the source's surface."""
    _triangulate(source)
    sampler = _Sampler(_texture(source))
    tree = bvhtree.BVHTree.FromObject(source, bpy.context.evaluated_depsgraph_get())
    verts = source.data.vertices
    uv = source.data.uv_layers.active.data
    cells = {}
    for poly in mesh.data.polygons:
        hit, _, index, _ = tree.find_nearest(poly.center)
        tri = source.data.polygons[index]
        corners = [verts[source.data.loops[li].vertex_index].co for li in tri.loop_indices]
        uvs = [Vector((uv[li].uv.x, uv[li].uv.y, 0.0)) for li in tri.loop_indices]
        at = geometry.barycentric_transform(hit, *corners, *uvs)
        if not (math.isfinite(at.x) and math.isfinite(at.y)):  # zero-area triangle: take its UV centroid
            at = sum(uvs, Vector()) / 3
        cells[poly.index] = sampler.cell(at.x, at.y)
    return cells


def recolour(cells):
    """Returns a copy of cells with RECOLOUR's cells replaced."""
    return {face: RECOLOUR.get(cell, cell) for face, cell in cells.items()}


def smooth_cells(mesh, cells, passes=SMOOTH_PASSES):
    """Returns a copy of cells where a face takes the cell held by more than half of its edge neighbours."""
    faces_by_edge = {}
    for poly in mesh.data.polygons:
        for key in poly.edge_keys:
            faces_by_edge.setdefault(key, []).append(poly.index)
    neighbours = {poly.index: [f for key in poly.edge_keys for f in faces_by_edge[key] if f != poly.index]
                  for poly in mesh.data.polygons}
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


def _triangulate(obj):
    """BVH hits report polygon indices only when every polygon is a triangle."""
    if all(p.loop_total == 3 for p in obj.data.polygons):
        return
    modifier = obj.modifiers.new("Triangulate", 'TRIANGULATE')
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def _repaint(mesh, cells):
    zs = [v.co.z for v in mesh.data.vertices]
    height_range = (min(zs), max(zs))
    for cell in set(cells.values()):
        atlas.paint(mesh, cell, height_range=height_range, face_filter=lambda p, c=cell: cells[p.index] == c)


def _fit(mesh):
    zs = [v.co.z for v in mesh.data.vertices]
    xs = [v.co.x for v in mesh.data.vertices]
    ys = [v.co.y for v in mesh.data.vertices]
    scale = TARGET_HEIGHT / (max(zs) - min(zs))
    cx, cy, base = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs)
    for v in mesh.data.vertices:
        v.co.x = (v.co.x - cx) * scale
        v.co.y = (v.co.y - cy) * scale
        v.co.z = (v.co.z - base) * scale


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--glb")
    parser.add_argument("--colour-glb", dest="colour_glb")
    parser.add_argument("--landmarks", default=os.path.join(HERE, "landmarks_ai.json"))
    args = parser.parse_args(argv)
    glb = args.glb or newest_glb()
    _, armature = prepare(glb, args.landmarks, colour_glb=args.colour_glb or colour_glb_beside(glb))
    export.fbx([armature], os.path.join(args.out, "Cat.fbx"), with_animation=True, authored=False)


if __name__ == "__main__":
    main()
