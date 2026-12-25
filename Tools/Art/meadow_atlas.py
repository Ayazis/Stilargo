"""Renders the meadow_cards atlas the meadow tiles are dressed with (build_meadow.py, layout in meadow_cells.py).

Every cell is a plant assembled from scans (all CC0, under Tools/Art/Sources) and rendered flat in Cycles: blades
carry the streaks of Foliage001, straw panicles and oat stems are Foliage002 and 003, tufts grass_medium_01, nettle
leaves nettle_plant, dry leaves LeafSet012. Dock leaves and the small pale umbels are modelled.
Writes Assets/_Project/Art/Textures/meadow_cards/meadow_cards_{albedo,normal,mask}.png like the other card atlases.
"""
import math
import random
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

import card_atlas as atlas
import meadow_cells as cells

SOURCES = Path("Tools/Art/Sources").resolve()
SIZE = 2048
SAMPLES = 24
DILATE_STEPS = 32
SMOOTHNESS = 0.18  # dry meadow plants are dull; glossier blades sparkle under the lamps
MEAN_LUMINANCE = 0.175  # linear, of the visible texels; darker grass turned black at blue hour
VISIBLE = 0.5
CAMERA_DISTANCE = 5.0
MARGIN = 0.012  # atlas units left empty round each cell, so mipmaps don't mix neighbours
TOP_VIEW_SHADE = 0.76
FOOT_SHADE = 0.45  # light left at the foot of a plant (ambient occlusion)
LUMINANCE_WEIGHTS = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)

# Linear colours.
OLIVE = (0.155, 0.180, 0.052)
DEEP_OLIVE = (0.100, 0.135, 0.042)
YELLOW_OLIVE = (0.235, 0.225, 0.065)
STRAW = (0.350, 0.275, 0.115)
PALE_STRAW = (0.430, 0.355, 0.170)
BROWN = (0.205, 0.130, 0.058)
DOCK_GREEN = (0.110, 0.155, 0.040)
PALE_FLOWER = (0.350, 0.310, 0.240)

BLADE_COLUMNS = 8  # streak variants side by side in the blade texture
BLADE_SEGMENTS = 8

rng = random.Random(41)


# ---------------------------------------------------------------- source images

def load_pixels(path):
    """0..1 RGBA of an image as stored (no colour transform), bottom row first."""
    image = bpy.data.images.load(str(path))
    pixels = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return pixels.reshape(image.size[1], image.size[0], 4)


def new_image(name, rgba):
    height, width = rgba.shape[:2]
    image = bpy.data.images.new(name, width, height, alpha=True)
    image.pixels.foreach_set(rgba.astype(np.float32).ravel())
    image.pack()
    return image


def islands(mask, shrink, smallest):
    """(u0, v0, u1, v1) of every connected patch of the mask, found on a copy `shrink` times smaller."""
    height, width = (mask.shape[0] // shrink, mask.shape[1] // shrink)
    blocks = mask[:height * shrink, :width * shrink].reshape(height, shrink, width, shrink)
    open_cells = blocks.max(axis=(1, 3)) > VISIBLE
    boxes = []
    for start in zip(*np.nonzero(open_cells)):
        if not open_cells[start]:
            continue
        box = flood(open_cells, start)
        if box[4] >= smallest:
            boxes.append((box[0] / width, box[1] / height, (box[2] + 1) / width, (box[3] + 1) / height))
    return boxes


def flood(open_cells, start):
    """Clears the patch round `start` and returns its (left, bottom, right, top, count)."""
    height, width = open_cells.shape
    stack = [(int(start[0]), int(start[1]))]
    open_cells[start] = False
    left = right = stack[0][1]
    bottom = top = stack[0][0]
    count = 0
    while stack:
        row, column = stack.pop()
        count += 1
        left, right = min(left, column), max(right, column)
        bottom, top = min(bottom, row), max(top, row)
        for r in range(max(0, row - 1), min(height, row + 2)):
            for c in range(max(0, column - 1), min(width, column + 2)):
                if open_cells[r, c]:
                    open_cells[r, c] = False
                    stack.append((r, c))
    return left, bottom, right, top, count


def cut_leaves(alpha_path):
    """The nettle alpha kept only inside an oval round each whole leaf: the atlas's padding smears touch them."""
    alpha = load_pixels(alpha_path)
    height, width = alpha.shape[:2]
    u = (np.arange(width) + 0.5) / width
    v = ((np.arange(height) + 0.5) / height)[:, None]
    inside = np.zeros((height, width), dtype=bool)
    for u0, v0, u1, v1 in NETTLE_LEAVES:
        x = (u - (u0 + u1) / 2) / ((u1 - u0) / 2)
        y = (v - (v0 + v1) / 2) / ((v1 - v0) / 2)
        inside |= np.abs(x) ** 2.4 + np.abs(y) ** 2.4 < 1.0
    alpha[~inside, :3] = 0.0
    return alpha


def blade_streaks():
    """The blades of Foliage001 straightened into columns of grey detail round 1, so blades can take any colour."""
    folder = SOURCES / "Foliage001"
    colour = load_pixels(folder / "Foliage001_2K-JPG_Color.jpg")
    mask = load_pixels(folder / "Foliage001_2K-JPG_Opacity.jpg")[..., 0]
    tall = [b for b in islands(mask, 4, 200) if b[3] - b[1] > 0.6]
    if not tall:
        raise RuntimeError("No blades found in Foliage001")
    columns = [straightened(colour, mask, tall[i % len(tall)]) for i in range(BLADE_COLUMNS)]
    return np.concatenate(columns, axis=1)


def straightened(colour, mask, box, width=64, height=512):
    size_y, size_x = mask.shape
    u0, v0, u1, v1 = box
    left, right = int(u0 * size_x), int(u1 * size_x)
    rows = np.linspace(v0 + 0.08 * (v1 - v0), v1 - 0.12 * (v1 - v0), height)  # ends are ragged
    strip = np.ones((height, width, 4), dtype=np.float32)
    for index, v in enumerate(rows):
        row = int(v * size_y)
        covered = np.nonzero(mask[row, left:right] > VISIBLE)[0]
        if len(covered) == 0:
            continue
        low, high = covered.min() + left, covered.max() + left
        samples = np.linspace(low + 1, max(low + 1, high - 1), width).astype(int)
        strip[index, :, :3] = colour[row, samples, :3]
    detail = strip[..., :3] @ LUMINANCE_WEIGHTS
    detail = np.clip(0.5 + 0.5 * (detail / detail.mean() - 1.0) * 0.8, 0.0, 1.0) * 2.0
    strip[..., :3] = (detail / 2.0)[..., None]
    return strip


# ---------------------------------------------------------------- materials

class Source:
    """One emission material: a colour image, optionally its own alpha map, times the face's tint."""

    def __init__(self, name, colour_image, alpha_image=None, gain=1.0):
        self.size = tuple(colour_image.size)
        self.material = bpy.data.materials.new(name)
        self.material.use_nodes = True
        nodes, links = self.material.node_tree.nodes, self.material.node_tree.links
        nodes.clear()
        colour = texture_node(nodes, colour_image)
        tint = attribute_node(nodes, "tint")
        product = mix_node(nodes, "MULTIPLY", 1.0)
        links.new(colour.outputs["Color"], product.inputs["A"])
        links.new(tint.outputs["Color"], product.inputs["B"])
        scaled = nodes.new("ShaderNodeVectorMath")
        scaled.operation = "SCALE"
        scaled.inputs["Scale"].default_value = gain
        links.new(product.outputs["Result"], scaled.inputs[0])
        result = scaled.outputs["Vector"]
        for pass_name, value in (("NormalPass", tangent_normal(nodes, links)),
                                 ("OcclusionPass", attribute_node(nodes, "shade").outputs["Color"])):
            result = switched(nodes, links, pass_name, result, value)
        emission = nodes.new("ShaderNodeEmission")
        links.new(result, emission.inputs["Color"])
        surface = emission.outputs["Emission"]
        if alpha_image is not None:
            surface = cut_out(nodes, links, surface, alpha_image)
        output = nodes.new("ShaderNodeOutputMaterial")
        links.new(surface, output.inputs["Surface"])


def cut_out(nodes, links, surface, alpha_image):
    """`surface` where the alpha map is white, nothing elsewhere."""
    alpha = texture_node(nodes, alpha_image)
    transparent = nodes.new("ShaderNodeBsdfTransparent")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(alpha.outputs["Color"], mix.inputs["Fac"])
    links.new(transparent.outputs["BSDF"], mix.inputs[1])
    links.new(surface, mix.inputs[2])
    return mix.outputs["Shader"]


def texture_node(nodes, image):
    node = nodes.new("ShaderNodeTexImage")
    node.image = image
    node.extension = "EXTEND"
    return node


def attribute_node(nodes, name):
    node = nodes.new("ShaderNodeAttribute")
    node.attribute_type = "GEOMETRY"
    node.attribute_name = name
    return node


def mix_node(nodes, blend, factor):
    node = nodes.new("ShaderNodeMix")
    node.data_type = "RGBA"
    node.blend_type = blend
    node.inputs["Factor"].default_value = factor
    return node


def switched(nodes, links, pass_name, result, value):
    switch = nodes.new("ShaderNodeValue")
    switch.name = pass_name
    switch.outputs[0].default_value = 0.0
    choose = mix_node(nodes, "MIX", 0.0)
    links.new(switch.outputs[0], choose.inputs["Factor"])
    links.new(result, choose.inputs["A"])
    links.new(value, choose.inputs["B"])
    return choose.outputs["Result"]


def tangent_normal(nodes, links):
    """The normal facing the camera in the card's tangent space: +X right, +Y up the atlas, +Z to the camera."""
    geometry = nodes.new("ShaderNodeNewGeometry")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geometry.outputs["Normal"], split.inputs["Vector"])
    towards = nodes.new("ShaderNodeMath")
    towards.operation = "MULTIPLY"
    towards.inputs[1].default_value = -1.0
    links.new(split.outputs["Y"], towards.inputs[0])
    combined = nodes.new("ShaderNodeCombineXYZ")
    links.new(split.outputs["X"], combined.inputs["X"])
    links.new(split.outputs["Z"], combined.inputs["Y"])
    links.new(towards.outputs["Value"], combined.inputs["Z"])
    encoded = nodes.new("ShaderNodeVectorMath")
    encoded.operation = "MULTIPLY_ADD"
    encoded.inputs[1].default_value = (0.5, 0.5, 0.5)
    encoded.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(combined.outputs["Vector"], encoded.inputs[0])
    return encoded.outputs["Vector"]


class Scans:
    """Every source the cells draw from, with the scanned shapes picked out of them."""

    def __init__(self):
        streaks = new_image("BladeStreaks", blade_streaks())
        streaks.colorspace_settings.name = "Non-Color"  # grey detail round 1, stored halved
        self.blade = Source("Blade", streaks, gain=2.0)
        white = new_image("White", np.ones((4, 4, 4), dtype=np.float32))
        self.plain = Source("Plain", white)
        self.panicle, self.panicles = self._scan("Panicle", "Foliage002", 0.6)
        self.oat, self.oats = self._scan("Oat", "Foliage003", 0.45)
        self.leaf, leaves = self._scan("DryLeaf", "LeafSet012", 0.08)
        self.leaves = [b for b in leaves if b[2] - b[0] > 0.2]
        nettle = SOURCES / "nettle_plant" / "textures"
        self.nettle = Source("Nettle", bpy.data.images.load(str(nettle / "nettle_plant_diff_1k.jpg")),
                             new_image("NettleCut", cut_leaves(nettle / "nettle_plant_alpha_1k.png")))
        grass = SOURCES / "grass_medium_01" / "textures"
        alpha = grass / "grass_medium_01_alpha_2k.png"
        self.tuft_green = self._source("TuftGreen", grass / "grass_medium_01_diff_2k.jpg", alpha)
        self.tuft_dry = self._source("TuftDry", grass / "grass_medium_01_dry_diff_2k.png", alpha)

    @staticmethod
    def _source(name, colour_path, alpha_path):
        alpha = bpy.data.images.load(str(alpha_path))
        alpha.colorspace_settings.name = "Non-Color"
        return Source(name, bpy.data.images.load(str(colour_path)), alpha)

    def _scan(self, name, folder, min_height):
        colour = SOURCES / folder / f"{folder}_2K-JPG_Color.jpg"
        opacity = SOURCES / folder / f"{folder}_2K-JPG_Opacity.jpg"
        boxes = [b for b in islands(load_pixels(opacity)[..., 0], 4, 150) if b[3] - b[1] >= min_height]
        if not boxes:
            raise RuntimeError(f"No shapes found in {folder}")
        return self._source(name, colour, opacity), boxes


# Whole leaves in the nettle atlas, stem down (UV boxes).
NETTLE_LEAVES = ((0.373, 0.160, 0.582, 0.365), (0.344, 0.664, 0.539, 0.840))
# The whole tufts along the foot of the grass_medium_01 atlas (UV boxes).
GRASS_TUFTS = ((0.20, 0.11, 0.47, 0.24), (0.59, 0.14, 0.82, 0.24), (0.03, 0.005, 0.19, 0.12),
               (0.23, 0.005, 0.50, 0.115), (0.57, 0.005, 0.76, 0.125))


# ---------------------------------------------------------------- geometry

class Canvas:
    """Collects the faces of all cells, placed into the atlas plane (x right, z up, -y towards the camera).

    A cell is drawn in metres: from the side as x right and z up from the foot, from above as x right and y up.
    """

    def __init__(self, scans):
        self.scans = scans
        self.verts, self.faces, self.uvs, self.tints, self.shades, self.sources = [], [], [], [], [], []
        self.cell = None
        self.scale = 1.0
        self.from_above = False

    def open_side(self, cell):
        self.cell, self.from_above = cell, False
        self.scale = cell.width / cell.metres_wide

    def open_top(self, cell):
        self.open_side(cell)
        self.from_above = True

    def place(self, point):
        cell = self.cell
        x = cell.left + cell.width / 2 + point.x * self.scale
        if self.from_above:
            return Vector((x, -point.z * self.scale, cell.bottom + cell.height / 2 + point.y * self.scale))
        return Vector((x, point.y * self.scale, cell.bottom + MARGIN + point.z * self.scale))

    def fits(self, points):
        cell = self.cell
        for point in points:
            placed = self.place(point)
            if not (cell.left + MARGIN <= placed.x <= cell.left + cell.width - MARGIN):
                return False
            if not (cell.bottom + MARGIN * 0.5 <= placed.z <= cell.bottom + cell.height - MARGIN):
                return False
        return True

    def light(self, point):
        """Ambient light left at a point: the foot of a plant, and its underside seen from above, are shaded."""
        height = self.cell.metres_high
        rise = point.z / (0.25 * height if self.from_above else 0.55 * height)
        t = min(1.0, max(0.0, rise))
        return FOOT_SHADE + (1 - FOOT_SHADE) * t * t * (3 - 2 * t)

    def quad(self, corners, uvs, tint, source):
        """A face in cell metres."""
        first = len(self.verts)
        self.verts += [self.place(c) for c in corners]
        self.faces.append(tuple(range(first, first + len(corners))))
        self.uvs += uvs
        self.tints += [tint] * len(corners)
        self.shades += [self.light(c) for c in corners]
        self.sources.append(source)

    def to_object(self):
        mesh = bpy.data.meshes.new("Plants")
        mesh.from_pydata(self.verts, [], self.faces)
        used = list(dict.fromkeys(self.sources))
        for source in used:
            mesh.materials.append(source.material)
        mesh.polygons.foreach_set("material_index", [used.index(s) for s in self.sources])
        uv = mesh.uv_layers.new(name="UVMap")
        uv.data.foreach_set("uv", [value for pair in self.uvs for value in pair])
        for name, values in (("tint", self.tints), ("shade", [(s, s, s) for s in self.shades])):
            attribute = mesh.attributes.new(name, "FLOAT_COLOR", "CORNER")
            attribute.data.foreach_set("color", [v for rgb in values for v in (*rgb, 1.0)])
        obj = bpy.data.objects.new("Plants", mesh)
        bpy.context.collection.objects.link(obj)
        return used


def vary(colour, amount=0.18):
    value = 1 + rng.uniform(-amount, amount)
    warmth = 1 + rng.uniform(-amount, amount) * 0.4
    return (colour[0] * value * warmth, colour[1] * value, colour[2] * value)


def arc_points(root, heading, lean, bend, length, segments=BLADE_SEGMENTS):
    """A curve rising from `root`, tilted `lean` from vertical towards `heading`, bending `bend` further over."""
    out = Vector((math.cos(heading), math.sin(heading), 0.0))
    points = [root.copy()]
    for k in range(segments):
        angle = lean + bend * ((k + 0.5) / segments) ** 1.6
        points.append(points[-1] + (Vector((0, 0, 1)) * math.cos(angle) + out * math.sin(angle)) * length / segments)
    return points


def ribbon(canvas, points, width, tint, column):
    """A tapering blade along the points, turned flat towards the camera with a little twist."""
    view = Vector((0, 0, 1)) if canvas.from_above else Vector((0, -1, 0))
    twist = rng.uniform(-0.7, 0.7)
    u0, u1 = column / BLADE_COLUMNS + 0.004, (column + 1) / BLADE_COLUMNS - 0.004
    edges, count = [], len(points) - 1
    for k, point in enumerate(points):
        tangent = (points[min(k + 1, count)] - points[max(k - 1, 0)]).normalized()
        side = tangent.cross(view)
        if side.length < 1e-4:
            side = tangent.orthogonal()
        side = Matrix.Rotation(twist * k / count, 3, tangent) @ side.normalized()
        half = width / 2 * (1 - (k / count) ** 2.2 * 0.9)
        edges.append((point - side * half, point + side * half))
    for k in range(count):
        corners = [edges[k][0], edges[k][1], edges[k + 1][1], edges[k + 1][0]]
        uvs = [(u0, k / count), (u1, k / count), (u1, (k + 1) / count), (u0, (k + 1) / count)]
        canvas.quad(corners, uvs, tint, canvas.scans.blade)


def grow_blade(canvas, spec):
    """One blade that stays inside its cell; `spec` draws (root, heading, lean, bend, length, width, colour)."""
    for _ in range(12):
        root, heading, lean, bend, length, width, colour = spec()
        points = arc_points(root, heading, lean, bend, length)
        if canvas.fits(points):
            ribbon(canvas, points, width, vary(colour), rng.randrange(BLADE_COLUMNS))
            return points
    return None


@dataclass
class Sprite:
    """A scanned shape (UV box, stem at its foot) stood at `foot` along `up`, `length` long, bowing by `sway`."""
    source: Source
    box: tuple
    foot: Vector
    up: Vector
    length: float
    tint: tuple
    sway: float = 0.0
    rows: int = 5


def place_sprite(canvas, sprite):
    """Adds the shape if it stays inside the cell; says whether it did."""
    u0, v0, u1, v1 = sprite.box
    size, rows, length = sprite.source.size, sprite.rows, sprite.length
    width = length * (u1 - u0) * size[0] / ((v1 - v0) * size[1])
    up = sprite.up.normalized()
    view = Vector((0, 0, 1)) if canvas.from_above else Vector((0, -1, 0))
    side = up.cross(view).normalized()
    line = [sprite.foot + up * length * k / rows + side * sprite.sway * length * (k / rows) ** 2
            for k in range(rows + 1)]
    edges = [(p - side * width / 2, p + side * width / 2) for p in line]
    if not canvas.fits([p for edge in edges for p in edge]):
        return False
    for k in range(rows):
        low, high = v0 + (v1 - v0) * k / rows, v0 + (v1 - v0) * (k + 1) / rows
        corners = [edges[k][0], edges[k][1], edges[k + 1][1], edges[k + 1][0]]
        canvas.quad(corners, [(u0, low), (u1, low), (u1, high), (u0, high)], sprite.tint, sprite.source)
    return True


def try_sprite(canvas, attempts, draw):
    """`draw` returns a Sprite; tries until one fits the cell."""
    for _ in range(attempts):
        if place_sprite(canvas, draw()):
            return


# ---------------------------------------------------------------- side-view plants

def side_root(spread):
    return Vector((rng.gauss(0, spread), rng.uniform(-0.05, 0.05), 0.0))


def side_blades(canvas, count, palette, lengths, widths, lean=0.55, spread=0.05):
    for _ in range(count):
        colour = rng.choice(palette)
        grow_blade(canvas, lambda: (side_root(spread), 0.0 if rng.random() < 0.5 else math.pi,
                                    rng.uniform(0.0, lean), rng.uniform(0.1, 1.5),
                                    rng.uniform(*lengths), rng.uniform(*widths), colour))


def side_up(lean):
    angle = rng.uniform(-lean, lean)
    return Vector((math.sin(angle), 0.0, math.cos(angle)))


def seed_stems(canvas, count, source, boxes, lengths, tint):
    for _ in range(count):
        try_sprite(canvas, 12, lambda: Sprite(source, rng.choice(boxes), side_root(0.07), side_up(0.38),
                                              rng.uniform(*lengths), vary(tint, 0.15), rng.uniform(-0.16, 0.16)))


def tufts(canvas, source, count, height, tint):
    for k in range(count):
        offset = (k - (count - 1) / 2) * canvas.cell.metres_wide * 0.18
        try_sprite(canvas, 12, lambda: Sprite(
            source, rng.choice(GRASS_TUFTS),
            Vector((offset + rng.uniform(-0.03, 0.03), rng.uniform(-0.06, 0.06), 0.0)), Vector((0, 0, 1)),
            height * rng.uniform(0.7, 1.0), vary(tint, 0.12)))


def green_tussock(canvas):
    canvas.open_side(cells.GREEN)
    tufts(canvas, canvas.scans.tuft_green, 3, 0.26, (1.5, 1.45, 1.2))
    side_blades(canvas, 120, (OLIVE, OLIVE, DEEP_OLIVE, YELLOW_OLIVE), (0.25, 0.74), (0.007, 0.014), 0.6, 0.055)
    side_blades(canvas, 14, (STRAW, BROWN), (0.25, 0.6), (0.004, 0.008), 0.8, 0.07)
    seed_stems(canvas, 3, canvas.scans.oat, canvas.scans.oats, (0.45, 0.66), (0.9, 0.95, 0.75))


def straw_tussock(canvas):
    canvas.open_side(cells.STRAW)
    tufts(canvas, canvas.scans.tuft_dry, 3, 0.24, (1.05, 1.1, 1.0))
    side_blades(canvas, 90, (STRAW, STRAW, PALE_STRAW, YELLOW_OLIVE), (0.25, 0.72), (0.006, 0.012), 0.65, 0.055)
    side_blades(canvas, 30, (OLIVE, BROWN), (0.18, 0.45), (0.007, 0.012), 0.7)
    seed_stems(canvas, 7, canvas.scans.panicle, canvas.scans.panicles, (0.45, 0.73), (1.12, 1.0, 0.8))


def seed_heads(canvas):
    canvas.open_side(cells.HEADS)
    seed_stems(canvas, 11, canvas.scans.panicle, canvas.scans.panicles, (0.5, 0.73), (1.15, 1.02, 0.8))
    seed_stems(canvas, 5, canvas.scans.oat, canvas.scans.oats, (0.45, 0.68), (1.25, 1.1, 0.78))
    side_blades(canvas, 34, (OLIVE, YELLOW_OLIVE, STRAW), (0.15, 0.42), (0.006, 0.011), 0.6)


def short_tussock(canvas, cell, palette, tuft):
    canvas.open_side(cell)
    tufts(canvas, tuft, 3, 0.2, (1.15, 1.18, 1.0))
    side_blades(canvas, 110, palette, (0.08, 0.36), (0.006, 0.012), 1.15, 0.05)


def dock_leaf(canvas, root, heading_x, length, width, colour):
    """A long oval leaf with a wavy edge and a pale midrib, rising from the root and hanging at its tip."""
    lean = rng.uniform(0.15, 0.8)
    points = arc_points(root, 0.0 if heading_x > 0 else math.pi, lean, rng.uniform(0.3, 1.0), length, 9)
    if not canvas.fits(points):
        return False
    count = len(points) - 1
    edges = []
    for k, point in enumerate(points):
        t = k / count
        tangent = (points[min(k + 1, count)] - points[max(k - 1, 0)]).normalized()
        side = tangent.cross(Vector((0, -1, 0))).normalized()
        half = 0.004 + width / 2 * math.sin(math.pi * min(1.0, max(0.0, (t - 0.18) / 0.82))) ** 0.7
        wave = 1 + 0.12 * math.sin(t * 23 + root.x * 90)
        edges.append((point - side * half * wave, point, point + side * half * wave))
    midrib = tuple(c * 1.6 for c in colour)
    for k in range(count):
        low, high = k / count, (k + 1) / count
        for a, b in ((0, 1), (1, 2)):
            corners = [edges[k][a], edges[k][b], edges[k + 1][b], edges[k + 1][a]]
            canvas.quad(corners, [(0.0, low), (0.1, low), (0.1, high), (0.0, high)], vary(colour, 0.08),
                        canvas.scans.blade)
        ridge = [edges[k][1], edges[k][1] + Vector((0.004, -0.002, 0)), edges[k + 1][1] + Vector((0.003, -0.002, 0)),
                 edges[k + 1][1]]
        canvas.quad(ridge, [(0.2, low)] * 4, midrib, canvas.scans.blade)
        if 1 < k < count - 1:
            for edge in (0, 2):
                tip = edges[k + 1][1].lerp(edges[k + 1][edge], 0.85) + Vector((0, -0.002, 0))
                vein = [edges[k][1] + Vector((0, -0.002, 0)), tip, tip + Vector((0, 0, 0.0022))]
                canvas.quad(vein, [(0.2, low)] * 3, midrib, canvas.scans.blade)
    return True


def dock_plant(canvas):
    canvas.open_side(cells.DOCK)
    for k in range(15):
        side = 1 if k % 2 else -1
        for _ in range(8):
            colour = rng.choice((DOCK_GREEN, DOCK_GREEN, DEEP_OLIVE, OLIVE, YELLOW_OLIVE))
            if dock_leaf(canvas, side_root(0.02), side, rng.uniform(0.13, 0.28), rng.uniform(0.035, 0.07), colour):
                break
    side_blades(canvas, 16, (OLIVE, STRAW), (0.08, 0.22), (0.005, 0.009), 1.0)


def nettle_sprigs(canvas):
    canvas.open_side(cells.NETTLE)
    for stem in range(3):
        root = Vector(((stem - 1) * 0.055, 0.02 * stem, 0.0))
        height = rng.uniform(0.2, 0.26)
        points = arc_points(root, 0.0 if stem > 0 else math.pi, 0.12, 0.2, height)
        ribbon(canvas, points, 0.006, DEEP_OLIVE, 0)
        for k, point in enumerate(points[2:], 2):
            for side in (-1, 1):
                up = Vector((side * 1.0, 0.0, rng.uniform(-0.15, 0.7)))
                length = 0.095 * (1 - 0.45 * k / len(points)) * rng.uniform(0.8, 1.15)
                place_sprite(canvas, Sprite(canvas.scans.nettle, rng.choice(NETTLE_LEAVES),
                                            point + Vector((0, -0.004 * k, 0)), up, length,
                                            vary((1.3, 1.35, 1.0), 0.15), rows=2))
    side_blades(canvas, 14, (OLIVE, YELLOW_OLIVE), (0.07, 0.2), (0.005, 0.009), 1.0)


def floret(canvas, centre, radius):
    corners = [centre + Vector((math.cos(a) * radius, 0, math.sin(a) * radius * 0.8))
               for a in (k * math.tau / 6 for k in range(6))]
    canvas.quad(corners, [(0.5, 0.5)] * 6, vary(PALE_FLOWER, 0.15), canvas.scans.plain)


def umbels(canvas):
    """Thin stems ending in loose flat heads of tiny cream florets, among leaves; the only pale spots in a meadow."""
    canvas.open_side(cells.FLOWERS)
    side_blades(canvas, 55, (OLIVE, DEEP_OLIVE, YELLOW_OLIVE), (0.08, 0.24), (0.005, 0.01), 0.9)
    for _ in range(5):
        points = grow_blade(canvas, lambda: (side_root(0.04), rng.choice((0.0, math.pi)), rng.uniform(0.05, 0.5),
                                             0.1, rng.uniform(0.17, 0.27), 0.0045, YELLOW_OLIVE))
        if points is None:
            continue
        head = points[-1]
        for _ in range(22):
            offset = Vector((rng.gauss(0, 0.014), -0.003, rng.gauss(0, 0.004)))
            if canvas.fits([head + offset * 1.3]):
                floret(canvas, head + offset, rng.uniform(0.0025, 0.0042))


# ---------------------------------------------------------------- top-view plants

# Where the small clumps of a top view stand (metres from the cell's centre), and how many blades the wind combed.
TOP_CLUMPS = tuple(Vector((x, y, 0.0)) for x, y in ((0.0, 0.01), (-0.14, 0.11), (0.12, 0.14), (0.13, -0.11),
                                                     (-0.11, -0.14)))
WINDBLOWN_SHARE = 0.4

def radial_blade(canvas, centre, palette, lengths, widths):
    """A blade falling outwards from near `centre`, or along the way the wind has combed the clump (+x)."""
    colour = rng.choice(palette)

    def spec():
        heading = rng.gauss(0, 0.5) if rng.random() < WINDBLOWN_SHARE else rng.uniform(0, math.tau)
        root = centre + Vector((rng.gauss(0, 0.05), rng.gauss(0, 0.05), rng.uniform(0.0, 0.08)))
        return (root, heading, rng.uniform(0.7, 1.5), rng.uniform(0.0, 0.6), rng.uniform(*lengths),
                rng.uniform(*widths), colour)

    grow_blade(canvas, spec)


def shaded(colour):
    """A clump seen from above shows the self-shadowed depths a flat card cannot cast."""
    return tuple(c * TOP_VIEW_SHADE for c in colour)


def top_tussock(canvas, cell, palette, scan, boxes, tint):
    """Growth seen from above: a few uneven clumps run into each other, with heads lying over them. One round
    clump reads as a dot from far off."""
    canvas.open_top(cell)
    palette = [shaded(colour) for colour in palette]
    tint = shaded(tint)
    for index in range(300):
        radial_blade(canvas, TOP_CLUMPS[index % len(TOP_CLUMPS)], palette, (0.08, 0.22), (0.008, 0.015))
    for _ in range(14):
        def draw():
            heading = rng.uniform(0, math.tau)
            foot = Vector((rng.gauss(0, 0.06), rng.gauss(0, 0.06), 0.16))
            up = Vector((math.cos(heading), math.sin(heading), 0.0))
            return Sprite(scan, rng.choice(boxes), foot, up, rng.uniform(0.18, 0.3), vary(tint, 0.15))
        try_sprite(canvas, 8, draw)


def litter(canvas):
    """Trampled ground cover: straw lying crosswise with dry leaves caught in it."""
    canvas.open_top(cells.LITTER)
    for _ in range(300):
        colour = rng.choice((STRAW, OLIVE, BROWN, YELLOW_OLIVE, OLIVE))
        grow_blade(canvas, lambda: (Vector((rng.gauss(0, 0.14), rng.gauss(0, 0.14), rng.uniform(0.0, 0.04))),
                                    rng.uniform(0, math.tau), math.pi / 2, rng.uniform(-0.15, 0.15),
                                    rng.uniform(0.09, 0.24), rng.uniform(0.007, 0.012), colour))
    for _ in range(6):
        def draw():
            heading = rng.uniform(0, math.tau)
            foot = Vector((rng.gauss(0, 0.13), rng.gauss(0, 0.13), rng.uniform(0.02, 0.06)))
            up = Vector((math.cos(heading), math.sin(heading), 0.0))
            return Sprite(canvas.scans.leaf, rng.choice(canvas.scans.leaves), foot, up, rng.uniform(0.04, 0.065),
                          vary((0.5, 0.55, 0.55), 0.2))
        try_sprite(canvas, 8, draw)
    for index in range(200):
        radial_blade(canvas, TOP_CLUMPS[index % len(TOP_CLUMPS)], (OLIVE, DEEP_OLIVE, YELLOW_OLIVE), (0.05, 0.14),
                     (0.006, 0.01))


def grow_cells(canvas):
    scans = canvas.scans
    green_tussock(canvas)
    straw_tussock(canvas)
    seed_heads(canvas)
    short_tussock(canvas, cells.SHORT_GREEN, (OLIVE, OLIVE, DEEP_OLIVE, YELLOW_OLIVE, STRAW), scans.tuft_green)
    short_tussock(canvas, cells.SHORT_STRAW, (STRAW, STRAW, YELLOW_OLIVE, BROWN, OLIVE), scans.tuft_dry)
    top_tussock(canvas, cells.TOP_GREEN, (OLIVE, OLIVE, DEEP_OLIVE, YELLOW_OLIVE, STRAW), scans.oat, scans.oats,
                (1.1, 1.1, 0.85))
    top_tussock(canvas, cells.TOP_STRAW, (STRAW, STRAW, PALE_STRAW, YELLOW_OLIVE, OLIVE), scans.panicle,
                scans.panicles, (1.35, 1.2, 0.95))
    dock_plant(canvas)
    nettle_sprigs(canvas)
    umbels(canvas)
    litter(canvas)


# ---------------------------------------------------------------- rendering

def setup_scene():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = False
    scene.cycles.transparent_max_bounces = 128
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    camera_data = bpy.data.cameras.new("Side")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = cells.ATLAS_UNITS
    camera = bpy.data.objects.new("Side", camera_data)
    camera.location = (cells.ATLAS_UNITS / 2, -CAMERA_DISTANCE, cells.ATLAS_UNITS / 2)
    camera.rotation_euler = (math.pi / 2, 0.0, 0.0)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera


def render_pass(sources, pass_name, folder):
    for source in sources:
        for name in ("NormalPass", "OcclusionPass"):
            source.material.node_tree.nodes[name].outputs[0].default_value = 1.0 if name == pass_name else 0.0
    path = folder / f"{pass_name}.exr"
    atlas.render(path)
    return atlas.read_exr(path)


def with_target_luminance(render):
    """Scales the colour so that the visible texels' mean linear luminance is MEAN_LUMINANCE."""
    visible = render[..., 3] > VISIBLE
    colour = atlas.unpremultiply(render, 0.0)
    mean = float((colour[visible] @ LUMINANCE_WEIGHTS).mean())
    scaled = render.copy()
    scaled[..., :3] *= MEAN_LUMINANCE / mean
    print(f"Atlas luminance before gain {mean:.3f}, coverage {visible.mean():.2f}")
    return scaled


def render_atlas():
    """Builds and renders the atlas into its texture folder; returns that folder."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rng.seed(41)
    setup_scene()
    canvas = Canvas(Scans())
    grow_cells(canvas)
    sources = canvas.to_object()
    output = atlas.output_folder(cells.NAME)
    output.mkdir(parents=True, exist_ok=True)
    temp = atlas.scratch_folder(cells.NAME)
    albedo = with_target_luminance(render_pass(sources, "AlbedoPass", temp))
    atlas.save_albedo(albedo, output / f"{cells.NAME}_albedo.png", DILATE_STEPS)
    atlas.save_normal(render_pass(sources, "NormalPass", temp), output / f"{cells.NAME}_normal.png")
    occlusion = atlas.unpremultiply(render_pass(sources, "OcclusionPass", temp), 1.0)[..., 0]
    atlas.save_mask(occlusion, SMOOTHNESS, output / f"{cells.NAME}_mask.png")
    print(f"Meadow cards written to {output}")
    return output
