"""A ruin's outer walls, built from a grid of brick-sized cells so that they break the way brickwork does: in whole
courses and half bricks.

Each cell of a wall holds what is left of the brick there: FACE (the wall face stands), a depth in metres (bricks have
fallen out: cracks, the shell crater, missing bricks) or THROUGH (nothing: the collapsed corner, the broken tops,
openings and holes, all lined by the brick around them). Alike cells merge into big faces and only the edges between
different depths get faces, so the slim build stays light. Both builds cut the same cells; the detailed one adds
spalled brick faces for the bake.

The front and back walls own the corners: a side wall's last thickness at each end is their volume, so there the side
wall only gives it its face, and its top is theirs.
"""
import bisect
import math
from collections import defaultdict
from dataclasses import dataclass
from functools import cached_property

import bmesh
from mathutils import Matrix, Vector, noise

from kit import state
from kit.damage_plan import BRICK_COURSE, QUARTER_BRICK
from kit.mesh import BACK, FRONT, LEFT, RIGHT

COURSE_OFFSET = 0.0164  # the brick scan's (brick_4) first bed joint, so breaks step along its joints
CELL_UP = BRICK_COURSE / 2
BRICK_LENGTH = 4 * QUARTER_BRICK
CUT_TOLERANCE = 0.008  # a grid line this close to an opening's edge gives way to it
FACE = 0.0
THROUGH = math.inf
SHALLOWEST_BACK = 0.05  # a pocket stops this short of the wall's inside face
BROKEN_FACE = "BrickBroken"
# A broken top changes height at most every half brick. It breaks off in chunks: flat stretches of this length
# (metres) at heights that wander broadly around the line the damage plan gives it, (waves per metre, metres), and
# finely, single bricks up or down a course or two.
TOOTH_STEP = 2 * QUARTER_BRICK
CHUNK_LENGTH = (0.35, 1.1)
CHUNK_WANDER = ((0.45, 0.45), (1.3, 0.2))
TOOTH_COURSES = (-2, 2)
TOOTH_KEPT = 0.55  # share of the half-brick columns that stay on their chunk's line
# Where an opening was cut by the break, the wall above its sill went too: a notch down to it, its sides stepping up
# this steeply (metres up per metre along) from this far past the opening's sides.
NOTCH_STEEPNESS = 2.2
NOTCH_REACH = (0.1, 0.4)
# Corners (owner side, its end, side wall, its end), ends 0 at s = 0 and 1 at s = length.
CORNERS = ((FRONT, 0, LEFT, 1), (FRONT, 1, RIGHT, 0), (BACK, 0, RIGHT, 1), (BACK, 1, LEFT, 0))
SIDE_WALLS = (LEFT, RIGHT)
# Missing bricks: none out on the open wall, only where water worked at the brick: just under a broken top, where frost
# and roots got in (most at the top, none this far below it), and under a sill. There they go in clusters: the share
# is scaled by noise (waves per metre), from this much where it is low to that much more at a cluster's heart.
MISSING_NEAR_TOP = 0.35
NEAR_TOP_METRES = 0.6
MISSING_CLUSTER_SCALE = 1.1
MISSING_CLUSTER_WEIGHT = (0.3, 1.8)
# Most are a brick's face deep (metres), so sky light still reaches their back and it reads as brick, not as a black
# slot; a few went a header deep. A share of them are only a half brick.
MISSING_DEPTH = (0.03, 0.06)
DEEP_MISSING_DEPTH = 0.11
DEEP_MISSING_SHARE = 0.1
HALF_MISSING_SHARE = 0.35
SPALL_DEPTH = (0.012, 0.03)  # a frost-spalled brick face (detailed build only, for the bake)
# The brick around a missing one lost its edges (detailed build only, for the bake): each neighbouring cell this
# often, this deep (metres); and grit and moss gathered in the hole's bottom, lumps this long, high and deep as shares
# of the hole, moss in this share of them.
EDGE_CHIP_CHANCE = 0.45
EDGE_CHIP_DEPTH = (0.008, 0.02)
HOLE_GRIT = (0.8, 0.35, 0.8)
HOLE_MOSS_SHARE = 0.4
# Below a sill the rain running off it and the frost after it loosened the brick: this much is missing there (before
# the clusters), over this far down and this far past the sill's ends.
UNDER_SILL_MISSING = 0.12
UNDER_SILL = (0.65, 0.25)
# The shell crater: a dish stepping down brick by brick to a hole through the wall, its rim ragged and spalled.
CRATER_DEPTH = 0.34
CRATER_THROUGH = 0.3  # share of the radius blown clean through
CRATER_RIM = 1.4
CRATER_RIM_SPALL = (0.02, 0.06)
CRATER_RAGGEDNESS = 0.28
CRACK_DEPTH = 0.24
CRACK_NARROWEST = 0.35  # a crack's width at its far end, as a share of its widest
CRACK_LOOSE_BRICK = 0.22  # chance per step that a brick beside the crack has dropped out
# Small holes through a standing wall, where a few bricks of every leaf fell out (radius, metres), their edges
# crumbled; patches where frost took the brick's face off, one brick deep at most (radii along and up, metres).
SMALL_HOLE_RADIUS = (0.09, 0.22)
SMALL_HOLE_EDGE = 1.9  # out to this share of its radius the brick around it has dropped out too
FACE_LOSS_RADII = ((0.3, 0.75), (0.2, 0.5))
FACE_LOSS_DEPTH = (0.03, 0.11)
BLOB_RAGGEDNESS = 0.35
SPOT_ATTEMPTS = 30
SPOT_CLEARANCE = 0.12  # a hole or patch keeps this far off dressed stone and openings
# Scars: each pit a half brick or a brick, this deep (metres), most of them near the spray's middle.
SCAR_DEPTH = (0.02, 0.05)
SCAR_WHOLE_BRICK = 0.35
# A rotted lintel lets the brick above an opening drop in a stepped V this high (metres) above the arch.
LINTEL_DROP_HEIGHT = (0.45, 0.8)
LINTEL_DROP_REACH = 0.1  # past the opening's sides at the V's foot
LINTEL_DROP_JITTER = 0.26  # each course of the V broke off a little wider or narrower (metres)
LINTEL_DROP_LEAN = 0.18  # the V's top lies off the opening's middle by up to this (metres)


@dataclass(frozen=True)
class WallOutline:
    """How high one wall still stands along its length: (s0, s1, top) stretches from its left corner to its right."""

    stretches: tuple
    eaves: float

    @cached_property
    def _starts(self):
        return [s0 for s0, _, _ in self.stretches]

    def top_at(self, s):
        k = min(max(bisect.bisect_right(self._starts, s) - 1, 0), len(self.stretches) - 1)
        return self.stretches[k][2]

    def lowest_over(self, s0, s1):
        """The lowest top over s0 to s1; past the wall's ends, its top at the nearer end."""
        tops = [top for a, b, top in self.stretches if b > s0 and a < s1]
        return min(tops) if tops else self.top_at((s0 + s1) / 2)

    @property
    def cuts(self):
        """Where the top changes height."""
        return [a1 for (_, a1, top_a), (_, _, top_b) in zip(self.stretches, self.stretches[1:]) if top_a != top_b]

    def is_broken_at(self, s):
        return self.top_at(s) < self.eaves


def course_line(h):
    """The nearest bed joint of the brick scan."""
    return COURSE_OFFSET + round((h - COURSE_OFFSET) / BRICK_COURSE) * BRICK_COURSE


def wall_outlines(sides, plan, eaves, pier, notches=None):
    """Every wall's outline from the damage plan: the corner's break and the lost wall tops, made ragged and stepped
    in brick courses; pier: how far a corner's own top reaches along each wall from it; notches: per side, the
    openings the break cut through, whose wall fell down to their sills."""
    columns = {side.index: pier_columns(side.length, pier) for side in sides}
    tops = {}
    for side in sides:
        line = TopLine(side, plan, eaves)
        tops[side.index] = [line.stepped_at((s0 + s1) / 2) for s0, s1 in columns[side.index]]
        for opening in (notches or {}).get(side.index, ()):
            tops[side.index] = [min(top, notch_top(side, opening, (s0 + s1) / 2)) for (s0, s1), top in
                                zip(columns[side.index], tops[side.index])]
    for owner, owner_end, other, other_end in CORNERS:
        corner_top = tops[owner][0 if owner_end == 0 else -1]
        tops[other][0 if other_end == 0 else -1] = corner_top
    return {side.index: WallOutline(merged(columns[side.index], tops[side.index]), eaves) for side in sides}


def pier_columns(length, pier):
    """A column for each corner's pier and half-brick columns between them."""
    count = max(1, round((length - 2 * pier) / TOOTH_STEP))
    inner = [pier + (length - 2 * pier) * k / count for k in range(count + 1)]
    edges = [0.0, *inner, length]
    return list(zip(edges, edges[1:]))


def merged(columns, tops):
    stretches = []
    for (s0, s1), top in zip(columns, tops):
        if stretches and stretches[-1][2] == top:
            stretches[-1] = (stretches[-1][0], s1, top)
        else:
            stretches.append((s0, s1, top))
    return tuple(stretches)


def chunk_edges(side):
    """Where the chunks a broken top fell away in begin, along a wall."""
    edges, s, k = [0.0], 0.0, 0
    low, high = CHUNK_LENGTH
    while s < side.length:
        s += low + (high - low) * chance(side.index, k, 201)
        edges.append(s)
        k += 1
    return edges


class TopLine:
    """A wall's top as the damage plan has it (the corner's stepped break, and the wall top lost under the fallen
    roof, whichever is lower), and made ragged: in chunks, wandering, a brick up or down."""

    def __init__(self, side, plan, eaves):
        self.side = side
        self.eaves = eaves
        self.breaks = plan.corner_breaks.get(side.index)
        self.losses = plan.wall_tops.get(side.index)
        self.chunks = chunk_edges(side)

    def planned_at(self, s):
        top = self.eaves
        if self.breaks:
            from_corner = s if self.side.index == FRONT else self.side.length - s
            top = min(top, interpolate(self.breaks, from_corner, self.eaves))
        if self.losses:
            top = min(top, self.eaves - lost_off_top(self.losses, s))
        return top

    def stepped_at(self, s):
        """The top at s: the planned line at the middle of the chunk s is in, wandering, a brick up or down, on a
        bed joint."""
        if self.planned_at(s) >= self.eaves:
            return self.eaves
        k = bisect.bisect_right(self.chunks, s) - 1
        middle = (self.chunks[k] + self.chunks[min(k + 1, len(self.chunks) - 1)]) / 2
        index = self.side.index
        seed = Vector((0.0, index * 7.31, 3.7))
        line = self.planned_at(middle) + sum(metres * noise.noise(seed + Vector((middle * waves, 0.0, 0.0)))
                                             for waves, metres in CHUNK_WANDER)
        low, high = TOOTH_COURSES
        brick = round(s / TOOTH_STEP)
        tooth = 0 if chance(index, brick, 202) < TOOTH_KEPT else round(low + (high - low) * chance(index, brick, 203))
        top = course_line(line) + tooth * BRICK_COURSE
        return self.eaves if top > self.eaves - BRICK_COURSE / 2 else top


def notch_top(side, opening, s):
    """The top of a wall where the break took the brick above an opening down to its sill."""
    key = (side.index, round(opening.s * 100), round(opening.bottom * 100))
    reach_left = NOTCH_REACH[0] + (NOTCH_REACH[1] - NOTCH_REACH[0]) * chance(*key, 211)
    reach_right = NOTCH_REACH[0] + (NOTCH_REACH[1] - NOTCH_REACH[0]) * chance(*key, 212)
    outside = max(opening.left - reach_left - s, s - opening.right - reach_right, 0.0)
    return course_line(opening.bottom - BRICK_COURSE + NOTCH_STEEPNESS * outside)


def interpolate(points, x, beyond):
    """Linear along (x, value) points; the first value before them, `beyond` after them."""
    if x <= points[0][0]:
        return points[0][1]
    for (x0, v0), (x1, v1) in zip(points, points[1:]):
        if x <= x1:
            return v0 + (v1 - v0) * (x - x0) / (x1 - x0)
    return beyond


def lost_off_top(losses, s, ramp=0.5):
    """How much a wall lost off its top at s: the plan's losses, easing to nothing over `ramp` past their end."""
    last_s, last_loss = losses[-1]
    if s > last_s:
        return last_loss * max(0.0, 1.0 - (s - last_s) / ramp)
    return interpolate(losses, s, 0.0)


def chance(*keys):
    """A fixed number in [0, 1) for these whole numbers: the same in both builds and on every run."""
    value = 2166136261
    for key in keys:
        value = ((value ^ (key & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    value ^= value >> 15
    value = (value * 2246822519) & 0xFFFFFFFF
    value ^= value >> 13
    return value / 2 ** 32


def grid_lines(low, high, step, phase, cuts):
    regular = [phase + k * step for k in range(math.ceil((low - phase) / step), math.floor((high - phase) / step) + 1)]
    inside = [cut for cut in cuts if low < cut < high]
    kept = [v for v in regular if low < v < high and all(abs(v - cut) > CUT_TOLERANCE for cut in inside)]
    return sorted({low, high, *kept, *inside})


def midpoints(lines):
    return [(a + b) / 2 for a, b in zip(lines, lines[1:])]


class WallGrid:
    """One wall's cells: columns along it, rows up it; thickness_at(h) is the wall's thickness at height h."""

    def __init__(self, side, outline, cuts, thickness_at):
        cuts_s, cuts_h = cuts
        self.side = side
        self.outline = outline
        self.ss = grid_lines(0.0, side.length, QUARTER_BRICK, 0.0, [*cuts_s, *outline.cuts])
        self.hs = grid_lines(0.0, outline.eaves, CELL_UP, COURSE_OFFSET, cuts_h)
        self.cs, self.ch = midpoints(self.ss), midpoints(self.hs)
        self.thickness = [thickness_at(h) for h in self.ch]
        self.cells = [[FACE] * len(self.ch) for _ in self.cs]
        # Every face looking up out of the brick, as it is built: (s0, s1, h, shallow, deep, is_open_above), where
        # dust and leaves gather and plants take root.
        self.ledges = []
        self.missing = []  # (s0, s1, h0, h1) of every missing brick (kit.broken_wall.carve_missing_bricks)
        is_side_wall = side.index in SIDE_WALLS
        self.pier = [[is_side_wall and not t < s < side.length - t for t in self.thickness] for s in self.cs]
        for i, s in enumerate(self.cs):
            top = outline.top_at(s)
            for j, h in enumerate(self.ch):
                if h > top:
                    self.cells[i][j] = THROUGH

    def columns(self, s0, s1):
        """Columns whose middle lies in [s0, s1), or the one under its middle if it is narrower than a column."""
        first, last = bisect.bisect_left(self.cs, s0), bisect.bisect_left(self.cs, s1)
        if first == last:
            k = bisect.bisect_left(self.ss, (s0 + s1) / 2) - 1
            return range(max(k, 0), min(k + 1, len(self.cs)))
        return range(first, last)

    def rows(self, h0, h1):
        first, last = bisect.bisect_left(self.ch, h0), bisect.bisect_left(self.ch, h1)
        if first == last:
            k = bisect.bisect_left(self.hs, (h0 + h1) / 2) - 1
            return range(max(k, 0), min(k + 1, len(self.ch)))
        return range(first, last)

    def carve(self, rect, depth):
        """Takes the brick out of rect (s0, s1, h0, h1) to this depth (THROUGH: all of it); never shallower than a
        cell already is, never in a corner that belongs to the other wall."""
        s0, s1, h0, h1 = rect
        for i in self.columns(s0, s1):
            for j in self.rows(h0, h1):
                cell = self.cells[i][j]
                if self.pier[i][j]:
                    continue
                limit = depth if depth == THROUGH else round(min(depth, self.thickness[j] - SHALLOWEST_BACK), 2)
                self.cells[i][j] = max(cell, limit)

    def depth_of(self, cell, j):
        return self.thickness[j] if cell == THROUGH else cell

    def build(self, mesh):
        """The wall's outside: its face, sunk where bricks are lost, and the broken faces between; returns the faces."""
        side = self.side

        def standing_depth(i, j):
            cell = self.cells[i][j]
            return None if cell == THROUGH else cell

        faces = []
        for i0, i1, j0, j1, depth in self.rectangles(standing_depth):
            material = "Brick" if depth == FACE else BROKEN_FACE
            faces.append(side.quad(mesh, self.ss[i0], self.ss[i1], self.hs[j0], self.hs[j1], -depth, material))
        return faces + self._build_edges_along(mesh) + self._build_edges_up(mesh)

    def build_inside(self, mesh, span, material):
        """The wall's inside face over a storey's heights (span): one face per run of cells with brick behind them,
        between the corners' thickness."""
        side, length = self.side, self.side.length

        def has_brick(i, j):
            t = self.thickness[j]
            if span[0] < self.ch[j] < span[1] and t < self.cs[i] < length - t:
                return self.cells[i][j] != THROUGH or None
            return None

        for i0, i1, j0, j1, _ in self.rectangles(has_brick):
            d = -self.thickness[j0]
            corners = [side.point(s, h, d) for s, h in ((self.ss[i0], self.hs[j0]), (self.ss[i1], self.hs[j0]),
                                                        (self.ss[i1], self.hs[j1]), (self.ss[i0], self.hs[j1]))]
            mesh.poly(corners, material, tuple(-side.outward))

    def through_holes(self):
        """(s0, s1, h0, h1) of every hole through the wall below its top."""
        tops = [self.outline.top_at(s) for s in self.cs]

        def is_hole(i, j):
            return (self.cells[i][j] == THROUGH and self.ch[j] < tops[i]) or None

        return [(self.ss[i0], self.ss[i1], self.hs[j0], self.hs[j1])
                for i0, i1, j0, j1, _ in self.rectangles(is_hole)]

    def rectangles(self, key_of):
        """The cells, merged greedily into rectangles (i0, i1, j0, j1, key) of equal key_of(i, j), end exclusive;
        cells whose key is None are left out."""
        n, m = len(self.cs), len(self.ch)
        keys = [[key_of(i, j) for j in range(m)] for i in range(n)]
        taken = [[False] * m for _ in range(n)]
        result = []
        for i in range(n):
            for j in range(m):
                key = keys[i][j]
                if key is None or taken[i][j]:
                    continue
                j1 = j + 1
                while j1 < m and not taken[i][j1] and keys[i][j1] == key:
                    j1 += 1
                i1 = i + 1
                while i1 < n and all(not taken[i1][k] and keys[i1][k] == key for k in range(j, j1)):
                    i1 += 1
                for a in range(i, i1):
                    for k in range(j, j1):
                        taken[a][k] = True
                result.append((i, i1, j, j1, key))
        return result

    def _edge(self, a, b, j):
        """The face between cell a and cell b (both on row j's thickness): (shallow, deep, +1 if b is the deeper)."""
        da, db = self.depth_of(a, j), self.depth_of(b, j)
        if da == db:
            return None
        return (min(da, db), max(da, db), 1 if db > da else -1)

    def _build_edges_along(self, mesh):
        """Faces across the wall between neighbouring columns of different depth."""
        side = self.side
        faces = []
        for i in range(len(self.cs) - 1):
            runs = []
            for j in range(len(self.ch)):
                both_pier = self.pier[i][j] and self.pier[i + 1][j]
                key = None if both_pier else self._edge(self.cells[i][j], self.cells[i + 1][j], j)
                extend_runs(runs, key, j)
            s = self.ss[i + 1]
            for (shallow, deep, sign), j0, j1 in runs:
                h0, h1 = self.hs[j0], self.hs[j1]
                corners = [side.point(s, h0, -shallow), side.point(s, h1, -shallow), side.point(s, h1, -deep),
                           side.point(s, h0, -deep)]
                faces.append(mesh.poly(corners, BROKEN_FACE, tuple(side.along * sign)))
        return faces

    def _build_edges_up(self, mesh):
        """Faces across the wall between cells of different depth one above the other, and on the wall's top."""
        side = self.side
        m = len(self.ch)
        faces = []
        for j in range(m):
            runs = []
            for i in range(len(self.cs)):
                above = self.cells[i][j + 1] if j + 1 < m else THROUGH
                if self.pier[i][j] or (j + 1 < m and self.pier[i][j + 1]):
                    key = None
                else:
                    below = self.cells[i][j]
                    # A face across a hole spans the thickness of the brick it is the top or bottom of.
                    row = j + 1 if below == THROUGH and j + 1 < m else j
                    key = self._edge(below, above, row)
                extend_runs(runs, key, i)
            h = self.hs[j + 1]
            for (shallow, deep, sign), i0, i1 in runs:
                s0, s1 = self.ss[i0], self.ss[i1]
                if sign > 0:
                    is_open = j + 1 >= m or self.cells[i0][j + 1] == THROUGH
                    self.ledges.append((s0, s1, h, shallow, deep, is_open))
                corners = [side.point(s0, h, -shallow), side.point(s1, h, -shallow), side.point(s1, h, -deep),
                           side.point(s0, h, -deep)]
                faces.append(mesh.poly(corners, BROKEN_FACE, (0, 0, sign)))
        return faces


def extend_runs(runs, key, k):
    """Adds cell k to the run of equal keys before it, or starts a run; runs: [key, first, end] lists."""
    if key is None:
        return
    if runs and runs[-1][0] == key and runs[-1][2] == k:
        runs[-1][2] = k + 1
    else:
        runs.append([key, k, k + 1])


def bricks(length, low, high):
    """(course, index, (s0, s1, h0, h1)) of every brick in stretcher bond along a wall between two heights."""
    first = math.floor((low - COURSE_OFFSET) / BRICK_COURSE)
    last = math.ceil((high - COURSE_OFFSET) / BRICK_COURSE)
    for course in range(first, last):
        h0 = COURSE_OFFSET + course * BRICK_COURSE
        offset = (course % 2) * BRICK_LENGTH / 2
        for index in range(-1, math.ceil(length / BRICK_LENGTH) + 1):
            s0 = offset + index * BRICK_LENGTH
            s1 = s0 + BRICK_LENGTH
            if s1 > 0.0 and s0 < length:
                yield course, index, (max(s0, 0.0), min(s1, length), max(h0, low), min(h0 + BRICK_COURSE, high))


def centre_of(rect):
    s0, s1, h0, h1 = rect
    return (s0 + s1) / 2, (h0 + h1) / 2


def is_covered(point, rects):
    s, h = point
    return any(s0 < s < s1 and h0 < h < h1 for s0, s1, h0, h1 in rects)


@dataclass(frozen=True)
class WallWear:
    """What a century took out of one wall beyond what the damage plan names: masonry: (s0, s1, h0, h1) areas behind
    dressed stone (quoins, surrounds, cornice), where a missing brick would never show; sills: (s0, s1, h) of every
    sill rain ran off; low: the plinth's top, below which nothing is carved; spalled_share: the share of brick faces
    frost has spalled; small_holes and face_losses: how many of each the wall has (a range)."""

    masonry: tuple
    sills: tuple
    low: float
    spalled_share: float
    small_holes: tuple = (0, 0)
    face_losses: tuple = (0, 0)


def carve_missing_bricks(grid, wear):
    """Bricks out in small clusters just under a broken top and under the sills, mostly a face deep; their
    neighbours' edges chipped (detailed build). Frost-spalled faces elsewhere (detailed build)."""
    side, outline = grid.side, grid.outline
    for course, index, rect in bricks(side.length, wear.low, outline.eaves):
        s, h = centre_of(rect)
        if is_covered((s, h), wear.masonry) or h > outline.top_at(s):
            continue
        key = (side.index, course, index)
        roll = chance(*key, 1)
        share = missing_share(grid, wear, (s, h))
        if roll < share:
            hole = missing_part(rect, key)
            grid.carve(hole, missing_depth(key))
            grid.missing.append(hole)
            if state.fidelity.is_detailed:
                chip_edges(grid, hole, key)
        elif state.fidelity.is_detailed and roll < share + wear.spalled_share:
            low, high = SPALL_DEPTH
            grid.carve(rect, low + (high - low) * chance(*key, 3))


def missing_share(grid, wear, at):
    """The chance that the brick at (s, h) fell out: only under a broken top and under a sill, in clusters."""
    s, h = at
    outline = grid.outline
    share = 0.0
    below, reach = UNDER_SILL
    if any(s0 - reach < s < s1 + reach and sill - below < h < sill for s0, s1, sill in wear.sills):
        share += UNDER_SILL_MISSING
    if outline.is_broken_at(s):
        share += MISSING_NEAR_TOP * max(0.0, 1.0 - (outline.top_at(s) - h) / NEAR_TOP_METRES)
    if share == 0.0:
        return 0.0
    cluster = noise.noise(Vector((s * MISSING_CLUSTER_SCALE, h * MISSING_CLUSTER_SCALE, grid.side.index * 3.1)))
    low, high = MISSING_CLUSTER_WEIGHT
    return share * (low + (high - low) * min(max(cluster + 0.5, 0.0), 1.0))


def missing_part(rect, key):
    """The whole brick, or one of its halves."""
    s0, s1, h0, h1 = rect
    if chance(*key, 4) >= HALF_MISSING_SHARE or s1 - s0 < BRICK_LENGTH * 0.75:
        return rect
    middle = (s0 + s1) / 2
    return (s0, middle, h0, h1) if chance(*key, 5) < 0.5 else (middle, s1, h0, h1)


def missing_depth(key):
    if chance(*key, 2) < DEEP_MISSING_SHARE:
        return DEEP_MISSING_DEPTH
    low, high = MISSING_DEPTH
    return low + (high - low) * chance(*key, 6)


def chip_edges(grid, hole, key):
    """Knocks the edges off the brick around a hole: the neighbouring cells, each by its own shallow depth."""
    s0, s1, h0, h1 = hole
    up, along = CELL_UP, QUARTER_BRICK
    neighbours = [(s0 - along, s0, h0, h1), (s1, s1 + along, h0, h1),
                  (s0, s1, h0 - up, h0), (s0, s1, h1, h1 + up)]
    low, high = EDGE_CHIP_DEPTH
    for k, rect in enumerate(neighbours):
        if chance(*key, 10 + k) < EDGE_CHIP_CHANCE:
            grid.carve(rect, low + (high - low) * chance(*key, 20 + k))


def strew_hole_grit(mesh, grid):
    """Grit and moss in the bottoms of the missing bricks (detailed build only: the bake carries them)."""
    if not state.fidelity.is_detailed:
        return
    side = grid.side
    length, height, depth = HOLE_GRIT
    for k, (s0, s1, h0, h1) in enumerate(grid.missing):
        i, j = grid.columns(s0, s1)[0], grid.rows(h0, h1)[0]
        hole_depth = grid.cells[i][j]
        if hole_depth == THROUGH or hole_depth <= 0.0:
            continue
        key = (side.index, k, round(s0 * 100), 431)
        along, out, up = (s1 - s0) * length, hole_depth * depth, (h1 - h0) * height
        centre = side.point((s0 + s1) / 2, h0 + up * 0.3, -hole_depth / 2)
        size = side.along * along + side.outward * out + Vector((0.0, 0.0, up))
        material = "MossClump" if chance(*key, 1) < HOLE_MOSS_SHARE else "Grit"
        mesh.lump(centre, Vector([abs(c) for c in size]), material)


def count_of(span, key):
    low, high = span
    return low + int((high - low + 1) * chance(*key)) if high > low else low


def free_spot(grid, wear, size, key):
    """A spot (s, h) on the standing wall, size (along, up) clear of dressed stone, openings and holes, or None."""
    side, outline = grid.side, grid.outline
    along, up = size[0] + SPOT_CLEARANCE, size[1] + SPOT_CLEARANCE
    for attempt in range(SPOT_ATTEMPTS):
        s = along + (side.length - 2 * along) * chance(*key, attempt, 1)
        top = outline.lowest_over(s - along, s + along)
        if top - wear.low < 2 * up:
            continue
        h = wear.low + up + (top - wear.low - 2 * up) * chance(*key, attempt, 2)
        box = (s - along, s + along, h - up, h + up)
        clear = not any(a0 < box[1] and box[0] < a1 and b0 < box[3] and box[2] < b1
                        for a0, a1, b0, b1 in wear.masonry)
        cells = [grid.cells[i][j] for i in grid.columns(box[0], box[1]) for j in grid.rows(box[2], box[3])]
        if clear and all(cell != THROUGH for cell in cells):
            return s, h
    return None


def carve_blob(grid, blob, depth_of):
    """Carves the bricks of a ragged ellipse; blob: its middle (s, h), radii (along, up) and a whole-number key;
    depth_of(x, roll): the depth for a brick x of the way out (1 at the ellipse's edge, more beyond it, drawn on roll),
    or None to leave it."""
    (s, h), (along, up), key = blob
    reach = 2.0
    for course, index, rect in bricks(grid.side.length, h - up * reach, h + up * reach):
        bs, bh = centre_of(rect)
        angle = math.atan2((bh - h) / up, (bs - s) / along)
        ragged = 1.0 + BLOB_RAGGEDNESS * noise.noise(Vector((math.cos(angle) * 1.5, math.sin(angle) * 1.5, key % 97)))
        x = math.hypot((bs - s) / along, (bh - h) / up) / ragged
        depth = depth_of(x, chance(grid.side.index, course, index, key))
        if depth is not None:
            grid.carve(rect, depth)


def carve_small_holes(grid, wear):
    """A few small holes right through a standing wall, their edges crumbled back a brick."""
    side = grid.side.index
    for k in range(count_of(wear.small_holes, (side, 401))):
        low, high = SMALL_HOLE_RADIUS
        radius = low + (high - low) * chance(side, k, 402)
        spot = free_spot(grid, wear, (radius * SMALL_HOLE_EDGE, radius * SMALL_HOLE_EDGE), (side, k, 403))
        if spot is None:
            continue

        def depth_of(x, roll):
            if x < 1.0:
                return THROUGH
            if x < SMALL_HOLE_EDGE and roll < 0.7:
                return DEEP_MISSING_DEPTH if roll < 0.25 else MISSING_DEPTH[1]
            return None

        carve_blob(grid, (spot, (radius * 1.4, radius), side * 1000 + k + 404), depth_of)


def carve_face_losses(grid, wear):
    """Patches where frost took the face off the brick: a shallow, uneven recess, a brick deep in places."""
    side = grid.side.index
    for k in range(count_of(wear.face_losses, (side, 411))):
        (along_low, along_high), (up_low, up_high) = FACE_LOSS_RADII
        radii = (along_low + (along_high - along_low) * chance(side, k, 412),
                 up_low + (up_high - up_low) * chance(side, k, 413))
        spot = free_spot(grid, wear, radii, (side, k, 414))
        if spot is None:
            continue
        low, high = FACE_LOSS_DEPTH

        def depth_of(x, roll):
            if x < 1.0 and roll < 0.92:
                return low + (high - low) * roll ** 2
            return None

        carve_blob(grid, (spot, radii, side * 1000 + k + 415), depth_of)


def carve_scars(grid, scars, masonry):
    """A spray of shallow pits, most near its middle, none in dressed stone (masonry: the areas it covers)."""
    side = grid.side.index
    for k in range(scars.pits):
        key = (side, round(scars.s * 100), k, 421)
        r = scars.radius * chance(*key, 1) ** 1.4
        angle = math.tau * chance(*key, 2)
        s, h = scars.s + r * math.cos(angle), scars.h + r * math.sin(angle) * 0.8
        if is_covered((s, h), masonry) or not 0.0 < s < grid.side.length:
            continue
        length = BRICK_LENGTH if chance(*key, 3) < SCAR_WHOLE_BRICK else BRICK_LENGTH / 2
        low, high = SCAR_DEPTH
        bed = course_line(h - BRICK_COURSE / 2)
        s0 = math.floor(s / (BRICK_LENGTH / 2)) * BRICK_LENGTH / 2
        grid.carve((s0, s0 + length, bed, bed + BRICK_COURSE), low + (high - low) * chance(*key, 4))


def carve_crater(grid, crater):
    """A dish of brick stepping down to a hole the shell blew through the wall, its rim ragged and spalled."""
    side = grid.side
    reach = crater.radius * CRATER_RIM * (1.0 + CRATER_RAGGEDNESS)
    for course, index, rect in bricks(side.length, crater.h - reach, crater.h + reach):
        s, h = centre_of(rect)
        angle = math.atan2(h - crater.h, s - crater.s)
        ragged = 1.0 + CRATER_RAGGEDNESS * noise.noise(Vector((math.cos(angle) * 1.7, math.sin(angle) * 1.7, 4.2)))
        x = math.hypot(s - crater.s, h - crater.h) / (crater.radius * ragged)
        roll = chance(side.index, course, index, 7)
        if x < CRATER_THROUGH:
            grid.carve(rect, THROUGH)
        elif x < 1.0:
            grid.carve(rect, max(MISSING_DEPTH[0], CRATER_DEPTH * (1.0 - x ** 1.7) * (0.8 + 0.4 * roll)))
        elif x < CRATER_RIM and roll < 0.5:
            low, high = CRATER_RIM_SPALL
            grid.carve(rect, low + (high - low) * chance(side.index, course, index, 8))


def carve_crack(grid, crack):
    """A stair-step crack down its path, narrowing from its cause, with a brick out beside it here and there."""
    path = crack.path
    segments = list(zip(path, path[1:]))
    for k, ((s0, h0), (s1, h1)) in enumerate(segments):
        along = k / max(1, len(segments) - 1)
        half = crack.width * (1.0 - (1.0 - CRACK_NARROWEST) * along) / 2
        rect = (min(s0, s1) - half, max(s0, s1) + half, min(h0, h1) - half, max(h0, h1) + half)
        grid.carve(rect, CRACK_DEPTH * (1.0 - 0.5 * along))
        if chance(grid.side.index, k, len(path), 11) < CRACK_LOOSE_BRICK * (1.0 - along):
            sign = 1 if chance(grid.side.index, k, len(path), 12) < 0.5 else -1
            s = (s0 + s1) / 2 + sign * BRICK_LENGTH / 2
            h = course_line(min(h0, h1))
            grid.carve((s - BRICK_LENGTH / 2, s + BRICK_LENGTH / 2, h, h + BRICK_COURSE), DEEP_MISSING_DEPTH)


def carve_lintel_drop(grid, opening):
    """The brick over a rotted lintel, dropped in a stepped V above the opening."""
    key = (grid.side.index, round(opening.s * 100), round(opening.bottom * 100))
    low, high = LINTEL_DROP_HEIGHT
    height = low + (high - low) * chance(*key, 13)
    base = course_line(opening.top)
    half_foot = opening.width / 2 + LINTEL_DROP_REACH
    lean = LINTEL_DROP_LEAN * (2 * chance(*key, 16) - 1)
    h, course = base, 0
    while h < base + height:
        rise = (h - base) / height
        half = half_foot * (1.0 - rise)
        middle = opening.s + lean * rise
        left = half + LINTEL_DROP_JITTER * (chance(*key, course, 14) - 0.5)
        right = half + LINTEL_DROP_JITTER * (chance(*key, course, 15) - 0.5)
        if left + right > QUARTER_BRICK:
            grid.carve((middle - left, middle + right, h, h + BRICK_COURSE), THROUGH)
        h += BRICK_COURSE
        course += 1


# Opt-in (rag_break): a broken top does not stop on the brick grid. Brick snaps off mid-length and frost rounds what is
# left, so every corner near the break is moved off the grid by a smooth field: along the wall by up to this much and
# down by up to that (metres), fading out this far below the break, and gone this close to a corner, where the other
# wall's face meets it. Waves per metre along and up the wall: fine along it, so each brick end breaks its own way,
# broad up it, so a corner never passes the one below it.
RAGGED_ALONG = 0.025
RAGGED_DROP = 0.05
RAGGED_DEPTH = 0.3
RAGGED_CORNER_FADE = 0.25
RAGGED_WAVES = (11.0, 3.0)
# The outer arris of the break, worn back into the wall (metres), on the face and anything this shallow behind it.
RAGGED_CHAMFER = (0.02, 0.03)
RAGGED_SHALLOW = 0.04
ON_EDGE = 1e-5
SPLIT_BUCKET = 0.1  # metres: the cells corners are sorted into while looking for corners lying on another face's edge
# Loose pieces left lying on a broken top (per metre of it), some tipped over its outer edge, half sunk in the grit; a
# share of them are weathered brick ends (BrickBroken), the rest terracotta, as kit.rubble. Few are whole: (length,
# width, thickness) and the share of the pieces of that size; halves and bats lean on the whole ones' sizes.
LOOSE_PER_METRE = (5, 10)
LOOSE_PIECES = (((4 * QUARTER_BRICK, 0.105, 0.065), 0.15), ((2 * QUARTER_BRICK, 0.105, 0.065), 0.35),
                ((0.13, 0.1, 0.06), 0.25), ((0.08, 0.07, 0.05), 0.25))
# Every piece broke off somewhere: its far end snapped on a slant (up to this much along per unit across), its sides
# a little off square (this share of its size) and up to this many corners knocked off, this far back (metres).
LOOSE_SNAP_SLANT = 0.6
LOOSE_SKEW = 0.08
LOOSE_CHIPS = 2
LOOSE_CHIP = (0.012, 0.03)
# Crumbs of brick and mortar between them (detailed build only, for the bake): this many per metre, this big (metres).
CRUMBS_PER_METRE = 14
CRUMB_SIZE = (0.025, 0.06)
LOOSE_BROKEN_SHARE = 0.35
LOOSE_TIPPED_SHARE = 0.25
LOOSE_TIP = 0.45  # how far a tipped piece leans out over the edge (rise per unit along it)
LOOSE_SINK = 0.3  # share of a piece's thickness in the grit


class RaggedBreak:
    """The smooth field that knocks a wall's broken top off its brick grid (kit.broken_wall.rag_break)."""

    def __init__(self, grid):
        self.grid = grid
        self.side = grid.side
        self.corner_clear = max(grid.thickness)
        self.chamfer = RAGGED_CHAMFER[0] + (RAGGED_CHAMFER[1] - RAGGED_CHAMFER[0]) * chance(self.side.index, 231)

    def frame(self, co):
        """(s, h, d) of a world point in the wall's frame."""
        offset = co - self.side.origin
        return offset.dot(self.side.along), co.z, offset.dot(self.side.outward)

    def weight(self, s, h):
        """1 on the break, fading to 0 below it and towards the corners."""
        outline, length = self.grid.outline, self.side.length
        lowest = min(outline.top_at(s - CUT_TOLERANCE), outline.top_at(s + CUT_TOLERANCE))
        if lowest >= outline.eaves:
            return 0.0
        from_corner = min(s, length - s) - self.corner_clear
        corner = min(max(from_corner / RAGGED_CORNER_FADE, 0.0), 1.0)
        below = max(0.0, lowest - h)
        return corner * max(0.0, 1.0 - below / RAGGED_DEPTH)

    def back_at(self, h):
        """The wall's inside face at height h (its thinner storey's, on a floor line): it is left in place, so the
        rooms' inside faces still meet it."""
        last = len(self.grid.thickness) - 1
        j = min(max(bisect.bisect_left(self.grid.hs, h), 1), last + 1)
        rows = [k for k in (j - 1, j) if k <= last]
        return min(self.grid.thickness[k] for k in rows)

    def offset(self, co):
        """How far a corner of the wall moves (world vector), or None if it stays."""
        s, h, d = self.frame(co)
        weight = self.weight(s, h)
        if weight == 0.0 or d < -self.back_at(h) + ON_EDGE:
            return None
        waves_along, waves_up = RAGGED_WAVES
        seed = Vector((s * waves_along, h * waves_up, self.side.index * 5.3))
        along = RAGGED_ALONG * noise.noise(seed)
        drop = RAGGED_DROP * (0.5 + 0.5 * noise.noise(seed + Vector((17.1, 3.3, 0.0))))
        into = self.chamfer if d > -RAGGED_SHALLOW and self.is_on_top(s, h) else 0.0
        return weight * (self.side.along * along - Vector((0.0, 0.0, drop))) - self.side.outward * into

    def is_on_top(self, s, h):
        outline = self.grid.outline
        lowest = min(outline.top_at(s - CUT_TOLERANCE), outline.top_at(s + CUT_TOLERANCE))
        return h >= lowest - ON_EDGE

    def drop_at(self, s, h):
        """How far the break's top surface sank at (s, h), where it was flat."""
        offset = self.offset(self.side.point(s, h, -ON_EDGE * 10))
        return 0.0 if offset is None else -offset.z


def rag_break(mesh, grid, faces):
    """Opt-in for a wall built by grid.build(mesh) (its faces): knocks the corners along its broken top off the brick
    grid and wears its outer arris back, then leaves loose bricks lying on it. Returns the wall's faces."""
    field = RaggedBreak(grid)
    split_t_junctions(faces, lambda co: field.offset(co) is not None)
    verts = {v for face in faces for v in face.verts}
    moves = [(v, field.offset(v.co)) for v in verts]
    for vert, offset in moves:
        if offset is not None:
            vert.co += offset
    scatter_loose_bricks(mesh, grid, field)
    return faces


def split_t_junctions(faces, moves):
    """Splits every edge that has a moving end (moves(co)) at the corners of other faces lying on it, so that when the
    corners move each face still meets its neighbours: the grid's merged faces meet in T-junctions."""
    verts = {v for face in faces for v in face.verts}
    buckets = defaultdict(list)
    for vert in verts:
        buckets[bucket_of(vert.co)].append(vert)
    pending = [edge for edge in {e for face in faces for e in face.edges} if any(moves(v.co) for v in edge.verts)]
    while pending:
        edge = pending.pop()
        start, end = (v.co.copy() for v in edge.verts)
        along = end - start
        on_it = [t for t in (interior_share(vert.co, start, along) for vert in near_segment(buckets, start, end))
                 if t is not None]
        if not on_it:
            continue
        new_edge, _ = bmesh.utils.edge_split(edge, edge.verts[0], min(on_it))
        pending += [edge, new_edge]


def bucket_of(co):
    return tuple(math.floor(c / SPLIT_BUCKET) for c in co)


def near_segment(buckets, start, end):
    low = bucket_of(Vector([min(a, b) for a, b in zip(start, end)]))
    high = bucket_of(Vector([max(a, b) for a, b in zip(start, end)]))
    for x in range(low[0], high[0] + 1):
        for y in range(low[1], high[1] + 1):
            for z in range(low[2], high[2] + 1):
                yield from buckets.get((x, y, z), ())


def interior_share(point, start, along):
    """How far along the segment (0-1) the point lies, if it lies on it strictly between its ends; else None."""
    length_squared = along.length_squared
    if length_squared < ON_EDGE * ON_EDGE:
        return None
    t = (point - start).dot(along) / length_squared
    if t * math.sqrt(length_squared) < ON_EDGE or (1.0 - t) * math.sqrt(length_squared) < ON_EDGE:
        return None
    return t if (start + along * t - point).length < ON_EDGE else None


def break_ledges(grid):
    """The faces looking up out of the brick that make the broken top: (s0, s1, h, shallow, deep)."""
    outline = grid.outline
    return [(s0, s1, h, shallow, deep) for s0, s1, h, shallow, deep, is_open in grid.ledges
            if is_open and outline.is_broken_at((s0 + s1) / 2) and abs(h - outline.top_at((s0 + s1) / 2)) < ON_EDGE]


def scatter_loose_bricks(mesh, grid, field):
    """Loose pieces of brick on the broken top, some tipped over its outer edge, crumbs between them."""
    side = grid.side.index
    low, high = LOOSE_PER_METRE
    density = low + (high - low) * chance(side, 241)
    for k, ledge in enumerate(break_ledges(grid)):
        s0, s1 = ledge[0], ledge[1]
        for n in range(count_along(s1 - s0, density, (side, k, 242))):
            lay_loose_brick(mesh, grid, field, (ledge, (side, k, n, 243)))
        if state.fidelity.is_detailed:
            for n in range(count_along(s1 - s0, CRUMBS_PER_METRE, (side, k, 244))):
                lay_crumb(mesh, grid, field, (ledge, (side, k, n, 245)))


def count_along(length, per_metre, key):
    expected = length * per_metre
    return int(expected) + (1 if chance(*key) < expected % 1.0 else 0)


def loose_piece_size(roll):
    """(length, width, thickness) of a loose piece, drawn by LOOSE_PIECES' shares."""
    for size, share in LOOSE_PIECES:
        if roll < share:
            return size
        roll -= share
    return LOOSE_PIECES[-1][0]


def lay_loose_brick(mesh, grid, field, at):
    """One loose piece on a ledge of the broken top, snapped and chipped. at: the ledge (s0, s1, h, shallow, deep) and
    the piece's key."""
    (s0, s1, h, shallow, deep), key = at
    length, width, thick = loose_piece_size(chance(*key, 1))
    material = BROKEN_FACE if chance(*key, 2) < LOOSE_BROKEN_SHARE else "Terracotta"
    s = s0 + (s1 - s0) * chance(*key, 3)
    is_tipped = chance(*key, 4) < LOOSE_TIPPED_SHARE
    d = -shallow - width / 3 if is_tipped else -(shallow + (deep - shallow) * (0.2 + 0.6 * chance(*key, 5)))
    rest = h - field.drop_at(s, h) + thick * (0.5 - LOOSE_SINK)
    yaw = (chance(*key, 6) - 0.5) * math.pi
    side = grid.side
    direction = side.along * math.cos(yaw) + side.outward * math.sin(yaw)
    centre = side.point(s, rest, d)
    up = Vector((0.0, 0.0, 1.0)) + side.outward * ((LOOSE_TIP if is_tipped else 0.15) * (chance(*key, 7) - 0.3))
    corners = mesh.beam(centre - direction * length / 2, centre + direction * length / 2, (width, thick), material,
                        up=up)
    break_piece(mesh, corners, key)


def break_piece(mesh, corners, key):
    """Makes a crisp box (mesh.beam's corners) a broken piece: its far end snapped on a slant, its sides a little off
    square and a corner or two knocked off. Every face stays flat."""
    start = sum((v.co for v in corners[:4]), Vector()) / 4
    end = sum((v.co for v in corners[4:]), Vector()) / 4
    along = end - start
    across, depth = corners[5].co - corners[4].co, corners[7].co - corners[4].co
    slant = [LOOSE_SNAP_SLANT * (2 * chance(*key, 11 + k) - 1) for k in range(2)]
    for vert in corners[4:]:
        offset = vert.co - end
        vert.co += along.normalized() * (slant[0] * offset.dot(across.normalized()) +
                                         slant[1] * offset.dot(depth.normalized()))
    skew_scale = Matrix.Identity(3)
    for row in range(3):
        for column in range(3):
            skew_scale[row][column] += LOOSE_SKEW * (2 * chance(*key, 20 + 3 * row + column) - 1)
    middle = (start + end) / 2
    for vert in corners:
        vert.co = middle + skew_scale @ (vert.co - middle)
    low, high = LOOSE_CHIP
    chips = int(chance(*key, 30) * (LOOSE_CHIPS + 1))
    for k in range(chips):
        vert = corners[int(chance(*key, 31 + k) * len(corners))]
        if vert.is_valid:
            mesh.chip_corner(vert, low + (high - low) * chance(*key, 35 + k))


def lay_crumb(mesh, grid, field, at):
    """A crumb of brick or mortar on a ledge of the broken top."""
    (s0, s1, h, shallow, deep), key = at
    low, high = CRUMB_SIZE
    size = low + (high - low) * chance(*key, 1)
    s = s0 + (s1 - s0) * chance(*key, 2)
    d = -(shallow + (deep - shallow) * chance(*key, 3))
    centre = grid.side.point(s, h - field.drop_at(s, h) + size * 0.2, d)
    material = "Mortar" if chance(*key, 4) < 0.3 else BROKEN_FACE
    mesh.lump(centre, (size, size * (0.6 + 0.4 * chance(*key, 5)), size * 0.55), material)
