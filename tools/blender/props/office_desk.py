"""The play desk looks: a 2.0 x 1.5 top whose surface is at 1.0 m (matches the M1 desk collider), four chunky legs.

One look per room (spec §6.1: each room has its own desk style); the shape and the top height never change, so play
is the same on every desk. Library adds an inlay panel flush on the top; the Den adds an edge band under its lip.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

from lib import atlas, export, shapes  # noqa: E402
from lib.palette import CELLS  # noqa: E402

TOP = (2.0, 1.5, 0.08)
SURFACE_Z = 1.0
LEG = 0.07
LEG_INSET = 0.08
INLAY_INSET = 0.18
INLAY_T = 0.004
BAND_H = 0.035
BAND_OUT = 0.004
CLOTH_T = 0.004  # a tablecloth's thickness; the top drops by this much so the cloth's top is the play surface
CLOTH_DROP = 0.12  # how far it hangs over the edges
CLOTH_SQUARE = 0.25  # the check's square
CLOTH_OUT = 0.006  # the drape's gap from the top's edge

# name: (top cell, leg cell, inlay cell or None, edge band cell or None[, (check cell, check cell) for a tablecloth])
STYLES = {
    "OfficeDesk": ("tan", "terracotta", None, None),
    "CafeDesk": ("butter", "cream", None, None),
    "LibraryDesk": ("brown", "brown", "pine", None),
    "DenDesk": ("charcoal", "gray_dark", None, "periwinkle"),
    "KitchenDesk": ("tan", "white", None, None),  # farmhouse table: oak top, painted legs
    "GardenDesk": ("white", "sage", None, None),  # a garden table: white top, green legs
    "GameNightDesk": ("tan", "charcoal", "grass", None),  # a game table: green felt inlay
    "HauntedDesk": ("charcoal", "charcoal", None, "orange"),  # dark wood, an orange band
    "DinerDesk": ("white", "silver", None, "red"),  # a diner counter: white top, chrome legs, red band
    "BakeryDesk": ("cream", "tan", None, "pink"),  # a pastry table with a pink band
    "ToyDesk": ("yellow", "blue", None, "red"),  # a kids' play table
    "MarketDesk": ("tan", "brown", None, "red"),  # a market stall table
    "PartyDesk": ("white", "white", None, None, ("red", "white")),  # Birthday Bash: a red-and-white check tablecloth
}


def desk(name, top_cell, leg_cell, inlay_cell, band_cell, cloth=None):
    top = shapes.rounded_box("Top", TOP, bevel=0.02, segments=2)
    top.location.z = SURFACE_Z - TOP[2] - (CLOTH_T if cloth else 0.0)
    atlas.paint(top, CELLS[top_cell])
    parts = [top]
    leg_h = SURFACE_Z - TOP[2]
    for sx in (-1, 1):
        for sy in (-1, 1):
            leg = shapes.rounded_box("Leg", (LEG, LEG, leg_h), bevel=0.012, segments=1)
            leg.location = (sx * (TOP[0] / 2 - LEG_INSET), sy * (TOP[1] / 2 - LEG_INSET), 0)
            atlas.paint(leg, CELLS[leg_cell])
            parts.append(leg)
    if inlay_cell:
        size = (TOP[0] - 2 * INLAY_INSET, TOP[1] - 2 * INLAY_INSET, INLAY_T)
        inlay = shapes.rounded_box("Inlay", size, bevel=0.0015, segments=1)
        inlay.location.z = SURFACE_Z - INLAY_T / 2
        atlas.paint(inlay, CELLS[inlay_cell])
        parts.append(inlay)
    if band_cell:
        size = (TOP[0] + 2 * BAND_OUT, TOP[1] + 2 * BAND_OUT, BAND_H)
        band = shapes.rounded_box("Band", size, bevel=0.008, segments=1)
        band.location.z = SURFACE_Z - TOP[2] - 0.005
        atlas.paint(band, CELLS[band_cell])
        parts.append(band)
    if cloth:
        parts += _cloth(cloth)
    return shapes.join(name, parts)


def _square(name, size, location, cell):
    obj = shapes.rounded_box(name, size, bevel=0.0, segments=1)
    obj.location = location
    atlas.paint(obj, CELLS[cell])
    return obj


def _cloth(cells):
    """A check cloth: squares over the top (its upper face at the play surface) and a checked drape on all four sides."""
    width, depth = TOP[0] + 2 * CLOTH_OUT, TOP[1] + 2 * CLOTH_OUT
    cols, rows = round(width / CLOTH_SQUARE), round(depth / CLOTH_SQUARE)
    sx, sy = width / cols, depth / rows
    parts = []
    for i in range(cols):
        for j in range(rows):
            x, y = -width / 2 + (i + 0.5) * sx, -depth / 2 + (j + 0.5) * sy
            parts.append(_square("Cloth", (sx, sy, CLOTH_T), (x, y, SURFACE_Z - CLOTH_T), cells[(i + j) % 2]))
    drop_z = SURFACE_Z - CLOTH_DROP
    for side in (-1, 1):
        for i in range(cols):
            x = -width / 2 + (i + 0.5) * sx
            parts.append(_square("Drape", (sx, CLOTH_T, CLOTH_DROP), (x, side * depth / 2, drop_z), cells[i % 2]))
        for j in range(rows):
            y = -depth / 2 + (j + 0.5) * sy
            parts.append(_square("Drape", (CLOTH_T, sy, CLOTH_DROP), (side * width / 2, y, drop_z), cells[j % 2]))
    return parts


def build(out):
    for name, cells in STYLES.items():
        export.reset()
        export.fbx([desk(name, *cells)], os.path.join(out, f"{name}.fbx"))


if __name__ == "__main__":
    build(export.args().out)
