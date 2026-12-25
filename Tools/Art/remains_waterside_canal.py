"""The harbour's big pieces: a sunken barge bow, a hand quay crane and a rowing hull lying keel up."""
import math

from mathutils import Matrix, Vector, noise

from kit import stone_ruin
from kit.foot_bank import foot_bank
from kit.props import at, lathe, new_mesh, sheet, tube
from remains_waterside_forms import (DARK, PALE, RUST, bezier, chain, disc, extrude, gear, jittered, resampled,
                                     ring_points, rivet, strip, wheel)
from remains_wild_canal import BOAT, _hull_point

# ---------------------------------------------------------------- barge (metres, hull frame: gunwale z = 0)

HALF_BEAM = 1.7
STERN_Y, SHOULDER_Y, BOW_Y = 3.0, -1.55, -3.0
BARGE_DEPTH = 1.85
BARGE_PLACE = at(z=0.95, rx=-14.0, ry=3.5)
BANDS = ((-1.85, -1.38), (-1.41, -0.96), (-0.99, -0.62), (-0.65, -0.3), (-0.33, 0.0))
PLATE_LENGTH = 1.25
PLATE_CELL = 0.135
DECK_Z = -0.04


def _plan_half():
    """The port side in plan from the stern round the blunt bow to the stem."""
    side = [Vector((-HALF_BEAM, STERN_Y - (STERN_Y - SHOULDER_Y) * k / 10, 0.0)) for k in range(10)]
    bow = []
    for k in range(17):
        t = math.pi / 2 * k / 16
        bow.append(Vector((-HALF_BEAM * max(math.cos(t), 0.0) ** 0.55,
                           SHOULDER_Y + (BOW_Y - SHOULDER_Y) * math.sin(t) ** 0.55, 0.0)))
    return side + bow


def _outline():
    half = _plan_half()
    full = half + [Vector((-p.x, p.y, 0.0)) for p in half[::-1][1:]]
    return resampled(full, 0.05)


OUTLINE = _outline()
AROUND = (len(OUTLINE) - 1) * 0.05


def _hull(along, z, proud=0.0):
    """The hull `along` metres round from the port stern at height z, `proud` metres outside the plating."""
    index = min(max(along / 0.05, 0.0), len(OUTLINE) - 1.001)
    low = int(index)
    point = OUTLINE[low].lerp(OUTLINE[low + 1], index - low)
    tangent = (OUTLINE[min(low + 2, len(OUTLINE) - 1)] - OUTLINE[max(low - 1, 0)]).normalized()
    outward = Vector((tangent.y, -tangent.x, 0.0))
    if outward.dot(point) < 0.0:
        outward.negate()
    bilge = max(0.0, (-z - 1.2) / (BARGE_DEPTH - 1.2))
    point = point * 1.0 + outward * (proud - 0.22 * bilge * bilge)
    point.y += max(0.0, SHOULDER_Y - point.y) / (SHOULDER_Y - BOW_Y) * -z * 0.22
    point.z = z
    return point


def _eaten(world, seed):
    """Rusted through: in a ragged belt at the water line, and here and there above it."""
    belt = 1.0 - min(abs(world.z - 0.14) / 0.28, 1.0)
    grain = noise.noise(world * 3.1 + Vector((seed, 0, 0))) + 0.45 * noise.noise(world * 9.0)
    return grain > 0.62 - belt * 0.66


def _plate(mesh, span, band, proud, slot, seed):
    start, end = span
    low, high = band
    cells = (max(2, round((end - start) / PLATE_CELL)), max(2, round((high - low) / PLATE_CELL)))

    def point(u, v):
        along = start + (end - start) * u
        z = low + (high - low) * v
        buckle = noise.noise(Vector((along * 1.7, z * 2.3, seed))) * 0.028
        return BARGE_PLACE @ _hull(along, z, proud + buckle)

    sheet(mesh, cells, point, lambda u, v: not _eaten(point(u, v), 2.0), 0.014, slot,
          (end - start, high - low), stray=0.06)


def _plating(mesh):
    for row, band in enumerate(BANDS):
        proud = 0.022 if row % 2 else 0.0
        start, index = 0.0, 0
        while start < AROUND - 0.1:
            end = min(AROUND, start + PLATE_LENGTH * (0.55 if index == 0 and row % 2 else 1.0))
            slot = DARK if row < 2 else (PALE if row == 4 and index % 3 == 1 else RUST)
            _plate(mesh, (start, end + 0.05), band, proud + 0.01 * (index % 2), slot, row * 7 + index)
            for k in range(1, 8):
                z = band[0] + (band[1] - band[0]) * k / 8
                world = BARGE_PLACE @ _hull(start + 0.08, z, proud + 0.03)
                if world.z > 0.0 and not _eaten(world, 2.0):
                    rivet(mesh, world, world - BARGE_PLACE @ _hull(start + 0.08, z, -0.3), RUST)
            start, index = end, index + 1


def _strake(mesh, z, proud, radius, span, slot=DARK):
    steps = max(2, int((span[1] - span[0]) / 0.14))
    points = [BARGE_PLACE @ _hull(span[0] + (span[1] - span[0]) * k / steps, z, proud) for k in range(steps + 1)]
    tube(mesh, points, radius, slot, sides=8)


def _half_width(y):
    return max([abs(p.x) for p in OUTLINE if abs(p.y - y) < 0.12] or [HALF_BEAM * 0.2])


def _deck(mesh, x_span, y_span, seed):
    """Deck plating between two fractions of the half width, rusted through in places."""
    def point(u, v):
        y = y_span[0] + (y_span[1] - y_span[0]) * v
        half = _half_width(y)
        x = half * (x_span[1] + (x_span[0] - x_span[1]) * u)
        sag = noise.noise(Vector((x * 1.3, y * 1.3, seed))) * 0.035
        return BARGE_PLACE @ Vector((x, y, DECK_Z + sag))

    width = (x_span[1] - x_span[0]) * HALF_BEAM
    length = y_span[1] - y_span[0]
    sheet(mesh, (max(3, int(width / 0.1)), max(3, int(length / 0.1))), point,
          lambda u, v: noise.noise(point(u, v) * 2.4 + Vector((seed, 0, 0))) < 0.36, 0.012, RUST,
          (width, length), stray=0.15)


def _inside(mesh):
    """Frames, the hold's coaming and its bulkhead, seen through the holes."""
    for y in (-1.0, -0.2, 0.6, 1.4, 2.2, 2.9):
        for side in (-1, 1):
            x = side * (HALF_BEAM - 0.07)
            frame = [(x, y, DECK_Z - 0.02), (x, y, -1.3), (x * 0.8, y, -1.7), (x * 0.2, y, -1.76)]
            strip(mesh, [BARGE_PLACE @ Vector(p) for p in frame], 0.07, 0.05, DARK, normal=(-side, 0, 0))
    for side in (-1, 1):
        inner = side * (HALF_BEAM - 0.45)
        coaming = [BARGE_PLACE @ Vector((inner + noise.noise(Vector((y, side, 0.0))) * 0.05, y, 0.07))
                   for y in (SHOULDER_Y + 0.25 * k for k in range(19))]
        strip(mesh, coaming, 0.22, 0.02, RUST, normal=(1, 0, 0))
        tube(mesh, [p + Vector((0, 0, 0.12)) for p in coaming], 0.028, DARK, sides=6)
    width = 2 * (HALF_BEAM - 0.45)

    def bulkhead(u, v):
        return BARGE_PLACE @ Vector((-width / 2 + width * u, SHOULDER_Y + 0.02, -1.7 + 1.88 * v))

    sheet(mesh, (26, 20), bulkhead, lambda u, v: noise.noise(Vector((u * 5, v * 4, 3.3))) < 0.3, 0.015, DARK,
          (width, 1.88), stray=0.15)


def _fittings(mesh):
    for x, y in ((-0.85, -1.95), (0.85, -1.95)):
        for dy in (-0.13, 0.13):
            lathe(mesh, [(0.0, 0.0), (0.1, 0.0), (0.075, 0.04), (0.065, 0.24), (0.1, 0.27), (0.09, 0.32), (0.0, 0.33)],
                  DARK, BARGE_PLACE @ at(x, y + dy, DECK_Z), 12)
    stem = [BARGE_PLACE @ _hull(AROUND / 2, z, 0.06) for z in (-1.8, -1.2, -0.6, 0.0, 0.12)]
    strip(mesh, stem, 0.11, 0.07, DARK, normal=(0, -1, 0))
    top = BARGE_PLACE @ Vector((0.85, -2.0, DECK_Z + 0.2))
    edge = BARGE_PLACE @ _hull(AROUND / 2 + 0.75, 0.06, 0.12)
    hanging = BARGE_PLACE @ _hull(AROUND / 2 + 0.75, -0.7, 0.14)
    chain(mesh, [top, edge, hanging, Vector((hanging.x + 0.15, hanging.y - 0.1, -0.15))], RUST, 0.13, 0.017)
    lathe(mesh, [(0.0, 0.0), (0.22, 0.0), (0.2, 0.06), (0.09, 0.1), (0.09, 0.3), (0.16, 0.34), (0.0, 0.36)], DARK,
          BARGE_PLACE @ at(0.0, -2.35, DECK_Z), 14)


def barge_bow_sunken():
    rng = jittered("barge")
    stone_ruin.rng.seed(41)
    mesh = new_mesh()
    _plating(mesh)
    _strake(mesh, -0.02, 0.055, 0.085, (0.0, AROUND))
    _strake(mesh, -0.45, 0.05, 0.05, (0.4, AROUND * 0.42))
    _strake(mesh, -0.45, 0.05, 0.05, (AROUND * 0.47, AROUND - 1.2))
    _deck(mesh, (-0.97, 0.97), (-2.9, SHOULDER_Y), 11.0)
    _deck(mesh, (-0.98, -0.72), (SHOULDER_Y, 2.95), 12.0)
    _deck(mesh, (0.72, 0.98), (SHOULDER_Y, 2.95), 13.0)
    _inside(mesh)
    _fittings(mesh)
    stone_ruin.moss(mesh, [(rng.uniform(-1.4, 1.4), rng.uniform(-2.7, -1.7), rng.uniform(0.07, 0.2))
                           for _ in range(12)])
    stone_ruin.moss(mesh, [(side * rng.uniform(1.38, 1.55), rng.uniform(-1.5, 1.8), rng.uniform(0.06, 0.13))
                           for side in (-1, 1) for _ in range(9)])
    return mesh


# ---------------------------------------------------------------- quay crane

POST_X = -1.1
JIB = ((POST_X + 0.12, 0.75), (POST_X + 0.25, 2.55), (POST_X + 1.3, 3.55), (POST_X + 2.65, 3.42))


def _post(mesh):
    lathe(mesh, [(0.0, 0.3), (0.44, 0.3), (0.44, 0.38), (0.3, 0.42), (0.22, 0.58), (0.18, 0.7), (0.2, 0.74),
                 (0.155, 0.8), (0.12, 2.35), (0.16, 2.4), (0.16, 2.48), (0.11, 2.54), (0.1, 2.82), (0.15, 2.86),
                 (0.1, 2.98), (0.0, 3.04)], DARK, at(POST_X), 20)
    for k in range(6):
        angle = math.tau * k / 6
        rivet(mesh, (POST_X + 0.37 * math.cos(angle), 0.37 * math.sin(angle), 0.385), (0, 0, 1), RUST, 0.035)
    stone_ruin.block(mesh, (1.05, 1.0, 0.34), (POST_X, 0.0, 0.14), slot=stone_ruin.STONE_GRIME)


def _jib(mesh):
    curve = bezier(*((x, 0.0, z) for x, z in JIB), steps=22)
    width = lambda share: 0.3 - 0.19 * share
    for y in (-0.13, 0.13):
        side = [p + Vector((0.0, y, 0.0)) for p in curve]
        strip(mesh, side, width, 0.028, RUST, normal=(0, 1, 0))
        for share in (-1, 1):
            flange = []
            for k, p in enumerate(side):
                tangent = (side[min(k + 1, len(side) - 1)] - side[max(k - 1, 0)]).normalized()
                flange.append(p + Vector((-tangent.z, 0.0, tangent.x)) * share * width(k / 22) / 2)
            strip(mesh, flange, 0.06, 0.02, DARK, normal=(0, 0, 1))
    for p in curve[1::3]:
        tube(mesh, [p + Vector((0, -0.15, 0)), p + Vector((0, 0.15, 0))], 0.025, DARK, sides=6)
    tip = curve[-1]
    for y in (-0.1, 0.1):
        tube(mesh, [Vector((POST_X, y, 2.9)), tip + Vector((-0.05, y, 0.06))], 0.022, RUST, sides=6)
    return tip


def _sheave_and_hook(mesh, tip):
    centre = tip + Vector((0.06, 0.0, -0.02))
    tube(mesh, ring_points(centre, 0.17, 20), 0.028, DARK, sides=6, closed=True)
    wheel(mesh, Matrix.Translation(centre), 0.15, 5, DARK, width=0.05, hub=0.05, segments=16)
    drop = centre + Vector((0.17, 0.0, 0.0))
    foot = Vector((drop.x, 0.0, 1.45))
    chain(mesh, [drop, foot], RUST, 0.1, 0.016)
    disc(mesh, foot + Vector((0, 0, -0.08)), 0.08, 0.09, DARK)
    hook = [foot + Vector(p) for p in ((0, 0, -0.1), (0, 0, -0.26), (0.07, 0, -0.38), (0.0, 0, -0.47),
                                       (-0.11, 0, -0.42), (-0.12, 0, -0.33))]
    tube(mesh, hook, lambda share: 0.036 - 0.022 * share, DARK, sides=8)
    chain(mesh, [drop + Vector((-0.34, 0.0, 0.02)), Vector((POST_X + 0.55, -0.12, 1.3))], RUST, 0.1, 0.015)


def _winding_gear(mesh):
    big = Vector((POST_X + 0.12, -0.3, 1.22))
    small = big + Vector((0.5, 0.0, 0.33))
    gear(mesh, Matrix.Translation(big), 0.48, 30, 0.08)
    gear(mesh, Matrix.Translation(small), 0.17, 11, 0.1, spokes=4, tooth=0.062)
    disc(mesh, (big.x, -0.02, big.z), 0.14, 0.42, RUST)
    for side in (-1, 1):
        extrude(mesh, ((-0.1, -0.16), (0.62, 0.22), (0.56, 0.44), (-0.14, 0.14)), 0.03, DARK,
                at(big.x, side * 0.19, big.z))
    for centre, reach in ((small, 0.2), (big, 0.1)):
        tube(mesh, [centre + Vector((0, 0.25, 0)), centre + Vector((0, -reach, 0))], 0.028, RUST, sides=8)
    end = small + Vector((0.0, -0.2, 0.0))
    crank = end + Vector((-0.22, 0.0, -0.26))
    strip(mesh, [end, crank], 0.06, 0.028, DARK, normal=(0, 1, 0))
    tube(mesh, [crank, crank + Vector((0, -0.24, 0))], 0.026, RUST, sides=8)


def quay_crane_hand():
    stone_ruin.rng.seed(42)
    mesh = new_mesh()
    _post(mesh)
    _sheave_and_hook(mesh, _jib(mesh))
    _winding_gear(mesh)
    stone_ruin.moss(mesh, [(POST_X - 0.3, 0.3, 0.17), (POST_X + 0.33, -0.28, 0.12), (POST_X + 0.2, 0.36, 0.14)])
    mesh.bm.transform(Matrix.Translation((-0.12, 0.0, 0.0)))
    return mesh


# ---------------------------------------------------------------- upturned rowing hull

HULL_SCALE = (3.9 / 4.2, 1.5 / 1.35)
KEEL_UP = 0.46  # metres: the height the flipped hull's frame is lifted to


def _flipped(point):
    """A point of the floating boat turned keel up, its length along Y."""
    return Vector((point.y * HULL_SCALE[1], point.x * HULL_SCALE[0], KEEL_UP - point.z))


def _stove_in(x, t, side):
    hole = side > 0 and noise.noise(Vector((x * 2.6, t * 4.0, 9.0))) > 0.02 and (x - 0.35) ** 2 < 0.45 and t < 0.72
    ragged_end = side < 0 and t > 0.62 and x > 1.0 + 0.5 * noise.noise(Vector((t * 9, x * 3, 1.0)))
    return hole or ragged_end


def _clinker_plank(mesh, side, band):
    t0, t1 = band / BOAT.STRAKES, (band + 1) / BOAT.STRAKES
    half = BOAT.LENGTH / 2 - 0.02
    x_at = lambda u: (half - 2 * half * u) if side > 0 else (2 * half * u - half)
    proud = -0.009 * band - 0.012

    def point(u, v):
        t = t0 + (t1 - t0) * v * 1.04
        warp = noise.noise(Vector((u * 7, band * 3.1, side))) * 0.012
        return _flipped(_hull_point(x_at(u), min(t, 1.0), side, proud - 0.012 * (1 - v) + warp))

    sheet(mesh, (40, 2), point, lambda u, v: not _stove_in(x_at(u), t0 + (t1 - t0) * v, side), 0.022,
          "GreyWood" if (band + (side > 0)) % 2 else "GreyWoodDark", (2 * half, 0.17), stray=0.04)


def boat_upturned():
    rng = jittered("boat up")
    stone_ruin.rng.seed(43)
    mesh = new_mesh()
    half = BOAT.LENGTH / 2
    for side in (-1, 1):
        for band in range(BOAT.STRAKES):
            _clinker_plank(mesh, side, band)
        xs = [-half + 0.03 + (BOAT.LENGTH - 0.06) * k / 30 for k in range(31)]
        rail = [_flipped(_hull_point(x, 1.0, side, -0.05)) for x in xs]
        strip(mesh, rail, 0.07, 0.055, "GreyWoodDark")
        for x in (-1.4, -0.85, -0.25, 0.2, 0.6, 1.1, 1.55):
            rib = [_flipped(_hull_point(x, k / 8, side, 0.035)) for k in range(9)]
            strip(mesh, rib, 0.06, 0.035, "GreyWoodDark", normal=(1, 0, 0))
    keel_line = [BOAT.section_point(-half + BOAT.LENGTH * k / 30, 0.0, 1) for k in range(31)]
    keel = [_flipped(point + Vector((0, 0, -0.035))) for point in keel_line]
    strip(mesh, keel, 0.075, 0.085, "GreyWoodDark")
    for end in (-half, half):
        out = Vector((math.copysign(0.02, end), 0, 0))
        stem = [_flipped(BOAT.section_point(end, t / 6, 1) + out) for t in range(7)]
        strip(mesh, stem, 0.08, 0.09, "GreyWoodDark", normal=(0, 1, 0))
    foot_bank(mesh, (1.0, 3.3), "boat upturned", reach=0.14, height=0.05, tufts=55)
    stone_ruin.moss(mesh, [(rng.uniform(-0.4, 0.4), rng.uniform(-1.6, 1.6), rng.uniform(0.07, 0.17))
                           for _ in range(14)])
    return mesh
