"""Sheet metal with real thickness, flat or corrugated, dented, bent, curled and eaten ragged by rust. Seeded."""
import math
import random
from typing import NamedTuple

from mathutils import Matrix, Vector, noise

from kit.props import move_since, sheet


class Corrugation(NamedTuple):
    pitch: float = 0.076  # metres from ridge to ridge, waving across the width
    depth: float = 0.018  # metres from trough to ridge


class Damage(NamedTuple):
    dents: int = 4
    dent_depth: float = 0.035
    bend: float = 12.0  # degrees the far end is folded up along a slanting crease
    curl: float = 0.07  # metres the worst corner lifts
    ragged: float = 0.07  # metres rust has eaten in from the edges, at most
    holes: float = 0.3  # 0..1, how much is rusted through


CORRUGATED = Corrugation()
POINTS_PER_WAVE = 4
CELL_ACROSS = 0.035  # metres, for a flat sheet
CELL_ALONG = 0.07
CURL_REACH = 0.45  # metres from a corner that its curl starts


def bent_sheet(mesh, size, material, seed, corrugation=CORRUGATED, damage=Damage(), thickness=0.004, matrix=None):
    """A sheet of `size` (width x, length y) metres lying flat on z = 0 round the origin, ridges along y, UVs in
    metres (U across). `corrugation=None` makes it flat; `matrix` then places it. Returns nothing.

    Triangles are about 4 per grid cell: 6.5k for a corrugated 1 x 2 m sheet."""
    rng = random.Random(f"sheet {seed}")
    width, length = size
    across = CELL_ACROSS if corrugation is None else corrugation.pitch / POINTS_PER_WAVE
    cells = (max(2, round(width / across)), max(2, round(length / CELL_ALONG)))
    shape = _Shape(size, corrugation, damage, rng)
    start = len(mesh.bm.verts)
    sheet(mesh, cells, shape.point, shape.keeps, thickness, material, size, stray=0.12)
    mesh.bm.verts.ensure_lookup_table()
    lowest = min(vert.co.z for vert in mesh.bm.verts[start:])
    move_since(mesh, start, (matrix or Matrix()) @ Matrix.Translation((0.0, 0.0, -lowest)))


class _Shape:
    def __init__(self, size, corrugation, damage, rng):
        self.width, self.length = size
        self.corrugation = corrugation
        self.damage = damage
        self.offset = Vector((rng.uniform(0, 90), rng.uniform(0, 90), rng.uniform(0, 90)))
        half = (self.width / 2, self.length / 2)
        self.dents = [(rng.uniform(-half[0], half[0]), rng.uniform(-half[1], half[1]), rng.uniform(0.07, 0.2),
                       rng.uniform(0.3, 1.0)) for _ in range(damage.dents)]
        corners = [(x, y) for x in (-half[0], half[0]) for y in (-half[1], half[1])]
        rng.shuffle(corners)
        self.curls = [(corners[0], damage.curl), (corners[1], damage.curl * 0.45)]
        self.crease = self.length * rng.uniform(0.12, 0.3)
        self.slant = rng.uniform(-0.3, 0.3)

    def noise(self, x, y, cell):
        return noise.noise(Vector((x / cell, y / cell, 0.0)) + self.offset)

    def point(self, u, v):
        x, y = (u - 0.5) * self.width, (v - 0.5) * self.length
        z = 0.012 * self.noise(x, y, 0.45)
        if self.corrugation is not None:
            z += math.cos(math.tau * x / self.corrugation.pitch) * self.corrugation.depth / 2
        for dx, dy, radius, share in self.dents:
            z -= self.damage.dent_depth * share * math.exp(-((x - dx) ** 2 + (y - dy) ** 2) / radius ** 2)
        for (cx, cy), lift in self.curls:
            near = max(0.0, 1.0 - math.hypot(x - cx, y - cy) / CURL_REACH)
            z += lift * near ** 2
        beyond = y - self.crease - x * self.slant
        if beyond > 0.0:
            angle = math.radians(self.damage.bend)
            z += beyond * math.sin(angle)
            y -= beyond * (1.0 - math.cos(angle))
        return (x, y, z)

    def keeps(self, u, v):
        x, y = (u - 0.5) * self.width, (v - 0.5) * self.length
        edge = min(self.width / 2 - abs(x), self.length / 2 - abs(y))
        eaten = self.damage.ragged * max(0.0, self.noise(x, y, 0.17) * 1.6 + self.noise(x, y, 0.05) * 0.7)
        if edge < eaten:
            return False
        rot = self.noise(x, y, 0.11) + 0.35 * self.noise(x, y, 0.035)
        near_edge = max(0.0, 1.0 - edge / 0.25)
        return rot + 0.2 * near_edge < 0.78 - 0.4 * self.damage.holes
