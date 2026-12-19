"""Previews of the doors (build_doors.py): each state in a wall of the start house's colour, inside doors in one row and
outside doors in another, close up and from the RTS camera's distances, with the slots shaded as Unity shades them."""
import math
from pathlib import Path

import bpy
from mathutils import Vector

from canal_kit import make_materials
from kit.doors import DOORWAY_HEIGHT, HALF_WIDTH, INSIDE, OUTSIDE, WALL_THICKNESS
from search_furniture_preview import GAME_DISTANCES, GAME_LOOKS, GAME_LENS, YAW, apply_game_looks, render, rts_direction, show, stage_room

# Unity's looks for the door slots (sRGB tint, texture set, metres per tile), as CanalTownModelAssets.Looks has them.
GAME_LOOKS.update({
    "DoorPaint": ((0.62, 0.68, 0.6), "distressed_painted_planks", 2.0),
    "DoorLeaf": ((0.95, 0.95, 0.94), "weathered_planks", 2.5),
    "DoorRaw": ((1.0, 0.9, 0.74), "distressed_painted_planks", 2.0),
    "DoorBoard": ((0.7, 0.78, 0.68), "green_rough_planks", 1.1),
    "DoorIron": ((0.75, 0.7, 0.68), "rusty_painted_metal", 1.0),
})
WALL_SRGB = (0xB9, 0xB2, 0xA4)
WALL_HEIGHT = 2.7
BAY_WIDTH = 3.4
ROW_SPACING = 7.0
OPEN_DEGREES = 95.0
INSIDE_STATES = ("closed", "open", "damaged", "broken")
OUTSIDE_STATES = ("closed", "open", "damaged", "broken", "barricaded")
CLOSE_LENS = 45
CLOSE_DISTANCE = 6.0
CLOSE_SIZE = (800, 720)
CLOSE_HEIGHT = 1.1


def linear(value):
    value /= 255.0
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def wall_material():
    material = bpy.data.materials.new("StartHouseWall")
    material.use_nodes = True
    material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (*map(linear, WALL_SRGB), 1.0)
    return material


def add_box(low, high, material):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=[(a + b) / 2 for a, b in zip(low, high)])
    bpy.context.active_object.scale = [b - a for a, b in zip(low, high)]
    bpy.context.active_object.data.materials.append(material)


def add_wall_bay(centre, material):
    x, y = centre
    half = WALL_THICKNESS / 2
    for sign in (-1, 1):
        inner, outer = sorted((x + sign * HALF_WIDTH, x + sign * BAY_WIDTH / 2))
        add_box((inner, y - half, 0), (outer, y + half, WALL_HEIGHT), material)
    add_box((x - HALF_WIDTH, y - half, DOORWAY_HEIGHT), (x + HALF_WIDTH, y + half, WALL_HEIGHT), material)


def remove_stage_wall():
    wall = next(obj for obj in bpy.data.objects if obj.type == "MESH" and abs(obj.location.y - 2.0) < 1e-3)
    bpy.data.objects.remove(wall)


def set_state(door, state):
    show(door.broken, state == "broken")
    for name in ("A", "B"):
        broken, damaged = state == "broken", state == "damaged"
        show(door.leaves[name], not damaged and not broken)
        show(door.damaged_leaves[name], damaged)
    if door.barricade:
        show(door.barricade, state == "barricaded")
        for board in door.barricade.children:
            show(board, state == "barricaded")
    for child in door.broken.children:
        show(child, state == "broken")
    if state == "open":
        door.hinges["A"].rotation_euler.z = -math.radians(OPEN_DEGREES)
        door.hinges["B"].rotation_euler.z = math.radians(OPEN_DEGREES)


def place_row(build, style, states, y, material):
    first_x = -BAY_WIDTH * (len(states) - 1) / 2
    for index, state in enumerate(states):
        x = first_x + index * BAY_WIDTH
        door = build(style)
        door.root.location = (x, y, 0.0)
        add_wall_bay((x, y), material)
        set_state(door, state)



def render_previews(folder, build):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    apply_game_looks()
    stage_room()
    remove_stage_wall()
    material = wall_material()
    place_row(build, INSIDE, INSIDE_STATES, 0.0, material)
    place_row(build, OUTSIDE, OUTSIDE_STATES, ROW_SPACING, material)
    for row, style, states, y in (("inside", INSIDE, INSIDE_STATES, 0.0), ("outside", OUTSIDE, OUTSIDE_STATES, ROW_SPACING)):
        render_row(folder, row, states, y)
    for distance in GAME_DISTANCES:
        render(folder / f"game{distance}.png", rts_direction(YAW), distance, GAME_LENS, (1280, 720),
               Vector((0, ROW_SPACING / 2, 1.0)))
    print(f"Previews written to {folder}")


def render_row(folder, row, states, y):
    """Each door close up from inside the house, and the outside doors also from the street."""
    first_x = -BAY_WIDTH * (len(states) - 1) / 2
    for index, state in enumerate(states):
        target = Vector((first_x + index * BAY_WIDTH, y, CLOSE_HEIGHT))
        render(folder / f"{row}_{state}.png", Vector((0.0, -1.0, 0.18)), CLOSE_DISTANCE, CLOSE_LENS, CLOSE_SIZE, target)
        if row == "outside" and state in ("closed", "damaged"):
            render(folder / f"{row}_{state}_street.png", Vector((0.0, 1.0, 0.18)), CLOSE_DISTANCE, CLOSE_LENS,
                   CLOSE_SIZE, target)
