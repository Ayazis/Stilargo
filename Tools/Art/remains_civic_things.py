"""Pharmacy, school office and room things: green cross, person scale, jars, globe, filing cabinet, ceiling laths."""
import math
import random

import bmesh
from mathutils import Matrix, Vector

from kit.props import at, box, lathe, lump, move_since, new_mesh, paint_face, rod, sheet, tube
from kit.swept_tube import bent_tube
from remains_civic_parts import arc, prism, sweep


def _mark(mesh):
    mesh.bm.verts.ensure_lookup_table()
    return len(mesh.bm.verts)


def _since(mesh, mark):
    mesh.bm.verts.ensure_lookup_table()
    return mesh.bm.verts[mark:]


def _ground(mesh):
    lowest = min(vert.co.z for vert in mesh.bm.verts)
    bmesh.ops.translate(mesh.bm, vec=(0.0, 0.0, -lowest), verts=list(mesh.bm.verts))
    return mesh


def _rubble(mesh, centre, spread, count, size, seed, material="OldConcrete"):
    rng = random.Random(f"rubble {seed}")
    for _ in range(count):
        side = rng.uniform(*size)
        lump(mesh, (centre[0] + rng.uniform(-spread[0], spread[0]), centre[1] + rng.uniform(-spread[1], spread[1]),
                    side * 0.25), (side, side * rng.uniform(0.6, 1.0), side * 0.6), material, rng, roughness=0.25)


# ---------------------------------------------------------------- pharmacy cross

def _cross(arm, half):
    return [(-arm, -half), (arm, -half), (arm, -arm), (half, -arm), (half, arm), (arm, arm), (arm, half),
            (-arm, half), (-arm, arm), (-half, arm), (-half, -arm), (-arm, -arm)]


def pharmacy_cross():
    mesh = new_mesh()
    rng = random.Random("pharmacy cross")
    arm, half, depth = 0.135, 0.405, 0.17
    sign = _mark(mesh)
    outline = _cross(arm, half)
    prism(mesh, outline, depth * 0.55, "RustedMetal", at(0.0, depth * 0.22, 0.0), bevel=0.01)
    # The tin sides and the raised lips of the face.
    for i, (a, b) in enumerate(zip(outline, outline[1:] + outline[:1])):
        if i == 4:
            continue
        path = [(a[0], -0.01, a[1]), (b[0], -0.01, b[1])]
        sweep(mesh, path, ((-0.008, -0.075), (0.008, -0.075), (0.008, 0.075), (-0.008, 0.075)), "RustedPaintGreen",
              up=(0.0, -1.0, 0.0))
    inset = _cross(arm - 0.03, half - 0.03)
    sweep(mesh, [(x, -0.088, z) for x, z in inset], ((-0.022, -0.008), (0.022, -0.008), (0.012, 0.012),
                                                       (-0.012, 0.012)), "RustedPaintGreen", closed=True,
          up=(0.0, -1.0, 0.0))
    # What is left of the green face: the lower and left arms, torn; the tubes behind the rest.
    def face(u, v):
        x, z = -0.37 + 0.74 * u, -0.37 + 0.74 * v
        return (x, -0.07 + 0.012 * math.sin(u * 9.0) * math.sin(v * 7.0), z)

    def kept(u, v):
        x, z = -0.37 + 0.74 * u, -0.37 + 0.74 * v
        inside = (abs(x) < 0.11 or abs(z) < 0.11)
        torn = (x - 0.12) ** 2 + (z - 0.2) ** 2 < 0.045 or (x - 0.3) ** 2 + z ** 2 < 0.012
        return inside and not torn

    sheet(mesh, (30, 30), face, kept, 0.006, "RustedPaintGreen", (0.74, 0.74), stray=0.25)
    for start, end in (((0.0, -0.035, -0.31), (0.0, -0.035, 0.31)), ((-0.31, -0.03, 0.02), (0.31, -0.03, 0.02))):
        tube(mesh, [start, end], 0.012, "RustedMetal", 8)
    bent_tube(mesh, ((-0.405, 0.04, 0.08), (-0.56, 0.05, 0.10), (-0.58, 0.07, -0.20)), 0.017, "RustedMetal",
              bend_radius=0.05, sides=8)
    box(mesh, (0.025, 0.14, 0.2), "RustedMetal", at(-0.585, 0.07, -0.22), chamfer=0.005)
    move_since(mesh, sign, at(0.0, 0.0, 0.39, rx=-24.0, ry=7.0))
    _rubble(mesh, (0.05, 0.22), (0.28, 0.08), 6, (0.1, 0.24), "cross")
    _rubble(mesh, (0.1, -0.18), (0.38, 0.08), 9, (0.025, 0.06), "cross front", "RustedPaintGreen")
    return _ground(mesh)


# ---------------------------------------------------------------- person scale

def weighing_scale():
    mesh = new_mesh()
    # Cast foot with the standing plate in front of the column.
    foot = [(-0.21, -0.36), (0.21, -0.36), (0.225, -0.05), (0.14, 0.24), (-0.14, 0.24), (-0.225, -0.05)]
    verts = prism(mesh, foot, 0.075, "CastIron", bevel=0.022)
    for vert in verts:
        vert.co = Vector((vert.co.x, vert.co.z, 0.045 - vert.co.y))
    box(mesh, (0.36, 0.30, 0.022), "RustedMetal", at(0.0, -0.18, 0.092), chamfer=0.008)
    for i in range(7):
        box(mesh, (0.31, 0.016, 0.008), "CastIron", at(0.0, -0.30 + i * 0.04, 0.106), chamfer=0.003)
    column = [(-0.095, 0.08), (0.095, 0.08), (0.062, 0.22), (0.048, 1.02), (0.085, 1.10), (-0.085, 1.10),
              (-0.048, 1.02), (-0.062, 0.22)]
    prism(mesh, column, 0.095, "ChippedEnamel", at(0.0, 0.13, 0.0), bevel=0.018)
    head = _mark(mesh)
    ring = [(0.0, -0.075), (0.19, -0.075), (0.21, -0.055), (0.215, 0.055), (0.19, 0.08), (0.0, 0.08)]
    lathe(mesh, ring, "ChippedEnamel", sides=40)
    move_since(mesh, head, at(0.0, 0.12, 1.29, rx=90.0))
    lathe(mesh, [(0.0, 0.0), (0.168, 0.0), (0.168, 0.012), (0.0, 0.012)], "Ceramic", at(0.0, 0.043, 1.29, rx=90.0),
          sides=40)
    tube(mesh, arc((0.0, 0.033, 1.29), 0.178, 0, 360, 40)[:-1], 0.016, "RustedMetal", 8, closed=True)
    for i in range(30):
        angle = math.radians(i * 12.0)
        long = 0.028 if i % 5 == 0 else 0.015
        out = Vector((math.cos(angle), 0.0, math.sin(angle)))
        rod(mesh, Vector((0.0, 0.028, 1.29)) + out * 0.148, Vector((0.0, 0.028, 1.29)) + out * (0.148 - long), 0.0022,
            "CastIron", 4)
    rod(mesh, (0.012, 0.022, 1.28), (-0.085, 0.022, 1.405), 0.005, "CastIron", 6)
    rod(mesh, (0.0, 0.03, 1.29), (0.0, 0.01, 1.29), 0.018, "RustedMetal", 10)
    box(mesh, (0.11, 0.07, 0.05), "ChippedEnamel", at(0.0, 0.12, 1.515), chamfer=0.018)
    box(mesh, (0.085, 0.05, 0.11), "RustedMetal", at(0.0, 0.065, 0.92), chamfer=0.012)
    box(mesh, (0.038, 0.006, 0.007), "CastIron", at(0.0, 0.038, 0.95), chamfer=0.0)
    mesh.bm.transform(at(ry=3.0, rx=-2.0))
    return _ground(mesh)


# ---------------------------------------------------------------- apothecary jars

def _jar(mesh, radius, height, material, matrix, lid=True):
    r, h = radius, height
    body = [(0.0, 0.0), (r * 0.82, 0.0), (r, h * 0.07), (r, h * 0.68), (r * 0.9, h * 0.76), (r * 0.55, h * 0.83),
            (r * 0.55, h * 0.88), (r * 0.66, h * 0.90), (r * 0.66, h * 0.92), (0.0, h * 0.92)]
    lathe(mesh, body, material, matrix, sides=18)
    if lid:
        cap = [(0.0, h * 0.92), (r * 0.74, h * 0.92), (r * 0.70, h * 0.97), (r * 0.25, h), (r * 0.18, h * 1.04),
               (r * 0.3, h * 1.09), (0.0, h * 1.12)]
        lathe(mesh, cap, material, matrix, sides=18)
    # A blank label band, long since washed pale.
    lathe(mesh, [(r * 1.015, h * 0.26), (r * 1.015, h * 0.52), (r * 0.99, h * 0.52), (r * 0.99, h * 0.26),
                 (r * 1.015, h * 0.26)], "Straw" if material != "ChippedEnamel" else "OldBrickDark", matrix, sides=18)


def apothecary_jars():
    mesh = new_mesh()
    for radius, height, material, x, y, lid in ((0.058, 0.23, "ChippedEnamel", -0.17, 0.04, True),
                                                (0.048, 0.19, "OldBrickDark", -0.045, 0.06, True),
                                                (0.064, 0.25, "ChippedEnamel", 0.085, 0.035, False),
                                                (0.036, 0.14, "DarkGlass", 0.19, 0.055, True),
                                                (0.042, 0.13, "ChippedEnamel", -0.09, -0.065, True),
                                                (0.03, 0.10, "DarkGlass", 0.04, -0.075, False)):
        _jar(mesh, radius, height, material, at(x, y, 0.0), lid)
    _jar(mesh, 0.044, 0.16, "OldBrickDark", at(0.10, -0.075, 0.044, rz=12.0, ry=90.0), lid=False)
    lathe(mesh, [(0.0, 0.0), (0.033, 0.0), (0.03, 0.008), (0.01, 0.018), (0.014, 0.03), (0.0, 0.036)], "ChippedEnamel",
          at(-0.19, -0.07, 0.0), sides=16)
    rng = random.Random("jar shards")
    for _ in range(9):
        a, x, y = rng.uniform(0, 6.3), rng.uniform(0.16, 0.25), rng.uniform(-0.1, -0.02)
        corners = [mesh.bm.verts.new((x + math.cos(a + i * 2.1) * rng.uniform(0.012, 0.032),
                                      y + math.sin(a + i * 2.1) * rng.uniform(0.012, 0.032), 0.002 + 0.01 * (i == 0)))
                   for i in range(3)]
        paint_face(mesh, corners, "ChippedEnamel")
        paint_face(mesh, [mesh.bm.verts.new(v.co - Vector((0, 0, 0.002))) for v in corners[::-1]], "ChippedEnamel")
    return _ground(mesh)


# ---------------------------------------------------------------- globe

def globe():
    mesh = new_mesh()
    radius, centre = 0.14, Vector((0.0, 0.0, 0.33))
    ball = _mark(mesh)

    def point(u, v):
        lon, lat = math.tau * u, math.pi * (v - 0.5) * 0.985
        dent = 1.0 - 0.2 * max(0.0, 1.0 - math.hypot((u - 0.83) / 0.1, (v - 0.66) / 0.13))
        return (radius * dent * math.cos(lat) * math.cos(lon), radius * dent * math.cos(lat) * math.sin(lon),
                radius * dent * math.sin(lat))

    def kept(u, v):
        return math.hypot((u - 0.68) / 0.085, (v - 0.52) / 0.15) > 1.0 and math.hypot((u - 0.3) / 0.03,
                                                                                     (v - 0.3) / 0.05) > 1.0

    sheet(mesh, (36, 22), point, kept, 0.003, "RustedPaint", (0.88, 0.44), stray=0.15)
    tube(mesh, [(radius * 1.005 * math.cos(a), radius * 1.005 * math.sin(a), 0.0)
                for a in (math.tau * i / 40 for i in range(40))], 0.004, "RustedMetal", 5, closed=True)
    rod(mesh, (0, 0, -radius - 0.035), (0, 0, radius + 0.035), 0.008, "RustedMetal", 8)
    move_since(mesh, ball, Matrix.Translation(centre) @ at(ry=23.0) @ at(rz=20.0))
    axis = Matrix.Rotation(math.radians(23.0), 3, "Y") @ Vector((0.0, 0.0, 1.0))
    reach = radius + 0.028
    lean = 23.0
    half_ring = [centre + Vector((reach * math.cos(math.radians(a - lean)), 0.0, reach * math.sin(math.radians(a - lean))))
                 for a in range(90, 271, 12)]
    bent_tube(mesh, half_ring, 0.009, "RustedMetal", bend_radius=0.02, sides=8)
    low = centre - axis * reach
    rod(mesh, (0.0, 0.0, 0.05), low, 0.014, "RustedMetal", 10)
    lathe(mesh, [(0.0, 0.0), (0.125, 0.0), (0.13, 0.014), (0.105, 0.028), (0.05, 0.038), (0.022, 0.065),
                 (0.0, 0.07)], "RustedMetal", sides=28)
    return _ground(mesh)


# ---------------------------------------------------------------- filing cabinet

WIDTH, DEEP, TALL = 0.46, 0.60, 1.30
DRAWER = 0.305


def _drawer(mesh, front_matrix, rng):
    """An open steel tray with its front and handle; the origin is the middle of the front."""
    mark = _mark(mesh)
    box(mesh, (0.42, 0.022, DRAWER - 0.018), "CastIron", at(0.0, 0.0, 0.0), chamfer=0.006)
    bent_tube(mesh, ((-0.07, -0.012, 0.055), (-0.07, -0.038, 0.055), (0.07, -0.038, 0.055), (0.07, -0.012, 0.055)),
              0.007, "RustedMetal", bend_radius=0.015, sides=6)
    box(mesh, (0.1, 0.004, 0.045), "RustedMetal", at(0.0, -0.013, -0.015), chamfer=0.0)
    for x in (-0.195, 0.195):
        box(mesh, (0.008, 0.52, 0.19), "RustedMetal", at(x, 0.27, -0.035), chamfer=0.002)
    box(mesh, (0.39, 0.52, 0.008), "RustedMetal", at(0.0, 0.27, -0.13), chamfer=0.0)
    box(mesh, (0.39, 0.008, 0.19), "RustedMetal", at(0.0, 0.53, -0.035), chamfer=0.0)
    for i in range(rng.randrange(2, 6)):
        box(mesh, (0.33, 0.006, rng.uniform(0.13, 0.2)), "CanvasA",
            at(rng.uniform(-0.02, 0.02), 0.09 + i * 0.075, -0.05, rx=rng.uniform(-30, 25)), chamfer=0.0)
    move_since(mesh, mark, front_matrix)


def filing_cabinet():
    mesh = new_mesh()
    rng = random.Random("filing cabinet")
    half, back = WIDTH / 2, DEEP / 2
    body = _mark(mesh)
    for x in (-half + 0.008, half - 0.008):
        def side(u, v, x=x):
            y, z = -back + DEEP * u, TALL * v
            dent = max(0.0, 1.0 - math.hypot((u - 0.45) / 0.4, (v - 0.68) / 0.17)) if x > 0 else 0.0
            return (x - 0.07 * dent, y, z)

        sheet(mesh, (12, 26), side, lambda u, v: True, 0.012, "CastIron", (DEEP, TALL), stray=0.0)
    box(mesh, (WIDTH, 0.012, TALL), "CastIron", at(0.0, back, TALL / 2), chamfer=0.003)
    box(mesh, (WIDTH + 0.012, DEEP + 0.012, 0.03), "CastIron", at(0.0, 0.0, TALL), chamfer=0.01)
    box(mesh, (WIDTH, DEEP, 0.05), "RustedMetal", at(0.0, 0.0, 0.025), chamfer=0.008)
    for i in range(1, 4):
        box(mesh, (WIDTH - 0.02, 0.03, 0.022), "CastIron", at(0.0, -back + 0.015, 0.05 + i * DRAWER), chamfer=0.004)
    _drawer(mesh, at(0.0, -back - 0.008, 0.05 + DRAWER * 0.5), rng)
    _drawer(mesh, at(0.012, -back - 0.30, 0.05 + DRAWER * 2.5 - 0.035, rx=9.0, rz=4.0), rng)
    _drawer(mesh, at(0.0, -back - 0.03, 0.05 + DRAWER * 3.5 - 0.012, rz=-3.0), rng)
    move_since(mesh, body, at(ry=-3.5))
    _drawer(mesh, at(0.20, -0.78, 0.13, rz=34.0, ry=-6.0), rng)
    for i in range(9):
        box(mesh, (0.21, 0.29, 0.0015), "CanvasA", at(rng.uniform(-0.45, 0.4), rng.uniform(-0.95, -0.4),
                                                    0.003 + i * 0.0012, rz=rng.uniform(0, 180)), chamfer=0.0)
    return _ground(mesh)


# ---------------------------------------------------------------- ceiling laths

def _lath(mesh, start, end, rng, sag):
    start, end = Vector(start), Vector(end)
    steps = 7
    across = (end - start).cross(Vector((0.0, 0.0, 1.0))).normalized() * 0.019
    up = Vector((0.0, 0.0, 0.008))
    rings = []
    for i in range(steps + 1):
        t = i / steps
        centre = start.lerp(end, t) + Vector((0.0, 0.0, -sag * 4 * t * (1 - t))) + across * rng.uniform(-0.3, 0.3)
        jag = (end - start).normalized() * rng.uniform(-0.03, 0.03) if i in (0, steps) else Vector()
        rings.append([mesh.bm.verts.new(centre + jag + offset) for offset in
                      (-across - up / 2, across - up / 2, across + up / 2, -across + up / 2)])
    for low, high in zip(rings, rings[1:]):
        for k in range(4):
            paint_face(mesh, [low[k], low[(k + 1) % 4], high[(k + 1) % 4], high[k]], "GreyWood")
    paint_face(mesh, rings[0][::-1], "GreyWood")
    paint_face(mesh, rings[-1], "GreyWood")


def _plaster(mesh, centre, size, tilt, rng):
    """A slab of fallen plaster with a ragged outline."""
    count = 9
    outline = [(math.cos(math.tau * i / count) * size * rng.uniform(0.55, 1.15),
                math.sin(math.tau * i / count) * size * rng.uniform(0.4, 0.85)) for i in range(count)]
    verts = prism(mesh, outline, 0.024, "LitterPlaster", bevel=0.004)
    matrix = at(*centre, rx=tilt[0], ry=tilt[1], rz=rng.uniform(0, 180))
    for vert in verts:
        vert.co = matrix @ Vector((vert.co.x, vert.co.z, vert.co.y))


def ceiling_laths():
    mesh = new_mesh()
    rng = random.Random("ceiling laths")
    # Two joists, one broken, with the laths still nailed to them lying askew.
    box(mesh, (0.07, 1.0, 0.085), "GreyWoodDark", at(-0.46, 0.02, 0.043, rz=7.0), chamfer=0.008)
    box(mesh, (0.07, 0.72, 0.085), "GreyWoodDark", at(0.32, -0.08, 0.07, rz=-13.0, rx=6.0), chamfer=0.008)
    for i in range(13):
        y = -0.46 + i * 0.075 + rng.uniform(-0.01, 0.01)
        left = -0.78 + rng.uniform(0.0, 0.18)
        right = 0.75 - rng.uniform(0.0, 0.55 if i % 3 == 0 else 0.15)
        _lath(mesh, (left, y + rng.uniform(-0.04, 0.04), 0.095 + rng.uniform(-0.01, 0.01)),
              (right, y + rng.uniform(-0.07, 0.07), 0.11 + rng.uniform(-0.03, 0.04)), rng, rng.uniform(0.0, 0.06))
    for _ in range(12):
        x, y, turn = rng.uniform(-0.5, 0.5), rng.uniform(-0.35, 0.35), rng.uniform(0, math.pi)
        half = Vector((math.cos(turn), math.sin(turn), 0.0)) * rng.uniform(0.18, 0.42)
        _lath(mesh, Vector((x, y, 0.02)) - half, Vector((x, y, rng.uniform(0.02, 0.19))) + half, rng, 0.015)
    for x, y, z, size, tilt in ((-0.35, 0.22, 0.125, 0.24, (5, -3)), (0.12, -0.25, 0.135, 0.19, (-9, 6)),
                                (0.55, 0.3, 0.015, 0.17, (0, 0)), (-0.6, -0.42, 0.015, 0.13, (0, 0)),
                                (0.02, 0.3, 0.13, 0.1, (12, 8))):
        _plaster(mesh, (x, y, z), size, tilt, rng)
    _rubble(mesh, (0.0, 0.0), (0.75, 0.52), 22, (0.02, 0.08), "laths", "LitterPlaster")
    return _ground(mesh)


THING_MODELS = {
    "PharmacyCrossFallen": pharmacy_cross, "WeighingScalePerson": weighing_scale, "JarsApothecary": apothecary_jars,
    "GlobeRusted": globe, "FilingCabinetRusted": filing_cabinet, "CeilingLathsFallen": ceiling_laths,
}
