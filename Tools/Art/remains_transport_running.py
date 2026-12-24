"""Wheels, axles, springs and frame members of the heavy vehicles and trailers."""
import math

from mathutils import Matrix, Vector, noise

from kit.props import at, lathe, new_mesh, paint_face, tube
from remains_street_moves import merge

RUST = "RustedMetal"
RUBBER = "PerishedRubber"
RIM_SHARE = 0.62  # of the tyre radius
TYRE_SIDES = 30
FLAT_SHARE = 0.76  # of the radius under the axle: where a dead tyre spreads on the ground


def strip(mesh, points, width, height, material=RUST, up=(0.0, 0.0, 1.0)):
    """A flat bar of rectangular section swept along `points`."""
    points = [Vector(p) for p in points]
    rings, lengths = [], [0.0]
    for k, point in enumerate(points):
        ahead = points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]
        tangent = ahead.normalized()
        side = tangent.cross(Vector(up))
        if side.length < 1e-4:
            side = tangent.cross(Vector((1.0, 0.0, 0.0)))
        side.normalize()
        rise = side.cross(tangent).normalized()
        rings.append([mesh.bm.verts.new(point + side * a * width / 2 + rise * b * height / 2)
                      for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for a, b in zip(points, points[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    for i, (low, high) in enumerate(zip(rings, rings[1:])):
        for k in range(4):
            n = (k + 1) % 4
            across = width if k % 2 == 0 else height
            paint_face(mesh, (low[k], low[n], high[n], high[k]), material,
                       ((0, lengths[i]), (across, lengths[i]), (across, lengths[i + 1]), (0, lengths[i + 1])))
    for ring in (rings[0][::-1], rings[-1]):
        paint_face(mesh, ring, material, ((0, 0), (width, 0), (width, height), (0, height)))


def tyre(mesh, radius, width, seed, torn=0.3, foot=FLAT_SHARE):
    """A perished tyre about the X axis round the origin: wedges rotted out, the foot spread flat."""
    inner = radius * RIM_SHARE
    section = ((inner, -0.40), (radius * 0.84, -0.52), (radius * 0.97, -0.44), (radius, -0.22), (radius * 0.965, -0.08),
               (radius, 0.06), (radius, 0.30), (radius * 0.95, 0.47), (radius * 0.82, 0.51), (inner, 0.40),
               (inner + 0.05, 0.22), (radius * 0.86, 0.0), (inner + 0.05, -0.22))
    present = [noise.noise(Vector((seed * 3.7, k * 0.33, 0.0))) + 0.5 > torn for k in range(TYRE_SIDES)]
    floor = -radius * foot

    def vert(k, r, x):
        angle = math.tau * k / TYRE_SIDES
        # Slack, crumbled rubber: the tread has slumped towards the rim by a different amount all round.
        slump = min(1.0, max(0.45, 0.8 + noise.noise(Vector((seed, k * 0.23, x * 0.6))) * 0.7))
        r = inner + (r - inner) * slump + noise.noise(Vector((k * 1.9, x * 7.0, seed))) * radius * 0.05
        x *= 0.92 + noise.noise(Vector((x * 2.0, k * 0.35, seed + 9.0))) * 0.25
        point = Vector((x * width, r * math.cos(angle), r * math.sin(angle)))
        if point.z < floor:
            spread = (floor - point.z) / radius
            point = Vector((point.x * (1.0 + spread * 1.4), point.y * (1.0 + spread * 0.9),
                            floor - (floor - point.z) * 0.12))
        return point

    rings = {}

    def ring(k):
        k %= TYRE_SIDES
        if k not in rings:
            rings[k] = [mesh.bm.verts.new(vert(k, r, x)) for r, x in section]
        return rings[k]

    count = len(section)
    for k in range(TYRE_SIDES):
        if not present[k]:
            continue
        low, high = ring(k), ring(k + 1)
        for s in range(count):
            n = (s + 1) % count
            u0, u1 = math.tau * radius * k / TYRE_SIDES, math.tau * radius * (k + 1) / TYRE_SIDES
            paint_face(mesh, (low[s], high[s], high[n], low[n]), RUBBER,
                       ((u0, s * 0.07), (u1, s * 0.07), (u1, s * 0.07 + 0.07), (u0, s * 0.07 + 0.07)))
        for end, neighbour, flip in ((k, k - 1, False), (k + 1, k + 1, True)):
            if not present[neighbour % TYRE_SIDES]:
                face = ring(end) if flip else ring(end)[::-1]
                paint_face(mesh, face, RUBBER, [(v.co.y, v.co.z) for v in face])


def disc_rim(mesh, radius, width, matrix, side):
    """A pressed steel wheel about X, dished towards `side` (+1 is +X), with its holes and nuts."""
    r, half = radius * RIM_SHARE, width * 0.42
    profile = ((0.0, -0.02), (r * 0.8, -0.03), (r * 0.92, -half), (r + 0.015, -half), (r, -half + 0.03), (r, half - 0.03),
               (r + 0.02, half), (r * 0.9, half), (r * 0.82, 0.04), (r * 0.62, 0.015), (r * 0.46, 0.06),
               (r * 0.24, 0.07), (r * 0.2, 0.14), (0.0, 0.15))
    turn = matrix @ at(ry=90.0 * side)
    lathe(mesh, profile, RUST, turn, sides=24)
    for k in range(6):
        angle = math.tau * k / 6
        hole = turn @ at(r * 0.63 * math.cos(angle), r * 0.63 * math.sin(angle), 0.018)
        lathe(mesh, ((0.0, 0.0), (r * 0.12, 0.0), (r * 0.1, 0.01), (0.0, 0.012)), RUBBER, hole, sides=8)
        stud = turn @ at(r * 0.33 * math.cos(angle + 0.5), r * 0.33 * math.sin(angle + 0.5), 0.065)
        lathe(mesh, ((0.0, 0.0), (0.018, 0.0), (0.016, 0.03), (0.0, 0.035)), RUST, stud, sides=6)


def wheel(mesh, centre, radius, width, side, seed, torn=0.3, dual=False):
    """A wheel on the `side` of the vehicle; `torn` >= 1 leaves only the rim."""
    offsets = (0.0, -(width + 0.03) * side) if dual else (0.0,)
    for k, offset in enumerate(offsets):
        place = Matrix.Translation(Vector(centre) + Vector((offset, 0.0, 0.0)))
        disc_rim(mesh, radius, width, place, side)
        if torn < 1.0:
            rubber = new_mesh()
            tyre(rubber, radius, width, seed + k * 5.0, torn)
            merge(mesh, rubber, place)


def axle(mesh, y, height, half_track, thickness=0.06, differential=False):
    tube(mesh, [(-half_track, y, height), (half_track, y, height)], thickness, RUST, sides=10)
    if differential:
        swelling = ((0.0, -0.2), (0.11, -0.17), (0.2, -0.07), (0.21, 0.05), (0.14, 0.15), (0.0, 0.19))
        lathe(mesh, swelling, RUST, at(0.0, y, height, rx=90), sides=18)


def leaf_spring(mesh, x, y, axle_height, length=1.1, leaves=5):
    """Stacked arched leaves under the frame, shorter towards the axle."""
    for leaf in range(leaves):
        half = length / 2 * (1.0 - leaf * 0.15)
        path = [(x, y + half * s, axle_height + 0.09 + leaf * 0.019 + 0.11 * s * s * (half / (length / 2)) ** 2)
                for s in (-1.0, -0.66, -0.33, 0.0, 0.33, 0.66, 1.0)]
        strip(mesh, path, 0.08, 0.015)
    for end in (-1, 1):
        strip(mesh, [(x, y + end * length / 2, axle_height + 0.16), (x, y + end * length / 2, axle_height + 0.34)],
              0.07, 0.04)
