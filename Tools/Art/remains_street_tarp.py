"""A grey canvas sheet hung over a saloon: taut over bonnet, windscreen, roof and boot, falling in folds to a ragged
hem, rotted open at one front corner and one side. Geometry and the painted canvas.

Car coordinates: the front faces -Y, z = 0 is the road."""
import math

import numpy as np
from mathutils import Vector, noise

from canal_kit import MATERIAL_INDEX, TEXTURE_ROOT, UV_LAYER
from kit.aged_scan import GRIME, show_sheet
from kit.props import UV_DONE
from kit.scan_sheets import Sheet, read, smooth_step
from remains_vehicles_skin import Loft, smooth

STATION = 0.075
CLEARANCE = 0.028  # metres the canvas stands off the paint
TOP_STEPS, SHOULDER_STEPS, SKIRT_STEPS = 8, 4, 7
HEM = 0.33
NOSE_ROWS = (0.72, 0.45, 0.2, 0.0)  # how much of the section's height is left, row by row down an end
ATLAS = 5.2  # metres across the painted sheet
TEXELS = 2048
WEAVE_METRES = 0.4  # one tile of the weave's relief
FOLD_DEPTH = 0.038
SCREEN_SAG = 0.07
CANVAS = (0.42, 0.415, 0.38)
CANVAS_WORN = (0.52, 0.51, 0.465)
CANVAS_GREENED = (0.31, 0.33, 0.255)
STAIN = (0.27, 0.225, 0.155)
MOSS_FILM = (0.23, 0.26, 0.14)

# Rotted openings: (centre, radii) of ragged ellipsoids.
TEARS = (
    ((-0.84, -1.52, 0.52), (0.58, 0.86, 0.60)),
    ((0.90, -0.18, 0.56), (0.48, 0.80, 0.58)),
    ((0.22, -1.45, 0.90), (0.16, 0.12, 0.2)),
)


def tear_distance(point):
    """Below 1 inside an opening; ragged, so its rim wanders."""
    wander = noise.noise(point * 5.5) * 0.24 + noise.noise(point * 17.0) * 0.14
    nearest = min(math.sqrt(sum(((point[a] - centre[a]) / radii[a]) ** 2 for a in range(3)))
                  for centre, radii in TEARS)
    return nearest + wander


def _fold(y):
    """-1 in the trough of a hanging fold, 1 on its ridge; takes numbers or arrays."""
    return np.sin(y * 15.0 + 2.2 * np.sin(y * 4.3)) * (0.65 + 0.35 * np.sin(y * 2.9 + 1.0))


def _hollow(shape, y):
    """With the glass gone the canvas sags into the screen openings, which keeps them readable from above."""
    for front, back in shape.screens:
        if front < y < back:
            return SCREEN_SAG * math.sin(math.pi * (y - front) / (back - front))
    return 0.0


class _Section:
    """The canvas across the car at one station, from the left hem over the top to the right hem."""

    def __init__(self, loft, y):
        shape = loft.shape
        self.y = min(shape.rear, max(shape.front, y))
        share, rail_x, rail_z = loft.glass(self.y)
        self.share = share
        self.hollow = _hollow(shape, self.y)
        belt = shape.belt(self.y)
        self.width = shape.half_width(self.y) + CLEARANCE
        flat_x, flat_z = self.width - 0.11, belt + 0.045
        self.edge_x = flat_x + (rail_x + 0.035 - flat_x) * min(1.0, share * 1.6)
        self.edge_z = flat_z + (rail_z + 0.05 - flat_z) * share
        self.top = shape.top(self.y) + CLEARANCE
        self.belt = belt + 0.015
        ragged = 0.07 * noise.noise(Vector((y * 3.3, 4.0, 0.0))) + 0.025 * noise.noise(Vector((y * 11.0, 1.0, 0.0)))
        self.hem = HEM + ragged

    def half(self, side):
        """(x, z, share of the way down the skirt) from the middle of the top to the hem on one side."""
        points = []
        for k in range(TOP_STEPS + 1):
            t = k / TOP_STEPS
            # Canvas spans between the edges, so it lies flatter than the pressed crown and dips in the middle.
            dip = 0.03 * self.share * max(0.0, 1.0 - (t * 1.4) ** 2)
            z = self.edge_z + (self.top - self.edge_z) * (1.0 - t ** 2.6) - dip - self.hollow * (1.0 - t ** 2)
            points.append((side * self.edge_x * t, z, 0.0))
        for k in range(1, SHOULDER_STEPS + 1):
            t = k / SHOULDER_STEPS
            x = self.edge_x + (self.width + 0.015 - self.edge_x) * t
            z = self.edge_z + (self.belt - self.edge_z) * t - 0.025 * math.sin(math.pi * t) * self.share
            points.append((side * x, z, 0.0))
        for k in range(1, SKIRT_STEPS + 1):
            t = k / SKIRT_STEPS
            fold = float(_fold(self.y + side * 0.37))
            x = self.width + 0.015 + 0.045 * t + FOLD_DEPTH * fold * t
            points.append((side * x, self.belt + (self.hem - self.belt) * t, t))
        return points

    def across(self):
        left = self.half(-1.0)
        return list(reversed(left)) + self.half(1.0)[1:]


def _wrinkled(point):
    """Creases in the parts that lie on top, most where the canvas bridges a corner."""
    probe = Vector((point.x * 2.4 + point.y * 1.6, point.y * 7.5 - point.x * 3.0, point.z * 3.0))
    point.z += 0.016 * noise.noise(probe) + 0.007 * noise.noise(probe * 2.7)
    return point


def _stations(shape):
    front, rear = shape.front - 0.012, shape.rear + 0.012
    wanted = sorted({front, rear, *shape.breakpoints()})
    ys = []
    for a, b in zip(wanted, wanted[1:]):
        if b - a < 0.02:
            continue
        count = max(1, math.ceil((b - a) / STATION))
        ys += [a + (b - a) * k / count for k in range(count)]
    return ys + [wanted[-1]]


def _atlas_row(points):
    arc = [0.0]
    for a, b in zip(points, points[1:]):
        arc.append(arc[-1] + (b - a).length)
    middle = arc[len(arc) // 2]
    return [(2.05 + a - middle) / ATLAS for a in arc]


class _Canvas:
    """Puts canvas quads into a mesh: the painted outside, and a bare inside where an opening lets it be seen."""

    def __init__(self, mesh, slot):
        self.mesh = mesh
        self.slot = slot

    def _face(self, verts, uvs):
        bm = self.mesh.bm
        if bm.faces.get(verts) is not None:
            return
        face = bm.faces.new(verts)
        face.material_index = MATERIAL_INDEX[self.slot]
        layer = bm.loops.layers.uv[UV_LAYER]
        for loop, uv in zip(face.loops, uvs):
            loop[layer].uv = uv
        face[bm.faces.layers.int[UV_DONE]] = 1

    def grid(self, points, uvs, facing, opening=tear_distance):
        """`points[i][j]` rows of a sheet; `facing(centre)` is the way its outside looks and `opening(centre)` is
        below 1 where the canvas has rotted away."""
        verts, inner = {}, {}
        for i in range(len(points) - 1):
            for j in range(len(points[0]) - 1):
                keys = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                corners = [points[a][b] for a, b in keys]
                centre = sum(corners, Vector()) / 4
                distance = opening(centre)
                if distance < 1.0 or len({tuple(round(c, 4) for c in p) for p in corners}) < 3:
                    continue
                normal = (corners[2] - corners[0]).cross(corners[3] - corners[1])
                if normal.dot(facing(centre)) < 0.0:
                    keys, corners = keys[::-1], corners[::-1]
                    normal = -normal
                for key in keys:
                    if key not in verts:
                        verts[key] = self.mesh.bm.verts.new(points[key[0]][key[1]])
                self._face([verts[k] for k in keys], [uvs[a][b] for a, b in keys])
                if distance < 1.6:
                    behind = normal.normalized() * 0.006
                    for key in keys:
                        if key not in inner:
                            inner[key] = self.mesh.bm.verts.new(points[key[0]][key[1]] - behind)
                    self._face([inner[k] for k in reversed(keys)],
                               [(0.91 + 0.08 * b / len(points[0]), 0.4 + 0.5 * a / len(points)) for a, b in
                                reversed(keys)])


def _outward(centre):
    return Vector((centre.x, 0.0, centre.z - 0.45))


def _torn_rim(point):
    """Loose threads and edges round an opening lift and hang away from the car."""
    lift = 1.0 - smooth(tear_distance(point), 1.0, 1.4)
    out = _outward(point).normalized()
    return point + out * lift * 0.11 * (0.7 + noise.noise(point * 9.0))


def _end(canvas, section_points, y, away, column):
    """The canvas falling down the nose or tail from the last section."""
    hem = min(p.z for p in section_points)
    rows = [section_points]
    for k, share in enumerate(NOSE_ROWS):
        row = []
        for p in section_points:
            fold = float(_fold(p.x * 1.3)) * FOLD_DEPTH * (1.0 - share)
            row.append(Vector((p.x * (1.0 + 0.02 * k / len(NOSE_ROWS)), y + away * (0.03 + 0.012 * k + fold * 0.6),
                               hem + max(0.0, p.z - hem) * share)))
        rows.append(row)
    uvs = [[((column + p.x) / ATLAS, 0.76 + p.z / ATLAS) for p in row] for row in rows]
    canvas.grid(rows, uvs, lambda centre: Vector((0.0, away, 0.35)))


def _fallen_flap(canvas, corner, size, turn, column):
    """A piece torn away, lying crumpled where it dropped."""
    cols, rows = 9, 7
    c, s = math.cos(turn), math.sin(turn)
    points, uvs = [], []
    for i in range(cols + 1):
        u = i / cols
        row = []
        for j in range(rows + 1):
            v = j / rows
            ragged = 1.0 + 0.35 * noise.noise(Vector((u * 3.0, v * 3.0, column)))
            dx, dy = (u - 0.5) * size[0] * ragged, (v - 0.5) * size[1] * ragged
            crumple = abs(noise.noise(Vector((u * 4.0, v * 4.0, column + 2.0))))
            row.append(Vector((corner[0] + dx * c - dy * s, corner[1] + dx * s + dy * c, 0.1 + 0.12 * crumple)))
        points.append(row)
        uvs.append([(0.9 + 0.09 * u, column * 0.2 + 0.09 * j / rows) for j in range(rows + 1)])
    canvas.grid(points, uvs, lambda centre: Vector((0.0, 0.0, 1.0)), opening=lambda centre: math.inf)


def drape(mesh, shape, slot, warp):
    """The canvas over a car of `shape`; `warp` is the sag and dents the car itself has, so the two stay together."""
    loft = Loft(shape)
    canvas = _Canvas(mesh, slot)
    ys = _stations(shape)
    rows, uvs, raw = [], [], []
    for y in ys:
        section = _Section(loft, y)
        points = []
        for x, z, skirt in section.across():
            point = warp(Vector((x, y, z)))
            points.append(_torn_rim(_wrinkled(point) if skirt == 0.0 else point))
        raw.append(points)
        u = (y - shape.front + 0.15) / ATLAS
        uvs.append([(u, v) for v in _atlas_row(points)])
        rows.append(points)
    canvas.grid(rows, uvs, _outward)
    _end(canvas, raw[0], ys[0], -1.0, 1.2)
    _end(canvas, raw[-1], ys[-1], 1.0, 3.5)
    _fallen_flap(canvas, (-0.93, -2.12), (0.5, 0.8), -0.7, 1)
    _fallen_flap(canvas, (1.0, 0.45), (0.36, 0.95), -0.08, 3)


def strap(mesh, shape, y, warp):
    """One rotten strap still over the boot, parted near the far side, its loose end slid down."""
    section = _Section(Loft(shape), y)
    path = [warp(Vector((x, y, z))) for x, z, _ in section.across()]
    broken = len(path) * 2 // 3
    slack = [Vector((p.x + 0.012, p.y + 0.02 * k, p.z)) for k, p in enumerate(path[broken + 3:])]
    for piece in (path[:broken], slack):
        for a, b in zip(piece, piece[1:]):
            lift_a, lift_b = _outward(a).normalized() * 0.022, _outward(b).normalized() * 0.022
            along = Vector((0.0, 0.014, 0.0))
            mesh.poly([a + lift_a - along, a + lift_a + along, b + lift_b + along, b + lift_b - along],
                      "PerishedRubber", _outward(a + b))


def _weave(size):
    source = read(TEXTURE_ROOT / "hessian_230" / "hessian_230_normal.jpg")[..., :3]
    height, width = source.shape[:2]
    steps = np.arange(size) * ATLAS / WEAVE_METRES / size
    return source[((steps * height).astype(int) % height)[:, None], ((steps * width).astype(int) % width)[None, :]]


def _stains(sheet):
    """Tide marks of water that stood and dried: a browner middle with a darker rim."""
    for cell, seed, level in ((0.55, 211, 0.58), (0.3, 223, 0.63)):
        field = sheet.noise(cell, seed, 4)
        sheet.paint(smooth_step(field, level, level + 0.03) * 0.28, STAIN)
        sheet.paint(np.exp(-((field - level) / 0.01) ** 2) * 0.55, STAIN)


def _pooled(sheet, shape):
    """Dirt and moss where the canvas dips: the scuttle, the foot of the rear screen, the middle of the roof."""
    y = sheet.position[:, 1] + (sheet.noise(0.22, 231) - 0.5) * 0.5
    on_top = smooth_step(sheet.up, 0.45, 0.85)
    scuttle = np.exp(-((y - shape.cowl + 0.02) / 0.09) ** 2)
    rear = np.exp(-((y - shape.screens[-1][1]) / 0.09) ** 2)
    roof = np.exp(-((y - 0.4) / 0.35) ** 2 - (sheet.position[:, 0] / 0.3) ** 2)
    dip = np.maximum(np.maximum(scuttle, rear), roof * 0.7) * on_top
    dip *= smooth_step(sheet.noise(0.3, 235), 0.36, 0.62)
    sheet.paint(dip * 0.7, GRIME)
    sheet.paint(dip * smooth_step(sheet.noise(0.06, 233), 0.46, 0.66) * 0.85, MOSS_FILM)


def _ridges(sheet, shape):
    """Where the canvas is stretched over the car's edges the rain keeps it pale: this draws the car from above."""
    x, y, z = sheet.position[:, 0], sheet.position[:, 1], sheet.position[:, 2]
    worn = 0.4 + 0.6 * sheet.noise(0.12, 241)
    roof_front, roof_back = shape.screens[0][1], shape.screens[-1][0]
    along_roof = smooth_step(y, shape.cowl, roof_front) * (1.0 - smooth_step(y, roof_back, shape.screens[-1][1]))
    rails = np.exp(-((np.abs(x) - 0.63) / 0.045) ** 2) * smooth_step(z, 1.0, 1.15) * along_roof
    wings = np.exp(-((np.abs(x) - 0.73) / 0.05) ** 2) * smooth_step(z, 0.78, 0.9) * (1.0 - along_roof)
    headers = sum(np.exp(-((y - at_y) / 0.045) ** 2) for at_y in (roof_front, roof_back))
    headers *= smooth_step(z, 1.2, 1.28) * (np.abs(x) < 0.62)
    sheet.paint(np.clip(rails + wings + headers, 0.0, 1.0) * worn * 0.8, CANVAS_WORN)


def _screens(sheet, shape):
    """Damp lies in the sagged screen openings and darkens them."""
    x, y, z = sheet.position[:, 0], sheet.position[:, 1], sheet.position[:, 2]
    inside = (1.0 - smooth_step(np.abs(x), 0.42, 0.58)) * smooth_step(z, 0.88, 0.98)
    for front, back in shape.screens:
        span = smooth_step(y, front - 0.02, front + 0.08) * (1.0 - smooth_step(y, back - 0.08, back + 0.02))
        sheet.paint(span * inside * (0.3 + 0.3 * sheet.noise(0.14, 247)), GRIME)


def paint_canvas(obj, slot, shape):
    albedo = np.full((TEXELS, TEXELS, 3), CANVAS, dtype=np.float32)
    sheet = Sheet(slot, albedo, _weave(TEXELS), np.full((TEXELS, TEXELS), 0.12, np.float32),
                  np.zeros((TEXELS, TEXELS), np.float32))
    sheet.lay_on(obj, 8_000_000)
    sheet.seed = 409
    sheet.mottle(0.3, 201, 0.1)
    sheet.mottle(0.02, 203, 0.07)
    sheet.paint(smooth_step(sheet.noise(0.7, 207, 4), 0.42, 0.66) * 0.55, CANVAS_GREENED)
    _stains(sheet)
    upright = 1.0 - smooth_step(np.abs(sheet.up), 0.35, 0.85)
    runs = smooth_step(sheet.noise(0.05, 219, 4, (1.0, 1.0, 0.08)), 0.5, 0.72)
    sheet.paint(runs * upright * 0.5, GRIME)
    troughs = smooth_step(-_fold(sheet.position[:, 1] + np.where(sheet.position[:, 0] > 0, 0.37, -0.37)), 0.2, 0.95)
    hanging = upright * (1.0 - smooth_step(sheet.position[:, 2], 0.6, 0.9))
    sheet.paint(troughs * hanging * 0.45, GRIME)
    sheet.paint(troughs * hanging * smooth_step(sheet.noise(0.09, 227), 0.45, 0.65) * 0.7, MOSS_FILM)
    _ridges(sheet, shape)
    _pooled(sheet, shape)
    _screens(sheet, shape)
    low = 1.0 - smooth_step(sheet.position[:, 2] + (sheet.noise(0.2, 229) - 0.5) * 0.3, 0.3, 0.62)
    sheet.paint(low * 0.55, GRIME)
    drifts = smooth_step(sheet.noise(0.35, 239, 5), 0.56, 0.68) * smooth_step(sheet.noise(0.03, 243), 0.38, 0.62)
    sheet.paint(drifts * 0.6, MOSS_FILM)
    sheet.paint(sheet.near_edges(0.07) * 0.7, GRIME)
    sheet.save()
    show_sheet(slot)
