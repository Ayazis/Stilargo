"""A city bus of the 1960s, its roof fallen in between the bows, with a seat pair and a door that came off."""
import math
import random

from mathutils import Matrix, Vector, noise

import remains_transport_ground as dressing
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
from kit.props import at, lathe, new_mesh, tube
from kit.swept_tube import bent_tube
from remains_street_moves import merge
from remains_transport_outline import Outline, roof, wall
from remains_transport_panels import FOLD, Shell, flat, fold_slots, paint_slot, rusting, weathered
from remains_transport_running import RUST, axle, leaf_spring, strip, wheel
from remains_vehicles_skin import smooth

BODY = Outline(half_width=1.25, front=-5.5, rear=5.5, radius=0.34)
SKIRT, FLOOR, BELT, HEAD, EAVE, ROOF = 0.46, 0.82, 1.52, 2.5, 2.8, 3.06
FRONT_AXLE, REAR_AXLE = -3.1, 2.5
WHEEL_RADIUS, TYRE_WIDTH, ARCH = 0.52, 0.27, 0.64
SIT_DOWN = -0.19
# Door side is -X: the front pair ahead of the front axle, the second behind the middle.
DOORS = ((-5.12, -3.87), (-0.35, 0.9))
DOOR_HEAD = 2.42
BOWS = (-5.05, -3.8, -2.6, -1.4, -0.2, 1.0, 2.2, 3.4, 4.6, 5.12)
ROOF_GONE = ((-1.4, -0.2, -0.85, 1.05), (2.2, 3.4, -1.05, 0.75), (3.4, 4.6, -0.5, 0.35))  # y from/to, x from/to
SEAT_RUST = "RustedMetal"


def _side_windows(door_spans):
    windows = []
    for front, rear in zip(BOWS, BOWS[1:]):
        low, high = front + 0.06, rear - 0.06
        if any(low < b and high > a for a, b in door_spans):
            continue
        windows.append((low, high, BELT, HEAD))
    return tuple(windows)


def _arched(v):
    """Pulls the grid round each wheel arch onto the circle."""
    for axle_y in (FRONT_AXLE, REAR_AXLE):
        offset = Vector((0.0, v.y - axle_y, v.z - WHEEL_RADIUS))
        if 0.001 < offset.length and abs(offset.length - ARCH) < 0.07:
            return v + offset * (ARCH / offset.length - 1.0)
    return v


def _under_arch(p):
    return any(math.hypot(p.y - y, p.z - WHEEL_RADIUS) < ARCH for y in (FRONT_AXLE, REAR_AXLE))


def _walls(shell):
    holed = rusting(91.0, 0.55, 0.8)

    def arched_hole(p):
        return _under_arch(p) or holed(p)
    heights = (SKIRT, EAVE)
    screens = ((-1.1, -0.04, BELT - 0.14, HEAD), (0.04, 1.1, BELT - 0.14, HEAD), (-0.75, 0.75, HEAD + 0.06, EAVE - 0.03))
    wall(shell, BODY, "front", heights, screens, holed)
    wall(shell, BODY, "rear", heights, ((-0.95, -0.04, BELT + 0.1, HEAD), (0.04, 0.95, BELT + 0.1, HEAD)), holed)
    doors = tuple((a, b, SKIRT - 0.01, DOOR_HEAD) for a, b in DOORS)
    wall(shell, BODY, "left", heights, doors + _side_windows(DOORS), arched_hole, _arched)
    wall(shell, BODY, "right", heights, _side_windows(()), arched_hole, _arched)


def _fallen_in(p):
    ragged = noise.noise(p * 4.0) * 0.14
    return any(y0 + 0.07 < p.y + ragged < y1 - 0.05 and x0 < p.x + ragged * 2 < x1 for y0, y1, x0, x1 in ROOF_GONE)


def _roof_holed(p):
    return _fallen_in(p) or rusting(95.0, 0.35, 0.0)(p)


def _sag(v):
    """The roof hangs between each pair of bows and the whole back half has settled."""
    if v.z <= HEAD:
        return v
    high = smooth(v.z, HEAD, EAVE + 0.05)
    hang = 0.0
    for front, rear in zip(BOWS, BOWS[1:]):
        if front < v.y < rear:
            share = math.sin(math.pi * (v.y - front) / (rear - front)) ** 2
            hang = share * (0.13 + 0.08 * noise.noise(Vector((front * 3.1, 0.0, 0.0))))
    across = max(0.0, 1.0 - (v.x / BODY.half_width) ** 4)
    settled = 0.09 * math.exp(-((v.y - 1.6) / 1.8) ** 2) * across
    return v - Vector((0.0, 0.0, (hang * across + settled) * high))


def _door_leaf(shell, matrix, holed):
    width, height = 0.6, DOOR_HEAD - SKIRT - 0.04
    local = matrix.inverted()

    def glass(p):
        q = local @ p
        return abs(q.x) < width / 2 - 0.08 and (0.95 < q.z < height - 0.1 or 0.45 < q.z < 0.83)
    breaks = ((0.08, width - 0.08), (0.45, 0.83, 0.95, height - 0.1))
    shell.panel(flat(matrix, width, height), (width, height), glass, holed, breaks)


def _folding_doors(shell):
    """Each pair half open: the leaves folded inwards about their outer posts."""
    holed = rusting(97.0, 0.5, 0.9)
    x = -BODY.half_width + 0.04
    for k, (front, rear) in enumerate(DOORS):
        for post, turn, opened in ((front, 1.0, 58.0 - 14 * k), (rear, -1.0, 24.0 + 40 * k)):
            swing = at(x, post, SKIRT, rz=turn * -opened) @ at(rz=-90.0) @ at(x=-turn * 0.3)
            _door_leaf(shell, swing, holed)


def _bows(mesh):
    for y in BOWS[1:-1]:
        half = BODY.half_width - 0.045
        path = [(-half, y, BELT - 0.4), (-half, y, EAVE - 0.05), (-0.8, y, ROOF - 0.09), (0.0, y, ROOF - 0.05),
                (0.8, y, ROOF - 0.09), (half, y, EAVE - 0.05), (half, y, BELT - 0.4)]
        if any(a < y < b for a, b in DOORS):
            path = path[1:]
        bent_tube(mesh, path, 0.026, RUST, bend_radius=0.16, sides=5)
    for x in (-0.62, 0.62):
        rail = [(x, y, ROOF - 0.08 - (0.08 if k % 2 else 0.0)) for k, y in
                enumerate(y for pair in zip(BOWS[1:-2], BOWS[2:-1]) for y in (pair[0], sum(pair) / 2))]
        tube(mesh, rail, 0.018, RUST, sides=4)
    for y in (DOORS[0][0], DOORS[0][1], DOORS[1][0], DOORS[1][1]):
        tube(mesh, [(-BODY.half_width + 0.05, y, SKIRT), (-BODY.half_width + 0.05, y, DOOR_HEAD)], 0.03, RUST, sides=6)
    for z in (SKIRT + 0.05, BELT - 0.03, HEAD + 0.02):
        for side in (-1, 1):
            spans = ((-5.1, 5.1),) if side > 0 or z > HEAD else ((-3.87, -0.35), (0.9, 5.1))
            for a, b in spans:
                if z < BELT - 0.5:
                    continue
                strip(mesh, [(side * (BODY.half_width + 0.008), a, z), (side * (BODY.half_width + 0.008), b, z)],
                      0.025, 0.05)


def seat_pair(mesh, place, seed, cloth=0.5):
    """Two seats on one tube frame: rusted pans, what is left of the cloth and springs."""
    built = new_mesh()
    rng = random.Random(f"seats {seed}")
    for x in (-0.44, 0.44):
        bent_tube(built, [(x, -0.2, 0.0), (x, -0.16, 0.4), (x, 0.2, 0.42), (x, 0.24, 0.0)], 0.018, SEAT_RUST,
                  bend_radius=0.07, sides=5)
    bent_tube(built, [(-0.44, 0.17, 0.4), (-0.44, 0.3, 0.92), (0.44, 0.3, 0.92), (0.44, 0.17, 0.4)], 0.02, SEAT_RUST,
              bend_radius=0.1, sides=5)
    for z, y in ((0.4, -0.18), (0.66, 0.235)):
        tube(built, [(-0.44, y, z), (0.44, y, z)], 0.014, SEAT_RUST, sides=4)
    for k, x in enumerate((-0.22, 0.22)):
        for slat in range(4):
            y = -0.14 + slat * 0.1
            tube(built, [(x - 0.19, y, 0.41), (x, y, 0.39 - rng.random() * 0.03), (x + 0.19, y, 0.41)], 0.007,
                 SEAT_RUST, sides=4)
        for slat in range(3):
            share = 0.25 + slat * 0.25
            tube(built, [(x - 0.19, 0.17 + 0.13 * share, 0.45 + 0.45 * share),
                         (x + 0.19, 0.17 + 0.13 * share, 0.45 + 0.45 * share)], 0.007, SEAT_RUST, sides=4)
        if rng.random() < cloth:
            _rag(built, x, seed + k, back=rng.random() < 0.7)
    merge(mesh, built, place)


def _rag(mesh, x, seed, back):
    def keep(u, v):
        probe = Vector((u * 3.3 + seed, v * 3.7, 0.0))
        return noise.noise(probe) * 0.7 + noise.noise(probe * 3.1) * 0.5 > -0.2

    def point(u, v):
        px = x + 0.38 * (u - 0.5)
        lumpy = 0.025 * noise.noise(Vector((u * 5, v * 5, seed * 1.3)))
        if back:
            return (px, 0.155 + 0.13 * v + lumpy, 0.47 + 0.43 * v)
        return (px, -0.18 + 0.36 * v, 0.43 + lumpy)
    parts.sheet(mesh, (11, 13), point, keep, 0.016, parts.CLOTH, (0.38, 0.45), stray=0.45)


def _seats(mesh):
    rng = random.Random("bus seats")
    for row in range(12):
        y = -3.0 + row * 0.69
        for side in (-1, 1):
            in_door = side < 0 and DOORS[1][0] - 0.3 < y < DOORS[1][1] + 0.3
            if in_door or rng.random() < 0.12:
                continue
            tipped = rng.random() < 0.15
            place = at(side * 0.7, y, FLOOR, rx=rng.uniform(25, 60) if tipped else 0.0, rz=rng.uniform(-4, 4))
            seat_pair(mesh, place, row * 2 + side, cloth=0.35)


def _underneath(mesh):
    parts.floor_pan(mesh, -5.3, 5.3, BODY.half_width - 0.06, FLOOR - 0.02, seed=93.0, holes=0.16)
    for side in (-1, 1):
        strip(mesh, [(side * 0.55, -5.2, 0.66), (side * 0.55, 5.2, 0.66)], 0.09, 0.2)
        for y in (FRONT_AXLE, REAR_AXLE):
            leaf_spring(mesh, side * 0.55, y, WHEEL_RADIUS - 0.1, 1.2, 4)
            parts.wheel_well(mesh, y, side, BODY.half_width, ARCH - 0.01, WHEEL_RADIUS)
    axle(mesh, FRONT_AXLE, WHEEL_RADIUS, 1.02)
    axle(mesh, REAR_AXLE, WHEEL_RADIUS, 1.0, thickness=0.09, differential=True)
    for side in (-1, 1):
        wheel(mesh, (side * 1.07, FRONT_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 11.0 + side,
              torn=0.4 if side < 0 else 1.0)
        wheel(mesh, (side * 1.07, REAR_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 13.0 + side,
              torn=0.45, dual=True)
    parts.steering_wheel(mesh, (0.65, -4.85, 1.55), tilt=25.0, radius=0.27, column_to=(0.65, -5.1, 0.85))
    parts.seat(mesh, 0.65, -4.5, FLOOR + 0.1, width=0.5, recline=6.0, seed=77, scraps=1)
    parts.dashboard(mesh, -5.33, 1.0, BELT - 0.16)


def _face_and_tail(mesh):
    for side in (-1, 1):
        parts.headlamp(mesh, side * 0.82, -5.52, 0.95, radius=0.12)
        bent_tube(mesh, [(side * 1.2, -5.3, 2.35), (side * 1.36, -5.6, 2.25), (side * 1.36, -5.6, 1.9)], 0.018, RUST,
                  sides=6)
        lathe(mesh, ((0.0, -0.015), (0.11, -0.01), (0.11, 0.01), (0.0, 0.015)), RUST,
              at(side * 1.36, -5.6, 1.82, rx=90) @ Matrix.Scale(1.5, 4, (0, 1, 0)), sides=10)
    parts.grille(mesh, -5.51, 0.45, 0.8, 1.1, seed=99, bars=6)
    for y, towards, droop in ((-5.54, -1, 0.09), (5.54, 1, 0.0)):
        path = [(-1.22, y - towards * 0.22, SKIRT + 0.1), (-0.9, y + towards * 0.03, SKIRT + 0.1),
                (0.9, y + towards * 0.03, SKIRT + 0.1 - droop), (1.22, y - towards * 0.22, SKIRT + 0.1 - droop)]
        strip(mesh, path, 0.05, 0.2)


def bus():
    car = new_mesh()
    shell = Shell(paint_slot("BusWreck"))
    _walls(shell)
    roof(shell, BODY, EAVE, ROOF, _roof_holed, BOWS, snap=None)
    _folding_doors(shell)
    warp = weathered(94.0, dents=(((1.25, -1.0, 1.2), 0.9, (-0.09, 0.0, 0.0)), ((0.5, -5.5, 1.1), 0.7, (0.0, 0.1, 0.0)),
                                  ((-1.25, 4.2, 1.1), 0.8, (0.08, 0.0, -0.02))), ripple=0.008)
    shell.emit(car, lambda v: warp(_sag(v)))
    _bows(car)
    _underneath(car)
    _seats(car)
    _face_and_tail(car)
    result = new_mesh()
    settle = at(z=SIT_DOWN, rx=0.25, ry=-0.8)
    merge(result, car, settle)
    ground.moss(result, ((0.1, -4.0, 0.5), (-0.4, 1.7, 0.35), (0.5, 4.7, 0.3)), "bus")
    dressing.surround(result, 1.22, 5.45, "bus", grass=130, weeds=13)
    dressing.inside(result, ((-0.3, -0.9), (0.4, -0.5), (-0.5, 2.8), (0.3, 3.0), (0.1, 4.0), (-0.9, 0.3),
                             (0.5, -4.2)), FLOOR + SIT_DOWN, "bus", height=(0.5, 0.95), scale=(3.0, 4.2))
    dressing.perches(result, "BusWreck", ((0.0, -3.8), (0.5, 1.0), (0.0, 4.6)))
    return fold_slots(result)


def seats_rotten():
    part = new_mesh()
    seat_pair(part, at(rx=-4.0, ry=6.0), 5, cloth=1.0)
    result = new_mesh()
    merge(result, part, at(z=-0.02))
    dressing.grass_round(result, 0.45, 0.33, 16, "seats")
    bare_cloth = {name: target for name, target in FOLD.items() if name != parts.CLOTH}
    return fold_slots(result, bare_cloth)


def door_fallen():
    """One folding pair flat in the weeds."""
    part = new_mesh()
    shell = Shell(paint_slot("BusDoorFallen"))
    holed = rusting(131.0, 0.6, 0.0)
    for x, turn in ((-0.31, 2.0), (0.31, -5.0)):
        lying = at(x, -0.98 + x * 0.12, 0.09, rz=turn) @ at(rx=-86.0, ry=x * 8.0)
        _door_leaf(shell, lying, holed)
        for z in (0.04, 0.88, 1.94):
            tube(part, [lying @ Vector((-0.3, 0.012, z)), lying @ Vector((0.3, 0.012, z))], 0.018, RUST, sides=5)
    shell.emit(part, weathered(133.0), thickness=0.022)
    dressing.grass_round(part, 0.6, 0.85, 22, "bus door")
    return fold_slots(part)
