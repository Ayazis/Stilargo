"""Makes the neutral wall-paint set `room_paint` that the game tints once per room.

Usage: python -I Tools/Art/make_room_paint.py   (from the repo root)
The peeling_painted_wall scan (Poly Haven, CC0) is turned grey: intact paint near white so a tint keeps its value,
plus faint tileable fading and stains. The scan's crack net and flakes would repeat on every wall, and the walls
model their own damage: the flakes are painted out and the cracks' contrast is cut in every map.
"""
from pathlib import Path

import numpy as np
from PIL import Image

TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
SOURCE = "peeling_painted_wall"
TARGET = "room_paint"
CALMED_MAPS = ("normal.jpg", "mask.png", "height.jpg")

LUMA = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)
# The scan's paint is red and what shows under it is not: red above green and blue tells them apart (sRGB levels).
REDNESS_BARE, REDNESS_PAINT = 24.0, 36.0
PAINT_LEVEL, PAINT_CONTRAST = 208.0, 1.0
BARE_LEVEL, BARE_CONTRAST = 170.0, 1.15
DARKEST, LIGHTEST = 45.0, 232.0
FADING_CYCLES, FADING_LEVELS = 3, 6.0  # soft sun-bleached and dulled areas, cycles across the tile
STAIN_CYCLES, STAIN_LEVELS = 5, 17.0  # darkening inside a water stain
STAIN_THRESHOLD, STAIN_SOFTNESS = 0.6, 1.0  # in noise standard deviations
TIDE_LEVELS, TIDE_WIDTH = 9.0, 0.12  # the darker rim a dried water stain leaves
RUN_LEVELS = 6.0  # faint vertical runs
CRACK_CONTRAST_KEPT = 0.25
CRACK_DEPARTURE = 11.0  # grey levels off intact paint that mark a crack or a flake
BARE_PAINT_SHARE = 0.5
FLAKE_CORE_SIGMA = 9.0  # pixels: bare spots that survive this much blur are flakes, narrower ones are cracks
FLAKE_CORE_COVER = 0.93
MASK_REACH_SIGMA = 7.0  # pixels the masks grow past what was detected, so no rim is left
MASK_REACH_COVER = 0.06
MASK_FEATHER_SIGMA = 4.0
FILL_SIGMAS = (48.0, 220.0)  # pixels: the surrounding paint's value, and a wider one where that finds no paint
TRUSTED_WEIGHT = 0.02  # the least share of undamaged paint nearby that a fill is taken from
SMALLEST_DIVISOR = 1e-4
SEED = 41
JPEG_QUALITY = 95


def periodic_noise(size, cycles, rng, stretch=1.0):
    """Tileable noise of unit deviation with about `cycles` blobs across; stretch > 1 draws them out downwards."""
    rows = np.fft.fftfreq(size) * size * stretch
    columns = np.fft.rfftfreq(size) * size
    falloff = np.exp(-(rows[:, None] ** 2 + columns[None, :] ** 2) / (2.0 * cycles ** 2))
    falloff[0, 0] = 0.0
    spectrum = np.fft.rfft2(rng.standard_normal((size, size))) * falloff
    noise = np.fft.irfft2(spectrum, s=(size, size))
    return (noise / noise.std()).astype(np.float32)


def fractal_noise(size, cycles, rng, stretch=1.0):
    octaves = sum(periodic_noise(size, cycles * 2 ** i, rng, stretch) * 0.5 ** i for i in range(4))
    return octaves / octaves.std()


def smoothstep(low, high, values):
    t = np.clip((values - low) / (high - low), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def blur(values, sigma):
    """A Gaussian blur that wraps round the tile."""
    size = values.shape[0]
    rows = np.fft.fftfreq(size)
    columns = np.fft.rfftfreq(size)
    falloff = np.exp(-2.0 * (np.pi * sigma) ** 2 * (rows[:, None] ** 2 + columns[None, :] ** 2))
    return np.fft.irfft2(np.fft.rfft2(values) * falloff, s=values.shape).astype(np.float32)


def grow(mask):
    return (blur(mask.astype(np.float32), MASK_REACH_SIGMA) > MASK_REACH_COVER).astype(np.float32)


def damage_masks(albedo, grey):
    """(cracks, flakes) of the scan, each 0..1 with a soft rim."""
    bare = paint_share(albedo) < BARE_PAINT_SHARE
    flake_cores = blur(bare.astype(np.float32), FLAKE_CORE_SIGMA) > FLAKE_CORE_COVER
    flakes = grow(grow(flake_cores))
    cracks = grow(bare | (np.abs(grey - PAINT_LEVEL) > CRACK_DEPARTURE))
    return tuple(np.clip(blur(mask, MASK_FEATHER_SIGMA), 0.0, 1.0) for mask in (cracks, flakes))


def surrounding(values, damaged):
    """What the undamaged paint round each pixel would give it."""
    intact = 1.0 - np.clip(damaged * 2.0, 0.0, 1.0)
    fill = None
    for sigma in reversed(FILL_SIGMAS):
        weight = blur(intact, sigma)
        near = blur(values * intact, sigma) / np.maximum(weight, SMALLEST_DIVISOR)
        trust = smoothstep(TRUSTED_WEIGHT, TRUSTED_WEIGHT * 5.0, weight)
        fill = near if fill is None else fill + (near - fill) * trust
    return fill


def calm(values, masks):
    """One channel with the flakes replaced by paint from elsewhere in the tile and the cracks flattened."""
    cracks, flakes = masks
    damaged = np.maximum(cracks, flakes)
    fill = surrounding(values, damaged)
    flat = fill + (values - fill) * (1.0 - cracks * (1.0 - CRACK_CONTRAST_KEPT))
    elsewhere = (values.shape[0] // 2, values.shape[0] // 3)
    grain = np.roll((values - fill) * (1.0 - damaged), elsewhere, axis=(0, 1))
    return flat + (fill + grain - flat) * flakes


def calm_map(path, out, masks):
    image = Image.open(path)
    pixels = np.asarray(image, dtype=np.float32)
    channels = pixels[..., None] if pixels.ndim == 2 else pixels
    result = np.stack([calm(channels[..., k], masks) for k in range(channels.shape[2])], axis=2)
    result = np.rint(np.clip(result, 0.0, 255.0)).astype(np.uint8)
    saved = Image.fromarray(result[..., 0] if pixels.ndim == 2 else result, image.mode)
    saved.save(out, quality=JPEG_QUALITY, subsampling=0)


def paint_share(albedo):
    redness = albedo[..., 0] - (albedo[..., 1] + albedo[..., 2]) / 2.0
    return smoothstep(REDNESS_BARE, REDNESS_PAINT, redness)


def grey_paint(albedo):
    """The scan's colours as one grey channel, paint and what shows under it each set to their own level."""
    luma = albedo @ LUMA
    paint = paint_share(albedo)
    intact = PAINT_LEVEL + (luma - np.median(luma[paint > 0.99])) * PAINT_CONTRAST
    bare = BARE_LEVEL + (luma - np.median(luma[paint < 0.01])) * BARE_CONTRAST
    return bare + (intact - bare) * paint


def weather(grey, rng):
    size = grey.shape[0]
    grey = grey + fractal_noise(size, FADING_CYCLES, rng) * FADING_LEVELS
    blotch = fractal_noise(size, STAIN_CYCLES, rng)
    grey -= smoothstep(STAIN_THRESHOLD, STAIN_THRESHOLD + STAIN_SOFTNESS, blotch) * STAIN_LEVELS
    grey -= np.exp(-((blotch - STAIN_THRESHOLD - TIDE_WIDTH) / TIDE_WIDTH) ** 2) * TIDE_LEVELS
    runs = fractal_noise(size, STAIN_CYCLES * 4, rng, stretch=8.0)
    grey -= smoothstep(0.8, 2.2, runs) * RUN_LEVELS
    return np.clip(grey, DARKEST, LIGHTEST)


def main():
    source = TEXTURE_ROOT / SOURCE
    target = TEXTURE_ROOT / TARGET
    target.mkdir(exist_ok=True)
    albedo = np.asarray(Image.open(source / f"{SOURCE}_albedo.jpg").convert("RGB"), dtype=np.float32)
    scanned = grey_paint(albedo)
    masks = damage_masks(albedo, scanned)
    grey = weather(calm(scanned, masks), np.random.default_rng(SEED))
    channel = Image.fromarray(np.rint(grey).astype(np.uint8), "L")
    out = target / f"{TARGET}_albedo.jpg"
    Image.merge("RGB", (channel, channel, channel)).save(out, quality=JPEG_QUALITY, subsampling=0)
    for suffix in CALMED_MAPS:
        calm_map(source / f"{SOURCE}_{suffix}", target / f"{TARGET}_{suffix}", masks)
    print(out, channel.size, "median", float(np.median(grey)))


if __name__ == "__main__":
    main()
