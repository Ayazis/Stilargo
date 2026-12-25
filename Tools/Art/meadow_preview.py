"""Review renders of the meadow tiles (build_meadow.py): fields of random tiles seen like the game camera sees them."""
import math
import random

import bpy
from mathutils import Vector

ALPHA_CUTOFF = 0.45
CAMERA_PITCH = math.radians(55)  # below the horizon
VERTICAL_FIELD_OF_VIEW = math.radians(35)
RESOLUTION = (1280, 720)
SAMPLES = 24
TILE = 1.6
FIELD_TILES = 8  # per side: 12.8 m
PATCH_TILES = 3  # per side of a single-type patch
PATCH_GAP = 0.7
GROUND_COLOUR = (0.055, 0.048, 0.028, 1.0)
SUN_STRENGTH = 3.0
SKY_COLOUR = (0.36, 0.43, 0.56, 1.0)
SKY_STRENGTH = 0.9
# (file name, LOD, camera distance in metres) of the mixed field.
FIELD_VIEWS = (("lod0_04m", 0, 4.0), ("lod0_15m", 0, 15.0), ("lod0_35m", 0, 35.0), ("lod1_35m", 1, 35.0),
               ("lod2_35m", 2, 35.0), ("lod2_60m", 2, 60.0))


def keep_normals_on_back_faces(material, bsdf):
    """Cycles turns the normal of a back face away from the camera; the game keeps the meadow's upward normals."""
    nodes, links = material.node_tree.nodes, material.node_tree.links
    geometry = nodes.new("ShaderNodeNewGeometry")
    sign = nodes.new("ShaderNodeMath")
    sign.operation = "MULTIPLY_ADD"
    sign.inputs[1].default_value = -2.0
    sign.inputs[2].default_value = 1.0
    links.new(geometry.outputs["Backfacing"], sign.inputs[0])
    kept = nodes.new("ShaderNodeVectorMath")
    kept.operation = "SCALE"
    links.new(geometry.outputs["Normal"], kept.inputs[0])
    links.new(sign.outputs["Value"], kept.inputs["Scale"])
    links.new(kept.outputs["Vector"], bsdf.inputs["Normal"])


def setup_scene():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = True
    scene.cycles.transparent_max_bounces = 64
    scene.render.resolution_x, scene.render.resolution_y = RESOLUTION
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = SKY_COLOUR
    background.inputs["Strength"].default_value = SKY_STRENGTH
    scene.world = world
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = SUN_STRENGTH
    sun.color = (1.0, 0.94, 0.85)
    sun.angle = math.radians(3)
    light = bpy.data.objects.new("Sun", sun)
    light.rotation_euler = (math.radians(48), 0.0, math.radians(35))
    scene.collection.objects.link(light)
    add_ground()
    camera = bpy.data.cameras.new("Game")
    camera.sensor_fit = "VERTICAL"
    camera.angle_y = VERTICAL_FIELD_OF_VIEW
    scene.camera = bpy.data.objects.new("Game", camera)
    scene.collection.objects.link(scene.camera)


def add_ground():
    mesh = bpy.data.meshes.new("Ground")
    mesh.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)])
    material = bpy.data.materials.new("Soil")
    material.use_nodes = True
    material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = GROUND_COLOUR
    material.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.95
    mesh.materials.append(material)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new("Ground", mesh))


def place(source, position, turn, placed):
    copy = bpy.data.objects.new("Placed", source.data)
    copy.location = position
    copy.rotation_euler.z = turn
    bpy.context.scene.collection.objects.link(copy)
    placed.append(copy)


def mixed_field(tiles, lod, placed):
    """Random tiles in quarter turns on the plain 1.6 m grid: what a seam or a repeat would show on."""
    rng = random.Random(3)
    names = sorted(tiles)
    start = -TILE * (FIELD_TILES - 1) / 2
    for i in range(FIELD_TILES):
        for j in range(FIELD_TILES):
            name = rng.choice(names)
            position = (start + i * TILE, start + j * TILE, 0.0)
            place(tiles[name][lod], position, rng.randrange(4) * math.pi / 2, placed)


def patches(tiles, lod, placed):
    """One patch per tile type, left to right in name order."""
    rng = random.Random(8)
    width = PATCH_TILES * TILE + PATCH_GAP
    names = sorted(tiles)
    for index, name in enumerate(names):
        centre = (index - (len(names) - 1) / 2) * width
        for i in range(PATCH_TILES):
            for j in range(PATCH_TILES):
                offset = Vector((i - 1, j - 1, 0)) * TILE
                place(tiles[name][lod], Vector((centre, 0, 0)) + offset, rng.randrange(4) * math.pi / 2, placed)


def aim(distance, target):
    camera = bpy.context.scene.camera
    camera.location = target + Vector((0.0, -math.cos(CAMERA_PITCH), math.sin(CAMERA_PITCH))) * distance
    camera.rotation_euler = (math.pi / 2 - CAMERA_PITCH, 0.0, 0.0)


def shoot(path, fill, distance, target):
    placed = []
    fill(placed)
    aim(distance, target)
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    for obj in placed:
        bpy.data.objects.remove(obj)


def render_previews(tiles, folder):
    folder.mkdir(parents=True, exist_ok=True)
    for objects in tiles.values():
        for obj in objects:
            obj.hide_render = True
    setup_scene()
    ground = Vector((0.0, 0.0, 0.25))
    for name, lod, distance in FIELD_VIEWS:
        shoot(folder / f"field_{name}.png", lambda placed: mixed_field(tiles, lod, placed), distance, ground)
    shoot(folder / "types_wide.png", lambda placed: patches(tiles, 0, placed), 24.0, ground)
    for index, name in enumerate(sorted(tiles)):
        shoot(folder / f"type_{name}.png", lambda placed: patches({name: tiles[name]}, 0, placed), 6.5, ground)
    print(f"Previews written to {folder}")
