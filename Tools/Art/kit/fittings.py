"""Things fixed to a facade: a wall lantern on its bracket, a house-number plaque and its raised lettering."""
import math

import bpy
from mathutils import Vector

from kit.materials import MATERIAL_INDEX
from kit.mesh import add_material_slots

LETTER_SIZE = 0.17
LETTER_DEPTH = 0.004


def build_lantern(mesh, side, s, bracket_h):
    """An iron lantern with a glowing glass box, hung from a wall bracket at (s, bracket_h) on the facade."""
    mesh.cylinder(side.point(s, bracket_h, 0.0), side.point(s, bracket_h, 0.35), 0.018, "Iron", segments=6)
    mesh.cylinder(side.point(s, bracket_h - 0.25, 0.0), side.point(s, bracket_h, 0.25), 0.014, "Iron", segments=6)
    side.box(mesh, s, bracket_h - 0.03, 0.02, (0.1, 0.3, 0.04), "Iron")
    lamp = side.point(s, bracket_h - 0.25, 0.38)
    mesh.box(lamp, (0.2, 0.2, 0.3), "LampGlow")
    for dx in (-0.1, 0.1):
        for dy in (-0.1, 0.1):
            mesh.cylinder(lamp + Vector((dx, dy, -0.16)), lamp + Vector((dx, dy, 0.16)), 0.012, "Iron", segments=4)
    mesh.box(lamp + Vector((0, 0, -0.18)), (0.24, 0.24, 0.05), "Iron")
    mesh.cylinder(lamp + Vector((0, 0, 0.16)), lamp + Vector((0, 0, 0.3)), 0.16, "Iron", segments=8)
    mesh.sphere(lamp + Vector((0, 0, 0.34)), 0.04, "Iron")


def build_plaque(mesh, side, s, h, d=0.0):
    """An enamel plaque in an iron frame centred at (s, h), standing off the wall face at d; returns where its
    lettering goes."""
    side.box(mesh, s, h, d + 0.03, (0.36, 0.28, 0.03), "Iron")
    side.box(mesh, s, h, d + 0.035, (0.32, 0.24, 0.03), "Plaque")
    return side.point(s, h, d + 0.055)


def build_lettering(text, position, facing, size=LETTER_SIZE):
    """`text` as real extruded letters `size` tall at `position`, facing along `facing` (a horizontal direction), in
    iron."""
    curve = bpy.data.curves.new("Lettering", "FONT")
    curve.body = text
    curve.size = size
    curve.extrude = LETTER_DEPTH
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    letters = bpy.data.objects.new("Lettering", curve)
    bpy.context.collection.objects.link(letters)
    letters.rotation_euler = (math.radians(90), 0, math.atan2(facing.y, facing.x) + math.radians(90))
    letters.location = position
    bpy.context.view_layer.update()
    evaluated = letters.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = bpy.data.meshes.new_from_object(evaluated)
    mesh.transform(letters.matrix_world)
    bpy.data.objects.remove(letters)
    obj = bpy.data.objects.new("LetteringMesh", mesh)
    bpy.context.collection.objects.link(obj)
    add_material_slots(obj)
    for polygon in mesh.polygons:
        polygon.material_index = MATERIAL_INDEX["Iron"]
    return obj
