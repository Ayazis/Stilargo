"""Wild plants on a ruin: grass and ferns where a century of dust, leaves and damp made soil, on broken wall tops,
sills, the floors of holes, the wall foot and rubble, and ferns growing out of the walls themselves.

Each plant is a clump of bent cards, one per grass blade or fern frond, cut out of the blade and frond atlases of two
Poly Haven scans (CC0: grass_medium_02, fern_02; only their textures are kept, under Art/Textures) and clipped by their
alpha. A clump is a few dozen triangles, where
the scans' own meshes are thousands, so a ruin can carry hundreds of them. They are kept as geometry in the game model
in slots the bake leaves out (kit.build.UNBAKED_SLOTS). Join them only after the bake, so they cast no baked shadow on
the walls: they cast real-time ones. Every plant comes from fixed per-spot numbers, and only the game model has them.
"""
import math
from collections import deque
from dataclasses import dataclass
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector

from kit import state
from kit.broken_wall import chance
from kit.materials import TEXTURE_ROOT

# Slot names of their own: a wildflower clump's "Grass" is a different, prop look.
GRASS, FERN, BRAMBLE = "WeedGrass", "WeedFern", "WeedBramble"
# Slot (the Unity look's name, BakedBuildingLooks.ForRuin): the texture set its cards are cut from (brambles from
# make_bramble_cards.py).
WEED_SCANS = {GRASS: "grass_medium_02", FERN: "fern_02", BRAMBLE: "bramble_cards"}
WEED_SLOTS = (GRASS, FERN, BRAMBLE)
ALPHA_CLIP = 0.5
# The grass atlas is pale, half dry blades; tufts on a damp ruin are a deeper green (a multiplier on its albedo, which
# Unity's look for the slot must match).
TINTS = {GRASS: (0.42, 0.55, 0.3), FERN: (0.8, 0.85, 0.8), BRAMBLE: (1.0, 1.0, 1.0)}
# Finding the blades and fronds in an atlas: its alpha on a grid this many cells across; a piece needs this many
# cells and to be this many times taller than wide (the scans also hold stray stems and a lying blade; a bramble's
# arching cane is about as wide as it is tall).
ATLAS_GRID = 256
SMALLEST_PIECE = 30
UPRIGHT_ASPECT = {GRASS: 2.5, FERN: 2.5, BRAMBLE: 1.2}
# How long the coarser Mesh LODs keep a plant (1 longest; Unity's WildPlants reads it): a colour attribute on every
# card corner, its red the keep, its green and blue a roll of the plant's own, so a level keeps or drops whole clumps.
# Plants on the broken tops and rubble draw the outline and stay longest, tufts on the floors inside go first.
KEEP_ATTRIBUTE = "Keep"
KEEP_DEFAULT = 0.5
KEEP_LEDGE = 0.9
KEEP_MOUND = 0.7
KEEP_FOOT = 0.6
KEEP_POCKET = 0.4
KEEP_FLOOR = 0.3
CLUMP_ROLLS = (901, 902)


@dataclass(frozen=True)
class ClumpShape:
    """How a kind of plant grows (lengths in metres at scale 1): cards per clump, each card's length, how far it
    leans off its clump's up (degrees), how far its tip bends down (share of its length, at full lean), how much
    wider than the atlas piece's own shape it is drawn (some body from afar), and how far apart the cards' roots are."""

    cards: tuple
    length: tuple
    lean_degrees: tuple
    droop: float
    width_gain: float
    spread: float


SHAPES = {GRASS: ClumpShape(cards=(11, 17), length=(0.25, 0.65), lean_degrees=(5.0, 45.0), droop=0.35,
                            width_gain=1.6, spread=0.08),
          FERN: ClumpShape(cards=(8, 13), length=(0.4, 0.85), lean_degrees=(35.0, 75.0), droop=0.45,
                           width_gain=1.2, spread=0.03),
          BRAMBLE: ClumpShape(cards=(6, 9), length=(0.6, 1.0), lean_degrees=(20.0, 60.0), droop=0.4,
                              width_gain=1.1, spread=0.25)}
# Small tufts of grass (a shape of their own in the GRASS slot): 5-15 cm, near the walls, thinning out by TUFT_REACH.
TUFT = "tuft"
SHAPES[TUFT] = ClumpShape(cards=(4, 6), length=(0.05, 0.15), lean_degrees=(10.0, 50.0), droop=0.3, width_gain=2.2,
                          spread=0.04)
# Unmown meadow grass (also in the GRASS slot): many fine blades fanning and bending, for where grass is seen close.
MEADOW = "meadow"
SHAPES[MEADOW] = ClumpShape(cards=(26, 38), length=(0.25, 0.7), lean_degrees=(5.0, 60.0), droop=0.45, width_gain=0.9,
                            spread=0.09)
TUFTS_PER_METRE = 1.8
TUFT_REACH = 3.0
KEEP_TUFT = 0.25
EDGE_TUFT_CHANCE = 0.5  # a tuft at about every other point it is offered along an edge
CARD_SEGMENTS = 2
WEED_SINK = 0.02  # roots sit this far into whatever they grow on
# Spots: per metre of a ledge open to the sky as deep as the wall (a broken top, a sill), the share with a fern, and
# the chance of a plant in a hole's floor, where ferns grow out sideways (their clump's up leans out by this share);
# how big each kind grows there.
LEDGE_WEEDS_PER_METRE = 1.8
LEDGE_FERN_SHARE = 0.4
POCKET_WEED_CHANCE = 0.12
POCKET_FERN_SHARE = 0.7
WALL_FERN_LEAN = 0.9
NARROWEST_LEDGE = 0.1  # metres across the wall a ledge needs to hold a plant
SHALLOWEST_POCKET = 0.1
LEDGE_SCALE = {GRASS: (0.7, 1.3), FERN: (0.6, 1.1)}
POCKET_SCALE = {GRASS: (0.4, 0.7), FERN: (0.35, 0.65)}
# The wall foot: a clump every this far along it with this chance (more on the shaded sides), this far out from the
# plinth.
FOOT_STEP = 0.32
FOOT_CHANCE = (0.55, 0.9)
FOOT_OUT = (0.02, 0.4)
FOOT_FERN_SHARE = (0.35, 0.65)
FOOT_SCALE = {GRASS: (1.0, 1.8), FERN: (0.9, 1.6)}
# Rubble: clumps per square metre of a mound; floors open to the sky: a plant every this far with this chance.
MOUND_WEEDS_PER_SQUARE_METRE = 3.2
MOUND_FERN_SHARE = 0.3
MOUND_SCALE = {GRASS: (0.8, 1.5), FERN: (0.7, 1.2)}
FLOOR_STEP = 0.6
FLOOR_WEED_CHANCE = 0.28
FLOOR_FERN_SHARE = 0.6
FLOOR_SCALE = {GRASS: (0.7, 1.3), FERN: (0.6, 1.1)}
UP = (0.0, 0.0, 1.0)


@dataclass(frozen=True)
class WeedSpot:
    """Where one plant grows: its root (x, y, z), kind (GRASS or FERN), scale, a whole-number key, the way its clump
    grows (up, unless it grows out of a wall), how long the coarser LODs keep it (KEEP_*) and its shape (a SHAPES key;
    None: its kind's)."""

    root: tuple
    kind: str
    scale: float
    key: tuple
    up: tuple = UP
    keep: float = KEEP_DEFAULT
    shape: str = None


def scale_in(span, roll):
    low, high = span
    return low + (high - low) * roll


def ledge_spots(grid, key):
    """Plants on the up-facing ledges of a wall's brick (kit.broken_wall.WallGrid.ledges): clumps along the broken
    tops and sills open to the sky, now and then a plant in the floor of a hole, ferns there growing out sideways.
    Nothing under the eaves."""
    side = grid.side
    spots = []
    for k, (s0, s1, h, shallow, deep, is_open) in enumerate(grid.ledges):
        if h >= grid.outline.eaves - 1e-3 or deep - shallow < NARROWEST_LEDGE:
            continue
        ledge_key = (*key, k)
        if not is_open:
            if deep >= SHALLOWEST_POCKET and chance(*ledge_key, 1) < POCKET_WEED_CHANCE:
                spots.append(pocket_spot(side, ((s0 + s1) / 2, h, shallow, deep), ledge_key))
            continue
        count = int((s1 - s0) * LEDGE_WEEDS_PER_METRE + chance(*ledge_key, 3))
        for n in range(count):
            spot_key = (*ledge_key, n)
            s = s0 + (s1 - s0) * chance(*spot_key, 4)
            d = -(shallow + (deep - shallow) * (0.2 + 0.6 * chance(*spot_key, 5)))
            kind = FERN if chance(*spot_key, 6) < LEDGE_FERN_SHARE else GRASS
            spots.append(WeedSpot(tuple(side.point(s, h, d)), kind, scale_in(LEDGE_SCALE[kind], chance(*spot_key, 7)),
                                  spot_key, keep=KEEP_LEDGE))
    return spots


def pocket_spot(side, ledge, key):
    """A plant in the floor of a hole in the wall; ledge: (s, h, shallow, deep) of that floor."""
    s, h, shallow, deep = ledge
    kind = FERN if chance(*key, 8) < POCKET_FERN_SHARE else GRASS
    up = (Vector(UP) + side.outward * WALL_FERN_LEAN).normalized() if kind == FERN else Vector(UP)
    root = side.point(s, h, -(shallow + deep) / 2)
    return WeedSpot(tuple(root), kind, scale_in(POCKET_SCALE[kind], chance(*key, 2)), key, tuple(up), KEEP_POCKET)


def foot_spots(side, plinth_proud, skip, shade):
    """Clumps along a wall's foot, out from the plinth; skip(s): where nothing grows (a doorway); shade: 0 on the
    sunny side, 1 on the damp, shaded one."""
    spots = []
    for k in range(int(side.length / FOOT_STEP)):
        key = (side.index, k, 501)
        s = (k + chance(*key, 1)) * FOOT_STEP
        if skip(s) or chance(*key, 2) >= scale_in(FOOT_CHANCE, shade):
            continue
        kind = FERN if chance(*key, 3) < scale_in(FOOT_FERN_SHARE, shade) else GRASS
        root = side.point(s, 0.0, plinth_proud + scale_in(FOOT_OUT, chance(*key, 4)))
        spots.append(WeedSpot(tuple(root), kind, scale_in(FOOT_SCALE[kind], chance(*key, 5)), key, keep=KEEP_FOOT))
    return spots


def tuft_spots(sides, ground_at, skip):
    """Small grass tufts round a building, most close to its walls, none past TUFT_REACH. ground_at(x, y): the ground's
    height; skip(side, s): where nothing grows (a doorway)."""
    spots = []
    plinth_proud = state.layout.plinth_proud
    for side in sides:
        for k in range(round(side.length * TUFTS_PER_METRE)):
            key = (side.index, k, 531)
            s = side.length * chance(*key, 1)
            if skip(side, s):
                continue
            root = side.point(s, 0.0, plinth_proud + TUFT_REACH * chance(*key, 2) ** 2)
            spots.append(WeedSpot((root.x, root.y, ground_at(root.x, root.y)), GRASS, 1.0, key, keep=KEEP_TUFT,
                                  shape=TUFT))
    return spots


def edge_tuft_spots(points, ground_at, key):
    """Grass tufts at some of `points` (world, e.g. along a soil bank's edge), each with EDGE_TUFT_CHANCE."""
    spots = []
    for k, point in enumerate(points):
        spot_key = (*key, k, 532)
        if chance(*spot_key, 1) < EDGE_TUFT_CHANCE:
            spots.append(WeedSpot((point.x, point.y, ground_at(point.x, point.y)), GRASS, 1.0, spot_key,
                                  keep=KEEP_TUFT, shape=TUFT))
    return spots


def mound_spots(mound, key):
    """Clumps over a rubble mound (kit.rubble.Mound)."""
    spots = []
    count = round(math.pi * mound.radii[0] * mound.radii[1] * MOUND_WEEDS_PER_SQUARE_METRE)
    for k in range(count):
        spot_key = (*key, k, 511)
        angle = math.tau * chance(*spot_key, 1)
        r = math.sqrt(chance(*spot_key, 2)) * 0.85 * mound.reach(angle)
        x = mound.centre.x + r * math.cos(angle) * mound.radii[0]
        y = mound.centre.y + r * math.sin(angle) * mound.radii[1]
        kind = FERN if chance(*spot_key, 3) < MOUND_FERN_SHARE else GRASS
        root = (x, y, mound.centre.z + mound.surface_at(x, y))
        spots.append(WeedSpot(root, kind, scale_in(MOUND_SCALE[kind], chance(*spot_key, 4)), spot_key, keep=KEEP_MOUND))
    return spots


def floor_spots(floor_at, area, is_open, key):
    """Plants on a floor where the rain gets in: floor_at(x, y) its height (None where there is no floor), area (x0,
    x1, y0, y1) to look in, is_open(x, y) whether the sky is above."""
    x0, x1, y0, y1 = area
    spots = []
    for i in range(int((x1 - x0) / FLOOR_STEP)):
        for j in range(int((y1 - y0) / FLOOR_STEP)):
            spot_key = (*key, i, j, 521)
            x = x0 + (i + chance(*spot_key, 1)) * FLOOR_STEP
            y = y0 + (j + chance(*spot_key, 2)) * FLOOR_STEP
            height = floor_at(x, y)
            if height is None or not is_open(x, y) or chance(*spot_key, 3) >= FLOOR_WEED_CHANCE:
                continue
            kind = FERN if chance(*spot_key, 4) < FLOOR_FERN_SHARE else GRASS
            spots.append(WeedSpot((x, y, height), kind, scale_in(FLOOR_SCALE[kind], chance(*spot_key, 5)), spot_key,
                                  keep=KEEP_FLOOR))
    return spots


def atlas_pieces(image, upright_aspect):
    """The upright blades, fronds or canes in an atlas image, as UV rectangles (u0, v0, u1, v1), root at v0: pieces at
    least upright_aspect times taller than wide."""
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    step = max(1, width // ATLAS_GRID)
    alpha = pixels[3::4].reshape(height, width)[::step, ::step] > ALPHA_CLIP
    rows, columns = alpha.shape
    seen = np.zeros_like(alpha)
    pieces = []
    for row, column in zip(*np.nonzero(alpha)):
        if seen[row, column]:
            continue
        cells = flood(alpha, seen, (row, column))
        r0, r1 = min(r for r, _ in cells), max(r for r, _ in cells) + 1
        c0, c1 = min(c for _, c in cells), max(c for _, c in cells) + 1
        if len(cells) >= SMALLEST_PIECE and (r1 - r0) >= upright_aspect * (c1 - c0):
            pieces.append((c0 / columns, r0 / rows, c1 / columns, r1 / rows))
    if not pieces:
        raise RuntimeError(f"No upright pieces in the atlas {image.name}")
    return sorted(pieces)


def flood(mask, seen, start):
    """The cells of mask connected to start (4-neighbours), marking them seen."""
    rows, columns = mask.shape
    cells, queue = [], deque([start])
    seen[start] = True
    while queue:
        row, column = queue.popleft()
        cells.append((row, column))
        for r, c in ((row + 1, column), (row - 1, column), (row, column + 1), (row, column - 1)):
            if 0 <= r < rows and 0 <= c < columns and mask[r, c] and not seen[r, c]:
                seen[r, c] = True
                queue.append((r, c))
    return cells


def weed_material(kind, image, scan):
    return cutout_material(kind, image, (TEXTURE_ROOT / scan / f"{scan}_normal.png", TINTS[kind]))


def cutout_material(name, image, look):
    """A card atlas cut out by its alpha, as Unity's alpha-clipped look will be (never blended); look: its normal
    map's path and the tint multiplying its colour."""
    normal_path, tint_colour = look
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = image
    tint = nodes.new("ShaderNodeMix")
    tint.data_type = "RGBA"
    tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    tint.inputs["B"].default_value = (*tint_colour, 1.0)
    links.new(albedo.outputs["Color"], tint.inputs["A"])
    links.new(tint.outputs["Result"], bsdf.inputs["Base Color"])
    clip = nodes.new("ShaderNodeMath")
    clip.operation = "GREATER_THAN"
    clip.inputs[1].default_value = ALPHA_CLIP
    links.new(albedo.outputs["Alpha"], clip.inputs[0])
    links.new(clip.outputs["Value"], bsdf.inputs["Alpha"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(Path(normal_path).resolve()))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.7
    return material


def build_weeds(spots):
    """One object with a clump of cards at every spot, in the GRASS, FERN and BRAMBLE slots."""
    images = {kind: bpy.data.images.load(str((TEXTURE_ROOT / scan / f"{scan}_albedo.png").resolve()))
              for kind, scan in WEED_SCANS.items()}
    pieces = {kind: atlas_pieces(image, UPRIGHT_ASPECT[kind]) for kind, image in images.items()}
    mesh = bmesh.new()
    uv = mesh.loops.layers.uv.new("UVMap")
    keeps = []
    for spot in spots:
        before = len(mesh.faces)
        build_clump(mesh, uv, spot, pieces[spot.kind])
        keep = (spot.keep, *(chance(*spot.key, roll) for roll in CLUMP_ROLLS))
        keeps += [keep] * (len(mesh.faces) - before)
    data = bpy.data.meshes.new("Weeds")
    mesh.to_mesh(data)
    mesh.free()
    write_keep(data, keeps)
    for kind in WEED_SLOTS:
        data.materials.append(weed_material(kind, images[kind], WEED_SCANS[kind]))
    weeds = bpy.data.objects.new("Weeds", data)
    bpy.context.collection.objects.link(weeds)
    return weeds


def write_keep(data, keeps):
    """Stores each face's (keep, roll, roll) in KEEP_ATTRIBUTE on its corners, as the bytes Unity reads back (no sRGB
    curve, so red 0.5 arrives as 0.5)."""
    attribute = data.color_attributes.new(KEEP_ATTRIBUTE, "BYTE_COLOR", "CORNER")
    for polygon, (keep, green, blue) in zip(data.polygons, keeps):
        for k in range(polygon.loop_start, polygon.loop_start + polygon.loop_total):
            attribute.data[k].color_srgb = (keep, green, blue, 1.0)


def build_clump(mesh, uv, spot, pieces):
    """One plant: its cards fanned out round its up from roots close together, each bending under its own weight."""
    shape = SHAPES[spot.shape or spot.kind]
    up = Vector(spot.up).normalized()
    x = up.orthogonal().normalized()
    y = up.cross(x)
    root = Vector(spot.root) - Vector(UP) * WEED_SINK
    low, high = shape.cards
    for k in range(low + int((high - low + 1) * chance(*spot.key, 21))):
        key = (*spot.key, k)
        azimuth = math.tau * chance(*key, 22)
        lean = math.radians(scale_in(shape.lean_degrees, chance(*key, 23)))
        across = x * math.cos(azimuth) + y * math.sin(azimuth)
        direction = up * math.cos(lean) + across * math.sin(lean)
        length = scale_in(shape.length, chance(*key, 24)) * spot.scale
        piece = pieces[int(chance(*key, 25) * len(pieces))]
        u0, v0, u1, v1 = piece
        width = length * (u1 - u0) / (v1 - v0) * shape.width_gain
        offset = (x * (chance(*key, 26) - 0.5) + y * (chance(*key, 27) - 0.5)) * 2 * shape.spread * spot.scale
        card = Card(root + offset, direction.normalized(), length, width, shape.droop * math.sin(lean))
        build_card(mesh, uv, card, (piece, WEED_SLOTS.index(spot.kind)))


@dataclass(frozen=True)
class Card:
    """A blade or frond: its root, the way it grows (a unit vector), its length and width (metres), and how far its
    tip bends down (share of its length)."""

    root: Vector
    direction: Vector
    length: float
    width: float
    droop: float

    def points(self):
        """The card's spine from root to tip, its tip pulled down by its droop."""
        down = Vector((0.0, 0.0, -1.0))
        return [self.root + self.direction * self.length * t + down * self.droop * self.length * t * t
                for t in (k / CARD_SEGMENTS for k in range(CARD_SEGMENTS + 1))]

    def across(self):
        side = self.direction.cross(Vector(UP))
        return (side if side.length > 1e-4 else self.direction.orthogonal()).normalized() * (self.width / 2)


def build_card(mesh, uv, card, look):
    """The card as a bent strip; look: the atlas piece it shows and its material slot."""
    piece, material = look
    u0, v0, u1, v1 = piece
    spine, across = card.points(), card.across()
    rows = [(mesh.verts.new(p - across), mesh.verts.new(p + across)) for p in spine]
    for k, ((a, b), (c, d)) in enumerate(zip(rows, rows[1:])):
        face = mesh.faces.new((a, b, d, c))
        face.material_index = material
        face.smooth = True
        t0, t1 = k / CARD_SEGMENTS, (k + 1) / CARD_SEGMENTS
        for loop, (u, v) in zip(face.loops, ((u0, t0), (u1, t0), (u1, t1), (u0, t1))):
            loop[uv].uv = (u, v0 + (v1 - v0) * v)
