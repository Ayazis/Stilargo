"""Ivy on a ruin: a century of common ivy climbing its walls from roots at their foot (kit.damage_plan.ivy_roots).

Each root grows an old trunk as thick as an arm that climbs and branches into thinner shoots. Shoots wander upwards,
steer round the openings and holes (some hang down over them), and where they reach a broken wall top they spread
into a bushy head of old ivy. Sprig cards (make_ivy_cards.py's atlas) stand along every shoot, leaning out from the
wall, a tenth of them dying back. Shoots grow on each wall's face in its own frame (kit.mesh.Side: s along, h up) and
read the wall's cells (kit.broken_wall.WallGrid) to know where brick is.

Like the weeds, the ivy is geometry in the game model, in slots of its own that the bake leaves out, joined after the
bake. Its growth is drawn from its own seeded stream, so it is the same on every build.
"""
import math
import random
from dataclasses import dataclass, field

import bmesh
import bpy
from mathutils import Matrix, Vector

from kit.broken_wall import THROUGH
from kit.materials import TEXTURE_ROOT
from kit.weeds import cutout_material

IVY_LEAF, IVY_STEM = "IvyLeaf", "IvyStem"
IVY_SLOTS = (IVY_LEAF, IVY_STEM)
ATLAS = "ivy_cards"
IVY_SEED = 41
STEM_COLOUR = (0.13, 0.1, 0.075)  # grey-brown old wood (linear albedo), for the Blender preview
# The atlas (make_ivy_cards.py): 2 x 2 cells, each (u0, v0, u1, v1) of its leafy part in atlas UVs and where the card's
# foot is (cell units); shoots grow up from the foot, the bush spreads from its middle.
SHOOT_CELLS = (((0.0, 0.0, 0.5, 0.5), (0.5, 0.03)), ((0.5, 0.0, 1.0, 0.5), (0.5, 0.03)))
DYING_CELL = ((0.5, 0.5, 1.0, 1.0), (0.5, 0.03))
BUSH_CELL = ((0.0, 0.5, 0.5, 1.0), (0.5, 0.5))
CELL_LEAFY = (0.14, 0.02, 0.86, 0.96)  # the part of a cell the leaves fill
DYING_SHARE = 0.1
# Growth, metres: a step, how far a shoot wanders (radians per step), how hard it is pulled back upright, how often it
# forks (chance per step), how far a fork turns off (degrees), and how long each order of shoot grows.
STEP = 0.12
WANDER = 0.28
UPRIGHT_PULL = 0.18
FORK_CHANCE = (0.1, 0.14, 0.12, 0.0)
FORK_TURN_DEGREES = (30.0, 75.0)
ORDER_LENGTH = ((5.0, 9.5), (2.5, 5.0), (1.2, 2.8), (0.5, 1.2))
TRUNKS_PER_ROOT = 2
TRUNK_SPLAY = 0.35  # radians the trunks of a root lean apart
# Thickness: an old trunk's radius at its root, how much of it each fork keeps, and the thinnest shoot.
TRUNK_RADIUS = (0.05, 0.09)
FORK_THICKNESS = 0.45
THINNEST = 0.008
TAPER = 0.4  # a shoot's tip is this share of its base's thickness
# Only the old trunks and their first shoots are tubes: finer shoots hide under their own leaves.
STEM_SIDES = (5, 3)
STEM_SEGMENT = 0.4  # metres between a stem's rings
STEM_OFF_WALL = 0.04  # the shoots run this far off the brick, further where dressed stone stands proud
OVER_STONE = 0.09
STEER_TRIES = (40.0, -40.0, 80.0, -80.0, 120.0, -120.0)  # degrees a shoot tries turning away from an opening
# A shoot passing over an opening or a break (this far above it) now and then lets a sprig hang down over it.
HANG_CHANCE = 0.18
HANG_ABOVE = 0.35
HANG_LENGTH = (0.4, 1.0)
LOWEST_HANG = 0.8  # metres: none hang over the plinth
CORNER_CLEARANCE = 0.05
UNDER_EAVES = 0.35  # shoots stop this far under an intact wall top: the cornice and the roof's overhang
# Leaves: a sprig every this far along a shoot, this tall (metres; bigger on old trunks), off the shoot by up to this,
# leaning out from the wall by this (degrees), turned off the shoot by up to this; bare trunk this high above the root.
SPRIG_SPACING = (0.07, 0.12)
SPRIG_HEIGHT = ((0.38, 0.55), (0.34, 0.5), (0.3, 0.45), (0.25, 0.38))
SPRIG_OFFSET = 0.1
SPRIG_LEAN_DEGREES = (20.0, 55.0)
SPRIG_TURN_DEGREES = 70.0
BARE_FOOT = 0.5
# The ivy fills the wall rather than piling up: no more than this many sprigs root in one square cell this big, and a
# shoot in a full cell turns towards the emptier side.
COVER_CELL = 0.3
MOST_SPRIGS_PER_CELL = 3
CROWDED_TURN = 0.5
OPENING_CHECK = (0.12, 0.25, 0.38)  # metres along a sprig tested for lying over an opening# A bushy head where a shoot reaches a broken wall top: this many cards over this far, a share of them old ivy's round
# leaves (this big) and the rest shoots draping down over the wall's face from its edge (this long).
HEAD_CARDS = (8, 16)
HEAD_BUSH_SHARE = 0.45
HEAD_CARD_SIZE = (0.3, 0.5)
# Ground ivy: cards per mound, how much bigger they are than a head's, and how flat the mound is (height per width).
GROUND_BUSH_CARDS = (12, 20)
GROUND_BUSH_CARD_GAIN = 1.3
GROUND_BUSH_FLATTEN = 0.55
HEAD_DRAPE = (0.35, 0.6)
HEAD_REACH = (0.2, 0.6)
HEAD_RISE = (0.03, 0.2)


@dataclass
class IvyGrowth:
    """What the ivy grew into, in the model's space: stems as (points, radii, tube sides), and cards as (corners,
    uvs, the way they face)."""

    stems: list = field(default_factory=list)
    cards: list = field(default_factory=list)


@dataclass(frozen=True)
class IvyWall:
    """A wall the ivy climbs: its grid of brick cells and the (s0, s1, h0, h1) rectangles where dressed stone stands
    proud of it."""

    grid: object
    masonry: tuple


class Shoot:
    """A shoot on a wall, in the wall's frame: its points (s, h), its order (0 an old trunk) and base radius."""

    def __init__(self, start, heading, order, radius):
        self.points = [start]
        self.heading = heading
        self.order = order
        self.radius = radius


class IvyGrower:
    """Grows the ivy of one wall from its roots, into a shared IvyGrowth."""

    def __init__(self, wall, growth, rng):
        self.wall = wall
        self.side = wall.grid.side
        self.growth = growth
        self.rng = rng
        self.cover = {}  # sprigs per cover cell (column, row)

    def grow_from(self, s):
        low, high = TRUNK_RADIUS
        shoots = [Shoot((s, 0.05), (k - (TRUNKS_PER_ROOT - 1) / 2) * TRUNK_SPLAY, 0, self.rng.uniform(low, high))
                  for k in range(TRUNKS_PER_ROOT)]
        while shoots:
            shoot = shoots.pop()
            shoots += self.extend(shoot)
            self.dress(shoot)

    def extend(self, shoot):
        """Grows a shoot to its length; returns the forks it put out."""
        forks = []
        low, high = ORDER_LENGTH[shoot.order]
        steps = int(self.rng.uniform(low, high) / STEP)
        for _ in range(steps):
            s, h = shoot.points[-1]
            shoot.heading += self.rng.gauss(0.0, WANDER) - shoot.heading * UPRIGHT_PULL + self.away_from_crowd((s, h))
            point = self.next_point(shoot, (s, h))
            if point is None:
                break
            shoot.points.append(point)
            if self.is_over_a_gap(point) and self.rng.random() < HANG_CHANCE:
                self.hang(point)
            if self.has_reached_top(point):
                self.head(point)
                break
            if shoot.order + 1 < len(ORDER_LENGTH) and self.rng.random() < FORK_CHANCE[shoot.order]:
                turn = math.radians(self.rng.uniform(*FORK_TURN_DEGREES)) * self.rng.choice((-1, 1))
                radius = max(THINNEST, shoot.radius * FORK_THICKNESS)
                forks.append(Shoot(point, shoot.heading + turn, shoot.order + 1, radius))
        return forks

    def next_point(self, shoot, point):
        """The shoot's next point, steering round brick that isn't there; None where it can't go on."""
        for turn in (0.0, *STEER_TRIES):
            heading = shoot.heading + math.radians(turn)
            candidate = (point[0] + math.sin(heading) * STEP, point[1] + math.cos(heading) * STEP)
            if self.has_brick(candidate):
                shoot.heading = heading
                return candidate
        return None

    def cover_cell(self, point):
        s, h = point
        return int(s / COVER_CELL), int(h / COVER_CELL)

    def is_crowded(self, point):
        return self.cover.get(self.cover_cell(point), 0) >= MOST_SPRIGS_PER_CELL

    def away_from_crowd(self, point):
        """A turn (radians) towards the emptier side, when the shoot is in a full cell."""
        if not self.is_crowded(point):
            return 0.0
        column, row = self.cover_cell(point)
        left = self.cover.get((column - 1, row + 1), 0) + self.cover.get((column - 1, row), 0)
        right = self.cover.get((column + 1, row + 1), 0) + self.cover.get((column + 1, row), 0)
        return CROWDED_TURN if right < left else -CROWDED_TURN

    def would_cover_an_opening(self, foot, heading):
        """Whether a sprig from foot would lie over an opening or a hole: the openings must still read."""
        grid = self.wall.grid
        for reach in OPENING_CHECK:
            s = foot[0] + math.sin(heading) * reach
            h = foot[1] + math.cos(heading) * reach
            if 0.0 < s < self.side.length and h < grid.outline.top_at(s) and cell_at(grid, s, h) == THROUGH:
                return True
        return False

    def is_over_a_gap(self, point):
        s, h = point
        below = h - HANG_ABOVE
        return below > LOWEST_HANG and cell_at(self.wall.grid, s, below) == THROUGH

    def has_brick(self, point):
        s, h = point
        if not CORNER_CLEARANCE < s < self.side.length - CORNER_CLEARANCE or h < 0.0:
            return False
        grid = self.wall.grid
        if h > grid.outline.top_at(s) - (UNDER_EAVES if not grid.outline.is_broken_at(s) else 0.0):
            return self.is_broken_top(s)
        return cell_at(grid, s, h) != THROUGH

    def is_broken_top(self, s):
        return self.wall.grid.outline.is_broken_at(s)

    def has_reached_top(self, point):
        s, h = point
        outline = self.wall.grid.outline
        return outline.is_broken_at(s) and h >= outline.top_at(s) - STEP

    def off_wall(self, point):
        s, h = point
        over_stone = any(s0 < s < s1 and h0 < h < h1 for s0, s1, h0, h1 in self.wall.masonry)
        return STEM_OFF_WALL + (OVER_STONE if over_stone else 0.0)

    def world(self, point):
        s, h = point
        return self.side.point(s, h, self.off_wall(point))

    def dress(self, shoot):
        """The shoot's stem and its sprigs."""
        if len(shoot.points) < 2:
            return
        points = [self.world(p) for p in shoot.points]
        count = len(points)
        radii = [max(THINNEST, shoot.radius * (1.0 - (1.0 - TAPER) * k / (count - 1))) for k in range(count)]
        if shoot.order < len(STEM_SIDES):
            self.growth.stems.append((points, radii, STEM_SIDES[shoot.order]))
        low, high = SPRIG_SPACING
        along, k = 0.0, 0
        length = (count - 1) * STEP
        while along < length:
            k_point = min(count - 1, int(along / STEP))
            s, h = shoot.points[k_point]
            if shoot.order > 0 or h > BARE_FOOT:
                self.sprig(shoot, shoot.points[k_point], k)
            along += self.rng.uniform(low, high)
            k += 1

    def sprig(self, shoot, point, k):
        side = 1 if k % 2 else -1
        heading = shoot.heading + math.radians(self.rng.uniform(0.0, SPRIG_TURN_DEGREES)) * side
        foot = (point[0] + side * self.rng.uniform(0.0, SPRIG_OFFSET), point[1])
        if self.is_crowded(foot) or self.would_cover_an_opening(foot, heading):
            return
        cell = self.cover_cell(foot)
        self.cover[cell] = self.cover.get(cell, 0) + 1
        height = self.rng.uniform(*SPRIG_HEIGHT[shoot.order])
        atlas_cell = DYING_CELL if self.rng.random() < DYING_SHARE else self.rng.choice(SHOOT_CELLS)
        self.card(foot, (heading, math.radians(self.rng.uniform(*SPRIG_LEAN_DEGREES))), height, atlas_cell)

    def hang(self, point):
        """A shoot hanging down over an opening from the brick above it."""
        height = self.rng.uniform(*HANG_LENGTH)
        self.card(point, (math.pi + self.rng.uniform(-0.3, 0.3), math.radians(self.rng.uniform(5.0, 20.0))), height,
                  self.rng.choice(SHOOT_CELLS))

    def card(self, foot, angles, height, cell):
        """A sprig card from foot (s, h), growing the way heading (radians off upright, in the wall's plane) points,
        leaning out by lean (radians); cell: its atlas cell."""
        heading, lean = angles
        side = self.side
        in_wall = side.along * math.sin(heading) + Vector((0.0, 0.0, 1.0)) * math.cos(heading)
        axis = (in_wall * math.cos(lean) + side.outward * math.sin(lean)).normalized()
        across = in_wall.cross(side.outward).normalized()
        self.growth.cards.append(card_corners(self.world(foot), (axis, across), height, cell))

    def head(self, point):
        """A bushy head of old ivy over the broken wall top the shoot reached."""
        s, _ = point
        outline = self.wall.grid.outline
        thickness = self.wall.grid.thickness[-1]
        low, high = HEAD_CARDS
        for _ in range(self.rng.randint(low, high)):
            reach = self.rng.uniform(*HEAD_REACH)
            angle = self.rng.uniform(0.0, 2 * math.pi)
            sh = s + math.cos(angle) * reach
            if not 0.0 < sh < self.side.length:
                continue
            if self.rng.random() >= HEAD_BUSH_SHARE:
                drape = (math.pi + self.rng.uniform(-0.5, 0.5), math.radians(self.rng.uniform(10.0, 35.0)))
                self.card((sh, outline.top_at(sh)), drape, self.rng.uniform(*HEAD_DRAPE), self.rng.choice(SHOOT_CELLS))
                continue
            centre = self.side.point(sh, outline.top_at(sh) + self.rng.uniform(*HEAD_RISE),
                                     -thickness / 2 + math.sin(angle) * reach * 0.6)
            up = (Vector((0.0, 0.0, 1.0)) * 0.8 + self.side.outward * self.rng.uniform(-0.3, 0.6)
                  + Vector([self.rng.uniform(-0.3, 0.3) for _ in range(3)])).normalized()
            axis = Matrix.Rotation(self.rng.uniform(0.0, 2 * math.pi), 3, up) @ up.orthogonal().normalized()
            across = up.cross(axis).normalized()
            self.growth.cards.append(card_corners(centre, (axis, across), self.rng.uniform(*HEAD_CARD_SIZE),
                                                  BUSH_CELL))


def grow_ground_bush(growth, base, radius, seed):
    """A low mound of ground ivy, a shrub of bush cards over a dome this wide (metres) round base (x, y, z), as ivy
    sprawls over rubble and the shaded foot of a wall; seed makes it its own."""
    rng = random.Random(seed)
    low, high = GROUND_BUSH_CARDS
    for _ in range(rng.randint(low, high)):
        angle, rise = rng.uniform(0.0, 2 * math.pi), rng.uniform(0.15, 1.0)
        out = Vector((math.cos(angle), math.sin(angle), 0.0)) * math.sqrt(1.0 - rise * rise)
        up = (out + Vector((0.0, 0.0, rise))).normalized()
        centre = Vector(base) + out * radius + Vector((0.0, 0.0, rise * radius * GROUND_BUSH_FLATTEN))
        axis = Matrix.Rotation(rng.uniform(0.0, 2 * math.pi), 3, up) @ up.orthogonal().normalized()
        across = up.cross(axis).normalized()
        growth.cards.append(card_corners(centre, (axis, across), rng.uniform(*HEAD_CARD_SIZE) * GROUND_BUSH_CARD_GAIN,
                                         BUSH_CELL))


def cell_at(grid, s, h):
    """The wall cell holding (s, h)."""
    i = min(max(0, bisect_right(grid.ss, s) - 1), len(grid.cs) - 1)
    j = min(max(0, bisect_right(grid.hs, h) - 1), len(grid.ch) - 1)
    return grid.cells[i][j]


def bisect_right(values, x):
    low, high = 0, len(values)
    while low < high:
        middle = (low + high) // 2
        if x < values[middle]:
            high = middle
        else:
            low = middle + 1
    return low


def card_corners(foot, frame, height, cell):
    """A card's four corners and UVs: its foot (the cell's foot point) at `foot`, growing along frame's axis, as
    wide across as its leafy part is; and the way it faces."""
    axis, across = frame
    (u0, v0, u1, v1), (foot_u, foot_v) = cell
    lu0, lv0, lu1, lv1 = CELL_LEAFY
    width = height * (lu1 - lu0) / (lv1 - lv0)
    grid = ((lu0, lv0), (lu1, lv0), (lu1, lv1), (lu0, lv1))
    corners = [foot + across * (cu - foot_u) / (lu1 - lu0) * width + axis * (cv - foot_v) / (lv1 - lv0) * height
               for cu, cv in grid]
    uvs = [(u0 + (u1 - u0) * cu, v0 + (v1 - v0) * cv) for cu, cv in grid]
    return corners, uvs, across.cross(axis)


def grow_ivy(walls, roots):
    """The ivy on every wall (walls: side index -> IvyWall) from its roots ((side index, s) at the walls' foot)."""
    growth = IvyGrowth()
    rng = random.Random(IVY_SEED)
    growers = {index: IvyGrower(wall, growth, rng) for index, wall in walls.items()}
    for index, s in roots:
        growers[index].grow_from(s)
    return growth


def build_ivy(growth):
    """One object with the ivy's stems (IVY_STEM) and sprig cards (IVY_LEAF)."""
    mesh = bmesh.new()
    uv = mesh.loops.layers.uv.new("UVMap")
    for points, radii, sides in growth.stems:
        build_stem(mesh, (points, radii), sides)
    for corners, uvs, facing in growth.cards:
        if (corners[1] - corners[0]).cross(corners[2] - corners[0]).dot(facing) < 0:
            corners, uvs = corners[::-1], uvs[::-1]
        face = mesh.faces.new([mesh.verts.new(corner) for corner in corners])
        face.material_index = IVY_SLOTS.index(IVY_LEAF)
        for loop, coordinate in zip(face.loops, uvs):
            loop[uv].uv = coordinate
    data = bpy.data.meshes.new("Ivy")
    mesh.to_mesh(data)
    mesh.free()
    data.materials.append(cutout_material(IVY_LEAF, load_atlas("albedo"), (atlas_path("normal"), (1.0, 1.0, 1.0))))
    data.materials.append(stem_material())
    ivy = bpy.data.objects.new("Ivy", data)
    bpy.context.collection.objects.link(ivy)
    return ivy


def build_stem(mesh, stem, sides):
    """A tube along the stem's points, a ring every STEM_SEGMENT, closed to a point at its tip."""
    points, radii = stem
    every = max(1, round(STEM_SEGMENT / STEP))
    kept = list(range(0, len(points), every))
    if kept[-1] != len(points) - 1:
        kept.append(len(points) - 1)
    rings = []
    for n, k in enumerate(kept):
        point = points[k]
        tangent = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
        normal = tangent.orthogonal().normalized()
        binormal = tangent.cross(normal)
        if n == len(kept) - 1:
            rings.append([mesh.verts.new(point)])
            continue
        rings.append([mesh.verts.new(point + (normal * math.cos(a) + binormal * math.sin(a)) * radii[k])
                      for a in (2 * math.pi * j / sides for j in range(sides))])
    for ring, following in zip(rings, rings[1:]):
        for j in range(sides):
            nxt = (j + 1) % sides
            verts = [ring[j], ring[nxt], following[0]] if len(following) == 1 else \
                [ring[j], ring[nxt], following[nxt], following[j]]
            face = mesh.faces.new(verts)
            face.material_index = IVY_SLOTS.index(IVY_STEM)
            face.smooth = True


def atlas_path(role):
    return TEXTURE_ROOT / ATLAS / f"{ATLAS}_{role}.png"


def load_atlas(role):
    return bpy.data.images.load(str(atlas_path(role).resolve()))


def stem_material():
    material = bpy.data.materials.new(IVY_STEM)
    material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*STEM_COLOUR, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return material
