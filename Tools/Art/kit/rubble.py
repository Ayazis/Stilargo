"""Overgrown rubble: what fell from a ruin a century ago, settled into low mounds of soil with bricks, stones and tile
shards half sunk in them, moss over part of it. Everything varies by fixed per-piece numbers, so both builds match."""
import math
from dataclasses import dataclass

from mathutils import Vector, noise

from kit.broken_wall import chance

MOUND_RINGS = 6
MOUND_SEGMENTS = 18
MOUND_LUMPINESS = 0.35  # share of the height the surface rises and falls by
MOUND_OUTLINE = 0.38  # share of the radius the outline wanders in and out by
MOUND_FALL_OFF = 1.6  # how gently the sides run out into the ground (1: a dome)
MOUND_SINK = 0.03  # the mound's edge sits this far into the ground, so it meets it without a seam
# The surface: brick dust and grit, soil, and moss, by noise over it.
SURFACE_SCALE = 1.9
SURFACE = ((-0.15, "Grit"), (0.2, "Soil"), (1.0, "Moss"))
PIECES_PER_SQUARE_METRE = 26
# Brick fragments are terracotta: the brick scan on a piece this small is mostly its mortar.
PIECES = (("Terracotta", (0.22, 0.105, 0.065)), ("Terracotta", (0.11, 0.105, 0.065)),
          ("BrickBroken", (0.16, 0.1, 0.065)), ("Terracotta", (0.14, 0.1, 0.06)), ("StoneGrime", (0.3, 0.2, 0.15)),
          ("RoofTileC", (0.2, 0.12, 0.015)))
PIECE_SINK = 0.45  # share of a piece's thickness under the mound's surface


class Mound:
    """A low mound: its base's centre (x, y, z), radii along x and y and height (metres)."""

    def __init__(self, centre, radii, height):
        self.centre = Vector(centre)
        self.radii = radii
        self.height = height

    def reach(self, angle):
        """How far (a share of its radii) the mound runs out in a direction: its outline is ragged."""
        wander = noise.noise(Vector((math.cos(angle) * 1.3, math.sin(angle) * 1.3, self.centre.x + self.centre.y)))
        return 1.0 + MOUND_OUTLINE * wander

    def surface_at(self, x, y):
        """The mound's height over its base at a plan point (0 at and beyond its edge)."""
        dx, dy = (x - self.centre.x) / self.radii[0], (y - self.centre.y) / self.radii[1]
        r = math.hypot(dx, dy) / self.reach(math.atan2(dy, dx))
        if r >= 1.0:
            return 0.0
        lumps = 1.0 + MOUND_LUMPINESS * noise.noise(Vector((x * 2.3, y * 2.3, self.centre.z + 0.7)))
        return self.height * (1.0 - r * r) ** MOUND_FALL_OFF * lumps


def build_rubble_mound(mesh, mound, key):
    """The mound's soil and moss, and the pieces sunk in it. key: whole numbers that make this mound's pieces its
    own."""
    build_mound_surface(mesh, mound)
    area = math.pi * mound.radii[0] * mound.radii[1]
    for k in range(round(area * PIECES_PER_SQUARE_METRE)):
        build_piece(mesh, mound, (*key, k))


def build_mound_surface(mesh, mound):
    def point(ring, segment):
        angle = 2 * math.pi * segment / MOUND_SEGMENTS
        r = ring / MOUND_RINGS * mound.reach(angle)
        x = mound.centre.x + r * math.cos(angle) * mound.radii[0]
        y = mound.centre.y + r * math.sin(angle) * mound.radii[1]
        z = mound.centre.z + (mound.surface_at(x, y) if ring < MOUND_RINGS else -MOUND_SINK)
        return Vector((x, y, z))

    for ring in range(MOUND_RINGS):
        for segment in range(MOUND_SEGMENTS):
            corners = [point(ring, segment), point(ring + 1, segment), point(ring + 1, segment + 1),
                       point(ring, segment + 1)]
            if ring == 0:
                corners = corners[:3]
            middle = sum(corners, Vector()) / len(corners)
            cover = noise.noise(middle * SURFACE_SCALE + Vector((0.0, 0.0, 9.1)))
            mesh.poly(corners, next(material for above, material in SURFACE if cover <= above), (0, 0, 1))


def build_piece(mesh, mound, key):
    """One brick, stone or tile shard lying on the mound at its own angle, partly sunk in it."""
    material, (length, width, thickness) = PIECES[int(chance(*key, 1) * len(PIECES))]
    angle = 2 * math.pi * chance(*key, 3)
    r = math.sqrt(chance(*key, 2)) * 0.9 * mound.reach(angle)
    x = mound.centre.x + r * math.cos(angle) * mound.radii[0]
    y = mound.centre.y + r * math.sin(angle) * mound.radii[1]
    z = mound.centre.z + mound.surface_at(x, y) + thickness * (0.5 - PIECE_SINK)
    yaw = 2 * math.pi * chance(*key, 4)
    along = Vector((math.cos(yaw), math.sin(yaw), (chance(*key, 5) - 0.5) * 0.6)).normalized()
    up = Vector(((chance(*key, 6) - 0.5) * 0.8, (chance(*key, 7) - 0.5) * 0.8, 1.0))
    centre = Vector((x, y, z))
    mesh.beam(centre - along * length / 2, centre + along * length / 2, (width, thickness), material, up=up)


# A fan of fallen masonry on the street below a broken wall: a ridge of grit and mortar against the wall, strewn with
# bricks, pale broken stone and render, and tiles, and a few lumps of brickwork that held together.
FAN_PIECES_PER_METRE = 64
FAN_PIECES = (("Terracotta", (0.24, 0.12, 0.07)), ("Terracotta", (0.14, 0.11, 0.07)),
              ("BrickBroken", (0.2, 0.14, 0.08)), ("Mortar", (0.26, 0.2, 0.07)), ("OldRender", (0.34, 0.24, 0.05)),
              ("Stone", (0.3, 0.2, 0.15)), ("RoofTileC", (0.34, 0.22, 0.03)), ("RoofTileC", (0.24, 0.2, 0.03)))
FAN_CHUNKS_PER_METRE = 2.6
FAN_CHUNK_MATERIALS = ("Terracotta", "BrickBroken", "Stone", "Mortar")
FAN_CHUNK = ((0.3, 0.5), (0.22, 0.32), (0.13, 0.18))  # length, width, thickness
FAN_TILT = 0.45
FAN_RIDGE = 0.34  # the grit's height against the wall
FAN_RIDGE_OUT = 0.85  # how far out it runs
FAN_RIDGE_CELLS = (0.35, 4)  # metres along per cell, cells outwards
FAN_PIECE_REACH = 0.82  # share of the fan's reach a piece's middle keeps within


@dataclass(frozen=True)
class Fan:
    """Rubble along a wall's foot: from `start` (x, y) `length` metres along `along`, out to `reach` metres towards
    `outward` (unit vectors in the plan)."""

    start: tuple
    along: tuple
    outward: tuple
    length: float
    reach: float

    def point(self, along, out, height):
        x, y = (self.start[axis] + self.along[axis] * along + self.outward[axis] * out for axis in (0, 1))
        return Vector((x, y, height))

    def ridge_height(self, along, out):
        """The grit's height: highest against the wall, thinning out to nothing and towards the fan's ends."""
        ends = min(1.0, 2.5 * min(along, self.length - along) / self.length + 0.15)
        lumps = 0.75 + 0.5 * noise.noise(Vector((along * 2.1 + self.start[0], out * 3.0 + self.start[1], 3.3)))
        return max(0.0, 1.0 - out / FAN_RIDGE_OUT) ** 1.4 * FAN_RIDGE * ends * min(lumps, 1.0)


def build_rubble_fan(mesh, fan, key):
    build_fan_ridge(mesh, fan)
    for k in range(round(fan.length * FAN_PIECES_PER_METRE)):
        material, size = FAN_PIECES[int(chance(*key, k, 11) * len(FAN_PIECES))]
        lay_fallen(mesh, fan, (material, size), (*key, k, 12))
    for k in range(round(fan.length * FAN_CHUNKS_PER_METRE)):
        size = tuple(low + (high - low) * chance(*key, k, 13, axis) for axis, (low, high) in enumerate(FAN_CHUNK))
        material = FAN_CHUNK_MATERIALS[int(chance(*key, k, 15) * len(FAN_CHUNK_MATERIALS))]
        lay_fallen(mesh, fan, (material, size), (*key, k, 14))


def build_fan_ridge(mesh, fan):
    step, across = FAN_RIDGE_CELLS
    along = max(1, round(fan.length / step))

    def point(i, j):
        s, out = fan.length * i / along, FAN_RIDGE_OUT * j / across
        return fan.point(s, out, fan.ridge_height(s, out) - MOUND_SINK)

    for i in range(along):
        for j in range(across):
            corners = [point(i, j), point(i + 1, j), point(i + 1, j + 1), point(i, j + 1)]
            middle = sum(corners, Vector()) / 4
            material = "Grit" if noise.noise(middle * SURFACE_SCALE) < 0.1 else "Soil"
            mesh.poly(corners, material, (0, 0, 1))


def lay_fallen(mesh, fan, piece, key):
    """One piece on the ridge or the ground beyond it, at its own angle, more likely near the wall."""
    material, (length, width, thickness) = piece
    along = fan.length * chance(*key, 1)
    out = fan.reach * FAN_PIECE_REACH * chance(*key, 2) ** 1.6
    centre = fan.point(along, out, fan.ridge_height(along, out) + thickness * 0.3)
    yaw = 2 * math.pi * chance(*key, 4)
    tilt = FAN_TILT * (chance(*key, 5) - 0.5)
    direction = Vector((math.cos(yaw), math.sin(yaw), tilt)).normalized()
    up = Vector((FAN_TILT * (chance(*key, 6) - 0.5), FAN_TILT * (chance(*key, 7) - 0.5), 1.0))
    mesh.beam(centre - direction * length / 2, centre + direction * length / 2, (width, thickness), material, up=up)
