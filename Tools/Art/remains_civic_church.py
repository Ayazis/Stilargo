"""Things from the church and its yard: tomb chest, grave slab and railing, font, organ pipes, window tracery."""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX
from kit.props import at, box, move_since, new_mesh, paint_face, rod, tube
from kit.stone_ruin import moss
from kit.swept_tube import bent_tube
from remains_civic_parts import adopt, fold, prism, soil, sweep


def _mark(mesh):
    mesh.bm.verts.ensure_lookup_table()
    return len(mesh.bm.verts)


def _rectangle(half_x, half_y, z):
    return [(-half_x, -half_y, z), (half_x, -half_y, z), (half_x, half_y, z), (-half_x, half_y, z)]


def _moulding(mesh, half_x, half_y, z, profile, material):
    sweep(mesh, _rectangle(half_x, half_y, z), profile, material, closed=True)


def _arched(width, low, spring, steps=7):
    """An outline (x, z) with a pointed Gothic head, anticlockwise."""
    half = width / 2
    outline = [(-half, low), (half, low)]
    for i in range(steps + 1):
        angle = math.radians(60.0 * i / steps)
        outline.append((-half + width * math.cos(angle), spring + width * math.sin(angle)))
    for i in range(steps - 1, -1, -1):
        angle = math.radians(60.0 * i / steps)
        outline.append((half - width * math.cos(angle), spring + width * math.sin(angle)))
    return outline


# ---------------------------------------------------------------- tomb chest

PLINTH = ((0.09, 0.0), (0.09, 0.07), (0.05, 0.10), (0.025, 0.155), (-0.05, 0.155), (-0.05, 0.0))
CORNICE = ((-0.05, 0.0), (0.02, 0.0), (0.035, 0.03), (0.065, 0.05), (0.065, 0.085), (-0.05, 0.085))


def _panels(mesh, length, count, matrix):
    """Blind arches along one face: raised arch mouldings and the pilasters between them."""
    pitch = length / count
    for i in range(count):
        x = -length / 2 + pitch * (i + 0.5)
        outline = _arched(pitch * 0.62, 0.2, 0.47)
        path = [matrix @ Vector((x + px, -0.004, pz)) for px, pz in outline]
        sweep(mesh, path, ((-0.022, -0.02), (0.022, -0.02), (0.012, 0.022), (-0.012, 0.022)), "StoneGrime", closed=True,
              up=matrix.to_3x3() @ Vector((0.0, -1.0, 0.0)))
    for i in range(count + 1):
        x = -length / 2 + pitch * i
        x = max(-length / 2 + 0.035, min(length / 2 - 0.035, x))
        box(mesh, (0.07, 0.045, 0.52), "StoneGrime", matrix @ at(x, -0.012, 0.42), chamfer=0.012)


def tomb_chest():
    mesh = new_mesh()
    rng = random.Random("tomb chest")
    half_x, half_y, wall = 0.93, 0.40, 0.1
    for low, high in ((( -half_x, -half_y), (half_x, -half_y + wall)), ((-half_x, half_y - wall), (half_x, half_y)),
                      ((-half_x, -half_y + wall), (-half_x + wall, half_y - wall)),
                      ((half_x - wall, -half_y + wall), (half_x, half_y - wall))):
        box(mesh, (high[0] - low[0], high[1] - low[1], 0.6), "StoneDark",
            at((low[0] + high[0]) / 2, (low[1] + high[1]) / 2, 0.44), chamfer=0.008)
    box(mesh, (1.7, 0.62, 0.06), "Soil", at(0.0, 0.0, 0.3), chamfer=0.0)
    _moulding(mesh, half_x, half_y, 0.0, PLINTH, "StoneGrime")
    _moulding(mesh, half_x, half_y, 0.69, CORNICE, "StoneGrime")
    _panels(mesh, 2 * half_x, 4, at(0.0, -half_y))
    _panels(mesh, 2 * half_x, 4, at(0.0, half_y, rz=180.0))
    _panels(mesh, 2 * half_y, 1, at(-half_x, 0.0, rz=-90.0))
    _panels(mesh, 2 * half_y, 1, at(half_x, 0.0, rz=90.0))
    # The lid has been shoved off: one long edge on the ground, the other still resting on the chest.
    lid = _mark(mesh)
    outline = [(-1.03, -0.46), (0.70, -0.47), (0.80, -0.30), (1.03, -0.22), (1.02, 0.46), (-1.02, 0.45)]
    verts = prism(mesh, outline, 0.14, "StoneGrime", bevel=0.035)
    for vert in verts:
        vert.co = Vector((vert.co.x, vert.co.z, -vert.co.y))
    box(mesh, (1.3, 0.07, 0.035), "StoneGrime", at(0.0, 0.0, 0.085), chamfer=0.014)
    box(mesh, (0.07, 0.5, 0.036), "StoneGrime", at(0.32, 0.0, 0.085), chamfer=0.014)
    move_since(mesh, lid, at(0.14, 0.47, 0.47, rx=-47.0, rz=-6.0))
    prism(mesh, [(0.0, 0.0), (0.22, 0.0), (0.2, 0.1), (0.06, 0.14)], 0.2, "StoneGrime", at(1.0, 0.62, 0.0, rz=35.0),
          bevel=0.02)
    for i in range(7):
        size = rng.uniform(0.04, 0.09)
        prism(mesh, [(0, 0), (size, 0.0), (size * 0.6, size * 0.7)], size, "StoneGrime",
              at(rng.uniform(0.5, 1.15), rng.uniform(-0.8, -0.55), 0.0, rz=rng.uniform(0, 360)), bevel=0.006)
    soil(mesh, (0.0, 0.0), (2.0, 0.95), "tomb", reach=0.14, height=0.07)
    moss(mesh, [(-0.8, 0.35, 0.14), (-0.55, 0.38, 0.09), (0.6, 0.36, 0.1), (-0.9, -0.38, 0.11), (-0.3, -0.75, 0.13),
                (0.4, -0.72, 0.09)])
    return fold(mesh, {"Grass": "Moss", "Soil": "StoneDark", "GardenSoil": "Moss"})


# ---------------------------------------------------------------- grave slab

def grave_slab():
    mesh = new_mesh()
    rng = random.Random("grave slab")
    cracks = (((-0.45, 0.30), (-0.12, 0.22), (0.05, 0.36), (0.45, 0.27)),
              ((-0.45, -0.36), (-0.16, -0.28), (0.1, -0.47), (0.45, -0.40)))
    head = [(-0.43, 0.80), (-0.25, 0.97), (0.0, 1.0), (0.25, 0.97), (0.43, 0.80)]
    upper = [*cracks[0], *head[::-1]]
    middle = [*cracks[1], *cracks[0][::-1]]
    lower = [(-0.45, -1.0), (0.3, -1.0), (0.34, -0.9), (0.45, -0.87), *cracks[1][::-1]]
    for outline, shift, tilt in ((upper, (0.01, 0.015), (3.5, 2.0)), (middle, (-0.01, 0.0), (-1.5, -5.0)),
                                 (lower, (0.02, -0.03), (-4.0, 3.0))):
        mark = _mark(mesh)
        cx = sum(p[0] for p in outline) / len(outline)
        cy = sum(p[1] for p in outline) / len(outline)
        verts = prism(mesh, [(x - cx, y - cy) for x, y in outline], 0.16, "StoneGrime", bevel=0.028)
        for vert in verts:
            vert.co = Vector((vert.co.x, vert.co.z, -vert.co.y))
        # A raised rim round the old face of the stone.
        rim = [((x - cx) * 0.85, (y - cy) * 0.85, 0.082) for x, y in outline]
        sweep(mesh, rim, ((-0.022, -0.012), (0.022, -0.012), (0.009, 0.016), (-0.009, 0.016)), "StoneGrime", closed=True)
        move_since(mesh, mark, at(cx + shift[0], cy + shift[1], 0.095, rx=tilt[0], ry=tilt[1]))
    for size, spot in (((0.09, 0.44, 0.035), (0.0, 0.03, 0.195)), ((0.36, 0.09, 0.035), (0.0, 0.13, 0.197))):
        box(mesh, size, "StoneGrime", at(*spot, rx=-1.5, ry=-5.0), chamfer=0.016)
    soil(mesh, (0.0, 0.0), (0.92, 2.0), "grave", reach=0.16, height=0.08)
    moss(mesh, [(rng.uniform(-0.35, 0.35), y + rng.uniform(-0.03, 0.03), rng.uniform(0.06, 0.11))
                for y in (0.29, 0.29, -0.37, -0.37)] + [(-0.36, -0.8, 0.13), (0.3, 0.75, 0.1), (-0.3, 0.9, 0.08)])
    return fold(mesh, {"Grass": "Moss", "GardenSoil": "Moss"})


# ---------------------------------------------------------------- grave railing

def _spear(mesh, top, lean):
    shape = bmesh.new()
    bmesh.ops.create_cone(shape, segments=4, radius1=0.026, radius2=0.0, depth=0.09, cap_ends=True)
    turn = lean.to_track_quat("Z", "Y").to_matrix().to_4x4()
    adopt(mesh, shape, "RustedMetal", Matrix.Translation(top + lean * 0.04) @ turn)


def _railing_run(mesh, start, end, spec):
    """Upright bars between two rails from `start` to `end`; `spec(share)` returns the top's offset, or None."""
    start, end = Vector(start), Vector(end)
    count = max(2, round((end - start).length / 0.125))
    for z in (0.18, 0.76):
        path = []
        for i in range(9):
            share = i / 8
            offset = spec(share)
            offset = Vector() if offset is None else offset
            path.append(start.lerp(end, share) + Vector((0.0, 0.0, z)) + offset * (z / 0.76) ** 2)
        bent_tube(mesh, path, 0.014, "RustedMetal", bend_radius=0.02, sides=6)
    for i in range(1, count):
        share = i / count
        offset = spec(share)
        if offset is None:
            continue
        foot = start.lerp(end, share) + Vector((0.0, 0.0, 0.06))
        top = start.lerp(end, share) + Vector((0.0, 0.0, 0.88)) + offset * 1.25
        rod(mesh, foot, top, 0.0085, "RustedMetal", 6)
        _spear(mesh, top, (top - foot).normalized())


def _post(mesh, x, y, lean=(0.0, 0.0)):
    top = Vector((x + lean[0], y + lean[1], 0.94))
    rod(mesh, (x, y, -0.05), top, 0.024, "RustedMetal", 8)
    ball = bmesh.new()
    bmesh.ops.create_icosphere(ball, subdivisions=2, radius=0.042)
    adopt(mesh, ball, "RustedMetal", Matrix.Translation(top + Vector((0.0, 0.0, 0.035))))


def grave_railing():
    mesh = new_mesh()
    half_x, half_y = 0.6, 1.1
    for x in (-half_x, half_x):
        for y in (-half_y, half_y):
            _post(mesh, x, y, (0.06, -0.09) if (x > 0 and y < 0) else (0.0, 0.0))
    _post(mesh, -half_x, 0.0, (-0.03, 0.0))

    def straight(share):
        return Vector()

    def bent_out(share):
        return Vector((0.24 * math.sin(math.pi * share) ** 2, 0.0, -0.09 * math.sin(math.pi * share) ** 2))

    def gapped(share):
        return None if 0.38 < share < 0.62 else Vector((0.0, 0.0, 0.0))

    def leaning(share):
        return Vector((0.0, -0.16 * share, -0.015 * share))

    _railing_run(mesh, (-half_x, -half_y, 0.0), (-half_x, 0.0, 0.0), straight)
    _railing_run(mesh, (-half_x, 0.0, 0.0), (-half_x, half_y, 0.0), gapped)
    _railing_run(mesh, (-half_x, half_y, 0.0), (half_x, half_y, 0.0), straight)
    _railing_run(mesh, (half_x, half_y, 0.0), (half_x, -half_y, 0.0), bent_out)
    _railing_run(mesh, (-half_x, -half_y, 0.0), (half_x, -half_y, 0.0), leaning)
    # The bars that rusted off lie in the grass.
    for start, end in (((-0.72, 0.35, 0.02), (-0.95, 1.05, 0.02)), ((-0.45, 0.4, 0.015), (0.1, 0.85, 0.015))):
        rod(mesh, start, end, 0.0085, "RustedMetal", 6)
    for x in (-half_x, half_x):
        soil(mesh, (x, 0.0), (0.07, 2.2), f"railing {x}", reach=0.1, height=0.05)
    return fold(mesh)


# ---------------------------------------------------------------- font

def _octagon(radius, z, turn=22.5):
    return [Vector((radius * math.cos(math.radians(45 * k + turn)), radius * math.sin(math.radians(45 * k + turn)), z))
            for k in range(8)]


def _octagonal(mesh, profile, material):
    """A solid of eight flat faces turned from (radius, height) pairs, every ring closed on the next."""
    rings = [[mesh.bm.verts.new(p) for p in _octagon(r, z)] for r, z in profile]
    for low, high in zip(rings, rings[1:]):
        for k in range(8):
            n = (k + 1) % 8
            paint_face(mesh, [low[k], low[n], high[n], high[k]], material)
    return rings


def font():
    mesh = new_mesh()
    profile = ((0.001, 0.0), (0.33, 0.0), (0.33, 0.09), (0.30, 0.11), (0.22, 0.17), (0.175, 0.20), (0.15, 0.26),
               (0.15, 0.56), (0.185, 0.58), (0.185, 0.62), (0.16, 0.65), (0.24, 0.72), (0.35, 0.79), (0.37, 0.81),
               (0.37, 0.99), (0.395, 1.01), (0.395, 1.05), (0.30, 1.05), (0.28, 1.01), (0.22, 0.87), (0.001, 0.84))
    _octagonal(mesh, profile, "StoneGrime")
    for k in range(8):
        turn = at(rz=45 * k + 45.0)
        face = 0.37 * math.cos(math.radians(22.5))
        panel = [turn @ Vector((face + 0.002, math.sin(a) * 0.075, 0.90 + math.cos(a) * 0.075 *
                                (1.0 if i % 2 == 0 else 0.55)))
                 for i, a in enumerate(math.tau * j / 8 for j in range(8))]
        sweep(mesh, panel, ((-0.012, -0.008), (0.012, -0.008), (0.005, 0.014), (-0.005, 0.014)), "StoneGrime",
              closed=True, up=turn.to_3x3() @ Vector((1.0, 0.0, 0.0)))
    bmesh.ops.remove_doubles(mesh.bm, verts=list(mesh.bm.verts), dist=0.002)
    _split(mesh, Vector((0.015, 0.0, 0.6)), Vector((1.0, 0.25, 0.14)).normalized())
    soil(mesh, (0.0, 0.0), (0.62, 0.62), "font", reach=0.11)
    moss(mesh, [(-0.22, 0.24, 0.09), (-0.33, 0.0, 0.07), (0.1, -0.33, 0.08), (-0.2, -0.28, 0.06)])
    return fold(mesh, {"Grass": "Moss", "GardenSoil": "Moss"})


def _split(mesh, point, normal, gap=0.022):
    """Cracks the stone in two along a plane, caps both wounds and lets the far half lean away."""
    other = mesh.bm.copy()
    for bm, clear_outer in ((mesh.bm, True), (other, False)):
        geometry = list(bm.verts) + list(bm.edges) + list(bm.faces)
        cut = bmesh.ops.bisect_plane(bm, geom=geometry, plane_co=point, plane_no=normal, clear_outer=clear_outer,
                                     clear_inner=not clear_outer)
        rim = [e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary]
        bmesh.ops.triangle_fill(bm, edges=rim, use_beauty=True)
    slot = MATERIAL_INDEX["StoneGrime"]
    for face in list(mesh.bm.faces) + list(other.faces):
        face.material_index = slot
    hinge = Vector((point.x, point.y, 0.0))
    lean = Matrix.Translation(hinge + normal * gap) @ Matrix.Rotation(math.radians(3.2), 4, Vector((0.0, 1.0, 0.0))) \
        @ Matrix.Translation(-hinge)
    bmesh.ops.transform(other, matrix=lean, verts=list(other.verts))
    data = bpy.data.meshes.new("half")
    other.to_mesh(data)
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)
    other.free()


# ---------------------------------------------------------------- organ pipes

def _pipe(mesh, length, radius, matrix, rng):
    """A flue pipe along +Z from its toe: cone foot, mouth with its two lips, open body."""
    foot = 0.12 + length * 0.12
    sides = 18
    rings = [(radius * 0.22, 0.0), (radius * 0.98, foot), (radius * 1.06, foot + 0.012), (radius, foot + 0.022),
             (radius, foot + 0.035), (radius, foot + radius * 1.1), (radius, foot + radius * 1.1 + 0.012),
             (radius, length * 0.55), (radius, length * 0.56), (radius, length), (radius * 0.82, length),
             (radius * 0.82, length - 0.16)]
    built = []
    for r, z in rings:
        built.append([mesh.bm.verts.new((r * math.cos(a), r * math.sin(a), z))
                      for a in (math.tau * k / sides for k in range(sides))])
    mouth = {7, 8, 9, 10}  # the side that faces up once the pipe lies
    for index, (low, high) in enumerate(zip(built, built[1:])):
        for k in range(sides):
            n = (k + 1) % sides
            if index == 4 and k in mouth:
                slot = "DarkGlass"
            slot = "DarkGlass" if index >= len(built) - 2 else "CastIron" if index == 0 else "OldConcrete"
            paint_face(mesh, [low[k], low[n], high[n], high[k]], slot)
    for index in (3, 4, 5, 6):
        for k in (7, 8, 9, 10, 11):
            built[index][k].co.x *= 0.62 if index in (4, 5) else 0.8
    paint_face(mesh, built[-1], "DarkGlass")
    paint_face(mesh, built[0][::-1], "CastIron")
    lower_lip = [built[4][k].co for k in (7, 8, 9, 10, 11)]
    tube(mesh, [co + Vector((-0.004, 0.0, 0.0)) for co in lower_lip], 0.006, "OldConcrete", 5)
    dent_z = rng.uniform(0.4, 0.8) * length
    bend = rng.uniform(-0.05, 0.05) * (1.0 if length > 1.2 else 0.4)
    for ring in built:
        for vert in ring:
            share = max(0.0, 1.0 - abs(vert.co.z - dent_z) / (radius * 2.4))
            vert.co.x *= 1.0 - 0.34 * share
            vert.co.x += bend * max(0.0, vert.co.z / length - 0.55) ** 2 * 5.0
    verts = [vert for ring in built for vert in ring]
    bmesh.ops.transform(mesh.bm, matrix=matrix, verts=verts)
    mesh.bm.verts.ensure_lookup_table()


def organ_pipes():
    mesh = new_mesh()
    rng = random.Random("organ pipes")
    lying = Matrix.Rotation(math.radians(90.0), 4, "Y")
    # A broken toe board the pipes have slid off.
    for y, long, turn in ((-0.11, 1.25, 1.0), (0.09, 0.9, -3.0)):
        box(mesh, (long, 0.17, 0.035), "GreyWood", at(-0.62 + long / 2 - 0.2, y + 0.05, 0.02, rz=turn), chamfer=0.006)
    lengths = (2.0, 1.78, 1.56, 1.36, 1.17, 1.0, 0.85, 0.72, 0.6)
    for i, length in enumerate(lengths):
        radius = 0.032 + length * 0.028
        y = -0.40 + i * 0.098 + rng.uniform(-0.015, 0.015)
        turn = rng.uniform(-6.0, 6.0) + (16.0 if i == 6 else 0.0) - (11.0 if i == 2 else 0.0)
        height = radius + (0.085 if i in (2, 6) else 0.012)
        start = -1.08 + rng.uniform(0.0, 0.16)
        _pipe(mesh, length, radius, at(start, y, height, rz=turn) @ lying, rng)
    return mesh


# ---------------------------------------------------------------- tracery

BAR = ((-0.052, -0.06), (-0.022, -0.075), (0.022, -0.075), (0.052, -0.06), (0.052, 0.035), (0.018, 0.075),
       (-0.018, 0.075), (-0.052, 0.035))
FOIL = ((-0.028, -0.05), (0.028, -0.05), (0.028, 0.02), (0.0, 0.052), (-0.028, 0.02))


def _pointed(left, right, spring, steps=16):
    """A two-centred arch in the floor plane from (left, spring) over to (right, spring)."""
    width = right - left
    points = []
    for i in range(steps + 1):
        angle = math.radians(180 - 60 * i / steps)
        points.append(Vector((right + width * math.cos(angle), spring + width * math.sin(angle), 0.0)))
    for i in range(1, steps + 1):
        angle = math.radians(60 - 60 * i / steps)
        points.append(Vector((left + width * math.cos(angle), spring + width * math.sin(angle), 0.0)))
    return points


def _broken(mesh, path, profile, pieces, rng, missing=()):
    """Sweeps the path as separate stones: each shifted and canted a little, the joints open."""
    size = (len(path) - 1) / pieces
    for i in range(pieces):
        if i in missing:
            continue
        stretch = path[round(i * size):round((i + 1) * size) + 1]
        first = stretch[0].lerp(stretch[1], 0.14)
        last = stretch[-1].lerp(stretch[-2], 0.14)
        middle = (first + last) / 2
        mark = _mark(mesh)
        sweep(mesh, [first, *stretch[1:-1], last], profile, "StoneGrime")
        shift = Vector((rng.uniform(-0.022, 0.022), rng.uniform(-0.022, 0.022), rng.uniform(-0.018, 0.03)))
        turn = at(rx=rng.uniform(-4, 4), ry=rng.uniform(-4, 4), rz=rng.uniform(-2.5, 2.5))
        move_since(mesh, mark, Matrix.Translation(middle + shift) @ turn @ Matrix.Translation(-middle))


def _line(start, end, steps=12):
    return [Vector(start).lerp(Vector(end), i / steps) for i in range(steps + 1)]


def tracery():
    mesh = new_mesh()
    rng = random.Random("tracery")
    base = _mark(mesh)
    half, sill, spring = 0.74, -1.08, -0.18
    _broken(mesh, _line((-half, sill, 0), (-half, spring, 0)), BAR, 2, rng)
    _broken(mesh, _line((half, sill, 0), (half, spring, 0)), BAR, 2, rng)
    _broken(mesh, _line((0.0, sill, 0), (0.0, spring, 0)), BAR, 3, rng, missing=(0,))
    _broken(mesh, _pointed(-half, half, spring, 24), BAR, 7, rng, missing=(5,))
    _broken(mesh, _pointed(-half, 0.0, spring), BAR, 3, rng)
    _broken(mesh, _pointed(0.0, half, spring), BAR, 3, rng, missing=(1,))
    centre = Vector((0.0, 0.66, 0.0))
    ring = [centre + Vector((0.30 * math.cos(a), 0.30 * math.sin(a), 0.0))
            for a in (math.tau * i / 40 for i in range(41))]
    _broken(mesh, ring, BAR, 4, rng)
    for k in range(4):
        angle = math.radians(90 * k)
        middle = centre + Vector((math.cos(angle), math.sin(angle), 0.0)) * 0.13
        foil = [middle + Vector((0.13 * math.cos(angle + a), 0.13 * math.sin(angle + a), 0.0))
                for a in (math.radians(-118 + 236 * i / 14) for i in range(15))]
        if k != 3:
            _broken(mesh, foil, FOIL, 1, rng)
    # Cusps inside the two lights.
    for x in (-half / 2, half / 2):
        for side in (-1.0, 1.0):
            cusp = [Vector((x + side * (0.33 - 0.20 * math.sin(math.pi * i / 10)), spring - 0.02 + 0.34 * i / 10, 0.0))
                    for i in range(11)]
            _broken(mesh, cusp, FOIL, 1, rng)
    move_since(mesh, base, at(0.0, 0.0, 0.095))
    # The fallen pieces of the gaps lie close by.
    for start, end in (((-0.1, -1.02), (0.42, -0.86)), ((0.62, 0.55), (0.80, 0.92)), ((0.18, -0.38), (0.44, -0.62))):
        sweep(mesh, _line((*start, 0.06), (*end, 0.05), 3), BAR, "StoneGrime")
    for i, spot in enumerate(((-0.74, -0.95), (0.74, -0.7), (0.0, -0.55), (-0.45, 0.6), (0.3, 0.85))):
        soil(mesh, spot, (0.14, 0.3), f"tracery {i}", reach=0.09, height=0.035)
    moss(mesh, [(-0.74, -0.7, 0.09), (0.0, 0.66, 0.05), (0.74, -1.0, 0.1), (-0.5, 0.45, 0.07), (0.05, -0.2, 0.08),
                (-0.7, -1.05, 0.08)])
    return fold(mesh, {"Grass": "Moss", "GardenSoil": "Moss"})


CHURCH_MODELS = {
    "TombChest": tomb_chest, "GraveSlabCracked": grave_slab, "GraveRailingIron": grave_railing,
    "FontStone": font, "OrganPipesFallen": organ_pipes, "TraceryFallen": tracery,
}
