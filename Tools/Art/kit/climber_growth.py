"""Where a climber patch grows, in the patch's own plane: u along the wall (or eave), v up it, metres.

A patch is grown as shoots (polylines of points STEP apart) from its foot; leaf blobs along them make a density field,
thresholded by kit.climber_mesh into the opaque shell, and clumps (kit.climber_mesh lifts the shell over them) give it
its light and dark. The field is shifted until the shell covers the wanted share of the patch's rectangle, so no patch
turns into a hedge.
"""
import math
from dataclasses import dataclass, field

import numpy as np
from mathutils import Vector, noise

from kit.ivy_mass import THRESHOLD

STEP = 0.12  # metres between a shoot's points (kit.ivy.build_stem expects this spacing)
GRID_METRES = 0.08  # the growth is rasterised this finely before the shell samples it
# The field rises this much from a blob's edge to its middle, and noise frays it: finer and coarser waves per metre.
BLOB_RISE = 1.0
FRAY = (0.35, 3.3)
HOLES = (1.1, 1.5, 0.05)  # depth of a hole, waves per metre, noise level above which the mass opens
LEVEL_SEARCH = 2.0
LEVEL_STEPS = 30
CLUMP_SPACING = 0.42
CLUMP_RADIUS = (0.22, 0.42)
CLUMP_HEIGHT = (0.07, 0.2)


@dataclass(frozen=True)
class Rect:
    u0: float
    u1: float
    v0: float
    v1: float

    @property
    def area(self):
        return (self.u1 - self.u0) * (self.v1 - self.v0)


@dataclass(frozen=True)
class Shoot:
    """How a shoot grows: its length, the radius of its leaf blobs at its base and tip, how far it wanders (radians per
    step), how hard it is pulled back to its goal direction."""

    length: float
    radius: tuple
    wander: float = 0.22
    pull: float = 0.18


@dataclass
class Growth:
    """What grew: blobs (u, v, radius), clumps (u, v, radius, height), trunks (lists of (u, v) with a base radius),
    tips (u, v, du, dv) and the rectangle all of it keeps to."""

    rect: Rect
    rng: object
    blobs: list = field(default_factory=list)
    clumps: list = field(default_factory=list)
    trunks: list = field(default_factory=list)
    tips: list = field(default_factory=list)

    def shoot(self, start, heading, style):
        """Grows one shoot from `start` towards `heading` (radians, 0 up the wall, positive towards +u)."""
        point = Vector(start)
        angle = heading
        points = [point.copy()]
        steps = max(2, round(style.length / STEP))
        for k in range(steps):
            angle += self.rng.uniform(-style.wander, style.wander) + (heading - angle) * style.pull
            point += Vector((math.sin(angle), math.cos(angle))) * STEP
            point, angle = self._kept_inside(point, angle, style.radius[1])
            points.append(point.copy())
            radius = style.radius[0] + (style.radius[1] - style.radius[0]) * k / steps
            self.blobs.append((point.x, point.y, radius * self.rng.uniform(0.75, 1.2)))
        end = points[-1] - points[-3 if len(points) > 2 else 0]
        self.tips.append((points[-1].x, points[-1].y, *end.normalized()))
        return points

    def _kept_inside(self, point, angle, margin):
        """A shoot nearing the rectangle's side turns back into it."""
        low, high = self.rect.u0 + margin, self.rect.u1 - margin
        if point.x < low or point.x > high:
            point.x = min(max(point.x, low), high)
            angle = -angle * 0.5
        point.y = min(max(point.y, self.rect.v0 + margin * 0.5), self.rect.v1 - margin * 0.5)
        return point, angle

    def branch(self, points, every, style, turn):
        """Side shoots off `points`, alternating, one every `every` metres, turned `turn` (low, high radians) from it."""
        stride = max(1, round(every / STEP))
        side = self.rng.choice((-1.0, 1.0))
        for k in range(stride, len(points) - 2, stride):
            along = points[k + 1] - points[k - 1]
            heading = math.atan2(along.x, along.y) + side * self.rng.uniform(*turn)
            self.shoot(points[k], heading, style)
            side = -side

    def trunk(self, points, share, radius):
        """An old stem, seen from the foot along this share of a shoot."""
        self.trunks.append((points[:max(3, int(len(points) * share))], radius))

    def clump_up(self):
        """Clumps over the blobs, spaced apart: the lumps that catch the light."""
        spots = list(self.blobs)
        self.rng.shuffle(spots)
        for u, v, _ in spots:
            if all(math.hypot(u - a, v - b) > CLUMP_SPACING for a, b, _, _ in self.clumps):
                self.clumps.append((u, v, self.rng.uniform(*CLUMP_RADIUS), self.rng.uniform(*CLUMP_HEIGHT)))


class Coverage:
    """The growth's density over its rectangle, on a grid; above THRESHOLD the shell is."""

    def __init__(self, growth, share, salt):
        rect = growth.rect
        self.rect = rect
        self.us = np.linspace(rect.u0, rect.u1, math.ceil((rect.u1 - rect.u0) / GRID_METRES) + 1)
        self.vs = np.linspace(rect.v0, rect.v1, math.ceil((rect.v1 - rect.v0) / GRID_METRES) + 1)
        self.values = self._rasterise(growth.blobs) + self._fray(salt)
        self.values += self._level_for(share)

    def _rasterise(self, blobs):
        u, v = np.meshgrid(self.us, self.vs)
        values = np.full(u.shape, -1.0)
        for bu, bv, radius in blobs:
            near = THRESHOLD + BLOB_RISE * (1.0 - np.hypot(u - bu, v - bv) / radius)
            values = np.maximum(values, near)
        return values

    def _fray(self, salt):
        depth, waves, level = HOLES
        strength, fine = FRAY
        out = np.zeros((len(self.vs), len(self.us)))
        for j, v in enumerate(self.vs):
            for i, u in enumerate(self.us):
                ragged = noise.noise(Vector((u * fine, v * fine, salt))) * strength
                hole = noise.noise(Vector((u * waves, v * waves * 0.8, salt + 7.0)))
                out[j, i] = ragged - depth * max(0.0, hole - level)
        return out

    def _level_for(self, share):
        """How far to shift the field so that `share` of the rectangle is covered."""
        low, high = -LEVEL_SEARCH, LEVEL_SEARCH
        for _ in range(LEVEL_STEPS):
            middle = (low + high) / 2
            if np.mean(self.values + middle >= THRESHOLD) > share:
                high = middle
            else:
                low = middle
        return (low + high) / 2

    def at(self, u, v):
        du, dv = self.us[1] - self.us[0], self.vs[1] - self.vs[0]
        x = min(max((u - self.us[0]) / du, 0.0), len(self.us) - 1.000001)
        y = min(max((v - self.vs[0]) / dv, 0.0), len(self.vs) - 1.000001)
        i, j = int(x), int(y)
        fx, fy = x - i, y - j
        values = self.values
        return ((values[j, i] * (1 - fx) + values[j, i + 1] * fx) * (1 - fy)
                + (values[j + 1, i] * (1 - fx) + values[j + 1, i + 1] * fx) * fy)

    def outward(self, u, v):
        """The way out of the mass at (u, v), as a unit (du, dv)."""
        step = GRID_METRES * 1.5
        slope = Vector((self.at(u + step, v) - self.at(u - step, v), self.at(u, v + step) - self.at(u, v - step)))
        return -slope.normalized() if slope.length > 1e-6 else Vector((0.0, 1.0))

    def covered_share(self):
        return float(np.mean(self.values >= THRESHOLD))
