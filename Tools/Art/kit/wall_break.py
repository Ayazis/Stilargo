"""The shapes a century breaks out of an inner wall: holes of any outline right through it, and bites out of its top.
The plaster goes with the bricks, unevenly: more of it on one side than on another."""
import random
from dataclasses import dataclass, replace

from kit.old_brickwork import BACK_SIDE, COURSE, FRONT_SIDE, HALF_BRICK, SteppedCrack, WallTop, column_count
from kit.patches import Patch
from kit.wall_hole import END_MARGIN, NARROWEST_HALF, WallHole, stepped

OUTLINE_STEP = (-0.055, 0.04)  # how far a few courses' ends stray from the outline together: less than the outline's own shape
FACE_SHIFT = 0.025  # how far apart the two faces' openings stand
LOBES_PER_SIDE = (1, 2)  # where the plaster has come away further than the bricks have
LOBE_HALF_WIDTH = (0.1, 0.3)
LOBE_HALF_HEIGHT = (0.12, 0.42)
LOBE_END_CLEARANCE = 0.1  # from both joints, where a held sheet must stay whole
SEEN_BESIDE = 0.2  # how far from the opening a brick's hidden faces still show through it
OPEN_SKY = 4.0  # higher than any wall
BITE_END_COLUMNS = 2  # half bricks that stand to full height at each end
BITE_DEEPEST = 1.6


@dataclass(frozen=True)
class BrickGap:
    """Where bricks have gone, as (x from, x to, z from, z to) blocks."""

    blocks: tuple
    tear_share: float = 1.0

    def depth_inside(self, x, z):
        """Metres the point lies inside (negative: how far outside)."""
        outside = min(_distance(block, x, z) for block in self.blocks)
        return -outside if outside > 0.0 else 0.01


def _distance(block, x, z):
    x0, x1, z0, z1 = block
    return (max(x0 - x, x - x1, 0.0) ** 2 + max(z0 - z, z - z1, 0.0) ** 2) ** 0.5


def _lobes(blocks, half, rng):
    """Patches of plaster gone beyond the break, at corners picked round it."""
    lobes = []
    for _ in range(rng.randint(*LOBES_PER_SIDE)):
        x0, x1, z0, z1 = rng.choice(blocks)
        rx = rng.uniform(*LOBE_HALF_WIDTH)
        limit = half - LOBE_END_CLEARANCE - rx
        if limit <= 0.0:
            continue
        x = min(max(rng.choice((x0, x1)), -limit), limit)
        lobes.append(Patch(x, min(rng.choice((z0, z1)), 3.0), rx, rng.uniform(*LOBE_HALF_HEIGHT)))
    return tuple(lobes)


@dataclass(frozen=True)
class HoleOutline:
    """A hole's outline as (x from the wall's middle, height above the floor) corners on a 2 m wall, level courses
    crossing it once. crack: (x, height, to height, lean) of the stepped cracks running off it."""

    corners: tuple
    cracks: tuple = ()
    mirrored: bool = False

    def open_in(self, length, seed):
        return OutlineHole(self, length, seed)

    def fitted(self, length):
        """The corners for a wall of this length: narrowed to stay clear of the ends, mirrored if asked."""
        reach = length / 2 - END_MARGIN - OUTLINE_STEP[1]
        squeeze = min(1.0, reach / max(abs(x) for x, _ in self.corners))
        sign = -1.0 if self.mirrored else 1.0
        return tuple((sign * x * squeeze, z) for x, z in self.corners)

    def stepped_cracks(self, length):
        sign = -1.0 if self.mirrored else 1.0
        squeeze = min(1.0, length / 2.0)
        return tuple(SteppedCrack(sign * x * squeeze, low, high, sign * lean) for x, low, high, lean in self.cracks)


def _crossings(corners, z):
    """Where the outline crosses the level z."""
    xs = []
    for (x0, z0), (x1, z1) in zip(corners, corners[1:] + corners[:1]):
        if (z0 <= z < z1) or (z1 <= z < z0):
            xs.append(x0 + (x1 - x0) * (z - z0) / (z1 - z0))
    return xs


class OutlineHole(WallHole):
    """A WallHole whose courses follow an outline; kit.wall_hole.break_edges dresses it like any other."""

    def __init__(self, outline, length, seed):
        self.reach, self.seed = length / 2 - END_MARGIN, seed
        self.half = length / 2
        rng = random.Random(seed * 29 + 11)
        corners = outline.fitted(length)
        shift = rng.uniform(-FACE_SHIFT, FACE_SHIFT)
        self.spans = {FRONT_SIDE: self._course_spans(corners, shift, rng),
                      BACK_SIDE: self._course_spans(corners, -shift, rng)}
        self.lean = rng.choice((-0.45, 0.45))

    def _course_spans(self, corners, shift, rng):
        lows, highs = stepped(rng, OUTLINE_STEP), stepped(rng, OUTLINE_STEP)
        spans = {}
        for row in range(int(OPEN_SKY / COURSE)):
            xs = _crossings(list(corners), (row + 0.5) * COURSE)
            if not xs:
                continue
            low = max(min(xs) + shift - next(lows), -self.reach)
            high = min(max(xs) + shift + next(highs), self.reach)
            spans[row] = (low, max(high, low + NARROWEST_HALF * 2))
        return spans

    def is_near(self, row, stretch):
        """Only the bricks close to the opening are seen from all sides, which saves the hidden faces of the rest."""
        low, high = stretch
        return any(span[0] < high + SEEN_BESIDE and span[1] > low - SEEN_BESIDE
                   for spans in self.spans.values() for k in (-1, 0, 1) for span in [spans.get(row + k)] if span)

    def torn_back(self, sheet, side):
        blocks = tuple((low, high, row * COURSE, (row + 1) * COURSE) for row, (low, high) in self.spans[side].items())
        lobes = _lobes(blocks, self.half, random.Random(self.seed * 53 + side))
        return replace(sheet, breaks=(BrickGap(blocks), *lobes))


@dataclass(frozen=True)
class Bite:
    """A bite out of the top: its middle and width along the wall and its floor as (share of the width, depth below
    the top) points."""

    x: float
    width: float
    profile: tuple
    mirrored: bool = False

    def depth_at(self, share):
        share = 1.0 - share if self.mirrored else share
        for (s0, d0), (s1, d1) in zip(self.profile, self.profile[1:]):
            if share <= s1:
                return d0 + (d1 - d0) * max(0.0, share - s0) / (s1 - s0)
        return self.profile[-1][1]

    def cut(self, length, height, seed):
        """(the wall's top, the (front, back) regions the plaster has gone from) on a wall of this length."""
        rng = random.Random(seed * 37 + 5)
        columns, full = column_count(length), round(height / COURSE)
        wide = min(round(self.width / HALF_BRICK), columns - 2 * BITE_END_COLUMNS)
        first = round((columns - wide) / 2 + self.x * (-1 if self.mirrored else 1) / HALF_BRICK)
        first = min(max(first, BITE_END_COLUMNS), columns - BITE_END_COLUMNS - wide)
        front, back = [full] * columns, [full] * columns
        for k in range(wide):
            depth = self.depth_at((k + 0.5) / wide)
            front[first + k] = full - round(depth / COURSE)
            jittered = front[first + k] + rng.choice((-1, 0, 0, 1))
            back[first + k] = min(max(jittered, full - round(BITE_DEEPEST / COURSE)), full - 1)
        top = WallTop(tuple(front), tuple(back))
        return top, tuple(self._bare(courses, (first, wide), length, seed + k)
                          for k, courses in enumerate((top.front, top.back)))

    def _bare(self, courses, stretch, length, seed):
        first, wide = stretch
        blocks = tuple((-length / 2 + k * HALF_BRICK, -length / 2 + (k + 1) * HALF_BRICK, courses[k] * COURSE,
                        OPEN_SKY) for k in range(first, first + wide))
        lowest = min(blocks, key=lambda block: block[2])
        lobes = _lobes((lowest, blocks[0], blocks[-1]), length / 2, random.Random(seed * 59))
        return (BrickGap(blocks), *lobes)
