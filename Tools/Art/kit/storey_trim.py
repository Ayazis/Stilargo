"""Trim that tells the floors of a two-storey masonry wall apart: the stone string course between them, the plinth
under the ground floor, a ground-floor window dressed in stone and an upper-floor window under a brick rowlock arch.

Everything is laid on a Side whose d is measured from the wall's face, so stones stand `proud` off the wall. Only the
slots Stone, StoneDark, Mortar, Brick, BrickBroken (and RotWood for frames) are used."""
import math

from kit import state
from kit.masonry import MORTAR_JOINT, STONE_JITTER, Voussoir, bed_in_mortar, jamb_stones, lay_stone, voussoirs
from kit.mesh import FRONT, Side

WALL_FACE = 0.1  # half the 0.2 m wall: the module's pivot is the wall's centre line
STONE_EMBED = 0.04  # how far a block reaches back into the wall so nothing floats off it
DARK_STONE_SHARE = 0.15

BAND_HEIGHT = 0.32
BAND_PROUD = 0.07
BAND_DRIP = (0.04, 0.09)  # (height, proud) of the lip under the blocks
BLOCK_LENGTHS = (0.45, 0.8)
PLINTH_HEIGHT = 0.6
PLINTH_PROUD = 0.09
PLINTH_COURSES = 2
PLINTH_STAGGER = 0.3
PLINTH_DARK_SHARE = 0.7

STONE_ONLY = {"Moss": "Stone", "StoneGrime": "Stone"}
SILL_STONE = (0.12, 0.14)  # (height, proud)
SILL_DRIP = (0.06, 0.07)
INFILL_DEPTH = 0.19  # the brick behind the arch's corners fills the wall's thickness
ROWLOCK_COUNT = 13
ROWLOCK_DEPTHS = (0.23, 0.16)  # alternate bricks reach further, so the arch's outer edge is toothed
ROWLOCK_PROUD = 0.07
ROWLOCK_MORTAR_PROUD = 0.04
ROWLOCK_GAP = 0.14  # share of a brick's angle left to mortar
ROWLOCK_BROKEN_SHARE = 0.25


def module_side(length):
    """A straight run of wall `length` long, centred on x with its centre line at y = 0 and -Y outward."""
    return Side(FRONT, (-length / 2, -WALL_FACE, 0.0), (1, 0, 0), (0, -1, 0), length)


class Course:
    """One row of dressed blocks: its height range, how proud it stands, and the chance of a dark stone."""

    def __init__(self, bottom, top, proud, dark_share=DARK_STONE_SHARE, stagger=None):
        self.bottom = bottom
        self.top = top
        self.proud = proud
        self.dark_share = dark_share
        self.stagger = stagger  # length of the first block if the course is to break joint with the one below

    height = property(lambda self: self.top - self.bottom)
    middle = property(lambda self: (self.top + self.bottom) / 2)


def block_spans(length, rng, stagger):
    """The (start, end) of each block along a run, none shorter than the shortest block length."""
    shortest, longest = BLOCK_LENGTHS
    spans, position = [], 0.0
    while position < length - 1e-6:
        size = stagger if stagger and not spans else rng.uniform(shortest, longest)
        if length - (position + size) < shortest:
            size = length - position
        spans.append((position, position + size))
        position += size
    return spans


def lay_course(mesh, side, rng, course):
    """A course of blocks in one continuous mortar bed. The end blocks reach `overrun` past the run, into where the
    next module's end block lies, so the facade runs on and a corner closes. The overlapping faces are the same
    stone in the same plane; the mortar beds just meet (overlapping beds show as black gaps)."""
    overrun = course.proud
    spans = block_spans(side.length, rng, course.stagger)
    spans[0] = (-overrun, spans[0][1])
    spans[-1] = (spans[-1][0], side.length + overrun)
    for start, end in spans:
        proud = course.proud + rng.uniform(-STONE_JITTER, STONE_JITTER) * 0.5
        material = "StoneDark" if rng.random() < course.dark_share else "Stone"
        size = (end - start - MORTAR_JOINT, course.height - MORTAR_JOINT, proud + STONE_EMBED)
        side.box(mesh, (start + end) / 2, course.middle, (proud - STONE_EMBED) / 2, size, material)
    bed_in_mortar(mesh, side, (side.length / 2, course.middle), (side.length, course.height, course.proud))


def build_string_course(mesh, rng, length):
    """A dressed stone band 0.32 m tall, 7 cm proud, on a thin dark drip lip; its bottom is at the module's z = 0."""
    side = module_side(length)
    drip_height, drip_proud = BAND_DRIP
    side.box(mesh, length / 2, drip_height / 2, (drip_proud - STONE_EMBED) / 2,
             (length, drip_height, drip_proud + STONE_EMBED), "StoneDark")
    lay_course(mesh, side, rng, Course(drip_height, BAND_HEIGHT, BAND_PROUD))


def build_wall_plinth(mesh, rng, length):
    """Two courses of larger, mostly dark stone blocks 0.6 m tall and 9 cm proud, the upper one breaking joint."""
    side = module_side(length)
    step = PLINTH_HEIGHT / PLINTH_COURSES
    for row in range(PLINTH_COURSES):
        stagger = PLINTH_STAGGER if row % 2 else None
        lay_course(mesh, side, rng, Course(row * step, (row + 1) * step, PLINTH_PROUD, 1 - PLINTH_DARK_SHARE, stagger))


def plain_stone(material):
    """The stone slots a window may use: no moss or grime, which belong to the lower, damper facades."""
    return STONE_ONLY.get(material, material)


def build_spandrel_infill(mesh, side, opening):
    """Brick filling the wall opening's top corners between the arch and the square head."""
    arc = opening.arc(opening.radius, 8)
    for (a, low, _), (b, high, _) in zip(arc, arc[1:]):
        side.block(mesh, [(a, low), (b, high), (b, opening.top), (a, opening.top)], -INFILL_DEPTH, 0.0, "Brick")


def build_window_sill(mesh, side, opening, overhang):
    """A stone sill standing 14 cm out on a darker drip course, `overhang` wider than the opening each side."""
    height, proud = SILL_STONE
    wide = opening.width + 2 * overhang
    side.box(mesh, opening.s, opening.bottom - height / 2 - 0.01, proud / 2, (wide, height, proud), "Stone")
    drip_height, drip_proud = SILL_DRIP
    side.box(mesh, opening.s, opening.bottom - height - 0.01 - drip_height / 2, drip_proud / 2,
             (wide - 0.12, drip_height, drip_proud), "StoneDark")


def build_stone_window(mesh, side, opening):
    """Ground-floor window: stone jambs, a segmental arch with keystone, and a stone sill on a drip course."""
    for stone in jamb_stones(opening):
        stone.material = plain_stone(stone.material)
        lay_stone(mesh, side, stone)
    for voussoir in voussoirs(opening):
        side.block(mesh, voussoir.outline, 0.0, voussoir.proud, plain_stone(voussoir.material))
    build_spandrel_infill(mesh, side, opening)
    build_window_sill(mesh, side, opening, 0.25)


def ring_point(opening, angle, radius):
    return (opening.s + math.cos(angle) * radius, opening.centre_h + math.sin(angle) * radius)


def rowlock_arch(opening, count=ROWLOCK_COUNT):
    """Bricks laid on edge round the arch head, from the left spring to the right: one Voussoir each, alternate
    bricks reaching further out. Not the stone arch of voussoirs(): plain brick, no keystone."""
    angles = [angle for _, _, angle in opening.arc(opening.radius, count)]
    for k, (first, last) in enumerate(zip(angles, angles[1:])):
        depth = ROWLOCK_DEPTHS[k % len(ROWLOCK_DEPTHS)]
        pad = (last - first) * ROWLOCK_GAP / 2
        radii = (opening.radius, opening.radius + depth)
        outline = [ring_point(opening, first + pad, radii[0]), ring_point(opening, last - pad, radii[0]),
                   ring_point(opening, last - pad, radii[1]), ring_point(opening, first + pad, radii[1])]
        material = "BrickBroken" if state.rng.random() < ROWLOCK_BROKEN_SHARE else "Brick"
        yield Voussoir(outline, ROWLOCK_PROUD, material, False)


def build_rowlock_window(mesh, side, opening):
    """Upper-floor window: a brick rowlock arch on a mortar ring, brick corners, a plain sill, no stone jambs."""
    for brick in rowlock_arch(opening):
        side.block(mesh, brick.outline, 0.0, brick.proud, brick.material)
    angles = [angle for _, _, angle in opening.arc(opening.radius, ROWLOCK_COUNT)]
    outer = opening.radius + ROWLOCK_DEPTHS[0]
    for first, last in zip(angles, angles[1:]):
        ring = [ring_point(opening, first, opening.radius), ring_point(opening, last, opening.radius),
                ring_point(opening, last, outer), ring_point(opening, first, outer)]
        side.block(mesh, ring, 0.0, ROWLOCK_MORTAR_PROUD, "Mortar")
    build_spandrel_infill(mesh, side, opening)
    build_window_sill(mesh, side, opening, 0.12)
