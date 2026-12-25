"""Renders the leaf-card atlases the canal-town trees are dressed with (build_trees.py).

`leaf_cards`, the default, dresses every tree but the plane:

Real scanned leaves (Poly Haven island_tree_02, CC0, under Tools/Art/Sources) are laid along twigs and rendered top-down,
so a single card carries a whole sprig of leaves with a broken outline. The atlas is 2 x 2 cells:
    (0, 0) sprig A, (1, 0) sprig B: a twig with leaves on both sides, stem at the bottom centre of the cell;
    (0, 1) cluster: leaves radiating from the centre, for filling a crown;
    (1, 1) pine tuft: needles round a twig, stem at the bottom centre.
Writes Assets/_Project/Art/Textures/leaf_cards/leaf_cards_{albedo,normal,mask}.png (albedo alpha = coverage; normal in
tangent space, +Y towards the tip).

`plane_leaf_cards` (-- --atlas plane_leaf_cards) is made of scanned lobed leaves (ambientCG LeafSet010, 021 and 027,
CC0) in tired late-summer green with a few yellowed ones: four twigs whose leaves stand apart, for the near cards, and
two whole boughs with small leaves and holes, for the far cards (layout: card_atlas.PLANE_LEAF_GRID).

Run headless from the repo root (--output renders a trial set elsewhere):
    blender --background --factory-startup --python Tools/Art/make_leaf_cards.py -- [--atlas <name>] [--output <folder>]
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402

SOURCE = Path("Tools/Art/Sources/island_tree_02").resolve()
LEAF_COLOUR = SOURCE / "island_tree_02_leaves_diff_2k.png"
LEAF_ALPHA = SOURCE / "island_tree_02_leaves_alpha_2k.png"
SIZE = 2048
SAMPLES = 24
DILATE_STEPS = 24
LEAF_SMOOTHNESS = 0.38

# Leaf islands in the scan, (u0, v0, u1, v1) with the tip at the top; found from the alpha map.
LEAVES = [
    (0.016, 0.598, 0.145, 0.980), (0.164, 0.609, 0.336, 0.980), (0.695, 0.586, 0.816, 0.977),
    (0.359, 0.641, 0.480, 0.965), (0.516, 0.637, 0.648, 0.949), (0.219, 0.000, 0.355, 0.422),
    (0.422, 0.000, 0.562, 0.387), (0.016, 0.023, 0.180, 0.371),
]
TWIG_COLOUR = (0.16, 0.11, 0.07)

rng = random.Random(11)


def leaf_material(colour_path, alpha_path, adjust=None, normal_path=None):
    """Emission of a scanned leaf, cut out by its alpha.

    `adjust` is (hue, saturation, value) as Blender's Hue/Saturation node takes them. With a `normal_path` the normal
    pass shows the scan's veins instead of the bare geometry.
    """
    material = bpy.data.materials.new("Leaf")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    uv = nodes.new("ShaderNodeUVMap")
    colour = nodes.new("ShaderNodeTexImage")
    colour.image = bpy.data.images.load(str(colour_path))
    alpha = nodes.new("ShaderNodeTexImage")
    alpha.image = bpy.data.images.load(str(alpha_path))
    alpha.image.colorspace_settings.name = "Non-Color"
    for texture in (colour, alpha):
        links.new(uv.outputs["UV"], texture.inputs["Vector"])
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_type = "OBJECT"
    tint.attribute_name = "tint"
    multiply = nodes.new("ShaderNodeMix")
    multiply.data_type = "RGBA"
    multiply.blend_type = "MULTIPLY"
    multiply.inputs["Factor"].default_value = 1.0
    links.new(colour_output(nodes, links, colour, adjust), multiply.inputs["A"])
    links.new(tint.outputs["Color"], multiply.inputs["B"])
    pass_switch = nodes.new("ShaderNodeValue")
    pass_switch.name = "NormalPass"
    pass_switch.outputs[0].default_value = 0.0
    normal_colour = normal_as_colour(nodes, links, scanned_normal(nodes, links, uv, normal_path))
    choose = nodes.new("ShaderNodeMix")
    choose.data_type = "RGBA"
    links.new(pass_switch.outputs[0], choose.inputs["Factor"])
    links.new(multiply.outputs["Result"], choose.inputs["A"])
    links.new(normal_colour, choose.inputs["B"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(choose.outputs["Result"], emission.inputs["Color"])
    transparent = nodes.new("ShaderNodeBsdfTransparent")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(alpha.outputs["Color"], mix.inputs["Fac"])
    links.new(transparent.outputs["BSDF"], mix.inputs[1])
    links.new(emission.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], output.inputs["Surface"])
    return material


def flat_material(name, colour):
    """Opaque emission for twigs and needles, with the same normal-pass switch as the leaves."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_type = "OBJECT"
    tint.attribute_name = "tint"
    base = nodes.new("ShaderNodeMix")
    base.data_type = "RGBA"
    base.blend_type = "MULTIPLY"
    base.inputs["Factor"].default_value = 1.0
    base.inputs["A"].default_value = (*colour, 1.0)
    links.new(tint.outputs["Color"], base.inputs["B"])
    pass_switch = nodes.new("ShaderNodeValue")
    pass_switch.name = "NormalPass"
    choose = nodes.new("ShaderNodeMix")
    choose.data_type = "RGBA"
    links.new(pass_switch.outputs[0], choose.inputs["Factor"])
    links.new(base.outputs["Result"], choose.inputs["A"])
    links.new(normal_as_colour(nodes, links), choose.inputs["B"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(choose.outputs["Result"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def colour_output(nodes, links, texture, adjust):
    if adjust is None:
        return texture.outputs["Color"]
    node = nodes.new("ShaderNodeHueSaturation")
    for socket, value in zip(("Hue", "Saturation", "Value"), adjust):
        node.inputs[socket].default_value = value
    links.new(texture.outputs["Color"], node.inputs["Color"])
    return node.outputs["Color"]


def scanned_normal(nodes, links, uv, normal_path):
    """The leaf's normal with the scan's normal map applied, or None without a map."""
    if normal_path is None:
        return None
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(str(normal_path))
    texture.image.colorspace_settings.name = "Non-Color"
    links.new(uv.outputs["UV"], texture.inputs["Vector"])
    node = nodes.new("ShaderNodeNormalMap")
    node.uv_map = "UVMap"
    node.inputs["Strength"].default_value = VEIN_NORMAL_STRENGTH
    links.new(texture.outputs["Color"], node.inputs["Color"])
    return node.outputs["Normal"]


def normal_as_colour(nodes, links, normal=None):
    """World normal mapped to 0..1; seen from straight above this is the card's tangent-space normal."""
    if normal is None:
        normal = nodes.new("ShaderNodeNewGeometry").outputs["Normal"]
    scale = nodes.new("ShaderNodeVectorMath")
    scale.operation = "MULTIPLY_ADD"
    scale.inputs[1].default_value = (0.5, 0.5, 0.5)
    scale.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(normal, scale.inputs[0])
    return scale.outputs["Vector"]


def set_normal_pass(enabled):
    for material in bpy.data.materials:
        node = material.node_tree.nodes.get("NormalPass")
        if node is not None:
            node.outputs[0].default_value = 1.0 if enabled else 0.0


def add_object(name, verts, faces, uvs, material, tint):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    if uvs is not None:
        layer = mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    obj["tint"] = tint
    bpy.context.collection.objects.link(obj)
    return obj


def leaf(material, base, direction, length, lift, fold=0.2):
    """One scanned leaf from `base` along `direction` (cell units), folded along its midrib, its tip `lift` higher."""
    island = rng.choice(LEAVES)
    shade = rng.uniform(0.8, 1.08)
    tint = (shade * rng.uniform(0.94, 1.04), shade, shade * rng.uniform(0.85, 1.0), 1.0)
    return folded_leaf(material, island, base, direction, length, lift, tint, fold=fold)


def folded_leaf(material, island, base, direction, length, lift, tint, fold=0.2, midrib=0.5, scan_aspect=1.0):
    """The scan's (u0, v0, u1, v1) `island` from its stem at `base`; `midrib` is where the stem is across it, 0..1.

    `scan_aspect` is the scan's width over its height.
    """
    u0, v0, u1, v1 = island
    width = length * (u1 - u0) * scan_aspect / (v1 - v0)
    axis = Vector((*direction, 0)).normalized()
    side = Vector((-axis.y, axis.x, 0))
    up = Vector((0, 0, 1))
    b = Vector((*base, 0))
    tip = b + axis * length + up * lift
    edge_drop = up * (-fold * width)
    left = side * width * midrib
    right = side * width * (1 - midrib)
    # The whole scanned rectangle, folded down from the midrib, so the leaf keeps its own outline.
    verts = [b + left + edge_drop, b, b - right + edge_drop, tip + left + edge_drop, tip, tip - right + edge_drop]
    um = u0 + (u1 - u0) * midrib
    uvs = [(u0, v0), (um, v0), (u1, v0), (u0, v1), (um, v1), (u1, v1)]
    faces = [(0, 1, 4, 3), (1, 2, 5, 4)]
    obj = add_object("Leaf", [tuple(v) for v in verts], faces, uvs, material, tint)
    for polygon in obj.data.polygons:
        if polygon.normal.z < 0:
            polygon.flip()
    return obj


def ribbon(material, points, width, tint=(1, 1, 1, 1)):
    """A flat strip along `points` facing up, for twigs and needles."""
    verts, faces = [], []
    for k, (x, y, z) in enumerate(points):
        nxt = points[min(k + 1, len(points) - 1)]
        prv = points[max(k - 1, 0)]
        d = Vector((nxt[0] - prv[0], nxt[1] - prv[1], 0)).normalized()
        side = Vector((-d.y, d.x, 0)) * width * (1 - 0.7 * k / max(1, len(points) - 1)) / 2
        verts += [(x - side.x, y - side.y, z), (x + side.x, y + side.y, z)]
        if k:
            faces.append((2 * k - 2, 2 * k - 1, 2 * k + 1, 2 * k))
    obj = add_object("Twig", verts, faces, None, material, tint)
    for polygon in obj.data.polygons:
        if polygon.normal.z < 0:
            polygon.flip()
    return obj


def curve(start, direction, length, bend, steps=8, z0=0.0, z1=0.0):
    points, d = [], Vector(direction).normalized()
    p = Vector(start)
    for k in range(steps + 1):
        t = k / steps
        points.append((p.x, p.y, z0 + (z1 - z0) * t))
        d = (d + Vector((-d.y, d.x)) * bend / steps).normalized()
        p = p + d * length / steps
    return points


def sprig(origin, leaf_mat, twig_mat, density, droop):
    """A twig rising through the cell with leaves alternating on both sides, larger towards the base."""
    ox, oy = origin
    stem = curve((ox + 0.5, oy + 0.04), (rng.uniform(-0.08, 0.08), 1.0), 0.86, rng.uniform(-0.35, 0.35), z0=0.0, z1=0.02)
    ribbon(twig_mat, stem, 0.018)
    count = density
    for k in range(count):
        t = 0.12 + 0.86 * k / count
        index = min(len(stem) - 2, int(t * (len(stem) - 1)))
        a, b = Vector(stem[index][:2]), Vector(stem[index + 1][:2])
        along = (b - a).normalized()
        side = 1 if k % 2 else -1
        angle = math.radians(rng.uniform(35, 65)) * side
        direction = Vector((along.x * math.cos(angle) - along.y * math.sin(angle), along.x * math.sin(angle) + along.y * math.cos(angle)))
        length = rng.uniform(0.2, 0.28) * (1.15 - 0.45 * t)
        base = a + (b - a) * rng.random()
        leaf(leaf_mat, (base.x, base.y), direction, length, lift=0.02 + 0.03 * t - droop * length)
    tip = Vector(stem[-1][:2])
    leaf(leaf_mat, (tip.x, tip.y - 0.03), (stem[-1][0] - stem[-3][0], stem[-1][1] - stem[-3][1]), 0.16, lift=0.06)


def cluster(origin, leaf_mat):
    """Leaves radiating from the cell centre in two layers, for dense crown fill."""
    cx, cy = origin[0] + 0.5, origin[1] + 0.5
    for layer, (count, length, lift) in enumerate(((11, 0.36, 0.0), (8, 0.27, 0.06))):
        for k in range(count):
            a = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / count + layer * 0.4
            direction = (math.cos(a), math.sin(a))
            start = (cx + direction[0] * 0.03, cy + direction[1] * 0.03)
            leaf(leaf_mat, start, direction, length * rng.uniform(0.85, 1.1), lift=lift + 0.02)


def pine_tuft(origin, twig_mat, needle_mat):
    """A bottlebrush of needles round a short twig, the way a stone pine's shoots look from above."""
    ox, oy = origin
    stem = curve((ox + 0.5, oy + 0.2), (0, 1), 0.62, rng.uniform(-0.2, 0.2))
    ribbon(twig_mat, stem, 0.03)
    for k in range(190):
        t = rng.uniform(0.0, 1.0)
        index = min(len(stem) - 2, int(t * (len(stem) - 1)))
        base = Vector(stem[index][:2])
        along = (Vector(stem[index + 1][:2]) - base).normalized()
        a = rng.uniform(-math.pi, math.pi)
        spread = Vector((math.cos(a), math.sin(a)))
        direction = (spread * 0.8 + along * 0.8).normalized()
        length = rng.uniform(0.12, 0.18) * (1.0 - 0.35 * t)
        end = base + direction * length
        shade = rng.uniform(0.75, 1.15)
        ribbon(needle_mat, [(base.x, base.y, 0.01), (end.x, end.y, 0.02 + 0.03 * rng.random())], 0.011,
               tint=(shade, shade, shade, 1.0))


# ---------------------------------------------------------------- plane atlas

@dataclass(frozen=True)
class Scan:
    """One ambientCG leaf set and how its colour is brought to late summer."""
    name: str
    adjust: tuple  # (hue, saturation, value)


@dataclass(frozen=True)
class Island:
    """One leaf in a scan: its rectangle, where its stem is across it, and the share of its height that is stalk."""
    rect: tuple
    midrib: float
    stalk: float

    @property
    def blade_share(self):
        """The blade's larger side against the rectangle's height; the scans are square, so u and v compare."""
        u0, v0, u1, v1 = self.rect
        return max(u1 - u0, (v1 - v0) * (1 - self.stalk)) / (v1 - v0)


@dataclass(frozen=True)
class LeafKind:
    scan: Scan
    islands: tuple


GREEN = LeafKind(Scan("LeafSet010", (0.482, 0.8, 0.66)), (
    Island((0.570, 0.545, 0.898, 0.953), 0.53, 0.29), Island((0.068, 0.539, 0.467, 0.951), 0.37, 0.23),
    Island((0.600, 0.031, 0.900, 0.500), 0.36, 0.32), Island((0.076, 0.018, 0.439, 0.496), 0.56, 0.32),
))
# Only the green leaf of the set; its neighbours are orange and red, which would read as autumn.
PALE_GREEN = LeafKind(Scan("LeafSet027", (0.49, 0.8, 0.72)), (Island((0.391, 0.350, 0.611, 0.643), 0.43, 0.32),))
YELLOW = LeafKind(Scan("LeafSet021", (0.5, 0.82, 0.62)), (
    Island((0.004, 0.645, 0.160, 0.986), 0.89, 0.22), Island((0.287, 0.713, 0.406, 0.975), 0.49, 0.02),
    Island((0.516, 0.711, 0.668, 0.961), 0.61, 0.03), Island((0.010, 0.203, 0.168, 0.486), 0.54, 0.09),
    Island((0.500, 0.182, 0.676, 0.467), 0.48, 0.10),
))


@dataclass(frozen=True)
class TwigStyle:
    value: float  # light or dark: multiplies every leaf's colour
    leaves: int
    yellow: int  # how many of the leaves have turned
    pale: int


TWIG_STYLES = (TwigStyle(value=1.22, leaves=12, yellow=0, pale=3), TwigStyle(value=1.0, leaves=13, yellow=1, pale=0),
               TwigStyle(value=0.76, leaves=13, yellow=0, pale=0), TwigStyle(value=1.04, leaves=12, yellow=4, pale=2))
BOUGH_VALUES = (1.1, 0.9)
CELL_SIZE = (1.0, 1.5)  # units of one cell in the render; 3 x 2 of them fill the square atlas
CELL_MARGIN = 0.02
TRANSPARENT_BOUNCES = 64  # a bough stacks more leaves than Cycles' default lets a ray pass, which renders black
VEIN_NORMAL_STRENGTH = 0.6
TWIG_BLADE = 0.46  # blade size on a twig card, cell units, before the twig is fitted into its cell
BOUGH_BLADE = 0.155
BOUGH_SHOOTS = 9
BOUGH_LEAVES_PER_SHOOT = 20
BOUGH_YELLOW_SHARE = 0.06
TWIG_WIDTH = 0.022
STALK_TINT = (0.9, 0.85, 0.7, 1.0)


def scan_material(scan):
    folder = SOURCE.parent / scan.name
    path = lambda kind: folder / f"{scan.name}_2K-JPG_{kind}.jpg"
    return leaf_material(path("Color"), path("Opacity"), adjust=scan.adjust, normal_path=path("NormalGL"))


def turned(vector, degrees):
    angle = math.radians(degrees)
    return Vector((vector.x * math.cos(angle) - vector.y * math.sin(angle),
                   vector.x * math.sin(angle) + vector.y * math.cos(angle)))


def plane_leaf(materials, kind, base, direction, blade, layer, value):
    """One leaf on its stalk; `layer` 0..1 is its height in the sprig: lower leaves sit in the upper ones' shade."""
    island = rng.choice(kind.islands)
    shade = value * (0.72 + 0.36 * layer) * rng.uniform(0.9, 1.08)
    tint = (shade * rng.uniform(0.95, 1.05), shade, shade * rng.uniform(0.85, 1.05), 1.0)
    return folded_leaf(materials[kind.scan.name], island.rect, base, direction, blade / island.blade_share,
                       lift=0.01 + 0.09 * layer, tint=tint, fold=rng.uniform(0.05, 0.3), midrib=island.midrib)


def leaf_kinds(count, yellow, pale):
    kinds = [YELLOW] * yellow + [PALE_GREEN] * pale + [GREEN] * (count - yellow - pale)
    rng.shuffle(kinds)
    return kinds


def along(stem, t):
    """Point and heading at fraction t of a polyline made by `curve`."""
    index = min(len(stem) - 2, int(t * (len(stem) - 1)))
    a, b = Vector(stem[index][:2]), Vector(stem[index + 1][:2])
    return a.lerp(b, t * (len(stem) - 1) - index), (b - a).normalized()


def plane_twig(materials, twig_mat, style):
    """A zigzag twig with leaves standing off it on alternate sides, gaps between them."""
    stem = curve((0.0, 0.0), (rng.uniform(-0.1, 0.1), 1.0), 1.05, rng.uniform(-0.45, 0.45))
    parts = [ribbon(twig_mat, stem, TWIG_WIDTH, STALK_TINT)]
    kinds = leaf_kinds(style.leaves, style.yellow, style.pale)
    for k, kind in enumerate(kinds[:-1]):
        base, heading = along(stem, 0.2 + 0.78 * k / (len(kinds) - 1))
        side = 1 if k % 2 else -1
        direction = turned(heading, side * rng.uniform(35, 75))
        blade = TWIG_BLADE * rng.uniform(0.82, 1.12)
        parts.append(plane_leaf(materials, kind, (base.x, base.y), direction, blade, rng.random(), style.value))
    tip, heading = along(stem, 1.0)
    parts.append(plane_leaf(materials, kinds[-1], (tip.x, tip.y), turned(heading, rng.uniform(-15, 15)),
                            TWIG_BLADE * 0.8, 0.9, style.value))
    return parts


def bough_shoot(materials, twig_mat, start, direction, length, value):
    """A side shoot of a far bough: a small cluster of leaves along its outer part, open towards the bough's middle."""
    stem = curve(start, direction, length, rng.uniform(-0.6, 0.6))
    parts = [ribbon(twig_mat, stem, TWIG_WIDTH * 0.7, STALK_TINT)]
    yellow = sum(rng.random() < BOUGH_YELLOW_SHARE for _ in range(BOUGH_LEAVES_PER_SHOOT))
    for k, kind in enumerate(leaf_kinds(BOUGH_LEAVES_PER_SHOOT, yellow, pale=2)):
        base, heading = along(stem, 0.25 + 0.75 * k / BOUGH_LEAVES_PER_SHOOT)
        spread = turned(heading, (1 if k % 2 else -1) * rng.uniform(25, 110))
        parts.append(plane_leaf(materials, kind, (base.x, base.y), spread, BOUGH_BLADE * rng.uniform(0.8, 1.2),
                                rng.random(), value))
    return parts


def plane_bough(materials, twig_mat, value):
    """A whole bough seen from above: shoots fanning off a leading branch, holes between them."""
    spine = curve((0.0, 0.0), (rng.uniform(-0.1, 0.1), 1.0), 1.0, rng.uniform(-0.25, 0.25))
    parts = [ribbon(twig_mat, spine, TWIG_WIDTH * 1.6, STALK_TINT)]
    for k in range(BOUGH_SHOOTS - 1):
        base, heading = along(spine, 0.12 + 0.78 * (k // 2) / (BOUGH_SHOOTS // 2 - 1) + 0.05 * (k % 2))
        direction = turned(heading, (1 if k % 2 else -1) * rng.uniform(42, 68))
        parts += bough_shoot(materials, twig_mat, (base.x, base.y), direction, rng.uniform(0.4, 0.52), value)
    tip, heading = along(spine, 0.85)
    return parts + bough_shoot(materials, twig_mat, (tip.x, tip.y), heading, 0.35, value)


def fit_into_cell(parts, cell):
    """Scales and places a sprig grown upwards from (0, 0) so it fills the cell, its stem at the middle of the foot."""
    column, row = cell
    points = [vertex.co for part in parts for vertex in part.data.vertices]
    below = -min(p.y for p in points)
    scale = min((CELL_SIZE[0] / 2 - CELL_MARGIN) / max(abs(p.x) for p in points),
                (CELL_SIZE[1] - 2 * CELL_MARGIN) / (max(p.y for p in points) + below))
    for part in parts:
        part.scale = (scale, scale, scale)
        part.location = ((column + 0.5) * CELL_SIZE[0], row * CELL_SIZE[1] + CELL_MARGIN + below * scale, 0.0)
    return scale


def lay_out_plane_atlas():
    materials = {kind.scan.name: scan_material(kind.scan) for kind in (GREEN, PALE_GREEN, YELLOW)}
    twig_mat = flat_material("Twig", TWIG_COLOUR)
    grid = atlas.PLANE_LEAF_GRID
    bpy.context.scene.cycles.transparent_max_bounces = TRANSPARENT_BOUNCES
    for cell, style in zip(grid.twig_cells, TWIG_STYLES):
        scale = fit_into_cell(plane_twig(materials, twig_mat, style), cell)
        print(f"twig {cell}: blade {TWIG_BLADE * scale / CELL_SIZE[1]:.3f} of the card height")
    for cell, value in zip(grid.bough_cells, BOUGH_VALUES):
        scale = fit_into_cell(plane_bough(materials, twig_mat, value), cell)
        print(f"bough {cell}: blade {BOUGH_BLADE * scale / CELL_SIZE[1]:.3f} of the card height")


def lay_out_canal_atlas():
    leaf_mat = leaf_material(LEAF_COLOUR, LEAF_ALPHA)
    twig_mat = flat_material("Twig", TWIG_COLOUR)
    needle_mat = flat_material("Needle", (0.09, 0.17, 0.06))
    sprig((0, 0), leaf_mat, twig_mat, density=22, droop=0.05)
    sprig((1, 0), leaf_mat, twig_mat, density=30, droop=0.1)
    cluster((0, 1), leaf_mat)
    pine_tuft((1, 1), twig_mat, needle_mat)


@dataclass(frozen=True)
class Atlas:
    lay_out: object  # fills the scene with the cards' leaves
    units: float  # side of the square the camera sees
    smoothness: float
    seed: int


ATLASES = {
    "leaf_cards": Atlas(lay_out_canal_atlas, units=2.0, smoothness=LEAF_SMOOTHNESS, seed=11),
    "plane_leaf_cards": Atlas(lay_out_plane_atlas, units=3.0, smoothness=LEAF_SMOOTHNESS, seed=5),
}


def setup_scene(units):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = False
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    camera_data = bpy.data.cameras.new("Top")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = units
    camera = bpy.data.objects.new("Top", camera_data)
    camera.location = (units / 2, units / 2, 5.0)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera


def render_atlas(name, chosen):
    """Lays the cards out in an empty scene and writes their albedo, normal and mask."""
    rng.seed(chosen.seed)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup_scene(chosen.units)
    chosen.lay_out()

    output = atlas.output_folder(name)
    output.mkdir(parents=True, exist_ok=True)
    temp = atlas.scratch_folder(name)
    set_normal_pass(False)
    atlas.render(temp / "albedo.exr")
    set_normal_pass(True)
    atlas.render(temp / "normal.exr")

    albedo = atlas.read_exr(temp / "albedo.exr")
    atlas.save_albedo(albedo, output / f"{name}_albedo.png", DILATE_STEPS)
    atlas.save_normal(atlas.read_exr(temp / "normal.exr"), output / f"{name}_normal.png")
    atlas.save_mask(np.ones_like(albedo[..., 3]), chosen.smoothness, output / f"{name}_mask.png")
    print(f"Leaf cards written to {output}")


def main():
    name = atlas.script_argument("--atlas") or "leaf_cards"
    render_atlas(name, ATLASES[name])


if __name__ == "__main__":
    main()
