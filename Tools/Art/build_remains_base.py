"""Remains package "Base": what survivors put together, and the metal street furniture no scan exists of.

    blender --background --factory-startup --python Tools/Art/build_remains_base.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]

The geometry lives in the remains_base_*.py modules beside this script; this is the list of models."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import remains_base_barriers as barriers
import remains_base_camp as camp
import remains_base_relics as relics
import remains_base_sacks as sacks
import remains_base_shelter as shelter
import remains_base_street as street
import remains_rooms_crates as crates
from kit import remains

MODELS = {
    "SandbagWall": sacks.sandbag_wall,
    "SandbagCorner": sacks.sandbag_corner,
    "SandbagLow": sacks.sandbag_low,
    "BarricadeScrap": barriers.barricade_scrap,
    "BarricadeBoards": barriers.barricade_boards,
    "WindowPlateScrap": barriers.window_plate_scrap,
    "WindowPlateBoards": barriers.window_plate_boards,
    "BarbedWireCoil": barriers.barbed_wire_coil,
    "TankTrap": barriers.tank_trap,
    "SpikeBarrier": barriers.spike_barrier,
    "CampfireRing": camp.campfire_ring,
    "DrumFire": camp.drum_fire,
    "LeanTo": camp.lean_to,
    "TarpShelter": shelter.tarp_shelter,
    "CratePile": crates.crate_pile,
    "CompressorDead": camp.compressor_dead,
    "GeneratorWorn": camp.generator_worn,
    "WeldingCart": camp.welding_cart,
    "SearchlightWorn": camp.searchlight_worn,
    "LadderLeaning": camp.ladder_leaning,
    "WorkbenchScrap": camp.workbench_scrap,
    "RoadSignBent": street.road_sign_bent,
    "RoadSignRound": street.road_sign_round,
    "RoadSignFallen": street.road_sign_fallen,
    "ShopSignHanging": street.shop_sign_hanging,
    "ShopSignFallen": street.shop_sign_fallen,
    "PhoneKioskFrame": street.phone_kiosk_frame,
    "PostBoxRusted": street.post_box_rusted,
    "MarketStallFrame": street.market_stall_frame,
    "TerraceChairsRusted": street.terrace_chairs_rusted,
    "ConcretePoleLeaning": relics.concrete_pole_leaning,
    "BicycleRusted": relics.bicycle_rusted,
}

remains.run("Base", MODELS, sheets=sacks.sheets())
