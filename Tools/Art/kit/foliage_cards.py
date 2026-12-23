"""Leaf cards for wind-blown crowns: trimmed to their leaves, slightly bent, each its own mesh island, in a near set
(twigs) and a far set (whole boughs) that share one mesh and one material. Unity draws one set at a time.

Vertex colour FLUTTER_ATTRIBUTE, as the bytes Unity reads back:
    red    flutter weight, 0 where the card joins its branch, 1 at its tip
    green  a random phase, one per card
    blue   the set: NEAR or FAR
Card atlases come as card_atlas.CardGrid cells, each card's twig growing from the middle of its cell's foot.
"""
from dataclasses import dataclass

import bmesh
import bpy
import numpy as np
from mathutils import Vector

FLUTTER_ATTRIBUTE = "Flutter"
NEAR = 0.0
FAR = 1.0
ALPHA_CLIP = 0.45
OUTLINE_PADDING_TEXELS = 3  # keeps the leaf tips inside the card and out of reach of mip bleeding
SIDES = (0, 1)  # a card's left and right edge


class CardCell:
    """One atlas cell trimmed to its leaves: rows of (t, left, right), shares of the cell from its bottom left."""

    def __init__(self, grid, cell, alpha, row_heights):
        height, width = alpha.shape
        cell_width, cell_height = width / grid.columns, height / grid.rows
        self.grid = grid
        self.column, self.row = cell
        self.aspect = cell_width / cell_height
        texels = alpha[round(self.row * cell_height):round((self.row + 1) * cell_height),
                       round(self.column * cell_width):round((self.column + 1) * cell_width)]
        self.outline = trimmed_rows(texels > ALPHA_CLIP, row_heights)

    def uv(self, s, t):
        return ((self.column + s) / self.grid.columns, (self.row + t) / self.grid.rows)


def read_alpha(path):
    """The alpha channel of an image file, bottom row first."""
    image = bpy.data.images.load(str(path), check_existing=True)
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return pixels[3::4].reshape(height, width)


def trimmed_rows(covered, row_heights):
    """(t, left, right) at each of `row_heights` (0..1 up the covered part of the cell), so that the polygon through
    them holds every covered texel."""
    height, width = covered.shape
    used = np.nonzero(covered.any(axis=1))[0]
    if len(used) == 0:
        raise ValueError("Card cell is empty")
    bottom = max(0, used[0] - OUTLINE_PADDING_TEXELS)
    top = min(height - 1, used[-1] + OUTLINE_PADDING_TEXELS)
    edges = [round(bottom + (top - bottom) * share) for share in row_heights]
    bands = [np.nonzero(covered[low:high + 1].any(axis=0))[0] for low, high in zip(edges, edges[1:])]
    rows = []
    for k, edge in enumerate(edges):
        near = [band for band in bands[max(0, k - 1):k + 1] if len(band)]
        left = min(band[0] for band in near) - OUTLINE_PADDING_TEXELS
        right = max(band[-1] for band in near) + 1 + OUTLINE_PADDING_TEXELS
        rows.append((edge / height, max(0, left) / width, min(width, right) / width))
    return rows


@dataclass
class Card:
    """One card to hang: `cell` grows from `stem` along `axis`, turned to face `facing` as far as the axis allows.

    `bend` is how far the tip curls back from the card's face, as a share of its height. `volume` is the BoughVolume
    the card shades with, `lod` its set, NEAR or FAR.
    """
    cell: CardCell
    stem: Vector
    axis: Vector
    facing: Vector
    height: float
    bend: float
    volume: object
    lod: float


class CardFoliage:
    """Collects the cards of one tree with their custom normals and vertex colours."""

    def __init__(self, mesh, material, rng):
        self.mesh = mesh
        self.material = material
        self.rng = rng
        self.normals = []
        self.colours = []
        self.counts = {NEAR: 0, FAR: 0}
        self.areas = {NEAR: 0.0, FAR: 0.0}

    def add(self, card):
        across, normal = card_frame(card)
        cell = card.cell
        width = card.height * cell.aspect
        foot, tip = cell.outline[0][0], cell.outline[-1][0]
        phase = self.rng.random()
        rows, uvs, weights = [], [], []
        for t, left, right in cell.outline:
            weight = (t - foot) / (tip - foot)
            curl = normal * card.bend * card.height * weight * weight
            centre = card.stem + card.axis.normalized() * (t - foot) * card.height - curl
            rows.append([centre + across * (s - 0.5) * width for s in (left, right)])
            uvs.append([cell.uv(s, t) for s in (left, right)])
            weights.append(weight)
        self.mesh.strip_uv(rows, uvs, self.material, normal)
        self._shade(card, rows, normal)
        self.colours += [(weight, phase, card.lod) for weight in weights for _ in SIDES]
        self.counts[card.lod] += 1
        self.areas[card.lod] += strip_area(rows)

    def _shade(self, card, rows, normal):
        """Corner normals, rounded round the card's leaf mass."""
        share = card.volume.share
        for row in rows:
            self.normals += [(card.volume(row[side]) * share + normal * (1 - share)).normalized() for side in SIDES]

    def to_object(self):
        obj = self.mesh.to_object("LeafCards")
        data = obj.data
        if len(data.vertices) != len(self.normals):
            raise RuntimeError(f"Leaf cards have {len(data.vertices)} vertices but {len(self.normals)} normals")
        data.shade_smooth()
        data.normals_split_custom_set_from_vertices(self.normals)
        write_flutter(data, self.colours)
        for lod, name in ((NEAR, "near"), (FAR, "far")):
            print(f"{self.counts[lod]} {name} cards, {self.areas[lod]:.0f} m2")
        return obj


def card_frame(card):
    """The card's unit across and face directions, the face turned out of its leaf mass."""
    axis = card.axis.normalized()
    across = axis.cross(card.facing)
    if across.length < 1e-4:
        across = axis.orthogonal()
    across.normalize()
    normal = across.cross(axis)
    if normal.dot(card.volume(card.stem)) < 0:
        return -across, -normal
    return across, normal


def strip_area(rows):
    triangle = lambda a, b, c: (b - a).cross(c - a).length / 2
    return sum(triangle(a[0], a[1], b[1]) + triangle(a[0], b[1], b[0]) for a, b in zip(rows, rows[1:]))


def write_flutter(data, colours):
    """Per-vertex colours stored as the bytes Unity reads back (no sRGB curve, so red 0.5 arrives as 0.5)."""
    attribute = data.color_attributes.new(FLUTTER_ATTRIBUTE, "BYTE_COLOR", "CORNER")
    for loop in data.loops:
        red, green, blue = colours[loop.vertex_index]
        attribute.data[loop.index].color_srgb = (red, green, blue, 1.0)


class BoughVolume:
    """The normal of one leaf mass, an ellipsoid; `share` is how much of a card's normal follows it."""

    def __init__(self, centre, radii, sky_lean, share):
        self.centre = Vector(centre)
        self.radii = Vector(radii)
        self.sky_lean = sky_lean
        self.share = share

    def __call__(self, point):
        q = Vector(point) - self.centre
        gradient = Vector((q.x / self.radii.x ** 2, q.y / self.radii.y ** 2, q.z / self.radii.z ** 2))
        outward = gradient.normalized() if gradient.length > 1e-4 else Vector((0, 0, 1))
        return (outward + Vector((0, 0, self.sky_lean))).normalized()

    def surface(self, direction, depth):
        """The point `depth` of the way from the centre to the surface along `direction`."""
        d = direction.normalized()
        return self.centre + Vector((d.x * self.radii.x, d.y * self.radii.y, d.z * self.radii.z)) * depth


def keep_only(obj, material, lod):
    """Removes the other card set, for previews: the game never draws both."""
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    layer = mesh.loops.layers.color.get(FLUTTER_ATTRIBUTE)
    other = NEAR if lod == FAR else FAR
    cards = obj.data.materials.find(material)
    unwanted = [f for f in mesh.faces if f.material_index == cards and round(f.loops[0][layer][2]) == other]
    bmesh.ops.delete(mesh, geom=unwanted, context="FACES")
    mesh.to_mesh(obj.data)
    mesh.free()
