"""The seven ruined houses of the south quay block (docs/city-visual-upgrade-plan.md, "The full block"): only their
layouts and damage, drawn by hand. build_ruined_street_houses.py builds them.

Metres in plan, as kit.street_plan: x along the front (the viewer in the street sees -x on the left), y from the front
(negative) to the back, origin in the middle of the plot. Corner houses are free at the front and left; row houses at
the front and at the back, which looks on the garden. Every plot is 8 m deep and every ridge runs along the street.
"""
import math

from kit.damage_plan import Hole
from kit.layout import HouseLayout
from kit.mesh import BACK, FRONT, LEFT, RIGHT
from kit.rubble import Fan, Mound
from kit.ruined_gable import Gable
from kit.shell import GROUND_FLOOR_HEIGHT, Storeys
from kit.street_plan import GARDEN, PARTY_THICKNESS, STOREY, Box, Chimney, Dressing, Facade, Roof, StreetRuin

DEPTH = 8.0
EAVES_ABOVE_ATTIC = 0.2
PLAIN = Dressing(quoins=False, cornice=False)

# Render colours, all weathered (linear albedo over the render's scan, as kit.materials.MATERIALS).
COLD_GREY = (2.1, 2.7, 4.1)
FADED_OCHRE = (2.9, 2.55, 1.85)
FADED_ROSE = (2.9, 2.15, 2.6)
CHALK_WHITE = (3.0, 3.55, 4.7)
CHALK_CREAM = (2.6, 2.95, 3.7)

# Inside paint per storey, from the ground up (linear albedo).
OCHRE_SAGE_ROSE = ((0.46, 0.38, 0.25), (0.34, 0.4, 0.33), (0.46, 0.33, 0.3))
BLUE_CREAM_OCHRE = ((0.32, 0.4, 0.46), (0.52, 0.47, 0.34), (0.48, 0.36, 0.2))
SAGE_PINK_BLUE = ((0.36, 0.42, 0.32), (0.5, 0.36, 0.34), (0.36, 0.42, 0.48))
CREAM_GREEN_GREY = ((0.52, 0.46, 0.32), (0.3, 0.4, 0.34), (0.4, 0.4, 0.4))

# Window shapes: (bottom above the floor, height to the arch spring, rise), width.
DOOR = ((0.18, 2.2, 0.15), 1.15)
NARROW_DOOR = ((0.18, 2.25, 0.2), 1.05)
STANDARD = (((0.95, 1.35, 0.1), 1.0), ((0.8, 1.5, 0.1), 0.95), ((0.85, 1.35, 0.1), 0.9))
ARCHED = (((0.9, 1.3, 0.3), 1.0), ((0.8, 1.35, 0.3), 0.95), ((0.85, 1.2, 0.3), 0.9))
LOW = (((1.0, 1.15, 0.04), 1.1), ((0.9, 1.1, 0.04), 1.05))
ROUNDED = (((0.9, 1.45, 0.2), 1.0), ((0.75, 1.55, 0.18), 0.95), ((0.8, 1.35, 0.18), 0.95))
BROAD = (((0.9, 1.3, 0.12), 1.15), ((0.8, 1.25, 0.12), 1.1))
TALL = (((0.85, 1.55, 0.08), 0.85), ((0.7, 1.7, 0.08), 0.85), ((0.75, 1.5, 0.08), 0.8))


def layout(width, storeys, pitch_degrees, overhang=0.2, verge=0.0):
    return HouseLayout(width=width, depth=DEPTH, eaves=storeys * STOREY + EAVES_ABOVE_ATTIC, roof="gable",
                       roof_pitch=math.radians(pitch_degrees), overhang=overhang, verge_overhang=verge)


def storeys_of(count):
    return Storeys(tuple(k * STOREY for k in range(count)), count * STOREY + EAVES_ABOVE_ATTIC)


def bays(positions, windows, door=None, door_shape=DOOR):
    """Openings storey by storey up each bay; door: the bay whose ground floor holds the door."""
    result = []
    for position in positions:
        for storey, shape in enumerate(windows):
            is_door = storey == 0 and position == door
            result.append((position, storey, door_shape if is_door else shape, "door" if is_door else "window"))
    return tuple(result)


def gable(side, profile=()):
    return Gable(side, PARTY_THICKNESS, profile)


def front_fan(start_x, length):
    return Fan((start_x, -DEPTH / 2 - 0.02), (1.0, 0.0), (0.0, -1.0), length, 1.45)


def back_fan(start_x, length):
    return Fan((start_x, DEPTH / 2 + 0.02), (1.0, 0.0), (0.0, 1.0), length, 1.45)


def left_fan(width, start_y, length):
    return Fan((-width / 2 - 0.02, start_y), (0.0, 1.0), (-1.0, 0.0), length, 1.45)


def heap(x, y, z, radii, height):
    return Mound((x, y, z), radii, height)


# ---------------------------------------------------------------- the corner houses

# Run 1's shape: the free corner fell, a third of the roof with it.
CORNER_FALLEN = StreetRuin(
    layout=layout(8.0, 3, 32, overhang=0.05, verge=0.05), storeys=storeys_of(3),
    facades={FRONT: Facade(bays((-2.45, 0.0, 2.45), STANDARD, door=0.0)),
             LEFT: Facade(bays((1.55, -1.5), STANDARD))},
    breaks={FRONT: ((-4.0, 4.5), (-3.2, 4.3), (-3.0, 3.5), (-1.6, 3.4), (-1.4, 5.1), (-0.6, 5.3), (-0.4, 6.8),
                    (0.6, 6.9), (0.8, 8.3), (1.2, 8.4), (1.5, 9.2)),
            LEFT: ((-4.0, 4.5), (-3.3, 4.4), (-3.1, 5.6), (-2.0, 5.8), (-1.8, 7.1), (-0.6, 7.0), (-0.4, 8.2),
                   (0.4, 8.4), (0.7, 9.2))},
    gables=(gable(RIGHT), gable(LEFT, ((4.0, 13.0), (1.5, 13.0), (1.2, 10.9), (0.5, 10.2)))),
    roof=Roof((((-4.1, -4.1), (0.9, -4.1), (0.45, -1.5), (-0.9, 0.15), (-4.1, 0.6)),)),
    floor_falls={1: (Box(-4.0, -3.0, -4.0, -3.0),), 2: (Box(-4.0, 0.2, -4.0, 0.2),),
                 3: (Box(-4.0, 1.4, -4.0, 0.9),)},
    holes=(Hole(2, 1.4, -1.6, 0.8), Hole(1, 1.4, -1.6, 0.55)),
    partition=(-0.25, 3.65),
    chimney=Chimney((3.62, 0.25), (0.7, 1.0), 1.5),
    heaps=(heap(-2.3, -2.3, GROUND_FLOOR_HEIGHT, (1.3, 1.3), 0.75), heap(-3.15, 0.45, STOREY, (0.45, 0.85), 0.35),
           heap(0.05, -3.05, STOREY, (0.75, 0.45), 0.3), heap(-0.9, 1.6, 2 * STOREY, (0.8, 0.7), 0.28)),
    fans=(front_fan(-4.9, 3.0), left_fan(8.0, -4.9, 4.6)),
    cracks=((FRONT, (5.3, 2.8), (1, 1), 2.2), (LEFT, (4.1, 0.8), (-1, 1), 2.6)),
    failed_lintels=((FRONT, 8), (LEFT, 1)),
    render_share=0.45, paint=OCHRE_SAGE_ROSE, stones_lost=12)

# A roofless shell: ragged tops all round, the attic floor open to the sky and overgrown.
CORNER_SHELL = StreetRuin(
    layout=layout(8.0, 3, 34, overhang=0.05, verge=0.05), storeys=storeys_of(3),
    facades={FRONT: Facade(bays((-2.2, 0.1, 2.3), ARCHED, door=2.3), Dressing(cornice=False)),
             LEFT: Facade(bays((-2.4, 0.0, 2.4), ARCHED), Dressing(cornice=False))},
    breaks={FRONT: ((-4.0, 9.2), (-3.0, 8.8), (-2.2, 7.4), (-1.4, 8.6), (-0.6, 8.2), (0.4, 6.4), (1.2, 6.2),
                    (1.6, 7.9), (2.6, 9.0), (4.0, 8.3)),
            LEFT: ((-4.0, 9.2), (-2.6, 8.9), (-1.5, 9.2), (-0.5, 7.6), (0.5, 7.5), (1.0, 8.8), (2.5, 9.2),
                   (3.0, 8.0), (4.0, 8.6)),
            RIGHT: ((-4.0, 8.3), (-2.2, 9.2), (1.6, 9.2), (4.0, 8.8)),
            BACK: ((-4.0, 8.6), (-2.0, 9.2), (-0.2, 7.8), (0.8, 8.2), (2.0, 9.2), (4.0, 8.8))},
    gables=(gable(RIGHT, ((-4.0, 9.0), (-2.5, 11.0), (-1.0, 9.8), (0.0, 12.0), (0.9, 11.8), (1.8, 10.2),
                          (4.0, 9.3))),
            gable(LEFT, ((-4.0, 9.2), (-2.4, 10.4), (-1.2, 9.6), (0.0, 11.4), (1.0, 11.2), (2.2, 10.1),
                         (4.0, 9.2)))),
    roof=None,
    floor_falls={3: (Box(-0.8, 1.8, -4.0, -1.8), Box(0.6, 3.4, -3.6, -0.6), Box(-4.0, -3.2, -1.0, 1.0),
                     Box(-0.7, 0.9, -2.0, 4.0), Box(0.7, 2.6, -0.8, 0.5), Box(-4.0, -0.7, -0.4, 4.0)),
                 2: (Box(-0.6, 0.7, -0.6, 1.6),)},
    holes=(Hole(2, -0.6, -1.8, 0.7), Hole(1, -0.3, 0.4, 0.6)),
    partition=(-0.25, 3.65),
    chimney=Chimney((3.62, 0.25), (0.7, 1.0), 0.6),
    heaps=(heap(0.2, -2.8, GROUND_FLOOR_HEIGHT, (1.2, 0.9), 0.6), heap(0.1, 2.9, 3 * STOREY, (0.8, 0.6), 0.3),
           heap(1.9, -2.2, STOREY, (0.6, 0.5), 0.3)),
    fans=(front_fan(-3.6, 3.8), left_fan(8.0, -1.8, 3.4)),
    cracks=((FRONT, (5.5, 3.0), (-1, 1), 2.4), (LEFT, (2.0, 1.0), (1, 1), 2.0)),
    failed_lintels=((FRONT, 2), (LEFT, 4)),
    render_share=0.35, paint=BLUE_CREAM_OCHRE, stones_lost=16, quoins_lost=8, overgrowth=3)

# ---------------------------------------------------------------- the row houses

# The front stands, the ridge sags over a big hole in the roof; the back wall fell into the garden.
ROW_MID = StreetRuin(
    layout=layout(8.0, 3, 36), storeys=storeys_of(3),
    facades={FRONT: Facade(bays((-2.3, 0.1, 2.3), STANDARD, door=-2.3), Dressing(quoins=False)),
             BACK: Facade(bays((-2.0, 2.3), STANDARD, door=2.3), GARDEN)},
    breaks={FRONT: ((-4.0, 9.2), (-0.5, 9.2), (0.2, 8.6), (0.9, 9.2)),
            BACK: ((-4.0, 9.2), (-3.2, 8.0), (-2.6, 6.0), (-1.5, 3.6), (1.2, 3.3), (2.2, 5.4), (3.0, 7.8),
                   (4.0, 9.2))},
    gables=(gable(LEFT), gable(RIGHT)),
    roof=Roof((((-2.2, -0.5), (0.3, -1.2), (1.6, -0.2), (2.9, 0.4), (2.9, 4.5), (-3.1, 4.5), (-2.9, 0.2)),),
              ridge_sag=0.85),
    floor_falls={1: (Box(-1.0, 0.8, 3.25, 4.0),), 2: (Box(-1.8, 1.4, 3.25, 4.0),),
                 3: (Box(0.7, 3.7, 0.5, 4.0), Box(-0.9, 0.8, 2.6, 4.0))},
    holes=(Hole(2, -0.3, 0.8, 0.5),),
    partition=(-1.1, 3.0),
    chimney=Chimney((3.62, -1.6), (0.7, 1.0), 1.1),
    heaps=(heap(0.0, 2.8, GROUND_FLOOR_HEIGHT, (1.6, 0.9), 0.85), heap(-0.2, 2.4, 2 * STOREY, (0.8, 0.6), 0.35),
           heap(-0.3, 2.7, STOREY, (0.8, 0.5), 0.35)),
    fans=(back_fan(-2.6, 3.9),),
    cracks=((BACK, (6.6, 2.0), (1, 1), 2.5), (FRONT, (3.0, 5.6), (1, 1), 1.6)),
    failed_lintels=((FRONT, 4),),
    render_share=0.55, paint=SAGE_PINK_BLUE, stones_lost=8)

# Two storeys; the upper front broken open in the middle, half the roof gone.
ROW_LOW = StreetRuin(
    layout=layout(8.0, 2, 30), storeys=storeys_of(2),
    facades={FRONT: Facade(bays((-2.6, 0.0, 2.6), LOW, door=-2.6), PLAIN),
             BACK: Facade(bays((-2.2, 0.4, 2.5), LOW, door=-2.2), GARDEN)},
    breaks={FRONT: ((-4.0, 6.2), (-1.8, 6.2), (-1.3, 4.6), (-0.6, 3.4), (0.9, 3.5), (1.5, 4.9), (2.1, 6.2),
                    (4.0, 6.2))},
    gables=(gable(LEFT), gable(RIGHT, ((-4.0, 6.2), (-1.0, 7.4), (0.0, 8.8), (1.5, 8.0), (4.0, 6.4)))),
    roof=Roof((((-0.6, -4.5), (4.4, -4.5), (4.4, 4.5), (0.9, 4.5), (0.4, 1.6), (-1.2, 0.2)),)),
    floor_falls={2: (Box(0.2, 4.0, -4.0, -0.5),)},
    holes=(Hole(2, 2.6, 0.2, 0.55), Hole(1, 0.6, 0.9, 0.5)),
    partition=(-0.6, 3.6),
    chimney=Chimney((3.62, 2.9), (0.7, 1.0), 1.1),
    heaps=(heap(0.3, -2.6, GROUND_FLOOR_HEIGHT, (1.2, 0.9), 0.7), heap(0.0, -2.9, STOREY, (0.7, 0.5), 0.3),
           heap(1.6, 0.0, STOREY, (1.0, 0.6), 0.45), heap(3.0, 0.6, 2 * STOREY, (0.5, 0.7), 0.3),
           heap(2.2, 1.8, GROUND_FLOOR_HEIGHT, (1.1, 1.0), 0.6)),
    fans=(front_fan(-0.7, 2.8), back_fan(-0.6, 3.2)),
    cracks=((FRONT, (6.6, 0.9), (1, 1), 2.0),),
    failed_lintels=((FRONT, 4),),
    render_share=0.62, paint=CREAM_GREEN_GREY, stones_lost=9, overgrowth=3)

# Ten metres wide: a wide V broken into the front, the roof fallen in between its gables.
ROW_WIDE = StreetRuin(
    layout=layout(10.0, 3, 33), storeys=storeys_of(3),
    facades={FRONT: Facade(bays((-3.6, -1.8, 0.0, 1.8, 3.6), ROUNDED, door=-3.6)),
             BACK: Facade(bays((-3.0, -1.0, 1.2, 3.2), ROUNDED, door=1.2), GARDEN)},
    breaks={FRONT: ((-5.0, 9.2), (-3.6, 9.2), (-2.6, 7.4), (-1.6, 5.2), (-0.7, 3.4), (0.4, 3.3), (1.3, 5.0),
                    (2.4, 7.2), (3.4, 9.2), (5.0, 9.2)),
            BACK: ((-5.0, 9.2), (-1.0, 9.2), (-0.2, 8.0), (0.9, 8.3), (1.8, 9.2), (5.0, 9.2))},
    gables=(gable(LEFT), gable(RIGHT)),
    roof=Roof((((-4.2, -4.5), (4.2, -4.5), (4.2, 3.2), (1.0, 2.4), (-1.5, 2.8), (-4.2, 2.2)),), slipped=10),
    floor_falls={1: (Box(-0.6, 0.5, -4.0, -3.2),), 2: (Box(-1.0, 0.8, -4.0, -2.4),), 3: (Box(-5.0, 5.0, -4.0, -0.5),)},
    holes=(Hole(3, 0.0, 0.6, 0.8), Hole(2, 0.3, 0.2, 0.7)),
    partition=(-0.5, 3.65),
    chimney=Chimney((4.62, -1.0), (0.7, 1.1), 1.0),
    heaps=(heap(0.0, -2.6, GROUND_FLOOR_HEIGHT, (1.8, 1.2), 0.9), heap(-0.2, -2.6, STOREY, (1.0, 0.6), 0.5),
           heap(0.2, -1.6, 2 * STOREY, (0.8, 0.6), 0.3)),
    fans=(front_fan(-1.8, 3.8),),
    cracks=((FRONT, (8.0, 1.0), (1, 1), 3.0), (FRONT, (1.8, 6.0), (-1, 1), 2.0)),
    failed_lintels=((FRONT, 4),),
    render_share=0.4, paint=BLUE_CREAM_OCHRE, stones_lost=12)

# The least damaged: the roof stands with holes and slipped tiles, the windows are empty.
ROW_WIDE_LOW = StreetRuin(
    layout=layout(10.0, 2, 35), storeys=storeys_of(2),
    facades={FRONT: Facade(bays((-3.7, -1.9, 0.0, 1.9, 3.7), BROAD, door=0.0), Dressing(quoins=False)),
             BACK: Facade(bays((-3.2, -1.0, 1.4, 3.4), BROAD, door=-1.0), GARDEN)},
    breaks={FRONT: ((-5.0, 6.2), (2.5, 6.2), (3.0, 5.3), (4.0, 5.5), (4.5, 6.2), (5.0, 6.2))},
    gables=(gable(LEFT), gable(RIGHT)),
    roof=Roof((((-1.3, -2.7), (0.3, -3.0), (0.8, -1.4), (-0.7, -0.8)), ((-0.2, 1.0), (1.2, 0.7), (1.5, 2.4), (0.2, 2.7)),
               ((3.5, -1.4), (4.6, -1.1), (4.4, 0.3), (3.4, 0.0))), ridge_sag=0.18, slipped=45),
    floor_falls={},
    holes=(Hole(2, -0.3, -1.8, 0.7), Hole(1, -0.3, -1.8, 0.4)),
    partition=(-0.5, 3.6),
    chimney=Chimney((4.62, 1.2), (0.7, 1.0), 1.0),
    heaps=(heap(-0.3, -2.5, GROUND_FLOOR_HEIGHT, (1.0, 0.8), 0.4),),
    fans=(front_fan(2.4, 2.4),),
    cracks=((FRONT, (2.6, 0.9), (1, 1), 2.2), (BACK, (5.0, 1.0), (-1, 1), 2.0)),
    failed_lintels=((FRONT, 3),),
    render_share=0.66, paint=SAGE_PINK_BLUE, stones_lost=6, quoins_lost=0)

# Six metres wide, broken down at the right end: beside its mirror image that is one collapse across two houses.
ROW_NARROW = StreetRuin(
    layout=layout(6.0, 3, 38), storeys=storeys_of(3),
    facades={FRONT: Facade(bays((-1.6, 1.2), TALL, door=-1.6, door_shape=NARROW_DOOR), PLAIN),
             BACK: Facade(bays((-1.5, 1.3), TALL, door=-1.5, door_shape=NARROW_DOOR), GARDEN)},
    breaks={FRONT: ((-3.0, 9.2), (-0.6, 9.2), (-0.1, 7.6), (0.9, 6.4), (1.7, 5.0), (2.4, 3.6), (3.0, 3.4)),
            BACK: ((-3.0, 9.2), (0.0, 9.2), (0.8, 8.0), (1.8, 6.0), (3.0, 4.2)),
            RIGHT: ((-4.0, 3.4), (-2.0, 3.8), (0.0, 4.6), (1.5, 4.0), (3.0, 4.2), (4.0, 4.2))},
    gables=(gable(LEFT),),
    roof=Roof((((-0.5, -4.5), (3.4, -4.5), (3.4, 4.5), (0.3, 4.5), (-0.2, 0.5)),)),
    floor_falls={2: (Box(0.2, 3.0, -4.0, 4.0),), 3: (Box(-0.4, 3.0, -4.0, 4.0),)},
    holes=(Hole(1, 0.9, 0.3, 0.45),),
    partition=(-0.4, 3.65),
    chimney=Chimney((-2.62, 0.3), (0.7, 0.9), 0.9),
    heaps=(heap(1.5, 0.0, GROUND_FLOOR_HEIGHT, (1.1, 1.8), 1.1), heap(2.25, 0.0, STOREY, (0.4, 0.6), 0.45),
           heap(-1.2, 2.4, GROUND_FLOOR_HEIGHT, (1.0, 0.8), 0.6), heap(0.0, -1.0, STOREY, (0.5, 0.8), 0.4),
           heap(-1.9, -2.4, 2 * STOREY, (0.5, 0.7), 0.3), heap(-1.0, 1.8, 3 * STOREY, (0.7, 0.6), 0.25),
           heap(-1.6, 0.6, STOREY, (0.7, 0.9), 0.45), heap(-2.0, 0.0, 2 * STOREY, (0.6, 0.8), 0.35),
           heap(-1.6, -1.8, GROUND_FLOOR_HEIGHT, (0.9, 1.0), 0.7)),
    fans=(front_fan(0.2, 2.8), back_fan(0.2, 2.8)),
    cracks=((FRONT, (3.0, 1.0), (1, 1), 2.4),),
    failed_lintels=(),
    render_share=0.32, paint=CREAM_GREEN_GREY, stones_lost=8, overgrowth=4)


# name -> (the ruin, its render colour, the name of its mirror image)
PIECES = {
    "CornerHouseRuinA": (CORNER_FALLEN, COLD_GREY, "CornerHouseRuinB"),
    "CornerHouseRuinC": (CORNER_SHELL, FADED_OCHRE, "CornerHouseRuinD"),
    "RowRuinMidA": (ROW_MID, FADED_ROSE, "RowRuinMidB"),
    "RowRuinLowA": (ROW_LOW, CHALK_WHITE, "RowRuinLowB"),
    "RowRuinWideA": (ROW_WIDE, FADED_OCHRE, "RowRuinWideB"),
    "RowRuinWideLowA": (ROW_WIDE_LOW, CHALK_CREAM, "RowRuinWideLowB"),
    "RowRuinNarrowA": (ROW_NARROW, FADED_ROSE, "RowRuinNarrowB"),
}
