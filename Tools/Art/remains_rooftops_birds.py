"""A crow or pigeon from a posture: one lofted body with the bill growing out of the head, folded wings of long
feathers crossing over the tail, thin legs with gripping toes. Posed in (x, forward, height), facing -Y."""
import math
from typing import NamedTuple

import bmesh
from mathutils import Vector

from kit.props import paint_face
from remains_rooftops_loft import Region, Station, between, loft, section_point, smoothed, whole

BODY = Region(0.0, 0.5, 1.0, 1.0)
BILL = Region(0.0, 0.25, 0.25, 0.5)
LEG = Region(0.25, 0.25, 0.5, 0.5)
EYE = Region(0.5, 0.25, 0.625, 0.5)
COVERT = Region(0.625, 0.25, 1.0, 0.5)
FEATHER_ROWS = 4
FEATHERS = tuple(Region(0.0, row * 0.0625, 1.0, (row + 1) * 0.0625) for row in range(FEATHER_ROWS))
BODY_SIDES = 14
BODY_STEPS = 3
POINTED = ((0.0, 0.45), (0.22, 0.95), (0.5, 1.0), (0.76, 0.78), (0.92, 0.45), (1.0, 0.0))
ROUNDED = ((0.0, 0.45), (0.22, 0.85), (0.5, 1.0), (0.8, 1.08), (0.95, 0.75), (1.0, 0.0))


def point(x, forward, height):
    return Vector((x, -forward, height))


def side_station(top_forward, top_z, bottom_forward, bottom_z, width, u, x=(0.0, 0.0)):
    return between(point(x[0], top_forward, top_z), point(x[1], bottom_forward, bottom_z), width, u)


class Build(NamedTuple):
    """The sizes that make a species."""
    bill_pointed: float
    wing_width: float  # radians round the body the folded wing covers
    feather_width: float
    tail_width: float
    leg_radius: float
    hip_spread: float
    toe_length: float
    eye_radius: float


CROW = Build(bill_pointed=1.5, wing_width=1.35, feather_width=0.022, tail_width=0.033, leg_radius=0.0052,
             hip_spread=0.030, toe_length=0.036, eye_radius=0.0058)
PIGEON = Build(bill_pointed=1.2, wing_width=1.45, feather_width=0.017, tail_width=0.026, leg_radius=0.0042,
               hip_spread=0.022, toe_length=0.025, eye_radius=0.0040)


class Posture(NamedTuple):
    body: tuple  # stations from the tail base (u 0) over the head (u 1) to the bill tip (u 2)
    tail_tip: tuple  # (forward, height)
    feet: tuple  # forward places of the two feet
    mandibles: tuple = ()  # open bills: each a tuple of stations, u 1..2
    wing_drop: float = 0.0  # radians the folded wings hang lower, loose
    tail_spread: float = 0.018  # half width of the tail's tip


def add_bird(mesh, build, posture, slot):
    samples = smoothed(posture.body, BODY_STEPS)
    loft(mesh, samples, slot, _body_region(build), BODY_SIDES)
    for mandible in posture.mandibles:
        loft(mesh, smoothed(mandible, 2), slot, lambda u: (BILL, u - 1.0, build.bill_pointed), 8)
    tail = _Tail(samples, posture)
    for side in (-1.0, 1.0):
        _wing(mesh, build, samples, posture, tail, side, slot)
        _eye(mesh, build, samples, side, slot)
    _tail_fan(mesh, build, tail, posture.tail_spread, slot)
    for side, forward in zip((-1.0, 1.0), posture.feet):
        _leg(mesh, build, samples, side, forward, slot)


def _body_region(build):
    def region_at(u):
        if u <= 1.0:
            return BODY, max(u, 0.0), 1.0
        return BILL, min(u - 1.0, 1.0), build.bill_pointed

    return region_at


def _index_at(samples, u):
    return min(range(len(samples)), key=lambda i: abs(samples[i].u - u))


def _surface(samples, u, theta, lift):
    """A point `lift` metres off the body at `u`, `theta` radians from the top, and the outward direction there."""
    i = _index_at(samples, u)
    on = section_point(samples, i, theta)
    out = (on - samples[i].centre).normalized()
    return on + out * lift, out


class _Tail:
    def __init__(self, samples, posture):
        self.root = samples[_index_at(samples, 0.07)].centre + samples[_index_at(samples, 0.07)].up * 0.5
        self.tip = point(0.0, *posture.tail_tip)
        self.along = self.tip - self.root
        self.length = self.along.length
        self.direction = self.along.normalized()
        self.across = self.direction.cross(Vector((0.0, 0.0, 1.0))).normalized()
        self.up = self.across.cross(self.direction).normalized()
        if self.up.z < 0:
            self.up.negate()
            self.across.negate()


def _blade(mesh, path, width, normal, slot, region, profile=POINTED):
    """A long closed feather along the three-point curve `path`, ridged on top and pointed at the tip."""
    start, middle, end = path
    control = middle * 2 - (start + end) / 2
    rings = []
    for t, share in profile:
        here = start * (1 - t) ** 2 + control * (2 * t * (1 - t)) + end * t ** 2
        ahead = (control - start) * (1 - t) + (end - control) * t
        side = ahead.cross(normal).normalized()
        out = side.cross(ahead).normalized()
        if out.dot(normal) < 0:
            out.negate()
            side.negate()
        half = width * share / 2
        if share == 0.0:
            tip = mesh.bm.verts.new(here)
            rings.append(((tip, tip, tip, tip), t))
            continue
        offsets = (-side * half, out * 0.0022, side * half, -out * 0.0012)
        rings.append((tuple(mesh.bm.verts.new(here + offset) for offset in offsets), t))
    across = (0.02, 0.5, 0.98, 0.5)
    faces = []
    for (low, t0), (high, t1) in zip(rings, rings[1:]):
        for k in range(4):
            n = (k + 1) % 4
            v0, v1 = across[k], across[n]
            corners = [(low[k], region.uv(t0, v0)), (low[n], region.uv(t0, v1)),
                       (high[n], region.uv(t1, v1)), (high[k], region.uv(t1, v0))]
            if high[k] is high[n]:
                corners = corners[:3]
            faces.append(paint_face(mesh, [c[0] for c in corners], slot, [c[1] for c in corners]))
    faces.append(paint_face(mesh, list(rings[0][0]), slot, [region.uv(0.0, v) for v in across]))
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)


def _wing(mesh, build, samples, posture, tail, side, slot):
    _coverts(mesh, build, samples, posture, side, slot)
    drop = posture.wing_drop

    def theta(angle):
        return side * (angle + drop)

    for i in range(6):
        root, _ = _surface(samples, 0.36 - i * 0.022, theta(1.05 + i * 0.085), 0.005)
        middle, out = _surface(samples, 0.10, theta(0.78 + i * 0.13), 0.010 - i * 0.001)
        tip = (tail.root + tail.direction * tail.length * (0.80 - i * 0.085) + tail.up * (0.014 - i * 0.002)
               + Vector((side * (0.004 + i * 0.0035), 0.0, -drop * 0.04)))
        _blade(mesh, (root, middle, tip), build.feather_width * (0.8 + i * 0.05), out, slot, FEATHERS[i % 2])
    for i in range(4):
        root, _ = _surface(samples, 0.31 - i * 0.025, theta(0.62 + i * 0.27), 0.006)
        middle, out = _surface(samples, 0.17, theta(0.55 + i * 0.25), 0.010)
        tip, _ = _surface(samples, 0.05, theta(0.42 + i * 0.27), 0.012)
        tip += tail.direction * (0.035 - i * 0.008)
        _blade(mesh, (root, middle, tip), build.feather_width * 1.15, out, slot, FEATHERS[2 + i % 2])


def _coverts(mesh, build, samples, posture, side, slot):
    """The shoulder of the folded wing: a teardrop shell standing just off the flank."""
    columns, rows = 12, 6
    grid = []
    for column in range(columns + 1):
        t = column / columns
        u = 0.60 - 0.44 * t
        top = 0.62 - 0.30 * t + posture.wing_drop
        span = build.wing_width * math.sin(math.pi * (0.13 + 0.77 * t)) ** 0.8 * (1.0 - 0.25 * t)
        line = []
        for row in range(rows + 1):
            r = row / rows
            swell = math.sin(math.pi * min(0.96, 0.08 + 0.85 * t)) * math.sin(math.pi * (0.1 + 0.8 * r))
            position, out = _surface(samples, u, side * (top + span * r), 0.0008 + 0.0085 * swell)
            line.append((mesh.bm.verts.new(position), COVERT.uv(t, 1.0 - r), out))
        grid.append(line)
    for a, b in zip(grid, grid[1:]):
        for row in range(rows):
            corners = (a[row], b[row], b[row + 1], a[row + 1])
            face = paint_face(mesh, [c[0] for c in corners], slot, [c[1] for c in corners])
            face.normal_update()
            if face.normal.dot(corners[0][2]) < 0:
                face.normal_flip()


def _tail_fan(mesh, build, tail, spread, slot):
    count = 9
    for i in range(count):
        k = (i - (count - 1) / 2) / ((count - 1) / 2)
        root = tail.root + tail.across * k * 0.010 - tail.up * (0.002 + 0.008 * (i % 2)) - tail.direction * 0.015
        tip = (tail.root + tail.direction * tail.length * (1.0 - 0.13 * k * k) + tail.across * k * spread
               - tail.up * 0.004 * abs(k))
        middle = root.lerp(tip, 0.5) + tail.up * 0.004
        _blade(mesh, (root, middle, tip), build.tail_width, tail.up, slot, FEATHERS[(i + 1) % FEATHER_ROWS], ROUNDED)


def _eye(mesh, build, samples, side, slot):
    on, out = _surface(samples, 0.90, side * 1.22, 0.0)
    centre = on - out * build.eye_radius * 0.45
    ball = bmesh.new()
    bmesh.ops.create_icosphere(ball, subdivisions=2, radius=build.eye_radius)
    forward = out.orthogonal().normalized()
    upward = out.cross(forward)
    verts = {v: mesh.bm.verts.new(centre + v.co) for v in ball.verts}
    for face in ball.faces:
        uvs = [EYE.uv(0.5 + 0.5 * v.co.dot(forward) / build.eye_radius,
                      0.5 + 0.5 * v.co.dot(upward) / build.eye_radius) for v in face.verts]
        paint_face(mesh, [verts[v] for v in face.verts], slot, uvs)
    ball.free()


def _limb(mesh, points, radii, slot, region, sides=6):
    """A thin round limb through `points` with a radius at each."""
    stations = []
    for i, (here, radius) in enumerate(zip(points, radii)):
        along = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        upward = along.cross(Vector((1.0, 0.0, 0.0)))
        if upward.length < 0.1:
            upward = along.cross(Vector((0.0, 1.0, 0.0)))
        stations.append(Station(here, upward.normalized() * radius, radius, i / (len(points) - 1)))
    loft(mesh, stations, slot, whole(region), sides)


def _leg(mesh, build, samples, side, forward, slot):
    x = side * build.hip_spread
    toe_radius = build.leg_radius * 0.8
    foot = point(x, forward, toe_radius * 2.0)
    hip, _ = _surface(samples, 0.30, side * 2.6, -0.012)
    ankle = point(x, forward - build.toe_length * 0.35, max(toe_radius * 4, hip.z * 0.55))
    hip.x = x * 0.9
    feathered = Region(BODY.uv(0.28, 0.8)[0], BODY.uv(0.28, 0.8)[1], BODY.uv(0.36, 0.95)[0], BODY.uv(0.36, 0.95)[1])
    _limb(mesh, [hip, hip.lerp(ankle, 0.55), ankle],
          [build.leg_radius * 3.4, build.leg_radius * 2.2, build.leg_radius], slot, feathered, 8)
    _limb(mesh, [ankle, ankle.lerp(foot, 0.5), foot],
          [build.leg_radius * 1.05, build.leg_radius * 0.9, build.leg_radius * 1.15], slot, LEG)
    for angle, share in ((-0.5, 0.9), (0.04, 1.0), (0.55, 0.85), (math.pi - 0.15, 0.8)):
        heading = Vector((math.sin(angle + side * 0.08), -math.cos(angle + side * 0.08), 0.0))
        reach = build.toe_length * share
        knuckle = foot + heading * reach * 0.5
        knuckle.z = toe_radius * 2.1
        end = foot + heading * reach
        end.z = toe_radius * 0.9
        claw = end + heading * reach * 0.2
        claw.z = 0.0
        _limb(mesh, [foot, knuckle, end, claw], [toe_radius * 1.1, toe_radius * 0.9, toe_radius * 0.75, 0.0006],
              slot, LEG, 5)
