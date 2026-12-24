"""Stumps and a torn-out root plate. The scanned stumps sit on a cut-out dome of forest floor that reads as a
shapeless shell, so the stumps are modelled: flared fluted bark, a splintered break, roots running into the ground."""
import math
import random

from mathutils import Vector, noise

from kit.aged_scan import Pose
from kit.foot_bank import foot_bank
from kit.props import at, lump, new_mesh, tube
from remains_rooms_moulding import skin
from remains_rooms_sheets import plain_sheet
from remains_wild_plants import moss_on_faces
from remains_wild_scans import dead_wood, decimated, merge, scan_mesh

AROUND = 44


def _bark():
    return plain_sheet("StumpBark", (0.27, 0.22, 0.155), 0.08, texture_set="pine_bark", dirt_share=0.3)


def _heartwood():
    return plain_sheet("StumpWood", (0.38, 0.32, 0.22), 0.1, texture_set="grey_boards", dirt_share=0.45)


def _soil():
    return plain_sheet("RootSoil", (0.24, 0.175, 0.11), 0.04, texture_set="farm_soil", dirt_share=0.3)


def _trunk_ring(radius, z, seed, flare):
    """One level of the trunk: fluted by the bark's ridges, spreading into buttresses near the ground."""
    ring = []
    for k in range(AROUND):
        angle = math.tau * k / AROUND
        lobes = max(0.0, math.sin(angle * 5.0 + seed)) ** 2 + 0.4 * max(0.0, math.sin(angle * 3.0 - seed))
        ridge = 0.022 * abs(noise.noise(Vector((angle * 7.0, z * 2.0, seed))))
        reach = radius * (1.0 + flare * lobes * math.exp(-max(z, 0.0) / 0.1)) + ridge
        ring.append(Vector((math.cos(angle) * reach, math.sin(angle) * reach, z)))
    return ring


def _break(radius, height, jag, seed):
    """The torn rim of the trunk: splinters standing where the fibres held."""
    ring = _trunk_ring(radius, height, seed, 0.0)
    for k, point in enumerate(ring):
        angle = math.tau * k / AROUND
        spike = max(0.0, noise.noise(Vector((k * 0.55, seed * 3.0, 0.0)))) * jag * 2.2
        point.z = height + math.cos(angle - seed) * jag * 0.7 + spike
    return ring


def _trunk(mesh, radius, height, seed, hollow):
    levels = (-0.05, 0.02, 0.07, 0.15, height * 0.6)
    outer = [_trunk_ring(radius * (1.06 - 0.1 * max(z, 0.0) / height), z, seed, 0.7) for z in levels]
    rim = _break(radius * 0.95, height, 0.09, seed)
    skin(mesh, outer + [rim], _bark(), caps=(False, False))
    if hollow:
        _rotten_heart(mesh, rim, radius, height, seed)
    else:
        _snapped_top(mesh, rim, radius, height, seed)


def _scaled(rim, share, z, seed, rough):
    return [Vector((p.x * share, p.y * share, z + noise.noise(Vector((p.x * 14.0, p.y * 14.0, seed))) * rough))
            for p in rim]


def _rotten_heart(mesh, rim, radius, height, seed):
    """The middle rotted out: a ring of pale wood round a dark pit."""
    lip = [Vector((p.x * 0.84, p.y * 0.84, p.z - 0.012)) for p in rim]
    skin(mesh, [rim, lip], _heartwood(), caps=(False, False))
    deep = _scaled(rim, 0.55, height * 0.35, seed, 0.06)
    skin(mesh, [lip, deep], _bark(), caps=(False, False))
    skin(mesh, [deep, _scaled(rim, 0.05, height * 0.32, seed, 0.03)], _soil(), caps=(False, True))


def _snapped_top(mesh, rim, radius, height, seed):
    inner = [Vector((p.x * 0.82, p.y * 0.82, height + (p.z - height) * 0.5)) for p in rim]
    skin(mesh, [rim, inner, _scaled(rim, 0.45, height + 0.02, seed, 0.05),
                _scaled(rim, 0.04, height + 0.04, seed, 0.02)], _heartwood(), caps=(False, True))


def _root(mesh, rng, heading, radius, thick):
    reach = rng.uniform(0.35, 0.55)
    out = Vector((math.cos(heading), math.sin(heading), 0.0))
    side = Vector((-out.y, out.x, 0.0)) * rng.uniform(-0.12, 0.12)
    path = [out * radius * 0.75 + Vector((0, 0, 0.11)), out * (radius + reach * 0.35) + side + Vector((0, 0, 0.05)),
            out * (radius + reach * 0.7) - side * 0.7 + Vector((0, 0, 0.025)),
            out * (radius + reach) + side * 0.6 + Vector((0, 0, -0.04))]
    tube(mesh, path, lambda along: thick * (1.0 - 0.8 * along), _bark(), sides=8)


def _stump(name, radius, height, hollow):
    rng = random.Random(name)
    seed = rng.uniform(1.0, 5.0)
    mesh = new_mesh()
    _trunk(mesh, radius, height, seed, hollow)
    for k in range(6):
        _root(mesh, rng, math.tau * k / 6 + rng.uniform(-0.3, 0.3), radius, rng.uniform(0.055, 0.09))
    foot_bank(mesh, (radius * 2.0, radius * 2.0), name, reach=0.16, height=0.05, tufts=30)
    return mesh


def stump_mossy():
    mesh = _stump("StumpMossy", 0.3, 0.46, False)
    moss_on_faces(mesh, 70, 41, below=0.6, patch=(9, 0.05))
    return mesh


def stump_rotten():
    mesh = _stump("StumpRotten", 0.34, 0.36, True)
    moss_on_faces(mesh, 10, 43, below=0.15)
    return mesh


# ---------------------------------------------------------------- the torn root plate

PLATE_RADIUS, PLATE_LEAN = 1.05, 16.0
PLATE_CENTRE = (0.0, 0.35, 0.78)


def _plate_ring(share, depth, seed):
    """A level of the upright plate, ragged at the rim; local Z is its thickness."""
    ring = []
    for k in range(36):
        angle = math.tau * k / 36
        ragged = 1.0 + 0.22 * noise.noise(Vector((math.cos(angle) * 2.2, math.sin(angle) * 2.2, seed)))
        reach = PLATE_RADIUS * share * ragged
        bumps = 0.09 * noise.noise(Vector((math.cos(angle) * share * 4.0, math.sin(angle) * share * 4.0, depth * 7.0)))
        ring.append(Vector((math.cos(angle) * reach, math.sin(angle) * reach * 0.85, depth + bumps)))
    return ring


def _plate(mesh, place):
    """The slab of earth the roots lifted: clinging soil in front, the old turf behind."""
    front = [(0.12, 0.25), (0.45, 0.2), (0.8, 0.14), (1.0, 0.02)]
    back = [(1.0, -0.1), (0.75, -0.18), (0.4, -0.2), (0.1, -0.21)]
    skin(mesh, [_plate_ring(s, d, 1.0) for s, d in reversed(front)], _soil(), place, caps=(False, True))
    skin(mesh, [_plate_ring(s, d, 1.0) for s, d in reversed([(1.0, 0.02)] + back)], "GardenSoil", place,
         caps=(True, False))


def _plate_roots(mesh, rng, place):
    """Roots bursting out of the face and reaching past the rim, broken off."""
    for k in range(15):
        heading = math.tau * k / 15 + rng.uniform(-0.2, 0.2)
        reach = rng.uniform(0.9, 1.45)
        out = Vector((math.cos(heading), math.sin(heading) * 0.85, 0.0))
        side = Vector((-out.y, out.x, 0.0))
        points = []
        for step in range(8):
            share = step / 7
            wander = side * math.sin(share * 5.0 + k) * 0.11 * share
            lift = 0.32 - 0.2 * share + 0.16 * math.sin(share * 3.0 + k * 2.0) * share
            spot = place @ (out * (0.12 + reach * share) + wander + Vector((0.0, 0.0, lift)))
            points.append(Vector((spot.x, spot.y, max(spot.z, 0.02))))
        thick = rng.uniform(0.05, 0.11)
        tube(mesh, points, lambda along: thick * (1.0 - 0.85 * along), _bark(), sides=7)


def _clods(mesh, rng, centre, spread, count, sizes):
    for _ in range(count):
        size = rng.uniform(*sizes)
        x, y = centre[0] + rng.gauss(0.0, spread[0]), centre[1] + rng.gauss(0.0, spread[1])
        lump(mesh, (x, y, size * 0.25), (size, size * rng.uniform(0.7, 1.2), size * 0.6), _soil(), rng, 0.4)


def _crater(mesh, rng):
    """The hole the plate left: a ragged bank of thrown-up earth round dark wet ground."""
    wet = plain_sheet("CraterWater", (0.12, 0.095, 0.06), 0.25, texture_set="farm_soil", dirt_share=0.4)

    def ring(share, z):
        return [Vector((math.cos(a) * 0.95 * share * r, -0.55 + math.sin(a) * 0.68 * share * r, z))
                for k in range(36) for a in [math.tau * k / 36]
                for r in [1.0 + 0.2 * noise.noise(Vector((math.cos(a) * 3.0, math.sin(a) * 3.0, 2.0)))]]

    skin(mesh, [ring(1.35, -0.03), ring(1.1, 0.14), ring(0.95, 0.12), ring(0.74, 0.012)], _soil(), caps=(False, False))
    skin(mesh, [ring(0.74, 0.012), ring(0.02, 0.015)], wet, caps=(False, True))
    _clods(mesh, rng, (0.0, -1.3), (0.55, 0.12), 24, (0.05, 0.14))


def roots_torn():
    rng = random.Random("roots torn")
    mesh = new_mesh()
    place = at(*PLATE_CENTRE) @ at(rx=90.0 - PLATE_LEAN)
    _plate(mesh, place)
    cluster = decimated(scan_mesh("RootsTorn", "root_cluster_01", dead_wood, damage=0.45, height=0.6,
                                  pose=Pose()), 9000)
    merge(mesh, cluster, place @ at(z=0.2) @ at(rx=0.0, rz=40.0))
    _plate_roots(mesh, rng, place)
    tube(mesh, [Vector((0.0, 0.42, 0.62)), Vector((0.1, 0.85, 0.42)), Vector((0.22, 1.55, 0.3)),
                Vector((0.3, 2.05, 0.28))], lambda along: 0.28 - 0.08 * along, _bark(), sides=14)
    _clods(mesh, rng, (0.0, 0.05), (0.6, 0.2), 26, (0.07, 0.2))
    _crater(mesh, rng)
    foot_bank(mesh, (2.0, 0.6), "roots torn", reach=0.2, height=0.07, centre=(0.0, 0.5), tufts=45)
    moss_on_faces(mesh, 30, 47)
    return mesh


MODELS = {
    "StumpMossy": stump_mossy,
    "StumpRotten": stump_rotten,
    "RootsTorn": roots_torn,
}
