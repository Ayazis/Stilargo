"""Builds "House 1" from ConceptArt/CanalTown/House_1.png and exports it as one FBX plus a .blend for hand tweaking.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_house_1.py -- [--preview <folder>]

The concept: a narrow three-storey brick townhouse, two bays per facade, stone quoins, a mossy stone plinth,
segmental stone window heads with keystones, olive louvred shutters, a balcony with a planter, an arched front door with a
lantern and a "24" plaque, a hipped terracotta roof, a brick chimney and zinc gutters.

This script is the house's layout; the techniques are the shared kit's (Tools/Art/kit).

Conventions (Blender space, metres): origin at the bottom centre of the footprint, Z up, the front facade faces -Y,
the "right side" of the concept faces +X. Material names are meant to be remapped to HDRP materials in Unity.
"""
import sys
from pathlib import Path

import bpy

sys.path.append(str(Path(__file__).resolve().parent))
from kit import state  # noqa: E402
from kit.build import (bake, bake_specs, bevelled_parts, export, join, remove_hidden_faces, render_previews,  # noqa: E402
                       save_blend)
from kit.fidelity import DETAILED, SLIM  # noqa: E402
from kit.layout import HouseLayout  # noqa: E402
from kit.masonry import build_backing, build_core, build_cornice, build_plinth, build_quoins  # noqa: E402
from kit.fittings import build_lantern, build_lettering, build_plaque  # noqa: E402
from kit.materials import make_materials  # noqa: E402
from kit.mesh import FRONT, Mesh, sides  # noqa: E402
from kit.openings import Opening, WindowFates, assign_window_looks, build_opening  # noqa: E402
from kit.plants import build_plants  # noqa: E402
from kit.roof import build_chimney, build_drainpipes, build_roof  # noqa: E402
from kit.wall_foot import build_debris, build_moss_cushions  # noqa: E402

OUTPUT = Path("Assets/_Project/Art/Models/House1/House1.fbx")
BLEND_OUTPUT = Path("Tools/Art/Blend/House1.blend")

MODEL = "House1"
# The roof's 73 m2 of tiles get ~220 px/m in a 2048 sheet of their own; in the house's sheet they would get half that.
BAKES = bake_specs(MODEL, house_sheet=4096, roof_sheet=2048)

GROUND_STOREY = 3.4
UPPER_STOREY = 3.1
LAYOUT = HouseLayout(width=6.8, depth=7.2, eaves=GROUND_STOREY + 2 * UPPER_STOREY)
BAY_FRACTIONS = (0.29, 0.71)

WINDOW_W = 0.95
GROUND_WINDOW = (0.85, 1.95, 0.1)  # bottom, height to the arch spring, arch rise
UPPER_WINDOW = (0.85, 1.55, 0.09)
# The house's storeys differ like a real townhouse's: a full-height French window with a balcony above the door, and
# smaller attic windows with an almost flat stone head on the top floor.
BALCONY_WINDOW = (0.12, 2.28, 0.09)
TOP_WINDOW = (0.8, 1.1, 0.04)
TOP_WINDOW_NARROWER = 0.1
DOOR = (0.22, 2.15, 0.6)
DOOR_W = 1.2
FATES = WindowFates(bricked_up=1, broken=2, shutterless=2)

CHIMNEY_XY = (1.5, -1.9)
CHIMNEY_SIZE = (0.9, 0.75)
HOUSE_NUMBER = "24"
LANTERN_BRACKET_H = 2.95
PLAQUE_H = 2.05


def openings(side):
    """Two bays per facade, three storeys: the front door and the balcony above it in the front's right bay."""
    result = []
    for k, fraction in enumerate(BAY_FRACTIONS):
        s = side.length * fraction
        if side.index == FRONT and k == 1:
            result.append(Opening(s, DOOR, DOOR_W, "door"))
        else:
            result.append(Opening(s, GROUND_WINDOW, WINDOW_W + 0.1, "window"))
        has_balcony = side.index == FRONT and k == 1
        bottom, height, rise = BALCONY_WINDOW if has_balcony else UPPER_WINDOW
        result.append(Opening(s, (GROUND_STOREY + bottom, height, rise), WINDOW_W, "window", has_balcony))
        bottom, height, rise = TOP_WINDOW
        result.append(Opening(s, (GROUND_STOREY + UPPER_STOREY + bottom, height, rise), WINDOW_W - TOP_WINDOW_NARROWER, "window"))
    return result


def build_wall(mesh, masonry, side, holes):
    build_backing(mesh, side, holes)
    build_plinth(masonry, side, holes)
    build_debris(mesh, side, holes)
    build_moss_cushions(mesh, side, holes)
    build_quoins(masonry, side)
    build_cornice(masonry, side)


def build_lantern_and_plaque(mesh, side, door):
    s = door.right + 0.55
    build_lantern(mesh, side, s, LANTERN_BRACKET_H)
    return build_plaque(mesh, side, s, PLAQUE_H)

def build_house(fidelity):
    """Builds the house at the given fidelity; both builds draw the same random numbers, so they match part for part."""
    state.begin(LAYOUT, fidelity)
    stone, detail, masonry, roof = Mesh(), Mesh(), Mesh(), Mesh()
    build_core(detail)
    number = None
    facades = [(side, openings(side)) for side in sides()]
    assign_window_looks(facades, FATES)
    for side, holes in facades:
        build_wall(detail, masonry, side, holes)
        for opening in holes:
            build_opening(stone if opening.kind == "door" else detail, masonry, side, opening)
        if side.index == FRONT:
            door = next(o for o in holes if o.kind == "door")
            number = (build_lantern_and_plaque(detail, side, door), side.outward)
    masonry.wear_blocks()
    build_roof(roof)
    build_chimney(detail, CHIMNEY_XY, CHIMNEY_SIZE)
    build_drainpipes(detail)
    parts = [*bevelled_parts(stone, detail, masonry), roof.to_object("Roof")]
    if fidelity.has_lettering:
        parts.append(build_lettering(HOUSE_NUMBER, *number))
    if fidelity.has_plants:
        parts.append(build_plants())
    return join(parts, parts[1], MODEL + "Detailed" if fidelity.is_detailed else MODEL)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(LAYOUT)
    detailed = build_house(DETAILED)
    house = build_house(SLIM)
    remove_hidden_faces(house)
    bake(detailed, house, BAKES)

    export(house, OUTPUT)
    save_blend(BLEND_OUTPUT)
    if "--preview" in args:
        render_previews(args[args.index("--preview") + 1])


if __name__ == "__main__":
    main()
