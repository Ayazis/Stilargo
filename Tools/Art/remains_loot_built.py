"""The built finds: knife, bandage and blanket rolls, bottles, open cans, ammunition and pebbles.

Each function fills a zoned mesh (remains_loot_painted) with faces in `slot`; the zone numbers index the finish tuple
beside it."""
import math
import random

import bmesh
from mathutils import Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX
from kit.props import at, lathe, lump, new_mesh, sheet, tube
from remains_loot_painted import Finish, zone, zoned_mesh
from remains_loot_pieces import centre_on_floor, drop, merge, nest


def _quad(mesh, verts, slot):
    face = mesh.bm.faces.new(verts)
    face.material_index = MATERIAL_INDEX[slot]
    return face


def _loft(mesh, rings, slot):
    """Joins rings of equally many points into a closed skin with capped ends."""
    built = [[mesh.bm.verts.new(point) for point in ring] for ring in rings]
    for near, far in zip(built, built[1:]):
        for i in range(len(near)):
            j = (i + 1) % len(near)
            _quad(mesh, [near[i], near[j], far[j], far[i]], slot)
    _quad(mesh, list(reversed(built[0])), slot)
    _quad(mesh, built[-1], slot)


# ---------------------------------------------------------------- knife

STEEL, GRIP_WOOD, LEATHER = 0, 1, 2
KNIFE_FINISHES = (Finish((0.36, 0.35, 0.34), 0.55, 0.85),
                  Finish((0.22, 0.14, 0.08), 0.3),
                  Finish((0.27, 0.16, 0.09), 0.35))
BLADE_LENGTH, GRIP_LENGTH = 0.172, 0.118
GRIP_HALF = (0.0145, 0.0095)  # half width and half thickness of the grip's oval
SPINE_HALF = 0.0026
# (share of the blade's length, spine y, grind y, edge y): a clip point.
BLADE_STATIONS = ((0.0, 0.013, -0.002, -0.014), (0.30, 0.013, -0.003, -0.016), (0.55, 0.013, -0.004, -0.0175),
                  (0.66, 0.0115, -0.004, -0.0172), (0.78, 0.0065, -0.004, -0.0150), (0.88, 0.0045, -0.003, -0.0105),
                  (0.95, 0.0035, -0.001, -0.0055), (1.0, 0.0030, 0.0028, 0.0026))


def _blade_ring(x, spine, grind, edge, thickness):
    return [(x, spine, thickness * 0.6), (x, grind, thickness), (x, edge, 0.00015),
            (x, grind, -thickness), (x, spine, -thickness * 0.6)]


def _grip_point(x, angle, swell):
    scale = 1.0 + swell * math.sin(math.pi * min(max(-x / GRIP_LENGTH, 0.0), 1.0))
    return Vector((x, GRIP_HALF[0] * scale * math.cos(angle), GRIP_HALF[1] * scale * math.sin(angle)))


def _wrap(mesh, slot, turns, width, start, end):
    """A leather strip wound round the grip, each turn riding a little over the last."""
    steps = turns * 18
    previous = None
    for i in range(steps + 1):
        angle = i / 18 * math.tau
        x = start + (end - start) * i / steps
        row = []
        for share, rise in ((-0.5, 0.0002), (-0.15, 0.0010), (0.5, 0.0024)):
            point = _grip_point(x + share * width, angle, 0.10)
            outward = Vector((0.0, point.y, point.z)).normalized()
            row.append(mesh.bm.verts.new(point + outward * rise))
        if previous:
            for k in range(2):
                _quad(mesh, [previous[k], row[k], row[k + 1], previous[k + 1]], slot)
        previous = row


def knife(slot):
    mesh = zoned_mesh()
    with zone(mesh, STEEL):
        rings = [_blade_ring(share * BLADE_LENGTH, spine, grind, edge, SPINE_HALF * (1.0 - 0.75 * share ** 3))
                 for share, spine, grind, edge in BLADE_STATIONS]
        _loft(mesh, rings, slot)
        guard = [[(x, 0.024 * scale * math.cos(a), 0.0125 * scale * math.sin(a))
                  for a in (i / 20 * math.tau for i in range(20))]
                 for x, scale in ((-0.008, 0.85), (-0.006, 1.0), (-0.001, 1.0), (0.001, 0.85))]
        _loft(mesh, guard, slot)
        pommel = [[_grip_point(-GRIP_LENGTH, i / 20 * math.tau, 0.0) * 1.0
                   + Vector((x, 0.0, 0.0)) for i in range(20)] for x in (0.0, -0.004)]
        cap = [Vector((-GRIP_LENGTH - 0.013, p.y * 0.7, p.z * 0.7)) for p in pommel[1]]
        _loft(mesh, pommel + [cap], slot)
    with zone(mesh, GRIP_WOOD):
        core = [[_grip_point(x, i / 20 * math.tau, 0.10) for i in range(20)]
                for x in (-0.007 - (GRIP_LENGTH - 0.007) * s / 6 for s in range(7))]
        _loft(mesh, core, slot)
    with zone(mesh, LEATHER):
        _wrap(mesh, slot, turns=9, width=0.0125, start=-0.022, end=-GRIP_LENGTH + 0.012)
    return _laid_down(mesh, pitch=4.4, turn=8.0)


def _laid_down(mesh, pitch, turn):
    """Tilted so grip and point both touch the floor, turned, centred and set on it."""
    bmesh.ops.transform(mesh.bm, matrix=at(ry=pitch, rz=turn), verts=mesh.bm.verts)
    centre_on_floor(mesh)
    return mesh


# ---------------------------------------------------------------- rolled cloth

def _spiral(core, outer, pitch, tail, steps=22):
    """(x, z) points of a roll lying on the floor that ends underneath and trails off along +X."""
    turns = math.floor((outer - core) / pitch)
    total = turns * math.tau
    count = int(turns * steps)
    points = []
    for i in range(count + 1):
        theta = total * i / count
        radius = core + pitch * theta / math.tau
        angle = -math.pi / 2 - total + theta
        points.append((radius * math.cos(angle), outer + radius * math.sin(angle) - (outer - core - turns * pitch)))
    end_x, end_z = points[-1]
    for i in range(1, 15):
        share = i / 14
        lift = max(0.0, math.sin(share * math.pi * 2.4)) * pitch * 1.6 * share
        points.append((end_x + tail * share, end_z * (1.0 - min(1.0, share * 3.0)) + lift))
    return points


def _rolled(mesh, slot, width, profile, thickness, seed, columns=6):
    """A closed cloth strip along `profile`, `width` across Y, its edges frayed."""
    rng = random.Random(f"roll {seed}")
    rows = []
    for i, (x, z) in enumerate(profile):
        ahead = Vector((profile[min(i + 1, len(profile) - 1)][0] - profile[max(i - 1, 0)][0], 0.0,
                        profile[min(i + 1, len(profile) - 1)][1] - profile[max(i - 1, 0)][1])).normalized()
        normal = Vector((-ahead.z, 0.0, ahead.x)) * (thickness / 2)
        drift = noise.noise(Vector((i * 0.07, seed, 0.0))) * width * 0.04
        top, bottom = [], []
        for k in range(columns + 1):
            share = k / columns - 0.5
            fray = rng.uniform(-0.025, 0.025) * width if k in (0, columns) else 0.0
            sag = noise.noise(Vector((i * 0.21, k * 0.6, seed))) * thickness * 0.7
            point = Vector((x, share * width + drift + fray, z + thickness / 2 + sag))
            top.append(mesh.bm.verts.new(point + normal))
            bottom.append(mesh.bm.verts.new(point - normal))
        rows.append((top, bottom))
    for (top, bottom), (next_top, next_bottom) in zip(rows, rows[1:]):
        for k in range(columns):
            _quad(mesh, [top[k], top[k + 1], next_top[k + 1], next_top[k]], slot)
            _quad(mesh, [bottom[k], next_bottom[k], next_bottom[k + 1], bottom[k + 1]], slot)
        for k in (0, columns):
            _quad(mesh, [top[k], next_top[k], next_bottom[k], bottom[k]], slot)
    for top, bottom in (rows[0], rows[-1]):
        for k in range(columns):
            _quad(mesh, [top[k], bottom[k], bottom[k + 1], top[k + 1]], slot)


GAUZE = 0
BANDAGE_FINISHES = (Finish((0.73, 0.712, 0.68), 0.12, texture=None),)
BANDAGE_TURN = -20.0


def bandage(slot):
    mesh = zoned_mesh()
    with zone(mesh, GAUZE):
        _rolled(mesh, slot, 0.058, _spiral(0.006, 0.030, 0.0025, 0.14), 0.0016, seed=3)
    return _laid_down(mesh, pitch=0.0, turn=BANDAGE_TURN)


WOOL, STRAP = 0, 1
BLANKET_FINISHES = (Finish((0.34, 0.33, 0.25), 0.08, texture="hessian_230", metres=0.25),
                    Finish((0.20, 0.13, 0.08), 0.3))


def blanket_roll(slot):
    mesh = zoned_mesh()
    outer = 0.105
    with zone(mesh, WOOL):
        _rolled(mesh, slot, 0.56, _spiral(0.022, outer, 0.016, 0.13), 0.012, seed=8, columns=14)
    with zone(mesh, STRAP):
        for y in (-0.16, 0.17):
            ring = [(math.cos(a) * (outer + 0.001), y, outer + math.sin(a) * (outer + 0.001))
                    for a in (i / 28 * math.tau for i in range(28))]
            tube(mesh, ring, 0.0075, slot, sides=6, closed=True)
    return mesh


# ---------------------------------------------------------------- pill bottles

AMBER, WHITE_PLASTIC, CAP, PAPER, PILL = 0, 1, 2, 3, 4
PILL_FINISHES = (Finish((0.30, 0.16, 0.05), 0.75), Finish((0.72, 0.71, 0.65), 0.55),
                 Finish((0.55, 0.55, 0.50), 0.5), Finish((0.66, 0.60, 0.45), 0.12),
                 Finish((0.80, 0.77, 0.68), 0.25))


def _label(mesh, slot, radius, bottom, top, seed):
    """A paper label wound most of the way round, chipped at the rims and torn through."""
    columns, rows = 30, 8
    grid = [[mesh.bm.verts.new((radius * math.cos(a), radius * math.sin(a), bottom + (top - bottom) * r / rows))
             for a in (-2.6 + 5.0 * c / columns for c in range(columns + 1))] for r in range(rows + 1)]
    for r in range(rows):
        for c in range(columns):
            torn = noise.noise(Vector((c * 0.3, r * 0.45, seed)))
            chipped = (r in (0, rows - 1) or c in (0, columns - 1)) and torn > 0.0
            if torn > 0.38 or chipped:
                continue
            _quad(mesh, [grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]], slot)
    bmesh.ops.delete(mesh.bm, geom=[v for row in grid for v in row if not v.link_faces], context="VERTS")


def _pill_bottle(slot, radius, height, body_zone, seed, is_open=False):
    mesh = zoned_mesh()
    neck = radius * 0.72
    with zone(mesh, body_zone):
        profile = [(0.0, 0.003), (radius - 0.003, 0.0), (radius, 0.004), (radius, height * 0.78),
                   (radius * 0.94, height * 0.83), (neck, height * 0.89), (neck, height * 0.96), (0.0, height * 0.96)]
        lathe(mesh, profile, slot, sides=24)
    if not is_open:
        with zone(mesh, CAP):
            cap = neck * 1.14
            lathe(mesh, [(0.0, height * 0.9), (cap, height * 0.9), (cap, height * 1.06), (cap * 0.9, height * 1.09),
                         (0.0, height * 1.09)], slot, sides=24)
    with zone(mesh, PAPER):
        _label(mesh, slot, radius + 0.0006, height * 0.2, height * 0.66, seed)
    return mesh


def _pill(slot):
    mesh = zoned_mesh()
    with zone(mesh, PILL):
        lathe(mesh, [(0.0, 0.0), (0.0042, 0.0008), (0.0052, 0.0024), (0.0042, 0.004), (0.0, 0.0048)], slot, sides=10)
    return mesh


def pill_bottles(slot):
    mesh = zoned_mesh()
    merge(mesh, _pill_bottle(slot, 0.024, 0.085, AMBER, 1), at(-0.05, 0.02, rz=-40))
    merge(mesh, _pill_bottle(slot, 0.031, 0.10, WHITE_PLASTIC, 2), at(0.015, 0.055, rz=20))
    merge(mesh, _pill_bottle(slot, 0.02, 0.07, WHITE_PLASTIC, 3), at(0.06, -0.005, rz=-10))
    drop(mesh, _pill_bottle(slot, 0.023, 0.08, AMBER, 4, is_open=True), at(-0.01, -0.06, 0.03, ry=90, rz=-18))
    rng = random.Random("pills")
    pill = _pill(slot)
    for _ in range(14):
        x, y = 0.075 + rng.gauss(0.0, 0.022), -0.085 + rng.gauss(0.0, 0.016)
        drop(mesh, pill, at(x, y, rx=rng.uniform(-12, 12), rz=rng.uniform(0, 360)))
    return mesh


# ---------------------------------------------------------------- throwing bottle

BOTTLE_GLASS, RAG = 0, 1
THROWING_FINISHES = (Finish((0.10, 0.17, 0.09), 0.85),
                     Finish((0.55, 0.50, 0.40), 0.08, texture="hessian_230", metres=0.12))


def throwing_bottle(slot):
    mesh = zoned_mesh()
    radius = 0.038
    bottle = zoned_mesh()
    with zone(bottle, BOTTLE_GLASS):
        lathe(bottle, [(0.0, 0.012), (radius * 0.6, 0.004), (radius - 0.004, 0.0), (radius, 0.008), (radius, 0.17),
                       (radius * 0.93, 0.19), (radius * 0.62, 0.213), (0.0145, 0.232), (0.0138, 0.284),
                       (0.0165, 0.286), (0.0165, 0.298), (0.0, 0.298)], slot, sides=32)
    merge(mesh, bottle, at(-0.149, 0.0, radius, ry=90))
    with zone(mesh, RAG):
        tube(mesh, [(0.135, 0.0, radius), (0.158, 0.001, radius - 0.004), (0.168, -0.004, 0.022)],
             lambda s: 0.0115 + 0.003 * math.sin(s * 9.0), slot, sides=9)

        def cloth(u, v):
            fold = math.sin(v * 9.0 + u * 3.0) * 0.006 * u
            reach = 0.162 + 0.105 * u
            spread = (v - 0.5) * (0.022 + 0.06 * u)
            drape = 0.028 * max(0.0, 1.0 - u * 2.6)
            return Vector((reach, spread - 0.035 * u * u, 0.004 + drape + fold + 0.006 * u * abs(math.cos(v * 7.0))))

        sheet(mesh, (12, 10), cloth, lambda u, v: u < 0.86 + 0.14 * noise.noise(Vector((v * 6.0, 0.0, 0.0))),
              0.0018, slot, (0.1, 0.08))
    return _laid_down(mesh, pitch=0.0, turn=-14.0)


# ---------------------------------------------------------------- ammunition

BRASS, COPPER, SOOT = 0, 1, 2
AMMO_FINISHES = (Finish((0.62, 0.48, 0.22), 0.55, 0.95), Finish((0.55, 0.30, 0.18), 0.5, 0.95),
                 Finish((0.13, 0.11, 0.08), 0.2, 0.2))
RIM, BODY, NECK = 0.0072, 0.0064, 0.0045
CASE_LENGTH, ROUND_LENGTH = 0.054, 0.076


def _case_profile(mouth):
    return [(0.0, 0.001), (RIM, 0.0), (RIM, 0.0016), (BODY * 0.85, 0.0024), (BODY * 0.85, 0.0038), (BODY, 0.005),
            (BODY * 0.95, 0.039), (NECK, 0.044), (NECK, CASE_LENGTH)] + mouth


def _round(slot):
    mesh = zoned_mesh()
    with zone(mesh, BRASS):
        lathe(mesh, _case_profile([(0.0, CASE_LENGTH)]), slot, sides=14)
    with zone(mesh, COPPER):
        lathe(mesh, [(0.0, 0.052), (NECK * 0.9, 0.0535), (NECK * 0.88, 0.060), (NECK * 0.68, 0.068),
                     (NECK * 0.3, 0.0745), (0.0, ROUND_LENGTH)], slot, sides=14)
    return mesh


def _spent_case(slot):
    """Open mouthed: the wall turns in and runs down to a scorched floor."""
    mesh = zoned_mesh()
    with zone(mesh, BRASS):
        lathe(mesh, _case_profile([(NECK - 0.0007, CASE_LENGTH), (NECK - 0.0007, 0.042), (BODY * 0.78, 0.036),
                                   (BODY * 0.78, 0.02), (0.0, 0.02)]), slot, sides=14)
    layer = mesh.bm.faces.layers.int["loot_zone"]
    for face in mesh.bm.faces:
        if max(v.co.z for v in face.verts) <= 0.021 and min(v.co.z for v in face.verts) >= 0.019:
            face[layer] = SOOT
    return mesh


def _scatter(mesh, piece, count, seed, spread, length):
    """Lays `count` copies down, each resting on rim and neck, none through another."""
    rng = random.Random(seed)
    taken = []
    lean = math.degrees(math.atan2(RIM - NECK, CASE_LENGTH))
    while len(taken) < count:
        x, y = rng.gauss(0.0, spread[0]), rng.gauss(0.0, spread[1])
        yaw = rng.uniform(-60.0, 60.0) + rng.choice((0.0, 180.0))
        along = Vector((math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0.0))
        points = [Vector((x, y, 0.0)) + along * length * (share - 0.5) for share in (0.0, 0.25, 0.5, 0.75, 1.0)]
        if any((a - b).length < RIM * 2.1 for a in points for other in taken for b in other):
            continue
        taken.append(points)
        matrix = at(x, y, RIM, rz=yaw) @ at(ry=90.0 + lean) @ Matrix.Translation((0.0, 0.0, -length / 2))
        merge(mesh, piece, matrix)


def cartridges(slot):
    mesh = zoned_mesh()
    piece = _round(slot)
    _scatter(mesh, piece, 12, "rounds", (0.05, 0.035), ROUND_LENGTH)
    for x, y in ((-0.13, 0.02), (0.115, -0.07)):
        merge(mesh, piece, at(x, y))
    return mesh


def shell_cases(slot):
    mesh = zoned_mesh()
    _scatter(mesh, _spent_case(slot), 16, "spent", (0.09, 0.06), CASE_LENGTH)
    return mesh


# ---------------------------------------------------------------- open cans

TIN, TIN_INSIDE = 0, 1
CAN_FINISHES = (Finish((0.52, 0.48, 0.44), 0.4, 0.7, texture="rusty_metal_04", metres=0.25),
                Finish((0.20, 0.13, 0.08), 0.2, 0.3))


def open_can(slot, radius=0.042, height=0.108):
    """An emptied tin: ribbed wall, ragged mouth, the lid still hanging by a tongue."""
    mesh = zoned_mesh()
    inner = radius - 0.0012
    ribs = [(radius + (0.0012 if i % 2 else 0.0), height * (0.18 + 0.08 * i)) for i in range(9)]
    with zone(mesh, TIN):
        lathe(mesh, [(0.0, 0.004), (radius - 0.004, 0.002), (radius + 0.0014, 0.0), (radius, 0.006)] + ribs
              + [(radius, height), (radius + 0.0014, height + 0.002), (inner, height + 0.001), (inner, 0.008),
                 (0.0, 0.008)], slot, sides=32)
    layer = mesh.bm.faces.layers.int["loot_zone"]
    for vert in mesh.bm.verts:
        if vert.co.z > height - 0.001:
            angle = math.atan2(vert.co.y, vert.co.x)
            vert.co.z += noise.noise(Vector((angle * 2.5, radius * 90, 0.0))) * 0.007
    for face in mesh.bm.faces:
        centre = face.calc_center_median()
        if Vector((centre.x, centre.y)).length < inner + 0.0003 and centre.z > 0.007:
            face[layer] = TIN_INSIDE
    with zone(mesh, TIN):
        lid = [(0.0, 0.0), (inner * 0.97, 0.0), (inner * 0.99, 0.0012), (0.0, 0.0012)]
        hinge = Matrix.Translation((-radius, 0.0, height + 0.001))
        lathe(mesh, lid, slot, matrix=hinge @ at(ry=-112) @ Matrix.Translation((radius, 0.0, 0.0)), sides=28)
    return mesh


# ---------------------------------------------------------------- pebbles

PEBBLE_NESTING = 0.55  # share of its height a stone settles into the gaps below
PEBBLE_FINISHES = (Finish((0.34, 0.35, 0.34), 0.2, texture="rock_pitted_mossy", metres=0.5),
                   Finish((0.33, 0.32, 0.29), 0.2, texture="worn_rock_natural_01", metres=0.3),
                   Finish((0.27, 0.28, 0.30), 0.3, texture="worn_rock_natural_01", metres=0.25))


def _pebble(slot, size, seed):
    mesh = zoned_mesh()
    with zone(mesh, seed % len(PEBBLE_FINISHES)):
        made = bmesh.ops.create_icosphere(mesh.bm, subdivisions=3, radius=0.5)
        for vert in made["verts"]:
            swell = 1.0 + noise.noise(vert.co * 2.1 + Vector((seed, 0.0, 0.0))) * 0.55
            vert.co = Vector((vert.co.x * size[0], vert.co.y * size[1], vert.co.z * size[2])) * swell
        for face in {face for vert in made["verts"] for face in vert.link_faces}:
            face.material_index = MATERIAL_INDEX[slot]
    return mesh


def pebbles(slot):
    mesh = zoned_mesh()
    rng = random.Random("pebbles")
    for index in range(46):
        width = rng.uniform(0.055, 0.11) * (1.0 if index < 30 else 0.75)
        size = (width, width * rng.uniform(0.65, 0.9), width * rng.uniform(0.4, 0.65))
        spread = 0.11 if index < 30 else 0.05
        place = at(rng.gauss(0.0, spread), rng.gauss(0.0, spread * 0.7),
                   rx=rng.uniform(-18, 18), ry=rng.uniform(-18, 18), rz=rng.uniform(0, 360))
        nest(mesh, _pebble(slot, size, index + 1), place, size[2] * PEBBLE_NESTING)
    return mesh
