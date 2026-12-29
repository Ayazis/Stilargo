"""Preview renders of a ruin from the views it is judged at: its street corner, the front, the game camera, the
garden side and straight down. Blender space: the front faces -Y, the street corner is at -X, -Y."""
import math

import bpy

from kit.build import render_view, setup_render_scene

GROUND_SIZE = 90.0
GROUND_COLOUR = (0.12, 0.1, 0.08, 1.0)
TARGET = (0.0, 0.0, 4.0)
STREET_BEARING = 235.0  # degrees from +X, counter-clockwise: in the street off the front-left corner
# name -> (camera height, pitch below level in degrees, bearing)
VIEWS = {"street": (19.0, 32.0, STREET_BEARING), "rts": (45.0, 60.0, 250.0), "garden": (17.0, 36.0, 60.0)}
SIZE = (700, 700)


def whiten_unsaved_images():
    """The grime of a shape build and a bake's roughness live only in memory, and come back black from a saved .blend:
    white leaves the brick its own colour and the surfaces matte, as they are in the game."""
    for image in bpy.data.images:
        if image.source == "GENERATED":
            image.generated_color = (1.0, 1.0, 1.0, 1.0)
            image.reload()


def render_ruin_views(folder, prefix):
    whiten_unsaved_images()
    setup_render_scene()
    add_ground()
    render_view(folder, f"{prefix}_front", (0.0, -23.0, 7.0), TARGET, size=SIZE)
    for name, (height, pitch, bearing) in VIEWS.items():
        ortho_scale = 17.0 if name == "rts" else None
        render_view(folder, f"{prefix}_{name}", orbit(height, pitch, bearing), TARGET, ortho_scale, SIZE)
    render_view(folder, f"{prefix}_top", (0.0, -0.01, 40.0), (0.0, 0.0, 0.0), ortho_scale=14.0, size=SIZE)


def orbit(height, pitch, bearing, target=TARGET):
    """A camera at `height` looking down by `pitch` at `target` from `bearing`."""
    reach = (height - target[2]) / math.tan(math.radians(pitch))
    angle = math.radians(bearing)
    return target[0] + reach * math.cos(angle), target[1] + reach * math.sin(angle), height


def add_ground():
    bpy.ops.mesh.primitive_plane_add(size=GROUND_SIZE)
    material = bpy.data.materials.new("PreviewGround")
    material.use_nodes = True
    material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = GROUND_COLOUR
    bpy.context.active_object.data.materials.append(material)
