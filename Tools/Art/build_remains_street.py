"""Street remains: lamps and poles, drums, barriers, tyres, gates, fences, street furniture, litter.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_remains_street.py -- [--preview <folder>]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import remains_street_car as car
import remains_street_fences as fences
import remains_street_objects as objects
import remains_street_poles as poles
import remains_street_things as things
from kit import remains
from kit.aged_scan import PAINTED_METAL, Pose
from kit.bent_sheet import bent_sheet
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh
from remains_rooms_recipes import calmed
from kit.swept_tube import bent_tube

LEANING = Pose(tip=4.0, roll=3.0, sunk=0.04)
RAIL_RADIUS = 0.028
RAIL_POSTS = (-0.85, 0.05, 0.85)


def build_corrugated_sheet():
    mesh = new_mesh()
    bent_sheet(mesh, (1.0, 2.0), "CorrugatedIron", "fallen", matrix=at(rz=78))
    foot_bank(mesh, (0.7, 0.35), "fallen", reach=0.14, height=0.04, centre=(-0.75, -0.3))
    return mesh


def build_bent_pipe_rail():
    """A kerb rail run into: one span still level, the other folded down to the ground."""
    mesh = new_mesh()
    left, middle, right = RAIL_POSTS
    bent_tube(mesh, [(left, 0, -0.1), (left, 0, 0.92), (middle, 0.04, 0.9), (0.45, 0.2, 0.62), (right, 0.32, 0.12)],
              RAIL_RADIUS, "RustedPaintYellow")
    bent_tube(mesh, [(middle, 0, -0.1), (middle, 0.01, 0.5), (middle + 0.02, 0.05, 0.9)], RAIL_RADIUS, "RustedMetal")
    bent_tube(mesh, [(right, 0, -0.1), (right, 0.02, 0.2), (right + 0.03, 0.34, 0.1)], RAIL_RADIUS, "RustedMetal")
    bent_tube(mesh, [(left, 0, 0.48), (middle, 0.01, 0.45), (0.5, 0.1, 0.3), (0.72, 0.05, 0.04)],
              RAIL_RADIUS * 0.7, "RustedPaintYellow")
    for index, x in enumerate(RAIL_POSTS):
        foot_bank(mesh, (0.06, 0.06), f"post {index}", reach=0.12, centre=(x, 0.0))
    return mesh


remains.run("Street", {
    "CarUnderTarp": car.car_under_tarp,
    "StreetLampLeaning": poles.leaning_lamp,
    "StreetLampFallen": poles.fallen_lamp,
    "StreetLampShort": poles.short_lamp,
    "DrumRusted": objects.rusted_drum,
    "DrumsTumbled": objects.tumbled_drums,
    "DrumStove": objects.drum_stove,
    "UtilityBoxRusted": ("utility_box_01", calmed(PAINTED_METAL), LEANING, None, 0.7, None, 0.18),
    "UtilityBoxWide": ("utility_box_02", calmed(PAINTED_METAL), Pose(tip=-3.0, roll=-4.0, sunk=0.05), None, 0.75, None, 0.18),
    "PowerBox": objects.power_box,
    "RoadBarrierMossy": objects.mossy_barrier,
    "RoadBarrierSpalled": objects.spalled_barrier,
    "RoadBarrierToppled": objects.toppled_barrier,
    "TyrePile": objects.tyre_pile,
    "TyreHalfBuried": objects.buried_tyre,
    "WheelRims": objects.wheel_rims,
    "DustbinRusted": objects.rusted_dustbin,
    "DustbinCrushed": objects.crushed_dustbin,
    "HydrantRusted": objects.rusted_hydrant,
    "GateHanging": fences.hanging_gate,
    "GateFallen": fences.fallen_gate,
    "ChainLinkSagging": fences.sagging_fence,
    "ChainLinkFlattened": fences.flattened_fence,
    "PowerPoleFallen": poles.fallen_pole,
    "PowerPoleStump": poles.pole_stump,
    "BenchIronOnly": things.iron_bench,
    "BenchTipped": things.tipped_bench,
    "HandTruckRusted": things.hand_truck,
    "StorageCartRusted": things.storage_cart,
    "ToolCartRusted": things.tool_cart,
    "ManholeCover": things.manhole,
    "GutterFallen": things.fallen_gutter,
    "RollerShutterFallen": things.fallen_shutter,
    "TrashHeap": things.trash_heap,
    "CorrugatedSheetFallen": build_corrugated_sheet,
    "BentPipeRail": build_bent_pipe_rail,
}, sheets=car.sheets())
