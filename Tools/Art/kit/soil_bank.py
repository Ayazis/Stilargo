"""Soil banked against a wall as tileable modules: a strip along X (wall face at y = 0, ground towards -Y) and the fan
round an outer corner. Every strip end and both joint edges of the corner share one cross-section, so strips tile in
any order; between their ends each strip wanders on its own.
"""
import math

from mathutils import Vector, noise

STRIP_LENGTH = 2.0
DEPTH = 1.2
END_HEIGHT = 0.18  # against the wall at every joint
END_REACH = 0.95
HEIGHTS = (0.08, 0.38)
REACHES = (0.6, 1.2)
CORNER_RISE = 0.08  # the pile gathers higher in an outer corner
BLEND = 0.45  # metres over which a strip leaves the shared cross-section
CORNER_BLEND = 0.35
PROFILE_POWER = 1.3
EDGE_SINK = 0.03  # the bank ends this far under the pivot plane, hidden by the ground laid over it
LUMPS = ((2.7, 0.042), (6.0, 0.028), (17.0, 0.012))  # (noise waves per metre, height)
BACK_OVERLAP = 0.03  # the soil runs this far into the wall
FOOT_DEPTH = 0.05  # end caps reach this far below the pivot plane
CELL = 0.033


def smooth(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3.0 - 2.0 * t)


def lumps(x, y, seed):
    return sum(noise.noise(Vector((x * waves, y * waves, seed))) * height for waves, height in LUMPS)


def profile(distance, top, reach):
    share = min(1.0, max(0.0, distance) / reach)
    return top * (1.0 - share) ** PROFILE_POWER - EDGE_SINK * smooth((share - 0.6) / 0.4)


def shared_height(distance):
    """The cross-section every joint has, `distance` metres out from the wall."""
    return profile(distance, END_HEIGHT, END_REACH) + lumps(0.0, max(0.0, distance), 3.3)


def wander(value, span, seed):
    share = min(1.0, max(0.0, 0.5 + 1.1 * noise.noise(Vector((value, seed, 0.4)))))
    return span[0] + (span[1] - span[0]) * share


class Strip:
    def __init__(self, seed):
        self.seed = seed

    def height(self, x, y):
        own = smooth((STRIP_LENGTH / 2 - abs(x)) / BLEND)
        distance = -y
        top = wander(x * 1.5, HEIGHTS, self.seed)
        reach = wander(x * 2.2, REACHES, self.seed + 9.0)
        varied = profile(distance, top, reach) + lumps(x, y, self.seed)
        return shared_height(distance) * (1.0 - own) + varied * own

    def build(self, mesh, slot):
        xs = steps(-STRIP_LENGTH / 2, STRIP_LENGTH / 2)
        ys = steps(-DEPTH, 0.0) + [BACK_OVERLAP]
        rows = [[mesh.bm.verts.new((x, y, self.height(x, min(0.0, y)))) for x in xs] for y in ys]
        for low, high in zip(rows, rows[1:]):
            for i in range(len(xs) - 1):
                mesh.face([low[i], low[i + 1], high[i + 1], high[i]], slot)
        for column, x in ((0, xs[0]), (len(xs) - 1, xs[-1])):
            end_cap(mesh, [row[column].co.copy() for row in rows], slot, -1.0 if x < 0 else 1.0)


def end_cap(mesh, top, slot, facing):
    """Closes a strip's end down into the ground, so a strip that stops at a door shows soil, not its underside."""
    for a, b in zip(top, top[1:]):
        quad = [a, b, Vector((b.x, b.y, -FOOT_DEPTH)), Vector((a.x, a.y, -FOOT_DEPTH))]
        mesh.poly(quad if facing < 0 else quad[::-1], slot)


class Corner:
    """The bank round an outer corner at the origin; the ground lies towards +X and -Y."""

    def __init__(self, seed):
        self.seed = seed

    def height(self, x, y):
        x, y = max(0.0, x), min(0.0, y)
        distance = math.hypot(x, y)
        own = smooth(min(x, -y) / CORNER_BLEND)
        top = END_HEIGHT + CORNER_RISE * own
        varied = profile(distance, top, END_REACH) + lumps(x, y, self.seed)
        return shared_height(distance) * (1.0 - own) + varied * own

    def build(self, mesh, slot):
        xs = [-BACK_OVERLAP] + steps(0.0, DEPTH)
        ys = steps(-DEPTH, 0.0) + [BACK_OVERLAP]
        rows = [[mesh.bm.verts.new((x, y, self.height(x, y))) for x in xs] for y in ys]
        for j, (low, high) in enumerate(zip(rows, rows[1:])):
            for i in range(len(xs) - 1):
                if i == 0 and j == len(ys) - 2:
                    continue
                mesh.face([low[i], low[i + 1], high[i + 1], high[i]], slot)


def steps(start, end):
    count = round((end - start) / CELL)
    return [start + (end - start) * k / count for k in range(count + 1)]
