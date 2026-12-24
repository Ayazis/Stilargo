"""Leaf drifts, reeds in the water and the film of duckweed on it."""
import math

from remains_growth_geometry import Growth

DEAD_LEAVES = ("dead_leaf_a", "dead_leaf_b")

def _drift(seed, size, heap, patches, loose):
    """Leaves blown against a wall at +Y: heaped at the back, thinning to single leaves at the front and ends."""
    plant = Growth(seed)
    rng = plant.rng
    half_x, half_y = size[0] / 2, size[1] / 2

    def reach(x):
        return 1.0 - (x / half_x) ** 2 * 0.65 + 0.18 * math.sin(x * 9.0 + len(seed))

    def height(x, y):
        back = max(0.0, min((y / half_y + 0.4) / 1.4, 1.0))
        return heap * back * back * max(1.0 - (x / half_x) ** 2, 0.0)

    for _ in range(patches):
        x = rng.triangular(-half_x, half_x, 0.0) * 0.82
        y = half_y - rng.random() ** 1.5 * size[1] * 0.75 * max(reach(x), 0.2)
        spot = (x, y, height(x, y) * rng.uniform(0.35, 1.0) + rng.uniform(0.004, 0.015))
        plant.flat("dead_patch", spot, rng.uniform(0.32, 0.52), tilt=rng.uniform(-0.12, 0.3), cup=-0.25)
    for _ in range(loose):
        x = rng.uniform(-half_x, half_x) * 1.08
        y = half_y - rng.random() ** 1.1 * size[1] * 1.15 * max(reach(x), 0.2)
        plant.flat(rng.choice(DEAD_LEAVES), (x, y, height(x, y) * rng.uniform(0.6, 1.25) + rng.uniform(0.01, 0.035)),
                   rng.uniform(0.07, 0.12), tilt=rng.uniform(-0.6, 0.6), cup=rng.uniform(0.2, 0.9))
    for _ in range(14):
        x = rng.uniform(-half_x, half_x) * 0.7
        y = half_y * rng.uniform(0.1, 0.95)
        heading = rng.uniform(0, math.tau)
        points = plant.wander((x, y, height(x, y) + 0.025), (math.cos(heading), math.sin(heading), 0.05),
                              rng.uniform(0.12, 0.35), 3, 0.25, 0.0)
        plant.stem(points, 0.005, 0.003, "brown_stem", 3)
    _sprouts(plant, (half_x, half_y), patches // 2)
    return plant.mesh


def _sprouts(plant, half, count):
    """Dead straw and a few green shoots caught in the drift, so it belongs with the growth round it."""
    rng = plant.rng
    for k in range(count):
        x = rng.uniform(-half[0], half[0]) * 0.8
        y = half[1] * rng.uniform(-0.5, 0.7)
        if k % 3:
            plant.card("grass_straw", (x, y, 0.03), rng.uniform(0, math.tau), rng.uniform(0.18, 0.3),
                       math.radians(rng.uniform(15, 40)), rng.uniform(0.2, 0.6), 1.8)
        else:
            plant.flat("tuft_top", (x, y, rng.uniform(0.05, 0.1)), rng.uniform(0.12, 0.2), cup=0.4)


def leaf_drift_a():
    return _drift("drift a", (1.6, 0.85), 0.16, 30, 170)


def leaf_drift_b():
    return _drift("drift long", (1.1, 0.7), 0.11, 16, 100)


def _reed_stand(plant, centre, radius, height, cards, cells):
    rng = plant.rng
    for _ in range(cards):
        x, y, _z = plant.in_disc(radius, centre)
        heading = math.atan2(y - centre[1], x - centre[0]) + rng.uniform(-0.8, 0.8)
        plant.card(rng.choice(cells), (x, y, -0.06), heading, height * rng.uniform(0.62, 1.12),
                   math.radians(rng.uniform(76, 92)), rng.uniform(0.05, 0.6), 1.25, rng.uniform(-1.4, 1.4))


def _reeds(seed, stands, broken):
    """`stands` is (x, y, radius, height, cards, cells); the origin is at the water's surface."""
    plant = Growth(seed)
    rng = plant.rng
    for x, y, radius, height, cards, cells in stands:
        _reed_stand(plant, (x, y), radius, height, cards, cells)
    for _ in range(broken):
        x, y, _z = plant.in_disc(0.55)
        plant.card("reed_straw", (x, y, 0.0), rng.uniform(0, math.tau), rng.uniform(0.8, 1.3),
                   math.radians(rng.uniform(35, 60)), rng.uniform(1.0, 1.7), 1.2)
    return plant.mesh


GREEN_REEDS = ("reed_green", "reed_green", "reed_straw", "reed_plume")
DRY_REEDS = ("reed_straw", "reed_straw", "reed_plume", "reed_green")


def reed_bed_a():
    return _reeds("reeds a", ((0.0, 0.0, 0.34, 1.8, 54, GREEN_REEDS), (0.55, 0.15, 0.22, 1.45, 24, DRY_REEDS),
                              (-0.48, -0.18, 0.2, 1.2, 20, GREEN_REEDS), (-0.3, 0.3, 0.12, 1.6, 10, DRY_REEDS)), 14)


def reed_bed_b():
    return _reeds("reeds b", ((-0.45, 0.05, 0.28, 1.95, 40, DRY_REEDS), (0.28, -0.1, 0.32, 1.6, 42, DRY_REEDS),
                              (0.85, 0.12, 0.16, 1.2, 16, GREEN_REEDS), (-0.95, -0.1, 0.12, 1.0, 10, GREEN_REEDS)), 18)


def algae_mat():
    plant = Growth("algae")
    rng = plant.rng

    def edge(angle):
        return 1.2 + 0.28 * math.sin(angle * 3 + 0.7) + 0.16 * math.sin(angle * 5 + 2.0)

    level = 0
    for count, out, size in ((1, 0.0, 1.1), (6, 0.4, 0.95), (11, 0.68, 0.72), (18, 0.9, 0.45), (16, 1.06, 0.24)):
        for k in range(count):
            angle = math.tau * k / count + rng.uniform(-0.2, 0.2)
            distance = out * edge(angle) * rng.uniform(0.85, 1.1)
            # Each patch a hair above the last, so overlapping films never share a plane.
            level += 1
            plant.flat("duckweed", (math.cos(angle) * distance, math.sin(angle) * distance, 0.004 + level * 0.0002),
                       size * rng.uniform(0.75, 1.2))
    return plant.mesh


MODELS = {
    "LeafDriftA": leaf_drift_a,
    "LeafDriftB": leaf_drift_b,
    "ReedBedA": reed_bed_a,
    "ReedBedB": reed_bed_b,
    "AlgaeMat": algae_mat,
}
