"""Brambles, nettles, docks, thistles and dead hogweed."""
import math

from mathutils import Vector

from remains_growth_geometry import UP, Growth, along, narrowed
from remains_growth_grass import MIXED_TUFT, clump


def _cane(plant, root, end, height):
    """A bramble cane arching from `root` and coming down again at `end`."""
    rng = plant.rng
    root, end = Vector(root), Vector(end)
    points = []
    for k in range(7):
        share = k / 6
        point = root.lerp(end, share)
        point.z = height * math.sin(math.pi * min(share * 0.9 + 0.02, 1.0)) * rng.uniform(0.85, 1.15)
        points.append(point)
    plant.stem(points, 0.018, 0.006, "cane_stem", 3)
    heading = math.atan2(end.y - root.y, end.x - root.x)
    for share in (0.3, 0.52, 0.74, 0.96):
        plant.card("bramble_cane", along(points, share), heading + rng.uniform(-1.3, 1.3), rng.uniform(0.32, 0.52),
                   math.radians(rng.uniform(10, 55)), rng.uniform(0.3, 0.9), 1.3, rng.uniform(-0.4, 0.4))


def _dome(plant, centre, radii, leaves):
    """Leaf clusters over a lumpy dome, facing out, thick enough to hide the inside."""
    rng = plant.rng
    for _ in range(leaves):
        x, y, _z = plant.in_disc(1.0)
        rise = math.sqrt(max(1.0 - x * x - y * y, 0.04))
        depth = rng.uniform(0.5, 1.15)
        spot = Vector((centre[0] + x * radii[0] * depth, centre[1] + y * radii[1] * depth,
                       radii[2] * rise * depth * rng.uniform(0.35, 1.1)))
        plant.flat("bramble_leaves", spot, rng.uniform(0.2, 0.4), yaw=math.atan2(y, x) - math.pi / 2,
                   tilt=-math.hypot(x, y) * 0.9 + rng.uniform(-0.6, 0.6), cup=-0.4)


def _bramble(seed, domes, canes, grass):
    """`domes` is (x, y, radius x, radius y, height, leaf clusters); `canes` is (root, end, height)."""
    plant = Growth(seed)
    rng = plant.rng
    for x, y, rx, ry, height, leaves in domes:
        _dome(plant, (x, y), (rx, ry, height), leaves * 3 // 4)
        for _ in range(leaves // 16):
            spot = plant.in_disc(1.0)
            plant.flat("dead_patch", (x + spot[0] * rx * 1.1, y + spot[1] * ry * 1.1, rng.uniform(0.01, 0.08)), 0.24)
        for _ in range(leaves // 12):
            heading = rng.uniform(0, math.tau)
            _cane(plant, (x, y, 0.0), (x + math.cos(heading) * rx * rng.uniform(1.0, 1.4),
                                       y + math.sin(heading) * ry * rng.uniform(1.0, 1.4), 0.0),
                  height * rng.uniform(0.8, 1.25))
    for root, end, height in canes:
        _cane(plant, root, end, height)
    for x, y in grass:
        clump(plant, (x, y), 0.07, 0.4, 9, MIXED_TUFT)
    return plant.mesh


def bramble_mound_a():
    mesh = _bramble("mound a", ((0.0, 0.0, 0.58, 0.5, 0.62, 100), (0.34, 0.2, 0.3, 0.3, 0.42, 30)),
                    (((0.1, 0.0, 0), (-0.95, 0.3, 0), 0.55), ((0.0, 0.1, 0), (0.3, -0.85, 0), 0.6)),
                    ((-0.5, -0.3), (0.55, -0.15)))
    return narrowed(mesh, 0.8)


def bramble_mound_b():
    mesh = _bramble("mound b", ((-0.45, 0.05, 0.82, 0.68, 1.05, 130), (0.55, -0.12, 0.72, 0.6, 0.78, 90),
                                (0.15, 0.45, 0.6, 0.45, 0.62, 45), (-1.0, -0.3, 0.4, 0.36, 0.45, 30)),
                    (((-0.4, 0.0, 0), (-1.65, 0.35, 0), 0.9), ((0.4, 0.0, 0), (1.55, 0.3, 0), 0.8),
                     ((0.0, 0.0, 0), (0.25, -1.15, 0), 0.95), ((-0.3, 0.2, 0), (-0.6, 1.0, 0), 1.1)),
                    ((-1.1, 0.35), (1.0, -0.5), (0.05, -0.65)))
    return narrowed(mesh, 0.85)


def bramble_strip():
    """Along a wall at +Y: thickest against it, ragged towards the front."""
    domes = ((-1.05, 0.02, 0.5, 0.36, 0.6, 58), (-0.35, 0.08, 0.55, 0.32, 0.9, 72), (0.4, 0.0, 0.52, 0.4, 0.55, 56),
             (1.05, 0.08, 0.45, 0.3, 0.75, 46))
    canes = (((-0.9, 0.1, 0), (-1.6, -0.35, 0), 0.6), ((0.0, 0.1, 0), (-0.55, -0.6, 0), 0.7),
             ((0.5, 0.1, 0), (1.0, -0.6, 0), 0.6), ((0.9, 0.1, 0), (1.62, -0.1, 0), 0.7))
    return narrowed(_bramble("strip", domes, canes, ((-0.75, -0.3), (0.15, -0.34), (1.25, -0.2))), 0.8)


def _nettle(plant, foot, height):
    rng = plant.rng
    lean = (rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2), 1.0)
    points = plant.wander(foot, lean, height, 4, 0.1, 0.25)
    plant.stem(points, 0.008, 0.004, "green_stem", 3)
    heading = rng.uniform(0, math.tau)
    tiers = 3 if height > 0.6 else 2
    for tier in range(tiers):
        share = 0.34 + 0.56 * tier / tiers
        heading += math.pi / 2 + rng.uniform(-0.3, 0.3)
        for side in (0.0, math.pi):
            plant.card("nettle_leaf", along(points, share), heading + side, rng.uniform(0.15, 0.22) * (1.2 - share * 0.4),
                       math.radians(rng.uniform(10, 35)), rng.uniform(0.5, 1.0), 1.0, rng.uniform(-0.3, 0.3))
    plant.flat("nettle_top", points[-1], rng.uniform(0.19, 0.28), tilt=rng.uniform(-0.3, 0.3), cup=0.5)


def nettle_bed_large():
    plant = Growth("nettle bed")
    rng = plant.rng
    patches = ((0.0, 0.0, 0.5, 19, 1.0), (-0.62, 0.15, 0.34, 9, 0.62), (0.66, -0.05, 0.34, 10, 0.76),
               (0.2, -0.48, 0.25, 5, 0.45), (-0.3, 0.45, 0.22, 4, 0.9))
    for x, y, radius, count, height in patches:
        for _ in range(count):
            spot = plant.in_disc(radius, (x, y))
            _nettle(plant, spot, height * rng.uniform(0.42, 1.2))
    for _ in range(12):
        x, y, _z = plant.in_disc(0.95, squash=0.6)
        plant.flat("nettle_top", (x, y, rng.uniform(0.08, 0.2)), rng.uniform(0.2, 0.3), cup=0.3)
    for _ in range(7):
        x, y, _z = plant.in_disc(0.7, squash=0.7)
        points = plant.wander((x, y, 0.0), (x * 0.4, y * 0.4, 1.0), rng.uniform(0.6, 1.2), 4, 0.14, 0.2)
        plant.stem(points, 0.007, 0.003, "straw_stem", 3)
        plant.card("dock_seed", points[-1] - UP * 0.12, rng.uniform(0, math.tau), 0.18, math.radians(70), 0.5, 1.0)
    clump(plant, (-0.55, -0.2), 0.1, 0.45, 12, MIXED_TUFT)
    clump(plant, (0.55, 0.25), 0.1, 0.5, 12, MIXED_TUFT)
    return plant.mesh


def dock_plants():
    plant = Growth("docks")
    rng = plant.rng
    for x, y, leaves, size, stalks in ((0.0, 0.0, 15, 0.5, 4), (0.45, 0.2, 9, 0.36, 2), (-0.3, -0.3, 8, 0.3, 1)):
        for k in range(leaves):
            heading = k * 2.4 + rng.uniform(-0.3, 0.3)
            share = (k + 0.5) / leaves
            plant.card("dock_leaf", (x, y, 0.0), heading, size * rng.uniform(0.7, 1.15),
                       math.radians(80 - 45 * share), rng.uniform(0.7, 1.5), 1.05, rng.uniform(-0.3, 0.3))
        for _ in range(stalks):
            lean = (rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 1.0)
            points = plant.wander((x, y, 0.0), lean, size * rng.uniform(1.4, 1.9), 5, 0.12, 0.2)
            plant.stem(points, 0.008, 0.004, "brown_stem", 3)
            for share, length in ((1.0, 0.3), (0.72, 0.2), (0.55, 0.16)):
                base = along(points, share) - UP * (length * 0.6)
                for turn in (0.0, math.pi / 2):
                    plant.card("dock_seed", base, turn, length, math.radians(rng.uniform(78, 92)), 0.1, 1.2)
    return plant.mesh


def thistle_clump():
    plant = Growth("thistles")
    rng = plant.rng
    for k, (x, y, height) in enumerate(((0.0, 0.0, 1.0), (0.22, 0.14, 0.82), (-0.2, 0.1, 0.72), (0.05, -0.2, 0.6),
                                        (-0.25, -0.18, 0.45))):
        points = plant.wander((x, y, 0.0), (x * 0.6, y * 0.6, 1.0), height, 5, 0.12, 0.3)
        plant.stem(points, 0.011, 0.005, "green_stem" if k % 2 else "straw_stem", 4)
        for n in range(11):
            share = 0.04 + n * 0.075
            plant.card("thistle_leaf", along(points, share), n * 2.4 + k, rng.uniform(0.2, 0.34) * (1.15 - share),
                       math.radians(rng.uniform(15, 45)), rng.uniform(0.5, 1.2), 1.1, rng.uniform(-0.5, 0.5))
        ends = [points[-1]]
        for turn in (0.6, 3.4):
            fork = along(points, 0.75)
            end = fork + Vector((math.cos(turn + k) * 0.13, math.sin(turn + k) * 0.13, rng.uniform(0.1, 0.18)))
            plant.stem([fork, end], 0.005, 0.0035, "green_stem", 3)
            ends.append(end)
        for end in ends:
            for turn in (0.0, 2.1, 4.2):
                plant.card("thistle_head", end - UP * 0.025, turn + k, rng.uniform(0.085, 0.12), math.radians(72), 0.0)
    return plant.mesh


def _umbel(plant, node, radius, rays):
    """Rays spreading from a node into a shallow dome, a cluster of dry seed on each tip."""
    rng = plant.rng
    for k in range(rays):
        heading = k * 2.4
        out = radius * math.sqrt((k + 0.6) / rays)
        tip = node + Vector((math.cos(heading) * out, math.sin(heading) * out,
                             radius * (1.0 - 0.7 * (out / radius) ** 2) * rng.uniform(0.8, 1.1)))
        middle = node.lerp(tip, 0.5) + Vector((0.0, 0.0, -radius * 0.08))
        plant.stem([node, middle, tip], 0.0055, 0.004, "straw_stem", 3)
        plant.flat("umbel_seed", tip, radius * rng.uniform(0.34, 0.52), tilt=rng.uniform(-0.3, 0.3), cup=-0.25)


def hogweed_dry():
    plant = Growth("hogweed")
    rng = plant.rng
    for x, y, height, umbel in ((0.0, 0.0, 1.72, 0.3), (0.3, 0.18, 1.34, 0.22), (-0.22, -0.14, 0.98, 0.18)):
        points = plant.wander((x, y, -0.03), (x * 0.3, y * 0.3, 1.0), height, 7, 0.07, 0.35)
        plant.stem(points, 0.026, 0.013, "straw_stem", 6)
        _umbel(plant, points[-1], umbel, 17)
        heading = rng.uniform(0, math.tau)
        for share in (0.45, 0.62, 0.78):
            heading += 2.3
            fork = along(points, share)
            reach = (1.0 - share) * height * 0.62
            end = fork + Vector((math.cos(heading) * reach * 0.6, math.sin(heading) * reach * 0.6, reach * 0.8))
            elbow = fork.lerp(end, 0.5) + Vector((math.cos(heading) * reach * 0.16, math.sin(heading) * reach * 0.16, 0))
            plant.stem([fork, elbow, end], 0.011, 0.006, "straw_stem", 4)
            _umbel(plant, end, umbel * 0.58, 9)
        for n in range(3):
            plant.card("thistle_leaf", along(points, 0.08 + 0.1 * n), heading + n * 2.0, rng.uniform(0.3, 0.45),
                       math.radians(5), 1.2, 1.6)
    clump(plant, (0.05, 0.0), 0.16, 0.34, 16, ("grass_straw", "grass_mixed"))
    return plant.mesh


MODELS = {
    "BrambleMoundA": bramble_mound_a,
    "BrambleMoundB": bramble_mound_b,
    "BrambleStrip": bramble_strip,
    "NettleBedLarge": nettle_bed_large,
    "DockPlants": dock_plants,
    "ThistleClump": thistle_clump,
    "HogweedDry": hogweed_dry,
}
