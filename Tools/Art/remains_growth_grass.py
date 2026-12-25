"""Grass clumps and small flowers."""
import math

from mathutils import Vector

from remains_growth_geometry import Growth

GREEN_TUFT = ("grass_green", "grass_green", "grass_mixed")
MIXED_TUFT = ("grass_green", "grass_mixed", "grass_mixed", "grass_straw")
STRAW_TUFT = ("grass_mixed", "grass_straw", "grass_straw")
CELL_SPREAD = {"turf": 0.45}  # the turf cell is already wide, so a clump widens it less than a blade cell


def clump(plant, centre, radius, height, cards, cells, width=1.25):
    """One tussock: upright cards in the middle, the outer ones bowed over towards the ground."""
    rng = plant.rng
    for k in range(cards):
        share = (k + 0.5) / cards
        heading = k * 2.4 + rng.uniform(-0.4, 0.4)
        out = radius * math.sqrt(share)
        foot = (centre[0] + math.cos(heading) * out, centre[1] + math.sin(heading) * out, -0.02)
        elevation = math.radians(89 - 17 * share + rng.uniform(-6, 6))
        bend = rng.uniform(0.15, 0.55) + share * rng.uniform(0.2, 1.1)
        length = height * rng.uniform(0.65, 1.15) * (1.0 + 0.15 * share)
        cell = rng.choice(cells)
        plant.card(cell, foot, heading, length, elevation, bend, width * CELL_SPREAD.get(cell, 1.0),
                   rng.uniform(-0.7, 0.7))


def thatch(plant, centre, radius, length, cards):
    """Last year's straw lying flat round the foot."""
    for k in range(cards):
        heading = math.tau * k / cards + plant.rng.uniform(-0.4, 0.4)
        foot = (centre[0] + math.cos(heading) * radius * 0.4, centre[1] + math.sin(heading) * radius * 0.4, 0.03)
        plant.card("grass_straw", foot, heading, length * plant.rng.uniform(0.7, 1.2), math.radians(18),
                   math.radians(24), 1.5, plant.rng.uniform(-0.3, 0.3))


def _tall(seed, height, tussocks, cells, seed_heads):
    """`tussocks` is (x, y, radius, share of the height, cards)."""
    plant = Growth(seed)
    for x, y, radius, scale, cards in tussocks:
        clump(plant, (x, y), radius, height * scale, cards, cells)
        thatch(plant, (x, y), radius, height * 0.36 * scale, max(cards // 4, 3))
    for _ in range(seed_heads):
        x, y, _z = plant.in_disc(0.28)
        plant.card("grass_seed", (x, y, -0.02), plant.rng.uniform(0, math.tau), height * plant.rng.uniform(1.1, 1.35),
                   math.radians(plant.rng.uniform(72, 88)), 0.35, 1.0, plant.rng.uniform(-0.8, 0.8))
    return plant.mesh


def grass_tall_a():
    return _tall("tall a", 0.66, ((0.0, 0.0, 0.17, 1.0, 46), (0.3, 0.16, 0.1, 0.75, 20), (-0.24, -0.2, 0.09, 0.62, 16)),
                 MIXED_TUFT, 8)


def grass_tall_b():
    return _tall("tall b", 0.82, ((0.02, 0.0, 0.2, 1.0, 54), (-0.33, 0.12, 0.11, 0.66, 20)), STRAW_TUFT, 14)


def grass_tall_c():
    return _tall("tall c", 0.55, ((-0.2, 0.02, 0.15, 1.0, 34), (0.2, -0.08, 0.14, 0.9, 30), (0.05, 0.27, 0.09, 0.7, 14),
                                  (0.42, 0.14, 0.07, 0.55, 10)), GREEN_TUFT, 4)


def grass_tuft_small():
    plant = Growth("tuft")
    clump(plant, (0.0, 0.0), 0.07, 0.24, 20, MIXED_TUFT, 1.5)
    thatch(plant, (0.0, 0.0), 0.08, 0.14, 5)
    return plant.mesh


def _flowers(seed, stems, height, head):
    plant = Growth(seed)
    rng = plant.rng
    clump(plant, (0.0, 0.0), 0.12, height * 0.42, 16, MIXED_TUFT, 1.6)
    for k in range(stems):
        x, y, _ = plant.in_disc(0.14)
        outward = (x * 2.0 + rng.uniform(-0.15, 0.15), y * 2.0 + rng.uniform(-0.15, 0.15), 1.0)
        points = plant.wander((x, y, 0.0), outward, height * rng.uniform(0.62, 1.12), 4, 0.14, 0.2)
        plant.stem(points, 0.006, 0.0035, "green_stem", 3)
        plant.flat("umbel_white", points[-1] + Vector((0, 0, 0.005)), rng.uniform(*head), tilt=rng.uniform(-0.3, 0.3),
                   cup=-0.3)
        if k % 2:
            twig = points[2] + Vector((rng.uniform(-0.09, 0.09), rng.uniform(-0.09, 0.09), 0.1))
            plant.stem([points[2], twig], 0.004, 0.0025, "green_stem", 3)
            plant.flat("umbel_white", twig, rng.uniform(*head) * 0.6, tilt=rng.uniform(-0.3, 0.3), cup=-0.3)
    for k in range(6):
        plant.card("thistle_leaf", (0.0, 0.0, 0.0), k * 1.05, rng.uniform(0.14, 0.22), math.radians(45), 0.6, 1.0)
    return plant.mesh


def flowers_white():
    return _flowers("cow parsley", 9, 0.62, (0.11, 0.17))


def flowers_pale():
    return _flowers("yarrow", 11, 0.38, (0.065, 0.11))


MODELS = {
    "GrassTallA": grass_tall_a,
    "GrassTallB": grass_tall_b,
    "GrassTallC": grass_tall_c,
    "GrassTuftSmall": grass_tuft_small,
    "FlowersWhite": flowers_white,
    "FlowersPale": flowers_pale,
}
