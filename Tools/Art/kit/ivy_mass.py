"""Boston ivy's mass: after a century it is curtains of strands hanging from the eaves and wall heads and climbing from
the roots (kit.ivy_curtains). This module builds only the dark backing behind the thickest parts of them: a thin shell
that follows the covered contour of a density field made from those strands (the leaf cards of kit.ivy_canopy follow the
strands over the bare brick and the shell; the shell is the dark depth between them where the curtain is thick).

Per wall, a density field on a grid FIELD_CELL apart in the wall's frame (kit.mesh.Side: s along, h up) decides where
the mass is: above THRESHOLD it covers the wall. The shell follows that contour (marching triangles), stands
ivy_mass_offset_metres off the wall where the field is full, in low lumps, and tapers to RIM_OFFSET at its edge. No wall
is grown over more than the nature's ivy_cover. At the corners a tight strip joins two walls, at the planned eave
climbs (kit.damage_plan.IvyFieldPlan) it goes over the cornice and up the roof or chimney hugging the tiles, and in
ground mode it lies over the soil and rubble in thin lobes sunk into the ground at their edges.

Everything is drawn from fixed per-place numbers (kit.broken_wall.chance) and noise, so every build is the same.
"""
import math
import random
from dataclasses import dataclass, field

import numpy as np
from mathutils import Vector, noise

from kit import state
from kit.ivy_atlas import MASS_TILE_METRES
from kit.ivy_curtains import grow_curtains, rect_distance, shell_reach
from kit.broken_wall import THROUGH, RaggedBreak, chance
from kit.roof import eave_height, roof_height_at
from kit.ruined_masonry import CORNICE_BANDS
from kit.ruined_roof import FallenRoof

UP = Vector((0.0, 0.0, 1.0))
# The field: a grid this far apart (metres); the mass covers the wall where it is above THRESHOLD, and EMPTY marks
# where there is no wall to grow on.
FIELD_CELL = 0.15
THRESHOLD = 0.5
EMPTY = -1.0
# Its terms: a base, more on a damp wall, full at the foot (fading over these metres), less with every metre of height
# (on the driest and the dampest wall), and vertical fingers: noise this many waves per metre along and up the wall
# (stretched 4:1 up it), this strong, and finer ones (stretched 6:1) growing stronger with height so the top frays.
# The ivy drifts onto each wall from its damper corner (a corner is as damp as its two walls on average): full there,
# fading over this share of the wall's length; the corners themselves gain by their dampness, over these metres.
# Under the top the mass frays: it loses this much over these metres below it, so only the fingers reach the top.
# Openings keep a margin clear (metres) unless the ivy half swallowed them; then it reaches for them over this far
# (metres), this much stronger, and covers the half of the opening on one side of a diagonal.
OPENING_MARGIN = 0.4
OPENING_PENALTY = 1.0
SWALLOW_REACH = 1.0
SWALLOW_GAIN = 0.45
SWALLOW_EDGE = 0.1  # share of the opening the covered half reaches past its diagonal
# The mass stops this far under a broken top and under the cornice of a wall standing whole.
TOP_MARGIN = 0.04
UNDER_CORNICE = 0.05
# Where an old trunk leaves the ground the mass opens round it (metres either side), up to about this height, so the
# trunks show at the foot.
TRUNK_SHOWS_BELOW = 1.2
TRUNK_GAP_HALF_WIDTH = 0.3
TRUNK_GAP_DEPTH = 1.0
TRUNK_GAP_CLOSING = 0.4  # metres over which the gap closes above TRUNK_SHOWS_BELOW less this
# An eave climb: a column of mass this wide (metres, half), its field at least this, up to the eaves.
CLIMB_HALF_WIDTH = (0.3, 0.5)
CLIMB_LEVEL = 0.9
# The shell: this far off the wall at its edge (metres), reaching its full offset over this much field above THRESHOLD;
# lumps on a jittered grid this far apart, rising this much in the middle; its offset varies over the wall by noise
# this many waves per metre. Over dressed stone it stands this much further out. It clears a trunk under it by this.
RIM_OFFSET = 0.015
RIM_RAMP = 0.35
LUMP_CELL = 0.6
LUMP_JITTER = 0.7
LUMP_RISE = 0.025
OFFSET_WAVES = 0.45
OVER_STONE = 0.03
TRUNK_COVER = 0.03
NORMAL_STEP = 0.08  # metres either side the shell's slope is measured over
RIM_NORMAL_INSET = 0.15  # a rim's normal is the shell's this far inside its edge
# The leaf tile (make_ivy_mass_texture.py) covers this many metres; each surface shifts it and turns it by up to this
# (radians): the leaves in it hang, so they must keep hanging.
TILE_METRES = MASS_TILE_METRES
LUMP_TURN = 0.4
# The corners' strip: this many segments round each (it is as tight as the shell's offset).
CORNER_SEGMENTS = 2
# Eave climbs: how far over the cornice and up the roof or chimney the strip reaches (metres along it), how far above
# the surface it stands, the tiles' height over the roof deck, the step between its rows, its columns across, where it
# starts below the cornice, and how far the roof must survive past it. Past the eave it narrows to this share of its
# width at its end, so it ends in a tongue of leaves, not a square.
CLIMB_LENGTH = (0.5, 1.5)
CLIMB_CLEAR = (0.03, 0.06)
CLIMB_END_WIDTH = 0.35
TILES_ABOVE_DECK = 0.06
CLIMB_STEP = 0.25
CLIMB_COLUMNS = 4
CLIMB_START_BELOW = 0.4
CLIMB_ROOF_SURVIVES = -0.1
CORNICE_PROUD = max(proud for _, proud in CORNICE_BANDS)
# Ground mode: lobes spilling this far over the ground (metres), this thick at the wall (no more: thicker it reads as a
# plank), the edge and the sides where it ends along the wall sunk this far into it; rings out from the wall, and lobes
# along it (noise waves per metre). Rubble patches: rings, segments round them.
GROUND_REACH = (0.3, 1.2)
GROUND_THICKNESS = (0.01, 0.04)
GROUND_SINK = 0.02
GROUND_RINGS = 4
GROUND_LOBE_WAVES = 0.7
GROUND_CORNER_STEPS = 3
GROUND_FOOT_ROW = 1  # the field row whose mass spills onto the ground
PATCH_RINGS = 3
PATCH_SEGMENTS = 12
PATCH_LOBES = 0.35  # share of its radius a patch's outline wanders by
# Gaps in the curtain: noise waves per metre, the noise level above which the mass thins to a hole, how softly, and how
# deep the field drops there (a hole shows the brick; its edge is the shell's rim, fringed with cards).
HOLE_WAVES = 1.15
HOLE_LEVEL = 0.12
HOLE_SOFTNESS = 0.3
HOLE_DEPTH = 1.1
HOLE_SEED = 17.3
CURTAIN_SEED = 59
SHELL_RISE = 0.9  # the field's rise from a shell's edge to its middle
EDGE_RAGGED = 0.25  # how far the noise moves a shell's edge (in field units)
EDGE_WAVES = 2.6
EDGE_SEED = 5.9
COVER_SEARCH = 2.0  # the most a wall's field is lowered to reach ivy_cover, and the bisection's steps
COVER_STEPS = 24
# Rims a card fringes (kit.ivy): kinds.
WALL_RIM, CLIMB_RIM, GROUND_RIM = "wall", "climb", "ground"


@dataclass(frozen=True)
class Rim:
    """A stretch of the shell's edge: its middle (world), how long it is, the way out of the mass along the surface,
    the shell's normal just inside it, and on a wall its side index and (s, h)."""

    point: Vector
    length: float
    outward: Vector
    normal: Vector
    kind: str
    wall: int = None
    frame: tuple = None


@dataclass
class MassShell:
    """The shell as it is built: welded points by key, faces (point keys and their UVs), the rims and the spots on an eave
    climb (point, up, across, out) the canopy puts cards on."""

    points: dict = field(default_factory=dict)
    faces: list = field(default_factory=list)
    rims: list = field(default_factory=list)
    climb_spots: list = field(default_factory=list)

    def point(self, key, position):
        if key not in self.points:
            self.points[key] = Vector(position)
        return key

    def face(self, keys, frame, salt):
        """A face on these points; frame: each point's planar (u, v) in metres, laid out by its surface's salt."""
        self.faces.append((tuple(keys), tuple(surface_uv(uv, salt) for uv in frame)))


@dataclass
class IvyMass:
    """The ivy's mass on a building: each wall's field (side index -> IvyField) and its shell."""

    fields: dict
    shell: MassShell = field(default_factory=MassShell)


def smooth(x):
    x = min(max(x, 0.0), 1.0)
    return x * x * (3.0 - 2.0 * x)


def lerp(span, t):
    return span[0] + (span[1] - span[0]) * t


def cell_at(grid, s, h):
    """The wall cell (kit.broken_wall.WallGrid) holding (s, h)."""
    i = min(max(0, int(np.searchsorted(grid.ss, s, side="right")) - 1), len(grid.cs) - 1)
    j = min(max(0, int(np.searchsorted(grid.hs, h, side="right")) - 1), len(grid.ch) - 1)
    return grid.cells[i][j]


def nearest_lump(point, salt):
    """The lump (a jittered grid cell) whose middle lies nearest a planar point, and how far that is."""
    u, v = point
    ci, cj = math.floor(u / LUMP_CELL), math.floor(v / LUMP_CELL)
    best, best_distance = None, math.inf
    for a in (ci - 1, ci, ci + 1):
        for b in (cj - 1, cj, cj + 1):
            mu = (a + 0.5 + LUMP_JITTER * (chance(a, b, salt, 1) - 0.5)) * LUMP_CELL
            mv = (b + 0.5 + LUMP_JITTER * (chance(a, b, salt, 2) - 0.5)) * LUMP_CELL
            distance = math.hypot(u - mu, v - mv)
            if distance < best_distance:
                best, best_distance = (a, b), distance
    return best, best_distance


def surface_uv(point, salt):
    """Planar UVs in tiles, turned and shifted per surface (a wall, a corner, a climb), unbroken over it so its flat
    stretches merge into few faces."""
    angle = LUMP_TURN * (2.0 * chance(salt, 3) - 1.0)
    u, v = point
    cos, sin = math.cos(angle), math.sin(angle)
    return ((u * cos - v * sin) / TILE_METRES + chance(salt, 4),
            (u * sin + v * cos) / TILE_METRES + chance(salt, 5))


def lump_rise(point, salt):
    """How much a lump lifts the shell at a planar point: most at its middle."""
    _, distance = nearest_lump(point, salt)
    return LUMP_RISE * max(0.0, 1.0 - (distance / (LUMP_CELL * 0.75)) ** 2)


class IvyField:
    """The ivy's density over one wall (kit.ivy.IvyWall), on a grid in its frame: rows up the wall, columns along it."""

    def __init__(self, wall, offset_range, climbs):
        grid = wall.grid
        self.wall = wall
        self.side = grid.side
        self.offset_range = offset_range
        self.climbs = climbs  # (s, half width) of each eave climb on this wall
        self.ss = np.linspace(0.0, self.side.length, max(2, round(self.side.length / FIELD_CELL)) + 1)
        self.hs = np.linspace(0.0, grid.outline.eaves, max(2, math.ceil(grid.outline.eaves / FIELD_CELL)) + 1)
        self.values = np.full((len(self.hs), len(self.ss)), EMPTY)
        self.clearance = np.zeros_like(self.values)
        self.clear_openings = ()  # the wall's openings the ivy did not swallow: they stay clear
        self.strands = []  # kit.ivy_curtains.Strand: what the shell and the cards follow

    def at(self, s, h):
        """The field at (s, h), bilinear between the grid's points."""
        ds, dh = self.ss[1] - self.ss[0], self.hs[1] - self.hs[0]
        x = min(max(s / ds, 0.0), len(self.ss) - 1.000001)
        y = min(max(h / dh, 0.0), len(self.hs) - 1.000001)
        i, j = int(x), int(y)
        fx, fy = x - i, y - j
        v = self.values
        return ((v[j, i] * (1 - fx) + v[j, i + 1] * fx) * (1 - fy)
                + (v[j + 1, i] * (1 - fx) + v[j + 1, i + 1] * fx) * fy)

    def sample(self, s, h):
        """The field over arrays of s and h (np.interp along both axes)."""
        ds, dh = self.ss[1] - self.ss[0], self.hs[1] - self.hs[0]
        x = np.clip(s / ds, 0.0, len(self.ss) - 1.000001)
        y = np.clip(h / dh, 0.0, len(self.hs) - 1.000001)
        i, j = x.astype(int), y.astype(int)
        fx, fy = x - i, y - j
        v = self.values
        return ((v[j, i] * (1 - fx) + v[j, i + 1] * fx) * (1 - fy)
                + (v[j + 1, i] * (1 - fx) + v[j + 1, i + 1] * fx) * fy)

    def has_brick(self, s, h):
        """Whether the wall stands at (s, h): no opening or hole there."""
        return cell_at(self.wall.grid, s, h) != THROUGH

    def is_covered(self, s, h):
        return self.at(s, h) >= THRESHOLD

    def body(self, s, h):
        """How far the full mass stands off the wall at (s, h): wandering over the wall, lifted in lumps."""
        wave = 0.5 + 0.5 * noise.noise(Vector((s * OFFSET_WAVES, h * OFFSET_WAVES, self.side.index * 2.9 + 11.0)))
        low, high = self.offset_range
        return low + (high - LUMP_RISE - low) * min(max(wave, 0.0), 1.0) + lump_rise((s, h), self.side.index)

    def over_stone(self, s, h):
        return OVER_STONE if any(s0 < s < s1 and h0 < h < h1 for s0, s1, h0, h1 in self.wall.masonry) else 0.0

    def offset(self, s, h):
        """How far the shell stands off the wall at (s, h): RIM_OFFSET at its edge, its body where the field is full."""
        full = smooth((self.at(s, h) - THRESHOLD) / RIM_RAMP)
        return RIM_OFFSET + (self.body(s, h) - RIM_OFFSET) * full + self.over_stone(s, h)

    def world(self, s, h, d):
        return self.side.point(s, h, d)

    def normal(self, s, h):
        """The shell's normal over (s, h), from its slope."""
        step = NORMAL_STEP
        along = (self.offset(s + step, h) - self.offset(s - step, h)) / (2 * step)
        up = (self.offset(s, h + step) - self.offset(s, h - step)) / (2 * step)
        return (self.side.outward - self.side.along * along - UP * up).normalized()

    def top_at(self, s):
        """Where the mass stops at s: under the ragged broken top, under the cornice, or at the eaves on a climb."""
        outline = self.wall.grid.outline
        top = outline.top_at(s)
        if outline.is_broken_at(s):
            return top - RaggedBreak(self.wall.grid).drop_at(s, top) - TOP_MARGIN
        if any(abs(s - climb) < half for climb, half in self.climbs):
            return top
        return top - state.layout.cornice - UNDER_CORNICE

    def is_over_a_gap(self, s, h, below):
        """Whether there is no wall `below` metres under (s, h): an opening or a hole the mass hangs over."""
        return h - below > 0.0 and cell_at(self.wall.grid, s, h - below) == THROUGH


def ivy_fields(walls, plan, nature):
    """Each wall's field (walls: side index -> kit.ivy.IvyWall), the corners' columns shared by their two walls."""
    roots = {}
    for index, s in plan.ivy_roots:
        roots.setdefault(index, []).append(s)
    fields = {}
    for index, wall in walls.items():
        climbs = tuple((s, lerp(CLIMB_HALF_WIDTH, chance(index, round(s * 100), 811)))
                       for side_index, s in plan.ivy_field.eave_climbs if side_index == index)
        ivy_field = IvyField(wall, nature.ivy_mass_offset_metres, climbs)
        fill_field(ivy_field, plan.ivy_field, roots.get(index, ()))
        cap_cover(ivy_field, nature.ivy_cover)
        fields[index] = ivy_field
    share_corners(fields)
    for index, ivy_field in fields.items():
        covered = covered_share(ivy_field.values)
        print(f"Ivy field on side {index}: {covered:.0%} of its standing wall covered")
    return fields


def covered_share(values):
    standing = values > EMPTY
    return float(np.mean(values[standing] >= THRESHOLD))


def cap_cover(ivy_field, cover):
    """Thins a wall's field evenly until at most `cover` of its standing wall is covered (it grew less on its own: left
    alone)."""
    values = ivy_field.values
    if covered_share(values) <= cover:
        return
    standing = values > EMPTY
    low, high = -COVER_SEARCH, 0.0
    original = values.copy()
    for _ in range(COVER_STEPS):
        shift = (low + high) / 2
        values[standing] = original[standing] + shift
        low, high = (low, shift) if covered_share(values) > cover else (shift, high)
    values[standing] = original[standing] + (low + high) / 2


@dataclass(frozen=True)
class WallGrowth:
    """What shapes the field on one wall: how damp it is (0-1), the
    openings the ivy half swallowed (each with its diagonal's sign) and the roots along it."""

    damp: float
    swallowed: list
    roots: tuple


def fill_field(ivy_field, plan, roots):
    """The wall's strands (kit.ivy_curtains) and, from them, the field: the shell stands behind their thick parts."""
    index = ivy_field.side.index
    growth = WallGrowth(plan.dampness[index], swallowed_rects(ivy_field, plan), tuple(roots))
    covered = [rect for rect, _ in growth.swallowed]
    ivy_field.clear_openings = tuple(rect for rect in ivy_field.wall.openings if rect not in covered)
    ivy_field.strands = grow_curtains(ivy_field, growth.damp, growth.roots, random.Random(CURTAIN_SEED + index))
    reach = shell_reach(ivy_field, ivy_field.strands)
    for j, h in enumerate(ivy_field.hs):
        for i, s in enumerate(ivy_field.ss):
            ivy_field.values[j, i] = density(ivy_field, (s, h), growth, reach[j, i])


def swallowed_rects(ivy_field, plan):
    """The rects (s0, s1, h0, h1) of this wall's openings the ivy half swallowed, each with the sign of its diagonal."""
    index = ivy_field.side.index
    rects = []
    for side_index, s, bottom in plan.swallowed:
        if side_index != index:
            continue
        for rect in ivy_field.wall.openings:
            s0, s1, h0, _ = rect
            if abs((s0 + s1) / 2 - s) < 1e-3 and abs(h0 - bottom) < 1e-3:
                rects.append((rect, 1 if chance(index, round(s * 100), 812) < 0.5 else -1))
    return rects


def density(ivy_field, point, growth, reach):
    """The field at one point of the wall; reach: how far into a strand's shell it lies (kit.ivy_curtains)."""
    s, h = point
    swallowed, roots = growth.swallowed, growth.roots
    covered_opening = any(is_in_covered_half(rect, sign, point) for rect, sign in swallowed)
    if h > ivy_field.top_at(s):
        return EMPTY
    if cell_at(ivy_field.wall.grid, s, h) == THROUGH and not covered_opening:
        return EMPTY
    value = curtain_level(ivy_field, point, reach)
    value += sum(SWALLOW_GAIN * (1.0 - smooth(rect_distance(rect, point) / SWALLOW_REACH)) for rect, _ in swallowed)
    swallowed_rects_only = [rect for rect, _ in swallowed]
    for rect in ivy_field.wall.openings:
        if rect not in swallowed_rects_only:
            value -= OPENING_PENALTY * (1.0 - smooth(rect_distance(rect, point) / OPENING_MARGIN))
    for root in roots:
        closing = 1.0 - smooth((h - (TRUNK_SHOWS_BELOW - TRUNK_GAP_CLOSING)) / TRUNK_GAP_CLOSING)
        value -= TRUNK_GAP_DEPTH * (1.0 - smooth(abs(s - root) / TRUNK_GAP_HALF_WIDTH)) * closing
    for climb, half in ivy_field.climbs:
        if abs(s - climb) < half:
            value = max(value, CLIMB_LEVEL * (1.0 - 0.5 * smooth(abs(s - climb) / half)) + THRESHOLD * 0.5)
    return value


def curtain_level(ivy_field, point, reach):
    """The field where a strand's shell reaches: THRESHOLD at its ragged edge, full at its middle, holed with gaps."""
    if reach <= 0.0:
        return 0.0
    s, h = point
    index = ivy_field.side.index
    value = THRESHOLD + SHELL_RISE * reach
    value += EDGE_RAGGED * noise.noise(Vector((s * EDGE_WAVES, h * EDGE_WAVES, index * 4.3 + EDGE_SEED)))
    return value - HOLE_DEPTH * smooth((noise.noise(Vector((s * HOLE_WAVES, h * HOLE_WAVES, index * 3.1 + HOLE_SEED)))
                                        - HOLE_LEVEL) / HOLE_SOFTNESS)


def is_in_covered_half(rect, sign, point):
    """Whether a point lies in the half of a swallowed opening the ivy covers: one side of its rising diagonal."""
    s0, s1, h0, h1 = rect
    s, h = point
    if not (s0 <= s <= s1 and h0 <= h <= h1):
        return False
    across = sign * ((s - s0) / (s1 - s0) - 0.5) + ((h - h0) / (h1 - h0) - 0.5)
    return across > -SWALLOW_EDGE


def share_corners(fields):
    """Two walls meeting at a corner share its column: the mass is only where both have wall."""
    for index, ivy_field in fields.items():
        following = fields.get((index + 1) % 4)
        if following is None:
            continue
        shared = np.minimum(ivy_field.values[:, -1], following.values[:, 0])
        ivy_field.values[:, -1] = shared
        following.values[:, 0] = shared


def clear_trunks(fields, trunks):
    """Lifts the shell over the trunks that run under it: at least their radius and TRUNK_COVER over them. trunks:
    (side index, [(s, h, off the wall)], [radius]) of every kept trunk."""
    for index, points, radii in trunks:
        ivy_field = fields.get(index)
        if ivy_field is None:
            continue
        for (s, h, off), radius in zip(points, radii):
            reach = radius + FIELD_CELL
            columns = np.nonzero(np.abs(ivy_field.ss - s) < reach)[0]
            rows = np.nonzero(np.abs(ivy_field.hs - h) < reach)[0]
            need = off + radius + TRUNK_COVER
            for j in rows:
                for i in columns:
                    ivy_field.clearance[j, i] = max(ivy_field.clearance[j, i], need)


def build_mass(mass, plan):
    """The shell over every wall, round the corners and up the eave climbs."""
    for ivy_field in mass.fields.values():
        build_wall_shell(mass.shell, ivy_field)
    for index, ivy_field in mass.fields.items():
        following = mass.fields.get((index + 1) % 4)
        if following is not None:
            build_corner(mass.shell, (ivy_field, following), index)
    fallen = FallenRoof(plan)
    for k, (index, s) in enumerate(plan.ivy_field.eave_climbs):
        ivy_field = mass.fields.get(index)
        if ivy_field is not None:
            build_eave_climb(mass.shell, ivy_field, (s, k), (fallen, plan.ivy_field.chimney))


def vertex_key(index, vertex):
    return "v", index, vertex


def crossing_key(index, a, b):
    return ("e", index, *sorted((a, b)))


def build_wall_shell(shell, ivy_field):
    """The shell over one wall: each grid cell's two triangles clipped to where the field is above THRESHOLD."""
    rows, columns = ivy_field.values.shape
    for j in range(rows - 1):
        for i in range(columns - 1):
            a, b, c, d = (i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)
            for triangle in ((a, b, c), (a, c, d)):
                march(shell, ivy_field, triangle)


def march(shell, ivy_field, triangle):
    """One triangle of the grid: the part of it inside the mass as a face, and the rim crossing it."""
    values = [ivy_field.values[j, i] for i, j in triangle]
    inside = [value >= THRESHOLD for value in values]
    if not any(inside):
        return
    index = ivy_field.side.index
    keys, frame, crossings = [], [], []
    for k in range(3):
        u, v = triangle[k], triangle[(k + 1) % 3]
        if inside[k]:
            keys.append(wall_vertex(shell, ivy_field, u))
            frame.append((ivy_field.ss[u[0]], ivy_field.hs[u[1]]))
        if inside[k] != inside[(k + 1) % 3]:
            t = (THRESHOLD - values[k]) / (values[(k + 1) % 3] - values[k])
            s = lerp((ivy_field.ss[u[0]], ivy_field.ss[v[0]]), t)
            h = lerp((ivy_field.hs[u[1]], ivy_field.hs[v[1]]), t)
            key = crossing_key(index, u, v)
            shell.point(key, ivy_field.world(s, h, RIM_OFFSET + ivy_field.over_stone(s, h)))
            keys.append(key)
            frame.append((s, h))
            crossings.append((s, h))
    shell.face(keys, frame, index)
    if len(crossings) == 2:
        inside_points = [(ivy_field.ss[i], ivy_field.hs[j]) for (i, j), is_in in zip(triangle, inside) if is_in]
        add_wall_rim(shell, ivy_field, crossings, inside_points)


def wall_vertex(shell, ivy_field, vertex):
    i, j = vertex
    s, h = ivy_field.ss[i], ivy_field.hs[j]
    offset = max(ivy_field.offset(s, h), ivy_field.clearance[j, i])
    return shell.point(vertex_key(ivy_field.side.index, vertex), ivy_field.world(s, h, offset))


def add_wall_rim(shell, ivy_field, crossings, inside_points):
    (s0, h0), (s1, h1) = crossings
    length = math.hypot(s1 - s0, h1 - h0)
    if length < 1e-6:
        return
    middle = ((s0 + s1) / 2, (h0 + h1) / 2)
    out = Vector(((h1 - h0) / length, -(s1 - s0) / length))
    inner = (sum(s for s, _ in inside_points) / len(inside_points), sum(h for _, h in inside_points) / len(inside_points))
    if out.dot(Vector((middle[0] - inner[0], middle[1] - inner[1]))) < 0:
        out = -out
    side = ivy_field.side
    inset = (middle[0] - out.x * RIM_NORMAL_INSET, middle[1] - out.y * RIM_NORMAL_INSET)
    point = ivy_field.world(*middle, RIM_OFFSET + ivy_field.over_stone(*middle))
    outward = side.along * out.x + UP * out.y
    shell.rims.append(Rim(point, length, outward, ivy_field.normal(*inset), WALL_RIM, side.index, middle))


def build_corner(shell, walls, corner):
    """The rounded strip joining two walls' shells round the corner where `walls` (before, after) meet."""
    before, after = walls
    last = len(before.ss) - 1
    column = before.values[:, last]
    for j in range(len(before.hs) - 1):
        ins = (column[j] >= THRESHOLD, column[j + 1] >= THRESHOLD)
        if not any(ins):
            continue
        levels = []
        if ins[0]:
            levels.append((("v", j), vertex_key(before.side.index, (last, j)), vertex_key(after.side.index, (0, j))))
        if ins[0] != ins[1]:
            levels.append((("x", j), crossing_key(before.side.index, (last, j), (last, j + 1)),
                           crossing_key(after.side.index, (0, j), (0, j + 1))))
        if ins[1]:
            levels.append((("v", j + 1), vertex_key(before.side.index, (last, j + 1)),
                           vertex_key(after.side.index, (0, j + 1))))
        arcs = [corner_arc(shell, walls, level, corner) for level in levels]
        for low, high in zip(arcs, arcs[1:]):
            for k in range(CORNER_SEGMENTS):
                keys = (low[k][0], low[k + 1][0], high[k + 1][0], high[k][0])
                shell.face(keys, (low[k][1], low[k + 1][1], high[k + 1][1], high[k][1]), 100 + corner)


def corner_arc(shell, walls, level, corner):
    """The points of the corner strip at one level: from the first wall's end point round to the second's start, each
    with its (u, v) round the corner."""
    before, after = walls
    name, start, end = level
    a, b = shell.points[start], shell.points[end]
    pivot = before.side.point(before.side.length, a.z, 0.0)
    radii = ((a - pivot).dot(before.side.outward), (b - pivot).dot(after.side.outward))
    points = []
    for k in range(CORNER_SEGMENTS + 1):
        t = k / CORNER_SEGMENTS
        angle = t * math.pi / 2
        radius = lerp(radii, t)
        frame = (angle * radius, a.z)
        if k == 0:
            points.append((start, frame))
            continue
        if k == CORNER_SEGMENTS:
            points.append((end, frame))
            continue
        direction = before.side.outward * math.cos(angle) + after.side.outward * math.sin(angle)
        points.append((shell.point(("c", corner, name, k), pivot + direction * radius), frame))
    return points


class ClimbPath:
    """An eave climb's centreline in its wall's frame: rows up the wall, over the cornice and the eave and up the roof
    (or a chimney in its way), each a function of s giving the surface point and its normal."""

    def __init__(self, ivy_field, s, key):
        self.ivy_field = ivy_field
        self.side = ivy_field.side
        self.key = key
        self.length = lerp(CLIMB_LENGTH, chance(*key, 1))
        self.clear = lerp(CLIMB_CLEAR, chance(*key, 2))
        self.s = s

    def wall_rows(self):
        layout, side = state.layout, self.side
        cornice = layout.eaves - layout.cornice
        lean = (side.outward + UP).normalized()
        return [lambda s, z=cornice - CLIMB_START_BELOW: (side.point(s, z, 0.0), side.outward),
                lambda s, z=cornice: (side.point(s, z, 0.0), side.outward),
                lambda s: (side.point(s, layout.eaves - UNDER_CORNICE, CORNICE_PROUD), lean),
                lambda s: (side.point(s, eave_height(), layout.overhang), lean)]

    def roof_rows(self, fallen, chimney):
        """Up the roof from the eave in CLIMB_STEP steps of plan, until the climb is long enough; where it meets the
        chimney it goes up its face instead. Stops where the roof fell."""
        layout, side = state.layout, self.side
        pitch = layout.roof_pitch
        normal = (side.outward * math.sin(pitch) + UP * math.cos(pitch)).normalized()
        rows, climbed, inward = [], 0.0, layout.overhang
        while climbed < self.length:
            inward -= CLIMB_STEP
            plan_point = side.point(self.s, 0.0, inward)
            if fallen.depth(plan_point) > CLIMB_ROOF_SURVIVES:
                break
            if is_in_chimney(plan_point, chimney, self.clear):
                rows += self.chimney_rows(inward + CLIMB_STEP, self.length - climbed)
                break
            rows.append(lambda s, d=inward: (roof_point(side.point(s, 0.0, d)), normal))
            climbed += CLIMB_STEP / math.cos(pitch)
        return rows

    def chimney_rows(self, face, left):
        """Up the chimney's face (`face` metres out from the wall, in plan) for what is left of the climb."""
        side = self.side
        base = roof_point(side.point(self.s, 0.0, face)).z
        steps = max(1, round(left / CLIMB_STEP))
        return [lambda s, z=base + left * (k + 1) / steps: (side.point(s, z, face), side.outward)
                for k in range(steps)]


def roof_point(plan_point):
    return Vector((plan_point.x, plan_point.y, roof_height_at(plan_point.x, plan_point.y) + TILES_ABOVE_DECK))


def is_in_chimney(point, chimney, margin):
    (x, y), (size_x, size_y) = chimney
    return abs(point.x - x) < size_x / 2 + margin and abs(point.y - y) < size_y / 2 + margin


def build_eave_climb(shell, ivy_field, climb, roof):
    """A strip of mass from the wall's climb column over the cornice and the eave and up the roof or chimney, standing
    off the surface most along its middle, tapering to its edges."""
    s, k = climb
    index = ivy_field.side.index
    half = next(h for c, h in ivy_field.climbs if abs(c - s) < 1e-6)
    path = ClimbPath(ivy_field, s, (index, k, 821))
    wall_rows = path.wall_rows()
    rows = wall_rows + path.roof_rows(*roof)
    lifts = [RIM_OFFSET + (path.clear - RIM_OFFSET) * (1.0 - (2.0 * c / CLIMB_COLUMNS - 1.0) ** 2)
             for c in range(CLIMB_COLUMNS + 1)]
    grid, along = [], 0.0
    previous = None
    for r, row in enumerate(rows):
        past_eave = max(0, r - len(wall_rows) + 1) / max(1, len(rows) - len(wall_rows))
        width = half * (1.0 - (1.0 - CLIMB_END_WIDTH) * past_eave)
        across = [s + width * (2.0 * c / CLIMB_COLUMNS - 1.0) for c in range(CLIMB_COLUMNS + 1)]
        surface = [row(sc) for sc in across]
        middle = surface[CLIMB_COLUMNS // 2][0]
        along += 0.0 if previous is None else (middle - previous).length
        previous = middle
        grid.append([(shell.point(("k", index, k, r, c), point + normal * lift), (sc, along))
                     for c, ((point, normal), lift, sc) in enumerate(zip(surface, lifts, across))])
    for low, high in zip(grid, grid[1:]):
        for c in range(CLIMB_COLUMNS):
            keys = (low[c][0], low[c + 1][0], high[c + 1][0], high[c][0])
            shell.face(keys, (low[c][1], low[c + 1][1], high[c + 1][1], high[c][1]), 200 + index * 10 + k)
    add_climb_rims(shell, grid, rows, index)
    record_climb_spots(shell, grid, rows)


def record_climb_spots(shell, grid, rows):
    """The middle of every row of the climb from the cornice on, lying on the cornice, eave and tiles: where the canopy
    puts a card."""
    middle = CLIMB_COLUMNS // 2
    for r in range(1, len(grid) - 1):
        point = shell.points[grid[r][middle][0]]
        up = (shell.points[grid[r + 1][middle][0]] - shell.points[grid[r - 1][middle][0]]).normalized()
        _, normal = rows[r](grid[r][middle][1][0])
        across = up.cross(normal).normalized()
        shell.climb_spots.append((point, up, across, across.cross(up).normalized()))


def add_climb_rims(shell, grid, rows, index):
    """Both edges of the strip and its end."""
    for r in range(1, len(grid)):
        for c in (0, CLIMB_COLUMNS):
            point = shell.points[grid[r][c][0]]
            _, normal = rows[r](grid[r][c][1][0])
            length = (point - shell.points[grid[r - 1][c][0]]).length
            outward = (point - shell.points[grid[r][CLIMB_COLUMNS // 2][0]]).normalized()
            shell.rims.append(Rim(point, length, outward, normal, CLIMB_RIM, index))
    if len(grid) > 1:
        end, before = shell.points[grid[-1][CLIMB_COLUMNS // 2][0]], shell.points[grid[-2][CLIMB_COLUMNS // 2][0]]
        _, normal = rows[-1](grid[-1][CLIMB_COLUMNS // 2][1][0])
        shell.rims.append(Rim(end, CLIMB_STEP, (end - before).normalized(), normal, CLIMB_RIM, index))


def build_ground_mass(mass, ground_at):
    """Ground mode: from the foot of every wall the mass spills over the soil and rubble in lobes, low and thinning to
    its edge, sunk into the ground there; round the corners too. ground_at(x, y): the ground's height."""
    strips = {index: ground_strip(ivy_field) for index, ivy_field in mass.fields.items()}
    for index, ivy_field in mass.fields.items():
        build_ground_strip(mass.shell, ivy_field, strips[index], ground_at)
    for index, ivy_field in mass.fields.items():
        following = mass.fields.get((index + 1) % 4)
        if following is not None:
            build_ground_corner(mass.shell, (ivy_field, following), (strips[index][-1], strips[following.side.index][0]),
                                (index, ground_at))


def ground_strip(ivy_field):
    """Per field column: how far the mass spills out (metres) and how thick it is at the wall; where it thins out
    along the wall its whole strip sinks, so its sides go into the ground instead of standing as an edge."""
    index = ivy_field.side.index
    shape = []
    for i, s in enumerate(ivy_field.ss):
        amount = smooth((ivy_field.values[GROUND_FOOT_ROW, i] - THRESHOLD) / RIM_RAMP)
        lobe = 0.5 + 0.5 * noise.noise(Vector((s * GROUND_LOBE_WAVES, index * 4.3, 21.0)))
        thick = 0.5 + 0.5 * noise.noise(Vector((s * GROUND_LOBE_WAVES, index * 4.3, 23.0)))
        shape.append((amount * lerp(GROUND_REACH, min(max(lobe, 0.0), 1.0) ** 1.5),
                      amount * lerp(GROUND_THICKNESS, min(max(thick, 0.0), 1.0)) - GROUND_SINK * (1.0 - amount)))
    return shape


def ground_ring_point(start, direction, shape, ring, ground_at):
    """A ground ring's point: `ring` of GROUND_RINGS out from `start` along `direction`, on the ground."""
    reach, thick = shape
    t = ring / GROUND_RINGS
    proud = state.layout.plinth_proud
    plan = start + direction * (proud + reach * t)
    rise = thick * (1.0 - t * t) if ring < GROUND_RINGS else -GROUND_SINK
    return Vector((plan.x, plan.y, ground_at(plan.x, plan.y) + rise))


def build_ground_strip(shell, ivy_field, shape, ground_at):
    side, index = ivy_field.side, ivy_field.side.index
    keys = []
    for i, s in enumerate(ivy_field.ss):
        start = side.point(s, 0.0, 0.0)
        keys.append([shell.point(("g", index, i, ring),
                                 ground_ring_point(start, side.outward, shape[i], ring, ground_at))
                     for ring in range(GROUND_RINGS + 1)])
    for i in range(len(keys) - 1):
        if shape[i][0] <= 0.0 and shape[i + 1][0] <= 0.0:
            continue
        add_ground_quads(shell, (keys[i], keys[i + 1]), 300)
    for i, column in enumerate(keys):
        if shape[i][0] > 0.0:
            add_ground_rim(shell, (column, side.outward), ivy_field.ss[1] - ivy_field.ss[0], ground_at)


def add_ground_quads(shell, columns, salt):
    first, second = columns
    for ring in range(GROUND_RINGS):
        quad = (first[ring], second[ring], second[ring + 1], first[ring + 1])
        shell.face(quad, tuple((shell.points[key].x, shell.points[key].y) for key in quad), salt)


def add_ground_rim(shell, edge, length, ground_at):
    """A rim at the outer edge of a ground column (its point keys and the way out), its normal the ground's there, so
    the card on it lies on the ground."""
    column, outward = edge
    point = shell.points[column[GROUND_RINGS - 1]]
    shell.rims.append(Rim(point, length, outward, ground_normal(ground_at, point), GROUND_RIM))


def ground_normal(ground_at, point):
    """The ground's normal under a point, from its slope over NORMAL_STEP either side."""
    x, y, step = point.x, point.y, NORMAL_STEP
    along_x = (ground_at(x + step, y) - ground_at(x - step, y)) / (2 * step)
    along_y = (ground_at(x, y + step) - ground_at(x, y - step)) / (2 * step)
    return Vector((-along_x, -along_y, 1.0)).normalized()


def build_ground_corner(shell, walls, shapes, place):
    """The ground mass round a corner: rays turning from one wall's outward to the next's."""
    before, after = walls
    corner, ground_at = place
    pivot = before.side.point(before.side.length, 0.0, 0.0)
    columns = [[("g", before.side.index, len(before.ss) - 1, ring) for ring in range(GROUND_RINGS + 1)]]
    for step in range(1, GROUND_CORNER_STEPS):
        t = step / GROUND_CORNER_STEPS
        direction = (before.side.outward * (1.0 - t) + after.side.outward * t).normalized()
        shape = (lerp((shapes[0][0], shapes[1][0]), t), lerp((shapes[0][1], shapes[1][1]), t))
        columns.append([shell.point(("gc", corner, step, ring),
                                    ground_ring_point(pivot, direction, shape, ring, ground_at))
                        for ring in range(GROUND_RINGS + 1)])
        if shape[0] > 0.0:
            add_ground_rim(shell, (columns[-1], direction), FIELD_CELL, ground_at)
    columns.append([("g", after.side.index, 0, ring) for ring in range(GROUND_RINGS + 1)])
    if shapes[0][0] <= 0.0 and shapes[1][0] <= 0.0:
        return
    for first, second in zip(columns, columns[1:]):
        add_ground_quads(shell, (first, second), 300)


def build_ground_patch(mass, place, ground_at, key):
    """A lobed patch of ground mass over rubble: place: its middle (x, y) and radius (metres)."""
    (x, y), radius = place
    shell = mass.shell
    middle = Vector((x, y, 0.0))
    thick = lerp(GROUND_THICKNESS, chance(*key, 1))
    centre = shell.point(("p", *key, "middle"), Vector((x, y, ground_at(x, y) + thick)))
    rings = []
    for ring in range(1, PATCH_RINGS + 1):
        t = ring / PATCH_RINGS
        points = []
        for segment in range(PATCH_SEGMENTS):
            angle = math.tau * segment / PATCH_SEGMENTS
            direction = Vector((math.cos(angle), math.sin(angle), 0.0))
            lobe = 1.0 + PATCH_LOBES * noise.noise(Vector((math.cos(angle) * 1.7, math.sin(angle) * 1.7, x + y)))
            plan = middle + direction * radius * lobe * t
            rise = thick * (1.0 - t * t) if ring < PATCH_RINGS else -GROUND_SINK
            points.append(shell.point(("p", *key, ring, segment),
                                      Vector((plan.x, plan.y, ground_at(plan.x, plan.y) + rise))))
        rings.append(points)
    frame = lambda k: (shell.points[k].x, shell.points[k].y)  # noqa: E731
    for segment in range(PATCH_SEGMENTS):
        following = (segment + 1) % PATCH_SEGMENTS
        first = (centre, rings[0][segment], rings[0][following])
        shell.face(first, tuple(frame(k) for k in first), 400)
        for inner, outer in zip(rings, rings[1:]):
            quad = (inner[segment], outer[segment], outer[following], inner[following])
            shell.face(quad, tuple(frame(k) for k in quad), 400)
        edge = shell.points[rings[-2][segment]]
        outward = (edge - shell.points[centre]).normalized()
        shell.rims.append(Rim(edge, math.tau * radius / PATCH_SEGMENTS, outward, ground_normal(ground_at, edge),
                              GROUND_RIM))
