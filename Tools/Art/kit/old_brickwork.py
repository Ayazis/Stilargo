"""Brickwork a century open to the weather, brick by brick: worn and chipped stretchers in washed-out mortar, two
bricks thick, with mortar close to flush and washed out in places, bricks set back or gone, sunk and bulging areas, patches where the outer layer has come off,
stepped cracks, sagging courses, holes right through and tops that are never a clean cut.

A wall runs along x, centred, with its foot at z = 0; side -1 looks along -Y and side +1 along +Y. Courses are laid
from the floor up, so every wall of a house carries the same ones. The half bricks at the two ends, which make a
whole brick with the neighbour's, depend only on the course and the side: any two walls meet without a seam, also
when one is mirrored in X."""
import random
from dataclasses import dataclass, replace

from mathutils import Matrix, Vector, noise

from kit.moss import WIDEST_REACH, cushion, mossy_stretches
from kit.patches import smoothstep

COURSE = 0.1
HALF_BRICK = 0.125
FRONT_SIDE, BACK_SIDE = -1, 1
SIDES = (FRONT_SIDE, BACK_SIDE)

HEAD_JOINT = 0.005  # half of the upright joint between two bricks
BED_JOINT = 0.005
WYTHE_GAP = 0.004  # half the joint between the front and back bricks, seen on a top
MORTAR_RECESS = 0.001  # the mortar stands this far behind the deepest pit of a brick's face
WASHOUT_SCALE = 1.7  # noise per metre of the places where the weather has taken the mortar out deep
WASHOUT_THRESHOLDS = (0.16, 0.4)
WASHOUT_DEPTH = 0.04
DARK_WASH_DEPTH = 0.022  # joints washed out further than this read as dark
SHALLOWEST_CORE = 0.006
RUN_TOLERANCE = 0.004  # mortar this close in depth is laid as one block
END_MORTAR_RECESS = 0.008  # at a wall's end the mortar stands this far inside the brick ends, so the bricks show
END_DARK_SHARE = 0.4  # of the sawn or broken brick ends
HOLE_MORTAR_RECESS = 0.018  # round a hole the mortar has broken back behind the bricks
SHALLOWEST_FACE = 0.028

BRICK_SLOT, DARK_SLOT, PALE_SLOT = "OldBrick", "OldBrickDark", "OldBrickPale"
MORTAR_SLOT, CUT_SLOT = "Mortar", "WallCut"

# Wear of one brick, metres.
# The outline's sides no camera looks at: along the bed and round the two lower corners.
HIDDEN_SIDES = (0, 1, 7)
CORNER_WEAR = (0.001, 0.008)
BROKEN_CORNER = (0.025, 0.055)
BROKEN_CORNER_SHARE = 0.09
EDGE_WEAR = (0.0012, 0.008)  # most arrises are still fairly sharp, a few are rounded right off
OUTLINE_JITTER = 0.002
FACE_PITTING = 0.004
FACE_SETTING = 0.008  # how unevenly the faces stand
WORN_SHARE = 0.09
WORN_SETBACK = (0.008, 0.026)
PROUD_SHARE = 0.03
PROUD = (0.004, 0.01)
BROKEN_SHARE = 0.05
BROKEN_LENGTH_SHARE = (0.45, 0.75)
MISSING_SHARE = 0.015
# Where the weather got into the wall, bricks are gone in clusters.
CLUSTER_SCALE = 2.6
CLUSTER_THRESHOLD = 0.36
CLUSTER_MISSING_SHARE = 0.48
HOLE_DEPTH = 0.065
GAP_DEPTH = 0.08
GAP_MISSING_SHARE = 0.85  # of the bricks within a patch where they have dropped out
GAP_RAGGEDNESS = 0.08
REMNANT_SHARE = 0.55  # of the places a brick has dropped from
REMNANT_LENGTH_SHARE = (0.3, 0.75)
REMNANT_SETBACK = (0.035, 0.06)
REMNANT_DROP = (BED_JOINT, 0.045)

LOSS_DEPTH = 0.062  # a shallow loss: the outer brick is gone and the one behind it shows
LOSS_RAGGEDNESS = 0.09
LOSS_PITTING = 0.012
LOSS_PALE_SHARE = 0.12
END_FADE = 0.35  # bulges and losses stop this far short of a module's ends, so that the joints stay flat

TOP_DROP = 0.035  # how unevenly the top course stands
MOSS_BED_DROP = (0.024, 0.04)  # bricks under moss have weathered lower
MOSS_JOINT_CLEARANCE = 0.066
MOSS_HALF_LENGTH = (0.07, 0.13)
MOSS_HALF_DEPTH = (0.04, 0.065)
MOSS_HEIGHT = (0.028, 0.048)
MOSS_REACH_LIMIT = 0.1  # from the centre line: moss does not overhang a 0.2 m wall
MOSS_HEADROOM = 0.004  # moss stays this close to the wall's height, which its model must not outgrow
TOP_MISSING_SHARE = 0.09
CORE_TOP_DROP = 0.04
TOP_DARK_SHARE = 0.5  # tops that are grimier than the brick's own face

# Tone: a number per brick, dark below the threshold. The large drifts are between the two darker clays only.
DARK_BELOW = -0.23
TONE_DRIFT_SCALE = (0.65, 0.85)  # noise per metre along and up the wall: large soft drifts
TONE_DRIFT = 0.9
TONE_JITTER = 0.2
# Pale lime is left on a few single bricks and in thin washes running down from where the water came.
PALE_SINGLE_SHARE = 0.018
WASHES_PER_METRE = 0.8
WASH_HALF_WIDTH = (0.07, 0.13)
WASH_LENGTH = (0.5, 1.3)
WASH_HEAD = (1.3, 3.2)  # height above the floor a wash starts at
WASH_PALE_SHARE = 0.55  # of the bricks at its head and middle
WASH_SOFTENING = 0.6  # how readily a dark brick in a wash is lifted to the middle clay
WASH_WANDER = 0.05
TONE_JOINT_BLEND = 0.5  # metres from an end over which a module's own drift takes over from the shared one
DAMP_TOP, DAMP_TONE = 0.9, 0.42
EAVE_FOOT, EAVE_TONE = 2.65, 0.3

SAG = 0.026  # how far the courses have settled out of level, away from the joints
SAG_SCALE = (1.4, 0.55)  # noise per metre along and up the wall

CRACK_GAP = (0.017, 0.028)  # half the opening of a crack
CRACK_DROP = 0.022  # how far the bricks to one side of it have slipped
CRACK_SETBACK = 0.03
CRACK_STEP = HALF_BRICK / 2  # a crack climbs in steps of this, as it follows the joints
SHORTEST_PIECE = 0.035
CRACK_END_MARGIN = 0.22
CRACK_PROUD = 0.002
CRACK_DEPTH = 0.035  # how far behind the face the dark of a crack lies
CRACK_BED_HEIGHT = 0.024

LOOSE_BRICKS_PER_METRE = 2.4
LOOSE_YAW = 0.45
LOOSE_TILT = 0.22


@dataclass(frozen=True)
class Bulge:
    """An area of the facade pushed out (positive depth) or sunk in, roughly elliptical."""

    x: float
    z: float
    rx: float
    rz: float
    depth: float

    def at(self, x, z):
        radius = ((x - self.x) / self.rx) ** 2 + ((z - self.z) / self.rz) ** 2
        return self.depth * max(0.0, 1.0 - radius) ** 2


@dataclass(frozen=True)
class FaceDamage:
    """One face's bulges, losses of its outer brick layer and gaps where bricks have dropped out."""

    bulges: tuple = ()
    losses: tuple = ()
    gaps: tuple = ()


@dataclass(frozen=True)
class SteppedCrack:
    """A crack that climbs through joints and bricks from (x, z_from) to z_to, leaning `lean` metres per metre of height."""

    x: float
    z_from: float
    z_to: float
    lean: float


@dataclass(frozen=True)
class WallTop:
    """The courses that stand in each half-brick column, for the front and the back bricks. is_ruined: the wall has
    fallen to this and loose bricks lie on it."""

    front: tuple
    back: tuple
    is_ruined: bool = False

    def courses(self, side, column):
        return (self.front if side == FRONT_SIDE else self.back)[column]


def column_count(length):
    return round(length / HALF_BRICK)


def whole_top(length, height):
    courses = (round(height / COURSE),) * column_count(length)
    return WallTop(courses, courses)


def fallen_top(profile, length, seed, end_courses, limits):
    """A ruin's top: `profile` gives courses at (share of the length, courses) points; each column strays a course or
    so from it within `limits`, and the two columns at each end stand at exactly `end_courses`."""
    columns = column_count(length)
    rng = random.Random(seed)
    wythes = []
    front = [_interpolated(profile, (k + 0.5) / columns) + rng.uniform(-1.0, 1.0) for k in range(columns)]
    for jitter in (0.0, 1.0):
        courses = [min(max(round(c + jitter * rng.choice((-1, 0, 0, 1))), limits[0]), limits[1]) for c in front]
        courses[:2] = courses[-2:] = [end_courses] * 2
        wythes.append(tuple(courses))
    return WallTop(*wythes, is_ruined=True)


def _interpolated(points, x):
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        if x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return points[-1][1]


def _cut_out(pieces, gap):
    """The (start, end) pieces without the stretch `gap`, dropping slivers."""
    low, high = gap
    return [part for start, end in pieces for part in ((start, min(end, low)), (max(start, high), end))
            if part[1] - part[0] > SHORTEST_PIECE]


def brick_spans(length, phase):
    """The (start, end) of each brick along one course: whole bricks, or with half bricks at both ends."""
    half = length / 2
    whole = 2 * HALF_BRICK
    starts = [-half + k * whole for k in range(round(length / whole))]
    if phase == 0:
        return [(start, start + whole) for start in starts]
    middle = [(start + HALF_BRICK, start + HALF_BRICK + whole) for start in starts[:-1]]
    return [(-half, -half + HALF_BRICK), *middle, (half - HALF_BRICK, half)]


@dataclass(frozen=True)
class Brick:
    """A brick in its own frame: u along it from 0, v outwards from the wall's centre line, z up. is_jointed: its
    start lies on a module joint, so it is cut flat there."""

    length: float
    z: tuple
    face: float
    back: float
    slot: str
    top_slot: str
    pitting: float = FACE_PITTING
    is_jointed: bool = False
    has_back: bool = False
    has_underside: bool = False
    end_slot: str = None  # the two ends, where they are sawn or broken and not the brick's face


def _outline(brick, rng):
    """Eight (u, z) points round the brick: each corner chamfered by wear, now and then knocked right off."""
    low, high = brick.z
    cuts = [[rng.uniform(*CORNER_WEAR), rng.uniform(*CORNER_WEAR)] for _ in range(4)]
    if rng.random() < BROKEN_CORNER_SHARE:
        cuts[rng.randrange(4)] = [rng.uniform(*BROKEN_CORNER), rng.uniform(*BROKEN_CORNER) * 0.6]
    start = 0.0 if brick.is_jointed else 1.0
    end = brick.length
    (a, b), (c, d), (e, f), (g, h) = cuts
    points = [(a * start, low), (end - c, low), (end, low + d), (end, high - f), (end - e, high), (g * start, high),
              (0.0, high - h), (0.0, low + b)]
    jittered = []
    for u, z in points:
        is_flat = brick.is_jointed and u == 0.0
        du = 0.0 if is_flat else rng.uniform(-OUTLINE_JITTER, OUTLINE_JITTER)
        dz = rng.uniform(-OUTLINE_JITTER, OUTLINE_JITTER) * 0.6
        jittered.append((u + du, z + dz if low + 0.02 < z < high - 0.02 else z))
    return jittered


def lay_worn_brick(mesh, brick, rng, place):
    """The brick as a weathered solid: a pitted face, worn arrises and sides, with a back where it can be seen. Its
    underside is left open, as no camera looks up into a joint. place maps (u, v, z) into the wall."""
    outline = _outline(brick, rng)
    low, high = EDGE_WEAR
    wear = low + (high - low) * rng.random() ** 2
    centre = (brick.length / 2, (brick.z[0] + brick.z[1]) / 2)

    def inset(u, z):
        is_flat = brick.is_jointed and u == 0.0
        du = 0.0 if is_flat else (wear if u < centre[0] else -wear)
        return u + du, brick.face - rng.uniform(0.0, brick.pitting), z + (wear if z < centre[1] else -wear)

    front = [inset(u, z) for u, z in outline]
    rim = [(u, brick.face - wear - brick.pitting * 0.5, z) for u, z in outline]
    back = [(u, brick.back, z) for u, z in outline]

    def emit(points, slot, towards):
        middle = [sum(p[k] for p in points) / len(points) for k in range(3)]
        facing = place(*(m + t for m, t in zip(middle, towards))) - place(*middle)
        mesh.poly([place(*p) for p in points], slot, facing)

    for k in range(1, 7):
        emit((front[0], front[k], front[k + 1]), brick.slot, (0.0, 0.1, 0.0))
        if brick.has_back:
            emit((back[0], back[k], back[k + 1]), brick.slot, (0.0, -0.1, 0.0))
    for k in range(8):
        j = (k + 1) % 8
        out_u = (outline[k][0] + outline[j][0]) / 2 - centre[0]
        out_z = (outline[k][1] + outline[j][1]) / 2 - centre[1]
        # Sides of a long, low brick: the direction from its middle, weighed by its proportions.
        out = (out_u * 0.1 / brick.length, 0.0, out_z * 0.1 / (brick.z[1] - brick.z[0]))
        is_top = (outline[k][1] + outline[j][1]) / 2 > brick.z[1] - 0.012
        is_end = abs(outline[k][0] - outline[j][0]) < brick.length / 4 and abs(out_u) > brick.length / 4
        slot = brick.top_slot if is_top else (brick.end_slot or brick.slot) if is_end else brick.slot
        emit((front[k], front[j], rim[j], rim[k]), slot, (out[0], 0.05, out[2]))
        if brick.has_underside or k not in HIDDEN_SIDES:
            emit((rim[k], rim[j], back[j], back[k]), slot, out)


@dataclass(frozen=True)
class Wash:
    """A thin run of lime down the wall from (x, head)."""

    x: float
    head: float
    half_width: float
    length: float

    def strength(self, x, z):
        """1 in its upper middle, fading to 0 at its sides and its foot."""
        down = (self.head - z) / self.length
        if not 0.0 <= down <= 1.0:
            return 0.0
        wander = noise.noise(Vector((z * 3.0, self.x * 9.0, 2.2))) * WASH_WANDER * 2.0
        across = 1.0 - abs(x - self.x - wander) / self.half_width
        return max(0.0, across) ** 0.5 * (1.0 - down * down)


class Tones:
    """Which of the three clays each brick is: the two darker ones in large drifts, darker low down and under the top,
    in drifts of its own per module that all come to the same column at the joints; the pale one only on single bricks
    and in thin washes."""

    def __init__(self, length, seed):
        self.half, self.seed = length / 2, seed * 3.71
        self.washes = self._washes(random.Random(seed * 11 + 1))

    def _washes(self, rng):
        count = int(self.half * 2 * WASHES_PER_METRE + rng.random())
        washes = []
        for _ in range(count):
            half_width = rng.uniform(*WASH_HALF_WIDTH)
            reach = max(self.half - half_width - HALF_BRICK, 0.0)
            washes.append(Wash(rng.uniform(-reach, reach), rng.uniform(*WASH_HEAD), half_width,
                               rng.uniform(*WASH_LENGTH)))
        return washes

    def _height_bias(self, z):
        damp = DAMP_TONE * (1.0 - smoothstep(0.0, DAMP_TOP, z))
        eave = EAVE_TONE * smoothstep(EAVE_FOOT, EAVE_FOOT + 0.5, z)
        return -damp - eave

    def _shared(self, z):
        return self._height_bias(z) + noise.noise(Vector((0.37, z * 1.3, 7.7))) * 0.4

    def _own(self, x, z):
        along, up = TONE_DRIFT_SCALE
        drift = noise.noise(Vector((x * along + self.seed, z * up, 0.5))) * TONE_DRIFT
        return self._height_bias(z) + drift

    def straddling(self, z, rng):
        return self._slot(self._shared(z) + rng.uniform(-TONE_JITTER, TONE_JITTER))

    def at(self, x, z, rng):
        share = smoothstep(0.0, TONE_JOINT_BLEND, self.half - abs(x))
        shared = self._shared(z)
        slot = self._slot(shared + (self._own(x, z) - shared) * share + rng.uniform(-TONE_JITTER, TONE_JITTER))
        return self._limed(slot, x, z, rng)

    def _limed(self, slot, x, z, rng):
        wash = max((wash.strength(x, z) for wash in self.washes), default=0.0)
        if rng.random() < max(wash * WASH_PALE_SHARE, PALE_SINGLE_SHARE):
            return PALE_SLOT
        return BRICK_SLOT if rng.random() < wash * WASH_SOFTENING * 2.0 else slot

    @staticmethod
    def _slot(value):
        return DARK_SLOT if value < DARK_BELOW else BRICK_SLOT


@dataclass(frozen=True)
class Masonry:
    """What a module's brickwork is: its size, the height of its foot above the floor, how far each side's brick faces
    stand from the centre line (by side), its top and its damage (bulges and losses on the front)."""

    length: float
    height: float
    base: float
    seed: int
    faces: dict
    top: WallTop
    bulges: tuple = ()
    losses: tuple = ()
    cracks: tuple = ()
    moss: float = 0.0  # the share of the top that moss grows on
    gaps: tuple = ()  # patches of the front where bricks have dropped out
    hole: object = None  # a kit.wall_hole.WallHole right through both sides
    back_damage: FaceDamage = FaceDamage()
    closed_above: int = None  # the course from which the top has broken down, so that bricks show from all sides

    def damage(self, side):
        return FaceDamage(self.bulges, self.losses, self.gaps) if side == FRONT_SIDE else self.back_damage


class Brickwork:
    """Lays both sides of a module; is_hidden(side, span, z_span) says which bricks the plaster buries."""

    def __init__(self, mesh, masonry, is_hidden):
        self.mesh, self.masonry, self.is_hidden = mesh, masonry, is_hidden
        self.tones = Tones(masonry.length, masonry.seed)
        self.rng = random.Random(masonry.seed * 7 + 3)
        self.core = {}  # (side, row, column): (depth of the mortar's face, its slot)
        self.tops = {}  # (side, column): height of the top brick that stands there
        moss_rng = random.Random(masonry.seed * 17 + 9)
        half_run = masonry.length / 2 - MOSS_JOINT_CLEARANCE
        self.moss = {side: mossy_stretches(half_run, masonry.moss, moss_rng) for side in SIDES}
        self.crack_paths = [self._crack_path(crack) for crack in masonry.cracks]

    def build(self):
        for side in SIDES:
            for row in range(self._rows(side)):
                for span in brick_spans(self.masonry.length, self._phase(side, row)):
                    self._span(side, row, span)
        self._open_cracks()
        self._lay_core()
        self._lay_cracks()
        self._grow_moss()
        if self.masonry.top.is_ruined:
            self._scatter_on_top()

    def _rows(self, side):
        return max(self.masonry.top.courses(side, k) for k in range(column_count(self.masonry.length)))

    def _course(self, row):
        """The course's number from the floor up."""
        return row + round(self.masonry.base / COURSE)

    def _phase(self, side, row):
        return (self._course(row) + (side == BACK_SIDE)) % 2

    def _column(self, x):
        column = int((x + self.masonry.length / 2) / HALF_BRICK)
        return min(max(column, 0), column_count(self.masonry.length) - 1)

    def _span(self, side, row, span):
        """One brick's place, narrowed to the half that still stands where the top has stepped down."""
        columns = [self._column(span[0] + 0.01), self._column(span[1] - 0.01)]
        standing = [row < self.masonry.top.courses(side, k) for k in columns]
        if not any(standing):
            return
        if not all(standing):
            middle = (span[0] + span[1]) / 2
            span = (span[0], middle) if standing[0] else (middle, span[1])
        half = self.masonry.length / 2
        is_half = span[1] - span[0] < HALF_BRICK * 1.5
        if is_half and (span[0] <= -half + 1e-6 or span[1] >= half - 1e-6):
            self._straddling_brick(side, row, span)
        else:
            self._brick(side, row, span)

    def _is_top(self, side, row, span):
        return any(row == self.masonry.top.courses(side, self._column(x)) - 1
                   for x in (span[0] + 0.01, span[1] - 0.01))

    def _placement(self, side, origin, direction, lift=0.0):
        return lambda u, v, z: Vector((origin + direction * u, side * v, z + lift))

    def _straddling_brick(self, side, row, span):
        """The same in every module: its look depends only on the course, the side and the face's depth."""
        course, face = self._course(row), self.masonry.faces[side]
        rng = random.Random(course * 16 + side * 4 + round(face * 100))
        half = self.masonry.length / 2
        depth = face - rng.uniform(0.0, FACE_SETTING)
        is_top = self._is_top(side, row, span)
        top = (row + 1) * COURSE - (0.0 if is_top else BED_JOINT)
        slot = self.tones.straddling((course + 0.5) * COURSE, rng)
        end_slot = self._end_tone(rng)
        brick = Brick(HALF_BRICK - HEAD_JOINT, (row * COURSE + BED_JOINT, top), depth, WYTHE_GAP, slot,
                      self._top_slot(slot, rng) if is_top else slot, is_jointed=True,
                      has_back=is_top, end_slot=end_slot)
        is_first = span[0] < 0 and span[0] <= -half + 1e-6
        lay_worn_brick(self.mesh, brick, rng,
                       self._placement(side, -half if is_first else half, 1 if is_first else -1))
        self._bed(side, row, span, (depth - brick.pitting - MORTAR_RECESS, MORTAR_SLOT))

    @staticmethod
    def _end_tone(rng):
        return DARK_SLOT if rng.random() < END_DARK_SHARE else BRICK_SLOT

    def _top_slot(self, slot, rng):
        return DARK_SLOT if rng.random() < TOP_DARK_SHARE else slot

    def _bed(self, side, row, span, mortar):
        for column in range(self._column(span[0] + 0.01), self._column(span[1] - 0.01) + 1):
            self.core[side, row, column] = mortar

    def _brick(self, side, row, span):
        face = self.masonry.faces[side]
        is_top = self._is_top(side, row, span)
        is_buried = not is_top and not self._is_end(span)
        if is_buried and self.is_hidden(side, span, (row * COURSE, (row + 1) * COURSE)):
            self._bed(side, row, span, self._mortar(side, row, span, (face, FACE_PITTING)))
        elif self._is_missing(side, row, span):
            self._bed(side, row, span, self._empty_bed(side, row, span))
            if self.rng.random() < REMNANT_SHARE:
                self._remnant(side, row, span)
        else:
            self._weathered_brick(side, row, span)

    def _remnant(self, side, row, span):
        """The broken stump a dropped brick has left in the back of its place."""
        length = (span[1] - span[0]) * self.rng.uniform(*REMNANT_LENGTH_SHARE)
        start = self.rng.uniform(span[0] + HEAD_JOINT, span[1] - HEAD_JOINT - length)
        depth = max(self.masonry.faces[side] - self.rng.uniform(*REMNANT_SETBACK), SHALLOWEST_FACE)
        brick = Brick(length, (row * COURSE + BED_JOINT, (row + 1) * COURSE - self.rng.uniform(*REMNANT_DROP)),
                      depth, WYTHE_GAP, DARK_SLOT, DARK_SLOT, LOSS_PITTING)
        for piece in self._pieces(side, row, (start, start + length)):
            self._piece(side, row, piece, replace(brick, length=piece[1] - piece[0]))

    def _is_end(self, span):
        half = self.masonry.length / 2
        return span[0] <= -half + 1e-6 or span[1] >= half - 1e-6

    def _middle(self, row, span):
        return (span[0] + span[1]) / 2, self.masonry.base + (row + 0.5) * COURSE

    def _is_missing(self, side, row, span):
        if self._is_end(span):
            return False
        is_top = self._is_top(side, row, span)
        share = TOP_MISSING_SHARE if is_top else self._missing_share(side, *self._middle(row, span))
        return self.rng.random() < share

    def _weathered_brick(self, side, row, span):
        x, z = self._middle(row, span)
        rng, is_top = self.rng, self._is_top(side, row, span)
        is_lost = self._is_lost(side, x, z)
        depth, ends, pitting = self._wear(side, span, self._depth(side, x, z), is_lost)
        # Set back here, so that the mortar follows the brick and does not bury it.
        if self._is_slipped(row, x):
            depth = max(depth - CRACK_SETBACK, SHALLOWEST_FACE)
        top = (row + 1) * COURSE - (self._top_drop(side, span) if is_top else BED_JOINT)
        slot = self._inner_tone() if is_lost else self.tones.at(x, z, rng)
        top_slot = self._top_slot(slot, rng) if is_top else slot
        is_broken_into = self._is_broken_into(row, span)
        end_slot = self._end_tone(rng) if self._is_end(span) or is_broken_into else None
        for piece in self._pieces(side, row, ends):
            self._piece(side, row, piece, Brick(piece[1] - piece[0], (row * COURSE + BED_JOINT, top), depth,
                                                WYTHE_GAP, slot, top_slot, pitting,
                                                has_back=is_top or is_broken_into, has_underside=is_broken_into,
                                                end_slot=end_slot))
        self._bed(side, row, span, self._mortar(side, row, span, (depth, pitting)))
        if is_top:
            for column in range(self._column(span[0] + 0.01), self._column(span[1] - 0.01) + 1):
                self.tops[side, column] = top

    def _empty_bed(self, side, row, span):
        """What shows where a brick has gone: dark, and black and deeper where a whole patch has dropped out."""
        face = self.masonry.faces[side]
        if self._is_in_gap(side, *self._middle(row, span)):
            return max(face - GAP_DEPTH, SHALLOWEST_CORE), CUT_SLOT
        return max(face - HOLE_DEPTH, SHALLOWEST_CORE), DARK_SLOT

    def _mortar(self, side, row, span, brick_face):
        """(depth, slot): close behind the brick face (depth, pitting), but deep and dark on the facade where the
        weather has washed it out."""
        x, z = self._middle(row, span)
        depth, pitting = brick_face
        low, high = WASHOUT_THRESHOLDS
        wash = noise.noise(Vector((x * WASHOUT_SCALE, z * WASHOUT_SCALE, self.masonry.seed * 1.7 + side * 5.0)))
        fade = smoothstep(HALF_BRICK, END_FADE, self.masonry.length / 2 - abs(x))
        washed = smoothstep(low, high, wash) * WASHOUT_DEPTH * fade
        is_dark = side == FRONT_SIDE and washed > DARK_WASH_DEPTH
        return max(depth - pitting - MORTAR_RECESS - washed, SHALLOWEST_CORE), CUT_SLOT if is_dark else MORTAR_SLOT

    def _top_drop(self, side, span):
        is_mossy = any(start < span[1] and end > span[0] for start, end in self.moss[side])
        return self.rng.uniform(*MOSS_BED_DROP) if is_mossy else self.rng.uniform(0.0, TOP_DROP)

    def _wear(self, side, span, depth, is_lost):
        """(face depth, ends, pitting) after what broke off, wore back or pushed out."""
        rng = self.rng
        pitting = FACE_PITTING
        if is_lost:
            depth, pitting = depth - LOSS_DEPTH, LOSS_PITTING
        start, end = span[0] + HEAD_JOINT, span[1] - HEAD_JOINT
        if not self._is_end(span) and rng.random() < BROKEN_SHARE:
            end = start + (end - start) * rng.uniform(*BROKEN_LENGTH_SHARE)
            depth -= rng.uniform(*WORN_SETBACK)
            pitting = LOSS_PITTING
        elif rng.random() < WORN_SHARE:
            depth -= rng.uniform(*WORN_SETBACK)
        elif side == FRONT_SIDE and rng.random() < PROUD_SHARE:
            depth += rng.uniform(*PROUD)
        return max(depth, SHALLOWEST_FACE), (start, end), pitting

    def _pieces(self, side, row, ends):
        """The brick's ends, or those of what a crack and the hole have left of it."""
        pieces = [ends]
        for path in self.crack_paths:
            if row not in path:
                continue
            x, gap = path[row]
            pieces = _cut_out(pieces, (x - gap, x + gap))
        span = self._hole_span(side, row)
        return pieces if span is None else _cut_out(pieces, span)

    def _hole_span(self, side, row):
        return None if self.masonry.hole is None else self.masonry.hole.span(side, row)

    def _is_broken_into(self, row, stretch):
        """Whether a hole or a broken top opens the wall at this course, so that the brick is seen from all sides."""
        if self.masonry.closed_above is not None and row >= self.masonry.closed_above:
            return True
        return self.masonry.hole is not None and self.masonry.hole.is_near(row, stretch)

    def _is_slipped(self, row, x):
        """Whether the brick has slipped with the side of a crack it lies on."""
        return any(row in path and 0.0 < x - path[row][0] < 2 * HALF_BRICK for path in self.crack_paths)

    def _piece(self, side, row, ends, brick):
        x = (ends[0] + ends[1]) / 2
        lift = self._sag(x, row) - (CRACK_DROP if self._is_slipped(row, x) else 0.0)
        if row == 0:
            lift = max(lift, -BED_JOINT)
        if self._is_top(side, row, ends):
            lift = min(lift, 0.0)
        lay_worn_brick(self.mesh, brick, self.rng, self._placement(side, ends[0], 1, lift))

    def _sag(self, x, row):
        """How far the course has settled or heaved at x; level at the joints, where neighbours must meet."""
        along, up = SAG_SCALE
        height = self.masonry.base + row * COURSE
        fade = smoothstep(HALF_BRICK, END_FADE, self.masonry.length / 2 - abs(x))
        return noise.noise(Vector((x * along + self.masonry.seed * 2.3, height * up, 3.1))) * SAG * 2.0 * fade

    def _inner_tone(self):
        """The bricks behind a lost outer layer never saw lime or rain: dark, a few dusty."""
        return BRICK_SLOT if self.rng.random() < LOSS_PALE_SHARE else DARK_SLOT

    def _missing_share(self, side, x, z):
        if self._is_in_gap(side, x, z):
            return GAP_MISSING_SHARE
        cluster = noise.noise(Vector((x * CLUSTER_SCALE, z * CLUSTER_SCALE, self.masonry.seed * 0.91 + side * 13.0)))
        return CLUSTER_MISSING_SHARE if cluster > CLUSTER_THRESHOLD else MISSING_SHARE

    def _is_in_gap(self, side, x, z):
        wander = noise.noise(Vector((x * 6.0, z * 6.0, self.masonry.seed * 0.53))) * GAP_RAGGEDNESS
        return any(gap.depth_inside(x + wander, z + wander) > 0.0 for gap in self.masonry.damage(side).gaps)

    def _depth(self, side, x, z):
        """How far the brick face at (x, z) stands out: pushed out by a bulge, or sunk in."""
        face = self.masonry.faces[side]
        fade = smoothstep(0.0, END_FADE, self.masonry.length / 2 - abs(x))
        bulge = sum(bulge.at(x, z) for bulge in self.masonry.damage(side).bulges) * fade
        return face + bulge - self.rng.uniform(0.0, FACE_SETTING)

    def _is_lost(self, side, x, z):
        if self.masonry.length / 2 - abs(x) < HALF_BRICK * 2:
            return False
        wander = noise.noise(Vector((x * 5.0, z * 5.0, self.masonry.seed))) * LOSS_RAGGEDNESS
        return any(loss.depth_inside(x + wander, z + wander) > 0.0 for loss in self.masonry.damage(side).losses)

    def _crack_path(self, crack):
        """{row: (x of the crack in that course, half its opening)}."""
        half = self.masonry.length / 2
        path = {}
        for row in range(round(self.masonry.height / COURSE)):
            z = self.masonry.base + (row + 0.5) * COURSE
            if not crack.z_from <= z <= crack.z_to:
                continue
            x = crack.x + crack.lean * (z - crack.z_from) + noise.noise(Vector((z * 7.0, crack.x, 0.0))) * 0.09
            x = round(x / CRACK_STEP) * CRACK_STEP
            if abs(x) <= half - CRACK_END_MARGIN:
                path[row] = (x, self.rng.uniform(*CRACK_GAP))
        return path

    def _lay_core(self):
        """The mortar the bricks are bedded in, a block per stretch of like depth in each course."""
        for side in SIDES:
            for row in range(self._rows(side)):
                for start, end, (depth, slot, is_top) in self._runs(side, row):
                    top = (row + 1) * COURSE - (CORE_TOP_DROP if is_top else 0.0)
                    half = self.masonry.length / 2
                    run = (-half + start * HALF_BRICK, -half + end * HALF_BRICK)
                    for x in self._core_stretches(side, row, run):
                        self._mortar_block(x, side * depth, (row * COURSE, top), (slot, CUT_SLOT if is_top else slot))
                        if self._is_broken_into(row, x):
                            self._close_block(x, side * depth, (row * COURSE, top), slot)

    def _core_stretches(self, side, row, run):
        span = self._hole_span(side, row)
        if span is None:
            return [run]
        return _cut_out([run], (span[0] - HOLE_MORTAR_RECESS, span[1] + HOLE_MORTAR_RECESS))

    def _mortar_block(self, x, y, z, slots):
        """The block's face, top and ends (slots: its own and its top's); it stands back to back with the other side's."""
        slot, top_slot = slots
        half = self.masonry.length / 2
        # The face and top run on to the joint; an end there stands back behind the brick ends.
        ends = (x[0] + END_MORTAR_RECESS if x[0] <= -half + 1e-6 else x[0],
                x[1] - END_MORTAR_RECESS if x[1] >= half - 1e-6 else x[1])
        corners = [(u, v, w) for u in x for v in (0.0, y) for w in z]
        for keys, facing in (((2, 6, 7, 3), (0, y, 0)), ((1, 5, 7, 3), (0, 0, 1))):
            self.mesh.poly([corners[key] for key in keys], top_slot if facing[2] > 0 else slot, facing)
        for u, outward in zip(ends, (-1, 1)):
            self.mesh.poly([(u, 0.0, z[0]), (u, y, z[0]), (u, y, z[1]), (u, 0.0, z[1])], slot, (outward, 0, 0))

    def _close_block(self, x, y, z, slot):
        """The block's back and underside, which show where the hole has taken what stood against them."""
        back = [(x[0], 0.0, z[0]), (x[1], 0.0, z[0]), (x[1], 0.0, z[1]), (x[0], 0.0, z[1])]
        self.mesh.poly(back, slot, (0, -y, 0))
        under = [(x[0], 0.0, z[0]), (x[1], 0.0, z[0]), (x[1], y, z[0]), (x[0], y, z[0])]
        self.mesh.poly(under, slot, (0, 0, -1))

    def _runs(self, side, row):
        """The course's standing columns as (first, past last, (depth, slot, is top)) stretches, each as deep as its
        deepest column."""
        runs = []  # [first, past last, (slot, is top), shallowest, deepest]
        for column in range(column_count(self.masonry.length)):
            courses = self.masonry.top.courses(side, column)
            if row >= courses:
                continue
            depth, slot = self.core.get((side, row, column), (self._plain_mortar(side), MORTAR_SLOT))
            depth, key = max(depth, SHALLOWEST_CORE), (slot, row == courses - 1)
            if runs and runs[-1][1] == column and runs[-1][2] == key:
                low, high = min(runs[-1][3], depth), max(runs[-1][4], depth)
                if high - low <= RUN_TOLERANCE:
                    runs[-1][1:] = [column + 1, key, low, high]
                    continue
            runs.append([column, column + 1, key, depth, depth])
        return [(first, last, (low, *key)) for first, last, key, low, _ in runs]

    def _plain_mortar(self, side):
        return self.masonry.faces[side] - FACE_PITTING - MORTAR_RECESS

    def _open_cracks(self):
        """The mortar is gone from around a crack, so that its dark lies deep between the split bricks."""
        for path, side in ((path, side) for path in self.crack_paths for side in SIDES):
            for row, (x, gap) in path.items():
                deepest = max(self.masonry.faces[side] - CRACK_DEPTH, SHALLOWEST_CORE)
                for column in range(self._column(x - gap), self._column(x + gap) + 1):
                    self.core[side, row, column] = (deepest, MORTAR_SLOT)

    def _lay_cracks(self):
        """Dark gaps deep in the split courses, joined along the bed joints between them."""
        for path, side in ((path, side) for path in self.crack_paths for side in SIDES):
            for row, (x, gap) in sorted(path.items()):
                column = self._column(x)
                if row >= self.masonry.top.courses(side, column):
                    continue
                depth = self.core.get((side, row, column), (self._plain_mortar(side),))[0]
                y = side * (depth + CRACK_PROUD)
                self._dark_quad((x - gap, x + gap), (row * COURSE, (row + 1) * COURSE), y)
                if row + 1 in path and row + 1 < self.masonry.top.courses(side, column):
                    low, high = sorted((x, path[row + 1][0]))
                    top = (row + 1) * COURSE
                    self._dark_quad((low - gap, high + gap),
                                    (top - CRACK_BED_HEIGHT / 2, top + CRACK_BED_HEIGHT / 2), y)

    def _dark_quad(self, x, z, y):
        self.mesh.poly([(x[0], y, z[0]), (x[1], y, z[0]), (x[1], y, z[1]), (x[0], y, z[1])], CUT_SLOT, (0, y, 0))

    def _grow_moss(self):
        rng = random.Random(self.masonry.seed * 19 + 2)
        for side, stretches in self.moss.items():
            for start, end in stretches:
                for column in range(self._column(start), self._column(end) + 1):
                    if (side, column) in self.tops:
                        self._moss_cushion(side, column, rng)

    def _moss_cushion(self, side, column, rng):
        half_length = rng.uniform(*MOSS_HALF_LENGTH)
        half_depth = rng.uniform(*MOSS_HALF_DEPTH)
        reach = self.masonry.length / 2 - MOSS_JOINT_CLEARANCE - half_length * WIDEST_REACH
        if reach < 0.0:
            return
        x = -self.masonry.length / 2 + (column + 0.5) * HALF_BRICK + rng.uniform(-0.04, 0.04)
        out = self.masonry.faces[side] * rng.uniform(0.25, 0.65)
        y = side * min(out, MOSS_REACH_LIMIT - half_depth * WIDEST_REACH)
        base = self.tops[side, column] - 0.004
        highest = self.masonry.top.courses(side, column) * COURSE + MOSS_HEADROOM
        height = min(rng.uniform(*MOSS_HEIGHT), highest - base)
        cushion(self.mesh, (min(max(x, -reach), reach), y, base), (half_length, half_depth, height), rng)

    def _scatter_on_top(self):
        """Loose bricks left lying on a fallen wall."""
        rng = random.Random(self.masonry.seed * 13 + 5)
        half = self.masonry.length / 2
        highest = max(self.masonry.top.front) - 2
        for _ in range(round(self.masonry.length * LOOSE_BRICKS_PER_METRE)):
            x = rng.uniform(-half + 0.3, half - 0.3) if half > 0.3 else 0.0
            columns = [self._column(x + dx) for dx in (-0.08, 0.0, 0.08)]
            courses = max(self.masonry.top.courses(side, k) for side in SIDES for k in columns)
            if courses > highest:
                continue
            self._loose_brick(Vector((x, rng.uniform(-0.015, 0.015), courses * COURSE + 0.035)), rng)

    def _loose_brick(self, centre, rng):
        length = rng.uniform(0.12, 0.2)
        turn = (Matrix.Rotation(rng.uniform(-LOOSE_YAW, LOOSE_YAW), 3, "Z")
                @ Matrix.Rotation(rng.uniform(-LOOSE_TILT, LOOSE_TILT), 3, "Y"))
        slot = self.tones.at(centre.x, self.masonry.base + centre.z, rng)
        brick = Brick(length, (-0.042, 0.042), 0.048, -0.048, slot, self._top_slot(slot, rng), has_back=True)
        lay_worn_brick(self.mesh, brick, rng, lambda u, v, z: centre + turn @ Vector((u - length / 2, v, z)))
