"""Left on the street: a parasol's ribs, a bicycle rack, a pram and two cloth markers."""
import functools
import math
import random

import numpy as np
from mathutils import Vector, noise

from canal_kit import TEXTURE_ROOT, UV_LAYER
from kit.aged_scan import show_sheet
from kit.foot_bank import foot_bank
from kit.props import at, box, lathe, lump, new_mesh, sheet, tube
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import write
from remains_rooftops_parts import bar, flange, merged_slots, moved, ring
from remains_rooftops_plumage import _noise

IRON = "RustedMetal"
DARK = "CastIron"
CANVAS = "Burlap"
RUBBER = "PerishedRubber"


# ---------------------------------------------------------------- parasol

CROWN = 2.14
RIBS = 8
# What became of each rib: how far its tip hangs below the crown (None: torn off).
RIB_DROPS = (0.30, 0.34, 0.95, 0.28, None, 0.40, 0.62, 0.31)


def _rib_point(index, share):
    """Along rib `index` from the crown (0) to its tip (1)."""
    drop = RIB_DROPS[index]
    angle = math.tau * index / RIBS + 0.2
    reach = 1.17 * share * math.sqrt(max(0.2, 1.0 - (drop * share / 1.5) ** 2))
    height = CROWN - drop * share ** 2 - 0.06 * share
    return Vector((math.cos(angle) * reach, math.sin(angle) * reach, height))


def _scrap(mesh, first, shares, droop, rng):
    """Cloth still tied between two neighbouring ribs, sagging and torn."""
    second = (first + 1) % RIBS
    low, high = shares
    seed = rng.uniform(0, 30)

    def point(u, v):
        share = low + (high - low) * v
        here = _rib_point(first, share).lerp(_rib_point(second, share), u)
        here.z -= math.sin(u * math.pi) * droop * (1.0 - 0.3 * v) + 0.015 * math.sin(u * 17 + v * 11)
        return here

    def kept(u, v):
        slit = noise.noise(Vector((u * 9.0 + seed, v * 1.6, 0.0)))
        near_rib = min(u, 1.0 - u) < 0.1
        ragged = 0.5 * noise.noise(Vector((u * 6.0, seed, 0.5)))
        return slit > -0.22 and (near_rib or v > 0.35 + ragged - 0.45 * abs(u - 0.5) * 2.0)

    sheet(mesh, (16, 14), point, kept, 0.004, CANVAS, (0.9, 0.7), stray=0.3)


def parasol_frame_bent():
    mesh = new_mesh()
    rng = random.Random("parasol")
    lathe(mesh, [(0.0, 0.0), (0.27, 0.0), (0.26, 0.05), (0.10, 0.075), (0.05, 0.09), (0.04, 0.2), (0.0, 0.2)],
          "OldConcrete", sides=24)
    with moved(mesh, at(ry=3.5)):
        bar(mesh, [(0, 0, 0.1), (0, 0, 1.25), (0.03, 0, CROWN)], 0.026, IRON, 0.2, 10)
        with moved(mesh, at(0.03, 0, 0)):
            for i, drop in enumerate(RIB_DROPS):
                if drop is None:
                    continue
                tube(mesh, [_rib_point(i, k / 8) for k in range(9)], 0.012, IRON, 6)
                runner = Vector((0, 0, 1.62))
                tube(mesh, [runner, _rib_point(i, 0.52)], 0.008, DARK, 5)
                tip = _rib_point(i, 1.0)
                lump(mesh, tip, (0.02, 0.02, 0.02), DARK, rng)
            _scrap(mesh, 0, (0.45, 0.98), 0.10, rng)
            _scrap(mesh, 6, (0.55, 0.98), 0.16, rng)
            _scrap(mesh, 1, (0.6, 0.98), 0.24, rng)
            lathe(mesh, [(0.0, 1.57), (0.05, 1.57), (0.05, 1.67), (0.0, 1.67)], DARK, sides=12)
            lathe(mesh, [(0.0, CROWN - 0.04), (0.055, CROWN - 0.03), (0.04, CROWN + 0.03), (0.012, CROWN + 0.05),
                         (0.02, CROWN + 0.08), (0.0, CROWN + 0.10)], DARK, sides=12)
    return merged_slots(mesh, {"CastIron": IRON})


# ---------------------------------------------------------------- bicycle rack

# x of each wheel slot, how far its hoop has been pushed sideways and down.
SLOTS = ((-0.95, 0.0, 0.0), (-0.64, 0.03, 0.0), (-0.32, 0.0, 0.0), (0.0, 0.05, 0.02), (0.32, 0.20, 0.10),
         (0.64, 0.27, 0.22), (0.95, 0.08, 0.04))
WHEEL_RADIUS = 0.325


def _wheel(mesh, rng):
    """A bicycle wheel in the y-z plane round the origin, its tyre in rags."""
    ring(mesh, (0, 0, 0), WHEEL_RADIUS - 0.022, 0.012, IRON, "X", 48, 6)
    ring(mesh, (0, 0, 0), WHEEL_RADIUS, 0.019, RUBBER, "X", 40, 6, math.tau * 0.6)
    tube(mesh, [Vector((-0.05, 0, 0)), Vector((0.05, 0, 0))], 0.022, DARK, 10)
    for i in range(28):
        if i in (5, 6, 17):
            continue
        angle = math.tau * i / 28
        side = 0.03 if i % 2 else -0.03
        rim = Vector((0, math.cos(angle + 0.3), math.sin(angle + 0.3))) * (WHEEL_RADIUS - 0.025)
        tube(mesh, [Vector((side, math.cos(angle) * 0.025, math.sin(angle) * 0.025)), rim], 0.0028, IRON, 4)


def bicycle_rack_bent():
    mesh = new_mesh()
    rng = random.Random("rack")
    for y, height in ((-0.24, 0.035), (0.22, 0.035), (0.02, 0.43)):
        sag = [(x, y + push * 0.5 * (height > 0.1), height - low * (height > 0.1)) for x, push, low in SLOTS]
        bar(mesh, [(-1.08, y, height), *sag, (1.08, y, height)], 0.021, IRON, 0.03, 8)
    for x, push, low in SLOTS:
        for side in (-0.042, 0.042):
            top = 0.43 - low
            bar(mesh, [(x + side, -0.27, 0.0), (x + side + push * 0.5, -0.15, top * 0.8),
                       (x + side + push, 0.02, top + 0.02), (x + side + push * 0.5, 0.17, top * 0.75),
                       (x + side, 0.25, 0.0)], 0.013, IRON, 0.08)
    for x in (-1.08, 1.08):
        for y in (-0.24, 0.22):
            flange(mesh, (x, y, 0.0), 0.05, DARK, 0.018, 2)
        bar(mesh, [(x, -0.24, 0.035), (x, 0.02, 0.43), (x, 0.22, 0.035)], 0.021, IRON, 0.06, 8)
    with moved(mesh, at(-0.64, -0.03, WHEEL_RADIUS + 0.01, ry=5, rz=3)):
        _wheel(mesh, rng)
        for side in (-0.052, 0.052):
            bar(mesh, [(side, 0, 0), (side * 0.9, 0.09, 0.27), (side * 0.3, 0.13, 0.40)], 0.012, DARK)
        bar(mesh, [(0, 0.11, 0.37), (0, 0.16, 0.50), (0.08, 0.20, 0.49)], 0.016, DARK)
    for i in range(20):
        angle = math.tau * i / 20
        centre = (-0.64 + math.cos(angle) * 0.09, 0.03 + math.sin(angle) * 0.035, 0.42 + math.sin(angle) * 0.10)
        ring(mesh, centre, 0.022, 0.0055, DARK, "Y" if i % 2 else "Z", 8, 4)
    return merged_slots(mesh, {"CastIron": IRON})


# ---------------------------------------------------------------- pram

def _pram_wheel(mesh, centre, radius, tyre):
    with moved(mesh, at(*centre)):
        ring(mesh, (0, 0, 0), radius - 0.012, 0.009, IRON, "Y", 32, 6)
        if tyre:
            ring(mesh, (0, 0, 0), radius, 0.015, RUBBER, "Y", 28, 6, math.tau * tyre)
        tube(mesh, [Vector((0, -0.028, 0)), Vector((0, 0.028, 0))], 0.02, DARK, 10)
        for i in range(12):
            angle = math.tau * i / 12
            tube(mesh, [Vector((0, 0, 0)), Vector((math.cos(angle), 0, math.sin(angle))) * (radius - 0.012)],
                 0.0038, IRON, 4)


def _basket_outline(half_length, half_width, height):
    """The body's rim seen from above: straight sides with rounded ends."""
    points = []
    for i in range(32):
        angle = math.tau * i / 32
        c, s = math.cos(angle), math.sin(angle)
        points.append(Vector((math.copysign(abs(c) ** 0.55, c) * half_length,
                              math.copysign(abs(s) ** 0.55, s) * half_width, height)))
    return points


def _pram_body(mesh, rng):
    rim = _basket_outline(0.38, 0.19, 0.64)
    floor = _basket_outline(0.27, 0.15, 0.40)
    tube(mesh, rim, 0.014, IRON, 6, closed=True)
    tube(mesh, floor, 0.012, IRON, 6, closed=True)
    for i in range(0, 32, 3):
        belly = rim[i].lerp(floor[i], 0.5) * 1.0
        belly.x *= 1.07
        belly.y *= 1.07
        tube(mesh, [rim[i], belly, floor[i]], 0.008, IRON, 5)

    def panel(u, v):
        i = u * 17.0 + 7.0
        a, b = int(i) % 32, (int(i) + 1) % 32
        t = i - int(i)
        low, high = floor[a].lerp(floor[b], t), rim[a].lerp(rim[b], t)
        here = low.lerp(high, v)
        here.x *= 1.0 + 0.09 * math.sin(v * math.pi)
        here.y *= 1.0 + 0.09 * math.sin(v * math.pi)
        return here

    def kept(u, v):
        return v < 0.55 + 0.45 * noise.noise(Vector((u * 5.0, 0.4, 0.0))) + 0.25 * (u < 0.3) and noise.noise(
            Vector((u * 7.0, v * 4.0, 2.0))) > -0.28

    sheet(mesh, (34, 9), panel, kept, 0.004, "RustedPaint", (1.1, 0.26), stray=0.25)
    for x in (-0.16, 0.0, 0.16):
        tube(mesh, [Vector((x, -0.15, 0.40)), Vector((x, 0.15, 0.40))], 0.008, IRON, 5)


def _hood(mesh):
    """Three bows pivoting at the body's end, a flap of rotten cloth still on two of them."""
    def bow(share, v):
        lean = math.radians(-8 + 62 * share)
        across = -0.19 + 0.38 * v
        rise = math.sin(v * math.pi) ** 0.45
        return Vector((0.17 + math.sin(lean) * 0.30 * rise, across * 1.02, 0.64 + math.cos(lean) * 0.30 * rise))

    for share in (0.0, 0.48, 1.0):
        tube(mesh, [bow(share, k / 20) for k in range(21)], 0.011, IRON, 6)

    def kept(u, v):
        return noise.noise(Vector((u * 4.0 + 3.0, v * 5.0, 1.0))) > -0.12 + 0.4 * u * (v > 0.55)

    sheet(mesh, (10, 22), lambda u, v: bow(0.04 + 0.9 * u, v) + Vector((0, 0, -0.012 * math.sin(u * math.pi * 2))),
          kept, 0.004, CANVAS, (0.3, 0.7), stray=0.3)


def pram_rusted():
    mesh = new_mesh()
    rng = random.Random("pram")
    for x, radius in ((-0.29, 0.165), (0.27, 0.14)):
        tube(mesh, [Vector((x, -0.23, radius)), Vector((x, 0.23, radius))], 0.012, DARK, 8)
        for side, tyre in ((-1, 0.55 if x < 0 else 0.0), (1, 0.9 if x > 0 else 0.0)):
            _pram_wheel(mesh, (x, side * 0.235, radius), radius, tyre)
    for side in (-0.17, 0.17):
        bar(mesh, [(-0.29, side, 0.165), (-0.10, side, 0.27), (0.12, side, 0.25), (0.27, side, 0.14)], 0.012, IRON)
        for x, away in ((-0.29, -1), (0.27, 1)):
            curl = [(x, side, 0.16), (x + away * 0.11, side, 0.23), (x + away * 0.08, side, 0.34),
                    (x - away * 0.04, side, 0.40)]
            bar(mesh, curl, 0.011, DARK, 0.05)
        bar(mesh, [(-0.33, side, 0.60), (-0.46, side, 0.82), (-0.50, side, 0.98)], 0.013, IRON, 0.1)
    bar(mesh, [(-0.50, -0.19, 0.985), (-0.50, 0.19, 0.985)], 0.018, DARK)
    _pram_body(mesh, rng)
    _hood(mesh)
    return merged_slots(mesh, {"CastIron": IRON})


# ---------------------------------------------------------------- cloth markers

CLOTH_COLOURS = {"Blue": (0.235, 0.29, 0.375), "Red": (0.40, 0.205, 0.175)}
CLOTH_SIZE = 512


@functools.lru_cache(maxsize=None)
def _cloth_slot():
    """One sheet for both markers: blue on the left half, red on the right; faded weave with grime in the folds."""
    slot = register_scan_slot("MarkerCloth")
    size = (CLOTH_SIZE, CLOTH_SIZE // 2)
    halves = []
    for seed, colour in enumerate(CLOTH_COLOURS.values()):
        half = np.empty((size[0], size[1], 3), dtype=np.float32)
        half[:] = colour
        fade = np.clip((_noise(size, 34.0, seed + 2) - 0.3) * 0.7, 0.0, 0.3)[..., None]
        half += (np.array((0.55, 0.53, 0.47)) - half) * fade
        half *= (0.84 + 0.28 * _noise(size, 9.0, seed + 8))[..., None]
        y, x = np.mgrid[0:size[0], 0:size[1]]
        half += (np.sin(x * 1.7) * np.sin(y * 1.7) * 0.03)[..., None]
        halves.append(half.astype(np.float32))
    colour = np.concatenate(halves, axis=1)
    folder = TEXTURE_ROOT / slot
    folder.mkdir(parents=True, exist_ok=True)
    flat = np.empty((CLOTH_SIZE, CLOTH_SIZE, 3), dtype=np.float32)
    flat[:] = (0.5, 0.5, 1.0)
    write(folder / f"{slot}_albedo.jpg", colour)
    write(folder / f"{slot}_normal.jpg", flat)
    ones = np.ones((CLOTH_SIZE, CLOTH_SIZE), dtype=np.float32)
    write(folder / f"{slot}_mask.png", np.stack((ones * 0.0, ones, ones), axis=2), ones * 0.12)
    show_sheet(slot)
    return slot


def _flag(mesh, half, size, place, rng):
    """A torn cloth of `size` (width, length) hanging from its top edge; `place(u, down)` shapes it."""
    slot = _cloth_slot()
    seed = rng.uniform(0, 30)
    mesh.bm.faces.ensure_lookup_table()
    start = len(mesh.bm.faces)

    def kept(u, v):
        down = v
        tongues = 0.55 + 0.45 * noise.noise(Vector((u * 6.0 + seed, 0.0, 0.0))) * 1.6
        holes = noise.noise(Vector((u * 9.0, v * 2.0, seed))) < -0.34 and v > 0.25
        return down < min(1.0, tongues) and not holes

    sheet(mesh, (16, 28), lambda u, v: place(u, v), kept, 0.004, slot, size, stray=0.3)
    mesh.bm.faces.ensure_lookup_table()
    uv = mesh.bm.loops.layers.uv.get(UV_LAYER)
    for face in mesh.bm.faces[start:]:
        for loop in face.loops:
            x, y = loop[uv].uv
            loop[uv].uv = (half * 0.5 + min(max(x / size[0], 0.0), 1.0) * 0.5, min(max(y / size[1], 0.0), 1.0))


def _marker(half, seed, lean, twist):
    mesh = new_mesh()
    rng = random.Random(seed)
    bar(mesh, [(-0.04, 0, -0.05), (0.0, 0, 1.1), (lean, 0.0, 2.2)], 0.022, IRON, 0.3, 8)
    top = Vector((lean - 0.012, 0.0, 2.11))
    bar(mesh, [top + Vector((-0.24, 0, -0.035)), top + Vector((0.27, 0, 0.03))], 0.014, IRON)

    def banner(u, v):
        x = top.x - 0.22 + 0.46 * u + 0.10 * v * v + (u - 0.5) * -0.12 * v
        fold = math.sin(u * 13.0 + v * 2.5 + twist) * (0.012 + 0.05 * v)
        return Vector((x, fold - 0.02, top.z - 0.02 + 0.065 * (u - 0.5) - 0.98 * v))

    _flag(mesh, half, (0.46, 0.98), banner, rng)

    def rag(u, v):
        angle = u * math.pi * 0.9
        x = -0.01 + lean * 0.3 + math.cos(angle) * 0.04 + 0.13 * v * (u - 0.3)
        return Vector((x, -math.sin(angle) * 0.04 - 0.04 * v, 1.05 - 0.36 * v))

    _flag(mesh, half, (0.14, 0.36), rag, rng)
    for height in (1.03, 1.06):
        ring(mesh, (0.0, 0, height), 0.028, 0.004, IRON, "Z", 10, 4)
    for _ in range(7):
        angle, reach = rng.uniform(0, math.tau), rng.uniform(0.04, 0.13)
        lump(mesh, (math.cos(angle) * reach - 0.03, math.sin(angle) * reach, 0.03),
             (rng.uniform(0.05, 0.09), rng.uniform(0.04, 0.08), rng.uniform(0.03, 0.06)), "Cobble", rng)
    foot_bank(mesh, (0.22, 0.2), seed, reach=0.07)
    return merged_slots(mesh, {"GardenSoil": "Moss"})


def marker_cloth_blue():
    return _marker(0, "marker blue", 0.10, 0.0)


def marker_cloth_red():
    return _marker(1, "marker red", -0.08, 2.0)


LEFTOVERS = {
    "ParasolFrameBent": parasol_frame_bent,
    "BicycleRackBent": bicycle_rack_bent,
    "PramRusted": pram_rusted,
    "MarkerClothBlue": marker_cloth_blue,
    "MarkerClothRed": marker_cloth_red,
}
