"""One contact sheet of the cover pieces (build_cover_pieces.py): close from both sides, and from the RTS camera at
12, 30 and 45 m as the game's 1080p screen shows it, with the placeholder cube they replace for scale.

The sheet, top to bottom: close front, close back, then 12 m, 30 m (enlarged three times) and 45 m (enlarged
four times) side by side."""
import math
from pathlib import Path

import bpy
import numpy
from mathutils import Vector

import canal_kit

COLUMNS = 3
SPACING = (1.75, 1.3)
OLD_CUBE = (1.2, 0.35, 0.5)  # CoverPointView's placeholder
# Unity's sRGB tints and tile sizes (CanalTownModelAssets), so the pictures are as dark as the game's slots.
UNITY_LOOKS = {"StoneGrime": ((0.7, 0.65, 0.56), "beige_wall_001", 2.0),
               # A flat grey-brown in place of the weathered rock scan Unity gives this slot.
               "RuinStone": ((0.43, 0.4, 0.35), None, 0.0),
               "Soil": ((0.9, 0.85, 0.8), "farm_soil", 2.0), "Grass": ((0.9, 0.9, 0.82), "Grass004", 2.5),
               "Moss": ((0.3, 0.32, 0.17), None, 0.0)}
GROUND_COLOUR = (0.16, 0.15, 0.125)
GAME_PITCH = math.radians(50)
GAME_VERTICAL_FOV = math.radians(60)
GAME_SCREEN = (1920, 1080)
SHEET_BACKGROUND = 0.08
# name, distance, yaw, pitch, the part of the frame kept (width, height in pixels), enlargement
VIEWS = (("close front", 12.0, 0.0, 34.0, (1500, 830), 1),
         ("close back", 12.0, 180.0, 34.0, (1500, 830), 1),
         ("game 12 m", 12.0, 25.0, 50.0, (560, 320), 1),
         ("game 30 m", 30.0, 25.0, 50.0, (240, 140), 3),
         ("game 45 m", 45.0, 25.0, 50.0, (160, 96), 4))
CLOSE_VERTICAL_FOV = math.radians(24)


def render(pieces, folder):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    for name, look in UNITY_LOOKS.items():
        use_unity_look(name, *look)
    lay_out(pieces)
    camera = set_up_scene()
    shots = [shoot(camera, folder, view) for view in VIEWS]
    save_sheet(shots, folder / "cover_pieces_sheet.png")


def use_unity_look(name, tint, textures, metres):
    old = bpy.data.materials.get(name)
    if old is None:
        return
    colour = [channel ** 2.2 for channel in tint]
    old.node_tree.nodes.clear()
    tree = old.node_tree
    output = tree.nodes.new("ShaderNodeOutputMaterial")
    bsdf = tree.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.name = "Principled BSDF"
    bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    tree.links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    if textures is not None:
        canal_kit.add_box_projected_texture(old, textures, metres)


def lay_out(pieces):
    rows = math.ceil((len(pieces) + 1) / COLUMNS)
    bpy.ops.mesh.primitive_cube_add(size=1)
    cube = bpy.context.active_object
    cube.scale = OLD_CUBE
    cube.data.materials.append(bpy.data.materials["Stone"])
    for index, item in enumerate(pieces + [cube]):
        column, row = index % COLUMNS, index // COLUMNS
        item.location = ((column - (COLUMNS - 1) / 2) * SPACING[0], ((rows - 1) / 2 - row) * SPACING[1], 0.0)
    cube.location.z = OLD_CUBE[2] / 2
    cube.location.x = 2.0 * SPACING[0]
    cube.location.y = 0.0


def set_up_scene():
    scene = bpy.context.scene
    ground = bpy.data.materials.new("PreviewGround")
    ground.diffuse_color = (*GROUND_COLOUR, 1.0)
    ground.use_nodes = True
    ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*GROUND_COLOUR, 1.0)
    ground.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    bpy.ops.mesh.primitive_plane_add(size=300)
    bpy.context.active_object.data.materials.append(ground)
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    # Overcast: a weak, wide sun under a bright grey sky.
    sun.data.energy, sun.data.angle = 2.0, math.radians(20)
    sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.57, 0.6, 1.0)
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object
    return scene.camera


def shoot(camera, folder, view):
    name, distance, yaw, pitch, kept, enlarge = view
    scene = bpy.context.scene
    horizontal = Vector((math.sin(math.radians(yaw)), -math.cos(math.radians(yaw)), 0.0))
    direction = horizontal * math.cos(math.radians(pitch)) + Vector((0, 0, math.sin(math.radians(pitch))))
    target = Vector((0.55, 0.0, 0.2))
    camera.location = target + direction * distance
    camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    camera.data.sensor_fit = "VERTICAL"
    if name.startswith("close"):
        # A long lens from 12 m: the close look without moving the camera into the grid.
        camera.data.angle = CLOSE_VERTICAL_FOV * 0.8
        scene.render.resolution_x, scene.render.resolution_y = kept
    else:
        camera.data.angle = GAME_VERTICAL_FOV
        scene.render.resolution_x, scene.render.resolution_y = GAME_SCREEN
    path = folder / f"{name.replace(' ', '_')}.png"
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    return enlarged(cropped(pixels_of(path), kept), enlarge)


def pixels_of(path):
    """The picture as rows of RGBA, bottom row first."""
    image = bpy.data.images.load(str(path))
    width, height = image.size
    pixels = numpy.empty(width * height * 4, dtype=numpy.float32)
    image.pixels.foreach_get(pixels)
    return pixels.reshape(height, width, 4)


def cropped(pixels, size):
    left, bottom = (pixels.shape[1] - size[0]) // 2, (pixels.shape[0] - size[1]) // 2
    return pixels[bottom:bottom + size[1], left:left + size[0]]


def enlarged(pixels, factor):
    return pixels.repeat(factor, axis=0).repeat(factor, axis=1)


def save_sheet(shots, path):
    front, back, *game = shots
    rows = ((front,), (back,), tuple(game))
    width = max(sum(shot.shape[1] for shot in row) for row in rows)
    height = sum(max(shot.shape[0] for shot in row) for row in rows)
    sheet = numpy.full((height, width, 4), SHEET_BACKGROUND, dtype=numpy.float32)
    sheet[..., 3] = 1.0
    top = height
    for row in rows:
        left = 0
        for shot in row:
            sheet[top - shot.shape[0]:top, left:left + shot.shape[1]] = shot
            left += shot.shape[1]
        top -= max(shot.shape[0] for shot in row)
    image = bpy.data.images.new("Sheet", width, height, alpha=True)
    image.pixels.foreach_set(sheet.ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    print(f"Sheet written to {path}")
