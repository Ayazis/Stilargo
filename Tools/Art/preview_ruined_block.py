"""Renders the south quay block with every ruin on its plot, to judge variety: run after the shapes (or the models)
are built.

    blender --background --factory-startup --python Tools/Art/preview_ruined_block.py -- <folder of .blend> <out>
"""
import math
import sys
from pathlib import Path

import bpy

sys.path.append(str(Path(__file__).resolve().parent))
from kit.build import render_view, setup_render_scene  # noqa: E402
from kit.mirrored_twin import mirrored_twin  # noqa: E402
from kit.ruin_preview import add_ground, orbit, whiten_unsaved_images  # noqa: E402
from ruined_street_designs import PIECES  # noqa: E402

# Building number: model, plot's minimum corner (east, north), size (east, north), the side its front faces.
PLOTS = {
    20: ("CornerHouseRuinA", (118, 48), (8, 8), "S"), 21: ("RowRuinMidA", (126, 48), (8, 8), "S"),
    22: ("CornerHouseRuinD", (134, 48), (8, 8), "S"), 23: ("CornerHouseRuinB", (118, 84), (8, 8), "N"),
    24: ("RowRuinLowA", (126, 84), (8, 8), "N"), 25: ("CornerHouseRuinC", (134, 84), (8, 8), "N"),
    26: ("RowRuinWideLowA", (118, 56), (8, 10), "W"), 27: ("RowRuinWideA", (118, 66), (8, 10), "W"),
    28: ("RowRuinMidB", (118, 76), (8, 8), "W"), 29: ("RowRuinLowB", (134, 56), (8, 8), "E"),
    30: ("RowRuinNarrowA", (134, 64), (8, 6), "E"), 31: ("RowRuinNarrowB", (134, 70), (8, 6), "E"),
    32: ("RowRuinLowA", (134, 76), (8, 8), "E")}
# Turning a model whose front faces -Y (south) to face each way, degrees about Z.
TURN = {"S": 0.0, "N": 180.0, "W": -90.0, "E": 90.0}
CENTRE = (130.0, 70.0)


def load(folder, model):
    """The model's object from its .blend, its mirror image made here if only its pair was built."""
    path = folder / f"{model}.blend"
    source = model
    if not path.exists():
        source = next(name for name, (_, _, twin) in PIECES.items() if twin == model)
        path = folder / f"{source}.blend"
    with bpy.data.libraries.load(str(path.resolve())) as (found, wanted):
        wanted.objects = [name for name in found.objects if name == source]
    obj = wanted.objects[0]
    bpy.context.collection.objects.link(obj)
    if source == model:
        return obj
    twin = mirrored_twin(obj, model)
    bpy.data.objects.remove(obj)
    return twin


def place(folder):
    for number, (model, (east, north), (size_east, size_north), front) in PLOTS.items():
        obj = load(folder, model)
        obj.location = (east + size_east / 2 - CENTRE[0], north + size_north / 2 - CENTRE[1], 0.0)
        obj.rotation_euler = (0.0, 0.0, math.radians(TURN[front]))


def main():
    folder, out = (Path(value) for value in sys.argv[sys.argv.index("--") + 1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    place(folder)
    whiten_unsaved_images()
    setup_render_scene()
    add_ground()
    target = (0.0, -2.0, 3.0)
    size = (1600, 1100)
    render_view(out, "block_rts", orbit(70.0, 55.0, 262.0, target), target, size=size)
    render_view(out, "block_southwest", orbit(26.0, 34.0, 222.0, (-6.0, -12.0, 3.0)), (-6.0, -12.0, 3.0), size=size)
    render_view(out, "block_southeast", orbit(26.0, 34.0, 318.0, (6.0, -12.0, 3.0)), (6.0, -12.0, 3.0), size=size)
    render_view(out, "block_garden", orbit(34.0, 52.0, 255.0, (0.0, 8.0, 2.0)), (0.0, 8.0, 2.0), size=size)


if __name__ == "__main__":
    main()
