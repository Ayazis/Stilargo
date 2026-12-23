"""Trim that tells the floors of a two-storey masonry wall apart, all of it long abandoned: courses of weathered stone
(the string course between the floors and the plinth under the ground floor), a ground-floor window dressed in stone
and an upper-floor window under an arch of old brick.

Courses run along x, centred, with the wall's centre line at y = 0 and -Y outward; windows are laid on a Side whose d
is measured from the wall's face."""
import math
import random

from kit.masonry import jamb_stones, voussoirs
from kit.mesh import FRONT, Side
from kit.old_brickwork import BED_JOINT, COURSE, WYTHE_GAP, Brick, lay_worn_brick
from kit.old_stonework import (ARCH_BRICK, EMBED, SHARED, Stone, lay_worn_stone, moss_on_ledge, rectangle)

WALL_FACE = 0.1  # half the 0.2 m wall: the module's pivot is the wall's centre line
STONE_JOINT = 0.012
BED_SHARE = 0.25  # how far the mortar stands proud, as a share of the blocks
DARK_STONE_SHARE = 0.3
COURSE_BLOCK_LENGTHS = (0.32, 0.62)
CORNER_STUB_INSET = 0.004


def module_side(length):
    """A straight run of wall `length` long, centred on x with its centre line at y = 0 and -Y outward."""
    return Side(FRONT, (-length / 2, -WALL_FACE, 0.0), (1, 0, 0), (0, -1, 0), length)


class StoneCourse:
    """One row of blocks. end_length: of the half blocks at both ends, which are the same in every module, so
    neighbours share one stone across the joint and a house corner closes."""

    def __init__(self, heights, proud, end_length, end_slot="Stone"):
        self.bottom, self.top = heights
        self.proud, self.end_length, self.end_slot = proud, end_length, end_slot

    heights = property(lambda self: (self.bottom + STONE_JOINT / 2, self.top - STONE_JOINT / 2))


def _stone_slot(rng):
    return "StoneDark" if rng.random() < DARK_STONE_SHARE else "Stone"


def _end_blocks(mesh, length, course):
    """The two halves of the shared stone, sawn at the joint, and the stubs that close a house corner just inside the
    neighbour's end block, so no two faces coincide. Their wear is seeded by the course alone."""
    side, end = module_side(length), course.end_length
    low, high = course.heights
    stub = (low + CORNER_STUB_INSET, high - CORNER_STUB_INSET)
    proud = course.proud - CORNER_STUB_INSET
    blocks = ((rectangle((0.0, end - STONE_JOINT), (low, high)), course.proud, (3,)),
              (rectangle((length - end + STONE_JOINT, length), (low, high)), course.proud, (1,)),
              (rectangle((-proud, 0.0), stub), proud, (1,)),
              (rectangle((length, length + proud), stub), proud, (3,)))
    for outline, stands, cut in blocks:
        rng = random.Random(round(course.bottom * 1000) + 7)
        lay_worn_stone(mesh, side, Stone(outline, stands, course.end_slot, cut), rng, SHARED)


def _mortar_bed(mesh, side, stretch, heights, proud):
    (start, end), (low, high) = stretch, heights
    bed = proud * BED_SHARE
    side.box(mesh, (start + end) / 2, (low + high) / 2, (bed - EMBED) / 2, (end - start, high - low, bed + EMBED),
             "Mortar")


def lay_course(mesh, length, course, rng):
    _end_blocks(mesh, length, course)
    side, end = module_side(length), course.end_length
    shortest = COURSE_BLOCK_LENGTHS[0]
    position = end
    while position < length - end - 0.02:
        size = rng.uniform(*COURSE_BLOCK_LENGTHS)
        if length - end - (position + size) < shortest:
            size = length - end - position
        outline = rectangle((position, position + size - STONE_JOINT), course.heights)
        lay_worn_stone(mesh, side, Stone(outline, course.proud, _stone_slot(rng)), rng)
        position += size
    _mortar_bed(mesh, side, (0.0, length), (course.bottom, course.top), course.proud)


def ledge_moss(mesh, length, ledge, rng):
    """Moss along a course's top: ledge = (height, depth it sticks out)."""
    height, proud = ledge
    moss_on_ledge(mesh, module_side(length), (0.04, length - 0.04, height, proud - 0.032), rng)


# Windows -------------------------------------------------------------------------------------------------------

SILL_STONE = (0.12, 0.14)  # (height, proud)
SILL_DRIP = (0.06, 0.07)
SILL_DRIP_INSET = 0.06
SILL_BLOCKS = 3
INFILL_DEPTH = 0.19  # the brick behind the arch's corners fills the wall's thickness
INFILL_RECESS = 0.006
ROWLOCK_COUNT = 13
ROWLOCK_DEPTHS = (0.24, 0.2)  # alternate bricks reach further, so the arch's outer edge is toothed
ROWLOCK_PROUD = (0.052, 0.072)
ROWLOCK_MORTAR_PROUD = 0.032
ROWLOCK_GAP = 0.07  # share of a brick's angle left to mortar
ROWLOCK_SHORT_SHARE = 0.12
ROWLOCK_SHORTENING = (0.72, 0.86)
ARCH_SLOTS = ("OldBrick",) * 5 + ("OldBrickDark",) * 4 + ("OldBrickPale",)
INFILL_SLOTS = ("OldBrick", "OldBrickDark", "OldBrickDark")
DRESSING_SLOTS = {"Moss": "Stone", "StoneGrime": "StoneDark"}


def _spandrel_brick(mesh, side, stretch, row, rng):
    """One brick of the spandrel, seen from the street and from the room."""
    (start, end), (low, high) = stretch, row
    slot = rng.choice(INFILL_SLOTS)
    for wythe in (1, -1):
        brick = Brick(end - start, (low + BED_JOINT, high - BED_JOINT), INFILL_DEPTH / 2, WYTHE_GAP, slot, slot)
        lay_worn_brick(mesh, brick, rng,
                       lambda u, v, z, wythe=wythe: side.point(start + u, z, -INFILL_DEPTH / 2 + wythe * v))


def build_spandrel_infill(mesh, side, opening, rng):
    """Old brick filling the wall opening's top corners between the arch and the square head."""
    arc = opening.arc(opening.radius, 8)
    for (a, low, _), (b, high, _) in zip(arc, arc[1:]):
        side.block(mesh, [(a, low), (b, high), (b, opening.top), (a, opening.top)], -INFILL_DEPTH + INFILL_RECESS,
                   -INFILL_RECESS, "OldBrickDark")
    low = opening.spring + COURSE / 2
    while low < opening.top - 0.04:
        row = (low, min(low + COURSE, opening.top))
        half_chord = (max(opening.radius ** 2 - (low - opening.centre_h) ** 2, 0.0)) ** 0.5
        for stretch in ((opening.left, opening.s - half_chord), (opening.s + half_chord, opening.right)):
            if stretch[1] - stretch[0] > 0.04:
                _spandrel_brick(mesh, side, stretch, row, rng)
        low += COURSE


def build_window_sill(mesh, side, opening, overhang, rng):
    """A sill of worn stones standing 14 cm out on a darker drip course, `overhang` wider than the opening each side,
    mossy on top."""
    height, proud = SILL_STONE
    top = opening.bottom - 0.01
    start, end = opening.left - overhang, opening.right + overhang
    cuts = [start, *(start + (end - start) * (k + rng.uniform(-0.2, 0.2)) / SILL_BLOCKS
                     for k in range(1, SILL_BLOCKS)), end]
    for left, right in zip(cuts, cuts[1:]):
        outline = rectangle((left, right - STONE_JOINT / 2), (top - height, top))
        lay_worn_stone(mesh, side, Stone(outline, proud, "Stone"), rng)
    drip_height, drip_proud = SILL_DRIP
    low = top - height - drip_height
    middle = opening.s + rng.uniform(-0.25, 0.25)
    for stretch in ((start + SILL_DRIP_INSET, middle - STONE_JOINT / 2), (middle, end - SILL_DRIP_INSET)):
        lay_worn_stone(mesh, side, Stone(rectangle(stretch, (low, top - height)), drip_proud, "StoneDark"), rng)
    moss_on_ledge(mesh, side, (start + 0.03, end - 0.03, top - 0.004, proud - 0.045), rng)


def build_stone_window(mesh, side, opening, rng):
    """Ground-floor window: stone jambs, a segmental arch with keystone, and a stone sill on a drip course."""
    for stone in jamb_stones(opening):
        (s, h), (along, up, proud) = stone.centre, stone.size
        outline = rectangle((s - along / 2, s + along / 2), (h - up / 2, h + up / 2))
        slot = DRESSING_SLOTS.get(stone.material, stone.material)
        lay_worn_stone(mesh, side, Stone(outline, proud, slot), rng)
        _mortar_bed(mesh, side, (s - along / 2 + 0.02, s + along / 2 - 0.02),
                    (h - up / 2 - STONE_JOINT, h + up / 2 + STONE_JOINT), proud)
    for voussoir in voussoirs(opening):
        slot = DRESSING_SLOTS.get(voussoir.material, voussoir.material)
        lay_worn_stone(mesh, side, Stone(tuple(voussoir.outline), voussoir.proud, slot), rng)
    build_spandrel_infill(mesh, side, opening, rng)
    build_window_sill(mesh, side, opening, 0.25, rng)


def ring_point(opening, angle, radius):
    return (opening.s + math.cos(angle) * radius, opening.centre_h + math.sin(angle) * radius)


def _ring_outline(opening, angles, radii):
    (first, last), (inner, outer) = angles, radii
    return (ring_point(opening, first, inner), ring_point(opening, last, inner), ring_point(opening, last, outer),
            ring_point(opening, first, outer))


def rowlock_arch(opening, rng):
    """Bricks laid on edge round the arch head, from the left spring to the right, alternate ones reaching further
    out, some broken off short."""
    angles = [angle for _, _, angle in opening.arc(opening.radius, ROWLOCK_COUNT)]
    for k, (first, last) in enumerate(zip(angles, angles[1:])):
        depth = ROWLOCK_DEPTHS[k % len(ROWLOCK_DEPTHS)]
        if rng.random() < ROWLOCK_SHORT_SHARE:
            depth *= rng.uniform(*ROWLOCK_SHORTENING)
        pad = (last - first) * ROWLOCK_GAP / 2
        outline = _ring_outline(opening, (first + pad, last - pad), (opening.radius, opening.radius + depth))
        yield Stone(outline, rng.uniform(*ROWLOCK_PROUD), rng.choice(ARCH_SLOTS))


def build_rowlock_window(mesh, side, opening, rng):
    """Upper-floor window: a rowlock arch of old brick on a mortar ring, brick corners, a stone sill, no jambs."""
    for brick in rowlock_arch(opening, rng):
        lay_worn_stone(mesh, side, brick, rng, ARCH_BRICK)
    angles = [angle for _, _, angle in opening.arc(opening.radius, ROWLOCK_COUNT)]
    outer = opening.radius + ROWLOCK_DEPTHS[1]
    for span in zip(angles, angles[1:]):
        side.block(mesh, _ring_outline(opening, span, (opening.radius + 0.008, outer)), 0.0, ROWLOCK_MORTAR_PROUD,
                   "Mortar")
    build_spandrel_infill(mesh, side, opening, rng)
    build_window_sill(mesh, side, opening, 0.12, rng)
