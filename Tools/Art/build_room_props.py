"""The start house's large room props (docs/start-house-model-contract.md, "Props"): television, armchair, box stove,
kitchen counter, cooker, fridge, table set, fallen chair, beds, bedside table, radiator, loose boards and toolbox.

One FBX per prop in Assets/_Project/Art/Models/RoomProps, pivot at the floor centre, front towards -Y, back towards +Y,
and the scans' aged sheets in Assets/_Project/Art/Textures/Scan*. Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_room_props.py -- [--preview <folder>] [--keep-sheets]
--keep-sheets leaves the scans' sheets as they are, for quicker rounds on the geometry.
"""
import sys
import time
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))

import room_props_built as built
import room_props_preview
import room_props_scans as scans
from canal_kit import BLEND_ROOT, MODEL_ROOT, make_materials
from kit.build import save_blend
from kit.furniture import export_model, report
from kit.props import to_model
from room_prop_sheets import SHEETS

FOLDER = MODEL_ROOT / "RoomProps"
PROPS = {
    "Television": scans.build_television,
    "Armchair": built.build_armchair,
    "Stove": built.build_stove,
    "KitchenCounter": built.build_kitchen_counter,
    "Cooker": scans.build_cooker,
    "Fridge": built.build_fridge,
    "TableSet": scans.build_table_set,
    "ChairFallen": scans.build_fallen_chair,
    "BedSingle": scans.build_single_bed,
    "BedDouble": scans.build_double_bed,
    "BedsideTable": scans.build_bedside_table,
    "Radiator": built.build_radiator,
    "LoosePlanks": built.build_loose_planks,
    "Toolbox": scans.build_toolbox,
}


def print_extents(obj):
    low = [min(v.co[a] for v in obj.data.vertices) for a in range(3)]
    high = [max(v.co[a] for v in obj.data.vertices) for a in range(3)]
    size = " x ".join(f"{h - l:.3f}" for l, h in zip(low, high))
    span = ", ".join(f"{axis} {l:.3f}..{h:.3f}" for axis, l, h in zip("xyz", low, high))
    print(f"SIZE {obj.name}: {size} m ({span})")


def main():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    models = {name: to_model(build(), name) for name, build in PROPS.items()}
    if "--keep-sheets" not in arguments:
        for slot, (model, age) in SHEETS.items():
            started = time.time()
            age(models[model])
            print(f"SHEET {slot}: {time.time() - started:.0f} s", flush=True)
    for name, obj in models.items():
        report(obj)
        print_extents(obj)
        export_model(obj, FOLDER / f"{name}.fbx")
    save_blend(BLEND_ROOT / "RoomProps.blend")
    if "--preview" in arguments:
        room_props_preview.render_all(arguments[arguments.index("--preview") + 1], models)


main()
