"""A car body as one continuous sheet-metal skin lofted through its cross-sections, then parted into panels.

Every panel is a `Skin` (shared verts, faces with UVs on one common atlas), so it can be deformed, hinged or thrown
on the ground and still be given thickness at every opening."""
import math
import random

from mathutils import Vector, noise

from canal_kit import MATERIAL_INDEX, UV_LAYER
from kit.props import UV_DONE

STATION_SPACING = 0.062
STATION_MIN_GAP = 0.012
ARCH_STEPS = 14
# Rows of a section, as shares of the way up each of its three stretches.
SIDE_ROWS = (0.0, 0.04, 0.10, 0.18, 0.29, 0.43, 0.57, 0.70, 0.83, 0.93, 1.0)
PILLAR_ROWS = (0.09, 0.28, 0.50, 0.72, 0.91, 1.0)
ROOF_ROWS = (0.05, 0.11, 0.23, 0.39, 0.57, 0.78, 1.0)
END_COLUMNS = 28
END_UPPER_ROWS = (0.25, 0.5, 0.75, 1.0)
END_CENTRES = (1.1, 3.2)  # metres across the atlas of the nose and tail panels
PANEL_GAP = 0.005
RAGGED = 0.016
ARCH_LIP = 0.012


def smooth(value, low, high):
    t = min(1.0, max(0.0, (value - low) / (high - low)))
    return t * t * (3.0 - 2.0 * t)


class Skin:
    """Single-sided faces over shared verts, outward wound."""

    def __init__(self):
        self.verts = []
        self.faces = []  # (vert indices, uvs)
        self.ragged = set()  # verts on the edge of a rust hole
        self._index = {}

    def vert(self, key, position):
        if key not in self._index:
            self._index[key] = len(self.verts)
            self.verts.append(Vector(position))
        return self._index[key]

    def face(self, keys, positions, uvs):
        self.faces.append(([self.vert(k, p) for k, p in zip(keys, positions)], uvs))

    def moved(self, matrix):
        other = Skin()
        other.verts = [matrix @ v for v in self.verts]
        other.faces = self.faces
        return other

    def warped(self, function):
        other = Skin()
        other.verts = [function(v) for v in self.verts]
        other.faces = self.faces
        return other

    def bounds(self):
        low = Vector([min(v[a] for v in self.verts) for a in range(3)])
        high = Vector([max(v[a] for v in self.verts) for a in range(3)])
        return low, high

    def refit_uvs(self):
        """A lone panel fills its own sheet instead of its corner of the body's atlas."""
        us = [uv[0] for _, uvs in self.faces for uv in uvs]
        vs = [uv[1] for _, uvs in self.faces for uv in uvs]
        span = max(max(us) - min(us), max(vs) - min(vs))
        other = Skin()
        other.verts = self.verts
        other.faces = [(indices, [((u - min(us)) / span * 0.98 + 0.01, (v - min(vs)) / span * 0.98 + 0.01)
                                  for u, v in uvs]) for indices, uvs in self.faces]
        return other

    def normals(self):
        normals = [Vector() for _ in self.verts]
        for indices, _ in self.faces:
            points = [self.verts[i] for i in indices]
            normal = (points[2] - points[0]).cross(points[-1] - points[1])
            for i in indices:
                normals[i] += normal
        return [n.normalized() for n in normals]

    def _boundary(self):
        """Edges with one face only, in that face's direction: ((a, b), (uv a, uv b), face centre uv)."""
        edges = {}
        for indices, uvs in self.faces:
            centre = (sum(u for u, _ in uvs) / len(uvs), sum(v for _, v in uvs) / len(uvs))
            for k, a in enumerate(indices):
                b = indices[(k + 1) % len(indices)]
                edges[(a, b)] = ((uvs[k], uvs[(k + 1) % len(indices)]), centre)
        return [(edge, *data) for edge, data in edges.items() if (edge[1], edge[0]) not in edges]

    def pulled_in(self, gap):
        """The open edges drawn into the panel, which leaves a shadow gap to its neighbour."""
        towards = {}
        for indices, _ in self.faces:
            centre = sum((self.verts[i] for i in indices), Vector()) / len(indices)
            for i in indices:
                towards.setdefault(i, []).append(centre)
        for (a, b), _, _ in self._boundary():
            for i in (a, b):
                middle = sum(towards[i], Vector()) / len(towards[i])
                offset = middle - self.verts[i]
                if offset.length > gap:
                    self.verts[i] = self.verts[i] + offset.normalized() * gap * 0.5


def _emit_face(mesh, verts, uvs, slot):
    bm = mesh.bm
    if len(set(verts)) < 3 or bm.faces.get(verts) is not None:
        return
    face = bm.faces.new(verts)
    face.material_index = MATERIAL_INDEX[slot]
    uv_layer = bm.loops.layers.uv[UV_LAYER]
    for loop, uv in zip(face.loops, uvs):
        loop[uv_layer].uv = uv
    face[bm.faces.layers.int[UV_DONE]] = 1


def _metre_uvs(points):
    normal = (points[2] - points[0]).cross(points[-1] - points[1])
    axis = max(range(3), key=lambda a: abs(normal[a]))
    across, along = [a for a in range(3) if a != axis]
    return [(p[across], p[along]) for p in points]


def emit(mesh, skin, outer, thickness=0.013, backing=None, inner="RustedMetal"):
    """The panel with its painted outside, a bare inside and a rim at every open edge."""
    normals = skin.normals()
    behind = [v - n * thickness for v, n in zip(skin.verts, normals)]
    front = [mesh.bm.verts.new(v) for v in skin.verts]
    back = [mesh.bm.verts.new(v) for v in behind]
    lining = backing or mesh
    lined = [lining.bm.verts.new(v) for v in behind] if backing else back
    for indices, uvs in skin.faces:
        _emit_face(mesh, [front[i] for i in indices], uvs, outer)
        reverse = list(reversed(indices))
        _emit_face(lining, [lined[i] for i in reverse], _metre_uvs([skin.verts[i] for i in reverse]), inner)
    for (a, b), (uv_a, uv_b), centre in skin._boundary():
        in_a = (uv_a[0] * 0.7 + centre[0] * 0.3, uv_a[1] * 0.7 + centre[1] * 0.3)
        in_b = (uv_b[0] * 0.7 + centre[0] * 0.3, uv_b[1] * 0.7 + centre[1] * 0.3)
        _emit_face(mesh, [front[b], front[a], back[a], back[b]], [uv_b, uv_a, in_a, in_b], outer)
    mesh.bm.verts.index_update()


class Loft:
    """The body surface of a CarShape: stations along the car, rows from one sill over the roof to the other."""

    def __init__(self, shape):
        self.shape = shape
        self.ys = self._stations()
        rows = [("side", t) for t in SIDE_ROWS]
        rows += [("pillar", t) for t in PILLAR_ROWS] + [("roof", t) for t in ROOF_ROWS]
        self.half = rows
        self.rows = [(seg, t, -1) for seg, t in rows] + [(seg, t, 1) for seg, t in reversed(rows[:-1])]
        self.grid = [[self.point(y, seg, t, side) for seg, t, side in self.rows] for y in self.ys]
        self.atlas = [self._atlas_rows(i) for i in range(len(self.ys))]

    def _stations(self):
        shape = self.shape
        front, rear = shape.front, shape.rear
        wanted = [front, rear, *shape.breakpoints()]
        for wheel in shape.wheel_ys:
            wanted += [wheel + shape.arch_radius * math.cos(math.pi * k / ARCH_STEPS) for k in range(ARCH_STEPS + 1)]
        ys = []
        for y in sorted(min(rear, max(front, y)) for y in wanted):
            if not ys or y - ys[-1] > STATION_MIN_GAP:
                ys.append(y)
        filled = []
        for a, b in zip(ys, ys[1:]):
            count = max(1, math.ceil((b - a) / STATION_SPACING))
            filled += [a + (b - a) * k / count for k in range(count)]
        return filled + [rear]

    def bottom(self, y):
        """The underside, lifted over the wheels."""
        shape = self.shape
        low = shape.sill(y)
        for wheel in shape.wheel_ys:
            reach = shape.arch_radius ** 2 - (y - wheel) ** 2
            if reach > 0.0:
                low = max(low, shape.wheel_radius + math.sqrt(reach))
        return min(low, shape.belt(y) - 0.08)

    def side_x(self, y, z):
        """Half width at a height: tucked under at the sill, rounded over at the shoulder, one swage line."""
        shape = self.shape
        below_belt = shape.belt(y) - z
        above_sill = z - shape.sill(y)
        tuck = 0.085 * (1.0 - smooth(above_sill, -0.02, 0.2)) ** 2
        shoulder = 0.05 * (1.0 - smooth(below_belt, 0.0, 0.09)) ** 2
        swage = 0.011 * max(0.0, 1.0 - abs(below_belt - 0.17) / 0.025)
        barrel = 0.014 * (1.0 - math.sin(math.pi * min(1.0, max(0.0, above_sill / (shape.belt(y) - shape.sill(y))))))
        return shape.half_width(y) - tuck - shoulder - barrel + swage

    def glass(self, y):
        """(share of a full glasshouse, rail x, rail z) at a station."""
        shape = self.shape
        share = min(1.0, max(0.0, (shape.top(y) - shape.deck(y)) / shape.glass_height))
        flat = shape.half_width(y) - 0.13
        rail_x = flat + (shape.roof_half_width - flat) * share ** 0.9
        low = shape.belt(y) + 0.018
        rail_z = low + (shape.top(y) - 0.065 - low) * share
        return share, rail_x, max(low, rail_z)

    def point(self, y, segment, t, side):
        shape = self.shape
        belt = shape.belt(y)
        if segment == "side":
            low = self.bottom(y)
            z = low + (belt - low) * t
            x = self.side_x(y, z)
            if t < 0.05 and low > shape.sill(y) + 0.03:
                x += ARCH_LIP
            return Vector((side * x, y, z))
        belt_x = self.side_x(y, belt)
        share, rail_x, rail_z = self.glass(y)
        if segment == "pillar":
            bulge = 0.014 * math.sin(math.pi * t) * share
            return Vector((side * (belt_x + (rail_x - belt_x) * t + bulge), y, belt + (rail_z - belt) * t))
        crown = 1.0 - (1.0 - t) ** 2.3
        return Vector((side * rail_x * (1.0 - t), y, rail_z + (shape.top(y) - rail_z) * crown))

    def _atlas_rows(self, i):
        points = self.grid[i]
        arc = [0.0]
        for a, b in zip(points, points[1:]):
            arc.append(arc[-1] + (b - a).length)
        middle = arc[len(self.half) - 1]
        metres = self.shape.atlas_metres
        u = (self.ys[i] - self.shape.front + 0.05) / metres
        return [(u, (self.shape.atlas_middle + a - middle) / metres) for a in arc]

    def cell(self, i, j):
        """(y, z, side, segment, share of the stretch) of the middle of a grid cell."""
        rows = self.half
        h = j if j < len(rows) - 1 else len(self.rows) - 2 - j
        side = -1 if j < len(rows) - 1 else 1
        segment, high = rows[h + 1]
        low = rows[h][1] if rows[h][0] == segment else 0.0
        y = (self.ys[i] + self.ys[i + 1]) / 2
        z = (self.grid[i][j].z + self.grid[i + 1][j + 1].z) / 2
        return y, z, side, segment, (low + high) / 2

    def is_window(self, y, side, segment, t):
        if segment == "pillar" and 0.09 < t < 0.91:
            return any(a < y < b for a, b in self.shape.side_windows)
        if segment == "roof" and t > 0.10:
            return any(a < y < b for a, b in self.shape.screens)
        return False

    def panel(self, y, z, side, segment, t):
        """The name of the panel a cell belongs to."""
        shape = self.shape
        frame = segment == "pillar" or (segment == "roof" and t < 0.05)
        if segment == "roof" and not frame:
            if shape.bonnet and shape.bonnet[0] < y < shape.bonnet[1]:
                return "bonnet"
            if shape.boot and shape.boot[0] < y < shape.boot[1]:
                return "boot"
        if frame or (segment == "side" and z > shape.sill(y) + 0.09):
            for name, (door_side, a, b) in shape.doors.items():
                if door_side == side and a < y < b:
                    return name
        return "shell"

    def panels(self, is_holed=lambda point, cell: False):
        """{panel name: Skin}, without windows and without the cells `is_holed` has rusted through."""
        cells, holes = {}, set()
        for i in range(len(self.ys) - 1):
            for j in range(len(self.rows) - 1):
                cell = self.cell(i, j)
                y, _, side, segment, t = cell
                if self.is_window(y, side, segment, t):
                    continue
                centre = (self.grid[i][j] + self.grid[i + 1][j + 1]) / 2
                if is_holed(centre, cell):
                    holes.update(((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)))
                    continue
                cells[(i, j)] = self.panel(*cell)
        skins = {}
        for (i, j), name in cells.items():
            skin = skins.setdefault(name, Skin())
            keys = ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))
            skin.face(keys, [self.grid[a][b] for a, b in keys], [self.atlas[a][b] for a, b in keys])
            skin.ragged.update(skin.vert(k, self.grid[k[0]][k[1]]) for k in keys if k in holes)
        for name, skin in skins.items():
            _roughen(skin, name)
            skin.pulled_in(PANEL_GAP)
        return skins

    def end(self, rear, is_open):
        """The nose or tail panel closing the loft; `is_open(x, z)` cuts grille and lamp openings."""
        y = self.shape.rear if rear else self.shape.front
        station = self.grid[-1 if rear else 0]
        low, belt = self.bottom(y), self.shape.belt(y)
        upper = sorted((p.x, p.z) for p in station[len(SIDE_ROWS) - 1:len(self.rows) - len(SIDE_ROWS) + 1])
        belt_x = upper[-1][0]
        rows = [(low + (belt - low) * t, self.side_x(y, low + (belt - low) * t), 0.0) for t in SIDE_ROWS]
        rows += [(belt, belt_x, share) for share in END_UPPER_ROWS]
        points = [[self._end_point(y, row, -1.0 + 2.0 * c / END_COLUMNS, upper) for c in range(END_COLUMNS + 1)]
                  for row in rows]
        skin = Skin()
        for r in range(len(points) - 1):
            for c in range(END_COLUMNS):
                keys = [(r, c), (r, c + 1), (r + 1, c + 1), (r + 1, c)]
                corners = [points[a][b] for a, b in keys]
                centre = sum(corners, Vector()) / 4
                if is_open(centre.x, centre.z):
                    continue
                if rear:
                    keys, corners = keys[::-1], corners[::-1]
                metres = self.shape.atlas_metres
                uvs = [((END_CENTRES[rear] + p.x) / metres, (self.shape.atlas_end_row + p.z - low) / metres)
                       for p in corners]
                skin.face(keys, corners, uvs)
        return skin

    def _end_point(self, y, row, s, upper):
        z, x_reach, share = row
        x = s * x_reach
        if share > 0.0:
            k = next((i for i in range(len(upper) - 1) if x <= upper[i + 1][0]), len(upper) - 2)
            (a, za), (b, zb) = upper[k], upper[k + 1]
            top = za if b - a < 1e-6 else za + (zb - za) * min(1.0, max(0.0, (x - a) / (b - a)))
            z = z + (top - z) * share
        return Vector((x, y, z))


def _roughen(skin, seed):
    """Rust eats edges unevenly: the verts round a hole wander."""
    rng = random.Random(f"ragged {seed}")
    for i in skin.ragged:
        skin.verts[i] = skin.verts[i] + Vector((0.0, rng.uniform(-1, 1), rng.uniform(-1, 1))) * RAGGED


def rust_holes(loft, amount=1.0, seed=0.0):
    """Which cells have rusted through: along sills and round the arches, a little on floor-level panel feet, a few
    perforations higher up."""
    def is_holed(point, cell):
        y, z, side, segment, _ = cell
        probe = Vector((point.x * 1.0 + seed, point.y, point.z))
        coarse = noise.noise(probe * 6.5) * 0.65 + noise.noise(probe * 19.0) * 0.35
        low = loft.bottom(y)
        foot = 1.0 - smooth(z - low, 0.02, 0.17) if segment == "side" else 0.0
        high = max(0.0, noise.noise(probe * 1.9 + Vector((3.1, 0.0, 0.0))) - 0.35)
        return coarse > 0.60 - (foot * 0.72 + high * 0.8) * amount
    return is_holed
