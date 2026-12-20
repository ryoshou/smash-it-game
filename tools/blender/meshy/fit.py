"""Fits the Meshy yarn ball and slingshot (owner's Meshy Pro plan, 2026-12-13) to the game and writes
Generated/YarnBall.fbx + .png and Generated/Slingshot.fbx + .png. Prompts and task ids: tools/blender/meshy/PROMPT.md.

- Ball: centred on its origin, 0.18 m across (2 x ShotTuning.ballRadius).
- Slingshot: the red cord tie on each arm lands just under the band anchors the game has always used (x = +/-0.13,
  0.192 up, z 0), so bands and pouch stay where they are; empties BandAnchorL/R mark them.
Each keeps Meshy's own painted texture (scaled to TEXTURE_SIZE) on a material named after the model.
"""
import argparse
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

SOURCES = os.path.join("download-assets", "ai", "props", "2026-12-13")
BALL_DIAMETER = 0.18
ANCHOR_HALF_WIDTH = 0.13
ANCHOR_HEIGHT = 0.192
# The ties sit this far under the anchors: from the camera above, a cord leaving an arm at its tie's centre shows below
# the tie, so lowering the frame makes the cords come out of the ties.
TIE_DROP = 0.015
TEXTURE_SIZE = 1024
MIN_TIE_POINTS = 2
# Trimmed so the scene stays inside the Kitchen's 60,000-triangle room budget (SceneBudgetTests).
BALL_TRIANGLES = 2000
SLINGSHOT_TRIANGLES = 3600
WELD_DISTANCE = 1e-6  # glTF seam copies sit exactly on top of each other


def is_tie_red(colours: np.ndarray) -> np.ndarray:
    """Which colours are the slingshot's red cord ties (not the orange wood or the cream grip)."""
    r, g, b = colours[:, 0], colours[:, 1], colours[:, 2]
    return (r > 0.5) & (g < 0.3) & (b < 0.3) & (r > 2.2 * g)


def tie_centres(points: np.ndarray, colours: np.ndarray) -> tuple:
    """Centres of the red ties left (x < 0) and right (x > 0) of the handle."""
    red = is_tie_red(colours)
    sides = []
    for mask in (red & (points[:, 0] < 0), red & (points[:, 0] > 0)):
        if mask.sum() < MIN_TIE_POINTS:
            raise ValueError(f"expected a red tie on each arm, found {int(mask.sum())} red points on one side")
        sides.append(points[mask].mean(axis=0))
    return sides[0], sides[1]


def slingshot_fit(left: np.ndarray, right: np.ndarray) -> tuple:
    """Uniform scale and offset (new = scale * p + offset) putting the tie centres TIE_DROP under the band anchors."""
    scale = 2 * ANCHOR_HALF_WIDTH / float(np.linalg.norm(right - left))
    mid = (left + right) / 2
    return scale, np.array([0.0, 0.0, ANCHOR_HEIGHT - TIE_DROP]) - scale * mid


def ball_fit(lo: np.ndarray, hi: np.ndarray) -> tuple:
    """Uniform scale and offset centring the bounds on the origin, widest side BALL_DIAMETER."""
    scale = BALL_DIAMETER / float(np.max(hi - lo))
    return scale, -scale * (lo + hi) / 2


# ---- Blender side -------------------------------------------------------------------------------------------------

def _import_mesh(glb: str):
    import bpy
    if not os.path.isfile(glb):
        raise FileNotFoundError(f"{glb} missing (Meshy sources are git-ignored: see tools/blender/meshy/PROMPT.md)")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=glb)
    meshes = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    if not meshes:
        raise ValueError(f"{glb}: no mesh")
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    mesh = bpy.context.view_layer.objects.active
    mesh.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in bpy.data.objects if o not in before and o is not mesh]:
        bpy.data.objects.remove(o)
    return mesh


def _base_colour(mesh):
    for material in mesh.data.materials:
        if material and material.node_tree:
            for link in material.node_tree.links:
                if link.to_socket.name == "Base Color" and link.from_node.type == 'TEX_IMAGE':
                    return link.from_node.image
    raise ValueError(f"{mesh.name}: no base-colour texture")


def _vertices(mesh) -> np.ndarray:
    co = np.empty(len(mesh.data.vertices) * 3, dtype=np.float32)
    mesh.data.vertices.foreach_get("co", co)
    return co.reshape(-1, 3)


def _vertex_colours(mesh, image) -> np.ndarray:
    """Each vertex's texture colour, read at one of its UV corners."""
    w, h = image.size
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)
    loops = mesh.data.loops
    vertex_of = np.empty(len(loops), dtype=np.int64)
    loops.foreach_get("vertex_index", vertex_of)
    uv = np.empty(len(loops) * 2, dtype=np.float32)
    mesh.data.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2) % 1.0
    colours = np.zeros((len(mesh.data.vertices), 3), dtype=np.float32)
    colours[vertex_of] = pixels[(uv[:, 1] * (h - 1)).astype(int), (uv[:, 0] * (w - 1)).astype(int), :3]
    return colours


def _place(mesh, scale: float, offset: np.ndarray) -> None:
    from mathutils import Matrix, Vector
    mesh.data.transform(Matrix.Translation(Vector(offset)) @ Matrix.Scale(scale, 4))


def triangles(mesh) -> int:
    return sum(len(p.vertices) - 2 for p in mesh.data.polygons)


def open_edges(mesh) -> int:
    """Edges with one face: holes, or vertices split along a texture seam."""
    import bmesh
    shape = bmesh.new()
    shape.from_mesh(mesh.data)
    count = sum(1 for e in shape.edges if e.is_boundary)
    shape.free()
    return count


def trim(mesh, target: int) -> None:
    """Welds the vertices glTF split along texture seams (UVs live on face corners, so they survive), then
    collapse-decimates to about `target` triangles. Unwelded seams tear open when decimated, leaving holes."""
    import bmesh
    import bpy
    shape = bmesh.new()
    shape.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(shape, verts=shape.verts, dist=WELD_DISTANCE)
    shape.to_mesh(mesh.data)
    shape.free()
    count = triangles(mesh)
    if count > target:
        modifier = mesh.modifiers.new("Trim", 'DECIMATE')
        modifier.ratio = target / count
        bpy.context.view_layer.objects.active = mesh
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    print(f"wrote {mesh.name}: {count} -> {triangles(mesh)} triangles, {open_edges(mesh)} open edges")


def _write_texture(image, path: str, size: int = TEXTURE_SIZE) -> None:
    import bpy
    copy = image.copy()
    copy.scale(size, size)
    copy.filepath_raw = path
    copy.file_format = 'PNG'
    copy.save()
    bpy.data.images.remove(copy)
    print(f"wrote {path}")


def build_ball(src: str, out: str) -> None:
    from lib import export
    export.reset()
    mesh = _import_mesh(os.path.join(src, "yarn", "model.glb"))
    points = _vertices(mesh)
    _place(mesh, *ball_fit(points.min(axis=0), points.max(axis=0)))
    mesh.name = "YarnBall"
    _write_texture(_base_colour(mesh), os.path.join(out, "YarnBall.png"))
    trim(mesh, BALL_TRIANGLES)
    export.fbx([mesh], os.path.join(out, "YarnBall.fbx"), material="YarnBall")


def build_slingshot(src: str, out: str) -> None:
    import bpy
    from lib import export
    export.reset()
    mesh = _import_mesh(os.path.join(src, "slingshot", "model.glb"))
    image = _base_colour(mesh)
    left, right = tie_centres(_vertices(mesh), _vertex_colours(mesh, image))
    _place(mesh, *slingshot_fit(left, right))
    mesh.name = "Slingshot"
    for side, x in (("L", -ANCHOR_HALF_WIDTH), ("R", ANCHOR_HALF_WIDTH)):
        anchor = bpy.data.objects.new("BandAnchor" + side, None)
        bpy.context.scene.collection.objects.link(anchor)
        anchor.location = (x, 0, ANCHOR_HEIGHT)
        anchor.parent = mesh
    _write_texture(image, os.path.join(out, "Slingshot.png"))
    trim(mesh, SLINGSHOT_TRIANGLES)
    export.fbx([mesh], os.path.join(out, "Slingshot.fbx"), material="Slingshot")


def main() -> None:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    parser.add_argument("--src", default=SOURCES)
    args = parser.parse_args(argv)
    os.makedirs(args.out, exist_ok=True)
    build_ball(args.src, args.out)
    build_slingshot(args.src, args.out)


if __name__ == "__main__":
    main()
