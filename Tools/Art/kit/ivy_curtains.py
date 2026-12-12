"""The strands the ivy's curtains hang on: where they start, how they run over a wall and where they fork and stop.

A century of Boston ivy on a ruin is not a blanket but curtains: long strands that fall from the eaves and the broken
wall heads, fork as they come down, swing round the openings and stop at all lengths, and trunks that climb from the
ground. Each strand is a polyline in the wall's frame (s along, h up) with a number of lanes: how many leaf cards stand
side by side across it (kit.ivy_canopy), tapering to one towards its tip. The cards, the dark shell behind the thick
parts (kit.ivy_mass) and the trunks all follow these strands, so the leaves hang along curves and the brick shows
between them.

Everything is drawn from the caller's seeded random generator, so every build is the same.
"""
import math
from dataclasses import dataclass

import numpy as np

STEP = 0.2  # metres between a strand's points
WANDER = 0.2  # radians a heading wanders per step
UPRIGHT_PULL = 0.18  # share of its turn off straight a heading gives back per step
STEER_DEGREES = (25.0, -25.0, 50.0, -50.0, 80.0, -80.0)  # what a strand tries when brick isn't ahead
END_INSET = 0.12  # metres a strand keeps from a wall's ends (corners)
OPENING_CLEARANCE = 0.22  # metres a strand keeps from an opening the ivy left clear
# Seeds along a wall's top: a try every SEED_SPACING metres (jittered), taken with SEED_CHANCE at the damp scale's
# DAMPEST and less on drier walls (the chance is scaled by DRY_SHARE at 0 dampness).
SEED_SPACING = (0.6, 1.2)
SEED_CHANCE = 1.0
DRY_SHARE = 0.75
FALL_LENGTH = (1.8, 8.5)  # a curtain's length: the low end is most likely (the roll is raised to FALL_SKEW)
FALL_SKEW = 1.2
LANE_SHARES = ((1, 0.2), (2, 0.4), (3, 0.4))  # how wide a curtain starts at its seed: lanes, chance
LANE_TAPER_METRES = 2.2  # a strand loses a lane for each of these it has left to run
FORK_PER_METRE = 0.6
FORK_DEGREES = (25.0, 55.0)
FORK_LENGTH = (0.35, 0.65)  # share of the parent's remaining length
FORK_MIN_REMAINING = 1.0
MAX_DEPTH = 2
# Climbers from the ground at the walls' roots: how many per root, how far they lean apart, length, lanes at the foot.
CLIMBERS_PER_ROOT = 2
CLIMBER_SPLAY = 0.3
CLIMBER_LENGTH = (4.0, 8.0)
CLIMBER_LANES = 2
ROOT_RISE = 0.05
# The shell behind a strand: only where it is thickest (three lanes), this far out from its middle per lane over two.
SHELL_HALF_PER_LANE = 0.14


@dataclass(frozen=True)
class Strand:
    """A strand on a wall (side index): its points (s, h) from its seed outwards, the lanes it is wide at each point and
    which way it runs along h (-1 hanging from a top, +1 climbing from the ground)."""

    wall: int
    points: tuple
    lanes: tuple
    direction: int


def rect_distance(rect, point):
    s0, s1, h0, h1 = rect
    s, h = point
    return math.hypot(max(s0 - s, 0.0, s - s1), max(h0 - h, 0.0, h - h1))


def grow_curtains(ivy_field, dampness, roots, rng):
    """Every strand on one wall: curtains from its top (more on a damper wall) and climbers from its roots (their s)."""
    seeder = CurtainGrower(ivy_field, rng)
    strands = []
    for s in top_seeds(ivy_field, dampness, rng):
        top = ivy_field.top_at(s)
        length = FALL_LENGTH[0] + (FALL_LENGTH[1] - FALL_LENGTH[0]) * rng.random() ** FALL_SKEW
        strands += seeder.grow((s, top - ROOT_RISE), -1, length, pick_lanes(rng))
    for s in roots:
        for k in range(CLIMBERS_PER_ROOT):
            lean = (k - (CLIMBERS_PER_ROOT - 1) / 2) * CLIMBER_SPLAY
            strands += seeder.grow((s, ROOT_RISE), 1, rng.uniform(*CLIMBER_LENGTH), CLIMBER_LANES, lean)
    return strands


def top_seeds(ivy_field, dampness, rng):
    """Where curtains start along a wall's top: s of each."""
    chance = SEED_CHANCE * (DRY_SHARE + (1.0 - DRY_SHARE) * dampness)
    length, seeds, s = ivy_field.side.length, [], rng.uniform(0.0, SEED_SPACING[1])
    while s < length - END_INSET:
        if rng.random() < chance and s > END_INSET:
            seeds.append(s)
        s += rng.uniform(*SEED_SPACING)
    return seeds


def pick_lanes(rng):
    roll = rng.random()
    for lanes, share in LANE_SHARES:
        roll -= share
        if roll < 0.0:
            return lanes
    return LANE_SHARES[-1][0]


class CurtainGrower:
    """Grows strands over one wall, steering round its openings and its holes."""

    def __init__(self, ivy_field, rng):
        self.field = ivy_field
        self.rng = rng

    def grow(self, start, direction, length, lanes, lean=0.0):
        """The strand from start and the forks it puts out: direction -1 down, +1 up; lean: its first heading."""
        strands, pending = [], [([start], [lanes], lean, length, 0)]
        while pending:
            points, lane_list, heading, remaining, depth = pending.pop()
            forks = self.run(points, lane_list, heading, remaining, (direction, depth))
            pending += forks
            if len(points) > 1:
                strands.append(Strand(self.field.side.index, tuple(points), tuple(lane_list), direction))
        return strands

    def run(self, points, lanes, heading, remaining, way):
        """Extends the strand in place until it runs out of length or room; returns the forks it put out."""
        direction, depth = way
        forks = []
        top_lanes = lanes[0]
        while remaining > 0.0:
            heading += self.rng.gauss(0.0, WANDER) - heading * UPRIGHT_PULL
            step = self.next_point(points[-1], heading, direction)
            if step is None:
                break
            point, heading = step
            points.append(point)
            remaining -= STEP
            lanes.append(min(top_lanes, 1 + int(remaining / LANE_TAPER_METRES)))
            if depth < MAX_DEPTH and remaining > FORK_MIN_REMAINING and self.rng.random() < FORK_PER_METRE * STEP:
                forks.append(self.fork(points[-1], lanes[-1], heading, remaining, (direction, depth)))
        return forks

    def fork(self, point, lanes, heading, remaining, way):
        direction, depth = way
        turn = math.radians(self.rng.uniform(*FORK_DEGREES)) * self.rng.choice((-1, 1))
        return [point], [max(1, lanes - 1)], heading + turn, remaining * self.rng.uniform(*FORK_LENGTH), depth + 1

    def next_point(self, point, heading, direction):
        """The next point along heading, turning away from an opening or a gap; None where it can't go on."""
        for turn in (0.0, *STEER_DEGREES):
            turned = heading + math.radians(turn)
            candidate = (point[0] + math.sin(turned) * STEP, point[1] + direction * math.cos(turned) * STEP)
            if self.is_free(candidate):
                return candidate, turned
        return None

    def is_free(self, point):
        s, h = point
        if not END_INSET < s < self.field.side.length - END_INSET or h < 0.0 or h > self.field.top_at(s):
            return False
        if not self.field.has_brick(s, h):
            return False
        return all(rect_distance(rect, point) >= OPENING_CLEARANCE for rect in self.field.clear_openings)


def shell_reach(ivy_field, strands):
    """How far into the shell behind the strands each point of the field grid lies: 0 outside, towards 1 at a strand's
    middle. The shell stands behind the thickest parts only (three lanes)."""
    ss, hs = np.meshgrid(ivy_field.ss, ivy_field.hs)
    reach = np.zeros_like(ss)
    for strand in strands:
        for (a, b), lanes in zip(zip(strand.points, strand.points[1:]), strand.lanes[1:]):
            half = SHELL_HALF_PER_LANE * (lanes - 2)
            if half > 0.0:
                add_segment_reach(reach, (ss, hs), (a, b), half)
    return reach


def add_segment_reach(reach, grid, segment, half):
    """Raises reach where a segment's distance is under half: 1 - distance / half."""
    ss, hs = grid
    (s0, h0), (s1, h1) = segment
    window = (ss >= min(s0, s1) - half) & (ss <= max(s0, s1) + half) & (hs >= min(h0, h1) - half) \
        & (hs <= max(h0, h1) + half)
    if not window.any():
        return
    ds, dh = s1 - s0, h1 - h0
    along = np.clip(((ss[window] - s0) * ds + (hs[window] - h0) * dh) / (ds * ds + dh * dh), 0.0, 1.0)
    distance = np.hypot(ss[window] - (s0 + along * ds), hs[window] - (h0 + along * dh))
    reach[window] = np.maximum(reach[window], 1.0 - distance / half)

