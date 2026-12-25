"""Hand-made parts of the rooms package: burst springs, stuffing, shards, curled cable and dirty bottles."""
import math
import random

import numpy as np
from mathutils import Matrix, Vector

from kit.aged_scan import EDGE_VOXELS, settle, show_sheet
from kit.props import at, lump, paint_face, placed, tube
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import Sheet

SPRING_SLOT = "CorrugatedIron"
STUFFING_SLOT = "Burlap"
CABLE_SLOT = "PerishedRubber"


def spring(mesh, base, rng, radius=0.048, height=0.18, turns=3.5):
    """A burst upholstery spring, leaning as it pushed out of the seat, its loose end bent off."""
    count = int(turns * 12)
    points = [Vector((radius * (1.0 - 0.3 * i / count) * math.cos(math.tau * turns * i / count),
                      radius * (1.0 - 0.3 * i / count) * math.sin(math.tau * turns * i / count),
                      height * i / count)) for i in range(count + 1)]
    points.append(points[-1] + Vector((radius * 1.3, 0.0, radius * 0.8)))
    lean = at(*base, rx=rng.uniform(-28, 28), ry=rng.uniform(-28, 28), rz=rng.uniform(0, 360))
    tube(mesh, [lean @ point for point in points], 0.0055, SPRING_SLOT, sides=4)


def burst_seat(mesh, piece, spots, seed, spread=0.1):
    """Springs and tufts of stuffing breaking out of the top of `piece` at each (x, y)."""
    rng = random.Random(f"burst {seed}")
    for x, y in spots:
        for _ in range(3):
            px, py = x + rng.uniform(-spread, spread), y + rng.uniform(-spread, spread) * 0.7
            spring(mesh, (px, py, piece.height_at(px, py) - 0.04), rng, height=rng.uniform(0.11, 0.19))
        for _ in range(5):
            px, py = x + rng.uniform(-spread, spread) * 1.6, y + rng.uniform(-spread, spread)
            size = (rng.uniform(0.07, 0.17), rng.uniform(0.05, 0.12), rng.uniform(0.03, 0.065))
            lump(mesh, (px, py, piece.height_at(px, py)), size, STUFFING_SLOT, rng, roughness=0.55)


def scraps(mesh, centre, spread, seed, count=9):
    """Tufts of stuffing shed on the floor."""
    rng = random.Random(f"scraps {seed}")
    for _ in range(count):
        x = centre[0] + rng.uniform(-spread[0], spread[0])
        y = centre[1] + rng.uniform(-spread[1], spread[1])
        size = (rng.uniform(0.02, 0.07), rng.uniform(0.02, 0.05), rng.uniform(0.008, 0.02))
        lump(mesh, (x, y, size[2] * 0.4), size, STUFFING_SLOT, rng, roughness=0.6)


def shard(mesh, corners, material, matrix=None, thickness=0.004):
    """A sharp flat piece of glass or crockery from its outline."""
    with placed(mesh, matrix):
        lower = [mesh.bm.verts.new((x, y, 0.0)) for x, y in corners]
        upper = [mesh.bm.verts.new((x, y, thickness)) for x, y in corners]
        paint_face(mesh, upper, material)
        paint_face(mesh, lower[::-1], material)
        for i in range(len(corners)):
            j = (i + 1) % len(corners)
            paint_face(mesh, [lower[i], lower[j], upper[j], upper[i]], material)


def shards(mesh, centre, spread, material, seed, count=8, size=0.06):
    rng = random.Random(f"shards {seed}")
    for _ in range(count):
        length = size * rng.uniform(0.5, 1.4)
        outline = [(-length / 2, -length * rng.uniform(0.1, 0.3)), (length / 2, rng.uniform(-0.1, 0.1) * length),
                   (rng.uniform(-0.2, 0.2) * length, length * rng.uniform(0.2, 0.45))]
        x = centre[0] + rng.uniform(-spread[0], spread[0])
        y = centre[1] + rng.uniform(-spread[1], spread[1])
        shard(mesh, outline, material, at(x, y, 0.001, rz=rng.uniform(0, 360)))


def curled_cable(mesh, start, centre, seed, turns=2.2, radius=0.16):
    """A flex that drops from `start` and lies in loose loops on the floor around `centre`."""
    rng = random.Random(f"cable {seed}")
    steps = int(turns * 16)
    points = [Vector(start)]
    for i in range(steps + 1):
        angle = math.tau * turns * i / steps
        reach = radius * (0.7 + 0.5 * i / steps) + rng.uniform(-0.015, 0.015)
        points.append(Vector((centre[0] + reach * math.cos(angle), centre[1] + reach * math.sin(angle) * 0.75,
                              0.007 + 0.004 * (i % 16 > 11))))
    tube(mesh, points, 0.006, CABLE_SLOT, sides=5)


# ---------------------------------------------------------------- bottles

BOTTLE_SIDES = 18
# (radius, height) from the middle of the base to the lip.
BOTTLES = {
    "wine": ((0.0, 0.012), (0.03, 0.0), (0.038, 0.006), (0.038, 0.19), (0.032, 0.215), (0.015, 0.245),
             (0.013, 0.295), (0.016, 0.3), (0.015, 0.31), (0.009, 0.31), (0.008, 0.285)),
    "beer": ((0.0, 0.008), (0.027, 0.0), (0.032, 0.006), (0.032, 0.13), (0.026, 0.16), (0.013, 0.19),
             (0.012, 0.228), (0.015, 0.232), (0.014, 0.24), (0.008, 0.24), (0.007, 0.22)),
    "flask": ((0.0, 0.006), (0.045, 0.0), (0.052, 0.01), (0.052, 0.13), (0.044, 0.165), (0.022, 0.185),
              (0.021, 0.215), (0.025, 0.22), (0.024, 0.23), (0.016, 0.23), (0.015, 0.2)),
}
# Column of the sheet: (glass colour, label band along the height share, or None).
GLASSES = (((0.13, 0.2, 0.12), (0.2, 0.46)), ((0.22, 0.13, 0.07), (0.18, 0.5)),
           ((0.4, 0.45, 0.4), None), ((0.08, 0.11, 0.09), (0.26, 0.42)))
LABEL = (0.55, 0.48, 0.34)


def bottle(mesh, shape, glass, matrix):
    """A lathed bottle whose UVs take one column of the bottle sheet."""
    slot = register_scan_slot("BottlesStanding")
    profile = BOTTLES[shape]
    top = max(z for _, z in profile)
    rings = [[matrix @ Vector((r * math.cos(math.tau * i / BOTTLE_SIDES), r * math.sin(math.tau * i / BOTTLE_SIDES), z))
              for i in range(BOTTLE_SIDES)] if r > 0.0 else None for r, z in profile]
    verts = [[mesh.bm.verts.new(p) for p in ring] if ring else
             [mesh.bm.verts.new(matrix @ Vector((0.0, 0.0, profile[n][1])))] * BOTTLE_SIDES
             for n, ring in enumerate(rings)]
    for n in range(len(profile) - 1):
        for i in range(BOTTLE_SIDES):
            j = (i + 1) % BOTTLE_SIDES
            corners = [(verts[n][i], i, n), (verts[n][j], i + 1, n), (verts[n + 1][j], i + 1, n + 1),
                       (verts[n + 1][i], i, n + 1)]
            if profile[n][0] == 0.0:
                corners = corners[1:]
            uvs = [((glass + 0.02 + 0.96 * k / BOTTLE_SIDES) / len(GLASSES), 0.01 + 0.98 * profile[m][1] / top)
                   for _, k, m in corners]
            paint_face(mesh, [vert for vert, _, _ in corners], slot, uvs)


def paint_bottle_sheet(obj, slot, size=1024):
    """Opaque dirty glass in four tints with blank, browned labels."""
    albedo = np.zeros((size, size, 3), dtype=np.float32)
    smoothness = np.full((size, size), 0.72, dtype=np.float32)
    rows = np.linspace(0.0, 1.0, size)
    for column, (colour, label) in enumerate(GLASSES):
        across = slice(column * size // len(GLASSES), (column + 1) * size // len(GLASSES))
        albedo[:, across] = colour
        if label:
            band = (rows > label[0]) & (rows < label[1])
            albedo[band, across] = LABEL
            smoothness[band, across] = 0.15
    flat = np.broadcast_to(np.array((0.5, 0.5, 1.0), dtype=np.float32), (size, size, 3)).copy()
    sheet = Sheet(slot, albedo, flat, smoothness, np.zeros((size, size), dtype=np.float32))
    sheet.lay_on(obj, EDGE_VOXELS)
    sheet.mottle(0.02, 3, 0.2)
    settle(sheet, grime=0.7, dust=0.65, damp=0.3, damp_height=0.05)
    sheet.save()
    show_sheet(slot)


def standing(x, y, turn=0.0):
    return at(x, y, 0.0, rz=turn)


def lying(x, y, turn, radius=0.038):
    """On its side, neck towards `turn` degrees."""
    return Matrix.Translation((x, y, radius)) @ at(rz=turn) @ at(ry=90.0) @ at(z=-0.12)
