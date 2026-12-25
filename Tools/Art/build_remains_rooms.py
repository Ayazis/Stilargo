"""What is left inside the houses, the pharmacy and the school after a century: the rooms package of the remains.

    blender --background --factory-startup --python Tools/Art/build_remains_rooms.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import remains_rooms_apparatus as apparatus
import remains_rooms_bathtub as bathtub
import remains_rooms_chandelier as chandelier
import remains_rooms_crates as crates
import remains_rooms_soft as soft
import remains_rooms_furniture as furniture
import remains_rooms_goods as goods
import remains_rooms_sanitary as sanitary
from kit import remains
from remains_rooms_parts import paint_bottle_sheet

MODELS = {
    "SofaRotten": furniture.sofa_rotten,
    "SofaTorn": furniture.sofa_torn,
    "SofaLong": furniture.sofa_long,
    "SofaWooden": furniture.sofa_wooden,
    "ArmchairRotten": furniture.armchair_rotten,
    "ChairGreenTipped": furniture.chair_green_tipped,
    "RockingChairOld": furniture.rocking_chair,
    "DayBedOld": furniture.day_bed,
    "CabinetPeeled": furniture.cabinet_peeled,
    "CabinetTall": furniture.cabinet_tall,
    "CabinetGlassGone": furniture.cabinet_glass_gone,
    "BookshelfWorn": furniture.bookshelf_worn,
    "BookshelfCollapsed": furniture.bookshelf_collapsed,
    "ShelvesPeeled": furniture.shelves_peeled,
    "RackRusted": furniture.rack_rusted,
    "RackToppled": furniture.rack_toppled,
    "TableRound": furniture.table_round,
    "TableLow": furniture.table_low,
    "TableSide": furniture.table_side,
    "TableOverturned": furniture.table_overturned,
    "StoolPeeled": furniture.stool_peeled,
    "StoolTipped": furniture.stool_tipped,
    "BenchIndoor": furniture.bench_indoor,
    "OfficeDeskRusted": furniture.office_desk,
    "SchoolDeskSet": furniture.school_desk_set,
    "SchoolChairTipped": furniture.school_chair_tipped,
    "ToolChestRusted": furniture.tool_chest,
    "WheelchairRusted": furniture.wheelchair,
    "CrutchesLeft": furniture.crutches,
    "CashRegisterOld": furniture.cash_register,
    "ClockGrandfather": goods.clock_grandfather,
    "ClockMantel": goods.clock_mantel,
    "ClockAlarm": goods.clock_alarm,
    "ClockWallFallen": goods.clock_wall_fallen,
    "TelephoneWall": goods.telephone_wall,
    "RadioOld": goods.radio_old,
    "MicrowaveOld": goods.microwave_old,
    "KettleOld": goods.kettle_old,
    "ChandelierFallen": chandelier.chandelier_fallen,
    "LampHangingFallen": goods.lamp_hanging_fallen,
    "LampDesk": goods.lamp_desk,
    "MirrorBroken": goods.mirror_broken,
    "PictureFramesFallen": goods.picture_frames_fallen,
    "PotsEnamel": goods.pots_enamel,
    "JugsOld": goods.jugs_old,
    "VaseCracked": goods.vase_cracked,
    "CrockeryDusty": goods.crockery_dusty,
    "CrockeryBroken": goods.crockery_broken,
    "BottlesStanding": goods.bottles_standing,
    "BottlesFallen": goods.bottles_fallen,
    "BasketsOld": goods.baskets_old,
    "BooksHeap": goods.books_heap,
    "SuitcaseOpen": goods.suitcase_open,
    "BoxesSoggy": crates.boxes_soggy,
    "BroomDustpan": goods.broom_dustpan,
    "WashbasinCracked": sanitary.washbasin,
    "ToiletCracked": sanitary.toilet,
    **apparatus.MODELS,
    **soft.MODELS,
    "BathtubRusted": bathtub.bathtub_rusted,
}
# Sheets this package paints itself: model, slot and painter. BottlesFallen shares the standing bottles' sheet.
OWN_SHEETS = (("BottlesStanding", "ScanBottlesStanding", paint_bottle_sheet),
              ("WashbasinCracked", "ScanWashbasinCracked", sanitary.paint_glaze_sheet),
              ("ToiletCracked", "ScanToiletCracked", sanitary.paint_glaze_sheet))


def _painter(slot, paint):
    return lambda obj: paint(obj, slot)


remains.run("Rooms", MODELS,
            sheets={slot: (model, _painter(slot, paint)) for model, slot, paint in OWN_SHEETS})
