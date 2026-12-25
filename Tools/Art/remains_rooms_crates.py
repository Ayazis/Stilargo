"""Slatted wooden crates and limp cardboard boxes: built board by board, so the gaps, battens and flaps tell from
far off what they are. A scanned box under a century of grey reads as a block of stone."""
import math
import random

from mathutils import Vector, noise

from kit.props import at, box, new_mesh, paint_face, plank
from remains_rooms_sheets import plain_sheet

BOARD = 0.016
POST = 0.035


def crate_wood():
    return plain_sheet("CrateWood", (0.27, 0.21, 0.135), 0.12, texture_set="grey_boards", dirt_share=0.4)


def _dark_wood():
    return plain_sheet("CrateBatten", (0.17, 0.12, 0.07), 0.12, texture_set="grey_boards", dirt_share=0.4)


def _slat_heights(height, rows):
    gap = 0.028
    tall = (height - gap * (rows - 1)) / rows
    return [(row * (tall + gap) + tall / 2, tall) for row in range(rows)]


def _side(mesh, length, height, rows, place, rng, broken):
    """Slats, two end battens and a brace on one upright side; local X runs along it, -Y looks out."""
    wood, batten = crate_wood(), _dark_wood()
    for row, (z, tall) in enumerate(_slat_heights(height, rows)):
        if row in broken:
            stub = length * rng.uniform(0.2, 0.35)
            plank(mesh, (stub, tall, BOARD), wood, place @ at(-length / 2 + stub / 2, 0.0, z, rx=90.0), rng,
                  splinter=0.05)
            continue
        plank(mesh, (length, tall, BOARD), wood, place @ at(0.0, 0.0, z, rx=90.0), rng, warp=0.004)
    for x in (-length / 2 + POST, length / 2 - POST):
        box(mesh, (POST, BOARD, height), batten, place @ at(x, -BOARD, height / 2))


def slatted_crate(mesh, size, place, rng, rows=3, lid=True, broken=()):
    """A crate of `size` standing on `place`; `broken` lists (side, row) slats snapped off."""
    width, depth, height = size
    for side, (length, offset, turn) in enumerate(((width, depth / 2, 0.0), (depth, width / 2, 90.0),
                                                   (width, depth / 2, 180.0), (depth, width / 2, 270.0))):
        wall = place @ at(rz=turn) @ at(0.0, -offset, 0.0)
        _side(mesh, length, height, rows, wall, rng, {row for wanted, row in broken if wanted == side})
    for x in (-width / 2 + 0.01, width / 2 - 0.01):
        for y in (-depth / 2 + 0.01, depth / 2 - 0.01):
            box(mesh, (POST, POST, height), _dark_wood(), place @ at(x, y, height / 2))
    _deck(mesh, (width, depth), place @ at(z=0.012), rng)
    if lid:
        _deck(mesh, (width + 0.02, depth + 0.02), place @ at(z=height + BOARD / 2), rng)
        for x in (-width * 0.32, width * 0.32):
            box(mesh, (POST * 1.4, depth + 0.03, BOARD), _dark_wood(), place @ at(x, 0.0, height + BOARD * 1.5))


def _deck(mesh, size, place, rng, boards=4):
    width, depth = size
    across = depth / boards
    for n in range(boards):
        plank(mesh, (width, across - 0.012, BOARD), crate_wood(),
              place @ at(rng.uniform(-0.006, 0.006), -depth / 2 + across * (n + 0.5), 0.0), rng, warp=0.003)


def loose_boards(mesh, places, rng):
    for x, y, turn, length in places:
        plank(mesh, (length, 0.075, BOARD), crate_wood(), at(x, y, 0.012, rz=turn), rng, warp=0.008, splinter=0.07)


# ---------------------------------------------------------------- cardboard

def _cardboard():
    return plain_sheet("Cardboard", (0.36, 0.28, 0.17), 0.06, dirt=(0.20, 0.15, 0.09), dirt_share=0.35)


def _panel(mesh, size, place, seed, wilt):
    """One thin limp panel standing in the XZ plane of `place`, its lower edge on the X axis."""
    width, height = size
    offset = Vector((seed * 1.7, seed * 0.9, 0.0))

    def point(u, v):
        x, z = (u - 0.5) * width, v * height
        buckle = noise.noise(Vector((u * 3.0, v * 3.0, 0.0)) + offset) * 0.022 * math.sin(u * math.pi)
        bow = math.sin(u * math.pi) * math.sin(min(v, 1.0) * math.pi * 0.7) * wilt
        return place @ Vector((x, buckle - bow, z - wilt * 0.6 * v * v * math.sin(u * math.pi)))

    _leaf(mesh, size, point, (10, 8))


def _leaf(mesh, size, point, cells):
    """A two-sided leaf of card with square edges; `point(u, v)` places it."""
    across, up = cells
    slot = _cardboard()
    for side in (1.0, -1.0):
        verts = [[mesh.bm.verts.new(point(i / across, j / up) + Vector((0.0, 0.0, 0.0015 * side)))
                  for i in range(across + 1)] for j in range(up + 1)]
        for j in range(up):
            for i in range(across):
                corners = [verts[j][i], verts[j][i + 1], verts[j + 1][i + 1], verts[j + 1][i]]
                uvs = [(size[0] * u / across, size[1] * v / up)
                       for u, v in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
                if side < 0.0:
                    corners, uvs = corners[::-1], uvs[::-1]
                paint_face(mesh, corners, slot, uvs)


def cardboard_box(mesh, size, place, seed, wilt=0.03, flaps=(105.0, -35.0, 80.0, 25.0)):
    """A box with its top flaps standing open; a flap angle is degrees out from upright."""
    width, depth, height = size
    for side, (length, offset, turn) in enumerate(((width, depth / 2, 0.0), (depth, width / 2, 90.0),
                                                   (width, depth / 2, 180.0), (depth, width / 2, 270.0))):
        wall = place @ at(rz=turn) @ at(0.0, -offset, 0.0)
        _panel(mesh, (length, height), wall, seed + side, wilt)
        flap = wall @ at(z=height - wilt * 0.4) @ at(rx=flaps[side])
        _panel(mesh, (length * 0.92, min(width, depth) * 0.42), flap, seed + side + 7, wilt * 0.5)
    floor = (width * 0.96, depth * 0.96)
    _leaf(mesh, floor, lambda u, v: place @ Vector(((u - 0.5) * floor[0], (v - 0.5) * floor[1], 0.014)), (4, 4))


def boxes_soggy():
    mesh = new_mesh()
    cardboard_box(mesh, (0.46, 0.34, 0.3), at(-0.3, 0.1, 0.0, rz=12.0), 3, 0.012)
    cardboard_box(mesh, (0.5, 0.38, 0.19), at(0.3, 0.06, 0.0, rz=-24.0), 11, 0.035, (125.0, 100.0, 45.0, 115.0))
    cardboard_box(mesh, (0.34, 0.26, 0.24), at(-0.02, -0.34, 0.135, rx=93.0, rz=38.0), 19, 0.03,
                  (60.0, -20.0, 95.0, 15.0))
    return mesh


def crate_fruit():
    mesh = new_mesh()
    rng = random.Random("fruit crate")
    slatted_crate(mesh, (0.58, 0.38, 0.24), at(), rng, rows=3, lid=False, broken=((0, 2),))
    loose_boards(mesh, ((-0.12, -0.3, 14.0, 0.34),), rng)
    return mesh


def crate_pile():
    mesh = new_mesh()
    rng = random.Random("crate pile")
    slatted_crate(mesh, (0.82, 0.55, 0.45), at(-0.3, 0.12, 0.0, rz=4.0), rng)
    slatted_crate(mesh, (0.6, 0.42, 0.34), at(-0.34, 0.14, 0.485, rz=-17.0), rng, lid=False, broken=((0, 2), (1, 1)))
    slatted_crate(mesh, (0.62, 0.45, 0.36), at(0.58, -0.02, 0.0, rz=72.0), rng)
    slatted_crate(mesh, (0.55, 0.38, 0.28), at(0.2, -0.56, 0.19, rx=0.0, ry=-90.0, rz=-12.0), rng, lid=False,
                  broken=((2, 1),))
    loose_boards(mesh, ((-0.55, -0.42, 28.0, 0.62), (0.68, -0.52, -41.0, 0.5), (-0.1, -0.68, 7.0, 0.55)), rng)
    return mesh
