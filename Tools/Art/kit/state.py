"""The build in progress, shared by the kit's modules: its layout, fidelity, random streams and flower boxes.

Both builds of a model (detailed and slim) must match part for part, so they must draw the same random numbers in the
same order. Each stream feeds one kind of choice, so a part one build makes and the other doesn't (edge breakup,
louvres) can't shift the draws of the parts built after it. begin() resets everything before a build.
"""
import random

from kit.fidelity import DETAILED

layout = None
fidelity = DETAILED
# General layout choices: stone sizes and materials, moss cushions, plants.
rng = random.Random()
# Wearing the stones, tipping the glass, settling the doorstep, sagging the roof.
wear_rng = random.Random()
# How each window is lived in: shutters, curtains, paint, damage.
look_rng = random.Random()
# The masonry's worn edges: only the detailed build splits them, which draws on it.
block_rng = random.Random()
# Soil and grit at the wall foot.
debris_rng = random.Random()
# Every roof tile's offset, twist and slip.
tile_rng = random.Random()
# Where plaster has fallen off: only the detailed build cuts the patches out, so they draw on their own stream.
plaster_rng = random.Random()
# Where a ruin's damage is (kit.damage_plan), apart from the other streams so that they don't shift.
ruin_rng = random.Random()
SEEDS = ((rng, 24), (wear_rng, 7), (look_rng, 5), (block_rng, 9), (debris_rng, 13), (tile_rng, 17), (plaster_rng, 19),
         (ruin_rng, 23))

window_boxes = []  # every FlowerBox, planted once the house mesh is built
chimney_tops = []  # (x, y, z) of every chimney pot's rim, for the town's smoke (kit.build.write_chimney_tops)
# Every ledge rain runs off down a facade (sills, balcony slabs, cornices, string courses) as a Ledge, for the streaks
# kit.plaster paints below them.
ledges = []
# Raised lettering to add to the detailed build as (text, position, facing, size): signs and house numbers.
lettering = []


def begin(build_layout, build_fidelity, seed_offset=0):
    """Starts a build: every stream back to its seed (plus the building's own offset, so two buildings differ) and no
    flower boxes yet, so a second build repeats the first one's draws."""
    global layout, fidelity
    layout = build_layout
    fidelity = build_fidelity
    for stream, seed in SEEDS:
        stream.seed(seed + seed_offset)
    window_boxes.clear()
    chimney_tops.clear()
    ledges.clear()
    lettering.clear()


class Ledge:
    """Where rain runs off a ledge onto a facade: its side, extent (s0, s1) along the wall and height."""

    def __init__(self, side_index, extent, h):
        self.side_index = side_index
        self.s0, self.s1 = extent
        self.h = h
