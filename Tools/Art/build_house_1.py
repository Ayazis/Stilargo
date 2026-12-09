"""Builds "House 1" from ConceptArt/CanalTown/House_1.png and exports it as one FBX plus a .blend for hand tweaking.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_house_1.py -- [--preview <folder>]

The concept: a narrow three-storey brick townhouse, two bays per facade, stone quoins, a mossy stone plinth,
segmental stone window heads with keystones, olive louvred shutters, a balcony with a planter, an arched front door with a
lantern and a "24" plaque, a hipped terracotta roof, a brick chimney and zinc gutters.

Conventions (Blender space, metres): origin at the bottom centre of the footprint, Z up, the front facade faces -Y,
the "right side" of the concept faces +X. Material names are meant to be remapped to HDRP materials in Unity.
"""
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.append(str(Path(__file__).resolve().parent))
import house_bake  # noqa: E402

OUTPUT = Path("Assets/_Project/Art/Models/House1/House1.fbx")

# Option A of docs/aaa-assets-plan.md: the house is built twice, once in full detail as the bake source and once slim,
# and the full detail is baked onto the slim house: the tiled roof into a sheet of its own (73 m2 of tiles at ~220 px/m;
# in the house's sheet they would get half that), everything else but glass, plants and the lamp's glow into the
# house's sheet (see house_bake).
# The dark deck between the tiles keeps a plain material of its own.
ROOF_TILES = ("RoofTile", "RoofTileChannel")
ROOF_BAKE = house_bake.BakeSpec("House1RoofBaked", 2048, only_materials=ROOF_TILES)
BAKE = house_bake.BakeSpec("House1Baked", 4096, ("Glass", "PlantPink", "PlantRed", "LampGlow", "RoofUnder", ROOF_BAKE.name,
                                                 *ROOF_TILES))
# Faces the camera never sees get no room in the baked sheet: those lying flat against a wall (within this many metres)
# and facing into it, like the backs of stones, and those at ground level facing down.
HIDDEN_FACE_TOLERANCE = 0.015
FACING_INTO = -0.9


class Fidelity:
    """Which small detail a build carries as geometry: the detailed build everything, the slim one only the shapes."""

    def __init__(self, is_detailed):
        self.is_detailed = is_detailed

    @property
    def has_edge_breakup(self):
        """Ragged, chipped masonry edges (most of the detailed house's triangles)."""
        return self.is_detailed

    @property
    def has_louvres(self):
        return self.is_detailed

    @property
    def has_core(self):
        """The solid block inside the walls: never seen, so the slim house leaves it out and the bake wastes no space on it."""
        return self.is_detailed

    @property
    def has_plants(self):
        """The scans stay geometry in the exported house; the detailed copy only feeds the bake, so it needs none."""
        return not self.is_detailed

    @property
    def tile_arc_segments(self):
        """Facets across each roof tile's curve: smooth for the bake source, coarse in the game."""
        return TILE_ARC_SEGMENTS if self.is_detailed else SLIM_TILE_ARC_SEGMENTS

    @property
    def has_number(self):
        """The plaque's "24" is baked into the plaque, so only the detailed copy builds it."""
        return self.is_detailed


DETAILED = Fidelity(True)
SLIM = Fidelity(False)
fidelity = DETAILED
BLEND_OUTPUT = Path("Tools/Art/Blend/House1.blend")

WIDTH = 6.8
DEPTH = 7.2
GROUND_STOREY = 3.4
UPPER_STOREY = 3.1
EAVES = GROUND_STOREY + 2 * UPPER_STOREY
CORNICE = 0.3
PLINTH = 0.7
PLINTH_PROUD = 0.09
CORE_INSET = 0.26
BAY_FRACTIONS = (0.29, 0.71)

WINDOW_W = 0.95
GROUND_WINDOW = (0.85, 1.95, 0.1)  # bottom, height to the arch spring, arch rise
UPPER_WINDOW = (0.85, 1.55, 0.09)
# The house's storeys differ like a real townhouse's: a full-height French window with a balcony above the door, and
# smaller attic windows with an almost flat stone head on the top floor.
BALCONY_WINDOW = (0.12, 2.28, 0.09)
TOP_WINDOW = (0.8, 1.1, 0.04)
TOP_WINDOW_NARROWER = 0.1
DOOR = (0.22, 2.15, 0.6)
DOOR_W = 1.2
REVEAL = 0.22
ARCH_THICK = 0.3
SURROUND_PROUD = 0.08  # deep enough for the masonry bevel; the clamp caps a bevel at about half the depth

# Joinery and fittings: rounded just enough to catch a highlight; the overlap clamp keeps thin parts whole.
BEVEL_WIDTH = 0.025
BEVEL_SEGMENTS = 3
# Masonry (quoins, surrounds, arches, plinth, cornice): worn, rounded stone edges wide enough to read from the RTS
# camera, 10 m and more away.
MASONRY_BEVEL_WIDTH = 0.045
MASONRY_BEVEL_SEGMENTS = 3
# Worn stone is irregular: each edge is rounded by its own share of the masonry bevel, each corner sits a little off
# true, and some corners are chipped in. Uniform rounding reads as soap, not stone.
EDGE_WEAR_RANGE = (0.5, 1.0)
CORNER_JITTER = 0.008
CHIP_CHANCE = 0.18
CHIP_DEPTH = (0.02, 0.04)
BEVEL_WEIGHT_LAYER = "bevel_weight_edge"
# After rounding, a fine noise pushes the masonry in and out along its normals: the bevelled edges (where the
# vertices are) break into chips and dips, the big flat faces stay flat.
EDGE_BREAKUP_METRES = 0.035
EDGE_BREAKUP_SCALE = 0.04
# The noise can only move vertices, so hard edges get one about this often along their length before rounding.
EDGE_BREAKUP_SPACING = 0.06
# Shutters hang at the edges of the opening, so the two leaves can close over it; opened, they fold back over the stone
# surround, rest just in front of it, and stand off at their own angle (degrees), as open shutters rarely lie flush.
SHUTTER_OPEN_DEGREES = (5.0, 25.0)
SHUTTER_CLEARANCE = 0.01  # between the opened leaf and the surround stones
SHUTTER_OVERLAP = 0.02  # each leaf is this much wider than half the opening, so closed leaves meet
SHUTTER_BOARD_BACK = 0.0275  # the leaf's back face, measured from its frame in build_shutters
DOORSTEP_BLOCKS = 3
# Window frame layers (metres): outer frame, casement sash, glazing bar widths; panes per casement; how far each
# pane of old glass may tip (degrees).
FRAME_CASING = 0.07
FRAME_SASH = 0.06
FRAME_GLAZING_BAR = 0.032
FRAME_MEETING_GAP = 0.004
FRAME_PANE_HEIGHT = 0.62  # old casements: few, large panes, as many rows as fit about this tall
GLASS_WOBBLE_DEGREES = 1.5
# Each window is lived in differently: its shutters (weights of open, ajar, one leaf closed, both closed) and how far
# its curtains are drawn (share of the window width per side). Picked from look_rng, so the house stays the same.
SHUTTER_STATES = {"open": 0.55, "ajar": 0.15, "one_closed": 0.15, "closed": 0.15}
SHUTTER_AJAR_DEGREES = (60.0, 110.0)
SHUTTER_CLOSED_DEGREES = (176.0, 179.5)
CURTAIN_DRAPE = (0.12, 0.5)
# Pleated curtains (slot: weight; None = no curtain): a fold every CURTAIN_FOLD metres, CURTAIN_FOLD_DEPTH deep.
CURTAINS = {None: 0.2, "Curtain": 0.55, "CurtainRed": 0.25}
CURTAIN_FOLD = 0.06
CURTAIN_FOLD_DEPTH = 0.025
# Behind the glass a dark room, just in front of the house's solid core, so the glass shows curtains and depth.
INTERIOR_DEPTH = 0.215
GLASS_PREVIEW_OPACITY = 0.45
# Shutter paint per window (slot: weight): fresh green, faded, sun-bleached grey, or bare wood with the paint gone.
SHUTTER_PAINTS = {"Shutter": 0.5, "ShutterFaded": 0.2, "ShutterBleached": 0.2, "ShutterBare": 0.1}
# Window frame paint per window (slot: weight): chipped off-white, green like the shutters, or bare brown wood.
FRAME_PAINTS = {"Frame": 0.45, "FrameGreen": 0.3, "FrameBrown": 0.25}
# How many windows (never the balcony's) are bricked up, broken, or have lost their shutters.
BRICKED_UP_WINDOWS = 1
BROKEN_WINDOWS = 2
SHUTTERLESS_WINDOWS = 2
INFILL_RECESS = 0.03  # a bricked-up window's infill sits this far behind the wall face
BROKEN_PANE_KEEP = 0.45  # share of a broken window's panes still in place
# Cracks step up (or down) through the brick joints from a damaged window: one course high and one or two half
# bricks across per step, tapering from the widest to the narrowest width (metres).
CRACK_STEPS = (9, 15)
CRACK_COURSE = 0.075
CRACK_HALF_BRICK = 0.11
CRACK_WIDTH = (0.015, 0.045)
CRACK_FALLEN_BRICK = 0.3  # chance per step that a brick beside the crack has fallen out
CRACK_BRICK = (0.2, 0.06)  # a fallen brick's gap (along, up)
CRACK_CLEARANCE = 0.75  # cracks stay this far from the corners (the quoins) and off the plinth and cornice
CRACK_PROUD = 0.003
CRACK_START_OUT = 0.4  # beyond the opening's edge, clear of its stone surround
CRACK_DOWN_CHANCE = 0.5  # chance a damaged window also has a crack running down from its sill
# Balcony: a stone slab on stepped corbels with an iron railing (metres), wide enough that the opened shutters fold
# back inside the railing with this much room to spare.
BALCONY_SHUTTER_ROOM = 0.12
BALCONY_PLANTER_GAP = 0.03  # between the railing and the planter hooked over it
BALCONY_PLANTER_RISE = 0.03  # the planter's top above the rail
BALCONY_PLANTER_INSET = 0.25  # each end of the planter short of the balcony's ends
BALCONY_DEPTH = 0.6
BALCONY_SLAB = 0.12
BALCONY_RAIL_HEIGHT = 0.95
BALCONY_BAR_SPACING = 0.12
LOOK_SEED = 5
look_rng = random.Random(LOOK_SEED)
# Old roofs settle between the rafters: each face dips by up to this much in its middle (metres; below ROOF_COVER so
# the tiles never meet the deck), on a grid of this many cells along the eave and up the slope.
ROOF_SAG = (0.025, 0.05)
ROOF_SAG_GRID = (12, 8)
WELD_DISTANCE = 1e-5
DOORSTEP_SETTLE = 0.012  # each step block has sunk or lifted by up to this much
# Its own stream, so wearing the stones doesn't shift the random choices of the parts built after them (roof tiles).
WEAR_SEED = 7
wear_rng = random.Random(WEAR_SEED)
# The masonry wear's own stream: only the detailed build splits the stone's edges, which draws on it, so it must not
# shift the draws of the parts built after it (roof sag, plants) between the two builds.
BLOCK_SEED = 9
DEBRIS_SEED = 13
debris_rng = random.Random(DEBRIS_SEED)
# Soil and grit piled against the foot of the walls, so the house doesn't meet the street along one clean line: this
# many lumps per metre of wall, each this wide (along, out) and tall (metres), up to this far out from the plinth.
DEBRIS_PER_METRE = 22
DEBRIS_LUMP_WIDTH = (0.08, 0.3)
DEBRIS_LUMP_HEIGHT = (0.008, 0.03)
DEBRIS_REACH = 0.2
DEBRIS_GRIT_SHARE = 0.25
# The debris is ground, not wall: it takes no damp band (it would turn black against the street).
GROUND_MATERIALS = ("Soil", "Grit")
# Splash-back and damp darken the foot of every wall up to about this height (metres), raggedly, in the bake source.
DAMP_HEIGHT = 0.35
DAMP_DARKENING = 0.45
# Moss on the plinth's ledge grows as low, spreading cushions: (along the wall, out, tall) as shares of a drawn size,
# a quarter sunk into the stone.
MOSS_CUSHION_SHAPE = (4.0, 2.2, 1.0)
MOSS_CUSHION_SINK = 0.25
block_rng = random.Random(BLOCK_SEED)
BEVEL_ANGLE = math.radians(50)  # bevels boxes, leaves the rounder leaves, flowers and pipes alone
# Edges sharper than this keep a hard crease; gentler ones (round tiles, pipes, arches) are shaded smooth.
SMOOTH_ANGLE = math.radians(50)
STONE_JITTER = 0.012
# Gap between masonry blocks: wide enough that the rough edges don't close it and blocks don't merge into a strip.
MORTAR_JOINT = 0.03
# Each block sits in a mortar bed this share of its depth, so a joint reads as mortar set back from the stone face,
# not as a slit into the wall.
MORTAR_BED_SHARE = 0.55

ROOF_PITCH = math.radians(34)
OVERHANG = 0.4
ROOF_COVER = 0.06  # the tiled surface sits this far above the roof deck
# The detailed build lays every tile, Roman style: rows of concave channel tiles with convex covers over their joints,
# each course lapping the one below. The slim build lays the same tiles with coarser curves, and the roof bake
# (ROOF_BAKE) carries the detailed tiles' colour and roundness onto them. Metres; "across" runs along the eave,
# heights are off a sagging reference sheet at ROOF_COVER.
TILE_PITCH = 0.21  # from one cover row to the next
TILE_LENGTH = 0.45  # down the slope
TILE_EXPOSURE = 0.36  # each course starts this far up the slope from the one below
TILE_EAVE_OVERHANG = 0.03  # the first course reaches past the eave line
COVER_RADIUS = 0.065
COVER_BASE = -0.03
CHANNEL_RADIUS = 0.1
CHANNEL_HALF_ARC = math.radians(55)
CHANNEL_RIM = -0.005
TILE_ARC_SEGMENTS = 6
# The slim build's tiles: few enough facets to keep the roof light (about 12 triangles a tile), and their chords stay
# within a centimetre of the detailed arcs, well inside the bake's reach.
SLIM_TILE_ARC_SEGMENTS = 3
TILE_THICKNESS = 0.015
TILE_DECK_DEPTH = 0.055  # the deck under the tiles, below the channels' bottoms and within the bake's reach
TILE_TOE_LIFT = 0.012  # a tile's lower end rests on the course below
SHORTEST_TILE = 0.1  # tiles cut shorter than this at a hip are left out
TILE_SHIFT = (0.01, 0.015, 0.005)  # random offset per tile: across, down the slope, up
TILE_TWIST_DEGREES = 1.5
SLIPPED_TILE_CHANCE = 0.015
SLIPPED_TILE_DROP = 0.07
TILE_SEED = 17
tile_rng = random.Random(TILE_SEED)

CHIMNEY_XY = (1.5, -1.9)

MATERIALS = {
    "Mortar": (0.6, 0.55, 0.47),
    "Brick": (1.0, 0.97, 0.94),
    "Stone": (0.95, 0.93, 0.88),
    "StoneDark": (0.84, 0.8, 0.72),
    "Moss": (0.9, 0.92, 0.85),
    "RoofTileC": (1.0, 1.0, 1.0),
    "RoofUnder": (0.25, 0.1, 0.06),
    "Zinc": (0.55, 0.57, 0.58),
    "Glass": (0.04, 0.05, 0.06),
    "Frame": (0.95, 0.93, 0.88),
    "Shutter": (1.0, 0.92, 0.55),
    "Curtain": (0.75, 0.72, 0.64),
    "Wood": (0.75, 0.7, 0.65),
    "Iron": (0.05, 0.05, 0.05),
    "Terracotta": (0.55, 0.32, 0.18),
    "Plaque": (0.8, 0.79, 0.75),
    "LampGlow": (1.0, 0.7, 0.35),
    "StoneGrime": (0.7, 0.65, 0.56),
    "ShutterFaded": (1.0, 1.0, 0.72),
    "BoxWood": (0.9, 0.82, 0.72),
    "Interior": (0.03, 0.025, 0.02),
    "CurtainRed": (0.42, 0.13, 0.1),
    "BrickInfill": (0.86, 0.8, 0.76),
    "Crack": (0.04, 0.035, 0.03),
    "ShutterBleached": (0.95, 0.95, 0.93),
    "ShutterBare": (0.95, 0.93, 0.9),
    "FrameGreen": (0.85, 0.9, 0.85),
    "Soil": (0.92, 0.86, 0.78),
    "Grit": (0.95, 0.92, 0.86),
    "FrameBrown": (1.0, 0.95, 0.9),
    # Colour comes from BLOCK_PALETTES and MOSS_COVER for these.
    "MossClump": (1.0, 1.0, 1.0),
    "RoofTile": (1.0, 1.0, 1.0),
    "RoofTileChannel": (1.0, 1.0, 1.0),
}
# Scanned CC0 textures (Poly Haven) under Assets/_Project/Art/Textures, with the metres one tile covers.
# Unity applies the same sets in House1Assets; here they only make the .blend and previews honest.
TEXTURES = {
    "Brick": ("brick_4", 1.05),
    "Stone": ("worn_rock_natural_01", 2.0),
    "StoneDark": ("worn_rock_natural_01", 2.0),
    "StoneGrime": ("worn_rock_natural_01", 2.0),
    # Mossy stones are the same worn stone with moss grown over part of them (MOSS_COVER), not a separate scan.
    "Moss": ("worn_rock_natural_01", 2.0),
    "MossClump": ("rock_pitted_mossy", 0.5),
    "RoofTile": ("weathered_grime", 0.8),
    "RoofTileChannel": ("weathered_grime", 0.8),
    # As HouseMaterialLook.Plastered (Unity's mortar before the bake): the plaster scan under the mortar colour.
    "Mortar": ("white_plaster_rough_01", 2.5),
    # As HouseMaterialLook.Weathered (their Unity looks before the bake): blotchy dirt and run-off under the colour.
    "RoofTileC": ("weathered_grime", 2.5),
    "Zinc": ("weathered_grime", 2.5),
    "Terracotta": ("weathered_grime", 2.5),
    "BrickInfill": ("brick_4", 1.05),
    "ShutterBleached": ("distressed_painted_planks", 1.5),
    "ShutterBare": ("weathered_planks", 1.5),
    "Frame": ("distressed_painted_planks", 2.5),
    "Soil": ("farm_soil", 1.0),
    "Grit": ("worn_rock_natural_01", 0.5),
    "FrameGreen": ("green_rough_planks", 2.5),
    "FrameBrown": ("weathered_planks", 2.5),
    "Wood": ("weathered_planks", 2.0),
    "BoxWood": ("worn_planks", 1.4),
    "Shutter": ("green_rough_planks", 1.5),
    "ShutterFaded": ("green_rough_planks", 1.5),
}
TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
# Large-scale dirt and run-off over every scanned set above (Tools/Art/make_wear_detail_map.py); Unity lays the same
# map over House 1's worn materials as an HDRP detail map at this size.
WEAR_DETAIL = TEXTURE_ROOT / "wear_detail" / "wear_detail.png"
WEAR_METRES_PER_TILE = 5.0

# No two stones or tiles came out of the quarry or kiln alike: each block (Cycles' random value per mesh island) gets
# its own colour from a palette (position 0-1: colour, multiplied over the scan) and its own patch of the scan.
STONE_PALETTE = ((0.0, (0.72, 0.74, 0.76)), (0.3, (1.0, 0.98, 0.94)), (0.6, (1.0, 0.88, 0.72)), (0.85, (0.8, 0.74, 0.64)),
                 (1.0, (0.6, 0.58, 0.54)))
# Linear clay colours over weathered_grime (mean albedo ~0.74): bright orange, common, brown, sun-bleached, sooty.
TILE_PALETTE = ((0.0, (0.55, 0.18, 0.07)), (0.3, (0.48, 0.19, 0.09)), (0.55, (0.34, 0.15, 0.08)),
                (0.8, (0.54, 0.3, 0.19)), (1.0, (0.25, 0.12, 0.08)))
BLOCK_PALETTES = {"Stone": STONE_PALETTE, "StoneDark": STONE_PALETTE, "StoneGrime": STONE_PALETTE, "Moss": STONE_PALETTE,
                  "RoofTile": TILE_PALETTE, "RoofTileChannel": TILE_PALETTE, "RoofTileC": TILE_PALETTE}
# The stone scan alone is saturated ochre (mean linear 0.40, 0.28, 0.15); limestone reads greyer.
BLOCK_SATURATION = {"Stone": 0.7, "StoneDark": 0.7, "StoneGrime": 0.7, "Moss": 0.7}
BLOCK_SCAN_SHIFT = (0.37, 0.61, 0.83)  # scan tiles each block's patch is shifted by, per unit of its random value
# Moss grows in patches where stone stays damp: (share of the surface, full below this height, gone above this one,
# metres), with more on faces that look up. The roof's moss gathers towards the eaves, most in the channels.
MOSS_COVER = {"Moss": (0.9, 0.0, 1.2), "StoneGrime": (0.3, 0.0, 1.0),
              "RoofTile": (0.15, EAVES, EAVES + 0.9), "RoofTileChannel": (0.4, EAVES, EAVES + 1.5)}
MOSS_COLOURS = ((0.06, 0.08, 0.025), (0.19, 0.23, 0.06))  # shaded and sunlit cushion (linear albedo)
MOSS_PATCH_SCALE = 3.5  # noise scale over metres: patches a hand or two across
MOSS_EDGE = 0.05  # how soft a patch's edge is (noise units)
# Tiles shade each other where they overlap and between the barrels. The slim tiles' occlusion pass catches the
# broad shade; this darkens the fine creases it can't see (the detailed arcs and lips) in the baked colour.
TILE_CAVITY_METRES = 0.08
TILE_CAVITY_STRENGTH = 0.5

# Scanned Poly Haven periwinkle (CC0): six photo-textured plants. Tools/Art/make_flower_textures.py makes the HDRP sets,
# including a copy with geranium-red petals. Material names must match House1Assets.
PLANT_SOURCE = Path("Tools/Art/Sources/periwinkle_plant/periwinkle_plant_2k.gltf")
PLANT_MATERIALS = {"PlantPink": "periwinkle_plant", "PlantRed": "periwinkle_plant_red"}
UPRIGHT_PLANTS = 24
HANGING_PLANTS = 14
PLANT_SCALE = (1.1, 1.6)
PLANT_SINK = 0.12  # plants start below the soil so their bare lower stems are hidden
# Trailing plants spill over the box's front lip and hang down its face: rooted this far in front of it, mostly
# pointing down (outward share of their axis), smaller than the upright ones, cut off this far below the box.
HANGING_OUT = 0.03
HANGING_LEAN = (0.15, 0.35)
HANGING_SCALE = 0.75
HANGING_MAX_DROP = 0.35
# Nothing may show behind the box's front below the soil: not inside the box, not under it, not just past its ends.
BOX_CLIP_END_MARGIN = 0.3
PLANT_DECIMATE = 0.22  # the scans are dense; at window-box distance a fifth of the triangles reads the same

BOX_DEPTH = 0.24
BOX_HEIGHT = 0.22
SOIL_TOP = 0.21  # above the box bottom

window_boxes = []  # every FlowerBox, planted once the house mesh is built


class FlowerBox:
    """Where a flower box stands: its facade, centre along it (s), bottom height, half length and centre depth."""

    def __init__(self, side, s, base, half_length, depth):
        self.side = side
        self.s = s
        self.base = base
        self.half_length = half_length
        self.depth = depth

    @property
    def front(self):
        return self.depth + BOX_DEPTH / 2

MATERIAL_INDEX = {name: index for index, name in enumerate(MATERIALS)}

RNG_SEED = 24
rng = random.Random(RNG_SEED)


# ---------------------------------------------------------------- mesh helpers

class Mesh:
    """One bmesh with a material index per face."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def poly(self, corners, material, facing):
        """A single-sided face; it is flipped if needed so its visible side looks along `facing`.

        Unity culls back faces, so every open face must be wound towards where it is seen from.
        """
        face = self.bm.faces.new([self.bm.verts.new(c) for c in corners])
        face.material_index = MATERIAL_INDEX[material]
        face.normal_update()
        if face.normal.dot(Vector(facing)) < 0:
            face.normal_flip()

    def poly_uv(self, corners, uvs, material, facing):
        """Like poly, with a UV (in metres) per corner for UV-mapped materials."""
        verts = [self.bm.verts.new(c) for c in corners]
        uv_of = dict(zip(verts, uvs))
        face = self.bm.faces.new(verts)
        face.material_index = MATERIAL_INDEX[material]
        face.normal_update()
        if face.normal.dot(Vector(facing)) < 0:
            face.normal_flip()
        for loop in face.loops:
            loop[self.uv].uv = uv_of[loop.vert]
        return face

    def tile(self, rows, material, facings, downhill):
        """A curved tile as one piece: its top surface between the lower and upper end's cross-sections (facings: the
        visible side of each strip) and the edge at its lower end, down to the underside's cross-section."""
        low, high, under = ([self.bm.verts.new(c) for c in row] for row in rows)
        for i, facing in enumerate(facings):
            self._face([low[i], low[i + 1], high[i + 1], high[i]], material, facing)
            self._face([low[i], under[i], under[i + 1], low[i + 1]], material, downhill)

    def _face(self, verts, material, facing):
        face = self.bm.faces.new(verts)
        face.material_index = MATERIAL_INDEX[material]
        face.normal_update()
        if face.normal.dot(Vector(facing)) < 0:
            face.normal_flip()

    def weld(self, faces):
        """Joins the faces' corners that meet, so a surface built cell by cell shades as one smooth sheet."""
        verts = list({v for face in faces for v in face.verts})
        bmesh.ops.remove_doubles(self.bm, verts=verts, dist=WELD_DISTANCE)

    def hexahedron(self, front, back, material):
        """Two matching quads (counter-clockwise seen from the front) joined into a closed block."""
        v = [self.bm.verts.new(c) for c in list(front) + list(back)]
        for ids in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)):
            face = self.bm.faces.new([v[i] for i in ids])
            face.material_index = MATERIAL_INDEX[material]
            face.normal_update()
            centre = sum((v[i].co for i in ids), Vector()) / 4
            middle = sum((x.co for x in v), Vector()) / 8
            if face.normal.dot(centre - middle) < 0:
                face.normal_flip()

    def box(self, centre, size, material):
        c = Vector(centre)
        h = Vector(size) / 2
        corner = lambda sx, sy, sz: c + Vector((sx * h.x, sy * h.y, sz * h.z))
        front = [corner(-1, -1, -1), corner(1, -1, -1), corner(1, -1, 1), corner(-1, -1, 1)]
        back = [corner(-1, 1, -1), corner(1, 1, -1), corner(1, 1, 1), corner(-1, 1, 1)]
        self.hexahedron(front, back, material)

    def cylinder(self, start, end, radius, material, segments=8):
        start, end = Vector(start), Vector(end)
        axis = end - start
        rotation = axis.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
        matrix = Matrix.Translation((start + end) / 2) @ rotation
        result = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=radius,
                                       depth=axis.length, matrix=matrix)
        self._paint(result["verts"], material)

    def lump(self, centre, size, material):
        """A squashed icosphere of size (x, y, z), for soil and pebbles."""
        matrix = Matrix.Translation(centre) @ Matrix.Diagonal((*size, 1.0))
        result = bmesh.ops.create_icosphere(self.bm, subdivisions=1, radius=0.5, matrix=matrix)
        self._paint(result["verts"], material)

    def sphere(self, centre, radius, material):
        result = bmesh.ops.create_icosphere(self.bm, subdivisions=1, radius=radius, matrix=Matrix.Translation(centre))
        self._paint(result["verts"], material)

    def _paint(self, verts, material):
        for face in {f for v in verts for f in v.link_faces}:
            face.material_index = MATERIAL_INDEX[material]

    def wear_blocks(self):
        """Knocks every block off true and gives each of its hard edges its own wear (read by a weighted bevel)."""
        for island in self._islands():
            if self._is_mortar(island[0].link_faces[0]):
                continue
            centre = sum((v.co for v in island), Vector()) / len(island)
            for vert in island:
                vert.co += Vector([block_rng.uniform(-CORNER_JITTER, CORNER_JITTER) for _ in range(3)])
            if block_rng.random() < CHIP_CHANCE:
                chipped = block_rng.choice(island)
                chipped.co += (centre - chipped.co).normalized() * block_rng.uniform(*CHIP_DEPTH)
        if fidelity.has_edge_breakup:
            self._split_hard_edges()
        weights = self.bm.edges.layers.float.get(BEVEL_WEIGHT_LAYER) or self.bm.edges.layers.float.new(BEVEL_WEIGHT_LAYER)
        for edge in self.bm.edges:
            edge[weights] = block_rng.uniform(*EDGE_WEAR_RANGE) if self._is_hard(edge) else 0.0

    @staticmethod
    def _is_mortar(face):
        return face.material_index == MATERIAL_INDEX["Mortar"]

    @classmethod
    def _is_hard(cls, edge):
        """A stone edge sharp enough to wear; mortar beds stay plain, as they only fill the joints."""
        angle = edge.calc_face_angle(None)
        return angle is not None and angle >= BEVEL_ANGLE and not any(cls._is_mortar(face) for face in edge.link_faces)

    def _split_hard_edges(self):
        """Vertices along every hard edge, so the edge breakup has something to push in and out."""
        by_cuts = {}
        for edge in self.bm.edges:
            cuts = int(edge.calc_length() / EDGE_BREAKUP_SPACING)
            if cuts > 0 and self._is_hard(edge):
                by_cuts.setdefault(cuts, []).append(edge)
        for cuts, edges in by_cuts.items():
            bmesh.ops.subdivide_edges(self.bm, edges=edges, cuts=cuts)

    def _islands(self):
        """The mesh's separate pieces (each block is its own), as lists of vertices."""
        seen, islands = set(), []
        for start in self.bm.verts:
            if start in seen:
                continue
            island, stack = [], [start]
            seen.add(start)
            while stack:
                vert = stack.pop()
                island.append(vert)
                for edge in vert.link_edges:
                    other = edge.other_vert(vert)
                    if other not in seen:
                        seen.add(other)
                        stack.append(other)
            islands.append(island)
        return islands

    def to_object(self, name, bevel=0.0, segments=BEVEL_SEGMENTS, limit="ANGLE", breakup=0.0):
        self._shade_smooth_with_creases()
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        for material in MATERIALS:
            obj.data.materials.append(bpy.data.materials[material])
        if bevel > 0.0:
            modifier = obj.modifiers.new("Bevel", "BEVEL")
            modifier.width = bevel
            modifier.segments = segments
            # "ANGLE": every edge sharper than BEVEL_ANGLE alike; "WEIGHT": each edge by its own wear (wear_blocks).
            modifier.limit_method = limit
            modifier.angle_limit = BEVEL_ANGLE
            modifier.use_clamp_overlap = True
            # Rounded bevels between flat faces: the bevel shades smooth, the faces either side stay flat.
            modifier.harden_normals = breakup == 0.0
        if breakup > 0.0:
            add_edge_breakup(obj, breakup)
        return obj

    def _shade_smooth_with_creases(self):
        """Flat shading makes every part a hard-edged block; smooth shading with creases keeps boxes boxy."""
        for face in self.bm.faces:
            face.smooth = True
        for edge in self.bm.edges:
            angle = edge.calc_face_angle(None)
            edge.smooth = angle is not None and angle < SMOOTH_ANGLE


def add_edge_breakup(obj, metres):
    """Noise along the normals breaks up the bevelled edges; weighted normals then keep the big faces flat."""
    texture = bpy.data.textures.new(f"{obj.name}Breakup", type="CLOUDS")
    texture.noise_scale = EDGE_BREAKUP_SCALE
    texture.noise_depth = 2
    displace = obj.modifiers.new("Breakup", "DISPLACE")
    displace.texture = texture
    displace.texture_coords = "GLOBAL"
    displace.direction = "NORMAL"
    displace.strength = metres
    displace.mid_level = 0.5
    weighted = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    weighted.mode = "FACE_AREA"
    weighted.keep_sharp = True


class Side:
    """A facade in its own frame: s runs along the wall from its left corner, h is height, d sticks outwards."""

    def __init__(self, index, origin, along, outward, length):
        self.index = index
        self.origin = Vector(origin)
        self.along = Vector(along)
        self.outward = Vector(outward)
        self.length = length

    def point(self, s, h, d):
        return self.origin + self.along * s + self.outward * d + Vector((0, 0, h))

    def box(self, mesh, s, h, d, size, material):
        """size = (along, up, out) around the local centre (s, h, d); square to this frame, so it turns with it."""
        hs, hh, hd = size[0] / 2, size[1] / 2, size[2] / 2
        front = [self.point(s - hs, h - hh, d + hd), self.point(s + hs, h - hh, d + hd),
                 self.point(s + hs, h + hh, d + hd), self.point(s - hs, h + hh, d + hd)]
        back = [self.point(s - hs, h - hh, d - hd), self.point(s + hs, h - hh, d - hd),
                self.point(s + hs, h + hh, d - hd), self.point(s - hs, h + hh, d - hd)]
        mesh.hexahedron(front, back, material)

    def swung(self, s, d, sign, angle):
        """A frame hinged at (s, d) on this facade: its s runs away from the hinge (sign -1: to the left) and it is
        turned off the wall by angle (radians), like a shutter swung not quite flat."""
        away = self.along * sign
        along = away * math.cos(angle) + self.outward * math.sin(angle)
        outward = self.outward * math.cos(angle) - away * math.sin(angle)
        return Side(self.index, self.point(s, 0.0, d), along, outward, self.length)

    def quad(self, mesh, s0, s1, h0, h1, d, material):
        mesh.poly([self.point(s0, h0, d), self.point(s1, h0, d), self.point(s1, h1, d), self.point(s0, h1, d)], material, self.outward)

    def block(self, mesh, outline, d0, d1, material):
        """Extrude a four-point (s, h) outline from depth d0 to d1."""
        front = [self.point(s, h, d1) for s, h in outline]
        back = [self.point(s, h, d0) for s, h in outline]
        mesh.hexahedron(front, back, material)


FRONT, RIGHT, BACK, LEFT = range(4)


def sides():
    w, d = WIDTH / 2, DEPTH / 2
    return [
        Side(FRONT, (-w, -d, 0), (1, 0, 0), (0, -1, 0), WIDTH),
        Side(RIGHT, (w, -d, 0), (0, 1, 0), (1, 0, 0), DEPTH),
        Side(BACK, (w, d, 0), (-1, 0, 0), (0, 1, 0), WIDTH),
        Side(LEFT, (-w, d, 0), (0, -1, 0), (-1, 0, 0), DEPTH),
    ]


# ---------------------------------------------------------------- facade layout

def jamb_width(course):
    return 0.2 if course % 2 == 0 else 0.32


class Opening:
    """A window or door with a segmental (or round) arch head."""

    def __init__(self, s, spec, width, kind, balcony=False):
        self.s = s
        self.bottom, self.height, self.rise = spec
        self.width = width
        self.kind = kind
        self.balcony = balcony
        # How the window has fared and is kept; assign_window_looks sets these for the house as a whole.
        self.fate = "whole"
        self.has_shutters = True
        self.paint = "Shutter"
        self.curtain = "Curtain"
        self.frame = "Frame"
        half = width / 2
        self.radius = (half * half + self.rise * self.rise) / (2 * self.rise)
        self.centre_h = self.spring + self.rise - self.radius

    left = property(lambda self: self.s - self.width / 2)
    right = property(lambda self: self.s + self.width / 2)
    spring = property(lambda self: self.bottom + self.height)
    top = property(lambda self: self.spring + self.rise)

    def arc(self, radius, count):
        """Points from the left spring to the right spring on a circle around the arch centre."""
        half_angle = math.asin(min(1.0, (self.width / 2) / self.radius))
        if self.rise >= self.width / 2 - 1e-6:
            half_angle = math.pi / 2
        start, end = math.pi / 2 + half_angle, math.pi / 2 - half_angle
        result = []
        for k in range(count + 1):
            a = start + (end - start) * k / count
            result.append((self.s + math.cos(a) * radius, self.centre_h + math.sin(a) * radius, a))
        return result

    def jamb_courses(self):
        """(bottom, top, width) of the alternating stone blocks up each jamb."""
        count = max(2, round(self.height / 0.32))
        step = self.height / count
        return [(self.bottom + k * step, self.bottom + (k + 1) * step, jamb_width(k)) for k in range(count)]

    def covers(self, s, h):
        """True where the stone surround (or the hole) hides the brickwork."""
        if h < self.bottom - 0.14 or h > self.top + ARCH_THICK + 0.12:
            return False
        if h <= self.spring:
            for bottom, top, width in self.jamb_courses():
                if bottom - 0.02 <= h <= top + 0.02 and self.left - width <= s <= self.right + width:
                    return True
            sill = self.kind != "door" and h < self.bottom and abs(s - self.s) < self.width / 2 + 0.3
            return sill
        dist = math.hypot(s - self.s, h - self.centre_h)
        key = 0.1 if abs(s - self.s) < 0.12 else 0.0
        return dist < self.radius + ARCH_THICK + key and abs(s - self.s) < self.width / 2 + 0.36


def openings(side):
    result = []
    for k, fraction in enumerate(BAY_FRACTIONS):
        s = side.length * fraction
        if side.index == FRONT and k == 1:
            result.append(Opening(s, DOOR, DOOR_W, "door"))
        else:
            result.append(Opening(s, GROUND_WINDOW, WINDOW_W + 0.1, "window"))
        has_balcony = side.index == FRONT and k == 1
        bottom, height, rise = BALCONY_WINDOW if has_balcony else UPPER_WINDOW
        result.append(Opening(s, (GROUND_STOREY + bottom, height, rise), WINDOW_W, "window", has_balcony))
        bottom, height, rise = TOP_WINDOW
        result.append(Opening(s, (GROUND_STOREY + UPPER_STOREY + bottom, height, rise), WINDOW_W - TOP_WINDOW_NARROWER, "window"))
    return result


def quoin_course_width(course):
    return 0.6 if course % 2 == 0 else 0.34


QUOIN_COURSE = 0.34


def owns_corners(side):
    """Front and back run past the corners; the sides stop flush against them.

    If both facades ran past a corner, each block's end face would lie in the other's front face and z-fight.
    """
    return side.index in (FRONT, BACK)


def corner_overrun(side, proud):
    return proud if owns_corners(side) else 0.0


def quoin_width_at(side, h):
    if h < PLINTH:
        return 0.0
    return quoin_course_width(int((h - PLINTH) / QUOIN_COURSE) + side.index)


# ---------------------------------------------------------------- weathering

def lowness(h):
    """1 at the ground fading to 0 at 3 m: splash-back, damp and moss gather low on the wall."""
    return max(0.0, 1.0 - h / 3.0)


def stone_material(h):
    roll = rng.random()
    if roll < 0.4 * lowness(h):
        return "Moss"
    if roll < 0.25 + 0.35 * lowness(h):
        return "StoneGrime"
    return "Stone" if rng.random() > 0.15 else "StoneDark"


def in_opening_column(holes, s, h0, h1):
    return any(o.left - 0.4 < s < o.right + 0.4 and h0 < o.top + ARCH_THICK and h1 > o.bottom - 0.2 for o in holes)


def build_debris(mesh, side, holes):
    """Soil and grit piled against the plinth, half sunk into the street, so the wall meets the ground along a ragged
    edge. None in front of the door, where the step stands."""
    doors = [o for o in holes if o.kind == "door"]
    for _ in range(int(side.length * DEBRIS_PER_METRE)):
        s = debris_rng.uniform(-PLINTH_PROUD, side.length + PLINTH_PROUD)
        along, out = debris_rng.uniform(*DEBRIS_LUMP_WIDTH), debris_rng.uniform(*DEBRIS_LUMP_WIDTH)
        height = debris_rng.uniform(*DEBRIS_LUMP_HEIGHT)
        d = PLINTH_PROUD + debris_rng.uniform(-0.02, DEBRIS_REACH) * debris_rng.random()
        material = "Grit" if debris_rng.random() < DEBRIS_GRIT_SHARE else "Soil"
        if any(door.left - 0.4 < s < door.right + 0.4 for door in doors):
            continue
        centre = side.point(s, 0.0, d)
        world_size = side.along * along + side.outward * out
        mesh.lump(centre, (abs(world_size.x) + 0.01, abs(world_size.y) + 0.01, height * 2), material)


def build_weathering(mesh, side, holes):
    """Moss cushions on the ledge of the plinth, flattened against the stone; dirt and run-off come from the bake."""
    for _ in range(rng.randint(10, 16)):
        s = rng.uniform(0.1, side.length - 0.1)
        if in_opening_column(holes, s, 0.0, PLINTH + 0.1):
            continue
        out = rng.uniform(0.02, 0.06)
        size = rng.uniform(0.03, 0.07)
        along, across, tall = (size * share for share in MOSS_CUSHION_SHAPE)
        world_size = side.along * along + side.outward * across
        mesh.lump(side.point(s, PLINTH + tall * MOSS_CUSHION_SINK, out),
                  (abs(world_size.x) + 0.01, abs(world_size.y) + 0.01, tall), "MossClump")


# ---------------------------------------------------------------- walls

def build_core(mesh):
    if not fidelity.has_core:
        return
    inset = 2 * CORE_INSET
    mesh.box((0, 0, EAVES / 2), (WIDTH - inset, DEPTH - inset, EAVES), "Mortar")


def build_wall(mesh, masonry, side, holes):
    build_backing(mesh, side, holes)
    build_plinth(masonry, side, holes)
    build_debris(mesh, side, holes)
    build_weathering(mesh, side, holes)
    build_quoins(masonry, side)
    build_cornice(masonry, side)


def build_backing(mesh, side, holes):
    """The brick face of the wall (a scanned brick texture), cut around every opening so windows stay recessed."""
    xs = sorted({0.0, side.length} | {o.left for o in holes} | {o.right for o in holes})
    zs = sorted({0.0, EAVES} | {o.bottom for o in holes} | {o.top for o in holes})
    for s0, s1 in zip(xs, xs[1:]):
        for h0, h1 in zip(zs, zs[1:]):
            sc, hc = (s0 + s1) / 2, (h0 + h1) / 2
            if not any(o.left < sc < o.right and o.bottom < hc < o.top for o in holes):
                side.quad(mesh, s0, s1, h0, h1, 0.0, "Brick")


def build_plinth(mesh, side, holes):
    doors = [o for o in holes if o.kind == "door"]
    courses = (0.0, 0.38, PLINTH)
    for row, (h0, h1) in enumerate(zip(courses, courses[1:])):
        overrun = corner_overrun(side, PLINTH_PROUD)
        s = -overrun - (0.25 if row % 2 else 0.0)
        while s < side.length + overrun:
            length = rng.uniform(0.45, 0.85)
            s0, s1 = max(s, -overrun), min(s + length, side.length + overrun)
            s += length
            if any(d.left - 0.02 < (s0 + s1) / 2 < d.right + 0.02 for d in doors):
                continue
            material = stone_material((h0 + h1) / 2)
            proud = PLINTH_PROUD + rng.uniform(-STONE_JITTER, STONE_JITTER) * 0.5
            side.box(mesh, (s0 + s1) / 2, (h0 + h1) / 2, proud / 2, (s1 - s0 - MORTAR_JOINT, h1 - h0 - MORTAR_JOINT, proud), material)
            bed_in_mortar(mesh, side, ((s0 + s1) / 2, (h0 + h1) / 2), (s1 - s0, h1 - h0, PLINTH_PROUD))


def build_quoins(mesh, side):
    course, h = 0, PLINTH
    while h + QUOIN_COURSE <= EAVES - CORNICE + 0.01:
        # Offsetting the course by side alternates long and short stones around each corner.
        width = quoin_course_width(course + side.index)
        height = QUOIN_COURSE - MORTAR_JOINT
        overrun = corner_overrun(side, SURROUND_PROUD)
        for s in (width / 2 - overrun, side.length - width / 2 + overrun):
            material = stone_material(h)
            proud = SURROUND_PROUD + rng.uniform(-STONE_JITTER, STONE_JITTER)
            side.box(mesh, s, h + height / 2, proud / 2, (width + rng.uniform(-0.03, 0.0), height, proud), material)
            bed_in_mortar(mesh, side, (s, h + QUOIN_COURSE / 2), (width, QUOIN_COURSE, SURROUND_PROUD))
        h += QUOIN_COURSE
        course += 1


def bed_in_mortar(mesh, side, centre, size):
    """The mortar a block is laid in: its course's full size (s, h), set back from the stone's depth."""
    depth = size[2] * MORTAR_BED_SHARE
    side.box(mesh, centre[0], centre[1], depth / 2, (size[0], size[1], depth), "Mortar")


def build_cornice(mesh, side):
    bottom = EAVES - CORNICE
    for height, proud in ((0.12, 0.06), (0.08, 0.12), (0.1, 0.2)):
        length = side.length + 2 * corner_overrun(side, proud)
        side.box(mesh, side.length / 2, bottom + height / 2, proud / 2, (length, height, proud), "Stone")
        bottom += height


# ---------------------------------------------------------------- windows and doors

def build_opening(mesh, masonry, side, opening):
    build_reveal(mesh, side, opening)
    build_surround(masonry, side, opening)
    if opening.kind == "door":
        build_door(mesh, side, opening)
        build_doorstep(masonry, side, opening)
        return
    if opening.fate == "bricked":
        build_infill(mesh, side, opening)
        return
    build_glazing(mesh, side, opening)
    if opening.has_shutters:
        build_shutters(mesh, side, opening)
    if opening.balcony:
        build_balcony(mesh, masonry, side, opening)
    if opening.fate == "broken":
        build_cracks(mesh, side, opening)


def build_reveal(mesh, side, opening):
    """The opening goes back into the wall; its sides and arched head are lined with stone."""
    mid = opening.bottom + opening.height / 2
    for s in (opening.left - 0.02, opening.right + 0.02):
        side.box(mesh, s, mid, -REVEAL / 2, (0.04, opening.height, REVEAL), "StoneDark")
    arc = opening.arc(opening.radius, 10)
    for (s0, h0, _), (s1, h1, _) in zip(arc, arc[1:]):
        mesh.poly([side.point(s0, h0, 0.0), side.point(s1, h1, 0.0), side.point(s1, h1, -REVEAL), side.point(s0, h0, -REVEAL)],
                  "StoneDark", side.point(opening.s, opening.centre_h, 0.0) - side.point(s0, h0, 0.0))
    if opening.kind != "door":
        side.box(mesh, opening.s, opening.bottom - 0.02, -REVEAL / 2, (opening.width + 0.04, 0.04, REVEAL), "Stone")


def build_surround(mesh, side, opening):
    for bottom, top, width in opening.jamb_courses():
        height = top - bottom - MORTAR_JOINT
        material = stone_material(bottom)
        for edge, sign in ((opening.left, -1), (opening.right, 1)):
            side.box(mesh, edge + sign * width / 2, bottom + MORTAR_JOINT / 2 + height / 2, SURROUND_PROUD / 2,
                     (width, height, SURROUND_PROUD), material)
            bed_in_mortar(mesh, side, (edge + sign * width / 2, (bottom + top) / 2), (width, top - bottom, SURROUND_PROUD))
    build_arch(mesh, side, opening)
    if opening.kind != "door" and not opening.balcony:
        side.box(mesh, opening.s, opening.bottom - 0.07, 0.07, (opening.width + 0.5, 0.12, 0.14), "Stone")
        side.box(mesh, opening.s, opening.bottom - 0.16, 0.035, (opening.width + 0.38, 0.06, 0.07), "StoneDark")


def build_arch(mesh, side, opening):
    """Voussoirs fanned around the arch with a taller, prouder keystone in the middle."""
    count = 9 if opening.kind == "door" else 7
    inner = opening.arc(opening.radius, count)
    outer = opening.arc(opening.radius + ARCH_THICK, count)
    gap = 0.006
    for k in range(count):
        is_key = k == count // 2
        lift = 0.1 if is_key else 0.0
        proud = SURROUND_PROUD * (1.8 if is_key else 1.0)
        (s0, h0, a0), (s1, h1, a1) = inner[k], inner[k + 1]
        (t0, g0, _), (t1, g1, _) = outer[k], outer[k + 1]
        ext = lambda s, h, a: (s + math.cos(a) * lift, h + math.sin(a) * lift)
        t0, g0 = ext(t0, g0, a0)
        t1, g1 = ext(t1, g1, a1)
        shrink = lambda p, q: (p[0] + (q[0] - p[0]) * gap * 10, p[1] + (q[1] - p[1]) * gap * 10)
        a, b = shrink((s0, h0), (s1, h1)), shrink((s1, h1), (s0, h0))
        c, d = shrink((t1, g1), (t0, g0)), shrink((t0, g0), (t1, g1))
        material = "Stone" if is_key else stone_material(opening.spring)
        side.block(mesh, [a, b, c, d], 0.0, proud, material)


def build_glazing(mesh, side, opening):
    back = -REVEAL + 0.07
    mesh.poly([side.point(s, h, -INTERIOR_DEPTH) for s, h in opening_outline(opening)], "Interior", side.outward)
    if opening.curtain is not None:
        build_curtains(mesh, side, opening, back - 0.05)
    build_frame(mesh, side, opening, back)


def opening_outline(opening):
    """The hole's outline (s, h), counter-clockwise: its sill, then back over the arched head."""
    arc = opening.arc(opening.radius, 10)
    return [(opening.left, opening.bottom), (opening.right, opening.bottom)] + [(s, h) for s, h, _ in reversed(arc)]


def build_curtains(mesh, side, opening, d):
    """Two pleated curtains drawn in from the sides, each as far as this household leaves them."""
    drape = opening.width * look_rng.uniform(*CURTAIN_DRAPE)
    h0, h1 = opening.bottom + 0.1, opening.spring
    for s0, s1 in ((opening.left, opening.left + drape), (opening.right - drape, opening.right)):
        folds = max(2, int((s1 - s0) / CURTAIN_FOLD))
        xs = [s0 + (s1 - s0) * k / folds for k in range(folds + 1)]
        for k, (a, b) in enumerate(zip(xs, xs[1:])):
            da, db = (d, d + CURTAIN_FOLD_DEPTH) if k % 2 == 0 else (d + CURTAIN_FOLD_DEPTH, d)
            mesh.poly([side.point(a, h0, da), side.point(b, h0, db), side.point(b, h1, db), side.point(a, h1, da)],
                      opening.curtain, side.outward)


def build_infill(mesh, side, opening):
    """A window bricked up long ago: newer brick fills the hole a little behind the wall face; the stone stays."""
    mesh.poly([side.point(s, h, -INFILL_RECESS) for s, h in opening_outline(opening)], "BrickInfill", side.outward)


def build_cracks(mesh, side, opening):
    """Damage: a crack stepping up through the brick joints from one top corner and, sometimes, one down from the sill
    on the same side, both running away from the window."""
    sign = look_rng.choice((-1, 1))
    corner = opening.s + sign * (opening.width / 2 + CRACK_START_OUT)
    field = ((CRACK_CLEARANCE, side.length - CRACK_CLEARANCE), (PLINTH + 0.15, EAVES - CORNICE - 0.15))
    build_crack(mesh, side, (corner, opening.top + 0.1), ((sign, 1), field))
    if look_rng.random() < CRACK_DOWN_CHANCE:
        build_crack(mesh, side, (corner, opening.bottom - 0.2), ((sign, -1), field))


def build_crack(mesh, side, start, course):
    """A stair-step crack from start, narrowing as it runs; course = ((along, up) as signs, the brick field
    ((s_min, s_max), (h_min, h_max)) it must stay inside). Where a brick beside it has fallen out, a dark gap shows."""
    (s, h), ((along, up), ((s_min, s_max), (h_min, h_max))) = start, course

    def inside(cs, ch):
        return s_min <= cs <= s_max and h_min <= ch <= h_max

    if not inside(s, h):
        return
    points = [(s, h)]
    for _ in range(look_rng.randint(*CRACK_STEPS)):
        step_h = h + up * CRACK_COURSE
        step_s = s + along * CRACK_HALF_BRICK * look_rng.choice((1, 1, 2))
        if not (inside(s, step_h) and inside(step_s, step_h)):
            break
        h = step_h
        points.append((s, h))
        s = step_s
        points.append((s, h))
        if look_rng.random() < CRACK_FALLEN_BRICK:
            width, height = CRACK_BRICK
            side.quad(mesh, s - along * width, s, h, h + up * height, CRACK_PROUD, "Crack")
    if len(points) < 2:
        return
    widest, narrowest = CRACK_WIDTH[1], CRACK_WIDTH[0]
    for k, ((s0, h0), (s1, h1)) in enumerate(zip(points, points[1:])):
        half = (widest + (narrowest - widest) * k / (len(points) - 1)) / 2
        length = math.hypot(s1 - s0, h1 - h0)
        # Offsets across the segment, extended by half a width along it so the steps join without gaps.
        ns, nh = -(h1 - h0) / length * half, (s1 - s0) / length * half
        es, eh = (s1 - s0) / length * half, (h1 - h0) / length * half
        corners = [(s0 - es - ns, h0 - eh - nh), (s1 + es - ns, h1 + eh - nh), (s1 + es + ns, h1 + eh + nh), (s0 - es + ns, h0 - eh + nh)]
        mesh.poly([side.point(cs, ch, CRACK_PROUD) for cs, ch in corners], "Crack", side.outward)


def build_frame(mesh, side, opening, back):
    """A window in layers, each at its own depth: a deep outer frame, two casement sashes standing proud of it, thin
    glazing bars across the glass, and every pane of old glass tipped a little so each catches the light differently."""
    casing, sash, glazing_bar = FRAME_CASING, FRAME_SASH, FRAME_GLAZING_BAR
    transom = opening.spring - 0.05
    inner_left, inner_right = opening.left + casing, opening.right - casing
    casing_d = back + 0.025
    # Outer frame: jambs full height, rails spanning between them, the arched head above the transom.
    # The jambs run up into the arched head (and sit a few mm behind its face) so no gap opens where the two meet.
    jamb_top = opening.spring + casing
    for s in (opening.left + casing / 2, opening.right - casing / 2):
        side.box(mesh, s, (opening.bottom + jamb_top) / 2, casing_d - 0.004, (casing, jamb_top - opening.bottom, 0.062), opening.frame)
    for h in (opening.bottom + casing / 2, transom):
        side.box(mesh, opening.s, h, casing_d, (inner_right - inner_left, casing, 0.07), opening.frame)
    arc = opening.arc(opening.radius - casing / 2, 8)
    for (s0, h0, _), (s1, h1, _) in zip(arc, arc[1:]):
        side.block(mesh, [(s0, h0 - casing / 2), (s1, h1 - casing / 2), (s1, h1 + casing / 2), (s0, h0 + casing / 2)],
                   back - 0.01, back + 0.06, opening.frame)
    # Two casements meeting in the middle, their frames a step in front of the outer frame.
    sash_bottom, sash_top = opening.bottom + casing, transom - casing / 2
    sash_d = back + 0.045
    for s0, s1 in ((inner_left, opening.s - FRAME_MEETING_GAP / 2), (opening.s + FRAME_MEETING_GAP / 2, inner_right)):
        middle = (sash_bottom + sash_top) / 2
        for s in (s0 + sash / 2, s1 - sash / 2):
            side.box(mesh, s, middle, sash_d, (sash, sash_top - sash_bottom, 0.045), opening.frame)
        for h in (sash_bottom + sash / 2, sash_top - sash / 2):
            side.box(mesh, (s0 + s1) / 2, h, sash_d, (s1 - s0 - 2 * sash, sash, 0.045), opening.frame)
        rows = max(2, round((sash_top - sash_bottom) / FRAME_PANE_HEIGHT))
        keep = BROKEN_PANE_KEEP if opening.fate == "broken" else 1.0
        build_panes(mesh, side, (s0 + sash, s1 - sash), (sash_bottom + sash, sash_top - sash), (back + 0.012, rows, keep))
        for k in range(1, rows):
            h = sash_bottom + sash + (sash_top - sash_bottom - 2 * sash) * k / rows
            side.box(mesh, (s0 + s1) / 2, h, back + 0.017, (s1 - s0 - 2 * sash, glazing_bar, 0.035), opening.frame)
    fan = [(inner_left, transom + casing / 2), (inner_right, transom + casing / 2)]
    fan += [(s, h) for s, h, _ in reversed(opening.arc(opening.radius - casing, 8)) if h > transom + casing / 2]
    # A flat-headed window has no room above its transom for a fanlight; a broken one may have lost it.
    if len(fan) >= 3 and (opening.fate != "broken" or look_rng.random() < BROKEN_PANE_KEEP):
        mesh.poly([side.point(s, h, back + 0.012) for s, h in fan], "Glass", side.outward)


def build_panes(mesh, side, s_range, h_range, layout):
    """One sheet of glass per pane, each tipped by a fraction of a degree: old glass is never quite flat.
    layout = (depth, rows, share of panes still in place)."""
    d, rows, keep = layout
    (s0, s1), (h0, h1) = s_range, h_range
    step = (h1 - h0) / rows
    tilt = math.tan(math.radians(GLASS_WOBBLE_DEGREES))
    for k in range(rows):
        b, t = h0 + k * step, h0 + (k + 1) * step
        tilt_s, tilt_h = wear_rng.uniform(-tilt, tilt), wear_rng.uniform(-tilt, tilt)
        if look_rng.random() >= keep:
            continue
        sc, hc = (s0 + s1) / 2, (b + t) / 2
        corners = [(s0, b), (s1, b), (s1, t), (s0, t)]
        mesh.poly([side.point(s, h, d + tilt_s * (s - sc) + tilt_h * (h - hc)) for s, h in corners], "Glass", side.outward)


def build_shutters(mesh, side, opening):
    width = opening.width / 2 + SHUTTER_OVERLAP
    height = opening.top - opening.bottom
    mid = opening.bottom + height / 2
    rail = 0.06
    paint = opening.paint
    hinge_d = SURROUND_PROUD + SHUTTER_CLEARANCE - SHUTTER_BOARD_BACK
    for sign, degrees in zip((-1, 1), shutter_angles(opening)):
        if degrees is None:
            continue
        hinge = opening.s + sign * opening.width / 2
        leaf = side.swung(hinge, hinge_d, sign, math.radians(degrees))
        centre = width / 2
        jitter = rng.uniform(-0.008, 0.008)
        leaf.box(mesh, centre, mid, 0.04 + jitter, (width, height, 0.025), paint)
        for h in (mid - height / 2 + rail / 2, mid, mid + height / 2 - rail / 2):
            leaf.box(mesh, centre, h, 0.065 + jitter, (width, rail, 0.025), paint)
        for s in (rail / 2, width - rail / 2):
            leaf.box(mesh, s, mid, 0.065 + jitter, (rail, height, 0.025), paint)
        if fidelity.has_louvres:
            build_louvres(mesh, leaf, centre, mid, (width - 2 * rail, height - 3 * rail), paint)
        for h in (mid - height * 0.32, mid + height * 0.32):
            leaf.box(mesh, 0.0, h, 0.06, (0.04, 0.025, 0.03), "Iron")


def shutter_angles(opening):
    """How far each leaf (left, right) stands open, in degrees from lying back against the wall (0) to shut (180).
"""
    if opening.balcony:
        # The balcony is in use: its shutters stand open, folded back inside the railing.
        return [look_rng.uniform(*SHUTTER_OPEN_DEGREES) for _ in range(2)]
    state = weighted_choice(SHUTTER_STATES)
    opened = [look_rng.uniform(*SHUTTER_OPEN_DEGREES) for _ in range(2)]
    if state == "ajar":
        opened[look_rng.randrange(2)] = look_rng.uniform(*SHUTTER_AJAR_DEGREES)
    if state == "one_closed":
        opened[look_rng.randrange(2)] = look_rng.uniform(*SHUTTER_CLOSED_DEGREES)
    if state == "closed":
        opened = [look_rng.uniform(*SHUTTER_CLOSED_DEGREES) for _ in range(2)]
    if opening.fate == "broken":
        opened[look_rng.randrange(2)] = None  # torn off
    return opened


def assign_window_looks(facades):
    """Decides for the whole house which windows are bricked up, broken or without shutters, and every window's
    shutter paint and curtains. facades: (side, openings) pairs. The balcony window stays whole; broken
    windows are on different walls, the first on one the camera sees (front or right)."""
    windows = [(side, o) for side, holes in facades for o in holes if o.kind == "window"]
    for _, opening in windows:
        opening.paint = weighted_choice(SHUTTER_PAINTS)
        opening.curtain = weighted_choice(CURTAINS)
        opening.frame = weighted_choice(FRAME_PAINTS)
    plain = [(side, o) for side, o in windows if not o.balcony]
    look_rng.shuffle(plain)
    plain.sort(key=lambda pair: pair[0].index not in (FRONT, RIGHT))
    damaged_sides = set()
    for side, opening in plain:
        if len(damaged_sides) < BROKEN_WINDOWS and side.index not in damaged_sides:
            opening.fate = "broken"
            damaged_sides.add(side.index)
    rest = [(side, o) for side, o in plain if o.fate == "whole"]
    look_rng.shuffle(rest)
    for _, opening in rest[:BRICKED_UP_WINDOWS]:
        opening.fate = "bricked"
    for _, opening in rest[BRICKED_UP_WINDOWS:BRICKED_UP_WINDOWS + SHUTTERLESS_WINDOWS]:
        opening.has_shutters = False


def weighted_choice(weights):
    return look_rng.choices(list(weights), weights=list(weights.values()))[0]


def build_balcony(mesh, masonry, side, opening):
    """A stone slab on stepped corbels in front of the French window, with an iron railing round its edge."""
    leaf = opening.width / 2 + SHUTTER_OVERLAP
    width = opening.width + 2 * (leaf + BALCONY_SHUTTER_ROOM)
    top = opening.bottom - 0.01
    side.box(masonry, opening.s, top - BALCONY_SLAB / 2, BALCONY_DEPTH / 2, (width, BALCONY_SLAB, BALCONY_DEPTH), "Stone")
    for s in (opening.s - width / 2 + 0.15, opening.s + width / 2 - 0.15):
        for k, depth in enumerate((0.45, 0.32, 0.2)):
            side.box(masonry, s, top - BALCONY_SLAB - 0.06 - 0.12 * k, depth / 2, (0.18, 0.12, depth), "Stone")
    rail_top = top + BALCONY_RAIL_HEIGHT
    front = BALCONY_DEPTH - 0.04
    side.box(mesh, opening.s, rail_top, front, (width - 0.04, 0.045, 0.05), "Iron")
    side.box(mesh, opening.s, top + 0.08, front, (width - 0.04, 0.025, 0.025), "Iron")
    bars = int((width - 0.04) / BALCONY_BAR_SPACING)
    for i in range(bars + 1):
        s = opening.s - (width - 0.04) / 2 + i * (width - 0.04) / bars
        side.box(mesh, s, (top + rail_top) / 2, front, (0.018, rail_top - top, 0.018), "Iron")
    for edge in (opening.s - width / 2 + 0.02, opening.s + width / 2 - 0.02):
        side.box(mesh, edge, rail_top, front / 2, (0.05, 0.045, front), "Iron")
        side.box(mesh, edge, top + 0.08, front / 2, (0.025, 0.025, front), "Iron")
        d = BALCONY_BAR_SPACING
        while d < front:
            side.box(mesh, edge, (top + rail_top) / 2, d, (0.018, rail_top - top, 0.018), "Iron")
            d += BALCONY_BAR_SPACING
    # A planter hooked over the outside of the railing, its top just above the rail, as balcony boxes hang.
    planter_depth = front + BALCONY_PLANTER_GAP + BOX_DEPTH / 2
    place_flower_box(mesh, FlowerBox(side, opening.s, rail_top + BALCONY_PLANTER_RISE - BOX_HEIGHT,
                                     width / 2 - BALCONY_PLANTER_INSET, planter_depth))


def build_louvres(mesh, side, centre, mid, size, paint):
    """Slats tilted about 45 degrees, front edge low, so each casts a dark shadow line like real louvred shutters."""
    width, span = size
    pitch = 0.075
    drop, depth, thickness = 0.06, 0.05, 0.01
    front, back = 0.075, 0.075 - depth
    for half in (-1, 1):
        base = mid + half * (span / 4 + 0.015)
        count = int((span / 2) / pitch)
        for k in range(count):
            h = base - span / 4 + (k + 0.5) * (span / 2) / count
            s0, s1 = centre - width / 2, centre + width / 2
            top = [side.point(s0, h - drop / 2, front), side.point(s1, h - drop / 2, front),
                   side.point(s1, h + drop / 2, back), side.point(s0, h + drop / 2, back)]
            under = [p - Vector((0, 0, thickness)) for p in top]
            mesh.hexahedron(top, under, paint)


def place_flower_box(mesh, box):
    """A wooden box with its soil; the plants go in once the house mesh is built (see build_plants)."""
    length = 2 * box.half_length
    box.side.box(mesh, box.s, box.base + BOX_HEIGHT / 2, box.depth, (length, BOX_HEIGHT, BOX_DEPTH), "BoxWood")
    box.side.box(mesh, box.s, box.base + SOIL_TOP - 0.005, box.depth, (length - 0.08, 0.01, BOX_DEPTH - 0.06), "Wood")  # soil
    window_boxes.append(box)


def import_plant_templates():
    bpy.ops.import_scene.gltf(filepath=str(PLANT_SOURCE.resolve()))
    # The two smallest scans are single shoots; only the bushy ones fill a planter.
    templates = sorted((o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("periwinkle_plant")),
                       key=lambda o: len(o.data.polygons))[2:]
    if not templates:
        raise RuntimeError(f"No periwinkle meshes in {PLANT_SOURCE}")
    return templates, {name: plant_material(name, texture_set) for name, texture_set in PLANT_MATERIALS.items()}


def plant_material(name, texture_set):
    """Opaque scanned-leaf material through the mesh UVs.

    The glTF import's own material fades alpha with vertex colours, which joining into the house drops (the plants
    would vanish), so the preview gets a plain one; Unity remaps the slot anyway.
    """
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    folder = (TEXTURE_ROOT / texture_set).resolve()
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(folder / f"{texture_set}_albedo.jpg"))
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(folder / f"{texture_set}_normal.jpg"))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.55
    return material


def plant(template, material, matrix):
    data = template.data.copy()
    data.materials.clear()
    data.materials.append(material)
    obj = bpy.data.objects.new("Plant", data)
    bpy.context.collection.objects.link(obj)
    obj.matrix_world = matrix
    return obj


def clip_outside_box(obj, box):
    """Deletes the parts of a plant that would show through the box or the wall: below the soil inside the box, or
    behind the facade. The scans are whole plants, so whatever is sunk into the soil would poke out of the box sides."""
    side, s, base, half_length, front = box.side, box.s, box.base, box.half_length, box.front
    soil = base + SOIL_TOP
    to_world = obj.matrix_world

    def hidden(co):
        offset = to_world @ co - side.origin
        d, h = offset.dot(side.outward), offset.z
        near_box = abs(offset.dot(side.along) - s) < half_length + BOX_CLIP_END_MARGIN
        behind_box_front = near_box and d < front + 0.01 and h < soil
        too_long = h < base - HANGING_MAX_DROP
        return d < 0.0 or behind_box_front or too_long

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if hidden(v.co)], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


def plant_matrix(position, up, along, scale):
    """A plant standing at `position` with its own +Z along `up`, spun freely about it."""
    up = up.normalized()
    x = (along - up * along.dot(up)).normalized()
    y = up.cross(x)
    spin = Matrix.Rotation(rng.uniform(0, math.tau), 4, "Z")
    basis = Matrix((x, y, up)).transposed().to_4x4()
    return Matrix.Translation(position) @ basis @ spin @ Matrix.Scale(scale, 4)


def build_plants():
    """Scanned plants in every flower box (the balcony's planter): a row standing in the soil and a row hanging over
    the front edge."""
    templates, materials = import_plant_templates()
    up = Vector((0, 0, 1))
    planted = []
    for box in window_boxes:
        side, s, base, span = box.side, box.s, box.base, box.half_length - 0.04
        for k in range(UPRIGHT_PLANTS):
            u = -span + (k + rng.uniform(0.2, 0.8)) * 2 * span / UPRIGHT_PLANTS
            where = side.point(s + u, base + SOIL_TOP - PLANT_SINK, box.depth + rng.uniform(-0.07, 0.07))
            planted.append((box, where, up))
        for k in range(HANGING_PLANTS):
            u = -span + (k + rng.uniform(0.2, 0.8)) * 2 * span / HANGING_PLANTS
            # Rooted just in front of the box's top front edge and pointing mostly down, so they spill over the lip
            # and hang down its face instead of sticking out like a bush.
            where = side.point(s + u, base + SOIL_TOP, box.front + HANGING_OUT)
            droop = side.outward * rng.uniform(*HANGING_LEAN) - up
            planted.append((box, where, droop))
    objects = []
    for box, where, direction in planted:
        side = box.side
        material = materials["PlantRed" if rng.random() < 0.55 else "PlantPink"]
        scale = rng.uniform(*PLANT_SCALE) * (HANGING_SCALE if direction.z < 0 else 1.0)
        obj = plant(rng.choice(templates), material, plant_matrix(where, direction, side.along, scale))
        clip_outside_box(obj, box)
        objects.append(obj)
    for template in templates:
        bpy.data.objects.remove(template)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    plants = bpy.context.view_layer.objects.active
    plants.name = "Plants"
    plants.data.uv_layers[0].name = "UVMap"
    decimate = plants.modifiers.new("Decimate", "DECIMATE")
    decimate.ratio = PLANT_DECIMATE
    return plants


def build_door(mesh, side, opening):
    back = -REVEAL + 0.06
    arc = opening.arc(opening.radius, 12)
    outline = [(opening.left, opening.bottom), (opening.right, opening.bottom)] + [(s, h) for s, h, _ in reversed(arc)]
    mesh.poly([side.point(s, h, back) for s, h in outline], "Wood", side.outward)
    leaf = 0.05
    for k, (h0, h1) in enumerate(((0.15, 1.0), (1.15, 2.1))):
        for s0, s1 in ((opening.left + 0.12, opening.s - 0.06), (opening.s + 0.06, opening.right - 0.12)):
            side.box(mesh, (s0 + s1) / 2, opening.bottom + (h0 + h1) / 2, back + leaf / 2,
                     (s1 - s0, h1 - h0, leaf), "Wood")
    side.box(mesh, opening.s, opening.bottom + opening.height / 2 + opening.rise / 2, back + 0.03,
             (0.05, opening.height + opening.rise, 0.06), "Wood")
    build_knocker(mesh, side.point(opening.s + 0.22, opening.bottom + 1.15, back + 0.07), side)
    side.box(mesh, opening.s, 0.11, -REVEAL / 2, (opening.width + 0.04, 0.22, REVEAL), "StoneDark")


def build_knocker(mesh, centre, side):
    """An iron ring hanging from a boss, not a flat disc."""
    radius, thickness, links = 0.075, 0.014, 12
    middle = centre - Vector((0, 0, radius))
    ring = [middle + side.along * (radius * math.cos(2 * math.pi * k / links)) + Vector((0, 0, radius * math.sin(2 * math.pi * k / links)))
            for k in range(links)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        mesh.cylinder(a, b, thickness, "Iron", segments=6)
    mesh.cylinder(centre - side.outward * 0.03, centre + side.outward * 0.01, 0.028, "Iron", segments=10)


def build_doorstep(masonry, side, opening):
    """A few worn stone blocks, each settled a little differently, instead of one slab."""
    length = opening.width + 0.7
    piece = length / DOORSTEP_BLOCKS
    for k in range(DOORSTEP_BLOCKS):
        s = opening.s - length / 2 + (k + 0.5) * piece
        height = 0.22 + wear_rng.uniform(-DOORSTEP_SETTLE, DOORSTEP_SETTLE)
        side.box(masonry, s, height / 2, 0.18, (piece - MORTAR_JOINT, height, 0.36), "Stone")


# ---------------------------------------------------------------- roof

def roof_faces():
    """Each roof face as (eave start, along, inward plan direction, eave length, run to the ridge)."""
    w, d = WIDTH / 2 + OVERHANG, DEPTH / 2 + OVERHANG
    run = min(w, d)
    return [
        (Vector((-w, -d, 0)), Vector((1, 0, 0)), Vector((0, 1, 0)), 2 * w, run),
        (Vector((w, d, 0)), Vector((-1, 0, 0)), Vector((0, -1, 0)), 2 * w, run),
        (Vector((w, -d, 0)), Vector((0, 1, 0)), Vector((-1, 0, 0)), 2 * d, run),
        (Vector((-w, d, 0)), Vector((0, -1, 0)), Vector((1, 0, 0)), 2 * d, run),
    ]


def build_roof(mesh):
    base = EAVES + 0.02
    rise = math.tan(ROOF_PITCH)
    slope_len = 1 / math.cos(ROOF_PITCH)
    up = Vector((0, 0, 1))
    for face, (start, along, inward, length, run) in enumerate(roof_faces()):
        slope = (inward + up * rise).normalized()
        normal = along.cross(slope).normalized()
        if normal.z < 0:
            normal = -normal

        def at(u, p, lift=0.0):
            return start + along * u + inward * p + up * (base + p * rise) + normal * lift

        build_tiled_surface(mesh, RoofFace(at, normal, along, slope, (length, run, slope_len)))
        build_hip(mesh, at(0, 0), at(run, run))
        build_hip(mesh, at(length, 0), at(length - run, run))
        build_gutter(mesh, at(0, 0) - inward * 0.08, at(length, 0) - inward * 0.08)
    run = min(WIDTH, DEPTH) / 2 + OVERHANG
    half = (max(WIDTH, DEPTH) - min(WIDTH, DEPTH)) / 2
    ridge_h = base + run * rise
    build_hip(mesh, Vector((0, -half, ridge_h)), Vector((0, half, ridge_h)))


class RoofFace:
    """One roof face: at(u, p, lift) gives a point u along the eave, p up the slope in plan and lift off the deck; the
    face's normal, along (eave) and slope (uphill) directions; and its eave length, run to the ridge in plan and slope
    length per plan metre."""

    def __init__(self, at, normal, along, slope, extent):
        self.at = at
        self.normal = normal
        self.along = along
        self.slope = slope
        self.length, self.run, self.slope_len = extent

    def facing(self, across, up):
        """A direction in the face's cross-section (across the eave, off the deck) as a world vector."""
        return self.along * across + self.normal * up


def build_tiled_surface(mesh, face):
    """The tiled surface, sagging a little in the middle between eave, hips and ridge: every tile on a dark deck that
    shows in the gaps. Both builds lay the same tiles; the slim build's are coarser, and the roof bake carries the
    detailed tiles' colour and roundness onto them. A flat sheet with the tiles baked on read as a picture from above:
    real barrels catch the light along one side and shade the channel beside them."""
    sag = wear_rng.uniform(*ROOF_SAG)
    length, run = face.length, face.run

    def sheet_lift(u, p):
        """Height of the sheet above the deck: ROOF_COVER, less the sag in the middle of the face."""
        width = length - 2 * p
        along = min(1.0, max(0.0, (u - p) / width)) if width > 0 else 0.5
        return ROOF_COVER - sag * math.sin(math.pi * along) * math.sin(math.pi * min(1.0, max(0.0, p / run)))

    build_sheet(mesh, face, lambda u, p: sheet_lift(u, p) - TILE_DECK_DEPTH, "RoofUnder")
    build_tiles(mesh, face, sheet_lift)


def build_sheet(mesh, face, lift, material):
    """The face as one smooth sheet, lift(u, p) off the deck, on a grid fine enough to follow the sag."""
    cells_u, cells_p = ROOF_SAG_GRID

    def plan(i, j):
        """Grid point i along the eave, j up the slope; the face narrows to the hips, so u spans [p, length - p]."""
        p = face.run * j / cells_p
        return p + (face.length - 2 * p) * i / cells_u, p

    cells = []
    for i in range(cells_u):
        for j in range(cells_p):
            points = [plan(a, b) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            cells.append(mesh.poly_uv([face.at(u, p, lift(u, p)) for u, p in points],
                                      [(u, p * face.slope_len) for u, p in points], material, face.normal))
    mesh.weld(cells)


def build_tiles(mesh, face, sheet_lift):
    """Rows of channel tiles down the slope with cover rows over their joints, course by course from the eave; each
    row stops at the hips (or the ridge), where the hip tiles cover its cut ends."""
    rows = int(face.length / TILE_PITCH)
    first = (face.length - (rows - 1) * TILE_PITCH) / 2
    for row in range(-1, rows):
        for kind, centre in (("cover", first + row * TILE_PITCH), ("channel", first + (row + 0.5) * TILE_PITCH)):
            if kind == "cover" and row < 0:
                continue
            top = min(centre, face.length - centre, face.run) * face.slope_len
            start = -TILE_EAVE_OVERHANG
            while start < top - SHORTEST_TILE:
                build_tile(mesh, face, sheet_lift, TilePlacement(kind, centre, (start, min(start + TILE_LENGTH, top))))
                start += TILE_EXPOSURE


class TilePlacement:
    """Which tile ("cover" or "channel"), its row's centre along the eave and its span down the slope (metres from
    the eave, lower end first)."""

    def __init__(self, kind, centre, span):
        self.kind = kind
        self.centre = centre
        self.low, self.high = span


def tile_profile(kind):
    """The tile's cross-section as (across, up, facing across, facing up) points from one rim to the other, and its
    lower edge's underside, as many points: the tile's thickness towards its inside face."""
    segments = fidelity.tile_arc_segments
    if kind == "cover":
        angles = [math.pi * k / segments for k in range(segments + 1)]
        radius, centre_up, outward = COVER_RADIUS, COVER_BASE, 1.0
    else:
        low, high = 1.5 * math.pi - CHANNEL_HALF_ARC, 1.5 * math.pi + CHANNEL_HALF_ARC
        angles = [low + (high - low) * k / segments for k in range(segments + 1)]
        radius, centre_up, outward = CHANNEL_RADIUS, CHANNEL_RIM + CHANNEL_RADIUS * math.cos(CHANNEL_HALF_ARC), -1.0
    top = [(radius * math.cos(a), centre_up + radius * math.sin(a), outward * math.cos(a), outward * math.sin(a))
           for a in angles]
    inner = radius - outward * TILE_THICKNESS
    under = [(inner * math.cos(a), centre_up + inner * math.sin(a)) for a in angles]
    return top, under


def build_tile(mesh, face, sheet_lift, tile):
    """One curved tile, a little out of line with its neighbours; now and then one has slipped down the slope."""
    shift = [tile_rng.uniform(-limit, limit) for limit in TILE_SHIFT]
    twist = math.radians(tile_rng.uniform(-TILE_TWIST_DEGREES, TILE_TWIST_DEGREES))
    slipped = tile_rng.random() < SLIPPED_TILE_CHANCE
    drop = SLIPPED_TILE_DROP if slipped else 0.0
    middle = (tile.low + tile.high) / 2
    top, under = tile_profile(tile.kind)

    def point(across, up, along_slope, toe):
        u = tile.centre + shift[0] + across + twist * (along_slope - middle)
        p = (along_slope + shift[1] - drop) / face.slope_len
        return face.at(u, p, sheet_lift(u, p) + up + shift[2] + toe)

    low = [point(a, z, tile.low, TILE_TOE_LIFT) for a, z, _, _ in top]
    high = [point(a, z, tile.high, 0.0) for a, z, _, _ in top]
    lip = [point(a, z, tile.low, TILE_TOE_LIFT) for a, z in under]
    facings = [face.facing((fa + fb) / 2, (ua + ub) / 2) for (_, _, fa, ua), (_, _, fb, ub) in zip(top, top[1:])]
    material = "RoofTile" if tile.kind == "cover" else "RoofTileChannel"
    mesh.tile((low, high, lip), material, facings, -face.slope)


def build_hip(mesh, a, b):
    pieces = max(1, int((b - a).length / 0.36))
    for k in range(pieces):
        s0 = a + (b - a) * (k / pieces)
        s1 = a + (b - a) * ((k + 0.97) / pieces)
        mesh.cylinder(s0 + Vector((0, 0, 0.1)), s1 + Vector((0, 0, 0.1)), 0.1, "RoofTileC", segments=8)


def build_gutter(mesh, a, b):
    drop = Vector((0, 0, -0.06))
    mesh.cylinder(a + drop, b + drop, 0.07, "Zinc", segments=8)


def roof_height_at(x, y):
    """Height of the tiled roof surface above a plan point."""
    w, d = WIDTH / 2 + OVERHANG, DEPTH / 2 + OVERHANG
    p = min(w - abs(x), d - abs(y))
    return EAVES + 0.02 + p * math.tan(ROOF_PITCH)


def build_chimney(mesh):
    x, y = CHIMNEY_XY
    size_x, size_y = 0.9, 0.75
    bottom = roof_height_at(x + size_x / 2, y - size_y / 2) - 0.3
    ridge = EAVES + (min(WIDTH, DEPTH) / 2 + OVERHANG) * math.tan(ROOF_PITCH)
    top = ridge + 0.45
    mesh.box((x, y, (bottom + top) / 2), (size_x, size_y, top - bottom), "Brick")
    mesh.box((x, y, top + 0.06), (size_x + 0.14, size_y + 0.14, 0.12), "Stone")
    mesh.box((x, y, top + 0.16), (size_x - 0.1, size_y - 0.1, 0.08), "Stone")
    mesh.cylinder((x, y, top + 0.2), (x, y, top + 0.55), 0.13, "Terracotta", segments=12)
    mesh.cylinder((x, y, top + 0.5), (x, y, top + 0.58), 0.16, "Terracotta", segments=12)


def build_drainpipes(mesh):
    w, d = WIDTH / 2, DEPTH / 2
    gutter = EAVES - 0.04
    pipes = [((-w + 0.3, -d - 0.1), (0, 1)), ((w - 0.3, -d - 0.1), (0, 1)),
             ((w + 0.1, d - 0.3), (-1, 0)), ((-w - 0.1, d - 0.3), (1, 0))]
    for (x, y), (nx, ny) in pipes:
        out = Vector((-nx, -ny, 0)) * (OVERHANG - 0.1)
        mesh.cylinder((x, y, 0.05), (x, y, gutter - 0.35), 0.05, "Zinc", segments=8)
        mesh.cylinder((x, y, gutter - 0.35), Vector((x, y, gutter - 0.05)) + out * 0.5, 0.05, "Zinc", segments=8)
        mesh.cylinder((x, y, 0.05), (x, y, 0.2), 0.065, "Zinc", segments=8)
        for z in (1.6, 3.8, 6.2, 8.6):
            mesh.box((x + nx * 0.06, y + ny * 0.06, z), (0.12 if ny else 0.1, 0.1 if ny else 0.12, 0.04), "Iron")


def build_lantern_and_plaque(mesh, side, door):
    s = door.right + 0.55
    bracket_h = 2.95
    mesh.cylinder(side.point(s, bracket_h, 0.0), side.point(s, bracket_h, 0.35), 0.018, "Iron", segments=6)
    mesh.cylinder(side.point(s, bracket_h - 0.25, 0.0), side.point(s, bracket_h, 0.25), 0.014, "Iron", segments=6)
    side.box(mesh, s, bracket_h - 0.03, 0.02, (0.1, 0.3, 0.04), "Iron")
    lamp = side.point(s, bracket_h - 0.25, 0.38)
    mesh.box(lamp, (0.2, 0.2, 0.3), "LampGlow")
    for dx in (-0.1, 0.1):
        for dy in (-0.1, 0.1):
            mesh.cylinder(lamp + Vector((dx, dy, -0.16)), lamp + Vector((dx, dy, 0.16)), 0.012, "Iron", segments=4)
    mesh.box(lamp + Vector((0, 0, -0.18)), (0.24, 0.24, 0.05), "Iron")
    mesh.cylinder(lamp + Vector((0, 0, 0.16)), lamp + Vector((0, 0, 0.3)), 0.16, "Iron", segments=8)
    mesh.sphere(lamp + Vector((0, 0, 0.34)), 0.04, "Iron")
    side.box(mesh, s, 2.05, 0.03, (0.36, 0.28, 0.03), "Iron")
    side.box(mesh, s, 2.05, 0.035, (0.32, 0.24, 0.03), "Plaque")
    return side.point(s, 2.05, 0.055)


def build_house_number(position, facing):
    """The "24" on the plaque, as real extruded text."""
    curve = bpy.data.curves.new("HouseNumber", "FONT")
    curve.body = "24"
    curve.size = 0.17
    curve.extrude = 0.004
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    text = bpy.data.objects.new("HouseNumber", curve)
    bpy.context.collection.objects.link(text)
    text.rotation_euler = (math.radians(90), 0, math.atan2(facing.y, facing.x) + math.radians(90))
    text.location = position
    bpy.context.view_layer.update()
    evaluated = text.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = bpy.data.meshes.new_from_object(evaluated)
    mesh.transform(text.matrix_world)
    bpy.data.objects.remove(text)
    obj = bpy.data.objects.new("HouseNumberMesh", mesh)
    bpy.context.collection.objects.link(obj)
    for material in MATERIALS:
        obj.data.materials.append(bpy.data.materials[material])
    for polygon in mesh.polygons:
        polygon.material_index = MATERIAL_INDEX["Iron"]
    return obj


# ---------------------------------------------------------------- scene

def make_materials():
    for name, colour in MATERIALS.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*colour, 1.0)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.1 if name == "Glass" else (0.45 if name in ("Zinc", "Iron") else 0.85)
        if name == "Zinc":
            bsdf.inputs["Metallic"].default_value = 0.8
        if name == "Glass":
            # As see-through as Unity's glass (House1Assets), so previews show the curtains and room behind it.
            bsdf.inputs["Alpha"].default_value = GLASS_PREVIEW_OPACITY
        if name == "LampGlow":
            bsdf.inputs["Emission Color"].default_value = (*colour, 1.0)
            bsdf.inputs["Emission Strength"].default_value = 6.0
        if name in TEXTURES:
            add_box_projected_texture(material, *TEXTURES[name])


def add_wear(nodes, links, coords, colour):
    """Darkens `colour` by the wear detail map the way HDRP applies a detail albedo (x 2 * R, 0.5 is neutral)."""
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / WEAR_METRES_PER_TILE,) * 3
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    wear = nodes.new("ShaderNodeTexImage")
    wear.image = bpy.data.images.load(str(WEAR_DETAIL.resolve()))
    wear.image.colorspace_settings.name = "Non-Color"
    wear.projection = "BOX"
    wear.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], wear.inputs["Vector"])
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(wear.outputs["Color"], channels.inputs["Color"])
    double = nodes.new("ShaderNodeMath")
    double.operation = "MULTIPLY"
    double.inputs[1].default_value = 2.0
    links.new(channels.outputs["Red"], double.inputs[0])
    worn = nodes.new("ShaderNodeMix")
    worn.data_type = "RGBA"
    worn.blend_type = "MULTIPLY"
    worn.inputs["Factor"].default_value = 1.0
    links.new(colour, worn.inputs["A"])
    links.new(double.outputs["Value"], worn.inputs["B"])
    return worn.outputs["Result"]


def add_damp(nodes, links, coords, colour):
    """Darkens `colour` towards the ground, up to about DAMP_HEIGHT with a ragged top edge: splash-back and rising damp,
    so the wall's foot is as dark as the ground beside it instead of meeting it along a bright line."""
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Object"], split.inputs["Vector"])
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 2.5
    links.new(coords.outputs["Object"], noise.inputs["Vector"])
    edge = nodes.new("ShaderNodeMapRange")  # the band's top: DAMP_HEIGHT, raised or lowered by the noise
    edge.inputs["To Min"].default_value = DAMP_HEIGHT * 0.5
    edge.inputs["To Max"].default_value = DAMP_HEIGHT * 1.5
    links.new(noise.outputs["Fac"], edge.inputs["Value"])
    height = nodes.new("ShaderNodeMath")
    height.operation = "DIVIDE"
    links.new(split.outputs["Z"], height.inputs[0])
    links.new(edge.outputs["Result"], height.inputs[1])
    dryness = nodes.new("ShaderNodeMapRange")  # 1 - DAMP_DARKENING at the ground, 1 at the band's top and above
    dryness.inputs["To Min"].default_value = 1.0 - DAMP_DARKENING
    dryness.inputs["To Max"].default_value = 1.0
    dryness.interpolation_type = "SMOOTHSTEP"
    links.new(height.outputs["Value"], dryness.inputs["Value"])
    damp = nodes.new("ShaderNodeMix")
    damp.data_type = "RGBA"
    damp.blend_type = "MULTIPLY"
    damp.inputs["Factor"].default_value = 1.0
    links.new(colour, damp.inputs["A"])
    grey = nodes.new("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        links.new(dryness.outputs["Result"], grey.inputs[channel])
    links.new(grey.outputs["Color"], damp.inputs["B"])
    return damp.outputs["Result"]


def random_per_block(nodes):
    """Cycles' random value (0-1) per mesh island: every stone block and tile is its own island."""
    return nodes.new("ShaderNodeNewGeometry").outputs["Random Per Island"]


def shift_per_block(nodes, links, mapping):
    """Moves each block's patch of the scan, so neighbouring stones don't repeat the same markings."""
    random = random_per_block(nodes)
    shift = nodes.new("ShaderNodeCombineXYZ")
    for axis, scale in zip(("X", "Y", "Z"), BLOCK_SCAN_SHIFT):
        product = nodes.new("ShaderNodeMath")
        product.operation = "MULTIPLY"
        product.inputs[1].default_value = scale
        links.new(random, product.inputs[0])
        links.new(product.outputs["Value"], shift.inputs[axis])
    links.new(shift.outputs["Vector"], mapping.inputs["Location"])


def desaturate(nodes, links, colour, saturation):
    node = nodes.new("ShaderNodeHueSaturation")
    node.inputs["Saturation"].default_value = saturation
    links.new(colour, node.inputs["Color"])
    return node.outputs["Color"]


def colour_per_block(nodes, links, colour, palette):
    """Multiplies `colour` by one palette colour per block."""
    ramp = nodes.new("ShaderNodeValToRGB")
    elements = ramp.color_ramp.elements
    while len(elements) < len(palette):
        elements.new(0.5)
    for element, (position, rgb) in zip(elements, palette):
        element.position = position
        element.color = (*rgb, 1.0)
    links.new(random_per_block(nodes), ramp.inputs["Fac"])
    product = nodes.new("ShaderNodeMix")
    product.data_type = "RGBA"
    product.blend_type = "MULTIPLY"
    product.inputs["Factor"].default_value = 1.0
    links.new(colour, product.inputs["A"])
    links.new(ramp.outputs["Color"], product.inputs["B"])
    return product.outputs["Result"]


def add_moss(nodes, links, coords, colour, cover):
    """Grows moss over `colour` in ragged patches: `cover` is (share of the surface, full below this height, gone
    above this one). Faces that look up hold more of it; the patches themselves come from noise over the object."""
    share, full_height, bare_height = cover
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Object"], split.inputs["Vector"])
    by_height = nodes.new("ShaderNodeMapRange")
    by_height.inputs["From Min"].default_value = full_height
    by_height.inputs["From Max"].default_value = bare_height
    by_height.inputs["To Min"].default_value = share
    by_height.inputs["To Max"].default_value = 0.0
    links.new(split.outputs["Z"], by_height.inputs["Value"])
    facing = nodes.new("ShaderNodeSeparateXYZ")
    links.new(nodes.new("ShaderNodeNewGeometry").outputs["Normal"], facing.inputs["Vector"])
    by_facing = nodes.new("ShaderNodeMapRange")  # sideways faces keep half, faces looking up all of it
    by_facing.inputs["From Min"].default_value = -0.3
    by_facing.inputs["From Max"].default_value = 0.8
    by_facing.inputs["To Min"].default_value = 0.5
    by_facing.inputs["To Max"].default_value = 1.0
    links.new(facing.outputs["Z"], by_facing.inputs["Value"])
    amount = math_node(nodes, links, "MULTIPLY", by_height.outputs["Result"], by_facing.outputs["Result"])
    # Noise sits mostly between 0.3 and 0.7: the threshold slides from 0.68 (no moss) to 0.32 (almost all moss).
    threshold = nodes.new("ShaderNodeMath")
    threshold.operation = "MULTIPLY_ADD"
    threshold.inputs[1].default_value = -0.36
    threshold.inputs[2].default_value = 0.68
    links.new(amount, threshold.inputs[0])
    patches = nodes.new("ShaderNodeTexNoise")
    patches.inputs["Scale"].default_value = MOSS_PATCH_SCALE
    patches.inputs["Detail"].default_value = 8.0
    patches.inputs["Roughness"].default_value = 0.65
    links.new(coords.outputs["Object"], patches.inputs["Vector"])
    mask = nodes.new("ShaderNodeMapRange")
    mask.interpolation_type = "SMOOTHSTEP"
    links.new(patches.outputs["Fac"], mask.inputs["Value"])
    links.new(math_node(nodes, links, "SUBTRACT", threshold.outputs["Value"], MOSS_EDGE), mask.inputs["From Min"])
    links.new(math_node(nodes, links, "ADD", threshold.outputs["Value"], MOSS_EDGE), mask.inputs["From Max"])
    moss = moss_colour(nodes, links, coords)
    grown = nodes.new("ShaderNodeMix")
    grown.data_type = "RGBA"
    links.new(mask.outputs["Result"], grown.inputs["Factor"])
    links.new(colour, grown.inputs["A"])
    links.new(moss, grown.inputs["B"])
    return grown.outputs["Result"]


def moss_colour(nodes, links, coords):
    """Moss is never one flat green: shaded and sunlit cushions mixed by a finer noise."""
    mottle = nodes.new("ShaderNodeTexNoise")
    mottle.inputs["Scale"].default_value = MOSS_PATCH_SCALE * 6
    links.new(coords.outputs["Object"], mottle.inputs["Vector"])
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = (*MOSS_COLOURS[0], 1.0)
    mix.inputs["B"].default_value = (*MOSS_COLOURS[1], 1.0)
    links.new(mottle.outputs["Fac"], mix.inputs["Factor"])
    return mix.outputs["Result"]


def add_cavity(nodes, links, colour):
    """Darkens `colour` where the tiles shade each other (laps, the gaps between barrels)."""
    occlusion = nodes.new("ShaderNodeAmbientOcclusion")
    occlusion.only_local = True
    occlusion.samples = 16
    occlusion.inputs["Distance"].default_value = TILE_CAVITY_METRES
    shaded = nodes.new("ShaderNodeMix")
    shaded.data_type = "RGBA"
    shaded.blend_type = "MULTIPLY"
    shaded.inputs["Factor"].default_value = TILE_CAVITY_STRENGTH
    links.new(colour, shaded.inputs["A"])
    links.new(occlusion.outputs["AO"], shaded.inputs["B"])
    return shaded.outputs["Result"]


def math_node(nodes, links, operation, a, b):
    """a (socket) <operation> b (socket or number)."""
    node = nodes.new("ShaderNodeMath")
    node.operation = operation
    links.new(a, node.inputs[0])
    if isinstance(b, float):
        node.inputs[1].default_value = b
    else:
        links.new(b, node.inputs[1])
    return node.outputs["Value"]


def add_box_projected_texture(material, texture_set, metres_per_tile):
    """World-scale box projection, the Blender counterpart of Unity's triplanar mapping."""
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    coords = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / metres_per_tile,) * 3
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    name = material.name
    if name in BLOCK_PALETTES:
        shift_per_block(nodes, links, mapping)
    folder = (TEXTURE_ROOT / texture_set).resolve()
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(folder / f"{texture_set}_albedo.jpg"))
    albedo.projection = "BOX"
    albedo.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], albedo.inputs["Vector"])
    tint = nodes.new("ShaderNodeMix")
    tint.data_type = "RGBA"
    tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    tint.inputs["A"].default_value = bsdf.inputs["Base Color"].default_value
    links.new(albedo.outputs["Color"], tint.inputs["B"])
    colour = tint.outputs["Result"]
    if name in BLOCK_SATURATION:
        colour = desaturate(nodes, links, colour, BLOCK_SATURATION[name])
    if name in BLOCK_PALETTES:
        colour = colour_per_block(nodes, links, colour, BLOCK_PALETTES[name])
    if name in MOSS_COVER:
        colour = add_moss(nodes, links, coords, colour, MOSS_COVER[name])
    if name == "MossClump":
        colour = moss_colour(nodes, links, coords)
    if name in ("RoofTile", "RoofTileChannel"):
        colour = add_cavity(nodes, links, colour)
    colour = add_wear(nodes, links, coords, colour)
    if material.name not in GROUND_MATERIALS:
        colour = add_damp(nodes, links, coords, colour)
    links.new(colour, bsdf.inputs["Base Color"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(folder / f"{texture_set}_normal.jpg"))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_image.projection = "BOX"
    normal_image.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], normal_image.inputs["Vector"])
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])


def build_house(build_fidelity):
    """Builds the house at the given fidelity; both builds draw the same random numbers, so they match part for part."""
    global fidelity
    fidelity = build_fidelity
    reset_random_streams()
    stone, detail, masonry, roof = Mesh(), Mesh(), Mesh(), Mesh()
    build_core(detail)
    number = None
    facades = [(side, openings(side)) for side in sides()]
    assign_window_looks(facades)
    for side, holes in facades:
        build_wall(detail, masonry, side, holes)
        for opening in holes:
            build_opening(stone if opening.kind == "door" else detail, masonry, side, opening)
        if side.index == FRONT:
            door = next(o for o in holes if o.kind == "door")
            number = (build_lantern_and_plaque(detail, side, door), side.outward)
    masonry.wear_blocks()
    build_roof(roof)
    build_chimney(detail)
    build_drainpipes(detail)
    parts = [*bevelled_parts(stone, detail, masonry), roof.to_object("Roof")]
    if fidelity.has_number:
        parts.append(build_house_number(*number))
    if fidelity.has_plants:
        parts.append(build_plants())
    apply_modifiers(parts)
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[1]
    bpy.ops.object.join()
    house = bpy.context.view_layer.objects.active
    house.name = "House1" if not fidelity.is_detailed else "House1Detailed"
    return house


def bevelled_parts(stone, detail, masonry):
    """Real masonry and joinery have worn edges; perfectly sharp boxes are what make a model read as a toy. The
    detailed build models the wear; the slim one has plain edges and the bake carries the wear over as a normal map.
    (Chamfers on the slim house would be slivers a pixel or two wide in the baked sheet, and bleed their neighbours'
    colour along every edge.)"""
    if not fidelity.is_detailed:
        return [mesh.to_object(name) for name, mesh in (("Stone", stone), ("Detail", detail), ("Masonry", masonry))]
    return [stone.to_object("Stone", bevel=BEVEL_WIDTH), detail.to_object("Detail", bevel=BEVEL_WIDTH),
            masonry.to_object("Masonry", bevel=MASONRY_BEVEL_WIDTH, segments=MASONRY_BEVEL_SEGMENTS, limit="WEIGHT",
                              breakup=EDGE_BREAKUP_METRES)]


def remove_hidden_faces(house):
    """Deletes the slim house's faces nobody can see, so the bake spends its pixels on the visible ones."""
    walls = [(side.outward, side.origin.dot(side.outward)) for side in sides()]
    down = Vector((0, 0, -1))
    mesh = bmesh.new()
    mesh.from_mesh(house.data)

    def is_hidden(face):
        centre, normal = face.calc_center_median(), face.normal
        against_wall = any(abs(centre.dot(out) - plane) < HIDDEN_FACE_TOLERANCE and normal.dot(out) < FACING_INTO
                           for out, plane in walls)
        under = centre.z < HIDDEN_FACE_TOLERANCE and normal.dot(down) > -FACING_INTO
        return against_wall or under

    hidden = [face for face in mesh.faces if is_hidden(face)]
    bmesh.ops.delete(mesh, geom=hidden, context="FACES")
    mesh.to_mesh(house.data)
    mesh.free()
    print(f"Removed {len(hidden)} hidden faces")


def reset_random_streams():
    """Every stream back to its seed, and no flower boxes yet, so a second build repeats the first one's draws."""
    for stream, seed in ((rng, RNG_SEED), (wear_rng, WEAR_SEED), (look_rng, LOOK_SEED), (block_rng, BLOCK_SEED),
                         (debris_rng, DEBRIS_SEED), (tile_rng, TILE_SEED)):
        stream.seed(seed)
    window_boxes.clear()


def apply_modifiers(parts):
    """Joining keeps only the active object's modifiers, so bake each part's bevel first."""
    for part in parts:
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = part
        part.select_set(True)
        for modifier in list(part.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)


def export(house):
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    house.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(OUTPUT),
        use_selection=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="OFF",  # writes the corner normals as built (smooth, creased, hardened bevels)
        add_leaf_bones=False,
        path_mode="STRIP",
    )
    print(f"Exported {OUTPUT} with {len(house.data.polygons)} faces")


def setup_render_scene():
    scene = bpy.context.scene
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    sun.data.energy = 3.5
    sun.data.color = (1.0, 0.93, 0.85)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.41, 0.4, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object


def render_view(folder, name, location, target, ortho_scale=None, size=(900, 1100)):
    scene = bpy.context.scene
    camera = scene.camera
    camera.location = location
    camera.rotation_euler = (Vector(target) - Vector(location)).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO" if ortho_scale else "PERSP"
    if ortho_scale:
        camera.data.ortho_scale = ortho_scale
    else:
        camera.data.lens = 35
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(Path(folder) / f"{name}.png")
    bpy.ops.render.render(write_still=True)


def render_previews(folder):
    setup_render_scene()
    mid = (0, 0, 6.6)
    render_view(folder, "front", (0, -40, 6.6), mid, ortho_scale=14.5)
    render_view(folder, "right", (40, 0, 6.6), mid, ortho_scale=14.5)
    render_view(folder, "three_quarter", (17, -20, 9), (0, 0, 6.0), size=(1100, 1100))
    print(f"Previews written to {folder}")


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    detailed = build_house(DETAILED)
    house = build_house(SLIM)
    remove_hidden_faces(house)
    house_bake.bake_onto(detailed, house, ROOF_BAKE)
    house_bake.bake_onto(detailed, house, BAKE)
    bpy.data.objects.remove(detailed)
    export(house)
    BLEND_OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_OUTPUT.resolve()))
    if "--preview" in args:
        render_previews(args[args.index("--preview") + 1])


main()
