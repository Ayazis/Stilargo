"""Cloth, rugs, bedding and the small fittings of a house: what rots, sags and curls."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit.props import at, box, lathe, new_mesh, plank, rod, sheet, tube
from kit.swept_tube import bent_tube
from remains_rooms_moulding import disc, ring_path, skin
from remains_rooms_parts import scraps, shards, spring
from remains_rooms_sheets import SIZE, blend, levelled, plain_sheet, save_sheet, slot_for, texture, tiling_noise

import numpy as np

RUSTY = "RustedMetal"


# ---------------------------------------------------------------- rug

def _rug_pattern():
    """A once rich knotted rug: border bands and a medallion, faded almost into the weave."""
    slot = slot_for("RugRotten")
    weave = levelled(texture("hessian_230"), 1.0, 1.0)
    row, column = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    edge = np.minimum(np.minimum(column, 1.0 - column) * 2.0, np.minimum(row, 1.0 - row) * 1.4)
    rug = np.zeros((SIZE, SIZE, 3), dtype=np.float32) + np.array((0.30, 0.15, 0.11), dtype=np.float32)
    for low, high, colour in ((0.04, 0.075, (0.42, 0.34, 0.22)), (0.09, 0.19, (0.13, 0.15, 0.17)),
                              (0.205, 0.225, (0.42, 0.34, 0.22))):
        rug = blend(rug, ((edge > low) & (edge < high)).astype(np.float32), colour)
    motif = (np.sin(column * math.tau * 22) * np.sin(row * math.tau * 16) > 0.35) & (edge > 0.105) & (edge < 0.175)
    rug = blend(rug, motif.astype(np.float32), (0.36, 0.22, 0.14))
    reach = np.abs(column - 0.5) * 3.4 + np.abs(row - 0.5) * 3.4
    for size, colour in ((0.95, (0.15, 0.17, 0.19)), (0.72, (0.42, 0.34, 0.22)), (0.55, (0.30, 0.15, 0.11)),
                         (0.28, (0.13, 0.15, 0.17))):
        rug = blend(rug, (reach + 0.07 * np.sin(column * 70) * np.sin(row * 70) < size).astype(np.float32), colour)
    rug *= np.clip(weave, 0.6, 1.4)
    worn = np.clip((tiling_noise(4, 31) + 0.5 * tiling_noise(30, 32) - 0.62) * 2.2, 0.0, 1.0)
    rug = blend(rug, worn * 0.8, (0.30, 0.26, 0.19))
    mould = np.clip((tiling_noise(8, 33) + 0.4 * tiling_noise(60, 34) - 0.82) * 6.0, 0.0, 1.0)
    rug = blend(rug, mould * 0.85, (0.09, 0.09, 0.06))
    save_sheet(slot, rug * 0.95, 0.04, normal_from="hessian_230")
    return slot


RUG = (2.0, 1.4)
CURL_FROM, CURL_RADIUS = 0.62, 0.11


def _rug_point(u, v):
    x, y = (u - 0.5) * RUG[0], (v - 0.5) * RUG[1]
    ripple = noise.noise(Vector((x * 3.0, y * 3.0, 4.0))) * 0.022
    fold = max(0.0, 1.0 - abs((x + y * 0.7 + 0.35) / 0.11)) * 0.045
    z = 0.02 + ripple + fold
    # One corner has curled back over itself.
    across = Vector((0.6, -0.8, 0.0))
    past = x * across.x + y * across.y - CURL_FROM
    if past <= 0.0:
        return Vector((x, y, z))
    angle = past / CURL_RADIUS
    back = CURL_RADIUS * math.sin(min(angle, math.pi)) - max(0.0, angle - math.pi) * CURL_RADIUS
    lift = CURL_RADIUS * (1.0 - math.cos(min(angle, math.pi)))
    return Vector((x, y, z + lift)) - across * (past - back)


def _rug_keeps(u, v):
    x, y = (u - 0.5) * RUG[0], (v - 0.5) * RUG[1]
    if min(u, 1.0 - u, v, 1.0 - v) < 0.035 * max(0.0, noise.noise(Vector((x * 11.0, y * 11.0, 2.0))) * 2.4):
        return False
    return noise.noise(Vector((x * 3.1, y * 3.1, 9.0))) + 0.3 * noise.noise(Vector((x * 14.0, y * 14.0, 1.0))) < 0.56


def rug_rotten():
    mesh = new_mesh()
    sheet(mesh, (76, 54), _rug_point, _rug_keeps, 0.012, _rug_pattern(), (1.0, 1.0), stray=0.2)
    scraps(mesh, (-0.75, -0.55), (0.22, 0.12), "rug", count=10)
    return mesh


# ---------------------------------------------------------------- curtain

def _curtain_point(u, v):
    """The cloth as it dropped: folds gathered along the rail, spreading and slumping towards the front."""
    drift = noise.noise(Vector((u * 3.0, v * 2.0, 0.0)))
    x = (u - 0.5) * (1.45 + 0.25 * v) + 0.09 * noise.noise(Vector((v * 3.0, u * 2.0, 5.0)))
    y = -v * 0.85 - 0.05 * drift * v
    folds = abs(math.sin(u * math.pi * 8.0 + 2.6 * drift)) * 0.11 * (1.0 - 0.7 * v)
    heap = max(0.0, noise.noise(Vector((x * 3.5, y * 3.5, 3.0)))) * 0.14 * math.sin(v * math.pi)
    return Vector((x, y, 0.012 + folds + heap))


def _curtain_keeps(u, v):
    ragged = 0.16 * max(0.0, noise.noise(Vector((u * 9.0, 0.0, 6.0))) * 2.0)
    if v > 1.0 - ragged:
        return False
    return noise.noise(Vector((u * 7.0, v * 5.0, 8.0))) < 0.5


def curtain_fallen():
    mesh = new_mesh()
    cloth = plain_sheet("CurtainCloth", (0.27, 0.13, 0.09), 0.06, texture_set="hessian_230",
                        dirt=(0.13, 0.12, 0.08), dirt_share=0.6)
    sheet(mesh, (110, 46), _curtain_point, _curtain_keeps, 0.006, cloth, (1.6, 0.95), stray=0.2)
    rail = [(-0.9, 0.04, 0.02), (-0.1, 0.06, 0.05), (0.55, 0.1, 0.09), (0.9, 0.24, 0.02)]
    bent_tube(mesh, rail, 0.014, RUSTY, bend_radius=0.2, sides=8)
    for end in (rail[0], rail[-1]):
        disc(mesh, Vector(end), (1.0, 0.1, 0.0) if end[0] > 0 else (-1.0, 0.0, 0.0), 0.03, 0.045, RUSTY, 12)
    for x, y, lean in ((-0.66, 0.047, 0.2), (-0.45, 0.052, -0.1), (-0.12, 0.06, 0.3), (0.2, 0.078, 0.0),
                       (1.02, 0.02, 1.4)):
        tube(mesh, ring_path((x, y, 0.035), (1.0, lean, 0.0), 0.03, 14), 0.0045, RUSTY, 6, closed=True)
    return mesh


# ---------------------------------------------------------------- mattress

MATTRESS = (1.9, 0.92)


def _ticking():
    slot = slot_for("Ticking")
    weave = levelled(texture("hessian_230"), 1.0, 1.0)
    column = np.mgrid[0:SIZE, 0:SIZE][1].astype(np.float32) / SIZE
    cloth = np.zeros((SIZE, SIZE, 3), dtype=np.float32) + np.array((0.44, 0.39, 0.29), dtype=np.float32)
    stripes = (np.sin(column * math.tau * 14) > 0.6).astype(np.float32)
    cloth = blend(cloth, stripes * 0.75, (0.20, 0.24, 0.27)) * np.clip(weave, 0.7, 1.3)
    stain = np.clip((tiling_noise(3, 51) + 0.45 * tiling_noise(17, 52) - 0.72) * 3.0, 0.0, 1.0)
    cloth = blend(cloth, stain * 0.75, (0.22, 0.14, 0.07))
    mould = np.clip((tiling_noise(9, 53) + 0.5 * tiling_noise(70, 54) - 1.0) * 6.0, 0.0, 1.0)
    cloth = blend(cloth, mould * 0.8, (0.09, 0.10, 0.07))
    save_sheet(slot, cloth, 0.05, normal_from="hessian_230")
    return slot


def _mattress_point(u, v):
    x, y = (u - 0.5) * MATTRESS[0], (v - 0.5) * MATTRESS[1]
    rim = min(min(u, 1.0 - u) * MATTRESS[0], min(v, 1.0 - v) * MATTRESS[1])
    rounded = math.sqrt(max(0.0, 1.0 - (1.0 - min(1.0, rim / 0.07)) ** 2))
    tuft = math.hypot((x + 0.16) % 0.32 - 0.16, (y + 0.15) % 0.3 - 0.15)
    dimple = max(0.0, 1.0 - tuft / 0.09) * 0.035
    sag = math.exp(-((x + 0.2) ** 2 / 0.16 + y ** 2 / 0.09)) * 0.07
    lift = max(0.0, x - 0.55) ** 2 * 0.55
    z = 0.085 + 0.095 * rounded - dimple - sag + lift + 0.02 * noise.noise(Vector((x * 4.0, y * 4.0, 0.0)))
    return Vector((x, y, z))


def _underside_follows(u, v):
    point = _mattress_point(u, v)
    point.z = max(0.0, point.x - 0.55) ** 2 * 0.55 + 0.004
    return point


def mattress_rotten():
    mesh = new_mesh()
    cloth = _ticking()
    torn = lambda u, v: math.hypot((u - 0.66) * 1.9, v - 0.42) > 0.14 + 0.07 * noise.noise(Vector((u * 30, v * 30, 0)))
    sheet(mesh, (76, 40), _mattress_point, torn, 0.008, cloth, MATTRESS, stray=0.3)
    sheet(mesh, (38, 20), _underside_follows, lambda u, v: True, 0.004, cloth, MATTRESS)
    _mattress_walls(mesh, cloth)
    rng = random.Random("mattress")
    for x, y in ((0.27, -0.1), (0.36, -0.03), (0.3, 0.02), (0.22, -0.02), (0.38, -0.12)):
        spring(mesh, Vector((x, y, 0.04)), rng, radius=0.04, height=rng.uniform(0.11, 0.19))
    sheet(mesh, (8, 8), lambda u, v: Vector((0.18 + u * 0.26, -0.18 + v * 0.24, 0.07 + 0.03
                                             * noise.noise(Vector((u * 5, v * 5, 1))))),
          lambda u, v: True, 0.02, "Burlap", (0.3, 0.3))
    return mesh


def _mattress_walls(mesh, cloth):
    """The sides, with the piped edge that says mattress."""
    steps = 24
    edge = [(k / steps, 0.0) for k in range(steps)] + [(1.0, k / steps) for k in range(steps)]
    edge += [(1.0 - k / steps, 1.0) for k in range(steps)] + [(0.0, 1.0 - k / steps) for k in range(steps)]
    top = [_mattress_point(u, v) - Vector((0.0, 0.0, 0.006)) for u, v in edge]
    bottom = [_underside_follows(u, v) for u, v in edge]
    skin(mesh, [bottom, top], cloth, caps=(False, False))
    tube(mesh, top, 0.011, cloth, 6, closed=True)


# ---------------------------------------------------------------- hooks, stand, shelf of bottles

HOOK_HEIGHT = 1.6


def _hook(mesh, x, sag):
    top = Vector((x, -0.028, HOOK_HEIGHT + 0.015))
    for drop, reach in ((0.0, 0.09), (-0.065, 0.055)):
        start = top + Vector((0.0, 0.0, drop))
        bent_tube(mesh, [start, start + Vector((sag * 0.4, -reach * 0.6, -0.04)),
                         start + Vector((sag * 0.7, -reach, -0.025)), start + Vector((sag, -reach - 0.012, 0.02))],
                  0.0075, RUSTY, bend_radius=0.025, sides=8)
    box(mesh, (0.028, 0.008, 0.13), RUSTY, at(x, -0.028, HOOK_HEIGHT - 0.02))


def coat_hooks():
    mesh = new_mesh()
    rng = random.Random("coat hooks")
    wood = plain_sheet("HookBoard", (0.21, 0.14, 0.08), 0.14, texture_set="grey_boards",
                       chips=((0.30, 0.24, 0.16), 0.02))
    plank(mesh, (0.82, 0.13, 0.024), wood, at(0.0, -0.012, HOOK_HEIGHT, rx=90.0, ry=1.2), rng, chamfer=0.008)
    for x, sag in ((-0.3, 0.0), (-0.1, 0.0), (0.1, 0.035)):
        _hook(mesh, x, sag)
    disc(mesh, Vector((0.3, -0.024, HOOK_HEIGHT)), (0.0, -1.0, 0.0), 0.012, 0.004, RUSTY, 10)
    _scarf(mesh, -0.3)
    return mesh


def _scarf(mesh, x):
    """A rotten scarf still hanging from one peg."""
    cloth = plain_sheet("ScarfCloth", (0.20, 0.22, 0.17), 0.05, texture_set="hessian_230", dirt_share=0.5)

    def point(u, v):
        width = 0.11 + 0.08 * v
        fold = 0.022 * math.sin(u * math.pi * 4.0 + v * 2.0)
        return Vector((x + (u - 0.5) * width + 0.02 * v, -0.12 + 0.03 * v + fold, HOOK_HEIGHT - v * 0.66))

    sheet(mesh, (14, 30), point, lambda u, v: v < 0.86 + 0.14 * noise.noise(Vector((u * 9, 0, 0)))
          and noise.noise(Vector((u * 5, v * 9, 3))) < 0.55, 0.008, cloth, (0.18, 0.66))


def _closed_umbrella(mesh, foot, lean, cloth):
    """A furled umbrella: a fluted spindle of cloth, ferrule below, crook handle above."""
    place = Matrix.Translation(foot) @ Matrix.Rotation(lean[0], 4, "X") @ Matrix.Rotation(lean[1], 4, "Y")
    rings = []
    for z, radius in ((0.1, 0.008), (0.2, 0.028), (0.4, 0.045), (0.6, 0.038), (0.68, 0.014)):
        rings.append([Vector((math.cos(a) * r, math.sin(a) * r, z)) for k in range(32)
                      for a, r in [(math.tau * k / 32, radius * (1.0 + 0.3 * math.cos(math.tau * k / 4)))]])
    skin(mesh, rings, cloth, place)
    bent_tube(mesh, [place @ Vector(p) for p in ((0, 0, 0.0), (0, 0, 0.82), (0.02, 0, 0.87), (0.07, 0, 0.87),
                                                 (0.09, 0, 0.81))], 0.011, plain_sheet("UmbrellaHandle", (0.16, 0.10, 0.055), 0.35), bend_radius=0.035, sides=8)


def umbrella_stand():
    mesh = new_mesh()
    iron = plain_sheet("StandIron", (0.12, 0.10, 0.08), 0.3, metallic=0.5, dirt=(0.24, 0.12, 0.05),
                       dirt_share=0.7)
    lathe(mesh, [(0.0, 0.0), (0.15, 0.0), (0.15, 0.025), (0.118, 0.06), (0.108, 0.3), (0.118, 0.47),
                 (0.138, 0.49), (0.134, 0.515), (0.112, 0.51), (0.1, 0.47), (0.092, 0.3), (0.1, 0.07),
                 (0.0, 0.065)], iron, sides=40)
    for z in (0.11, 0.43):
        tube(mesh, ring_path((0.0, 0.0, z), (0.0, 0.0, 1.0), 0.115, 32), 0.009, iron, 8, closed=True)
    cloth = plain_sheet("UmbrellaCloth", (0.07, 0.075, 0.075), 0.08, texture_set="hessian_230",
                        dirt=(0.18, 0.16, 0.11), dirt_share=0.45)
    _closed_umbrella(mesh, (-0.02, 0.01, 0.07), (-0.11, -0.1), cloth)
    _closed_umbrella(mesh, (0.04, -0.03, 0.05), (0.1, 0.19), cloth)
    bent_tube(mesh, [(-0.03, -0.02, 0.08), (-0.1, -0.09, 0.76), (-0.15, -0.14, 0.8), (-0.19, -0.16, 0.73)], 0.008,
              RUSTY, bend_radius=0.04, sides=6)
    for k in range(5):
        a = k * 1.3
        rod(mesh, (-0.085, -0.075, 0.68), (-0.075 + math.cos(a) * 0.09, -0.07 + math.sin(a) * 0.09, 0.53 + k * 0.012),
            0.0025, RUSTY, 4)
    return mesh


def _apothecary(mesh, glass, label, place, size, rng, broken):
    radius, height = 0.038 * size, 0.15 * size
    whole = [(0.0, 0.004), (radius * 0.92, 0.0), (radius, 0.012), (radius, height * 0.68), (radius * 0.78, height * 0.8),
             (radius * 0.36, height * 0.87), (radius * 0.36, height), (radius * 0.48, height * 1.02),
             (radius * 0.46, height * 1.08), (0.0, height * 1.08)]
    if broken:
        _jagged(mesh, glass, place, radius, height * 0.55, rng)
        return
    lathe(mesh, whole, glass, place, 24)
    lathe(mesh, [(0.0, height * 0.22), (radius * 1.015, height * 0.22), (radius * 1.015, height * 0.55),
                 (0.0, height * 0.55)], label, place @ at(z=0.0005), 24)


def _jagged(mesh, glass, place, radius, height, rng):
    """The lower half of a smashed bottle."""
    teeth = [height * rng.uniform(0.35, 1.0) for _ in range(20)]
    ring = lambda r, heights: [Vector((math.cos(math.tau * k / 20) * r, math.sin(math.tau * k / 20) * r, heights[k]))
                               for k in range(20)]
    skin(mesh, [ring(radius * 0.9, [0.0] * 20), ring(radius, [0.012] * 20), ring(radius, teeth),
                ring(radius * 0.9, teeth), ring(radius * 0.88, [0.014] * 20)], glass, place, caps=(True, True))


def medicine_bottles_shelf():
    mesh = new_mesh()
    rng = random.Random("apothecary")
    wood = plain_sheet("ShelfWood", (0.24, 0.17, 0.10), 0.12, texture_set="grey_boards")
    glass = plain_sheet("ApothecaryGlass", (0.17, 0.085, 0.03), 0.62, dirt=(0.34, 0.30, 0.22), dirt_share=0.4)
    label = plain_sheet("BottleLabel", (0.50, 0.44, 0.30), 0.08, dirt_share=0.75)
    plank(mesh, (0.92, 0.15, 0.026), wood, at(0.0, 0.0, 0.043), rng, warp=0.004)
    for x in (-0.42, 0.42):
        box(mesh, (0.045, 0.14, 0.03), wood, at(x, 0.0, 0.015))
    for x, size, broken in ((-0.38, 1.25, False), (-0.28, 1.0, False), (-0.19, 1.05, False), (-0.09, 0.8, True),
                            (0.0, 1.35, False), (0.12, 0.85, False), (0.2, 0.85, False), (0.37, 1.15, True)):
        _apothecary(mesh, glass, label, at(x, rng.uniform(-0.02, 0.025), 0.056, rz=rng.uniform(0, 360)), size, rng,
                    broken)
    _apothecary(mesh, glass, label, at(0.33, -0.03, 0.09, ry=-90.0, rz=-12.0), 0.9, rng, False)
    shards(mesh, (0.34, -0.12), (0.08, 0.04), glass, "apothecary", count=8, size=0.035)
    return mesh


MODELS = {
    "RugRotten": rug_rotten,
    "CurtainFallen": curtain_fallen,
    "MattressRotten": mattress_rotten,
    "CoatHooks": coat_hooks,
    "UmbrellaStand": umbrella_stand,
    "MedicineBottlesShelf": medicine_bottles_shelf,
}
