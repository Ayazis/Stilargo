"""Renders the bramble-card atlas a ruin's brambles are dressed with (Tools/Art/kit/weeds.py, slot WeedBramble).

Bramble (Rubus fruticosus), modelled with the ivy atlas's leaves and stems (make_ivy_cards.py): arching purple-red
canes, prickled, with leaves of three to five toothed leaflets, and the red and black fruit of late summer. The atlas
is 2 x 2 cells, each one piece the weeds cut out by its outline:
    (0, 0) and (1, 0): an arching cane with its leaves, rooted at the bottom of the cell;
    (0, 1): a cane with fruit; (1, 1): a cane dying back, its leaves reddened and dead.
Writes Assets/_Project/Art/Textures/bramble_cards/bramble_cards_{albedo,normal,mask}.png. Run headless from the repo
root:
    blender --background --factory-startup --python Tools/Art/make_bramble_cards.py
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402
import make_ivy_cards as ivy  # noqa: E402

NAME = "bramble_cards"
BRAMBLE_SMOOTHNESS = 0.35
# Bramble leaflets: matt mid-green above, some reddened in autumn (linear albedo); the canes purple-red.
GREENS = ((0.035, 0.06, 0.022), (0.042, 0.07, 0.026), (0.05, 0.078, 0.03))
REDDENED = (0.09, 0.035, 0.03)
DEAD = (0.1, 0.075, 0.05)
CANE_COLOUR = (0.08, 0.028, 0.035)
UNRIPE = (0.25, 0.04, 0.03)
# A leaflet: ovate and pointed, finely toothed (every other point of its outline a little in).
TOOTH_DEPTH = 0.07
LEAFLET = tuple((angle, (0.25 + 0.75 * ((1.0 + math.cos(math.radians(angle))) / 2) ** 1.3) * (1.0 - TOOTH_DEPTH * (k % 2)))
                for k, angle in enumerate(range(0, 181, 12)))
LEAFLET_VEINS = (0, 35, -35, 70, -70)
CANE = (0.8, 0.7)  # length (cell units) and how far it arches over
CANE_WIDTH = 0.022
PRICKLES_PER_CANE = 18
PRICKLE = (0.014, 0.01)  # length and width at its foot
LEAVES_PER_CANE = 6
LEAFLET_LENGTH = (0.075, 0.11)
FRUIT_CLUSTERS = 3
RIPE_SHARE = 0.6

rng = random.Random(41)


def cane(origin, count, dying):
    """An arching cane rooted at the bottom of the cell, prickled, with compound leaves alternating along it."""
    ox, oy = origin
    length, arch = CANE
    ivy.rng.seed(rng.random())
    stem = ivy.stem_curve((ox + 0.45 + 0.1 * rng.random(), oy + 0.04), length, rng.choice((-1, 1)) * arch)
    ivy.ribbon(MATERIAL, stem, CANE_WIDTH, CANE_COLOUR)
    for _ in range(PRICKLES_PER_CANE):
        prickle(stem, rng.random())
    for k in range(count):
        t = 0.15 + 0.8 * k / count
        a, b = point_on(stem, t)
        along = (b - a).normalized()
        sign = 1 if k % 2 else -1
        out = rotate(along, math.radians(rng.uniform(45, 70)) * sign)
        compound_leaf(a + out * 0.04, out, (1.1 - 0.4 * t, pick_colour(dying)))
    return stem


def compound_leaf(base, heading, look):
    """Three or five leaflets on a short stalk: the end one longest, the side ones in pairs."""
    scale, colour = look
    stalk_end = base + heading * 0.05 * scale
    ivy.ribbon(MATERIAL, [base, stalk_end], ivy.PETIOLE_WIDTH, CANE_COLOUR)
    pairs = 2 if rng.random() < 0.5 else 1
    length = rng.uniform(*LEAFLET_LENGTH) * scale
    ivy.leaf(MATERIAL, (stalk_end.x, stalk_end.y), (heading.x, heading.y), length * 1.15, LEAFLET, colour)
    for pair in range(pairs):
        for sign in (1, -1):
            spread = math.radians(55 + 35 * pair) * sign
            direction = rotate(heading, spread)
            ivy.leaf(MATERIAL, (stalk_end.x, stalk_end.y), (direction.x, direction.y), length * (0.9 - 0.15 * pair),
                     LEAFLET, colour)


def prickle(stem, t):
    a, b = point_on(stem, t)
    along = (b - a).normalized()
    side = rotate(along, math.radians(90) * rng.choice((1, -1)))
    foot = a + side * CANE_WIDTH * 0.4
    length, width = PRICKLE
    tip = foot + (side * 0.8 - along * 0.4).normalized() * length
    corners = [foot - along * width / 2, foot + along * width / 2, tip]
    ivy.add_object("Prickle", [Vector((c.x, c.y, 0.015)) for c in corners], [(0, 1, 2)], MATERIAL, CANE_COLOUR)


def fruit(stem):
    """Clusters of brambles near the cane's end: red unripe and black ripe drupes."""
    for _ in range(FRUIT_CLUSTERS):
        a, _ = point_on(stem, rng.uniform(0.55, 0.95))
        for _ in range(4):
            centre = (a.x + rng.uniform(-0.03, 0.03), a.y + rng.uniform(-0.03, 0.03))
            drupe(centre, ivy.BERRY_COLOUR if rng.random() < RIPE_SHARE else UNRIPE)


def drupe(centre, colour):
    """One bramble fruit: a squashed dome, like the ivy's berries but a little bigger."""
    x, y = centre
    radius = rng.uniform(0.014, 0.02)
    ring = [Vector((x + math.cos(a) * radius, y + math.sin(a) * radius, 0.12))
            for a in (2 * math.pi * k / 8 for k in range(8))]
    top = Vector((x, y, 0.12 + radius))
    ivy.add_object("Drupe", [top, *ring], [(0, 1 + k, 1 + (k + 1) % 8) for k in range(8)], MATERIAL, colour)


def point_on(stem, t):
    index = min(len(stem) - 2, int(t * (len(stem) - 1)))
    return stem[index], stem[index + 1]


def rotate(vector, angle):
    return Vector((vector.x * math.cos(angle) - vector.y * math.sin(angle),
                   vector.x * math.sin(angle) + vector.y * math.cos(angle), 0.0))


def pick_colour(dying):
    if rng.random() < dying:
        return rng.choice((REDDENED, DEAD))
    return rng.choice(GREENS)


def main():
    global MATERIAL
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ivy.setup_scene()
    ivy.VEIN_ANGLES[LEAFLET] = LEAFLET_VEINS
    MATERIAL = ivy.emission_material("Bramble")
    cane((0, 0), LEAVES_PER_CANE, dying=0.05)
    cane((1, 0), LEAVES_PER_CANE + 1, dying=0.1)
    fruit(cane((0, 1), LEAVES_PER_CANE - 1, dying=0.1))
    cane((1, 1), LEAVES_PER_CANE, dying=0.85)

    output = atlas.output_folder(NAME)
    output.mkdir(parents=True, exist_ok=True)
    temp = atlas.scratch_folder(NAME)
    ivy.set_normal_pass(False)
    atlas.render(temp / "albedo.exr")
    ivy.set_normal_pass(True)
    atlas.render(temp / "normal.exr")
    albedo = atlas.read_exr(temp / "albedo.exr")
    atlas.save_albedo(albedo, output / f"{NAME}_albedo.png", ivy.DILATE_STEPS)
    atlas.save_normal(atlas.read_exr(temp / "normal.exr"), output / f"{NAME}_normal.png")
    atlas.save_mask(np.ones_like(albedo[..., 3]), BRAMBLE_SMOOTHNESS, output / f"{NAME}_mask.png")
    print(f"Bramble cards written to {output}")


MATERIAL = None

if __name__ == "__main__":
    main()
