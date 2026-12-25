"""What the farms left out: a glasshouse frame, a dump rake, a walking plough, a harrow and a barrow."""
import math

from mathutils import Vector, noise

from kit import stone_ruin
from kit.props import at, new_mesh, sheet, tube
from remains_waterside_forms import (DARK, PALE, RUST, bezier, extrude, jittered, ring_points, strip, tufts, wheel)

# ---------------------------------------------------------------- glasshouse

HOUSE_HALF, HOUSE_LENGTH = 1.28, 4.2
EAVE, RIDGE = 1.45, 2.2
BAYS = 6
BAR = 0.04


def _bend(point):
    """The frame racked to one side and its far +X quarter pulled down."""
    p = Vector(point)
    lean = p.z / RIDGE
    p.x += 0.13 * lean * math.sin(p.y * 1.1 + 0.6)
    fall = max(0.0, 1.0 - (Vector((p.x - 1.0, p.y - 1.25, 0.0)).length / 1.5))
    p.z -= fall * fall * 1.25 * lean
    p.x -= fall * 0.25 * lean
    return p


def _bar(mesh, start, end, thickness=BAR, bow=0.0, seed=0.0):
    start, end = Vector(start), Vector(end)
    steps = max(2, int((end - start).length / 0.25))
    points = []
    for k in range(steps + 1):
        share = k / steps
        point = start.lerp(end, share)
        point += noise.noise_vector(Vector((seed, share * 2.0, 0.0))) * bow * math.sin(share * math.pi)
        points.append(_bend(point))
    strip(mesh, points, thickness, thickness, RUST, normal=(0.3, 0.3, 1.0))


def _station(index):
    return -HOUSE_LENGTH / 2 + HOUSE_LENGTH * index / BAYS


def _glazing_frame(mesh, rng):
    for i in range(BAYS + 1):
        y = _station(i)
        for side in (-1, 1):
            x = side * HOUSE_HALF
            _bar(mesh, (x, y, 0.2), (x, y, EAVE), 0.05, 0.04, i + side)
            if not (side > 0 and i == 5):
                _bar(mesh, (x, y, EAVE), (0.0, y, RIDGE), 0.045, 0.06, i * 3 + side)
    for side in (-1, 1):
        x = side * HOUSE_HALF
        _bar(mesh, (x, _station(0), EAVE), (x, _station(BAYS), EAVE), 0.06, 0.05, side)
        _bar(mesh, (x, _station(0), 0.82), (x, _station(BAYS), 0.82), 0.032, 0.07, side * 4)
        for i in range(BAYS):
            middle = (_station(i) + _station(i + 1)) / 2
            if rng.random() < 0.65:
                top = EAVE if rng.random() < 0.7 else rng.uniform(0.7, 1.2)
                _bar(mesh, (x, middle, 0.2), (x, middle, top), 0.022, 0.08, i * 7 + side)
            for share in (0.33, 0.66):
                if rng.random() < 0.5:
                    y = _station(i) + (_station(i + 1) - _station(i)) * share
                    reach = 1.0 if rng.random() < 0.75 else rng.uniform(0.3, 0.7)
                    foot, head = Vector((x, y, EAVE)), Vector((0.0, y, RIDGE))
                    _bar(mesh, foot, foot.lerp(head, reach), 0.022, 0.06, i * 11 + side + share)
        _bar(mesh, (x * 0.5, _station(0), (EAVE + RIDGE) / 2), (x * 0.5, _station(4), (EAVE + RIDGE) / 2), 0.03, 0.05,
             side * 9)
    _bar(mesh, (0.0, _station(0), RIDGE), (0.0, _station(BAYS), RIDGE), 0.065, 0.04, 2.0)


def _gable(mesh):
    y = _station(0)
    for x in (-0.45, 0.45):
        _bar(mesh, (x, y, 0.0), (x, y, 1.88), 0.05)
    _bar(mesh, (-0.45, y, 1.88), (0.45, y, 1.88), 0.05)
    _bar(mesh, (-HOUSE_HALF, y, 0.82), (-0.45, y, 0.82), 0.032)
    _bar(mesh, (0.45, y, 0.82), (HOUSE_HALF, y, 0.82), 0.032)
    far = _station(BAYS)
    for x in (-0.65, 0.0, 0.65):
        _bar(mesh, (x, far, 0.2), (x, far, RIDGE - abs(x) * 0.58), 0.032, 0.05, x)
    hinge = at(-0.45, y, 0.0, rz=-22.0)
    door = [hinge @ Vector(p) for p in ((0.03, 0, 0.08), (0.85, 0, 0.05), (0.83, 0, 1.75), (0.04, 0, 1.82))]
    strip(mesh, door, 0.055, 0.035, RUST, normal=(0.57, -0.82, 0), closed=True)
    strip(mesh, [hinge @ Vector((0.03, 0, 0.9)), hinge @ Vector((0.84, 0, 0.86))], 0.045, 0.03, RUST,
          normal=(0.57, -0.82, 0))


def _sill(mesh, rng):
    for side in (-1, 1):
        for course in range(3):
            y = -HOUSE_LENGTH / 2 + 0.12 * (course % 2)
            while y < HOUSE_LENGTH / 2 - 0.1:
                if course < 2 or rng.random() < 0.6:
                    stone_ruin.brick(mesh, (side * HOUSE_HALF, y + 0.12, 0.04 + 0.075 * course),
                                     (rng.uniform(-3, 3), rng.uniform(-3, 3), 90 + rng.uniform(-5, 5)), "Brick")
                y += 0.24


def _brambles(mesh, rng):
    for root, lean in (((-1.1, 0.9, 0.0), (-0.5, 0.2, 1.0)), ((1.0, 1.2, 0.0), (0.2, -0.1, 0.6)),
                       ((0.3, 1.8, 0.0), (-0.2, 0.0, 0.9)), ((-1.2, -0.9, 0.0), (0.1, 0.2, 0.8))):
        for _ in range(5):
            out = Vector((rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4), 0.0))
            rise = rng.uniform(0.6, 1.7) * lean[2]
            start = Vector(root)
            path = bezier(start, start + Vector((lean[0] * 0.3, lean[1] * 0.3, rise)),
                          start + out * 0.6 + Vector((lean[0], lean[1], rise * 1.15)),
                          start + out + Vector((lean[0], lean[1], rise * rng.uniform(0.3, 0.8))), 6)
            stone_ruin.creeper(mesh, path, size=0.085, per_metre=34, spread=0.09, slot="Olive")


def greenhouse_frame():
    rng = jittered("glasshouse")
    stone_ruin.rng.seed(51)
    mesh = new_mesh()
    _glazing_frame(mesh, rng)
    _gable(mesh)
    _sill(mesh, rng)
    _brambles(mesh, rng)
    return mesh


# ---------------------------------------------------------------- dump rake

RAKE_WHEEL = 0.7
TINES = 28


def _tine(mesh, x, rng):
    swing = rng.uniform(-0.05, 0.05)
    lift = rng.uniform(0.0, 0.05)
    if rng.random() < 0.12:
        swing, lift = rng.uniform(-0.18, 0.18), rng.uniform(0.15, 0.4)
    points = [Vector((x, 0.14, 0.76)), Vector((x, 0.36, 0.86))]
    points += bezier((x, 0.36, 0.86), (x + swing, 0.9, 0.9), (x + swing, 1.08, 0.12 + lift),
                     (x + swing, 0.62, 0.02 + lift), 12)[1:]
    tube(mesh, points, lambda share: 0.016 - 0.007 * share, RUST, sides=5)


def hay_rake_rusted():
    rng = jittered("rake")
    mesh = new_mesh()
    for side in (-1, 1):
        wheel(mesh, at(side * 1.3, 0.0, RAKE_WHEEL - 0.05, rz=90.0, rx=side * 2.0), RAKE_WHEEL, 12,
              missing=(4,) if side > 0 else (), width=0.085)
    tube(mesh, [(-1.36, 0, 0.65), (1.36, 0, 0.65)], 0.035, DARK, sides=8)
    for y, z in ((0.14, 0.77), (-0.3, 0.68)):
        strip(mesh, [(-1.18, y, z), (0.0, y, z - 0.025), (1.18, y, z)], 0.07, 0.05, DARK)
    for x in (-1.17, -0.45, 0.45, 1.17):
        strip(mesh, [(x, -0.3, 0.68), (x, 0.0, 0.66), (x, 0.14, 0.77)], 0.05, 0.035, DARK)
    for k in range(TINES):
        if k not in (9, 21):
            _tine(mesh, -1.14 + 2.28 * k / (TINES - 1), rng)
    for x in (-0.45, 0.45):
        strip(mesh, bezier((x, -0.3, 0.68), (x, -0.8, 0.66), (x * 0.95, -1.0, 0.1), (x * 1.05, -1.55, 0.05)),
              0.065, 0.045, RUST)
    strip(mesh, [(-0.45, -0.86, 0.42), (0.45, -0.86, 0.42)], 0.05, 0.035, DARK)
    _rake_seat(mesh)
    strip(mesh, [(0.62, -0.28, 0.68), (0.66, -0.42, 1.0), (0.68, -0.6, 1.24)], 0.04, 0.02, DARK, normal=(1, 0, 0))
    stone_ruin.rng.seed(52)
    tufts(mesh, [(rng.uniform(-1.3, 1.3), rng.uniform(0.35, 0.85)) for _ in range(16)], height=(0.12, 0.3))
    return mesh


def _rake_seat(mesh):
    strip(mesh, bezier((0, -0.28, 0.68), (0, -0.75, 0.75), (0, -0.35, 1.1), (0, -0.72, 1.17)), 0.09, 0.014, RUST)

    def pan(u, v):
        x, y = (u - 0.5) * 0.4, (v - 0.5) * 0.34
        return (x, -0.78 + y, 1.17 + 1.6 * x * x + 2.4 * max(0.0, y - 0.04) ** 1.2)

    def keep(u, v):
        round_off = (u - 0.5) ** 2 + (v - 0.5) ** 2 < 0.27
        slotted = 0.3 < v < 0.75 and int(u * 14) % 3 == 1 and 0.2 < u < 0.8
        return round_off and not slotted

    sheet(mesh, (16, 12), pan, keep, 0.012, RUST, (0.4, 0.34), stray=0.0)


# ---------------------------------------------------------------- walking plough

def _mouldboard(mesh, side):
    def point(u, v):
        twist = u * u * (0.1 + 0.55 * v)
        y = -0.3 + 0.9 * u + 0.1 * v
        z = 0.02 + v * (0.3 + 0.14 * u)
        return (side * (0.025 + twist * 0.55 + 0.05 * math.sin(v * math.pi)), y, z)

    def keep(u, v):
        return v < 1.0 - 0.55 * max(0.0, 0.3 - u) - 0.3 * max(0.0, u - 0.82) and not (
            noise.noise(Vector((u * 7, v * 6, 2.0))) > 0.42)

    sheet(mesh, (18, 9), point, keep, 0.016, RUST, (0.9, 0.36), stray=0.05)


def plough_rusted():
    rng = jittered("plough")
    mesh = new_mesh()
    beam = [(0.0, -1.3, 0.46), (0.0, -0.9, 0.56), (0.0, -0.1, 0.6), (0.0, 0.2, 0.5), (0.0, 0.34, 0.2)]
    strip(mesh, beam, 0.06, 0.095, RUST)
    for side in (-1, 1):
        handle = bezier((side * 0.05, 0.1, 0.16), (side * 0.09, 0.6, 0.45), (side * 0.2, 0.78, 0.92),
                        (side * 0.28, 1.12, 0.98))
        tube(mesh, handle, 0.024, RUST, sides=8)
        tube(mesh, [handle[-1] + Vector((0, -0.02, 0)), handle[-1] + Vector((side * 0.02, 0.15, -0.01))], 0.033,
             DARK, sides=8)
    for y, z, half in ((0.5, 0.47, 0.11), (0.78, 0.79, 0.19)):
        tube(mesh, [(-half, y, z), (half, y, z)], 0.014, RUST, sides=6)
    strip(mesh, [(0, -0.15, 0.6), (0, 0.06, 0.25), (0, 0.2, 0.06)], 0.09, 0.03, DARK, normal=(1, 0, 0))
    strip(mesh, [(0, -0.34, 0.03), (0, 0.55, 0.045)], 0.08, 0.05, DARK)
    _mouldboard(mesh, 1)
    extrude(mesh, ((-0.62, 0.0), (-0.14, 0.02), (-0.2, 0.1)), 0.02, DARK, at(0.03, 0, 0, rz=90.0))
    strip(mesh, [(0, -0.55, 0.62), (0, -0.5, 0.34), (0, -0.4, 0.08)], lambda share: 0.09 - 0.07 * share ** 3, 0.018,
          DARK, normal=(1, 0, 0))
    for side, radius in ((-1, 0.21), (1, 0.27)):
        wheel(mesh, at(side * 0.33, -1.12, radius - 0.02, rz=90.0, rx=side * 3.0), radius, 6, width=0.06, hub=0.055,
              segments=20)
    strip(mesh, [(0.0, -1.12, 0.52), (0.0, -1.12, 0.24)], 0.05, 0.04, DARK, normal=(0, 1, 0))
    tube(mesh, [(-0.35, -1.12, 0.21), (0.0, -1.12, 0.24), (0.35, -1.12, 0.26)], 0.022, DARK, sides=6)
    tube(mesh, ring_points((0, -1.4, 0.45), 0.07, 14, (0, 1, 0), (0, 0, 1)), 0.015, RUST, sides=6, closed=True)
    stone_ruin.rng.seed(53)
    tufts(mesh, [(rng.uniform(-0.35, 0.45), rng.uniform(-0.2, 0.7)) for _ in range(12)], height=(0.1, 0.24))
    return mesh


# ---------------------------------------------------------------- harrow

def _raised(point):
    """The harrow's front end caught up on a clod, its back in the turf."""
    p = Vector(point)
    p.z += 0.03 + max(0.0, -p.y + 0.3) * 0.19 + noise.noise(p * 1.7) * 0.02
    return p


def harrow_rusted():
    rng = jittered("harrow")
    mesh = new_mesh()
    rows = (-0.55, -0.18, 0.18, 0.55)
    for y in rows:
        points = [_raised((-0.9 + 0.225 * k, y + (0.085 if k % 2 else -0.085), 0.0)) for k in range(9)]
        strip(mesh, points, 0.055, 0.035, RUST)
        for k, point in enumerate(points):
            if rng.random() < 0.85:
                down = Vector((rng.uniform(-0.02, 0.02), 0.05, -0.15))
                tube(mesh, [point + Vector((0, 0, 0.035)), point + down], lambda s: 0.02 - 0.015 * s, DARK, sides=5)
    for x in (-0.9, -0.22, 0.45, 0.9):
        bar = ((x, rows[0] - 0.05, 0.028), (x, 0.0, 0.03), (x, rows[-1] + 0.05, 0.028))
        strip(mesh, [_raised(point) for point in bar], 0.05, 0.025, DARK)
    hitch = _raised((0.0, -1.0, 0.0))
    for x in (-0.65, 0.65):
        tube(mesh, [_raised((x, rows[0], 0.0)), hitch], 0.016, RUST, sides=6)
    tube(mesh, ring_points(hitch + Vector((0, -0.07, 0)), 0.07, 14, (1, 0, 0), (0, 1, 0)), 0.018, RUST, sides=6,
         closed=True)
    stone_ruin.rng.seed(54)
    tufts(mesh, [(rng.uniform(-0.95, 0.95), rng.uniform(0.0, 0.75)) for _ in range(30)], height=(0.08, 0.2))
    return mesh


# ---------------------------------------------------------------- wheelbarrow

TRAY_TOP = ((-0.31, -0.5, 0.56), (0.31, -0.5, 0.56), (0.31, 0.3, 0.54), (-0.31, 0.3, 0.54))
TRAY_FOOT = ((-0.19, -0.3, 0.3), (0.19, -0.3, 0.3), (0.19, 0.18, 0.3), (-0.19, 0.18, 0.3))


def _panel(mesh, corners, seed, slot=RUST):
    a, b, c, d = (Vector(p) for p in corners)

    def point(u, v):
        p = a.lerp(b, u).lerp(d.lerp(c, u), v)
        return p + noise.noise_vector(p * 6.0 + Vector((seed, 0, 0))) * 0.016

    width, height = (b - a).length, (d - a).length
    sheet(mesh, (max(4, int(width / 0.05)), max(4, int(height / 0.05))), point,
          lambda u, v: noise.noise(Vector((u * 4.0 + seed, v * 4.0, 0.0))) < 0.45, 0.008, slot, (width, height),
          stray=0.05)


def wheelbarrow_rusted():
    mesh = new_mesh()
    for i in range(4):
        j = (i + 1) % 4
        _panel(mesh, (TRAY_FOOT[i], TRAY_FOOT[j], TRAY_TOP[j], TRAY_TOP[i]), 3.0 * i + 1.0, PALE if i % 2 else RUST)
    _panel(mesh, (TRAY_FOOT[3], TRAY_FOOT[2], TRAY_FOOT[1], TRAY_FOOT[0]), 14.0)
    tube(mesh, list(TRAY_TOP), 0.017, RUST, sides=8, closed=True)
    for side in (-1, 1):
        frame = [(side * 0.075, -0.62, 0.2), (side * 0.19, -0.3, 0.28), (side * 0.22, 0.2, 0.29),
                 (side * 0.27, 0.55, 0.43), (side * 0.3, 0.78, 0.47)]
        tube(mesh, frame, 0.02, RUST, sides=8)
        tube(mesh, [frame[-1], (side * 0.31, 0.92, 0.485)], 0.028, DARK, sides=8)
        leg = [(side * 0.2, 0.14, 0.29), (side * 0.26, 0.3, 0.02), (side * 0.25, 0.2, 0.02), (side * 0.2, -0.05, 0.28)]
        strip(mesh, leg, 0.035, 0.015, DARK, normal=(1, 0, 0))
    tube(mesh, [(-0.26, 0.3, 0.02), (0.26, 0.3, 0.02)], 0.012, DARK, sides=6)
    wheel(mesh, at(0.0, -0.62, 0.2, rz=90.0, rx=3.0), 0.19, 5, width=0.055, hub=0.045, segments=20)
    tyre = ring_points((0.0, -0.62, 0.2), 0.205, 24, (0, 1, 0), (0, 0, 1))
    tube(mesh, tyre[9:24] + tyre[:3], 0.027, "PerishedRubber", sides=6)
    return mesh
