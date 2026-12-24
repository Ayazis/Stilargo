"""Shared geometry of the debris package: closed solids, lofts, broken roof tiles, bricks, stones, timbers and the
height field that lets loose pieces rest on each other. Everything draws from kit.stone_ruin.rng, seeded per model."""
import functools
import math

import bmesh
from mathutils import Euler, Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX
from kit import loose_stone, stone_ruin as ruin
from kit.props import new_mesh

rng = ruin.rng
BRICK_LENGTH, BRICK_WIDTH, BRICK_HEIGHT = 0.22, 0.105, 0.065
BRICK_SLOTS = ("OldBrick", "OldBrick", "OldBrick", "OldBrickDark", "Terracotta")
# Two tones once the town's tile slots are merged into one: the clay, and the grimed brown of old fired clay.
TILE_SLOTS = ("TileDark", "TileDark", "TileDark", "TileDark", "OldBrick", "OldBrick", "OldBrickDark")
TILE_LENGTH, TILE_RADIUS, TILE_THICK = 0.38, 0.11, 0.017
TILE_HALF_ARC = math.radians(56)
TILE_COLUMNS = 4


def seeded(build):
    """A build function that returns a new mesh, the same one every run."""
    @functools.wraps(build)
    def run():
        rng.seed(build.__name__)
        mesh = new_mesh()
        build(mesh)
        return mesh
    return run


def pick(choices):
    return rng.choice(choices)


def spread(amount):
    return rng.uniform(-amount, amount)


def place(position=(0.0, 0.0, 0.0), turn=(0.0, 0.0, 0.0)):
    """Position in metres, turn about x, y, z in degrees."""
    return Matrix.Translation(position) @ Euler([math.radians(a) for a in turn]).to_matrix().to_4x4()


def solid(mesh, points, faces, slot, matrix=None):
    """A consistently wound solid from points and index tuples; its normals are turned outwards."""
    verts = [mesh.bm.verts.new(matrix @ Vector(p) if matrix is not None else Vector(p)) for p in points]
    made = []
    for indices in faces:
        face = mesh.bm.faces.new([verts[i] for i in indices])
        face.material_index = MATERIAL_INDEX[slot]
        made.append(face)
    bmesh.ops.recalc_face_normals(mesh.bm, faces=made)
    return made


def loft(mesh, rings, slot, matrix=None, caps=True):
    """A skin over successive rings of equally many points; `caps` closes both ends with a fan."""
    count = len(rings[0])
    points = [Vector(p) for ring in rings for p in ring]
    faces = []
    for r in range(len(rings) - 1):
        a, b = r * count, (r + 1) * count
        faces += [(a + k, a + (k + 1) % count, b + (k + 1) % count, b + k) for k in range(count)]
    if caps:
        for r in (0, len(rings) - 1):
            points.append(sum((Vector(p) for p in rings[r]), Vector()) / count)
            middle = len(points) - 1
            faces += [(r * count + k, r * count + (k + 1) % count, middle) for k in range(count)]
    return solid(mesh, points, faces, slot, matrix)


def tile(mesh, matrix, slot=None, broken=0.0, columns=TILE_COLUMNS, length=TILE_LENGTH):
    """One curved clay tile lying along x, arched upwards; `broken` is the share of its length lost, jaggedly."""
    slot = slot or pick(TILE_SLOTS)
    near, far = [], []
    cut_end = pick((-1, 1))
    for k in range(columns + 1):
        angle = -TILE_HALF_ARC + 2 * TILE_HALF_ARC * k / TILE_COLUMNS
        ends = [-length / 2 + spread(0.006), length / 2 + spread(0.006)]
        if broken > 0.0:
            end = 0 if cut_end < 0 else 1
            ends[end] -= cut_end * length * min(0.85, max(0.05, broken + spread(0.2)))
        for ring, x, taper in ((near, ends[0], 1.0), (far, ends[1], 0.86)):
            y = math.sin(angle) * TILE_RADIUS * taper
            z = (math.cos(angle) - math.cos(TILE_HALF_ARC)) * TILE_RADIUS * taper
            ring.append((Vector((x, y, z + TILE_THICK)), Vector((x, y * 0.86, z * 0.9))))
    points = [p[0] for p in near] + [p[1] for p in near] + [p[0] for p in far] + [p[1] for p in far]
    n = columns + 1
    faces = []
    for k in range(columns):
        faces.append((k, k + 1, 2 * n + k + 1, 2 * n + k))
        faces.append((n + k + 1, n + k, 3 * n + k, 3 * n + k + 1))
        faces.append((k + 1, k, n + k, n + k + 1))
        faces.append((2 * n + k, 2 * n + k + 1, 3 * n + k + 1, 3 * n + k))
    for k in (0, columns):
        faces.append((k, 2 * n + k, 3 * n + k, n + k))
    solid(mesh, points, faces, slot, matrix)


def brick(mesh, matrix, slot=None, length=BRICK_LENGTH, broken=False):
    """A brick with worn corners; `broken` snaps one end off raggedly."""
    half = (length / 2, BRICK_WIDTH / 2, BRICK_HEIGHT / 2)
    points = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                chip = rng.uniform(0.004, 0.012) if rng.random() > 0.12 else rng.uniform(0.02, 0.035)
                corner = Vector((sx * (half[0] + spread(0.004)), sy * half[1], sz * half[2]))
                if broken and sx > 0:
                    corner.x -= rng.uniform(0.0, length * 0.3)
                for axis, sign in enumerate((sx, sy, sz)):
                    cut = corner.copy()
                    cut[axis] -= sign * chip
                    points.append(cut)
    loose_stone.add_hull(mesh, [matrix @ p for p in points], slot or pick(BRICK_SLOTS))


def bonded_bricks(mesh, matrix, columns=3, courses=3):
    """A lump of walling still held together by its mortar, the origin in its middle."""
    step_x, step_z = BRICK_LENGTH + 0.012, BRICK_HEIGHT + 0.012
    for row in range(courses):
        for k in range(columns):
            if k in (0, columns - 1) and rng.random() < 0.3:
                continue
            x = (k - (columns - 1) / 2) * step_x + (row % 2 - 0.5) * step_x / 2
            z = (row - (courses - 1) / 2) * step_z
            brick(mesh, matrix @ place((x, spread(0.004), z)), broken=rng.random() < 0.15)
    size = ((columns - 1) * step_x, BRICK_WIDTH * 0.8, (courses - 1) * step_z + 0.02)
    block(mesh, size, matrix, "Mortar", chip=0.02)


def block(mesh, size, matrix, slot, chip=0.012, jitter=0.006):
    """A worn cuboid: chamfered, its corners wandering a little."""
    half = [s / 2 for s in size]
    points = []
    for signs in loose_stone.CORNER_SIGNS:
        corner = Vector([signs[a] * half[a] + spread(jitter) for a in range(3)])
        depth = min(chip * rng.uniform(0.5, 1.5) * (3.0 if rng.random() < 0.08 else 1.0), min(half) * 0.9)
        for axis in range(3):
            cut = corner.copy()
            cut[axis] -= signs[axis] * depth
            points.append(cut)
    loose_stone.add_hull(mesh, [matrix @ p for p in points], slot)


def stone(mesh, size, matrix, slot=None, points=12):
    """A broken lump of stone or mortar."""
    loose_stone.chunk(mesh, size, matrix, slot or pick(("Stone", "StoneGrime")), rng, points)


def timber(mesh, start, end, section, slot="GreyWood", splinter=(0.02, 0.02), sag=0.0, roll=0.0):
    """A squared, checked old beam from start to end; `splinter` is how far each end is torn (metres)."""
    start, end = Vector(start), Vector(end)
    axis = end - start
    length = axis.length
    axis.normalize()
    across = axis.cross(Vector((0.0, 0.0, 1.0)))
    across = across.normalized() if across.length > 1e-3 else Vector((0.0, 1.0, 0.0))
    turn = Matrix.Rotation(math.radians(roll), 3, axis)
    across, over = turn @ across, turn @ across.cross(axis).normalized()
    w, h = section[0] / 2, section[1] / 2
    check = rng.uniform(0.25, 0.55)
    profile = ((-w, -h * 0.85), (-w * 0.8, -h), (w * 0.85, -h), (w, -h * 0.8), (w, h * 0.82), (w * 0.82, h),
               (w * 0.18, h), (w * 0.02, h * (1.0 - check)), (-w * 0.12, h), (-w * 0.82, h), (-w, h * 0.8))
    stations = max(3, int(length / 0.3) + 1)
    rings = []
    for i in range(stations + 1):
        share = i / stations
        torn = splinter[0] if i == 0 else (splinter[1] if i == stations else 0.0)
        drop = Vector((0.0, 0.0, -sag * math.sin(math.pi * share)))
        warp = noise.noise_vector(start * 3.1 + axis * share * 4.0) * 0.012
        centre = start + axis * length * share + drop + warp
        taper = 0.75 if torn > 0.08 else 1.0
        rings.append([centre + across * u * taper + over * v * taper + axis * spread(torn) for u, v in profile])
    loft(mesh, rings, slot)


def rod(mesh, points, radius, slot="CastIron", sides=6):
    """A round bar through the points; radius in metres or a function of the share of the way along."""
    points = [Vector(p) for p in points]
    rings = []
    previous = None
    for i, point in enumerate(points):
        ahead = points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]
        ahead.normalize()
        side = previous - ahead * previous.dot(ahead) if previous is not None else ahead.orthogonal()
        side.normalize()
        previous = side
        up = ahead.cross(side)
        r = radius(i / (len(points) - 1)) if callable(radius) else radius
        rings.append([point + (side * math.cos(math.tau * k / sides) + up * math.sin(math.tau * k / sides)) * r
                      for k in range(sides)])
    loft(mesh, rings, slot)


class Pile:
    """The heights of what lies in a heap, on a grid: each new piece comes to rest on those before it."""

    CELL = 0.035

    def __init__(self, ground=lambda x, y: 0.0):
        self.ground = ground
        self.heights = {}

    def height(self, x, y):
        cell = (round(x / self.CELL), round(y / self.CELL))
        return self.heights.get(cell, max(0.0, self.ground(x, y)))

    def rest(self, x, y, yaw, size, jitter=8.0, sink=0.25):
        """The matrix of a piece of `size` (length, width, height, its origin in the middle) dropped at (x, y)."""
        length, width, height = size
        turn = Matrix.Rotation(math.radians(yaw), 3, "Z")
        samples = []
        for u in (-0.4, -0.15, 0.15, 0.4):
            for v in (-0.35, 0.35):
                offset = turn @ Vector((u * length, v * width, 0.0))
                samples.append((u * length, v * width, self.height(x + offset.x, y + offset.y)))
        mean = sum(s[2] for s in samples) / len(samples)
        slope_u = max(-0.45, min(0.45, sum(s[0] * s[2] for s in samples) / sum(s[0] ** 2 for s in samples)))
        slope_v = max(-0.45, min(0.45, sum(s[1] * s[2] for s in samples) / sum(s[1] ** 2 for s in samples)))
        lift = max(s[2] - slope_u * s[0] - slope_v * s[1] for s in samples)
        # Nearer the mean than the highest point: pieces wedge between each other, and a heap stays low.
        z = mean * 0.8 + lift * 0.2 + height * (0.4 - sink)
        matrix = (Matrix.Translation((x, y, z)) @ turn.to_4x4()
                  @ Matrix.Rotation(-math.atan(slope_u), 4, "Y") @ Matrix.Rotation(math.atan(slope_v), 4, "X")
                  @ place(turn=(spread(jitter), spread(jitter), 0.0)))
        self._cover(x, y, turn, length, width, lambda u, v: z + slope_u * u + slope_v * v + height * 0.15)
        return matrix

    def _cover(self, x, y, turn, length, width, top):
        steps_u, steps_v = int(length / self.CELL) + 1, int(width / self.CELL) + 1
        for i in range(steps_u + 1):
            for j in range(steps_v + 1):
                u, v = (i / steps_u - 0.5) * length * 0.85, (j / steps_v - 0.5) * width * 0.85
                offset = turn @ Vector((u, v, 0.0))
                cell = (round((x + offset.x) / self.CELL), round((y + offset.y) / self.CELL))
                self.heights[cell] = max(self.heights.get(cell, 0.0), top(u, v))


def in_disc(radii, centre=(0.0, 0.0), bias=0.5):
    """A random plan point in an ellipse; bias above 0.5 gathers points to the middle."""
    angle = rng.uniform(0.0, math.tau)
    r = rng.random() ** bias
    return centre[0] + math.cos(angle) * r * radii[0], centre[1] + math.sin(angle) * r * radii[1]


def earth(mesh, centre, radii, height, grit="Mortar"):
    """A low bed of soil, grit and moss under a heap; returns its height function."""
    def slot_at(middle, *_):
        value = noise.noise(middle * 4.3 + Vector((2.2, 0.0, 1.0)))
        if value > 0.36:
            return "Moss"
        return grit if value < -0.3 else "Soil"
    mound = ruin.bank(mesh, centre, radii, height, slot_at, detail=(4, 20))
    return mound.surface_at


def moss(mesh, spots):
    """Cushions at (x, y, radius) on whatever is there."""
    ruin.moss(mesh, spots)


def tufts(mesh, count, radii, centre=(0.0, 0.0), height=(0.07, 0.17)):
    """Sparse grass round the edge of something."""
    ring = ruin.ring_of((0, 0), 1.0, count, 0.12)
    ruin.grass(mesh, [(centre[0] + x * radii[0], centre[1] + y * radii[1]) for x, y in ring], (4, 8), height)
