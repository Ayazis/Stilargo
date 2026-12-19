"""The start house's doors (docs/door-art-plan.md): a 1.5 m double door for inside walls and a plank door for outside
walls, each with a damaged leaf per hinge, a broken state and (outside) barricade boards. One FBX per kind. Run
headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_doors.py -- [--preview <folder>]
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))

from canal_kit import BLEND_ROOT, MODEL_ROOT, make_materials
from kit import furniture
from kit.doors import STYLES, build_door, shown_triangles

FOLDER = MODEL_ROOT / "Doors"
SEED = 11


def build_and_export(style):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0  # no .blend1 backups beside the generated files
    make_materials()
    door = build_door(style, SEED)
    furniture.report(door.root)
    print(f"BUSIEST STATE {style.name}: {shown_triangles(door)} tris shown at once")
    furniture.export_model(door.root, FOLDER / f"{style.name}.fbx")
    BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((BLEND_ROOT / f"{style.name}.blend").resolve()))


def run():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for style in STYLES:
        build_and_export(style)
    if "--preview" in args:
        from door_preview import render_previews
        render_previews(args[args.index("--preview") + 1], lambda style: build_door(style, SEED))


run()
