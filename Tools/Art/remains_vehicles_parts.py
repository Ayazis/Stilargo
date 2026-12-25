"""What is seen through a wreck's openings and under it: floor, seats, dashboard, engine, running gear, bumpers,
lamps. All bare iron and rags, built from bent tube, pressed sheet and turned parts."""
import math
import random

from mathutils import Vector, noise

from kit.props import at, box, lathe, lump, sheet, tube
from kit.swept_tube import bent_tube

RUST = "RustedMetal"
IRON = "CastIron"
RUBBER = "PerishedRubber"
CLOTH = "RottenCanvas"


def _torn(seed, share, cell=4.0):
    """A keep(u, v) that leaves ragged holes in roughly `share` of a sheet."""
    def keep(u, v):
        return noise.noise(Vector((u * cell * 1.7, v * cell * 2.3, seed))) > share - 0.55
    return keep


def floor_pan(mesh, y_from, y_to, half_width, height, seed=1.0, holes=0.22):
    """The pressed floor with its tunnel and ribs, rusted through in places."""
    def point(u, v):
        x = -half_width + 2 * half_width * u
        y = y_from + (y_to - y_from) * v
        tunnel = 0.11 * math.exp(-(x / 0.12) ** 4)
        rib = 0.012 * max(0.0, math.sin(y * 24.0)) ** 4
        return (x, y, height + tunnel + rib)
    sheet(mesh, (15, max(5, int((y_to - y_from) / 0.13))), point, _torn(seed, holes), 0.008, RUST,
          (2 * half_width, y_to - y_from), stray=0.3)


def bulkhead(mesh, y, half_width, low, high, seed=2.0, lean=0.0, holes=0.12):
    def point(u, v):
        x = -half_width + 2 * half_width * u
        z = low + (high - low) * v
        pressed = 0.018 * math.exp(-((z - (low + high) / 2) / 0.07) ** 2)
        return (x, y + lean * v + pressed, z)
    sheet(mesh, (16, 6), point, _torn(seed, holes), 0.008, RUST, (2 * half_width, high - low), stray=0.3)


def wheel_well(mesh, centre_y, side, half_width, radius, height):
    """The inner arch over a wheel, so no one looks through the car there."""
    inner = half_width - 0.34

    def point(u, v):
        angle = math.radians(5 + 170 * v)
        x = side * (inner + (half_width - 0.025 - inner) * u)
        return (x, centre_y - radius * math.cos(angle), height + radius * math.sin(angle))
    flip = (lambda u, v: point(1 - u, v)) if side < 0 else point
    sheet(mesh, (3, 12), flip, _torn(centre_y + side, 0.08), 0.006, RUST, (0.34, radius * 3), stray=0.2)


def _zigzag(mesh, start, end, across, waves, radius=0.0045):
    """A sinuous seat spring from `start` to `end`, swinging `across` to either side."""
    start, end, across = Vector(start), Vector(end), Vector(across)
    points = [start]
    for k in range(1, waves * 2):
        points.append(start.lerp(end, k / (waves * 2)) + across * (1 if k % 2 else -1))
    points.append(end)
    tube(mesh, points, radius, IRON, sides=3)


def seat(mesh, x, y, floor, width=0.46, recline=16.0, seed=0, sagged=0.0, scraps=3):
    """A front seat rotted to its tube frame and springs, a few scraps of cover hanging on."""
    rng = random.Random(f"seat {seed}")
    half = width / 2
    front, back = y - 0.24, y + 0.22
    base = floor + 0.17 - sagged
    lean = math.radians(recline)
    top = Vector((0.0, back + 0.55 * math.sin(lean), base + 0.55 * math.cos(lean)))
    ring = [(x - half, front, base + 0.03), (x + half, front, base + 0.03), (x + half, back, base),
            (x - half, back, base), (x - half, front, base + 0.03)]
    bent_tube(mesh, ring, 0.014, RUST, bend_radius=0.05, sides=6)
    hoop = [(x - half, back, base), (x - half + 0.02, top.y, top.z - 0.02), (x + half - 0.02, top.y, top.z - 0.02),
            (x + half, back, base)]
    bent_tube(mesh, hoop, 0.014, RUST, bend_radius=0.09, sides=6)
    for k in range(4):
        sx = x - half + width * (k + 0.5) / 4
        _zigzag(mesh, (sx, front, base + 0.03), (sx, back, base - 0.035 - 0.03 * rng.random()), (0.028, 0, 0), 5)
    for k in range(3):
        share = (k + 1) / 4
        level = Vector((0.0, back + (top.y - back) * share, base + (top.z - base) * share))
        _zigzag(mesh, (x - half, level.y, level.z), (x + half, level.y, level.z - rng.uniform(0.0, 0.04)),
                (0, 0, 0.03), 6)
    for sx in (x - half + 0.05, x + half - 0.05):
        for sy in (front + 0.06, back - 0.06):
            tube(mesh, [(sx, sy, floor), (sx, sy, base)], 0.012, IRON, sides=6)
    for _ in range(scraps):
        lump(mesh, (x + rng.uniform(-half, half) * 0.7, rng.uniform(front, back), base + 0.01),
             (rng.uniform(0.09, 0.2), rng.uniform(0.07, 0.15), 0.035), CLOTH, rng, 0.6)


def bench(mesh, y, floor, half_width, seed=5, scraps=4):
    """The rear bench as its wire frame."""
    rng = random.Random(f"bench {seed}")
    front, back, base = y - 0.26, y + 0.18, floor + 0.2
    top_y, top_z = back + 0.14, base + 0.46
    ring = [(-half_width, front, base), (half_width, front, base), (half_width, back, base - 0.02),
            (-half_width, back, base - 0.02), (-half_width, front, base)]
    bent_tube(mesh, ring, 0.012, RUST, bend_radius=0.06, sides=6)
    hoop = [(-half_width, back, base), (-half_width + 0.03, top_y, top_z), (half_width - 0.03, top_y, top_z - 0.03),
            (half_width, back, base)]
    bent_tube(mesh, hoop, 0.012, RUST, bend_radius=0.08, sides=6)
    for k in range(8):
        sx = -half_width + 2 * half_width * (k + 0.5) / 8
        _zigzag(mesh, (sx, front, base), (sx, back, base - 0.04), (0.03, 0, 0), 4)
        _zigzag(mesh, (sx, back + 0.02, base + 0.05), (sx, top_y, top_z - 0.02), (0.03, 0, 0), 4)
    for _ in range(scraps):
        lump(mesh, (rng.uniform(-half_width, half_width) * 0.85, rng.uniform(front, back), base - 0.02),
             (rng.uniform(0.12, 0.28), rng.uniform(0.1, 0.2), 0.04), CLOTH, rng, 0.6)


def dashboard(mesh, y, half_width, height):
    """The pressed dash shell with its binnacle and the holes where dials and radio sat."""
    profile = ((0.0, 0.035), (0.10, 0.03), (0.19, 0.0), (0.205, -0.085), (0.14, -0.155), (0.04, -0.175))

    def along(v):
        k = min(len(profile) - 2, int(v * (len(profile) - 1)))
        t = v * (len(profile) - 1) - k
        (a, za), (b, zb) = profile[k], profile[k + 1]
        return a + (b - a) * t, za + (zb - za) * t

    def point(u, v):
        x = half_width - 2 * half_width * u
        dy, dz = along(v)
        binnacle = 0.075 * math.exp(-((x + 0.36) / 0.17) ** 4) if v < 0.55 else 0.0
        return (x, y + dy, height + dz + binnacle * math.sin(math.pi * min(1.0, v / 0.55)))

    def keep(u, v):
        x = half_width - 2 * half_width * u
        dial = min(math.hypot(x + 0.43, (v - 0.71) * 0.3), math.hypot(x + 0.29, (v - 0.71) * 0.3)) < 0.052
        radio = abs(x - 0.02) < 0.09 and 0.64 < v < 0.8
        return not dial and not radio
    sheet(mesh, (38, 10), point, keep, 0.007, IRON, (2 * half_width, 0.45), stray=0.05)


def steering_wheel(mesh, centre, tilt=24.0, radius=0.2, column_to=None, broken=False):
    centre = Vector(centre)
    lean = math.radians(tilt)
    up = Vector((0.0, -math.sin(lean), math.cos(lean)))
    right = Vector((1.0, 0.0, 0.0))

    def on_rim(angle, r=radius):
        return centre + right * math.cos(angle) * r + up * math.sin(angle) * r

    count = 24 if broken else 32
    rim = [on_rim(math.tau * k / 32) for k in range(count + 1)]
    tube(mesh, rim, 0.015, RUBBER, sides=8, closed=False)
    for angle in (math.radians(200), math.radians(340)):
        bent_tube(mesh, [on_rim(angle, radius - 0.01), centre + Vector((0, 0.015, 0))], 0.009, IRON, sides=6)
    hub = at(*centre, rx=90 - tilt)
    lathe(mesh, ((0.0, -0.02), (0.045, -0.018), (0.04, 0.02), (0.0, 0.03)), IRON, hub, sides=14)
    foot = Vector(column_to) if column_to else centre + Vector((0.0, -0.32, -0.16))
    tube(mesh, [centre, foot], 0.019, IRON, sides=10)


def levers(mesh, y, floor):
    for x, dy, lean, length in ((0.0, 0.0, 0.06, 0.34), (-0.09, 0.3, -0.16, 0.2)):
        tip = (x, y + dy + lean, floor + 0.11 + length)
        bent_tube(mesh, [(x, y + dy, floor + 0.08), tip], 0.008, IRON, sides=6)
        lathe(mesh, ((0.0, 0.0), (0.02, 0.008), (0.024, 0.03), (0.0, 0.045)), RUBBER, at(*tip), sides=10)


def engine_block(mesh, at_point, turn=0.0):
    """An inline four: block, head, rocker cover, manifolds, sump, pulleys, bell housing. Origin at its middle."""
    place = at(*at_point, rz=turn)

    def p(x, y, z):
        return place @ Vector((x, y, z))

    def turned(profile, centre, material, sides=16, **angles):
        lathe(mesh, profile, material, place @ at(*centre, **angles), sides=sides)

    box(mesh, (0.24, 0.44, 0.22), IRON, place @ at(0, 0, 0.0), chamfer=0.02)
    box(mesh, (0.22, 0.46, 0.015), RUST, place @ at(0, 0, 0.118), chamfer=0.003)
    box(mesh, (0.2, 0.43, 0.085), IRON, place @ at(0, 0, 0.168), chamfer=0.015)
    box(mesh, (0.15, 0.40, 0.06), RUST, place @ at(-0.01, 0, 0.24), chamfer=0.028)
    turned(((0.0, 0.0), (0.028, 0.0), (0.026, 0.028), (0.0, 0.032)), (-0.01, 0.11, 0.268), IRON, 12)
    for k in range(5):
        for side in (-1, 1):
            turned(((0.0, 0.0), (0.011, 0.0), (0.011, 0.014), (0.0, 0.016)), (side * 0.09, -0.18 + k * 0.09, 0.21),
                   RUST, 6)
    for k in range(4):
        y = -0.16 + k * 0.105
        turned(((0.0, -0.035), (0.043, -0.03), (0.043, 0.03), (0.0, 0.035)), (0.12, y, -0.01), IRON, 14, ry=90)
        bent_tube(mesh, [p(0.1, y, 0.16), p(0.2, y, 0.14), p(0.21, y * 0.45, -0.03), p(0.2, 0.06, -0.14)], 0.024,
                  RUST, bend_radius=0.07, sides=8)
        bent_tube(mesh, [p(-0.1, y, 0.15), p(-0.19, y, 0.19), p(-0.2, y * 0.5, 0.21)], 0.022, IRON, sides=8)
    tube(mesh, [p(-0.2, -0.17, 0.21), p(-0.2, 0.17, 0.21)], 0.035, IRON, sides=10)
    box(mesh, (0.2, 0.36, 0.1), RUST, place @ at(0, 0.01, -0.165), chamfer=0.035)
    for x, z, r in ((0.0, -0.08, 0.075), (0.02, 0.09, 0.05), (-0.16, 0.04, 0.048)):
        turned(((0.0, -0.018), (r, -0.016), (r, -0.006), (r * 0.72, 0.0), (r, 0.006), (r, 0.016), (0.0, 0.018)),
               (x, -0.255, z), RUST, 18, rx=90)
    belt = [p(*c) for c in ((0.072, -0.256, -0.08), (0.066, -0.256, 0.095), (0.02, -0.256, 0.14),
                            (-0.19, -0.256, 0.075), (-0.2, -0.256, 0.02), (-0.04, -0.256, -0.155))]
    tube(mesh, belt, 0.006, RUBBER, sides=4, closed=True)
    turned(((0.0, -0.06), (0.055, -0.055), (0.062, 0.03), (0.0, 0.05)), (-0.16, -0.19, 0.04), IRON, 16, rx=90)
    turned(((0.0, 0.0), (0.16, 0.0), (0.15, 0.05), (0.085, 0.14), (0.07, 0.24), (0.0, 0.25)), (0, 0.22, -0.02),
           IRON, 22, rx=-90)
    for y in (-0.12, 0.12):
        bent_tube(mesh, [p(-0.11, y, -0.02), p(-0.2, y, -0.1), p(-0.24, y, -0.1)], 0.02, RUST, sides=6)
    bent_tube(mesh, [p(0.0, -0.2, 0.2), p(0.03, -0.3, 0.22), p(0.02, -0.37, 0.14)], 0.026, RUBBER, sides=8)


def engine_bay(mesh, shape, engine=True):
    """Inner wings, radiator frame and what is left in the bay."""
    wheel = shape.wheel_ys[0]
    front = shape.front + 0.2
    half = shape.half_width(wheel) - 0.3
    for side in (-1, 1):
        def point(u, v, side=side):
            y = front + (shape.cowl - front) * (u if side > 0 else 1 - u)
            return (side * half, y, 0.34 + 0.38 * v)
        sheet(mesh, (10, 4), point, _torn(side * 3.0, 0.1), 0.008, RUST, (1.3, 0.38), stray=0.25)
    bulkhead(mesh, front, 0.5, 0.33, 0.36, seed=9.0, holes=0.0)
    for x in (-0.3, 0.3):
        tube(mesh, [(x, front, 0.34), (x, front, 0.68)], 0.015, IRON, sides=6)
    for k in range(9):
        tube(mesh, [(-0.29, front + 0.012, 0.37 + k * 0.035), (0.29, front + 0.012, 0.37 + k * 0.035)], 0.006,
             IRON, sides=4)
    tube(mesh, [(-0.31, front, 0.69), (0.31, front, 0.69)], 0.024, RUST, sides=8)
    if engine:
        engine_block(mesh, (0.02, wheel + 0.04, 0.48))
        box(mesh, (0.22, 0.17, 0.17), RUBBER, at(-0.35, wheel + 0.42, 0.62, rz=4), chamfer=0.02)
        lathe(mesh, ((0.0, -0.06), (0.11, -0.055), (0.11, 0.05), (0.0, 0.06)), RUST, at(0.36, wheel + 0.34, 0.66),
              sides=20)


def running_gear(mesh, shape, axle_height):
    """Axles, drive shaft, sump guard and exhaust: what a car on its side shows."""
    front, rear = shape.wheel_ys
    for y in (front, rear):
        tube(mesh, [(-shape.track + 0.05, y, axle_height), (shape.track - 0.05, y, axle_height)], 0.032, IRON, sides=10)
    lathe(mesh, ((0.0, -0.09), (0.09, -0.07), (0.11, 0.0), (0.09, 0.07), (0.0, 0.09)), IRON,
          at(0.0, rear, axle_height, rx=90), sides=16)
    tube(mesh, [(0.0, front + 0.35, axle_height + 0.08), (0.0, rear - 0.06, axle_height)], 0.028, IRON, sides=10)
    path = [(0.2, front + 0.05, 0.36), (0.3, front + 0.55, 0.24), (0.34, 0.4, 0.23), (0.36, rear - 0.35, 0.25),
            (0.36, rear, 0.44), (0.4, rear + 0.3, 0.33), (0.42, shape.rear - 0.02, 0.34)]
    bent_tube(mesh, path, 0.024, RUST, bend_radius=0.12, sides=8)
    lathe(mesh, ((0.0, -0.25), (0.075, -0.23), (0.085, -0.2), (0.085, 0.2), (0.075, 0.23), (0.0, 0.25)), RUST,
          at(0.35, 0.25, 0.235, rx=90), sides=16)
    for side in (-1, 1):
        bent_tube(mesh, [(side * 0.42, front + 0.2, 0.3), (side * 0.45, 0.0, 0.26), (side * 0.45, rear - 0.3, 0.3)],
                  0.03, IRON, bend_radius=0.2, sides=4)


def bumper(mesh, y, half_width, height, towards, matrix=None):
    """A pressed steel bumper wrapping the corners; `towards` is -1 at the front, +1 at the rear."""
    plan = [(-half_width - 0.012, y - towards * 0.24), (-half_width + 0.015, y - towards * 0.06),
            (-half_width + 0.13, y + towards * 0.035), (-0.3, y + towards * 0.065), (0.3, y + towards * 0.065),
            (half_width - 0.13, y + towards * 0.035), (half_width - 0.015, y - towards * 0.06),
            (half_width + 0.012, y - towards * 0.24)]
    place = matrix or at()
    for dz, radius in ((-0.022, 0.032), (0.022, 0.032)):
        bent_tube(mesh, [place @ Vector((x, py, height + dz)) for x, py in plan], radius, IRON, bend_radius=0.1,
                  sides=6)
    for x in (-0.45, 0.45):
        bracket = [place @ Vector((x, y - towards * 0.2, height)), place @ Vector((x, y + towards * 0.05, height))]
        bent_tube(mesh, bracket, 0.022, IRON, sides=4)


def headlamp(mesh, x, y, height, radius=0.088):
    """The rusted bowl and rim left when the glass is gone; faces -Y."""
    bowl = ((0.0, -0.085), (radius * 0.55, -0.075), (radius * 0.85, -0.04), (radius, 0.0), (radius + 0.012, 0.012),
            (radius - 0.008, 0.016), (radius * 0.9, 0.0), (radius * 0.7, -0.035), (0.0, -0.06))
    lathe(mesh, bowl, IRON, at(x, y + 0.012, height, rx=90), sides=18)


def grille(mesh, y, half_width, low, high, seed=7, bars=7):
    rng = random.Random(f"grille {seed}")
    for k in range(bars):
        z = low + (high - low) * (k + 0.5) / bars
        if rng.random() < 0.2:
            continue
        left, right = -half_width, half_width
        sag = 0.0
        if rng.random() < 0.25:
            right = rng.uniform(-0.1, half_width * 0.6)
            sag = rng.uniform(0.02, 0.08)
        bent_tube(mesh, [(left, y, z), ((left + right) / 2, y - 0.008, z), (right, y, z - sag)], 0.0065, IRON, sides=4)
    for x in (-half_width * 0.55, 0.0, half_width * 0.55):
        tube(mesh, [(x, y + 0.012, low), (x, y + 0.012, high)], 0.01, RUST, sides=4)


def handle(mesh, x, y, z, side):
    bent_tube(mesh, [(x, y - 0.06, z), (x + side * 0.022, y - 0.045, z), (x + side * 0.022, y + 0.045, z),
                     (x, y + 0.06, z)], 0.009, IRON, bend_radius=0.012, sides=6)


def mirror(mesh, x, y, z, side):
    bent_tube(mesh, [(x, y, z), (x + side * 0.07, y - 0.01, z + 0.05), (x + side * 0.1, y - 0.01, z + 0.07)], 0.011,
              IRON, sides=6)
    lathe(mesh, ((0.0, -0.03), (0.045, -0.02), (0.06, 0.012), (0.052, 0.014), (0.0, -0.01)), IRON,
          at(x + side * 0.12, y, z + 0.085, rx=90), sides=14)
