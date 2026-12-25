"""Smooth moulded and cast shapes: skins stretched over rings of points, and discs placed any way round."""
import math

from mathutils import Matrix, Vector

from kit.props import lathe, paint_face


def oval(width, depth, z, centre=(0.0, 0.0), power=2.0, count=32):
    """A level ring between an ellipse (power 2) and a rectangle (higher), counter-clockwise seen from above."""
    ring = []
    for k in range(count):
        angle = math.tau * k / count
        c, s = math.cos(angle), math.sin(angle)
        x = math.copysign(abs(c) ** (2.0 / power), c) * width / 2
        y = math.copysign(abs(s) ** (2.0 / power), s) * depth / 2
        ring.append(Vector((centre[0] + x, centre[1] + y, z)))
    return ring


def skin(mesh, rings, material, matrix=None, caps=(True, True)):
    """Faces between consecutive rings of equal length, their UVs in metres round and along the shape."""
    matrix = matrix or Matrix.Identity(4)
    verts = [[mesh.bm.verts.new(matrix @ point) for point in ring] for ring in rings]
    count = len(rings[0])
    around = [0.0]
    for k in range(count):
        around.append(around[-1] + (rings[len(rings) // 2][(k + 1) % count] - rings[len(rings) // 2][k]).length)
    along = 0.0
    for row in range(len(rings) - 1):
        step = max((rings[row + 1][k] - rings[row][k]).length for k in range(count))
        for k in range(count):
            n = (k + 1) % count
            corners = (verts[row][k], verts[row][n], verts[row + 1][n], verts[row + 1][k])
            paint_face(mesh, corners, material, ((around[k], along), (around[k + 1], along),
                                                 (around[k + 1], along + step), (around[k], along + step)))
        along += step
    for ring, wanted in ((list(reversed(verts[0])), caps[0]), (verts[-1], caps[1])):
        if wanted:
            paint_face(mesh, ring, material, [(v.co.x, v.co.y + v.co.z) for v in ring])


def facing(centre, direction):
    """A placement whose local Z points along `direction`."""
    turn = Vector((0.0, 0.0, 1.0)).rotation_difference(Vector(direction).normalized())
    return Matrix.Translation(centre) @ turn.to_matrix().to_4x4()


def disc(mesh, centre, direction, radius, height, material, sides=24):
    """A low round slab with a softened rim, sitting on `centre` and rising towards `direction`."""
    lathe(mesh, [(0.0, 0.0), (radius * 0.97, 0.0), (radius, height * 0.4), (radius * 0.93, height), (0.0, height)],
          material, facing(centre, direction), sides)


def ring_path(centre, direction, radius, count=24):
    """Points round a circle whose axis is `direction`, for a closed tube."""
    place = facing(centre, direction)
    return [place @ Vector((math.cos(math.tau * k / count) * radius, math.sin(math.tau * k / count) * radius, 0.0))
            for k in range(count)]
