"""Paints a cat's eyes shut: the "eyes closed" copy of a Meshy texture, swapped in by Unity to blink.

Meshy paints the eyes into the texture, so a blink is a second texture. The eyes are found in a flat
front view of the head (a dark patch holding a white shine spot, of eye size); each is covered by the
fur just above it, pulled down like a lid, with a dark lash curve across. Only the eyes' texels change.
"""
from collections import deque
from dataclasses import dataclass

import numpy as np

FRONT_RES = 0.001          # metres per front-view pixel: a Meshy cat is 1 m tall, an eye about 100 px wide
DARK = 0.3                 # luminance under which a pixel can be an eye
SHINE = 0.85               # luminance of the white shine spot inside an eye
MIN_EYE = 0.0005           # an eye's share of the front view: bigger than the mouth line ...
MAX_EYE = 0.08             # ... and smaller than a dark fur patch
RIM_PIXELS = 20            # the lid also covers the eye's outline and the steep sides of its bulge
SOFTEN_PASSES = 6          # blurs inside the lid, so the fill shows no streaks
LASH = (0.12, 0.07, 0.06)  # the dark brown of the painted mouth line
DEPTH_TOL = 0.01           # metres: a texel this close to the front surface is the one seen from the front
LUMA = np.array([0.299, 0.587, 0.114], dtype=np.float32)


@dataclass(frozen=True)
class FrontView:
    colors: np.ndarray  # (rows, cols, 3), row 0 at top_z
    depth: np.ndarray   # (rows, cols) y of the surface seen from the front, inf where there is none
    x0: float
    top_z: float
    res: float


def grow(mask: np.ndarray, pixels: int) -> np.ndarray:
    """mask grown by pixels in every direction (8-neighbour)."""
    out = mask.copy()
    for _ in range(pixels):
        step = out.copy()
        step[1:] |= out[:-1]
        step[:-1] |= out[1:]
        step[:, 1:] |= out[:, :-1]
        step[:, :-1] |= out[:, 1:]
        step[1:, 1:] |= out[:-1, :-1]
        step[:-1, :-1] |= out[1:, 1:]
        step[1:, :-1] |= out[:-1, 1:]
        step[:-1, 1:] |= out[1:, :-1]
        out = step
    return out


def _components(mask):
    """Lists of (row, col) pixels of each 4-connected component of mask."""
    seen = np.zeros_like(mask)
    rows, cols = mask.shape
    found = []
    for start in zip(*np.nonzero(mask)):
        if seen[start]:
            continue
        seen[start] = True
        queue, pixels = deque([start]), []
        while queue:
            r, c = queue.popleft()
            pixels.append((r, c))
            for nr, nc in ((r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1)):
                if 0 <= nr < rows and 0 <= nc < cols and mask[nr, nc] and not seen[nr, nc]:
                    seen[nr, nc] = True
                    queue.append((nr, nc))
        found.append(np.array(pixels))
    return found


def _filled(shape, pixels):
    """The component with its holes filled, and the holes alone."""
    r0, c0 = pixels.min(0)
    r1, c1 = pixels.max(0) + 1
    box = np.zeros((r1 - r0 + 2, c1 - c0 + 2), dtype=bool)  # a free border so the outside is one piece
    box[pixels[:, 0] - r0 + 1, pixels[:, 1] - c0 + 1] = True
    outside = np.zeros_like(box)
    outside[0, :] = outside[-1, :] = outside[:, 0] = outside[:, -1] = True
    queue = deque(zip(*np.nonzero(outside)))
    while queue:
        r, c = queue.popleft()
        for nr, nc in ((r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1)):
            if 0 <= nr < box.shape[0] and 0 <= nc < box.shape[1] and not box[nr, nc] and not outside[nr, nc]:
                outside[nr, nc] = True
                queue.append((nr, nc))
    filled, holes = np.zeros(shape, dtype=bool), np.zeros(shape, dtype=bool)
    filled[r0:r1, c0:c1] = ~outside[1:-1, 1:-1]
    holes[r0:r1, c0:c1] = ~outside[1:-1, 1:-1] & ~box[1:-1, 1:-1]
    return filled, holes


def find_eyes(colors: np.ndarray, centre_col: float = None) -> list:
    """The two eyes of a front view, as filled masks, left first.

    An eye that touches a dark fur patch merges into it; Meshy's cats are left-right symmetric,
    so then the other eye is mirrored across centre_col (the face's middle, default the view's).
    """
    luma = colors[..., :3] @ LUMA
    candidates = []
    for pixels in _components(luma < DARK):
        filled, holes = _filled(luma.shape, pixels)
        share = filled.sum() / luma.size
        if MIN_EYE <= share <= MAX_EYE and (luma[holes] > SHINE).any():
            candidates.append(filled)
    if len(candidates) == 1:
        mirrored = _mirror(candidates[0], luma.shape[1] / 2 if centre_col is None else centre_col)
        if mirrored is not None and _looks_like_eye(mirrored, luma) and not (mirrored & candidates[0]).any():
            candidates.append(mirrored)
    if len(candidates) < 2:
        raise ValueError(f"found {len(candidates)} eyes in the front view, expected 2 "
                         "(a dark patch of eye size with a white shine spot inside)")
    eyes = sorted(candidates, key=lambda m: m.sum(), reverse=True)[:2]
    return sorted(eyes, key=lambda m: np.nonzero(m)[1].mean())


def _mirror(mask, centre_col):
    rows, cols = np.nonzero(mask)
    cols = np.round(2 * centre_col - 1 - cols).astype(int)
    if cols.min() < 0 or cols.max() >= mask.shape[1]:
        return None
    out = np.zeros_like(mask)
    out[rows, cols] = True
    return out


MIRROR_DARK = 0.6  # share of a mirrored eye that must be dark: there is an eye there, not fur


def _looks_like_eye(mask, luma):
    return (luma[mask] < DARK).mean() >= MIRROR_DARK and (luma[mask] > SHINE).any()


def close_eyes(colors: np.ndarray, eyes: list) -> np.ndarray:
    """The front view with each eye covered by a lid of the fur above it and a lash curve across."""
    closed = colors.copy()
    for eye in eyes:
        lid = grow(eye, RIM_PIXELS)
        rows, cols = np.nonzero(eye)
        cy, cx = rows.mean(), cols.mean()
        half_w = max(1.0, (cols.max() - cols.min()) / 2)
        half_h = max(1.0, (rows.max() - rows.min()) / 2)
        closed[..., :3] = _fill_from_edges(closed[..., :3], lid)
        for c in np.unique(np.nonzero(lid)[1]):
            column = np.nonzero(lid[:, c])[0]
            u = (c - cx) / half_w
            if abs(u) > 1:
                continue
            line = cy + 0.2 * half_h - 0.3 * half_h * u * u  # lowest in the middle: a relaxed, closed eye
            thick = max(1.5, 0.08 * half_h)
            mix = np.clip(1.5 - np.abs(column - line) / thick, 0, 1)[:, None]
            closed[column, c, :3] = closed[column, c, :3] * (1 - mix) + np.array(LASH) * mix
    return closed


def _fill_from_edges(colors, hole):
    """colors with the hole filled inward from the fur around it, ring by ring, then softened.

    The lid takes whatever surrounds the eye: fur above, cheek below, a patch on one side.
    """
    out = colors.copy()
    known = ~hole
    shifts = [(dr, dc) for dr in (-1, 0, 1) for dc in (-1, 0, 1) if dr or dc]
    while not known.all():
        total = np.zeros_like(out)
        count = np.zeros(out.shape[:2], dtype=np.float32)
        for dr, dc in shifts:
            shifted_known = np.roll(known, (dr, dc), axis=(0, 1))
            total += np.roll(out, (dr, dc), axis=(0, 1)) * shifted_known[..., None]
            count += shifted_known
        ring = ~known & (count > 0)
        if not ring.any():
            break
        out[ring] = total[ring] / count[ring][:, None]
        known = known | ring
    for _ in range(SOFTEN_PASSES):
        blurred = sum(np.roll(out, (dr, dc), axis=(0, 1)) for dr, dc in shifts + [(0, 0)]) / 9
        out[hole] = blurred[hole]
    return out


def _triangle_cover(points, width, height):
    """Pixel rows, cols and barycentric weights of the pixel centres inside a 2-D triangle (x, y) in pixels."""
    x, y = points[:, 0], points[:, 1]
    c0, c1 = int(max(0, np.floor(x.min()))), int(min(width - 1, np.ceil(x.max())))
    r0, r1 = int(max(0, np.floor(y.min()))), int(min(height - 1, np.ceil(y.max())))
    if c1 < c0 or r1 < r0:
        return None
    cs, rs = np.meshgrid(np.arange(c0, c1 + 1), np.arange(r0, r1 + 1))
    px, py = cs + 0.5, rs + 0.5
    d = (y[1] - y[2]) * (x[0] - x[2]) + (x[2] - x[1]) * (y[0] - y[2])
    if abs(d) < 1e-12:
        return None
    w0 = ((y[1] - y[2]) * (px - x[2]) + (x[2] - x[1]) * (py - y[2])) / d
    w1 = ((y[2] - y[0]) * (px - x[2]) + (x[0] - x[2]) * (py - y[2])) / d
    w2 = 1 - w0 - w1
    inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
    if not inside.any():
        return None
    return rs[inside], cs[inside], np.stack([w0[inside], w1[inside], w2[inside]], axis=1)


def _triangles(mesh):
    """World positions (n, 3, 3) and UVs (n, 3, 2) of the mesh's triangles."""
    data = mesh.data
    data.calc_loop_triangles()
    world = np.asarray(mesh.matrix_world)
    co = np.array([v.co for v in data.vertices], dtype=np.float64)
    co = co @ world[:3, :3].T + world[:3, 3]
    uv = data.uv_layers.active.data
    tris = data.loop_triangles
    positions = np.array([co[list(t.vertices)] for t in tris])
    uvs = np.array([[uv[i].uv for i in t.loops] for t in tris])
    return positions, uvs


def front_view(mesh, pixels: np.ndarray, bottom_z: float, res: float = FRONT_RES) -> FrontView:
    """What the texture shows of the mesh above bottom_z, seen flat from the front (-Y)."""
    positions, uvs = _triangles(mesh)
    keep = positions[:, :, 2].max(axis=1) > bottom_z
    positions, uvs = positions[keep], uvs[keep]
    x0, x1 = positions[:, :, 0].min(), positions[:, :, 0].max()
    top_z = positions[:, :, 2].max()
    width, height = int((x1 - x0) / res) + 1, int((top_z - bottom_z) / res) + 1
    depth = np.full((height, width), np.inf)
    colors = np.zeros((height, width, 3), dtype=np.float32)
    tex_h, tex_w = pixels.shape[:2]
    for p, t in zip(positions, uvs):
        flat = np.stack([(p[:, 0] - x0) / res, (top_z - p[:, 2]) / res], axis=1)
        cover = _triangle_cover(flat, width, height)
        if cover is None:
            continue
        rs, cs, w = cover
        y = w @ p[:, 1]
        nearer = y < depth[rs, cs]
        rs, cs, w, y = rs[nearer], cs[nearer], w[nearer], y[nearer]
        uv = w @ t
        tr = np.clip((uv[:, 1] * tex_h).astype(int), 0, tex_h - 1)
        tc = np.clip((uv[:, 0] * tex_w).astype(int), 0, tex_w - 1)
        depth[rs, cs] = y
        colors[rs, cs] = pixels[tr, tc, :3]
    return FrontView(colors, depth, x0, top_z, res)


def bounds(front: FrontView, mask: np.ndarray) -> tuple:
    """World (x_lo, x_hi, z_lo, z_hi) of the front-view pixels set in mask."""
    rows, cols = np.nonzero(mask)
    return (front.x0 + cols.min() * front.res, front.x0 + (cols.max() + 1) * front.res,
            front.top_z - (rows.max() + 1) * front.res, front.top_z - rows.min() * front.res)


def closed_texture(mesh, pixels: np.ndarray, bottom_z: float) -> np.ndarray:
    """A copy of pixels (rows bottom-up, RGBA) with the eyes the front view finds above bottom_z painted shut."""
    front = front_view(mesh, pixels, bottom_z)
    eyes = find_eyes(front.colors, centre_col=-front.x0 / front.res)  # world x = 0 is the face's middle
    closed = close_eyes(front.colors, eyes)
    lids = grow(eyes[0] | eyes[1], RIM_PIXELS)
    out = pixels.copy()
    tex_h, tex_w = pixels.shape[:2]
    x_lo, x_hi, z_lo, z_hi = bounds(front, lids)
    positions, uvs = _triangles(mesh)
    for p, t in zip(positions, uvs):
        if p[:, 0].max() < x_lo or p[:, 0].min() > x_hi or p[:, 2].max() < z_lo or p[:, 2].min() > z_hi:
            continue
        cover = _triangle_cover(t * [tex_w, tex_h], tex_w, tex_h)
        if cover is None:
            continue
        tr, tc, w = cover
        world = w @ p
        fr = ((front.top_z - world[:, 2]) / front.res).astype(int)
        fc = ((world[:, 0] - front.x0) / front.res).astype(int)
        ok = (fr >= 0) & (fr < lids.shape[0]) & (fc >= 0) & (fc < lids.shape[1])
        tr, tc, fr, fc, world = tr[ok], tc[ok], fr[ok], fc[ok], world[ok]
        seen = lids[fr, fc] & (np.abs(world[:, 1] - front.depth[fr, fc]) < DEPTH_TOL)
        out[tr[seen], tc[seen], :3] = closed[fr[seen], fc[seen]]
    return out
