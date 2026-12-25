"""Things that were turned on a wheel or a lathe and broke: chimney pots, a fountain's bowl and a church bell."""
import math

import numpy as np
from mathutils import Matrix, Vector, noise

from kit.aged_scan import moss_on_top
from kit.remains_slots import register_scan_slot
from remains_debris_core import (Pile, block, earth, in_disc, moss, place, rng, rod, seeded, solid, stone, timber,
                                 tufts)
from remains_debris_heaps import crumbs, loose_brick
from remains_loot_painted import Finish, painter, unwrap, zoned_mesh
from remains_street_moves import merge

BELL = "BellFallen"
BELL_SLOT = register_scan_slot(BELL)


def turned_shell(mesh, outer, inner, angles, slot, matrix, steps=20, jag=0.0, flute=0.0, rise=0.0):
    """A sector of a hollow turned body. outer and inner are (radius, height) profiles of equal length; angles is
    (start, end) as radians or functions of the profile index; jag frays the cut faces, flute ribs the outside,
    rise makes the upper rim broken."""
    start, end = (a if callable(a) else (lambda _, a=a: a) for a in angles)
    count = len(outer)
    seed = rng.uniform(0.0, 50.0)
    rings = []
    for j in range(steps + 1):
        ring = []
        for k, (profile, is_outer) in enumerate([(p, True) for p in outer] + [(p, False) for p in reversed(inner)]):
            index = k if is_outer else 2 * count - 1 - k
            a0 = start(index) + jag * noise.noise(Vector((index * 0.9, seed, 0.0)))
            a1 = end(index) + jag * noise.noise(Vector((index * 0.9, seed + 9.0, 0.0)))
            angle = a0 + (a1 - a0) * j / steps
            radius, height = profile
            if is_outer:
                radius *= 1.0 + flute * abs(math.sin(angle * 9.0))
            height += rise * noise.noise(Vector((angle * 3.0, seed, 1.0))) * (index / (count - 1)) ** 2
            ring.append(Vector((radius * math.cos(angle), radius * math.sin(angle), height)))
        rings.append(ring)
    n = 2 * count
    points = [p for ring in rings for p in ring]
    faces = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k)
             for j in range(steps) for k in range(n)]
    for j in (0, steps):
        faces += [(j * n + k, j * n + k + 1, j * n + n - 2 - k, j * n + n - 1 - k) for k in range(count - 1)]
    return solid(mesh, points, faces, slot, matrix)


POT_OUTER = ((0.15, 0.0), (0.155, 0.045), (0.128, 0.075), (0.105, 0.39), (0.125, 0.42), (0.122, 0.47))
POT_INNER = ((0.13, 0.0), (0.135, 0.045), (0.108, 0.075), (0.086, 0.39), (0.1, 0.42), (0.098, 0.47))


def pot(mesh, matrix, share=1.0, rise=0.0, start=0.0):
    turned_shell(mesh, POT_OUTER, POT_INNER, (start, start + math.tau * share - 0.001), "Terracotta", matrix,
                 steps=max(3, int(18 * share)), jag=0.22 if share < 1.0 else 0.0, rise=rise)


def pot_shard(mesh, matrix):
    """A curved piece of a pot's wall."""
    low = rng.randint(0, 3)
    outer, inner = POT_OUTER[low:low + 3], POT_INNER[low:low + 3]
    middle = (outer[1][1] + inner[1][1]) / 2
    turned_shell(mesh, outer, inner, (-0.45, rng.uniform(0.2, 0.7)), "Terracotta",
                 matrix @ place(turn=(0, -90, 0)) @ Matrix.Translation((-0.11, 0.0, -middle)), steps=4, jag=0.3)


@seeded
def chimney_pots_broken(mesh):
    """The crown of a stack with one pot still bedded on it, another whole on its side, the rest in pieces."""
    earth(mesh, (0.0, 0.0), (0.66, 0.5), 0.06, grit="Stone")
    crown = place((-0.25, 0.12, 0.11), (11, -13, 17))
    block(mesh, (0.56, 0.46, 0.09), crown, "Stone", chip=0.03)
    block(mesh, (0.48, 0.38, 0.09), crown @ place((0.0, 0.0, -0.08)), "OldBrick", chip=0.02)
    pot(mesh, crown @ place((-0.09, 0.0, 0.05)))
    turned_shell(mesh, POT_OUTER[:3], POT_INNER[:3], (0.0, math.tau - 0.001), "Terracotta",
                 crown @ place((0.17, 0.02, 0.05)), steps=14, rise=0.09)
    pot(mesh, place((0.24, -0.22, 0.135), (0, 94, -24)), share=0.86, start=math.pi * 0.62)
    pot(mesh, place((0.34, 0.27, -0.02), (7, 6, 40)), share=0.999, rise=0.3)
    ground = Pile()
    for _ in range(16):
        x, y = in_disc((0.6, 0.48))
        pot_shard(mesh, ground.rest(x, y, rng.uniform(0, 360), (0.13, 0.1, 0.04), jitter=15.0))
    for _ in range(12):
        loose_brick(mesh, ground, *in_disc((0.55, 0.45), (-0.1, 0.06)))
    crumbs(mesh, ground, (0.7, 0.55), 40, ("Mortar", "OldBrick", "Terracotta"), (0.02, 0.05))
    moss(mesh, [(-0.42, 0.16, 0.08), (-0.1, 0.2, 0.06), (0.36, 0.28, 0.07), (0.1, -0.3, 0.07)])
    tufts(mesh, 12, (0.6, 0.47))


BOWL_OUTER = ((0.1, 0.0), (0.34, 0.05), (0.57, 0.14), (0.71, 0.25), (0.76, 0.31), (0.8, 0.33), (0.8, 0.4))
BOWL_INNER = ((0.02, 0.09), (0.3, 0.13), (0.5, 0.2), (0.63, 0.29), (0.67, 0.34), (0.69, 0.39), (0.71, 0.405))


def bowl_piece(mesh, matrix, degrees):
    a0, a1 = (math.radians(d) for d in degrees)
    turned_shell(mesh, BOWL_OUTER, BOWL_INNER, (a0, a1), "Stone", matrix, steps=max(5, int((a1 - a0) * 9)), jag=0.19,
                 flute=0.035)


@seeded
def fountain_bowl_broken(mesh):
    earth(mesh, (0.0, 0.0), (1.05, 0.85), 0.06, grit="Stone")
    bowl_piece(mesh, place((-0.18, 0.1, 0.035), (8, -11, 0)), (18, 232))
    bowl_piece(mesh, place((0.14, -0.14, 0.1), (-30, 33, 10)), (240, 312))
    bowl_piece(mesh, place((0.72, 0.56, 0.5), (182, 14, 25)) @ Matrix.Translation((-0.5, 0.0, 0.05)), (-42, 32))
    foot = place((0.82, -0.36, 0.0), (3, -4, 10))
    block(mesh, (0.46, 0.46, 0.14), foot @ place((0.0, 0.0, 0.05)), "Stone", chip=0.035)
    turned_shell(mesh, ((0.2, 0.0), (0.16, 0.08), (0.11, 0.14), (0.15, 0.3), (0.13, 0.42)),
                 ((0.01, 0.0), (0.01, 0.08), (0.01, 0.14), (0.01, 0.3), (0.01, 0.42)), (0.0, math.tau - 0.001),
                 "Stone", foot @ place((0.0, 0.0, 0.11)), steps=14, rise=0.14)
    ground = Pile()
    for _ in range(26):
        x, y = in_disc((1.05, 0.85))
        side = rng.uniform(0.04, 0.17)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, ground.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    moss(mesh, [(-0.2, 0.12, 0.15), (-0.4, 0.3, 0.1), (0.0, 0.3, 0.09), (-0.75, 0.1, 0.11), (0.2, -0.55, 0.09),
                (0.62, 0.55, 0.1), (0.82, -0.36, 0.08)])
    tufts(mesh, 22, (1.02, 0.83))


BELL_OUTER = ((0.415, 0.0), (0.432, 0.035), (0.405, 0.07), (0.392, 0.082), (0.398, 0.098), (0.375, 0.112),
              (0.3, 0.2), (0.262, 0.32), (0.24, 0.45), (0.233, 0.55), (0.246, 0.562), (0.246, 0.578), (0.228, 0.59),
              (0.22, 0.65), (0.185, 0.71), (0.11, 0.738), (0.012, 0.745))
BELL_INNER = ((0.374, 0.0), (0.362, 0.035), (0.342, 0.07), (0.33, 0.082), (0.318, 0.098), (0.3, 0.112),
              (0.252, 0.2), (0.217, 0.32), (0.196, 0.45), (0.188, 0.55), (0.188, 0.562), (0.186, 0.578),
              (0.184, 0.59), (0.176, 0.65), (0.15, 0.688), (0.09, 0.705), (0.008, 0.71))


def bell_body(matrix):
    """The bell alone, unwrapped for its own sheet, with a crack running up from its lip."""
    bell = zoned_mesh()
    split = math.radians(-78)

    def gap(index):
        return 0.11 * max(0.0, 1.0 - index / 9.0) ** 0.8 + 0.0015

    def wander(index):
        return 0.14 * noise.noise(Vector((index * 0.55, 4.0, 0.0)))

    turned_shell(bell, BELL_OUTER, BELL_INNER, (lambda k: split + wander(k) + gap(k),
                 lambda k: split + wander(k) + math.tau - gap(k)), BELL_SLOT, None, steps=48)
    for turn in range(4):
        angle = math.pi / 4 + turn * math.pi / 2
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        loop = [out * 0.14 + Vector((0, 0, 0.71)), out * 0.155 + Vector((0, 0, 0.815)),
                out * 0.085 + Vector((0, 0, 0.862)), out * 0.02 + Vector((0, 0, 0.83))]
        rod(bell, loop, 0.026, BELL_SLOT, sides=8)
    rod(bell, [(0, 0, 0.72), (0, 0, 0.88)], 0.045, BELL_SLOT, sides=10)
    rod(bell, [(0.02, 0, 0.66), (0.09, -0.02, 0.2), (0.11, -0.03, 0.06)], lambda s: 0.022 + 0.03 * (s > 0.7),
        BELL_SLOT, sides=8)
    unwrap(bell)
    bell.bm.transform(matrix)
    return bell


def bell_fallen():
    """A cracked bell on its side, sunk into the soil by its own weight, its wooden headstock broken beside it."""
    rng.seed(BELL)
    mesh = zoned_mesh()
    matrix = place((0.05, 0.04, 0.25), (0, 0, -34)) @ place(turn=(0, 108, 0)) @ Matrix.Translation((0.0, 0.0, -0.36))
    merge(mesh, bell_body(matrix))
    earth(mesh, (0.02, 0.0), (0.82, 0.62), 0.11, grit="Stone")
    timber(mesh, (-0.85, -0.36, 0.1), (-0.12, -0.55, 0.08), (0.17, 0.2), "GreyWoodDark", (0.03, 0.15), roll=20)
    timber(mesh, (-0.7, 0.55, 0.05), (-0.1, 0.62, 0.09), (0.15, 0.13), "GreyWoodDark", (0.16, 0.04))
    for x, y in ((-0.6, -0.42), (-0.32, -0.5)):
        rod(mesh, [(x, y, 0.14), (x + 0.02, y + 0.02, 0.3)], 0.024, "GreyWoodDark")
    ground = Pile()
    for _ in range(26):
        x, y = in_disc((0.85, 0.66), (0.05, 0.0), bias=0.3)
        side = rng.uniform(0.04, 0.15)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, ground.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    moss(mesh, [(0.4, -0.3, 0.12), (0.45, 0.25, 0.09), (-0.3, -0.45, 0.08), (-0.5, 0.2, 0.1), (0.05, 0.42, 0.11)])
    tufts(mesh, 24, (0.78, 0.6))
    return mesh


def _bronze(sheet, damage):
    """A century of weather on bell metal: near black, verdigris where water runs and stands."""
    streak = sheet.noise(0.09, 31, stretch=(1.0, 1.0, 0.16))
    patch = sheet.noise(0.28, 7)
    verdigris = np.clip((patch * 0.6 + streak * 0.4 - 0.46) * 5.0, 0.0, 1.0)
    sheet.paint(verdigris * 0.85, (0.23, 0.36, 0.29), smooth=0.18, metal=0.15)
    sheet.paint(np.clip((streak - 0.56) * 4.0, 0.0, 1.0) * 0.5, (0.35, 0.47, 0.38), smooth=0.15, metal=0.1)
    sheet.paint(sheet.near_edges(0.014) * 0.55 * np.clip(sheet.noise(0.07, 12) * 2.0 - 0.6, 0.0, 1.0),
                (0.34, 0.27, 0.15), smooth=0.45, metal=0.8)
    sheet.paint(np.clip((0.14 - sheet.position[:, 2]) / 0.12, 0.0, 1.0) * 0.8, (0.17, 0.14, 0.1), smooth=0.1, metal=0.0)
    sheet.mottle(0.05, 9, 0.16)
    moss_on_top(sheet, damage * 0.6)


BELL_SHEET = {BELL_SLOT: (BELL, painter(BELL_SLOT, (Finish((0.11, 0.13, 0.11), smooth=0.34, metal=0.6),), _bronze))}
