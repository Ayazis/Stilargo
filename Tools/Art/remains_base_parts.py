"""Parts the Base package's models share: rough timber, lashings, bolt heads, old boards between two points, heaps,
standing sheets and scans placed (and thinned out) inside a built model."""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

from kit.aged_scan import add_scan
from kit.bent_sheet import CORRUGATED, Damage, bent_sheet
from kit.furniture import triangle_count
from kit.props import at, lathe, move_since, new_mesh, paint_face, tube
from kit.weathered_board import Wear, aged, board

BOLT_SIDES = 8
HEAP_SEGMENTS = 22
HEAP_RINGS = 5


def seeded(name):
    return random.Random(f"base {name}")


def vert_count(mesh):
    return len(mesh.bm.verts)


def bounds_since(mesh, start):
    """(low, high) corners of everything built after the first `start` verts."""
    mesh.bm.verts.ensure_lookup_table()
    verts = mesh.bm.verts[start:]
    return tuple(Vector([pick(v.co[a] for v in verts) for a in range(3)]) for pick in (min, max))


def noisy_log(mesh, start, end, radius, slot, seed, tip=None, sides=9):
    """A rough round timber; `tip` sharpens the far end over that many metres."""
    start, end = Vector(start), Vector(end)
    length = (end - start).length
    stations = max(6, int(length / 0.07))
    offset = seeded(seed).uniform(0.0, 40.0)
    across = (end - start).orthogonal().normalized()
    points = [start.lerp(end, i / stations)
              + across * noise.noise(Vector((i * 0.23, offset, 0.0))) * radius * 0.35 for i in range(stations + 1)]

    def radius_at(share):
        rough = 1.0 + 0.22 * noise.noise(Vector((share * length * 7.0, offset, 3.0)))
        if tip is None:
            return radius * rough
        return radius * rough * min(1.0, 0.06 + (1.0 - share) * length / tip)

    tube(mesh, points, radius_at, slot, sides)


def lashing(mesh, centre, axis, radius, turns=5, slot="Burlap"):
    """Rope wound `turns` times round a bar of `radius` running along `axis`."""
    axis = Vector(axis).normalized()
    side = axis.orthogonal().normalized()
    other = axis.cross(side)
    steps = turns * 12
    path = [Vector(centre) + axis * (0.018 * turns * (i / steps - 0.5))
            + (side * math.cos(i * math.tau / 12) + other * math.sin(i * math.tau / 12)) * (radius + 0.007)
            for i in range(steps + 1)]
    tube(mesh, path, 0.009, slot, sides=5)


def bolt(mesh, point, normal, radius=0.018, slot="RustedMetal"):
    turn = Vector(normal).normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
    lathe(mesh, [(0.0, -0.004), (radius * 1.5, -0.004), (radius * 1.5, 0.004), (radius, 0.006),
                 (radius * 0.8, 0.018), (0.0, 0.02)], slot, Matrix.Translation(point) @ turn, sides=BOLT_SIDES)


def old_board(mesh, start, end, width, thickness, rng, slot="GreyWood", front=(0.0, -1.0, 0.0), wear=1.6):
    """A grey weathered board from `start` to `end`, its seen face towards `front`."""
    start, end = Vector(start), Vector(end)
    along = (end - start).normalized()
    back = -Vector(front).normalized()
    back = (back - along * back.dot(along)).normalized()
    frame = Matrix((along, back, along.cross(back))).transposed().to_4x4()
    first = vert_count(mesh)
    length = (end - start).length
    worn = aged(rng, strength=wear, split_chance=0.4, length=length * 0.6)
    worn = Wear(worn.bow, worn.twist, worn.cup, 0.0022, rng.randint(1, 3), worn.split, "GreyWoodDark")
    board(mesh, (0.0, 0.0, 0.0), (length, thickness, width), 0, (1, -1), slot, rng, worn)
    move_since(mesh, first, Matrix.Translation((start + end) / 2) @ frame)


def standing_sheet(mesh, size, place, material, seed, damage=Damage(), corrugation=CORRUGATED, thickness=0.004):
    """A sheet of `size` (width, height) on edge, ridges upright; `place` = (x, y, z of its foot, yaw, lean)."""
    x, y, foot, yaw, lean = place
    matrix = at(x, y, foot, rz=yaw) @ at(rx=90.0 - lean) @ Matrix.Translation((0.0, size[1] / 2, 0.0))
    bent_sheet(mesh, size, material, seed, corrugation, damage, thickness, matrix)


def heap(mesh, centre, radii, height, slot, seed, lumpy=0.35):
    """A low ragged heap of loose stuff (sand, ash, spoil) with its rim on the ground."""
    rng = seeded(seed)
    offset = Vector((rng.uniform(0, 30), rng.uniform(0, 30), 0.0))

    def point(ring, segment):
        angle = math.tau * segment / HEAP_SEGMENTS
        out = ring / HEAP_RINGS
        ragged = 1.0 + lumpy * noise.noise(Vector((math.cos(angle) * 2.0, math.sin(angle) * 2.0, 0.0)) + offset)
        x, y = math.cos(angle) * radii[0] * out * ragged, math.sin(angle) * radii[1] * out * ragged
        rise = height * max(0.0, 1.0 - out ** 1.6) * (1.0 + lumpy * 2.0 * noise.noise(
            Vector((x * 14.0, y * 14.0, 0.0)) + offset))
        return Vector(centre) + Vector((x, y, rise))

    top = mesh.bm.verts.new(point(0, 0))
    rings = [[mesh.bm.verts.new(point(r, s)) for s in range(HEAP_SEGMENTS)] for r in range(1, HEAP_RINGS + 1)]
    for s in range(HEAP_SEGMENTS):
        n = (s + 1) % HEAP_SEGMENTS
        _earth_face(mesh, (top, rings[0][s], rings[0][n]), slot)
        for low, high in zip(rings, rings[1:]):
            _earth_face(mesh, (low[s], high[s], high[n], low[n]), slot)


def _earth_face(mesh, verts, slot):
    paint_face(mesh, verts, slot, [(v.co.x, v.co.y) for v in verts])


def scan_at(mesh, name, entry, matrix):
    """Adds an aged scan (see kit.aged_scan.add_scan) moved by `matrix`; returns its (low, high) there."""
    start = vert_count(mesh)
    add_scan(mesh, name, entry)
    move_since(mesh, start, matrix)
    return bounds_since(mesh, start)


def thinned(mesh, triangles):
    """A copy of the mesh decimated to about `triangles`; the given mesh is used up."""
    data = bpy.data.meshes.new("dense")
    mesh.bm.to_mesh(data)
    mesh.bm.free()
    obj = bpy.data.objects.new("dense", data)
    bpy.context.collection.objects.link(obj)
    modifier = obj.modifiers.new("thin", "DECIMATE")
    modifier.ratio = min(1.0, triangles / triangle_count(obj))
    thin = new_mesh()
    thin.bm.free()
    thin.bm = bmesh.new()
    thin.bm.from_object(obj, bpy.context.evaluated_depsgraph_get())
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)
    return thin
