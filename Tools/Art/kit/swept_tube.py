"""Bent tubes, sagging cables and barbed wire on kit.props.tube (round bar swept along a path, UVs in metres)."""
import math
import random

from mathutils import Vector

from kit.props import fillet, tube

BARB_LENGTH = 0.022
BARB_TURNS = 2


def bent_tube(mesh, points, radius, material, bend_radius=0.08, sides=10):
    """A tube or bar through `points` with its corners bent to `bend_radius`; ends are capped flat."""
    tube(mesh, fillet(points, bend_radius), radius, material, sides)


def sagging(start, end, sag, steps=16):
    """Path points of a cable hung from `start` to `end`, dropping `sag` metres below the chord at its middle."""
    start, end = Vector(start), Vector(end)
    return [start.lerp(end, i / steps) - Vector((0.0, 0.0, sag * 4.0 * (i / steps) * (1.0 - i / steps)))
            for i in range(steps + 1)]


def barbed_wire(mesh, points, seed, material="RustedMetal", spacing=0.12, radius=0.0022):
    """A wire through `points` with a two-pronged barb every `spacing` metres; about 90 triangles per barb."""
    rng = random.Random(f"wire {seed}")
    path = [Vector(p) for p in points]
    tube(mesh, path, radius, material, sides=4)
    walked = spacing / 2
    for a, b in zip(path, path[1:]):
        length = (b - a).length
        while walked < length:
            _barb(mesh, a.lerp(b, walked / length), (b - a) / length, rng, material, radius)
            walked += spacing
        walked -= length


def _barb(mesh, centre, along, rng, material, radius):
    side = along.orthogonal().normalized()
    other = along.cross(side)
    turn = rng.uniform(0.0, math.tau)
    wrap = [centre + along * (radius * 3 * (i / (BARB_TURNS * 6) - 0.5))
            + (side * math.cos(turn + i * math.tau / 6) + other * math.sin(turn + i * math.tau / 6)) * radius * 1.8
            for i in range(BARB_TURNS * 6 + 1)]
    tube(mesh, wrap, radius * 0.7, material, sides=3)
    for angle in (turn, turn + math.pi * rng.uniform(0.8, 1.2)):
        out = side * math.cos(angle) + other * math.sin(angle)
        tube(mesh, [centre, centre + out * BARB_LENGTH], lambda share: radius * (0.9 - 0.7 * share), material, sides=3)
