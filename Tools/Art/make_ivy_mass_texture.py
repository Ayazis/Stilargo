"""Renders the tileable Boston ivy mass texture: a wall fully grown over, for the opaque HDRP/Lit IvyMass material.

The mass is the dark under-layer of the ivy: the leaf cards of its canopy (kit.ivy_canopy) stand proud of it and catch
the light, and it shows only in the pockets between them. So its leaves are the shaded ones under the canopy,
SHELL_SHADE as bright as the cards', over a near-black cavity.

The same modelled leaves as the card atlas (boston_ivy.py), scattered as shingles over a patch kit.ivy_atlas.
MASS_TILE_METRES wide (large, so the few red leaves don't recur in a visible grid): upper leaves lie over lower ones,
tips mostly hanging, stems showing in the gaps, and the gaps themselves a near-black cavity. The leaves' shading of each
other and their curled margins are baked into the albedo (boston_ivy.bake_leaf_shading): seen from the RTS camera the
mass reads as leaves only through that contrast. Leaves that cross the patch's edge are repeated on the far side, so
the tile wraps without a seam.
Writes Assets/_Project/Art/Textures/ivy_mass/: ivy_mass_albedo.jpg, ivy_mass_normal.jpg (tangent space, OpenGL),
ivy_mass_mask.png (HDRP mask: metallic, cavity occlusion, detail, smoothness, laid out as pack_mask_maps.py does) and
ivy_mass_height.jpg (for ~3 cm of parallax: each leaf's own relief, the cavities lowest). Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/make_ivy_mass_texture.py -- [--output <folder>]
        [--preview <folder>] [--season autumn]
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.append(str(Path(__file__).resolve().parent))
import boston_ivy as ivy  # noqa: E402
import card_atlas as atlas  # noqa: E402
from kit.ivy_atlas import CAVITY_ALBEDO, MASS_TILE_METRES  # noqa: E402

NAME = "ivy_mass"
SIZE = 1024  # about 430 texels per metre: a leaf spans 40-80 of them, more than the RTS camera resolves
SEED = 53
TILE_METRES = MASS_TILE_METRES
LEAVES = 1250  # covers the patch about twice over: dark gaps show between leaves, none go right through
LEAF_LENGTH = (0.1, 0.2)
YOUNG_SHARE = 0.12
TURN_DEGREES = 60.0  # how far a leaf turns off hanging straight down
LIFT_PER_METRE = 0.08  # upper leaves over lower, like roof tiles
# The shingling can't wrap, so it restarts at this height: the leaves below it lie over the patch's top edge too.
WRAP_BAND = 0.25
WRAP_MARGIN = 0.32  # leaves this near an edge are repeated across it (a blade and petiole reach no further)
STEMS = 40
STEM_LENGTH = (0.4, 0.9)
STEM_WIDTH = 0.012
STEM_STEP = 0.03
STEM_WANDER = 0.15
STEM_DEPTH = -0.05  # stems run under the leaves
PETIOLE_DEPTH = -0.03  # petioles too: over a lower leaf they read as sticks laid on the mass
OCCLUSION_METRES = 0.08  # deep enough to darken the cavities between leaves
# The cavity between leaves (colour: kit.ivy_atlas.CAVITY_ALBEDO): well occluded, rough.
CAVITY_OCCLUSION = 0.2
CAVITY_SMOOTHNESS = 0.1
CAVITY_HEIGHT = 0.0
# The leaves of the under-layer lie in the canopy's shade: this share of their own brightness.
SHELL_SHADE = 0.4
OFFSETS = tuple((dx, dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1))


def lift(y):
    """How high a leaf with its stalk at height y lies: rising up the patch, restarting at WRAP_BAND."""
    return LIFT_PER_METRE * (y + TILE_METRES if y < WRAP_BAND else y)


def copies(point):
    """The offsets at which something at `point` shows in the patch: itself and across every edge it is near."""
    near = [(dx, dy) for dx, dy in OFFSETS
            if all(-WRAP_MARGIN <= c + d * TILE_METRES <= TILE_METRES + WRAP_MARGIN
                   for c, d in zip(point, (dx, dy)))]
    return [np.array((dx, dy)) * TILE_METRES for dx, dy in near]


def scatter_leaves(model, rng):
    for _ in range(LEAVES):
        base = np.array((rng.uniform(0.0, TILE_METRES), rng.uniform(0.0, TILE_METRES)))
        heading = math.radians(-90.0 + rng.uniform(-TURN_DEGREES, TURN_DEGREES))
        role = ivy.pick_role(rng, "young" if rng.random() < YOUNG_SHARE else "mature")
        length, seed = rng.uniform(*LEAF_LENGTH), rng.getrandbits(31)
        for offset in copies(base):
            leaf = ivy.Leaf(tuple(base + offset), heading, length, lift(base[1]), role, seed)
            model.add_petiole(ivy.Leaf(leaf.base, heading, length, PETIOLE_DEPTH, role, seed))
            model.add_leaf(leaf)


def scatter_stems(model, rng):
    """A few old stems climbing through the mass, seen only in its gaps."""
    for _ in range(STEMS):
        point = np.array((rng.uniform(0.0, TILE_METRES), rng.uniform(0.0, TILE_METRES)))
        heading, points = math.pi / 2 + rng.uniform(-0.5, 0.5), [point]
        for _ in range(int(rng.uniform(*STEM_LENGTH) / STEM_STEP)):
            heading += rng.uniform(-STEM_WANDER, STEM_WANDER)
            points.append(points[-1] + STEM_STEP * np.array((math.cos(heading), math.sin(heading))))
        for offset in OFFSETS:
            model.add_ribbon([p + np.array(offset) * TILE_METRES for p in points], STEM_WIDTH,
                             (ivy.STEM_COLOUR, STEM_DEPTH))


def shaded_albedo(renders):
    """The leaves' albedo with their shading baked in, over the cavity."""
    alpha = renders["albedo"][..., 3]
    leaves = alpha > atlas.COVERED
    colour = atlas.unpremultiply(renders["albedo"], 0.0)
    occlusion = atlas.unpremultiply(renders["occlusion"], 1.0)[..., 0]
    height = atlas.unpremultiply(renders[ivy.HEIGHT_PASS], CAVITY_HEIGHT)[..., 0]
    shaded = ivy.bake_leaf_shading(colour, occlusion, height, leaves) * SHELL_SHADE
    return shaded * alpha[..., None] + (1.0 - alpha[..., None]) * np.asarray(CAVITY_ALBEDO, dtype=np.float32)


def over_cavity(render, cavity):
    """A premultiplied pass laid over the cavity's value."""
    alpha = render[..., 3:4]
    return render[..., :3] + (1.0 - alpha) * np.asarray(cavity, dtype=np.float32)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    season = ivy.season()
    ivy.setup_scene((TILE_METRES / 2, TILE_METRES / 2), TILE_METRES, SIZE)
    model = ivy.IvyModel(ivy.SEASONS[season], OCCLUSION_METRES)
    rng = random.Random(SEED)
    scatter_stems(model, rng)
    scatter_leaves(model, rng)
    model.build()

    name = NAME if season == "summer" else f"{NAME}_{season}"
    renders = ivy.render_passes(atlas.scratch_folder(name), (*ivy.PASSES, ivy.HEIGHT_PASS))
    output = atlas.output_folder(name)
    output.mkdir(parents=True, exist_ok=True)
    albedo = shaded_albedo(renders)
    normal = over_cavity(renders["normal"], atlas.FLAT_NORMAL)
    occlusion = over_cavity(renders["occlusion"], (CAVITY_OCCLUSION,) * 3)[..., 0]
    smoothness = over_cavity(renders["smoothness"], (CAVITY_SMOOTHNESS,) * 3)[..., 0]
    height = over_cavity(renders[ivy.HEIGHT_PASS], (CAVITY_HEIGHT,) * 3)[..., 0]
    atlas.save_jpg(atlas.linear_to_srgb(albedo), output / f"{name}_albedo.jpg")
    atlas.save_jpg(normal, output / f"{name}_normal.jpg")
    atlas.save_jpg(np.dstack([height] * 3), output / f"{name}_height.jpg")
    atlas.save_mask(occlusion, smoothness, output / f"{name}_mask.png")
    print(f"Ivy mass written to {output}")
    leaves = renders["albedo"][..., 3] > atlas.COVERED
    contrast, dark = ivy.leaf_contrast(albedo)
    print(f"mass Y {ivy.luminance(albedo).mean():.3f} (leaves {ivy.luminance(albedo[leaves]).mean():.3f}) "
          f"blue {albedo[leaves][:, 2].mean():.3f} leaf coverage {leaves.mean():.1%} "
          f"contrast (log10 Y spread) {contrast:.3f} darkest 5% Y {dark:.4f}")
    preview = atlas.preview_folder()
    if preview is not None:
        save_previews(preview, albedo, normal, occlusion)


def save_previews(folder, albedo, normal, occlusion):
    """The lit tile, and 2 x 2 of it to look for seams."""
    folder.mkdir(parents=True, exist_ok=True)
    shaded = ivy.shaded_preview(albedo, normal, occlusion, np.ones_like(occlusion))
    atlas.save_png(shaded, folder / f"{NAME}_shaded.png")
    atlas.save_png(np.tile(shaded, (2, 2, 1)), folder / f"{NAME}_shaded_2x2.png")
    print(f"Previews written to {folder}")


if __name__ == "__main__":
    main()
