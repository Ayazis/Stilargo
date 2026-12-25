"""Renders the decal and particle textures under Art/Textures/atmosphere.

Run: python -I Tools/Art/make_atmosphere_textures.py
Each texture is RGBA; alpha is the decal's opacity. Colours stay inside PBR-valid albedo (no pure black/white).
"""
import os

import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Art", "Textures", "atmosphere")
SIZE = 512
RNG = np.random.default_rng(7)


def value_noise(size, cells, rng):
    grid = rng.random((cells + 1, cells + 1))
    t = np.linspace(0, cells, size, endpoint=False)
    i = t.astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    a = grid[np.ix_(i, i)]
    b = grid[np.ix_(i, i + 1)]
    c = grid[np.ix_(i + 1, i)]
    d = grid[np.ix_(i + 1, i + 1)]
    fx = f[None, :]
    fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(size, rng, octaves=5, base=4):
    total = np.zeros((size, size))
    amp = 1.0
    norm = 0.0
    for octave in range(octaves):
        total += amp * value_noise(size, base * 2 ** octave, rng)
        norm += amp
        amp *= 0.5
    return total / norm


def radial(size, softness):
    y, x = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    r = np.sqrt(x * x + y * y)
    return np.clip((1 - r) / softness, 0, 1)


def save(name, rgb, alpha):
    rgba = np.dstack([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)])
    Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"))


def colour(r, g, b, shape):
    return np.dstack([np.full(shape, r), np.full(shape, g), np.full(shape, b)])


def wall_grime():
    # Dirt rising from the pavement plus rain streaks running down; image top is the top of the decal.
    shape = (SIZE, SIZE)
    rows = np.linspace(0, 1, SIZE)[:, None]
    splash = np.clip((rows - 0.55) / 0.45, 0, 1) ** 1.5
    streak_x = value_noise(SIZE, 48, RNG)[0:1, :]
    streaks = np.clip((streak_x - 0.62) * 4, 0, 1) * (1 - rows) ** 0.7 * 0.6
    noise = fbm(SIZE, RNG)
    alpha = np.clip((splash * 0.9 + streaks) * (0.5 + noise), 0, 0.85)
    edge = np.clip(np.minimum(np.linspace(0, 1, SIZE), np.linspace(1, 0, SIZE)) * 8, 0, 1)[None, :]
    save("WallGrime", colour(0.16, 0.13, 0.1, shape), alpha * edge)


def puddle():
    shape = (SIZE, SIZE)
    blob = radial(SIZE, 0.6) * fbm(SIZE, RNG, base=3)
    alpha = np.clip((blob - 0.18) * 6, 0, 1)
    save("Puddle", colour(0.08, 0.08, 0.08, shape), alpha * 0.9)


def stain():
    shape = (SIZE, SIZE)
    blob = radial(SIZE, 0.9) * fbm(SIZE, RNG, base=5)
    alpha = np.clip((blob - 0.12) * 3, 0, 0.7)
    save("Stain", colour(0.12, 0.1, 0.08, shape), alpha)


def moss():
    shape = (SIZE, SIZE)
    noise = fbm(SIZE, RNG, base=8)
    blob = radial(SIZE, 0.8)
    alpha = np.clip((noise * blob - 0.22) * 5, 0, 0.9)
    tone = fbm(SIZE, RNG, base=16)
    rgb = np.dstack([0.3 + 0.16 * tone, 0.36 + 0.18 * tone, 0.13 + 0.06 * tone])
    save("Moss", rgb, alpha)


def puff(name, r, g, b):
    shape = (SIZE // 2, SIZE // 2)
    size = SIZE // 2
    blob = radial(size, 1.0) ** 1.6 * (0.6 + 0.4 * fbm(size, RNG, base=4))
    save(name, colour(r, g, b, shape), blob)


def roof_moss():
    # Yellow-green moss cushions, darker between them, and pale lichen crusting old roof tiles in irregular patches. Moss
    # reflects 10 to 15 % of the light; darker than that it turns black by moonlight.
    noise = fbm(SIZE, RNG, base=6)
    alpha = np.clip((noise * radial(SIZE, 0.9) - 0.15) * 5, 0, 0.95)
    lichen = np.clip((fbm(SIZE, RNG, base=24) - 0.55) * 6, 0, 1)[:, :, None]
    cushions = np.clip((fbm(SIZE, np.random.default_rng(53), base=20) - 0.3) * 2.2, 0, 1)[:, :, None]
    moss_rgb = np.array([0.2, 0.24, 0.09]) + np.array([0.26, 0.28, 0.12]) * cushions
    lichen_rgb = np.array([0.56, 0.57, 0.42])
    rgb = moss_rgb * (1 - lichen) + lichen_rgb * lichen
    save("RoofMoss", rgb, alpha)


TEXTURES = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Art", "Textures")
FOOT_LENGTH, FOOT_DEPTH = 2048, 256  # pixels along the wall, and out from it (the strip's wall side is the top row)
# Each strip is stretched along its whole wall and runs on past both corners, fading out over this share of its length
# at each end, so where two strips meet at a corner they blend into one soft patch instead of ending in a hard edge.
FOOT_END_FADE = 0.12


def tileable_noise(width, height, cells, rng, octaves=4):
    """fbm that repeats seamlessly left to right (the strip tiles along the wall)."""
    total = np.zeros((height, width))
    amp, norm = 1.0, 0.0
    for octave in range(octaves):
        cx, cy = cells * 2 ** octave, max(1, cells * 2 ** octave * height // width)
        grid = rng.random((cy + 1, cx))
        grid = np.hstack([grid, grid[:, :1]])  # the last column repeats the first, so the noise wraps
        tx, ty = np.linspace(0, cx, width, endpoint=False), np.linspace(0, cy, height, endpoint=False)
        ix, iy = tx.astype(int), ty.astype(int)
        fx, fy = tx - ix, ty - iy
        fx, fy = (fx * fx * (3 - 2 * fx))[None, :], (fy * fy * (3 - 2 * fy))[:, None]
        a, b = grid[np.ix_(iy, ix)], grid[np.ix_(iy, ix + 1)]
        c, d = grid[np.ix_(iy + 1, ix)], grid[np.ix_(iy + 1, ix + 1)]
        total += amp * ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy)
        norm += amp
        amp *= 0.5
    return total / norm


def scan_band(texture_set):
    """A full-width band of a tileable CC0 scan, so it still repeats left to right at the strip's size."""
    albedo = Image.open(os.path.join(TEXTURES, texture_set, texture_set + "_albedo.jpg")).convert("RGB")
    band = albedo.crop((0, 0, albedo.width, albedo.width * FOOT_DEPTH // FOOT_LENGTH))
    return np.asarray(band.resize((FOOT_LENGTH, FOOT_DEPTH), Image.LANCZOS), dtype=np.float64) / 255


def wall_foot():
    """Dirt and moss where a wall meets the ground (one downward decal along each wall, StreetDecals): a damp dark line
    in the joint, then crisp patches of soil and moss that thin out with distance from the wall, to a ragged edge that
    varies along the wall. Colours from the CC0 scans farm_soil and rock_pitted_mossy (Poly Haven)."""
    rng = np.random.default_rng(31)
    out = np.linspace(0, 1, FOOT_DEPTH)[:, None]  # 0 at the wall, 1 at the strip's far edge
    soil = scan_band("farm_soil") * 0.45
    moss = scan_band("rock_pitted_mossy") * np.array([0.42, 0.5, 0.3])
    moss_patches = tileable_noise(FOOT_LENGTH, FOOT_DEPTH, 14, rng)
    moss_share = (np.clip((moss_patches - 0.55) * 4, 0, 0.7) * np.clip(1 - out / 0.3, 0, 1))[..., None]
    rgb = soil * (1 - moss_share) + moss * moss_share
    damp = np.clip(1 - out / 0.06, 0, 1)
    rgb *= (1 - 0.5 * damp)[..., None]
    reach = 0.45 + 0.4 * tileable_noise(FOOT_LENGTH, 1, 6, rng)  # how far out the dirt gets, varying along the wall
    grain = tileable_noise(FOOT_LENGTH, FOOT_DEPTH, 40, rng, octaves=5)
    # Solid near the wall; further out only the grain's peaks clear the rising threshold, so the dirt breaks into
    # patches instead of fading like fog.
    threshold = np.clip(out / reach, 0, 1.2)
    patches = np.clip((grain + 0.35 - threshold) * 7, 0, 1)
    # Half strength at most away from the joint: the cobbles stay visible, only darker and dirtier.
    alpha = np.clip(np.maximum(patches * (0.6 - 0.25 * out), damp * 0.85), 0, 0.85)
    along = np.linspace(0, 1, FOOT_LENGTH)[None, :]
    ends = np.clip(np.minimum(along, 1 - along) / FOOT_END_FADE, 0, 1)
    alpha *= ends * ends * (3 - 2 * ends)
    save("WallFoot", rgb, alpha)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    wall_grime()
    puddle()
    stain()
    moss()
    puff("SmokePuff", 0.62, 0.6, 0.58)
    puff("DustPuff", 0.55, 0.48, 0.38)
    roof_moss()
    wall_foot()
    print("wrote", sorted(os.listdir(OUT)))
