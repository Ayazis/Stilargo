"""An old farm tractor: the open frame of engine and gearbox, big lugged wheels, a pressed bonnet and mudguards."""
import math
import random

from mathutils import Matrix, Vector, noise

import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
from kit.props import at, box, lathe, new_mesh, paint_face, sheet, tube
from kit.swept_tube import bent_tube
from remains_street_moves import merge
from remains_vehicles_cars import skin_slot
from remains_vehicles_paint import Finish, Layout
from remains_vehicles_skin import Skin, emit

FADED_RED = Finish((0.47, 0.30, 0.24), 0.58, 439)
LAYOUT = Layout(4.0)
REAR_RADIUS, REAR_WIDTH, REAR_AXLE, REAR_TRACK = 0.68, 0.30, 0.85, 0.74
FRONT_RADIUS, FRONT_WIDTH, FRONT_AXLE, FRONT_TRACK = 0.37, 0.15, -0.95, 0.66


def _tyre(mesh, radius, width, lugs, seed, missing=0.0):
    """A ribbed tyre round the X axis, perished open in places, with chevron lugs standing on its tread."""
    rng = random.Random(f"tyre {seed}")
    half = width / 2
    inner = radius * 0.64
    section = ((-half * 0.8, inner), (-half, inner + 0.06 * radius), (-half * 1.08, radius * 0.86),
               (-half * 0.9, radius * 0.96), (0.0, radius * 0.975), (half * 0.9, radius * 0.96),
               (half * 1.08, radius * 0.86), (half, inner + 0.06 * radius), (half * 0.8, inner))
    around = 36
    gap_from = rng.uniform(0.0, math.tau)

    def point(x, r, angle):
        return Vector((x, r * math.sin(angle), r * math.cos(angle)))

    def rotted(angle, k):
        return missing > 0.0 and (angle - gap_from) % math.tau < missing * math.tau and 0 < k < 7

    for i in range(around):
        a, b = math.tau * i / around, math.tau * (i + 1) / around
        for k in range(len(section) - 1):
            (x0, r0), (x1, r1) = section[k], section[k + 1]
            eaten = noise.noise(Vector((i * 0.45, k * 0.55, seed * 7.0)))
            if rotted(a, k) and eaten > -0.25:
                continue
            corners = [point(x0, r0, a), point(x1, r1, a), point(x1, r1, b), point(x0, r0, b)]
            verts = [mesh.bm.verts.new(c) for c in corners]
            paint_face(mesh, verts, parts.RUBBER, [(x0, r0 * a), (x1, r1 * a), (x1, r1 * b), (x0, r0 * b)])
    for i in range(lugs):
        a = math.tau * i / lugs
        for side, offset in ((-1, 0.0), (1, math.pi / lugs)):
            if rotted(a + offset, 3) or rng.random() < 0.08:
                continue
            _lug(mesh, radius, half, a + offset, side)


def _lug(mesh, radius, half, angle, side):
    """One slanted rib from the crown to the shoulder."""
    tall, thick = radius * 0.06, radius * 0.038
    spine = [(side * 0.004, radius * 0.97, angle), (side * half * 0.5, radius * 0.968, angle - thick * 1.6 / radius),
             (side * half * 1.02, radius * 0.93, angle - thick * 3.6 / radius)]
    rings = []
    for x, r, a in spine:
        corners = []
        for dr, da, narrow in ((-0.012, -1.0, 1.0), (tall, -0.6, 0.6), (tall, 0.6, 0.6), (-0.012, 1.0, 1.0)):
            turn = a + da * thick / radius
            corners.append(mesh.bm.verts.new((x, (r + dr) * math.sin(turn), (r + dr) * math.cos(turn))))
        rings.append(corners)
    for low, high in zip(rings, rings[1:]):
        for k in range(3):
            paint_face(mesh, [low[k], low[k + 1], high[k + 1], high[k]][::side], parts.RUBBER)
    paint_face(mesh, rings[0][::side], parts.RUBBER)
    paint_face(mesh, rings[-1][::-side], parts.RUBBER)


def _rim(mesh, radius, width, matrix, outward):
    """A dished steel wheel: well, disc with its bolts, hub cap."""
    r, half = radius * 0.66, width * 0.42
    well = ((0.0, -0.02), (r * 0.25, -0.02), (r * 0.55, -half * 0.7), (r * 0.82, -half * 0.5), (r * 0.88, -half),
            (r, -half), (r, -half + 0.015), (r * 0.93, -half + 0.03), (r * 0.93, half - 0.03), (r, half - 0.015),
            (r, half), (r * 0.9, half), (r * 0.86, half * 0.3), (r * 0.58, -half * 0.45), (r * 0.28, 0.02),
            (r * 0.14, 0.03), (r * 0.12, 0.09), (0.0, 0.1))
    turn = matrix @ at(ry=90 * outward)
    lathe(mesh, well, parts.RUST, turn, sides=26)
    for k in range(8):
        angle = math.tau * k / 8
        lathe(mesh, ((0.0, 0.0), (0.018, 0.0), (0.016, 0.025), (0.0, 0.03)), parts.IRON,
              turn @ at(r * 0.4 * math.cos(angle), r * 0.4 * math.sin(angle), -half * 0.2), sides=6)


def _wheel(mesh, radius, width, lugs, place, outward, seed, missing=0.0):
    wheel = new_mesh()
    _tyre(wheel, radius, width, lugs, seed, missing)
    _rim(wheel, radius, width, at(), outward)
    merge(mesh, wheel, place)


def _hood(mesh, slot):
    """The bonnet over the engine, rounded and tapering to the radiator, with its louvres cut."""
    skin = Skin()
    stations, around = 22, 18

    def point(i, k):
        t = i / stations
        y = -1.22 + 1.22 * t
        half = 0.22 + 0.06 * t
        top = 1.30 + 0.08 * t - 0.05 * max(0.0, 1.0 - t * 6.0) ** 2
        angle = math.pi * k / around
        c, s = math.cos(angle), math.sin(angle)
        x = -half * math.copysign(abs(c) ** 0.55, c)
        z = 0.98 + (top - 0.98) * s ** 0.55
        dent = 0.05 * max(0.0, 1.0 - math.hypot(y + 0.55, x - 0.15) / 0.28) ** 2
        return Vector((x - dent * 0.4, y, z - dent))

    for i in range(stations):
        for k in range(around):
            louvre = 4 <= i <= 15 and i % 2 == 0 and k in (1, 2, around - 2, around - 3)
            if louvre:
                continue
            keys = ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))
            uvs = [(0.05 + a / stations * 0.32, 0.05 + b / around * 0.3) for a, b in keys]
            skin.face(keys, [point(*key) for key in keys], uvs)
    emit(mesh, skin, slot, thickness=0.01)
    return point


def _mudguard(mesh, slot, side, bent):
    """The wide curved guard over a rear wheel."""
    skin = Skin()
    steps, across = 18, 5
    inner, outer = 0.54, REAR_TRACK + 0.2
    radius = REAR_RADIUS + 0.11

    def point(i, k):
        angle = math.radians(-55 + (125 - bent) * i / steps)
        x = side * (inner + (outer - inner) * k / across)
        r = radius - 0.06 * (k / across) ** 4
        sag = bent * 0.003 * (k / across) * (i / steps)
        return Vector((x, REAR_AXLE + r * math.sin(angle), REAR_RADIUS + r * math.cos(angle) - sag))

    for i in range(steps):
        for k in range(across):
            keys = [(i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1)]
            if side < 0:
                keys.reverse()
            offset = 0.42 if side < 0 else 0.68
            uvs = [(offset + b / across * 0.1, 0.05 + a / steps * 0.42) for a, b in keys]
            skin.face(keys, [point(*key) for key in keys], uvs)
    emit(mesh, skin, slot, thickness=0.012)
    wall = [(side * inner, point(i, 0).y, point(i, 0).z) for i in range(steps + 1)]
    bent_tube(mesh, wall, 0.014, parts.IRON, bend_radius=0.02, sides=5)


def _frame(mesh):
    """Engine, gearbox and back axle carry everything on a tractor."""
    engine = new_mesh()
    parts.engine_block(engine, (0.0, 0.0, 0.0))
    merge(mesh, engine, at(0.0, -0.58, 0.72) @ Matrix.Scale(1.25, 4))
    box(mesh, (0.3, 0.55, 0.34), parts.IRON, at(0.0, 0.08, 0.66), chamfer=0.07)
    box(mesh, (0.38, 0.5, 0.42), parts.RUST, at(0.0, 0.62, 0.68), chamfer=0.1)
    lathe(mesh, ((0.0, -0.5), (0.15, -0.48), (0.11, -0.3), (0.2, -0.16), (0.23, 0.0), (0.2, 0.16), (0.11, 0.3),
                 (0.15, 0.48), (0.0, 0.5)), parts.IRON, at(0.0, REAR_AXLE, REAR_RADIUS, ry=90), sides=18)
    tube(mesh, [(-REAR_TRACK, REAR_AXLE, REAR_RADIUS), (REAR_TRACK, REAR_AXLE, REAR_RADIUS)], 0.055, parts.RUST,
         sides=10)
    bent_tube(mesh, [(-FRONT_TRACK + 0.06, FRONT_AXLE, FRONT_RADIUS), (-0.3, FRONT_AXLE, 0.46),
                     (0.3, FRONT_AXLE, 0.46), (FRONT_TRACK - 0.06, FRONT_AXLE, FRONT_RADIUS)], 0.045, parts.IRON,
              bend_radius=0.12, sides=8)
    box(mesh, (0.22, 0.3, 0.2), parts.IRON, at(0.0, FRONT_AXLE, 0.55), chamfer=0.03)
    for side in (-1, 1):
        bent_tube(mesh, [(side * 0.17, -1.15, 0.62), (side * 0.18, FRONT_AXLE, 0.6), (side * 0.19, -0.2, 0.62)], 0.035,
                  parts.RUST, sides=4)
        tube(mesh, [(side * 0.48, FRONT_AXLE - 0.0, 0.34), (side * 0.2, FRONT_AXLE + 0.42, 0.5)], 0.018, parts.IRON,
             sides=6)
        box(mesh, (0.24, 0.42, 0.025), parts.RUST, at(side * 0.36, 0.28, 0.5, rx=side * 2), chamfer=0.006)
        bent_tube(mesh, [(side * 0.15, 0.3, 0.6), (side * 0.3, 0.3, 0.49), (side * 0.46, 0.3, 0.49)], 0.018,
                  parts.IRON, sides=6)
    for z in (0.5, 0.66):
        bent_tube(mesh, [(-0.2, 1.0, z), (-0.1, 1.32, z - 0.05), (0.1, 1.32, z - 0.05), (0.2, 1.0, z)], 0.022,
                  parts.IRON, sides=6)
    bent_tube(mesh, [(0.2, -0.75, 0.86), (0.33, -0.55, 0.9), (0.34, -0.45, 1.05), (0.34, -0.45, 1.86)], 0.032,
              parts.RUST, bend_radius=0.1, sides=10)
    lathe(mesh, ((0.0, -0.17), (0.06, -0.15), (0.065, 0.15), (0.0, 0.17)), parts.IRON, at(0.34, -0.45, 1.42),
          sides=14)


def _radiator(mesh):
    box(mesh, (0.42, 0.07, 0.56), parts.IRON, at(0.0, -1.19, 0.95), chamfer=0.02)
    for k in range(11):
        x = -0.17 + k * 0.034
        tube(mesh, [(x, -1.236, 0.72), (x, -1.236, 1.18)], 0.006, parts.RUST, sides=4)
    bent_tube(mesh, [(-0.21, -1.24, 0.67), (-0.21, -1.24, 1.22), (0.0, -1.24, 1.27), (0.21, -1.24, 1.22),
                     (0.21, -1.24, 0.67), (-0.21, -1.24, 0.67)], 0.022, parts.RUST, sides=6)
    lathe(mesh, ((0.0, 0.0), (0.04, 0.0), (0.045, 0.035), (0.0, 0.045)), parts.IRON, at(0.0, -1.15, 1.3), sides=12)
    for side in (-1, 1):
        parts.headlamp(mesh, side * 0.33, -1.13, 1.08, radius=0.075)
        tube(mesh, [(side * 0.2, -1.12, 1.02), (side * 0.31, -1.09, 1.08)], 0.012, parts.IRON, sides=5)


def _driver(mesh):
    """Dash, wheel, levers and the pressed pan seat on its leaf spring."""
    box(mesh, (0.52, 0.1, 0.34), parts.RUST, at(0.0, 0.04, 1.13, rx=-6), chamfer=0.03)
    for x, r in ((-0.11, 0.05), (0.08, 0.035)):
        lathe(mesh, ((r * 0.6, 0.0), (r, 0.004), (r, 0.022), (r * 0.6, 0.026)), parts.IRON, at(x, 0.1, 1.18, rx=-96),
              sides=14)
    parts.steering_wheel(mesh, (0.0, 0.42, 1.42), tilt=55.0, radius=0.22, column_to=(0.0, 0.0, 0.95), broken=True)
    for x, lean in ((-0.12, -0.05), (0.14, 0.09)):
        bent_tube(mesh, [(x, 0.45, 0.86), (x + lean, 0.55, 1.22)], 0.012, parts.IRON, sides=6)
        lathe(mesh, ((0.0, -0.02), (0.025, 0.0), (0.0, 0.03)), parts.RUBBER, at(x + lean, 0.55, 1.22), sides=10)
    bent_tube(mesh, [(0.0, 0.66, 0.9), (0.0, 0.82, 0.98), (0.0, 0.92, 1.12), (0.0, 1.04, 1.15)], 0.02, parts.IRON,
              bend_radius=0.05, sides=6)

    def pan(u, v):
        x = (u - 0.5) * 0.46
        y = 0.88 + v * 0.36
        dish = 0.09 * ((2 * u - 1) ** 2 * 0.55 + max(0.0, v - 0.55) ** 2 * 3.4)
        return (x, y, 1.15 + dish)

    def keep(u, v):
        corner = math.hypot(max(0.0, abs(u - 0.5) - 0.3), max(0.0, abs(v - 0.5) - 0.3)) < 0.2
        holes = any(math.hypot(u - a, v - b) < 0.075 for a, b in ((0.35, 0.35), (0.65, 0.35), (0.5, 0.55)))
        return corner and not holes
    sheet(mesh, (20, 18), pan, keep, 0.008, parts.RUST, (0.46, 0.36), stray=0.05)


def tractor():
    slot = skin_slot("TractorOld")
    machine = new_mesh()
    _frame(machine)
    _radiator(machine)
    _hood(machine, slot)
    _driver(machine)
    _mudguard(machine, slot, -1, 0.0)
    _mudguard(machine, slot, 1, 17.0)
    _wheel(machine, REAR_RADIUS, REAR_WIDTH, 15, at(-REAR_TRACK, REAR_AXLE, REAR_RADIUS, rx=8), -1, 1,
           missing=0.14)
    _wheel(machine, REAR_RADIUS, REAR_WIDTH, 15, at(REAR_TRACK, REAR_AXLE, REAR_RADIUS - 0.05, rx=41, ry=3), 1, 2,
           missing=0.45)
    _wheel(machine, FRONT_RADIUS, FRONT_WIDTH, 10, at(-FRONT_TRACK, FRONT_AXLE, FRONT_RADIUS, rz=17), -1, 3,
           missing=0.22)
    _wheel(machine, FRONT_RADIUS, FRONT_WIDTH, 10, at(FRONT_TRACK, FRONT_AXLE, FRONT_RADIUS, rz=21), 1, 4)
    mesh = new_mesh()
    merge(mesh, machine, at(z=-0.11, ry=1.2, rx=-0.8))
    ground.soil(mesh, ((-REAR_TRACK, REAR_AXLE, 0.34, 0.8, 0.13), (REAR_TRACK, REAR_AXLE, 0.34, 0.8, 0.13),
                       (-FRONT_TRACK, FRONT_AXLE, 0.2, 0.42, 0.08), (FRONT_TRACK, FRONT_AXLE, 0.2, 0.42, 0.08),
                       (0.0, -0.1, 0.55, 1.7, 0.07)), "tractor", reach=0.17)
    ground.tufts(mesh, ground.around(0.95, 1.5, 55, "tractor"), "tractor", blades=(6, 11), height=(0.15, 0.45))
    ground.tufts(mesh, ((0.0, -0.3), (0.25, 0.4), (-0.3, -0.75), (0.1, 1.2)), "tractor inside", height=(0.4, 0.75))
    ground.weeds(mesh, ((-0.95, 0.35, 2.8), (0.45, -1.15, 2.4), (-0.3, 1.45, 2.6), (1.0, 1.35, 2.2)), "tractor")
    ground.moss(mesh, ((0.0, 0.55, 0.12), (-0.7, 0.7, 0.2)), "tractor")
    return mesh
