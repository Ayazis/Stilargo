"""One closed or open surface lofted through cross sections, with its UVs in a chosen rectangle of a painted sheet.

A station is (centre, up, half_width, u): `up` is the half height of the section (its direction tips the section),
`u` how far along the thing it lies. Sections are smoothed with Catmull-Rom, so a few of them give a soft outline."""
import math
from typing import NamedTuple

import bmesh
from mathutils import Vector

from kit.props import paint_face


class Region(NamedTuple):
    u0: float
    v0: float
    u1: float
    v1: float

    def uv(self, along, across):
        return (self.u0 + (self.u1 - self.u0) * along, self.v0 + (self.v1 - self.v0) * across)


class Station(NamedTuple):
    centre: Vector
    up: Vector
    width: float
    u: float


def between(top, bottom, width, u):
    """A station from the outline's top and bottom points, so a side view is exactly what was written down."""
    top, bottom = Vector(top), Vector(bottom)
    return Station((top + bottom) / 2, (top - bottom) / 2, width, u)


def _spline(a, b, c, d, t):
    return b + (c - a) * (0.5 * t) + (a * 2 - b * 5 + c * 4 - d) * (0.5 * t * t) + (b * 3 - a - c * 3 + d) * (
        0.5 * t * t * t)


def smoothed(stations, steps):
    result = []
    last = len(stations) - 1
    for i in range(last):
        a, b, c, d = (stations[max(0, min(last, i + k))] for k in (-1, 0, 1, 2))
        for step in range(steps):
            t = step / steps
            result.append(Station(_spline(a.centre, b.centre, c.centre, d.centre, t), _spline(a.up, b.up, c.up, d.up, t),
                                  max(0.0004, _spline(a.width, b.width, c.width, d.width, t)),
                                  b.u + (c.u - b.u) * t))
    result.append(stations[-1])
    return result


def side_axis(samples, i):
    ahead = samples[min(i + 1, len(samples) - 1)].centre - samples[max(i - 1, 0)].centre
    return ahead.cross(samples[i].up).normalized()


def section_point(samples, i, theta, pointed=1.0):
    """The surface point at sample `i`, `theta` radians from the top; `pointed` above 1 sharpens ridge and keel."""
    station = samples[i]
    across = math.sin(theta)
    height = math.cos(theta)
    height = math.copysign(abs(height) ** pointed, height)
    return station.centre + station.up * height + side_axis(samples, i) * (station.width * across)


def loft(mesh, samples, material, region_at, sides=14, capped=(True, True)):
    """Rings through `samples` (already smoothed). `region_at(u)` gives (Region, along, pointed) for a place along it;
    UVs run across from the top (0) to the underside (1), the two halves mirrored."""
    faces = []
    rings = []
    for i, station in enumerate(samples):
        pointed = region_at(station.u)[2]
        rings.append([mesh.bm.verts.new(section_point(samples, i, math.tau * k / sides, pointed))
                      for k in range(sides)])
    for i in range(len(rings) - 1):
        middle = (samples[i].u + samples[i + 1].u) / 2
        region = region_at(middle)[0]
        along = [_clamped(region_at, samples[j].u, region) for j in (i, i + 1)]
        for k in range(sides):
            n = (k + 1) % sides
            across = [1.0 - abs(1.0 - 2.0 * j / sides) for j in (k, k + 1)]
            uvs = [region.uv(along[0], across[0]), region.uv(along[0], across[1]),
                   region.uv(along[1], across[1]), region.uv(along[1], across[0])]
            faces.append(paint_face(mesh, [rings[i][k], rings[i][n], rings[i + 1][n], rings[i + 1][k]], material, uvs))
    for ring, station, closed in ((rings[0], samples[0], capped[0]), (rings[-1], samples[-1], capped[1])):
        if closed:
            region, along, _ = region_at(station.u)
            faces.append(paint_face(mesh, ring, material,
                                    [region.uv(along, 1.0 - abs(1.0 - 2.0 * k / sides)) for k in range(sides)]))
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)
    return faces


def _clamped(region_at, u, region):
    """The place along within one region, so a face that straddles two regions stays inside its own."""
    other, along, _ = region_at(u)
    if other == region:
        return along
    return 0.0 if along > 0.5 else 1.0


def whole(region, pointed=1.0):
    """`region_at` for a loft that uses one region from u = 0 to 1."""
    return lambda u: (region, min(max(u, 0.0), 1.0), pointed)
