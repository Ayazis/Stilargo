"""The material slots of the remains (things left outside for a century), added to canal_kit's tables like
kit.interior_slots; Unity maps the same names. Colours are linear tints over the slot's scan.

Scans aged by a package script get their own `Scan<Name>` slot at run time (register_scan_slot)."""

# The linear values of the game's tints (RemainsLooks.cs).
REMAINS_COLOURS = {
    "RustedPaint": (0.477, 0.448, 0.3931),
    "RustedPaintRed": (0.3185, 0.0732, 0.055),
    "RustedPaintGreen": (0.1706, 0.2738, 0.1473),
    "RustedPaintBlue": (0.1473, 0.2429, 0.3424),
    "RustedPaintYellow": (0.477, 0.3185, 0.1065),
    "CorrugatedIron": (0.7106, 0.6739, 0.6383),
    "PerishedRubber": (0.0085, 0.0083, 0.0079),
    "Burlap": (0.3424, 0.2957, 0.214),
    "RottenCanvas": (0.1473, 0.1706, 0.1065),
    "OldConcrete": (0.233, 0.233, 0.214),
}
# Slot: (texture set under Assets/_Project/Art/Textures, metres one tile covers).
REMAINS_TEXTURES = {
    "RustedPaint": ("PaintedMetal011", 1.0),
    "RustedPaintRed": ("PaintedMetal011", 1.0),
    "RustedPaintGreen": ("PaintedMetal011", 1.0),
    "RustedPaintBlue": ("PaintedMetal011", 1.0),
    "RustedPaintYellow": ("PaintedMetal011", 1.0),
    "CorrugatedIron": ("rusty_metal_04", 1.0),
    "PerishedRubber": ("weathered_grime", 0.5),
    "Burlap": ("hessian_230", 0.5),
    "RottenCanvas": ("hessian_230", 0.5),
    "OldConcrete": ("plastered_wall", 1.5),
}
# OldConcrete and PerishedRubber are box projected; the rest follow their UVs, which are in metres.
REMAINS_UV_MAPPED = ("RustedPaint", "RustedPaintRed", "RustedPaintGreen", "RustedPaintBlue", "RustedPaintYellow",
                     "CorrugatedIron", "Burlap", "RottenCanvas")
REMAINS_FINISHES = {
    "RustedPaint": (0.55, 0.2),
    "CorrugatedIron": (0.6, 0.35),
    "PerishedRubber": (0.75, 0.0),
}
SCAN_PREFIX = "Scan"
SCAN_STAND_IN = (0.18, 0.15, 0.12)


def register_scan_slot(name):
    """Adds `Scan<name>` to canal_kit's table for this run and returns the slot name."""
    import bpy

    import canal_kit

    slot = SCAN_PREFIX + name
    if slot in canal_kit.INTERIOR_COLOURS:
        raise ValueError(f"{slot} belongs to the start house; give the model another name")
    if slot not in canal_kit.MATERIALS:
        canal_kit.MATERIALS[slot] = SCAN_STAND_IN
        canal_kit.MATERIAL_INDEX[slot] = len(canal_kit.MATERIAL_INDEX)
    if slot not in bpy.data.materials:
        material = bpy.data.materials.new(slot)
        material.use_nodes = True
        material.diffuse_color = (*SCAN_STAND_IN, 1.0)
    return slot
