"""Things fixed to a facade or standing in front of it: a wall lantern on its bracket, a house-number plaque, a
hanging sign, café tables, and raised lettering."""
import math

import bpy
from mathutils import Vector

from kit import state
from kit.materials import MATERIAL_INDEX
from kit.mesh import add_material_slots

LETTER_SIZE = 0.17
LETTER_DEPTH = 0.004
SIGN_BRACKET_REACH = 0.95
SIGN_BOARD = (0.7, 0.45)  # width (out from the wall), height
SIGN_THICKNESS = 0.04
SIGN_LETTER_SIZE = 0.12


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


def build_hanging_sign(mesh, side, position, text):
    """A painted board hung from an iron bracket standing out of the wall at position (s, h), lettered on both
    faces (detailed build only, through state.lettering)."""
    s, h = position
    reach = SIGN_BRACKET_REACH
    mesh.cylinder(side.point(s, h, 0.0), side.point(s, h, reach), 0.02, "Iron", segments=6)
    mesh.cylinder(side.point(s, h - 0.45, 0.0), side.point(s, h, reach * 0.7), 0.014, "Iron", segments=6)
    side.box(mesh, s, h, 0.02, (0.12, 0.3, 0.04), "Iron")
    width, height = SIGN_BOARD
    centre_d, centre_h = reach - width / 2 - 0.05, h - 0.08 - height / 2
    for d in (centre_d - width / 3, centre_d + width / 3):
        mesh.cylinder(side.point(s, h, d), side.point(s, centre_h + height / 2, d), 0.006, "Iron", segments=4)
    side.box(mesh, s, centre_h, centre_d, (SIGN_THICKNESS + 0.02, height + 0.04, width + 0.04), "Iron")
    side.box(mesh, s, centre_h, centre_d, (SIGN_THICKNESS + 0.03, height, width), "ShopPaint")
    for sign in (-1, 1):
        face = side.point(s + sign * (SIGN_THICKNESS / 2 + 0.017), centre_h, centre_d)
        state.lettering.append((text, face, side.along * sign, SIGN_LETTER_SIZE))


def build_cafe_table(mesh, centre):
    """A round marble-topped iron table with a chair either side, standing on the street at `centre` (x, y)."""
    x, y = centre
    mesh.cylinder((x, y, 0.0), (x, y, 0.02), 0.22, "Iron", segments=10)
    mesh.cylinder((x, y, 0.02), (x, y, 0.72), 0.025, "Iron", segments=6)
    mesh.cylinder((x, y, 0.72), (x, y, 0.75), 0.33, "Stone", segments=14)
    for side_x in (-1, 1):
        cx = x + side_x * 0.55
        mesh.box((cx, y, 0.45), (0.4, 0.4, 0.03), "Wood")
        for dx in (-0.17, 0.17):
            for dy in (-0.17, 0.17):
                mesh.cylinder((cx + dx, y + dy, 0.0), (cx + dx, y + dy, 0.44), 0.012, "Iron", segments=4)
        back_x = cx + side_x * 0.19
        mesh.box((back_x, y, 0.72), (0.03, 0.38, 0.3), "Wood")
        for dy in (-0.17, 0.17):
            mesh.cylinder((back_x, y + dy, 0.45), (back_x, y + dy, 0.88), 0.012, "Iron", segments=4)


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
