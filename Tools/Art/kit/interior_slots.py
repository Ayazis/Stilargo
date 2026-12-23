"""The start house's material slots (docs/start-house-model-contract.md), shared by canal_kit and kit.materials.

Plain data: both tables take it at their end, and canal_kit.add_interior_surface builds the preview look from it.
Colours are linear: the preview colour of a plain slot, or the tint multiplied over its scan.
"""

INTERIOR_COLOURS = {
    # The game tints the paint per room; these two show which side is which.
    "RoomPaintFront": (0.456, 0.434, 0.361),  # #B4B0A2, off-white
    "RoomPaintBack": (0.258, 0.301, 0.227),  # #8B9583, green-grey
    "PlasterEdge": (0.48, 0.5, 0.54),
    "WallCut": (0.13, 0.17, 0.26),
    "GreyBoards": (1.0, 1.0, 1.0),
    "GreyBoardsDark": (0.62, 0.62, 0.62),
    "GreyWood": (0.85, 0.84, 0.8),
    "GreyWoodDark": (0.45, 0.44, 0.42),
    "RustedMetal": (1.0, 1.0, 1.0),
    "CastIron": (0.42, 0.4, 0.4),
    "ChippedEnamel": (0.6, 0.6, 0.55),
    "FadedPlastic": (0.25, 0.235, 0.19),
    "DarkGlass": (0.018, 0.022, 0.022),
    "Ceramic": (0.8, 0.8, 0.78),
    "KitchenTile": (0.7, 0.62, 0.5),
    "GardenSoil": (0.8, 1.1, 1.8),
    "LitterPlaster": (0.5, 0.5, 0.53),
    "LitterLeaf": (1.2, 0.9, 0.7),
    # Scanned models keep their scan's material; these stand in until the model's script gives them its textures.
    "ScanTelevision": (0.05, 0.04, 0.03),
    "ScanCooker": (0.55, 0.53, 0.48),
    "ScanToolbox": (0.13, 0.05, 0.035),
    "ScanChair": (0.18, 0.15, 0.12),
    "ScanTable": (0.18, 0.15, 0.12),
    "ScanBed": (0.12, 0.09, 0.07),
    "ScanNightstand": (0.15, 0.11, 0.08),
    # The start house's modelled bricks: dull clay, sooty or damp, and washed with lime.
    "OldBrick": (0.36, 0.235, 0.18),
    "OldBrickDark": (0.17, 0.125, 0.105),
    "OldBrickPale": (0.46, 0.385, 0.31),
}
# Slot: (texture set under Assets/_Project/Art/Textures, metres one tile covers).
INTERIOR_TEXTURES = {
    "RoomPaintFront": ("room_paint", 1.8),
    "RoomPaintBack": ("room_paint", 1.8),
    "PlasterEdge": ("weathered_grime", 0.5),
    "WallCut": ("brick_4", 1.05),
    "GreyBoards": ("grey_boards", 1.5),
    "GreyBoardsDark": ("grey_boards", 1.5),
    "GreyWood": ("grey_boards", 1.5),
    "GreyWoodDark": ("grey_boards", 1.5),
    "RustedMetal": ("rusty_metal_04", 1.0),
    "CastIron": ("rusty_metal_04", 1.0),
    "ChippedEnamel": ("PaintedMetal012", 1.0),
    "FadedPlastic": ("weathered_grime", 0.6),
    "Ceramic": ("weathered_grime", 0.5),
    "KitchenTile": ("Tiles133D", 1.2),
    "GardenSoil": ("farm_soil", 1.0),
    "LitterPlaster": ("weathered_grime", 0.6),
    "OldBrick": ("weathered_grime", 0.5),
    "OldBrickDark": ("weathered_grime", 0.5),
    "OldBrickPale": ("weathered_grime", 0.5),
}
INTERIOR_CARD_ATLASES = {"LitterLeaf": "ivy_cards"}
# Mapped through the mesh UVs in metres instead of box projection, so the grain follows each board.
UV_MAPPED_SLOTS = ("GreyBoards", "GreyBoardsDark")
# Slot: (roughness, metallic) where it differs from a plain matte surface. Only seen on untextured parts of a preview
# and where the scan brings no roughness of its own.
DEFAULT_FINISH = (0.85, 0.0)
INTERIOR_FINISHES = {
    "RustedMetal": (0.65, 0.2),
    "CastIron": (0.5, 0.5),
    "ChippedEnamel": (0.35, 0.0),
    "FadedPlastic": (0.5, 0.0),
    "DarkGlass": (0.08, 0.0),
    "Ceramic": (0.2, 0.0),
    "KitchenTile": (0.3, 0.0),
    "ScanCooker": (0.4, 0.0),
    "ScanToolbox": (0.5, 0.4),
}
