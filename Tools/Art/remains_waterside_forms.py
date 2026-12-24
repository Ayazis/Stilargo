"""Ironwork the waterside props share: flat bars, rings, chain, spoked wheels, gears, extruded plate, rivets."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit import stone_ruin, turf
from kit.props import at, lathe, paint_face, tube

RUST = "RustedMetal"
DARK = "CastIron"
PALE = "RustedPaint"
LINK_STEPS = 8
TEETH_POINTS = ((0.0, 0.0), (0.22, 1.0), (0.5, 1.0), (0.72, 0.0))  # (share of one tooth's arc, share of its height)


def _share(value, share):
    return value(share) if callable(value) else value


def strip(mesh, points, width, thickness, slot, normal=(0.0, 0.0, 1.0), closed=False):
    """A flat or square bar along `points`; `thickness` is measured towards `normal`, `width` across it. Both are
    metres or a function of the share of the path."""
    points = [Vector(p) for p in points]
    path = points + points[:1] if closed else points
    lengths = [0.0]
    for a, b in zip(path, path[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    total = max(lengths[-1], 1e-6)
    rings = []
    for index, point in enumerate(points):
        before = points[index - 1] if index or closed else point
        after = points[(index + 1) % len(points)] if index < len(points) - 1 or closed else point
        tangent = (after - before).normalized()
        flat = Vector(normal) - tangent * Vector(normal).dot(tangent)
        if flat.length < 1e-4:
            flat = tangent.orthogonal()
        flat.normalize()
        across = flat.cross(tangent)
        half_w = across * _share(width, lengths[index] / total) / 2
        half_t = flat * _share(thickness, lengths[index] / total) / 2
        rings.append([mesh.bm.verts.new(point + corner) for corner in
                      (half_w + half_t, -half_w + half_t, -half_w - half_t, half_w - half_t)])
    ends = rings[1:] + rings[:1] if closed else rings[1:]
    for i, (low, high) in enumerate(zip(rings, ends)):
        for k in range(4):
            n = (k + 1) % 4
            paint_face(mesh, (low[k], low[n], high[n], high[k]), slot,
                       ((k * 0.1, lengths[i]), (k * 0.1 + 0.1, lengths[i]), (k * 0.1 + 0.1, lengths[i + 1]),
                        (k * 0.1, lengths[i + 1])))
    if not closed:
        for ring in (rings[0][::-1], rings[-1]):
            paint_face(mesh, ring, slot, [(v.co.x, v.co.y + v.co.z) for v in ring])


def ring_points(centre, radius, count=24, u=(1.0, 0.0, 0.0), v=(0.0, 0.0, 1.0)):
    """A circle in the plane of `u` and `v`."""
    centre, u, v = Vector(centre), Vector(u), Vector(v)
    return [centre + (u * math.cos(a) + v * math.sin(a)) * radius for a in (math.tau * k / count for k in range(count))]


def bezier(a, b, c, d, steps=16):
    a, b, c, d = (Vector(p) for p in (a, b, c, d))
    return [a * (1 - t) ** 3 + b * 3 * t * (1 - t) ** 2 + c * 3 * t * t * (1 - t) + d * t ** 3
            for t in (k / steps for k in range(steps + 1))]


def resampled(points, step):
    """Points every `step` metres along a path."""
    points = [Vector(p) for p in points]
    result, carry = [points[0]], 0.0
    for a, b in zip(points, points[1:]):
        length = (b - a).length
        travelled = step - carry
        while travelled <= length:
            result.append(a.lerp(b, travelled / length))
            travelled += step
        carry = length - (travelled - step)
    return result


def chain(mesh, points, slot=RUST, link=0.09, wire=0.011):
    """Oval links along a path, every other one turned a quarter."""
    places = resampled(points, link * 0.72)
    for index, (a, b) in enumerate(zip(places, places[1:])):
        along = (b - a).normalized()
        side = along.cross(Vector((0.0, 0.0, 1.0)))
        side = side.normalized() if side.length > 1e-3 else Vector((1.0, 0.0, 0.0))
        if index % 2:
            side = along.cross(side).normalized()
        middle = (a + b) / 2
        oval = ring_points(middle, 1.0, LINK_STEPS, along, side)
        loop = [middle + (p - middle).project(along) * link / 2 + (p - middle).project(side) * link * 0.3
                for p in oval]
        tube(mesh, loop, wire, slot, sides=4, closed=True)


def extrude(mesh, outline, depth, slot, matrix=None):
    """A prism from an (x, z) outline drawn anticlockwise seen from -Y, `depth` metres along Y round y = 0."""
    matrix = matrix or Matrix()
    front = [mesh.bm.verts.new(matrix @ Vector((x, -depth / 2, z))) for x, z in outline]
    back = [mesh.bm.verts.new(matrix @ Vector((x, depth / 2, z))) for x, z in outline]
    paint_face(mesh, front, slot, list(outline))
    paint_face(mesh, back[::-1], slot, list(outline)[::-1])
    for i in range(len(outline)):
        n = (i + 1) % len(outline)
        paint_face(mesh, (front[n], front[i], back[i], back[n]), slot,
                   ((0.1, 0.0), (0.0, 0.0), (0.0, depth), (0.1, depth)))


def disc(mesh, centre, radius, depth, slot, sides=16, axis="Y"):
    """A short cylinder whose axis lies along `axis`."""
    turn = {"X": at(ry=90.0), "Y": at(rx=-90.0), "Z": Matrix()}[axis]
    profile = [(0.0, -depth / 2), (radius, -depth / 2), (radius, depth / 2), (0.0, depth / 2)]
    lathe(mesh, profile, slot, Matrix.Translation(centre) @ turn, sides)


def wheel(mesh, matrix, radius, spokes, slot=RUST, width=0.07, missing=(), hub=0.09, segments=32):
    """An iron wheel in the local XZ plane, its axle along Y; `missing` spokes are rusted away."""
    rim = [matrix @ p for p in ring_points((0, 0, 0), radius, segments)]
    axle = (matrix.to_3x3() @ Vector((0, 1, 0))).normalized()
    centre = matrix.translation
    for a, b in zip(rim, rim[1:] + rim[:1]):
        out = ((a + b) / 2 - centre).normalized()
        strip(mesh, [a, b], width, 0.022, slot, normal=out)
    for k in range(spokes):
        if k in missing:
            continue
        angle = math.tau * k / spokes
        way = Vector((math.cos(angle), 0.0, math.sin(angle)))
        strip(mesh, [matrix @ (way * hub * 0.6), matrix @ (way * radius)], width * 0.45, 0.018, slot,
              normal=axle.cross(matrix.to_3x3() @ way))
    lathe(mesh, [(0.0, -0.09), (hub * 0.7, -0.09), (hub, -0.04), (hub, 0.04), (hub * 0.7, 0.09), (0.0, 0.09)], DARK,
          matrix @ at(rx=-90.0), 12)


def gear(mesh, matrix, radius, teeth, width, slot=DARK, spokes=5, tooth=None):
    """A toothed wheel in the local XZ plane: ring, spokes and boss."""
    tooth = tooth or radius * 0.13
    outer = []
    for k in range(teeth):
        for share, rise in TEETH_POINTS:
            angle = math.tau * (k + share) / teeth
            r = radius - tooth + rise * tooth
            outer.append(Vector((math.cos(angle) * r, 0.0, math.sin(angle) * r)))
    inner_radius = radius - tooth * 2.3
    inner = [v.normalized() * inner_radius for v in outer]
    faces = [[mesh.bm.verts.new(matrix @ (p + Vector((0, side * width / 2, 0)))) for p in ring]
             for side in (-1, 1) for ring in (outer, inner)]
    front_out, front_in, back_out, back_in = faces
    for i in range(len(outer)):
        n = (i + 1) % len(outer)
        for quad in ((front_out[i], front_out[n], front_in[n], front_in[i]),
                     (back_out[n], back_out[i], back_in[i], back_in[n]),
                     (front_out[n], front_out[i], back_out[i], back_out[n]),
                     (front_in[i], front_in[n], back_in[n], back_in[i])):
            paint_face(mesh, quad, slot)
    for k in range(spokes):
        angle = math.tau * (k + 0.3) / spokes
        way = Vector((math.cos(angle), 0.0, math.sin(angle)))
        strip(mesh, [matrix @ (way * radius * 0.12), matrix @ (way * (inner_radius + 0.005))], radius * 0.14,
              width * 0.6, slot, normal=matrix.to_3x3() @ Vector((0, 1, 0)))
    lathe(mesh, [(0.0, -width * 0.8), (radius * 0.2, -width * 0.8), (radius * 0.2, width * 0.8), (0.0, width * 0.8)],
          slot, matrix @ at(rx=-90.0), 12)


def rivet(mesh, point, normal, slot=RUST, size=0.022):
    point, normal = Vector(point), Vector(normal).normalized()
    side = normal.orthogonal().normalized()
    other = normal.cross(side)
    base = [mesh.bm.verts.new(point + way * size) for way in (side, other, -side, -other)]
    top = mesh.bm.verts.new(point + normal * size * 0.6)
    for a, b in zip(base, base[1:] + base[:1]):
        paint_face(mesh, (a, b, top), slot)


def wobble(point, amount, cell, seed=0.0):
    """The point shoved about by smooth noise."""
    return Vector(point) + noise.noise_vector(Vector(point) / cell + Vector((seed, 1.7, 0.3))) * amount


def jittered(seed):
    return random.Random(f"waterside {seed}")


def tufts(mesh, spots, height=(0.1, 0.24)):
    """Grass tufts in one slot, so a prop's plants cost it a single material."""
    surface = turf.Surface(mesh)
    for x, y in spots:
        root = Vector((x, y, surface.height_at(x, y) - 0.02))
        tall = stone_ruin.rng.uniform(*height)
        for _ in range(stone_ruin.rng.randint(7, 11)):
            stone_ruin._blade(mesh, root, tall * stone_ruin.rng.uniform(0.6, 1.2), "Moss")
