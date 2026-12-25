"""The package's own contact sheet: every model from the 55 degree game view beside a 1.8 m stick."""
import math
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

from kit import contact_sheet
from kit.furniture import triangle_count
from kit.scan_sheets import read, write

COLUMNS = 5
CELL = (320, 320)
PITCH = 55.0
STICK_HEIGHT = 1.8
STICK_GAP = 0.15


def _stick():
    data = bpy.data.meshes.new("stick")
    corners = [(x, y, z) for z in (0.0, STICK_HEIGHT) for y in (-0.02, 0.02) for x in (-0.02, 0.02)]
    data.from_pydata(corners, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (1, 5, 7, 3),
                                   (0, 2, 6, 4)])
    material = bpy.data.materials.new("stick")
    material.use_nodes = True
    material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.5, 0.06, 0.03, 1.0)
    data.materials.append(material)
    stick = bpy.data.objects.new("stick", data)
    bpy.context.collection.objects.link(stick)
    return stick


def growth_sheet(path, names):
    """Renders `names` (objects left in the file by the run) five to a row."""
    models = [bpy.data.objects[name] for name in names if name in bpy.data.objects]
    scene, camera, label = contact_sheet._stage(CELL)
    contact_sheet._darken_moss()
    stick = _stick()
    # The shared label is placed for a wide cell; these cells are square.
    label.location.x = -math.tan(contact_sheet.FOV / 2) * 0.95
    for obj in models:
        obj.hide_render = True
    rows = -(-len(models) // COLUMNS)
    sheet = np.zeros((rows * CELL[1], COLUMNS * CELL[0], 3), dtype=np.float32)
    scratch = Path(tempfile.mkdtemp()) / "view.png"
    for index, obj in enumerate(models):
        obj.hide_render = False
        low, high = (Vector([pick(v.co[a] for v in obj.data.vertices) for a in range(3)]) for pick in (min, max))
        stick.location = (high.x + STICK_GAP, 0.0, 0.0)
        label.data.body = f"{obj.name}\n{triangle_count(obj)} tris"
        reach = Vector((high.x + STICK_GAP, high.y, max(high.z, STICK_HEIGHT * 0.55)))
        contact_sheet._aim(camera, low, reach, PITCH)
        scene.render.filepath = str(scratch)
        bpy.ops.render.render(write_still=True)
        row, column = divmod(index, COLUMNS)
        top = (rows - 1 - row) * CELL[1]
        sheet[top:top + CELL[1], column * CELL[0]:(column + 1) * CELL[0]] = read(scratch)[..., :3]
        obj.hide_render = True
    path = Path(path).resolve()
    path.parent.mkdir(parents=True, exist_ok=True)
    write(path, sheet)
    print(f"GROWTH SHEET {path}")
