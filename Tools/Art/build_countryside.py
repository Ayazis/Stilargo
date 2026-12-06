"""Builds the countryside pieces (docs/CanalTownArtList.md #23 and #25–#28), concept: city-overview.png.

Fields: `WheatPatch` and `VegetableRows` (4 × 4 m, tileable). Meadow: `WildflowerClump`, `RockA`, `RockB`, `Sheep`.
The wheat is crossed pairs of alpha cards (slot WheatCard) UV-mapped onto the atlas make_wheat_cards.py renders, over a
soil plane; its card normals are bent upward so the field's top shades as one surface. The FBX carries those normals,
so Unity must import normals rather than recalculate them.
Lanes: `FenceSegment` (3 m post-and-rail, tileable along X). Entry markers at the map edges: `Milestone`,
`WaysideShrine` and `TownSign`.
Origin at ground level in the middle of each piece.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_countryside.py -- [--preview <folder>] [--piece Sheep]
"""
import math
import sys
from pathlib import Path

import bmesh
from mathutils import Matrix, Vector

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402

rng = kit.rng
PATCH = 4.0
FENCE_LENGTH = 3.0
TOWN_NAME = "STILARGO"


# ---------------------------------------------------------------- wheat

# The game stretches each 4 m patch to about 8 m across (FieldDressing.cs: PatchModelMetres 4, PatchTargetMetres 8)
# but keeps its height, so card widths, leans and spacing are built at half the size they show in the game.
GAME_STRETCH = 2.0
SOIL_HEIGHT = 0.01  # just above the earth the game lays under the field, so the two don't z-fight
CARD_PAIRS_PER_SQUARE_METRE = 28  # in the game, after the stretch
CARD_HEIGHT = (0.8, 1.1)  # metres from the ground to the top of the card's cell
CARD_LEAN = math.radians(5)  # random tip of a card off vertical
PAIR_ANGLE = math.radians(90)
PAIR_ANGLE_JITTER = math.radians(12)
PLACEMENT_JITTER = 0.45  # of the spacing, so the grid of cards does not show
UP_SHARE = 0.6  # of a card's normal that is the field's surface normal; the rest is the card's own facing

# The wheat-card atlas (make_wheat_cards.py) is 2 x 2 cells of 1 m x 1 m wheat, the ground along each cell's bottom.
# A card shows the part of its cell the stalks fill, a few texels in from the edge so no neighbour bleeds in.
WHEAT_ATLAS_TEXELS = 2048
WHEAT_CELL = 0.5
WHEAT_UV_INSET = 2 / WHEAT_ATLAS_TEXELS
WHEAT_CARD_RECT = (0.03, 0.0, 0.97, 0.99)  # u0, v0, u1, v1 in cell units
DENSE, SPARSE, LEANING, HEAVY = (0, 0), (1, 0), (0, 1), (1, 1)
# How often each cell is used where the field is thin (-1 on the swell below) and where it is lush (+1); in between the
# shares blend, so the field has broad patches of paler, thinner and of deeper golden wheat.
CELL_SHARES_THIN = {DENSE: 0.6, SPARSE: 0.25, LEANING: 0.1, HEAVY: 0.05}
CELL_SHARES_LUSH = {DENSE: 0.45, SPARSE: 0.02, LEANING: 0.08, HEAVY: 0.45}
HEIGHT_SWELL = 0.08  # the wheat is up to this much taller where lush and shorter where thin
# Waves across the patch, (cycles along x, cycles along y, weight): whole cycles per patch, so tiles meet seamlessly.
SWELL_WAVES = ((1, 1, 0.5), (2, -1, 0.3), (1, 3, 0.2))
# Wind and the weight of the ears lay the wheat over in swathes, all the same way; a laid swathe shows the sides of its
# ears and catches the light differently, the sheen that moves over a real field.
WIND = Vector((1.0, 0.35, 0.0)).normalized()  # downwind, in the patch's (unstretched) frame
WIND_WAVES = ((1, -1, 0.6), (2, 1, 0.4))
WIND_LEAN = math.radians(10)  # how far the cards of a fully laid swathe tip downwind
WIND_SHEEN = 0.15  # how far a laid swathe's surface normal turns downwind
WIND_LEANING_SHARE = 0.35  # extra share of the leaning cell in a fully laid swathe

UP = Vector((0.0, 0.0, 1.0))


def wave_sum(waves, phases, x, y):
    """Sum of whole-cycle sine waves over the patch, so the pattern tiles seamlessly; -1..1 if the weights sum to 1."""
    return sum(weight * math.sin(2 * math.pi * (cx * x + cy * y) / PATCH + phase)
               for (cx, cy, weight), phase in zip(waves, phases))


class Spot:
    """What the field is like at one place in the patch: how lush (swell -1..1), how laid by the wind (0..1), and the
    normal of the surface the ears form there."""

    def __init__(self, x, y, swell_phases, wind_phases):
        self.foot = Vector((x, y, 0.0))
        self.swell = wave_sum(SWELL_WAVES, swell_phases, x, y)
        self.laid = 0.5 + 0.5 * wave_sum(WIND_WAVES, wind_phases, x, y)
        step = 0.05
        rise = CARD_HEIGHT[1] * HEIGHT_SWELL / (2 * step)
        swell_at = lambda dx, dy: wave_sum(SWELL_WAVES, swell_phases, x + dx, y + dy)
        slope_x = (swell_at(step, 0) - swell_at(-step, 0)) * rise
        slope_y = (swell_at(0, step) - swell_at(0, -step)) * rise
        swell_normal = Vector((-slope_x, -slope_y, 1.0)).normalized()
        self.surface_normal = (swell_normal + WIND * WIND_SHEEN * self.laid).normalized()

    def pick_cell(self):
        lush = (self.swell + 1) / 2
        shares = {cell: thin * (1 - lush) + CELL_SHARES_LUSH[cell] * lush for cell, thin in CELL_SHARES_THIN.items()}
        shares[LEANING] += WIND_LEANING_SHARE * self.laid
        return rng.choices(list(shares), weights=list(shares.values()))[0]


def wheat_uv(cell, s, t, mirrored):
    """Atlas UV of the card point (s, t), both 0..1 across and up the card."""
    u0, v0, u1, v1 = WHEAT_CARD_RECT
    s = 1 - s if mirrored else s
    inset = lambda value: min(max(value * WHEAT_CELL, WHEAT_UV_INSET), WHEAT_CELL - WHEAT_UV_INSET)
    return (cell[0] * WHEAT_CELL + inset(u0 + (u1 - u0) * s), cell[1] * WHEAT_CELL + inset(v0 + (v1 - v0) * t))


class WheatCards:
    """The patch's wheat cards with their bent normals, kept as their own object until the piece is joined."""

    def __init__(self):
        self.mesh = kit.Mesh()
        self.normals = []
        self.cards = 0

    def card(self, spot, yaw, cell):
        """A vertical card standing at the spot, turned `yaw` about the vertical, tipped downwind as the spot is laid.

        The leaning cell's stalks lean towards the card's +across, so its cards are turned downwind and never mirrored.
        """
        height = rng.uniform(*CARD_HEIGHT) * (1 + HEIGHT_SWELL * spot.swell)
        aspect = (WHEAT_CARD_RECT[2] - WHEAT_CARD_RECT[0]) / (WHEAT_CARD_RECT[3] - WHEAT_CARD_RECT[1])
        across = Vector((math.cos(yaw), math.sin(yaw), 0.0)) * height * aspect / GAME_STRETCH
        tip_azimuth = rng.uniform(0, 2 * math.pi)
        wobble = Vector((math.cos(tip_azimuth), math.sin(tip_azimuth), 0.0)) * math.tan(rng.uniform(0, CARD_LEAN))
        lean = (wobble + WIND * math.tan(WIND_LEAN * spot.laid)) * height
        top = UP * height + lean / GAME_STRETCH
        foot = spot.foot
        corners = [foot - across / 2, foot + across / 2, foot + across / 2 + top, foot - across / 2 + top]
        mirrored = cell != LEANING and rng.random() < 0.5
        uvs = [wheat_uv(cell, s, t, mirrored) for s, t in ((0, 0), (1, 0), (1, 1), (0, 1))]
        facing = Vector((-math.sin(yaw), math.cos(yaw), 0.0)) * rng.choice((-1, 1))
        self.mesh.poly_uv(corners, uvs, "WheatCard", facing)
        bent = (spot.surface_normal * UP_SHARE + facing * (1 - UP_SHARE)).normalized()
        self.normals += [bent] * len(corners)
        self.cards += 1

    def crossed(self, spot):
        """Two cards through the same foot at about right angles, so the wheat has body from every side."""
        cell = spot.pick_cell()
        if cell == LEANING:
            yaw = math.atan2(WIND.y, WIND.x) + rng.uniform(-PAIR_ANGLE_JITTER, PAIR_ANGLE_JITTER)
            partner = DENSE  # turned across the wind, the leaning cell's stalks would lean sideways
        else:
            yaw = rng.uniform(0, math.pi)
            partner = cell
        self.card(spot, yaw, cell)
        self.card(spot, yaw + PAIR_ANGLE + rng.uniform(-PAIR_ANGLE_JITTER, PAIR_ANGLE_JITTER), partner)

    def to_object(self):
        obj = self.mesh.to_object("WheatCards")
        mesh = obj.data
        if len(mesh.vertices) != len(self.normals):
            raise RuntimeError(f"Wheat cards have {len(mesh.vertices)} vertices but {len(self.normals)} normals")
        mesh.shade_smooth()
        mesh.normals_split_custom_set_from_vertices(self.normals)
        print(f"{self.cards} wheat cards, {2 * self.cards} triangles")
        return obj


def build_wheat(parts):
    """Ripe wheat over bare soil: crossed card pairs on a jittered grid, in broad patches of taller and thinner wheat
    and swathes laid over by the wind.

    The field is tiled across whole parcels, so the patch stays a few thousand triangles.
    """
    swell_phases = [rng.uniform(0, 2 * math.pi) for _ in SWELL_WAVES]
    wind_phases = [rng.uniform(0, 2 * math.pi) for _ in WIND_WAVES]
    pairs = CARD_PAIRS_PER_SQUARE_METRE * (PATCH * GAME_STRETCH) ** 2
    per_side = max(1, round(math.sqrt(pairs)))
    spacing = PATCH / per_side
    cards = WheatCards()
    for i in range(per_side):
        for j in range(per_side):
            x = -PATCH / 2 + (i + 0.5 + rng.uniform(-PLACEMENT_JITTER, PLACEMENT_JITTER)) * spacing
            y = -PATCH / 2 + (j + 0.5 + rng.uniform(-PLACEMENT_JITTER, PLACEMENT_JITTER)) * spacing
            cards.crossed(Spot(x, y, swell_phases, wind_phases))
    half = PATCH / 2
    soil = [Vector((-half, -half, SOIL_HEIGHT)), Vector((half, -half, SOIL_HEIGHT)), Vector((half, half, SOIL_HEIGHT)),
            Vector((-half, half, SOIL_HEIGHT))]
    parts.roof.poly(soil, "Soil", UP)
    parts.extra.append(cards.to_object())


# ---------------------------------------------------------------- other pieces

def build_vegetable_rows(parts):
    """Ridged rows of cabbages, each a low faceted dome so whole fields of them stay light (no bevel either)."""
    mesh = parts.roof
    for k in range(5):
        y = -PATCH / 2 + 0.4 + k * 0.8
        mesh.box((0, y, 0.06), (PATCH, 0.45, 0.12), "Soil")
        x = -PATCH / 2 + 0.2
        while x < PATCH / 2 - 0.1:
            base = Vector((x + rng.uniform(-0.03, 0.03), y, 0.12))
            mesh.cylinder(base, base + Vector((0, 0, 0.16)), 0.13, rng.choice(("Greens", "FoliageLight")), segments=6, radius_end=0.06)
            x += 0.35


def build_wildflowers(parts):
    mesh = parts.detail
    for _ in range(60):
        base = Vector((rng.gauss(0, 0.4), rng.gauss(0, 0.4), 0))
        tip = base + Vector((rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), rng.uniform(0.25, 0.55)))
        side = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * 0.015
        mesh.two_sided([base - side, base + side, tip], "Grass", side.cross(tip - base))
    for _ in range(18):
        p = Vector((rng.gauss(0, 0.35), rng.gauss(0, 0.35), rng.uniform(0.3, 0.55)))
        mesh.cylinder(Vector((p.x, p.y, 0)), p, 0.006, "Grass", segments=4)
        mesh.sphere(p, rng.uniform(0.03, 0.045), rng.choice(("FlowerRed", "FlowerWhite", "FlowerPink", "Orange")))


def rock(size, seed_turn):
    def build(parts):
        mesh = parts.stone
        result = bmesh.ops.create_icosphere(mesh.bm, subdivisions=2, radius=1.0, matrix=Matrix.Identity(4))
        for vert in result["verts"]:
            noise = 0.75 + 0.35 * math.sin(vert.co.x * 3.1 + seed_turn) * math.cos(vert.co.y * 2.7 - seed_turn) + rng.uniform(-0.06, 0.06)
            vert.co = Vector((vert.co.x * size[0], vert.co.y * size[1], max(-0.1, vert.co.z) * size[2])) * noise
        mesh._paint(result["verts"], "StoneDark")
        for _ in range(4):
            mesh.sphere((rng.uniform(-size[0], size[0]) * 0.5, rng.uniform(-size[1], size[1]) * 0.5, size[2] * 0.75), 0.08, "Moss")
    return build


def build_sheep(parts):
    mesh = parts.detail
    for x in (-0.3, -0.1, 0.1, 0.3):
        for y in (-0.12, 0.12):
            mesh.sphere((x, y, 0.62 + rng.uniform(-0.03, 0.03)), 0.24, "Wool")
    mesh.sphere((0, 0, 0.78), 0.22, "Wool")
    for x in (-0.3, 0.3):
        for y in (-0.12, 0.12):
            mesh.cylinder((x, y, 0), (x, y, 0.45), 0.035, "BarkDark", segments=6)
    head = Vector((0.6, 0, 0.78))
    mesh.cylinder(Vector((0.42, 0, 0.72)), head, 0.11, "BarkDark", segments=8)
    mesh.cylinder(head, head + Vector((0.18, 0, -0.08)), 0.1, "BarkDark", segments=8, radius_end=0.06)
    for y in (-1, 1):
        mesh.beam(head + Vector((0, y * 0.08, 0.04)), head + Vector((-0.05, y * 0.2, 0.0)), 0.04, "BarkDark")
    mesh.sphere(Vector((0.55, 0, 0.88)), 0.1, "Wool")


def build_fence(parts):
    mesh = parts.detail
    for x in (-FENCE_LENGTH / 2, 0.0, FENCE_LENGTH / 2):
        mesh.beam((x, 0, 0), (x + rng.uniform(-0.02, 0.02), 0, 1.15), 0.12, "Timber")
    for z in (0.45, 0.9):
        mesh.beam((-FENCE_LENGTH / 2, 0.08, z + rng.uniform(-0.03, 0.03)), (FENCE_LENGTH / 2, 0.08, z + rng.uniform(-0.03, 0.03)), 0.08,
                  rng.choice(("Timber", "Wood")))


def build_milestone(parts):
    stone = parts.stone
    stone.box((0, 0, 0.45), (0.5, 0.3, 0.9), "Stone")
    stone.cylinder((-0.25, 0, 0.9), (0.25, 0, 0.9), 0.15, "Stone", segments=12)
    stone.box((0, 0, 0.05), (0.7, 0.5, 0.1), "StoneDark")
    parts.extra.append(kit.text_object(TOWN_NAME, 0.075, Vector((0, -0.155, 0.7)), 0.0, "Iron", extrude=0.004))
    parts.extra.append(kit.text_object("2", 0.2, Vector((0, -0.155, 0.45)), 0.0, "Iron", extrude=0.004))


def build_shrine(parts):
    stone, detail = parts.stone, parts.detail
    stone.box((0, 0, 0.15), (1.0, 1.0, 0.3), "StoneDark")
    stone.box((0, 0, 1.15), (0.7, 0.6, 1.7), "Stone")
    detail.box((0, -0.29, 1.4), (0.42, 0.04, 0.6), "Shade")
    detail.sphere((0, -0.2, 1.3), 0.12, "FlowerWhite", subdivisions=2)
    detail.cylinder((0, -0.2, 1.1), (0, -0.2, 1.22), 0.08, "Terracotta", segments=10)
    roof = kit.Roof(-0.5, -0.45, 0.5, 0.45, 2.0, math.radians(40), "gable", "x")
    kit.build_roof(parts.roof, roof, gutters=False)
    detail.box((0, 0, roof.ridge + 0.4), (0.06, 0.06, 0.6), "Iron")
    detail.box((0, 0, roof.ridge + 0.5), (0.3, 0.05, 0.05), "Iron")
    for x in (-0.25, 0.25):
        detail.sphere((x, -0.6, 0.35), 0.12, "FlowerRed")


def build_town_sign(parts):
    detail = parts.detail
    for x in (-1.0, 1.0):
        detail.beam((x, 0, 0), (x, 0, 2.2), 0.12, "Timber")
    detail.box((0, 0, 1.8), (2.3, 0.06, 0.55), "Wood")
    detail.box((0, -0.035, 1.8), (2.2, 0.02, 0.45), "LinenBlue")
    parts.extra.append(kit.text_object(TOWN_NAME, 0.3, Vector((0, -0.05, 1.8)), 0.0, "Linen", extrude=0.006))
    roof = kit.Roof(-1.3, -0.25, 1.3, 0.25, 2.2, math.radians(35), "gable", "x")
    kit.build_roof(parts.roof, roof, gutters=False)


WHEAT_STAGING = kit.PreviewStaging(ground_material="Grass", gameplay_view=True,
                                   stretch=(GAME_STRETCH, GAME_STRETCH, 1.0), tiles=5, tile_metres=PATCH)
PIECES = {
    "WheatPatch": kit.Piece(build_wheat, staging=WHEAT_STAGING),
    "VegetableRows": kit.Piece(build_vegetable_rows),
    "WildflowerClump": kit.Piece(build_wildflowers),
    "RockA": kit.Piece(rock((0.9, 0.7, 0.6), 0.3)),
    "RockB": kit.Piece(rock((0.5, 0.45, 0.35), 1.7)),
    "Sheep": kit.Piece(build_sheep),
    "FenceSegment": kit.Piece(build_fence),
    "Milestone": kit.Piece(build_milestone),
    "WaysideShrine": kit.Piece(build_shrine),
    "TownSign": kit.Piece(build_town_sign),
}
kit.run_pieces(PIECES, seed=23)
