"""The Kitchen sandwich's pieces for when it breaks (owner 2026-12-17: it comes apart like the burger, not a splash).

Sandwich_broken.fbx: Tiny Treats' sandwich is already built from loose parts (bottom bread, lettuce, cheese, filling,
top bread, and a toothpick through an olive). Its six pieces are those parts, the toothpick and olive kept together,
each lifted just enough to rest on the one below instead of starting inside it. The pack leaves out faces hidden inside
the whole sandwich (the bottom bread is open on top, the cheese is only an edge), so each piece's openings are capped,
coloured like the side of the piece they face. The intact sandwich stays the pack model.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

import bmesh  # noqa: E402
import bpy  # noqa: E402

from lib import export, fracture, palette, shapes  # noqa: E402

SOURCE = os.path.join(os.path.dirname(palette.ATLAS_PATH), "..", "TinyTreats", "sandwich.fbx")
MATERIAL = "Atlas_TinyTreats"
NAMES = ("bread_bottom", "lettuce", "cheese", "filling", "bread_top", "toothpick")
TOPPING_PARTS = 2  # the toothpick and its olive, the two highest parts, come apart as one piece
FACING = 0.9  # a cap takes its colour from a flat face pointing its way; failing one, from the flat face opposite


def _lowest(part):
    return min(v.co.z for v in part.data.vertices)


def _loose_parts(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='LOOSE')
    bpy.ops.object.mode_set(mode='OBJECT')
    return sorted(bpy.context.selected_objects, key=_lowest)


def _cap_colour(cap, faces, uv):
    """The uv of the face pointing most the cap's way, or failing that of the far side of the slab."""
    best = max(faces, key=lambda f: f.normal.dot(cap.normal))
    if best.normal.dot(cap.normal) < FACING:
        best = min(faces, key=lambda f: f.normal.dot(cap.normal))
    return best.loops[0][uv].uv.copy()


def _close(piece):
    """Caps every opening, so nothing shows through once the piece is on its own."""
    bm = bmesh.new()
    bm.from_mesh(piece.data)
    uv = bm.loops.layers.uv.active
    faces = list(bm.faces)
    caps = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)["faces"]
    caps = bmesh.ops.triangulate(bm, faces=caps)["faces"]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for cap in caps:
        colour = _cap_colour(cap, faces, uv)
        for loop in cap.loops:
            loop[uv].uv = colour
    bm.to_mesh(piece.data)
    bm.free()


def layers():
    """The six pieces bottom to top, each resting on the last without sinking into it."""
    parts = _loose_parts(fracture.import_pack(SOURCE))
    pieces = parts[:-TOPPING_PARTS] + [shapes.join("toothpick", parts[-TOPPING_PARTS:])]
    if len(pieces) != len(NAMES):
        raise ValueError(f"sandwich.fbx has {len(parts)} loose parts; expected {len(NAMES) + TOPPING_PARTS - 1}")
    top = None
    for piece, name in zip(pieces, NAMES):
        piece.name = name
        _close(piece)
        if top is not None:
            rise = max(0.0, top - _lowest(piece))
            for v in piece.data.vertices:
                v.co.z += rise
        top = max(v.co.z for v in piece.data.vertices)
    return pieces


def build(out):
    export.reset()
    export.fbx(layers(), os.path.join(out, "Sandwich_broken.fbx"), material=MATERIAL, authored=False)


if __name__ == "__main__":
    build(export.args().out)
