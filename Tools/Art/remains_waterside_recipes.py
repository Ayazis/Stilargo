"""Ageing for the waterside scans that must keep their own grain: the shared WOOD recipe swaps it for grey boards,
which turns a stump or a cask into a lump of rock."""
import numpy as np

from kit.aged_scan import bleach, moss_on_top, run_off, rust, settle
from kit.scan_sheets import smooth_step

SAWN_WOOD = (0.52, 0.44, 0.31)
GROWTH_RING = (0.27, 0.2, 0.13)
ROOT_BARK = (0.47, 0.39, 0.28)
RING_SPACING = 0.055  # metres


def wet_wood(sheet, damage):
    sheet.grey(0.25)
    sheet.tone((0.86, 0.82, 0.76))
    sheet.smooth *= 0.6
    settle(sheet, grime=0.3, dust=0.12, damp=0.4, damp_height=0.14)
    moss_on_top(sheet, 0.16 * damage, sheet.seed + 31)


def old_cask(sheet, damage):
    bleach(sheet, 0.12)
    run_off(sheet, 0.3, sheet.seed + 5)
    wet_wood(sheet, damage)


def pick_left_out(sheet, damage):
    sheet.grey(0.3)
    sheet.tone((0.74, 0.62, 0.48))
    rust(sheet, 0.08 + 0.2 * damage, 0.4, sheet.seed + 11)
    settle(sheet, grime=0.5, dust=0.2, damp=0.3, damp_height=0.05)


def sawn_stump(sheet, damage):
    """The felling cut shows its growth rings, which is what tells a stump from a boulder."""
    wet_wood(sheet, damage)
    height = sheet.position[:, 2]
    top = smooth_step(sheet.up, 0.72, 0.9) * smooth_step(height, height.max() - 0.14, height.max() - 0.08)
    centre = (sheet.position[:, :2] * top[:, None]).sum(axis=0) / max(float(top.sum()), 1.0)
    radius = np.linalg.norm(sheet.position[:, :2] - centre, axis=1) + (sheet.noise(0.09, 5) - 0.5) * 0.06
    sheet.paint(top * 0.9, SAWN_WOOD, smooth=0.1)
    sheet.paint(top * smooth_step(np.sin(radius * (2.0 * np.pi / RING_SPACING)), 0.3, 0.75) * 0.8, GROWTH_RING)
    checks = 1.0 - smooth_step(np.abs(sheet.noise(0.07, 9, 3) - 0.5), 0.004, 0.016)
    sheet.paint(top * checks, GROWTH_RING)


def bare_roots(sheet, damage):
    """The roots stand out pale against the dark litter they lie in."""
    sheet.grey(0.2)
    settle(sheet, grime=0.25, dust=0.1, damp=0.2, damp_height=0.03)
    raised = smooth_step(sheet.position[:, 2], 0.012, 0.048)
    sheet.paint(raised * 0.8, ROOT_BARK, smooth=0.1)
    moss_on_top(sheet, 0.1 * damage, sheet.seed + 31)
