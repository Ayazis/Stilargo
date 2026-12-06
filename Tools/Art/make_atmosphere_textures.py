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
    rgb = np.dstack([0.12 + 0.08 * tone, 0.18 + 0.1 * tone, 0.06 + 0.03 * tone])
    save("Moss", rgb, alpha)


def puff(name, r, g, b):
    shape = (SIZE // 2, SIZE // 2)
    size = SIZE // 2
    blob = radial(size, 1.0) ** 1.6 * (0.6 + 0.4 * fbm(size, RNG, base=4))
    save(name, colour(r, g, b, shape), blob)


def roof_moss():
    # Dark olive moss and pale lichen crusting old roof tiles in irregular patches.
    noise = fbm(SIZE, RNG, base=6)
    alpha = np.clip((noise * radial(SIZE, 0.9) - 0.15) * 5, 0, 0.95)
    lichen = np.clip((fbm(SIZE, RNG, base=24) - 0.55) * 6, 0, 1)[:, :, None]
    moss_rgb = np.array([0.16, 0.19, 0.08])
    lichen_rgb = np.array([0.45, 0.46, 0.34])
    rgb = moss_rgb * (1 - lichen) + lichen_rgb * lichen
    save("RoofMoss", rgb, alpha)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    wall_grime()
    puddle()
    stain()
    moss()
    puff("SmokePuff", 0.62, 0.6, 0.58)
    puff("DustPuff", 0.55, 0.48, 0.38)
    roof_moss()
    print("wrote", sorted(os.listdir(OUT)))
