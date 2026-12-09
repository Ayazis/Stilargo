"""Builds the street-facing houses of docs/asset-rollout-plan.md Phase D on the shared kit, each as one FBX plus a .blend:
the corner house, the arcaded townhouse, the tavern and the detached home.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_street_buildings.py -- [--piece <name>] [--preview <folder>]

All four stand free or on corners, so every facade is finished (no party walls).

- CornerHouse (ConceptArt/CanalTown/stilargo-finished-gameplay.png): weathered ochre render over brick, fallen off
  in wide patches low on the walls, stone quoins and architraves, green shutters, a hipped roof with two chimneys.
  The town's most common building, so it gets a 4096 house sheet.
- Townhouse: four storeys of rose render over an arcade of shops (vaulted gallery, rusticated piers), a balcony and
  Juliet railings on the first floor, flower boxes on the second.
- Tavern: terracotta render, an osteria shopfront under a striped awning, a hanging sign and café tables outside.
- DetachedHome: two storeys of cream render in its garden, flower boxes, a hipped roof.

Conventions as in build_house_1.py: metres, origin at the bottom centre of the footprint, Z up, the front faces -Y.
"""
import math
import sys
from pathlib import Path

sys.path.append(str(Path(__file__).resolve().parent))
from kit.arcade import arcade_arch, build_gallery  # noqa: E402
from kit.colours import CANVAS_RED, CREAM, ROSE, SHOP_CREAM, SHOP_OXBLOOD, TERRACOTTA, WEATHERED_OCHRE  # noqa: E402
from kit.fittings import build_cafe_table, build_hanging_sign  # noqa: E402
from kit.house import Building, build_and_export  # noqa: E402
from kit.layout import HouseLayout  # noqa: E402
from kit.mesh import BACK, FRONT, RIGHT  # noqa: E402
from kit.openings import Opening, WindowFates  # noqa: E402
from kit.plaster import PlasterDamage  # noqa: E402


def floor(storeys, storey):
    return sum(storeys[:storey])


def window(storeys, position, spec, surround, kind="window"):
    """An opening at (s, storey): spec = ((bottom above the floor, height to the spring, rise), width)."""
    s, storey = position
    (bottom, height, rise), width = spec
    result = Opening(s, (floor(storeys, storey) + bottom, height, rise), width, kind)
    result.surround = surround
    return result


# ---------------------------------------------------------------- corner house

CORNER_STOREYS = (3.8, 3.3, 3.3)
CORNER_BAY = 2.05
CORNER_GROUND = ((0.85, 1.5, 0.03), 1.0)
CORNER_UPPER = ((0.85, 1.75, 0.03), 1.0)
CORNER_DOOR = ((0.22, 2.6, 0.04), 1.3)
CORNER_FLOWERS = {FRONT: ((1, 1), (3, 1)), RIGHT: ((0, 2),)}  # (bay, storey)
CORNER = Building(
    "CornerHouse",
    HouseLayout(width=12.4, depth=10.0, eaves=sum(CORNER_STOREYS), roof_pitch=math.radians(33), overhang=0.5,
                wall="plaster"),
    {"Plaster": WEATHERED_OCHRE}, seed=201,
    fates=WindowFates(bricked_up=0, broken=0, shutterless=2),
    chimneys=((-3.0, 1.6), (3.4, -1.2)),
    has_quoins=True,
    # The concept's render is gone in wide patches, most of all along the ground floor.
    damage=PlasterDamage(per_metre=1.5, size=(0.3, 1.2), low_share=0.7, low_band=2.6, edge_margin=0.7),
    number="4",
    sheets=(4096, 2048),
    plant_decimate=0.06,  # 56 copies in town
)


def corner_openings(side):
    """Even bays on every side; a door in the middle bay of the two street facades (front and right)."""
    count = max(1, int((side.length - 1.4) // CORNER_BAY))
    first = (side.length - (count - 1) * CORNER_BAY) / 2
    has_door = side.index in (FRONT, RIGHT)
    flowers = CORNER_FLOWERS.get(side.index, ())
    result = []
    for bay in range(count):
        s = first + bay * CORNER_BAY
        if has_door and bay == count // 2:
            result.append(window(CORNER_STOREYS, (s, 0), CORNER_DOOR, "architrave", "door"))
        else:
            result.append(window(CORNER_STOREYS, (s, 0), CORNER_GROUND, "architrave"))
        for storey in (1, 2):
            upper = window(CORNER_STOREYS, (s, storey), CORNER_UPPER, "architrave")
            upper.has_flower_box = (bay, storey) in flowers
            result.append(upper)
    return result


# ---------------------------------------------------------------- townhouse

TOWN_STOREYS = (4.2, 3.3, 3.3, 3.0)
TOWN_BAYS = (0.2, 0.5, 0.8)
TOWN_ARCH = ((0.0, 2.8, 0.9), 1.8)
ARCADE_DEPTH = 1.6
ARCADE_SHOPS = ("FARMACIA", "TABACCHI", "CAFFE")
TOWN_FRENCH = ((0.05, 2.3, 0.1), 0.95)
TOWN_WINDOW = ((0.85, 1.55, 0.1), 0.95)
TOWN_TOP = ((0.8, 1.3, 0.08), 0.9)
TOWN_BACK = ((0.85, 1.4, 0.08), 0.9)
TOWN_DOOR = ((0.22, 2.4, 0.3), 1.2)
TOWNHOUSE = Building(
    "Townhouse",
    HouseLayout(width=8.0, depth=8.0, eaves=sum(TOWN_STOREYS), roof_pitch=math.radians(28), overhang=0.5,
                wall="plaster"),
    {"Plaster": ROSE, "ShopPaint": SHOP_CREAM}, seed=211,
    chimneys=((-1.8, 1.4), (2.0, 1.8)), chimney_size=(0.6, 0.6),
    string_courses=(floor(TOWN_STOREYS, 1) - 0.05, floor(TOWN_STOREYS, 2) - 0.05),
    sheets=(4096, 2048),
    # The gallery and the shops behind its back wall need the room.
    core_front_recess=ARCADE_DEPTH + 1.0,
    plant_decimate=0.07,
)


def townhouse_openings(side):
    storeys = TOWN_STOREYS
    if side.index == FRONT:
        result = []
        for bay, fraction in enumerate(TOWN_BAYS):
            s = side.length * fraction
            (bottom, height, rise), width = TOWN_ARCH
            arch = arcade_arch(s, (bottom, height, rise), width)
            arch.surround = "stone"
            result.append(arch)
            french = window(storeys, (s, 1), TOWN_FRENCH, "stone")
            french.balcony = bay == 1
            french.has_railing = not french.balcony
            result.append(french)
            second = window(storeys, (s, 2), TOWN_WINDOW, "stone")
            second.has_flower_box = True
            result.append(second)
            result.append(window(storeys, (s, 3), TOWN_TOP, "stone"))
        return result
    if side.index == BACK:
        result = [window(storeys, (side.length * 0.5, 0), TOWN_DOOR, "stone", "door")]
        for storey in (1, 2, 3):
            result += [window(storeys, (side.length * f, storey), TOWN_BACK, "stone") for f in TOWN_BAYS]
        return result
    result = []
    for storey in (1, 2):
        result += [window(storeys, (side.length * f, storey), TOWN_WINDOW, "stone") for f in (0.3, 0.7)]
    return result + [window(storeys, (side.length * 0.5, 3), TOWN_TOP, "stone")]


def townhouse_extras(parts, facades):
    side, holes = next((side, holes) for side, holes in facades if side.index == FRONT)
    arches = [o for o in holes if o.kind == "arcade"]
    build_gallery(parts.detail, side, arches, (ARCADE_DEPTH, ARCADE_SHOPS))


# ---------------------------------------------------------------- tavern

TAVERN_STOREYS = (3.6, 3.1, 3.1)
TAVERN_BAYS = (0.2, 0.5, 0.8)
TAVERN_NAME = "OSTERIA"
TAVERN_SHOP = ((0.0, 2.6, 0.02), 3.0)
TAVERN_DOOR = ((0.22, 2.3, 0.4), 1.2)
TAVERN_WINDOW = ((0.85, 1.5, 0.1), 0.95)
TAVERN_TOP = ((0.8, 1.35, 0.08), 0.9)
TAVERN_SIDE_GROUND = ((1.0, 1.6, 0.1), 0.95)
TAVERN_SIGN = (0.55, 3.35)  # (s, bracket height) on the front
TAVERN_TABLES = ((0.6, -5.8), (2.6, -5.8))
TAVERN = Building(
    "Tavern",
    HouseLayout(width=8.0, depth=8.0, eaves=sum(TAVERN_STOREYS), roof_pitch=math.radians(27), overhang=0.45,
                wall="plaster"),
    {"Plaster": TERRACOTTA, "ShopPaint": SHOP_OXBLOOD, "CanvasB": CANVAS_RED}, seed=221,
    chimneys=((-1.6, 1.8),),
    string_courses=(floor(TAVERN_STOREYS, 1) - 0.05,),
    number="1",
    plant_decimate=0.08,
)


def tavern_openings(side):
    storeys = TAVERN_STOREYS
    if side.index == FRONT:
        result = [window(storeys, (side.length * TAVERN_BAYS[0], 0), TAVERN_DOOR, "stone", "door")]
        shop = window(storeys, (side.length * 0.65, 0), TAVERN_SHOP, "stone", "shop")
        shop.shop_name = TAVERN_NAME
        result.append(shop)
        for fraction in TAVERN_BAYS:
            first = window(storeys, (side.length * fraction, 1), TAVERN_WINDOW, "stone")
            first.has_flower_box = True
            result += [first, window(storeys, (side.length * fraction, 2), TAVERN_TOP, "stone")]
        return result
    if side.index == BACK:
        return [window(storeys, (side.length * 0.7, 0), TOWN_DOOR, "stone", "door")] + \
            [window(storeys, (side.length * f, 1), TAVERN_WINDOW, "stone") for f in (0.3, 0.7)]
    result = [window(storeys, (side.length * 0.5, 0), TAVERN_SIDE_GROUND, "stone")]
    result += [window(storeys, (side.length * f, 1), TAVERN_WINDOW, "stone") for f in (0.3, 0.7)]
    return result + [window(storeys, (side.length * f, 2), TAVERN_TOP, "stone") for f in (0.3, 0.7)]


def tavern_extras(parts, facades):
    front = next(side for side, _ in facades if side.index == FRONT)
    build_hanging_sign(parts.detail, front, TAVERN_SIGN, TAVERN_NAME)
    for centre in TAVERN_TABLES:
        build_cafe_table(parts.detail, centre)


# ---------------------------------------------------------------- detached home

HOME_STOREYS = (3.3, 3.0)
HOME_BAYS = (0.22, 0.5, 0.78)
HOME_GROUND = ((1.0, 1.5, 0.1), 0.95)
HOME_UPPER = ((0.85, 1.45, 0.1), 0.95)
HOME_DOOR = ((0.22, 2.3, 0.3), 1.2)
HOME = Building(
    "DetachedHome",
    HouseLayout(width=9.0, depth=9.0, eaves=sum(HOME_STOREYS), roof_pitch=math.radians(26), overhang=0.55,
                wall="plaster"),
    {"Plaster": CREAM}, seed=231,
    chimneys=((2.2, 1.0),),
    number="21",
    plant_decimate=0.07,
)


def home_openings(side):
    storeys = HOME_STOREYS
    if side.index == FRONT:
        result = [window(storeys, (side.length * 0.5, 0), HOME_DOOR, "band", "door")]
        for fraction in (HOME_BAYS[0], HOME_BAYS[2]):
            ground = window(storeys, (side.length * fraction, 0), HOME_GROUND, "band")
            ground.has_flower_box = True
            result.append(ground)
        for fraction in HOME_BAYS:
            upper = window(storeys, (side.length * fraction, 1), HOME_UPPER, "band")
            upper.has_flower_box = fraction != HOME_BAYS[1]
            result.append(upper)
        return result
    if side.index == BACK:
        return [window(storeys, (side.length * 0.7, 0), TOWN_DOOR, "band", "door"),
                window(storeys, (side.length * 0.3, 0), HOME_GROUND, "band")] + \
            [window(storeys, (side.length * f, 1), HOME_UPPER, "band") for f in (0.3, 0.7)]
    return [window(storeys, (side.length * f, storey), HOME_GROUND if storey == 0 else HOME_UPPER, "band")
            for storey in (0, 1) for f in (0.3, 0.7)]


# ---------------------------------------------------------------- pieces

PIECES = {
    "CornerHouse": (CORNER, corner_openings, None),
    "Townhouse": (TOWNHOUSE, townhouse_openings, townhouse_extras),
    "Tavern": (TAVERN, tavern_openings, tavern_extras),
    "DetachedHome": (HOME, home_openings, None),
}


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = [args[args.index("--piece") + 1]] if "--piece" in args else list(PIECES)
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    for name in names:
        building, openings_of, extras = PIECES[name]
        build_and_export(building, openings_of, extras, preview)


if __name__ == "__main__":
    main()
