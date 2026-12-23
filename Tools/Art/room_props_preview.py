"""Previews of the room props (build_room_props.py), shaded as the game shades their slots and through their own UVs:
each prop alone from the indoor camera's angle, and a living room and a kitchen on grey boards from 9 m."""
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

from canal_kit import TEXTURE_ROOT, UV_LAYER

# The looks of StartHouseLooks.cs: (sRGB tint, texture set, metres per tile, roughness).
GAME_LOOKS = {
    "GreyWood": ((0.93, 0.92, 0.9), "grey_boards", 1.5, None),
    "GreyWoodDark": ((0.7, 0.69, 0.68), "grey_boards", 1.5, None),
    "GreyBoards": ((1.0, 1.0, 1.0), "grey_boards", 1.5, None),
    "RustedMetal": ((1.0, 1.0, 1.0), "rusty_metal_04", 1.0, None),
    "CastIron": ((0.68, 0.66, 0.66), "rusty_metal_04", 1.0, None),
    "ChippedEnamel": ((0.8, 0.8, 0.77), "PaintedMetal012", 1.0, None),
    "KitchenTile": ((0.85, 0.81, 0.74), "Tiles133D", 1.0, None),
    "LitterPlaster": ((0.8, 0.79, 0.76), "worn_plaster_wall", 3.0, None),
    "RoomPaintFront": ((0.7, 0.69, 0.63), "room_paint", 3.0, None),
    "FadedPlastic": ((0.36, 0.34, 0.31), None, 0.0, 0.7),
    "DarkGlass": ((0.03, 0.03, 0.035), None, 0.0, 0.3),
    "Ceramic": ((0.76, 0.75, 0.71), None, 0.0, 0.5),
    "Shade": ((0.06, 0.05, 0.04), None, 0.0, 0.95),
}
PITCH = math.radians(55)
GAME_DISTANCE = 9.0
GAME_FOV = math.radians(40)
CLOSE_FOV = math.radians(24)
# Model: (x, y, yaw) in its room; the wall's face is at y = 0 and backs of footprints stand against it.
ROOMS = {
    "living": {"Stove": (-1.7, -0.25, 0), "Armchair": (-0.9, -1.55, 28), "Television": (1.55, -0.34, -24),
               "Radiator": (0.15, -0.09, 0), "LoosePlanks": (0.55, -1.5, -14), "Toolbox": (-0.55, -0.55, 18),
               "BedsideTable": (2.15, -1.1, 0), "BedSingle": (-3.1, -1.0, 0), "BedDouble": (3.35, -1.0, 0)},
    "kitchen": {"KitchenCounter": (-1.55, -0.275, 0), "Cooker": (-0.45, -0.325, 0), "Fridge": (0.25, -0.31, 0),
                "TableSet": (1.55, -0.65, 0), "ChairFallen": (0.3, -1.45, 25), "BedsideTable": (-1.9, -1.4, 30)},
}


def render_all(folder, models):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    _apply_looks()
    _stage()
    for name, obj in models.items():
        _show(models, {name: (0.0, 0.0, 0.0)})
        _frame_alone(folder / f"{name}.png", obj)
    for room, layout in ROOMS.items():
        _show(models, {name: (x, y, yaw) for name, (x, y, yaw) in layout.items()})
        width = 1800 if room == "living" else 1400
        _render(folder / f"group_{room}.png", Vector((0.1, -0.8, 0.35)), GAME_DISTANCE, GAME_FOV, (width, 900))
    _show(models, {})


def _linear(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def _apply_looks():
    for name, (tint, texture_set, metres, roughness) in GAME_LOOKS.items():
        folder = TEXTURE_ROOT / texture_set if texture_set else None
        maps = [folder / f"{texture_set}_{kind}" for kind in ("albedo.jpg", "normal.jpg", "mask.png")] if folder else None
        _shade(bpy.data.materials[name], maps, tuple(map(_linear, tint)), metres or 1.0, roughness)
    for material in bpy.data.materials:
        if material.name.startswith("Scan"):
            folder = TEXTURE_ROOT / material.name
            maps = [folder / f"{material.name}_{kind}" for kind in ("albedo.jpg", "normal.jpg", "mask.png")]
            if maps[0].exists():
                _shade(material, maps, (1.0, 1.0, 1.0), 1.0, None)


def _shade(material, maps, tint, metres, roughness):
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*tint, 1.0)
    if roughness is not None:
        bsdf.inputs["Roughness"].default_value = roughness
    if maps is None:
        return
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = UV_LAYER
    scale = nodes.new("ShaderNodeMapping")
    scale.inputs["Scale"].default_value = (1 / metres,) * 3
    links.new(uv.outputs["UV"], scale.inputs["Vector"])
    textures = []
    for path, data in zip(maps, (False, True, True)):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(path.resolve()), check_existing=True)
        if data:
            node.image.colorspace_settings.name = "Non-Color"
        links.new(scale.outputs["Vector"], node.inputs["Vector"])
        textures.append(node)
    albedo, normal, mask = textures
    mix = nodes.new("ShaderNodeMix")
    mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
    mix.inputs["Factor"].default_value = 1.0
    mix.inputs["A"].default_value = (*tint, 1.0)
    links.new(albedo.outputs["Color"], mix.inputs["B"])
    links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    bump = nodes.new("ShaderNodeNormalMap")
    links.new(normal.outputs["Color"], bump.inputs["Color"])
    links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    links.new(mask.outputs["Alpha"], rough.inputs[1])
    links.new(rough.outputs["Value"], bsdf.inputs["Roughness"])
    split = nodes.new("ShaderNodeSeparateColor")
    links.new(mask.outputs["Color"], split.inputs["Color"])
    links.new(split.outputs["Red"], bsdf.inputs["Metallic"])
    mask.image.alpha_mode = "CHANNEL_PACKED"


def _stage():
    """Grey boards and a painted wall under a soft overcast sky."""
    boards = bpy.data.materials["GreyBoards"]
    for i in range(-30, 30):
        _ground_board(boards, i * 0.14, (i * 0.87) % 3.0)
    wall = bpy.data.materials["RoomPaintFront"]
    _quad("Wall", [(-6, 0, 0), (6, 0, 0), (6, 0, 2.6), (-6, 0, 2.6)], wall)
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    sun.data.energy = 2.6
    sun.data.angle = math.radians(12)
    sun.data.color = (1.0, 0.97, 0.93)
    sun.rotation_euler = (math.radians(38), 0, math.radians(-32))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.5, 0.53, 0.56, 1)
    background.inputs["Strength"].default_value = 1.1
    scene = bpy.context.scene
    scene.world = world
    scene.render.engine = "CYCLES"
    _use_graphics_card(scene)
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object


def _use_graphics_card(scene):
    preferences = bpy.context.preferences.addons["cycles"].preferences
    preferences.compute_device_type = "OPTIX"
    preferences.get_devices()
    for device in preferences.devices:
        device.use = device.type == "OPTIX"
    scene.cycles.device = "GPU"


def _ground_board(material, y, offset):
    """One 0.14 m floor board running along X, just under z = 0."""
    x0, x1 = -6.0, 6.0
    obj = _quad("Board", [(x0, y - 2.8, -0.001), (x1, y - 2.8, -0.001), (x1, y - 2.8 + 0.135, -0.001),
                          (x0, y - 2.8 + 0.135, -0.001)], material)
    layer = obj.data.uv_layers[0].data
    for loop, uv in zip(layer, ((offset, x0), (offset, x1), (offset + 0.135, x1), (offset + 0.135, x0))):
        loop.uv = uv


def _quad(name, corners, material):
    data = bpy.data.meshes.new(name)
    data.from_pydata(corners, [], [(0, 1, 2, 3)])
    layer = data.uv_layers.new(name=UV_LAYER)
    for loop, corner in zip(layer.data, corners):
        loop.uv = (corner[0], corner[1] + corner[2])
    data.materials.append(material)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def _show(models, layout):
    for name, obj in models.items():
        obj.hide_render = name not in layout
        x, y, yaw = layout.get(name, (0.0, 0.0, 0.0))
        obj.matrix_world = Matrix.Translation((x, y, 0.0)) @ Matrix.Rotation(math.radians(yaw), 4, "Z")
    for obj in bpy.data.objects:
        if obj.name == "Wall":
            # A prop alone stands free on the floor, a little before the wall.
            alone = len(layout) == 1
            back = max((models[name].dimensions.y / 2 for name in layout), default=0.0)
            obj.location.y = back + 0.005 if alone else 0.0
    bpy.context.view_layer.update()


def _frame_alone(path, obj):
    corners = [Vector(corner) for corner in obj.bound_box]
    low = Vector([min(c[a] for c in corners) for a in range(3)])
    high = Vector([max(c[a] for c in corners) for a in range(3)])
    centre = (low + high) / 2
    radius = (high - low).length / 2
    distance = radius / math.sin(CLOSE_FOV / 2) * 0.92
    _render(path, centre, distance, CLOSE_FOV, (800, 800), yaw=math.radians(-28))


def _render(path, target, distance, fov, size, yaw=0.0):
    scene = bpy.context.scene
    camera = scene.camera
    direction = Matrix.Rotation(yaw, 3, "Z") @ Vector((0, -math.cos(PITCH), math.sin(PITCH)))
    camera.location = target + direction * distance
    camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    camera.data.sensor_fit = "VERTICAL"
    camera.data.angle_y = fov
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
