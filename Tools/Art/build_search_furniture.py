"""The start house's searchable furniture and its loot (docs/start-house-search-assets.md): a low chest of drawers and
a tall plank cupboard in three widths, a canvas pack, a brass key and a cash tray.

Conventions (Blender space, metres): root at the floor centre of the footprint, Z up, the front faces -Y (Unity +Z).
"Left" and "right" are as seen by someone facing the front. One FBX per piece; the moving drawer and doors are
separate objects whose origins are their closed position and hinge axes. Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_search_furniture.py -- [--preview <folder>]
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from canal_kit import BLEND_ROOT, MODEL_ROOT, Mesh, make_materials
from kit import furniture
from kit.furniture import add_part, add_socket, chamfer_box, loft, new_root, planks, torus

FOLDER = MODEL_ROOT / "SearchFurniture"
SEED = 7
WIDTHS = {"W2": 1.0, "W3": 1.5, "W4": 2.0}
HALF_DEPTH = 0.25

# Chest of drawers.
CHEST_HEIGHT = 0.9
TOP_THICKNESS = 0.055
POST = 0.06
CHEST_FRONT = -0.21  # front face of the corner posts
CHEST_BACK = 0.24
PLINTH_HEIGHT = 0.11
DRAWER_RAIL = 0.022
DRAWER_GAP = 0.007
DRAWER_FRONT_Y = -0.224
DRAWER_FRONT_THICKNESS = 0.022
DRAWER_BORDER = 0.04
DRAWER_RECESS = 0.014
DRAWER_BOX_DEPTH = 0.37
DRAWER_WALL = 0.022
DRAWER_WALL_SHARE = 0.8  # box walls' height as a share of the front's
# Drawers per row, bottom to top: fewer and wider on top, so the open one reads as a big shape from above.
DRAWER_COLUMNS = {"W2": (1, 1, 1), "W3": (2, 2, 1), "W4": (3, 3, 2)}
TWO_PULL_WIDTH = 0.85
STAND_DISTANCE = 0.75

# Cupboard.
SIDE_INSET = 0.025  # carcass sides inside the cornice's overhang
SIDE_THICKNESS = 0.035
CARCASS_FRONT = -0.2
CARCASS_BACK = 0.235
DOOR_FRONT = -0.222
DOOR_THICKNESS = 0.02
DOOR_BOTTOM = 0.115
DOOR_TOP = 1.882
DOOR_GAP = 0.006
MAX_DOOR_WIDTH = 0.72
STILE_WIDTH = 0.015
BAY_SETBACK = 0.01
HINGE_CLEARANCE = 0.026  # between a door's hinge axis and the fixed planks beside it
DOOR_PLANK_WIDTH = 0.15
BATTEN_THICKNESS = 0.018
BATTEN_HEIGHT = 0.11
BATTEN_CHAMFER = 0.011
BRACE_WIDTH = 0.095
BATTEN_LEVELS = (0.33, 1.66)
INSIDE_LEDGE_THICKNESS = 0.008
INTERIOR_FLOOR = 0.12
SHELF_TOP = 1.225
SHELF_THICKNESS = 0.028
CRADLE_HEIGHT = 0.72
LOCK_HEIGHT = 1.08
LOCK_X = 0.085  # the staple, on the right door
PADLOCK_SCALE = 1.35  # oversized a little, so the lock still reads from the RTS camera
OPEN_DEGREES = 95.0

# Rifle: the grip sits this far above the stock's end (Rifle.fbx bounds); muzzle up, optic towards viewer's right.
RIFLE_STOCK_BELOW_GRIP = 0.355
RIFLE_DEPTH_Y = 0.12
RIFLE_INSET = 0.24
RIFLE_UPRIGHT = Matrix(((0, 0, 1), (-1, 0, 0), (0, -1, 0)))


@dataclass
class Piece:
    """A built piece: its root and the parts a preview (or a check) poses."""

    root: object
    drawer: object = None
    doors: tuple = ()
    lock_closed: object = None
    lock_broken: object = None
    loot_socket: object = None
    rifle_socket: object = None


def build_chest(size):
    width = WIDTHS[size]
    name = f"LowChest_{size}"
    rng = random.Random(f"{SEED}{name}")
    root = new_root(name)
    body = Mesh()
    build_chest_top(body, width, rng)
    build_chest_carcass(body, width, rng)
    build_chest_plinth(body, width)
    rows = DRAWER_COLUMNS[size]
    open_cell = None
    for column, row, cell in drawer_cells(width, rows):
        if column == 0 and row == len(rows) - 1:
            open_cell = cell
        else:
            build_drawer_front(body, cell)
    build_drawer_dividers(body, width, rows)
    add_part("Body", body, root)
    return add_open_drawer(root, open_cell)


def build_chest_top(mesh, width, rng):
    z = CHEST_HEIGHT - TOP_THICKNESS / 2
    planks(mesh, (0, 0, z), (width, HALF_DEPTH * 2, TOP_THICKNESS), "Timber", rng, across=1, count=3)


def build_chest_carcass(mesh, width, rng):
    outer = width / 2 - 0.025
    under_top = CHEST_HEIGHT - TOP_THICKNESS
    for x in (-outer + POST / 2, outer - POST / 2):
        for y in (CHEST_FRONT + POST / 2, CHEST_BACK - POST / 2):
            chamfer_box(mesh, (x, y, under_top / 2), (POST, POST, under_top), "Wood")
    side_height = under_top - PLINTH_HEIGHT
    mid_z = PLINTH_HEIGHT + side_height / 2
    for side in (-1, 1):
        planks(mesh, (side * (outer - 0.022), 0.015, mid_z), (0.02, CHEST_BACK - CHEST_FRONT - POST, side_height),
               "Timber", rng, across=1, count=3)
    mesh.box((0, CHEST_BACK - 0.012, mid_z), (width - 0.09, 0.02, side_height), "Wood")
    inner = outer - POST
    mesh.poly([(-inner, 0.2, PLINTH_HEIGHT), (inner, 0.2, PLINTH_HEIGHT), (inner, 0.2, under_top),
               (-inner, 0.2, under_top)], "Shade", (0, -1, 0))
    mesh.box((0, 0.015, PLINTH_HEIGHT + 0.006), (inner * 2, 0.39, 0.012), "Shade")


def build_chest_plinth(mesh, width):
    """A moulding round the foot with a gap under it between bracket feet, so the chest stands on legs."""
    outer = width / 2 - 0.012
    moulding_z = PLINTH_HEIGHT - 0.02
    chamfer_box(mesh, (0, CHEST_FRONT + 0.012, moulding_z), (outer * 2, 0.04, 0.045), "Wood", 0.01)
    for side in (-1, 1):
        chamfer_box(mesh, (side * (outer - 0.02), 0.015, moulding_z), (0.04, 0.42, 0.045), "Wood", 0.01)
        x = side * (outer - 0.085)
        loft(mesh, [bracket_foot(x, side, y) for y in (CHEST_FRONT - 0.006, CHEST_FRONT + 0.03)], "Wood")


def bracket_foot(x, side, y):
    outer_edge, inner_top, inner_bottom = x + side * 0.085, x - side * 0.085, x - side * 0.01
    return [(outer_edge, y, 0.0), (inner_bottom, y, 0.0), (inner_top, y, PLINTH_HEIGHT - 0.03),
            (outer_edge, y, PLINTH_HEIGHT - 0.03)]


def drawer_zone(width):
    """Left edge, width, bottom and height of the space the drawers share."""
    inner = width - 0.05 - POST * 2
    bottom, top = PLINTH_HEIGHT + 0.002, CHEST_HEIGHT - TOP_THICKNESS - 0.004
    return -inner / 2, inner, bottom, top - bottom


def row_height(height, rows):
    return (height - DRAWER_RAIL * (rows - 1)) / rows


def drawer_cells(width, row_columns):
    """(column, row, (centre_x, centre_z, width, height)) of each drawer front."""
    left, inner, bottom, height = drawer_zone(width)
    cell_h = row_height(height, len(row_columns))
    for row, columns in enumerate(row_columns):
        cell_w = (inner - DRAWER_RAIL * (columns - 1)) / columns
        z = bottom + row * (cell_h + DRAWER_RAIL) + cell_h / 2
        for column in range(columns):
            x = left + column * (cell_w + DRAWER_RAIL) + cell_w / 2
            yield column, row, (x, z, cell_w - DRAWER_GAP * 2, cell_h - DRAWER_GAP)


def build_drawer_dividers(mesh, width, row_columns):
    left, inner, bottom, height = drawer_zone(width)
    y = CHEST_FRONT + 0.015
    cell_h = row_height(height, len(row_columns))
    for row, columns in enumerate(row_columns):
        row_bottom = bottom + row * (cell_h + DRAWER_RAIL)
        if row > 0:
            chamfer_box(mesh, (0, y, row_bottom - DRAWER_RAIL / 2), (inner, 0.03, DRAWER_RAIL), "Wood", 0.003)
        cell_w = (inner - DRAWER_RAIL * (columns - 1)) / columns
        for column in range(1, columns):
            x = left + column * (cell_w + DRAWER_RAIL) - DRAWER_RAIL / 2
            chamfer_box(mesh, (x, y + 0.001, row_bottom + cell_h / 2), (DRAWER_RAIL, 0.03, cell_h), "Wood", 0.003)


def build_drawer_front(mesh, cell):
    x, z, width, height = cell
    y = DRAWER_FRONT_Y + DRAWER_FRONT_THICKNESS / 2
    furniture.recessed_slab(mesh, (x, y, z), (width, DRAWER_FRONT_THICKNESS, height), "Timber",
                            DRAWER_BORDER, DRAWER_RECESS)
    for pull_x in (x - width / 4, x + width / 4) if width > TWO_PULL_WIDTH else (x,):
        furniture.bar_pull(mesh, (pull_x, DRAWER_FRONT_Y + DRAWER_RECESS, z))


def build_drawer_box(mesh, cell):
    x, z, width, height = cell
    wall_height = height * DRAWER_WALL_SHARE
    floor = z - height / 2 + 0.012
    front = DRAWER_FRONT_Y + DRAWER_FRONT_THICKNESS
    back = front + DRAWER_BOX_DEPTH
    outer = width - 0.03
    for side in (-1, 1):
        chamfer_box(mesh, (x + side * (outer - DRAWER_WALL) / 2, (front + back) / 2, floor + wall_height / 2),
                    (DRAWER_WALL, back - front, wall_height), "Timber", 0.003)
    chamfer_box(mesh, (x, back - DRAWER_WALL / 2, floor + wall_height / 2),
                (outer - DRAWER_WALL * 2, DRAWER_WALL, wall_height), "Timber", 0.003)
    # Tin-lined: the dark floor makes the open drawer read as a hole from above.
    mesh.box((x, (front + back) / 2, floor + 0.006), (outer - DRAWER_WALL * 2, back - front, 0.012), "Iron")
    return floor + 0.012


def add_open_drawer(root, cell):
    x, z, _, _ = cell
    mesh = Mesh()
    build_drawer_front(mesh, cell)
    floor = build_drawer_box(mesh, cell)
    drawer = add_part("Drawer_Open", mesh, root, (x, DRAWER_FRONT_Y + DRAWER_FRONT_THICKNESS, z))
    add_socket("Socket_Handle", root, (x, -HALF_DEPTH, z))
    add_socket("Socket_Stand", root, (x, -STAND_DISTANCE, 0.0))
    loot = add_socket("Socket_Loot", drawer, (x, -0.09, floor))
    return Piece(root, drawer=drawer, loot_socket=loot)


def build_cupboard(size):
    width = WIDTHS[size]
    name = f"TallCupboard_{size}"
    rng = random.Random(f"{SEED}{name}")
    root = new_root(name)
    door_width = min(MAX_DOOR_WIDTH, width / 2 - SIDE_INSET - SIDE_THICKNESS)
    opening = door_width * 2
    body = Mesh()
    build_cupboard_shell(body, width, rng)
    build_fixed_bays(body, width, opening, rng)
    build_cupboard_interior(body, width, opening, rng)
    add_part("Body", body, root)
    left = add_door(root, "Door_Left", -1, door_width, rng)
    right = add_door(root, "Door_Right", 1, door_width, rng)
    closed = add_lock(right, "Lock_Closed", build_closed_lock)
    broken = add_lock(right, "Lock_Broken", build_broken_lock)
    rifle_x = -opening / 2 + RIFLE_INSET
    rifle = add_socket("Socket_Rifle", root, (rifle_x, RIFLE_DEPTH_Y, INTERIOR_FLOOR + RIFLE_STOCK_BELOW_GRIP),
                       RIFLE_UPRIGHT)
    add_socket("Socket_Handle", root, (LOCK_X, -HALF_DEPTH, LOCK_HEIGHT))
    add_socket("Socket_Stand", root, (0.0, -STAND_DISTANCE, 0.0))
    loot = add_socket("Socket_Loot", root, (0.0, 0.01, SHELF_TOP))
    return Piece(root, doors=(left, right), lock_closed=closed, lock_broken=broken, loot_socket=loot,
                 rifle_socket=rifle)


def build_cupboard_shell(mesh, width, rng):
    """Plank sides and back, a stepped cornice with a plank top, and the foot."""
    outer = width / 2 - SIDE_INSET
    depth, mid_y = CARCASS_BACK - CARCASS_FRONT, (CARCASS_BACK + CARCASS_FRONT) / 2
    for side in (-1, 1):
        planks(mesh, (side * (outer - SIDE_THICKNESS / 2), mid_y, 1.0), (SIDE_THICKNESS, depth, 1.86), "Frame", rng,
               across=1, count=3)
    mesh.box((0, CARCASS_BACK - 0.008, 1.0), (outer * 2 - 0.02, 0.014, 1.86), "Frame")
    chamfer_box(mesh, (0, mid_y, 1.91), (outer * 2 + 0.01, depth + 0.012, 0.05), "Frame", 0.012)
    planks(mesh, (0, 0, 1.968), (width, HALF_DEPTH * 2, 0.058), "Frame", rng, across=1, count=3)
    chamfer_box(mesh, (0, CARCASS_FRONT + 0.008, 0.075), (outer * 2 + 0.024, 0.052, 0.075), "Frame", 0.012)
    for side in (-1, 1):
        for y in (CARCASS_FRONT + 0.015, CARCASS_BACK - 0.035):
            chamfer_box(mesh, (side * (outer - 0.04), y, 0.02), (0.09, 0.07, 0.04), "Frame")
        chamfer_box(mesh, (side * (outer - 0.012), mid_y, 0.075), (0.034, depth, 0.075), "Frame", 0.012)


def build_fixed_bays(mesh, width, opening, rng):
    """Closed plank fronts either side of the doors, on a cupboard too wide for two leaves."""
    inner = width / 2 - SIDE_INSET
    bay = inner - opening / 2
    if bay <= SIDE_THICKNESS + 0.01:
        for side in (-1, 1):
            chamfer_box(mesh, (side * (inner - STILE_WIDTH / 2 - 0.005), CARCASS_FRONT - 0.008, 1.0),
                        (STILE_WIDTH, 0.016, 1.77), "Frame", 0.003)
        return
    front = DOOR_FRONT + BAY_SETBACK
    for side in (-1, 1):
        x = side * (inner - bay / 2 + HINGE_CLEARANCE / 2)
        span = bay - HINGE_CLEARANCE
        planks(mesh, (x, front + DOOR_THICKNESS / 2, 1.0), (span, DOOR_THICKNESS, 1.76), "Frame", rng, across=0,
               count=2)
        for level in BATTEN_LEVELS:
            chamfer_box(mesh, (x, front - BAY_SETBACK / 2, level), (span - 0.012, BAY_SETBACK, BATTEN_HEIGHT), "Frame",
                        0.004)


def build_cupboard_interior(mesh, width, opening, rng):
    """Dark linings, a shelf and the rifle's cradle."""
    inner = width / 2 - SIDE_INSET - SIDE_THICKNESS
    back = CARCASS_BACK - 0.018
    front = CARCASS_FRONT + 0.004
    mesh.poly([(-inner, back, 0.1), (inner, back, 0.1), (inner, back, 1.89), (-inner, back, 1.89)], "Shade", (0, -1, 0))
    for side in (-1, 1):
        x = side * (inner - 0.001)
        mesh.poly([(x, front, 0.1), (x, back, 0.1), (x, back, 1.89), (x, front, 1.89)], "Shade", (-side, 0, 0))
    mesh.box((0, (front + back) / 2, INTERIOR_FLOOR - 0.012), (inner * 2, back - front, 0.024), "Shade")
    mesh.poly([(-inner, front, 1.884), (inner, front, 1.884), (inner, back, 1.884), (-inner, back, 1.884)], "Shade",
              (0, 0, -1))
    shelf_front = -0.15
    planks(mesh, (0, (shelf_front + back) / 2, SHELF_TOP - SHELF_THICKNESS / 2),
           (inner * 2 - 0.004, back - shelf_front, SHELF_THICKNESS), "Frame", rng, across=1, count=2)
    build_rifle_cradle(mesh, -opening / 2 + RIFLE_INSET, back)


def build_rifle_cradle(mesh, rifle_x, back):
    """A painted rack board, so the dark rifle stands out of the dark interior, with a rail and two pegs."""
    planks_z = (INTERIOR_FLOOR + 1.08) / 2
    mesh.box((rifle_x - 0.02, back - 0.006, planks_z), (0.4, 0.012, 1.08 - INTERIOR_FLOOR), "Frame")
    rail_front = back - 0.03
    chamfer_box(mesh, (rifle_x, (rail_front + back) / 2, CRADLE_HEIGHT), (0.3, back - rail_front, 0.07), "Frame")
    for side in (-1, 1):
        mesh.box((rifle_x + side * 0.045, (rail_front + RIFLE_DEPTH_Y - 0.03) / 2, CRADLE_HEIGHT),
                 (0.016, rail_front - RIFLE_DEPTH_Y + 0.03, 0.022), "Iron")


def add_door(root, name, side, width, rng):
    """A ledged and braced leaf; `side` is -1 for the left door, 1 for the right. Origin on the hinge axis."""
    hinge_x = side * width
    meeting_x = side * DOOR_GAP / 2
    centre_x = (hinge_x + meeting_x) / 2
    leaf = abs(hinge_x - meeting_x)
    height, mid_z = DOOR_TOP - DOOR_BOTTOM, (DOOR_TOP + DOOR_BOTTOM) / 2
    mesh = Mesh()
    planks(mesh, (centre_x, DOOR_FRONT + DOOR_THICKNESS / 2, mid_z), (leaf, DOOR_THICKNESS, height), "Frame", rng,
           across=0, count=max(3, round(leaf / DOOR_PLANK_WIDTH)))
    build_door_battens(mesh, centre_x, leaf, side)
    build_door_ledges(mesh, centre_x, leaf)
    for level in BATTEN_LEVELS:
        axis = (hinge_x, DOOR_FRONT, level)
        furniture.strap_hinge(mesh, axis, DOOR_FRONT - BATTEN_THICKNESS, -side * leaf * 0.68)
    return add_part(name, mesh, root, (hinge_x, DOOR_FRONT, DOOR_BOTTOM))


def build_door_battens(mesh, centre_x, leaf, side):
    """Two ledges and a brace rising from the hinge side, proud of the painted face."""
    y = DOOR_FRONT - BATTEN_THICKNESS / 2
    low, high = BATTEN_LEVELS
    for level in BATTEN_LEVELS:
        chamfer_box(mesh, (centre_x, y, level), (leaf - 0.03, BATTEN_THICKNESS, BATTEN_HEIGHT), "Frame", BATTEN_CHAMFER)
    reach = leaf / 2 - 0.05
    start = Vector((centre_x + side * reach, y, low + BATTEN_HEIGHT / 2))
    end = Vector((centre_x - side * reach, y, high - BATTEN_HEIGHT / 2))
    add_brace(mesh, start, end)


def add_brace(mesh, start, end):
    run = end - start
    brace = Mesh()
    chamfer_box(brace, (0, 0, 0), (BRACE_WIDTH, BATTEN_THICKNESS - 0.002, run.length), "Frame", BATTEN_CHAMFER)
    append(mesh, brace, Matrix.Translation((start + end) / 2) @ Matrix.Rotation(math.atan2(run.x, run.z), 4, "Y"))


def build_door_ledges(mesh, centre_x, leaf):
    """The inner face: two thin ledges with nail heads, seen when the door stands open."""
    y = DOOR_FRONT + DOOR_THICKNESS + INSIDE_LEDGE_THICKNESS / 2
    for level in BATTEN_LEVELS:
        chamfer_box(mesh, (centre_x, y, level), (leaf - 0.07, INSIDE_LEDGE_THICKNESS, BATTEN_HEIGHT), "Frame", 0.003)
        for offset in (-0.3, 0.0, 0.3):
            mesh.box((centre_x + offset * leaf, y + INSIDE_LEDGE_THICKNESS / 2 + 0.002, level), (0.016, 0.004, 0.016),
                     "Iron")


def add_lock(door, name, build):
    mesh = Mesh()
    build(mesh)
    return add_part(name, mesh, door, (LOCK_X, DOOR_FRONT, LOCK_HEIGHT))


def build_hasp_plate(mesh, x, width):
    chamfer_box(mesh, (x, DOOR_FRONT - 0.003, LOCK_HEIGHT), (width, 0.006, 0.07), "Iron", 0.002)


def build_staple(mesh):
    mesh.box((LOCK_X, DOOR_FRONT - 0.012, LOCK_HEIGHT), (0.014, 0.012, 0.045), "Iron")


def build_padlock(mesh, placement):
    """An old brass padlock hanging from the top of its shackle at `placement` (local Z up)."""
    placement = placement @ Matrix.Diagonal((PADLOCK_SCALE, 1.0, PADLOCK_SCALE, 1.0))
    shackle = placement @ Matrix.Translation((0, 0, -0.035)) @ Matrix.Rotation(math.radians(90), 4, "X")
    torus(mesh, shackle, 0.032, 0.008, "Iron", segments=10, sides=6)
    body = Mesh()
    loft(body, [padlock_section(half_width, z) for half_width, z in
                ((0.042, -0.05), (0.056, -0.072), (0.056, -0.135), (0.036, -0.165))], "Bronze")
    chamfer_box(body, (0, -0.014, -0.105), (0.02, 0.006, 0.034), "Iron", 0.002)
    append(mesh, body, placement)


def padlock_section(half_width, z):
    return [(-half_width, -0.012, z), (half_width, -0.012, z), (half_width, 0.012, z), (-half_width, 0.012, z)]


def append(mesh, other, placement):
    """Adds `other`'s faces to `mesh`, moved by `placement`."""
    other.bm.transform(placement)
    data = bpy.data.meshes.new("Appended")
    other.bm.to_mesh(data)
    other.bm.free()
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def build_closed_lock(mesh):
    """The hasp strap off the left door, over the staple on the right one, with the padlock through it."""
    build_hasp_plate(mesh, -0.08, 0.11)
    chamfer_box(mesh, (0.02, DOOR_FRONT - 0.008, LOCK_HEIGHT), (0.17, 0.006, 0.055), "Iron", 0.002)
    build_staple(mesh)
    build_padlock(mesh, Matrix.Translation((LOCK_X, DOOR_FRONT - 0.009, LOCK_HEIGHT + 0.014)))


def build_broken_lock(mesh):
    """The strap torn and bent out, its screws ripped from the wood, the padlock dangling crooked from the staple."""
    build_hasp_plate(mesh, 0.13, 0.06)
    build_staple(mesh)
    torn = Mesh()
    loft(torn, [[(x, -0.003, z - 0.024), (x, 0.003, z - 0.024), (x, 0.003, z + 0.024), (x, -0.003, z + 0.024)]
                for x, z in ((0.0, 0.0), (-0.055, 0.01), (-0.1, -0.022))], "Iron")
    append(mesh, torn, Matrix.Translation((0.12, DOOR_FRONT - 0.008, LOCK_HEIGHT + 0.01))
           @ Matrix.Rotation(math.radians(-38), 4, "Y"))
    for z in (-0.02, 0.022):
        mesh.box((0.03, DOOR_FRONT - 0.004, LOCK_HEIGHT + z), (0.016, 0.006, 0.016), "Iron")
    hanging = Matrix.Translation((LOCK_X, DOOR_FRONT - 0.009, LOCK_HEIGHT - 0.012)) @ Matrix.Rotation(
        math.radians(32), 4, "Y")
    build_padlock(mesh, hanging)


def build_pack():
    root = new_root("SearchPack")
    mesh = Mesh()
    build_pack_body(mesh)
    build_pack_flap(mesh)
    build_pack_straps(mesh)
    add_part("Pack", mesh, root)
    return Piece(root)


def pack_ring(half_width, half_depth, z):
    """A rounded-rectangle cross-section of the pack at height z."""
    corner = ((1.0, 0.55), (0.75, 0.9), (0.3, 1.0), (-0.3, 1.0), (-0.75, 0.9), (-1.0, 0.55),
              (-1.0, -0.55), (-0.75, -0.9), (-0.3, -1.0), (0.3, -1.0), (0.75, -0.9), (1.0, -0.55))
    return [(x * half_width, y * half_depth, z) for x, y in corner]


def build_pack_body(mesh):
    loft(mesh, [pack_ring(*ring) for ring in
                ((0.17, 0.095, 0.0), (0.19, 0.12, 0.025), (0.188, 0.125, 0.13), (0.18, 0.11, 0.235),
                 (0.165, 0.09, 0.262))], "Rope")
    for side in (-1, 1):
        chamfer_box(mesh, (side * 0.198, 0.0, 0.08), (0.055, 0.16, 0.135), "Rope", 0.014)
        chamfer_box(mesh, (side * 0.201, 0.0, 0.156), (0.056, 0.17, 0.028), "CanvasA", 0.008)
    chamfer_box(mesh, (0.0, -0.126, 0.065), (0.27, 0.035, 0.1), "Rope", 0.012)


# The flap's path (y, z) from the back over the top and down the front.
FLAP_PATH = ((0.1, 0.19), (0.09, 0.262), (0.05, 0.278), (-0.065, 0.278), (-0.11, 0.262), (-0.13, 0.22),
             (-0.14, 0.135))


def ribbon(mesh, path, centre_x, width, lift, thickness, material):
    """A band following `path` in the Y-Z plane, `lift` metres outside it."""
    middle = Vector((0.0, 0.0, 0.12))
    rings = []
    for y, z in path:
        outward = (Vector((0.0, y, z)) - middle).normalized()
        inner = Vector((0.0, y, z)) + outward * lift
        outer = inner + outward * thickness
        rings.append([(centre_x - width / 2, inner.y, inner.z), (centre_x + width / 2, inner.y, inner.z),
                      (centre_x + width / 2, outer.y, outer.z), (centre_x - width / 2, outer.y, outer.z)])
    loft(mesh, rings, material)


def build_pack_flap(mesh):
    ribbon(mesh, FLAP_PATH, 0.0, 0.35, 0.0, 0.016, "Rope")
    chamfer_box(mesh, (0.0, -0.148, 0.108), (0.28, 0.014, 0.022), "CanvasA", 0.004)


def build_pack_straps(mesh):
    path = FLAP_PATH + ((-0.145, 0.06),)
    for side in (-1, 1):
        x = side * 0.09
        ribbon(mesh, path, x, 0.038, 0.017, 0.007, "Wood")
        for dx, dz, w, h in ((0, 0.022, 0.05, 0.008), (0, -0.022, 0.05, 0.008), (-0.022, 0, 0.008, 0.036),
                             (0.022, 0, 0.008, 0.036)):
            mesh.box((x + dx, -0.165, 0.11 + dz), (w, 0.01, h), "Iron")
    handle = Matrix.Translation((0.0, 0.06, 0.282)) @ Matrix.Rotation(math.radians(90), 4, "X")
    torus(mesh, handle, 0.045, 0.01, "Wood", segments=10, sides=5)


def build_key():
    """Lies flat: the split ring, the bow, the shank and two teeth along X."""
    root = new_root("SearchKey")
    mesh = Mesh()
    lie = 0.0035
    torus(mesh, Matrix.Translation((-0.0215, 0.002, lie - 0.001)), 0.012, 0.0018, "Bronze", segments=9)
    torus(mesh, Matrix.Translation((-0.006, 0.0, lie)), 0.0095, 0.0033, "Bronze", segments=9)
    mesh.cylinder((0.003, 0, lie), (0.035, 0, lie), 0.0033, "Bronze", segments=6)
    mesh.box((0.021, -0.008, lie), (0.006, 0.012, 0.005), "Bronze")
    mesh.box((0.031, -0.009, lie), (0.008, 0.014, 0.005), "Bronze")
    add_part("Key", mesh, root)
    return Piece(root)


def build_cash_tray():
    root = new_root("CashTray")
    mesh = Mesh()
    width, depth, height, wall = 0.24, 0.16, 0.042, 0.012
    mesh.box((0, 0, 0.005), (width - wall, depth - wall, 0.01), "Timber")
    for side in (-1, 1):
        chamfer_box(mesh, (side * (width - wall) / 2, 0, height / 2), (wall, depth, height), "Timber", 0.003)
        chamfer_box(mesh, (0, side * (depth - wall) / 2, height / 2), (width - wall * 2, wall, height), "Timber", 0.003)
    for x, y, turn, layers in ((-0.052, 0.004, 6, 4), (0.05, -0.008, -9, 3)):
        build_note_stack(mesh, (x, y, 0.01), math.radians(turn), layers)
    add_part("Tray", mesh, root)
    return Piece(root)


def build_note_stack(mesh, base, turn, layers):
    """Folded plain notes, each a little askew on the one below."""
    thickness = 0.006
    for layer in range(layers):
        note = Mesh()
        note.box((0, 0, 0), (0.082, 0.118, thickness - 0.0015), "CanvasA")
        append(mesh, note, Matrix.Translation(Vector(base) + Vector((0, 0, thickness * (layer + 0.5))))
               @ Matrix.Rotation(turn * (-1) ** layer, 4, "Z"))


PIECES = {
    **{f"LowChest_{size}": (build_chest, size) for size in WIDTHS},
    **{f"TallCupboard_{size}": (build_cupboard, size) for size in WIDTHS},
    "SearchPack": (build_pack, None),
    "SearchKey": (build_key, None),
    "CashTray": (build_cash_tray, None),
}


def build_piece(name):
    build, size = PIECES[name]
    return build(size) if size else build()


def build_and_export(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0  # no .blend1 backups beside the generated files
    make_materials()
    piece = build_piece(name)
    furniture.report(piece.root)
    furniture.export_model(piece.root, FOLDER / f"{name}.fbx")
    BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((BLEND_ROOT / f"{name}.blend").resolve()))


def run():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in PIECES:
        build_and_export(name)
    if "--preview" in args:
        from search_furniture_preview import render_previews
        render_previews(args[args.index("--preview") + 1], build_piece, OPEN_DEGREES)


run()
