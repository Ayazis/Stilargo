"""Previews of the search furniture (build_search_furniture.py): each piece closed and open, the two lock states, and
the six on grey floor boards from the indoor game camera, with the slots shaded as Unity shades them."""
import math
import random
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

from canal_kit import UV_LAYER, Mesh, add_box_projected_texture, make_materials
from kit.weathered_board import Wear, board

# Unity's looks (sRGB tint, texture set, metres per tile) for the town slots used here.
TOWN_LOOKS = {
    "Wood": ((0.52, 0.35, 0.22), "weathered_planks", 2.0),
    "Timber": ((0.84, 0.75, 0.58), "weathered_brown_planks", 2.0),
    "Iron": ((0.2, 0.2, 0.2), "rusty_painted_metal", 1.0),
    "Bronze": ((0.36, 0.26, 0.12), None, 0.0),
    "CanvasA": ((0.7, 0.66, 0.56), None, 0.0),
    "Rope": ((0.55, 0.45, 0.3), None, 0.0),
}
# Unity's tints for the start house's slots that are mapped through the models' UVs (StartHouseLooks).
UV_TINTS = {
    "GreyWood": (0.93, 0.92, 0.9), "GreyWoodDark": (0.7, 0.69, 0.68), "GreyBoards": (1.0, 1.0, 1.0),
    "RustedMetal": (1.0, 1.0, 1.0), "CastIron": (0.68, 0.66, 0.66), "ChippedEnamel": (0.8, 0.8, 0.77),
}
RIFLE = Path("Assets/_Project/Art/Models/Rifle/Rifle.fbx")
DRAWER_TRAVEL = 0.3
CHESTS = ("LowChest_W2", "LowChest_W3", "LowChest_W4")
CUPBOARDS = ("TallCupboard_W2", "TallCupboard_W3", "TallCupboard_W4")
ROOM_LAYOUT = {
    "TallCupboard_W2": (-2.45, 0.9), "TallCupboard_W3": (-0.65, 0.9), "TallCupboard_W4": (1.7, 0.9),
    "LowChest_W2": (-2.45, -1.0), "LowChest_W3": (-0.65, -1.0), "LowChest_W4": (1.7, -1.0),
}
ROOM_TARGET = Vector((-0.15, -0.1, 0.55))
GAME_DISTANCE = 9.0
GAME_PITCH = math.radians(55)
GAME_LENS = 35
WALL_Y = 1.25


def linear(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def map_through_uvs(material, tint):
    nodes, links = material.node_tree.nodes, material.node_tree.links
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = UV_LAYER
    for node in nodes:
        if node.type == "MAPPING":
            links.new(uv.outputs["UV"], node.inputs["Vector"])
        elif node.type == "TEX_IMAGE":
            node.projection = "FLAT"
        elif node.type == "MIX":
            colour = next(socket for socket in node.inputs if socket.name == "A" and socket.type == "RGBA")
            colour.default_value = (*map(linear, tint), 1.0)


def apply_game_looks():
    for name, (tint, texture_set, metres) in TOWN_LOOKS.items():
        bsdf = bpy.data.materials[name].node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*map(linear, tint), 1.0)
        if texture_set:
            add_box_projected_texture(bpy.data.materials[name], texture_set, metres)
    for name, tint in UV_TINTS.items():
        map_through_uvs(bpy.data.materials[name], tint)


def floor_boards():
    rng = random.Random(3)
    mesh = Mesh()
    y = -3.0
    while y < WALL_Y:
        x = -7.0 - rng.uniform(0.0, 1.0)
        while x < 7.0:
            length = rng.uniform(1.0, 1.4)
            board(mesh, (x + length / 2, y + 0.075, -0.015), (length - 0.006, 0.144, 0.03), 0, (2, 1), "GreyBoards",
                  rng, Wear(grain=0.001, chips=1))
            x += length
        y += 0.15
    mesh.to_object("Floor")


def stage_room(folder_has_wall=True):
    """A boarded floor and a peeling-paint wall, a sun through the missing roof and a grey sky."""
    floor_boards()
    if folder_has_wall:
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, WALL_Y + 0.1, 1.65))
        wall = bpy.context.active_object
        wall.scale = (16.0, 0.2, 3.3)
        wall.data.materials.append(bpy.data.materials["RoomPaintBack"])
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.data.angle = math.radians(3)
    sun.data.color = (1.0, 0.95, 0.88)
    sun.rotation_euler = (math.radians(42), 0, math.radians(-38))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.53, 0.58, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.85
    scene = bpy.context.scene
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object


def render(path, direction, distance, lens, size, target):
    scene = bpy.context.scene
    camera = scene.camera
    camera.location = target + direction.normalized() * distance
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = lens
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def game_direction():
    return Vector((0.0, -math.cos(GAME_PITCH), math.sin(GAME_PITCH)))


def import_rifle():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(RIFLE.resolve()))
    rifle = next(obj for obj in set(bpy.data.objects) - before if obj.type == "MESH")
    return rifle, rifle.matrix_world.copy()


def stand_rifle(socket):
    """Places a copy of the rifle as the game's rifle prefab (barrel front, -Y here) would sit on the socket."""
    bpy.context.view_layer.update()
    rifle, imported = import_rifle()
    rifle.matrix_world = socket.matrix_world @ Matrix.Rotation(math.pi, 4, "Z") @ imported


def place_at(piece, socket):
    bpy.context.view_layer.update()
    piece.root.location = socket.matrix_world.translation


def show(obj, is_shown):
    obj.hide_render = not is_shown
    obj.hide_viewport = not is_shown


def lock_up(piece, is_locked):
    if piece.doors:
        show(piece.lock_closed, is_locked)
        show(piece.lock_broken, not is_locked)


def open_up(piece, build_piece, open_degrees):
    if piece.drawer:
        piece.drawer.location.y -= DRAWER_TRAVEL
        place_at(build_piece("CashTray"), piece.loot_socket)
    if piece.doors:
        left, right = piece.doors
        left.rotation_euler.z = -math.radians(open_degrees)
        right.rotation_euler.z = math.radians(open_degrees)
        lock_up(piece, False)
        place_at(build_piece("SearchPack"), piece.loot_socket)
        stand_rifle(piece.rifle_socket)


def fresh_stage(with_wall=True):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    apply_game_looks()
    stage_room(with_wall)


def render_piece(folder, name, build_piece, open_degrees):
    fresh_stage()
    piece = build_piece(name)
    width = max(piece_width(piece), 1.0)
    is_tall = name in CUPBOARDS
    target = Vector((0.0, -0.1, 0.9 if is_tall else 0.45))
    distance = (4.3 if is_tall else 2.9) * (0.75 + width * 0.25)
    view = Vector((-0.42, -1.0, 0.55 if is_tall else 0.8))
    lock_up(piece, True)
    render(folder / f"{name}_closed.png", view, distance, 50, (800, 800), target)
    open_up(piece, build_piece, open_degrees)
    render(folder / f"{name}_open.png", view, distance, 50, (800, 800), target)


def piece_width(piece):
    bpy.context.view_layer.update()
    corners = [obj.matrix_world @ Vector(c) for obj in piece.root.children_recursive if obj.type == "MESH"
               for c in obj.bound_box]
    return max(c.x for c in corners) - min(c.x for c in corners)


def render_room(folder, build_piece, open_degrees):
    fresh_stage()
    pieces = {}
    for name, (x, y) in ROOM_LAYOUT.items():
        pieces[name] = build_piece(name)
        pieces[name].root.location = (x, y, 0.0)
    for index, name in enumerate(CUPBOARDS):
        lock_up(pieces[name], index != 1)
    render(folder / "room_closed.png", game_direction(), GAME_DISTANCE, GAME_LENS, (1600, 900), ROOM_TARGET)
    for name, piece in pieces.items():
        open_up(piece, build_piece, open_degrees)
    render(folder / "room_open.png", game_direction(), GAME_DISTANCE, GAME_LENS, (1600, 900), ROOM_TARGET)


def render_locks(folder, build_piece):
    for is_locked, name in ((True, "lock_closed"), (False, "lock_broken")):
        fresh_stage()
        lock_up(build_piece("TallCupboard_W2"), is_locked)
        render(folder / f"{name}.png", Vector((-0.3, -1.0, 0.3)), 1.6, 60, (600, 600), Vector((0.02, -0.23, 1.02)))


def render_previews(folder, build_piece, open_degrees):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    render_room(folder, build_piece, open_degrees)
    for name in (*CHESTS, *CUPBOARDS):
        render_piece(folder, name, build_piece, open_degrees)
    render_locks(folder, build_piece)
    print(f"Previews written to {folder}")
