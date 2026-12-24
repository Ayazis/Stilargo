"""Self-sown young trees with crooked, leaning trunks and crowns of leaf sprays."""
import math
from typing import NamedTuple

from mathutils import Vector

from remains_growth_geometry import Growth, along
from remains_growth_grass import MIXED_TUFT, clump


class Species(NamedTuple):
    spray: str
    bark: str
    spray_length: tuple
    droop: float  # how far a spray bows over, radians


BIRCH = Species("birch_spray", "birch_bark", (0.3, 0.46), 1.1)
ASH = Species("ash_spray", "grey_bark", (0.36, 0.54), 0.8)
WILLOW = Species("willow_spray", "grey_bark", (0.36, 0.56), 1.4)


def _crown_clump(plant, species, centre, radius, sprays):
    """Sprays round the end of a twig, most of them bowing outwards so the camera above sees their faces."""
    rng = plant.rng
    for _ in range(sprays):
        out = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 0.8))).normalized()
        foot = Vector(centre) + out * radius * rng.uniform(0.0, 0.75)
        plant.card(species.spray, foot, math.atan2(out.y, out.x), rng.uniform(*species.spray_length),
                   math.radians(rng.uniform(5, 70)) + out.z * 0.4, rng.uniform(0.2, species.droop), 1.0,
                   rng.uniform(-0.6, 0.6))


def _boughs(plant, species, trunk, shares, length, radius, sprays):
    rng = plant.rng
    heading = rng.uniform(0, math.tau)
    for share in shares:
        heading += rng.uniform(1.7, 3.0)
        out = (math.cos(heading), math.sin(heading), rng.uniform(0.25, 0.9))
        branch = plant.wander(along(trunk, share), out, length * rng.uniform(0.7, 1.2) * (1.35 - share * 0.7), 4,
                              0.3, 0.14)
        plant.stem(branch, radius * (1.15 - share), 0.006, species.bark, 4)
        _crown_clump(plant, species, branch[-1], 0.3, sprays)
        _crown_clump(plant, species, along(branch, 0.55), 0.24, sprays // 2)


def _trunk(plant, species, start, lean, height, radius):
    points = plant.wander(start, lean, height, 9, 0.16, 0.24)
    plant.stem(points, radius, radius * 0.18, species.bark, 6)
    return points


def _foot(plant, spots):
    for x, y in spots:
        clump(plant, (x, y), 0.07, 0.32, 8, MIXED_TUFT)


def young_birch():
    plant = Growth("birch")
    trunk = _trunk(plant, BIRCH, (0, 0, -0.05), (0.22, 0.05, 1.0), 3.5, 0.06)
    _boughs(plant, BIRCH, trunk, (0.34, 0.45, 0.56, 0.68, 0.79, 0.9), 1.1, 0.035, 17)
    _crown_clump(plant, BIRCH, trunk[-1], 0.3, 22)
    second = _trunk(plant, BIRCH, (0.06, 0.02, -0.05), (-0.45, 0.2, 1.0), 2.3, 0.034)
    _boughs(plant, BIRCH, second, (0.55, 0.75), 0.7, 0.022, 13)
    _crown_clump(plant, BIRCH, second[-1], 0.22, 14)
    _foot(plant, ((0.14, -0.1), (-0.15, 0.06)))
    return plant.mesh


def young_ash():
    plant = Growth("ash")
    trunk = _trunk(plant, ASH, (0, 0, -0.05), (-0.14, 0.1, 1.0), 2.9, 0.07)
    fork = _trunk(plant, ASH, trunk[3], (0.75, -0.25, 0.8), 1.8, 0.04)
    _boughs(plant, ASH, trunk, (0.46, 0.6, 0.74, 0.88), 1.25, 0.042, 18)
    _boughs(plant, ASH, fork, (0.5, 0.8), 0.8, 0.026, 15)
    for end in (trunk[-1], fork[-1]):
        _crown_clump(plant, ASH, end, 0.32, 24)
    _foot(plant, ((0.15, 0.08), (-0.12, -0.12)))
    return plant.mesh


def young_willow_bush():
    plant = Growth("willow")
    stems = ((0.2, 0.55, 2.8, 0.045), (1.5, 1.1, 1.7, 0.032), (2.7, 0.35, 3.5, 0.048), (3.9, 1.2, 1.6, 0.03),
             (5.1, 0.75, 2.2, 0.036))
    for heading, lean, height, radius in stems:
        out = (math.cos(heading) * lean, math.sin(heading) * lean, 1.0)
        start = Vector((math.cos(heading) * 0.12, math.sin(heading) * 0.12, -0.05))
        trunk = _trunk(plant, WILLOW, start, out, height, radius)
        _boughs(plant, WILLOW, trunk, (0.4, 0.62, 0.82), 0.85, radius * 0.6, 13)
        _crown_clump(plant, WILLOW, trunk[-1], 0.24, 15)
    for k in range(9):
        heading = k * 2.4
        spot = Vector((math.cos(heading) * 0.45, math.sin(heading) * 0.45, plant.rng.uniform(0.25, 0.8)))
        _crown_clump(plant, WILLOW, spot, 0.2, 3)
    _foot(plant, ((0.35, -0.3), (-0.4, 0.25), (-0.15, -0.4)))
    return plant.mesh


MODELS = {
    "YoungBirch": young_birch,
    "YoungAsh": young_ash,
    "YoungWillowBush": young_willow_bush,
}
