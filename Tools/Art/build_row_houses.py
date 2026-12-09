"""Builds the row houses on the shared kit (docs/asset-rollout-plan.md Phases B and C) and exports each as one FBX plus
a .blend.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_row_houses.py -- [--piece <name>] [--preview <folder>]

Frontages of 6, 8 and 10 m, three or four storeys, gable or hip roofs, the door bay left, right or in between, some with
shopfronts or balconies, each in its own render colour, so a street's widths, heights and rooflines differ from house
to house. All are 8 m deep like the row plots, with plain party walls where their neighbours stand. Unity picks one per
plot by its frontage and storeys (HouseVariantPicker; the list is in CanalTownModelAssets).

Conventions as in build_house_1.py: metres, origin at the bottom centre of the footprint, Z up, the front faces -Y.
"""
import math
import sys
from dataclasses import dataclass, field
from pathlib import Path

sys.path.append(str(Path(__file__).resolve().parent))
from kit.colours import CANVAS_GREEN, CANVAS_RED, CREAM, OCHRE, ROSE, SAND, SHOP_GREEN, SHOP_OXBLOOD, TERRACOTTA  # noqa: E402
from kit.house import Building, build_and_export  # noqa: E402
from kit.layout import HouseLayout  # noqa: E402
from kit.mesh import BACK, FRONT, LEFT, RIGHT  # noqa: E402
from kit.openings import Opening, WindowFates  # noqa: E402

DEPTH = 8.0
GROUND_STOREY = 3.4
UPPER_STOREY = 3.1
TOP_STOREY = 2.9
BAYS_BY_WIDTH = {6.0: (0.27, 0.73), 8.0: (0.2, 0.5, 0.8), 10.0: (0.14, 0.38, 0.62, 0.86)}
BACK_BAYS = (0.28, 0.72)
VERGE = 0.05
SHEET_SIZE = 2048
PARTY_SIDES = (LEFT, RIGHT)

# (bottom above the storey's floor, height to the arch spring, arch rise), width.
GROUND_WINDOW = ((0.95, 1.55, 0.12), 1.0)
FRENCH_WINDOW = ((0.12, 2.2, 0.1), 0.95)
UPPER_WINDOW = ((0.85, 1.5, 0.1), 0.95)
TOP_WINDOW = ((0.8, 1.3, 0.08), 0.9)
BACK_WINDOW = ((0.85, 1.45, 0.08), 0.9)
DOOR = ((0.22, 2.2, 0.55), 1.2)
BACK_DOOR = ((0.22, 2.1, 0.06), 1.0)
SHOP = ((0.0, 2.6, 0.02), 1.9)

@dataclass(frozen=True)
class RowHouse:
    """One row house. door_bay counts from the left, -1 is the last bay. balcony: French windows on the first floor,
    the middle one with a balcony, the others with Juliet railings. flower_bays: top-floor windows with flower boxes.
    chimneys: plan positions (x, y). colours: the building's own render (and shop) colours. seed: its own random draws."""

    width: float
    storeys: int
    colours: dict
    seed: int
    roof: str = "gable"
    pitch: float = 28.0
    door_bay: int = 0
    shop: str = None  # the shop's name, for a shopfront in every other ground-floor bay
    balcony: bool = False
    surround: str = "band"
    flower_bays: tuple = ()
    chimneys: tuple = ((2.0, 1.2),)
    number: str = "7"
    fates: WindowFates = field(default_factory=lambda: WindowFates(bricked_up=0, broken=0, shutterless=1))

    @property
    def bays(self):
        return BAYS_BY_WIDTH[self.width]

    @property
    def storey_heights(self):
        return (GROUND_STOREY,) + (UPPER_STOREY,) * (self.storeys - 2) + (TOP_STOREY,)

    def building(self, name):
        return Building(name, self.layout, self.colours, self.seed, fates=self.fates, chimneys=self.chimneys,
                        party_sides=PARTY_SIDES, string_courses=(self.floor(1) - 0.05,), number=self.number,
                        sheets=(SHEET_SIZE, SHEET_SIZE))

    @property
    def layout(self):
        return HouseLayout(width=self.width, depth=DEPTH, eaves=sum(self.storey_heights), roof=self.roof,
                           roof_pitch=math.radians(self.pitch), wall="plaster", verge_overhang=VERGE)

    def floor(self, storey):
        return sum(self.storey_heights[:storey])


VARIANTS = {
    "RowHouse": RowHouse(8.0, 3, {"Plaster": OCHRE}, seed=111, door_bay=0, flower_bays=(1, 2),
                         chimneys=((2.2, 1.6),), number="7"),
    "RowHouseNarrowA": RowHouse(6.0, 3, {"Plaster": CREAM}, seed=121, pitch=32, door_bay=0, flower_bays=(1,),
                                chimneys=((-1.8, 1.2),), number="3"),
    "RowHouseNarrowB": RowHouse(6.0, 4, {"Plaster": ROSE}, seed=131, roof="hip", pitch=26, door_bay=-1,
                                flower_bays=(0,), chimneys=((1.5, 0.8),), number="5"),
    "RowHouseMidA": RowHouse(8.0, 3, {"Plaster": SAND}, seed=101, pitch=24, door_bay=-1, balcony=True,
                             flower_bays=(0, 2), chimneys=((2.8, 1.2), (-2.4, 1.2)), number="11"),
    "RowHouseMidB": RowHouse(8.0, 4, {"Plaster": TERRACOTTA}, seed=141, roof="hip", pitch=30, door_bay=0,
                             surround="stone", flower_bays=(1,), chimneys=((-2.0, 1.0),), number="9",
                             fates=WindowFates(bricked_up=1, broken=0, shutterless=1)),
    "RowHouseMidShop": RowHouse(8.0, 3, {"Plaster": OCHRE, "ShopPaint": SHOP_GREEN, "CanvasB": CANVAS_GREEN},
                                seed=151, pitch=34, door_bay=-1, shop="DROGHERIA", flower_bays=(0,),
                                chimneys=((-2.6, 1.4),), number="13"),
    "RowHouseWideA": RowHouse(10.0, 3, {"Plaster": ROSE}, seed=161, roof="hip", pitch=25, door_bay=1,
                              surround="stone", flower_bays=(0, 3), chimneys=((-3.5, 1.2), (3.5, 1.2)), number="15"),
    "RowHouseWideB": RowHouse(10.0, 4, {"Plaster": CREAM}, seed=171, pitch=28, door_bay=-1, balcony=True,
                              flower_bays=(1, 2), chimneys=((-2.5, 1.4),), number="17"),
    "RowHouseWideShop": RowHouse(10.0, 4, {"Plaster": SAND, "ShopPaint": SHOP_OXBLOOD, "CanvasB": CANVAS_RED},
                                 seed=181, roof="hip", pitch=31, door_bay=0, shop="PANETTERIA", flower_bays=(2,),
                                 chimneys=((2.5, 1.0),), number="19"),
}


def opening(house, s, storey, spec, kind="window"):
    (bottom, height, rise), width = spec
    result = Opening(s, (house.floor(storey) + bottom, height, rise), width, kind)
    result.surround = house.surround
    return result


def front_openings(house, side):
    door = house.door_bay % len(house.bays)
    balcony_bay = len(house.bays) // 2
    result = []
    for bay, fraction in enumerate(house.bays):
        s = side.length * fraction
        if bay == door:
            result.append(opening(house, s, 0, DOOR, "door"))
        elif house.shop:
            shop = opening(house, s, 0, SHOP, "shop")
            shop.shop_name = house.shop
            result.append(shop)
        else:
            result.append(opening(house, s, 0, GROUND_WINDOW))
        for storey in range(1, house.storeys):
            is_top = storey == house.storeys - 1
            if storey == 1 and house.balcony:
                french = opening(house, s, 1, FRENCH_WINDOW)
                french.balcony = bay == balcony_bay
                french.has_railing = not french.balcony
                result.append(french)
                continue
            window = opening(house, s, storey, TOP_WINDOW if is_top else UPPER_WINDOW)
            window.has_flower_box = is_top and bay in house.flower_bays
            result.append(window)
    return result


def back_openings(house, side):
    first, second = (side.length * fraction for fraction in BACK_BAYS)
    result = [opening(house, first, 0, BACK_WINDOW), opening(house, second, 0, BACK_DOOR, "door")]
    for storey in range(1, house.storeys):
        result += [opening(house, s, storey, BACK_WINDOW) for s in (first, second)]
    return result


def openings(house, side):
    """Windows and doors front and back; the party walls (left, right) are blind."""
    if side.index == FRONT:
        return front_openings(house, side)
    if side.index == BACK:
        return back_openings(house, side)
    return []


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = [args[args.index("--piece") + 1]] if "--piece" in args else list(VARIANTS)
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    for name in names:
        house = VARIANTS[name]
        build_and_export(house.building(name), lambda side, house=house: openings(house, side), preview=preview)


if __name__ == "__main__":
    main()