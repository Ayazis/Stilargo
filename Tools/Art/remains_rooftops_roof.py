"""Things that stand on roofs: television aerials, a weathervane, a siren and a chimney cowl."""
import math
import random

from mathutils import Vector, geometry

from kit.props import at, box, lathe, new_mesh, paint_face, sheet, tube
from kit.swept_tube import sagging
from remains_rooftops_parts import bar, flange, lying, ring

IRON = "RustedMetal"
DARK = "CastIron"
PAINT = "RustedPaint"

# Height on the boom line, half length, and what is left of each half of a director: (left, right), 0 is gone.
AERIAL_RODS = ((-0.42, 0.34, (1.0, 1.0)), (-0.31, 0.36, (1.0, 0.0)), (-0.20, 0.37, (1.0, 1.0)),
               (-0.09, 0.39, (0.0, 0.0)), (0.02, 0.40, (0.45, 1.0)), (0.13, 0.42, (1.0, 1.0)),
               (0.24, 0.44, (0.0, 0.7)))
BOOM_HEIGHT = 2.30


def _rod_pair(mesh, y, height, half, kept, droop, rng):
    for side, share in zip((-1.0, 1.0), kept):
        box(mesh, (0.05, 0.035, 0.03), DARK, at(side * 0.02, y, height), 0.004)
        if share == 0.0:
            continue
        reach = half * share * side
        middle = Vector((reach * 0.55, y + rng.uniform(-0.02, 0.02), height - droop * rng.uniform(0.0, 0.4)))
        end = Vector((reach, y + rng.uniform(-0.05, 0.05), height - droop * rng.uniform(0.3, 1.4)))
        tube(mesh, [Vector((side * 0.02, y, height)), middle, end], 0.0085, IRON, 6)


def _antenna_head(mesh, rng):
    """Boom along y with its directors, the folded dipole and the reflector grid behind."""
    bar(mesh, [(0, -0.46, BOOM_HEIGHT - 0.02), (0, 0.0, BOOM_HEIGHT), (0, 0.44, BOOM_HEIGHT + 0.01)], 0.017, IRON)
    for y, half, kept in AERIAL_RODS:
        _rod_pair(mesh, y, BOOM_HEIGHT + 0.012, half, kept, 0.09, rng)
    loop = [(-0.33, 0.33, 0.0), (0.33, 0.33, 0.0), (0.36, 0.33, 0.035), (0.33, 0.33, 0.07), (0.04, 0.33, 0.07)]
    bar(mesh, [Vector(p) + Vector((0, 0, BOOM_HEIGHT - 0.02)) for p in loop], 0.008, IRON, 0.02)
    bar(mesh, [(-0.04, 0.33, BOOM_HEIGHT + 0.05), (-0.34, 0.33, BOOM_HEIGHT + 0.05),
               (-0.36, 0.33, BOOM_HEIGHT - 0.02)], 0.008, IRON, 0.02)
    box(mesh, (0.09, 0.05, 0.07), DARK, at(0, 0.33, BOOM_HEIGHT), 0.012)
    bar(mesh, [(0, 0.44, BOOM_HEIGHT - 0.28), (0, 0.47, BOOM_HEIGHT), (0, 0.44, BOOM_HEIGHT + 0.25)], 0.013, IRON)
    for lift, half, sag in ((-0.27, 0.70, 0.05), (-0.09, 0.66, 0.0), (0.09, 0.70, 0.02), (0.24, 0.45, 0.12)):
        tube(mesh, [Vector((-half, 0.47, BOOM_HEIGHT + lift - sag)), Vector((0, 0.47, BOOM_HEIGHT + lift)),
                    Vector((half * 0.98, 0.47, BOOM_HEIGHT + lift))], 0.0085, IRON, 6)


def _mast(mesh, top_lean, foot):
    path = [(0, 0.05, foot), (0, 0.05, 1.45), (top_lean * 0.5, 0.04, 1.9), (top_lean, 0.0, BOOM_HEIGHT)]
    bar(mesh, path, 0.024, IRON, 0.18, 8)
    for height in (foot + 0.16, foot + 0.48):
        box(mesh, (0.20, 0.02, 0.05), DARK, at(0, 0.085, height), 0.004)
        ring(mesh, (0, 0.05, height), 0.032, 0.008, DARK, steps=12)
        for side in (-0.075, 0.075):
            box(mesh, (0.022, 0.035, 0.022), DARK, at(side, 0.07, height), 0.003)
    box(mesh, (0.16, 0.012, 0.44), IRON, at(0, 0.10, foot + 0.32), 0.003)


def _cable(mesh, top_lean, foot):
    top = Vector((top_lean + 0.02, 0.32, BOOM_HEIGHT - 0.04))
    path = sagging(top, (0.06, 0.07, 1.45), 0.28, 14) + sagging((0.06, 0.07, 1.45), (0.09, 0.02, foot + 0.05), 0.05, 8)[1:]
    tube(mesh, path, 0.008, "PerishedRubber", 5)


def _aerial(mesh, seed, top_lean, foot=0.0):
    rng = random.Random(seed)
    _mast(mesh, top_lean, foot)
    start = len(mesh.bm.verts)
    _antenna_head(mesh, rng)
    mesh.bm.verts.ensure_lookup_table()
    tilt = at(top_lean, 0, BOOM_HEIGHT) @ at(rx=6, ry=13, rz=-7) @ at(-0.0, 0, -BOOM_HEIGHT)
    for vert in mesh.bm.verts[start:]:
        vert.co = tilt @ vert.co
    _cable(mesh, top_lean, foot)


def aerial_bent():
    mesh = new_mesh()
    _aerial(mesh, "aerial", 0.22)
    return mesh


def aerial_fallen():
    """The same aerial torn off: mast folded, its head lying on the rods that still stand."""
    mesh = new_mesh()
    with lying(mesh, at(rz=38) @ at(ry=-96)):
        _aerial(mesh, "aerial fallen", 0.3, foot=1.12)
    mesh.bm.verts.ensure_lookup_table()
    for vert in mesh.bm.verts:
        if vert.co.z > 0.12:
            vert.co.z = 0.12 + (vert.co.z - 0.12) * 0.55
    return mesh


# ---------------------------------------------------------------- weathervane

COCKEREL = (
    (0.245, 0.215), (0.190, 0.245), (0.205, 0.285), (0.170, 0.300), (0.178, 0.340), (0.140, 0.322), (0.128, 0.362),
    (0.105, 0.318), (0.075, 0.335), (0.082, 0.290), (0.060, 0.215), (0.000, 0.190), (-0.050, 0.215), (-0.080, 0.300),
    (-0.150, 0.385), (-0.240, 0.395), (-0.300, 0.330), (-0.322, 0.235), (-0.280, 0.280), (-0.215, 0.305),
    (-0.195, 0.270), (-0.250, 0.235), (-0.285, 0.155), (-0.230, 0.195), (-0.170, 0.200), (-0.200, 0.140),
    (-0.150, 0.125), (-0.115, 0.075), (-0.050, 0.030), (-0.035, -0.045), (0.000, -0.045), (0.005, 0.015),
    (0.035, 0.012), (0.045, -0.045), (0.080, -0.045), (0.070, 0.025), (0.145, 0.070), (0.180, 0.140),
    (0.172, 0.180), (0.200, 0.168), (0.192, 0.205))
TEARS = (((0.02, 0.09), (0.085, 0.105), (0.06, 0.135), (0.075, 0.165), (0.025, 0.14)),
         ((-0.20, 0.335), (-0.15, 0.34), (-0.125, 0.30), (-0.165, 0.315)),
         ((0.115, 0.235), (0.14, 0.245), (0.135, 0.262)))


def _plate(mesh, outline, holes, thickness, material, matrix):
    """A flat piece cut from sheet metal in the x-z plane, with holes."""
    loops = [[Vector((x, 0.0, z)) for x, z in loop] for loop in (outline, *holes)]
    points = [p for loop in loops for p in loop]
    triangles = geometry.tessellate_polygon(loops)
    front = [mesh.bm.verts.new(matrix @ (p + Vector((0, -thickness / 2, 0)))) for p in points]
    back = [mesh.bm.verts.new(matrix @ (p + Vector((0, thickness / 2, 0)))) for p in points]
    for triangle in triangles:
        paint_face(mesh, [front[i] for i in triangle], material)
        paint_face(mesh, [back[i] for i in reversed(triangle)], material)
    start = 0
    for loop in loops:
        for i in range(len(loop)):
            a, b = start + i, start + (i + 1) % len(loop)
            paint_face(mesh, [front[a], back[a], back[b], front[b]], material)
        start += len(loop)


def weathervane_bent():
    mesh = new_mesh()
    lathe(mesh, [(0.0, 0.0), (0.11, 0.0), (0.10, 0.03), (0.04, 0.06), (0.03, 0.16), (0.0, 0.16)], DARK, sides=4)
    for side, turn in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        bar(mesh, [(side * 0.16, turn * 0.16, 0.01), (side * 0.05, turn * 0.05, 0.14), (0, 0, 0.30)], 0.012, IRON)
    bar(mesh, [(0, 0, 0.1), (0, 0, 0.82), (0.05, 0, 1.0), (0.12, 0.0, 1.17)], 0.019, IRON, 0.1, 8)
    for angle, reach, drop in ((0, 0.42, 0.0), (90, 0.30, 0.02), (180, 0.45, 0.11), (270, 0.30, 0.0)):
        direction = Vector((math.cos(math.radians(angle + 12)), math.sin(math.radians(angle + 12)), 0))
        end = direction * reach + Vector((0, 0, 0.62 - drop))
        bar(mesh, [(0, 0, 0.62), direction * reach * 0.5 + Vector((0, 0, 0.62)), end], 0.009, IRON)
        ring(mesh, end + direction * 0.04, 0.04, 0.008, IRON, "Y" if angle % 180 == 0 else "X", 14, 5)
    lathe(mesh, [(0.0, 0.0), (0.04, 0.012), (0.055, 0.05), (0.04, 0.09), (0.0, 0.10)], DARK, at(0.0, 0, 0.76), 14)
    head = at(0.125, 0.0, 1.20, ry=11)
    bar(mesh, [head @ Vector((-0.43, 0, 0)), head @ Vector((0.40, 0, 0))], 0.012, DARK)
    _plate(mesh, ((0.36, 0.07), (0.50, 0.0), (0.36, -0.07), (0.39, 0.0)), (), 0.006, IRON, head)
    _plate(mesh, ((-0.30, 0.0), (-0.40, 0.085), (-0.52, 0.08), (-0.46, 0.0), (-0.50, -0.075), (-0.39, -0.08)),
           (((-0.45, 0.04), (-0.41, 0.05), (-0.42, 0.02)),), 0.005, IRON, head)
    _plate(mesh, COCKEREL, TEARS, 0.006, IRON, head @ at(0.02, 0, 0.055))
    return mesh


# ---------------------------------------------------------------- siren

def _louvres(mesh, radius, low, high, count):
    for i in range(count):
        if i in (3, 4):
            continue
        angle = math.tau * i / count
        box(mesh, (0.085, 0.012, high - low), IRON,
            at(math.cos(angle) * radius, math.sin(angle) * radius, (low + high) / 2,
               rz=math.degrees(angle) + 55), 0.003)


def siren_rusted():
    """A mushroom-roofed air raid siren on its stub mast."""
    mesh = new_mesh()
    flange(mesh, (0, 0, 0), 0.17, DARK, 0.03, 6)
    lathe(mesh, [(0.0, 0.02), (0.065, 0.02), (0.06, 0.50), (0.09, 0.54), (0.0, 0.56)], IRON, sides=18)
    for i in range(4):
        turn = at(rz=90 * i + 45)
        _plate(mesh, ((0.05, 0.03), (0.15, 0.03), (0.06, 0.22)), (), 0.008, DARK, turn)
    lathe(mesh, [(0.0, 0.54), (0.13, 0.55), (0.175, 0.60), (0.175, 0.74), (0.15, 0.77), (0.0, 0.77)], PAINT, sides=28)
    lathe(mesh, [(0.0, 0.765), (0.27, 0.775), (0.275, 0.80), (0.0, 0.81)], IRON, sides=32)
    lathe(mesh, [(0.0, 0.80), (0.12, 0.80), (0.12, 1.0), (0.0, 1.0)], DARK, sides=20)
    _louvres(mesh, 0.215, 0.805, 0.985, 18)
    lathe(mesh, [(0.0, 0.97), (0.30, 0.975), (0.35, 0.985), (0.352, 1.0), (0.30, 1.04), (0.20, 1.11), (0.09, 1.15),
                 (0.03, 1.16), (0.028, 1.20), (0.0, 1.205)], IRON, sides=36)
    box(mesh, (0.10, 0.06, 0.13), DARK, at(0.0, -0.19, 0.66), 0.008)
    bar(mesh, [(0.0, -0.21, 0.60), (0.02, -0.20, 0.30), (0.09, -0.11, 0.03), (0.22, -0.16, 0.01)], 0.012,
        "PerishedRubber", 0.06)
    return mesh


# ---------------------------------------------------------------- chimney cowl

def _elbow(u, v):
    """The hood: a tube that rises, bends a quarter turn and opens to the front, widening to its mouth."""
    bend, radius = 0.17, 0.105 + 0.035 * u ** 2
    angle = v * math.tau
    turn = u * math.radians(100)
    centre = Vector((0.0, -bend * (1 - math.cos(turn)), 0.42 + bend * math.sin(turn)))
    outward = Vector((0.0, math.cos(turn), math.sin(turn)))
    return centre + (Vector((math.sin(angle), 0, 0)) - outward * math.cos(angle)) * radius


def chimney_cowl_rusted():
    mesh = new_mesh()
    rng = random.Random("cowl")
    box(mesh, (0.36, 0.36, 0.025), IRON, at(0, 0, 0.012), 0.006)
    lathe(mesh, [(0.0, 0.02), (0.15, 0.025), (0.125, 0.09), (0.115, 0.36), (0.128, 0.37), (0.128, 0.40),
                 (0.11, 0.41), (0.108, 0.43), (0.0, 0.43)], IRON, sides=24)
    holes = [(rng.uniform(0.3, 0.9), rng.random(), rng.uniform(0.02, 0.06)) for _ in range(5)]

    def kept(u, v):
        ragged = u > 0.93 and math.sin(v * 37.0) > 0.2
        return not ragged and all(math.hypot(u - a, (v - b) * 2.0) > r + 0.02 * math.sin(v * 91 + u * 47)
                                  for a, b, r in holes)

    sheet(mesh, (26, 32), _elbow, kept, 0.005, IRON, (0.4, 0.7), stray=0.1)
    for u in (0.02, 0.34, 0.66):
        points = [_elbow(u, i / 24) for i in range(24)]
        tube(mesh, points, 0.008, DARK, 5, closed=True)
    bar(mesh, [(0, 0.11, 0.36), (0, 0.155, 0.45), (0, 0.13, 0.62), (0, 0.02, 0.71)], 0.01, DARK)
    bar(mesh, [(0, -0.02, 0.58), (0, -0.02, 0.76)], 0.011, DARK)
    _plate(mesh, ((0.03, 0.0), (0.22, -0.045), (0.19, 0.01), (0.23, 0.07), (0.03, 0.035)),
           (((0.10, 0.0), (0.14, 0.005), (0.12, 0.025)),), 0.004, IRON, at(0, -0.02, 0.72, rz=90))
    return mesh
