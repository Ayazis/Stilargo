"""The one alpha-cut sheet all the growth models share (slot PlantGrowth): grass and reed clumps, leaves, sprays,
dead leaf drifts, duckweed, flower heads, bark and stem swatches."""
import math
import random
import sys
from pathlib import Path

import numpy as np

import canal_kit
from card_atlas import dilate
from kit.foliage_cards import trimmed_rows
from kit.scan_sheets import read
from remains_growth_ground_paint import GROUND_PAINTERS
from remains_growth_paint import (SOLID, Canvas, bezier, crop, leaf_shape, noise_field, ribbon, shrunk, speck, stamp,
                                  taper, toned, varied)
from remains_wild_plants import Tint, paint_plant, register_plant_slot

SIZE = 2048
MODEL = "Growth"
CARD_ROWS = (0.0, 0.25, 0.5, 0.75, 1.0)
SOURCES = Path(__file__).resolve().parent / "Sources"
DILATE_STEPS = 6
SMOOTHNESS = 0.2

GREEN = (0.45, 0.50, 0.34)
GREEN_DEEP = (0.36, 0.42, 0.29)
GREEN_PALE = (0.56, 0.59, 0.42)
SILVER = (0.48, 0.54, 0.41)
STRAW = (0.70, 0.62, 0.42)
STRAW_PALE = (0.78, 0.72, 0.55)
BROWN = (0.46, 0.35, 0.24)
TAN = (0.62, 0.50, 0.33)
UMBER = (0.36, 0.29, 0.21)
OFF_WHITE = (0.84, 0.84, 0.77)
BIRCH = (0.70, 0.70, 0.66)
GREY_BARK = (0.42, 0.40, 0.35)
CANE = (0.40, 0.30, 0.27)

# Cell: (x, y from the foot of the sheet, width, height).
CELLS = {
    "grass_green": (0, 1024, 256, 1024), "grass_mixed": (256, 1024, 256, 1024),
    "grass_straw": (512, 1024, 256, 1024), "grass_seed": (768, 1024, 256, 1024),
    "reed_green": (1024, 1024, 160, 1024), "reed_straw": (1184, 1024, 160, 1024),
    "reed_plume": (1344, 1024, 160, 1024), "bramble_cane": (1504, 1024, 256, 1024),
    "nettle_leaf": (1760, 1024, 288, 288), "bramble_leaves": (1760, 1312, 288, 288),
    "birch_bark": (1760, 1600, 96, 448), "grey_bark": (1856, 1600, 96, 448), "dock_seed": (1952, 1600, 96, 448),
    "birch_spray": (0, 512, 512, 512), "ash_spray": (512, 512, 512, 512),
    "willow_spray": (1024, 512, 512, 512), "nettle_top": (1536, 512, 512, 512),
    "dock_leaf": (0, 0, 192, 512), "thistle_leaf": (192, 0, 192, 512), "dead_patch": (384, 0, 512, 512),
    "duckweed": (896, 256, 256, 256), "umbel_white": (1152, 256, 256, 256), "umbel_seed": (1408, 256, 256, 256),
    "rosette": (1664, 0, 256, 256), "moss_patch": (1664, 256, 256, 256), "dead_leaf_a": (1920, 0, 128, 128),
    "dead_leaf_b": (1920, 128, 128, 128), "thistle_head": (1920, 256, 128, 128),
    "green_stem": (1920, 384, 32, 128), "straw_stem": (1952, 384, 32, 128),
    "brown_stem": (1984, 384, 32, 128), "cane_stem": (2016, 384, 32, 128),
    # New cells go last: each cell's painter is seeded by its place in this list.
    "turf": (896, 0, 320, 256), "fern": (1216, 0, 128, 256), "joint": (1344, 0, 320, 128),
    "tuft_top": (1344, 128, 128, 128),
}
PAINTED_LARGER = {"duckweed": 2}  # painted at this many times the cell's size, then filtered down


class Cell:
    """A cell of the sheet trimmed to what is painted on it."""

    def __init__(self, name, alpha):
        x, y, width, height = CELLS[name]
        self.box = (x, y, width, height)
        self.aspect = width / height
        self.outline = trimmed_rows(alpha[y:y + height, x:x + width] > SOLID, CARD_ROWS)

    def uv(self, s, t):
        x, y, width, height = self.box
        return ((x + s * width) / SIZE, (y + t * height) / SIZE)


class Atlas:
    def __init__(self):
        self.slot = register_plant_slot(MODEL)
        folder = canal_kit.TEXTURE_ROOT / self.slot
        albedo_path = folder / f"{self.slot}_albedo.png"
        if "--keep-sheets" in sys.argv and albedo_path.exists():
            albedo = read(albedo_path)
            # The sheet exists, so this only shows it on the material.
            paint_plant(self.slot, None, Tint())
        else:
            albedo = _paint_sheet()
            flat = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
            flat[...] = (0.5, 0.5, 1.0)
            ones = np.ones((SIZE, SIZE), dtype=np.float32)
            paint_plant(self.slot, (albedo, flat, ones * SMOOTHNESS, ones * 0.0), Tint((1.0, 1.0, 1.0), 0.0, 0.0))
        self.cells = {name: Cell(name, albedo[..., 3]) for name in CELLS}


_atlas = []


def atlas():
    """Painted once per run, on first use (the material tables have to exist by then)."""
    if not _atlas:
        _atlas.append(Atlas())
    return _atlas[0]


def _paint_sheet():
    sheet = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    sprites = _Sprites()
    for seed, (name, (x, y, width, height)) in enumerate(CELLS.items()):
        factor = PAINTED_LARGER.get(name, 1)
        canvas = Canvas(width * factor, height * factor)
        _PAINTERS[name](canvas, sprites, random.Random(seed))
        rgb, alpha = shrunk(canvas, factor)
        sheet[y:y + height, x:x + width, :3] = dilate(rgb, alpha, DILATE_STEPS)
        sheet[y:y + height, x:x + width, 3] = alpha
    return sheet


class _Sprites:
    def __init__(self):
        nettle = SOURCES / "nettle_plant" / "textures"
        self.nettle = _largest(crop(nettle / "nettle_plant_diff_1k.jpg", (0.372, 0.628, 0.59, 0.862),
                                    nettle / "nettle_plant_alpha_1k.png"))
        # The dock leaf lies on its side in the scan's atlas; stood up with its stalk at the foot.
        dock = crop(SOURCES / "weed_plant_02" / "weed_plant_02_albedo.png", (0.34, 0.765, 0.915, 0.995))
        self.dock = _largest(np.rot90(dock, -1).copy())
        self.dandelion = _largest(crop(SOURCES / "dandelion_01" / "dandelion_01_albedo.png", (0.02, 0.22, 0.19, 0.735)))
        maple = SOURCES / "LeafSet021"
        leaves = crop(maple / "LeafSet021_2K-JPG_Color.jpg", (0, 0, 1, 1), maple / "LeafSet021_2K-JPG_Opacity.jpg")
        self.dead = _separate(leaves)


def _separate(image, step=8, smallest=40):
    """The separate leaves of a sheet, each cropped to its own box."""
    from kit.weeds import flood

    mask = image[::step, ::step, 3] > SOLID
    seen = np.zeros_like(mask)
    pieces = []
    for row, column in zip(*np.nonzero(mask)):
        if seen[row, column]:
            continue
        cells = flood(mask, seen, (row, column))
        if len(cells) >= smallest:
            rows, columns = [r for r, _ in cells], [c for _, c in cells]
            pieces.append(image[min(rows) * step:(max(rows) + 1) * step,
                                min(columns) * step:(max(columns) + 1) * step].copy())
    return pieces


def _largest(image):
    """The sprite without the scraps of its neighbours that a box cut takes with it."""
    return max(_separate(image, step=2), key=lambda piece: int((piece[..., 3] > SOLID).sum()))


def _blades(canvas, rng, colours, count, width, heights=(0.45, 0.98)):
    w, h = canvas.width, canvas.height
    for k in range(count):
        foot = (w * rng.uniform(0.34, 0.66), 0.0)
        lean = rng.uniform(-0.42, 0.42)
        top = h * rng.uniform(*heights)
        tip = (w * (0.5 + lean), top * rng.uniform(0.82, 1.0))
        control = (w * (0.5 + lean * rng.uniform(0.15, 0.55)), top * rng.uniform(0.8, 1.12))
        ribbon(canvas, bezier(foot, control, tip), taper(width * rng.uniform(0.6, 1.3)),
               varied(colours[k % len(colours)], rng), k)


def _grass_green(canvas, _, rng):
    _blades(canvas, rng, (GREEN_DEEP, GREEN, GREEN, GREEN_PALE, STRAW), 27, 6.5)


def _grass_mixed(canvas, _, rng):
    _blades(canvas, rng, (GREEN, STRAW, GREEN_PALE, STRAW_PALE, GREEN_DEEP), 27, 6.0)


def _grass_straw(canvas, _, rng):
    _blades(canvas, rng, (STRAW, STRAW_PALE, TAN, STRAW), 27, 5.5)


def _grass_seed(canvas, _, rng):
    _blades(canvas, rng, (STRAW, GREEN, TAN), 14, 5.0, (0.3, 0.65))
    for _stalk in range(9):
        top = (canvas.width * rng.uniform(0.12, 0.88), canvas.height * rng.uniform(0.7, 0.96))
        points = bezier((canvas.width * rng.uniform(0.42, 0.58), 0), (canvas.width * 0.5, top[1] * 0.7), top)
        ribbon(canvas, points, taper(2.8, 4), varied(STRAW_PALE, rng))
        for _seed in range(26):
            back = rng.random() ** 1.3 * 130
            centre = (top[0] + rng.uniform(-11, 11) + (canvas.width / 2 - top[0]) * back / 900, top[1] - back)
            speck(canvas, centre, (3.5, 8), rng.uniform(-0.5, 0.5), varied(TAN, rng, 0.2))


def _reeds(canvas, rng, colours, count):
    w, h = canvas.width, canvas.height
    for k in range(count):
        lean = rng.uniform(-0.36, 0.36)
        top = h * rng.uniform(0.6, 0.98)
        ribbon(canvas, bezier((w * rng.uniform(0.35, 0.65), 0), (w * (0.5 + lean * 0.2), top * 0.75),
                              (w * (0.5 + lean), top * rng.uniform(0.86, 1.0))),
               taper(rng.uniform(5.5, 10.0), 2.4), varied(colours[k % len(colours)], rng), k)


def _reed_green(canvas, _, rng):
    _reeds(canvas, rng, (GREEN_DEEP, GREEN, GREEN_PALE, GREEN, STRAW), 13)


def _reed_straw(canvas, _, rng):
    _reeds(canvas, rng, (STRAW, STRAW_PALE, TAN, BROWN), 13)


def _reed_plume(canvas, _, rng):
    _reeds(canvas, rng, (STRAW, GREEN_PALE, TAN), 7)
    for _stalk in range(4):
        top = (canvas.width * rng.uniform(0.22, 0.78), canvas.height * rng.uniform(0.8, 0.97))
        ribbon(canvas, bezier((canvas.width / 2, 0), (top[0], top[1] * 0.6), top), taper(3.5, 6),
               varied(STRAW, rng))
        for _seed in range(90):
            back = rng.random() * 150
            spread = 6 + 20 * math.sin(math.pi * back / 150)
            speck(canvas, (top[0] + rng.uniform(-spread, spread), top[1] - back), (3, 9),
                  rng.uniform(-0.7, 0.7), varied(UMBER if _stalk % 2 else BROWN, rng, 0.25))


def _nettle_leaf(canvas, sprites, rng):
    w, h = canvas.width, canvas.height
    stamp(canvas, toned(sprites.nettle, GREEN), (w / 2, 4), h - 8, w - 8)


def _nettle_top(canvas, sprites, rng):
    middle = (canvas.width / 2, canvas.height / 2)
    for ring, (count, length, colour) in enumerate(((7, 248, GREEN_DEEP), (5, 190, GREEN), (4, 115, GREEN_PALE))):
        for k in range(count):
            angle = math.tau * (k + 0.37 * ring) / count + rng.uniform(-0.25, 0.25)
            stamp(canvas, toned(sprites.nettle, varied(colour, rng)), middle, length, length * 0.74, angle)


def _bramble_leaflets(canvas, sprites, rng, centre, size):
    for turn in (-2.0, -0.9, 0.0, 0.9, 2.0):
        length = size * (1.0 - abs(turn) * 0.16)
        base = rng.choice((GREEN_DEEP, (0.27, 0.32, 0.23), GREEN, (0.42, 0.33, 0.28), GREEN_PALE, (0.33, 0.36, 0.27)))
        stamp(canvas, toned(sprites.nettle, varied(base, rng)), centre, length, length * 0.72,
              turn + rng.uniform(-0.2, 0.2))


def _bramble_leaves(canvas, sprites, rng):
    w, h = canvas.width, canvas.height
    for centre, size in (((0.34, 0.38), 0.34), ((0.66, 0.42), 0.34), ((0.5, 0.68), 0.32), ((0.5, 0.45), 0.3),
                         ((0.3, 0.64), 0.26), ((0.7, 0.66), 0.26)):
        _bramble_leaflets(canvas, sprites, rng, (w * centre[0], h * centre[1]), h * size)


def _bramble_cane(canvas, sprites, rng):
    w, h = canvas.width, canvas.height
    points = bezier((w * 0.5, 0), (w * 0.3, h * 0.5), (w * 0.56, h * 0.95), 30)
    ribbon(canvas, points, taper(8, 3), CANE)
    for k in range(3, 30, 3):
        side = 1 if k % 2 else -1
        base = points[min(k, 29)]
        centre = (base[0] + side * rng.uniform(18, 55), base[1] + rng.uniform(0, 30))
        ribbon(canvas, bezier(base, (base[0] + side * 20, base[1] + 30), centre, 8), taper(3, 4), CANE)
        _bramble_leaflets(canvas, sprites, rng, centre, rng.uniform(62, 88))


def _spray(canvas, rng, leaf, twigs=6):
    """Twigs from the foot fanning over the cell, leaves hung along them by `leaf(base, angle)`."""
    w, h = canvas.width, canvas.height
    for k in range(twigs):
        angle = (k / (twigs - 1) - 0.5) * 2.0 + rng.uniform(-0.15, 0.15)
        reach = h * rng.uniform(0.6, 0.84)
        foot = (w / 2, h * 0.05)
        tip = (foot[0] + math.sin(angle) * reach * 0.6, foot[1] + math.cos(angle) * reach)
        points = bezier(foot, (foot[0] + math.sin(angle) * reach * 0.15, foot[1] + reach * 0.6), tip, 12)
        ribbon(canvas, points, taper(4, 2), UMBER)
        for step in range(2, 12):
            side = 1 if step % 2 else -1
            leaf(points[step], angle + side * rng.uniform(0.6, 1.4))
        leaf(points[-1], angle)


def _birch_spray(canvas, sprites, rng):
    def leaf(base, angle):
        length = rng.uniform(52, 76)
        colour = varied(rng.choice((GREEN, GREEN, GREEN_PALE, GREEN_DEEP, (0.62, 0.57, 0.36))), rng)
        stamp(canvas, toned(sprites.nettle, colour), tuple(base), length, length * 0.8, angle)

    _spray(canvas, rng, leaf, 7)


def _ash_spray(canvas, sprites, rng):
    def leaflet(base, angle):
        length = rng.uniform(70, 100)
        colour = varied(rng.choice((GREEN_DEEP, GREEN_DEEP, (0.29, 0.35, 0.25), GREEN)), rng)
        stamp(canvas, toned(sprites.nettle, colour), tuple(base), length, length * 0.46, angle)

    _spray(canvas, rng, leaflet, 6)


def _willow_spray(canvas, sprites, rng):
    def leaf(base, angle):
        length = rng.uniform(70, 110)
        bent = angle * 0.8
        tip = (base[0] + math.sin(bent) * length, base[1] + math.cos(bent) * length)
        mid = (base[0] + math.sin(angle) * length * 0.55, base[1] + math.cos(angle) * length * 0.55)
        colour = varied(rng.choice((SILVER, GREEN_PALE, GREEN, GREEN, GREEN_DEEP)), rng)
        ribbon(canvas, bezier(base, mid, tip, 10), leaf_shape(rng.uniform(6.5, 9)), colour, int(base[0]))

    _spray(canvas, rng, leaf, 8)


def _dock_leaf(canvas, sprites, rng):
    stamp(canvas, toned(sprites.dock, GREEN), (canvas.width / 2, 2), canvas.height - 4, canvas.width - 6)


def _thistle_leaf(canvas, sprites, rng):
    w, h = canvas.width, canvas.height
    stamp(canvas, toned(sprites.dandelion, SILVER), (w / 2, 2), h - 4, w - 6)
    for k in range(14):
        base = (w / 2, h * (0.12 + 0.058 * k))
        side = 1 if k % 2 else -1
        tip = (w / 2 + side * w * rng.uniform(0.3, 0.47), base[1] + h * rng.uniform(0.02, 0.08))
        ribbon(canvas, bezier(base, ((base[0] + tip[0]) / 2, base[1] + 5), tip, 8), taper(11, 1), varied(SILVER, rng))


def _dead_leaf(colour_choices, canvas, sprites, rng, foot, size):
    colour = varied(rng.choice(colour_choices), rng, 0.16)
    stamp(canvas, toned(rng.choice(sprites.dead), colour), foot, size, size * rng.uniform(0.7, 1.1),
          rng.uniform(-math.pi, math.pi))


DEAD_COLOURS = ((0.48, 0.43, 0.34), (0.41, 0.37, 0.29), (0.33, 0.29, 0.23), (0.27, 0.25, 0.21), (0.56, 0.53, 0.44),
                (0.44, 0.37, 0.29))


def _dead_patch(canvas, sprites, rng):
    middle = canvas.width / 2
    for _ in range(430):
        angle = rng.uniform(0, math.tau)
        out = rng.random() ** 0.62 * middle * (0.72 + 0.2 * math.sin(angle * 3 + 1) + 0.08 * math.sin(angle * 7))
        foot = (middle + math.cos(angle) * out * 0.9, middle + math.sin(angle) * out * 0.9)
        _dead_leaf(DEAD_COLOURS, canvas, sprites, rng, foot, rng.uniform(34, 66))


def _single_dead_leaf(canvas, sprites, rng):
    stamp(canvas, toned(rng.choice(sprites.dead), rng.choice(DEAD_COLOURS)), (canvas.width / 2, 2),
          canvas.height - 4, canvas.width - 6)


def _duckweed(canvas, _, rng):
    size = canvas.width
    holes = noise_field(size, size, 60.0, 5) * 0.65 + noise_field(size, size, 19.0, 6) * 0.35
    tones = noise_field(size, size, 90.0, 7)
    middle = size / 2
    for _ in range(9500):
        x, y = rng.uniform(4, size - 4), rng.uniform(4, size - 4)
        out = math.hypot(x - middle, y - middle) / middle
        if holes[int(y), int(x)] < 0.41 + max(out - 0.55, 0.0) * 0.8:
            continue
        colour = rng.choice(((0.46, 0.53, 0.30), (0.52, 0.57, 0.34), (0.40, 0.46, 0.27), (0.56, 0.54, 0.34)))
        shade = 0.85 + 0.32 * float(tones[int(y), int(x)])
        speck(canvas, (x, y), (rng.uniform(3.5, 6.5), rng.uniform(2.5, 4.5)), rng.uniform(0, math.pi),
              varied(tuple(c * shade for c in colour), rng))


def _umbel_white(canvas, _, rng):
    middle = canvas.width / 2
    clusters = [(0.0, 0.0)] + [(math.cos(k * math.tau / 7) * 58, math.sin(k * math.tau / 7) * 58) for k in range(7)]
    clusters += [(math.cos(k * math.tau / 11 + 0.2) * 104, math.sin(k * math.tau / 11 + 0.2) * 104)
                 for k in range(11)]
    for dx, dy in clusters:
        centre = (middle + dx + rng.uniform(-8, 8), middle + dy + rng.uniform(-8, 8))
        ribbon(canvas, bezier((middle, middle), (centre[0], middle), centre, 8), taper(2.0, 3), GREEN_PALE)
        for _ in range(24):
            speck(canvas, (centre[0] + rng.gauss(0, 9), centre[1] + rng.gauss(0, 9)), (5, 5), 0.0,
                  varied(OFF_WHITE, rng, 0.08))


def _umbel_seed(canvas, _, rng):
    middle = canvas.width / 2
    for _ in range(34):
        angle, out = rng.uniform(0, math.tau), middle * rng.uniform(0.35, 0.92)
        centre = (middle + math.cos(angle) * out, middle + math.sin(angle) * out)
        ribbon(canvas, bezier((middle, middle), ((centre[0] + middle) / 2, centre[1]), centre, 8), taper(3.0, 3),
               varied(TAN, rng))
        for _seed in range(7):
            speck(canvas, (centre[0] + rng.gauss(0, 7), centre[1] + rng.gauss(0, 7)), (7, 4.5),
                  rng.uniform(0, math.pi), varied(rng.choice((TAN, BROWN, STRAW)), rng, 0.15))


def _thistle_head(canvas, _, rng):
    w, h = canvas.width, canvas.height
    for _ in range(46):
        angle = rng.uniform(-1.1, 1.1)
        tip = (w / 2 + math.sin(angle) * w * 0.45, h * 0.35 + math.cos(angle) * h * rng.uniform(0.35, 0.6))
        ribbon(canvas, bezier((w / 2, h * 0.3), (w / 2, h * 0.5), tip, 7), taper(2.6, 2),
               varied(rng.choice((STRAW_PALE, (0.74, 0.72, 0.66), (0.55, 0.45, 0.45))), rng))
    for _ in range(40):
        speck(canvas, (w / 2 + rng.gauss(0, 11), h * 0.24 + rng.gauss(0, 9)), (7, 10), 0.0, varied(UMBER, rng, 0.2))


def _dock_seed(canvas, _, rng):
    w, h = canvas.width, canvas.height
    ribbon(canvas, bezier((w / 2, 0), (w * 0.55, h / 2), (w / 2, h * 0.97)), taper(5, 4), BROWN)
    for _ in range(420):
        y = rng.uniform(h * 0.08, h * 0.97)
        spread = w * 0.42 * (1.0 - (y / h) ** 3) * (0.55 + 0.45 * abs(math.sin(y * 0.055)))
        speck(canvas, (w / 2 + rng.uniform(-spread, spread), y), (rng.uniform(4, 7), rng.uniform(5, 9)),
              rng.uniform(-0.6, 0.6), varied(rng.choice(((0.45, 0.28, 0.20), BROWN, UMBER)), rng, 0.2))


def _solid(canvas, colour, rng, marks=0, mark_colour=UMBER):
    grain = noise_field(canvas.width, canvas.height, 7.0, rng.randrange(90))[..., None]
    canvas.rgb[...] = np.array(colour, dtype=np.float32) * (0.82 + 0.36 * grain)
    canvas.alpha[...] = 1.0
    for _ in range(marks):
        speck(canvas, (rng.uniform(0, canvas.width), rng.uniform(0, canvas.height)),
              (rng.uniform(5, 26), rng.uniform(2, 4.5)), 0.0, varied(mark_colour, rng, 0.2))


def _swatch(colour):
    return lambda canvas, _, rng: _solid(canvas, colour, rng)


_PAINTERS = {
    "grass_green": _grass_green, "grass_mixed": _grass_mixed, "grass_straw": _grass_straw,
    "grass_seed": _grass_seed, "reed_green": _reed_green, "reed_straw": _reed_straw, "reed_plume": _reed_plume,
    "bramble_cane": _bramble_cane, "nettle_leaf": _nettle_leaf, "bramble_leaves": _bramble_leaves,
    "birch_bark": lambda canvas, _, rng: _solid(canvas, BIRCH, rng, 46),
    "grey_bark": lambda canvas, _, rng: _solid(canvas, GREY_BARK, rng, 60),
    "dock_seed": _dock_seed, "birch_spray": _birch_spray, "ash_spray": _ash_spray, "willow_spray": _willow_spray,
    "nettle_top": _nettle_top, "dock_leaf": _dock_leaf, "thistle_leaf": _thistle_leaf, "dead_patch": _dead_patch,
    "duckweed": _duckweed, "umbel_white": _umbel_white, "umbel_seed": _umbel_seed,
    "dead_leaf_a": _single_dead_leaf, "dead_leaf_b": _single_dead_leaf,
    "thistle_head": _thistle_head,
    **GROUND_PAINTERS, "green_stem": _swatch(GREEN), "straw_stem": _swatch(STRAW),
    "brown_stem": _swatch(BROWN), "cane_stem": _swatch(CANE),
}
