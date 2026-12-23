"""What a century leaves of a room's plaster: large sheets with torn outlines that run on from wall to wall, the
render showing round the paint, both with a real broken edge down to the brick.

A sheet that is held at an end of its wall runs across the joint there: it reaches exactly HELD_FOOT to HELD_TOP on
it, free of noise, so it meets any other held sheet. At an open end no plaster comes within OPEN_END_BARE of the
joint."""
import math
import random
from dataclasses import dataclass

from mathutils import Vector, noise

from kit.patches import Patch, smoothstep

HELD_FOOT, HELD_TOP = 0.5, 2.8
OPEN_END_BARE = 0.065
NOISE_FADE = 0.3  # metres from a held end over which the outline's tearing returns

SURFACE = 0.1  # the paint, from the wall's centre line
RENDER_DEPTH = 0.015  # the render lies this far behind the paint
BACK_DEPTH = 0.031  # and the plaster's edge ends this far behind it, just inside the brick faces
RENDER_SLOT = "PlasterEdge"
CRACK_SLOT = "WallCut"

CELL_X = 0.125 / 3  # the sheet is cut through cells this size; every module length is a whole number of them
CELL_Z = 0.1 / 2

WARP = ((2.3, 0.17), (6.5, 0.075))  # (noise per metre, metres) the outline wanders off its points
JAG = ((11.0, 0.035), (29.0, 0.012))  # its torn, flaking edge
RING_WIDEST = 0.055  # the render showing round the paint: nothing in places, this much in others
RING_MEAN = 0.018
RING_LAYERS = ((3.4, 0.06), (11.0, 0.04))  # (noise per metre, metres) its width wanders
FLAKED = (2.7, 0.36, 0.24)  # (noise per metre, threshold, metres): paint gone inside a sheet, render showing

FLAKE_CHANCE = 0.035
FLAKE_LENGTH = (0.025, 0.07)
FLAKE_LIFT = (0.003, 0.009)
CRACK_WIDTH = 0.011
CRACK_STEPS = 5  # pieces between two courses of a crack, so that it never runs dead straight
CRACK_WANDER = 0.022  # how far a piece's end strays sideways
CRACK_TIP_WIDTH = 0.2  # of the width, at both ends of a crack
HOLE_RAGGEDNESS = ((2.4, 0.13), (7.0, 0.07), (19.0, 0.025))  # (noise per metre, metres) of the plaster torn back round a hole
HIDDEN_MARGIN = 0.07
TEAR_LEAST = 0.015  # plaster stands back at least this far from where the bricks have gone
TEAR_LAYERS = ((2.1, 0.16), (6.0, 0.09), (17.0, 0.025))  # (noise per metre, metres) it has torn back further
AREA_MINIMUM = 1e-6

X, Z, PAINT, RENDER = range(4)
CUT = "cut"


@dataclass(frozen=True)
class Sheet:
    """The plaster left on one face. lower, upper: (x, height above the floor) points across the wall that bound the
    big sheet (none: there is no sheet). held: whether it runs on across the -X and the +X joint. insets: how far an
    open end's torn edge stands off the joint, and its lean per metre of height. bites: torn out of the sheet.
    scraps: small leftovers on the bare wall. holes: nothing at all is left within these, torn back to either side of
    their outline. breaks: where the bricks have gone: the plaster stands back from these unevenly and never over them."""

    lower: tuple = ()
    upper: tuple = ()
    held: tuple = (False, False)
    insets: tuple = ((0.2, 0.0), (0.2, 0.0))
    bites: tuple = ()
    scraps: tuple = ()
    holes: tuple = ()
    breaks: tuple = ()


def _interpolated(points, x):
    for (x0, z0), (x1, z1) in zip(points, points[1:]):
        if x <= x1:
            return z0 + (z1 - z0) * min(max((x - x0) / (x1 - x0), 0.0), 1.0)
    return points[-1][1]


class SheetField:
    """At (x, height above the floor): how far inside the paint's edge and the render's edge a point lies."""

    def __init__(self, sheet, length, seed):
        self.sheet, self.half, self.seed = sheet, length / 2, seed

    def _noise_share(self, x):
        """0 at a held joint, where neighbours must agree, 1 away from it."""
        distances = [d for d, is_held in zip((x + self.half, self.half - x), self.sheet.held) if is_held]
        return smoothstep(0.0, NOISE_FADE, min(distances)) if distances else 1.0

    def _noise(self, x, z, layers, offset):
        return sum(noise.noise(Vector((x * frequency + self.seed, z * frequency, offset))) * metres
                   for frequency, metres in layers)

    def at(self, x, z):
        share = self._noise_share(x)
        warped = (x + self._noise(x, z, WARP, 0.3) * share, z + self._noise(x, z, WARP, 9.4) * share)
        render = max(self._sheet_depth(warped, x), self._scrap_depth(warped))
        render += self._noise(x, z, JAG, 4.2) * share
        ring = self._ring(x, z) * share
        flaked = self._flaked(x, z) * share
        paint = min(render - ring, -flaked if flaked > 0.0 else render)
        for hole in self.sheet.holes:
            ragged = self._noise(x, z, HOLE_RAGGEDNESS, 33.0)
            outside = -hole.depth_inside(x + ragged, z + ragged)
            render, paint = min(render, outside), min(paint, outside - ring)
        for region in self.sheet.breaks:
            tear = TEAR_LEAST + max(0.0, self._noise(x, z, TEAR_LAYERS, 45.0)) * region.tear_share
            outside = -region.depth_inside(x, z) - tear
            render, paint = min(render, outside), min(paint, outside - ring)
        for distance, is_held in zip((x + self.half, self.half - x), self.sheet.held):
            if not is_held:
                render = min(render, distance - OPEN_END_BARE)
                paint = min(paint, distance - OPEN_END_BARE)
        return paint, render

    def _sheet_depth(self, warped, x):
        sheet = self.sheet
        if not sheet.lower:
            return -1.0
        u, w = warped
        depth = min(w - _interpolated(sheet.lower, u), _interpolated(sheet.upper, u) - w)
        for sign, is_held, (inset, lean) in zip((1, -1), sheet.held, sheet.insets):
            if not is_held:
                depth = min(depth, self.half + sign * u - max(inset + lean * (w - 1.6), 0.08))
        for bite in sheet.bites:
            depth = min(depth, -bite.depth_inside(u, w))
        return depth

    def _scrap_depth(self, warped):
        return max((scrap.depth_inside(*warped) for scrap in self.sheet.scraps), default=-1.0)

    def _ring(self, x, z):
        return min(max(RING_MEAN + self._noise(x, z, RING_LAYERS, 21.0), 0.0), RING_WIDEST)

    def _flaked(self, x, z):
        scale, threshold, metres = FLAKED
        return (noise.noise(Vector((x * scale, z * scale * 0.8, self.seed + 57.0))) - threshold) * metres

    def covers(self, span, z_span):
        """Whether the plaster buries the whole of a brick."""
        xs = (span[0], (span[0] + span[1]) / 2, span[1])
        zs = (z_span[0], (z_span[0] + z_span[1]) / 2, z_span[1])
        return all(self.at(x, z)[1] > HIDDEN_MARGIN for x in xs for z in zs)


def _clip(polygon, channel, keep_positive):
    """The part of a polygon of (x, z, fields...) corners where field `channel` is positive (or not), and the two
    points where the cut crosses it."""
    kept, cut = [], []
    for k, a in enumerate(polygon):
        b = polygon[(k + 1) % len(polygon)]
        a_in, b_in = (a[channel] > 0.0) == keep_positive, (b[channel] > 0.0) == keep_positive
        if a_in:
            kept.append(a)
        if a_in != b_in:
            t = a[channel] / (a[channel] - b[channel])
            crossing = tuple(u + (v - u) * t for u, v in zip(a, b))
            kept.append(crossing)
            cut.append(crossing)
    return kept, cut


def _area(polygon):
    return 0.5 * abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(polygon, polygon[1:] + polygon[:1])))


class PlasterBuilder:
    """Cuts one face's sheet out of a grid. side: -1 or 1 (which way it looks); base: the wall's foot above the
    floor; height: the wall's."""

    def __init__(self, mesh, field, paint_slot, side):
        self.mesh, self.field, self.paint_slot, self.side = mesh, field, paint_slot, side
        self.rng = random.Random(field.seed * 31 + side)
        self.covered_area = 0.0
        self._base = 0.0

    def build(self, base, height):
        """Returns the share of the face still under plaster."""
        self._base = base
        columns, rows = round(self.field.half * 2 / CELL_X), round(height / CELL_Z)
        corners = [[self._corner(i, j) for i in range(columns + 1)] for j in range(rows + 1)]
        cells = [[(low[i], low[i + 1], high[i + 1], high[i]) for i in range(columns)]
                 for low, high in zip(corners, corners[1:])]
        kinds = [[self._kind(cell) for cell in row] for row in cells]
        breaks = [self._breaks(row) for row in kinds]
        for j in range(rows):
            below = breaks[j - 1] if j > 0 else set()
            above = breaks[j + 1] if j + 1 < rows else set()
            self._row(cells[j], kinds[j], (below, above), j)
        return self.covered_area / (self.field.half * 2 * height)

    def _corner(self, i, j):
        x, z = -self.field.half + i * CELL_X, j * CELL_Z
        return (x, z, *self.field.at(x, z + self._base))

    def _kind(self, cell):
        """(depth, slot) of a cell no edge runs through, CUT for one an edge does, none for a bare one."""
        if all(corner[PAINT] > 0.0 for corner in cell):
            return 0.0, self.paint_slot
        if all(corner[PAINT] <= 0.0 and corner[RENDER] > 0.0 for corner in cell):
            return RENDER_DEPTH, RENDER_SLOT
        return CUT if any(corner[RENDER] > 0.0 for corner in cell) else None

    @staticmethod
    def _breaks(kinds):
        """The column lines at which a row has corners of its own."""
        return {k for k in range(1, len(kinds)) if kinds[k - 1] != kinds[k] or kinds[k] == CUT}

    def _row(self, cells, kinds, neighbour_breaks, j):
        """One row of cells; a run of cells wholly of one layer becomes a single strip."""
        last = len(cells) - 1
        start = 0
        for i, (cell, kind) in enumerate(zip(cells, kinds)):
            ends_run = i == last or kinds[i + 1] != kind
            if kind == CUT:
                self._cut_cell(cell, i + j)
            elif kind is not None:
                self.covered_area += CELL_X * CELL_Z
                if ends_run:
                    self._strip(cells[start:i + 1], start, neighbour_breaks, kind)
            if ends_run or kind == CUT:
                start = i + 1
        self._end_cap(cells[0], 0, last)
        self._end_cap(cells[last], last, last)

    def _strip(self, run, first, neighbour_breaks, layer):
        """A run of whole cells as triangles that use every corner the rows below and above have along it."""
        depth, slot = layer
        bottom, top = (self._chain(run, first, breaks, side) for breaks, side in zip(neighbour_breaks, (0, 3)))
        i = j = 0
        while i + 1 < len(bottom) or j + 1 < len(top):
            is_bottom_next = j + 1 >= len(top) or (i + 1 < len(bottom) and bottom[i + 1][X] <= top[j + 1][X])
            if is_bottom_next:
                self._layer([bottom[i], bottom[i + 1], top[j]], depth, slot)
                i += 1
            else:
                self._layer([bottom[i], top[j + 1], top[j]], depth, slot)
                j += 1

    @staticmethod
    def _chain(run, first, breaks, corner):
        """The run's lower (corner 0) or upper (corner 3) points: its ends and those at the neighbour row's breaks."""
        inner = [run[k - first][corner] for k in sorted(breaks) if first < k < first + len(run)]
        far = run[-1][1 if corner == 0 else 2]
        return [run[0][corner], *inner, far]

    def _cut_cell(self, cell, parity):
        """Cuts the edges through a cell: whole where one line crosses it, else as two triangles."""
        a, b, c, d = cell
        is_saddle = any((a[k] > 0.0) == (c[k] > 0.0) != (b[k] > 0.0) == (d[k] > 0.0) for k in (PAINT, RENDER))
        if not is_saddle:
            self._polygon(list(cell))
            return
        for triangle in (((a, b, c), (a, c, d)) if parity % 2 else ((a, b, d), (b, c, d))):
            self._polygon(list(triangle))

    def _end_cap(self, cell, i, last):
        """The plaster's thickness where a held sheet reaches the wall's end."""
        for is_end, a, b, sign in ((i == 0, cell[0], cell[3], -1), (i == last, cell[1], cell[2], 1)):
            if is_end and a[PAINT] > 0.0 and b[PAINT] > 0.0:
                self.mesh.poly([self._point(a, 0.0), self._point(b, 0.0), self._point(b, BACK_DEPTH),
                                self._point(a, BACK_DEPTH)], RENDER_SLOT, (sign, 0, 0))

    def _polygon(self, polygon):
        painted, paint_cut = _clip(polygon, PAINT, True)
        if _area(painted) > AREA_MINIMUM:
            self._layer(painted, 0.0, self.paint_slot)
            self.covered_area += _area(painted)
        bare, _ = _clip(polygon, PAINT, False)
        if len(bare) < 3:
            return
        render, render_cut = _clip(bare, RENDER, True)
        if len(paint_cut) == 2 and len(render) >= 3:
            self._edge(paint_cut, bare, (0.0, RENDER_DEPTH))
        if _area(render) > AREA_MINIMUM:
            self._layer(render, RENDER_DEPTH, RENDER_SLOT)
            self.covered_area += _area(render)
        if len(render_cut) == 2:
            gone, _ = _clip(bare, RENDER, False)
            self._edge(render_cut, gone, (RENDER_DEPTH, BACK_DEPTH))

    def _point(self, corner, depth):
        return (corner[X], self.side * (SURFACE - depth), corner[Z])

    def _layer(self, polygon, depth, slot):
        self.mesh.poly([self._point(corner, depth) for corner in polygon], slot, (0, self.side, 0))

    def _edge(self, cut, gone, depths):
        """The broken edge between two layers, facing the side that is gone."""
        a, b = cut
        if math.dist(a[:2], b[:2]) < 1e-5:
            return
        normal = Vector((b[Z] - a[Z], 0.0, a[X] - b[X])).normalized()
        middle = Vector(((a[X] + b[X]) / 2, 0.0, (a[Z] + b[Z]) / 2))
        inside = Vector((sum(c[X] for c in gone) / len(gone), 0.0, sum(c[Z] for c in gone) / len(gone)))
        if normal.dot(inside - middle) < 0:
            normal = -normal
        near, far = depths
        self.mesh.poly([self._point(a, near), self._point(b, near), self._point(b, far), self._point(a, far)],
                       RENDER_SLOT, normal + Vector((0, self.side * 0.3, 0)))
        if near == 0.0 and self.rng.random() < FLAKE_CHANCE:
            self._flake(cut, normal)

    def _flake(self, cut, towards):
        """A curl of paint still hanging from the edge, lifted off the wall."""
        a, b = cut
        middle = Vector(((a[X] + b[X]) / 2, 0.0, (a[Z] + b[Z]) / 2))
        tip = middle + towards * self.rng.uniform(*FLAKE_LENGTH)
        if abs(tip.x) > self.field.half - OPEN_END_BARE or not 0.3 < tip.z + self._base < HELD_TOP:
            return
        tip.y = self.side * (SURFACE + self.rng.uniform(*FLAKE_LIFT))
        self.mesh.poly([self._point(a, 0.0), self._point(b, 0.0), tip], self.paint_slot, (0, self.side, 0))

    def crack(self, points):
        """A ragged dark line over the paint through (x, height above the floor) points, where paint is left."""
        line = self._ragged(points)
        widths = [CRACK_WIDTH * (CRACK_TIP_WIDTH + (1.0 - CRACK_TIP_WIDTH) * math.sin(math.pi * k / (len(line) - 1)))
                  * self.rng.uniform(0.6, 1.2) for k in range(len(line))] if len(line) > 1 else []
        edges = []
        for k, (x, z) in enumerate(line):
            before, after = line[max(k - 1, 0)], line[min(k + 1, len(line) - 1)]
            across = Vector((before[1] - after[1], after[0] - before[0])).normalized() * widths[k] / 2 \
                if widths else Vector((0.0, 0.0))
            edges.append(((x + across.x, z + across.y), (x - across.x, z - across.y)))
        y = self.side * (SURFACE + 0.001)
        for k in range(len(line) - 1):
            if any(self.field.at(*point)[0] <= CRACK_WIDTH for point in (line[k], line[k + 1])):
                continue
            corners = [edges[k][0], edges[k][1], edges[k + 1][1], edges[k + 1][0]]
            self.mesh.poly([(x, y, z - self._base) for x, z in corners], CRACK_SLOT, (0, self.side, 0))

    def _ragged(self, points):
        """The points with a few strays between each two of them."""
        if len(points) < 2:
            return list(points)
        line = [points[0]]
        for (x0, z0), (x1, z1) in zip(points, points[1:]):
            for step in range(1, CRACK_STEPS + 1):
                share = step / CRACK_STEPS
                stray = self.rng.uniform(-CRACK_WANDER, CRACK_WANDER) if step < CRACK_STEPS else 0.0
                line.append((x0 + (x1 - x0) * share + stray, z0 + (z1 - z0) * share))
        return line


# Sheets of a seeded make --------------------------------------------------------------------------------------
POINT_SPACING = 0.25
FOOT_RANGE, HEAD_RANGE = (0.3, 0.9), (2.3, 3.04)
OPEN_FOOT_RANGE, OPEN_HEAD_RANGE = (0.38, 0.9), (2.25, 2.98)
INSET_RANGE = (0.07, 0.2)
NARROW = 0.75  # walls shorter than this take no bite
BITE_STYLES = ("torn from the top", "fallen from the foot", "split aslant")


def torn_sheet(length, held, style, rng, ceiling=HEAD_RANGE[1]):
    """A large sheet for a wall of this length, held at the ends where `held` says, with the bite its style names."""
    half = length / 2
    count = max(2, round(length / POINT_SPACING))
    xs = [-half + length * k / count for k in range(count + 1)]

    def bound(held_height, inner, open_end):
        heights = [min(rng.uniform(*inner), ceiling) for _ in xs]
        for index, is_held in zip((0, -1), held):
            heights[index] = held_height if is_held else min(rng.uniform(*open_end), ceiling)
        return tuple(zip(xs, heights))

    insets = tuple((rng.uniform(*INSET_RANGE) * min(length, 1.0), rng.uniform(-0.1, 0.1)) for _ in range(2))
    lower = bound(HELD_FOOT, FOOT_RANGE, OPEN_FOOT_RANGE)
    upper = bound(HELD_TOP, HEAD_RANGE, OPEN_HEAD_RANGE)
    bites = _bites(length, style, rng) + _tears(length, (lower, upper), rng)
    return Sheet(lower, upper, held, insets, bites, _crumbs(length, (lower, upper), rng, ceiling))


TEARS_PER_METRE, CRUMBS_PER_METRE = 1.6, 3.0
BITE_SIZE = 0.85


def _tears(length, bounds, rng):
    """Narrow rips into the sheet from its foot and its top."""
    half = length / 2
    tears = []
    for _ in range(round(length * TEARS_PER_METRE)):
        points = rng.choice(bounds)
        rx = rng.uniform(0.035, 0.09)
        x = rng.uniform(-half + rx + 0.14, half - rx - 0.14) if half > rx + 0.14 else 0.0
        tears.append(Patch(x, _interpolated(points, x), rx, rng.uniform(0.18, 0.6)))
    return tuple(tears)


def _crumbs(length, bounds, rng, ceiling):
    """Small pieces still stuck to the brick just off the sheet."""
    half = length / 2
    crumbs = []
    for _ in range(round(length * CRUMBS_PER_METRE)):
        index = rng.randrange(2)
        x = rng.uniform(-half + 0.16, half - 0.16)
        offset = rng.uniform(0.1, 0.32) * (1.0 if index else -1.0)
        z = min(max(_interpolated(bounds[index], x) + offset, 0.3), ceiling)
        crumbs.append(Patch(x, z, rng.uniform(0.035, 0.1), rng.uniform(0.03, 0.09)))
    return tuple(crumbs)


def _bites(length, style, rng):
    if length < NARROW:
        return ()
    reach = min(length / 2, 1.0)

    def bite(x, z, rx, rz):
        room = length / 2 - 0.16
        rx = min(rx * reach * BITE_SIZE, room)
        return Patch(min(max(x * reach, rx - room), room - rx), z, rx, rz * BITE_SIZE)

    if style == "torn from the top":
        x = rng.uniform(-0.4, 0.4)
        return (bite(x, 2.85, rng.uniform(0.3, 0.45), rng.uniform(0.7, 1.0)),
                bite(x + rng.uniform(-0.25, 0.25), 2.1, rng.uniform(0.1, 0.2), rng.uniform(0.3, 0.55)))
    if style == "fallen from the foot":
        x = rng.uniform(-0.4, 0.4)
        return (bite(x, 0.55, rng.uniform(0.35, 0.55), rng.uniform(0.75, 1.1)),
                bite(x + rng.uniform(-0.3, 0.3), 1.4, rng.uniform(0.15, 0.25), rng.uniform(0.3, 0.5)))
    lean = rng.choice((-1.0, 1.0))
    return tuple(bite(lean * (-0.35 + 0.33 * k), 2.6 - 0.55 * k, 0.24 - 0.03 * k, 0.46) for k in range(3))


def scraps(length, rng, ceiling=2.6):
    """The few leftovers on a wall that lost its plaster."""
    half = length / 2
    count = 1 if length < NARROW else rng.randint(1, 3)
    patches = []
    for _ in range(count):
        rx = min(rng.uniform(0.1, 0.24), half - 0.12)
        patches.append(Patch(rng.uniform(-half + rx + 0.1, half - rx - 0.1), rng.uniform(0.7, ceiling - 0.3), rx,
                             rng.uniform(0.12, 0.4)))
    return Sheet(scraps=tuple(patches))
