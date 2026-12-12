"""Makes the brick scan's mortar mask (white in the joints), for a ruin's eroded joints (kit.materials,
Weathering.eroded). Run from the repo root: python Tools/Art/make_mortar_mask.py

The scan's mortar is lighter than its bricks and the bond is regular: a bed joint is a row bright all along, a head
joint a column bright all down its course.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

FOLDER = Path("Assets/_Project/Art/Textures/brick_4")
SOURCE = FOLDER / "brick_4_albedo.jpg"
OUTPUT = FOLDER / "brick_4_mortar.png"
BED_JOINT_BRIGHTER = 0.06  # a row is a bed joint when its mean is this much above the image's mean
HEAD_JOINT_BRIGHTER = 0.08  # a column is a head joint when its mean over the course is this much above the course's
SOFTEN_PIXELS = 2


def main():
    lightness = np.asarray(Image.open(SOURCE).convert("L")).astype(np.float32) / 255.0
    mask = np.zeros_like(lightness)
    rows = lightness.mean(axis=1)
    is_bed = rows > lightness.mean() + BED_JOINT_BRIGHTER
    mask[is_bed, :] = 1.0
    for start, stop in courses(is_bed):
        band = lightness[start:stop]
        columns = band.mean(axis=0)
        mask[start:stop, columns > band.mean() + HEAD_JOINT_BRIGHTER] = 1.0
    image = Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(SOFTEN_PIXELS))
    image.save(OUTPUT)
    print(f"Wrote {OUTPUT}: {mask.mean():.0%} joint")


def courses(is_bed):
    """(start, stop) rows of every course of bricks between bed joints."""
    result, start = [], None
    for row, bed in enumerate(is_bed):
        if not bed and start is None:
            start = row
        elif bed and start is not None:
            result.append((start, row))
            start = None
    if start is not None:
        result.append((start, len(is_bed)))
    return result


if __name__ == "__main__":
    main()
