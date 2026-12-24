"""The sheet of a wreck's outer skin: bare rust in quiet browns with thin, chalky, greyed remains of its paint,
run-off streaks, dust on top and a damp mossy foot. Painted per texel from where each texel sits on the car."""
from typing import NamedTuple

import numpy as np

from canal_kit import TEXTURE_ROOT
from kit.aged_scan import CHALK, DAMP, DUST, GRIME, RUST, RUST_DARK, moss_on_top, run_off, show_sheet
from kit.scan_sheets import Sheet, read, smooth_step

SHEET_SIZE = 2048
EDGE_VOXELS = 8_000_000
RUST_BROWN = (0.30, 0.215, 0.155)
RUST_ORANGE = (0.38, 0.25, 0.155)
RUST_UMBER = (0.19, 0.14, 0.11)
SOOT = (0.085, 0.078, 0.072)
ASH = (0.46, 0.44, 0.41)
PRIMER = (0.36, 0.27, 0.22)


class Layout(NamedTuple):
    metres: float  # what the whole sheet spans on the car
    texels: int = SHEET_SIZE
    damp_height: float = 0.45  # metres the wet foot climbs


class Finish(NamedTuple):
    paint: tuple  # the chalky colour that survives, sRGB
    kept: float  # 0..1, how much of the sheet still carries it
    seed: int
    burnt: bool = False


def _rust_base(sheet):
    """Scanned rust for grain, its colour replaced by three slow browns so the car reads as one thing."""
    grain = sheet.wood("rusty_metal_04", 0.9)
    value = grain @ np.array((0.3, 0.59, 0.11), dtype=np.float32)
    detail = np.clip(1.0 + (value - value.mean()) * 1.5, 0.6, 1.45)
    sheet.colour[:] = np.array(RUST_BROWN, dtype=np.float32)
    sheet.paint(smooth_step(sheet.noise(0.42, sheet.seed + 1, 5), 0.46, 0.66), RUST_ORANGE)
    sheet.paint(smooth_step(sheet.noise(0.3, sheet.seed + 2, 5), 0.5, 0.68) * 0.9, RUST_UMBER)
    sheet.paint(smooth_step(sheet.noise(0.05, sheet.seed + 3, 4), 0.55, 0.72) * 0.5, RUST_DARK)
    sheet.colour *= detail[:, None]
    sheet.smooth[:] = 0.22
    sheet.metal[:] = 0.12


def _remnants(sheet, finish):
    """Paint that held on: broken at three scales, favouring upright panels and pressed edges, never solid."""
    ragged = (sheet.noise(0.45, finish.seed, 3) * 0.45 + sheet.noise(0.09, finish.seed + 1, 4) * 0.35
              + sheet.noise(0.014, finish.seed + 2, 3) * 0.2)
    upright = 1.0 - smooth_step(sheet.up, 0.35, 0.95)
    ragged += upright * 0.055 + sheet.near_edges(0.045) * 0.03 - 0.03
    threshold = 0.615 - finish.kept * 0.19
    held = smooth_step(ragged, threshold, threshold + 0.035)
    chalk = sheet.noise(0.13, finish.seed + 3, 4)[:, None]
    colour = np.array(finish.paint, dtype=np.float32) * (0.86 + 0.28 * chalk)
    halo = smooth_step(ragged, threshold - 0.045, threshold) * (1.0 - held)
    sheet.paint(halo * 0.6, PRIMER)
    sheet.paint(held * 0.72, colour, smooth=0.28, metal=0.0)
    veil = smooth_step(sheet.noise(0.2, finish.seed + 4, 5), 0.45, 0.7)
    sheet.paint(veil * 0.16, finish.paint)
    pits = smooth_step(sheet.noise(0.008, finish.seed + 5, 2), 0.66, 0.74)
    sheet.paint(held * pits * 0.8, RUST)


def _scorched(sheet, finish):
    """After a fire: black soot, pale ash where the heat was worst, then a century of flash rust."""
    heat = sheet.noise(0.6, finish.seed, 4)
    sheet.paint(smooth_step(heat, 0.38, 0.6) * 0.9, SOOT, smooth=0.12, metal=0.0)
    pale = smooth_step(sheet.noise(0.22, finish.seed + 1, 5), 0.56, 0.68) * smooth_step(heat, 0.5, 0.66)
    sheet.paint(pale * 0.6, ASH)
    bloom = smooth_step(sheet.noise(0.07, finish.seed + 2, 5), 0.52, 0.66)
    sheet.paint(bloom * 0.6, RUST_ORANGE)


def _weather(sheet, finish, damp_height):
    run_off(sheet, 0.6, finish.seed + 11)
    streaks = smooth_step(sheet.noise(0.035, finish.seed + 13, 4, (1.0, 1.0, 0.08)), 0.54, 0.72)
    upright = 1.0 - smooth_step(np.abs(sheet.up), 0.4, 0.85)
    sheet.paint(streaks * upright * 0.4, GRIME)
    settled = smooth_step(sheet.up, 0.6, 0.97) * smooth_step(sheet.noise(0.11, finish.seed + 17, 5), 0.4, 0.68)
    sheet.paint(settled * 0.45, DUST)
    sheet.paint(sheet.near_edges(0.012) * 0.3, CHALK)
    low = 1.0 - smooth_step(sheet.position[:, 2] + (sheet.noise(0.14, finish.seed + 19) - 0.5) * 0.3, damp_height * 0.2,
                            damp_height)
    sheet.paint(low * 0.7, DAMP, smooth=0.2)
    moss_on_top(sheet, 0.08, finish.seed + 23)


def _normal_tiles(size, metres):
    """The rust scan's relief tiled once per metre of the atlas."""
    source = read(TEXTURE_ROOT / "rusty_metal_04" / "rusty_metal_04_normal.jpg")[..., :3]
    height, width = source.shape[:2]
    steps = np.arange(size) * metres / size
    return source[((steps * height).astype(int) % height)[:, None], ((steps * width).astype(int) % width)[None, :]]


def paint_skin(obj, slot, finish, layout):
    size = layout.texels
    albedo = np.full((size, size, 3), RUST_BROWN, dtype=np.float32)
    sheet = Sheet(slot, albedo, _normal_tiles(size, layout.metres), np.full((size, size), 0.2, np.float32),
                  np.zeros((size, size), np.float32))
    sheet.lay_on(obj, EDGE_VOXELS)
    sheet.seed = finish.seed
    _rust_base(sheet)
    if finish.burnt:
        _scorched(sheet, finish)
    else:
        _remnants(sheet, finish)
    _weather(sheet, finish, layout.damp_height)
    sheet.save()
    show_sheet(slot)
