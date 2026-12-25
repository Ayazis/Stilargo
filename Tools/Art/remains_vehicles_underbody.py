"""The underside of a 1970s saloon, shown when it lies on its side: sills, chassis rails, floor ribs, exhaust, prop
shaft, rear axle on leaf springs, front suspension, fuel tank and wheel wells that have a back to them.

Car coordinates: the front faces -Y, z = 0 is the road. Everything hangs below the floor at FLOOR."""
import math

from mathutils import Matrix, Vector

from kit.props import at, box, lathe, sheet, tube
from kit.swept_tube import bent_tube
from remains_vehicles_parts import IRON, RUST

FLOOR = 0.27
SILL_X = 0.755
RAIL_X = 0.43
SHAFT_Z = 0.21
AXLE_Z = 0.29
EXHAUST_X = -0.27
EXHAUST_Z = 0.165


def _beam(mesh, start, end, width, height, material, chamfer=0.012):
    """A pressed box section from `start` to `end`."""
    start, end = Vector(start), Vector(end)
    along = end - start
    place = Matrix.Translation((start + end) / 2) @ along.to_track_quat("Y", "Z").to_matrix().to_4x4()
    box(mesh, (width, along.length, height), material, place, chamfer=chamfer)


def _run(mesh, points, width, height, material):
    for start, end in zip(points, points[1:]):
        _beam(mesh, start, end, width, height, material)


def _disc(mesh, centre, radius, thickness, material, sides=18, **turn):
    half = thickness / 2
    profile = ((0.0, -half), (radius * 0.86, -half), (radius, -half * 0.4), (radius, half * 0.4),
               (radius * 0.86, half), (0.0, half))
    lathe(mesh, profile, material, at(*centre, **turn), sides=sides)


def _sills_and_rails(mesh, shape):
    front, rear = shape.wheel_ys
    start, stop = front + shape.arch_radius + 0.02, rear - shape.arch_radius - 0.02
    for side in (-1, 1):
        x = side * SILL_X
        _beam(mesh, (x, start, 0.245), (x, stop, 0.245), 0.12, 0.1, RUST, chamfer=0.025)
        _beam(mesh, (x + side * 0.03, start, 0.185), (x + side * 0.03, stop, 0.185), 0.014, 0.035, IRON, chamfer=0.004)
        for y in (start + 0.18, stop - 0.18):
            box(mesh, (0.09, 0.14, 0.035), IRON, at(x - side * 0.02, y, 0.19), chamfer=0.008)
        rail = [(side * RAIL_X, shape.front + 0.12, 0.34), (side * RAIL_X, front - 0.3, 0.33),
                (side * 0.4, front, 0.43), (side * RAIL_X, front + 0.42, 0.235), (side * RAIL_X, rear - 0.42, 0.235),
                (side * 0.45, rear, 0.47), (side * RAIL_X, rear + 0.32, 0.4), (side * RAIL_X, shape.rear - 0.14, 0.4)]
        _run(mesh, rail, 0.085, 0.075, RUST)


def _floor_stiffeners(mesh, shape):
    """Cross members either side of the tunnel and short pressed ribs in the rear footwells. All in the floor's own
    rust, so the dark machinery stands out against them."""
    for y in (-0.62, 0.05, 0.62):
        for side in (-1, 1):
            _beam(mesh, (side * 0.14, y, 0.248), (side * (SILL_X - 0.05), y, 0.248), 0.085, 0.05, RUST)
    for x in (-0.61, 0.16, 0.61):
        _beam(mesh, (x, 0.72, 0.268), (x, 0.96, 0.268), 0.06, 0.028, RUST)
    _beam(mesh, (-0.74, shape.wheel_ys[1] - 0.48, 0.3), (0.74, shape.wheel_ys[1] - 0.48, 0.3), 0.1, 0.11, RUST)


def _drivetrain(mesh, shape):
    front, rear = shape.wheel_ys
    gearbox = ((0.0, -0.24), (0.15, -0.23), (0.14, -0.1), (0.09, 0.0), (0.075, 0.17), (0.055, 0.25), (0.0, 0.26))
    lathe(mesh, gearbox, IRON, at(0.02, front + 0.58, 0.3, rx=-90), sides=18)
    box(mesh, (0.3, 0.34, 0.11), IRON, at(0.02, front + 0.05, 0.27), chamfer=0.04)
    joints = [(0.02, front + 0.88, SHAFT_Z + 0.04), (0.01, 0.34, SHAFT_Z), (0.0, rear - 0.2, AXLE_Z - 0.05)]
    for start, end in zip(joints, joints[1:]):
        tube(mesh, [start, end], 0.042, IRON, sides=10)
    for joint in joints:
        _disc(mesh, joint, 0.072, 0.06, RUST, sides=10, rx=90)
    _beam(mesh, (-0.14, 0.34, SHAFT_Z - 0.04), (0.16, 0.34, SHAFT_Z - 0.04), 0.07, 0.04, IRON)


def _differential(mesh, rear):
    casing = ((0.0, -0.2), (0.05, -0.19), (0.085, -0.11), (0.165, -0.04), (0.175, 0.03), (0.145, 0.09), (0.0, 0.11))
    lathe(mesh, casing, IRON, at(0.0, rear, AXLE_Z, rx=-90), sides=20)
    _disc(mesh, (0.0, rear + 0.105, AXLE_Z), 0.13, 0.035, RUST, rx=90)
    for k in range(8):
        angle = math.tau * k / 8
        place = (0.105 * math.cos(angle), rear + 0.128, AXLE_Z + 0.105 * math.sin(angle))
        _disc(mesh, place, 0.014, 0.018, IRON, sides=6, rx=90)


def _rear_axle(mesh, shape):
    rear = shape.wheel_ys[1]
    tube(mesh, [(-shape.track + 0.06, rear, AXLE_Z), (shape.track - 0.06, rear, AXLE_Z)], 0.052, IRON, sides=12)
    _differential(mesh, rear)
    for side in (-1, 1):
        _disc(mesh, (side * (shape.track - 0.11), rear, AXLE_Z), 0.13, 0.08, RUST, ry=90)
        x = side * 0.52
        for leaf, reach in enumerate((0.62, 0.45, 0.28)):
            drop = leaf * 0.022
            spring = [(x, rear - reach, 0.25 - drop * 0.3 + 0.08 * (reach / 0.62) ** 2),
                      (x, rear - reach * 0.45, 0.215 - drop), (x, rear, 0.21 - drop),
                      (x, rear + reach * 0.45, 0.215 - drop),
                      (x, rear + reach, 0.25 - drop * 0.3 + 0.1 * (reach / 0.62) ** 2)]
            _run(mesh, spring, 0.065, 0.018, IRON if leaf else RUST)
        tube(mesh, [(side * 0.4, rear + 0.06, 0.2), (side * 0.34, rear - 0.16, 0.4)], 0.032, RUST, sides=8)


def _coil(mesh, centre, radius, low, high, turns=6):
    steps = turns * 8
    points = [(centre[0] + radius * math.cos(math.tau * turns * k / steps),
               centre[1] + radius * math.sin(math.tau * turns * k / steps), low + (high - low) * k / steps)
              for k in range(steps + 1)]
    tube(mesh, points, 0.017, IRON, sides=4)


def _front_suspension(mesh, shape):
    front = shape.wheel_ys[0]
    _beam(mesh, (-0.46, front + 0.02, 0.27), (0.46, front + 0.02, 0.27), 0.17, 0.09, RUST, chamfer=0.03)
    for side in (-1, 1):
        joint = (side * 0.6, front, 0.215)
        for pivot_y in (front - 0.24, front + 0.24):
            tube(mesh, [(side * 0.34, pivot_y, 0.23), joint], 0.034, IRON, sides=8)
        _beam(mesh, (side * 0.38, front, 0.215), (side * 0.55, front, 0.215), 0.22, 0.022, RUST)
        _disc(mesh, joint, 0.052, 0.07, RUST, sides=10)
        _coil(mesh, (side * 0.48, front), 0.075, 0.21, 0.5)
        _disc(mesh, (side * (shape.track - 0.1), front, shape.wheel_radius), 0.14, 0.035, IRON, ry=90)
        tube(mesh, [(side * 0.16, front + 0.2, 0.25), (side * 0.61, front + 0.13, 0.27)], 0.018, RUST, sides=6)
    bent_tube(mesh, [(-0.6, front - 0.1, 0.22), (-0.4, front - 0.33, 0.2), (0.4, front - 0.33, 0.2),
                     (0.6, front - 0.1, 0.22)], 0.018, IRON, bend_radius=0.1, sides=8)


def _silencer(mesh, centre, length, radius):
    """An oval can, flatter than it is wide."""
    half = length / 2
    profile = ((0.0, -half - 0.02), (radius * 0.45, -half - 0.015), (radius * 0.95, -half + 0.03),
               (radius, -half + 0.06), (radius, half - 0.06), (radius * 0.95, half - 0.03),
               (radius * 0.45, half + 0.015), (0.0, half + 0.02))
    place = at(*centre) @ Matrix.Diagonal((1.25, 1.0, 0.72, 1.0)) @ at(rx=-90)
    lathe(mesh, profile, IRON, place, sides=16)
    for y in (-half + 0.07, half - 0.07):
        band = [(centre[0] + radius * 1.28 * math.cos(math.tau * k / 18), centre[1] + y,
                 centre[2] + radius * 0.74 * math.sin(math.tau * k / 18)) for k in range(18)]
        tube(mesh, band, 0.011, RUST, sides=4, closed=True)


def _exhaust(mesh, shape):
    front, rear = shape.wheel_ys
    down_pipe = [(0.2, front + 0.02, 0.42), (0.16, front + 0.2, 0.2), (EXHAUST_X, front + 0.55, EXHAUST_Z),
                 (EXHAUST_X, 0.12, EXHAUST_Z)]
    bent_tube(mesh, down_pipe, 0.036, IRON, bend_radius=0.12, sides=8)
    _silencer(mesh, (EXHAUST_X - 0.03, 0.45, EXHAUST_Z - 0.02), 0.7, 0.13)
    over_axle = [(EXHAUST_X, 0.78, EXHAUST_Z), (-0.3, rear - 0.28, 0.2), (-0.33, rear, 0.43), (-0.4, rear + 0.3, 0.27),
                 (-0.44, rear + 0.45, 0.25)]
    bent_tube(mesh, over_axle, 0.036, IRON, bend_radius=0.1, sides=8)
    _silencer(mesh, (-0.44, rear + 0.62, 0.25), 0.3, 0.085)
    bent_tube(mesh, [(-0.44, rear + 0.78, 0.25), (-0.47, shape.rear - 0.14, 0.3), (-0.47, shape.rear + 0.07, 0.3)],
              0.032, IRON, bend_radius=0.08, sides=8)


def _fuel_tank(mesh, shape):
    y = shape.wheel_ys[1] + 0.46
    box(mesh, (0.72, 0.48, 0.23), IRON, at(0.14, y, 0.315), chamfer=0.08)
    box(mesh, (0.78, 0.54, 0.02), RUST, at(0.14, y, 0.315), chamfer=0.006)
    for x in (-0.03, 0.31):
        bent_tube(mesh, [(x, y - 0.3, 0.4), (x, y - 0.24, 0.19), (x, y + 0.24, 0.19), (x, y + 0.3, 0.4)], 0.017,
                  RUST, bend_radius=0.04, sides=5)
    _disc(mesh, (0.27, y, 0.192), 0.035, 0.03, IRON, sides=8)
    bent_tube(mesh, [(0.45, y, 0.35), (0.6, y + 0.04, 0.38), (0.74, y + 0.02, 0.62)], 0.033, IRON, bend_radius=0.08,
              sides=8)


def _well_backs(mesh, shape):
    """Each arch closed towards the middle of the car, so the wheel sits in a deep pocket."""
    radius = shape.arch_radius - 0.005
    for wheel in shape.wheel_ys:
        for side in (-1, 1):
            x = side * (shape.half_width(wheel) - 0.34)

            def point(u, v, wheel=wheel, side=side, x=x):
                angle = math.radians(5 + 170 * (u if side < 0 else 1.0 - u))
                reach = radius * (0.12 + 0.88 * v)
                return (x, wheel - reach * math.cos(angle), shape.wheel_radius + reach * math.sin(angle))
            sheet(mesh, (10, 2), point, lambda u, v: True, 0.006, IRON, (radius * 3, radius), stray=0.0)


def underside(mesh, shape):
    _sills_and_rails(mesh, shape)
    _floor_stiffeners(mesh, shape)
    _drivetrain(mesh, shape)
    _rear_axle(mesh, shape)
    _front_suspension(mesh, shape)
    _exhaust(mesh, shape)
    _fuel_tank(mesh, shape)
    _well_backs(mesh, shape)
