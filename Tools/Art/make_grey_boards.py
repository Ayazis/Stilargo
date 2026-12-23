"""Makes `grey_boards`, a silver-grey brightening of the wood_planks_grey scan (Poly Haven, CC0).

Usage: python -I Tools/Art/make_grey_boards.py   (from the repo root)
The scan is far darker than the concept's boards and a tint can only darken, so its albedo is lifted here; the normal,
mask and height maps fit unchanged.
"""
import shutil
from pathlib import Path

import numpy as np
from PIL import Image

TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
SOURCE = "wood_planks_grey"
TARGET = "grey_boards"
UNCHANGED_MAPS = ("normal.jpg", "mask.png", "height.jpg")

LUMA = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)
TARGET_MEAN_LINEAR = 0.165  # about sRGB 113: weathered silver-grey wood
KEPT_COLOUR = 0.6  # share of the scan's own warmth that stays
SHOULDER = 0.45  # linear level above which highlights are compressed instead of clipping
LIGHTEST_LINEAR = 0.75
JPEG_QUALITY = 95


def to_linear(srgb):
    return np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4)


def to_srgb(linear):
    return np.where(linear <= 0.0031308, linear * 12.92, 1.055 * linear ** (1.0 / 2.4) - 0.055)


def brighten(linear):
    """Lifts the mean to TARGET_MEAN_LINEAR with a soft shoulder, and pulls the colour towards grey."""
    grey = (linear @ LUMA)[..., None]
    silvered = grey + (linear - grey) * KEPT_COLOUR
    lifted = silvered * (TARGET_MEAN_LINEAR / grey.mean())
    headroom = LIGHTEST_LINEAR - SHOULDER
    compressed = SHOULDER + headroom * np.tanh((lifted - SHOULDER) / headroom)
    return np.where(lifted > SHOULDER, compressed, lifted)


def main():
    source = TEXTURE_ROOT / SOURCE
    target = TEXTURE_ROOT / TARGET
    target.mkdir(exist_ok=True)
    albedo = np.asarray(Image.open(source / f"{SOURCE}_albedo.jpg").convert("RGB"), dtype=np.float32) / 255.0
    boards = np.rint(to_srgb(brighten(to_linear(albedo))) * 255.0).astype(np.uint8)
    out = target / f"{TARGET}_albedo.jpg"
    Image.fromarray(boards, "RGB").save(out, quality=JPEG_QUALITY, subsampling=0)
    for suffix in UNCHANGED_MAPS:
        shutil.copyfile(source / f"{SOURCE}_{suffix}", target / f"{TARGET}_{suffix}")
    print(out, boards.shape[:2], "mean sRGB", boards.mean(axis=(0, 1)).round())


if __name__ == "__main__":
    main()
