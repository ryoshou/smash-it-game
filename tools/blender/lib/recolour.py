"""An AI mesh's texture → atlas cells (bonus sets spec, prop pipeline): weld, decimate, colour each face from its
texture as the nearest atlas cell, smooth stray faces, re-UV into the cells. The same steps the cat build runs
(cat/build_rigged.py keeps its own copy; the cats' look is another branch's work)."""
import bmesh
import bpy
import numpy as np

from lib import atlas, colors, palette, shapes

WELD_DISTANCE = 1e-5  # metres
SMOOTH_PASSES = 2


def weld(mesh):
    """Merges the vertices glTF splits at UV/normal seams."""
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=WELD_DISTANCE)
    bm.to_mesh(mesh.data)
    bm.free()


def decimate(mesh, budget):
    """Collapses to at most `budget` triangles (a little under, the decimator rounds)."""
    tris = shapes.triangles(mesh)
    if tris <= budget:
        return
    modifier = mesh.modifiers.new("Decimate", 'DECIMATE')
    modifier.ratio = 0.95 * budget / tris
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def texture(mesh):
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
    raise ValueError(f"{mesh.name} has no base-colour texture to sample")


class Sampler:
    """Nearest atlas cell for a UV on a texture; pixels read once through numpy."""

    def __init__(self, image, exclude=()):
        self.width, self.height = image.size
        self.pixels = np.empty(self.width * self.height * 4, dtype=np.float32)
        image.pixels.foreach_get(self.pixels)
        atlas_image = bpy.data.images.load(palette.ATLAS_PATH)
        self.palette = colors.atlas_palette(atlas_image, exclude=exclude)
        bpy.data.images.remove(atlas_image)

    def cell(self, u, v):
        x = min(max(int((u % 1.0) * self.width), 0), self.width - 1)
        y = min(max(int((v % 1.0) * self.height), 0), self.height - 1)
        i = (y * self.width + x) * 4
        return colors.nearest_cell(tuple(float(c) for c in self.pixels[i:i + 3]), self.palette)


def sample_cells(mesh, exclude=()):
    """{face index: atlas cell} from the texture under each face's UV centre."""
    sampler = Sampler(texture(mesh), exclude)
    uv = mesh.data.uv_layers.active.data
    cells = {}
    for poly in mesh.data.polygons:
        u = sum(uv[li].uv.x for li in poly.loop_indices) / poly.loop_total
        v = sum(uv[li].uv.y for li in poly.loop_indices) / poly.loop_total
        cells[poly.index] = sampler.cell(u, v)
    return cells


def neighbours(mesh):
    faces_by_edge = {}
    for poly in mesh.data.polygons:
        for key in poly.edge_keys:
            faces_by_edge.setdefault(key, []).append(poly.index)
    return {poly.index: [f for key in poly.edge_keys for f in faces_by_edge[key] if f != poly.index]
            for poly in mesh.data.polygons}


def smooth_cells(mesh, cells, passes=SMOOTH_PASSES):
    """Returns a copy of cells where a face takes the cell held by more than half of its edge neighbours."""
    around_of = neighbours(mesh)
    result = dict(cells)
    for _ in range(passes):
        current = dict(result)
        for face, around in around_of.items():
            others = [current[f] for f in around if current[f] != current[face]]
            if not others:
                continue
            best = max(set(others), key=others.count)
            if others.count(best) * 2 > len(around):
                result[face] = best
    return result


def repaint(mesh, cells):
    """Re-UVs every face into its cell and swaps the materials for nothing (export assigns the atlas)."""
    zs = [v.co.z for v in mesh.data.vertices]
    height_range = (min(zs), max(zs))
    for cell in set(cells.values()):
        atlas.paint(mesh, cell, height_range=height_range, face_filter=lambda p, c=cell: cells[p.index] == c)
    mesh.data.materials.clear()
