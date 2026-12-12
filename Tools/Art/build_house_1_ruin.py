"""Builds House 1 as a ruin, about 100 years after a war (docs/post-apocalyptic-look-plan.md), and exports it as its own
model, House1Ruin. The intact House 1 and its script stay as they are; this one imports its layout and openings.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_house_1_ruin.py -- [--preview <folder>]
"""
import math
import sys
from dataclasses import dataclass, replace
from pathlib import Path

import bpy
from mathutils import Vector, noise

sys.path.append(str(Path(__file__).resolve().parent))
import build_house_1 as house_1  # noqa: E402
from kit import state  # noqa: E402
from kit.broken_wall import (THROUGH, WallGrid, WallWear, carve_crack, carve_crater, carve_face_losses,  # noqa: E402
                             carve_lintel_drop, carve_missing_bricks, carve_scars, carve_small_holes, chance,
                             rag_break, strew_hole_grit, wall_outlines)
from kit.build import (bake, bake_specs, bevelled_parts, export, join, remove_hidden_faces, render_previews,  # noqa: E402
                       save_blend)
from kit.damage_plan import plan_damage  # noqa: E402
from kit.fidelity import DETAILED, SLIM  # noqa: E402
from kit.fittings import build_lettering, build_plaque  # noqa: E402
from kit.masonry import ARCH_THICK, build_plinth  # noqa: E402
from kit.materials import RoofMoss, Weathering, make_materials  # noqa: E402
from kit.mesh import BACK, FRONT, LEFT, RIGHT, Mesh, sides  # noqa: E402
from kit.ruin import (FRONT_LEFT, FloorDecay, OpeningDecay, Overgrowth, RoofDecay, Ruin, ShellDecay,  # noqa: E402
                      WallDecay)
from kit.ruined_masonry import (BROKEN, LINTEL_FAILED, SILL_MIDDLE_OUT, SILL_TOP_BELOW, SURROUND_REACH,  # noqa: E402
                                StoneFates, build_frame_remnant, build_ruined_balcony, build_ruined_cornice,
                                build_ruined_opening, build_ruined_quoins, quoin_keys, ruined_openings, surround_keys)
from kit.ruined_roof import FallenRoof, build_fallen_rafters, build_ruined_chimney, build_ruined_roof  # noqa: E402
from kit.rubble import Mound, build_rubble_mound  # noqa: E402
from kit.ivy import IvyWall, build_ivy_body, build_ivy_leaves, dress_ivy, grow_ivy  # noqa: E402
from kit.ivy_audit import audit_growth  # noqa: E402
from kit.ivy_canopy import dress_canopy  # noqa: E402
from kit.ivy_mass import build_ground_mass, build_ground_patch  # noqa: E402
from kit.ivy_paint import paint_ivy  # noqa: E402
from kit.leaf_litter import scatter_litter  # noqa: E402
from kit.ruin_grime import paint_ruin_grime, ruin_atlas  # noqa: E402
from kit.weeds import (BRAMBLE, FERN, GRASS, WeedSpot, build_weeds, edge_tuft_spots, floor_spots,  # noqa: E402
                       foot_spots, ledge_spots, mound_spots, tuft_spots)
from kit.ruin_litter import build_bracket_stub, build_fallen_shutter, lean_against  # noqa: E402
from kit.shell import (GROUND_FLOOR_HEIGHT, WALL_THICKNESS, Storeys, build_chimney_breast, build_floor,  # noqa: E402
                       build_ground_floor, build_inside_face, build_partition, is_in_hole, sag_at)
from kit.wall_foot import (GroundSurface, SoilBank, build_bank_corner, build_debris, build_edge_pebbles,  # noqa: E402
                           build_moss_cushions)

MODEL = "House1Ruin"
OUTPUT = Path("Assets/_Project/Art/Models/House1Ruin/House1Ruin.fbx")
BLEND_OUTPUT = Path("Tools/Art/Blend/House1Ruin.blend")
BAKES = bake_specs(MODEL, house_sheet=4096, roof_sheet=2048, inside_sheet=2048)

# Faded blue, ochre and green distemper, from the ground floor up (linear albedo): a century has chalked them towards
# the pale lime under them; the stains (kit.materials.add_stains) darken them again in places.
PAINT_PER_STOREY = ((0.36, 0.41, 0.44), (0.5, 0.42, 0.28), (0.38, 0.43, 0.34))
STOREYS = Storeys((0.0, house_1.GROUND_STOREY, house_1.GROUND_STOREY + house_1.UPPER_STOREY), house_1.LAYOUT.eaves)
# The inside paint is a colour over a pale scan of about this linear albedo.
PAINT_SCAN_ALBEDO = 0.45
RUSTED_IRON = (0.16, 0.075, 0.045)  # a century of rust on the railing and plaque frame (linear albedo)
FADED_ENAMEL = (0.42, 0.4, 0.34)  # the plaque's white enamel, chalky and grimed after a century (linear albedo)
# The dressed stone, darkened by a century of grime to about 1.1 times the brick's brightness: at the kit's pale
# limestone it read as cut cardboard tiles against the brick (a multiplier over the scan, as kit.materials.MATERIALS).
GRIMED_STONE = (0.8, 0.78, 0.73)
# A floor bore on the walls; near the collapsed corner it fell as far as the walls under it stand less than this
# above it, and this much further, raggedly.
FLOOR_BEARING = 0.3
FLOOR_FALLEN_PAST = 0.5
FLOOR_EDGE_RAGGEDNESS = 0.25
FLOOR_EDGE_WAVES = 1.6  # per metre
CEILING_BACK = 0.5  # the top storey's ceiling stops this far behind the surviving roof's edge
# Weeds: how shaded and damp each wall's foot is (0 sunny, 1 shaded: the left side and the back), how far under the
# fallen roof a floor must lie to be open to the rain, and the fern on the balcony slab.
FOOT_SHADE = {FRONT: 0.2, RIGHT: 0.35, BACK: 0.8, LEFT: 1.0}
OPEN_TO_RAIN = 0.4
BALCONY_FERN = (0.45, 0.3, 0.75)  # along from the window's middle, out from the wall (metres), scale
FOOT_DOOR_CLEARANCE = 0.4  # nothing grows this close to the doorway, where the step and the debris ramp are
SILL_WEED_CHANCE = 0.45  # a tuft on a window's stone sill, off its middle by up to this share of its width
SILL_WEED_OFF_MIDDLE = 0.4
SILL_WEED_SCALE = (0.45, 0.85)
# Rubble: outside, each mound of the damage plan stands this share of its radius out from the wall and is this
# share of it high; inside, what fell into the first floor's corner and the fallen roof's tiles on the top floor
# (radii along x and y, height, metres); a ramp of soil and debris in the doorway.
RUBBLE_OUT = 0.3
RUBBLE_HEIGHT = 0.4
RUBBLE_SPREAD = 1.5
CORNER_RUBBLE = ((1.1, 1.0), 0.35)
CORNER_RUBBLE_IN = 0.6  # its middle stands this share of its radii in from the walls
TILE_HEAP = ((0.9, 0.75), 0.28)
TILE_HEAP_SEARCH = (1.0, 0.25)  # metres in from the walls the search starts, and its step
DOOR_RAMP = ((0.75, 0.9), 0.3)
FALLEN_THROUGH = (0.7, 0.85, 0.3)  # a heap below a floor hole: its radii and height, as shares of the hole's radius
# The shutters that fell: one leaning on a wall beside its first ground-floor window (side, metres along from the
# window's middle, out from the wall at its foot and height of its head), one lying in the grass by a wall (side, from
# and to along it, out from it, lift off the ground).
LEANING_SHUTTER = (RIGHT, 0.35, (0.55, 1.25))
LYING_SHUTTER = (BACK, (1.2, 2.45), (0.9, 1.2), 0.06)
# Moss in the room corners where the damp gathers: on the ground floor, and on upper floors open to the rain. Each
# corner holds this many cushions, this wide and tall (metres), within this far of the corner along both walls.
DAMP_CORNER_CUSHIONS = (3, 6)
DAMP_CUSHION_WIDTH = (0.12, 0.35)
DAMP_CUSHION_HEIGHT = (0.025, 0.06)
DAMP_CORNER_REACH = 0.7
# Grass tufts are offered along the soil banks' edges this far apart (metres), so the soil fades into the paving.
BANK_EDGE_TUFT_STEP = 0.7
# Ground ivy spills from the wall foot (kit.ivy_mass ground mode) and grows in patches over the rubble heaps outside, a
# share of each heap's radius wide.
RUBBLE_PATCH_SHARE = 0.7
# Brambles take over a share of the plants on the rubble heaps outside and at the shaded wall foot, bigger than them.
BRAMBLE_SHARE = {"rubble": 0.4, BACK: 0.25, LEFT: 0.25}
BRAMBLE_SCALE = (0.9, 1.4)
GROUND_WINDOW_BELOW = 1.5  # metres: a window whose sill is lower than this is on the ground floor
LANTERN_BRACKET = (-0.4, 0.3)  # its stub: from the front door's left edge, and above its head (metres)
# Dressed stone covers the wall face: the quoins this far from each corner; a surround from this far below its opening
# to this far above its arch; the cornice band, from this far below it.
QUOIN_REACH = 0.62
SURROUND_BELOW = 0.2
SURROUND_ABOVE = 0.1
CORNICE_BELOW = 0.02

# The roof's back and right faces lie in shade most of the day: moss gathers there (kit.materials.RoofMoss).
ROOF_MOSS = RoofMoss(shaded_towards=(1.0, 1.0))

HOUSE_1_RUIN = Ruin(
    roof=RoofDecay(fallen=FRONT_LEFT, surviving_share=0.5, sag_metres=(0.1, 0.25), missing_tiles=0.06,
                   broken_rafters=(5, 8), moss=ROOF_MOSS),
    shell=ShellDecay(collapsed_corner=FRONT_LEFT, collapse_down_to_storey=1, corner_reach_share=(0.5, 0.65),
                     wall_top_loss_metres=(0.3, 1.0), paint_per_storey=PAINT_PER_STOREY),
    floors=FloorDecay(sag_metres=(0.05, 0.15), rot_holes=(2, 4), carries_fallen_roof=True),
    walls=WallDecay(mortar_erosion_metres=0.015, spalled_brick_share=0.08, shell_hits=1, wide_cracks=4,
                    quoins_lost=7, small_holes=(1, 3), face_losses=(2, 4), scar_sprays=3),
    openings=OpeningDecay(frame_fragments=3, lintel_collapses=2, surround_stones_lost=14, has_door=False),
    nature=Overgrowth(ivy_cover=0.47,
                      wall_top_plants=20, soil_build_up_metres=(0.1, 0.3), ivy_mass_offset_metres=(0.02, 0.12),
                      swallowed_openings=(1, 2), eave_climbs=(1, 2)))


@dataclass(frozen=True)
class RuinParts:
    """The meshes a ruin is built into; storeys: one per storey for its inside."""

    stone: Mesh
    detail: Mesh
    masonry: Mesh
    roof: Mesh
    storeys: tuple


def weathering():
    """A century of weather (kit.materials.make_materials): moss, colours faded towards grey, lichen, and the walls'
    painted grime (kit.ruin_grime) and eroded joints on the brick."""
    return Weathering(moss_cover(), FADED, LICHEN, GRIMED, ERODED, IVIED, HOUSE_1_RUIN.roof.moss)


# A century of sun and rain greyed the brick, the tiles and their fragments (saturation left, over each block's own
# colour).
FADED = {"Brick": 0.5, "BrickBroken": 0.45, "RoofTile": 0.68, "RoofTileChannel": 0.68, "RoofTileC": 0.68,
         "Terracotta": 0.6, "Stone": 0.75, "StoneDark": 0.75, "StoneGrime": 0.75}
# Lichen speckles the dressed stone, the tiles and the old brick face (share of the surface at most).
LICHEN = {"Stone": 0.3, "StoneGrime": 0.35, "StoneDark": 0.35, "RoofTile": 0.3, "RoofTileChannel": 0.2,
          "Brick": 0.3}
GRIMED = ("Brick", "BrickBroken")
ERODED = ("Brick", "BrickBroken")  # mortar washed out of the joints
IVIED = ("Brick", "BrickBroken")  # the ivy is painted over them too (kit.ivy_paint), for the LODs that drop its cards


def moss_cover():
    """A century of moss: on the brick low down, on every stone's top, over most of the roof and in patches on the soil
    banked against the walls (kit.materials)."""
    eaves = house_1.LAYOUT.eaves
    return {"Brick": (0.42, 0.0, 4.0), "Stone": (0.4, 0.0, eaves * 3), "StoneDark": (0.4, 0.0, eaves * 3),
            "StoneGrime": (0.55, 0.0, eaves * 3), "RoofTile": (0.5, eaves, eaves + 3.5),
            "RoofTileChannel": (0.8, eaves, eaves + 4.0), "RoofTileC": (0.6, eaves, eaves + 4.0),
            "Soil": (0.75, -1.0, 1.0)}


def slot_colours():
    """The ruin's own colours: its faded inside paint per storey, rusted iron, the plaque's faded enamel and the
    grimed dressed stone."""
    colours = {f"InsidePaint{storey}": tuple(channel / PAINT_SCAN_ALBEDO for channel in paint)
               for storey, paint in enumerate(PAINT_PER_STOREY)}
    colours["Iron"] = RUSTED_IRON
    colours["Plaque"] = FADED_ENAMEL
    colours["Stone"] = GRIMED_STONE
    return colours


def damage_plan():
    """The ruin's damage on House 1; the same on every call."""
    state.begin(house_1.LAYOUT, SLIM)
    facades = [(side, house_1.openings(side)) for side in sides()]
    chimney = (house_1.CHIMNEY_XY, house_1.CHIMNEY_SIZE)
    return plan_damage(house_1.LAYOUT, facades, STOREYS.floors, chimney, HOUSE_1_RUIN, state.ruin_rng)


def inside_half(storey):
    """The room's half width and depth on a storey."""
    thickness = WALL_THICKNESS[storey]
    return house_1.LAYOUT.width / 2 - thickness, house_1.LAYOUT.depth / 2 - thickness


def ruin_openings(side):
    holes = house_1.openings(side)
    for opening in holes:
        opening.reveal_depth = WALL_THICKNESS[STOREYS.of_height(opening.bottom)]
    return holes


def thickness_at(h):
    return WALL_THICKNESS[STOREYS.of_height(h)]


def stone_fates(outlines, openings):
    """Which surround and corner stones fell, drawn once per build."""
    surrounds = [key for side in sides() for ruined in openings[side.index] if ruined.fate != BROKEN
                 for key in surround_keys(side, ruined)]
    quoins = [key for side in sides() for key in quoin_keys(side, outlines[side.index])]
    rng = state.ruin_rng
    lost = rng.sample(surrounds, HOUSE_1_RUIN.openings.surround_stones_lost)
    lost += rng.sample(quoins, HOUSE_1_RUIN.walls.quoins_lost)
    return StoneFates(lost)


def opening_rect(opening):
    return opening.left, opening.right, opening.bottom, opening.top


def behind_masonry(side, ruined):
    """Where dressed stone covers the wall face, so no brick missing there would show: the quoins, the surrounds and
    the cornice band."""
    layout, length, eaves = house_1.LAYOUT, side.length, house_1.LAYOUT.eaves
    areas = [(-QUOIN_REACH, QUOIN_REACH, 0.0, eaves), (length - QUOIN_REACH, length + QUOIN_REACH, 0.0, eaves),
             (0.0, length, eaves - layout.cornice - CORNICE_BELOW, eaves)]
    areas += [(r.opening.left - SURROUND_REACH, r.opening.right + SURROUND_REACH, r.opening.bottom - SURROUND_BELOW,
               r.opening.top + ARCH_THICK + SURROUND_ABOVE) for r in ruined if r.fate != BROKEN]
    return tuple(areas)


def carve_wall(grid, side, plan, ruined):
    """Everything the damage plan and a century took out of one wall."""
    for r in ruined:
        grid.carve(opening_rect(r.opening), THROUGH)
        if r.fate == LINTEL_FAILED:
            carve_lintel_drop(grid, r.opening)
    if plan.crater.side == side.index:
        carve_crater(grid, plan.crater)
    for crack in plan.cracks:
        if crack.side == side.index:
            carve_crack(grid, crack)
    decay = HOUSE_1_RUIN.walls
    sills = tuple((r.opening.left, r.opening.right, r.opening.bottom - SURROUND_BELOW) for r in ruined
                  if r.fate != BROKEN and r.opening.kind == "window")
    wear = WallWear(behind_masonry(side, ruined), sills, house_1.LAYOUT.plinth, decay.spalled_brick_share,
                    decay.small_holes, decay.face_losses)
    for scars in plan.scars:
        if scars.side == side.index:
            carve_scars(grid, scars, wear.masonry)
    carve_small_holes(grid, wear)
    carve_face_losses(grid, wear)
    carve_missing_bricks(grid, wear)


def frame_remnants(openings):
    """Which windows, on the sides the camera sees most, kept a piece of their frame: (side, index) pairs."""
    candidates = [(index, r.index) for index in (FRONT, RIGHT) for r in openings[index]
                  if r.fate != BROKEN and r.opening.kind == "window"]
    return set(state.ruin_rng.sample(candidates, HOUSE_1_RUIN.openings.frame_fragments))


def build_wall(parts, side, plan, outline, ruined, fates):
    """One wall: its brick, broken and carved, and its dressed stone; returns the wall's grid for the rooms. fates:
    the stone fates and the windows that kept a piece of their frame."""
    fates, frames = fates
    holes = [r.opening for r in ruined]
    cuts = ([edge for o in holes for edge in (o.left, o.right)],
            [edge for o in holes for edge in (o.bottom, o.top)] + list(STOREYS.floors[1:]))
    grid = WallGrid(side, outline, cuts, thickness_at)
    carve_wall(grid, side, plan, ruined)
    parts.detail.set_uvs(rag_break(parts.detail, grid, grid.build(parts.detail)), ruin_atlas().uv_of(side))
    strew_hole_grit(parts.detail, grid)
    build_plinth(parts.masonry, side, holes)
    build_debris(parts.detail, side, holes)
    build_moss_cushions(parts.detail, side, holes)
    build_ruined_quoins(parts.masonry, side, outline, fates)
    build_ruined_cornice(parts.masonry, side, outline)
    for r in ruined:
        build_ruined_opening(parts.stone if r.opening.kind == "door" else parts.detail, parts.masonry, side, r,
                             outline, fates)
        if r.opening.balcony and r.fate != BROKEN:
            build_ruined_balcony(parts.detail, parts.masonry, side, r.opening)
        if (side.index, r.index) in frames:
            build_frame_remnant(parts.detail, side, r.opening, (side.index, r.index))
    if side.index == FRONT:
        door = next(o for o in holes if o.kind == "door")
        position = build_plaque(parts.detail, side, door.right + 0.55, house_1.PLAQUE_H)
        state.lettering.append((house_1.HOUSE_NUMBER, position, side.outward, None))
    return grid


class CornerCollapse:
    """Where a floor fell with the collapsed front-left corner: a ragged quarter ellipse from the corner, reaching
    along each wall to where the wall under the floor stands high enough to bear it again."""

    def __init__(self, outlines, height):
        front, left = outlines[FRONT], outlines[LEFT]
        bearing = height + FLOOR_BEARING
        self.reach = (self.reach_along(lambda m: front.top_at(m), bearing),
                      self.reach_along(lambda m: left.top_at(house_1.LAYOUT.depth - m), bearing))

    @staticmethod
    def reach_along(top_from_corner, bearing, step=0.05):
        """How far from the corner the floor fell along a wall (0 where the wall bears it at the corner already)."""
        m, length = 0.0, max(house_1.LAYOUT.width, house_1.LAYOUT.depth)
        while m < length and top_from_corner(m) < bearing:
            m += step
        return m + FLOOR_FALLEN_PAST if m > 0.0 else 0.0

    def has_fallen(self, x, y):
        reach_x, reach_y = self.reach
        if reach_x <= 0.0 or reach_y <= 0.0:
            return False
        dx = (x + house_1.LAYOUT.width / 2) / reach_x
        dy = (y + house_1.LAYOUT.depth / 2) / reach_y
        ragged = FLOOR_EDGE_RAGGEDNESS * noise.noise(Vector((x * FLOOR_EDGE_WAVES, y * FLOOR_EDGE_WAVES, 5.1)))
        return dx * dx + dy * dy < 1.0 + ragged


def build_rooms(parts, plan, sags, walls):
    """Floors, ceilings, partitions, the chimney breast and the inside of every wall. A floor near the collapsed
    corner went down with it, and the top storey's ceiling is gone where the roof fell. walls: per side, its grid and
    ruined openings. Returns the top floor's height (kit.weeds.floor_spots) and the rubble mounds."""
    chimney_x, chimney_y = house_1.CHIMNEY_XY
    chimney_front = chimney_y - house_1.CHIMNEY_SIZE[1] / 2
    fallen_roof = FallenRoof(plan)
    floors = Floors(plan, sags, walls)
    build_ground_floor(parts.storeys[0], inside_half(0))
    for storey in range(1, len(STOREYS.floors)):
        holes = floor_holes_of(plan, storey)
        collapse = floors.collapses[storey]
        build_floor(parts.storeys[storey], inside_half(storey), STOREYS.floors[storey], holes, sags[storey],
                    covers=lambda x, y, collapse=collapse: not collapse.has_fallen(x, y))
    top = len(STOREYS.floors) - 1
    build_floor(parts.storeys[top], inside_half(top), STOREYS.eaves - 0.05, [], sags[0],
                covers=lambda x, y: fallen_roof.depth((x, y)) < -CEILING_BACK)
    for storey in range(len(STOREYS.floors)):
        build_partition(parts.storeys[storey], inside_half(storey)[1], STOREYS, storey, chimney_front)
        for grid, _ in walls.values():
            build_inside_face(parts.storeys[storey], grid, STOREYS, storey)
    build_chimney_breast(parts.storeys[0], parts.masonry, house_1.CHIMNEY_XY, house_1.CHIMNEY_SIZE, STOREYS)
    floor_at = top_floor_at(plan, sags, walls)
    build_fallen_rafters(parts.detail, floor_at, fallen_area(fallen_roof), state.ruin_rng)
    mounds = build_rubble(parts.detail, plan, floor_at) + build_fallen_through(parts.detail, floors)
    build_damp_corners(parts.detail, floors, fallen_roof)
    return floor_at, mounds


class Floors:
    """The upper floors as they are now: where each fell with the collapsed corner or rotted through, and its sag."""

    def __init__(self, plan, sags, walls):
        self.plan = plan
        self.sags = sags
        outlines = walls_outlines(walls)
        self.collapses = {storey: CornerCollapse(outlines, STOREYS.floors[storey])
                          for storey in range(1, len(STOREYS.floors))}

    def is_there(self, storey, x, y):
        return not self.collapses[storey].has_fallen(x, y) and not is_in_hole(x, y, floor_holes_of(self.plan, storey))

    def height_under(self, hole):
        """The height of the first floor below the hole that is still there, or the ground floor's."""
        for storey in range(hole.storey - 1, 0, -1):
            if self.is_there(storey, hole.x, hole.y):
                return STOREYS.floors[storey] - sag_at(hole.x, hole.y, inside_half(storey), self.sags[storey])
        return GROUND_FLOOR_HEIGHT


def build_damp_corners(mesh, floors, fallen_roof):
    """Moss cushions in the corners of the rooms where the damp gathers: every corner of the ground floor, and the
    corners of upper floors still there under the open sky."""
    for storey in range(len(STOREYS.floors)):
        half = inside_half(storey)
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
            corner = (sx * half[0], sy * half[1])
            if storey > 0 and not (floors.is_there(storey, *corner) and fallen_roof.depth(corner) > OPEN_TO_RAIN):
                continue
            height = GROUND_FLOOR_HEIGHT if storey == 0 else STOREYS.floors[storey]
            build_corner_moss(mesh, (corner, height, (sx, sy)), (storey, k, 801))


def build_corner_moss(mesh, at, key):
    """A few cushions hugging the two walls of a room corner. at: the corner (x, y), the floor's height there, and
    which way the walls lie from the room (signs of x and y)."""
    (x, y), height, (sx, sy) = at
    low, high = DAMP_CORNER_CUSHIONS
    for n in range(low + int(chance(*key, 0) * (high - low + 1))):
        along_x = chance(*key, n, 1) < 0.5  # which wall this cushion hugs
        reach = DAMP_CORNER_REACH * chance(*key, n, 2) ** 1.5
        width = DAMP_CUSHION_WIDTH[0] + (DAMP_CUSHION_WIDTH[1] - DAMP_CUSHION_WIDTH[0]) * chance(*key, n, 3)
        tall = DAMP_CUSHION_HEIGHT[0] + (DAMP_CUSHION_HEIGHT[1] - DAMP_CUSHION_HEIGHT[0]) * chance(*key, n, 4)
        cx = x - sx * (reach if along_x else width / 3)
        cy = y - sy * (width / 3 if along_x else reach)
        mesh.lump((cx, cy, height + tall * 0.3), (width, width * 0.7, tall), "MossClump")


def build_fallen_through(mesh, floors):
    """Heaps of what fell through the floor holes, on the first floor below each that is still there; holes one above
    the other drop onto one heap, as big as the biggest of them. Returns the heaps."""
    heaps = {}
    for hole in floors.plan.floor_holes:
        spot = (round(hole.x, 3), round(hole.y, 3))
        radius, height = heaps.get(spot, (0.0, math.inf))
        heaps[spot] = (max(radius, hole.radius), min(height, floors.height_under(hole)))
    along, across, high = FALLEN_THROUGH
    mounds = [Mound((x, y, height), (radius * along, radius * across), radius * high)
              for (x, y), (radius, height) in heaps.items()]
    for k, mound in enumerate(mounds):
        build_rubble_mound(mesh, mound, (k, 302))
    return mounds


def build_litter(mesh, walls):
    """The shutters that fell from their hinges and the stub of the lantern bracket by the door. walls: per side, its
    grid and ruined openings."""
    index, along, reach = LEANING_SHUTTER
    side = sides()[index]
    window = next(r.opening for r in walls[index][1]
                  if r.opening.kind == "window" and r.fate != BROKEN and r.opening.bottom < GROUND_WINDOW_BELOW)
    foot, head = lean_against(side, (window.s + along, 0.0), reach)
    build_fallen_shutter(mesh, (soil_bank(side, walls[index][1]).lift(foot), head), tuple(side.outward), (index, 701))
    index, (s0, s1), (out0, out1), lift = LYING_SHUTTER
    side = sides()[index]
    bank = soil_bank(side, walls[index][1])
    ends = (bank.lift(side.point(s0, lift, out0)), bank.lift(side.point(s1, lift, out1)))
    build_fallen_shutter(mesh, ends, (0, 0, 1), (index, 702))
    door = next(r.opening for r in walls[FRONT][1] if r.opening.kind == "door")
    left, above = LANTERN_BRACKET
    build_bracket_stub(mesh, sides()[FRONT], (door.left + left, door.top + above))


def weed_spots(walls, plan, rooms):
    """Where grass and ferns took root: the walls' broken tops, sills and holes, the wall foot, the rubble, the top
    floor where the roof fell and the balcony slab. rooms: the top floor's height and the rubble mounds."""
    floor_at, mounds = rooms
    spots = []
    for index, (grid, ruined) in walls.items():
        spots += ledge_spots(grid, (index, 601))
        spots += sill_spots(grid.side, ruined)
        doors = [r.opening for r in ruined if r.opening.kind == "door"]
        bank = soil_bank(grid.side, ruined)
        spots += [as_bramble(replace(spot, root=tuple(bank.lift(spot.root))), BRAMBLE_SHARE.get(index, 0.0))
                  for spot in foot_spots(grid.side, house_1.LAYOUT.plinth_proud,
                                         lambda s, doors=doors: any(d.left - FOOT_DOOR_CLEARANCE < s
                                                                    < d.right + FOOT_DOOR_CLEARANCE for d in doors),
                                         FOOT_SHADE[index])]
    for k, mound in enumerate(mounds):
        outside = k < len(plan.rubble)
        spots += [as_bramble(spot, BRAMBLE_SHARE["rubble"] if outside else 0.0) for spot in mound_spots(mound, (k, 602))]
    fallen_roof = FallenRoof(plan)
    spots += floor_spots(floor_at, fallen_area(fallen_roof), lambda x, y: fallen_roof.depth((x, y)) > OPEN_TO_RAIN,
                         (603,))
    front = sides()[FRONT]
    balcony = next(r.opening for r in walls[FRONT][1] if r.opening.balcony)
    along, out, scale = BALCONY_FERN
    spots.append(WeedSpot(tuple(front.point(balcony.s + along, balcony.bottom, out)), FERN, scale, (604,)))
    return spots

def build_rubble(mesh, plan, floor_at):
    """Overgrown mounds below the collapsed corner, outside and on the first floor, a ramp of soil in the doorway, and
    the fallen roof's tiles in a heap on the top floor (floor_at: its height, or None where it is missing); returns
    the mounds."""
    layout = house_1.LAYOUT
    mounds = []
    for k, (x, y, radius) in enumerate(plan.rubble):
        on_left, on_front = abs(x + layout.width / 2) < 1e-3, abs(y + layout.depth / 2) < 1e-3
        out_x = -radius * RUBBLE_OUT if on_left else 0.0
        out_y = -radius * RUBBLE_OUT if on_front else 0.0
        # A heap below a wall spreads along it.
        radii = (radius * (RUBBLE_SPREAD if not on_left else 1.0), radius * (RUBBLE_SPREAD if not on_front else 1.0))
        mounds.append(Mound((x + out_x, y + out_y, 0.0), radii, radius * RUBBLE_HEIGHT))
    half = inside_half(1)
    radii, height = CORNER_RUBBLE
    corner = (-half[0] + radii[0] * CORNER_RUBBLE_IN, -half[1] + radii[1] * CORNER_RUBBLE_IN, STOREYS.floors[1])
    mounds.append(Mound(corner, radii, height))
    door = next(o for o in house_1.openings(sides()[FRONT]) if o.kind == "door")
    radii, height = DOOR_RAMP
    mounds.append(Mound(sides()[FRONT].point(door.s, 0.0, 0.0), radii, height))
    heap = tile_heap_spot(floor_at)
    if heap is not None:
        radii, height = TILE_HEAP
        mounds.append(Mound(heap, radii, height))
    for k, mound in enumerate(mounds):
        build_rubble_mound(mesh, mound, (k, 301))
    return mounds


def tile_heap_spot(floor_at):
    """Where on the top floor, under the fallen roof, a heap of tiles has room: the first spot, from the front-left,
    with floor all round it."""
    radii, _ = TILE_HEAP
    margin, step = TILE_HEAP_SEARCH
    half = inside_half(len(STOREYS.floors) - 1)
    for y in (-half[1] + margin + step * k for k in range(int(2 * half[1] / step))):
        for x in (-half[0] + margin + step * k for k in range(int(half[0] / step))):
            ring = [(x + dx * radii[0], y + dy * radii[1]) for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1))]
            heights = [floor_at(px, py) for px, py in ring]
            if all(h is not None for h in heights):
                return x, y, min(heights)
    return None


def grow_ground_ivy(growth, plan, ground):
    """Ground ivy: the mass spilling from the wall foot over the soil and rubble, and patches over the rubble heaps
    outside (kit.ivy_mass ground mode). ground: the GroundSurface it lies on."""
    build_ground_mass(growth.mass, ground.height_at)
    for k, (x, y, radius) in enumerate(plan.rubble):
        build_ground_patch(growth.mass, ((x, y), radius * RUBBLE_PATCH_SHARE), ground.height_at, (9100 + k,))


def ground_surface(walls, plan, mounds):
    """The ground round the ruin: its soil banks and the rubble heaps outside (the first of the mounds)."""
    banks = [soil_bank(walls[index][0].side, walls[index][1]) for index in sorted(walls)]
    return GroundSurface(banks, mounds[:len(plan.rubble)])


def bank_edge_tufts(ground):
    """Grass tufts along the edges of the soil banks."""
    return [spot for k, bank in enumerate(ground.banks)
            for spot in edge_tuft_spots(bank.edge_points(BANK_EDGE_TUFT_STEP, (k, 871)), ground.height_at, (k, 872))]


def by_a_door(walls):
    """skip(side, s) for ground plants: whether s along that side lies in front of a doorway."""
    def skip(side, s):
        doors = [r.opening for r in walls[side.index][1] if r.opening.kind == "door"]
        return any(d.left - FOOT_DOOR_CLEARANCE < s < d.right + FOOT_DOOR_CLEARANCE for d in doors)
    return skip


def as_bramble(spot, share):
    """The spot, with a bramble growing there instead about `share` of the time."""
    if chance(*spot.key, 777) >= share:
        return spot
    scale = BRAMBLE_SCALE[0] + (BRAMBLE_SCALE[1] - BRAMBLE_SCALE[0]) * chance(*spot.key, 778)
    return replace(spot, kind=BRAMBLE, scale=scale)


def build_soil_banks(mesh, walls):
    """The soil a century built up round the house: along each wall and round each corner."""
    banks = [soil_bank(walls[index][0].side, walls[index][1]) for index in sorted(walls)]
    for k, bank in enumerate(banks):
        bank.build(mesh)
        build_edge_pebbles(mesh, bank)
        build_bank_corner(mesh, bank, banks[(k + 1) % len(banks)])


def soil_bank(side, ruined):
    """The soil a century built up against this wall (ruined: its openings)."""
    doors = [r.opening for r in ruined if r.opening.kind == "door"]
    return SoilBank(side, HOUSE_1_RUIN.nature.soil_build_up_metres, doors)


def floor_holes_of(plan, storey):
    """The holes a floor rotted through."""
    return [hole for hole in plan.floor_holes if hole.storey == storey]


def walls_outlines(walls):
    return {index: grid.outline for index, (grid, _) in walls.items()}


def top_floor_at(plan, sags, walls):
    """The top floor's height at a plan point, or None where it has a hole or fell with the corner."""
    top = len(STOREYS.floors) - 1
    half = inside_half(top)
    holes = floor_holes_of(plan, top)
    collapse = CornerCollapse(walls_outlines(walls), STOREYS.floors[top])

    def floor_at(x, y):
        if abs(x) > half[0] or abs(y) > half[1] or is_in_hole(x, y, holes) or collapse.has_fallen(x, y):
            return None
        return STOREYS.floors[top] - sag_at(x, y, half, sags[top])

    return floor_at


def fallen_area(fallen_roof):
    """The part of the top floor under the fallen roof, as (x0, x1, y0, y1), to drop its rafters in."""
    half = inside_half(len(STOREYS.floors) - 1)
    xs = [x for x, _ in fallen_roof.outline]
    return -half[0], min(max(xs), half[0]), -half[1], half[1]


def broken_walls(plan):
    """Each wall's outline and how its openings fared. An opening the break cut through took the wall above its sill
    with it, so the outlines are notched there and the openings looked at again."""
    pier, eaves = max(WALL_THICKNESS), house_1.LAYOUT.eaves
    holes = {side.index: ruin_openings(side) for side in sides()}
    outlines = wall_outlines(sides(), plan, eaves, pier)
    notches = {side.index: [r.opening for r in ruined_openings(side, holes[side.index], outlines[side.index],
                                                               plan.failed_lintels) if r.fate == BROKEN]
               for side in sides()}
    outlines = wall_outlines(sides(), plan, eaves, pier, notches)
    return outlines, {side.index: ruined_openings(side, holes[side.index], outlines[side.index], plan.failed_lintels)
                      for side in sides()}


def floor_sags():
    """How far each floor sags, drawn after the damage plan from the same stream."""
    return [state.ruin_rng.uniform(*HOUSE_1_RUIN.floors.sag_metres) for _ in STOREYS.floors]


def sill_spots(side, ruined):
    """Tufts on the stone sills of the windows still standing."""
    spots = []
    for r in ruined:
        opening = r.opening
        key = (side.index, r.index, 605)
        if r.fate == BROKEN or opening.kind != "window" or opening.balcony or chance(*key, 1) >= SILL_WEED_CHANCE:
            continue
        s = opening.s + (2 * chance(*key, 2) - 1) * SILL_WEED_OFF_MIDDLE * opening.width
        low, high = SILL_WEED_SCALE
        root = side.point(s, opening.bottom - SILL_TOP_BELOW, SILL_MIDDLE_OUT)
        spots.append(WeedSpot(tuple(root), GRASS, low + (high - low) * chance(*key, 3), key))
    return spots


def build_ruin(fidelity):
    """The ruin at a fidelity, and its plants: where its weeds grow and how its ivy grew (they are added to the game model
    after the bake)."""
    plan = damage_plan()
    state.begin(house_1.LAYOUT, fidelity)
    state.ruin_rng.seed(0)
    sags = floor_sags()
    outlines, openings = broken_walls(plan)
    fates = (stone_fates(outlines, openings), frame_remnants(openings))
    parts = RuinParts(Mesh(), Mesh(), Mesh(), Mesh(), tuple(Mesh() for _ in STOREYS.floors))
    walls = {}
    for side in sides():
        grid = build_wall(parts, side, plan, outlines[side.index], openings[side.index], fates)
        walls[side.index] = (grid, openings[side.index])
    rooms = build_rooms(parts, plan, sags, walls)
    build_soil_banks(parts.detail, walls)
    build_litter(parts.detail, walls)
    parts.masonry.wear_blocks()
    roof_weeds = build_ruined_roof(parts.roof, parts.detail, plan, HOUSE_1_RUIN.roof)
    roof_weeds += build_ruined_chimney(parts.detail, house_1.CHIMNEY_XY, house_1.CHIMNEY_SIZE)
    objects = [*bevelled_parts(parts.stone, parts.detail, parts.masonry), parts.roof.to_object("Roof")]
    objects += [mesh.to_object(f"Storey{k}") for k, mesh in enumerate(parts.storeys)]
    if fidelity.has_lettering:
        objects += [build_lettering(text, position, facing) for text, position, facing, _ in state.lettering]
    house = join(objects, objects[1], MODEL + "Detailed" if fidelity.is_detailed else MODEL)
    ivy_walls = {index: IvyWall(grid, behind_masonry(grid.side, ruined), tuple(opening_rect(r.opening) for r in ruined))
                 for index, (grid, ruined) in walls.items()}
    ground = ground_surface(walls, plan, rooms[1])
    spots = weed_spots(walls, plan, rooms) + roof_weeds + tuft_spots(sides(), ground.height_at, by_a_door(walls))
    spots += bank_edge_tufts(ground)
    ivy = grow_ivy(ivy_walls, plan, HOUSE_1_RUIN.nature)
    grow_ground_ivy(ivy, plan, ground)
    dress_ivy(ivy)
    dress_canopy(ivy)
    audit_growth(ivy)
    ivy.cards += scatter_litter(sides(), ivy.cards, ground)
    print(f"Ivy: {len(ivy.cards)} cards with litter, {len(ivy.trunks)} trunk stretches")
    if fidelity.is_detailed:
        paint_ruin_grime(walls, ivy)
        paint_ivy(ivy.mass.fields, ruin_atlas(), sides())
    return house, (spots, ivy)


def with_plants(house, plants):
    """The game model with its weeds joined in, and the ivy's own objects: all after the bake, so the plants cast no
    baked shadow on the walls."""
    spots, ivy = plants
    return join([house, build_weeds(spots)], house, MODEL), (build_ivy_body(ivy), build_ivy_leaves(ivy))


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(house_1.LAYOUT, slot_colours(), weathering())
    detailed, _ = build_ruin(DETAILED)
    house, plants = build_ruin(SLIM)
    remove_hidden_faces(house)
    bake(detailed, house, BAKES)
    house, ivy_parts = with_plants(house, plants)
    export(house, OUTPUT, ivy_parts)
    save_blend(BLEND_OUTPUT)
    if "--preview" in args:
        render_previews(args[args.index("--preview") + 1])


if __name__ == "__main__":
    main()
