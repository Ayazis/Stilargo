"""Builds "RowHouseMidA", the pilot row house of docs/asset-rollout-plan.md Phase B, on the shared kit, and exports it
as one FBX plus a .blend.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_row_house_mid_a.py -- [--preview <folder>]

An 8 m wide, 8 m deep, three-storey row house in sand-coloured render over brick: stucco bands round the windows, a
string course over the ground floor, French windows on the first floor (a balcony in the middle, Juliet railings
either side), flower boxes on the second, the front door in the right-hand bay, a gable roof along the street, and
plain party walls where its neighbours stand. The town picks it for 8 m, three-storey row plots (CanalTownModelAssets).

Conventions as in build_house_1.py: metres, origin at the bottom centre of the footprint, Z up, the front faces -Y.
"""
import math
import sys
from pathlib import Path

import bpy

sys.path.append(str(Path(__file__).resolve().parent))
from kit import state  # noqa: E402
from kit.build import (bake, bake_specs, bevelled_parts, export, join, remove_hidden_faces, render_previews,  # noqa: E402
                       save_blend, write_chimney_tops)
from kit.fidelity import DETAILED, SLIM  # noqa: E402
from kit.fittings import build_lantern, build_lettering, build_plaque  # noqa: E402
from kit.layout import HouseLayout  # noqa: E402
from kit.masonry import build_core, build_cornice, build_plinth  # noqa: E402
from kit.materials import make_materials  # noqa: E402
from kit.mesh import BACK, FRONT, Mesh, sides  # noqa: E402
from kit.openings import Opening, WindowFates, assign_window_looks, build_opening  # noqa: E402
from kit.plants import build_plants  # noqa: E402
from kit.plaster import (build_party_wall, build_plastered_wall, build_string_course, facade_atlas,  # noqa: E402
                         paint_facade_grime)
from kit.roof import build_chimney, build_drainpipes, build_roof  # noqa: E402
from kit.wall_foot import build_debris, build_moss_cushions  # noqa: E402

MODEL = "RowHouseMidA"
OUTPUT = Path(f"Assets/_Project/Art/Models/{MODEL}/{MODEL}.fbx")
BLEND_OUTPUT = Path(f"Tools/Art/Blend/{MODEL}.blend")
BAKES = bake_specs(MODEL, house_sheet=2048, roof_sheet=2048)
# Its own seeds, so it doesn't share House 1's stones, shutters and tiles.
SEED_OFFSET = 101

STOREYS = (3.4, 3.1, 2.9)
LAYOUT = HouseLayout(width=8.0, depth=8.0, eaves=sum(STOREYS), roof="gable", roof_pitch=math.radians(24),
                     wall="plaster", verge_overhang=0.05)
COLOURS = {"Plaster": (1.6, 1.36, 0.98)}  # warm sand: ~(0.67, 0.52, 0.29) linear after the scan and wear
BAYS = (0.2, 0.5, 0.8)
DOOR_BAY = 2
BACK_BAYS = (0.28, 0.72)

# (bottom above the storey's floor, height to the arch spring, arch rise), width.
GROUND_WINDOW = ((0.95, 1.55, 0.12), 1.0)
FRENCH_WINDOW = ((0.12, 2.2, 0.1), 0.95)
TOP_WINDOW = ((0.8, 1.3, 0.08), 0.9)
BACK_WINDOW = ((0.85, 1.45, 0.08), 0.9)
DOOR = ((0.22, 2.2, 0.55), 1.2)
BACK_DOOR = ((0.22, 2.1, 0.06), 1.0)
TOP_FLOWER_BOX_BAYS = (0, 2)
FATES = WindowFates(bricked_up=0, broken=0, shutterless=1)

STRING_COURSE_H = STOREYS[0] - 0.05
CHIMNEYS = ((2.8, 1.2), (-2.4, 1.2))
CHIMNEY_SIZE = (0.7, 0.6)
HOUSE_NUMBER = "11"
LANTERN_BRACKET_H = 2.95
PLAQUE_H = 2.05
PLANT_DECIMATE = 0.12  # three boxes on one small house: thinner than House 1's single planter


def floor(storey):
    return sum(STOREYS[:storey])


def opening(s, storey, spec, kind="window"):
    (bottom, height, rise), width = spec
    result = Opening(s, (floor(storey) + bottom, height, rise), width, kind)
    result.surround = "band"
    return result


def front_openings(side):
    result = []
    for bay, fraction in enumerate(BAYS):
        s = side.length * fraction
        result.append(opening(s, 0, DOOR, "door") if bay == DOOR_BAY else opening(s, 0, GROUND_WINDOW))
        french = opening(s, 1, FRENCH_WINDOW)
        french.balcony = bay == 1
        french.has_railing = not french.balcony
        result.append(french)
        top = opening(s, 2, TOP_WINDOW)
        top.has_flower_box = bay in TOP_FLOWER_BOX_BAYS
        result.append(top)
    return result


def back_openings(side):
    first, second = (side.length * fraction for fraction in BACK_BAYS)
    result = [opening(first, 0, BACK_WINDOW), opening(second, 0, BACK_DOOR, "door")]
    for storey in (1, 2):
        result += [opening(s, storey, BACK_WINDOW) for s in (first, second)]
    return result


def openings(side):
    """Windows and doors front and back; the party walls (left, right) are blind."""
    if side.index == FRONT:
        return front_openings(side)
    if side.index == BACK:
        return back_openings(side)
    return []


def build_wall(detail, masonry, side, holes, atlas):
    """A street or garden facade: render over brick with its plinth, cornice and string course; or a party wall."""
    if side.index not in (FRONT, BACK):
        build_party_wall(detail, side)
        return []
    spalls = build_plastered_wall(detail, side, holes, atlas)
    build_plinth(masonry, side, holes)
    build_debris(detail, side, holes)
    build_moss_cushions(detail, side, holes)
    build_cornice(masonry, side)
    build_string_course(detail, side, STRING_COURSE_H)
    return spalls


def build_door_fittings(mesh, side, door):
    """Lantern and number plaque on the wall beside the door, towards the middle of the facade."""
    s = door.left - 0.55
    build_lantern(mesh, side, s, LANTERN_BRACKET_H)
    return build_plaque(mesh, side, s, PLAQUE_H, d=0.025)


def build_house(fidelity):
    """Builds the house at the given fidelity; both builds draw the same random numbers, so they match part for part."""
    state.begin(LAYOUT, fidelity, SEED_OFFSET)
    stone, detail, masonry, roof = Mesh(), Mesh(), Mesh(), Mesh()
    build_core(detail)
    facades = [(side, openings(side)) for side in sides()]
    atlas = facade_atlas([side for side, _ in facades])
    assign_window_looks(facades, FATES)
    spalls_by_side, number = {}, None
    for side, holes in facades:
        spalls_by_side[side.index] = build_wall(detail, masonry, side, holes, atlas)
        for hole in holes:
            build_opening(stone if hole.kind == "door" else detail, masonry, side, hole)
        if side.index == FRONT:
            door = next(o for o in holes if o.kind == "door")
            number = (build_door_fittings(detail, side, door), side.outward)
    if fidelity.is_detailed:
        paint_facade_grime(atlas, facades, spalls_by_side)
    masonry.wear_blocks()
    build_roof(roof)
    for position in CHIMNEYS:
        build_chimney(detail, position, CHIMNEY_SIZE)
    build_drainpipes(detail)
    parts = [*bevelled_parts(stone, detail, masonry), roof.to_object("Roof")]
    if fidelity.has_lettering:
        parts.append(build_lettering(HOUSE_NUMBER, *number))
    if fidelity.has_plants:
        parts.append(build_plants(PLANT_DECIMATE))
    return join(parts, parts[1], MODEL + "Detailed" if fidelity.is_detailed else MODEL)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(LAYOUT, COLOURS)
    detailed = build_house(DETAILED)
    house = build_house(SLIM)
    write_chimney_tops(MODEL)
    remove_hidden_faces(house)
    if "--no-bake" not in args:
        bake(detailed, house, BAKES)
        export(house, OUTPUT)
        save_blend(BLEND_OUTPUT)
    if "--preview" in args:
        render_previews(args[args.index("--preview") + 1])


if __name__ == "__main__":
    main()
