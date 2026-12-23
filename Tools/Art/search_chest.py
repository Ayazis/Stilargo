"""The three low chests, each its own piece of joinery: W2 a three-drawer chest on short legs, W3 a dresser with a
cupboard door beside two drawers on a bracket plinth, W4 a long sideboard on tall tapered legs. All share the top row
of drawers, whose left one opens."""
import random

from kit.aged_hardware import hinge, knob, lost_knob, ring_pull
from kit.furniture import add_socket, loft, new_root
from kit.weathered_board import Wear, aged, board, split_board
from search_furniture_parts import (FRAME_WOOD, HALF_DEPTH, PANEL_WOOD, STAND_DISTANCE, WIDTHS, X, Y, Z, Face,
                                    PanelStyle, Piece, finish_part, framed_panel, new_mesh, place_board, tilt)

SEED = 7
CHEST_HEIGHT = 0.9
TOP_THICKNESS = 0.05
UNDER_TOP = CHEST_HEIGHT - TOP_THICKNESS
POST = 0.065
POST_INSET = 0.025  # the carcass sits inside the top's overhang
CHEST_FRONT = -0.21  # front face of the corner posts
CHEST_BACK = 0.24
PLINTH_HEIGHT = 0.11
SIDEBOARD_LEG_HEIGHT = 0.27
DRAWER_RAIL = 0.022
DRAWER_ROWS = 3
DRAWER_GAP = 0.007
DRAWER_FRONT_Y = -0.224
DRAWER_FRONT_THICKNESS = 0.022
DRAWER_BOX_DEPTH = 0.37
DRAWER_WALL = 0.018
DRAWER_WALL_SHARE = 0.8  # box walls' height as a share of the front's
TOP_COLUMNS = {"W2": 1, "W3": 1, "W4": 2}
TOP_ROW = DRAWER_ROWS - 1
TWO_PULL_WIDTH = 0.55
FRONT_FACE = Face(Y, -1, DRAWER_FRONT_Y)
RAIL_FACE = Face(Y, -1, CHEST_FRONT + 0.002)
DOOR_STYLE = PanelStyle(stile=0.055, thickness=0.022, recess=0.01, plank_thickness=0.01)


def drawer_zone(width):
    """Left edge, width, bottom and height of the space the drawers share."""
    inner = width - POST_INSET * 2 - 0.06 * 2
    bottom, top = PLINTH_HEIGHT + 0.002, UNDER_TOP - 0.009
    return -inner / 2, inner, bottom, top - bottom


def row_span(width, row):
    """Bottom and top of a drawer row, rails excluded."""
    _, _, bottom, height = drawer_zone(width)
    cell = (height - DRAWER_RAIL * (DRAWER_ROWS - 1)) / DRAWER_ROWS
    low = bottom + row * (cell + DRAWER_RAIL)
    return low, low + cell


def cell_of(x0, x1, z0, z1):
    """(centre_x, centre_z, width, height) of the front that fills an opening."""
    return ((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0 - DRAWER_GAP * 2, z1 - z0 - DRAWER_GAP)


def columns_of(width, count):
    """The x spans of `count` equal openings across the chest."""
    left, inner, _, _ = drawer_zone(width)
    opening = (inner - DRAWER_RAIL * (count - 1)) / count
    return [(left + i * (opening + DRAWER_RAIL), left + i * (opening + DRAWER_RAIL) + opening) for i in range(count)]


def open_cell(size):
    width = WIDTHS[size]
    x0, x1 = columns_of(width, TOP_COLUMNS[size])[0]
    return cell_of(x0, x1, *row_span(width, TOP_ROW))


def build_chest(size):
    width = WIDTHS[size]
    name = f"LowChest_{size}"
    rng = random.Random(f"{SEED}{name}")
    root = new_root(name)
    body = new_mesh()
    build_top(body, width, rng)
    build_posts(body, width, rng, LEG_HEIGHTS[size])
    build_back(body, width, rng, carcass_floor(size))
    FRONTS[size](body, width, rng)
    finish_part("Body", body, root, rng)
    return add_open_drawer(root, open_cell(size), rng)


def carcass_floor(size):
    return SIDEBOARD_LEG_HEIGHT if size == "W4" else PLINTH_HEIGHT - 0.015


def build_top(mesh, width, rng):
    """Three warped planks, the front one split, over a worn moulding."""
    depth = HALF_DEPTH * 2
    edges = (-HALF_DEPTH, -HALF_DEPTH + depth * 0.36, -HALF_DEPTH + depth * 0.69, HALF_DEPTH)
    for index, (y0, y1) in enumerate(zip(edges, edges[1:])):
        wear = Wear(bow=rng.uniform(-0.002, 0.0), twist=rng.uniform(-0.003, 0.003), cup=-0.0015, grain=0.0018,
                    chips=2 if index == 0 else 1)
        if index == 0:
            wear = split_board(wear, width * 0.28)
        inset = rng.uniform(0.0, 0.008)
        board(mesh, (inset / 2, (y0 + y1) / 2, CHEST_HEIGHT - TOP_THICKNESS / 2 - 0.0005),
              (width - inset, y1 - y0 - 0.005, TOP_THICKNESS), X, (Z, 1), PANEL_WOOD, rng, wear)
    outer = width / 2 - 0.014
    # Thin enough to stay clear of the top drawers, which slide out right under it.
    board(mesh, (0, CHEST_FRONT - 0.004, UNDER_TOP - 0.0055), (outer * 2, 0.026, 0.013), X, (Y, -1), FRAME_WOOD, rng,
          Wear(bow=rng.uniform(-0.001, 0.001), grain=0.0006, chips=2))


def post_centres(width):
    x = width / 2 - POST_INSET - POST / 2
    return [(sx * x, y) for sx in (-1, 1) for y in (CHEST_FRONT + POST / 2, CHEST_BACK - POST / 2)]


def build_posts(mesh, width, rng, leg_height):
    """Corner posts running to the floor; the feet are worn round, and the front ones have lost wood."""
    for x, y in post_centres(width):
        if leg_height is None:
            board(mesh, (x, y, (UNDER_TOP + 0.012) / 2), (POST, POST, UNDER_TOP - 0.012), Z, (Y, -1), FRAME_WOOD, rng,
                  Wear(twist=rng.uniform(-0.002, 0.002), chips=2))
            worn_foot(mesh, x, y, 0.016, POST, rng)
        else:
            board(mesh, (x, y, (UNDER_TOP + leg_height) / 2), (POST, POST, UNDER_TOP - leg_height), Z, (Y, -1),
                  FRAME_WOOD, rng, Wear(chips=2))
            worn_foot(mesh, x, y, leg_height + 0.004, POST * 0.95, rng)


def worn_foot(mesh, x, y, top, width, rng):
    """A foot narrowing from `top` to a rubbed, uneven sole on the floor."""
    tall = top > 0.1
    levels = ((top, width), (top * 0.55, width * 0.82), (0.018, width * 0.62), (0.0, width * 0.5)) if tall else \
        ((top, width), (top * 0.45, width * 0.9), (0.0, width * 0.68))
    rings = []
    for z, side in levels:
        half = side / 2 * rng.uniform(0.9, 1.0)
        dx, dy = rng.uniform(-0.002, 0.002), rng.uniform(-0.002, 0.002)
        cut = half * 0.35
        rings.append([(x + dx + a, y + dy + b, z) for a, b in
                      ((-half + cut, -half), (half - cut, -half), (half, -half + cut), (half, half - cut),
                       (half - cut, half), (-half + cut, half), (-half, half - cut), (-half, -half + cut))])
    loft(mesh, rings, FRAME_WOOD)


def build_back(mesh, width, rng, floor):
    inner = width / 2 - POST_INSET - 0.012
    count = max(3, round(inner * 2 / 0.19))
    step = inner * 2 / count
    for i in range(count):
        board(mesh, (-inner + step * (i + 0.5), CHEST_BACK - 0.014, (floor + UNDER_TOP) / 2),
              (step - 0.005, 0.016, UNDER_TOP - floor), Z, (Y, 1), FRAME_WOOD, rng, aged(rng))
    board(mesh, (0, 0.012, floor + 0.01), (inner * 2 - POST, 0.39, 0.016), X, (Z, 1), FRAME_WOOD, rng, aged(rng, 0.3))


def side_face(width, side):
    return Face(X, side, side * (width / 2 - POST_INSET - 0.008))


def build_upright_sides(mesh, width, rng, floor):
    """Panelled ends: upright planks between two rails."""
    for side in (-1, 1):
        face = side_face(width, side)
        y0, y1 = CHEST_FRONT + POST - 0.004, CHEST_BACK - POST + 0.004
        for z0, z1 in ((floor, floor + 0.065), (UNDER_TOP - 0.075, UNDER_TOP - 0.004)):
            place_board(mesh, face, (y0, y1, z0, z1), 0.0, 0.026, "across", FRAME_WOOD, rng)
        for half in ((y0, (y0 + y1) / 2 - 0.003), ((y0 + y1) / 2 + 0.003, y1)):
            place_board(mesh, face, (*half, floor + 0.04, UNDER_TOP - 0.05), 0.012 + rng.uniform(0, 0.002), 0.012,
                        "up", PANEL_WOOD, rng)


def build_lying_sides(mesh, width, rng, floor):
    """Ends boarded with three lying planks, one slipped."""
    step = (UNDER_TOP - floor) / 3
    for side in (-1, 1):
        face = side_face(width, side)
        for i in range(3):
            slip = 0.008 if i == 1 else 0.0
            place_board(mesh, face, (CHEST_FRONT + POST - 0.006, CHEST_BACK - POST + 0.006,
                                     floor + i * step + 0.003, floor + (i + 1) * step - 0.003 - slip),
                        0.008 + rng.uniform(0, 0.003), 0.016, "across", PANEL_WOOD, rng)


def front_rail(mesh, x0, x1, z0, z1, rng):
    """A bar of the front frame between drawers; its grain follows the longer side."""
    grain = "across" if x1 - x0 > z1 - z0 else "up"
    place_board(mesh, RAIL_FACE, (x0, x1, z0, z1), 0.0, 0.032, grain, FRAME_WOOD, rng, aged(rng, 0.3, 0.0))


def build_top_row(mesh, width, size, rng):
    """The fixed drawers of the top row (the left one is the moving one), their dividers and the dust board."""
    low, high = row_span(width, TOP_ROW)
    left, inner, _, _ = drawer_zone(width)
    front_rail(mesh, left - 0.004, -left + 0.004, low - DRAWER_RAIL, low, rng)
    board(mesh, (0, 0.02, low - DRAWER_RAIL / 2 - 0.002), (inner + 0.02, 0.4, 0.012), X, (Z, 1), FRAME_WOOD, rng,
          Wear(chips=0))
    openings = columns_of(width, TOP_COLUMNS[size])
    for (_, end), (start, _) in zip(openings, openings[1:]):
        front_rail(mesh, end, start, low, high, rng)
    for x0, x1 in openings[1:]:
        add_fixed_drawer(mesh, cell_of(x0, x1, low, high), rng)


def drawer_front(mesh, cell, rng, depth=0.0, roll=0.0, split=0.0):
    x, z, width, height = cell
    wear = Wear(bow=rng.uniform(-0.002, 0.002), twist=rng.uniform(-0.003, 0.003), cup=rng.uniform(-0.002, 0.001),
                grain=0.002, chips=3, split=split)
    place_board(mesh, FRONT_FACE, (x - width / 2, x + width / 2, z - height / 2, z + height / 2), depth,
                DRAWER_FRONT_THICKNESS, "across", PANEL_WOOD, rng, wear, tilt(roll))


def pull_points(cell, depth=0.0):
    x, z, width, _ = cell
    spread = min(width * 0.27, 0.3)
    across = (x - spread, x + spread) if width > TWO_PULL_WIDTH else (x,)
    return [(a, DRAWER_FRONT_Y + depth - 0.001, z) for a in across]


def add_fixed_drawer(mesh, cell, rng, fitting=knob, lost=None):
    """A drawer front that no longer lines up; `lost` names the pull that is gone."""
    depth, roll = rng.uniform(0.0, 0.009), rng.choice((-1, 1)) * rng.uniform(0.9, 2.0)
    split = cell[2] * 0.3 if rng.random() < 0.4 else 0.0
    drawer_front(mesh, cell, rng, depth, roll, split)
    for index, point in enumerate(pull_points(cell, depth)):
        (lost_knob if index == lost else fitting)(mesh, point)


def chest_front(mesh, width, rng):
    """W2: three drawers one above another, short legs and a scalloped-out apron."""
    build_upright_sides(mesh, width, rng, PLINTH_HEIGHT - 0.02)
    build_top_row(mesh, width, "W2", rng)
    left = drawer_zone(width)[0]
    x0, x1 = columns_of(width, 1)[0]
    add_fixed_drawer(mesh, cell_of(x0, x1, *row_span(width, 1)), rng, lost=1)
    add_fixed_drawer(mesh, cell_of(x0, x1, *row_span(width, 0)), rng)
    front_rail(mesh, left - 0.004, -left + 0.004, row_span(width, 0)[1], row_span(width, 1)[0], rng)
    front_rail(mesh, left - 0.004, -left + 0.004, PLINTH_HEIGHT - 0.045, PLINTH_HEIGHT, rng)


def dresser_front(mesh, width, rng):
    """W3: a panelled door on the left, two drawers on the right, lying end boards and a bracket plinth."""
    build_lying_sides(mesh, width, rng, PLINTH_HEIGHT - 0.02)
    build_top_row(mesh, width, "W3", rng)
    left, inner, bottom, _ = drawer_zone(width)
    split_x = left + inner * 0.42
    top = row_span(width, 1)[1]
    fixed_door(mesh, (left + 0.004, split_x - 0.004, bottom + 0.004, top - 0.004), (-1, lost_knob), rng)
    front_rail(mesh, split_x, split_x + 0.036, bottom, top, rng)
    for row in (0, 1):
        add_fixed_drawer(mesh, cell_of(split_x + 0.036, -left, *row_span(width, row)), rng,
                         lost=0 if row == 0 else None)
    front_rail(mesh, split_x + 0.036, -left + 0.004, row_span(width, 0)[1], row_span(width, 1)[0], rng)
    bracket_plinth(mesh, width, rng)


def sideboard_front(mesh, width, rng):
    """W4: two doors flanking a deep drawer, raised on tapered legs with side stretchers."""
    build_upright_sides(mesh, width, rng, SIDEBOARD_LEG_HEIGHT)
    build_top_row(mesh, width, "W4", rng)
    left, inner, _, _ = drawer_zone(width)
    low, high = SIDEBOARD_LEG_HEIGHT + 0.035, row_span(width, 1)[1]
    door_width = inner * 0.31
    fixed_door(mesh, (left + 0.004, left + door_width, low + 0.004, high - 0.004), (-1, ring_pull), rng)
    fixed_door(mesh, (-left - door_width, -left - 0.004, low + 0.004, high - 0.004), (1, ring_pull), rng, roll=1.4)
    for x in (left + door_width, -left - door_width - 0.034):
        front_rail(mesh, x, x + 0.034, low, high, rng)
    middle = left + door_width + 0.034
    split_z = low + (high - low) * 0.45
    add_fixed_drawer(mesh, cell_of(middle, -middle, split_z + DRAWER_RAIL, high), rng, fitting=ring_pull, lost=1)
    add_fixed_drawer(mesh, cell_of(middle, -middle, low, split_z), rng, fitting=ring_pull)
    front_rail(mesh, middle, -middle, split_z, split_z + DRAWER_RAIL, rng)
    front_rail(mesh, left - 0.004, -left + 0.004, SIDEBOARD_LEG_HEIGHT - 0.012, low, rng)
    stretchers(mesh, width, rng)


def fixed_door(mesh, rect, hanging, rng, roll=0.0):
    """A small panelled door that stays shut; `hanging` = (hinge side, pull)."""
    x0, x1, z0, z1 = rect
    side, pull = hanging
    face = Face(Y, -1, CHEST_FRONT - 0.008)
    framed_panel(mesh, face, rect, ((z0, z0 + 0.06), (z1 - 0.06, z1)), DOOR_STYLE, rng)
    hinge_x, towards = (x0, 1) if side < 0 else (x1, -1)
    for z in (z0 + 0.07, z1 - 0.07):
        hinge(mesh, (hinge_x, face.at + 0.004, z), face.at - 0.001, towards * 0.075)
    pull_x = x1 - 0.028 if side < 0 else x0 + 0.028
    pull(mesh, (pull_x, face.at - 0.002, (z0 + z1) / 2))


def bracket_plinth(mesh, width, rng):
    """A skirt cut out into bracket feet, its ends curving down to the floor."""
    outer = width / 2 - 0.012
    board(mesh, (0, CHEST_FRONT + 0.002, PLINTH_HEIGHT - 0.022), (outer * 2, 0.034, 0.048), X, (Y, -1), FRAME_WOOD,
          rng, Wear(bow=-0.002, chips=3))
    for side in (-1, 1):
        board(mesh, (side * (outer - 0.017), 0.015, PLINTH_HEIGHT - 0.03), (0.034, 0.4, 0.05), Y, (X, side),
              FRAME_WOOD, rng, aged(rng, 0.4))
        outline = ((side * outer, 0.0), (side * (outer - 0.12), 0.0), (side * (outer - 0.135), 0.03),
                   (side * (outer - 0.185), 0.052), (side * (outer - 0.2), PLINTH_HEIGHT - 0.04),
                   (side * outer, PLINTH_HEIGHT - 0.04))
        loft(mesh, [[(x, y, z) for x, z in outline] for y in (CHEST_FRONT - 0.014, CHEST_FRONT + 0.018)], FRAME_WOOD)


def stretchers(mesh, width, rng):
    x = width / 2 - POST_INSET - POST / 2
    for side in (-1, 1):
        board(mesh, (side * x, 0.015, 0.1), (0.028, CHEST_BACK - CHEST_FRONT - POST, 0.035), Y, (Z, 1), FRAME_WOOD,
              rng, aged(rng))
    board(mesh, (0, 0.015, 0.1), (x * 2 - 0.02, 0.045, 0.024), X, (Z, 1), FRAME_WOOD, rng, Wear(bow=-0.006, chips=2))


def build_drawer_box(mesh, cell, rng):
    """Boarded sides, back and floor behind the moving front; returns the floor's top."""
    x, z, width, height = cell
    wall_height = height * DRAWER_WALL_SHARE
    floor = z - height / 2 + 0.012
    front = DRAWER_FRONT_Y + DRAWER_FRONT_THICKNESS
    back = front + DRAWER_BOX_DEPTH
    outer = width - 0.03
    for side in (-1, 1):
        board(mesh, (x + side * (outer - DRAWER_WALL) / 2, (front + back) / 2, floor + wall_height / 2),
              (DRAWER_WALL, back - front, wall_height), Y, (X, side), PANEL_WOOD, rng, Wear(grain=0.001, chips=2))
    board(mesh, (x, back - DRAWER_WALL / 2, floor + wall_height / 2),
          (outer - DRAWER_WALL * 2, DRAWER_WALL, wall_height), X, (Y, 1), PANEL_WOOD, rng, Wear(chips=1))
    inner = outer - DRAWER_WALL * 2
    half = (back - DRAWER_WALL - front) / 2
    for i in range(2):
        board(mesh, (x, front + half * (i + 0.5), floor + 0.006), (inner, half - 0.003, 0.012), X, (Z, 1), FRAME_WOOD,
              rng, Wear(grain=0.001, chips=0))
    return floor + 0.012


def add_open_drawer(root, cell, rng):
    x, z, _, _ = cell
    mesh = new_mesh()
    drawer_front(mesh, cell, rng, roll=0.45)
    for point in pull_points(cell):
        knob(mesh, point)
    floor = build_drawer_box(mesh, cell, rng)
    drawer = finish_part("Drawer_Open", mesh, root, rng, (x, DRAWER_FRONT_Y + DRAWER_FRONT_THICKNESS, z))
    add_socket("Socket_Handle", root, (x, -HALF_DEPTH, z))
    add_socket("Socket_Stand", root, (x, -STAND_DISTANCE, 0.0))
    loot = add_socket("Socket_Loot", drawer, (x, -0.09, floor))
    return Piece(root, drawer=drawer, loot_socket=loot)


FRONTS = {"W2": chest_front, "W3": dresser_front, "W4": sideboard_front}
# None: the posts themselves reach the floor. Otherwise the height the tapered legs take over from them.
LEG_HEIGHTS = {"W2": None, "W3": None, "W4": SIDEBOARD_LEG_HEIGHT}
