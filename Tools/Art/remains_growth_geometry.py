"""Geometry of the growth models: bent cards cut from the shared sheet, flat leaves and patches, thin stems."""
import math
import random

from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX, UV_LAYER
from kit.props import new_mesh
from remains_growth_atlas import atlas

UP = Vector((0.0, 0.0, 1.0))


class Growth:
    """One plant model being grown: its mesh, its dice and the shared sheet."""

    def __init__(self, seed):
        self.rng = random.Random(seed)
        self.mesh = new_mesh()
        self.sheet = atlas()

    def card(self, cell_name, foot, heading, length, elevation=math.radians(80), bend=0.0, width=1.0, roll=0.0):
        """A card growing from `foot` towards `heading`, starting at `elevation` and drooping by `bend` radians
        towards its tip. `width` widens it against the cell's own proportion."""
        cell = self.sheet.cells[cell_name]
        outward = Vector((math.cos(heading), math.sin(heading), 0.0))
        across = Vector((-outward.y, outward.x, 0.0))
        foot_t = cell.outline[0][0]
        point, last_t = Vector(foot), foot_t
        rows, uvs = [], []
        for t, left, right in cell.outline:
            share = (t - foot_t) / (cell.outline[-1][0] - foot_t)
            angle = elevation - bend * share ** 1.6
            tangent = outward * math.cos(angle) + UP * math.sin(angle)
            point = point + tangent * (t - last_t) * length
            last_t = t
            side = Matrix.Rotation(roll, 3, tangent) @ across
            rows.append([point + side * (s - 0.5) * length * cell.aspect * width for s in (left, right)])
            uvs.append([cell.uv(s, t) for s in (left, right)])
        self.mesh.strip_uv(rows, uvs, self.sheet.slot, outward + UP * 1.5)
        return point

    def flat(self, cell_name, centre, size, yaw=None, tilt=0.0, cup=0.0):
        """A square patch of the cell lying at `centre`, tipped by `tilt` radians; `cup` lifts its corners."""
        cell = self.sheet.cells[cell_name]
        yaw = self.rng.uniform(0, math.tau) if yaw is None else yaw
        turn = Matrix.Rotation(yaw, 3, "Z") @ Matrix.Rotation(tilt, 3, "X")
        height = size / cell.aspect
        rows, uvs = [], []
        for t in (0.0, 0.5, 1.0) if cup else (0.0, 1.0):
            row, row_uv = [], []
            for s in (0.0, 0.5, 1.0) if cup else (0.0, 1.0):
                lift = cup * size * ((s - 0.5) ** 2 + (t - 0.5) ** 2)
                row.append(Vector(centre) + turn @ Vector(((s - 0.5) * size, (t - 0.5) * height, lift)))
                row_uv.append(cell.uv(s, t))
            rows.append(row)
            uvs.append(row_uv)
        for column in range(len(rows[0]) - 1):
            self.mesh.strip_uv([row[column:column + 2] for row in rows], [row[column:column + 2] for row in uvs],
                               self.sheet.slot, (0, 0, 1))

    def stem(self, points, radius, tip, swatch, sides=4):
        """A thin tapering stem or trunk mapped onto a solid cell."""
        cell = self.sheet.cells[swatch]
        points = [Vector(p) for p in points]
        uv_layer = self.mesh.bm.loops.layers.uv[UV_LAYER]
        rings = []
        for k, point in enumerate(points):
            axis = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
            side = axis.orthogonal().normalized() if k == 0 else (side - axis * side.dot(axis)).normalized()
            other = axis.cross(side)
            r = radius + (tip - radius) * k / (len(points) - 1)
            rings.append([self.mesh.bm.verts.new(point + (side * math.cos(a) + other * math.sin(a)) * r)
                          for a in (math.tau * n / sides for n in range(sides))])
        material = MATERIAL_INDEX[self.sheet.slot]
        for k, (low, high) in enumerate(zip(rings, rings[1:])):
            v0, v1 = 0.05 + 0.9 * k / len(rings), 0.05 + 0.9 * (k + 1) / len(rings)
            for n in range(sides):
                m = (n + 1) % sides
                face = self.mesh.bm.faces.new((low[n], low[m], high[m], high[n]))
                face.material_index = material
                u0, u1 = 0.1 + 0.8 * n / sides, 0.1 + 0.8 * (n + 1) / sides
                for loop, uv in zip(face.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                    loop[uv_layer].uv = cell.uv(*uv)

    def wander(self, start, heading, length, steps, jitter=0.3, rise=0.2):
        """A path that keeps changing its mind, drawn back towards `rise`."""
        points, direction = [Vector(start)], Vector(heading).normalized()
        for _ in range(steps):
            jolt = Vector((self.rng.uniform(-1, 1), self.rng.uniform(-1, 1), self.rng.uniform(-0.5, 0.5)))
            direction = (direction + jolt * jitter + UP * rise).normalized()
            points.append(points[-1] + direction * length / steps)
        return points

    def in_disc(self, radius, centre=(0.0, 0.0), squash=1.0):
        angle = self.rng.uniform(0, math.tau)
        out = radius * math.sqrt(self.rng.random())
        return (centre[0] + math.cos(angle) * out, centre[1] + math.sin(angle) * out * squash, 0.0)


def narrowed(mesh, factor):
    """The mesh drawn in towards its footprint's centre, which also becomes its pivot; heights stay."""
    verts = mesh.bm.verts
    middle = [(min(v.co[a] for v in verts) + max(v.co[a] for v in verts)) / 2 for a in (0, 1)]
    for vert in verts:
        vert.co.x = (vert.co.x - middle[0]) * factor
        vert.co.y = (vert.co.y - middle[1]) * factor
    return mesh


def along(points, share):
    """The point `share` of the way along a path of even steps."""
    at_index = min(int(share * (len(points) - 1)), len(points) - 2)
    return points[at_index].lerp(points[at_index + 1], share * (len(points) - 1) - at_index)
