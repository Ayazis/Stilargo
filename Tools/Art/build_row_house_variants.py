"""Builds the row-house variants (aaa-graphics-plan phase 2.2): frontages of 6, 8 and 10 m, three or four storeys,
gable or hip roofs, the door bay left or right, some with a shop or balconies, so a street's widths, heights and
rooflines differ from house to house. All are 8 m deep like the row plots.

Unity picks one per plot by its frontage and storeys (HouseVariantPicker). Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_row_house_variants.py -- [--piece <name>] [--preview <folder>]
"""
import math
import sys
from pathlib import Path

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402

DEPTH = 8.0
GROUND_STOREY = 3.4
UPPER_STOREY = 3.1
TOP_STOREY = 2.9
BAYS_BY_WIDTH = {6.0: (0.27, 0.73), 8.0: (0.2, 0.5, 0.8), 10.0: (0.14, 0.38, 0.62, 0.86)}


class Variant:
    """One row house; door_bay -1 puts the door in the last bay, which mirrors the facade."""

    def __init__(self, width, storeys, wall, roof="gable", pitch=28, door_bay=0, **style):
        self.width = width
        self.storeys = storeys
        self.wall = wall
        self.roof = roof
        self.pitch = pitch
        self.door_bay = door_bay
        self.shop = style.get("shop", False)
        self.balconies = style.get("balconies", False)
        self.surround = style.get("surround", "band")
        self.shutters = style.get("shutters", "Shutter")
        self.chimneys = style.get("chimneys", (0.3,))

    @property
    def bays(self):
        return BAYS_BY_WIDTH[self.width]

    @property
    def storey_heights(self):
        uppers = [UPPER_STOREY] * (self.storeys - 2) + [TOP_STOREY]
        return [GROUND_STOREY] + uppers


VARIANTS = {
    "RowHouseNarrowA": Variant(6.0, 3, "PlasterCream", pitch=32, door_bay=0, chimneys=(-0.3,)),
    "RowHouseNarrowB": Variant(6.0, 4, "PlasterRose", roof="hip", pitch=26, door_bay=-1, shutters="ShutterFaded"),
    "RowHouseMidA": Variant(8.0, 3, "PlasterSand", pitch=24, door_bay=-1, balconies=True, chimneys=(0.35, -0.3)),
    "RowHouseMidB": Variant(8.0, 4, "PlasterTerracotta", roof="hip", pitch=30, door_bay=0, surround="stone"),
    "RowHouseMidShop": Variant(8.0, 3, "PlasterOchre", pitch=34, door_bay=-1, shop=True),
    "RowHouseWideA": Variant(10.0, 3, "PlasterRose", roof="hip", pitch=25, door_bay=1, surround="stone",
                             chimneys=(-0.35, 0.35)),
    "RowHouseWideB": Variant(10.0, 4, "PlasterCream", pitch=28, door_bay=-1, balconies=True, shutters="ShutterFaded"),
    "RowHouseWideShop": Variant(10.0, 4, "PlasterSand", roof="hip", pitch=31, door_bay=0, shop=True,
                                chimneys=(0.25,)),
}


def door_index(variant):
    return variant.door_bay % len(variant.bays)


def add_ground_floor(house, variant):
    width = variant.width
    door = door_index(variant)
    for index, fraction in enumerate(variant.bays):
        s = width * fraction
        if index == door:
            house.add(kit.FRONT, kit.Opening(s, house.floor(0), 1.2, 2.3, "door", rise=0.35))
        elif variant.shop:
            house.add(kit.FRONT, kit.Opening(s, 0.0, 1.6, 2.6, "shop", rise=0.0, awning=True))
        else:
            house.add(kit.FRONT, kit.Opening(s, 0.95, 1.0, 1.75, paint=variant.shutters))


def add_upper_floors(house, variant):
    last = variant.storeys - 1
    for storey in range(1, variant.storeys):
        balcony = variant.balconies and storey == 1
        height = 1.35 if storey == last else 1.5
        house.windows(kit.FRONT, variant.bays, storey, height=height, balcony=balcony, flowers=storey == 2,
                      paint=variant.shutters)


def add_back(house, variant):
    width = variant.width
    house.add(kit.BACK, kit.Opening(width * 0.72, house.floor(0), 1.0, 2.2, "door", rise=0.0))
    for storey in range(1, variant.storeys):
        house.windows(kit.BACK, (0.3, 0.72), storey, height=1.35, paint="ShutterFaded")


def build_variant(variant):
    def build(parts):
        house = kit.Block((0, 0), variant.width, DEPTH, variant.storey_heights, variant.wall, quoins=False,
                          surround=variant.surround)
        add_ground_floor(house, variant)
        add_upper_floors(house, variant)
        add_back(house, variant)
        kit.build_block(parts.stone, parts.detail, house)
        front = house.side(kit.FRONT)
        kit.build_string_course(parts.detail, front, house.floor(1) - 0.05)
        door_s = variant.width * variant.bays[door_index(variant)]
        lantern_s = door_s + (1.0 if door_s < variant.width / 2 else -1.0)
        kit.build_wall_lantern(parts.detail, front, lantern_s, 2.9)
        kit.front_drainpipes(parts.detail, house)
        roof = kit.roof_over(house, math.radians(variant.pitch), kind=variant.roof, ridge_axis="x")
        kit.build_roof(parts.roof, roof, house)
        for fraction in variant.chimneys:
            kit.build_chimney(parts.detail, roof, variant.width * fraction, 1.6)

    return build


kit.run_pieces({name: kit.Piece(build_variant(variant)) for name, variant in VARIANTS.items()}, seed=11)
