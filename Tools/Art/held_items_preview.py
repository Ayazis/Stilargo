"""One sheet for the held items: every model from its right side, from above and from the front, with a red cross on
its origin, under the present Rifle.fbx in the same axes."""
import math

import bpy
from mathutils import Matrix, Vector

from canal_kit import MODEL_ROOT

PRESENT_RIFLE = MODEL_ROOT / "Rifle" / "Rifle.fbx"
# Small things are shown enlarged.
SHOWN_AT = {"HeldPistol": 3.0, "HeldKnife": 3.0, "HeldBandage": 4.0}
# The camera looks along -X, so each view turns its side of the model towards +X.
VIEWS = (Matrix.Identity(4), Matrix.Rotation(math.pi / 2, 4, "Y"), Matrix.Rotation(-math.pi / 2, 4, "Z"))
COLUMNS = (0.0, 1.45, 2.65)  # middle of the side, top and front columns, metres
ROW_GAP = 0.1
MARGIN = 0.12
WIDTH_PIXELS = 1600
CROSS_ARM, CROSS_WIDTH = 0.035, 0.003
LABEL_SIZE = 0.04


def _present_rifle():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(PRESENT_RIFLE.resolve()))
    obj = next(obj for obj in set(bpy.data.objects) - before if obj.type == "MESH")
    bpy.context.view_layer.update()
    obj.data.transform(obj.matrix_world)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.name = "Rifle (present)"
    low, high = _bounds(obj.data, Matrix.Identity(4))
    print(f"PRESENT Rifle: y {low.y:.3f}..{high.y:.3f}, z {low.z:.3f}..{high.z:.3f}")
    return obj


def _bounds(data, matrix):
    points = [matrix @ vertex.co for vertex in data.vertices]
    low = Vector([min(point[axis] for point in points) for axis in range(3)])
    high = Vector([max(point[axis] for point in points) for axis in range(3)])
    return low, high


def _emission(name, colour):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*colour, 1.0)
    material.node_tree.links.new(emission.outputs["Emission"], nodes["Material Output"].inputs["Surface"])
    return material


def _show(data, matrix, name):
    obj = bpy.data.objects.new(name, data)
    obj.matrix_world = matrix
    bpy.context.collection.objects.link(obj)
    return obj


def _cross(origin, material):
    arm, width = CROSS_ARM, CROSS_WIDTH / 2
    for across, up in ((arm, width), (width, arm)):
        data = bpy.data.meshes.new("cross")
        corners = [(2.0, y, z) for y, z in ((-across, -up), (across, -up), (across, up), (-across, up))]
        data.from_pydata(corners, [], [(0, 1, 2, 3)])
        data.materials.append(material)
        _show(data, Matrix.Translation((0.0, origin.y, origin.z)), "cross")


def _label(text, y, z, material):
    curve = bpy.data.curves.new(text, "FONT")
    curve.body, curve.size = text, LABEL_SIZE
    curve.materials.append(material)
    facing = Matrix(((0.0, 0.0, 1.0), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0))).to_4x4()
    _show(curve, Matrix.Translation((2.0, y, z)) @ facing, text)


def _lay_row(source, top, materials):
    """Places the three views of one model below `top` and returns the row's bottom."""
    scale = SHOWN_AT.get(source.name, 1.0)
    matrices = [view @ Matrix.Scale(scale, 4) for view in VIEWS]
    spans = [_bounds(source.data, matrix) for matrix in matrices]
    above = max(high.z for _, high in spans)
    below = min(low.z for low, _ in spans)
    origin_height = top - LABEL_SIZE * 1.5 - above
    for column, matrix, (low, high) in zip(COLUMNS, matrices, spans):
        origin = Vector((0.0, column - (low.y + high.y) / 2, origin_height))
        _show(source.data, Matrix.Translation(origin) @ matrix, f"{source.name} view")
        _cross(origin, materials["cross"])
    _label(f"{source.name}  x{scale:g}   side | top | front", -0.65, top - LABEL_SIZE, materials["ink"])
    return origin_height + below - ROW_GAP


def _light(scene):
    world = bpy.data.worlds.new("sheet")
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.32, 0.34, 0.37, 1.0)
    background.inputs["Strength"].default_value = 1.3
    scene.world = world
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy = 2.5
    _show(sun, Matrix.Rotation(math.radians(55), 4, "Y") @ Matrix.Rotation(math.radians(25), 4, "X"), "sun")


def _camera(scene, bottom):
    left, right = -0.68, COLUMNS[-1] + 0.3
    width, height = right - left + MARGIN, -bottom + MARGIN
    camera = bpy.data.cameras.new("sheet")
    camera.type, camera.ortho_scale = "ORTHO", max(width, height)
    facing = Matrix(((0.0, 0.0, 1.0), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0))).to_4x4()
    scene.camera = _show(camera, Matrix.Translation((10.0, (left + right) / 2, bottom / 2)) @ facing, "camera")
    scene.render.resolution_x = WIDTH_PIXELS
    scene.render.resolution_y = int(WIDTH_PIXELS * height / width)


def render(folder, objects):
    sources = [_present_rifle(), *objects]
    for obj in sources:
        obj.hide_render = True
    materials = {"cross": _emission("cross", (1.0, 0.02, 0.02)), "ink": _emission("ink", (0.9, 0.9, 0.9))}
    scene = bpy.context.scene
    top = 0.0
    for source in sources:
        top = _lay_row(source, top, materials)
    _light(scene)
    _camera(scene, top)
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = str((folder / "held_items.png").resolve())
    bpy.ops.render.render(write_still=True)
    print(f"SHEET {scene.render.filepath}")
