"""Waterside package: what a century leaves of the harbour and the farms.

    blender --background --factory-startup --python Tools/Art/build_remains_waterside.py -- [--only A,B]
        [--preview <folder>] [--keep-sheets]"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from kit import aged_scan, remains
import remains_waterside_canal as canal
import remains_waterside_farm as farm
import remains_waterside_quay as quay
import remains_waterside_scans as scans
import remains_waterside_trolleys as trolleys
import remains_waterside_yard as yard

# The package's texture budget: none of these scans is big or near enough to earn a 2K sheet.
aged_scan.LARGE_SHEET = aged_scan.SMALL_SHEET

remains.run("Waterside", {
    "BargeBowSunken": canal.barge_bow_sunken,
    "QuayCraneHand": canal.quay_crane_hand,
    "BoatUpturned": canal.boat_upturned,
    "GreenhouseFrame": farm.greenhouse_frame,
    "HayRakeRusted": farm.hay_rake_rusted,
    "PloughRusted": farm.plough_rusted,
    "HarrowRusted": farm.harrow_rusted,
    "WheelbarrowRusted": farm.wheelbarrow_rusted,
    "MilkChurns": yard.milk_churns,
    "WaterTroughIron": yard.water_trough_iron,
    "HandPumpIron": yard.hand_pump_iron,
    "CartTyresIron": yard.cart_tyres_iron,
    "HayFeederIron": yard.hay_feeder_iron,
    "AnvilRusted": yard.anvil_rusted,
    "AnchorRusted": quay.anchor_rusted,
    "CapstanIron": quay.capstan_iron,
    "SluiceGear": quay.sluice_gear,
    "QuayStonesFallen": quay.quay_stones_fallen,
    "NetHeapOld": quay.net_heap_old,
    "OutboardRusted": quay.outboard_rusted,
    "ChainHeapRusted": quay.chain_heap_rusted,
    "ShoppingTrolleyTipped": trolleys.shopping_trolley_tipped,
    "ShoppingTrolleySunk": trolleys.shopping_trolley_sunk,
    "BuoyBeached": scans.buoy_beached,
    "BicycleSunk": scans.bicycle_sunk,
    "DriftHeap": scans.drift_heap,
    "PickaxeRusted": scans.pickaxe_rusted,
    "StumpBroad": scans.stump_broad,
    "RootsFlat": scans.roots_flat,
    "BarrelsCellar": scans.barrels_cellar,
})
