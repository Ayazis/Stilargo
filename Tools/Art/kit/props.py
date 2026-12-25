"""Geometry for room props on canal_kit's mesh: placed boards and boxes, swept tubes, turned profiles, rounded
sheet-metal boxes with openings and dents, warped and split planks, and torn solid cloth.

Every face made here carries UVs in metres (U across the grain, V along it), because Unity maps the prop slots through
UVs. Conventions (Blender space, metres): Z up, the front faces -Y."""
import math
from contextlib import contextmanager

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX, UV_LAYER, Mesh, add_material_slots
from kit.furniture import chamfer_box

UV_DONE = "uv_done"
SHARP_ANGLE = math.radians(38)
DEGENERATE_AREA = 1e-8  # as kit.mesh_audit: what Unity drops on import
DEGENERATE_EDGE = 1e-5
SMOOTHING_PASSES = 4
ROUND_STEPS = 4  # grid lines across the rounded zone of a sheet-metal box


def at(x=0.0, y=0.0, z=0.0, rx=0.0, ry=0.0, rz=0.0):
    """A placement: turned about X, then Y, then Z (degrees), then moved."""
    turn = Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(ry), 4, "Y")
    return Matrix.Translation((x, y, z)) @ turn @ Matrix.Rotation(math.radians(rx), 4, "X")


def about(point, rx=0.0, ry=0.0, rz=0.0):
    """A turn around `point`."""
    pivot = Vector(point)
    return Matrix.Translation(pivot) @ at(rx=rx, ry=ry, rz=rz) @ Matrix.Translation(-pivot)


def _layers(bm):
    uv = bm.loops.layers.uv.get(UV_LAYER) or bm.loops.layers.uv.new(UV_LAYER)
    done = bm.faces.layers.int.get(UV_DONE) or bm.faces.layers.int.new(UV_DONE)
    return uv, done


def new_mesh():
    """A mesh whose UV layers exist from the start: adding a layer later would invalidate held verts and faces."""
    mesh = Mesh()
    _layers(mesh.bm)
    return mesh


@contextmanager
def placed(mesh, matrix=None):
    """Whatever is built inside, around the origin, gets box-projected UVs in its own frame and is then moved by
    `matrix`, so a turned or sagging part keeps its grain."""
    bm = mesh.bm
    _layers(bm)
    # By count, not by identity: an operator that adds a data layer renews every Python handle.
    face_count, vert_count = len(bm.faces), len(bm.verts)
    yield
    bm.faces.ensure_lookup_table()
    bm.verts.ensure_lookup_table()
    faces = bm.faces[face_count:]
    verts = bm.verts[vert_count:]
    _box_uvs(bm, faces, verts)
    if matrix is not None:
        bmesh.ops.transform(bm, matrix=matrix, verts=verts)


def _box_uvs(bm, faces, verts):
    """V runs along the part's longest side wherever a face allows it."""
    if not faces:
        return
    uv, done = _layers(bm)
    extent = [max(v.co[a] for v in verts) - min(v.co[a] for v in verts) for a in range(3)]
    by_length = sorted(range(3), key=lambda a: -extent[a])
    for face in faces:
        if face[done]:
            continue
        face.normal_update()
        normal_axis = max(range(3), key=lambda a: abs(face.normal[a]))
        along, across = [a for a in by_length if a != normal_axis]
        for loop in face.loops:
            loop[uv].uv = (loop.vert.co[across], loop.vert.co[along])
        face[done] = 1


def move_since(mesh, start, matrix):
    """Moves every vert made after the first `start` ones: a whole assembly, already mapped."""
    mesh.bm.verts.ensure_lookup_table()
    for vert in mesh.bm.verts[start:]:
        vert.co = matrix @ vert.co


def paint_face(mesh, verts, material, uvs=None):
    """One face, optionally with its UVs already decided."""
    uv, done = _layers(mesh.bm)
    face = mesh.bm.faces.new(verts)
    face.material_index = MATERIAL_INDEX[material]
    if uvs is not None:
        for loop, value in zip(face.loops, uvs):
            loop[uv].uv = value
        face[done] = 1
    return face


def box(mesh, size, material, matrix, chamfer=0.006):
    with placed(mesh, matrix):
        chamfer_box(mesh, (0, 0, 0), size, material, chamfer)


def slab(mesh, low, high, material, chamfer=0.006):
    """A chamfered box between two opposite corners."""
    low, high = Vector(low), Vector(high)
    box(mesh, high - low, material, Matrix.Translation((low + high) / 2), chamfer)


def fillet(points, radius, steps=6, closed=False):
    """A polyline with its corners rounded to `radius`."""
    points = [Vector(p) for p in points]
    count = len(points)
    result = []
    for i, corner in enumerate(points):
        if not closed and i in (0, count - 1):
            result.append(corner)
            continue
        before, after = points[i - 1], points[(i + 1) % count]
        reach_in = min(radius, (before - corner).length * 0.45)
        reach_out = min(radius, (after - corner).length * 0.45)
        start = corner + (before - corner).normalized() * reach_in
        end = corner + (after - corner).normalized() * reach_out
        for k in range(steps + 1):
            t = k / steps
            result.append(start.lerp(corner, t).lerp(corner.lerp(end, t), t))
    return result


def _frames(points, closed):
    """A rotation-minimising (tangent, side, up) frame per path point."""
    count = len(points)
    tangents = []
    for i in range(count):
        ahead = points[(i + 1) % count] if closed or i < count - 1 else points[i]
        behind = points[i - 1] if closed or i > 0 else points[i]
        tangents.append((ahead - behind).normalized())
    side = tangents[0].orthogonal().normalized()
    frames = []
    for tangent in tangents:
        side = (side - tangent * side.dot(tangent)).normalized()
        frames.append((tangent, side, tangent.cross(side)))
    return frames


def tube(mesh, points, radius, material, sides=12, closed=False):
    """A round bar swept along `points`; `radius` is metres or a function of the share of the path's length."""
    points = [Vector(p) for p in points]
    steps = [(b - a).length for a, b in zip(points, points[1:])]
    if closed:
        steps.append((points[0] - points[-1]).length)
    lengths = [0.0]
    for step in steps:
        lengths.append(lengths[-1] + step)
    total = max(lengths[-1], 1e-6)
    radius_at = radius if callable(radius) else (lambda _: radius)
    rings = []
    for point, (_, side, up), length in zip(points, _frames(points, closed), lengths):
        r = radius_at(length / total)
        rings.append([mesh.bm.verts.new(point + (side * math.cos(a) + up * math.sin(a)) * r)
                      for a in (math.tau * k / sides for k in range(sides))])
    around = math.tau * radius_at(0.5)
    ends = rings[1:] + rings[:1] if closed else rings[1:]
    for i, (low, high) in enumerate(zip(rings, ends)):
        for k in range(sides):
            n = (k + 1) % sides
            u0, u1 = around * k / sides, around * (k + 1) / sides
            paint_face(mesh, (low[k], low[n], high[n], high[k]), material,
                       ((u0, lengths[i]), (u1, lengths[i]), (u1, lengths[i + 1]), (u0, lengths[i + 1])))
    if not closed:
        for ring in (rings[0][::-1], rings[-1]):
            paint_face(mesh, ring, material, [(v.co.x, v.co.y + v.co.z) for v in ring])


def rod(mesh, start, end, radius, material, sides=10):
    tube(mesh, [start, end], radius, material, sides)


def lathe(mesh, profile, material, matrix=None, sides=40):
    """A closed solid turned about Z from (radius, height) pairs, bottom centre first."""
    rings = []
    for r, z in profile:
        if r == 0.0:
            rings.append([mesh.bm.verts.new((0.0, 0.0, z))] * sides)
            continue
        rings.append([mesh.bm.verts.new((r * math.cos(a), r * math.sin(a), z))
                      for a in (math.tau * k / sides for k in range(sides))])
    around = math.tau * max(r for r, _ in profile)
    length = 0.0
    for (low, a), (high, b) in zip(zip(rings, profile), zip(rings[1:], profile[1:])):
        step = math.hypot(b[0] - a[0], b[1] - a[1])
        for k in range(sides):
            n = (k + 1) % sides
            u0, u1 = around * k / sides, around * (k + 1) / sides
            corners = {low[k]: (u0, length), low[n]: (u1, length)}
            corners.setdefault(high[n], (u1, length + step))
            corners.setdefault(high[k], (u0, length + step))
            if len(corners) > 2:
                paint_face(mesh, list(corners), material, list(corners.values()))
        length += step
    for ring, (r, _) in ((rings[0][::-1], profile[0]), (rings[-1], profile[-1])):
        if r > 0.0:
            paint_face(mesh, ring, material, [(v.co.x, v.co.y) for v in ring])
    if matrix is not None:
        bmesh.ops.transform(mesh.bm, matrix=matrix, verts=list({v for ring in rings for v in ring}))


def helix(base, radius, height, turns, steps_per_turn=14):
    """The centre line of a coil spring standing on `base`."""
    count = int(turns * steps_per_turn)
    return [Vector(base) + Vector((radius * math.cos(math.tau * turns * i / count),
                                   radius * math.sin(math.tau * turns * i / count), height * i / count))
            for i in range(count + 1)]


def rounded_box(mesh, size, radius, material, matrix=None, cuts=((), (), ()), keep=None, cell=0.03):
    """A sheet-metal box with rounded edges as a dense grid, so it takes dents. `cuts` adds grid lines per axis (in box
    coordinates) and `keep(axis, sign, centre)` drops cells, which together cut exact openings."""
    half = Vector(size) / 2
    lines = [_grid_lines(half[a], radius, cell, cuts[a]) for a in range(3)]
    verts = {}

    def vert(point):
        key = tuple(round(c, 5) for c in point)
        if key not in verts:
            inner = Vector([max(-half[a] + radius, min(half[a] - radius, point[a])) for a in range(3)])
            verts[key] = mesh.bm.verts.new(inner + (Vector(point) - inner).normalized() * radius)
        return verts[key]

    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        for sign in (-1, 1):
            for u0, u1 in zip(lines[u], lines[u][1:]):
                for v0, v1 in zip(lines[v], lines[v][1:]):
                    centre = [0.0, 0.0, 0.0]
                    centre[axis], centre[u], centre[v] = sign * half[axis], (u0 + u1) / 2, (v0 + v1) / 2
                    if keep is not None and not keep(axis, sign, Vector(centre)):
                        continue
                    corners = []
                    for a, b in ((u0, v0), (u1, v0), (u1, v1), (u0, v1)):
                        point = [0.0, 0.0, 0.0]
                        point[axis], point[u], point[v] = sign * half[axis], a, b
                        corners.append((vert(point), (a, b) if v == 2 else (b, a)))
                    if sign < 0:
                        corners.reverse()
                    paint_face(mesh, [c[0] for c in corners], material, [c[1] for c in corners])
    built = list(verts.values())
    if matrix is not None:
        bmesh.ops.transform(mesh.bm, matrix=matrix, verts=built)
    return built


def _grid_lines(half, radius, cell, cuts):
    flat = half - radius
    count = max(1, int(2 * flat / cell))
    lines = [-flat + 2 * flat * i / count for i in range(count + 1)]
    for i in range(1, ROUND_STEPS + 1):
        lines += [flat + radius * i / ROUND_STEPS, -flat - radius * i / ROUND_STEPS]
    lines = [line for line in lines if all(abs(line - cut) > 0.008 for cut in cuts) or abs(abs(line) - half) < 1e-6]
    return sorted(set(round(line, 5) for line in (*lines, *cuts)))


def dent(verts, centre, radius, push):
    """Moves the verts within `radius` of `centre` by up to `push`, smoothly."""
    centre, push = Vector(centre), Vector(push)
    for vert in verts:
        share = 1.0 - (vert.co - centre).length / radius
        if share > 0.0:
            vert.co += push * share * share * (3.0 - 2.0 * share)


def rounded_rect(width, depth, corner, z, centre=(0.0, 0.0), steps=5):
    """A ring of points round a rectangle with rounded corners, counter-clockwise seen from above."""
    ring = []
    for quadrant, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for k in range(steps + 1):
            angle = math.pi / 2 * (quadrant + k / steps)
            ring.append(Vector((centre[0] + sx * (width / 2 - corner) + corner * math.cos(angle),
                                centre[1] + sy * (depth / 2 - corner) + corner * math.sin(angle), z)))
    return ring


def plank(mesh, size, material, matrix, rng, warp=0.0, splinter=0.0, chamfer=0.004):
    """A board along local X of size (length, width, thickness): bowed by `warp` metres, its ends split into teeth up
    to `splinter` metres long."""
    length, width, thick = size
    w, t, c = width / 2, thick / 2, min(chamfer, thick * 0.3)
    across = [-w + c, -w * 0.5, -w * 0.15, w * 0.2, w * 0.55, w - c]
    section = [(y, -t) for y in across] + [(w, -t + c), (w, t - c)] + [(y, t) for y in reversed(across)]
    section += [(-w, t - c), (-w, -t + c)]
    teeth = [{y: rng.uniform(0.0, splinter) for y in (*across, w, -w)} for _ in range(2)]
    count = max(3, int(length / 0.13))
    splinter = min(splinter, 0.8 * length / count)
    for end in teeth:
        for y in end:
            end[y] = min(end[y], splinter)
    bow, twist, sweep = rng.uniform(0.5, 1.0) * warp, rng.uniform(-1.0, 1.0) * warp, rng.uniform(-0.4, 0.4) * warp
    rings, stations = [], []
    for i in range(count + 1):
        share = i / count
        belly = 4 * share * (1 - share)
        ring = []
        for y, z in section:
            x = -length / 2 + length * share
            if i == 0:
                x += teeth[0][y]
            if i == count:
                x -= teeth[1][y]
            lift = bow * belly + twist * (share - 0.5) * y / max(w, 1e-4)
            ring.append(mesh.bm.verts.new((x, y + sweep * belly, z + lift)))
        rings.append(ring)
        stations.append(-length / 2 + length * share)
    girth = [0.0]
    for (y0, z0), (y1, z1) in zip(section, section[1:] + section[:1]):
        girth.append(girth[-1] + math.hypot(y1 - y0, z1 - z0))
    offset = Vector((rng.uniform(0, 1.5), rng.uniform(0, 1.5)))
    points = len(section)
    for i, (low, high) in enumerate(zip(rings, rings[1:])):
        for k in range(points):
            n = (k + 1) % points
            u0, u1 = offset.x + girth[k], offset.x + girth[k + 1]
            v0, v1 = offset.y + stations[i], offset.y + stations[i + 1]
            paint_face(mesh, (low[k], high[k], high[n], low[n]), material, ((u0, v0), (u0, v1), (u1, v1), (u1, v0)))
    verts = [v for ring in rings for v in ring]
    for ring, inward in ((rings[0], 1.0), (rings[-1][::-1], -1.0)):
        heart = sum((v.co for v in ring), Vector()) / len(ring)
        heart.x = (max if inward > 0 else min)(v.co.x for v in ring)
        core = mesh.bm.verts.new(heart)
        verts.append(core)
        for a, b in zip(ring, ring[1:] + ring[:1]):
            paint_face(mesh, (a, b, core), material, [(v.co.y, v.co.z) for v in (a, b, core)])
    if matrix is not None:
        bmesh.ops.transform(mesh.bm, matrix=matrix, verts=verts)
    return verts


def sheet(mesh, cells, point, keep, thickness, material, metres, stray=0.45):
    """A torn piece of thick cloth: `point(u, v)` places its top, `keep(u, v)` decides which cells survive, and `metres`
    is its (width, length) for the UVs; `stray` is how far the grid points stray, as a share of a cell."""
    cols, rows = cells
    top, bottom = {}, {}

    def corner(i, j):
        if (i, j) not in top:
            u, v = i / cols, j / rows
            position = Vector(point(u, v))
            du = Vector(point(min(1, u + 0.02), v)) - Vector(point(max(0, u - 0.02), v))
            dv = Vector(point(u, min(1, v + 0.02))) - Vector(point(u, max(0, v - 0.02)))
            normal = du.cross(dv).normalized()
            jag = noise.noise_vector(position * 61.0) * min(metres[0] / cols, metres[1] / rows) * stray
            top[i, j] = mesh.bm.verts.new(position + jag)
            bottom[i, j] = mesh.bm.verts.new(position + jag - normal * thickness)
        return top[i, j], bottom[i, j]

    kept = {(i, j) for i in range(cols) for j in range(rows) if keep((i + 0.5) / cols, (j + 0.5) / rows)}
    uv_of = lambda i, j: (metres[0] * i / cols, metres[1] * j / rows)
    rim = {}
    for i, j in kept:
        quad = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
        for edge, neighbour in enumerate(((i, j - 1), (i + 1, j), (i, j + 1), (i - 1, j))):
            if neighbour not in kept:
                a, b = quad[edge], quad[(edge + 1) % 4]
                rim.setdefault(a, []).append(b)
                rim.setdefault(b, []).append(a)
        for at_corner in quad:
            corner(*at_corner)
    _smooth_rim(rim, top, bottom)
    for i, j in kept:
        quad = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
        uvs = [uv_of(*q) for q in quad]
        paint_face(mesh, [corner(*q)[0] for q in quad], material, uvs)
        paint_face(mesh, [corner(*q)[1] for q in quad[::-1]], material, uvs[::-1])
        neighbours = ((i, j - 1), (i + 1, j), (i, j + 1), (i - 1, j))
        for edge, neighbour in enumerate(neighbours):
            if neighbour in kept:
                continue
            a, b = quad[edge], quad[(edge + 1) % 4]
            (top_a, low_a), (top_b, low_b) = corner(*a), corner(*b)
            (ua, va), (ub, vb) = uv_of(*a), uv_of(*b)
            paint_face(mesh, (top_b, top_a, low_a, low_b), material,
                       ((ub, vb), (ua, va), (ua + thickness, va), (ub + thickness, vb)))


def _smooth_rim(rim, top, bottom):
    """Rounds off the stair steps a torn edge gets from the grid, moving both faces of the cloth alike."""
    for _ in range(SMOOTHING_PASSES):
        moves = {key: (sum((top[n].co for n in around), Vector()) / len(around) - top[key].co) * 0.5
                 for key, around in rim.items()}
        for key, move in moves.items():
            top[key].co += move
            bottom[key].co += move


def lump(mesh, centre, size, material, rng, roughness=0.35):
    """A ragged clod of stuffing, ash or rubble."""
    ball = bmesh.new()
    bmesh.ops.create_icosphere(ball, subdivisions=3, radius=1.0)
    ball.verts.index_update()
    seed = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50)))
    with placed(mesh, at(*centre, rz=rng.uniform(0, 180))):
        verts = []
        for vert in ball.verts:
            swell = 1.0 + roughness * 2.0 * noise.noise(vert.co * 2.3 + seed)
            verts.append(mesh.bm.verts.new([vert.co[a] * size[a] / 2 * swell for a in range(3)]))
        for face in ball.faces:
            paint_face(mesh, [verts[v.index] for v in face.verts], material)
    ball.free()


def to_model(mesh, name):
    """to_grounded_model, resting on the floor: a prop that was tilted or settled stands on it again."""
    obj = to_grounded_model(mesh, name)
    obj.data.transform(Matrix.Translation((0.0, 0.0, -min(vertex.co.z for vertex in obj.data.vertices))))
    return obj


def to_grounded_model(mesh, name):
    """The finished prop as one object at the world origin, smooth with creased edges, holding only its own slots."""
    data = bpy.data.meshes.new(name)
    bmesh.ops.dissolve_degenerate(mesh.bm, dist=DEGENERATE_EDGE, edges=list(mesh.bm.edges))
    flat = [face for face in mesh.bm.faces if face.calc_area() < DEGENERATE_AREA]
    bmesh.ops.delete(mesh.bm, geom=flat, context="FACES")
    mesh.bm.faces.layers.int.remove(mesh.bm.faces.layers.int[UV_DONE])
    mesh.bm.to_mesh(data)
    mesh.bm.free()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    used = [polygon.material_index for polygon in data.polygons]
    add_material_slots(obj)
    data.polygons.foreach_set("material_index", used)
    _drop_unused_slots(data)
    data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
    data.set_sharp_from_angle(angle=SHARP_ANGLE)
    return obj


def _drop_unused_slots(data):
    used = sorted({polygon.material_index for polygon in data.polygons})
    materials = [data.materials[index] for index in used]
    indices = [used.index(polygon.material_index) for polygon in data.polygons]
    data.materials.clear()
    for material in materials:
        data.materials.append(material)
    data.polygons.foreach_set("material_index", indices)
