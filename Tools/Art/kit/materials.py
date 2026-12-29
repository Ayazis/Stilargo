"""The kit's material slots and their Blender look: scanned textures, colour per block, moss, lichen, damp and wear.

Slot names are remapped to HDRP materials in Unity; the Blender look only feeds the bake and the previews.
"""
import math
from dataclasses import dataclass, field
from pathlib import Path

import bpy

from canal_kit import add_interior_surface
from kit.interior_slots import INTERIOR_COLOURS, INTERIOR_TEXTURES

ROOF_TILES = ("RoofTile", "RoofTileChannel")

MATERIALS = {
    "Mortar": (0.6, 0.55, 0.47),
    "Brick": (1.0, 0.97, 0.94),
    "Stone": (0.95, 0.93, 0.88),
    "StoneDark": (0.84, 0.8, 0.72),
    "Moss": (0.9, 0.92, 0.85),
    "RoofTileC": (1.0, 1.0, 1.0),
    "RoofUnder": (0.25, 0.1, 0.06),
    "Zinc": (0.55, 0.57, 0.58),
    "Glass": (0.04, 0.05, 0.06),
    "Frame": (0.95, 0.93, 0.88),
    "Shutter": (1.0, 0.92, 0.55),
    "Curtain": (0.75, 0.72, 0.64),
    "Wood": (0.75, 0.7, 0.65),
    "Iron": (0.05, 0.05, 0.05),
    "Terracotta": (0.55, 0.32, 0.18),
    "Plaque": (0.8, 0.79, 0.75),
    "LampGlow": (1.0, 0.7, 0.35),
    "StoneGrime": (0.7, 0.65, 0.56),
    "ShutterFaded": (1.0, 1.0, 0.72),
    "BoxWood": (0.9, 0.82, 0.72),
    "Interior": (0.03, 0.025, 0.02),
    "CurtainRed": (0.42, 0.13, 0.1),
    "BrickInfill": (0.86, 0.8, 0.76),
    "Crack": (0.04, 0.035, 0.03),
    "ShutterBleached": (0.95, 0.95, 0.93),
    "ShutterBare": (0.95, 0.93, 0.9),
    "FrameGreen": (0.85, 0.9, 0.85),
    "Soil": (0.92, 0.86, 0.78),
    "Grit": (0.95, 0.92, 0.86),
    "FrameBrown": (1.0, 0.95, 0.9),
    # Colour comes from BLOCK_PALETTES and the moss cover for these.
    "MossClump": (1.0, 1.0, 1.0),
    "RoofTile": (1.0, 1.0, 1.0),
    "RoofTileChannel": (1.0, 1.0, 1.0),
    # Render (kit.plaster): the house colour, the broken core where it has fallen off, the smoother trim bands. The
    # plaster scan is already a warm beige (mean linear 0.49, 0.44, 0.34) and the wear map darkens it by ~14%, so these
    # lift it: to a pale lime render (~0.6 linear), the grey lime core (~0.5) and cream trim (~0.65).
    "Plaster": (1.4, 1.3, 1.2),
    "PlasterCore": (1.3, 1.38, 1.65),
    "PlasterTrim": (1.65, 1.68, 1.8),
    # A row house's side walls, hidden by its neighbours: plain render, left out of the bake.
    "PartyWall": (0.9, 0.8, 0.64),
    # Shopfronts (kit.shopfront): painted joinery, and awning canvas in two stripes, all overridable per building.
    "ShopPaint": (0.35, 0.52, 0.42),
    "CanvasA": (1.25, 1.2, 1.05),
    "CanvasB": (1.1, 0.35, 0.28),
    # Inside a ruin (kit.shell), baked into a sheet of their own. A building gives the paint slots its own colours.
    "InsideBrick": (0.75, 0.68, 0.64),
    "InsidePaint0": (0.6, 0.65, 0.7),
    "InsidePaint1": (0.8, 0.65, 0.4),
    "InsidePaint2": (0.6, 0.7, 0.5),
    "RotWood": (1.7, 1.7, 1.65),
    "InsideSoil": (0.8, 0.76, 0.68),
    "InsideSoot": (0.09, 0.08, 0.075),  # a fireplace's brick, black with a century-old soot
    # A ruin's broken brickwork (kit.broken_wall): the faces left where bricks fell out and the wall broke off,
    # weathered greyer than the face and grown with moss where they look up.
    "BrickBroken": (0.86, 0.84, 0.82),
    # A ruin's iron after a century: dark brown rust, patchy through the grime scan (about 0.08, 0.045, 0.03 linear
    # where the scan is at its mean).
    "RustedIron": (0.11, 0.06, 0.04),
    # A ruin's soil built up against its walls (kit.wall_foot), strewn with a century of dry, decaying leaves: the scan
    # is a red brown (R/G 2.3), so its tint pulls it to a neutral soil brown (R/G about 1.3) at the same luminance.
    "LeafSoil": (0.62, 1.08, 1.35),
    # The start house's rooms, props and ground.
    **INTERIOR_COLOURS,
    # A ruin's old render (kit.ruined_render): grey lime, faded by a century, paler than the brick it covered.
    "OldRender": (1.65, 1.66, 1.72),
}
INSIDE_SLOTS = ("InsideBrick", "InsidePaint0", "InsidePaint1", "InsidePaint2", "RotWood", "InsideSoil", "InsideSoot")
MATERIAL_INDEX = {name: index for index, name in enumerate(MATERIALS)}
GLASS_PREVIEW_OPACITY = 0.45

# Scanned CC0 textures (Poly Haven) under Assets/_Project/Art/Textures, with the metres one tile covers.
# Unity applies the same sets in House1Assets; here they only make the .blend and previews honest.
TEXTURES = {
    "Brick": ("brick_4", 1.05),
    # Dressed stone shows the scan's pits and blotches at a stone's size: stretched over 2 m, a stone held a smooth patch
    # of it and read smoother than the brick beside it.
    "Stone": ("worn_rock_natural_01", 1.0),
    "StoneDark": ("worn_rock_natural_01", 1.0),
    "StoneGrime": ("worn_rock_natural_01", 2.0),
    # Mossy stones are the same worn stone with moss grown over part of them (the moss cover), not a separate scan.
    "Moss": ("worn_rock_natural_01", 2.0),
    "MossClump": ("rock_pitted_mossy", 0.5),
    "RoofTile": ("weathered_grime", 0.8),
    "RoofTileChannel": ("weathered_grime", 0.8),
    # As HouseMaterialLook.Plastered (Unity's mortar before the bake): the plaster scan under the mortar colour.
    "Mortar": ("white_plaster_rough_01", 2.5),
    # As HouseMaterialLook.Weathered (their Unity looks before the bake): blotchy dirt and run-off under the colour.
    "RoofTileC": ("weathered_grime", 2.5),
    "Zinc": ("weathered_grime", 2.5),
    "Terracotta": ("weathered_grime", 2.5),
    "BrickInfill": ("brick_4", 1.05),
    "ShutterBleached": ("distressed_painted_planks", 1.5),
    "ShutterBare": ("weathered_planks", 1.5),
    "Frame": ("distressed_painted_planks", 2.5),
    "Soil": ("farm_soil", 1.0),
    "Grit": ("worn_rock_natural_01", 0.5),
    "FrameGreen": ("green_rough_planks", 2.5),
    "FrameBrown": ("weathered_planks", 2.5),
    "Wood": ("weathered_planks", 2.0),
    "BoxWood": ("worn_planks", 1.4),
    "Shutter": ("green_rough_planks", 1.5),
    "ShutterFaded": ("green_rough_planks", 1.5),
    "Plaster": ("white_plaster_rough_01", 2.0),
    "PlasterCore": ("white_plaster_rough_01", 0.8),
    "PlasterTrim": ("white_plaster_rough_01", 3.0),
    "PartyWall": ("white_plaster_rough_01", 2.5),
    "ShopPaint": ("distressed_painted_planks", 1.5),
    "CanvasA": ("hessian_230", 0.8),
    "CanvasB": ("hessian_230", 0.8),
    "InsideBrick": ("brick_4", 1.05),
    "InsidePaint0": ("painted_plaster_wall", 2.0),
    "InsidePaint1": ("painted_plaster_wall", 2.0),
    "InsidePaint2": ("painted_plaster_wall", 2.0),
    "RotWood": ("weathered_planks", 2.0),
    "InsideSoil": ("farm_soil", 1.0),
    "InsideSoot": ("brick_4", 1.05),
    "BrickBroken": ("brick_4", 1.05),
    "RustedIron": ("weathered_grime", 0.6),
    "LeafSoil": ("dry_decay_leaves", 1.5),
    **INTERIOR_TEXTURES,
    "OldRender": ("white_plaster_rough_01", 2.0),
}
TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
# Large-scale dirt and run-off over every scanned set above (Tools/Art/make_wear_detail_map.py); Unity lays the same
# map over the worn materials as an HDRP detail map at this size.
WEAR_DETAIL = TEXTURE_ROOT / "wear_detail" / "wear_detail.png"
WEAR_METRES_PER_TILE = 5.0

# No two stones or tiles came out of the quarry or kiln alike: each block (Cycles' random value per mesh island) gets
# its own colour from a palette (position 0-1: colour, multiplied over the scan) and its own patch of the scan.
STONE_PALETTE = ((0.0, (0.72, 0.74, 0.76)), (0.3, (1.0, 0.98, 0.94)), (0.6, (1.0, 0.88, 0.72)), (0.85, (0.8, 0.74, 0.64)),
                 (1.0, (0.6, 0.58, 0.54)))
# Linear clay colours over weathered_grime (mean albedo ~0.74): bright orange, common, brown, sun-bleached, sooty.
TILE_PALETTE = ((0.0, (0.55, 0.18, 0.07)), (0.3, (0.48, 0.19, 0.09)), (0.55, (0.34, 0.15, 0.08)),
                (0.8, (0.54, 0.3, 0.19)), (1.0, (0.25, 0.12, 0.08)))
# A ruin's floorboards and joists after a century: silver-grey where the weather reached, brown, black with rot.
ROT_WOOD_PALETTE = ((0.0, (0.62, 0.58, 0.54)), (0.3, (0.85, 0.8, 0.74)), (0.6, (1.0, 0.97, 0.92)),
                    (0.85, (1.15, 1.15, 1.13)), (1.0, (0.5, 0.46, 0.42)))
BLOCK_PALETTES = {"Stone": STONE_PALETTE, "StoneDark": STONE_PALETTE, "StoneGrime": STONE_PALETTE, "Moss": STONE_PALETTE,
                  "RoofTile": TILE_PALETTE, "RoofTileChannel": TILE_PALETTE, "RoofTileC": TILE_PALETTE,
                  "RotWood": ROT_WOOD_PALETTE}
# The stone scan alone is saturated ochre (mean linear 0.40, 0.28, 0.15); limestone reads greyer. Old wood greys, and
# brick indoors, under a century of dust and lime, is duller than the weathered facade.
BLOCK_SATURATION = {"Stone": 0.7, "StoneDark": 0.7, "StoneGrime": 0.7, "Moss": 0.7, "RotWood": 0.55,
                    "InsideBrick": 0.6}
# Inside a ruin: blotches of damp and dust, and run-off streaks where the rain came in, darken the paint and brick.
STAINED_SLOTS = ("InsideBrick", "InsidePaint0", "InsidePaint1", "InsidePaint2", "RotWood", "InsideSoil")
STAIN_SCALE = 0.9  # blotches per metre
STAIN_STREAK_STRETCH = 3.5  # the streaks run down: noise this many times finer across than down
STAIN_DARKEST = 0.55  # colour multiplier in the worst of a blotch
STREAK_DARKEST = 0.75  # and of a streak
BLOCK_SCAN_SHIFT = (0.37, 0.61, 0.83)  # scan tiles each block's patch is shifted by, per unit of its random value
MOSS_COLOURS = ((0.06, 0.08, 0.025), (0.19, 0.23, 0.06))  # shaded and sunlit cushion (linear albedo)
MOSS_PATCH_SCALE = 3.5  # noise scale over metres: patches a hand or two across
MOSS_EDGE = 0.05  # how soft a patch's edge is (noise units)
# Tiles shade each other where they overlap and between the barrels. The slim tiles' occlusion pass catches the
# broad shade; this darkens the fine creases it can't see (the detailed arcs and lips) in the baked colour.
TILE_CAVITY_METRES = 0.08
TILE_CAVITY_STRENGTH = 0.5
# Splash-back and damp darken the foot of every wall up to about this height (metres), raggedly, in the bake source.
DAMP_HEIGHT = 0.35
DAMP_DARKENING = 0.45
# Render darkened and streaked per facade (kit.grime.paint_facade_grime): a colour multiplier image read through the
# render's facade UVs.
FACADE_GRIME_SLOTS = ("Plaster",)
FACADE_GRIME_IMAGE = "FacadeGrime"
# A ruin's ivy painted over the grimed brick (kit.ivy_paint): linear colour and coverage, read through the same facade
# UVs. Under it the brick takes the ivy leaves' roughness (smoothness 0.42, make_ivy_cards.py) and loses its relief.
FACADE_IVY_IMAGE = "FacadeIvy"
IVY_ROUGHNESS = 0.7
# The wall-foot debris is ground, not wall: it takes no damp band (it would turn black against the street).
GROUND_MATERIALS = ("Soil", "Grit", "LeafSoil")
# Lichen on old brick, stone and tiles: pale grey-green crusts and a few ochre ones (linear albedo), rosettes this many
# to a metre, in colonies (noise) a stride or so across; how much of the colour a rosette covers.
LICHEN_COLOURS = ((0.3, 0.31, 0.25), (0.36, 0.25, 0.07))
LICHEN_OCHRE_SHARE = 0.2
LICHEN_ROSETTES_PER_METRE = 14.0
LICHEN_ROSETTE = (0.2, 0.42)  # a rosette's edge, in its cell's units: solid inside the first, gone past the second
LICHEN_COLONY_SCALE = 1.3
LICHEN_OPACITY = 0.8
# Rust is never one brown: over a century iron flakes in patches (noise this many to a metre) of bright orange scale
# and of near-black, pitted iron between the dull brown; multipliers over the RustedIron colour along the noise.
RUST_SLOT = "RustedIron"
RUST_PATCH_SCALE = 7.0
RUST_PATCHES = ((0.38, (0.4, 0.45, 0.55)), (0.46, (1.0, 1.0, 1.0)), (0.54, (1.0, 1.0, 1.0)), (0.62, (2.4, 1.6, 0.85)))
# Eroded mortar: the joints of a brick scan with a mortar mask (<set>_mortar.png, make_mortar_mask.py) wash out and
# read as shadow lines, this dark at worst, in patches (noise this many to a metre) where the weather got at them most.
ERODED_JOINT_DARKNESS = 0.35
ERODED_PATCH_SCALE = 0.8


@dataclass(frozen=True)
class Weathering:
    """How a century changed a building's slots: moss, their moss cover as moss_cover gives it; faded, how much of their
    colour the sun and rain left (a saturation over each block's own colour); lichen, the share of their surface it may
    speckle; grimed, the slots that show the building's painted facade grime (kit.grime) besides the render; eroded,
    the brick slots whose mortar washed out of the joints; ivied, the slots the painted ivy covers (kit.ivy_paint)."""

    moss: dict = field(default_factory=dict)
    faded: dict = field(default_factory=dict)
    lichen: dict = field(default_factory=dict)
    grimed: tuple = ()
    eroded: tuple = ()
    ivied: tuple = ()
    roof_moss: object = None  # a RoofMoss: the roof's moss as a field, instead of its moss cover


@dataclass(frozen=True)
class SlotWear:
    """One slot's share of a building's weathering; None where it has none."""

    moss: tuple = None
    faded: float = None
    lichen: float = None
    is_grimed: bool = False
    is_eroded: bool = False
    is_ivied: bool = False
    roof_moss: tuple = None  # (RoofMoss, the eaves' height)


def moss_cover(eaves):
    """Where moss grows, per slot: (share of the surface, full below this height, gone above this one, metres), with
    more on faces that look up. Low on the walls where the stone stays damp; on the roof it gathers towards the eaves,
    most in the channels; a ruin's broken brick has it at every height."""
    return {"Moss": (0.9, 0.0, 1.2), "StoneGrime": (0.3, 0.0, 1.0), "BrickBroken": (0.6, 0.0, eaves * 3),
            "RoofTile": (0.15, eaves, eaves + 0.9), "RoofTileChannel": (0.4, eaves, eaves + 1.5)}


def make_materials(layout, colours=None, weathering=None):
    """Every slot's Blender look; colours: the building's own colour for some slots (e.g. its plaster); weathering: how
    a century changed some slots (a Weathering; e.g. a ruin's)."""
    weathering = weathering or Weathering()
    cover = {**moss_cover(layout.eaves), **weathering.moss}
    for name, colour in {**MATERIALS, **(colours or {})}.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*colour, 1.0)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
        if name in INTERIOR_COLOURS:
            add_interior_surface(material, name)
            continue
        bsdf.inputs["Roughness"].default_value = 0.1 if name == "Glass" else (0.45 if name in ("Zinc", "Iron") else 0.85)
        if name == "Zinc":
            bsdf.inputs["Metallic"].default_value = 0.8
        if name == "Glass":
            # As see-through as Unity's glass (House1Assets), so previews show the curtains and room behind it.
            bsdf.inputs["Alpha"].default_value = GLASS_PREVIEW_OPACITY
        if name == "LampGlow":
            bsdf.inputs["Emission Color"].default_value = (*colour, 1.0)
            bsdf.inputs["Emission Strength"].default_value = 6.0
        if name in TEXTURES:
            roof_moss = (weathering.roof_moss, layout.eaves) if weathering.roof_moss and name in ROOF_TILES else None
            wear = SlotWear(None if roof_moss else cover.get(name), weathering.faded.get(name),
                            weathering.lichen.get(name), name in FACADE_GRIME_SLOTS or name in weathering.grimed,
                            name in weathering.eroded, name in weathering.ivied, roof_moss)
            add_box_projected_texture(material, TEXTURES[name], wear)


def add_box_projected_texture(material, texture, wear):
    """World-scale box projection, the Blender counterpart of Unity's triplanar mapping. texture: (set, metres per
    tile); wear: the slot's weathering (a SlotWear)."""
    texture_set, metres_per_tile = texture
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    coords = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / metres_per_tile,) * 3
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    name = material.name
    if name in BLOCK_PALETTES:
        shift_per_block(nodes, links, mapping)
    folder = (TEXTURE_ROOT / texture_set).resolve()
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(folder / f"{texture_set}_albedo.jpg"))
    albedo.projection = "BOX"
    albedo.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], albedo.inputs["Vector"])
    tint = nodes.new("ShaderNodeMix")
    tint.data_type = "RGBA"
    tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    tint.inputs["A"].default_value = bsdf.inputs["Base Color"].default_value
    links.new(albedo.outputs["Color"], tint.inputs["B"])
    colour = tint.outputs["Result"]
    if wear.is_eroded:
        colour = add_eroded_joints(nodes, links, (coords, mapping), colour, folder / f"{texture_set}_mortar.png")
    if name in BLOCK_SATURATION:
        colour = desaturate(nodes, links, colour, BLOCK_SATURATION[name])
    if name in BLOCK_PALETTES:
        colour = colour_per_block(nodes, links, colour, BLOCK_PALETTES[name])
    if wear.faded is not None:
        colour = desaturate(nodes, links, colour, wear.faded)
    if wear.is_grimed:
        colour = add_facade_grime(nodes, links, colour)
    if wear.lichen is not None:
        colour = add_lichen(nodes, links, coords, colour, wear.lichen)
    if wear.moss is not None:
        colour = add_moss(nodes, links, coords, colour, wear.moss)
    if wear.roof_moss is not None:
        colour = add_roof_moss(nodes, links, coords, colour)
    if name == "MossClump":
        colour = moss_colour(nodes, links, coords)
    if name in ROOF_TILES:
        colour = add_cavity(nodes, links, colour)
    if name == RUST_SLOT:
        colour = add_rust_patches(nodes, links, coords, colour)
    if name in STAINED_SLOTS:
        colour = add_stains(nodes, links, coords, colour)
    colour = add_wear(nodes, links, coords, colour)
    if name not in GROUND_MATERIALS:
        colour = add_damp(nodes, links, coords, colour)
    ivy_cover = None
    if wear.is_ivied:
        colour, ivy_cover = add_facade_ivy(nodes, links, colour, bsdf)
    links.new(colour, bsdf.inputs["Base Color"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(folder / f"{texture_set}_normal.jpg"))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_image.projection = "BOX"
    normal_image.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], normal_image.inputs["Vector"])
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    if ivy_cover is not None:
        flatten = nodes.new("ShaderNodeMath")
        flatten.operation = "SUBTRACT"
        flatten.inputs[0].default_value = 1.0
        links.new(ivy_cover, flatten.inputs[1])
        links.new(flatten.outputs["Value"], normal_map.inputs["Strength"])


def facade_grime_image():
    """The image the render's grime is painted into; neutral (1) until kit.grime paints it."""
    image = bpy.data.images.get(FACADE_GRIME_IMAGE)
    if image is None:
        image = bpy.data.images.new(FACADE_GRIME_IMAGE, 4, 4, alpha=False, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set([1.0] * (4 * 4 * 4))
    return image


def add_facade_grime(nodes, links, colour):
    """Multiplies `colour` by the facade grime image, read through the faces' facade UVs."""
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = "UVMap"
    grime = nodes.new("ShaderNodeTexImage")
    grime.image = facade_grime_image()
    grime.interpolation = "Linear"
    grime.extension = "EXTEND"
    links.new(uv.outputs["UV"], grime.inputs["Vector"])
    product = nodes.new("ShaderNodeMix")
    product.data_type = "RGBA"
    product.blend_type = "MULTIPLY"
    product.inputs["Factor"].default_value = 1.0
    links.new(colour, product.inputs["A"])
    links.new(grime.outputs["Color"], product.inputs["B"])
    return product.outputs["Result"]


def facade_ivy_image():
    """The image a ruin's ivy is painted into; nothing covered (alpha 0) until kit.ivy_paint paints it."""
    image = bpy.data.images.get(FACADE_IVY_IMAGE)
    if image is None:
        image = bpy.data.images.new(FACADE_IVY_IMAGE, 4, 4, alpha=True, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        image.alpha_mode = "STRAIGHT"
        image.pixels.foreach_set([0.0] * (4 * 4 * 4))
    return image


def add_facade_ivy(nodes, links, colour, bsdf):
    """Lays the painted ivy over `colour` and the slot's roughness, read through the faces' facade UVs; returns the
    colour and the ivy's coverage (for flattening the relief under it)."""
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = "UVMap"
    ivy = nodes.new("ShaderNodeTexImage")
    ivy.image = facade_ivy_image()
    ivy.interpolation = "Linear"
    ivy.extension = "EXTEND"
    links.new(uv.outputs["UV"], ivy.inputs["Vector"])
    over = nodes.new("ShaderNodeMix")
    over.data_type = "RGBA"
    links.new(ivy.outputs["Alpha"], over.inputs["Factor"])
    links.new(colour, over.inputs["A"])
    links.new(ivy.outputs["Color"], over.inputs["B"])
    roughness = nodes.new("ShaderNodeMapRange")
    roughness.inputs["To Min"].default_value = bsdf.inputs["Roughness"].default_value
    roughness.inputs["To Max"].default_value = IVY_ROUGHNESS
    links.new(ivy.outputs["Alpha"], roughness.inputs["Value"])
    links.new(roughness.outputs["Result"], bsdf.inputs["Roughness"])
    return over.outputs["Result"], ivy.outputs["Alpha"]


def add_wear(nodes, links, coords, colour):
    """Darkens `colour` by the wear detail map the way HDRP applies a detail albedo (x 2 * R, 0.5 is neutral)."""
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / WEAR_METRES_PER_TILE,) * 3
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    wear = nodes.new("ShaderNodeTexImage")
    wear.image = bpy.data.images.load(str(WEAR_DETAIL.resolve()))
    wear.image.colorspace_settings.name = "Non-Color"
    wear.projection = "BOX"
    wear.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], wear.inputs["Vector"])
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(wear.outputs["Color"], channels.inputs["Color"])
    double = nodes.new("ShaderNodeMath")
    double.operation = "MULTIPLY"
    double.inputs[1].default_value = 2.0
    links.new(channels.outputs["Red"], double.inputs[0])
    worn = nodes.new("ShaderNodeMix")
    worn.data_type = "RGBA"
    worn.blend_type = "MULTIPLY"
    worn.inputs["Factor"].default_value = 1.0
    links.new(colour, worn.inputs["A"])
    links.new(double.outputs["Value"], worn.inputs["B"])
    return worn.outputs["Result"]


def add_stains(nodes, links, coords, colour):
    """Darkens `colour` in blotches and in streaks running down, the darker of the two where they meet."""
    blotches = stain_noise(nodes, links, coords, (STAIN_SCALE,) * 3, STAIN_DARKEST)
    streaks = stain_noise(nodes, links, coords, (STAIN_SCALE * STAIN_STREAK_STRETCH,) * 2 + (STAIN_SCALE,),
                          STREAK_DARKEST)
    darkest = nodes.new("ShaderNodeMath")
    darkest.operation = "MINIMUM"
    links.new(blotches, darkest.inputs[0])
    links.new(streaks, darkest.inputs[1])
    stained = nodes.new("ShaderNodeMix")
    stained.data_type = "RGBA"
    stained.blend_type = "MULTIPLY"
    stained.inputs["Factor"].default_value = 1.0
    links.new(colour, stained.inputs["A"])
    links.new(darkest.outputs["Value"], stained.inputs["B"])
    return stained.outputs["Result"]


def stain_noise(nodes, links, coords, scale, darkest):
    """A colour multiplier from `darkest` to 1, from noise over the object at this scale per axis."""
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = scale
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    texture = nodes.new("ShaderNodeTexNoise")
    texture.inputs["Detail"].default_value = 6.0
    links.new(mapping.outputs["Vector"], texture.inputs["Vector"])
    level = nodes.new("ShaderNodeMapRange")
    level.inputs["From Min"].default_value = 0.35
    level.inputs["From Max"].default_value = 0.6
    level.inputs["To Min"].default_value = darkest
    level.inputs["To Max"].default_value = 1.0
    links.new(texture.outputs["Fac"], level.inputs["Value"])
    return level.outputs["Result"]


def add_damp(nodes, links, coords, colour):
    """Darkens `colour` towards the ground, up to about DAMP_HEIGHT with a ragged top edge: splash-back and rising damp,
    so the wall's foot is as dark as the ground beside it instead of meeting it along a bright line."""
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Object"], split.inputs["Vector"])
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 2.5
    links.new(coords.outputs["Object"], noise.inputs["Vector"])
    edge = nodes.new("ShaderNodeMapRange")  # the band's top: DAMP_HEIGHT, raised or lowered by the noise
    edge.inputs["To Min"].default_value = DAMP_HEIGHT * 0.5
    edge.inputs["To Max"].default_value = DAMP_HEIGHT * 1.5
    links.new(noise.outputs["Fac"], edge.inputs["Value"])
    height = nodes.new("ShaderNodeMath")
    height.operation = "DIVIDE"
    links.new(split.outputs["Z"], height.inputs[0])
    links.new(edge.outputs["Result"], height.inputs[1])
    dryness = nodes.new("ShaderNodeMapRange")  # 1 - DAMP_DARKENING at the ground, 1 at the band's top and above
    dryness.inputs["To Min"].default_value = 1.0 - DAMP_DARKENING
    dryness.inputs["To Max"].default_value = 1.0
    dryness.interpolation_type = "SMOOTHSTEP"
    links.new(height.outputs["Value"], dryness.inputs["Value"])
    damp = nodes.new("ShaderNodeMix")
    damp.data_type = "RGBA"
    damp.blend_type = "MULTIPLY"
    damp.inputs["Factor"].default_value = 1.0
    links.new(colour, damp.inputs["A"])
    grey = nodes.new("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        links.new(dryness.outputs["Result"], grey.inputs[channel])
    links.new(grey.outputs["Color"], damp.inputs["B"])
    return damp.outputs["Result"]


def random_per_block(nodes):
    """Cycles' random value (0-1) per mesh island: every stone block and tile is its own island."""
    return nodes.new("ShaderNodeNewGeometry").outputs["Random Per Island"]


def shift_per_block(nodes, links, mapping):
    """Moves each block's patch of the scan, so neighbouring stones don't repeat the same markings."""
    per_block = random_per_block(nodes)
    shift = nodes.new("ShaderNodeCombineXYZ")
    for axis, scale in zip(("X", "Y", "Z"), BLOCK_SCAN_SHIFT):
        product = nodes.new("ShaderNodeMath")
        product.operation = "MULTIPLY"
        product.inputs[1].default_value = scale
        links.new(per_block, product.inputs[0])
        links.new(product.outputs["Value"], shift.inputs[axis])
    links.new(shift.outputs["Vector"], mapping.inputs["Location"])


def desaturate(nodes, links, colour, saturation):
    node = nodes.new("ShaderNodeHueSaturation")
    node.inputs["Saturation"].default_value = saturation
    links.new(colour, node.inputs["Color"])
    return node.outputs["Color"]


def colour_per_block(nodes, links, colour, palette):
    """Multiplies `colour` by one palette colour per block."""
    return multiply_by_palette(nodes, links, colour, (random_per_block(nodes), palette))


def multiply_by_palette(nodes, links, colour, pick):
    """Multiplies `colour` by a palette colour; pick: the socket (0-1) that picks it and the palette ((position,
    colour) pairs, blended between)."""
    position, palette = pick
    ramp = nodes.new("ShaderNodeValToRGB")
    elements = ramp.color_ramp.elements
    while len(elements) < len(palette):
        elements.new(0.5)
    for element, (stop, rgb) in zip(elements, palette):
        element.position = stop
        element.color = (*rgb, 1.0)
    links.new(position, ramp.inputs["Fac"])
    product = nodes.new("ShaderNodeMix")
    product.data_type = "RGBA"
    product.blend_type = "MULTIPLY"
    product.inputs["Factor"].default_value = 1.0
    links.new(colour, product.inputs["A"])
    links.new(ramp.outputs["Color"], product.inputs["B"])
    return product.outputs["Result"]


def add_moss(nodes, links, coords, colour, cover):
    """Grows moss over `colour` in ragged patches: `cover` is (share of the surface, full below this height, gone
    above this one). Faces that look up hold more of it; the patches themselves come from noise over the object."""
    share, full_height, bare_height = cover
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Object"], split.inputs["Vector"])
    by_height = nodes.new("ShaderNodeMapRange")
    by_height.inputs["From Min"].default_value = full_height
    by_height.inputs["From Max"].default_value = bare_height
    by_height.inputs["To Min"].default_value = share
    by_height.inputs["To Max"].default_value = 0.0
    links.new(split.outputs["Z"], by_height.inputs["Value"])
    facing = nodes.new("ShaderNodeSeparateXYZ")
    links.new(nodes.new("ShaderNodeNewGeometry").outputs["Normal"], facing.inputs["Vector"])
    by_facing = nodes.new("ShaderNodeMapRange")  # sideways faces keep half, faces looking up all of it
    by_facing.inputs["From Min"].default_value = -0.3
    by_facing.inputs["From Max"].default_value = 0.8
    by_facing.inputs["To Min"].default_value = 0.5
    by_facing.inputs["To Max"].default_value = 1.0
    links.new(facing.outputs["Z"], by_facing.inputs["Value"])
    amount = math_node(nodes, links, "MULTIPLY", by_height.outputs["Result"], by_facing.outputs["Result"])
    return grow_moss(nodes, links, (coords, colour), amount, MOSS_PATCH_SCALE)


def grow_moss(nodes, links, base, amount, patch_scale):
    """Moss over a colour in ragged patches of this scale (noise over metres), as much as `amount` (a socket, the
    share of the surface) gives. base: the texture coordinates and the colour under it."""
    coords, colour = base
    # Noise sits mostly between 0.3 and 0.7: the threshold slides from 0.68 (no moss) to 0.32 (almost all moss).
    threshold = nodes.new("ShaderNodeMath")
    threshold.operation = "MULTIPLY_ADD"
    threshold.inputs[1].default_value = -0.36
    threshold.inputs[2].default_value = 0.68
    links.new(amount, threshold.inputs[0])
    patches = nodes.new("ShaderNodeTexNoise")
    patches.inputs["Scale"].default_value = patch_scale
    patches.inputs["Detail"].default_value = 8.0
    patches.inputs["Roughness"].default_value = 0.65
    links.new(coords.outputs["Object"], patches.inputs["Vector"])
    mask = nodes.new("ShaderNodeMapRange")
    mask.interpolation_type = "SMOOTHSTEP"
    links.new(patches.outputs["Fac"], mask.inputs["Value"])
    links.new(math_node(nodes, links, "SUBTRACT", threshold.outputs["Value"], MOSS_EDGE), mask.inputs["From Min"])
    links.new(math_node(nodes, links, "ADD", threshold.outputs["Value"], MOSS_EDGE), mask.inputs["From Max"])
    moss = moss_colour(nodes, links, coords)
    grown = nodes.new("ShaderNodeMix")
    grown.data_type = "RGBA"
    links.new(mask.outputs["Result"], grown.inputs["Factor"])
    links.new(colour, grown.inputs["A"])
    links.new(moss, grown.inputs["B"])
    return grown.outputs["Result"]


@dataclass(frozen=True)
class RoofMoss:
    """Moss on a roof as a field instead of the height bands of moss_cover: broad patches (about 1 / patch_waves
    metres across) with bare roof between, covering most of `share` of the tiles at the eaves on the side towards
    `shaded_towards` (plan x, y), thinning to `ridge_share` of that by `bare_height` (metres up) and to `sunny_share`
    of it on the far, sunny side. The field is worked out over the roof's corners (kit.ruined_roof.MossField), so the
    moss cushions grow where it is thick, and read here from their ROOF_MOSS_ATTRIBUTE; it follows no tile channel."""

    shaded_towards: tuple
    share: float = 0.75
    ridge_share: float = 0.25
    bare_height: float = 3.5
    sunny_share: float = 0.15
    patch_waves: float = 0.45


ROOF_MOSS_ATTRIBUTE = "RoofMoss"
# The field is only known at the tiles' corners, a tile length apart: within it the moss grows thin and thick in tufts
# (noise this many to a metre, its 0.3-0.7 spread mapped to this share of the cover), so the tile shows through at the
# patches' edges instead of whole tiles turning green.
ROOF_MOSS_TUFT_SCALE = 9.0
ROOF_MOSS_TUFT_COVER = (0.45, 1.0)


def add_roof_moss(nodes, links, coords, colour):
    """Grows a roof's moss over `colour` as thick as its field (ROOF_MOSS_ATTRIBUTE, 0 bare to 1 thick) has it, in
    tufts."""
    field = nodes.new("ShaderNodeAttribute")
    field.attribute_type = "GEOMETRY"
    field.attribute_name = ROOF_MOSS_ATTRIBUTE
    tufts = nodes.new("ShaderNodeTexNoise")
    tufts.inputs["Scale"].default_value = ROOF_MOSS_TUFT_SCALE
    tufts.inputs["Detail"].default_value = 6.0
    links.new(coords.outputs["Object"], tufts.inputs["Vector"])
    cover = nodes.new("ShaderNodeMapRange")
    cover.inputs["From Min"].default_value = 0.3
    cover.inputs["From Max"].default_value = 0.7
    cover.inputs["To Min"].default_value, cover.inputs["To Max"].default_value = ROOF_MOSS_TUFT_COVER
    links.new(tufts.outputs["Fac"], cover.inputs["Value"])
    grown = nodes.new("ShaderNodeMix")
    grown.data_type = "RGBA"
    links.new(math_node(nodes, links, "MULTIPLY", field.outputs["Fac"], cover.outputs["Result"]), grown.inputs["Factor"])
    links.new(colour, grown.inputs["A"])
    links.new(moss_colour(nodes, links, coords), grown.inputs["B"])
    return grown.outputs["Result"]


def add_eroded_joints(nodes, links, mapping, colour, mask_path):
    """Darkens the joints of `colour` (where the scan's mortar mask is white, read through the same box projection) in
    patches, where the mortar washed out. mapping: the texture coordinates and the scan's mapping node."""
    coords, scan_mapping = mapping
    mask = nodes.new("ShaderNodeTexImage")
    mask.image = bpy.data.images.load(str(mask_path.resolve()))
    mask.image.colorspace_settings.name = "Non-Color"
    mask.projection = "BOX"
    mask.projection_blend = 0.2
    links.new(scan_mapping.outputs["Vector"], mask.inputs["Vector"])
    patches = nodes.new("ShaderNodeTexNoise")
    patches.inputs["Scale"].default_value = ERODED_PATCH_SCALE
    links.new(coords.outputs["Object"], patches.inputs["Vector"])
    worn = nodes.new("ShaderNodeMapRange")  # most joints a little washed out, some deeply
    worn.inputs["From Min"].default_value = 0.35
    worn.inputs["From Max"].default_value = 0.65
    worn.inputs["To Min"].default_value = 0.3
    links.new(patches.outputs["Fac"], worn.inputs["Value"])
    amount = math_node(nodes, links, "MULTIPLY", mask.outputs["Color"], worn.outputs["Result"])
    eroded = nodes.new("ShaderNodeMix")
    eroded.data_type = "RGBA"
    eroded.blend_type = "MULTIPLY"
    eroded.inputs["B"].default_value = (ERODED_JOINT_DARKNESS,) * 3 + (1.0,)
    links.new(amount, eroded.inputs["Factor"])
    links.new(colour, eroded.inputs["A"])
    return eroded.outputs["Result"]


def add_lichen(nodes, links, coords, colour, share):
    """Speckles `colour` with lichen rosettes, grey-green and a few ochre, in colonies over at most `share` of the
    surface."""
    rosettes = nodes.new("ShaderNodeTexVoronoi")
    rosettes.inputs["Scale"].default_value = LICHEN_ROSETTES_PER_METRE
    links.new(coords.outputs["Object"], rosettes.inputs["Vector"])
    solid = nodes.new("ShaderNodeMapRange")  # 1 inside a rosette, 0 past its edge
    solid.interpolation_type = "SMOOTHSTEP"
    solid.inputs["From Min"].default_value = LICHEN_ROSETTE[1]
    solid.inputs["From Max"].default_value = LICHEN_ROSETTE[0]
    links.new(rosettes.outputs["Distance"], solid.inputs["Value"])
    colony = nodes.new("ShaderNodeTexNoise")
    colony.inputs["Scale"].default_value = LICHEN_COLONY_SCALE
    colony.inputs["Detail"].default_value = 4.0
    links.new(coords.outputs["Object"], colony.inputs["Vector"])
    # Like the moss: noise sits mostly between 0.3 and 0.7, so this threshold leaves about `share` of it lichen.
    lives = nodes.new("ShaderNodeMapRange")
    lives.interpolation_type = "SMOOTHSTEP"
    lives.inputs["From Min"].default_value = 0.68 - 0.36 * share - MOSS_EDGE
    lives.inputs["From Max"].default_value = 0.68 - 0.36 * share + MOSS_EDGE
    links.new(colony.outputs["Fac"], lives.inputs["Value"])
    cover = math_node(nodes, links, "MULTIPLY", solid.outputs["Result"], lives.outputs["Result"])
    kind = nodes.new("ShaderNodeSeparateColor")  # each rosette's own random colour picks its kind
    links.new(rosettes.outputs["Color"], kind.inputs["Color"])
    ochre = math_node(nodes, links, "GREATER_THAN", kind.outputs["Red"], 1.0 - LICHEN_OCHRE_SHARE)
    lichen = nodes.new("ShaderNodeMix")
    lichen.data_type = "RGBA"
    lichen.inputs["A"].default_value = (*LICHEN_COLOURS[0], 1.0)
    lichen.inputs["B"].default_value = (*LICHEN_COLOURS[1], 1.0)
    links.new(ochre, lichen.inputs["Factor"])
    speckled = nodes.new("ShaderNodeMix")
    speckled.data_type = "RGBA"
    links.new(math_node(nodes, links, "MULTIPLY", cover, LICHEN_OPACITY), speckled.inputs["Factor"])
    links.new(colour, speckled.inputs["A"])
    links.new(lichen.outputs["Result"], speckled.inputs["B"])
    return speckled.outputs["Result"]


def moss_colour(nodes, links, coords):
    """Moss is never one flat green: shaded and sunlit cushions mixed by a finer noise."""
    mottle = nodes.new("ShaderNodeTexNoise")
    mottle.inputs["Scale"].default_value = MOSS_PATCH_SCALE * 6
    links.new(coords.outputs["Object"], mottle.inputs["Vector"])
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = (*MOSS_COLOURS[0], 1.0)
    mix.inputs["B"].default_value = (*MOSS_COLOURS[1], 1.0)
    links.new(mottle.outputs["Fac"], mix.inputs["Factor"])
    return mix.outputs["Result"]


def add_rust_patches(nodes, links, coords, colour):
    """Breaks rusted iron up into patches of orange scale, dull brown and blackened iron (RUST_PATCHES)."""
    patches = nodes.new("ShaderNodeTexNoise")
    patches.inputs["Scale"].default_value = RUST_PATCH_SCALE
    patches.inputs["Detail"].default_value = 4.0
    links.new(coords.outputs["Object"], patches.inputs["Vector"])
    return multiply_by_palette(nodes, links, colour, (patches.outputs["Fac"], RUST_PATCHES))


def add_cavity(nodes, links, colour):
    """Darkens `colour` where the tiles shade each other (laps, the gaps between barrels)."""
    occlusion = nodes.new("ShaderNodeAmbientOcclusion")
    occlusion.only_local = True
    occlusion.samples = 16
    occlusion.inputs["Distance"].default_value = TILE_CAVITY_METRES
    shaded = nodes.new("ShaderNodeMix")
    shaded.data_type = "RGBA"
    shaded.blend_type = "MULTIPLY"
    shaded.inputs["Factor"].default_value = TILE_CAVITY_STRENGTH
    links.new(colour, shaded.inputs["A"])
    links.new(occlusion.outputs["AO"], shaded.inputs["B"])
    return shaded.outputs["Result"]


def math_node(nodes, links, operation, a, b):
    """a (socket) <operation> b (socket or number)."""
    node = nodes.new("ShaderNodeMath")
    node.operation = operation
    links.new(a, node.inputs[0])
    if isinstance(b, float):
        node.inputs[1].default_value = b
    else:
        links.new(b, node.inputs[1])
    return node.outputs["Value"]
