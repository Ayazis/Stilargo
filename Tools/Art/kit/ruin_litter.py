"""What a ruin's fittings left at its foot and on its walls: rotted shutters fallen from their hinges, and the rusted
stubs of iron brackets whose lanterns are long gone."""
from mathutils import Vector

from kit.broken_wall import chance

SHUTTER_BOARDS = 4
SHUTTER_BOARD = (0.11, 0.03)  # width and thickness of a board (metres)
SHUTTER_GAP = 0.012
SHUTTER_ROTTED = (0.65, 1.0)  # share of its length a board kept, its lower end rotted off
SHUTTER_LOST_BOARD = 0.25  # chance a board is gone
BRACKET_BAR = (0.04, 0.012)  # a flat iron bar's width and thickness
BRACKET_REACH = 0.2  # how far the stub still stands out from the wall
BRACKET_DROP = 0.07  # its bent-down end
LEAN_OFF_WALL = 0.03  # a leaning shutter's head rests this far out from the wall's face


def build_fallen_shutter(mesh, ends, up, key):
    """A shutter fallen from its hinges: boards side by side from ends[0] (its lower end) to ends[1], their faces
    turned towards `up`; rotted short at the lower end and missing a board or two. key: whole numbers that make this
    shutter's rot its own."""
    foot, head = (Vector(end) for end in ends)
    along = (head - foot).normalized()
    across = along.cross(Vector(up)).normalized()
    pitch = SHUTTER_BOARD[0] + SHUTTER_GAP
    for board in range(SHUTTER_BOARDS):
        if chance(*key, board, 1) < SHUTTER_LOST_BOARD:
            continue
        offset = across * (board - (SHUTTER_BOARDS - 1) / 2) * pitch
        kept = SHUTTER_ROTTED[0] + (SHUTTER_ROTTED[1] - SHUTTER_ROTTED[0]) * chance(*key, board, 2)
        start = head + (foot - head) * kept
        mesh.beam(start + offset, head + offset, SHUTTER_BOARD, "RotWood", up)


def build_bracket_stub(mesh, side, at):
    """A lantern bracket's rusted stub: a flat bar out of the wall at (s, h), its end bent down."""
    s, h = at
    root, tip = side.point(s, h, 0.0), side.point(s, h, BRACKET_REACH)
    mesh.beam(root, tip, BRACKET_BAR, "RustedIron", (0, 0, 1))
    mesh.beam(tip, tip - Vector((0, 0, BRACKET_DROP)), BRACKET_BAR, "RustedIron", tuple(side.outward))


def lean_against(side, at, reach):
    """The ends of a shutter leaning on a wall: its foot reach[0] out from the wall at (s, ground height), its head
    resting on the wall at height reach[1]."""
    s, ground = at
    out, height = reach
    return side.point(s, ground, out), side.point(s, height, LEAN_OFF_WALL)
