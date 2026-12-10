"""A whole kit building from its layout: walls (brick or render, open or party), openings, door fittings, roof,
chimneys, lettering and plants, built twice (detailed and slim), baked and exported.

A building script describes its Building and an openings(side) function, and may add its own parts through extras;
House 1 keeps its own, older script.
"""
from dataclasses import dataclass, field
from pathlib import Path
from typing import Callable

import bpy

from kit import state
from kit.build import (bake, bake_specs, bevelled_parts, export, join, remove_hidden_faces, render_previews,
                       save_blend, write_chimney_tops)
from kit.fidelity import DETAILED, SLIM
from kit.fittings import build_lantern, build_lettering, build_plaque
from kit.grime import paint_facade_grime
from kit.layout import HouseLayout
from kit.masonry import build_backing, build_core, build_cornice, build_plinth, build_quoins
from kit.materials import make_materials
from kit.mesh import FRONT, Mesh, sides
from kit.openings import WindowFates, assign_window_looks, build_opening
from kit.plants import build_plants
from kit.plaster import (DEFAULT_DAMAGE, PlasterDamage, build_party_wall, build_plastered_wall, build_string_course,
                         facade_atlas, render_extent)
from kit.roof import build_chimney, build_drainpipes, build_roof
from kit.wall_foot import build_debris, build_moss_cushions

LANTERN_BRACKET_H = 2.95
PLAQUE_H = 2.05
CHIMNEY_SIZE = (0.7, 0.6)
PLANT_DECIMATE = 0.12  # a house with several boxes: thinner than House 1's single planter
MODEL_ROOT = Path("Assets/_Project/Art/Models")
BLEND_ROOT = Path("Tools/Art/Blend")


@dataclass
class Parts:
    """The meshes a building is built into: stone (doors), detail, masonry (worn blocks) and roof."""

    stone: Mesh
    detail: Mesh
    masonry: Mesh
    roof: Mesh


@dataclass(frozen=True)
class Building:
    """Everything a kit building is besides its openings: its name (model and sheets), layout, slot colours, seed,
    window fates, chimneys (plan positions), the sides that are party walls (blind, plain, not baked), string courses
    (heights on every open facade), whether it has quoins, how badly its render has come off, its house number, and
    its bake sheet sizes (house, roof)."""

    name: str
    layout: HouseLayout
    colours: dict
    seed: int
    fates: WindowFates = field(default_factory=lambda: WindowFates(bricked_up=0, broken=0, shutterless=1))
    chimneys: tuple = ()
    chimney_size: tuple = CHIMNEY_SIZE
    party_sides: tuple = ()
    string_courses: tuple = ()
    has_quoins: bool = False
    damage: PlasterDamage = DEFAULT_DAMAGE
    number: str = None
    sheets: tuple = (2048, 2048)
    core_front_recess: float = 0.0
    # Share of the plant scans' triangles kept: a building with many boxes, or many copies in town, thins them more.
    plant_decimate: float = PLANT_DECIMATE


def build_house(building, openings_of, fidelity, extras=None):
    """Builds `building` at the given fidelity; both builds draw the same random numbers, so they match part for part.
    openings_of(side): the side's openings. extras(parts, facades): the building's own parts, if any."""
    state.begin(building.layout, fidelity, building.seed)
    parts = Parts(Mesh(), Mesh(), Mesh(), Mesh())
    build_core(parts.detail, building.core_front_recess)
    facades = [(side, openings_of(side)) for side in sides()]
    atlas = facade_atlas([side for side, _ in facades]) if building.layout.is_plastered else None
    assign_window_looks(facades, building.fates)
    spalls_by_side = {}
    for side, holes in facades:
        spalls_by_side[side.index] = build_wall(building, parts, (side, holes), atlas)
        for hole in holes:
            build_opening(parts.stone if hole.kind == "door" else parts.detail, parts.masonry, side, hole)
        if side.index == FRONT and building.number:
            build_door_fittings(parts.detail, side, next(o for o in holes if o.kind == "door"), building.number)
    if extras is not None:
        extras(parts, facades)
    if fidelity.is_detailed and atlas is not None:
        paint_facade_grime(atlas, facades, spalls_by_side, render_extent)
    parts.masonry.wear_blocks()
    build_roof(parts.roof)
    for position in building.chimneys:
        build_chimney(parts.detail, position, building.chimney_size)
    build_drainpipes(parts.detail)
    objects = [*bevelled_parts(parts.stone, parts.detail, parts.masonry), parts.roof.to_object("Roof")]
    if fidelity.has_lettering:
        objects += [lettering(*entry) for entry in state.lettering]
    if fidelity.has_plants and state.window_boxes:
        objects.append(build_plants(building.plant_decimate))
    name = building.name
    return join(objects, objects[1], name + "Detailed" if fidelity.is_detailed else name)


def build_wall(building, parts, facade, atlas):
    """One side: a party wall, a rendered facade or a brick one, with plinth, wall foot, quoins, cornice and string
    courses. Returns the render's fallen patches."""
    side, holes = facade
    if side.index in building.party_sides:
        build_party_wall(parts.detail, side)
        return []
    if building.layout.is_plastered:
        spalls = build_plastered_wall(parts.detail, side, holes, atlas, building.damage)
    else:
        build_backing(parts.detail, side, holes)
        spalls = []
    build_plinth(parts.masonry, side, holes)
    build_debris(parts.detail, side, holes)
    build_moss_cushions(parts.detail, side, holes)
    if building.has_quoins:
        build_quoins(parts.masonry, side)
    build_cornice(parts.masonry, side)
    for h in building.string_courses:
        build_string_course(parts.detail, side, h)
    return spalls


def build_door_fittings(mesh, side, door, number):
    """Lantern and number plaque beside the door, on the side towards the middle of the facade."""
    toward_middle = 1 if door.s < side.length / 2 else -1
    s = door.s + toward_middle * (door.width / 2 + 0.55)
    build_lantern(mesh, side, s, LANTERN_BRACKET_H)
    position = build_plaque(mesh, side, s, PLAQUE_H, d=0.025)
    state.lettering.append((number, position, side.outward, None))


def lettering(text, position, facing, size):
    return build_lettering(text, position, facing) if size is None else build_lettering(text, position, facing, size)


def build_and_export(building, openings_of, extras=None, preview=None):
    """Both builds, the bake into the building's sheets, the FBX, chimney tops and .blend."""
    name = building.name
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(building.layout, building.colours)
    detailed = build_house(building, openings_of, DETAILED, extras)
    slim = build_house(building, openings_of, SLIM, extras)
    write_chimney_tops(name)
    remove_hidden_faces(slim)
    house_sheet, roof_sheet = building.sheets
    bake(detailed, slim, bake_specs(name, house_sheet=house_sheet, roof_sheet=roof_sheet))
    export(slim, MODEL_ROOT / name / f"{name}.fbx")
    save_blend(BLEND_ROOT / f"{name}.blend")
    if preview is not None:
        render_previews(Path(preview) / name)
