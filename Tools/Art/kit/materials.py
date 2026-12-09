"""The kit's material slots and their Blender look: scanned textures, colour per block, moss, damp and wear.

Slot names are remapped to HDRP materials in Unity; the Blender look only feeds the bake and the previews.
"""
from pathlib import Path

import bpy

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
}
MATERIAL_INDEX = {name: index for index, name in enumerate(MATERIALS)}
GLASS_PREVIEW_OPACITY = 0.45

# Scanned CC0 textures (Poly Haven) under Assets/_Project/Art/Textures, with the metres one tile covers.
# Unity applies the same sets in House1Assets; here they only make the .blend and previews honest.
TEXTURES = {
    "Brick": ("brick_4", 1.05),
    "Stone": ("worn_rock_natural_01", 2.0),
    "StoneDark": ("worn_rock_natural_01", 2.0),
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
BLOCK_PALETTES = {"Stone": STONE_PALETTE, "StoneDark": STONE_PALETTE, "StoneGrime": STONE_PALETTE, "Moss": STONE_PALETTE,
                  "RoofTile": TILE_PALETTE, "RoofTileChannel": TILE_PALETTE, "RoofTileC": TILE_PALETTE}
# The stone scan alone is saturated ochre (mean linear 0.40, 0.28, 0.15); limestone reads greyer.
BLOCK_SATURATION = {"Stone": 0.7, "StoneDark": 0.7, "StoneGrime": 0.7, "Moss": 0.7}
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
# Render darkened and streaked per facade (kit.plaster.paint_facade_grime): a colour multiplier image read through the
# render's facade UVs.
FACADE_GRIME_SLOTS = ("Plaster",)
FACADE_GRIME_IMAGE = "FacadeGrime"
# The wall-foot debris is ground, not wall: it takes no damp band (it would turn black against the street).
GROUND_MATERIALS = ("Soil", "Grit")


def moss_cover(eaves):
    """Where moss grows, per slot: (share of the surface, full below this height, gone above this one, metres), with
    more on faces that look up. Low on the walls where the stone stays damp; on the roof it gathers towards the eaves,
    most in the channels."""
    return {"Moss": (0.9, 0.0, 1.2), "StoneGrime": (0.3, 0.0, 1.0),
            "RoofTile": (0.15, eaves, eaves + 0.9), "RoofTileChannel": (0.4, eaves, eaves + 1.5)}


def make_materials(layout, colours=None):
    """Every slot's Blender look; colours: the building's own colour for some slots (e.g. its plaster)."""
    cover = moss_cover(layout.eaves)
    for name, colour in {**MATERIALS, **(colours or {})}.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*colour, 1.0)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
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
            add_box_projected_texture(material, TEXTURES[name], cover.get(name))


def add_box_projected_texture(material, texture, moss):
    """World-scale box projection, the Blender counterpart of Unity's triplanar mapping. texture: (set, metres per
    tile); moss: the slot's moss cover, or None."""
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
    if name in FACADE_GRIME_SLOTS:
        colour = add_facade_grime(nodes, links, colour)
    if name in BLOCK_SATURATION:
        colour = desaturate(nodes, links, colour, BLOCK_SATURATION[name])
    if name in BLOCK_PALETTES:
        colour = colour_per_block(nodes, links, colour, BLOCK_PALETTES[name])
    if moss is not None:
        colour = add_moss(nodes, links, coords, colour, moss)
    if name == "MossClump":
        colour = moss_colour(nodes, links, coords)
    if name in ROOF_TILES:
        colour = add_cavity(nodes, links, colour)
    colour = add_wear(nodes, links, coords, colour)
    if name not in GROUND_MATERIALS:
        colour = add_damp(nodes, links, coords, colour)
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


def facade_grime_image():
    """The image the render's grime is painted into; neutral (1) until kit.plaster paints it."""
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
    ramp = nodes.new("ShaderNodeValToRGB")
    elements = ramp.color_ramp.elements
    while len(elements) < len(palette):
        elements.new(0.5)
    for element, (position, rgb) in zip(elements, palette):
        element.position = position
        element.color = (*rgb, 1.0)
    links.new(random_per_block(nodes), ramp.inputs["Fac"])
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
    # Noise sits mostly between 0.3 and 0.7: the threshold slides from 0.68 (no moss) to 0.32 (almost all moss).
    threshold = nodes.new("ShaderNodeMath")
    threshold.operation = "MULTIPLY_ADD"
    threshold.inputs[1].default_value = -0.36
    threshold.inputs[2].default_value = 0.68
    links.new(amount, threshold.inputs[0])
    patches = nodes.new("ShaderNodeTexNoise")
    patches.inputs["Scale"].default_value = MOSS_PATCH_SCALE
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
