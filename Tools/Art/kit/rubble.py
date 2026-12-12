"""Overgrown rubble: what fell from a ruin a century ago, settled into low mounds of soil with bricks, stones and tile
shards half sunk in them, moss over part of it. Everything varies by fixed per-piece numbers, so both builds match."""
import math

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
