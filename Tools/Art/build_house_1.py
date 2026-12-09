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
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
from kit import state  # noqa: E402
from kit.build import (bake, bake_specs, bevelled_parts, export, join, remove_hidden_faces, render_previews,  # noqa: E402
                       save_blend)
from kit.fidelity import DETAILED, SLIM  # noqa: E402
from kit.layout import HouseLayout  # noqa: E402
from kit.masonry import build_backing, build_core, build_cornice, build_plinth, build_quoins  # noqa: E402
from kit.materials import MATERIAL_INDEX, make_materials  # noqa: E402
from kit.mesh import FRONT, Mesh, add_material_slots, sides  # noqa: E402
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
    bracket_h = 2.95
    mesh.cylinder(side.point(s, bracket_h, 0.0), side.point(s, bracket_h, 0.35), 0.018, "Iron", segments=6)
    mesh.cylinder(side.point(s, bracket_h - 0.25, 0.0), side.point(s, bracket_h, 0.25), 0.014, "Iron", segments=6)
    side.box(mesh, s, bracket_h - 0.03, 0.02, (0.1, 0.3, 0.04), "Iron")
    lamp = side.point(s, bracket_h - 0.25, 0.38)
    mesh.box(lamp, (0.2, 0.2, 0.3), "LampGlow")
    for dx in (-0.1, 0.1):
        for dy in (-0.1, 0.1):
            mesh.cylinder(lamp + Vector((dx, dy, -0.16)), lamp + Vector((dx, dy, 0.16)), 0.012, "Iron", segments=4)
    mesh.box(lamp + Vector((0, 0, -0.18)), (0.24, 0.24, 0.05), "Iron")
    mesh.cylinder(lamp + Vector((0, 0, 0.16)), lamp + Vector((0, 0, 0.3)), 0.16, "Iron", segments=8)
    mesh.sphere(lamp + Vector((0, 0, 0.34)), 0.04, "Iron")
    side.box(mesh, s, 2.05, 0.03, (0.36, 0.28, 0.03), "Iron")
    side.box(mesh, s, 2.05, 0.035, (0.32, 0.24, 0.03), "Plaque")
    return side.point(s, 2.05, 0.055)


def build_house_number(position, facing):
    """The "24" on the plaque, as real extruded text."""
    curve = bpy.data.curves.new("HouseNumber", "FONT")
    curve.body = HOUSE_NUMBER
    curve.size = 0.17
    curve.extrude = 0.004
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    text = bpy.data.objects.new("HouseNumber", curve)
    bpy.context.collection.objects.link(text)
    text.rotation_euler = (math.radians(90), 0, math.atan2(facing.y, facing.x) + math.radians(90))
    text.location = position
    bpy.context.view_layer.update()
    evaluated = text.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = bpy.data.meshes.new_from_object(evaluated)
    mesh.transform(text.matrix_world)
    bpy.data.objects.remove(text)
    obj = bpy.data.objects.new("HouseNumberMesh", mesh)
    bpy.context.collection.objects.link(obj)
    add_material_slots(obj)
    for polygon in mesh.polygons:
        polygon.material_index = MATERIAL_INDEX["Iron"]
    return obj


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
        parts.append(build_house_number(*number))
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
