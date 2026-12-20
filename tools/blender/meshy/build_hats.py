"""Meshy GLBs → Closet hats (spec 2026-12-18-stars-closet-reminders). For each row in HATS:

1. import the GLB (owner's Meshy files: untrusted data; read, never run) and join its meshes
2. weld seams, decimate to the row's triangle budget
3. scale so the widest horizontal extent is HAT_WIDTH (every hat is one standard size, worn unchanged on every cat),
   centre it on the origin and put its lowest point on z = 0 (CatWardrobe sets the hat's base on the cat's HatSpot)
4. export Generated/Hats/<Name>.fbx and Meshy's own painted texture Generated/Hats/<Name>.png (own material, like the cats)

Usage: build.sh meshy-hats (every row; or build_hats.py --out DIR --hat Crown)
Sources: download-assets/ai/hats/<Name>/model.glb, prompts and task ids in tools/blender/meshy/HATS.md.
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import bpy  # noqa: E402

from lib import export, recolour, shapes  # noqa: E402
from meshy import fit  # noqa: E402
from meshy.props import HAT_SOURCES, HAT_WIDTH, HATS  # noqa: E402

SOURCES = HAT_SOURCES
TEXTURE_SIZE = 512  # a hat is ~0.3 m on screen; 2k from Meshy would only bloat the build


def import_glb(path):
    """The GLB as one mesh with its transforms applied, in a one-item list."""
    return [fit._import_mesh(path)]


def prepare(objects, budget):
    """Joins `objects` into one mesh of at most `budget` triangles, HAT_WIDTH across, centred on its footprint, base at z = 0."""
    meshes = [o for o in objects if o.type == 'MESH']
    if not meshes:
        raise ValueError("no mesh to build")
    for mesh in meshes:
        mesh.parent = None
    mesh = shapes.join("Hat", meshes) if len(meshes) > 1 else meshes[0]
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    recolour.weld(mesh)
    recolour.decimate(mesh, budget)
    _fit(mesh)
    return mesh


def _fit(mesh):
    coords = [v.co.copy() for v in mesh.data.vertices]
    lows = [min(c[i] for c in coords) for i in range(3)]
    highs = [max(c[i] for c in coords) for i in range(3)]
    widest = max(highs[0] - lows[0], highs[1] - lows[1])
    if widest <= 0 or highs[2] <= lows[2]:
        raise ValueError(f"{mesh.name} is flat")
    scale = HAT_WIDTH / widest
    shift = ((lows[0] + highs[0]) / 2, (lows[1] + highs[1]) / 2, lows[2])
    for v in mesh.data.vertices:
        v.co = ((v.co.x - shift[0]) * scale, (v.co.y - shift[1]) * scale, (v.co.z - shift[2]) * scale)


def build(name, row, out):
    export.reset()
    mesh = prepare(import_glb(os.path.join(SOURCES, row.glb)), row.budget)
    image = fit._base_colour(mesh)
    mesh.name = name
    fit._write_texture(image, os.path.join(out, f"{name}.png"), TEXTURE_SIZE)
    export.fbx([mesh], os.path.join(out, f"{name}.fbx"), material=f"Hat_{name}")
    print(f"wrote {name}: {shapes.triangles(mesh)} triangles")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--hat", action="append", choices=list(HATS), help="build only these (default: all)")
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)
    for name in args.hat or HATS:
        build(name, HATS[name], args.out)


if __name__ == "__main__":
    main()
