"""Farmyard iron: milk churns, a trough, a hand pump, cart tyres, a round feeder and an anvil on its stump."""
import math

from mathutils import Matrix, Vector

from kit import stone_ruin
from kit.aged_scan import Pose, Scanned
from kit.props import at, lathe, new_mesh, paint_face, sheet, tube
from remains_street_moves import decimated, merge, scan_mesh
from remains_waterside_recipes import wet_wood
from remains_waterside_forms import (DARK, PALE, RUST, bezier, disc, extrude, jittered, ring_points, rivet, strip,
                                     tufts)

# ---------------------------------------------------------------- milk churns

CHURN = ((0.0, 0.0), (0.165, 0.0), (0.18, 0.015), (0.178, 0.05), (0.166, 0.06), (0.166, 0.43), (0.18, 0.445),
         (0.18, 0.47), (0.163, 0.49), (0.108, 0.57), (0.104, 0.625), (0.14, 0.645), (0.145, 0.665), (0.12, 0.672),
         (0.11, 0.7), (0.035, 0.705), (0.03, 0.73), (0.0, 0.735))


def _churn():
    mesh = new_mesh()
    lathe(mesh, CHURN, PALE, sides=28)
    lathe(mesh, ((0.0, 0.66), (0.142, 0.66), (0.14, 0.685), (0.11, 0.705), (0.0, 0.71)), RUST, sides=28)
    for z, r in ((0.02, 0.18), (0.455, 0.181)):
        tube(mesh, ring_points((0, 0, z), r, 28, (1, 0, 0), (0, 1, 0)), 0.011, RUST, sides=5, closed=True)
    for side in (-1, 1):
        handle = [(side * 0.165, 0, 0.49), (side * 0.22, 0, 0.55), (side * 0.215, 0, 0.62), (side * 0.11, 0, 0.615)]
        tube(mesh, handle, 0.013, RUST, sides=6)
    return mesh


def milk_churns():
    mesh = new_mesh()
    merge(mesh, _churn(), at(-0.27, 0.07, -0.015, rz=20.0))
    merge(mesh, _churn(), at(0.12, 0.13, -0.03, rx=4.0, ry=6.0, rz=75.0))
    fallen = _churn()
    for vert in fallen.bm.verts:
        share = 1.0 - (vert.co - Vector((0.18, 0.0, 0.3))).length / 0.3
        if share > 0.0:
            vert.co.x -= 0.14 * share * share * (3 - 2 * share)
    merge(mesh, fallen, at(0.02, -0.28, 0.168, rz=14.0) @ at(ry=90.0) @ at(z=-0.36, rz=30.0))
    stone_ruin.rng.seed(61)
    rng = jittered("churns")
    tufts(mesh, [(rng.uniform(-0.5, 0.45), rng.uniform(-0.4, 0.3)) for _ in range(9)], height=(0.08, 0.2))
    return mesh


# ---------------------------------------------------------------- trough

TROUGH_RADIUS, TROUGH_HALF, TROUGH_RIM = 0.29, 0.9, 0.52


def water_trough_iron():
    mesh = new_mesh()

    def belly(angle, y):
        return Vector((math.cos(angle) * TROUGH_RADIUS, y, TROUGH_RIM + math.sin(angle) * TROUGH_RADIUS * 1.12))

    def shell(u, v):
        return belly(math.pi * (1.0 + u), TROUGH_HALF * (1.0 - 2.0 * v))

    sheet(mesh, (16, 24), shell, lambda u, v: True, 0.022, DARK, (0.9, 2 * TROUGH_HALF), stray=0.0)
    end = [(belly(math.pi * (1 + k / 16), 0).x, belly(math.pi * (1 + k / 16), 0).z) for k in range(17)]
    for y in (-TROUGH_HALF, TROUGH_HALF):
        extrude(mesh, end, 0.035, DARK, at(0.0, y))
    rim = [(-TROUGH_RADIUS, -TROUGH_HALF, TROUGH_RIM), (TROUGH_RADIUS, -TROUGH_HALF, TROUGH_RIM),
           (TROUGH_RADIUS, TROUGH_HALF, TROUGH_RIM), (-TROUGH_RADIUS, TROUGH_HALF, TROUGH_RIM)]
    tube(mesh, rim, 0.027, RUST, sides=8, closed=True)
    for y in (-0.6, 0.6):
        extrude(mesh, ((-0.3, -0.02), (0.3, -0.02), (0.24, 0.1), (0.28, 0.3), (0.14, 0.24), (0.0, 0.19),
                       (-0.14, 0.24), (-0.28, 0.3), (-0.24, 0.1)), 0.09, RUST, at(0.0, y))
    level = TROUGH_RIM - 0.09
    half = TROUGH_RADIUS * 0.96
    corners = ((-half, -0.88), (half, -0.88), (half, 0.88), (-half, 0.88))
    surface = [mesh.bm.verts.new((x, y, level)) for x, y in corners]
    paint_face(mesh, surface, "Moss")
    stone_ruin.rng.seed(62)
    rng = jittered("trough")
    for _ in range(90):
        spot = (rng.uniform(-0.24, 0.24), rng.uniform(-0.84, 0.84), level + 0.012)
        stone_ruin.leaf(mesh, spot, (rng.uniform(-1, 1), rng.uniform(-1, 1), 0.05), rng.uniform(0.04, 0.09), "Olive")
    tufts(mesh, [(side * rng.uniform(0.27, 0.36), rng.uniform(-0.95, 0.95)) for side in (-1, 1)
                            for _ in range(7)], height=(0.1, 0.24))
    return mesh


# ---------------------------------------------------------------- hand pump

def hand_pump_iron():
    mesh = new_mesh()
    stone_ruin.rng.seed(63)
    stone_ruin.block(mesh, (0.62, 0.42, 0.13), (0.0, 0.0, 0.045), slot=stone_ruin.STONE_GRIME)
    lathe(mesh, ((0.0, 0.1), (0.13, 0.1), (0.13, 0.14), (0.09, 0.17), (0.07, 0.24), (0.062, 0.76), (0.085, 0.8),
                 (0.092, 0.84), (0.082, 0.86), (0.082, 1.08), (0.1, 1.1), (0.1, 1.13), (0.07, 1.19), (0.025, 1.22),
                 (0.03, 1.26), (0.0, 1.28)), DARK, sides=20)
    spout = [(0.0, -0.05, 0.95), (0.0, -0.17, 0.97), (0.0, -0.25, 0.94), (0.0, -0.27, 0.86)]
    tube(mesh, spout, lambda share: 0.04 - 0.008 * share, DARK, sides=10)
    tube(mesh, ring_points((0.0, -0.27, 0.855), 0.036, 12, (1, 0, 0), (0, 1, 0)), 0.009, RUST, sides=5, closed=True)
    pivot = Vector((0.0, 0.07, 1.17))
    handle = bezier((0.0, -0.03, 1.13), (0.0, 0.1, 1.24), (0.0, 0.26, 1.4), (0.0, 0.36, 1.12), 14)
    handle += bezier((0.0, 0.36, 1.12), (0.0, 0.42, 0.95), (0.0, 0.36, 0.78), (0.0, 0.43, 0.66), 10)[1:]
    strip(mesh, handle, lambda share: 0.055 - 0.02 * share, 0.028, RUST, normal=(1, 0, 0))
    disc(mesh, handle[-1], 0.035, 0.06, RUST, axis="X")
    disc(mesh, pivot, 0.028, 0.11, RUST, axis="X")
    strip(mesh, [(0.0, 0.05, 1.08), pivot], 0.05, 0.05, DARK, normal=(1, 0, 0))
    strip(mesh, [(0.0, -0.03, 1.2), (0.0, -0.03, 1.4)], 0.016, 0.016, RUST, normal=(1, 0, 0))
    for x, y in ((-0.09, -0.09), (0.09, -0.09), (-0.09, 0.09), (0.09, 0.09)):
        rivet(mesh, (x, y, 0.14), (0, 0, 1), RUST, 0.024)
    stone_ruin.moss(mesh, [(-0.22, 0.1, 0.09), (0.2, -0.13, 0.07), (0.24, 0.13, 0.05)])
    rng = jittered("pump")
    tufts(mesh, [(0.36 * math.cos(a), 0.27 * math.sin(a)) for a in (rng.uniform(0, 6.3) for _ in range(12))],
                     height=(0.08, 0.2))
    return mesh


# ---------------------------------------------------------------- cart tyres

TYRE_RADIUS = 0.6


def _iron_tyre(mesh, matrix, radius, squash, seed):
    points = []
    for k in range(40):
        a = math.tau * k / 40
        dent = 1.0 - squash * max(0.0, math.cos(a - seed)) ** 3
        points.append(matrix @ Vector((math.cos(a) * radius * dent, 0.0, math.sin(a) * radius * dent)))
    for a, b in zip(points, points[1:] + points[:1]):
        strip(mesh, [a, b], 0.075, 0.018, RUST, normal=(a + b) / 2 - matrix.translation)
    for k in range(0, 40, 5):
        rivet(mesh, points[k], points[k] - matrix.translation, DARK, 0.02)


def _hub(mesh, matrix, rng):
    lathe(mesh, ((0.0, -0.13), (0.075, -0.13), (0.085, -0.1), (0.13, -0.05), (0.13, 0.05), (0.085, 0.1), (0.075, 0.13),
                 (0.045, 0.13), (0.045, 0.17), (0.0, 0.17)), DARK, matrix @ at(rx=-90.0), 14)
    for k in range(10):
        a = math.tau * k / 10
        way = Vector((math.cos(a), 0.0, math.sin(a)))
        strip(mesh, [matrix @ (way * 0.11), matrix @ (way * (0.17 + rng.uniform(0.0, 0.14) * (k % 3 != 0)))], 0.045,
              0.035, "GreyWoodDark", normal=matrix.to_3x3() @ Vector((0, 1, 0)))


def cart_tyres_iron():
    rng = jittered("tyres")
    mesh = new_mesh()
    _iron_tyre(mesh, at(-0.04, 0.08, TYRE_RADIUS - 0.04, rx=-12.0, rz=4.0), TYRE_RADIUS, 0.0, 0.0)
    _iron_tyre(mesh, at(0.09, -0.06, TYRE_RADIUS - 0.1, rx=-21.0, rz=-9.0), TYRE_RADIUS - 0.03, 0.12, 1.1)
    _hub(mesh, at(-0.34, -0.3, 0.12, rx=4.0, rz=35.0), rng)
    _hub(mesh, at(0.27, -0.36, 0.12, rx=-78.0, rz=10.0), rng)
    stone_ruin.rng.seed(64)
    strip(mesh, [(0.02, 0.4, -0.05), (0.07, 0.36, 0.84)], 0.19, 0.17, "GreyWoodDark", normal=(0, -1, 0))
    tufts(mesh, [(rng.uniform(-0.65, 0.65), rng.uniform(-0.3, 0.4)) for _ in range(14)], height=(0.1, 0.3))
    return mesh


# ---------------------------------------------------------------- round feeder

def _feeder_point(angle, radius, z):
    p = Vector((math.cos(angle) * radius, math.sin(angle) * radius, z))
    crushed = max(0.0, math.cos(angle + 1.2)) ** 4 * (z / 1.1)
    p.x *= 1.0 - 0.24 * crushed
    p.y *= 1.0 - 0.24 * crushed
    p.z -= 0.28 * crushed
    return p


def hay_feeder_iron():
    rng = jittered("feeder")
    mesh = new_mesh()
    for radius, z in ((0.98, 0.07), (1.0, 0.55), (1.0, 1.08)):
        tube(mesh, [_feeder_point(math.tau * k / 48, radius, z) for k in range(48)], 0.03, RUST, sides=7, closed=True)
    for k in range(12):
        a = math.tau * k / 12
        tube(mesh, [_feeder_point(a, 1.0, z) for z in (0.0, 0.55, 1.1)], 0.03, RUST, sides=7)
        for share, lean in ((0.1, 0.2), (0.55, 0.2)):
            foot = a + math.tau / 12 * share
            if rng.random() < 0.87:
                head = foot + math.tau / 12 * lean * 1.6
                tube(mesh, [_feeder_point(foot, 0.99, 0.55), _feeder_point(head, 1.0, 1.08)], 0.018, DARK, sides=5)
    stone_ruin.rng.seed(65)
    stone_ruin.bank(mesh, (0.05, -0.05, 0.0), (0.72, 0.66), 0.2, lambda *_: "GardenSoil", detail=(4, 20))
    tufts(mesh, [(math.cos(a) * r, math.sin(a) * r) for a, r in
                            ((rng.uniform(0, 6.3), rng.uniform(0.0, 1.1)) for _ in range(34))], height=(0.14, 0.4))
    return mesh


# ---------------------------------------------------------------- anvil

STUMP_HEIGHT = 0.46


def anvil_rusted():
    mesh = new_mesh()
    stump = scan_mesh("AnvilStump", Scanned("tree_stump_01", wet_wood, Pose(), 0.3, 0.9))
    low = Vector([min(v.co[a] for v in stump.bm.verts) for a in range(3)])
    high = Vector([max(v.co[a] for v in stump.bm.verts) for a in range(3)])
    size = high - low
    squeeze = Matrix.Diagonal((0.66 / size.x, 0.56 / size.y, (STUMP_HEIGHT + 0.05) / size.z, 1.0))
    merge(mesh, decimated(stump, 4000), Matrix.Translation((0, 0, -0.05)) @ squeeze @
          Matrix.Translation((-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z)))
    top = at(z=STUMP_HEIGHT - 0.035, ry=1.5)
    extrude(mesh, ((-0.17, 0.0), (0.17, 0.0), (0.17, 0.04), (0.11, 0.075), (-0.11, 0.075), (-0.17, 0.04)), 0.24, DARK,
            top)
    extrude(mesh, ((-0.11, 0.07), (0.11, 0.07), (0.07, 0.13), (0.09, 0.18), (0.16, 0.215), (-0.16, 0.215),
                   (-0.09, 0.18), (-0.07, 0.13)), 0.11, DARK, top)
    extrude(mesh, ((-0.17, 0.21), (0.25, 0.21), (0.25, 0.31), (-0.17, 0.31)), 0.15, DARK, top)
    lathe(mesh, ((0.0, 0.0), (0.07, 0.0), (0.05, 0.1), (0.025, 0.19), (0.0, 0.24)), DARK,
          top @ at(-0.165, 0.0, 0.245, ry=-90.0), 14)
    stone_ruin.rng.seed(66)
    rng = jittered("anvil")
    tufts(mesh, [(0.36 * math.cos(a), 0.32 * math.sin(a)) for a in (rng.uniform(0, 6.3) for _ in range(12))],
                     height=(0.08, 0.2))
    return mesh
