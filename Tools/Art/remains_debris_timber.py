"""What the roofs, floors and windows were made of, lying where it came down: rafters with their last tiles, beams,
a floor on broken joists, louvred shutters, a panelled door and a window frame."""
import math

from mathutils import Matrix, Vector

from remains_debris_core import (Pile, block, earth, in_disc, moss, pick, place, rng, seeded, solid, spread, stone, tile, timber, tufts)
from remains_debris_heaps import crumbs, loose_brick, loose_tile, lump_of_wall, shard
from remains_debris_walls import Wall, lay_bricks, mortar_core, profile, wall_moss

RAFTER = (0.1, 0.14)
BATTEN = (0.05, 0.03)


def tiles_still_hanging(mesh, at, columns, rows, slope):
    """A patch of lapped tiles on the battens; `at` is its lower left corner, slope the roof plane's angle along y."""
    up = Vector((0.0, math.cos(slope), math.sin(slope)))
    lift = Vector((0.0, -math.sin(slope), math.cos(slope)))
    flat = Matrix.Rotation(slope, 4, "X") @ Matrix.Rotation(math.radians(90), 4, "Z")
    for column in range(columns):
        for row in range(rows):
            if rng.random() < 0.12 + 0.1 * row:
                continue
            centre = Vector(at) + Vector((column * 0.19 + spread(0.012), 0.0, 0.0)) + up * (row * 0.28 + spread(0.025)
                                                                                        ) + lift * (0.012 + row % 2 * 0.004)
            matrix = Matrix.Translation(centre) @ flat @ place(turn=(spread(4), spread(3), spread(6)))
            tile(mesh, matrix, broken=rng.uniform(0.3, 0.6) if rng.random() < 0.2 else 0.0)


@seeded
def roof_frame_fallen(mesh):
    """Three rafters still joined by their battens, their upper ends propped on a fallen purlin and rubble."""
    pile = Pile(earth(mesh, (0.0, 0.85), (1.2, 0.55), 0.22, grit="TileDark"))
    for _ in range(3):
        lump_of_wall(mesh, pile, spread(0.8), 0.95 + spread(0.15), pick((2, 3)), pick((3, 4)))
    timber(mesh, (-1.5, 0.95, 0.34), (1.45, 0.8, 0.46), (0.13, 0.15), "GreyWoodDark", (0.04, 0.16))
    low, high = Vector((0.0, -1.55, 0.06)), Vector((0.0, 1.35, 0.72))
    slope = math.atan2(high.z - low.z, high.y - low.y)

    def on_plane(x, share, lift=0.0):
        point = low.lerp(high, share)
        return Vector((x, point.y, point.z + lift))

    for x, start, end, slot in ((-0.82, 0.02, 1.02, "GreyWood"), (-0.18, 0.0, 0.93, "GreyWoodDark"),
                                (0.5, 0.2, 1.05, "GreyWood")):
        timber(mesh, on_plane(x + spread(0.06), start), on_plane(x + spread(0.06), end), RAFTER, slot, (0.13, 0.05),
               sag=0.03)
    timber(mesh, (0.9, -1.35, 0.06), (1.35, 0.35, 0.1), RAFTER, "GreyWoodDark", (0.14, 0.18), roll=24)
    for share, x0, x1 in ((0.12, -1.0, 0.1), (0.27, -1.12, 0.72), (0.43, -0.98, -0.25), (0.56, -1.05, 0.78),
                          (0.69, -0.5, 0.82), (0.82, -1.1, 0.35), (0.94, -0.9, 0.68)):
        timber(mesh, on_plane(x0, share + spread(0.015), 0.085), on_plane(x1, share + spread(0.03), 0.085), BATTEN,
               "GreyWood", (0.06, 0.06), sag=0.02)
    tiles_still_hanging(mesh, on_plane(-0.95, 0.52, 0.1), 7, 4, slope)
    tiles_still_hanging(mesh, on_plane(0.28, 0.82, 0.1), 3, 2, slope)
    timber(mesh, (-1.35, -0.75, 0.05), (0.15, -0.35, 0.2), (0.08, 0.1), "GreyWoodDark", (0.1, 0.12))
    ground = Pile()
    for _ in range(16):
        loose_tile(mesh, ground, *in_disc((1.25, 0.9), (-0.1, -0.55)), rng.uniform(0, 360), rng.random() * 0.55)
    for _ in range(45):
        shard(mesh, ground, *in_disc((1.4, 1.2), (-0.1, -0.2)))
    moss(mesh, [(spread(1.0), 0.9 + spread(0.2), rng.uniform(0.07, 0.12)) for _ in range(10)])
    moss(mesh, [(on_plane(x, share).x, on_plane(x, share).y, 0.07) for x, share in
                ((-0.5, 0.6), (-0.8, 0.85), (0.4, 0.9))])
    tufts(mesh, 20, (1.3, 1.2))


@seeded
def beams_heap(mesh):
    pile = Pile(earth(mesh, (0.0, 0.0), (0.95, 0.7), 0.13))
    for _ in range(3):
        lump_of_wall(mesh, pile, *in_disc((0.5, 0.35)), 2, pick((2, 3)))
    layout = (((-0.25, 0.3), 8, 2.3), ((0.15, -0.28), -14, 2.0), ((-0.45, -0.05), 68, 1.55), ((0.55, 0.05), 100, 1.7),
              ((0.05, 0.08), 33, 2.2), ((-0.1, -0.05), -52, 1.75), ((0.3, 0.3), 152, 1.2), ((-0.55, -0.4), 14, 0.9))
    for (x, y), yaw, length in layout:
        width, height = rng.uniform(0.11, 0.16), rng.uniform(0.13, 0.18)
        matrix = pile.rest(x, y, yaw, (length, width, height), jitter=3.0, sink=0.12)
        start, end = (matrix @ Vector((side * length / 2, 0.0, 0.0)) for side in (-1, 1))
        timber(mesh, start, end, (width, height), pick(("GreyWood", "GreyWoodDark", "GreyWoodDark")),
               (rng.uniform(0.02, 0.2), rng.uniform(0.02, 0.14)), roll=spread(40))
        if length > 1.7:
            strap = matrix @ Matrix.Translation((length * 0.28, 0.0, height / 2 + 0.004))
            block(mesh, (0.05, width + 0.02, 0.008), strap, "CastIron", chip=0.002, jitter=0.001)
    for _ in range(5):
        x, y = in_disc((0.85, 0.65))
        matrix = pile.rest(x, y, rng.uniform(0, 360), (0.8, 0.06, 0.04), jitter=8.0)
        timber(mesh, matrix @ Vector((-0.4, 0.0, 0.0)), matrix @ Vector((0.4, 0.0, 0.0)), BATTEN, "GreyWood",
               (0.08, 0.08))
    for _ in range(14):
        loose_brick(mesh, pile, *in_disc((1.05, 0.85)))
    crumbs(mesh, pile, (1.2, 0.95), 50)
    moss(mesh, [(*in_disc((0.8, 0.6)), rng.uniform(0.05, 0.1)) for _ in range(20)])
    tufts(mesh, 18, (1.05, 0.85))


@seeded
def floor_collapsed(mesh):
    """A stretch of floor still nailed to its joists, one side resting on what is left of the wall below."""
    stub = Wall(place((-1.15, 0.98, 0.0)), 2.1, profile(((0.0, 0.3), (0.4, 0.86), (1.3, 0.8), (2.1, 0.42)), seed=2.0))
    lay_bricks(mesh, stub)
    mortar_core(mesh, stub)
    wall_moss(mesh, stub, 6)
    low, high = Vector((0.0, -0.95, 0.04)), Vector((0.0, 0.95, 0.87))
    along = (high - low).normalized()
    up = Vector((0.0, -along.z, along.y))

    def on_floor(x, distance, lift=0.0):
        return Vector((x, 0.0, 0.0)) + low + along * distance + up * lift

    span = (high - low).length
    for x, start, end, splinter in ((-0.92, 0.0, span + 0.22, 0.06), (-0.32, 0.12, span + 0.05, 0.18),
                                    (0.3, 0.0, span + 0.15, 0.08), (0.9, 0.55, span + 0.2, 0.22)):
        timber(mesh, on_floor(x, start), on_floor(x + spread(0.04), end), (0.09, 0.17), "GreyWoodDark",
               (splinter, 0.05), sag=0.05 if x < 0 else 0.0)
    distance = 0.18
    while distance < span - 0.02:
        left, right = -1.08 + spread(0.1), 1.05 + spread(0.1)
        fate = rng.random()
        if distance < 0.75:
            right = rng.uniform(-0.3, 0.55)
        pieces = ((left, right),)
        if fate < 0.3:
            middle = rng.uniform(-0.5, 0.5)
            pieces = ((left, min(middle - rng.uniform(0.05, 0.3), right)), (middle + 0.2, right))
        elif fate < 0.4:
            pieces = ()
        for a, b in pieces:
            if b - a < 0.25:
                continue
            slot = pick(("GreyWood", "GreyWood", "GreyWood", "GreyWoodDark"))
            timber(mesh, on_floor(a, distance + spread(0.012), 0.105), on_floor(b, distance + spread(0.012), 0.105),
                   (0.145, 0.028), slot, (0.07, 0.07), sag=spread(0.012))
        distance += 0.158
    pile = Pile(earth(mesh, (0.1, -0.55), (1.1, 0.65), 0.09))
    for _ in range(5):
        x, y = in_disc((1.0, 0.45), (0.2, -0.95))
        matrix = pile.rest(x, y, rng.uniform(0, 360), (0.9, 0.15, 0.03), jitter=8.0)
        timber(mesh, matrix @ Vector((-0.45, 0.0, 0.0)), matrix @ Vector((0.45, 0.0, 0.0)), (0.145, 0.028), "GreyWood",
               (0.1, 0.1))
    for _ in range(26):
        loose_brick(mesh, pile, *in_disc((1.15, 0.55), (0.1, -0.7)))
    crumbs(mesh, pile, (1.3, 0.8), 50, ("Mortar", "Mortar", "OldBrick"))
    moss(mesh, [(*in_disc((0.9, 0.4), (0.0, -0.8)), rng.uniform(0.05, 0.1)) for _ in range(8)])
    moss(mesh, [(spread(0.9), spread(0.6), rng.uniform(0.05, 0.09)) for _ in range(9)])
    tufts(mesh, 22, (1.25, 1.1), (0.0, -0.1))


SHUTTER_WIDTH, SHUTTER_HEIGHT = 0.56, 1.36
STILE, SHUTTER_RAIL, SLAT_PITCH = 0.065, 0.085, 0.066


def board_in(mesh, matrix, start, end, section, slot, splinter=(0.004, 0.004)):
    """A timber given in the local frame of `matrix`, its face turned with it."""
    turned = matrix.to_3x3()
    across = turned @ Vector((0.0, 0.0, 1.0))
    axis = (matrix @ Vector(end) - matrix @ Vector(start)).normalized()
    side = axis.cross(Vector((0.0, 0.0, 1.0)))
    side = side.normalized() if side.length > 1e-3 else Vector((0.0, 1.0, 0.0))
    over = side.cross(axis).normalized()
    roll = math.degrees(math.atan2(across.dot(-side), across.dot(over)))
    timber(mesh, matrix @ Vector(start), matrix @ Vector(end), section, slot, splinter, roll=roll)


def shutter(mesh, matrix, missing, broken_stile=False):
    """A louvred shutter lying on its back in the local xy plane, its length along y."""
    half_w, half_h = SHUTTER_WIDTH / 2, SHUTTER_HEIGHT / 2
    for side in (-1, 1):
        x = side * (half_w - STILE / 2)
        top = half_h - 0.42 if broken_stile and side > 0 else half_h
        board_in(mesh, matrix, (x, -half_h, 0.0), (x, top, 0.0), (STILE, 0.045), "ShutterFaded",
                 (0.004, 0.07 if top < half_h else 0.004))
    for y, slot in ((-half_h + SHUTTER_RAIL / 2, "ShutterFaded"), (0.03, "ShutterFaded"),
                    (half_h - SHUTTER_RAIL / 2, "GreyWood")):
        board_in(mesh, matrix, (-half_w + STILE, y, 0.0), (half_w - STILE, y, 0.0), (SHUTTER_RAIL, 0.038), slot)
    y, index = -half_h + SHUTTER_RAIL + SLAT_PITCH / 2, 0
    while y < half_h - SHUTTER_RAIL - 0.02:
        if abs(y - 0.03) > 0.07 and index not in missing:
            slipped = rng.random() < 0.09
            droop = spread(0.05) if slipped else 0.0
            tilt = place((0.0, y, 0.0), (34 + spread(4), 0, 0))
            reach = half_w - STILE + 0.012
            board_in(mesh, matrix @ tilt, (-reach, 0.0, 0.0), (reach, droop, -0.01 if slipped else 0.0), (0.066, 0.01),
                     "ShutterFaded" if rng.random() < 0.72 else "GreyWood")
        y += SLAT_PITCH
        index += 1
    for y in (-half_h + 0.2, half_h - 0.2):
        block(mesh, (0.3, 0.032, 0.008), matrix @ place((-half_w + 0.13, y, 0.027)), "CastIron", chip=0.002,
              jitter=0.001)


@seeded
def shutters_fallen(mesh):
    shutter(mesh, place((-0.3, 0.06, 0.035), (0.8, -1.2, 24)), missing={2, 3, 11})
    shutter(mesh, place((0.32, -0.1, 0.085), (-1.5, -6.0, -31)), missing={6, 13, 14, 15}, broken_stile=True)
    ground = Pile()
    for _ in range(4):
        matrix = ground.rest(*in_disc((0.75, 0.75)), rng.uniform(0, 360), (0.42, 0.07, 0.012), jitter=4.0, sink=0.0)
        timber(mesh, matrix @ Vector((-0.2, 0.0, 0.01)), matrix @ Vector((0.2, 0.0, 0.01)), (0.066, 0.011),
               "ShutterFaded", (0.004, 0.06))
    crumbs(mesh, ground, (0.9, 0.85), 40, ("PlasterSand", "Mortar"), (0.02, 0.05))
    moss(mesh, [(*in_disc((0.7, 0.7)), rng.uniform(0.04, 0.08)) for _ in range(7)])
    tufts(mesh, 16, (0.78, 0.8), height=(0.05, 0.13))


DOOR_WIDTH, DOOR_HEIGHT, DOOR_THICK = 0.96, 2.05, 0.05


def door_half(mesh, matrix, side):
    """One side of a panelled door split down its middle; local origin at the door's centre, lying on its back."""
    outer = side * (DOOR_WIDTH / 2 - 0.06)
    half_h = DOOR_HEIGHT / 2
    paint = "DoorBoard" if side < 0 else "GreyWood"
    board_in(mesh, matrix, (outer, -half_h, 0.0), (outer, half_h, 0.0), (0.12, DOOR_THICK), paint)
    rails = ((-half_h + 0.11, 0.22), (-0.08, 0.17), (half_h - 0.07, 0.14))
    for y, width in rails:
        board_in(mesh, matrix, (side * 0.008 + spread(0.01), y, 0.0), (outer - side * 0.06, y, 0.0),
                 (width, DOOR_THICK * 0.92), "GreyWood" if y < 0 else paint,
                 (0.07, 0.003))
    board_in(mesh, matrix, (side * 0.035, -half_h + 0.22, 0.0), (side * 0.035, -0.17, 0.0), (0.07, DOOR_THICK * 0.88),
             "GreyWood", (0.004, 0.05))
    board_in(mesh, matrix, (side * 0.035, 0.0, 0.0), (side * 0.04, half_h - 0.14, 0.0), (0.07, DOOR_THICK * 0.88),
             paint, (0.04, 0.004))
    middle = side * 0.215
    for y, height, lost in ((-0.485, 0.62, False), (0.475, 0.92, side > 0)):
        if lost:
            timber(mesh, matrix @ Vector((middle - 0.05, y - 0.46, -0.008)), matrix @ Vector((middle - 0.02, y - 0.1,
                   -0.008)), (0.13, 0.016), "GreyWoodDark", (0.004, 0.1))
            continue
        block(mesh, (0.29, height, 0.016), matrix @ place((middle, y, -0.01)), "GreyWood", chip=0.002, jitter=0.002)
        block(mesh, (0.19, height - 0.12, 0.026), matrix @ place((middle, y, 0.0)), "DoorBoard", chip=0.012,
              jitter=0.002)


@seeded
def door_fallen(mesh):
    door_half(mesh, place((-0.045, 0.02, 0.045), (0.6, -1.2, 2.5)), -1)
    door_half(mesh, place((0.08, -0.05, 0.075), (-1.0, 4.0, -6.5)), 1)
    knob = place((-0.09, -0.1, 0.1))
    block(mesh, (0.06, 0.2, 0.012), knob @ place((0.0, 0.0, -0.022)), "CastIron", chip=0.004, jitter=0.001)
    block(mesh, (0.055, 0.055, 0.05), knob, "CastIron", chip=0.017, jitter=0.002)
    for y in (-0.72, 0.68):
        block(mesh, (0.34, 0.045, 0.008), place((-0.36, y, 0.078), (0, -1.2, 2.5)), "CastIron", chip=0.002,
              jitter=0.001)
    ground = Pile()
    stone(mesh, (0.24, 0.2, 0.13), place((0.5, 0.82, 0.05), (8, 12, 40)))
    stone(mesh, (0.16, 0.13, 0.09), place((-0.55, -0.9, 0.03), (-6, 9, 100)))
    crumbs(mesh, ground, (0.85, 1.25), 55, ("Mortar", "PlasterSand", "Mortar"), (0.02, 0.06))
    moss(mesh, [(*in_disc((0.6, 1.1)), rng.uniform(0.04, 0.08)) for _ in range(9)])
    tufts(mesh, 18, (0.66, 1.15), height=(0.06, 0.15))


def glass_shard(mesh, matrix, size):
    points = []
    for k in range(3):
        angle = math.tau * k / 3 + spread(0.6)
        r = size * rng.uniform(0.4, 1.0)
        points.append(Vector((math.cos(angle) * r, math.sin(angle) * r, 0.0)))
    points += [p + Vector((0.0, 0.0, 0.004)) for p in points]
    faces = [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)]
    solid(mesh, points, faces, "Glass", matrix)


@seeded
def window_frame_fallen(mesh):
    """An outer frame come apart at one corner, one sash still in it and one beside it, their glass in pieces."""
    matrix = place((-0.12, 0.05, 0.05), (1.0, -1.8, 16))
    w, h = 0.56, 0.7
    for start, end in (((-w, -h, 0), (-w, h, 0)), ((-w, -h, 0), (w, -h, 0)), ((-w, h, 0), (w * 0.42, h, 0)),
                       ((w, -h, 0), (w, h * 0.55, 0)), ((0.02, -h, 0), (0.02, h * 0.3, 0))):
        board_in(mesh, matrix, start, end, (0.075, 0.07), "GreyWood", (0.02, 0.05))
    board_in(mesh, matrix, (w * 0.55, h + 0.09, -0.02), (w + 0.14, h * 0.55, -0.02), (0.07, 0.065), "GreyWood",
             (0.07, 0.02))
    sash(mesh, matrix @ place((-0.27, 0.0, 0.015)))
    sash(mesh, place((0.62, -0.42, 0.06), (-3.0, 2.0, -38)))
    ground = Pile()
    for _ in range(46):
        x, y = in_disc((0.95, 0.85), bias=0.8)
        glass_shard(mesh, ground.rest(x, y, rng.uniform(0, 360), (0.08, 0.06, 0.008), jitter=6.0, sink=0.0),
                    rng.uniform(0.02, 0.085))
    for corner in ((-0.45, -0.58), (-0.45, 0.58), (-0.1, -0.58)):
        glass_shard(mesh, matrix @ place((*corner, 0.02)), 0.11)
    crumbs(mesh, ground, (0.95, 0.9), 34, ("PlasterSand", "Mortar"), (0.02, 0.06))
    stone(mesh, (0.2, 0.15, 0.1), place((0.5, 0.55, 0.035), (10, 6, 30)))
    moss(mesh, [(*in_disc((0.75, 0.7)), rng.uniform(0.04, 0.08)) for _ in range(8)])
    tufts(mesh, 18, (0.85, 0.85), height=(0.05, 0.13))


def sash(mesh, matrix):
    w, h = 0.23, 0.63
    for start, end in (((-w, -h, 0), (-w, h, 0)), ((w, -h, 0), (w, h, 0)), ((-w, -h, 0), (w, -h, 0)),
                       ((-w, h, 0), (w, h, 0))):
        board_in(mesh, matrix, start, end, (0.05, 0.045), "DoorBoard" if rng.random() < 0.22 else "GreyWood")
    for y in (-0.2, 0.22):
        board_in(mesh, matrix, (-w, y, 0), (w, y + spread(0.02), 0), (0.022, 0.03), "GreyWood")
    board_in(mesh, matrix, (0.0, -h, 0), (0.0, 0.22, 0), (0.022, 0.03), "GreyWood", (0.0, 0.03))
