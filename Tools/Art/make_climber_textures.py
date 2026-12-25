"""Grades the climber patches' own textures from the ivy's, bright enough to read at blue hour.

climber_mass and climber_cards (same maps and layout as ivy_mass and ivy_cards, which stay as they are for the House 1
ruin): the albedo is lifted to a mean linear luminance of Boston ivy, broken into light yellow-green and deep clumps;
the other maps are copied. climber_cards_bronze is the same set with the albedo turned red-bronze.
Run headless from the repo root, after make_ivy_cards.py and make_ivy_mass_texture.py:
    blender --background --factory-startup --python Tools/Art/make_climber_textures.py
"""
import shutil
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np

TEXTURES = Path(__file__).resolve().parents[2] / "Assets" / "_Project" / "Art" / "Textures"
LUMINANCE = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)
VISIBLE_ALPHA = 0.45
BRIGHTEST = 0.55  # linear: no leaf turns white in the sun
JPEG_QUALITY = 92
SEED = 83
# Linear chromaticities, each scaled to luminance 1 before use.
LIT_LEAF = (0.098, 0.19, 0.032)  # yellow-green, the outer leaves
DEEP_LEAF = (0.032, 0.115, 0.055)  # blue-green, in the depth
BRONZE_LIT = (0.34, 0.095, 0.028)
BRONZE_DEEP = (0.22, 0.038, 0.035)
RED_RATIO = 1.15  # a texel this much redder than green is a turned leaf or a stem: it keeps its hue
NORMALISING_STEPS = 6


@dataclass(frozen=True)
class Grade:
    """mean: target linear luminance of the visible texels; contrast: power on a texel's own brightness;
    clumps: waves of light and dark across the texture, coarse and fine; strength: how far they go (1 = black to
    double); chroma: (lit, deep) colours and how far a texel moves towards them."""

    mean: float
    contrast: float
    clumps: tuple
    strength: float
    lit: tuple
    deep: tuple
    recolour: float
    keeps_red: bool = True


MASS = Grade(mean=0.122, contrast=1.15, clumps=(6, 13), strength=0.6, lit=LIT_LEAF, deep=DEEP_LEAF, recolour=0.75)
CARDS = Grade(mean=0.145, contrast=1.1, clumps=(9, 19), strength=0.45, lit=LIT_LEAF, deep=DEEP_LEAF, recolour=0.7)
BRONZE = Grade(mean=0.11, contrast=1.1, clumps=(9, 19), strength=0.4, lit=BRONZE_LIT, deep=BRONZE_DEEP,
               recolour=1.0, keeps_red=False)


def to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0.0), 1 / 2.4) - 0.055)


def tiling_noise(size, waves, rng):
    """Smooth value noise in -1..1 that wraps at the texture's edges."""
    lattice = rng.uniform(-1.0, 1.0, (waves, waves)).astype(np.float32)
    at = np.arange(size, dtype=np.float32) * waves / size
    low = at.astype(int)
    t = at - low
    t = t * t * (3 - 2 * t)
    high = (low + 1) % waves
    rows = lattice[low] * (1 - t)[:, None] + lattice[high] * t[:, None]
    return rows[:, low] * (1 - t) + rows[:, high] * t


def unit_chroma(colour):
    colour = np.array(colour, dtype=np.float32)
    return colour / (colour @ LUMINANCE)


def graded(linear, visible, grade):
    """The albedo (linear RGB) lit and shaded in clumps and recoloured, its visible mean luminance at grade.mean."""
    rng = np.random.default_rng(SEED)
    size = linear.shape[0]
    coarse, fine = (tiling_noise(size, waves, rng) for waves in grade.clumps)
    clump = np.clip((coarse + 0.5 * fine) / 1.1, -1.0, 1.0)
    luminance = np.maximum(linear @ LUMINANCE, 1e-4)
    own = luminance / luminance[visible].mean()
    shaped = own ** grade.contrast * (1.0 + grade.strength * clump)
    light = np.clip(0.5 + 0.7 * clump + 0.35 * (own - 1.0), 0.0, 1.0)[..., None]
    target = unit_chroma(grade.deep) * (1 - light) + unit_chroma(grade.lit) * light
    chroma = linear / luminance[..., None]
    amount = np.full(luminance.shape, grade.recolour, dtype=np.float32)
    if grade.keeps_red:
        amount[linear[..., 0] > linear[..., 1] * RED_RATIO] = 0.0
    chroma = chroma + (target - chroma) * amount[..., None]
    result = chroma * shaped[..., None]
    gain = grade.mean
    for _ in range(NORMALISING_STEPS):
        mean = (np.clip(result * gain, 0.0, BRIGHTEST) @ LUMINANCE)[visible].mean()
        gain *= grade.mean / mean
    return np.clip(result * gain, 0.0, BRIGHTEST)


def load(path):
    image = bpy.data.images.load(str(path), check_existing=False)
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)


def save(path, rgba):
    height, width = rgba.shape[:2]
    image = bpy.data.images.new(path.stem, width, height, alpha=True)
    image.pixels.foreach_set(np.ascontiguousarray(rgba, dtype=np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "JPEG" if path.suffix == ".jpg" else "PNG"
    image.save(quality=JPEG_QUALITY)
    bpy.data.images.remove(image)


def grade_albedo(source, output, grade):
    rgba = load(source)
    linear = to_linear(rgba[..., :3])
    visible = rgba[..., 3] > VISIBLE_ALPHA
    result = graded(linear, visible, grade)
    output.parent.mkdir(parents=True, exist_ok=True)
    save(output, np.dstack([to_srgb(result), rgba[..., 3]]))
    written = load(output)
    measured = to_linear(written[..., :3]) @ LUMINANCE
    low, high = np.percentile(measured[visible], (10, 90))
    print(f"MEASURED {output.name}: mean linear luminance {measured[visible].mean():.3f} "
          f"(source {(linear @ LUMINANCE)[visible].mean():.3f}), 10th..90th percentile {low:.3f}..{high:.3f}")


def copy_maps(source_name, name):
    for path in (TEXTURES / source_name).iterdir():
        if path.suffix != ".meta" and not path.stem.endswith("_albedo"):
            shutil.copyfile(path, TEXTURES / name / path.name.replace(source_name, name))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for source, name, extension, grade in (("ivy_mass", "climber_mass", ".jpg", MASS),
                                           ("ivy_cards", "climber_cards", ".png", CARDS)):
        grade_albedo(TEXTURES / source / f"{source}_albedo{extension}",
                     TEXTURES / name / f"{name}_albedo{extension}", grade)
        copy_maps(source, name)
    grade_albedo(TEXTURES / "ivy_cards" / "ivy_cards_albedo.png",
                 TEXTURES / "climber_cards_bronze" / "climber_cards_bronze_albedo.png", BRONZE)
    copy_maps("ivy_cards", "climber_cards_bronze")  # Unity's cut-out loader wants a whole set


if __name__ == "__main__":
    main()
