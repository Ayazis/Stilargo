"""A bonneted lorry of the 1960s: cab and bed as two bodies on one ladder frame, and its parts lying about."""
import math
import random

from mathutils import Matrix, Vector

import remains_transport_ground as dressing
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
from kit.props import at, lathe, new_mesh, tube
from kit.swept_tube import bent_tube
from remains_street_moves import merge, rested
from remains_transport_outline import Outline, roof, wall
from remains_transport_panels import Shell, flat, fold_slots, paint_slot, rusting, weathered
from remains_transport_running import RUST, axle, disc_rim, leaf_spring, strip, wheel
from remains_vehicles_skin import smooth

CAB = Outline(half_width=1.08, front=-1.96, rear=-0.72, radius=0.18)
CAB_FLOOR, BELT, HEAD, EAVE, ROOF = 1.02, 1.86, 2.44, 2.54, 2.72
SCREEN_LEAN = 0.2  # metres of setback per metre of height above the belt
NOSE, COWL = -3.3, CAB.front
BONNET_FOOT = 1.04
WHEEL_RADIUS, TYRE_WIDTH = 0.5, 0.27
FRONT_AXLE, REAR_AXLE = -2.65, 1.55
RAIL_X, RAIL_TOP = 0.42, 0.95
BED_FRONT, BED_REAR, BED_HALF, BED_HEIGHT = -0.45, 3.45, 1.13, 1.16
WING = ((-3.42, 0.76), (-3.22, 1.05), (-2.92, 1.18), (-2.42, 1.18), (-2.12, 1.03), (-1.94, 0.72), (-1.82, 0.62),
        (-1.0, 0.62))
ON_ITS_RIMS = -0.2


def _lean(v):
    near_front = 1.0 - smooth(v.y - CAB.front, 0.0, 0.55)
    return v + Vector((0.0, SCREEN_LEAN * max(0.0, v.z - BELT) * near_front, 0.0))


def cab(shell, mesh, holed, door_open=34.0):
    heights = (CAB_FLOOR - 0.06, EAVE)
    door = (-1.74, -0.9, CAB_FLOOR, HEAD)
    wall(shell, CAB, "front", heights, ((-0.93, -0.05, BELT, HEAD), (0.05, 0.93, BELT, HEAD)), holed, _lean)
    wall(shell, CAB, "rear", heights, ((-0.5, 0.5, 2.0, 2.32),), holed)
    wall(shell, CAB, "left", heights, (door,), holed, _lean)
    wall(shell, CAB, "right", heights, ((-1.66, -0.98, BELT, HEAD - 0.02),), holed, _lean)
    roof(shell, CAB, EAVE, ROOF, rusting(77.0, 0.45, 0.0), snap=_lean)
    _door(shell, door, door_open)
    _cab_inside(mesh)


def _door(shell, door, opened):
    """The driver's door hanging from its front hinge, dropped at the free end."""
    front, rear, low, high = door
    width, height = rear - front - 0.02, high - low - 0.02
    hinge = at(-CAB.half_width - 0.02, front, low, rz=opened) @ at(rz=-90.0) @ at(ry=-5.0) @ at(x=-width / 2)
    local = hinge.inverted()

    def window(p):
        q = local @ p
        return abs(q.x) < width / 2 - 0.09 and BELT - low < q.z < height - 0.08
    shell.panel(flat(hinge, width, height), (width, height), window, rusting(31.0, 0.9, 1.2),
                ((0.09, width - 0.09), (BELT - low, height - 0.08)))


def _cab_inside(mesh):
    half = CAB.half_width - 0.06
    parts.floor_pan(mesh, CAB.front + 0.04, CAB.rear - 0.04, half, CAB_FLOOR, seed=41.0, holes=0.2)
    parts.dashboard(mesh, CAB.front + 0.1, half, BELT - 0.04)
    parts.steering_wheel(mesh, (0.45, -1.5, 1.82), tilt=50.0, radius=0.25, column_to=(0.45, -1.85, 1.35))
    for x, sag in ((-0.5, 0.07), (0.5, 0.0)):
        parts.seat(mesh, x, -1.08, CAB_FLOOR + 0.12, width=0.55, recline=8.0, seed=int(x * 10) + 20, sagged=sag)
    for side in (-1, 1):
        bent_tube(mesh, [(side * 1.09, -1.88, 1.85), (side * 1.32, -1.95, 1.9), (side * 1.32, -1.95, 2.2)], 0.014, RUST)
        lathe(mesh, ((0.0, -0.012), (0.1, -0.008), (0.1, 0.008), (0.0, 0.012)), RUST,
              at(side * 1.32, -1.95, 2.3, rx=90) @ Matrix.Scale(1.4, 4, (0, 1, 0)), sides=10)


def _bonnet_point(u, v):
    y = NOSE + (COWL - NOSE) * v
    half, top = 0.4 + 0.18 * v, 1.62 + 0.24 * v
    angle = math.pi * (1 - u)
    across = math.copysign(abs(math.cos(angle)) ** 0.45, math.cos(angle))
    return Vector((half * across, y, BONNET_FOOT + (top - BONNET_FOOT) * max(0.0, math.sin(angle)) ** 0.45))


def bonnet(shell, holed, placed=None):
    place = placed or Matrix()
    hinge_line = lambda u, v: place @ _bonnet_point(u, v)
    shell.panel(hinge_line, (1.9, COWL - NOSE), None, holed, ((0.95,), ()), spacing=0.09)


def nose(shell, mesh, holed):
    """The radiator shell with its grille."""
    def point(u, v):
        x = 0.4 * (2 * u - 1)
        top = BONNET_FOOT + 0.58 * max(0.0, 1 - abs(x / 0.4) ** 4.4) ** 0.45
        return Vector((x, NOSE, BONNET_FOOT - 0.1 + v * (top - BONNET_FOOT + 0.1)))
    grille = lambda p: abs(p.x) < 0.28 and 1.06 < p.z < 1.48
    shell.panel(point, (0.8, 0.66), grille, holed, ((0.12, 0.68), (0.16, 0.6)), spacing=0.07)
    parts.grille(mesh, NOSE + 0.04, 0.28, 1.06, 1.48, seed=43, bars=8)
    bent_tube(mesh, [(x, NOSE - 0.012, z) for x, z in ((-0.29, 1.05), (-0.29, 1.49), (0.29, 1.49), (0.29, 1.05),
                                                        (-0.29, 1.05))], 0.018, RUST, bend_radius=0.07, sides=6)


def _along(path, share):
    """(y, z) at `share` of the length of a side-view polyline."""
    lengths = [math.dist(a, b) for a, b in zip(path, path[1:])]
    wanted = share * sum(lengths)
    for (a, b), length in zip(zip(path, path[1:]), lengths):
        if wanted <= length:
            break
        wanted -= length
    t = min(1.0, wanted / length)
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def wings(shell, mesh, holed, sides=(-1, 1)):
    """Separate front mudguards running into the step under each door."""
    length = sum(math.dist(a, b) for a, b in zip(WING, WING[1:]))
    for side in sides:
        inner, outer = 0.6, 1.16

        def point(u, v, side=side):
            y, z = _along(WING, v)
            x = inner + (outer - inner) * u if side > 0 else -outer + (outer - inner) * u
            across = (abs(x) - (inner + outer) / 2) / ((outer - inner) / 2)
            return Vector((x, y, z - 0.08 * across ** 2))
        shell.panel(point, (outer - inner, length), None, holed, spacing=0.085)
        lip = [_along(WING, k / 24) for k in range(25)]
        bent_tube(mesh, [(side * outer, y, z - 0.085) for y, z in lip], 0.018, RUST, bend_radius=0.02, sides=5)
        parts.headlamp(mesh, side * 0.74, -3.28, 1.24, radius=0.11)
        tube(mesh, [(side * 0.74, -3.2, 1.22), (side * 0.72, -3.1, 1.05)], 0.02, RUST, sides=6)


def chassis(mesh, rear=3.4, front=-3.4):
    """The ladder frame with engine, axles, springs, drive line and tank."""
    for side in (-1, 1):
        x = side * RAIL_X
        strip(mesh, [(x, front, RAIL_TOP - 0.09), (x, FRONT_AXLE, RAIL_TOP - 0.09), (x, rear, RAIL_TOP - 0.09)],
              0.075, 0.18)
        leaf_spring(mesh, x, FRONT_AXLE, WHEEL_RADIUS, 1.0, 4)
        leaf_spring(mesh, x, REAR_AXLE, WHEEL_RADIUS, 1.35, 6)
    for y in (front + 0.08, -2.1, -1.0, 0.1, 1.0, 2.2, rear - 0.05):
        strip(mesh, [(-RAIL_X, y, RAIL_TOP - 0.1), (RAIL_X, y, RAIL_TOP - 0.1)], 0.08, 0.1)
    axle(mesh, FRONT_AXLE, WHEEL_RADIUS, 0.9)
    axle(mesh, REAR_AXLE, WHEEL_RADIUS, 1.0, thickness=0.085, differential=True)
    tube(mesh, [(0.0, -1.9, 0.8), (0.0, REAR_AXLE - 0.15, WHEEL_RADIUS)], 0.045, RUST, sides=8)
    bent_tube(mesh, [(0.2, -2.6, 0.85), (0.3, -1.6, 0.68), (0.32, 0.6, 0.66), (0.62, 1.0, 0.7), (0.64, 3.3, 0.66)],
              0.04, RUST, bend_radius=0.2, sides=8)
    engine = new_mesh()
    parts.engine_block(engine, (0.0, 0.0, 0.0))
    merge(mesh, engine, at(0.0, FRONT_AXLE + 0.1, 0.97) @ Matrix.Scale(1.55, 4))
    drum = ((0.0, -0.45), (0.2, -0.45), (0.25, -0.41), (0.25, 0.41), (0.2, 0.45), (0.0, 0.45))
    lathe(mesh, drum, RUST, at(-0.74, 0.1, 0.72, rx=90), sides=16)
    for y in (-0.15, 0.35):
        strip(mesh, [(-0.42, y, 0.82), (-0.74, y, 0.98), (-1.01, y, 0.72), (-0.74, y, 0.45), (-0.42, y, 0.75)],
              0.06, 0.02, up=(0.0, 1.0, 0.0))


def front_bumper(mesh, tilt=4.0):
    path = [(-1.14, -3.32, 0.76), (-0.92, -3.48, 0.76), (0.92, -3.48, 0.76), (1.14, -3.32, 0.76)]
    drop = math.tan(math.radians(tilt))
    strip(mesh, [(x, y, z + x * drop) for x, y, z in path], 0.05, 0.17)


def _sagged(x, y, z, amount):
    share = min(1.0, max(0.0, (y - BED_FRONT) / (BED_REAR - BED_FRONT)))
    across = 0.55 + 0.45 * x / BED_HALF
    return (x, y, z - amount * math.sin(math.pi * share) * across - amount * 0.5 * share * across)


def bed(mesh):
    """Boards gone: the steel frame, sagging most on one side, the headboard hoop and a few stake posts."""
    steps = [BED_FRONT + (BED_REAR - BED_FRONT) * k / 12 for k in range(13)]
    for side in (-1, 1):
        x = side * BED_HALF
        strip(mesh, [_sagged(x, y, BED_HEIGHT, 0.2) for y in steps], 0.07, 0.12)
        strip(mesh, [_sagged(side * RAIL_X, y, BED_HEIGHT - 0.14, 0.04) for y in steps], 0.08, 0.12)
    rng = random.Random("bed")
    for k in range(8):
        y = BED_FRONT + 0.04 + k * (BED_REAR - BED_FRONT - 0.08) / 7
        dropped = k == 5
        path = [_sagged(x, y, BED_HEIGHT - 0.07, 0.2) for x in (-BED_HALF, -RAIL_X, 0.0, RAIL_X, BED_HALF)]
        if dropped:
            path[-2:] = [(RAIL_X, y + 0.1, 0.99), (BED_HALF - 0.08, y + 0.35, 0.55)]
        strip(mesh, path, 0.08, 0.07)
    for side, shares in ((-1, (0.02, 0.34, 0.66, 0.98)), (1, (0.02, 0.66))):
        for share in shares:
            y = BED_FRONT + (BED_REAR - BED_FRONT) * share
            foot = Vector(_sagged(side * BED_HALF, y, BED_HEIGHT, 0.2))
            lean = Vector((side * rng.uniform(0.0, 0.16), rng.uniform(-0.1, 0.1), rng.uniform(0.42, 0.55)))
            strip(mesh, [foot, foot + lean], 0.06, 0.06, up=(0.0, 1.0, 0.0))
    for x in (-BED_HALF, -0.55, 0.0, 0.55, BED_HALF):
        tube(mesh, [(x, BED_FRONT, BED_HEIGHT - 0.1), (x, BED_FRONT - 0.02, 2.12 if abs(x) > 1 else 2.0)],
             0.028, RUST, sides=6)
    for z in (1.55, 2.02):
        bent_tube(mesh, [(-BED_HALF, BED_FRONT, z), (0.0, BED_FRONT - 0.04, z - 0.03), (BED_HALF, BED_FRONT, z)],
                  0.026, RUST, sides=6)
    fallen = [_sagged(x, BED_REAR, BED_HEIGHT - 0.02, 0.2) for x in (-BED_HALF, 0.0)]
    bent_tube(mesh, [*fallen, (BED_HALF - 0.15, BED_REAR + 0.02, 0.5)], 0.04, RUST, sides=6)


def lorry():
    car = new_mesh()
    shell = Shell(paint_slot("LorryWreck"))
    holed = rusting(3.0, 0.8, 1.05)
    cab(shell, car, holed)
    bonnet(shell, rusting(8.0, 0.45, 0.9))
    nose(shell, car, rusting(5.0, 0.4, 0.8))
    wings(shell, car, rusting(12.0, 0.85, 0.7))
    shell.emit(car, weathered(17.0, dents=(((-0.9, -3.0, 1.2), 0.5, (0.07, 0.03, -0.1)),
                                           ((0.5, -1.5, 2.68), 0.55, (0.0, 0.0, -0.1)),
                                           ((1.08, -1.0, 1.5), 0.45, (-0.07, 0.0, 0.0)))))
    chassis(car)
    front_bumper(car)
    bed(car)
    for side in (-1, 1):
        wheel(car, (side * 0.93, FRONT_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 2.0 + side,
              torn=0.34 if side > 0 else 1.0)
        wheel(car, (side * 1.0, REAR_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 7.0 + side,
              torn=0.42, dual=True)
    result = new_mesh()
    merge(result, car, at(z=ON_ITS_RIMS, rx=0.3, ry=1.0))
    ground.moss(result, ((-0.2, -1.2, 0.3), (0.5, -2.4, 0.15)), "lorry")
    dressing.surround(result, 1.12, 3.3, "lorry", grass=80, weeds=9)
    dressing.inside(result, ((0.2, 0.3), (-0.5, 2.5), (0.6, 3.0), (-0.1, -0.1)), 0.0, "lorry bed",
                    height=(0.45, 0.85), scale=(2.6, 3.6))
    dressing.perches(result, "LorryWreck", ((0.0, -1.3), (-BED_HALF, 0.55), (0.0, -0.47)))
    return fold_slots(result)


def cab_dropped():
    car = new_mesh()
    shell = Shell(paint_slot("LorryCabDropped"))
    cab(shell, car, rusting(19.0, 0.95, 1.35), door_open=20.0)
    shell.emit(car, weathered(23.0, dents=(((1.0, -1.5, 2.6), 0.8, (-0.16, 0.0, -0.14)),)))
    result = new_mesh()
    merge(result, car, at(z=-0.02, rx=-5.0, ry=7.0) @ at(y=1.34, z=-0.94))
    dressing.surround(result, 1.15, 0.75, "cab", grass=40, weeds=5)
    dressing.inside(result, ((0.3, 0.0), (-0.4, -0.2)), 0.0, "cab floor", height=(0.35, 0.7))
    return fold_slots(result)


def chassis_bare():
    frame = new_mesh()
    chassis(frame, rear=3.0, front=-3.1)
    for side in (-1, 1):
        wheel(frame, (side * 0.93, FRONT_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 4.0, torn=1.0)
        wheel(frame, (side * 0.93, REAR_AXLE, WHEEL_RADIUS), WHEEL_RADIUS, TYRE_WIDTH, side, 6.0,
              torn=0.5 if side < 0 else 1.0)
    result = new_mesh()
    merge(result, frame, at(y=0.05, z=-0.22, ry=1.2))
    dressing.surround(result, 1.05, 3.2, "chassis", grass=80, weeds=8)
    dressing.inside(result, ((0.0, -0.8), (0.1, 0.6), (-0.1, 2.4)), 0.0, "frame", height=(0.5, 0.9))
    return fold_slots(result)


def bonnet_fallen():
    part = new_mesh()
    shell = Shell(paint_slot("LorryBonnetFallen"))
    bonnet(shell, rusting(61.0, 0.7, 1.2), at(rz=12.0) @ at(y=2.62, z=-1.5))
    shell.emit(part, weathered(63.0, dents=(((0.2, 0.0, 0.35), 0.6, (0.05, 0.0, -0.17)),)), thickness=0.01)
    result = new_mesh()
    merge(result, part, Matrix.Scale(0.5, 4, (0, 0, 1)) @ at(rx=3.0, ry=9.0))
    result = rested(result, sink=0.03)
    dressing.grass_round(result, 0.7, 0.68, 24, "bonnet")
    return fold_slots(result)


def wheels_loose():
    """A double wheel left leaning and a bare rim beside it."""
    pair = new_mesh()
    wheel(pair, (0.15, 0.0, 0.0), WHEEL_RADIUS, TYRE_WIDTH, 1, 15.0, torn=0.36, dual=True)
    loose = new_mesh()
    disc_rim(loose, WHEEL_RADIUS, TYRE_WIDTH, at(), 1)
    result = new_mesh()
    merge(result, pair, at(-0.18, 0.0, 0.43, ry=-14.0, rz=8.0))
    merge(result, loose, at(0.42, -0.25, 0.17, ry=-74.0, rz=-25.0))
    dressing.grass_round(result, 0.6, 0.48, 24, "wheels")
    return fold_slots(result)


def axle_rusted():
    part = new_mesh()
    axle(part, 0.0, 0.0, 0.95, thickness=0.075, differential=True)
    for side in (-1, 1):
        leaf_spring(part, side * RAIL_X, 0.0, 0.0, 0.95, 5)
    disc_rim(part, WHEEL_RADIUS, TYRE_WIDTH, at(0.95, 0.0, 0.0), 1)
    lathe(part, ((0.0, -0.08), (0.19, -0.08), (0.2, 0.06), (0.12, 0.07), (0.1, 0.14), (0.0, 0.15)), RUST,
          at(-0.92, 0.0, 0.0, ry=-90), sides=20)
    result = new_mesh()
    merge(result, part, at(z=0.27, ry=4.0, rx=14.0))
    dressing.grass_round(result, 0.95, 0.42, 24, "axle")
    return fold_slots(result)
