"""Doors for a 1.5 m doorway on kit/furniture.py's boards and rig helpers: a double door of two leaves hung on hinge
empties, a frame with architraves on both faces, a damaged leaf per hinge, a broken door and (outside doors) four
loose barricade boards. See docs/door-art-plan.md ("Rig contract").

Conventions (Blender space, metres): root at the doorway centre at floor level, Z up, the doorway runs along X, the wall
along Y, and the inside of the house is -Y (the Unity builder turns the prefab so Socket_Inside points into the house).
Leaves are modelled closed; the runtime swings each one about its hinge empty towards -Y."""
import math
import random
from contextlib import contextmanager
from dataclasses import dataclass

import bmesh
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX, Mesh
from kit.furniture import add_part, add_socket, chamfer_box, loft, new_root, planks, strap_hinge

DOORWAY_WIDTH = 1.5
DOORWAY_HEIGHT = 2.3
WALL_THICKNESS = 0.2
HALF_WIDTH = DOORWAY_WIDTH / 2
INSIDE_FACE_Y = -WALL_THICKNESS / 2
OUTSIDE_FACE_Y = WALL_THICKNESS / 2
HINGE_INSET = 0.03  # hinge axis and leaf centre, in from the inside face
HINGE_Y = INSIDE_FACE_Y + HINGE_INSET
SOCKET_DISTANCE = 0.5
LEAF_THICKNESS = 0.04
LEAF_FLOOR_GAP = 0.015
MEETING_GAP = 0.004
STOP_WIDTH = 0.03
STOP_THICKNESS = 0.015
THRESHOLD_HEIGHT = 0.012
LEAF_SIDES = {"A": -1, "B": 1}  # which end of the doorway each hinge is on

# Slots (docs/door-art-plan.md, L2). Broken wood shows its fresh, pale inner faces against the weathered ones.
RAW_WOOD = "DoorRaw"
IRON = "DoorIron"
RAW_FACE_SQUARENESS = 0.9  # a face this square-on to its axis is a cut end, not a chamfer
RAW_FACE_REACH = 0.005  # how far a face may sit from the cut plane

# Four-panel leaf.
STILE_WIDTH = 0.09
RAIL_HEIGHTS = (0.2, 0.08, 0.08, 0.08, 0.12)  # bottom to top
PANEL_SHARES = (0.31, 0.31, 0.19, 0.19)  # of the height the rails leave, bottom to top
PANEL_THICKNESS = 0.016
PANEL_EMBED = 0.01  # a panel runs this far into its stiles and rails
DAMAGED_PANEL = 1
PANEL_BREAK_HALF_GAP = 0.09
PANEL_PUSH_IN = (0.045, 0.03)  # lower and upper half
PANEL_TILT_DEGREES = (11.0, 7.0)

# Ledged and braced leaf.
PLANKS_PER_LEAF = 4
LEDGE_LEVELS = (0.35, 1.12, 1.88)
LEDGE_HEIGHT = 0.14
LEDGE_THICKNESS = 0.025
BRACE_HEIGHT = 0.09
HINGE_LEVELS = (0.35, 1.88)
STRAP_REACH_SHARE = 0.68
DAMAGED_PLANKS = {"A": 1, "B": 2}
BREAK_HEIGHT = 0.95
BREAK_GAP = 0.3  # a gap the RTS camera can see, wider than a real split
PLANK_PUSH_IN = 0.08
PLANK_TILT_DEGREES = 6.0
SPLINTER_WIDTH = 0.05
SPLINTER_HEIGHT = 0.09
SPLINTERS_PER_EDGE = 3
BACKING_THICKNESS = 0.016  # a board behind the planks, so no light shows through their joints

# Broken door: the A leaf hangs from its top hinge, swung back past the wall and twisted.
BROKEN_SIDE = "A"
BROKEN_HINGE_HEIGHT = 1.9
BROKEN_SWING_DEGREES = 104.0
BROKEN_ROLL_DEGREES = 13.0
BROKEN_SAG_DEGREES = 6.0
FLOOR_BOARD_SIZES = ((0.78, 0.14, 0.04), (0.52, 0.12, 0.04))
FLOOR_BOARD_PLACES = ((1.35, -0.32, 6.0), (1.15, -0.58, -19.0))  # centre x, y, yaw degrees: beside the doorway

# Barricade: four boards on the inside face, top (first to come off) to bottom.
BOARD_HEIGHT = 0.15
BOARD_THICKNESS = 0.035
BOARD_OVERLAP = 0.05  # past the architrave's outer edge
BOARDS = (  # centre height, length jitter, tilt degrees, x offset
    (1.80, -0.04, 3.5, 0.05), (1.35, 0.08, -4.0, -0.04), (0.90, 0.0, 5.5, 0.03), (0.45, -0.06, -3.0, -0.06))


@dataclass(frozen=True)
class DoorStyle:
    """How one kind of door differs: its slots and the weight of its frame."""
    name: str
    lining: float
    architrave_width: float
    architrave_thickness: float
    leaf_material: str
    frame_material: str
    board_material: str  # loose boards on the floor and the barricade
    barricadable: bool

    @property
    def leaf_edge(self):
        """Distance from the doorway centre to a leaf's hinge-side edge."""
        return HALF_WIDTH - self.lining

    @property
    def leaf_width(self):
        return self.leaf_edge - MEETING_GAP / 2

    @property
    def leaf_top(self):
        return DOORWAY_HEIGHT - self.lining


INSIDE = DoorStyle("DoorInside_W3", 0.02, 0.08, 0.02, "DoorPaint", "Timber", "DoorPaint", False)
OUTSIDE = DoorStyle("DoorOutside_W3", 0.03, 0.11, 0.03, "DoorLeaf", "Timber", "DoorBoard", True)
STYLES = (INSIDE, OUTSIDE)


@contextmanager
def placed(mesh, matrix):
    """Transforms whatever the block adds to `mesh`."""
    before = set(mesh.bm.verts)
    yield
    bmesh.ops.transform(mesh.bm, matrix=matrix, verts=[vert for vert in mesh.bm.verts if vert not in before])


def about(point, rotation):
    """A 4x4 that turns by the 3x3 `rotation` around `point`."""
    return Matrix.Translation(point) @ rotation.to_4x4() @ Matrix.Translation(-Vector(point))


def expose_raw(mesh, before, axis, direction, at):
    """Turns the flat faces added since `before` that face `direction` along `axis` at `at` into raw, cut wood."""
    for face in mesh.bm.faces:
        if face in before:
            continue
        faces_along = face.normal[axis] * direction > RAW_FACE_SQUARENESS
        if faces_along and abs(face.calc_center_median()[axis] - at) < RAW_FACE_REACH:
            face.material_index = MATERIAL_INDEX[RAW_WOOD]


def box_between(mesh, low, high, material):
    mesh.box([(a + b) / 2 for a, b in zip(low, high)], [b - a for a, b in zip(low, high)], material)


# Frame ---------------------------------------------------------------------------------------------------------------

def build_frame(style):
    mesh = Mesh()
    build_lining(mesh, style)
    build_stops(mesh, style)
    for face_y in (INSIDE_FACE_Y, OUTSIDE_FACE_Y):
        build_architrave(mesh, style, face_y)
    box_between(mesh, (-HALF_WIDTH, -WALL_THICKNESS / 2, 0.0), (HALF_WIDTH, WALL_THICKNESS / 2, THRESHOLD_HEIGHT),
                style.frame_material)
    return mesh


def build_lining(mesh, style):
    """Jamb and head linings across the wall's thickness."""
    half_wall = WALL_THICKNESS / 2
    for side in (-1, 1):
        inner, outer = sorted((side * style.leaf_edge, side * HALF_WIDTH))
        box_between(mesh, (inner, -half_wall, 0.0), (outer, half_wall, style.leaf_top), style.frame_material)
    box_between(mesh, (-HALF_WIDTH, -half_wall, style.leaf_top), (HALF_WIDTH, half_wall, DOORWAY_HEIGHT),
                style.frame_material)


def build_stops(mesh, style):
    """Strips behind the closed leaves, on the outside of them, that they shut against."""
    back, front = HINGE_Y + LEAF_THICKNESS / 2, HINGE_Y + LEAF_THICKNESS / 2 + STOP_THICKNESS
    top = style.leaf_top - STOP_WIDTH
    for side in (-1, 1):
        inner, outer = sorted((side * style.leaf_edge, side * (style.leaf_edge - STOP_WIDTH)))
        box_between(mesh, (inner, back, 0.0), (outer, front, top), style.frame_material)
    box_between(mesh, (-style.leaf_edge, back, top), (style.leaf_edge, front, style.leaf_top), style.frame_material)


def build_architrave(mesh, style, face_y):
    """Casing round the doorway on one face of the wall."""
    width, thickness = style.architrave_width, style.architrave_thickness
    sign = math.copysign(1.0, face_y)
    y = face_y + sign * thickness / 2
    height = DOORWAY_HEIGHT + width
    for side in (-1, 1):
        centre_x = side * (HALF_WIDTH + width / 2)
        chamfer_box(mesh, (centre_x, y, height / 2), (width, thickness, height), style.frame_material)
    chamfer_box(mesh, (0.0, y, DOORWAY_HEIGHT + width / 2), (DOORWAY_WIDTH, thickness, width), style.frame_material)


# Leaves --------------------------------------------------------------------------------------------------------------

def leaf_span(style, side):
    """x of the hinge-side edge and of the meeting edge of a leaf, and its z range."""
    return side * style.leaf_edge, side * MEETING_GAP / 2, LEAF_FLOOR_GAP, style.leaf_top - LEAF_FLOOR_GAP


def panel_bands(bottom, top):
    """(rail, panel) z ranges of a four-panel leaf, bottom to top: five rails and four panels."""
    panels_total = top - bottom - sum(RAIL_HEIGHTS)
    bands, z = [], bottom
    for index, rail in enumerate(RAIL_HEIGHTS):
        bands.append(("rail", z, z + rail))
        z += rail
        if index < len(PANEL_SHARES):
            panel = panels_total * PANEL_SHARES[index] / sum(PANEL_SHARES)
            bands.append(("panel", z, z + panel))
            z += panel
    return bands


def panelled_leaf(mesh, style, side, is_damaged):
    """A leaf of two stiles, five rails and four panels, with the panels modelled on both faces."""
    hinge_x, meeting_x, bottom, top = leaf_span(style, side)
    low, high = sorted((hinge_x, meeting_x))
    material = style.leaf_material
    for stile_low, stile_high in ((low, low + STILE_WIDTH), (high - STILE_WIDTH, high)):
        mesh.box(((stile_low + stile_high) / 2, HINGE_Y, (bottom + top) / 2), (STILE_WIDTH, LEAF_THICKNESS, top - bottom),
                 material)
    inner_low, inner_high = low + STILE_WIDTH, high - STILE_WIDTH
    panel_index = 0
    for kind, z0, z1 in panel_bands(bottom, top):
        if kind == "rail":
            box_between(mesh, (inner_low, HINGE_Y - LEAF_THICKNESS / 2, z0), (inner_high, HINGE_Y + LEAF_THICKNESS / 2, z1),
                        material)
            continue
        span = (inner_low - PANEL_EMBED, inner_high + PANEL_EMBED, z0 - PANEL_EMBED, z1 + PANEL_EMBED)
        if is_damaged and panel_index == DAMAGED_PANEL:
            split_panel(mesh, span, material)
        else:
            panel_slab(mesh, span, material)
        panel_index += 1


def panel_slab(mesh, span, material):
    x0, x1, z0, z1 = span
    box_between(mesh, (x0, HINGE_Y - PANEL_THICKNESS / 2, z0), (x1, HINGE_Y + PANEL_THICKNESS / 2, z1), material)


def split_panel(mesh, span, material):
    """A panel broken across its middle, both halves pushed in and tilted, with splinters along the break."""
    x0, x1, z0, z1 = span
    middle = (z0 + z1) / 2
    push_low, push_high = PANEL_PUSH_IN
    tilt_low, tilt_high = (math.radians(angle) for angle in PANEL_TILT_DEGREES)
    with placed(mesh, Matrix.Translation((0, -push_low, 0)) @ about((0, HINGE_Y, z0), Matrix.Rotation(tilt_low, 3, "X"))):
        before = set(mesh.bm.faces)
        panel_slab(mesh, (x0, x1, z0, middle - PANEL_BREAK_HALF_GAP), material)
        expose_raw(mesh, before, 2, 1, middle - PANEL_BREAK_HALF_GAP)
        splinters(mesh, (x0, x1), middle - PANEL_BREAK_HALF_GAP, 1)
    with placed(mesh, Matrix.Translation((0, -push_high, 0)) @ about((0, HINGE_Y, z1), Matrix.Rotation(-tilt_high, 3, "X"))):
        before = set(mesh.bm.faces)
        panel_slab(mesh, (x0, x1, middle + PANEL_BREAK_HALF_GAP, z1), material)
        expose_raw(mesh, before, 2, -1, middle + PANEL_BREAK_HALF_GAP)


def splinters(mesh, x_range, z, direction):
    """Triangular teeth standing on the edge at height z, pointing up (direction 1) or down (-1)."""
    x0, x1 = x_range
    step = (x1 - x0) / SPLINTERS_PER_EDGE
    for index in range(SPLINTERS_PER_EDGE):
        x = x0 + step * (index + 0.5)
        tip_height = SPLINTER_HEIGHT * (0.6 + 0.4 * ((index * 7) % 3) / 2)
        ring = [(x - SPLINTER_WIDTH / 2, z), (x + SPLINTER_WIDTH / 2, z), (x, z + direction * tip_height)]
        loft(mesh, [[(px, HINGE_Y - LEAF_THICKNESS / 2, pz) for px, pz in ring],
                    [(px, HINGE_Y + LEAF_THICKNESS / 2, pz) for px, pz in ring]], RAW_WOOD)


def planked_leaf(mesh, style, side, rng, is_damaged):
    """A ledged and braced leaf: planks across the width, three ledges and a brace on the inside face, strap hinges."""
    hinge_x, meeting_x, bottom, top = leaf_span(style, side)
    low, high = sorted((hinge_x, meeting_x))
    build_planks(mesh, style, (low, high, bottom, top), rng, DAMAGED_PLANKS[side_name(side)] if is_damaged else None)
    build_ledges(mesh, style, (low, high))
    build_brace(mesh, style, side, (low, high, bottom, top))
    for level in HINGE_LEVELS:
        strap_hinge(mesh, (side * HALF_WIDTH, HINGE_Y, level), ledge_face_y(), -side * (high - low) * STRAP_REACH_SHARE,
                    IRON)


def side_name(side):
    return next(name for name, value in LEAF_SIDES.items() if value == side)


def ledge_face_y():
    return HINGE_Y - LEAF_THICKNESS / 2 - LEDGE_THICKNESS


def build_planks(mesh, style, span, rng, damaged_index):
    low, high, bottom, top = span
    height, mid = top - bottom, (top + bottom) / 2
    plank = (high - low) / PLANKS_PER_LEAF
    material = style.leaf_material

    def run(first, count):
        centre_x = low + plank * (first + count / 2)
        planks(mesh, (centre_x, HINGE_Y, mid), (plank * count, LEAF_THICKNESS, height), material, rng, 0, count)

    if damaged_index is None:
        run(0, PLANKS_PER_LEAF)
        build_backing(mesh, material, (low, high, bottom, top), None)
        return
    if damaged_index:
        run(0, damaged_index)
    if damaged_index < PLANKS_PER_LEAF - 1:
        run(damaged_index + 1, PLANKS_PER_LEAF - damaged_index - 1)
    split_plank(mesh, (low + plank * damaged_index, plank, bottom, top), material)
    build_backing(mesh, material, (low, high, bottom, top), (low + plank * damaged_index, plank))


def build_backing(mesh, material, span, hole):
    """The backing board; a damaged leaf has a hole in it where its plank broke."""
    low, high, bottom, top = span
    y0, y1 = HINGE_Y - BACKING_THICKNESS / 2, HINGE_Y + BACKING_THICKNESS / 2
    if hole is None:
        box_between(mesh, (low, y0, bottom), (high, y1, top), material)
        return
    hole_low, hole_width = hole
    before = set(mesh.bm.faces)
    for x0, x1 in ((low, hole_low), (hole_low + hole_width, high)):
        if x1 > x0:
            box_between(mesh, (x0, y0, bottom), (x1, y1, top), material)
    box_between(mesh, (hole_low, y0, bottom), (hole_low + hole_width, y1, BREAK_HEIGHT), material)
    box_between(mesh, (hole_low, y0, BREAK_HEIGHT + BREAK_GAP), (hole_low + hole_width, y1, top), material)
    expose_raw(mesh, before, 2, 1, BREAK_HEIGHT)
    expose_raw(mesh, before, 2, -1, BREAK_HEIGHT + BREAK_GAP)
    expose_raw(mesh, before, 0, 1, hole_low)
    expose_raw(mesh, before, 0, -1, hole_low + hole_width)


def split_plank(mesh, span, material):
    """A plank snapped at BREAK_HEIGHT: the stump stays, the upper part is kicked in at its foot, splinters on both ends."""
    left, width, bottom, top = span
    centre_x, usable = left + width / 2, width - 0.004
    stump_top = BREAK_HEIGHT
    before = set(mesh.bm.faces)
    chamfer_box(mesh, (centre_x, HINGE_Y, (bottom + stump_top) / 2), (usable, LEAF_THICKNESS, stump_top - bottom), material)
    expose_raw(mesh, before, 2, 1, stump_top)
    splinters(mesh, (left, left + width), stump_top, 1)
    upper_bottom = stump_top + BREAK_GAP
    turn = about((0, HINGE_Y, top), Matrix.Rotation(-math.radians(PLANK_TILT_DEGREES), 3, "X"))
    with placed(mesh, Matrix.Translation((0, -PLANK_PUSH_IN, 0)) @ turn):
        before = set(mesh.bm.faces)
        chamfer_box(mesh, (centre_x, HINGE_Y, (upper_bottom + top) / 2), (usable, LEAF_THICKNESS, top - upper_bottom),
                    material)
        expose_raw(mesh, before, 2, -1, upper_bottom)
        splinters(mesh, (left, left + width), upper_bottom, -1)


def build_ledges(mesh, style, x_range):
    low, high = x_range
    y = HINGE_Y - LEAF_THICKNESS / 2 - LEDGE_THICKNESS / 2
    for level in LEDGE_LEVELS:
        mesh.box(((low + high) / 2, y, level), (high - low, LEDGE_THICKNESS, LEDGE_HEIGHT), style.leaf_material)


def build_brace(mesh, style, side, span):
    """A diagonal from the foot of the hinge side up to the head of the meeting side."""
    low, high, bottom, top = span
    start, end = Vector((low + 0.05, 0, bottom + 0.2)), Vector((high - 0.05, 0, top - 0.2))
    if side > 0:
        start, end = Vector((high - 0.05, 0, bottom + 0.2)), Vector((low + 0.05, 0, top - 0.2))
    along = end - start
    angle = math.atan2(along.z, along.x)
    y = HINGE_Y - LEAF_THICKNESS / 2 - LEDGE_THICKNESS / 2 - 0.004
    with placed(mesh, about(((start + end) / 2 + Vector((0, y, 0))), Matrix.Rotation(-angle, 3, "Y"))):
        mesh.box(((start + end) / 2 + Vector((0, y, 0))), (along.length, LEDGE_THICKNESS, BRACE_HEIGHT),
                 style.leaf_material)


def build_leaf(style, side, rng, is_damaged):
    mesh = Mesh()
    if style.barricadable:
        planked_leaf(mesh, style, side, rng, is_damaged)
    else:
        panelled_leaf(mesh, style, side, is_damaged)
    return mesh


# Broken door and barricade -------------------------------------------------------------------------------------------

def build_broken_leaf(style, rng):
    """The damaged A leaf swung back, rolled out of plumb and sagging at its free edge, hanging from the top hinge."""
    side = LEAF_SIDES[BROKEN_SIDE]
    mesh = build_leaf(style, side, rng, True)
    hinge = Vector((side * HALF_WIDTH, HINGE_Y, BROKEN_HINGE_HEIGHT))
    sag = Matrix.Rotation(math.radians(BROKEN_SAG_DEGREES), 3, "Y")
    roll = Matrix.Rotation(-math.radians(BROKEN_ROLL_DEGREES), 3, "X")  # the foot swings away from the passage
    swing = Matrix.Rotation(math.radians(BROKEN_SWING_DEGREES) * side, 3, "Z")
    bmesh.ops.transform(mesh.bm, matrix=about(hinge, swing @ roll @ sag), verts=mesh.bm.verts)
    return mesh


def build_floor_boards(style, rng):
    """Loose boards lying on the floor beside the doorway, clear of the 1.5 m passage."""
    mesh = Mesh()
    for size, (x, y, yaw) in zip(FLOOR_BOARD_SIZES, FLOOR_BOARD_PLACES):
        centre = Vector((x, y, size[2] / 2 + 0.002))
        with placed(mesh, about(centre, Matrix.Rotation(math.radians(yaw), 3, "Z"))):
            chamfer_box(mesh, centre, size, style.board_material)
    return mesh


def barricade_boards(style):
    """Four boards across the inside face, overlapping the architrave, of uneven length and angle."""
    y = INSIDE_FACE_Y - style.architrave_thickness - BOARD_THICKNESS / 2 - 0.002
    reach = HALF_WIDTH + style.architrave_width + BOARD_OVERLAP
    boards = []
    for height, jitter, tilt, offset in BOARDS:
        centre = Vector((offset, y, height))
        mesh = Mesh()
        with placed(mesh, about(centre, Matrix.Rotation(math.radians(tilt), 3, "Y"))):
            length = reach * 2 + jitter
            before = set(mesh.bm.faces)
            chamfer_box(mesh, centre, (length, BOARD_THICKNESS, BOARD_HEIGHT), style.board_material)
            expose_raw(mesh, before, 0, 1, centre.x + length / 2)
            expose_raw(mesh, before, 0, -1, centre.x - length / 2)
        boards.append((centre, mesh))
    return boards


# Assembly ------------------------------------------------------------------------------------------------------------

@dataclass
class Door:
    root: object
    hinges: dict
    leaves: dict
    damaged_leaves: dict
    broken: object
    barricade: object
    boards: list
    socket: object


def build_door(style, seed):
    """The whole rig of one door kind, as the contract names it."""
    rng = random.Random(f"{seed}{style.name}")
    root = new_root(style.name)
    add_part("Frame", build_frame(style), root)
    hinges, leaves, damaged = {}, {}, {}
    for name, side in LEAF_SIDES.items():
        origin = (side * HALF_WIDTH, HINGE_Y, 0.0)
        hinges[name] = add_socket(f"Hinge_{name}", root, origin)
        leaves[name] = add_part(f"Leaf_{name}", build_leaf(style, side, rng, False), hinges[name], origin)
        damaged[name] = add_part(f"Leaf_{name}_Damaged", build_leaf(style, side, rng, True), hinges[name], origin)
    broken = add_socket("Broken", root, (0.0, 0.0, 0.0))
    add_part("Broken_Leaf", build_broken_leaf(style, rng), broken)
    add_part("Floor_Boards", build_floor_boards(style, rng), broken)
    barricade, boards = add_barricade(root, style)
    socket = add_socket("Socket_Inside", root, (0.0, -SOCKET_DISTANCE, 0.0))
    return Door(root, hinges, leaves, damaged, broken, barricade, boards, socket)


def add_barricade(root, style):
    if not style.barricadable:
        return None, []
    barricade = add_socket("Barricade", root, (0.0, 0.0, 0.0))
    boards = [add_part(f"Board_{number}", mesh, barricade, centre)
              for number, (centre, mesh) in enumerate(barricade_boards(style), start=1)]
    return barricade, boards


def shown_triangles(door):
    """Triangles in the busiest state: the frame, the heaviest set of leaves and the barricade."""
    def total(*parts):
        return sum(sum(len(face.vertices) - 2 for face in part.data.polygons) for part in parts)

    leaf_sets = (door.leaves.values(), door.damaged_leaves.values(), door.broken.children)
    busiest = max(total(*parts) for parts in leaf_sets)
    frame = next(child for child in door.root.children if child.name == "Frame")
    return busiest + total(frame, *door.boards)
