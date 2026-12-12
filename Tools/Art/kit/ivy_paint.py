"""The ivy painted into a ruin's walls for its bake: each wall's ivy field (kit.ivy_mass) laid into a facade image laid
out like the grime image (kit.ruin_grime.ruin_atlas), as colour and coverage.

Under the mass the wall takes the colour of the curtain seen from afar (the leaf cards' mean mixed with the cavity), so the baked walls stay covered where the coarser Mesh LODs
thin the ivy (Unity's WildPlants). Just outside its rim the brick is dark and damp, as it is round living ivy, fading out
over RIM_BAND of field. The brick slots that read the facade grime (kit.materials.Weathering.grimed) lay it over their
colour and roughness and flatten their relief under it (kit.materials.add_facade_ivy).
"""
import bpy
import numpy as np

from kit.ivy import ATLAS, TEXTURE_ROOT
from kit.ivy_atlas import CAVITY_ALBEDO
from kit.ivy_mass import THRESHOLD
from kit.materials import facade_ivy_image

IVY_PIXELS_PER_METRE = 64
# Painted ivy is the leaves seen flat: this share of them, the rest the dark between them (kit.ivy_atlas.CAVITY_ALBEDO).
LEAF_SHARE = 0.6
LEAF_OPAQUE = 0.5  # atlas texels with more alpha than this are leaves
# The damp brick round the mass: its colour (linear albedo, a dark wet brown), how strongly it covers the brick at the
# rim, and how much field below THRESHOLD it fades out over.
DAMP_BRICK = np.array((0.07, 0.055, 0.04), dtype=np.float32)
DAMP_STRENGTH = 0.75
RIM_BAND = 0.3


def paint_ivy(fields, atlas, sides):
    """Paints each of `sides`' ivy field (side index -> kit.ivy_mass.IvyField) into the facade ivy image."""
    width, height = int(atlas.width * IVY_PIXELS_PER_METRE), int(atlas.height * IVY_PIXELS_PER_METRE)
    colour = np.zeros((height, width, 3), dtype=np.float32)
    cover = np.zeros((height, width), dtype=np.float32)
    mass_colour = canopy_colour()
    for side in sides:
        ivy_field = fields.get(side.index)
        if ivy_field is not None:
            paint_wall((colour, cover), ivy_field, atlas.offsets[side.index], mass_colour)
    store_ivy(np.dstack([colour, cover]))
    print(f"Painted the ivy fields into the walls, {width}x{height}")


def paint_wall(canvas, ivy_field, offset, mass_colour):
    """One wall's field: the mass's colour inside its contour, damp brick in a band outside it."""
    colour, cover = canvas
    x0 = max(0, int(np.floor(offset * IVY_PIXELS_PER_METRE)))
    x1 = min(colour.shape[1], int(np.ceil((offset + ivy_field.side.length) * IVY_PIXELS_PER_METRE)))
    y1 = min(colour.shape[0], int(np.ceil(ivy_field.hs[-1] * IVY_PIXELS_PER_METRE)))
    s = (np.arange(x0, x1) + 0.5) / IVY_PIXELS_PER_METRE - offset
    h = (np.arange(0, y1) + 0.5) / IVY_PIXELS_PER_METRE
    s_grid, h_grid = np.meshgrid(s, h)
    values = ivy_field.sample(s_grid, h_grid)
    inside = values >= THRESHOLD
    damp = np.clip((values - (THRESHOLD - RIM_BAND)) / RIM_BAND, 0.0, 1.0) * DAMP_STRENGTH * ~inside
    region = (slice(0, y1), slice(x0, x1))
    colour[region] = np.where(inside[..., None], mass_colour, DAMP_BRICK)
    cover[region] = np.where(inside, 1.0, damp)


def canopy_colour():
    """The ivy seen from afar, linear: the card atlas's mean leaf colour mixed with the cavity."""
    image = bpy.data.images.load(str((TEXTURE_ROOT / ATLAS / f"{ATLAS}_albedo.png").resolve()))
    pixels = np.empty(image.size[0] * image.size[1] * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    texels = pixels.reshape(-1, 4)
    leaves = srgb_to_linear(texels[texels[:, 3] > LEAF_OPAQUE][:, :3]).mean(axis=0)
    return leaves * LEAF_SHARE + np.asarray(CAVITY_ALBEDO, dtype=np.float32) * (1.0 - LEAF_SHARE)


def srgb_to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def store_ivy(rgba):
    """Writes the painted ivy (rows from the ground up: linear colour, and coverage) into the image the brick reads."""
    height, width = rgba.shape[:2]
    image = facade_ivy_image()
    image.scale(width, height)
    image.pixels.foreach_set(rgba.astype(np.float32).ravel())
