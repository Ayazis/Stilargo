"""Makes the textures of the self-sown ash and birch (woods_trees.py), all from CC0 or public-domain sources under
Tools/Art/Sources.

`ash_leaf_cards`: pinnate leaves, narrow toothed leaflets (ambientCG LeafSet013) in pairs along a stalk.
`birch_leaf_cards`: a photographed hanging birch twig (Wikimedia Commons, public domain), keyed off its white ground.
Both are laid out like the plane's atlas (card_atlas.PLANE_LEAF_GRID): four twigs for the near cards, two whole boughs
for the far ones, and are brought to a set mean brightness.
`bark_birch` (TextureCan wood_0027) and `bark_ash` (ambientCG Bark007): the scans packed into the sets Unity loads.

Run headless from the repo root (--output renders one trial set elsewhere, with --atlas <name>):
    blender --background --factory-startup --python Tools/Art/make_woods_textures.py -- [--atlas <name>]
"""
import sys
from dataclasses import dataclass
from pathlib import Path

import numpy as np

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402
import make_leaf_cards as cards  # noqa: E402

rng = cards.rng

SOURCES = Path("Tools/Art/Sources").resolve()
ASH_SCAN = SOURCES / "LeafSet013" / "LeafSet013_2K-JPG"
# (u0, v0, u1, v1) of the leaflets in the scan, stalk at the foot; the spotted one is the turned leaf.
ASH_ISLANDS = ((0.191, 0.203, 0.266, 0.828), (0.332, 0.141, 0.418, 0.891), (0.504, 0.133, 0.59, 0.859),
               (0.691, 0.156, 0.773, 0.867))
ASH_SPOTTED_ISLAND = (0.867, 0.102, 0.957, 0.906)
ASH_SCAN_ASPECT = 2.0
BIRCH_PHOTO = SOURCES / "commons_birch_twig" / "commons_birch_twig.jpg"
BIRCH_STEM_ACROSS = 0.42  # where the twig's stalk is across the photo
# Darkness below the white ground at which the key starts and is fully opaque.
KEY_RANGE = (0.35, 0.65)
KEY_FRINGE_TEXELS = 9
SOLID_DARKNESS = 0.75  # darker than this against the white ground, a texel is leaf through and through
BIRCH_PHOTO_CONTRAST = 0.6  # brightening the dark photo this much would turn its noise into speckles
BIRCH_PHOTO_LUMINANCE = 0.2
# Hue, saturation, value for Blender's Hue/Saturation node.
ASH_GREEN = (0.5, 0.95, 1.0)
ASH_TURNED = (0.47, 0.95, 1.2)
BIRCH_GREEN = None
BIRCH_TURNED = (0.465, 1.05, 1.45)
STALK_TINT = (1.35, 1.3, 0.8, 1.0)
# Mean linear luminance of the covered texels; the plane's atlas measures 0.19.
TARGET_LUMINANCE = {"ash_leaf_cards": 0.19, "birch_leaf_cards": 0.2}
LUMINANCE_WEIGHTS = (0.2126, 0.7152, 0.0722)
LUMINANCE_PASSES = 3  # brightening clips a few texels, so the scale is applied again

ATLAS_UNITS = 3.0
LEAF_SMOOTHNESS = 0.32


@dataclass(frozen=True)
class TwigStyle:
    value: float  # light or dark: multiplies every leaf's colour
    turned_share: float  # leaves that have gone yellow


TWIG_STYLES = (TwigStyle(1.18, 0.05), TwigStyle(1.0, 0.08), TwigStyle(0.82, 0.02), TwigStyle(1.08, 0.35))
BOUGH_STYLES = (TwigStyle(1.08, 0.08), TwigStyle(0.9, 0.05))


@dataclass(frozen=True)
class Foliage:
    green: object  # leaf materials
    turned: object
    twig: object
    photo_width: float = 1.0  # share of the square the birch photo takes across

    def pick(self, style):
        return self.turned if rng.random() < style.turned_share else self.green


def leaf_tint(style, layer):
    """Lower leaves sit in the upper ones' shade."""
    shade = style.value * (0.74 + 0.32 * layer) * rng.uniform(0.9, 1.08)
    return (shade * rng.uniform(0.94, 1.06), shade, shade * rng.uniform(0.8, 1.05), 1.0)


def side_of(k):
    return 1 if k % 2 else -1


# ---------------------------------------------------------------- ash

ASH_PAIRS = 4
ASH_LEAFLET = 0.42  # leaflet length against the whole leaf's
ASH_STALK_WIDTH = 0.009
ASH_TWIG_LEAVES = 7
ASH_TWIG_LEAF_LENGTH = 0.5
ASH_BOUGH_SHOOTS = 7
ASH_BOUGH_LEAVES = 5
ASH_BOUGH_LEAF_LENGTH = 0.27


def ash_leaflet(foliage, style, base, direction, length, layer):
    material = foliage.pick(style)
    island = ASH_SPOTTED_ISLAND if material is foliage.turned else rng.choice(ASH_ISLANDS)
    return cards.folded_leaf(material, island, base, direction, length, lift=0.01 + 0.07 * layer,
                             tint=leaf_tint(style, layer), fold=rng.uniform(0.05, 0.3), scan_aspect=ASH_SCAN_ASPECT)


def ash_leaf(foliage, style, base, heading, length):
    """One compound leaf: leaflets in pairs along a stalk and one at its end."""
    stalk = cards.curve(base, tuple(heading), length * 0.72, rng.uniform(-0.5, 0.5))
    parts = [cards.ribbon(foliage.twig, stalk, ASH_STALK_WIDTH, STALK_TINT)]
    layer = rng.random()
    for k in range(ASH_PAIRS):
        point, along = cards.along(stalk, 0.2 + 0.72 * k / ASH_PAIRS)
        for side in (-1, 1):
            direction = cards.turned(along, side * rng.uniform(42, 68))
            size = length * ASH_LEAFLET * rng.uniform(0.8, 1.1)
            parts.append(ash_leaflet(foliage, style, tuple(point), direction, size, layer))
    tip, along = cards.along(stalk, 1.0)
    parts.append(ash_leaflet(foliage, style, tuple(tip), along, length * ASH_LEAFLET, layer))
    return parts


def ash_shoot(foliage, style, start, direction, length, count, leaf_length):
    """A shoot with compound leaves standing off it on alternate sides and one leading it."""
    stem = cards.curve(start, direction, length, rng.uniform(-0.5, 0.5))
    parts = [cards.ribbon(foliage.twig, stem, cards.TWIG_WIDTH, cards.STALK_TINT)]
    for k in range(count - 1):
        base, heading = cards.along(stem, 0.22 + 0.75 * k / (count - 1))
        out = cards.turned(heading, side_of(k) * rng.uniform(38, 70))
        parts += ash_leaf(foliage, style, tuple(base), out, leaf_length * rng.uniform(0.8, 1.15))
    tip, heading = cards.along(stem, 1.0)
    return parts + ash_leaf(foliage, style, tuple(tip), heading, leaf_length)


def ash_twig(foliage, style):
    return ash_shoot(foliage, style, (0.0, 0.0), (rng.uniform(-0.1, 0.1), 1.0), 0.9, ASH_TWIG_LEAVES,
                     ASH_TWIG_LEAF_LENGTH)


def ash_bough(foliage, style):
    """A whole bough seen from above: shoots fanning off a leading branch, sky between them."""
    spine = cards.curve((0.0, 0.0), (rng.uniform(-0.1, 0.1), 1.0), 0.85, rng.uniform(-0.25, 0.25))
    parts = [cards.ribbon(foliage.twig, spine, cards.TWIG_WIDTH * 1.5, cards.STALK_TINT)]
    for k in range(ASH_BOUGH_SHOOTS - 1):
        base, heading = cards.along(spine, 0.15 + 0.75 * (k // 2) / (ASH_BOUGH_SHOOTS // 2 - 1))
        direction = tuple(cards.turned(heading, side_of(k) * rng.uniform(45, 70)))
        parts += ash_shoot(foliage, style, tuple(base), direction, rng.uniform(0.36, 0.48), ASH_BOUGH_LEAVES,
                           ASH_BOUGH_LEAF_LENGTH)
    tip, heading = cards.along(spine, 0.9)
    return parts + ash_shoot(foliage, style, tuple(tip), tuple(heading), 0.28, ASH_BOUGH_LEAVES, ASH_BOUGH_LEAF_LENGTH)


# ---------------------------------------------------------------- birch

BIRCH_STALK_WIDTH = 0.018
BIRCH_TWIG_HANGS = 6
BIRCH_TWIG_HANG_LENGTH = (0.62, 0.85)
BIRCH_BOUGH_HANGS = 21
BIRCH_BOUGH_HANG_LENGTH = (0.45, 0.62)


def birch_hang(foliage, style, base, direction, length):
    """One photographed twig from `base` along `direction`, mirrored half of the time."""
    layer = rng.random()
    photo_width = foliage.photo_width
    island = ((1 - photo_width) / 2, 0.0, (1 + photo_width) / 2, 1.0)
    if rng.random() < 0.5:
        island = (island[2], island[1], island[0], island[3])  # swapped left and right
    return cards.folded_leaf(foliage.pick(style), island, base, direction, length, lift=0.01 + 0.09 * layer,
                             tint=leaf_tint(style, layer), fold=rng.uniform(0.02, 0.1), midrib=BIRCH_STEM_ACROSS)


def birch_spray(foliage, style, hangs, lengths, spread):
    """A leading twig with hanging twigs fanned off it, staying close to its line."""
    spine = cards.curve((0.0, 0.0), (rng.uniform(-0.1, 0.1), 1.0), 0.6, rng.uniform(-0.35, 0.35))
    parts = [cards.ribbon(foliage.twig, spine, BIRCH_STALK_WIDTH, cards.STALK_TINT)]
    for k in range(hangs - 1):
        base, heading = cards.along(spine, 0.75 * k / (hangs - 1))
        direction = tuple(cards.turned(heading, side_of(k) * rng.uniform(*spread)))
        parts.append(birch_hang(foliage, style, tuple(base), direction, rng.uniform(*lengths)))
    tip, heading = cards.along(spine, 0.8)
    return parts + [birch_hang(foliage, style, tuple(tip), tuple(heading), lengths[1])]


def birch_twig(foliage, style):
    return birch_spray(foliage, style, BIRCH_TWIG_HANGS, BIRCH_TWIG_HANG_LENGTH, (18, 34))


def birch_bough(foliage, style):
    return birch_spray(foliage, style, BIRCH_BOUGH_HANGS, BIRCH_BOUGH_HANG_LENGTH, (25, 68))


def read_pixels(path):
    """An image file as 0..1 RGBA, bottom row first, with its colours as stored."""
    image = cards.bpy.data.images.load(str(path))
    image.colorspace_settings.name = "Non-Color"
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return pixels.reshape(height, width, 4)


def to_linear(colour):
    return np.where(colour <= 0.04045, colour / 12.92, np.power((colour + 0.055) / 1.055, 2.4))


def brightened(rgb, weight, target):
    """sRGB colours scaled in linear light until their `weight`ed mean luminance is `target`."""
    linear = to_linear(rgb)
    for _ in range(LUMINANCE_PASSES):
        mean = float(np.average(linear @ np.array(LUMINANCE_WEIGHTS), weights=weight))
        linear = np.clip(linear * target / mean, 0.0, 1.0)
    return atlas.linear_to_srgb(linear).astype(np.float32)


def key_birch_photo():
    """Cuts the twig off its white ground, stands it stalk down in a square and brightens it; returns the colour and
    alpha files and the photo's share of the square's width."""
    photo = read_pixels(BIRCH_PHOTO)[::-1, :, :3]
    height, width = photo.shape[:2]
    low, high = KEY_RANGE
    darkness = 1.0 - photo.min(axis=2)
    alpha = np.clip((darkness - low) / (high - low), 0.0, 1.0)
    solid = darkness >= SOLID_DARKNESS
    colour = atlas.dilate(photo, solid.astype(np.float32), KEY_FRINGE_TEXELS)
    mean = colour[solid].mean(axis=0)
    colour = mean + (colour - mean) * BIRCH_PHOTO_CONTRAST
    colour = brightened(colour, alpha > atlas.COVERED, BIRCH_PHOTO_LUMINANCE)
    left = (height - width) // 2
    square_colour = np.zeros((height, height, 3), np.float32)
    square_alpha = np.zeros((height, height), np.float32)
    square_colour[:, left:left + width] = colour
    square_alpha[:, left:left + width] = alpha
    folder = atlas.scratch_folder("birch_photo")
    atlas.save_png(np.dstack([square_colour, np.ones_like(square_alpha)]), folder / "birch_colour.png")
    atlas.save_png(np.dstack([square_alpha] * 3 + [np.ones_like(square_alpha)]), folder / "birch_alpha.png")
    return folder / "birch_colour.png", folder / "birch_alpha.png", width / height


# ---------------------------------------------------------------- atlases

def lay_out(grid, foliage, twig, bough):
    cards.bpy.context.scene.cycles.transparent_max_bounces = cards.TRANSPARENT_BOUNCES
    for cell, style in zip(grid.twig_cells, TWIG_STYLES):
        cards.fit_into_cell(twig(foliage, style), cell)
    for cell, style in zip(grid.bough_cells, BOUGH_STYLES):
        cards.fit_into_cell(bough(foliage, style), cell)


def lay_out_ash():
    path = lambda kind: Path(f"{ASH_SCAN}_{kind}.jpg")
    leaf = lambda adjust: cards.leaf_material(path("Color"), path("Opacity"), adjust, path("NormalGL"))
    foliage = Foliage(leaf(ASH_GREEN), leaf(ASH_TURNED), cards.flat_material("Twig", cards.TWIG_COLOUR))
    lay_out(atlas.ASH_LEAF_GRID, foliage, ash_twig, ash_bough)


def lay_out_birch():
    colour, alpha, photo_width = key_birch_photo()
    foliage = Foliage(cards.leaf_material(colour, alpha, BIRCH_GREEN),
                      cards.leaf_material(colour, alpha, BIRCH_TURNED),
                      cards.flat_material("Twig", cards.TWIG_COLOUR), photo_width)
    lay_out(atlas.BIRCH_LEAF_GRID, foliage, birch_twig, birch_bough)


LEAF_ATLASES = {
    "ash_leaf_cards": cards.Atlas(lay_out_ash, units=ATLAS_UNITS, smoothness=LEAF_SMOOTHNESS, seed=7),
    "birch_leaf_cards": cards.Atlas(lay_out_birch, units=ATLAS_UNITS, smoothness=LEAF_SMOOTHNESS, seed=13),
}


def set_luminance(name):
    """Brings the rendered atlas to its target brightness and reports it."""
    path = atlas.output_folder(name) / f"{name}_albedo.png"
    pixels = read_pixels(path)
    covered = pixels[..., 3] > atlas.COVERED
    pixels[..., :3] = brightened(pixels[..., :3], covered, TARGET_LUMINANCE[name])
    atlas.save_png(pixels, path)
    mean = float((to_linear(pixels[..., :3][covered]) @ np.array(LUMINANCE_WEIGHTS)).mean())
    print(f"{name}: mean linear luminance {mean:.3f} of the covered texels, covering {covered.mean():.2f}")


# ---------------------------------------------------------------- bark

BARK_SIZE = 1024


@dataclass(frozen=True)
class BarkScan:
    colour: str  # files under SOURCES
    normal_gl: str
    occlusion: str
    roughness: str


BARK_SCANS = {
    "bark_birch": BarkScan(*(f"texturecan_wood_0027/wood_0027_{kind}" for kind in
                             ("color_2k.jpg", "normal_opengl_2k.png", "ao_2k.jpg", "roughness_2k.jpg"))),
    "bark_ash": BarkScan(*(f"Bark007/Bark007_2K-JPG_{kind}.jpg" for kind in
                           ("Color", "NormalGL", "AmbientOcclusion", "Roughness"))),
}


def read_tile(file):
    """A scan shrunk to the size the game uses, each texel the mean of those it covers."""
    pixels = read_pixels(SOURCES / file)[..., :3]
    step = pixels.shape[0] // BARK_SIZE
    return pixels.reshape(BARK_SIZE, step, BARK_SIZE, step, 3).mean(axis=(1, 3))


def write_bark(name):
    scan = BARK_SCANS[name]
    folder = atlas.output_folder(name)
    folder.mkdir(parents=True, exist_ok=True)
    atlas.save_jpg(read_tile(scan.colour), folder / f"{name}_albedo.jpg")
    atlas.save_jpg(read_tile(scan.normal_gl), folder / f"{name}_normal.jpg")
    occlusion = read_tile(scan.occlusion)[..., 0]
    smoothness = 1.0 - read_tile(scan.roughness)[..., 0]
    atlas.save_png(np.dstack([np.zeros_like(occlusion), occlusion, np.ones_like(occlusion), smoothness]),
                   folder / f"{name}_mask.png")
    print(f"Bark written to {folder}")


def main():
    chosen = atlas.script_argument("--atlas")
    for name in [chosen] if chosen else [*LEAF_ATLASES, *BARK_SCANS]:
        if name in BARK_SCANS:
            write_bark(name)
        else:
            cards.render_atlas(name, LEAF_ATLASES[name])
            set_luminance(name)


main()
