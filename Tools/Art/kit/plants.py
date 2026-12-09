"""Flower boxes and the scanned plants in them."""
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

from kit import state
from kit.materials import TEXTURE_ROOT

# Scanned Poly Haven periwinkle (CC0): six photo-textured plants. Tools/Art/make_flower_textures.py makes the HDRP sets,
# including a copy with geranium-red petals. Material names must match the Unity looks.
PLANT_SOURCE = Path("Tools/Art/Sources/periwinkle_plant/periwinkle_plant_2k.gltf")
PLANT_MATERIALS = {"PlantPink": "periwinkle_plant", "PlantRed": "periwinkle_plant_red"}
# Plants per metre of box (House 1's 1.6 m balcony planter holds 24 upright and 14 hanging).
UPRIGHT_PLANTS_PER_METRE = 15.0
HANGING_PLANTS_PER_METRE = 8.75
PLANT_SCALE = (1.1, 1.6)
PLANT_SINK = 0.12  # plants start below the soil so their bare lower stems are hidden
# Trailing plants spill over the box's front lip and hang down its face: rooted this far in front of it, mostly
# pointing down (outward share of their axis), smaller than the upright ones, cut off this far below the box.
HANGING_OUT = 0.03
HANGING_LEAN = (0.15, 0.35)
HANGING_SCALE = 0.75
HANGING_MAX_DROP = 0.35
# Nothing may show behind the box's front below the soil: not inside the box, not under it, not just past its ends.
BOX_CLIP_END_MARGIN = 0.3
PLANT_DECIMATE = 0.22  # the scans are dense; at window-box distance a fifth of the triangles reads the same

BOX_DEPTH = 0.24
BOX_HEIGHT = 0.22
SOIL_TOP = 0.21  # above the box bottom


class FlowerBox:
    """Where a flower box stands: its facade, centre along it (s), bottom height, half length and centre depth."""

    def __init__(self, side, s, base, half_length, depth):
        self.side = side
        self.s = s
        self.base = base
        self.half_length = half_length
        self.depth = depth

    @property
    def front(self):
        return self.depth + BOX_DEPTH / 2


def place_flower_box(mesh, box):
    """A wooden box with its soil; the plants go in once the house mesh is built (see build_plants)."""
    length = 2 * box.half_length
    box.side.box(mesh, box.s, box.base + BOX_HEIGHT / 2, box.depth, (length, BOX_HEIGHT, BOX_DEPTH), "BoxWood")
    box.side.box(mesh, box.s, box.base + SOIL_TOP - 0.005, box.depth, (length - 0.08, 0.01, BOX_DEPTH - 0.06), "Wood")  # soil
    state.window_boxes.append(box)


def import_plant_templates():
    bpy.ops.import_scene.gltf(filepath=str(PLANT_SOURCE.resolve()))
    # The two smallest scans are single shoots; only the bushy ones fill a planter.
    templates = sorted((o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("periwinkle_plant")),
                       key=lambda o: len(o.data.polygons))[2:]
    if not templates:
        raise RuntimeError(f"No periwinkle meshes in {PLANT_SOURCE}")
    return templates, {name: plant_material(name, texture_set) for name, texture_set in PLANT_MATERIALS.items()}


def plant_material(name, texture_set):
    """Opaque scanned-leaf material through the mesh UVs.

    The glTF import's own material fades alpha with vertex colours, which joining into the house drops (the plants
    would vanish), so the preview gets a plain one; Unity remaps the slot anyway.
    """
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    folder = (TEXTURE_ROOT / texture_set).resolve()
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(folder / f"{texture_set}_albedo.jpg"))
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(folder / f"{texture_set}_normal.jpg"))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.55
    return material


def plant(template, material, matrix):
    data = template.data.copy()
    data.materials.clear()
    data.materials.append(material)
    obj = bpy.data.objects.new("Plant", data)
    bpy.context.collection.objects.link(obj)
    obj.matrix_world = matrix
    return obj


def clip_outside_box(obj, box):
    """Deletes the parts of a plant that would show through the box or the wall: below the soil inside the box, or
    behind the facade. The scans are whole plants, so whatever is sunk into the soil would poke out of the box sides."""
    side, s, base, half_length, front = box.side, box.s, box.base, box.half_length, box.front
    soil = base + SOIL_TOP
    to_world = obj.matrix_world

    def hidden(co):
        offset = to_world @ co - side.origin
        d, h = offset.dot(side.outward), offset.z
        near_box = abs(offset.dot(side.along) - s) < half_length + BOX_CLIP_END_MARGIN
        behind_box_front = near_box and d < front + 0.01 and h < soil
        too_long = h < base - HANGING_MAX_DROP
        return d < 0.0 or behind_box_front or too_long

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if hidden(v.co)], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


def plant_matrix(position, up, along, scale):
    """A plant standing at `position` with its own +Z along `up`, spun freely about it."""
    up = up.normalized()
    x = (along - up * along.dot(up)).normalized()
    y = up.cross(x)
    spin = Matrix.Rotation(state.rng.uniform(0, math.tau), 4, "Z")
    basis = Matrix((x, y, up)).transposed().to_4x4()
    return Matrix.Translation(position) @ basis @ spin @ Matrix.Scale(scale, 4)


def build_plants(decimate=PLANT_DECIMATE):
    """Scanned plants in every flower box: a row standing in the soil and a row hanging over the front edge, thinned
    to decimate of their triangles."""
    templates, materials = import_plant_templates()
    rng = state.rng
    up = Vector((0, 0, 1))
    planted = []
    for box in state.window_boxes:
        side, s, base, span = box.side, box.s, box.base, box.half_length - 0.04
        upright, hanging = (max(1, round(2 * span * per_metre)) for per_metre in
                            (UPRIGHT_PLANTS_PER_METRE, HANGING_PLANTS_PER_METRE))
        for k in range(upright):
            u = -span + (k + rng.uniform(0.2, 0.8)) * 2 * span / upright
            where = side.point(s + u, base + SOIL_TOP - PLANT_SINK, box.depth + rng.uniform(-0.07, 0.07))
            planted.append((box, where, up))
        for k in range(hanging):
            u = -span + (k + rng.uniform(0.2, 0.8)) * 2 * span / hanging
            # Rooted just in front of the box's top front edge and pointing mostly down, so they spill over the lip
            # and hang down its face instead of sticking out like a bush.
            where = side.point(s + u, base + SOIL_TOP, box.front + HANGING_OUT)
            droop = side.outward * rng.uniform(*HANGING_LEAN) - up
            planted.append((box, where, droop))
    objects = []
    for box, where, direction in planted:
        side = box.side
        material = materials["PlantRed" if rng.random() < 0.55 else "PlantPink"]
        scale = rng.uniform(*PLANT_SCALE) * (HANGING_SCALE if direction.z < 0 else 1.0)
        obj = plant(rng.choice(templates), material, plant_matrix(where, direction, side.along, scale))
        clip_outside_box(obj, box)
        objects.append(obj)
    for template in templates:
        bpy.data.objects.remove(template)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    plants = bpy.context.view_layer.objects.active
    plants.name = "Plants"
    plants.data.uv_layers[0].name = "UVMap"
    thinning = plants.modifiers.new("Decimate", "DECIMATE")
    thinning.ratio = decimate
    return plants
