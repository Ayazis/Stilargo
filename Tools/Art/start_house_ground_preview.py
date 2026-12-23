"""Preview renders for build_start_house_ground.py: the wall-foot row against a plain wall from the RTS camera, each
litter piece on grey boards and all of them in a room corner from the indoor camera."""
import math
from pathlib import Path

import bpy
from mathutils import Vector

from kit.build import setup_render_scene
from kit.litter import SlotMesh

MEADOW_HEIGHT = 0.04
SAMPLES = 24
GRASS_SET = "Assets/_Project/Art/Textures/Grass004/Grass004"
ROW = (("WallFootA_200", -3.0), ("WallFootB_200", -1.0), ("WallFootB_200", 1.0), ("WallFootA_200", 3.0))
LITTER_GRID = ("LitterPlasterA", "LitterPlasterB", "LitterBrickA", "LitterBrickB",
               "LitterLeavesA", "LitterLeavesB", "LitterLeavesC", "LitterLeavesCorner")


# StartHouseLooks' tints (sRGB) over weathered_grime, so the preview shows these slots as the game draws them.
GAME_TINTS = {"RoofTile": (0.46, 0.3, 0.22), "RoofTileChannel": (0.37, 0.24, 0.17), "Mortar": (0.42, 0.4, 0.37),
              "LitterPlaster": (0.8, 0.79, 0.76), "PlasterEdge": (0.78, 0.77, 0.74)}
LEAF_GAME_TINT = (1.0, 0.93, 0.85)
BRICK_SCAN = "Assets/_Project/Art/Textures/red_brick/red_brick_albedo.jpg"
BRICK_METRES = 1.4
GRIME = "Assets/_Project/Art/Textures/weathered_grime/weathered_grime_albedo.jpg"


def linear(colour):
    return tuple(c ** 2.2 for c in colour)


def game_looks():
    image = bpy.data.images.load(str(Path(GRIME).resolve()))
    looks = {name: (image, tint, 1.0) for name, tint in GAME_TINTS.items()}
    looks["Brick"] = (bpy.data.images.load(str(Path(BRICK_SCAN).resolve())), (0.62, 0.64, 0.66), BRICK_METRES)
    for name, (image, tint, metres) in looks.items():
        material = bpy.data.materials.get(name)
        if material is None:
            continue
        nodes, links = material.node_tree.nodes, material.node_tree.links
        nodes.clear()
        output = nodes.new("ShaderNodeOutputMaterial")
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Roughness"].default_value = 0.85
        coords = nodes.new("ShaderNodeTexCoord")
        texture = nodes.new("ShaderNodeTexImage")
        texture.image, texture.projection = image, "BOX"
        mapping = nodes.new("ShaderNodeMapping")
        mapping.inputs["Scale"].default_value = (1 / metres,) * 3
        mix = nodes.new("ShaderNodeMix")
        mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["A"].default_value = (*linear(tint), 1.0)
        links.new(coords.outputs["Object"], mapping.inputs["Vector"])
        links.new(mapping.outputs["Vector"], texture.inputs["Vector"])
        links.new(texture.outputs["Color"], mix.inputs["B"])
        links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    leaf = bpy.data.materials["LitterLeaf"].node_tree.nodes
    next(n for n in leaf if n.type == "MIX").inputs["A"].default_value = (*linear(LEAF_GAME_TINT), 1.0)


def place(model, position, turn=0.0):
    copy = model.copy()
    copy.location = position
    copy.rotation_euler = (0.0, 0.0, turn)
    bpy.context.collection.objects.link(copy)
    return copy


def box(name, low, high, slot):
    mesh = SlotMesh()
    corners = [Vector((x, y, z)) for z in (low[2], high[2]) for y in (low[1], high[1]) for x in (low[0], high[0])]
    for ids in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
        mesh.poly([corners[i] for i in ids], slot)
    return mesh.to_object(name)


def meadow():
    material = bpy.data.materials.new("Meadow")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    coords = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (0.5, 0.5, 0.5)
    links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(Path(f"{GRASS_SET}_albedo.jpg").resolve()))
    links.new(mapping.outputs["Vector"], albedo.inputs["Vector"])
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, MEADOW_HEIGHT))
    plane = bpy.context.active_object
    plane.data.materials.append(material)
    return plane


def board_floor(centre, size):
    """Grey boards running along X, with a dark joint between them."""
    mesh = SlotMesh()
    x0, x1 = centre[0] - size[0] / 2, centre[0] + size[0] / 2
    y = centre[1] - size[1] / 2
    board = 0
    while y < centre[1] + size[1] / 2:
        top = y + 0.155
        shift = board * 0.37
        points = [(x0, y, 0.0), (x1, y, 0.0), (x1, top, 0.0), (x0, top, 0.0)]
        mesh.poly(points, "GreyBoards", [(p[1] - y + shift, p[0] + shift * 3) for p in points])
        y = top + 0.008
        board += 1
    floor = mesh.to_object("Boards")
    under = box("Under", (x0, centre[1] - size[1] / 2, -0.05), (x1, centre[1] + size[1] / 2, -0.004), "WallCut")
    return floor, under


def camera_at(target, distance, pitch, azimuth, fov):
    pitch, azimuth = math.radians(pitch), math.radians(azimuth)
    offset = Vector((math.sin(azimuth) * math.cos(pitch), -math.cos(azimuth) * math.cos(pitch), math.sin(pitch)))
    camera = bpy.context.scene.camera
    camera.location = Vector(target) + offset * distance
    camera.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()
    camera.data.sensor_fit = "HORIZONTAL"
    camera.data.angle = math.radians(fov)


def shot(folder, name, size):
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str((folder / f"{name}.png").resolve())
    bpy.ops.render.render(write_still=True)


def setup():
    setup_render_scene()
    scene = bpy.context.scene
    scene.cycles.samples = SAMPLES
    scene.cycles.transparent_max_bounces = 32
    preferences = bpy.context.preferences.addons["cycles"].preferences
    for backend in ("OPTIX", "CUDA", "HIP"):
        try:
            preferences.compute_device_type = backend
        except TypeError:
            continue
        preferences.get_devices()
        if any(device.type == backend for device in preferences.devices):
            for device in preferences.devices:
                device.use = True
            scene.cycles.device = "GPU"
            break
    sun = next(o for o in scene.objects if o.type == "LIGHT")
    sun.data.energy = 2.6
    sun.data.angle = math.radians(25)


def wall_foot_scene(models):
    parts = [meadow(),
             box("Wall", (-4.0, 0.0, -0.1), (-1.4, 0.2, 2.6), "Brick"),
             box("WallBelow", (-1.4, 0.0, -0.1), (0.1, 0.2, 0.9), "Brick"),
             box("Sill", (-1.45, -0.05, 0.9), (0.15, 0.2, 0.98), "Stone"),
             box("WallAbove", (-1.4, 0.0, 2.3), (0.1, 0.2, 2.6), "Brick"),
             box("WallRight", (0.1, 0.0, -0.1), (4.0, 0.2, 2.6), "Brick"),
             box("Side", (3.8, 0.2, -0.1), (4.0, 3.0, 2.6), "Brick")]
    parts += [place(models[name], (x, 0.0, 0.0)) for name, x in ROW]
    parts.append(place(models["WallFootCorner"], (4.0, 0.0, 0.0)))
    parts.append(place(models["WallFootA_200"], (4.0, 1.0, 0.0), math.pi / 2))
    return parts


def room_scene(models):
    """A 5 x 4 m room corner with every litter piece along its two walls."""
    floor, under = board_floor((10.0, -2.0), (5.0, 4.0))
    parts = [floor, under, box("Back", (7.5, 0.0, 0.0), (12.5, 0.2, 1.8), "RoomPaintBack"),
             box("Left", (7.3, -4.0, 0.0), (7.5, 0.2, 1.8), "RoomPaintBack")]
    parts.append(place(models["LitterLeavesCorner"], (7.75, -0.25, 0.0)))
    for name, x in (("LitterLeavesA", 8.6), ("LitterPlasterA", 9.75), ("LitterLeavesB", 10.85),
                    ("LitterBrickA", 11.9)):
        parts.append(place(models[name], (x, -0.2, 0.0)))
    for name, y in (("LitterPlasterB", -1.15), ("LitterLeavesC", -2.3), ("LitterBrickB", -3.4)):
        parts.append(place(models[name], (7.7, y, 0.0), math.pi / 2))
    return parts


def remove(parts):
    for part in parts:
        bpy.data.objects.remove(part)


def render(models, folder):
    folder.mkdir(parents=True, exist_ok=True)
    setup()
    game_looks()
    for model in models.values():
        model.hide_render = True

    parts = wall_foot_scene(models)
    for part in parts:
        part.hide_render = False
    camera_at((0.6, -0.3, 0.5), 15.0, 48.0, 22.0, 40.0)
    shot(folder, "wallfoot_15m", (1600, 1000))
    camera_at((0.6, -0.3, 0.5), 30.0, 52.0, 25.0, 40.0)
    shot(folder, "wallfoot_30m", (1600, 1000))
    camera_at((2.8, -0.3, 0.2), 6.0, 38.0, 30.0, 45.0)
    shot(folder, "wallfoot_corner_close", (1200, 800))
    camera_at((-1.2, -0.4, 0.3), 6.0, 20.0, -12.0, 45.0)
    shot(folder, "wallfoot_low_close", (1200, 800))
    remove(parts)

    for k, name in enumerate(LITTER_GRID):
        floor, under = board_floor((0.0, 0.0), (2.4, 1.6))
        is_corner = name == "LitterLeavesCorner"
        parts = [floor, under, box("Back", (-1.2, 0.2, 0.0), (1.2, 0.3, 0.35), "RoomPaintBack")
                 if not is_corner else box("Back", (-0.35, 0.25, 0.0), (0.8, 0.35, 0.35), "RoomPaintBack")]
        if is_corner:
            parts.append(box("Side", (-0.35, -0.8, 0.0), (-0.25, 0.25, 0.35), "RoomPaintBack"))
        piece = place(models[name], (0.0, 0.0, 0.0))
        piece.hide_render = False
        parts.append(piece)
        camera_at((0.0, -0.02, 0.03), 9.0, 55.0, 12.0, 9.6 if not is_corner else 6.0)
        shot(folder, f"litter_{k}_{name}", (640, 400))
        remove(parts)

    parts = room_scene(models)
    for part in parts:
        part.hide_render = False
    camera_at((9.9, -1.7, 0.0), 9.0, 52.0, 28.0, 38.0)
    shot(folder, "room_9m", (1600, 1000))
    remove(parts)
