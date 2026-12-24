"""Finds, medicine, tools and weapons left lying for a century, and the small caches they make together.

    blender --background --factory-startup --python Tools/Art/build_remains_loot.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import math
import random
import sys
from functools import partial
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bmesh
import numpy as np
from mathutils import Matrix, Vector, noise

import remains_loot_built as built
from remains_base_parts import thinned
from remains_loot_gear import MODELS as GEAR
from remains_rooms_crates import crate_fruit, slatted_crate
from canal_kit import TEXTURE_ROOT
from kit import remains
from kit.aged_scan import (BARE_STEEL, CLOTH, GRIME, PAINTED_METAL, PLASTIC, RUBBER, RUST, RUSTED_METAL, STAIN, STILL_USED, UPRIGHT, WOOD,
                           rust, settle)
from kit.props import at, move_since, sheet
from kit.scan_sheets import inpaint, read, smooth_step
from remains_rooms_recipes import brick_paint, calmed
from remains_loot_painted import painter, slot_for, unwrap, zoned_mesh
from remains_loot_pieces import Find, centre_on_floor, curl, drop, merge, own_piece, shared_piece


# ---------------------------------------------------------------- ageing

def carried(sheet_, damage):
    """Looked after, then left: steel rubbed bare on the edges, a few rust spots, grime and dust. STILL_USED's rust
    reaches 2 cm from every edge, which takes a hand-sized thing whole."""
    sheet_.grey(0.15)
    sheet_.mottle(0.07, sheet_.seed, 0.12)
    worn = sheet_.near_edges(0.004) * smooth_step(sheet_.noise(0.03, sheet_.seed + 3), 0.45, 0.65)
    sheet_.paint(worn * (0.3 + 0.3 * damage), BARE_STEEL, smooth=0.4)
    spots = smooth_step(sheet_.noise(0.03, sheet_.seed + 11, 5), 0.71 - 0.13 * damage, 0.77 - 0.13 * damage)
    sheet_.paint(spots * 0.75, RUST, smooth=0.2)
    grime = smooth_step(sheet_.noise(0.05, sheet_.seed + 13, 5), 0.48, 0.72)
    sheet_.paint(grime * (0.2 + 0.3 * damage), GRIME, smooth=0.2)
    sheet_.paint(smooth_step(sheet_.noise(0.006, sheet_.seed + 17, 3), 0.66, 0.75) * 0.45, GRIME)
    settle(sheet_, grime=0.15, dust=0.22, damp=0.15, damp_height=0.02)


def washed_out(sheet_, damage):
    """A rescue orange that has lost some of its fire but still tells what the thing is."""
    sheet_.grey(0.12)
    sheet_.tone((0.86, 0.8, 0.7))
    stains = smooth_step(sheet_.noise(0.13, sheet_.seed, 5), 0.6 - 0.2 * damage, 0.66 - 0.2 * damage)
    sheet_.paint(stains * 0.6, STAIN)
    sheet_.smooth *= 0.4
    settle(sheet_, grime=0.6, dust=0.3, damp=0.65, damp_height=0.07)


def neglected(sheet_, damage):
    """A tool that stayed out: rust well established, still sound."""
    STILL_USED(sheet_, damage)
    rust(sheet_, 0.22 + 0.2 * damage, 0.5, sheet_.seed + 41)
    sheet_.metal *= 0.8
    settle(sheet_, grime=0.3, dust=0.25, damp=0.35, damp_height=0.04)


def grubby(sheet_, damage):
    """Small white, glass and paper things: yellowed, thumbed and speckled, no rust."""
    sheet_.tone((0.64, 0.58, 0.46))
    sheet_.mottle(0.025, sheet_.seed, 0.16)
    smears = smooth_step(sheet_.noise(0.022, sheet_.seed + 3, 5), 0.5, 0.68)
    sheet_.paint(smears * (0.3 + 0.6 * damage), GRIME, smooth=0.15)
    sheet_.paint(smooth_step(sheet_.noise(0.004, sheet_.seed + 7, 3), 0.66, 0.75) * 0.55, STAIN)
    settle(sheet_, grime=0.15, dust=0.25, damp=0.2, damp_height=0.02)


SOILED_GAUZE = (0.46, 0.40, 0.31)
OLD_BLOOD = (0.47, 0.27, 0.17)
STAIN_RADIUS = 0.011


def _on_the_roll(position):
    """Per point of the lying bandage roll: along the axis (0 middle, 1 rim) and out from it (1 on the outer turn)."""
    turn = math.radians(built.BANDAGE_TURN)
    along = position @ np.array((-math.sin(turn), math.cos(turn), 0.0), dtype=np.float32)
    across = position @ np.array((math.cos(turn), math.sin(turn), 0.0), dtype=np.float32)
    radius = position[:, 2].max() / 2
    rim = np.abs(along - (along.max() + along.min()) / 2) / ((along.max() - along.min()) / 2)
    out = np.hypot(across - across.min() - radius, position[:, 2] - radius) / radius
    return rim, out


def _blood_spot(sheet_):
    """One faint dried stain on top of the roll, off its middle, with a ragged edge."""
    top = sheet_.position[sheet_.position[:, 2] > sheet_.position[:, 2].max() - 0.002]
    centre = top.mean(axis=0) + np.array((0.004, 0.011, 0.0), dtype=np.float32)
    ragged = np.linalg.norm(sheet_.position - centre, axis=1) + (sheet_.noise(0.008, sheet_.seed + 19) - 0.5) * 0.016
    sheet_.paint((1.0 - smooth_step(ragged, STAIN_RADIUS * 0.7, STAIN_RADIUS)) * 0.45, OLD_BLOOD)


def dingy_gauze(sheet_, damage):
    """Old gauze that is still plainly white cloth: handled rims, a soiled outer turn, one rust-brown spot."""
    sheet_.mottle(0.02, sheet_.seed, 0.06)
    sheet_.mottle(0.0025, sheet_.seed + 5, 0.07)
    rim, out = _on_the_roll(sheet_.position)
    patches = smooth_step(sheet_.noise(0.018, sheet_.seed + 3, 5), 0.42, 0.66)
    sheet_.paint(smooth_step(rim, 0.78, 1.0) * (0.45 + 0.55 * patches) * (0.4 + damage), SOILED_GAUZE)
    sheet_.paint(smooth_step(out, 0.85, 1.0) * patches * damage * 1.2, SOILED_GAUZE)
    _blood_spot(sheet_)


def faded(recipe):
    """`recipe` over a bright modern grip or handle that has long lost its colour."""
    def age(sheet_, damage):
        sheet_.grey(0.55)
        sheet_.tone((0.82, 0.78, 0.7))
        recipe(sheet_, damage)
    return age


def _tin_fill(sheet_, box):
    """Bare spotted tin where a printed label was."""
    left, top, right, bottom = box
    height = sheet_.albedo.shape[0]
    region = sheet_.albedo[height - bottom:height - top, left:right]
    scan = read(TEXTURE_ROOT / "rusty_metal_04" / "rusty_metal_04_albedo.jpg")[..., :3]
    rows = np.arange(region.shape[0]) % scan.shape[0]
    columns = np.arange(region.shape[1]) % scan.shape[1]
    region[:] = scan[rows[:, None], columns] * 0.5 + np.array((0.25, 0.23, 0.2), dtype=np.float32)


def _rim_fill(sheet_, box):
    inpaint(sheet_.albedo, box)


def unlettered(recipe, boxes, fill=_rim_fill):
    """`recipe` after painting out lettering; boxes are (left, top, right, bottom) shares of the sheet."""
    def age(sheet_, damage):
        size = sheet_.albedo.shape[0]
        for box in boxes:
            fill(sheet_, tuple(int(share * size) for share in box))
        sheet_.colour = sheet_.albedo.reshape(-1, 3)[sheet_._texels]
        recipe(sheet_, damage)
    return age


def gas_mask():
    mesh = owned("GasMaskOld")
    low, high = (pick(vert.co.x for vert in mesh.bm.verts) for pick in (min, max))
    curl(mesh, low + 0.2, high - 0.2, 190.0)
    # It comes to rest on its eyepieces: turn it over so they look up.
    bmesh.ops.rotate(mesh.bm, verts=mesh.bm.verts, matrix=Matrix.Rotation(math.pi, 3, "X"))
    centre_on_floor(mesh)
    return mesh


def not_named(*fragments):
    return lambda name: not any(fragment in name for fragment in fragments)


# ---------------------------------------------------------------- single finds

FINDS = {
    # Weapons
    "RifleBoltAction": Find("bolt_action_rifle_7_62", carried, not_named("bullet"), turn=-8, damage=0.45,
                            budget=14000),
    "PistolService": Find("service_pistol", carried,
                          tuple(f"service_pistol_{part}_a" for part in ("pistol", "slide", "hammer", "trigger")),
                          turn=14, damage=0.35),
    "PistolMagazine": Find("service_pistol", carried, ("service_pistol_magazine_loaded",), turn=-25, damage=0.4,
                           budget=3000),
    "MacheteOld": Find("machete", carried, turn=9, damage=0.75),
    # Tools
    "AxeOld": Find("wooden_axe_03", carried, turn=-12, damage=0.6),
    "AxeLong": Find("wooden_axe_02", carried, turn=10, damage=0.7),
    "HatchetOld": Find("hatchet", carried, turn=-18, damage=0.65),
    "CrowbarOld": Find("crowbar_01", neglected, turn=12, damage=0.5),
    "SledgehammerOld": Find("sledgehammer_01", faded(neglected), turn=-9, damage=0.45),
    "HammerWooden": Find("wooden_hammer_01", carried, turn=20, damage=0.6),
    "HammerPein": Find("cross_pein_hammer", carried, turn=-15, damage=0.65),
    "SawOld": Find("handsaw_wood", neglected, turn=8, damage=0.35),
    "HacksawRusted": Find("rusted_hacksaw", neglected, turn=-10, damage=0.6),
    "BoltCuttersOld": Find("bolt_cutters_01", carried, turn=11, damage=0.75),
    "SpadeRusted": Find("rusted_spade_01", neglected, turn=-7, damage=0.55, budget=8000),
    "WrenchPipe": Find("pipe_wrench", neglected, turn=16, damage=0.4),
    "WrenchAdjustable": Find("adjustable_wrench", carried, turn=-22, damage=0.75),
    "DrillHand": Find("vintage_hand_drill", carried, turn=10, damage=0.6),
    "PliersOld": Find("pliers", faded(carried), turn=30, damage=0.75),
    "TyrePump": Find("tire_pump", unlettered(neglected, ((0.55, 0.49, 0.67, 0.97),)), turn=-14, damage=0.5),
    "BlowtorchBrass": Find("brass_blowtorch", carried, pose=UPRIGHT, turn=75, damage=0.7),
    "PlaneOld": Find("hand_plane_no4", carried, pose=UPRIGHT, turn=15, damage=0.65),
    # Fuel
    "JerrycanRusted": Find("metal_jerrycan", brick_paint, pose=UPRIGHT, turn=22, damage=0.4, budget=8000),
    "JerrycanGreen": Find("metal_jerrycan_green", calmed(PAINTED_METAL), turn=-24, damage=0.45, budget=8000),
    "JerrycanPlastic": Find("plastic_jerrycan",
                            unlettered(brick_paint, ((0.0, 0.18, 0.24, 0.28), (0.08, 0.51, 0.27, 0.62),
                                                 (0.42, 0.81, 0.57, 0.94))), pose=UPRIGHT, turn=35, damage=0.5),
    "GasBottle": Find("small_lpg_tank", unlettered(brick_paint, ((0.60, 0.17, 0.77, 0.34),)), pose=UPRIGHT,
                      damage=0.55, budget=8000),
    "PropaneTank": Find("propane_tank", unlettered(brick_paint, ((0.25, 0.46, 0.42, 0.62),)), turn=18, damage=0.6),
    "WateringCan": Find("watering_can_metal_01", PAINTED_METAL, pose=UPRIGHT, turn=72, damage=0.6, budget=8000),
    # Medicine and gear
    "MedicalCase": Find("medical_box", unlettered(calmed(PAINTED_METAL, 0.3), ((0.19, 0.60, 0.27, 0.87),)), pose=UPRIGHT,
                        turn=12, damage=0.2),
    "MedicalTape": Find("medical_tape", grubby, pose=UPRIGHT, damage=0.55, budget=1500),
    "GasMaskOld": Find("old_gas_mask", RUBBER, turn=15, damage=0.35, budget=8000),
    "BinocularsOld": Find("vintage_binocular", carried, pose=UPRIGHT, turn=28, damage=0.55, budget=8000),
    "LanternOld": Find("Lantern_01", carried, pose=UPRIGHT, turn=15, damage=0.75, budget=8000),
    "LanternWooden": Find("wooden_lantern_01", WOOD, pose=UPRIGHT, turn=-18, damage=0.35),
    "OilLampOld": Find("vintage_oil_lamp", carried, pose=UPRIGHT, damage=0.75),
    "ThermosOld": Find("modified_thermos", unlettered(carried, ((0.27, 0.68, 0.36, 0.86),)), turn=-30, damage=0.7),
    "LighterOld": Find("vintage_lighter", carried, turn=35, damage=0.55, budget=3000),
    "LifeJacketOld": Find("life_jacket", washed_out, turn=80, damage=0.45),
    # Food and ammunition
    "BottleGallon": Find("plastic_bottle_gallon", PLASTIC, turn=20, damage=0.45, budget=5000),
    "AmmoBox": Find("ammo_box", unlettered(carried, ((0.04, 0.47, 0.22, 0.92),)), pose=UPRIGHT, turn=65,
                    damage=0.7),
}

# Pieces that only appear inside a combined model: {name: Find}; the name is the sheet's.
PARTS = {
    "OilTinsTin": Find("oil_tin", PAINTED_METAL, pose=UPRIGHT, turn=25, damage=0.45, budget=3000),
    "OilTinsCan": Find("small_oil_can_01", unlettered(PAINTED_METAL, ((0.52, 0.13, 0.61, 0.25),)), pose=UPRIGHT,
                       turn=-20, damage=0.4, budget=6000),
    "OilTinsCleaner": Find("cleaner_tin_01",
                           unlettered(PAINTED_METAL, ((0.0, 0.0, 0.36, 0.41), (0.0, 0.66, 1.0, 1.0)), _tin_fill),
                           turn=-35, damage=0.5, budget=2000),
    "BucketsOldTall": Find("wooden_bucket_01", WOOD, ("wooden_bucket_01",), pose=UPRIGHT, turn=30, damage=0.45),
    "BucketsOldHandle": Find("wooden_bucket_01", neglected, ("wooden_bucket_01_handle",), pose=UPRIGHT, turn=30,
                             damage=0.6, budget=1000),
    "BucketsOldTub": Find("wooden_bucket_02", WOOD, turn=15, damage=0.55),
    "PlasticCratesWide": Find("plastic_crate_02", PLASTIC, pose=UPRIGHT, turn=6, damage=0.45, budget=5000),
    "PlasticCratesSmall": Find("plastic_crate_01",
                               unlettered(PLASTIC, ((0.59, 0.22, 0.71, 0.47), (0.63, 0.90, 0.80, 1.0))),
                               turn=-28, damage=0.6, budget=7000),
    "CandlesticksOldPlain": Find("brass_candleholders", carried, ("brass_candleholder_01",), pose=UPRIGHT,
                                 damage=0.7, budget=2500),
    "CandlesticksOldTriple": Find("brass_candleholders", carried, ("brass_candleholder_02",), pose=UPRIGHT, turn=14,
                                  damage=0.7, budget=5000),
    "CandlesticksOldWooden": Find("wooden_candlestick", WOOD, turn=-32, damage=0.3, budget=2000),
    "BootsOldStanding": Find("rubber_boots", RUBBER, ("rubber_boots_l_LOD0",), pose=UPRIGHT, turn=14, damage=0.4,
                             budget=3500),
    "BootsOldFallen": Find("rubber_boots", RUBBER, ("rubber_boots_r_LOD0",), turn=-35, damage=0.5, budget=3500),
    "FoodCansTin": Find("can_rusted", unlettered(RUSTED_METAL, ((0.03, 0.69, 0.93, 0.95),), _tin_fill),
                        pose=UPRIGHT, damage=0.15, budget=1500),
    "FoodCansFish": Find("russian_food_cans_01", unlettered(neglected, ((0.0, 0.565, 1.0, 1.0),), _tin_fill),
                         ("russian_food_cans_01_can_fish",), pose=UPRIGHT, damage=0.4, budget=700),
    "FoodCansMilk": Find("russian_food_cans_01", unlettered(neglected, ((0.0, 0.565, 1.0, 1.0),), _tin_fill),
                         ("russian_food_cans_01_can_cond",), pose=UPRIGHT, damage=0.4, budget=700),
}

FINDS_AND_PARTS = {**FINDS, **PARTS}


def borrowed(name):
    return shared_piece(name, FINDS_AND_PARTS[name])


def owned(name):
    return own_piece(name, FINDS_AND_PARTS[name])


# ---------------------------------------------------------------- built finds

def settle_only(sheet_, _damage):
    sheet_.grey(0.65)
    settle(sheet_, grime=0.45, dust=0.2, damp=0.4, damp_height=0.03)


# name: (builder(slot), zone finishes, recipe, damage)
BUILT = {
    "KnifeOld": (built.knife, built.KNIFE_FINISHES, carried, 0.12),
    "BandageRoll": (built.bandage, built.BANDAGE_FINISHES, dingy_gauze, 0.3),
    "PillBottles": (built.pill_bottles, built.PILL_FINISHES, grubby, 0.25),
    "BottleThrowing": (built.throwing_bottle, built.THROWING_FINISHES, grubby, 0.5),
    "CartridgesLoose": (built.cartridges, built.AMMO_FINISHES, carried, 0.2),
    "ShellCases": (built.shell_cases, built.AMMO_FINISHES, carried, 0.6),
    "PebblePile": (built.pebbles, built.PEBBLE_FINISHES, settle_only, 0.3),
}
# Built pieces that only appear inside a combined model: slot name: (model, builder, finishes, recipe, damage).
BUILT_PARTS = {
    "FoodCansOpen": ("FoodCans", built.open_can, built.CAN_FINISHES, neglected, 0.6),
    "CampLeftoversBlanket": ("CampLeftovers", built.blanket_roll, built.BLANKET_FINISHES, CLOTH, 0.25),
}


def made(name):
    """A built find's mesh, unwrapped: the same every time, so groups share its sheet."""
    builder = BUILT[name][0] if name in BUILT else BUILT_PARTS[name][1]
    mesh = builder(slot_for(name))
    unwrap(mesh)
    return mesh


# ---------------------------------------------------------------- combined finds

def oil_tins():
    mesh = zoned_mesh()
    drop(mesh, owned("OilTinsTin"), at(-0.13, 0.04))
    drop(mesh, owned("OilTinsCan"), at(0.09, 0.06))
    drop(mesh, owned("OilTinsCleaner"), at(0.0, -0.11))
    return mesh


def buckets():
    mesh = zoned_mesh()
    drop(mesh, owned("BucketsOldTall"), at(-0.34, -0.05))
    handle = owned("BucketsOldHandle")
    hinge = Vector((0.0, 0.0, 0.015))
    fallen = Matrix.Rotation(math.radians(30), 4, "Z") @ Matrix.Translation((0.0, 0.0, 0.31)) \
        @ Matrix.Rotation(math.radians(103), 4, "X") @ Matrix.Translation(-hinge) \
        @ Matrix.Rotation(math.radians(-30), 4, "Z")
    merge(mesh, handle, at(-0.34, -0.05) @ fallen)
    drop(mesh, owned("BucketsOldTub"), at(0.27, 0.07))
    return mesh


def crates():
    mesh = zoned_mesh()
    wide = owned("PlasticCratesWide")
    drop(mesh, wide, at(-0.14, 0.0))
    drop(mesh, wide, at(-0.11, 0.015, rz=11))
    drop(mesh, owned("PlasticCratesSmall"), at(0.5, -0.08))
    return mesh


def candlesticks():
    mesh = zoned_mesh()
    drop(mesh, owned("CandlesticksOldPlain"), at(-0.2, 0.03))
    drop(mesh, owned("CandlesticksOldTriple"), at(0.04, 0.06))
    drop(mesh, owned("CandlesticksOldWooden"), at(0.02, -0.14))
    return mesh


def boots():
    mesh = zoned_mesh()
    drop(mesh, owned("BootsOldStanding"), at(-0.09, 0.04))
    drop(mesh, owned("BootsOldFallen"), at(0.14, -0.06))
    return mesh


def food_cans():
    mesh = zoned_mesh()
    tin, fish, milk = owned("FoodCansTin"), owned("FoodCansFish"), owned("FoodCansMilk")
    opened = made("FoodCansOpen")
    drop(mesh, tin, at(-0.15, 0.08, rz=30))
    drop(mesh, tin, at(-0.015, 0.11, rz=160))
    drop(mesh, tin, at(-0.085, 0.085, 0.2, rz=250))
    drop(mesh, tin, at(0.14, -0.02, 0.07, ry=90, rz=35))
    drop(mesh, opened, at(0.11, 0.11, rz=200))
    drop(mesh, opened, at(-0.09, -0.08, 0.05, ry=96, rz=-25))
    drop(mesh, fish, at(0.03, -0.09, rz=20))
    drop(mesh, fish, at(0.035, -0.085, rz=65))
    drop(mesh, milk, at(-0.19, -0.04))
    drop(mesh, milk, at(0.04, 0.02, rz=90))
    return mesh


# ---------------------------------------------------------------- caches

CACHE_TRIANGLES = 20000


def budgeted(build):
    """A group of finds, thinned to what a cache may cost."""
    return lambda: thinned(build(), CACHE_TRIANGLES)


def supply_crate(mesh):
    """An open slatted crate, its lid leaning against the back."""
    rng = random.Random("supply crate")
    slatted_crate(mesh, (0.66, 0.44, 0.36), at(0.02, 0.14, 0.0, rz=4), rng, lid=False)
    slatted_crate(mesh, (0.68, 0.46, 0.03), at(-0.02, 0.45, 0.22, rx=78, rz=6), rng, rows=1, lid=True)

def ground_cloth(mesh, size, material, seed):
    """A rumpled sheet of sacking or canvas, its rim ragged, to lay things on."""
    width, depth = size

    def point(u, v):
        x, y = (u - 0.5) * width, (v - 0.5) * depth
        x += noise.noise(Vector((v * 2.3, seed, 0.0))) * 0.05
        y += noise.noise(Vector((u * 2.3, seed, 4.0))) * 0.05
        ripple = noise.noise(Vector((x * 7.0, y * 7.0, seed))) * 0.014
        ridge = max(0.0, noise.noise(Vector((x * 3.0 + y * 6.0, seed, 2.0)))) * 0.028
        return Vector((x, y, 0.012 + ripple * 0.7 + ridge))

    def keep(u, v):
        rim = min(u, 1.0 - u, v, 1.0 - v)
        return rim > 0.035 * (1.0 + 1.6 * noise.noise(Vector((u * 9.0, v * 9.0, seed))))

    sheet(mesh, (40, 30), point, keep, 0.005, material, size)


def tool_heap():
    mesh = zoned_mesh()
    ground_cloth(mesh, (1.12, 0.82), "Burlap", 5)
    drop(mesh, borrowed("SawOld"), at(0.02, 0.2, rz=9))
    drop(mesh, borrowed("SledgehammerOld"), at(-0.03, -0.02, rz=-4))
    drop(mesh, borrowed("AxeOld"), at(-0.12, -0.19, rz=22))
    drop(mesh, borrowed("CrowbarOld"), at(0.19, -0.14, rz=-38))
    drop(mesh, borrowed("WrenchPipe"), at(-0.3, 0.13, rz=72))
    drop(mesh, borrowed("HatchetOld"), at(0.3, 0.07, rz=115))
    drop(mesh, borrowed("HammerPein"), at(-0.36, -0.2, rz=-55))
    drop(mesh, borrowed("PliersOld"), at(0.38, -0.22, rz=35))
    drop(mesh, borrowed("DrillHand"), at(0.12, 0.06, rz=-160))
    return mesh


CASE_HINGE = (0.0, 0.168, 0.066)
LID_HEIGHT = 0.06


def open_case(mesh, place):
    """The medical case with its lid thrown back."""
    case = Find("medical_box", FINDS["MedicalCase"].recipe, not_named("lid"), UPRIGHT, damage=0.2)
    lid = Find("medical_box", FINDS["MedicalCase"].recipe, ("medical_box_lid",), UPRIGHT, damage=0.2)
    merge(mesh, shared_piece("MedicalCase", case), place)
    hinge = Vector(CASE_HINGE)
    swing = Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(-108), 4, "X") @ Matrix.Translation(-hinge)
    merge(mesh, shared_piece("MedicalCase", lid), place @ swing @ Matrix.Translation((0.0, 0.0, LID_HEIGHT)))


def medicine_spill():
    mesh = zoned_mesh()
    open_case(mesh, at(-0.08, 0.06, rz=12))
    roll, bottles, tape = made("BandageRoll"), made("PillBottles"), borrowed("MedicalTape")
    drop(mesh, roll, at(-0.19, 0.05, 0.02, rz=75))
    drop(mesh, roll, at(-0.13, 0.08, 0.02, rz=110))
    drop(mesh, tape, at(-0.01, 0.02, 0.02))
    drop(mesh, bottles, at(0.06, 0.07, 0.02, rz=30))
    drop(mesh, roll, at(0.11, -0.23, rz=-15))
    drop(mesh, roll, at(-0.36, -0.12, rz=160))
    drop(mesh, bottles, at(0.3, -0.07, rz=-70))
    drop(mesh, tape, at(-0.16, -0.22, rz=40))
    drop(mesh, tape, at(0.3, 0.17))
    return mesh


def supply_cache():
    mesh = zoned_mesh()
    supply_crate(mesh)
    drop(mesh, borrowed("LanternWooden"), at(-0.4, 0.1, rz=-20))
    tin, fish = borrowed("FoodCansTin"), borrowed("FoodCansFish")
    for x, y in ((0.02, 0.06), (0.15, 0.14), (0.17, 0.02)):
        drop(mesh, tin, at(x, y, rz=x * 900))
    drop(mesh, fish, at(0.32, 0.07, rz=30))
    drop(mesh, borrowed("AmmoBox"), at(0.43, 0.11, rz=-50))
    drop(mesh, borrowed("JerrycanRusted"), at(-0.45, -0.3, rz=25))
    drop(mesh, borrowed("JerrycanGreen"), at(0.22, -0.4, rz=-6))
    drop(mesh, tin, at(-0.16, -0.3, 0.07, ry=90, rz=70))
    drop(mesh, made("FoodCansOpen"), at(-0.04, -0.37))
    return mesh


def camp_leftovers():
    mesh = zoned_mesh()
    drop(mesh, made("CampLeftoversBlanket"), at(-0.14, 0.19, rz=-12))
    drop(mesh, borrowed("LanternOld"), at(0.3, 0.17))
    drop(mesh, borrowed("ThermosOld"), at(0.02, -0.12, rz=25))
    tin, fish, opened = borrowed("FoodCansTin"), borrowed("FoodCansFish"), made("FoodCansOpen")
    drop(mesh, opened, at(0.26, -0.1))
    drop(mesh, opened, at(0.38, -0.22, 0.05, ry=94, rz=140))
    drop(mesh, tin, at(0.2, -0.25))
    drop(mesh, tin, at(-0.27, -0.2, 0.07, ry=90, rz=-35))
    drop(mesh, fish, at(0.33, -0.01, rz=50))
    drop(mesh, borrowed("BottleGallon"), at(-0.36, -0.05, rz=50))
    drop(mesh, borrowed("LighterOld"), at(0.11, -0.28))
    return mesh


def weapon_cache():
    mesh = zoned_mesh()
    ground_cloth(mesh, (1.38, 0.74), "RottenCanvas", 11)
    drop(mesh, borrowed("RifleBoltAction"), at(-0.02, 0.1, rz=3))
    drop(mesh, borrowed("AmmoBox"), at(0.38, -0.13, rz=20))
    drop(mesh, made("CartridgesLoose"), at(0.08, -0.17, rz=15))
    drop(mesh, borrowed("PistolService"), at(-0.21, -0.14, rz=-20))
    drop(mesh, borrowed("PistolMagazine"), at(-0.07, -0.22, rz=30))
    drop(mesh, made("KnifeOld"), at(-0.4, -0.12, rz=55))
    drop(mesh, borrowed("BinocularsOld"), at(0.56, 0.08, rz=-30))
    return mesh


COMBINED = {
    "OilTins": oil_tins, "BucketsOld": buckets, "PlasticCrates": crates, "CandlesticksOld": candlesticks,
    "BootsOld": boots, "FoodCans": food_cans,
}
CACHES = {
    "ToolHeap": tool_heap, "MedicineSpill": medicine_spill, "SupplyCache": supply_cache,
    "CampLeftovers": camp_leftovers, "WeaponCache": weapon_cache,
}


def models():
    caches = {name: budgeted(build) for name, build in CACHES.items()}
    gear = {"CrateFruit": crate_fruit, **GEAR}
    singles = {name: partial(owned, name) for name in FINDS}
    built_finds = {name: partial(made, name) for name in BUILT}
    return {**singles, "GasMaskOld": gas_mask, **built_finds, **COMBINED, **caches, **gear}


def sheets():
    painted = {f"Scan{name}": (name, painter(f"Scan{name}", finishes, recipe, damage))
               for name, (_, finishes, recipe, damage) in BUILT.items()}
    for name, (model, _, finishes, recipe, damage) in BUILT_PARTS.items():
        painted[f"Scan{name}"] = (model, painter(f"Scan{name}", finishes, recipe, damage))
    return painted


remains.run("Loot", models(), sheets())
