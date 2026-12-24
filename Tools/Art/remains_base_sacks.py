"""Sandbag walls: every sack is its own slumped, creased pillow that settles onto what already lies below it."""
import math

import numpy as np
from mathutils import Vector, noise

from kit.props import new_mesh, paint_face, sheet
from kit.scan_sheets import smooth_step
from remains_base_parts import heap, seeded
from remains_loot_painted import Finish, painter, slot_for
from remains_rooms_sheets import onto_one_sheet

SACK_LENGTH = 0.56
SACK_WIDTH = 0.31
SACK_HEIGHT = 0.19
LAYER_RISE = 0.148
STATIONS = 16
AROUND = 16
SEAM_HALF_HEIGHT = 0.006
BELLY = 0.7  # the underside is this much flatter than the top
MOST_DROOP = 0.06  # how far a sack's end follows a drop below its resting height
SINK_INTO = 0.042  # how deep the sack above beds into this one
STIFFNESS = 0.2  # share of the resting height a sack keeps instead of following every bump below
FIELD_HALF = 2.0
FIELD_CELL = 0.03
SPILL_SAND = "GardenSoil"  # earth fill; the flat sand-coloured slots read as plaster
FADED_EVERY = 0.16  # share of the sacks sewn from old olive canvas
FRONT_UPPER = math.tau * 0.42  # round the sack, its front a little above the middle


class _Ground:
    """Heights of what has been laid so far, on a grid."""

    def __init__(self):
        cells = int(2 * FIELD_HALF / FIELD_CELL)
        self.heights = np.zeros((cells, cells))

    def _cell(self, value):
        return min(len(self.heights) - 2, max(1, int((value + FIELD_HALF) / FIELD_CELL)))

    def height(self, x, y):
        i, j = self._cell(x), self._cell(y)
        return float(self.heights[i - 1:i + 2, j - 1:j + 2].max())

    def raise_to(self, x, y, z):
        i, j = self._cell(x), self._cell(y)
        self.heights[i, j] = max(self.heights[i, j], z)


def _squash(value, power):
    return math.copysign(abs(value) ** power, value)


def _local_point(t, angle, offset):
    """A point of the sack round its long axis: t runs -1..1 along it, angle round it."""
    end = abs(t)
    half_width = SACK_WIDTH / 2 * (1.0 - 0.13 * end ** 4 + 0.09 * max(0.0, end - 0.85) / 0.15)
    half_height = SEAM_HALF_HEIGHT + SACK_HEIGHT / 2 * max(0.0, 1.0 - end ** 3.2) ** 0.55
    x = t * SACK_LENGTH / 2
    y = _squash(math.cos(angle), 0.65) * half_width
    z = _squash(math.sin(angle), 0.8) * half_height
    if z < 0.0:
        z *= BELLY
    point = Vector((x, y, z))
    swell = 0.018 * noise.noise(point * 6.0 + offset) + 0.006 * noise.noise(point * 17.0 + offset)
    crease = 0.009 * math.sin(y * 75.0 + 5.0 * noise.noise(point * 4.0 + offset)) * max(0.0, end - 0.45)
    away = Vector((0.0, y / half_width, z / max(half_height, 0.03)))
    return point + away.normalized() * (swell + crease * 2.0)


class _Sack:
    def __init__(self, ground, place, seed):
        x, y, yaw = place
        self.ground = ground
        self.rng = seeded(seed)
        self.offset = Vector([self.rng.uniform(0.0, 60.0) for _ in range(3)])
        self.centre = Vector((x + self.rng.uniform(-0.012, 0.012), y + self.rng.uniform(-0.015, 0.015), 0.0))
        self.yaw = math.radians(yaw + self.rng.uniform(-6.0, 6.0))
        self.rest = self._resting_height()

    def _world(self, local):
        c, s = math.cos(self.yaw), math.sin(self.yaw)
        return Vector((self.centre.x + local.x * c - local.y * s, self.centre.y + local.x * s + local.y * c, 0.0))

    def _resting_height(self):
        samples = [self._world(Vector((SACK_LENGTH * u, SACK_WIDTH * v, 0.0)))
                   for u in (-0.3, -0.15, 0.0, 0.15, 0.3) for v in (-0.25, 0.0, 0.25)]
        return float(np.percentile([self.ground.height(p.x, p.y) for p in samples], 60))

    def settled(self, local):
        world = self._world(local)
        below = max(self.ground.height(world.x, world.y), self.rest - MOST_DROOP)
        base = below + (self.rest - below) * STIFFNESS
        world.z = base + local.z + SACK_HEIGHT / 2 * BELLY * 0.85
        return world


def _rings(sack):
    rings = []
    for i in range(STATIONS + 1):
        t = -math.cos(math.pi * i / STATIONS)
        rings.append([sack.settled(_local_point(t, math.tau * k / AROUND, sack.offset)) for k in range(AROUND)])
    return rings


def _tear_patch(rng, front_angle):
    """Which (station, around) faces a split in the cloth takes, on the side facing `front_angle`."""
    middle = rng.randint(STATIONS // 3, STATIONS * 2 // 3)
    around = round(front_angle / math.tau * AROUND) % AROUND
    return {(middle + di, (around + dk) % AROUND)
            for di in range(-4, 5) for dk in range(-2, 3) if abs(di) * 0.5 + abs(dk) + rng.uniform(0, 1.2) < 2.8}


def _add_sack(mesh, ground, place, seed, torn_side=None):
    sack = _Sack(ground, place, seed)
    rings = _rings(sack)
    torn = set() if torn_side is None else _tear_patch(sack.rng, torn_side)
    inner = {(i + a, (k + b) % AROUND) for i, k in torn for a in (0, 1) for b in (0, 1)
             if all(((i + a - c, (k + b - d) % AROUND) in torn) for c in (0, 1) for d in (0, 1))}
    for i, k in inner:
        axis = sum(rings[i], Vector()) / AROUND
        rings[i][k] = rings[i][k].lerp(axis, 0.3)
    verts = [[mesh.bm.verts.new(point) for point in ring] for ring in rings]
    cloth = "RottenCanvas" if sack.rng.random() < FADED_EVERY else "Burlap"
    _skin(mesh, verts, torn, cloth)
    for ring in rings:
        for point in ring:
            ground.raise_to(point.x, point.y, point.z - SINK_INTO)
    if torn:
        _spill(mesh, sack, rings, torn, seed)


def _skin(mesh, verts, torn, cloth):
    girth = math.pi * (SACK_WIDTH + SACK_HEIGHT) / 2
    for i in range(STATIONS):
        for k in range(AROUND):
            n = (k + 1) % AROUND
            u0, u1 = girth * k / AROUND, girth * (k + 1) / AROUND
            v0, v1 = SACK_LENGTH * i / STATIONS, SACK_LENGTH * (i + 1) / STATIONS
            slot = SPILL_SAND if (i, k) in torn else cloth
            paint_face(mesh, (verts[i][k], verts[i][n], verts[i + 1][n], verts[i + 1][k]), slot,
                       ((u0, v0), (u1, v0), (u1, v1), (u0, v1)))
    for ring in (verts[0][::-1], verts[-1]):
        paint_face(mesh, ring, cloth, [(v.co.x + v.co.y, v.co.z) for v in ring])


def _spill(mesh, sack, rings, torn, seed):
    """Earth run out of the split: a tongue down the face that fans out into a heap at the foot."""
    mouth = sum((rings[i][k] for i, k in torn), Vector()) / len(torn)
    outward = mouth - Vector((sack.centre.x, sack.centre.y, mouth.z))
    outward = outward.normalized()
    across = Vector((-outward.y, outward.x, 0.0))
    foot = Vector((mouth.x, mouth.y, 0.0)) + outward * 0.1
    heap(mesh, foot, (0.27, 0.2), min(0.085, mouth.z * 0.4 + 0.015), SPILL_SAND, f"{seed} spill", 0.3)

    def tongue(u, v):
        spot = mouth.lerp(foot, v ** 1.8)
        spot.z = mouth.z * (1.0 - v) + 0.008
        ragged = 1.0 + 0.5 * noise.noise(Vector((v * 7.0, u * 2.0, 0.0)) + sack.offset)
        side = (u - 0.5) * (0.08 + 0.16 * v) * ragged
        bulge = 0.05 * math.cos((u - 0.5) * math.pi) + 0.012 * noise.noise(spot * 30.0 + sack.offset)
        return spot + across * side + outward * bulge

    sheet(mesh, (8, 12), tongue, lambda u, v: True, 0.02, SPILL_SAND, (0.2, mouth.z + 0.1), stray=0.1)


def _stretcher_course(mesh, ground, span, layer, name, torn=()):
    """Two rows of sacks lengthwise, their joints staggered from the course below."""
    low, high = span
    step = SACK_LENGTH * 0.93
    shift = step / 2 if layer % 4 == 2 else 0.0
    count = round((high - low - shift) / step)
    start = low + (high - low - count * step) / 2 + step / 2
    for row, y in enumerate((-0.15, 0.15)):
        for n in range(count):
            side = FRONT_UPPER if (row == 0 and (layer, n) in torn) else None
            _add_sack(mesh, ground, (start + n * step, y, 0.0), f"{name} {layer} {row} {n}", side)


def _header_course(mesh, ground, span, layer, name):
    """One row of sacks laid across the wall."""
    low, high = span
    step = SACK_WIDTH * 0.93
    count = round((high - low) / step)
    start = low + (high - low - count * step) / 2 + step / 2
    for n in range(count):
        _add_sack(mesh, ground, (start + n * step, 0.0, 90.0), f"{name} {layer} {n}")


def _built_wall(name, length, courses, torn=(), loose=()):
    mesh = new_mesh()
    ground = _Ground()
    for layer in range(courses):
        inset = 0.035 * layer
        span = (-length / 2 + inset, length / 2 - inset)
        if layer % 2 == 0:
            _stretcher_course(mesh, ground, span, layer, name, torn)
        else:
            _header_course(mesh, ground, span, layer, name)
    for n, place in enumerate(loose):
        _add_sack(mesh, ground, place, f"{name} loose {n}")
    return mesh


FINISHES = (Finish((0.46, 0.42, 0.32), 0.04, texture="hessian_230", metres=0.45),
            Finish((0.33, 0.36, 0.26), 0.04, texture="hessian_230", metres=0.45),
            Finish((0.25, 0.20, 0.14), 0.04, texture="farm_soil", metres=0.6))


def _weathered(sheet, _damage):
    """Sacking after a century: greyed, stained with damp, black with mould towards the foot."""
    sheet.grey(0.35)
    height = float(sheet.position[:, 2].max())
    low = 1.0 - smooth_step(sheet.position[:, 2] + (sheet.noise(0.25, 29) - 0.5) * 0.3, 0.02, height * 0.85)
    sheet.tone((0.93, 0.93, 0.93))
    sheet.colour *= (1.0 - 0.38 * low)[:, None]
    stains = smooth_step(sheet.noise(0.22, 11, 5), 0.5, 0.64)
    sheet.paint(stains * 0.5, (0.13, 0.12, 0.09), smooth=0.1)
    grime = smooth_step(sheet.noise(0.06, 23, 4, (1.0, 1.0, 0.3)), 0.52, 0.7)
    sheet.paint(grime * 0.45, (0.17, 0.16, 0.12))
    moss = smooth_step(sheet.noise(0.09, 41, 5) + 0.25 * low, 0.77, 0.85)
    sheet.paint(moss * 0.7, (0.19, 0.22, 0.09), smooth=0.05)


def _on_sheet(mesh, name):
    onto_one_sheet(mesh, name, {"Burlap": 0, "RottenCanvas": 1, SPILL_SAND: 2})
    return mesh


def sheets():
    """One sheet per wall, painted after it is built (see kit.remains.run)."""
    return {slot_for(name): (name, painter(slot_for(name), FINISHES, _weathered))
            for name in ("SandbagWall", "SandbagLow", "SandbagCorner")}


def sandbag_wall():
    return _on_sheet(_built_wall("wall", 2.4, 7, torn=((2, 0), (4, 3)), loose=((0.75, -0.43, 14.0),)), "SandbagWall")


def sandbag_low():
    return _on_sheet(_built_wall("low", 1.9, 3, torn=((0, 2),), loose=((-0.7, -0.42, -25.0),)), "SandbagLow")


def sandbag_corner():
    """Two arms meeting in the back-left corner; the courses take the corner block in turn."""
    mesh = new_mesh()
    ground = _Ground()
    corner, reach, depth = -0.75, 1.55, 0.6
    step = SACK_LENGTH * 0.93
    for layer in range(7):
        along_x = layer % 2 == 0
        for arm in (0, 1):
            owns = (arm == 0) == along_x
            first = corner + (0.0 if owns else depth) + (0.02 * layer if owns else 0.0)
            end = corner + reach - 0.05 * layer
            count = max(1, round((end - first) / step))
            gap = (end - first) / count
            for row, offset in enumerate((0.15, 0.45)):
                for n in range(count):
                    along = first + gap * (n + 0.5)
                    across = corner + offset
                    place = (along, across, 0.0) if arm == 0 else (across, along, 90.0)
                    torn = FRONT_UPPER if (layer, arm, row, n) == (2, 0, 0, 1) else None
                    _add_sack(mesh, ground, place, f"corner {layer} {arm} {row} {n}", torn)
    return _on_sheet(mesh, "SandbagCorner")
