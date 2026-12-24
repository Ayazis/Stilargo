"""The small machines: a petrol pump, a motorcycle, a moped and a fork lift."""
import math

from mathutils import Matrix, Vector, noise

import remains_transport_ground as dressing
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
from kit.props import at, lathe, new_mesh, tube
from kit.swept_tube import bent_tube
from remains_street_moves import merge, rested
from remains_transport_outline import Outline, roof, wall
from remains_transport_panels import Shell, flat, fold_slots, paint_slot, rusting, weathered
from remains_transport_running import RUBBER, RUST, strip, tyre, wheel

DIAL = "PlasterCream"  # the blank enamel face

PUMP = Outline(half_width=0.25, front=-0.19, rear=0.19, radius=0.08)


def fuel_pump():
    """Panel gone from its front, the dial blank, the hose hanging to the ground."""
    pump = new_mesh()
    shell = Shell(paint_slot("FuelPumpRusted"))
    holed = rusting(191.0, 0.35, 0.2)
    opening = ((-0.17, 0.17, 0.26, 0.86),)
    for face in ("front", "right", "rear", "left"):
        wall(shell, PUMP, face, (0.09, 1.1), opening if face == "front" else (), holed)
    head = Outline(half_width=0.29, front=-0.21, rear=0.21, radius=0.1)
    for face in ("front", "right", "rear", "left"):
        wall(shell, head, face, (1.12, 1.48), (), holed)
    roof(shell, head, 1.48, 1.62)
    panel = at(0.02, -0.42, 0.02, rz=9) @ at(rx=-20)
    shell.panel(flat(panel, 0.34, 0.6), (0.34, 0.6), None, rusting(193.0, 0.6, 0.0), spacing=0.07)
    shell.emit(pump, weathered(195.0, ripple=0.005), thickness=0.008)
    for y in (-0.215, 0.215):
        turn = at(0.0, y, 1.3, rx=90 if y < 0 else -90)
        lathe(pump, ((0.0, 0.0), (0.13, 0.0), (0.13, 0.008), (0.0, 0.012)), DIAL, turn, sides=24)
        lathe(pump, ((0.125, 0.0), (0.155, 0.004), (0.15, 0.025), (0.128, 0.028), (0.125, 0.0)), RUST, turn, sides=24)
    lathe(pump, ((0.0, 0.0), (0.09, 0.0), (0.09, 0.24), (0.05, 0.27), (0.0, 0.27)), RUST, at(-0.04, -0.02, 0.3), sides=16)
    lathe(pump, ((0.0, -0.02), (0.075, -0.02), (0.075, 0.02), (0.0, 0.02)), RUST, at(0.08, -0.1, 0.7, rx=90), sides=16)
    bent_tube(pump, [(-0.04, -0.02, 0.57), (-0.1, -0.08, 0.72), (0.09, -0.06, 0.82), (0.09, 0.0, 1.1)], 0.022, RUST,
              sides=7)
    bent_tube(pump, [(0.1, -0.02, 0.1), (0.12, -0.1, 0.45), (0.08, -0.1, 0.68)], 0.03, RUST, sides=7)
    hose = [(0.25, 0.02, 0.42), (0.45, 0.0, 0.2), (0.62, -0.08, 0.03), (0.5, -0.3, 0.025), (0.28, -0.3, 0.06)]
    bent_tube(pump, hose, 0.024, RUST, bend_radius=0.14, sides=8)
    bent_tube(pump, [(0.28, -0.3, 0.06), (0.14, -0.3, 0.07), (0.05, -0.33, 0.04)], 0.018, RUST, bend_radius=0.04, sides=7)
    strip(pump, [(0.26, 0.05, 0.98), (0.33, 0.05, 1.0), (0.33, 0.05, 1.08)], 0.05, 0.03)
    lathe(pump, ((0.0, 0.0), (0.34, 0.0), (0.33, 0.07), (0.3, 0.09), (0.0, 0.09)), RUST,
          Matrix.Scale(0.8, 4, (0, 1, 0)), sides=20)
    result = new_mesh()
    merge(result, pump, at(rx=1.5, ry=-3.0, z=-0.015))
    dressing.grass_round(result, 0.36, 0.26, 16, "pump")
    return fold_slots(result)


def spoked_wheel(mesh, centre, radius, seed, torn):
    """Thin rim, hub and spokes about the X axis; rags of tyre."""
    centre = Vector(centre)
    rim = radius * 0.8
    circle = lambda r: [centre + Vector((0.0, r * math.cos(math.tau * k / 24), r * math.sin(math.tau * k / 24)))
                        for k in range(24)]
    tube(mesh, circle(rim), radius * 0.055, RUST, sides=6, closed=True)
    tube(mesh, [centre - Vector((0.07, 0, 0)), centre + Vector((0.07, 0, 0))], radius * 0.12, RUST, sides=8)
    for k in range(20):
        if noise.noise(Vector((seed, k * 0.7, 0.0))) > 0.3:
            continue
        angle = math.tau * k / 20
        start = centre + Vector((0.045 if k % 2 else -0.045, 0.0, 0.0))
        tube(mesh, [start, centre + Vector((0.0, rim * math.cos(angle + 0.35), rim * math.sin(angle + 0.35)))],
             0.0045, RUST, sides=3)
    if torn < 1.0:
        rubber = new_mesh()
        tyre(rubber, radius, 0.1, seed, torn, foot=0.9)
        merge(mesh, rubber, Matrix.Translation(centre))


def _guard(shell, axle_y, axle_z, radius, width, span):
    """A curved mudguard over a wheel from span[0] to span[1] degrees (0 is forwards)."""
    start, end = span

    def point(u, v):
        angle = math.radians(start + (end - start) * v)
        x = width * (u - 0.5)
        r = radius - 0.03 * (2 * u - 1) ** 2
        return Vector((x, axle_y - r * math.cos(angle), axle_z + r * math.sin(angle)))
    shell.panel(point, (width, radius * math.radians(end - start)), None, rusting(axle_y * 9.0, 0.3, 0.0), spacing=0.05)


def _pod(shell, start, end, half_x, half_z, seed):
    """A closed teardrop shell (tank, side cover) running along Y from `start` to `end`."""
    y0, z0 = start
    y1, z1 = end

    def point(u, v):
        swell = math.sin(math.pi * (0.06 + 0.88 * v)) ** 0.6
        angle = -math.tau * u
        return Vector((half_x * swell * math.cos(angle), y0 + (y1 - y0) * v,
                       z0 + (z1 - z0) * v + half_z * swell * math.sin(angle)))
    shell.panel(point, (math.pi * (half_x + half_z), y1 - y0), None, rusting(seed, 0.2, 0.0), spacing=0.055)


def _fork(mesh, axle_y, axle_z, head, half):
    for side in (-1, 1):
        tube(mesh, [(side * half, axle_y, axle_z), (side * half, head[0], head[1])], 0.022, RUST, sides=7)
    tube(mesh, [(-half, head[0], head[1]), (half, head[0], head[1])], 0.02, RUST, sides=6)


def _motor(mesh, y, z):
    """A finned single cylinder over its crankcase."""
    lathe(mesh, ((0.0, -0.12), (0.11, -0.11), (0.14, -0.04), (0.14, 0.04), (0.11, 0.11), (0.0, 0.12)), RUST,
          at(0.0, y, z, ry=90), sides=18)
    for k in range(6):
        radius = 0.085 - k * 0.004
        fin = ((0.0, 0.0), (radius, 0.0), (radius, 0.012), (0.0, 0.012))
        lathe(mesh, fin, RUST, at(0.0, y - 0.03 - k * 0.008, z + 0.11 + k * 0.03, rx=14), sides=14)
    lathe(mesh, ((0.0, 0.0), (0.045, 0.0), (0.05, 0.05), (0.0, 0.06)), RUST, at(0.0, y - 0.085, z + 0.29, rx=14), sides=12)


def motorcycle():
    bike = new_mesh()
    shell = Shell(paint_slot("MotorcycleRusted"))
    front, rear, radius = -0.73, 0.7, 0.33
    _pod(shell, (-0.4, 0.82), (0.14, 0.76), 0.16, 0.12, 201.0)
    _guard(shell, front, radius, radius + 0.05, 0.14, (40, 150))
    _guard(shell, rear, radius, radius + 0.06, 0.17, (55, 175))
    for side in (-1, 1):
        cover = at(side * 0.11, 0.2, 0.44, rz=side * 90)
        shell.panel(flat(cover, 0.3, 0.22), (0.3, 0.22), None, rusting(203.0 + side, 0.3, 0.0), spacing=0.05)
    shell.emit(bike, weathered(205.0, ripple=0.004), thickness=0.007)
    spoked_wheel(bike, (0.0, front, radius), radius, 207.0, 0.45)
    spoked_wheel(bike, (0.0, rear, radius), radius, 209.0, 0.6)
    head = (-0.43, 0.94)
    _fork(bike, front, radius, head, 0.085)
    bent_tube(bike, [(0, -0.45, 0.88), (0, -0.33, 0.34), (0, 0.18, 0.3), (0, 0.26, 0.74), (0, 0.9, 0.73)], 0.026, RUST,
              sides=7)
    bent_tube(bike, [(0, -0.45, 0.88), (0, 0.22, 0.7)], 0.024, RUST, sides=7)
    for side in (-1, 1):
        tube(bike, [(side * 0.09, 0.2, 0.4), (side * 0.09, rear, radius)], 0.022, RUST, sides=6)
        tube(bike, [(side * 0.11, 0.66, radius + 0.02), (side * 0.11, 0.55, 0.72)], 0.024, RUST, sides=7)
        bent_tube(bike, [(0.0, head[0], head[1] + 0.02), (side * 0.18, -0.4, 1.02), (side * 0.37, -0.33, 1.02)], 0.015,
                  RUST, sides=6)
        tube(bike, [(side * 0.28, -0.355, 1.02), (side * 0.39, -0.325, 1.02)], 0.024, RUBBER, sides=8)
        tube(bike, [(side * 0.1, -0.08, 0.3), (side * 0.24, -0.08, 0.3)], 0.016, RUBBER, sides=6)
    parts.headlamp(bike, 0.0, -0.58, 0.88, radius=0.1)
    _motor(bike, -0.08, 0.4)
    bent_tube(bike, [(0.05, -0.18, 0.55), (0.14, -0.33, 0.38), (0.15, -0.1, 0.24), (0.17, 0.35, 0.28)], 0.028, RUST,
              bend_radius=0.1, sides=8)
    lathe(bike, ((0.0, -0.3), (0.035, -0.28), (0.058, -0.18), (0.055, 0.3), (0.0, 0.31)), RUST,
          at(0.17, 0.66, 0.3, rx=-90), sides=12)
    strip(bike, [(0, 0.16, 0.8), (0, 0.32, 0.77), (0, 0.55, 0.78), (0, 0.72, 0.8)], 0.17, 0.035)

    def torn(u, v):
        return noise.noise(Vector((u * 4.0, v * 6.0, 3.0))) > -0.05
    parts.sheet(bike, (5, 10), lambda u, v: (0.2 * (u - 0.5), 0.16 + 0.56 * v, 0.84 - 0.03 * (2 * u - 1) ** 2), torn,
                0.025, parts.CLOTH, (0.2, 0.56), stray=0.3)
    result = new_mesh()
    merge(result, bike, at(z=-0.04, ry=-11.0))
    tube(result, [(-0.05, 0.05, 0.28), (-0.34, 0.12, 0.0)], 0.018, RUST, sides=6)
    dressing.grass_round(result, 0.34, 0.78, 22, "motorcycle")
    return fold_slots(result)


def moped():
    """A step-through left on its side, the grass come up through it."""
    bike = new_mesh()
    shell = Shell(paint_slot("MopedTipped"))
    front, rear, radius = -0.56, 0.56, 0.27
    _pod(shell, (0.04, 0.55), (0.66, 0.58), 0.15, 0.15, 211.0)
    _guard(shell, front, radius, radius + 0.04, 0.13, (30, 150))
    _guard(shell, rear, radius, radius + 0.04, 0.14, (50, 170))
    shield = at(0.0, -0.36, 0.3, rx=-12)
    shell.panel(flat(shield, 0.4, 0.46), (0.4, 0.46), None, rusting(213.0, 0.35, 0.0), spacing=0.06)
    shell.emit(bike, weathered(215.0, ripple=0.004), thickness=0.007)
    spoked_wheel(bike, (0.0, front, radius), radius, 217.0, 0.4)
    spoked_wheel(bike, (0.0, rear, radius), radius, 219.0, 0.55)
    _fork(bike, front, radius, (-0.38, 0.84), 0.075)
    bent_tube(bike, [(0, -0.39, 0.8), (0, -0.25, 0.26), (0, 0.16, 0.25), (0, 0.26, 0.6), (0, 0.72, 0.62)], 0.032, RUST,
              bend_radius=0.12, sides=8)
    strip(bike, [(0, -0.26, 0.24), (0, 0.14, 0.23)], 0.26, 0.025)
    for side in (-1, 1):
        tube(bike, [(side * 0.08, 0.16, 0.3), (side * 0.08, rear, radius)], 0.018, RUST, sides=6)
        tube(bike, [(side * 0.09, rear, radius), (side * 0.09, 0.46, 0.56)], 0.02, RUST, sides=6)
        bent_tube(bike, [(0, -0.38, 0.86), (side * 0.16, -0.36, 0.95), (side * 0.3, -0.31, 0.96)], 0.014, RUST, sides=6)
        tube(bike, [(side * 0.22, -0.33, 0.96), (side * 0.32, -0.3, 0.96)], 0.022, RUBBER, sides=8)
    parts.headlamp(bike, 0.0, -0.49, 0.86, radius=0.075)
    _motor(bike, 0.1, 0.27)
    strip(bike, [(0, 0.2, 0.75), (0, 0.4, 0.73), (0, 0.6, 0.74)], 0.18, 0.05, RUBBER)
    result = new_mesh()
    merge(result, bike, at(ry=82.0, rz=6.0))
    result = rested(result, sink=0.04)
    low_x = min(v.co.x for v in result.bm.verts)
    high_x = max(v.co.x for v in result.bm.verts)
    centred = new_mesh()
    merge(centred, result, at(x=-(low_x + high_x) / 2))
    ground.tufts(centred, ((0.1, -0.1), (-0.1, 0.25), (0.25, 0.1), (-0.2, -0.35), (0.05, 0.5)), "moped through",
                 height=(0.28, 0.5))
    dressing.grass_round(centred, 0.46, 0.66, 20, "moped")
    return fold_slots(centred)


FORKLIFT = Outline(half_width=0.42, front=-0.2, rear=1.45, radius=0.36)
MAST_Y = -0.4


def _forklift_body(shell, mesh):
    holed = rusting(221.0, 0.3, 0.35)

    def wheel_cut(p):
        return math.hypot(p.y - 1.05, p.z - 0.24) < 0.3 or math.hypot(p.y + 0.02, p.z - 0.3) < 0.38 or holed(p)
    for face in ("front", "right", "rear", "left"):
        step = ((0.38, 0.72, 0.1, 0.55),) if face in ("right", "left") else ()
        wall(shell, FORKLIFT, face, (0.16, 1.16 if face != "front" else 1.0), step, wheel_cut)

    def deck(u, v):
        y = 0.72 + (1.45 - 0.72) * v
        return Vector(((2 * u - 1) * FORKLIFT.width_at(y), y, 1.16 + 0.07 * math.sin(math.pi * v)
                       * (1 - (2 * u - 1) ** 4)))
    shell.panel(deck, (0.9, 0.73), None, rusting(223.0, 0.2, 0.0), spacing=0.08)
    parts.floor_pan(mesh, -0.18, 0.74, 0.4, 0.46, seed=225.0, holes=0.08)
    for side in (-1, 1):
        parts.wheel_well(mesh, 1.05, side, 0.42, 0.3, 0.24)


def _mast(mesh):
    for x in (-0.3, 0.3):
        strip(mesh, [(x, MAST_Y, 0.12), (x, MAST_Y + 0.02, 2.1)], 0.07, 0.1, up=(0, 1, 0))
        strip(mesh, [(x * 0.72, MAST_Y - 0.02, 0.18), (x * 0.72, MAST_Y, 1.72)], 0.045, 0.05, up=(0, 1, 0))
        bent_tube(mesh, [(x, MAST_Y, 1.3), (x, -0.12, 0.95)], 0.028, RUST, sides=7)
    for z in (0.22, 1.2, 2.06):
        strip(mesh, [(-0.3, MAST_Y + 0.04, z), (0.3, MAST_Y + 0.04, z)], 0.09, 0.03, up=(0, 1, 0))
    tube(mesh, [(0, MAST_Y + 0.05, 0.2), (0, MAST_Y + 0.05, 1.3)], 0.05, RUST, sides=10)
    tube(mesh, [(0, MAST_Y + 0.05, 1.3), (0, MAST_Y + 0.05, 1.85)], 0.032, RUST, sides=8)
    for x in (-0.12, 0.12):
        bent_tube(mesh, [(x, MAST_Y - 0.02, 0.5), (x, MAST_Y - 0.01, 1.86), (x, MAST_Y + 0.1, 1.86),
                         (x, MAST_Y + 0.12, 1.2)], 0.012, RUBBER, bend_radius=0.05, sides=5)
    for z in (0.34, 0.72):
        strip(mesh, [(-0.45, MAST_Y - 0.09, z), (0.45, MAST_Y - 0.09, z)], 0.04, 0.11, up=(0, 0, 1))
    for x in (-0.42, -0.14, 0.14, 0.42):
        strip(mesh, [(x, MAST_Y - 0.1, 0.34), (x, MAST_Y - 0.1, 1.05)], 0.03, 0.02, up=(0, 1, 0))
    for x in (-0.27, 0.27):
        strip(mesh, [(x, MAST_Y - 0.13, 0.8), (x, MAST_Y - 0.13, 0.08)], 0.11, 0.045, up=(0, 1, 0))
        strip(mesh, [(x, MAST_Y - 0.11, 0.08), (x, MAST_Y - 0.7, 0.065), (x, MAST_Y - 1.14, 0.035)], 0.11, 0.045)


def _guard_frame(mesh):
    posts = ((-0.06, 1.0, 0.0), (1.0, 1.16, -0.12))
    for x in (-0.4, 0.4):
        (front, low_front, lean_front), (back, low_back, lean_back) = posts
        bent_tube(mesh, [(x, front, low_front), (x, front + 0.02, 2.06), (x, back, 2.08), (x, back + 0.14, low_back)],
                  0.032, RUST, bend_radius=0.14, sides=7)
    for y in (-0.03, 0.18, 0.39, 0.6, 0.81, 0.98):
        strip(mesh, [(-0.4, y, 2.09), (0.4, y, 2.09)], 0.06, 0.025)


def forklift():
    truck = new_mesh()
    shell = Shell(paint_slot("ForkliftRusted"))
    _forklift_body(shell, truck)
    shell.emit(truck, weathered(227.0, dents=(((0.42, 1.2, 0.8), 0.5, (-0.07, 0.0, 0.0)),), ripple=0.005))
    _mast(truck)
    _guard_frame(truck)
    for side in (-1, 1):
        wheel(truck, (side * 0.47, -0.02, 0.3), 0.32, 0.19, side, 229.0 + side, torn=0.25)
        wheel(truck, (side * 0.4, 1.05, 0.23), 0.24, 0.16, side, 231.0 + side, torn=0.3 if side > 0 else 1.0)
    parts.seat(truck, 0.0, 0.66, 0.72, width=0.44, recline=12.0, seed=233, scraps=1)
    parts.dashboard(truck, -0.14, 0.38, 1.04)
    parts.steering_wheel(truck, (0.0, 0.22, 1.28), tilt=35.0, radius=0.17, column_to=(0.0, -0.08, 0.95))
    for x in (0.24, 0.32):
        bent_tube(truck, [(x, -0.06, 0.95), (x, 0.08, 1.3)], 0.012, RUST, sides=5)
        lathe(truck, ((0.0, -0.03), (0.026, 0.0), (0.0, 0.03)), RUBBER, at(x, 0.085, 1.33), sides=8)
    result = new_mesh()
    merge(result, truck, at(y=0.05, z=-0.035, rx=0.3, ry=0.8))
    ground.moss(result, ((0.0, 1.2, 0.25),), "forklift")
    dressing.surround(result, 0.6, 1.15, "forklift", grass=34, weeds=3)
    return fold_slots(result)
