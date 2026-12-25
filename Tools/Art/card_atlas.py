"""Shared steps of the alpha-card atlas renderers (make_leaf_cards.py, make_wheat_cards.py).

An atlas is rendered in Cycles as flat emission, once per pass (albedo, normal, ...), into 32-bit EXRs; the passes are
then turned into the PNG set Unity loads: <name>_albedo.png (sRGB colour, alpha = coverage, colour pushed out into the
transparent texels), <name>_normal.png (tangent space) and <name>_mask.png (HDRP mask map: metallic, AO, detail mask,
smoothness).
"""
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np

TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
SCRATCH_ROOT = Path("Builds")
COVERED = 0.5  # texels with more coverage than this count as part of a card's shape when dilating
NO_COVERAGE = 1e-4
FLAT_NORMAL = (0.5, 0.5, 1.0)


@dataclass(frozen=True)
class CardGrid:
    """A card atlas of equal cells, shared by the script that renders it and the one that maps cards onto it.

    Cells are (column, row) from the bottom left. Every card grows from the middle of its cell's foot.
    """
    columns: int
    rows: int
    twig_cells: tuple  # near cards: a twig with separate leaves
    bough_cells: tuple  # far cards: a whole bough


PLANE_LEAF_GRID = CardGrid(columns=3, rows=2, twig_cells=((0, 0), (1, 0), (2, 0), (0, 1)),
                           bough_cells=((1, 1), (2, 1)))
# The ash and birch atlases (make_woods_textures.py) are laid out like the plane's.
ASH_LEAF_GRID = BIRCH_LEAF_GRID = PLANE_LEAF_GRID


def script_argument(flag):
    """The value after `flag` among the arguments after Blender's `--`, or None."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return args[args.index(flag) + 1] if flag in args else None


def output_folder(name):
    """Assets/_Project/Art/Textures/<name>, or the folder given with -- --output <folder> (for trial renders)."""
    folder = script_argument("--output")
    return Path(folder).resolve() if folder is not None else (TEXTURE_ROOT / name).resolve()


def preview_folder():
    """The folder given with -- --preview <folder> for review images, or None."""
    folder = script_argument("--preview")
    return Path(folder).resolve() if folder is not None else None


def scratch_folder(name):
    """Where the intermediate EXRs go: Builds/<name>_tmp (git-ignored)."""
    folder = (SCRATCH_ROOT / f"{name}_tmp").resolve()
    folder.mkdir(parents=True, exist_ok=True)
    return folder


def render(path_exr):
    scene = bpy.context.scene
    scene.render.filepath = str(path_exr)
    bpy.ops.render.render(write_still=True)


def read_exr(path):
    image = bpy.data.images.load(str(path))
    pixels = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return pixels.reshape(image.size[1], image.size[0], 4)


def save_png(pixels, path):
    """Writes 0..1 values as they are (no colour transform), bottom row first like Blender's pixel buffer."""
    height, width = pixels.shape[:2]
    image = bpy.data.images.new(path.stem, width, height, alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.clip(pixels, 0, 1).astype(np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()


def save_jpg(pixels, path, quality=95):
    """Writes the RGB of 0..1 values as they are (no colour transform), bottom row first, as a JPEG."""
    height, width = pixels.shape[:2]
    rgba = np.dstack([pixels[..., :3], np.ones((height, width), dtype=np.float32)])
    image = bpy.data.images.new(path.stem, width, height, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "JPEG"
    image.save(quality=quality)


def linear_to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 0), 1 / 2.4) - 0.055)


def unpremultiply(rgba, empty_value):
    """The render's colour is premultiplied by coverage; texels with none get `empty_value`."""
    alpha = rgba[..., 3:4]
    return np.where(alpha > NO_COVERAGE, rgba[..., :3] / np.maximum(alpha, NO_COVERAGE), empty_value)


def dilate(rgb, alpha, steps):
    """Pushes the card colours into the transparent texels, so mipmaps don't bleed a dark halo round the shapes."""
    weight = (alpha > COVERED).astype(np.float32)
    colour = rgb * weight[..., None]
    for _ in range(steps):
        grown_colour = sum(np.roll(np.roll(colour, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        grown_weight = sum(np.roll(np.roll(weight, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        empty = weight == 0
        filled = empty & (grown_weight > 0)
        colour[filled] = grown_colour[filled] / grown_weight[filled][:, None]
        weight[filled] = 1.0
    mean = rgb[alpha > COVERED].mean(axis=0)
    colour[weight == 0] = mean
    return colour


def save_albedo(albedo_render, path, dilate_steps):
    alpha = albedo_render[..., 3]
    rgb = dilate(linear_to_srgb(unpremultiply(albedo_render, 0.0)), alpha, dilate_steps)
    save_png(np.dstack([rgb, alpha]), path)


def save_normal(normal_render, path):
    flat = np.array(FLAT_NORMAL, dtype=np.float32)
    normal = unpremultiply(normal_render, flat)
    save_png(np.dstack([normal, np.ones_like(normal_render[..., 3])]), path)


def save_mask(occlusion, smoothness, path):
    """HDRP mask map: metallic 0, ambient occlusion, detail mask 1, smoothness."""
    ones = np.ones_like(occlusion)
    save_png(np.dstack([np.zeros_like(occlusion), occlusion, ones, np.full_like(occlusion, smoothness)]), path)
