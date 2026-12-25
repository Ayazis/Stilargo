"""Heaps of what slid off and fell down: roof tiles, bricks, plaster and the rubble along a wall's foot."""
import math

from mathutils import Matrix, Vector, noise

from kit import stone_ruin as ruin
from remains_debris_core import (BRICK_HEIGHT, BRICK_LENGTH, BRICK_WIDTH, TILE_LENGTH, TILE_SLOTS, Pile,
                                 bonded_bricks, brick, earth, in_disc, moss, pick, place, rng, seeded, solid,
                                 spread, stone, tile, timber, tufts)

TILE_SIZE = (TILE_LENGTH, 0.19, 0.07)
PAN = Matrix.Rotation(math.pi, 4, "X")


def loose_tile(mesh, pile, x, y, yaw, broken):
    size = (TILE_LENGTH * (1.0 - broken), TILE_SIZE[1], TILE_SIZE[2])
    matrix = pile.rest(x, y, yaw, size, jitter=14.0, sink=0.3)
    shift = Matrix.Translation((0.0, 0.0, -0.03))
    turned = PAN @ Matrix.Translation((0.0, 0.0, -0.04)) if rng.random() < 0.3 else Matrix.Identity(4)
    tile(mesh, matrix @ shift @ turned, broken=broken)


def shard(mesh, pile, x, y):
    """A small piece of a tile."""
    matrix = pile.rest(x, y, rng.uniform(0, 360), (0.12, 0.09, 0.03), jitter=20.0)
    tile(mesh, matrix, columns=pick((1, 2, 2)), length=rng.uniform(0.07, 0.16))


def slipped_run(mesh, pile, x, y, yaw, rows, columns):
    """Tiles that slid off together and still lap as they did on the roof."""
    size = (rows * 0.26 + 0.12, columns * 0.19, 0.06)
    matrix = pile.rest(x, y, yaw, size, jitter=6.0, sink=0.35)
    slot = pick(TILE_SLOTS)
    for row in range(rows):
        for column in range(columns):
            if rng.random() < 0.14:
                continue
            at = ((row - (rows - 1) / 2) * 0.27 + spread(0.02), (column - (columns - 1) / 2) * 0.185, row * 0.008 - 0.02)
            lapped = place(at, (spread(3), 5 + spread(2), spread(4)))
            tile(mesh, matrix @ lapped, slot if rng.random() < 0.5 else None,
                 broken=0.4 if rng.random() < 0.18 else 0.0)


def tile_heap(mesh, radius, height, runs, tiles, shards):
    pile = Pile(earth(mesh, (0.0, 0.0), (radius * 0.9, radius * 0.75), height, grit="TileDark"))
    for _ in range(runs):
        x, y = in_disc((radius * 0.45, radius * 0.38), bias=0.7)
        slipped_run(mesh, pile, x, y, spread(70) + 90, pick((2, 3)), pick((2, 3)))
    for _ in range(tiles):
        x, y = in_disc((radius * 0.82, radius * 0.68), bias=0.65)
        loose_tile(mesh, pile, x, y, rng.uniform(0, 360), rng.random() * 0.6 if rng.random() < 0.55 else 0.0)
    for _ in range(3):
        x, y = in_disc((radius * 0.5, radius * 0.4))
        slipped_run(mesh, pile, x, y, spread(90) + 90, 2, 2)
    for _ in range(shards):
        x, y = in_disc((radius * 1.1, radius * 0.95), bias=0.5)
        shard(mesh, pile, x, y)
    moss(mesh, [(*in_disc((radius * 0.75, radius * 0.6)), rng.uniform(0.04, 0.09)) for _ in range(int(radius * 24))])
    tufts(mesh, int(radius * 16), (radius * 0.95, radius * 0.8))


@seeded
def tile_heap_a(mesh):
    tile_heap(mesh, 0.55, 0.17, runs=4, tiles=50, shards=34)


@seeded
def tile_heap_b(mesh):
    tile_heap(mesh, 1.02, 0.3, runs=13, tiles=150, shards=90)


@seeded
def tiles_scattered(mesh):
    pile = Pile()
    for _ in range(3):
        x, y = in_disc((0.6, 0.6))
        slipped_run(mesh, pile, x, y, rng.uniform(0, 360), 2, pick((2, 3)))
    for _ in range(38):
        x, y = in_disc((0.95, 0.85), bias=0.55)
        loose_tile(mesh, pile, x, y, rng.uniform(0, 360), rng.random() * 0.65 if rng.random() < 0.6 else 0.0)
    for _ in range(70):
        x, y = in_disc((1.05, 0.95), bias=0.5)
        shard(mesh, pile, x, y)
    moss(mesh, [(*in_disc((0.8, 0.7)), rng.uniform(0.05, 0.1)) for _ in range(12)])
    tufts(mesh, 9, (0.8, 0.7), height=(0.06, 0.13))


def loose_brick(mesh, pile, x, y):
    broken = rng.random() < 0.3
    length = BRICK_LENGTH * (rng.uniform(0.4, 0.75) if broken else 1.0)
    flat = rng.random() < 0.7
    size = (length, BRICK_WIDTH if flat else BRICK_HEIGHT, BRICK_HEIGHT if flat else BRICK_WIDTH)
    matrix = pile.rest(x, y, rng.uniform(0, 360), size, jitter=18.0, sink=0.2)
    brick(mesh, matrix if flat else matrix @ place(turn=(90, 0, 0)), length=length, broken=broken)


def lump_of_wall(mesh, pile, x, y, columns, courses):
    size = (columns * 0.23, courses * 0.077, BRICK_WIDTH)
    matrix = pile.rest(x, y, rng.uniform(0, 360), size, jitter=10.0, sink=0.25)
    bonded_bricks(mesh, matrix @ place(turn=(90 + spread(12), spread(8), 0)), columns, courses)


def crumbs(mesh, pile, radii, count, slots=("OldBrick", "Mortar", "Mortar", "OldBrickDark"), size=(0.025, 0.07)):
    for _ in range(count):
        x, y = in_disc(radii)
        side = rng.uniform(*size)
        shape = (side, side * 0.75, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=30.0), pick(slots), points=6)


def brick_heap(mesh, radius, height, lumps, bricks, rubble):
    pile = Pile(earth(mesh, (0.0, 0.0), (radius * 0.9, radius * 0.75), height))
    for _ in range(lumps):
        x, y = in_disc((radius * 0.5, radius * 0.42))
        lump_of_wall(mesh, pile, x, y, pick((2, 3, 4)), pick((3, 4, 5)))
    for _ in range(bricks):
        x, y = in_disc((radius * 0.85, radius * 0.7), bias=0.65)
        loose_brick(mesh, pile, x, y)
    for _ in range(int(radius * 14)):
        x, y = in_disc((radius * 0.8, radius * 0.66))
        side = rng.uniform(0.08, 0.2)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0),
              pick(("PlasterSand", "Mortar", "Mortar", "Mortar")))
    crumbs(mesh, pile, (radius * 1.12, radius * 0.95), rubble)
    moss(mesh, [(*in_disc((radius * 0.75, radius * 0.6)), rng.uniform(0.05, 0.11)) for _ in range(int(radius * 16))])
    tufts(mesh, int(radius * 15), (radius * 0.95, radius * 0.8))


@seeded
def brick_heap_a(mesh):
    brick_heap(mesh, 0.52, 0.18, lumps=3, bricks=70, rubble=60)


@seeded
def brick_heap_b(mesh):
    brick_heap(mesh, 1.28, 0.42, lumps=9, bricks=230, rubble=130)


@seeded
def bricks_scattered(mesh):
    pile = Pile()
    for _ in range(3):
        x, y = in_disc((0.6, 0.55))
        lump_of_wall(mesh, pile, x, y, pick((2, 3)), pick((2, 3)))
    for _ in range(55):
        x, y = in_disc((0.95, 0.85), bias=0.55)
        loose_brick(mesh, pile, x, y)
    crumbs(mesh, pile, (1.05, 0.95), 90)
    moss(mesh, [(*in_disc((0.8, 0.7)), rng.uniform(0.05, 0.09)) for _ in range(10)])
    tufts(mesh, 10, (0.85, 0.75), height=(0.06, 0.14))


def plaster_piece(mesh, matrix, radius, corners=13, thickness=0.028):
    """A broken flat of render: its painted face on top, the grey mortar it tore off with round and under it."""
    outline = []
    for k in range(corners):
        angle = math.tau * (k + spread(0.3)) / corners
        r = radius * rng.uniform(0.55, 1.15)
        outline.append(Vector((math.cos(angle) * r, math.sin(angle) * r * 0.7, 0.0)))
    top = [p * 0.985 + Vector((0.0, 0.0, thickness + spread(0.003))) for p in outline]
    under = [p + Vector((spread(0.012), spread(0.012), 0.0)) for p in outline]
    n = corners
    crown = [Vector((spread(radius * 0.2), spread(radius * 0.2), thickness))]
    solid(mesh, top + crown, [(k, (k + 1) % n, n) for k in range(n)], "PlasterSand", matrix)
    sides = [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)]
    belly = [((k + 1) % n, k, 2 * n) for k in range(n)]
    solid(mesh, under + top + [Vector()], sides + belly, "Mortar", matrix)


def laths(mesh, pile, x, y, yaw, count, length):
    """A few of the thin strips the plaster was laid on, still side by side."""
    matrix = pile.rest(x, y, yaw, (length, count * 0.06, 0.02), jitter=4.0, sink=0.1)
    for k in range(count):
        offset = (k - (count - 1) / 2) * 0.055
        reach = length * rng.uniform(0.55, 1.0) / 2
        shift = spread(0.1)
        start = matrix @ Vector((shift - reach, offset + spread(0.008), 0.0))
        end = matrix @ Vector((shift + reach, offset + spread(0.02), spread(0.03)))
        timber(mesh, start, end, (0.045, 0.016), pick(("GreyWood", "GreyWoodDark")), (0.05, 0.05))


@seeded
def plaster_sheets(mesh):
    pile = Pile(earth(mesh, (0.0, 0.0), (0.75, 0.6), 0.07))
    for x, y, yaw in ((-0.45, 0.25, 15), (0.3, -0.2, 100), (0.5, 0.35, 60)):
        laths(mesh, pile, x, y, yaw, 4, 1.35)
    for radius, at in ((0.48, (-0.22, -0.05)), (0.38, (0.42, 0.1)), (0.3, (-0.05, 0.35)), (0.26, (0.1, -0.38)),
                       (0.22, (-0.6, -0.3)), (0.3, (0.02, 0.0))):
        matrix = pile.rest(*at, rng.uniform(0, 360), (radius * 1.7, radius * 1.2, 0.035), jitter=5.0, sink=0.1)
        plaster_piece(mesh, matrix, radius, corners=17)
    for _ in range(46):
        x, y = in_disc((0.95, 0.75))
        side = rng.uniform(0.03, 0.11)
        matrix = pile.rest(x, y, rng.uniform(0, 360), (side * 2, side, 0.03), jitter=15.0)
        plaster_piece(mesh, matrix, side, corners=6)
    laths(mesh, pile, -0.15, 0.1, 140, 3, 0.8)
    for _ in range(10):
        loose_brick(mesh, pile, *in_disc((0.8, 0.65)))
    crumbs(mesh, pile, (0.95, 0.8), 40, ("Mortar", "Mortar", "PlasterSand"))
    moss(mesh, [(*in_disc((0.65, 0.5)), rng.uniform(0.05, 0.1)) for _ in range(9)])
    tufts(mesh, 11, (0.8, 0.65))


STRIP_HALF_LENGTH, STRIP_HALF_DEPTH = 1.5, 0.3


def strip_height(x, y):
    """Highest against the wall at the back (+y), running out to the front and the ends, lumpy."""
    back = (y + STRIP_HALF_DEPTH) / (2 * STRIP_HALF_DEPTH)
    ends = min(1.0, (STRIP_HALF_LENGTH - abs(x)) / 0.45)
    lumps = 0.6 + 0.9 * max(0.0, noise.noise(Vector((x * 2.2, 0.3, 4.0))) + 0.25)
    return max(0.0, min(1.0, back * 1.15)) * max(0.0, ends) * 0.24 * lumps


def strip_bed(mesh):
    columns, rows = 34, 6

    def point(i, j):
        x = -STRIP_HALF_LENGTH + 2 * STRIP_HALF_LENGTH * i / columns
        y = -STRIP_HALF_DEPTH + 2 * STRIP_HALF_DEPTH * j / rows
        edge = 1.0 if 0 < j else 1.0 + noise.noise(Vector((x * 3.0, 0.0, 1.0))) * 0.5
        return Vector((x, y * edge, strip_height(x, y) - 0.012))

    for i in range(columns):
        for j in range(rows):
            corners = [point(i, j), point(i + 1, j), point(i + 1, j + 1), point(i, j + 1)]
            value = noise.noise(sum(corners, Vector()) * 1.1)
            mesh.poly(corners, "Moss" if value > 0.18 else ("Mortar" if value < -0.2 else "Soil"), (0, 0, 1))


def along_strip():
    x = spread(STRIP_HALF_LENGTH - 0.1)
    y = STRIP_HALF_DEPTH - 0.05 - rng.random() ** 1.5 * (2 * STRIP_HALF_DEPTH - 0.08)
    return x, y


@seeded
def rubble_strip(mesh):
    strip_bed(mesh)
    pile = Pile(strip_height)
    for x in (-0.75, 0.55):
        lump_of_wall(mesh, pile, x + spread(0.1), 0.05, 2, 3)
    for _ in range(26):
        x, y = along_strip()
        side = rng.uniform(0.1, 0.24)
        shape = (side, side * 0.75, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=22.0, sink=0.35))
    for _ in range(80):
        loose_brick(mesh, pile, *along_strip())
    for _ in range(36):
        x, y = along_strip()
        loose_tile(mesh, pile, x, y, rng.uniform(0, 360), rng.uniform(0.35, 0.75))
    for _ in range(26):
        x, y = along_strip()
        side = rng.uniform(0.04, 0.14)
        matrix = pile.rest(x, y, rng.uniform(0, 360), (side * 2, side, 0.03), jitter=15.0)
        plaster_piece(mesh, matrix, side, corners=7)
    for _ in range(150):
        x, y = along_strip()
        side = rng.uniform(0.025, 0.07)
        shape = (side, side * 0.75, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=30.0),
              pick(("OldBrick", "Mortar", "StoneGrime", "Mortar")), points=6)
    moss(mesh, [(spread(1.3), spread(0.22), rng.uniform(0.06, 0.12)) for _ in range(30)])
    ruin.grass(mesh, [(spread(1.4), rng.uniform(-0.34, -0.2)) for _ in range(20)], (4, 8), (0.07, 0.17))
    ruin.grass(mesh, [(spread(1.4), rng.uniform(0.2, 0.29)) for _ in range(14)], (5, 9), (0.14, 0.3))
    ruin.weed(mesh, (-1.1, 0.15), 0.34, slot="Olive")
    ruin.weed(mesh, (0.95, 0.2), 0.27, slot="Olive")
