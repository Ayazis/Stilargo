"""What every ruin on the shared kit is made of, whatever its plan: the colours a century left, where dressed stone
hides the brick, moss in damp room corners and the tufts on standing sills."""
from kit import state
from kit.broken_wall import chance
from kit.masonry import ARCH_THICK
from kit.ruined_masonry import BROKEN, SILL_MIDDLE_OUT, SILL_TOP_BELOW, SURROUND_REACH
from kit.weeds import GRASS, WeedSpot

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


# Dressed stone covers the wall face: the quoins this far from each corner; a surround from this far below its opening
# to this far above its arch; the cornice band, from this far below it.
QUOIN_REACH = 0.62
SURROUND_BELOW = 0.2
SURROUND_ABOVE = 0.1
CORNICE_BELOW = 0.02

# Moss in the room corners where the damp gathers: on the ground floor, and on upper floors open to the rain. Each
# corner holds this many cushions, this wide and tall (metres), within this far of the corner along both walls.
DAMP_CORNER_CUSHIONS = (3, 6)
DAMP_CUSHION_WIDTH = (0.12, 0.35)
DAMP_CUSHION_HEIGHT = (0.025, 0.06)
DAMP_CORNER_REACH = 0.7
SILL_WEED_CHANCE = 0.45  # a tuft on a window's stone sill, off its middle by up to this share of its width
SILL_WEED_OFF_MIDDLE = 0.4
SILL_WEED_SCALE = (0.45, 0.85)


def opening_rect(opening):
    return opening.left, opening.right, opening.bottom, opening.top


def behind_masonry(side, ruined):
    """Where dressed stone covers the wall face, so no brick missing there would show: the quoins, the surrounds and
    the cornice band."""
    layout, length, eaves = state.layout, side.length, state.layout.eaves
    areas = [(-QUOIN_REACH, QUOIN_REACH, 0.0, eaves), (length - QUOIN_REACH, length + QUOIN_REACH, 0.0, eaves),
             (0.0, length, eaves - layout.cornice - CORNICE_BELOW, eaves)]
    areas += [(r.opening.left - SURROUND_REACH, r.opening.right + SURROUND_REACH, r.opening.bottom - SURROUND_BELOW,
               r.opening.top + ARCH_THICK + SURROUND_ABOVE) for r in ruined if r.fate != BROKEN]
    return tuple(areas)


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
