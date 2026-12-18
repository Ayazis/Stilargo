"""Previews of the search furniture (build_search_furniture.py): the whole set closed and open, close up and from the
RTS camera's distances, with the slots shaded as Unity's CanalTownModelAssets shades them."""
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

from canal_kit import add_box_projected_texture, make_materials

# Unity's looks (sRGB tint, texture set, metres per tile) for the slots used here.
GAME_LOOKS = {
    "Wood": ((0.52, 0.35, 0.22), "weathered_planks", 2.0),
    "Timber": ((0.84, 0.75, 0.58), "weathered_brown_planks", 2.0),
    "Frame": ((1.0, 0.98, 0.94), "distressed_painted_planks", 2.0),
    "Iron": ((0.2, 0.2, 0.2), "rusty_painted_metal", 1.0),
    "Bronze": ((0.36, 0.26, 0.12), None, 0.0),
    "CanvasA": ((0.7, 0.66, 0.56), None, 0.0),
    "Rope": ((0.55, 0.45, 0.3), None, 0.0),
    "Shade": ((0.06, 0.05, 0.04), None, 0.0),
}
RIFLE = Path("Assets/_Project/Art/Models/Rifle/Rifle.fbx")
DRAWER_TRAVEL = 0.3
LAYOUT = {
    "TallCupboard_W2": (-2.4, 1.6), "TallCupboard_W3": (-0.6, 1.6), "TallCupboard_W4": (1.7, 1.6),
    "LowChest_W2": (-2.4, -0.4), "LowChest_W3": (-0.6, -0.4), "LowChest_W4": (1.7, -0.4),
    "SearchPack": (-1.5, -1.6), "CashTray": (0.3, -1.6), "SearchKey": (0.8, -1.6),
}
PITCH = math.radians(50)
YAW = math.radians(-30)
GAME_LENS = 35
GAME_DISTANCES = (26, 45)
TARGET = Vector((-0.2, 0.3, 0.6))


def linear(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def apply_game_looks():
    for name, (tint, texture_set, metres) in GAME_LOOKS.items():
        bsdf = bpy.data.materials[name].node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*map(linear, tint), 1.0)
        if texture_set:
            add_box_projected_texture(bpy.data.materials[name], texture_set, metres)


def stage_room():
    """A boarded floor and a plastered back wall, sun and sky."""
    floor = bpy.data.materials.new("Floor")
    floor.use_nodes = True
    floor.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.16, 0.13, 0.1, 1.0)
    wall = bpy.data.materials.new("Wall")
    wall.use_nodes = True
    wall.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.36, 0.32, 0.26, 1.0)
    for size, location, material in (((30, 30, 0.1), (0, 0, -0.05), floor), ((7.4, 0.2, 2.6), (-0.2, 2.0, 1.3), wall)):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
        bpy.context.active_object.scale = size
        bpy.context.active_object.data.materials.append(material)
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    sun.data.energy = 3.5
    sun.data.color = (1.0, 0.93, 0.85)
    sun.rotation_euler = (math.radians(40), 0, math.radians(-35))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.43, 0.46, 1)
    scene = bpy.context.scene
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object


def render(path, direction, distance, lens, size, target=TARGET):
    scene = bpy.context.scene
    camera = scene.camera
    camera.location = target + direction.normalized() * distance
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = lens
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def rts_direction(yaw):
    horizontal = Vector((math.sin(yaw), -math.cos(yaw), 0.0))
    return horizontal * math.cos(PITCH) + Vector((0, 0, math.sin(PITCH)))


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
    bpy.context.view_layer.update()
    corners = [rifle.matrix_world @ Vector(c) - socket.matrix_world.translation for c in rifle.bound_box]
    low = [round(min(c[a] for c in corners), 3) for a in range(3)]
    high = [round(max(c[a] for c in corners), 3) for a in range(3)]
    print(f"Rifle on socket spans {low} to {high} from the socket")


def place_at(piece, socket):
    bpy.context.view_layer.update()
    piece.root.location = socket.matrix_world.translation


def open_up(pieces, build_piece, open_degrees):
    for name, piece in pieces.items():
        if piece.drawer:
            piece.drawer.location.y -= DRAWER_TRAVEL
            place_at(build_piece("CashTray"), piece.loot_socket)
        if piece.doors:
            left, right = piece.doors
            left.rotation_euler.z = -math.radians(open_degrees)
            right.rotation_euler.z = math.radians(open_degrees)
            show(piece.lock_closed, False)
            show(piece.lock_broken, True)
            place_at(build_piece("SearchPack"), piece.loot_socket)
            stand_rifle(piece.rifle_socket)


def show(obj, is_shown):
    obj.hide_render = not is_shown
    obj.hide_viewport = not is_shown


def render_state(folder, state):
    render(folder / f"{state}_close.png", Vector((-0.45, -1.0, 0.6)), 9.5, 45, (1600, 900))
    for distance in GAME_DISTANCES:
        render(folder / f"{state}_game{distance}.png", rts_direction(YAW), distance, GAME_LENS, (1280, 720))


def render_lock(folder, name):
    render(folder / f"{name}.png", Vector((-0.25, -1.0, 0.2)), 1.7, 60, (600, 600), Vector((-2.33, 1.38, 1.02)))


def render_broken_lock(folder, cupboard):
    show(cupboard.lock_closed, False)
    show(cupboard.lock_broken, True)
    render_lock(folder, "detail_lock_broken")


def render_previews(folder, build_piece, open_degrees):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    apply_game_looks()
    stage_room()
    pieces = {}
    for name, (x, y) in LAYOUT.items():
        pieces[name] = build_piece(name)
        pieces[name].root.location = (x, y, 0.0)
    for name in ("TallCupboard_W2", "TallCupboard_W3", "TallCupboard_W4"):
        show(pieces[name].lock_broken, False)
    render_state(folder, "closed")
    render_lock(folder, "detail_lock_closed")
    render_broken_lock(folder, pieces["TallCupboard_W2"])
    open_up(pieces, build_piece, open_degrees)
    render_state(folder, "open")
    render(folder / "detail_open.png", Vector((-0.5, -1.0, 0.75)), 4.2, 50, (900, 700), Vector((-0.9, 0.5, 0.8)))
    render(folder / "detail_rifle.png", Vector((0.12, -1.0, 0.35)), 3.6, 55, (600, 800), Vector((-2.4, 1.6, 0.8)))
    render(folder / "detail_loot.png", Vector((-0.2, -1.0, 1.0)), 2.6, 50, (900, 500), Vector((-0.3, -1.6, 0.05)))
    print(f"Previews written to {folder}")
