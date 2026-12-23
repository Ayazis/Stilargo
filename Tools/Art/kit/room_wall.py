"""Walls of a long-abandoned house: a two-brick-thick core between two plastered faces that are calm for the most part,
with a few large losses hanging from an edge of the wall, where bare brick shows inside a ring of bare render.

A module runs along x, centred; its front face looks along -Y, its back along +Y and its foot is at z = 0. Every
module of a house tiles with every other: at its two ends the damage follows one calm profile that depends only on the
height above the floor, the courses are laid from the floor up, and the bricks that straddle a joint are the same in
every module. Nothing is bevelled or set back at the ends. The one exception is a face whose losses run to the -X end,
for the two walls that meet at a house corner: there the outline is free of noise, so both show the same profile.

Three layers make a face: the skin (paint, or a facade's render), the plaster under it (a few millimetres back) and
the brick. Each is real geometry; the edges between them are cut through a grid by two damage fields. Cracks are thin
strips laid on the skin."""
import math
import random
from dataclasses import dataclass, field

from mathutils import Vector, noise

from kit.mesh import Mesh

WALL_HALF = 0.1  # half the 0.2 m wall
SKIN_THICKNESS = 0.007  # the paint and its top coat over the plaster below
BRICK_FACE = 0.08  # how far a laid brick's face stands from the wall's centre line
CORE_FACE = 0.066  # the mortar the bricks sit in, set back so the joints show as grooves
PLASTER_BACK = 0.079  # a plaster edge reaches just behind the brick faces, so no slot shows beside it
COURSE = 0.1
HALF_BRICK = 0.125
WYTHE_GAP = 0.006  # half the mortar joint between the front and back bricks, seen on a cut top
HEAD_JOINT = 0.005  # half of the upright mortar joint between two bricks
BED_JOINT = 0.005
GRID_X = HALF_BRICK / 3  # the damage is cut through cells this size; every module length is a whole number of them
GRID_Z = COURSE / 2
JOINT_BLEND = 0.24  # metres over which a module's own damage fades into the shared profile at its ends
FRONT_SIDE, BACK_SIDE = -1, 1

END_PAINT_TOP = 0.08  # the shared profile at the module ends: paint gone only just above the floor, no brick
NO_LOSS = -1.0

LOSS_WARP = 0.1  # metres an edge loss's outline wanders off its points
LOSS_WARP_SCALE = 3.1
ANCHOR_OVERSHOOT = 1.0  # how far past its edge a loss's outline closes, so that the edge itself is no rim
RING_WIDTHS = (0.05, 0.25)  # the bare render round bare brick
RING_SCALE = 3.5
PAINT_RAGGEDNESS = 0.8  # how ragged the paint's edge is by itself, so that it does not follow the brick's
LEAST_RING = 0.035
CRACK_END_BISECTIONS = 5  # how finely a crack is cut where it meets the edge of the skin
FLAKE_FLOOR = END_PAINT_TOP + 0.06  # no curls off the low edge along the floor
OPEN_END_NOISE_FADE = 0.3  # metres from an open end over which the outline's noise returns
CHIP_SIZES = (0.04, 0.12)  # half sizes
CHIP_REACH = (0.14, 0.25)  # metres from a loss's outline to a chip's middle
CHIP_RAGGEDNESS = 0.35  # share of a loss's ragged outline that a chip takes
CRACK_WIDTHS = (0.012, 0.006)  # where a crack starts and where it ends
CRACK_PROUD = 0.001
CRACK_STEP = 0.08
CRACK_WANDER = 0.028
STREAK_WANDER = 0.02
RAGGED = ((2.1, 0.07), (5.2, 0.055), (13.0, 0.022))  # (noise frequency per metre, metres) of the outlines' raggedness

FLAKE_CHANCE = 0.03
FLAKE_LENGTH = (0.025, 0.08)
FLAKE_LIFT = (0.004, 0.012)

BRICK_DEPTH_JITTER = (-0.008, 0.007)
BRICK_CORNER_JITTER = 0.0045
# Flat fired clay: the town's "Brick" scans carry mortar lines of their own, which would cross a modelled brick.
BRICK_SLOT, DARK_BRICK_SLOT = "RoofTile", "RoofTileChannel"
DARK_BRICK_SHARE = 0.35
BROKEN_TOP_SHARE = 0.35  # cut tops that show brick clay rather than the dark of the cut
STOREY_HEIGHT = 3.3
CUT_PLASTER_SLOT = "PlasterEdge"  # the coat's cross-section on a cut top
CRACK_SLOT = "WallCut"
MISSING_BRICK_SHARE = 0.045
SUNK_BRICK_SHARE = 0.07
SUNK_DEPTH = 0.02
BRICK_DEPTH = 0.074
SUNK_BACK_LIMIT = -0.06
TOP_DIP = 0.02  # how unevenly the top course of a cut wall stands
CORE_TOP_DROP = 0.035
TIMBER_HEIGHT = 0.1
TIMBER_BACK = 0.094
BARE_SAMPLE_MARGIN = 0.03


@dataclass(frozen=True)
class Patch:
    """A small or deep loss, roughly elliptical: its middle (along the module from its centre, height above the floor)
    and its half width and half height. Used for chips and craters."""

    x: float
    z: float
    rx: float
    rz: float

    def depth_inside(self, x, z):
        """Metres the point lies inside the outline (negative outside), roughly."""
        return (1.0 - math.hypot((x - self.x) / self.rx, (z - self.z) / self.rz)) * min(self.rx, self.rz)


def segment_distance(x, z, start, end):
    along_x, along_z = end[0] - start[0], end[1] - start[1]
    length_squared = along_x * along_x + along_z * along_z
    t = 0.0
    if length_squared > 0.0:
        t = min(max(((x - start[0]) * along_x + (z - start[1]) * along_z) / length_squared, 0.0), 1.0)
    return math.hypot(x - start[0] - along_x * t, z - start[1] - along_z * t)


@dataclass(frozen=True)
class EdgeLoss:
    """A loss hanging on the foot, the top or one end of a face, given by its reach from that edge at points along it.
    outline: the closed polygon of (x, height above the floor), whose first and last corners lie past the edge."""

    outline: tuple

    @classmethod
    def from_foot(cls, reach, foot=0.0):
        """reach: (x, metres up from the foot) pairs."""
        rim = [(x, foot + up) for x, up in reach]
        under = foot - ANCHOR_OVERSHOOT
        return cls(((rim[0][0], under), *rim, (rim[-1][0], under)))

    @classmethod
    def from_top(cls, reach, top):
        """reach: (x, metres down from the top) pairs."""
        rim = [(x, top - down) for x, down in reach]
        over = top + ANCHOR_OVERSHOOT
        return cls(((rim[0][0], over), *rim, (rim[-1][0], over)))

    @classmethod
    def from_end(cls, reach, end_x):
        """reach: (height above the floor, metres along the wall from its end at end_x) pairs, running upwards."""
        rim = [(end_x + along, z) for z, along in reach]
        beyond = end_x - ANCHOR_OVERSHOOT
        return cls(((beyond, rim[0][1]), *rim, (beyond, rim[-1][1])))

    def depth_inside(self, x, z):
        """Metres the point lies inside the outline (negative outside)."""
        sides = list(zip(self.outline, self.outline[1:] + self.outline[:1]))
        distance = min(segment_distance(x, z, a, b) for a, b in sides)
        crossings = sum(1 for a, b in sides
                        if (a[1] > z) != (b[1] > z) and x < a[0] + (z - a[1]) / (b[1] - a[1]) * (b[0] - a[0]))
        return distance if crossings % 2 else -distance

    def rim(self):
        """The broken sides of the outline, without those that close it past the edge."""
        points = self.outline[1:-1]
        return list(zip(points, points[1:]))


def chips_beside(loss, count, seed):
    """Small flakes of paint gone a hand's breadth off a big loss."""
    rng = random.Random(seed)
    chips = []
    for _ in range(count):
        a, b = rng.choice(loss.rim())
        t = rng.random()
        x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        length = math.dist(a, b)
        out_x, out_z = (b[1] - a[1]) / length, (a[0] - b[0]) / length
        if loss.depth_inside(x + out_x * 0.01, z + out_z * 0.01) > 0.0:
            out_x, out_z = -out_x, -out_z
        reach, size = rng.uniform(*CHIP_REACH), rng.uniform(*CHIP_SIZES)
        chips.append(Patch(x + out_x * reach, z + out_z * reach, size * rng.uniform(0.7, 1.2),
                           size * rng.uniform(0.7, 1.2)))
    return tuple(chips)


@dataclass(frozen=True)
class Crack:
    """A crack in the skin, through (x, height above the floor) points from its wide start."""

    points: tuple


@dataclass(frozen=True)
class Streak:
    """Dirty water run down a facade from its drip height: where, how far down and how wide at the top."""

    x: float
    length: float
    half_width: float

    def depth_inside(self, x, z, top):
        below = top - z
        if not -0.02 <= below <= self.length:
            return NO_LOSS
        wander = noise.noise(Vector((z * 5.0, self.x, 0.0))) * STREAK_WANDER
        return self.half_width * math.sqrt(max(1.0 - below / self.length, 0.0)) - abs(x - self.x - wander)


@dataclass(frozen=True)
class Damage:
    """What has come off one face: losses down to the brick, chips of paint, cracks and water streaks. to_end: the
    losses run to the module's -X end, to meet another wall's at a house corner."""

    losses: tuple = ()
    chips: tuple = ()
    cracks: tuple = ()
    streaks: tuple = ()
    to_end: bool = False


@dataclass(frozen=True)
class Finish:
    """What covers one face. drip_from: the height water ran down the face from (facades). flakes: curls of paint hang
    off the broken edges."""

    skin: str
    damage: Damage
    under: str = "PlasterEdge"
    drip_from: float = None
    stain: str = "StoneDark"
    flakes: bool = True


@dataclass(frozen=True)
class Crater:
    """A deep loss in the front: the patches it covers and how far in the wall is gone."""

    patches: tuple
    depth: float

    def depth_inside(self, x, z):
        """How far the point lies inside the outline, as a share of the patch's size (negative outside)."""
        return max(p.depth_inside(x, z) / min(p.rx, p.rz) for p in self.patches)


@dataclass(frozen=True)
class Notch:
    """Courses knocked off a wall's top: centred at x, `half_width` wide at the top and `depth` deep."""

    x: float
    half_width: float
    depth: float


@dataclass(frozen=True)
class WallSpec:
    """One module. base: the height of its foot above the floor (a lintel hangs high). top_slot: the material of the
    cut brick on top. has_timber: a lintel beam shows under the room faces."""

    length: float
    height: float
    front: Finish
    back: Finish
    seed: int
    base: float = 0.0
    top_slot: str = "WallCut"
    has_timber: bool = False
    has_soffit: bool = False
    notch: Notch = None
    crater: Crater = None

    def finish(self, side):
        return self.front if side == FRONT_SIDE else self.back


def smoothstep(low, high, value):
    t = min(max((value - low) / (high - low), 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)


def ragged(x, z, seed):
    return sum(noise.noise(Vector((x * frequency + seed, z * frequency, seed * 0.37))) * metres
               for frequency, metres in RAGGED)


class FaceField:
    """The damage of one face of one module: at (x, height above the floor), how far past the skin's edge, the brick's
    edge and a water stain's edge the point lies (positive inside)."""

    def __init__(self, spec, side):
        self.spec = spec
        self.finish = spec.finish(side)
        self.seed = spec.seed * 1.31 + (side + 2) * 17.7
        self.losses = self.finish.damage.losses
        if side == FRONT_SIDE and spec.crater:
            self.losses += tuple(Patch(c.x, c.z, c.rx * 1.18, c.rz * 1.12) for c in spec.crater.patches)

    def _noise_share(self, x):
        """How much of the outlines' noise applies: none at an open end, where two walls must meet."""
        if not self.finish.damage.to_end:
            return 1.0
        return smoothstep(0.0, OPEN_END_NOISE_FADE, x + self.spec.length / 2)

    def _weight(self, x):
        """0 at the module's ends, 1 away from them: how much of the module's own damage applies."""
        half = self.spec.length / 2
        from_end = half - x if self.finish.damage.to_end else min(x + half, half - x)
        return smoothstep(0.0, min(JOINT_BLEND, half * 0.7), from_end)

    def _ripple(self, z):
        return noise.noise(Vector((z * 9.0, 0.3, 0.7))) * 0.03

    def _loss_depth(self, x, z):
        share = self._noise_share(x)
        scaled = (x * LOSS_WARP_SCALE, z * LOSS_WARP_SCALE)
        warp_x = x + noise.noise(Vector((*scaled, self.seed))) * LOSS_WARP * share
        warp_z = z + noise.noise(Vector((*scaled, self.seed + 9.1))) * LOSS_WARP * share
        depth = max((loss.depth_inside(warp_x, warp_z) for loss in self.losses), default=NO_LOSS)
        return depth + ragged(x, z, self.seed) * share + self._ripple(z) * (1.0 - share)

    def _ring(self, x, z):
        """The width of bare render round bare brick."""
        own = noise.noise(Vector((x * RING_SCALE, z * RING_SCALE, self.seed + 21.0)))
        shared = noise.noise(Vector((0.0, z * RING_SCALE, 21.0)))
        narrowest, widest = RING_WIDTHS
        wander = shared + (own - shared) * self._noise_share(x)
        return min(max((narrowest + widest) / 2 + wander * (widest - narrowest), narrowest), widest)

    def _chip_depth(self, x, z):
        depth = max((chip.depth_inside(x, z) for chip in self.finish.damage.chips), default=NO_LOSS)
        return depth + ragged(x, z, self.seed) * CHIP_RAGGEDNESS

    def at(self, x, z):
        """(skin, brick, stain) at x along the module and z above the floor."""
        weight = self._weight(x)
        brick = NO_LOSS + weight * (self._loss_depth(x, z) - NO_LOSS)
        joint_skin = END_PAINT_TOP - z + self._ripple(z + 5.0)
        foot = END_PAINT_TOP + noise.noise(Vector((x * 2.1, self.seed, 3.0))) * 0.04 - z
        own_skin = max(self._chip_depth(x, z), foot)
        ragged_ring = self._ring(x, z) + ragged(x, z, self.seed + 40.0) * PAINT_RAGGEDNESS * self._noise_share(x)
        skin = max(joint_skin + weight * (own_skin - joint_skin), brick + max(ragged_ring, LEAST_RING))
        return max(skin, brick + 0.012), brick, self._stain(x, z)

    def _stain(self, x, z):
        top = self.finish.drip_from
        if top is None:
            return NO_LOSS
        return max((streak.depth_inside(x, z, top) for streak in self.finish.damage.streaks), default=NO_LOSS)


class Profile:
    """The wall's top, course by course, for each half-brick column: whole courses knocked off under a notch."""

    def __init__(self, spec):
        self.columns = round(spec.length / HALF_BRICK)
        self.courses = round(spec.height / COURSE)
        self.spec = spec

    def courses_at(self, x):
        """How many courses still stand in the column at x."""
        notch = self.spec.notch
        half = self.spec.length / 2
        column = min(max(int((x + half) / HALF_BRICK), 0), self.columns - 1)
        if notch is None or column in (0, self.columns - 1):
            return self.courses
        centre = -half + (column + 0.5) * HALF_BRICK
        reach = max(0.0, 1.0 - abs(centre - notch.x) / notch.half_width)
        jag = noise.noise(Vector((column * 0.73, self.spec.seed, 0.4))) * 2.6 * min(reach * 3.0, 1.0)
        return self.courses - max(0, round(notch.depth * reach / COURSE + jag))

    def top_at(self, x):
        return self.courses_at(x) * COURSE


def _between(a, b, share):
    return tuple(u + (v - u) * share for u, v in zip(a, b))


def clip(polygon, channel, keep_positive):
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


def area(polygon):
    return 0.5 * abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(polygon, polygon[1:] + polygon[:1])))


X, Z, SKIN, BRICK, STAIN = range(5)
MINIMUM_AREA = 1e-6


class FaceBuilder:
    """Cuts one face of a module out of its grid: the skin, the plaster below it and the edges between them."""

    def __init__(self, mesh, spec, side):
        self.mesh, self.spec, self.side = mesh, spec, side
        self.finish = spec.finish(side)
        self.field = FaceField(spec, side)
        self.profile = Profile(spec)
        self.rng = random.Random(spec.seed * 31 + side)
        self.skin_area = 0.0
        self.columns = round(spec.length / GRID_X)
        self.rows = round(spec.height / GRID_Z)
        self._corners = {}

    def build(self):
        for i in range(self.columns):
            for j in range(self.rows):
                if self._is_standing(i, j):
                    self._cell(i, j)
        for crack in self.finish.damage.cracks:
            self._crack(crack)
        return self.skin_area / (self.spec.length * self.spec.height)

    def _x(self, i):
        return -self.spec.length / 2 + i * GRID_X

    def _is_standing(self, i, j):
        if not (0 <= i < self.columns and 0 <= j < self.rows):
            return False
        return (j + 0.5) * GRID_Z < self.profile.top_at(self._x(i) + GRID_X / 2)

    def _corner(self, i, j):
        if (i, j) not in self._corners:
            x, z = self._x(i), j * GRID_Z
            self._corners[i, j] = (x, z, *self.field.at(x, z + self.spec.base))
        return self._corners[i, j]

    def _cell(self, i, j):
        a, b = self._corner(i, j), self._corner(i + 1, j)
        c, d = self._corner(i + 1, j + 1), self._corner(i, j + 1)
        triangles = ((a, b, c), (a, c, d)) if (i + j) % 2 else ((a, b, d), (b, c, d))
        open_sides = self._open_sides(i, j)
        if all(corner[SKIN] <= 0.0 and corner[STAIN] <= 0.0 for corner in (a, b, c, d)):
            self._layer([a, b, c, d], 0.0, self.finish.skin, open_sides)
            self.skin_area += GRID_X * GRID_Z
            return
        for triangle in triangles:
            self._triangle(list(triangle), open_sides)

    def _open_sides(self, i, j):
        """Which sides of the cell have no neighbour, so the coat's cross-section shows there."""
        sides = []
        if not self._is_standing(i - 1, j):
            sides.append((X, self._x(i), (-1, 0, 0), self.finish.under))
        if not self._is_standing(i + 1, j):
            sides.append((X, self._x(i + 1), (1, 0, 0), self.finish.under))
        if not self._is_standing(i, j + 1):
            sides.append((Z, (j + 1) * GRID_Z, (0, 0, 1), CUT_PLASTER_SLOT))
        if j == 0 and self.spec.has_soffit:
            sides.append((Z, 0.0, (0, 0, -1), self.finish.under))
        return sides

    def _triangle(self, triangle, open_sides):
        skin, cut = clip(triangle, SKIN, False)
        if area(skin) > MINIMUM_AREA:
            self._skin(skin, open_sides)
        lost, _ = clip(triangle, SKIN, True)
        if len(lost) < 3:
            return
        if len(cut) == 2:
            self._edge(cut, lost, (0.0, SKIN_THICKNESS))
        plaster, brick_cut = clip(lost, BRICK, False)
        if area(plaster) > MINIMUM_AREA:
            self._layer(plaster, SKIN_THICKNESS, self.finish.under, open_sides)
        if len(brick_cut) == 2:
            bare, _ = clip(lost, BRICK, True)
            self._edge(brick_cut, bare, (SKIN_THICKNESS, WALL_HALF - PLASTER_BACK))

    def _crack(self, crack):
        """A thin dark strip just proud of the skin, tapering from its start; it stops where the skin is gone."""
        path = self._wandering(crack.points)
        sides = []
        for k, (x, z) in enumerate(path):
            before, after = path[max(k - 1, 0)], path[min(k + 1, len(path) - 1)]
            across = Vector((before[1] - after[1], after[0] - before[0])).normalized()
            widest, narrowest = CRACK_WIDTHS
            half = (widest + (narrowest - widest) * k / (len(path) - 1)) / 2
            sides.append(((x + across.x * half, z + across.y * half), (x - across.x * half, z - across.y * half)))
        for k in range(len(path) - 1):
            on_skin = self._is_on_skin(path[k]), self._is_on_skin(path[k + 1])
            if not any(on_skin):
                continue
            start, end = sides[k], sides[k + 1]
            if not all(on_skin):
                share = self._skin_share(path[k], path[k + 1])
                cut = tuple(_between(a, b, share) for a, b in zip(start, end))
                start, end = (start, cut) if on_skin[0] else (cut, end)
            y = self.side * (WALL_HALF + CRACK_PROUD)
            corners = (start[0], start[1], end[1], end[0])
            self.mesh.poly([(x, y, z - self.spec.base) for x, z in corners], CRACK_SLOT, (0, self.side, 0))

    def _skin_share(self, a, b):
        """How far from a towards b the skin's edge lies; one of the two is on the skin and the other is not."""
        low, high = 0.0, 1.0
        for _ in range(CRACK_END_BISECTIONS):
            middle = (low + high) / 2
            if self._is_on_skin(_between(a, b, middle)) == self._is_on_skin(a):
                low = middle
            else:
                high = middle
        return (low + high) / 2

    def _wandering(self, points):
        """The crack's points joined by short, uneven steps."""
        rng = random.Random(str(points))
        path = [points[0]]
        for a, b in zip(points, points[1:]):
            steps = max(1, round(math.dist(a, b) / CRACK_STEP))
            across = Vector((a[1] - b[1], b[0] - a[0])).normalized()
            for step in range(1, steps + 1):
                t = step / steps
                off = rng.uniform(-CRACK_WANDER, CRACK_WANDER) if step < steps else 0.0
                path.append((a[0] + (b[0] - a[0]) * t + across.x * off, a[1] + (b[1] - a[1]) * t + across.y * off))
        return path

    def _is_on_skin(self, point):
        x, z = point
        local = z - self.spec.base
        if abs(x) > self.spec.length / 2 - 0.02 or not 0.0 < local < self.profile.top_at(x) - 0.02:
            return False
        return self.field.at(x, z)[0] <= 0.0

    def _skin(self, polygon, open_sides):
        self.skin_area += area(polygon)
        clean, stain_cut = clip(polygon, STAIN, False)
        if area(clean) > MINIMUM_AREA:
            self._layer(clean, 0.0, self.finish.skin, open_sides)
        if not stain_cut and polygon[0][STAIN] <= 0.0:
            return
        stained, _ = clip(polygon, STAIN, True)
        if area(stained) > MINIMUM_AREA:
            self._layer(stained, 0.0, self.finish.stain, open_sides)

    def _point(self, corner, depth):
        """The corner's position `depth` behind the face."""
        return (corner[X], self.side * (WALL_HALF - depth), corner[Z])

    def _layer(self, polygon, depth, slot, open_sides):
        self.mesh.poly([self._point(corner, depth) for corner in polygon], slot, (0, self.side, 0))
        for axis, value, facing, cap in open_sides:
            for k, a in enumerate(polygon):
                b = polygon[(k + 1) % len(polygon)]
                if abs(a[axis] - value) < 1e-6 and abs(b[axis] - value) < 1e-6 and math.dist(a[:2], b[:2]) > 1e-5:
                    back = WALL_HALF - BRICK_FACE
                    self.mesh.poly([self._point(a, depth), self._point(b, depth), self._point(b, back),
                                    self._point(a, back)], cap, facing)

    def _edge(self, cut, lost, depths):
        """The broken edge between two layers, facing the side that is gone."""
        a, b = cut
        length = math.dist(a[:2], b[:2])
        if length < 1e-5:
            return
        normal = Vector((b[Z] - a[Z], 0.0, a[X] - b[X])) / length
        middle = Vector(((a[X] + b[X]) / 2, 0.0, (a[Z] + b[Z]) / 2))
        inside = Vector((sum(c[X] for c in lost) / len(lost), 0.0, sum(c[Z] for c in lost) / len(lost)))
        if normal.dot(inside - middle) < 0:
            normal = -normal
        near, far = depths
        self.mesh.poly([self._point(a, near), self._point(b, near), self._point(b, far), self._point(a, far)],
                       self.finish.under, normal + Vector((0, self.side * 0.3, 0)))
        if near == 0.0 and self.finish.flakes and self.rng.random() < FLAKE_CHANCE:
            self._flake(cut, normal)

    def _flake(self, cut, towards):
        """A curl of paint still hanging from the edge, lifted off the wall."""
        a, b = cut
        middle = Vector(((a[X] + b[X]) / 2, 0.0, (a[Z] + b[Z]) / 2))
        tip = middle + towards * self.rng.uniform(*FLAKE_LENGTH)
        if middle.z + self.spec.base < FLAKE_FLOOR:
            return
        if abs(tip.x) > self.spec.length / 2 - 0.02 or not 0.02 < tip.z < self.spec.height - 0.05:
            return
        tip.y = self.side * (WALL_HALF + self.rng.uniform(*FLAKE_LIFT))
        self.mesh.poly([self._point(a, 0.0), self._point(b, 0.0), tip], self.finish.skin, (0, self.side, 0))


@dataclass(frozen=True)
class BrickShape:
    """A brick's extents and the slots of its sides and top."""

    x: tuple
    y: tuple
    z: tuple
    slot: str
    top_slot: str


def lay_brick(mesh, shape, rng, jitter):
    """A brick as a closed box whose corners stand off true by up to `jitter`; its underside is never seen."""
    def corner(i, j, k):
        return Vector((shape.x[i], shape.y[j], shape.z[k])) + Vector(
            (rng.uniform(-jitter, jitter), rng.uniform(-jitter, jitter), rng.uniform(-jitter, jitter) * 0.6))

    c = {(i, j, k): corner(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)}
    faces = (
        (((0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1)), (0, -1, 0), shape.slot),
        (((0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)), (0, 1, 0), shape.slot),
        (((0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)), (-1, 0, 0), shape.slot),
        (((1, 0, 0), (1, 1, 0), (1, 1, 1), (1, 0, 1)), (1, 0, 0), shape.slot),
        (((0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1)), (0, 0, 1), shape.top_slot),
        (((0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)), (0, 0, -1), shape.slot),
    )
    for keys, facing, slot in faces:
        mesh.poly([c[key] for key in keys], slot, facing)


def crater_recess(spec, span, row):
    """How far the crater sinks the brick at `span` in course `row`, in the uneven steps broken masonry leaves."""
    crater = spec.crater
    if crater is None:
        return 0.0
    x, z = (span[0] + span[1]) / 2, (row + 0.5) * COURSE + spec.base
    wander = noise.noise(Vector((x * 4.0, z * 4.0, spec.seed)))
    inside = crater.depth_inside(x + wander * 0.3, z + noise.noise(Vector((x * 6.0, z * 6.0, 2.0))) * 0.25)
    if inside <= -0.05:
        return 0.0
    rough = noise.noise(Vector((x * 11.0, z * 11.0, 5.0))) * 0.05
    return max(0.0, min(crater.depth, crater.depth * (inside + 0.15) * 1.8 + rough))


def brick_spans(length, phase):
    """The (start, end) of each brick along one course: whole bricks, or with half bricks at both ends."""
    half = length / 2
    whole = 2 * HALF_BRICK
    starts = [-half + k * whole for k in range(round(length / whole))]
    if phase == 0:
        return [(start, start + whole) for start in starts]
    middle = [(start + HALF_BRICK, start + HALF_BRICK + whole) for start in starts[:-1]]
    return [(-half, -half + HALF_BRICK), *middle, (half - HALF_BRICK, half)]


class Brickwork:
    """The bricks of a module that can be seen: along its ends, on its cut top and wherever a face lost its plaster.
    Those at the ends go into `flush` (never bevelled, the same in every module), the others into `loose`."""

    def __init__(self, flush, loose, spec):
        self.flush, self.loose, self.spec = flush, loose, spec
        self.profile = Profile(spec)
        self.fields = {side: FaceField(spec, side) for side in (FRONT_SIDE, BACK_SIDE)}
        self.rng = random.Random(spec.seed * 7 + 3)

    def build(self):
        first = round(self.spec.base / COURSE)
        for row in range(round(self.spec.height / COURSE)):
            if row == 0 and self.spec.has_timber:
                continue
            for side in (FRONT_SIDE, BACK_SIDE):
                phase = (first + row + (side == BACK_SIDE)) % 2
                for span in brick_spans(self.spec.length, phase):
                    self._brick(row, side, span)

    def _brick(self, row, side, span):
        x = (span[0] + span[1]) / 2
        courses = self.profile.courses_at(x)
        if row >= courses:
            return
        half = self.spec.length / 2
        if span[0] <= -half + 1e-6 or span[1] >= half - 1e-6:
            self._end_brick(row, side, span)
        elif row == courses - 1 or self._shows(row, side, span):
            self._loose_brick(row, side, span)

    def _shows(self, row, side, span):
        """Whether any of the brick is bare."""
        if side == FRONT_SIDE and crater_recess(self.spec, span, row) > 0.0:
            return True
        low = row * COURSE + self.spec.base
        margin = BARE_SAMPLE_MARGIN
        xs = (span[0] - margin, (span[0] + span[1]) / 2, span[1] + margin)
        zs = (low - margin, low + COURSE / 2, low + COURSE + margin)
        return any(self.fields[side].at(x, z)[1] > -0.03 for x in xs for z in zs)

    def _extent_y(self, side, face):
        """The y extent of a brick whose face stands `face` from the centre line, on the given side; a brick sunk in
        a crater stays inside the wall."""
        return tuple(sorted((side * face, side * max(face - BRICK_DEPTH, SUNK_BACK_LIMIT))))

    def _end_brick(self, row, side, span):
        """The same in every module: its look depends only on the course and the side."""
        course = row + round(self.spec.base / COURSE)
        rng = random.Random(course * 4 + side + 2)
        half = self.spec.length / 2
        start = span[0] if span[0] <= -half + 1e-6 else span[0] + HEAD_JOINT
        end = span[1] if span[1] >= half - 1e-6 else span[1] - HEAD_JOINT
        is_top = row == self.profile.courses_at((start + end) / 2) - 1
        top = (row + 1) * COURSE - (rng.uniform(0.0, TOP_DIP * 0.5) if is_top else BED_JOINT)
        slot = DARK_BRICK_SLOT if rng.random() < DARK_BRICK_SHARE else BRICK_SLOT
        shape = BrickShape((start, end), tuple(sorted((side * BRICK_FACE, side * WYTHE_GAP))), (row * COURSE + BED_JOINT, top),
                           slot, self.spec.top_slot if is_top else slot)
        lay_brick(self.flush, shape, rng, 0.0)

    def _loose_brick(self, row, side, span):
        rng = self.rng
        x = (span[0] + span[1]) / 2
        is_top = row == self.profile.courses_at(x) - 1
        recess = crater_recess(self.spec, span, row) if side == FRONT_SIDE else 0.0
        if not is_top and rng.random() < MISSING_BRICK_SHARE:
            return
        face = BRICK_FACE + rng.uniform(*BRICK_DEPTH_JITTER) - recess
        if rng.random() < SUNK_BRICK_SHARE:
            face -= SUNK_DEPTH
        top = (row + 1) * COURSE - (rng.uniform(0.0, TOP_DIP) if is_top else BED_JOINT)
        slot = DARK_BRICK_SLOT if rng.random() < DARK_BRICK_SHARE else BRICK_SLOT
        top_slot = slot
        if is_top and rng.random() > BROKEN_TOP_SHARE:
            top_slot = self.spec.top_slot
        shape = BrickShape((span[0] + HEAD_JOINT, span[1] - HEAD_JOINT), self._extent_y(side, face),
                           (row * COURSE + BED_JOINT, top), slot, top_slot)
        lay_brick(self.loose, shape, rng, BRICK_CORNER_JITTER)


class Core:
    """The mortar the bricks are bedded in, course by course, sunk where a crater has taken the front."""

    def __init__(self, mesh, spec):
        self.mesh, self.spec = mesh, spec
        self.profile = Profile(spec)

    def build(self):
        courses = round(self.spec.height / COURSE)
        for row in range(courses):
            for start, end, front, standing in self._runs(row):
                if standing:
                    top = (row + 1) * COURSE - (CORE_TOP_DROP if self._is_top(row, start, end) else 0.0)
                    self.mesh.box(((start + end) / 2, (CORE_FACE + front) / 2, (row * COURSE + top) / 2),
                                  (end - start, CORE_FACE - front, top - row * COURSE), "Mortar")

    def _is_top(self, row, start, end):
        return row == self.profile.courses_at((start + end) / 2) - 1

    def _runs(self, row):
        """The course as (start, end, front y, whether it stands) stretches of like columns."""
        half = self.spec.length / 2
        runs = []
        for column in range(self.profile.columns):
            start = -half + column * HALF_BRICK
            span = (start, start + HALF_BRICK)
            x = start + HALF_BRICK / 2
            front = -CORE_FACE + crater_recess(self.spec, span, row)
            standing = row < self.profile.courses_at(x)
            is_top = row == self.profile.courses_at(x) - 1
            key = (round(front, 2), standing, is_top)
            if runs and runs[-1][0] == key:
                runs[-1][1][1] = span[1]
            else:
                runs.append((key, [start, span[1], front, standing]))
        return [run for _, run in runs]


def build_timber(mesh, spec):
    """The lintel beam along the foot of a header, its face just behind where the plaster was."""
    front = -TIMBER_BACK if spec.front.drip_from is None else -CORE_FACE
    mesh.box((0.0, (front + TIMBER_BACK) / 2, TIMBER_HEIGHT / 2),
             (spec.length, TIMBER_BACK - front, TIMBER_HEIGHT - 0.004), "RotWood")


@dataclass
class WallMeshes:
    """A module's parts: the faces and end bricks, and the loose bricks that get worn edges."""

    skin: Mesh = field(default_factory=Mesh)
    loose: Mesh = field(default_factory=Mesh)


def build_wall(spec):
    """The module's meshes and the share of each face still under its skin, front first."""
    meshes = WallMeshes()
    shares = tuple(FaceBuilder(meshes.skin, spec, side).build() for side in (FRONT_SIDE, BACK_SIDE))
    Brickwork(meshes.skin, meshes.loose, spec).build()
    Core(meshes.skin, spec).build()
    if spec.has_timber:
        build_timber(meshes.skin, spec)
    return meshes, shares
