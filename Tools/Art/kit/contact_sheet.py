"""One labelled contact sheet of a package's models: each from the 55 degree game camera and from low down, on neutral
ground under an overcast sky. At most 1600 px wide."""
import math
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

from kit.furniture import triangle_count
from kit.scan_sheets import read, write

SHEET_WIDTH = 1600
FEW_MODELS = 8  # up to here two models share a row, beyond it three
PITCHES = (55.0, 20.0)  # degrees looking down
YAW = 28.0  # degrees off the front
FOV = math.radians(28)
ASPECT = 0.75
SAMPLES = 24
GROUND = (0.16, 0.15, 0.125)
SKY = (0.62, 0.66, 0.72)
PREVIEW_MOSS = (0.065, 0.085, 0.025)  # Unity's moss scan is this dark; the slot's flat colour is not
EMPTY = 0.45


def contact_sheet(folder, title, models):
    """Renders <folder>/<title>.png with one pair of views per model in `models` ({name: object})."""
    folder = folder.resolve()
    folder.mkdir(parents=True, exist_ok=True)
    per_row = 2 if len(models) <= FEW_MODELS else 3
    cell = SHEET_WIDTH // (per_row * len(PITCHES))
    size = (cell, int(cell * ASPECT))
    scene, camera, label = _stage(size)
    _darken_moss()
    rows = math.ceil(len(models) / per_row)
    sheet = np.full((rows * size[1], per_row * len(PITCHES) * cell, 3), EMPTY, dtype=np.float32)
    for obj in models.values():
        obj.hide_render = True
    scratch = Path(tempfile.mkdtemp()) / "view.png"
    for index, (name, obj) in enumerate(models.items()):
        obj.hide_render = False
        low, high = (Vector([pick(v.co[a] for v in obj.data.vertices) for a in range(3)]) for pick in (min, max))
        extent = high - low
        label.data.body = f"{name}\n{extent.x:.2f} x {extent.y:.2f} x {extent.z:.2f} m, {triangle_count(obj)} tris"
        row, column = divmod(index, per_row)
        for view, pitch in enumerate(PITCHES):
            label.hide_render = view > 0
            _aim(camera, low, high, pitch)
            scene.render.filepath = str(scratch)
            bpy.ops.render.render(write_still=True)
            # Image rows run bottom up, so the first model goes in the last rows.
            top = (rows - 1 - row) * size[1]
            left = (column * len(PITCHES) + view) * cell
            sheet[top:top + size[1], left:left + cell] = read(scratch)[..., :3]
        sheet[top:top + size[1], column * len(PITCHES) * cell:][:, :2] = 1.0
        obj.hide_render = True
    path = folder / f"{title}.png"
    write(path, sheet)
    for obj in models.values():
        obj.hide_render = False
    print(f"CONTACT SHEET {path}")


def _darken_moss():
    moss = bpy.data.materials["Moss"].node_tree.nodes.get("Principled BSDF")
    moss.inputs["Base Color"].default_value = (*PREVIEW_MOSS, 1.0)


def _stage(size):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = "PNG"
    scene.eevee.taa_render_samples = SAMPLES
    world = bpy.data.worlds.new("overcast")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (*SKY, 1.0)
    background.inputs["Strength"].default_value = 0.9
    scene.world = world
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 2.2
    sun.data.angle = math.radians(25)
    sun.rotation_euler = (math.radians(42), math.radians(-28), 0.0)
    scene.collection.objects.link(sun)
    _ground(scene)
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.data.sensor_fit = "VERTICAL"
    camera.data.angle = FOV
    scene.collection.objects.link(camera)
    scene.camera = camera
    return scene, camera, _label(scene, camera)


def _ground(scene):
    data = bpy.data.meshes.new("ground")
    data.from_pydata([(-40, -40, -0.001), (40, -40, -0.001), (40, 40, -0.001), (-40, 40, -0.001)], [], [(0, 1, 2, 3)])
    material = bpy.data.materials.new("preview_ground")
    material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*GROUND, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.95
    data.materials.append(material)
    scene.collection.objects.link(bpy.data.objects.new("ground", data))


def _label(scene, camera):
    """White text fixed to the camera's lower left corner."""
    text = bpy.data.objects.new("label", bpy.data.curves.new("label", "FONT"))
    material = bpy.data.materials.new("preview_label")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    glow = nodes.new("ShaderNodeEmission")
    glow.inputs["Strength"].default_value = 1.0
    material.node_tree.links.new(glow.outputs["Emission"], nodes.get("Material Output").inputs["Surface"])
    text.data.materials.append(material)
    half = math.tan(FOV / 2)
    text.data.size = half * 0.13
    text.parent = camera
    text.visible_shadow = False
    text.location = (-half / ASPECT * 0.96, -half * 0.8, -1.0)
    scene.collection.objects.link(text)
    return text


def _aim(camera, low, high, pitch):
    centre = (low + high) / 2
    radius = (high - low).length / 2
    distance = radius / math.sin(FOV / 2) * 0.93
    turn = Matrix.Rotation(math.radians(YAW), 3, "Z") @ Matrix.Rotation(math.radians(-pitch), 3, "X")
    camera.location = centre + turn @ Vector((0.0, -distance, 0.0))
    camera.rotation_euler = (math.radians(90.0 - pitch), 0.0, math.radians(YAW))
