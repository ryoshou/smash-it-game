"""Meshy GLBs → game props (bonus sets spec, prop pipeline). For each row in PROPS:

1. import the GLB (owner's Meshy files: untrusted data; read, never run) and join its meshes
2. weld seams, decimate to the row's triangle budget
3. colour each face from Meshy's texture as the nearest atlas cell, smooth stray faces, re-UV into the cells
4. centre on its footprint, base on the floor, scale to the row's height (metres; mug = 0.35)
5. export Generated/Bonus/<Name>.fbx; when the row has pieces, also <Name>_broken.fbx cut by lib.fracture

Usage: build.sh meshy-props (every row; or build_props.py --out DIR --prop GiftBoxSmall)
Sources: download-assets/ai/bonus/<set>/<file>.glb, prompts and task ids in tools/blender/meshy/BONUS.md.
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

from lib import export, fracture, recolour, shapes  # noqa: E402
from meshy.props import PROPS, SOURCES  # noqa: E402

SEED = 11


def prepare(objects, height, budget, keep=1.0):
    """Joins `objects` into one atlas-coloured mesh `height` m tall, centred on its footprint, base at z = 0.
    keep < 1 cuts off everything above that share of the model's height and caps the cut flat (a gift box's bow:
    a stackable box needs an honest flat top)."""
    meshes = [o for o in objects if o.type == 'MESH']
    if not meshes:
        raise ValueError("no mesh to build")
    for mesh in meshes:
        mesh.parent = None
    mesh = shapes.join("Prop", meshes) if len(meshes) > 1 else meshes[0]
    _apply_transform(mesh)
    recolour.weld(mesh)
    if keep < 1.0:
        _trim(mesh, keep)
    recolour.decimate(mesh, budget)
    cells = recolour.smooth_cells(mesh, recolour.sample_cells(mesh))
    _fit(mesh, height)
    recolour.repaint(mesh, cells)
    for poly in mesh.data.polygons:
        poly.use_smooth = False
    return mesh


def _trim(mesh, keep):
    """Cuts at `keep` of the height, drops what is above, fills the cut; the cap's UVs are the cut ring's average, so
    it samples the colour at the edge of the old top."""
    zs = [v.co.z for v in mesh.data.vertices]
    cut = min(zs) + keep * (max(zs) - min(zs))
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    result = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, cut), plane_no=(0, 0, 1), clear_outer=True)
    ring = [e for e in result["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    caps = bmesh.ops.holes_fill(bm, edges=ring, sides=0)["faces"]
    uv_layer = bm.loops.layers.uv.active
    if uv_layer is not None and caps:
        ring_loops = [l for e in ring for l in e.link_loops if l.face not in caps]
        if ring_loops:
            u = sum(l[uv_layer].uv.x for l in ring_loops) / len(ring_loops)
            v = sum(l[uv_layer].uv.y for l in ring_loops) / len(ring_loops)
            for face in caps:
                for loop in face.loops:
                    loop[uv_layer].uv = (u, v)
    for face in caps:
        face.normal_update()
        if face.normal.z < 0:
            face.normal_flip()
    bm.to_mesh(mesh.data)
    bm.free()


def _apply_transform(mesh):
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def _fit(mesh, height):
    coords = [v.co for v in mesh.data.vertices]
    low = Vector((min(c.x for c in coords), min(c.y for c in coords), min(c.z for c in coords)))
    high = Vector((max(c.x for c in coords), max(c.y for c in coords), max(c.z for c in coords)))
    size = high.z - low.z
    if size <= 0:
        raise ValueError(f"{mesh.name} is flat")
    scale = height / size
    shift = Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, low.z))
    for v in mesh.data.vertices:
        v.co = (v.co - shift) * scale


def _import(path):
    if not os.path.isfile(path):
        raise FileNotFoundError(f"missing Meshy file {path} (see tools/blender/meshy/BONUS.md)")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def build(name, row, out):
    export.reset()
    mesh = prepare(_import(os.path.join(SOURCES, row.glb)), row.height, row.budget, row.keep)
    mesh.name = name
    export.fbx([mesh], os.path.join(out, f"{name}.fbx"), authored=False)
    if row.pieces <= 0:
        return
    export.reset()
    mesh = prepare(_import(os.path.join(SOURCES, row.glb)), row.height, row.budget, row.keep)
    chunks = fracture.shatter(mesh, pieces=row.pieces, seed=SEED)
    root = bpy.data.objects.new(f"{name}_broken", None)
    bpy.context.scene.collection.objects.link(root)
    for i, piece in enumerate(chunks):
        piece.name = f"Piece_{i:02d}"
        piece.parent = root
    export.fbx([root], os.path.join(out, f"{name}_broken.fbx"), authored=False)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--prop", action="append", choices=list(PROPS), help="build only these (default: all)")
    args = parser.parse_args(argv)
    for name in args.prop or PROPS:
        build(name, PROPS[name], args.out)


if __name__ == "__main__":
    main()
