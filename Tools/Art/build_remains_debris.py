"""Builds the debris package of the post-apocalyptic remains: what fell off the houses, the church and the square in a
century. Tile and brick heaps, broken walls, fallen timbers and joinery, iron work, stone figures and graves.

Exported to Assets/_Project/Art/Models/Remains/Debris/<Name>.fbx, pivot at the floor centre, front towards -Y, metres.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_remains_debris.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import remains_debris_figures as figures  # noqa: E402
import remains_debris_heaps as heaps  # noqa: E402
import remains_debris_iron as iron  # noqa: E402
import remains_debris_timber as timbers  # noqa: E402
import remains_debris_turned as turned  # noqa: E402
import remains_debris_walls as walls  # noqa: E402
from remains_debris_slots import with_merged_slots  # noqa: E402
from kit import remains, stone_ruin as ruin  # noqa: E402

LARGE, SMALL = 8, 5  # material slots a model may keep

MODELS = {
    "TileHeapA": (heaps.tile_heap_a, SMALL),
    "TileHeapB": (heaps.tile_heap_b, LARGE),
    "TilesScattered": (heaps.tiles_scattered, SMALL),
    "BrickHeapA": (heaps.brick_heap_a, SMALL),
    "BrickHeapB": (heaps.brick_heap_b, LARGE),
    "BricksScattered": (heaps.bricks_scattered, SMALL),
    "PlasterSheets": (heaps.plaster_sheets, SMALL),
    "RubbleStrip": (heaps.rubble_strip, LARGE),
    "WallCornerRuin": (walls.wall_corner_ruin, LARGE),
    "WallStubLong": (walls.wall_stub_long, LARGE),
    "WallStubDoor": (walls.wall_stub_door, LARGE),
    "ArchBroken": (walls.arch_broken, LARGE),
    "PillarStump": (walls.pillar_stump, SMALL),
    "RoofFrameFallen": (timbers.roof_frame_fallen, LARGE),
    "BeamsHeap": (timbers.beams_heap, LARGE),
    "FloorCollapsed": (timbers.floor_collapsed, LARGE),
    "ShuttersFallen": (timbers.shutters_fallen, SMALL),
    "DoorFallen": (timbers.door_fallen, SMALL),
    "WindowFrameFallen": (timbers.window_frame_fallen, SMALL),
    "BalconyFallen": (iron.balcony_fallen, LARGE),
    "AwningFrameFallen": (iron.awning_frame_fallen, SMALL),
    "GutterPipeHeap": (iron.gutter_pipe_heap, SMALL),
    "CrossIronBent": (iron.cross_iron_bent, SMALL),
    "StatueFallen": (figures.statue_fallen, LARGE),
    "GravestonesA": (figures.gravestones_a, SMALL),
    "GravestonesB": (figures.gravestones_b, SMALL),
    "BellFallen": (turned.bell_fallen, SMALL),
    "ChimneyPotsBroken": (turned.chimney_pots_broken, SMALL),
    "FountainBowlBroken": (turned.fountain_bowl_broken, SMALL),
}

ruin.BLADES = ("Reed", "Reed", "Straw")  # fewer slots per model than the kit's tufts draw from
ruin.RUIN = "Stone"  # RuinStone is only registered for the kit's own ground pieces

with_merged_slots({name: limit for name, (_, limit) in MODELS.items()})
remains.run("Debris", {name: build for name, (build, _) in MODELS.items()}, sheets=turned.BELL_SHEET)
