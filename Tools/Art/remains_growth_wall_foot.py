"""The growth along a wall foot: two grass strips and a band of moss, dead leaves and small ferns. The wall is at +Y,
the street at -Y; the origin is the middle of the footprint."""
import math
from typing import NamedTuple

import numpy as np

from remains_growth_geometry import UP, Growth
from remains_growth_grass import clump
from remains_growth_ground import DEAD_LEAVES

HALF_LENGTH = 1.1
CARD_HALF_LENGTH = 0.98  # cards are wide, so they stand this far out to end at the strip's ends
WALL_FOOT = 0.42
STREET_LIMIT = -0.46
OVERSHOOT_KEPT = 0.25  # share of a card's reach past the footprint that survives, so ends stay soft
STREETWARD = -math.pi / 2


def _along(profile, x):
    """The value at `x` of a profile given as (x, value) points."""
    return float(np.interp(x, *zip(*profile)))


class Outline(NamedTuple):
    heights: tuple  # (x, height of the tallest blades there)
    edges: tuple  # (x, y of the edge towards the street)

    def height(self, x):
        return _along(self.heights, x)

    def edge(self, x):
        return _along(self.edges, x)


class Strip(NamedTuple):
    outline: Outline
    cells: tuple  # grass cells of the tall tussocks
    straw: int  # dead stems lying and leaning among them


# Two humps with a low middle, broad-leaved and green.
STRIP_A = Strip(Outline(((-1.1, 0.3), (-0.7, 0.58), (-0.3, 0.26), (0.1, 0.22), (0.6, 0.52), (1.1, 0.3)),
                        ((-1.1, -0.12), (-0.75, -0.34), (-0.3, -0.04), (0.05, -0.1), (0.45, -0.38), (0.75, -0.08),
                         (1.1, -0.14))), ("turf", "turf", "grass_green", "grass_mixed"), 30)
# One tall stand off centre stepping down both ways, dry and seeding.
STRIP_B = Strip(Outline(((-1.1, 0.28), (-0.7, 0.22), (-0.2, 0.34), (0.2, 0.62), (0.48, 0.5), (0.75, 0.2),
                         (1.1, 0.28)),
                        ((-1.1, -0.16), (-0.6, -0.02), (-0.15, -0.3), (0.25, -0.42), (0.55, -0.1), (0.85, -0.3),
                         (1.1, -0.12))), ("turf", "grass_mixed", "grass_straw", "grass_mixed"), 70)


def _stations(rng, spacing, jitter):
    """Places along the strip, unevenly spaced."""
    count = int(2 * CARD_HALF_LENGTH / spacing) + 1
    step = 2 * CARD_HALF_LENGTH / (count - 1)
    return [-CARD_HALF_LENGTH + step * k + rng.uniform(-jitter, jitter) for k in range(count)]


def _held(value, low, high):
    """The value with whatever lies outside the bounds drawn most of the way back in."""
    nearest = min(max(value, low), high)
    return nearest + (value - nearest) * OVERSHOOT_KEPT


def _fitted(mesh, back):
    """The mesh kept to its footprint: out of the wall behind, and ending where the next strip begins."""
    for vert in mesh.bm.verts:
        vert.co.x = _held(vert.co.x, -HALF_LENGTH, HALF_LENGTH)
        vert.co.y = _held(vert.co.y, STREET_LIMIT, back)
    return mesh


def _turf_foot(plant, outline):
    """Overlapping wide cards in three rows from the wall outwards, so no paving shows through at the foot."""
    rng = plant.rng
    for depth, scale in ((0.06, 0.72), (0.2, 0.55), (0.34, 0.4)):
        for x in _stations(rng, 0.13, 0.05):
            y = max(WALL_FOOT - depth + rng.uniform(-0.07, 0.04), outline.edge(x) + 0.08)
            plant.card("turf", (x, y, -0.02), STREETWARD + rng.uniform(-1.0, 1.0),
                       max(outline.height(x), 0.3) * scale * rng.uniform(0.8, 1.2),
                       math.radians(rng.uniform(68, 86)), rng.uniform(0.3, 1.0), 1.2, rng.uniform(-0.4, 0.4))


def _tussocks(plant, strip):
    rng = plant.rng
    for x in _stations(rng, 0.15, 0.06):
        y = WALL_FOOT - rng.uniform(0.1, 0.24)
        clump(plant, (x, y), 0.07, strip.outline.height(x) * rng.uniform(0.7, 1.08), 9, strip.cells, 1.7)


def _spill(plant, outline, flats):
    """Runners, straw and leaves lying out over the paving, leaving a broken edge."""
    rng = plant.rng
    for k in range(flats):
        x = rng.uniform(-HALF_LENGTH, HALF_LENGTH)
        edge = outline.edge(x)
        spot = (x, rng.uniform(edge, edge + 0.3), rng.uniform(0.015, 0.06))
        if k % 5 < 3:
            plant.flat("tuft_top", spot, rng.uniform(0.14, 0.27), tilt=rng.uniform(-0.25, 0.25))
        else:
            plant.flat(rng.choice(DEAD_LEAVES), spot, rng.uniform(0.07, 0.11), tilt=rng.uniform(-0.4, 0.4))


def _dead_straw(plant, outline, cards):
    """Last year's growth, most of it flat on the paving and some still leaning."""
    rng = plant.rng
    for k in range(cards):
        x = rng.uniform(-HALF_LENGTH, HALF_LENGTH - 0.05)
        y = outline.edge(x) + rng.uniform(0.18, 0.4)
        plant.card("grass_straw", (x, y, 0.02), STREETWARD + rng.uniform(-1.2, 1.2), rng.uniform(0.18, 0.32),
                   math.radians(rng.uniform(12, 34) + (36 if k % 4 == 0 else 0)), rng.uniform(0.2, 0.6), 1.8,
                   rng.uniform(-0.3, 0.3))


def _dock(plant, foot, size, leaves=6):
    rng = plant.rng
    for k in range(leaves):
        heading = math.tau * k / leaves + rng.uniform(-0.3, 0.3)
        plant.card("dock_leaf", (foot[0], foot[1], 0.03), heading, size * rng.uniform(0.7, 1.1),
                   math.radians(rng.uniform(48, 74)), rng.uniform(0.7, 1.3), 1.6, rng.uniform(-0.3, 0.3))


def _nettle_shoot(plant, foot, height):
    rng = plant.rng
    points = plant.wander((foot[0], foot[1], 0.0), UP, height, 3, 0.12, 0.3)
    plant.stem(points, 0.007, 0.004, "green_stem", 3)
    plant.flat("nettle_top", points[-1], rng.uniform(0.15, 0.2), tilt=rng.uniform(-0.45, 0.45), cup=0.6)
    for k in range(3):
        plant.card("nettle_leaf", points[1], k * 2.1 + rng.uniform(-0.4, 0.4), rng.uniform(0.11, 0.16),
                   math.radians(30), 0.6, 1.1)


def _seed_heads(plant, outline, centre, stems):
    rng = plant.rng
    for _ in range(stems):
        x = centre + rng.uniform(-0.32, 0.32)
        plant.card("grass_seed", (x, WALL_FOOT - rng.uniform(0.06, 0.26), -0.02), rng.uniform(0, math.tau),
                   outline.height(x) * rng.uniform(1.0, 1.15), math.radians(rng.uniform(74, 88)), 0.35, 1.5,
                   rng.uniform(-0.8, 0.8))


def _strip(seed, strip):
    plant = Growth(seed)
    _turf_foot(plant, strip.outline)
    _tussocks(plant, strip)
    _spill(plant, strip.outline, 80)
    _dead_straw(plant, strip.outline, strip.straw)
    return plant


def grass_strip_a():
    plant = _strip("foot a", STRIP_A)
    for x, y, size in ((-0.32, 0.12, 0.3), (0.1, 0.06, 0.24), (0.46, -0.12, 0.27), (-0.82, -0.08, 0.2)):
        _dock(plant, (x, y), size)
    for x, height in ((0.22, 0.3), (0.3, 0.22), (-0.62, 0.4)):
        _nettle_shoot(plant, (x, WALL_FOOT - 0.2), height)
    return _fitted(plant.mesh, WALL_FOOT)


def grass_strip_b():
    plant = _strip("foot b", STRIP_B)
    for x, y, height in ((-0.66, 0.18, 0.4), (-0.55, 0.1, 0.32), (-0.78, 0.08, 0.27), (-0.58, 0.28, 0.45),
                         (-0.44, 0.2, 0.25), (0.86, 0.14, 0.2)):
        _nettle_shoot(plant, (x, y), height)
    _seed_heads(plant, STRIP_B.outline, 0.3, 20)
    _dock(plant, (0.72, -0.08), 0.22)
    return _fitted(plant.mesh, WALL_FOOT)


# The moss band: its outer edge wanders, its bulk stays against the wall.
MOSS_EDGE = ((-1.1, 0.08), (-0.8, -0.16), (-0.45, 0.04), (-0.1, -0.2), (0.3, -0.02), (0.65, -0.14), (0.9, 0.06),
             (1.1, -0.02))  # (x, y of the edge towards the street)
MOSS_BACK = 0.21


def _moss_mats(plant):
    """Flat films first, then low domes on them, so the band has some body."""
    rng = plant.rng
    for x in _stations(rng, 0.085, 0.04):
        edge = _along(MOSS_EDGE, x)
        for _ in range(2):
            plant.flat("moss_patch", (x, rng.uniform(edge + 0.07, MOSS_BACK - 0.05), rng.uniform(0.006, 0.02)),
                       rng.uniform(0.17, 0.3), tilt=rng.uniform(-0.08, 0.08))
        plant.flat("moss_patch", (x, rng.uniform(edge + 0.1, MOSS_BACK - 0.05), rng.uniform(0.055, 0.085)),
                   rng.uniform(0.15, 0.25), tilt=rng.uniform(-0.15, 0.3), cup=-0.6)


def _moss_litter(plant, leaves):
    rng = plant.rng
    for k in range(leaves):
        x = rng.uniform(-HALF_LENGTH, HALF_LENGTH)
        spot = (x, rng.uniform(_along(MOSS_EDGE, x), MOSS_BACK), rng.uniform(0.015, 0.05))
        cell = "dead_patch" if k % 9 == 0 else rng.choice(DEAD_LEAVES)
        size = rng.uniform(0.2, 0.3) if cell == "dead_patch" else rng.uniform(0.07, 0.11)
        plant.flat(cell, spot, size, tilt=rng.uniform(-0.4, 0.4))


def _fern(plant, foot, size):
    rng = plant.rng
    fronds = rng.randrange(6, 9)
    for k in range(fronds):
        heading = math.tau * k / fronds + rng.uniform(-0.3, 0.3)
        plant.card("fern", (foot[0], foot[1], 0.01), heading, size * rng.uniform(0.7, 1.15),
                   math.radians(rng.uniform(52, 78)), rng.uniform(0.8, 1.4), 1.25, rng.uniform(-0.3, 0.3))


def moss_edge_strip():
    plant = Growth("foot moss")
    _moss_mats(plant)
    _moss_litter(plant, 60)
    for x, size in ((-0.93, 0.19), (-0.62, 0.3), (-0.5, 0.2), (0.05, 0.16), (0.42, 0.26), (0.55, 0.33), (0.98, 0.18)):
        _fern(plant, (x, MOSS_BACK - plant.rng.uniform(0.06, 0.18)), size * 1.2)
    for x in _stations(plant.rng, 0.22, 0.09):
        clump(plant, (x, MOSS_BACK - 0.05), 0.03, plant.rng.uniform(0.08, 0.19), 5, ("grass_straw", "grass_mixed"), 1.6)
    return _fitted(plant.mesh, MOSS_BACK)


MODELS = {
    "GrassStripA": grass_strip_a,
    "GrassStripB": grass_strip_b,
    "MossEdgeStrip": moss_edge_strip,
}
