"""The one painted sheet of the tarp shelter: washed-out canvas, stained and streaked, and a faded blanket.

The sheet is shared by zones along v: the long back of the roof (ridge at its bottom), the awning, the sewn-on
patches, the blanket."""
import numpy as np

from remains_loot_painted import slot_for
from remains_rooms_sheets import SIZE, blend, save_sheet, tiling_noise

BACK_ZONE = (0.0, 0.55)
AWNING_ZONE = (0.56, 0.77)
PATCH_ZONE = (0.78, 0.86)
BLANKET_ZONE = (0.87, 1.0)

CANVAS = (0.45, 0.41, 0.34)
BLEACHED = (0.53, 0.50, 0.43)
STAIN = (0.30, 0.25, 0.18)
PATCH = (0.37, 0.32, 0.25)
MILDEW = (0.25, 0.25, 0.19)
BLANKET = (0.32, 0.26, 0.23)
BLANKET_STRIPE = (0.46, 0.41, 0.32)
SHADE_STEPS = 256
STRIPES = ((0.12, 0.2), (0.8, 0.88))


def _grain():
    """A fine speckle, so the cloth keeps a surface; a scanned weave turns into a check at this size."""
    return 0.9 + 0.12 * tiling_noise(341, 19) + 0.08 * tiling_noise(97, 20)


def _down_the_roof(v, zone):
    """0 at the ridge to 1 at the hem, inside a zone; 0 elsewhere."""
    low, high = zone
    return np.where((v >= low) & (v <= high), (v - low) / (high - low), 0.0)


def _shading(shade, zone):
    """`shade(u, down)` spread over a zone of the sheet, and 1 everywhere else."""
    steps = np.linspace(0.0, 1.0, SHADE_STEPS)
    coarse = np.array([[shade(u, down) for u in steps] for down in steps], dtype=np.float32)
    low, high = (round(edge * SIZE) for edge in zone)
    rows = np.linspace(0, SHADE_STEPS - 1, high - low).round().astype(int)
    columns = np.linspace(0, SHADE_STEPS - 1, SIZE).round().astype(int)
    tone = np.ones((SIZE, SIZE), dtype=np.float32)
    tone[low:high] = coarse[rows[:, None], columns]
    return tone


def paint_canvas(shades):
    """Writes the sheet and returns its slot; `shades` is (zone, shade(u, down)) pairs that darken the creases."""
    v = np.repeat(((np.arange(SIZE, dtype=np.float32) + 0.5) / SIZE)[:, None], SIZE, axis=1)
    base = np.zeros((SIZE, SIZE, 3), dtype=np.float32) + np.asarray(CANVAS, dtype=np.float32)
    fall = _down_the_roof(v, BACK_ZONE) + _down_the_roof(v, AWNING_ZONE)
    base = blend(base, (1.0 - fall * 2.2) * (v < BLANKET_ZONE[0]) * 0.7, BLEACHED)
    stains = np.clip((tiling_noise(6, 11) + 0.35 * tiling_noise(29, 12) - 0.72) * 2.6, 0.0, 1.0)
    base = blend(base, stains * 0.55, STAIN)
    tide = np.clip(1.0 - np.abs(tiling_noise(5, 13) + 0.2 * tiling_noise(41, 14) - 0.66) * 30.0, 0.0, 1.0)
    base = blend(base, tide * 0.45, STAIN)
    streaks = np.repeat(tiling_noise(64, 15)[:1], SIZE, axis=0)
    base = blend(base, np.clip(streaks - 0.55, 0.0, 1.0) * fall * 1.4, STAIN)
    damp = np.clip((fall - 0.68) * 3.0 + (tiling_noise(23, 16) - 0.5) * 1.2, 0.0, 1.0) * (fall > 0.4)
    base = blend(base, damp * 0.45, MILDEW)
    patch = (v >= PATCH_ZONE[0] - 0.005) & (v <= PATCH_ZONE[1] + 0.005)
    base = blend(base, patch * 0.85, PATCH)
    base = _blanket(base, v)
    base *= (_grain() * (0.93 + 0.14 * tiling_noise(9, 17)))[..., None]
    for zone, shade in shades:
        base *= _shading(shade, zone)[..., None]
    slot = slot_for("TarpCanvas")
    save_sheet(slot, base, 0.08)
    return slot


def _blanket(base, v):
    rows = v >= BLANKET_ZONE[0] - 0.01
    across = np.repeat(((np.arange(SIZE, dtype=np.float32) + 0.5) / SIZE)[None, :], SIZE, axis=0)
    cloth = np.zeros_like(base) + np.asarray(BLANKET, dtype=np.float32)
    for low, high in STRIPES:
        cloth = blend(cloth, ((across > low) & (across < high)) * 0.8, BLANKET_STRIPE)
    worn = np.clip((tiling_noise(11, 18) - 0.55) * 2.5, 0.0, 1.0)
    cloth = blend(cloth, worn * 0.55, STAIN)
    return np.where(rows[..., None], cloth, base)
