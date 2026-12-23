"""What else a century does to an inner wall: clusters of bricks dropped out, stretches where the outer layer has
fallen, parts sunk in or bulging, and a top worn down a course or two in places. Some walls are bad, some quiet; the
two faces are hurt in different places."""
import random
from dataclasses import dataclass

from kit.old_brickwork import BACK_SIDE, COURSE, FRONT_SIDE, Bulge, FaceDamage, WallTop, column_count
from kit.patches import Patch
from kit.wall_break import BrickGap

QUIET, WORN, BAD = 0, 1, 2
END_CLEARANCE = 0.3  # damage keeps this far from the joints
FULL_END_COLUMNS = 2  # half bricks at each end whose top courses all stand


@dataclass(frozen=True)
class Severity:
    """How much of each a wall of this badness gets."""

    gaps: tuple
    losses: tuple
    sunken: tuple
    bulges: tuple
    dips: tuple  # worn stretches of the top
    deepest_dip: int  # courses


SEVERITIES = {QUIET: Severity((0, 1), (0, 0), (0, 0), (0, 1), (1, 1), 1),
              WORN: Severity((2, 3), (0, 1), (0, 1), (0, 1), (1, 2), 2),
              BAD: Severity((4, 5), (2, 2), (1, 1), (1, 1), (3, 4), 2)}
GAP_HALF = ((0.18, 0.36), (0.14, 0.32))  # (along, up)
LOSS_HALF = ((0.28, 0.55), (0.22, 0.5))
SUNKEN_HALF = ((0.35, 0.65), (0.4, 0.8))
SUNKEN_DEPTH = (-0.042, -0.03)
BULGE_DEPTH = (0.018, 0.026)
HEIGHTS = (0.3, 2.85)
DIP_COLUMNS = (2, 6)
TEAR_SHARE = 0.25  # plaster barely comes away further: the walls keep about their cover
RAGGED_REACH = (0.25, 0.85)  # of a patch's half width, per course and side, that the plaster is torn back


@dataclass(frozen=True)
class Decay:
    """top: none where the wall is too short to wear. breaks: (front, back) patches the plaster has gone with."""

    front: FaceDamage
    back: FaceDamage
    breaks: tuple
    top: WallTop = None
    closed_above: int = None


def _patches(count, half_sizes, reach, rng):
    patches = []
    for _ in range(rng.randint(*count)):
        rx = min(rng.uniform(*half_sizes[0]), reach)
        x = rng.uniform(-(reach - rx), reach - rx) if reach > rx else 0.0
        patches.append(Patch(x, rng.uniform(*HEIGHTS), rx, rng.uniform(*half_sizes[1])))
    return patches


def _ragged(patch, rng):
    """Where the plaster went with a patch of bricks: courses of uneven reach, never a clean oval."""
    first, last = int((patch.z - patch.rz) / COURSE), int((patch.z + patch.rz) / COURSE)
    blocks = []
    for row in range(first, last + 1):
        up = min(abs((row + 0.5) * COURSE - patch.z) / patch.rz, 1.0)
        half = patch.rx * (1.0 - up * up * 0.6)
        low, high = (patch.x + sign * half * rng.uniform(*RAGGED_REACH) for sign in (-1, 1))
        blocks.append((low, high, row * COURSE, (row + 1) * COURSE))
    return BrickGap(tuple(blocks), TEAR_SHARE)


def _face_damage(severity, reach, rng):
    """One face's damage and the patches its plaster has gone from."""
    gaps = _patches(severity.gaps, GAP_HALF, reach, rng)
    losses = _patches(severity.losses, LOSS_HALF, reach, rng)
    sunken = _patches(severity.sunken, SUNKEN_HALF, reach, rng)
    bulges = [Bulge(p.x, p.z, p.rx, p.rz, rng.uniform(*SUNKEN_DEPTH)) for p in sunken]
    bulges += [Bulge(p.x, p.z, p.rx, p.rz, rng.uniform(*BULGE_DEPTH))
               for p in _patches(severity.bulges, SUNKEN_HALF, reach, rng)]
    # Plaster stays on a bulge; it has come off where the bricks went, and off the middle of what sank.
    torn = [_ragged(patch, rng) for patch in gaps[::2] + losses]  # the rest of the gaps stay behind the plaster
    torn += [_ragged(Patch(p.x, p.z, p.rx * 0.55, p.rz * 0.55), rng) for p in sunken]
    return FaceDamage(tuple(bulges), tuple(losses), tuple(gaps)), tuple(torn)


def worn_top(length, height, badness, seed):
    """(top, the course it is broken down from): a course or two gone in places, the ends whole."""
    rng = random.Random(seed * 43 + 2)
    severity = SEVERITIES[badness]
    columns, full = column_count(length), round(height / COURSE)
    inner = columns - 2 * FULL_END_COLUMNS
    if inner < DIP_COLUMNS[0]:
        return None, None
    front, back = [full] * columns, [full] * columns
    for _ in range(rng.randint(*severity.dips)):
        wide = min(rng.randint(*DIP_COLUMNS), inner)
        first = FULL_END_COLUMNS + rng.randrange(inner - wide + 1)
        drop = rng.randint(1, severity.deepest_dip)
        for k in range(first, first + wide):
            is_edge = k in (first, first + wide - 1)
            front[k] = full - max(1, drop - is_edge)
            back[k] = full - max(0, drop - is_edge - rng.choice((0, 0, 1)))
    return WallTop(tuple(front), tuple(back)), full - severity.deepest_dip - 1


def decay(length, height, badness, seed):
    rng = random.Random(seed * 47 + 13)
    severity = SEVERITIES[badness]
    reach = length / 2 - END_CLEARANCE
    faces = {}
    for side in (FRONT_SIDE, BACK_SIDE):
        faces[side] = _face_damage(severity, reach, rng) if reach > 0.1 else (FaceDamage(), ())
    top, closed_above = worn_top(length, height, badness, seed)
    return Decay(faces[FRONT_SIDE][0], faces[BACK_SIDE][0], (faces[FRONT_SIDE][1], faces[BACK_SIDE][1]), top,
                 closed_above)
