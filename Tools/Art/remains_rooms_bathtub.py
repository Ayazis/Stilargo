"""A cast iron bath on claw feet, its enamel chipped and its belly rusted."""
import random

from kit.props import at, lathe, new_mesh, tube
from kit.swept_tube import bent_tube
from remains_rooms_moulding import disc, oval, ring_path, skin
from remains_rooms_parts import scraps
from remains_rooms_sheets import plain_sheet

# (height, width along Y, length along X) of the rings up the outside, over the rim and down the inside.
OUTSIDE = ((0.14, 0.44, 1.16), (0.17, 0.56, 1.34), (0.25, 0.67, 1.5), (0.4, 0.72, 1.6), (0.55, 0.74, 1.64),
           (0.575, 0.79, 1.69), (0.6, 0.795, 1.695))
RIM_AND_INSIDE = ((0.6, 0.795, 1.695), (0.615, 0.76, 1.66), (0.6, 0.71, 1.61), (0.55, 0.685, 1.58),
                  (0.38, 0.64, 1.49), (0.25, 0.56, 1.34), (0.2, 0.45, 1.16), (0.19, 0.2, 0.7))


def _rings(levels):
    return [oval(length, width, z, power=2.7, count=48) for z, width, length in levels]


def _feet(mesh, iron):
    for x in (-0.55, 0.55):
        for side in (-1.0, 1.0):
            path = [(x, side * 0.22, 0.2), (x * 1.06, side * 0.31, 0.15), (x * 1.09, side * 0.31, 0.07),
                    (x * 1.14, side * 0.34, 0.035)]
            bent_tube(mesh, path, 0.032, iron, bend_radius=0.05, sides=10)
            lathe(mesh, [(0.0, 0.0), (0.034, 0.0), (0.048, 0.022), (0.036, 0.05), (0.0, 0.055)], iron,
                  at(x * 1.14, side * 0.34, 0.0), 14)


def _taps(mesh, iron):
    for y in (-0.09, 0.09):
        bent_tube(mesh, [(-0.8, y, 0.6), (-0.8, y, 0.7), (-0.72, y, 0.72), (-0.69, y, 0.68)], 0.017, iron,
                  bend_radius=0.03, sides=10)
        tube(mesh, ring_path((-0.8, y, 0.735), (0.0, 0.0, 1.0), 0.032, 14), 0.007, iron, 8, closed=True)
        disc(mesh, (-0.8, y, 0.69), (0.0, 0.0, 1.0), 0.012, 0.045, iron, 10)


def bathtub_rusted():
    mesh = new_mesh()
    iron = plain_sheet("TubIron", (0.17, 0.11, 0.07), 0.25, metallic=0.45, dirt=(0.27, 0.13, 0.05), dirt_share=0.6,
                       chips=((0.36, 0.34, 0.28), 0.04))
    enamel = plain_sheet("TubEnamel", (0.58, 0.56, 0.48), 0.5, dirt=(0.24, 0.19, 0.11), dirt_share=0.5,
                         chips=((0.21, 0.11, 0.05), 0.07))
    skin(mesh, _rings(OUTSIDE), iron, caps=(True, False))
    skin(mesh, _rings(RIM_AND_INSIDE), enamel, caps=(False, True))
    _feet(mesh, iron)
    _taps(mesh, iron)
    silt = plain_sheet("TubSilt", (0.24, 0.19, 0.11), 0.1, texture_set="farm_soil")
    skin(mesh, _rings(((0.215, 0.44, 1.14), (0.232, 0.47, 1.19))), silt)
    rng = random.Random("bath")
    scraps(mesh, (0.0, rng.uniform(-0.6, -0.5)), (0.6, 0.1), "bath", count=10)
    return mesh
