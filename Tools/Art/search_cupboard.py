"""The three tall cupboards, each its own piece of joinery: W2 a plain plank wardrobe under a flat plank top, W3 a
press with a low gable and raised lower panels, W4 a three-panelled armoire with fixed bays, dentils and a deep
plinth."""
import math
import random

from mathutils import Matrix

from kit.aged_hardware import hinge
from kit.furniture import add_socket, loft, new_root
from kit.weathered_board import Wear, aged, board, split_board
from search_furniture_parts import (FRAME_WOOD, HALF_DEPTH, PANEL_WOOD, STAND_DISTANCE, WIDTHS, X, Y, Z, Face,
                                    PanelStyle, Piece, finish_part, framed_panel, new_mesh, place_board, plank_run)
from search_lock import LOCK_HEIGHT, LOCK_X, add_locks

SEED = 7
SIDE_INSET = 0.025  # carcass sides inside the cornice's overhang
SIDE_THICKNESS = 0.035
CARCASS_FRONT = -0.2
CARCASS_BACK = 0.235
CARCASS_TOP = 1.885
TOTAL_HEIGHT = 1.998
DOOR_FRONT = -0.222  # the hinge axis
FRAME_FRONT = -0.23  # front face of a door's frame
DOOR_BOTTOM = 0.115
DOOR_TOP = 1.882
DOOR_GAP = 0.006
MAX_DOOR_WIDTH = 0.72
HINGE_CLEARANCE = 0.026  # between a door's hinge axis and the fixed planks beside it
NARROW_BAY = 0.045
HINGE_LEVELS = (0.33, 1.66)
INTERIOR_FLOOR = 0.12
SHELF_TOP = 1.225
SHELF_THICKNESS = 0.028
CRADLE_HEIGHT = 0.72
RACK_PAINT = "ChippedEnamel"
OPEN_DEGREES = 95.0
LOCK_RAIL = (LOCK_HEIGHT - 0.065, LOCK_HEIGHT + 0.055)
DOOR_STYLE = PanelStyle(stile=0.068, thickness=0.028, recess=0.012, plank_thickness=0.012)
SIDE_STYLE = PanelStyle(stile=0.06, thickness=0.03, recess=0.014, plank_thickness=0.012)

# Rifle: the grip sits this far above the stock's end (Rifle.fbx bounds); muzzle up, optic towards viewer's right.
RIFLE_STOCK_BELOW_GRIP = 0.355
RIFLE_DEPTH_Y = 0.12
RIFLE_INSET = 0.24
RIFLE_UPRIGHT = Matrix(((0, 0, 1), (-1, 0, 0), (0, -1, 0)))

# Rails of each variant's door, bottom to top.
DOOR_RAILS = {
    "W2": ((DOOR_BOTTOM, 0.235), LOCK_RAIL, (1.775, DOOR_TOP)),
    "W3": ((DOOR_BOTTOM, 0.215), (0.6, 0.69), LOCK_RAIL, (1.76, DOOR_TOP)),
    "W4": ((DOOR_BOTTOM, 0.21), (0.55, 0.63), LOCK_RAIL, (1.5, 1.575), (1.785, DOOR_TOP)),
}


def build_cupboard(size):
    width = WIDTHS[size]
    name = f"TallCupboard_{size}"
    rng = random.Random(f"{SEED}{name}")
    root = new_root(name)
    door_width = min(MAX_DOOR_WIDTH, width / 2 - SIDE_INSET - SIDE_THICKNESS)
    opening = door_width * 2
    body = new_mesh()
    build_sides(body, width, door_width, rng)
    build_back(body, width, rng)
    build_fixed_bays(body, width, door_width, rng)
    build_interior(body, width, opening, rng)
    CROWNS[size](body, width, rng)
    FEET[size](body, width, rng)
    finish_part("Body", body, root, rng)
    left = add_door(root, size, -1, door_width, rng)
    right = add_door(root, size, 1, door_width, rng)
    closed, broken = add_locks(right, rng)
    rifle_x = -opening / 2 + RIFLE_INSET
    rifle = add_socket("Socket_Rifle", root, (rifle_x, RIFLE_DEPTH_Y, INTERIOR_FLOOR + RIFLE_STOCK_BELOW_GRIP),
                       RIFLE_UPRIGHT)
    add_socket("Socket_Handle", root, (LOCK_X, -HALF_DEPTH, LOCK_HEIGHT))
    add_socket("Socket_Stand", root, (0.0, -STAND_DISTANCE, 0.0))
    loot = add_socket("Socket_Loot", root, (0.0, 0.01, SHELF_TOP))
    return Piece(root, doors=(left, right), lock_closed=closed, lock_broken=broken, loot_socket=loot,
                 rifle_socket=rifle)


def outer_half(width):
    return width / 2 - SIDE_INSET


def build_sides(mesh, width, door_width, rng):
    """Panelled ends and the upright that closes the front beside each door."""
    outer = outer_half(width)
    for side in (-1, 1):
        framed_panel(mesh, Face(X, side, side * outer), (CARCASS_FRONT, CARCASS_BACK, 0.075, CARCASS_TOP),
                     ((0.075, 0.2), (0.98, 1.08), (1.78, CARCASS_TOP)), SIDE_STYLE, rng)
        post_width = min(outer - door_width - 0.003, 0.05)
        if outer - door_width <= NARROW_BAY:
            board(mesh, (side * (outer - post_width / 2), CARCASS_FRONT - 0.008, (0.075 + CARCASS_TOP) / 2),
                  (post_width, 0.032, CARCASS_TOP - 0.075), Z, (Y, -1), FRAME_WOOD, rng, Wear(chips=3))


def build_back(mesh, width, rng):
    inner = outer_half(width) - 0.02
    count = max(4, round(inner * 2 / 0.17))
    step = inner * 2 / count
    for i in range(count):
        board(mesh, (-inner + step * (i + 0.5), CARCASS_BACK - 0.01, (0.08 + CARCASS_TOP) / 2),
              (step - 0.004, 0.016, CARCASS_TOP - 0.08), Z, (Y, -1), FRAME_WOOD, rng, aged(rng))


def build_fixed_bays(mesh, width, door_width, rng):
    """Framed fronts either side of the doors, on a cupboard too wide for two leaves; one has lost a plank."""
    outer = outer_half(width)
    if outer - door_width <= NARROW_BAY:
        return
    face = Face(Y, -1, DOOR_FRONT + 0.006)
    for side in (-1, 1):
        x0, x1 = sorted((side * (door_width + HINGE_CLEARANCE), side * (outer - 0.002)))
        rails = ((0.11, 0.21), (0.55, 0.63), LOCK_RAIL, (1.785, DOOR_TOP))
        style = PanelStyle(stile=0.05, thickness=0.03, recess=0.012)
        for start, end in ((x0, x0 + style.stile), (x1 - style.stile, x1)):
            place_board(mesh, face, (start, end, 0.11, DOOR_TOP), 0.0, style.thickness, "up", FRAME_WOOD, rng)
        for z0, z1 in rails:
            place_board(mesh, face, (x0 + style.stile + 0.002, x1 - style.stile - 0.002, z0, z1), 0.001,
                        style.thickness, "across", FRAME_WOOD, rng)
        top = 1.34 if side > 0 else DOOR_TOP - 0.02
        plank_run(mesh, face, (x0 + style.stile - 0.012, x1 - style.stile + 0.012, 0.14, top), style, rng)


def build_interior(mesh, width, opening, rng):
    """Boarded floor, shelf on its bearers, ceiling and the rifle's cradle."""
    inner = outer_half(width) - SIDE_THICKNESS
    back = CARCASS_BACK - 0.02
    front = CARCASS_FRONT + 0.006
    lying_boards(mesh, (inner * 2 + 0.01, front, back), INTERIOR_FLOOR, 0.024, rng)
    lying_boards(mesh, (inner * 2 + 0.01, front, back), CARCASS_TOP, 0.02, rng)
    lying_boards(mesh, (inner * 2 - 0.004, -0.15, back), SHELF_TOP, SHELF_THICKNESS, rng)
    for side in (-1, 1):
        board(mesh, (side * (inner - 0.012), (back - 0.14) / 2, SHELF_TOP - SHELF_THICKNESS - 0.025),
              (0.024, back + 0.14, 0.045), Y, (X, -side), FRAME_WOOD, rng, aged(rng, 0.3))
    build_rifle_cradle(mesh, -opening / 2 + RIFLE_INSET, back, rng)


def lying_boards(mesh, extent, top, thickness, rng):
    """Two boards running across, from front to back, their faces at height `top`; extent = (width, y0, y1)."""
    width, y0, y1 = extent
    depth = (y1 - y0) / 2
    for i in range(2):
        board(mesh, (0, y0 + depth * (i + 0.5), top - thickness / 2), (width, depth - 0.005, thickness), X, (Z, 1),
              FRAME_WOOD, rng, Wear(bow=rng.uniform(-0.0015, 0.0), grain=0.0012, chips=2))


def build_rifle_cradle(mesh, rifle_x, back, rng):
    """A rack board in flaking pale paint, so the dark rifle stands out of the dark interior, with a rail and two
    pegs."""
    height = 1.08 - INTERIOR_FLOOR
    for i in range(3):
        board(mesh, (rifle_x - 0.02 + (i - 1) * 0.135, back - 0.006, INTERIOR_FLOOR + height / 2),
              (0.13, 0.012, height), Z, (Y, -1), RACK_PAINT, rng, Wear(chips=1))
    rail_front = back - 0.034
    board(mesh, (rifle_x, (rail_front + back - 0.01) / 2, CRADLE_HEIGHT), (0.3, back - 0.01 - rail_front, 0.07), X,
          (Y, -1), FRAME_WOOD, rng, Wear(chips=2))
    for side in (-1, 1):
        mesh.box((rifle_x + side * 0.045, (rail_front + RIFLE_DEPTH_Y - 0.03) / 2, CRADLE_HEIGHT),
                 (0.016, rail_front - RIFLE_DEPTH_Y + 0.03, 0.022), "RustedMetal")


def top_planks(mesh, size, top, rng):
    """A plank lid, three warped boards front to back, the front one split; size = (width, thickness)."""
    width, thickness = size
    edges = (-HALF_DEPTH, -0.09, 0.08, HALF_DEPTH)
    for index, (y0, y1) in enumerate(zip(edges, edges[1:])):
        wear = Wear(bow=rng.uniform(-0.002, 0.0), twist=rng.uniform(-0.003, 0.003), cup=-0.0015, grain=0.0018,
                    chips=2 if index == 0 else 1)
        if index == 0:
            wear = split_board(wear, width * 0.3)
        inset = rng.uniform(0.0, 0.01)
        board(mesh, (inset / 2 * rng.choice((-1, 1)), (y0 + y1) / 2, top - thickness / 2 - 0.001),
              (width - inset, y1 - y0 - 0.005, thickness), X, (Z, 1), PANEL_WOOD, rng, wear)


def moulding(mesh, width, z, height, proud, rng):
    """A strip round the front and ends, `proud` of the carcass."""
    outer = outer_half(width) + proud
    board(mesh, (0, CARCASS_FRONT - 0.02 - proud / 2, z), (outer * 2, 0.04, height), X, (Y, -1), FRAME_WOOD, rng,
          Wear(bow=rng.uniform(-0.002, 0.002), chips=3))
    for side in (-1, 1):
        board(mesh, (side * (outer - 0.02), 0.02, z), (0.04, CARCASS_BACK - CARCASS_FRONT + 0.02, height), Y, (X, side),
              FRAME_WOOD, rng, aged(rng, 0.4))


def flat_crown(mesh, width, rng):
    moulding(mesh, width, 1.911, 0.052, 0.002, rng)
    top_planks(mesh, (width, 0.06), TOTAL_HEIGHT, rng)


def gable_crown(mesh, width, rng):
    """W3: a low two-slope crest over a narrow moulding and a plank lid."""
    moulding(mesh, width, 1.892, 0.018, 0.0, rng)
    top_planks(mesh, (width, 0.028), 1.928, rng)
    half = width / 2 - 0.035
    for side in (-1, 1):
        outline = ((side * half, 1.925), (side * 0.012, 1.925), (side * 0.012, TOTAL_HEIGHT),
                   (side * 0.11, TOTAL_HEIGHT - 0.008), (side * half, 1.944))
        loft(mesh, [[(x, y, z) for x, z in outline] for y in (-0.249, -0.222)], FRAME_WOOD)


def dentil_crown(mesh, width, rng):
    """W4: two mouldings with a row of blocks between, some of them fallen, under the plank lid."""
    moulding(mesh, width, 1.899, 0.028, 0.0, rng)
    count = round((width - 0.1) / 0.075)
    step = (width - 0.1) / count
    missing = set(rng.sample(range(count), 3))
    for i in range(count):
        if i not in missing:
            board(mesh, (-width / 2 + 0.05 + step * (i + 0.5), -0.224, 1.927), (step * 0.55, 0.034, 0.028), Z, (Y, -1),
                  FRAME_WOOD, rng, Wear(chips=0))
    board(mesh, (0, 0.012, 1.927), (width - 0.09, 0.43, 0.028), X, (Z, 1), FRAME_WOOD, rng, Wear(chips=0))
    top_planks(mesh, (width, 0.056), TOTAL_HEIGHT, rng)


def block_feet(mesh, width, rng):
    """W2: a skirt rail on four squat worn blocks, one corner broken away."""
    outer = outer_half(width)
    board(mesh, (0, CARCASS_FRONT - 0.006, 0.085), (outer * 2, 0.036, 0.062), X, (Y, -1), FRAME_WOOD, rng,
          Wear(bow=-0.002, chips=4))
    for side in (-1, 1):
        for y in (CARCASS_FRONT + 0.02, CARCASS_BACK - 0.045):
            foot(mesh, (side * (outer - 0.045), y), (0.092, 0.085, 0.075), rng)


def foot(mesh, at, size, rng):
    """A turned-square foot, pinched at its neck and rubbed round at the sole."""
    x, y = at
    width, depth, height = size
    rings = []
    for z, share in ((0.0, 0.7), (height * 0.18, 0.94), (height * 0.55, 1.0), (height * 0.75, 0.74),
                     (height, 0.82)):
        half_w, half_d = width / 2 * share * rng.uniform(0.94, 1.0), depth / 2 * share * rng.uniform(0.94, 1.0)
        rings.append([(x + half_w * math.cos(a) * 1.12, y + half_d * math.sin(a) * 1.12, z)
                      for a in (math.tau * (k + 0.5) / 8 for k in range(8))])
    loft(mesh, rings, FRAME_WOOD)


def bracket_feet(mesh, width, rng):
    """W3: a plinth cut away between curved brackets."""
    outer = outer_half(width) + 0.012
    board(mesh, (0, CARCASS_FRONT - 0.008, 0.09), (outer * 2, 0.04, 0.046), X, (Y, -1), FRAME_WOOD, rng,
          Wear(bow=-0.002, chips=4))
    for side in (-1, 1):
        outline = ((side * outer, 0.0), (side * (outer - 0.11), 0.0), (side * (outer - 0.125), 0.028),
                   (side * (outer - 0.19), 0.05), (side * (outer - 0.21), 0.07), (side * outer, 0.07))
        loft(mesh, [[(x, y, z) for x, z in outline] for y in (CARCASS_FRONT - 0.028, CARCASS_FRONT + 0.012)],
             FRAME_WOOD)
        board(mesh, (side * (outer - 0.02), 0.015, 0.058), (0.036, 0.44, 0.07), Y, (X, side), FRAME_WOOD, rng,
              Wear(chips=2))
        foot(mesh, (side * (outer - 0.05), CARCASS_BACK - 0.05), (0.08, 0.075, 0.03), rng)


def deep_plinth(mesh, width, rng):
    """W4: a solid boarded base, the front board in two lengths that have settled apart."""
    outer = outer_half(width) + 0.014
    for x0, x1, sag in ((-outer, -0.163, 0.0), (-0.155, outer, 0.005)):
        board(mesh, ((x0 + x1) / 2, CARCASS_FRONT - 0.012, 0.064 - sag), (x1 - x0, 0.036, 0.092), X, (Y, -1),
              FRAME_WOOD, rng, Wear(bow=-0.003, twist=0.003, grain=0.002, chips=5, split=0.0 if sag else 0.3))
    for side in (-1, 1):
        board(mesh, (side * (outer - 0.018), 0.012, 0.064), (0.036, 0.44, 0.092), Y, (X, side), FRAME_WOOD, rng,
              aged(rng, 0.5))
        for y in (CARCASS_FRONT + 0.02, CARCASS_BACK - 0.045):
            foot(mesh, (side * (outer - 0.05), y), (0.085, 0.075, 0.022), rng)


def raised_panel(mesh, rect, rng):
    """A fielded board standing on the planks between two rails."""
    x0, x1, z0, z1 = rect
    face = Face(Y, -1, FRAME_FRONT)
    place_board(mesh, face, (x0 + 0.035, x1 - 0.035, z0 + 0.035, z1 - 0.035), 0.002, 0.012, "up", PANEL_WOOD, rng,
                Wear(bow=0.002, grain=0.0016, chips=3, split=(z1 - z0) * 0.5))


def add_door(root, size, side, width, rng):
    """A framed and planked leaf, ledged and braced on the inside; `side` is -1 for the left door, 1 for the right.
    Origin on the hinge axis."""
    hinge_x = side * width
    meeting_x = side * DOOR_GAP / 2
    x0, x1 = sorted((hinge_x, meeting_x))
    mesh = new_mesh()
    rails = DOOR_RAILS[size]
    framed_panel(mesh, Face(Y, -1, FRAME_FRONT), (x0, x1, DOOR_BOTTOM, DOOR_TOP), rails, DOOR_STYLE, rng)
    if size == "W3":
        raised_panel(mesh, (x0 + DOOR_STYLE.stile, x1 - DOOR_STYLE.stile, rails[0][1], rails[1][0]), rng)
    build_door_inside(mesh, (x0, x1), side, rng)
    for level in HINGE_LEVELS:
        hinge(mesh, (hinge_x, DOOR_FRONT, level), FRAME_FRONT, -side * min((x1 - x0) * 0.4, 0.2))
    name = "Door_Left" if side < 0 else "Door_Right"
    return finish_part(name, mesh, root, rng, (hinge_x, DOOR_FRONT, DOOR_BOTTOM))


def build_door_inside(mesh, span, side, rng):
    """Two ledges and the brace rising from the hinge side, seen when the door stands open."""
    x0, x1 = span
    face = Face(Y, 1, DOOR_FRONT + 0.031)
    low, high = HINGE_LEVELS
    for level in HINGE_LEVELS:
        place_board(mesh, face, (x0 + 0.04, x1 - 0.04, level - 0.05, level + 0.05), 0.0, 0.014, "across", PANEL_WOOD,
                    rng)
    centre, reach = (x0 + x1) / 2, (x1 - x0) / 2 - 0.085
    run_x, run_z = -side * reach * 2, high - low - 0.1
    board(mesh, (centre, face.at - 0.008, (low + high) / 2), (0.085, 0.012, math.hypot(run_x, run_z)), Z, (Y, 1),
          PANEL_WOOD, rng, Wear(chips=1), Matrix.Rotation(math.atan2(run_x, run_z), 3, "Y"))


CROWNS = {"W2": flat_crown, "W3": gable_crown, "W4": dentil_crown}
FEET = {"W2": block_feet, "W3": bracket_feet, "W4": deep_plinth}
