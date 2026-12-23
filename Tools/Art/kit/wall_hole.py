"""A hole a century has broken right through a wall: a ragged, stepped opening that is not the same on both faces,
with broken core, loose and hanging bricks round it. kit.old_brickwork leaves the bricks and mortar out."""
import random
from dataclasses import dataclass, replace

from mathutils import Matrix, Vector

from kit.old_brickwork import BACK_SIDE, BRICK_SLOT, COURSE, DARK_SLOT, FRONT_SIDE, Brick, lay_worn_brick
from kit.patches import Patch

END_MARGIN = 0.205  # the hole keeps this far from both ends
LOWEST_COURSE, COURSE_PAST_HIGHEST = 6, 26  # between 0.6 and 2.6 m above the floor
WIDEST = 1.08
EDGE_STEP = (-0.11, 0.075)  # how far a few courses' ends stray from the outline together
EDGE_STEP_COURSES = (1, 3)
EDGE_JITTER = 0.025  # and each course's on its own
SKEW = 0.14  # how far the top and the foot lean apart
NARROWEST_HALF = 0.11
OUTLINE_SQUARENESS = 2.6  # exponent of the outline: 2 is an ellipse, more is fuller at the corners
FACE_SHIFT = (0.025, 0.05)  # how far apart the two faces' openings stand
TORN_BACK = (0.17, 0.2)  # how far past the hole (along, up) the plaster is gone
CRACK_LEAN = (0.3, 0.55)

STUB_SHARE = 0.3  # of the courses' ends that keep a broken brick of the core sticking out
STUB_LENGTH = (0.07, 0.13)
STUB_REACH = (0.015, 0.05)  # how far a stub sticks into the opening
CORE_Y = 0.028  # a stub's middle stands this far to either side of the centre line
BRICK_HALF_HEIGHT, BRICK_HALF_DEPTH = 0.042, 0.044
FALLEN_ON_SILL = 3
HANGING_TILT = (0.45, 0.85)


@dataclass(frozen=True)
class HoleShape:
    """The hole as drawn: its middle (along the wall from its centre, height above the floor) and half sizes."""

    x: float
    z: float
    half_width: float
    half_height: float

    def open_in(self, length, seed):
        return WallHole(self, length, seed)


class WallHole:
    """The courses the hole takes and, per side, the stretch of each it takes."""

    def __init__(self, shape, length, seed):
        self.shape, self.reach, self.seed = shape, length / 2 - END_MARGIN, seed
        rng = random.Random(seed * 29 + 11)
        shift = rng.choice((-1.0, 1.0)) * rng.uniform(*FACE_SHIFT)
        self.skew = rng.choice((-1.0, 1.0)) * rng.uniform(SKEW / 2, SKEW)
        self.spans = {FRONT_SIDE: self._spans(shift / 2, rng), BACK_SIDE: self._spans(-shift / 2, rng)}
        self.lean = rng.choice((-1.0, 1.0)) * rng.uniform(*CRACK_LEAN)

    def _spans(self, shift, rng):
        shape = self.shape
        spans = {}
        lows, highs = stepped(rng), stepped(rng)
        for row in range(LOWEST_COURSE, COURSE_PAST_HIGHEST):
            up = ((row + 0.5) * COURSE - shape.z) / shape.half_height
            if abs(up) >= 1.0:
                continue
            half = max(shape.half_width * (1.0 - abs(up) ** OUTLINE_SQUARENESS) ** 0.5, NARROWEST_HALF)
            middle = shape.x + shift + self.skew * up / 2
            low = max(middle - half - next(lows), -self.reach)
            high = min(middle + half + next(highs), self.reach, low + WIDEST)
            spans[row] = (low, max(high, low + NARROWEST_HALF * 2))
        return spans

    def span(self, side, row):
        """(from, to) along the wall that the course has lost on this side, or none."""
        return self.spans[side].get(row)

    def is_near(self, row, stretch):
        """Whether the bricks on this stretch of the course may be seen from all sides: here, every one of a course
        beside the hole."""
        return any(row + k in spans for spans in self.spans.values() for k in (-1, 0, 1))

    def torn_back(self, sheet, side):
        """The sheet on this side without the plaster round the hole."""
        along, up = TORN_BACK
        patch = Patch(self.shape.x, self.shape.z, self.shape.half_width + along, self.shape.half_height + up)
        return replace(sheet, holes=(patch,))

    def crack_start(self):
        """(x, height, lean) of a crack running off the hole's upper corner."""
        top = max(self.spans[FRONT_SIDE])
        low, high = self.spans[FRONT_SIDE][top]
        return (high if self.lean > 0 else low), (top + 1) * COURSE - COURSE / 2, self.lean


def stepped(rng, step_range=EDGE_STEP):
    """How far each course's end reaches past the outline: a few courses together, then another step."""
    while True:
        step = rng.uniform(*step_range)
        for _ in range(rng.randint(*EDGE_STEP_COURSES)):
            yield step + rng.uniform(-EDGE_JITTER, EDGE_JITTER)


def break_edges(mesh, hole, tones):
    """Loose bricks round the hole: broken ones of the core sticking out of its sides, some fallen on its sill and one
    or two still hanging."""
    rng = random.Random(hole.seed * 41 + 7)
    for side, spans in hole.spans.items():
        for row, span in spans.items():
            for edge, inwards in zip(span, (1, -1)):
                if rng.random() < STUB_SHARE:
                    _stub(mesh, (edge, side, row), inwards, tones, rng)
    _fallen_on_sill(mesh, hole, tones, rng)
    _hanging(mesh, hole, tones, rng)


def _stub(mesh, place, inwards, tones, rng):
    edge, side, row = place
    length = rng.uniform(*STUB_LENGTH)
    centre = Vector((edge + inwards * (rng.uniform(*STUB_REACH) - length / 2), side * CORE_Y, (row + 0.5) * COURSE))
    turn = Matrix.Rotation(rng.uniform(-0.25, 0.25), 3, "Z") @ Matrix.Rotation(rng.uniform(-0.2, 0.2), 3, "Y")
    _brick(mesh, (centre, turn, length), _slot(tones, centre, rng), rng)


def _fallen_on_sill(mesh, hole, tones, rng):
    lowest = min(hole.spans[FRONT_SIDE])
    low, high = hole.spans[FRONT_SIDE][lowest]
    for _ in range(FALLEN_ON_SILL):
        length = rng.uniform(0.09, 0.17)
        centre = Vector((rng.uniform(low + length / 2, max(high - length / 2, low + length / 2)),
                         rng.uniform(-0.03, 0.02), lowest * COURSE + BRICK_HALF_HEIGHT))
        turn = Matrix.Rotation(rng.uniform(-0.35, 0.35), 3, "Z") @ Matrix.Rotation(rng.uniform(-0.18, 0.18), 3, "Y")
        _brick(mesh, (centre, turn, length), _slot(tones, centre, rng), rng)


def _hanging(mesh, hole, tones, rng):
    """A brick tipped out of the soffit's corner, and one half out of a side, a little higher than the sill."""
    spans = hole.spans[FRONT_SIDE]
    rows = sorted(spans)
    for row, edge_index, drop in ((rows[-1], rng.randrange(2), -0.03), (rows[len(rows) // 3], rng.randrange(2), 0.0)):
        edge, inwards = spans[row][edge_index], 1 if edge_index == 0 else -1
        tilt = rng.uniform(*HANGING_TILT) * (1.0 if inwards > 0 else -1.0)
        length = rng.uniform(0.17, 0.22)
        turn = Matrix.Rotation(tilt, 3, "Y")
        # Its outer end stays bedded in the edge; the rest dips into the opening.
        anchor = Vector((edge - inwards * 0.04, -CORE_Y, (row + 0.5) * COURSE + drop))
        centre = anchor + turn @ Vector((inwards * length / 2, 0.0, 0.0))
        _brick(mesh, (centre, turn, length), _slot(tones, centre, rng), rng)


def _slot(tones, centre, rng):
    return DARK_SLOT if rng.random() < 0.35 else tones.straddling(centre.z, rng)


def _brick(mesh, pose, slot, rng):
    centre, turn, length = pose
    brick = Brick(length, (-BRICK_HALF_HEIGHT, BRICK_HALF_HEIGHT), BRICK_HALF_DEPTH, -BRICK_HALF_DEPTH, slot, slot,
                  has_back=True, has_underside=True, end_slot=BRICK_SLOT)
    lay_worn_brick(mesh, brick, rng, lambda u, v, z: centre + turn @ Vector((u - length / 2, v, z)))
