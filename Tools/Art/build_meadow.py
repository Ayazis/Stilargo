"""Builds the wild meadow tiles the game draws in large batches (docs/atmosphere-plan.md, step 4).

Each tile is about 1.6 x 1.6 m of clumps with ragged, overlapping edges, so neighbours merge. It has three meshes,
<Name>_LOD0..2, in one FBX, all with the single slot MeadowCard on the meadow_cards atlas. The cards bow outwards so
the RTS camera, looking down 50-60 degrees, sees their faces; their normals lean mostly straight up, so a meadow
shades like ground. Vertex colours are what LeafFlutter.hlsl reads: red how far the corner moves, green the clump's
phase.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_meadow.py -- [--textures] [--preview <folder>]
--textures renders the atlas and the duckweed set again; without it they are only made when missing.
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402
import meadow_atlas  # noqa: E402
import meadow_cells as cells  # noqa: E402
import meadow_duckweed  # noqa: E402
import meadow_preview  # noqa: E402

MODEL_ROOT = Path("Assets/_Project/Art/Models/Meadow")
BLEND_PATH = Path("Tools/Art/Blend/Meadow.blend")
SLOT = "MeadowCard"
FLUTTER_ATTRIBUTE = "Flutter"

TILE = 1.6
CLUMPS_PER_SIDE = 4
CLUMP_JITTER = 0.36  # of the clump spacing
ROOT_SPREAD = 0.19  # metres a clump's cards may stand from its centre, so clumps run together
WINDBLOWN_SHARE = 0.45  # of the cards that lie the tile's way instead of outwards from their clump
RAGGED_REACH = 0.06  # metres the outer clumps may stray past the tile's edge
UP_SHARE = 0.7  # of a card's normal that points straight up
# (vigour, near cards) of the 16 clumps: a few big ones, many middling, some thin.
CLUMP_SIZES = [(1.35, 5)] * 4 + [(1.05, 4)] * 7 + [(0.72, 3)] * 5
LODGED_CLUMPS = 2


@dataclass(frozen=True)
class Bow:
    """How a card rises from its root: (share of its length, pitch from vertical in degrees) per segment."""
    segments: tuple

    def rise(self):
        return sum(share * math.cos(math.radians(pitch)) for share, pitch in self.segments)


TUSSOCK_NEAR = Bow(((0.42, 14), (0.33, 40), (0.25, 74)))
TUSSOCK_MID = Bow(((0.55, 20), (0.45, 62)))
TUSSOCK_FAR = Bow(((1.0, 42),))
HEAD_NEAR = Bow(((0.6, 7), (0.4, 30)))
HEAD_MID = Bow(((1.0, 18),))
LODGED = Bow(((0.35, 34), (0.35, 58), (0.3, 80)))  # pressed down by wind and rain
LODGED_MID = Bow(((0.55, 42), (0.45, 72)))
SHORT_NEAR = Bow(((0.5, 35), (0.5, 74)))
FORB_NEAR = Bow(((0.5, 12), (0.5, 56)))
FORB_FAR = Bow(((1.0, 45),))

SIDE_CELLS = {"green": cells.GREEN, "straw": cells.STRAW}
TOP_CELLS = {"green": cells.TOP_GREEN, "straw": cells.TOP_STRAW}
SHORT_CELLS = {"green": cells.SHORT_GREEN, "straw": cells.SHORT_STRAW}
FORB_CELLS = {"dock": cells.DOCK, "nettle": cells.NETTLE, "flowers": cells.FLOWERS}


@dataclass
class Clump:
    centre: Vector
    kind: str  # "green" or "straw"
    height: float
    yaw: float
    phase: float
    vigour: float = 1.0  # how wide and full the clump grew
    cards: int = 4
    is_lodged: bool = False


# ---------------------------------------------------------------- layout

def patch_field(rng):
    """A smooth 0-1 field over the tile, for patches of straw and of taller growth."""
    angle, shift = rng.uniform(0, math.tau), rng.uniform(0, math.tau)
    direction = Vector((math.cos(angle), math.sin(angle), 0.0))
    return lambda point: 0.5 + 0.5 * math.sin(point.dot(direction) * 3.4 + shift)


def clump_centres(rng):
    """A jittered grid, so clumps stay evenly spread across tile borders without lining up."""
    spacing = TILE / CLUMPS_PER_SIDE
    for row in range(CLUMPS_PER_SIDE):
        for column in range(CLUMPS_PER_SIDE):
            point = Vector((column, row, 0.0)) * spacing + Vector((spacing - TILE, spacing - TILE, 0.0)) / 2
            point += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0)) * spacing * CLUMP_JITTER
            if column in (0, CLUMPS_PER_SIDE - 1):
                point.x += math.copysign(rng.uniform(-0.3, 1.0) * RAGGED_REACH, point.x)
            if row in (0, CLUMPS_PER_SIDE - 1):
                point.y += math.copysign(rng.uniform(-0.3, 1.0) * RAGGED_REACH, point.y)
            yield point


def plan_clumps(rng, straw_share, heights):
    straw, tall = patch_field(rng), patch_field(rng)
    centres = list(clump_centres(rng))
    ranked = sorted(centres, key=lambda p: straw(p) + rng.uniform(-0.1, 0.1), reverse=True)
    straw_centres = {tuple(p) for p in ranked[:round(straw_share * len(centres))]}
    low, high = heights
    sizes = rng.sample(CLUMP_SIZES, len(centres))
    clumps = []
    for point, (vigour, cards) in zip(centres, sizes):
        mix = min(1.0, max(0.0, 0.5 * tall(point) + (vigour - 0.6) + rng.uniform(-0.1, 0.2)))
        kind = "straw" if tuple(point) in straw_centres else "green"
        clumps.append(Clump(point, kind, low + (high - low) * mix, rng.uniform(0, math.tau), rng.random(),
                            vigour, cards))
    rng.shuffle(clumps)
    for clump in clumps[-LODGED_CLUMPS:]:
        clump.is_lodged = True
    return clumps


# ---------------------------------------------------------------- cards

@dataclass
class Card:
    """A card growing from `root`, bowing over towards `yaw` until it reaches `height`."""
    root: Vector
    yaw: float
    bow: Bow
    cell: cells.Cell
    width: float
    height: float
    phase: float


@dataclass
class Flat:
    """A square card seen from above, tipped `tilt` radians towards a random side."""
    centre: Vector
    side: float
    cell: cells.Cell
    phase: float
    tilt: float
    move: float  # how far the wind moves it (vertex red)

class TileMesh:
    """The cards of one LOD."""

    def __init__(self, rng):
        self.rng = rng
        self.wind = rng.uniform(0, math.tau)
        self.verts, self.faces, self.uvs, self.normals, self.colours = [], [], [], [], []

    def strip(self, rows, uvs, moves, phase):
        """A ribbon of (left, right) rows, wound to face upwards, with the meadow's lifted normals."""
        first = len(self.verts)
        facings = [(right - left).cross(high[0] - left).normalized()
                   for (left, right), high in zip(rows, rows[1:])]
        for k, row in enumerate(rows):
            around = facings[max(0, k - 1)] + facings[min(k, len(facings) - 1)]
            normal = (Vector((0, 0, 1)) * UP_SHARE + around.normalized() * (1 - UP_SHARE)).normalized()
            for point, uv in zip(row, uvs[k]):
                self.verts.append(point)
                self.uvs.append(uv)
                self.normals.append(normal)
                self.colours.append((moves[k], phase))
        for k in range(len(rows) - 1):
            low = first + 2 * k
            self.faces.append((low, low + 1, low + 3, low + 2))

    def card(self, card):
        out = Vector((math.cos(card.yaw), math.sin(card.yaw), 0.0))
        twist = card.yaw + self.rng.uniform(-0.45, 0.45)
        across = Vector((math.sin(twist), -math.cos(twist), 0.0))
        length = card.height / card.bow.rise()
        spine, shares = [card.root.copy()], [0.0]
        for share, pitch in card.bow.segments:
            angle = math.radians(pitch + self.rng.uniform(-7, 7))
            spine.append(spine[-1] + (out * math.sin(angle) + Vector((0, 0, math.cos(angle)))) * share * length)
            shares.append(shares[-1] + share)
        mirrored = self.rng.random() < 0.5
        rows = [(p - across * card.width / 2, p + across * card.width / 2) for p in spine]
        uvs = [[card.cell.uv(s, t) for s in ((1, 0) if mirrored else (0, 1))] for t in shares]
        self.strip(rows, uvs, [t * t for t in shares], card.phase)

    def flat(self, flat):
        yaw, lean = self.rng.uniform(0, math.tau), self.rng.uniform(0, math.tau)
        right = Vector((math.cos(yaw), math.sin(yaw), 0.0))
        ahead = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
        slope = Vector((math.cos(lean), math.sin(lean), 0.0)) * math.tan(flat.tilt)
        rows = []
        for t in (-0.5, 0.5):
            row = [flat.centre + (right * s + ahead * t) * flat.side for s in (-0.5, 0.5)]
            rows.append(tuple(p + Vector((0, 0, (p - flat.centre).dot(slope))) for p in row))
        uvs = [[flat.cell.uv(s, t) for s in (0, 1)] for t in (0, 1)]
        self.strip(rows, uvs, [flat.move, flat.move], flat.phase)

    def rosette(self, clump, count, bow, cell, size):
        """`count` cards loosely round a clump's centre, some combed the tile's way; a lodged clump's all are."""
        for k in range(count):
            yaw = clump.yaw + math.tau * k / count + self.rng.uniform(-0.35, 0.35)
            if clump.is_lodged or self.rng.random() < WINDBLOWN_SHARE:
                yaw = self.wind + self.rng.uniform(-0.6, 0.6)
            place = clump.yaw + math.tau * k / count + self.rng.uniform(-0.8, 0.8)
            reach = ROOT_SPREAD * math.sqrt(self.rng.random())
            root = clump.centre + Vector((math.cos(place), math.sin(place), 0.0)) * reach
            width, height = size
            scale = self.rng.uniform(0.82, 1.06)
            self.card(Card(root, yaw, bow, cell, width * self.rng.uniform(0.85, 1.15), height * scale, clump.phase))

    def triangles(self):
        return sum(len(face) - 2 for face in self.faces)

    def to_object(self, name, material):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.materials.append(material)
        uv = mesh.uv_layers.new(name="UVMap")
        uv.data.foreach_set("uv", [v for loop in mesh.loops for v in self.uvs[loop.vertex_index]])
        mesh.shade_smooth()
        mesh.normals_split_custom_set_from_vertices(self.normals)
        attribute = mesh.color_attributes.new(FLUTTER_ATTRIBUTE, "BYTE_COLOR", "CORNER")
        for loop in mesh.loops:
            move, phase = self.colours[loop.vertex_index]
            attribute.data[loop.index].color_srgb = (move, phase, 0.0, 1.0)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def scattered(rng, count, reach=TILE / 2):
    """`count` points spread evenly over the tile."""
    per_side = math.ceil(math.sqrt(count))
    step = 2 * reach / per_side
    spots = [Vector((-reach + (i + rng.uniform(0.15, 0.85)) * step, -reach + (j + rng.uniform(0.15, 0.85)) * step, 0))
             for i in range(per_side) for j in range(per_side)]
    return rng.sample(spots, count)


# ---------------------------------------------------------------- tall meadow

@dataclass(frozen=True)
class Tall:
    straw_share: float
    heights: tuple
    heads: int  # straw seed stalks standing over the clumps
    head_heights: tuple


def seed_stalks(mesh, clumps, spec, count, bow, width):
    """Seed heads in bunches of two, so they stand in drifts; straw clumps first, the same ones at every LOD."""
    ordered = sorted((c for c in clumps if not c.is_lodged), key=lambda c: c.kind != "straw")
    for index in range(count):
        clump = ordered[index // 2]
        height = spec.head_heights[0] + (spec.head_heights[1] - spec.head_heights[0]) * ((index * 0.618) % 1.0)
        offset = Vector((math.cos(index * 2.4), math.sin(index * 2.4), 0.0)) * 0.09
        mesh.card(Card(clump.centre + offset, clump.yaw + index * 2.4, bow, cells.HEADS, width, height, clump.phase))


def tussocks(mesh, clumps, width):
    """The near LOD's clumps: wide and full or thin by their vigour, some pressed flat."""
    for clump in clumps:
        bow, height = (LODGED, clump.height * 0.6) if clump.is_lodged else (TUSSOCK_NEAR, clump.height)
        mesh.rosette(clump, clump.cards, bow, SIDE_CELLS[clump.kind], (width * clump.vigour, height))


def mid_tussocks(mesh, clumps, width):
    for clump in clumps:
        bow, height = (LODGED_MID, clump.height * 0.6) if clump.is_lodged else (TUSSOCK_MID, clump.height)
        mesh.rosette(clump, 2, bow, SIDE_CELLS[clump.kind], (width * clump.vigour, height))


def canopy(mesh, clumps, side, rise, tilt, move):
    """Cards seen from above over the clumps, sized by their vigour."""
    for clump in clumps:
        height = clump.height * (rise * 0.6 if clump.is_lodged else rise)
        mesh.flat(Flat(clump.centre + Vector((0, 0, height)), side * (0.45 + 0.55 * clump.vigour),
                       TOP_CELLS[clump.kind], clump.phase, math.radians(tilt), move))


def undergrowth(mesh, clumps, count, size):
    """Low cards scattered between the clumps; `size` = (width, height)."""
    for index, spot in enumerate(scattered(mesh.rng, count)):
        cell = SHORT_CELLS[clumps[index].kind]
        mesh.card(Card(spot, mesh.rng.uniform(0, math.tau), SHORT_NEAR, cell, *size, mesh.rng.random()))


def tall_near(mesh, clumps, spec):
    tussocks(mesh, clumps, 0.44)
    seed_stalks(mesh, clumps, spec, spec.heads, HEAD_NEAR, 0.3)
    undergrowth(mesh, clumps, 12, (0.46, 0.24))
    canopy(mesh, clumps[:8], 0.55, 0.22, 14, 0.25)


def tall_mid(mesh, clumps, spec):
    mid_tussocks(mesh, clumps, 0.6)
    seed_stalks(mesh, clumps, spec, 6, HEAD_MID, 0.38)
    canopy(mesh, clumps[:8], 0.68, 0.42, 16, 0.4)


def tall_far(mesh, clumps, spec):
    canopy(mesh, clumps[:12], 0.74, 0.55, 20, 0.5)
    for clump in clumps[4:13]:
        yaw = math.atan2(clump.centre.y, clump.centre.x) + mesh.rng.uniform(-0.6, 0.6)
        mesh.card(Card(clump.centre, yaw, TUSSOCK_FAR, SIDE_CELLS[clump.kind], 0.72 * clump.vigour, clump.height,
                       clump.phase))
    seed_stalks(mesh, clumps, spec, 3, TUSSOCK_FAR, 0.5)


# ---------------------------------------------------------------- mixed meadow

@dataclass(frozen=True)
class Mixed:
    straw_share: float
    heights: tuple
    heads: int
    head_heights: tuple
    forbs: tuple  # (kind, height) per plant, each standing in its own clump


def forb_spots(clumps, spec):
    """Each broad-leaved or flowering plant takes the place beside one green clump."""
    hosts = sorted(clumps, key=lambda c: c.kind != "green")
    return [(kind, height, host) for (kind, height), host in zip(spec.forbs, hosts)]


def forbs(mesh, clumps, spec, bow, cards, width):
    for kind, height, host in forb_spots(clumps, spec):
        clump = Clump(host.centre + Vector((0.11, -0.09, 0.0)), kind, height, host.yaw + 0.5, host.phase)
        mesh.rosette(clump, cards, bow, FORB_CELLS[kind], (width, height))


def mixed_near(mesh, clumps, spec):
    for clump in clumps:
        clump.cards -= 1
    tussocks(mesh, clumps, 0.4)
    forbs(mesh, clumps, spec, FORB_NEAR, 3, 0.36)
    seed_stalks(mesh, clumps, spec, spec.heads, HEAD_NEAR, 0.3)
    undergrowth(mesh, clumps, 14, (0.44, 0.2))
    canopy(mesh, clumps[:8], 0.56, 0.22, 12, 0.25)


def mixed_mid(mesh, clumps, spec):
    mid_tussocks(mesh, clumps, 0.52)
    forbs(mesh, clumps, spec, FORB_NEAR, 1, 0.42)
    seed_stalks(mesh, clumps, spec, 3, HEAD_MID, 0.36)
    canopy(mesh, clumps[:6], 0.66, 0.42, 14, 0.4)


def mixed_far(mesh, clumps, spec):
    canopy(mesh, clumps[:14], 0.72, 0.55, 18, 0.5)
    forbs(mesh, clumps, spec, FORB_FAR, 1, 0.46)
    for clump in clumps[14:16] + clumps[:2]:
        yaw = math.atan2(clump.centre.y, clump.centre.x)
        mesh.card(Card(clump.centre, yaw, TUSSOCK_FAR, SIDE_CELLS[clump.kind], 0.6, clump.height, clump.phase))


# ---------------------------------------------------------------- trampled short grass

@dataclass(frozen=True)
class Short:
    straw_share: float
    heights: tuple


def trodden(mesh, count, side, height):
    for spot in scattered(mesh.rng, count):
        mesh.flat(Flat(spot + Vector((0, 0, mesh.rng.uniform(*height))), side * mesh.rng.uniform(0.85, 1.15),
                       cells.LITTER, mesh.rng.random(), math.radians(3), 0.0))


def short_near(mesh, clumps, spec):
    for clump in clumps:
        mesh.rosette(clump, 5, SHORT_NEAR, SHORT_CELLS[clump.kind], (0.44, clump.height))
    undergrowth(mesh, clumps, 16, (0.3, 0.11))
    trodden(mesh, 16, 0.62, (0.012, 0.035))


def short_mid(mesh, clumps, spec):
    for clump in clumps:
        mesh.rosette(clump, 2, SHORT_NEAR, SHORT_CELLS[clump.kind], (0.56, clump.height))
    trodden(mesh, 10, 0.7, (0.015, 0.04))


def short_far(mesh, clumps, spec):
    for clump in clumps:
        mesh.flat(Flat(clump.centre + Vector((0, 0, clump.height * 0.6)), 0.62, TOP_CELLS[clump.kind], clump.phase,
                       math.radians(12), 0.4))
    trodden(mesh, 8, 0.8, (0.012, 0.03))


# ---------------------------------------------------------------- tiles

@dataclass(frozen=True)
class Tile:
    name: str
    seed: int
    spec: object
    lods: tuple  # one builder per LOD


TALL_LODS = (tall_near, tall_mid, tall_far)
TILES = (
    Tile("MeadowTallA", 5, Tall(0.3, (0.42, 0.7), 8, (0.66, 0.88)), TALL_LODS),
    Tile("MeadowTallB", 18, Tall(0.5, (0.42, 0.7), 8, (0.7, 0.9)), TALL_LODS),
    Tile("MeadowMixed", 27, Mixed(0.25, (0.28, 0.46), 4, (0.42, 0.55),
                                  (("dock", 0.32), ("nettle", 0.4), ("flowers", 0.45), ("dock", 0.27),
                                   ("flowers", 0.4))), (mixed_near, mixed_mid, mixed_far)),
    Tile("MeadowShort", 33, Short(0.3, (0.1, 0.19)), (short_near, short_mid, short_far)),
)


def card_material(texture_folder):
    """The preview material on the atlas; Unity replaces it by the slot's name."""
    material = bpy.data.materials.new(SLOT)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes["Principled BSDF"]
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(str(texture_folder / f"{cells.NAME}_albedo.png"))
    links.new(texture.outputs["Color"], bsdf.inputs["Base Color"])
    cut = nodes.new("ShaderNodeMath")
    cut.operation = "GREATER_THAN"
    cut.inputs[1].default_value = meadow_preview.ALPHA_CUTOFF
    links.new(texture.outputs["Alpha"], cut.inputs[0])
    links.new(cut.outputs["Value"], bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Specular IOR Level"].default_value = 0.15
    meadow_preview.keep_normals_on_back_faces(material, bsdf)
    return material


def build_tile(tile, material):
    """The tile's LOD objects. Every LOD plans the same clumps, so colour and height stay put."""
    objects = []
    for lod, grow in enumerate(tile.lods):
        rng = random.Random(tile.seed)
        clumps = plan_clumps(rng, tile.spec.straw_share, tile.spec.heights)
        mesh = TileMesh(rng)
        grow(mesh, clumps, tile.spec)
        obj = mesh.to_object(f"{tile.name}_LOD{lod}", material)
        top = max(v.z for v in mesh.verts)
        tips = sorted(v.z for v, (move, _) in zip(mesh.verts, mesh.colours) if move > 0.99)
        if tips:
            print(f"TIPS {tile.name}_LOD{lod}: 10% {tips[len(tips) // 10]:.2f}, median {tips[len(tips) // 2]:.2f}, "
                  f"90% {tips[len(tips) * 9 // 10]:.2f} m")
        reach = max(max(abs(v.x), abs(v.y)) for v in mesh.verts)
        print(f"TILE {obj.name}: {mesh.triangles()} triangles, top {top:.2f} m, reach {reach:.2f} m")
        objects.append(obj)
    return objects


def export_tile(name, objects):
    path = (MODEL_ROOT / name / f"{name}.fbx").resolve()
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(path), use_selection=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z",
        axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", add_leaf_bones=False, path_mode="STRIP")
    print(f"Exported {path}")


def save_blend(tiles):
    """All tiles side by side, one row per LOD, for looking at in Blender; the FBXs keep them at the origin."""
    for column, objects in enumerate(tiles.values()):
        for row, obj in enumerate(objects):
            obj.location = (column * 2 * TILE, -row * 2 * TILE, 0.0)
    path = BLEND_PATH.resolve()
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))


def make_textures():
    """The atlas and the duckweed set, rendered when asked for or missing."""
    wanted = "--textures" in sys.argv
    atlas_folder = atlas.output_folder(cells.NAME)
    if wanted or not (atlas_folder / f"{cells.NAME}_albedo.png").exists():
        meadow_atlas.render_atlas()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    duckweed = atlas.output_folder(meadow_duckweed.NAME) / f"{meadow_duckweed.NAME}_albedo.png"
    if wanted or not duckweed.exists():
        _, luminance, coverage = meadow_duckweed.write_duckweed()
        print(f"TEXTURE duckweed: mean linear luminance {luminance:.3f}, coverage {coverage:.2f}")
    return atlas_folder


def main():
    material = card_material(make_textures())
    tiles = {}
    for tile in TILES:
        tiles[tile.name] = build_tile(tile, material)
        export_tile(tile.name, tiles[tile.name])
    save_blend(tiles)
    folder = atlas.preview_folder()
    if folder is not None:
        meadow_preview.render_previews(tiles, folder)


main()
