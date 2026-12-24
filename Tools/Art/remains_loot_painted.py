"""Sheets for built finds: each face carries a zone (steel, leather, glass...), the model is unwrapped and every zone
gets its own base colour and shine in one `Scan<Name>` texture set, which is then aged like a scan."""
import math
from contextlib import contextmanager
from typing import NamedTuple

import bmesh
import bpy
import numpy as np

from canal_kit import UV_LAYER
from kit.aged_scan import show_sheet
from kit.props import new_mesh
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import Sheet, _padded, _surface

ZONE_LAYER = "loot_zone"
SHEET_SIZE = 1024
ISLAND_ANGLE = math.radians(66)
ISLAND_MARGIN = 0.012
FLAT_NORMAL = (0.5, 0.5, 1.0)


class Finish(NamedTuple):
    """How one zone looks before ageing: an sRGB colour, or a tiling texture set tinted by it."""
    colour: tuple
    smooth: float = 0.3
    metal: float = 0.0
    texture: str = None
    metres: float = 0.3


def zoned_mesh():
    mesh = new_mesh()
    mesh.bm.faces.layers.int.new(ZONE_LAYER)
    return mesh


@contextmanager
def zone(mesh, number):
    """Faces made inside belong to zone `number`."""
    before = set(mesh.bm.faces)
    yield
    layer = mesh.bm.faces.layers.int[ZONE_LAYER]
    for face in mesh.bm.faces:
        if face not in before:
            face[layer] = number


def slot_for(name):
    return register_scan_slot(name)


def unwrap(mesh):
    """Non-overlapping UVs for the whole mesh, so each surface has its own texels."""
    bmesh.ops.recalc_face_normals(mesh.bm, faces=mesh.bm.faces)
    data = bpy.data.meshes.new("unwrap")
    mesh.bm.to_mesh(data)
    data.uv_layers[UV_LAYER].active = True
    obj = bpy.data.objects.new("unwrap", data)
    # Edit mode takes in every selected mesh: a model exported just before would be packed along.
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=ISLAND_ANGLE, island_margin=ISLAND_MARGIN)
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.bm.clear()
    mesh.bm.from_mesh(data)
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)


def painter(slot, finishes, recipe, damage=0.5):
    """An `age(obj)` for kit.remains: paints `slot` zone by zone, then ages it with `recipe`."""
    def age(obj):
        zones = _zone_map(obj, slot)
        flat = np.zeros((SHEET_SIZE, SHEET_SIZE, 3), dtype=np.float32)
        sheet = Sheet(slot, flat, np.full_like(flat, 1.0) * np.array(FLAT_NORMAL, dtype=np.float32),
                      np.full((SHEET_SIZE, SHEET_SIZE), 0.3, np.float32),
                      np.zeros((SHEET_SIZE, SHEET_SIZE), np.float32))
        sheet.lay_on(obj)
        sheet.seed = sum(map(ord, slot)) % 900 + 100
        texel_zones = zones.ravel()[sheet._texels]
        for number, finish in enumerate(finishes):
            weight = (texel_zones == number).astype(np.float32)
            colour = np.array(finish.colour, dtype=np.float32)
            if finish.texture:
                colour = np.clip(sheet.wood(finish.texture, finish.metres) * colour * 2.0, 0.0, 1.0)
            sheet.paint(weight, colour, smooth=finish.smooth, metal=finish.metal)
        recipe(sheet, damage)
        sheet.save()
        show_sheet(slot)
    return age


def _zone_map(obj, slot):
    """The zone number of every texel of the sheet, its islands padded outward."""
    data = obj.data
    numbers = np.zeros(len(data.polygons), dtype=np.int32)
    data.attributes[ZONE_LAYER].data.foreach_get("value", numbers)
    index = [material.name for material in data.materials].index(slot)
    scratch = bpy.data.materials.new("zone_scratch")
    data.materials.append(scratch)
    scratch_index = len(data.materials) - 1
    zones = np.zeros((SHEET_SIZE, SHEET_SIZE), dtype=np.int32)
    covered = np.zeros((SHEET_SIZE, SHEET_SIZE), dtype=bool)
    for number in np.unique(numbers):
        picked = [p for p in data.polygons if p.material_index == index and numbers[p.index] == number]
        if not picked:
            continue
        for polygon in picked:
            polygon.material_index = scratch_index
        here = _surface(obj, scratch.name, SHEET_SIZE)[2]
        zones[here] = number
        covered |= here
        for polygon in picked:
            polygon.material_index = index
    data.materials.pop(index=scratch_index)
    bpy.data.materials.remove(scratch)
    source = _padded(covered)
    return np.where(source >= 0, zones.ravel()[np.maximum(source, 0)], 0)
