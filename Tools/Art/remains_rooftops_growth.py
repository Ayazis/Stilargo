"""What has taken to the roofs: a birch in a gutter, a crow's nest and the pigeons that sit in a row."""
import math
import random

from mathutils import Vector

from kit.props import at, lump, new_mesh, sheet, tube
from remains_rooftops_birds import PIGEON, _blade, FEATHERS, ROUNDED, add_bird
from remains_rooftops_parts import bar, merged_slots, moved
from remains_rooftops_plumage import plumage
from remains_rooftops_poses import PIGEON_PECKING, PIGEON_PREENING, PIGEON_SITTING
from remains_wild_saplings import _Sapling, _crooked

IRON = "RustedMetal"


def _gutter(mesh, length):
    """A length of half-round gutter along x, rusted through here and there."""
    def point(u, v):
        angle = math.pi * (1.0 + v)
        sag = math.sin(u * math.pi) * 0.012
        return Vector(((u - 0.5) * length, math.cos(angle) * 0.085, 0.09 + math.sin(angle) * 0.085 - sag))

    def kept(u, v):
        end = 0.02 + 0.03 * abs(math.sin(v * 23.0))
        return end < u < 1.0 - end and math.hypot((u - 0.78) * 4.0, v - 0.45) > 0.22

    sheet(mesh, (30, 9), point, kept, 0.005, IRON, (length, 0.27), stray=0.15)
    for y in (-0.085, 0.085):
        tube(mesh, [Vector((x / 10 * length, y, 0.091 - math.cos(x / 10 * math.pi) * 0.012))
                    for x in range(-5, 6)], 0.01, IRON, 6)
    for x in (-0.28, 0.26):
        bar(mesh, [(x, -0.09, 0.09), (x, -0.08, 0.03), (x, 0.0, 0.0), (x, 0.08, 0.03), (x, 0.11, 0.12)], 0.012, IRON)


def roof_sapling():
    tree = _Sapling("roof birch")
    mesh, rng = tree.mesh, tree.rng
    _gutter(mesh, 0.82)
    for i in range(16):
        x = -0.33 + i * 0.044
        lump(mesh, (x, rng.uniform(-0.03, 0.03), 0.045), (0.045, 0.055, 0.03),
             "Moss" if rng.random() < 0.6 else "GardenSoil", rng)
    for heading, height, radius in (((0.12, -0.05, 1.0), 1.36, 0.028), ((-0.55, 0.1, 1.0), 0.92, 0.016)):
        trunk = _crooked((-0.05, 0.0, 0.03), heading, height, 9, rng, wander=0.2, rise=0.3)
        tube(mesh, trunk, lambda share, r=radius: r + (0.003 - r) * share, "Bark", sides=7)
        for share in (0.38, 0.52, 0.66, 0.78, 0.9):
            start = trunk[int(share * (len(trunk) - 1))]
            out = (rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0.2, 0.9))
            branch = _crooked(start, out, height * 0.23 * (1.3 - share), 4, rng, wander=0.35, rise=0.2)
            tree.stem(branch, radius * (1.0 - share) + 0.003, 0.002)
            tree.clump(branch[-1], 0.11, 14)
            tree.clump(branch[2], 0.08, 6)
        tree.clump(trunk[-1], 0.12, 16)
    for side in (-1, 1):
        bar(mesh, [(-0.05, 0.0, 0.05), (side * 0.12, side * 0.085, 0.092), (side * 0.19, side * 0.095, 0.0)],
            0.006, "Bark")
    return merged_slots(mesh, {"BarkDark": "Bark", "GardenSoil": "Moss"})


def _twig(mesh, rng, radius, angle, height, length, thickness, material):
    """One stick laid roughly along the ring, its ends poking out."""
    radius *= 1.0 + 0.22 * math.cos(angle - 0.8)
    centre = Vector((math.cos(angle) * radius, math.sin(angle) * radius, height))
    lie = angle + math.pi / 2 + rng.gauss(0, 0.45)
    along = Vector((math.cos(lie), math.sin(lie), rng.gauss(0, 0.12))).normalized()
    points = []
    for share in (-0.5, -0.17, 0.17, 0.5):
        jolt = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.6, 0.6))) * length * 0.045
        here = centre + along * length * share + jolt
        here.z = max(thickness, here.z)
        points.append(here)
    tube(mesh, points, lambda share: thickness * (1.0 - 0.45 * share), material, sides=4)


def crow_nest():
    """A platform of swept sticks, higher round the outside only where they piled up, lined with straw."""
    mesh = new_mesh()
    rng = random.Random("nest")
    for i in range(150):
        layer = i / 150
        radius = abs(rng.gauss(0.215, 0.04))
        _twig(mesh, rng, radius, rng.uniform(0, math.tau), 0.015 + layer * rng.uniform(0.08, 0.19),
              rng.uniform(0.17, 0.33), rng.uniform(0.0045, 0.0095), rng.choice(("Timber", "BarkDark", "BarkDark")))
    for _ in range(14):
        _twig(mesh, rng, rng.uniform(0.22, 0.27), rng.uniform(0, math.tau), rng.uniform(0.03, 0.18),
              rng.uniform(0.32, 0.46), rng.uniform(0.005, 0.008), "BarkDark")
    for _ in range(70):
        _twig(mesh, rng, abs(rng.gauss(0.04, 0.07)), rng.uniform(0, math.tau), rng.uniform(0.06, 0.125),
              rng.uniform(0.09, 0.19), 0.0022, "Straw")
    slot = plumage("Crow")
    for _ in range(4):
        angle, radius = rng.uniform(0, math.tau), rng.uniform(0.04, 0.2)
        root = Vector((math.cos(angle) * radius, math.sin(angle) * radius, rng.uniform(0.15, 0.2)))
        lie = rng.uniform(0, math.tau)
        tip = root + Vector((math.cos(lie) * 0.13, math.sin(lie) * 0.13, rng.uniform(-0.01, 0.05)))
        _blade(mesh, (root, root.lerp(tip, 0.5) + Vector((0, 0, 0.02)), tip), 0.03, Vector((0, 0, 1)), slot,
               FEATHERS[0], ROUNDED)
    return mesh


# x, posture, turn about z (degrees): uneven gaps, not all looking the same way
ROW = ((-0.66, PIGEON_SITTING, 12), (-0.47, PIGEON_PREENING, -24), (-0.10, PIGEON_SITTING, 74),
       (0.33, PIGEON_PECKING, -48), (0.64, PIGEON_SITTING, -81))


def pigeons_row():
    mesh = new_mesh()
    slot = plumage("Pigeon")
    for x, posture, turn in ROW:
        with moved(mesh, at(x, 0, 0, rz=turn)):
            add_bird(mesh, PIGEON, posture, slot)
    return mesh
