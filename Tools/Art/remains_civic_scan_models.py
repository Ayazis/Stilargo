"""The Civic package's scanned models: church, school, pharmacy and room finds, aged and arranged."""
import math
import random

from mathutils import Matrix

from kit.aged_scan import (ON_BACK, ON_SIDE, RUSTED_METAL, UPRIGHT, Pose)
from canal_kit import MATERIAL_INDEX
from kit.props import at, lump, new_mesh
from remains_civic_scans import (BARBER_CHAIR, DUSTY_BOTTLE, PLASTER, SET_CEMENT, SLATE_BOARD, SMALL_SHEET, STONE_GREY, as_kit,
                                 centred, one_slot, part_of, piece, put, repainted_as, restyle)
from remains_rooms_recipes import (GREY_BLUE, GREY_GREEN, METAL_INDOORS, TARNISHED, WOOD_INDOORS,
                                   calmed, painted_metal_indoors, painted_out)
from remains_rooms_surgery import Piece
from remains_street_moves import bounds, cut, decimated, merge, reslotted, rested

ENAMEL_GREY = painted_metal_indoors(GREY_GREEN)
HAND_LIMIT = 7900  # triangles


# ---------------------------------------------------------------- church

def statue_headless():
    mesh = piece("StatueHeadless", "gothic_statue", STONE_GREY, limit=18000)
    cut(mesh, (0.0, 0.0, 1.43), (0.12, -0.15, 1.0), "StoneDark", ragged=0.025, seed="head")
    return centred(mesh)


def lantern_iron_fallen():
    mesh = piece("LanternIronFallen", "lantern_chandelier_01", RUSTED_METAL, Pose(roll=97.0, turn=25.0),
                 damage=0.6, strip=("glass", "lamp"))
    return rested(mesh, 0.015)


# ---------------------------------------------------------------- school

def chalkboard_standing():
    mesh = piece("ChalkboardStanding", "standing_chalkboard_01", WOOD_INDOORS, damage=0.55)
    restyle("ScanChalkboardStandingBoard", SLATE_BOARD)
    return mesh


def projector_film():
    return piece("ProjectorFilm", "filmstrip_projector_8mm", painted_out(painted_metal_indoors(GREY_BLUE)),
                 damage=0.5, limit=7800, parts=lambda name: not name.endswith("cable_curve"))


CHEMISTRY_SPOTS = (
    # part, x, y, turn, lying degrees
    ("test_tube_stand_a", -0.06, 0.08, 4.0, 0.0), ("test_tube_stand_b", 0.26, 0.06, -12.0, 0.0),
    ("bunsen_burner", -0.30, 0.05, 30.0, 0.0), ("beaker_large", 0.40, -0.05, 0.0, 0.0),
    ("beaker_med", 0.22, -0.13, 0.0, 0.0), ("beaker_small", 0.08, -0.10, 0.0, 96.0),
    ("bottle_dark_a", -0.45, -0.08, 0.0, 0.0), ("bottle_dark_c", -0.38, 0.03, 0.0, 0.0),
    ("bottle_clear_d", -0.24, -0.12, 70.0, 92.0), ("bottle_dark_e", -0.08, -0.11, 0.0, 0.0),
    ("bottle_clear_b", -0.47, 0.09, 0.0, 0.0), ("test_tube_a", 0.00, -0.17, 62.0, 90.0),
    ("test_tube_b", 0.04, -0.15, 115.0, 90.0),
)


def science_kit_dusty():
    mesh = new_mesh()
    for part, x, y, turn, lying in CHEMISTRY_SPOTS:
        found = part_of("ScienceKitDusty", "chemistry_set", METAL_INDOORS,
                        [f"chemistry_set_{part}"], damage=0.35)
        put(mesh, found, x, y, turn=turn, roll=lying)
    one_slot(mesh, "ScienceKitDusty")
    return decimated(mesh, HAND_LIMIT)


def microscope_old():
    mesh = piece("MicroscopeOld", "vintage_microscope", painted_out(TARNISHED), damage=0.45, size=SMALL_SHEET)
    one_slot(mesh, "MicroscopeOld")
    return decimated(mesh, 7500)


# ---------------------------------------------------------------- pharmacy

def apothecary_drawers():
    def part(suffix):
        return part_of("ApothecaryDrawers", "vintage_wooden_drawer_01", WOOD_INDOORS,
                       [f"vintage_wooden_drawer_01_{suffix}"], damage=0.55)

    cabinet = part("body")
    for suffix in ("drawer01", "drawer05"):
        merge(cabinet, part(suffix))
    half_out = part("drawer03")
    merge(cabinet, half_out, at(0.0, -0.24, -0.045) @ Matrix.Translation((0.55, 0.0, 0.75))
          @ at(rx=10.0, rz=4.0) @ Matrix.Translation((-0.55, 0.0, -0.75)))
    # One front leg has given way, so the whole cabinet leans.
    cabinet.bm.transform(at(ry=9.0))
    mesh = new_mesh()
    merge(mesh, rested(cabinet, 0.02))
    put(mesh, part("drawer02"), -0.30, -0.93, turn=24.0)
    put(mesh, part("drawer04"), 0.42, -0.86, turn=-38.0, roll=92.0)
    put(mesh, part("drawer06"), 1.05, -0.55, turn=65.0, tip=180.0)
    return centred(mesh, 0.01)


def extinguisher_rusted():
    mesh = piece("ExtinguisherRusted", "korean_fire_extinguisher_01", painted_out(RUSTED_METAL), damage=0.5,
                 strip=("glass", "paper"), limit=7500)
    bottle = Piece(mesh.bm)
    # The scan stands in a floor holder; only the bottle is left.
    bottle.remove([face for island in bottle.islands() if island.high.z < 0.15 for face in island.faces])
    mesh.bm.transform(at(rz=20.0) @ at(ry=92.0))
    return rested(centred(mesh), 0.012)


def barber_chair_torn():
    mesh = piece("BarberChairTorn", "BarberShopChair_01", BARBER_CHAIR, damage=0.7)
    rng = random.Random("barber stuffing")
    for x, y, z, size in ((0.07, -0.10, 0.70, 0.13), (-0.08, -0.02, 0.69, 0.09), (0.05, 0.25, 1.05, 0.08),
                          (0.30, -0.45, 0.02, 0.12), (-0.34, -0.20, 0.02, 0.09)):
        lump(mesh, (x, y, z), (size, size * 0.8, size * 0.45), "Burlap", rng, roughness=0.5)
    return mesh


def ceiling_fan_fallen():
    fan = piece("CeilingFanFallen", "ceiling_fan", ENAMEL_GREY, Pose(tip=180.0), damage=0.65, limit=9000)
    low, _ = bounds(fan)
    for vert in fan.bm.verts:
        reach = math.hypot(vert.co.x, vert.co.y)
        if reach > 0.2:
            bearing = math.atan2(vert.co.y, vert.co.x)
            droop = 0.55 + 0.45 * math.sin(bearing * 1.5 + 0.8)
            vert.co.z -= droop * (reach - 0.2) ** 1.3 * 0.62
    fan.bm.transform(at(rx=9.0, ry=-6.0))
    return rested(centred(fan), 0.02)


# ---------------------------------------------------------------- rooms

def spinning_wheel_old():
    return piece("SpinningWheelOld", "spinning_wheel_01", WOOD_INDOORS, damage=0.5, limit=20000)


def stool_iron_tall():
    return piece("StoolIronTall", "metal_stool_01", RUSTED_METAL, damage=0.45)


def stool_iron_low():
    mesh = piece("StoolIronLow", "metal_stool_02", RUSTED_METAL, Pose(roll=104.0, turn=35.0), damage=0.55)
    return rested(mesh, 0.01)


def radio_transceiver_old():
    return piece("RadioTransceiverOld", "vintage_radio_transceiver", painted_out(calmed(METAL_INDOORS, 0.6)), damage=0.4,
                 limit=10000, parts=lambda name: "curve" not in name)


def lamp_caged_fallen():
    mesh = piece("LampCagedFallen", "caged_hanging_light", RUSTED_METAL, Pose(tip=-89.0, turn=10.0), damage=0.55,
                 limit=8000)
    return rested(mesh, 0.012)


def light_tubes_fallen():
    mesh = new_mesh()
    for variant, x, y, turn, tip, lift in (("d", 0.0, 0.0, 8.0, 0.0, 0.0), ("f", 0.18, 0.12, 64.0, 180.0, 0.025),
                                           ("a", -0.22, -0.16, -31.0, 75.0, 0.0)):
        fitting = part_of("LightTubesFallen", "mounted_fluorescent_lights", painted_out(ENAMEL_GREY),
                          [f"mounted_fluorescent_lights_{variant}"], damage=0.55)
        glass = MATERIAL_INDEX.get("ScanLightTubesFallenGlass")
        reslotted([face for face in fitting.bm.faces if face.material_index == glass], fitting, "Ceramic")
        put(mesh, fitting, x, y, z=lift, turn=turn, tip=tip)
    one_slot(mesh, "LightTubesFallen")
    return decimated(centred(mesh), HAND_LIMIT)


def kitchen_tools_old():
    mesh = new_mesh()
    pot = piece("KitchenToolsPot", "brass_pot_02", TARNISHED, damage=0.55, limit=2500)
    bowl = piece("KitchenToolsBowl", "wooden_bowl_01", WOOD_INDOORS, size=SMALL_SHEET, limit=2000)
    spoon = piece("KitchenToolsSpoon", "wooden_spoon", WOOD_INDOORS, size=SMALL_SHEET, limit=900)
    board = piece("KitchenToolsBoard", "wooden_cutting_board", WOOD_INDOORS, size=SMALL_SHEET)
    put(mesh, board, 0.06, 0.04, turn=-18.0)
    put(mesh, pot, -0.27, 0.07, turn=30.0, roll=14.0)
    put(mesh, bowl, 0.33, -0.10, tip=168.0, roll=10.0)
    put(mesh, spoon, 0.04, -0.20, turn=72.0)
    return centred(mesh, 0.004)


def bottles_cellar():
    bottles = [piece("BottlesCellarGlass", "wine_bottles_01", DUSTY_BOTTLE, parts=[f"wine_bottles_01_{kind}"],
                     size=SMALL_SHEET, limit=450)
               for kind in ("bordeaux", "burgundy", "champagne")]
    mesh = new_mesh()
    rng = random.Random("cellar bottles")
    # A collapsed stack lying on the floor, a few still standing beside it.
    for row, count, height in ((0, 5, 0.0), (1, 4, 0.068), (2, 2, 0.136)):
        for i in range(count):
            bottle = bottles[rng.randrange(3)]
            put(mesh, bottle, -0.30 + i * 0.083 + row * 0.043, rng.uniform(-0.02, 0.02), z=height,
                turn=rng.choice((0.0, 180.0)) + rng.uniform(-4, 4), tip=90.0)
    for x, y in ((0.22, 0.10), (0.31, 0.03), (0.26, -0.09)):
        put(mesh, bottles[rng.randrange(3)], x, y, turn=rng.uniform(0, 360))
    put(mesh, bottles[1], -0.05, -0.30, turn=68.0, tip=90.0)
    keeper = one_slot(mesh, "BottlesCellarGlass")
    repainted_as(keeper, "wine_bottles_01")
    restyle(keeper, DUSTY_BOTTLE)
    bleach = piece("BottlesCellarBleach", "bleach_bottle", painted_out(METAL_INDOORS), damage=0.5,
                   size=SMALL_SHEET, limit=1500)
    put(mesh, bleach, -0.40, -0.18, turn=40.0, roll=93.0)
    return centred(mesh)


def drill_press_rusted():
    return piece("DrillPressRusted", "drill_press_01", painted_out(RUSTED_METAL), damage=0.45, limit=18000)


def hand_tools_rusted():
    mesh = new_mesh()
    for scan_id, pose, x, y, turn in (("combination_wrench", UPRIGHT, -0.27, 0.0, 12.0),
                                      ("ratchet_wrench", ON_BACK, -0.17, -0.02, -16.0),
                                      ("flathead_screwdriver", ON_BACK, -0.08, 0.03, 28.0),
                                      ("screwdrivers_02", UPRIGHT, 0.02, -0.01, -9.0)):
        tool = piece(f"HandTools{scan_id.title().replace('_', '')}", scan_id, RUSTED_METAL, pose, limit=900)
        put(mesh, as_kit(tool, "RustedMetal"), x, y, turn=turn)
    for name, scan_id, pose, x, y, turn in (("Trowel", "trowel_01", UPRIGHT, 0.16, 0.02, 35.0),
                                            ("Torch", "propane_torch", ON_SIDE, 0.26, -0.08, 70.0),
                                            ("Spray", "lubricant_spray", ON_SIDE, 0.22, 0.17, -20.0)):
        tool = piece(f"HandTools{name}", scan_id, painted_out(RUSTED_METAL), pose, damage=0.3, size=SMALL_SHEET,
                     limit=1200)
        put(mesh, tool, x, y, turn=turn)
    return centred(mesh, 0.002)


def cement_bags_hardened():
    bag = piece("CementBagsHardened", "cement_bag", SET_CEMENT, damage=0.6)
    mesh = new_mesh()
    put(mesh, bag, -0.25, 0.0, z=-0.015, turn=4.0)
    put(mesh, bag, 0.25, 0.03, z=-0.015, turn=-7.0)
    put(mesh, bag, 0.0, -0.02, z=0.13, turn=82.0, roll=3.0)
    put(mesh, bag, 0.60, -0.05, z=0.0, turn=-24.0, roll=-13.0)
    rng = random.Random("cement spill")
    for _ in range(9):
        size = rng.uniform(0.04, 0.11)
        lump(mesh, (rng.uniform(0.35, 0.85), rng.uniform(-0.55, -0.3), size * 0.2),
             (size, size * 0.8, size * 0.55), "OldConcrete", rng)
    return centred(mesh, 0.01)


def crates_army_old():
    def crate(name, scan_id, parts, damage=0.6):
        return part_of(name, scan_id, painted_out(WOOD_INDOORS), parts, damage=damage)

    low_crate = crate("CratesArmyWide", "wooden_military_crate",
                      ["wooden_military_crate", "wooden_military_crate_latch", "wooden_military_crate_lid"])
    long_crate = crate("CratesArmyNarrow", "wooden_crate_02", ["wooden_crate_02_crate"])
    long_lid = crate("CratesArmyNarrow", "wooden_crate_02", ["wooden_crate_02_lid"])
    small = crate("CratesArmySmall", "old_military_crate",
                  ["old_military_crate_a", "old_military_crate_latch_a", "old_military_crate_lid_a",
                   "old_military_crate_loop_a"])
    mesh = new_mesh()
    put(mesh, low_crate, -0.55, 0.05, turn=3.0)
    put(mesh, small, -0.48, 0.03, z=0.45, turn=-11.0)
    put(mesh, long_crate, 0.72, -0.08, turn=-17.0)
    put(mesh, long_lid, 0.68, -0.55, z=0.02, turn=12.0, tip=14.0)
    return decimated(centred(mesh, 0.012), 22000)


def bust_plaster():
    mesh = piece("BustPlaster", "marble_bust_01", PLASTER, damage=0.5, limit=7500)
    cut(mesh, (0.085, 0.0, 0.2), (1.0, -0.1, -0.55), "OldConcrete", ragged=0.008, seed="shoulder")
    mesh.bm.transform(at(rx=-4.0, ry=-7.0))
    return rested(centred(mesh), 0.006)


SCAN_MODELS = {
    "StatueHeadless": statue_headless, "LanternIronFallen": lantern_iron_fallen,
    "ChalkboardStanding": chalkboard_standing, "ProjectorFilm": projector_film,
    "ScienceKitDusty": science_kit_dusty, "MicroscopeOld": microscope_old,
    "ApothecaryDrawers": apothecary_drawers, "ExtinguisherRusted": extinguisher_rusted,
    "BarberChairTorn": barber_chair_torn, "CeilingFanFallen": ceiling_fan_fallen,
    "SpinningWheelOld": spinning_wheel_old, "StoolIronTall": stool_iron_tall, "StoolIronLow": stool_iron_low,
    "RadioTransceiverOld": radio_transceiver_old, "LampCagedFallen": lamp_caged_fallen,
    "LightTubesFallen": light_tubes_fallen, "KitchenToolsOld": kitchen_tools_old, "BottlesCellar": bottles_cellar,
    "DrillPressRusted": drill_press_rusted, "HandToolsRusted": hand_tools_rusted,
    "CementBagsHardened": cement_bags_hardened, "CratesArmyOld": crates_army_old, "BustPlaster": bust_plaster,
}
