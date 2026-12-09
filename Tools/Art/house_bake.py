"""Bakes a detailed building's look onto a slim copy of it (docs/aaa-assets-plan.md, option A: bake the whole look).

The detailed model carries the small detail as geometry (chipped stone edges, slats, planks) and the scanned,
box-projected materials. The slim model has the same layout with far fewer triangles. This module gives the slim
model's faces one unique UV layout and bakes onto it, from the detailed model, in one texture sheet:
colour, a tangent-space normal map (OpenGL, +Y up), and roughness; and, from the slim model itself, ambient
occlusion (creases under sills, behind shutters, in mortar joints). It writes the sheet as a Unity texture set
(Assets/_Project/Art/Textures/<name>/<name>_albedo.jpg, _normal.jpg, _mask.png: the HDRP mask map with occlusion in G
and smoothness in A) and gives the slim model's baked faces one material named <name>.

Faces whose materials are listed as kept (glass, foliage, glow) are not baked: they keep their own materials, which
Unity maps on its own. A spec can instead name the only materials it bakes, so a part (the roof) gets a sheet of its own.
"""
from pathlib import Path

import bmesh
import bpy
import numpy as np

TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
JPEG_QUALITY = 95
SMART_PROJECT_ANGLE_DEGREES = 66.0
ISLAND_MARGIN = 0.0006  # UV space between islands (~2.5 px at 4K): the house unwraps into tens of thousands of small islands, so a wide gap would take most of the sheet
BAKE_MARGIN_PIXELS = 8  # colour pushed out past each island's edge, for the same reason
CAGE_EXTRUSION = 0.04  # metres the rays start outside the slim surface (the slim stone sits inside the chipped stone)
MAX_RAY_DISTANCE = 0.1  # metres the rays may travel to find the detailed surface
COLOUR_SAMPLES = 4
OCCLUSION_SAMPLES = 64
# How far occlusion looks: far enough for creases, joints and the shade under sills and shutters, short enough that a
# window's inside (a deep, enclosed reveal) doesn't go black.
OCCLUSION_DISTANCE_METRES = 0.4
# A ground plane stands in for the street during the occlusion bake, so the foot of every wall darkens towards the
# ground as real walls do (without it the bottom of the house is lit as if it floated).
GROUND_PLANE_METRES = 80.0
NEUTRAL_METALLIC = 0.0  # the house has no bare metal worth baking; zinc reads as grey paint from the RTS camera
FULL_DETAIL_MASK = 1.0  # HDRP mask B: lets a detail map show everywhere if one is added later


class BakeSpec:
    """What to bake: the texture set's name, its sheet size in pixels, and which material slots go into it: every one
    but the kept ones, or only the listed ones (a building can be baked into several sheets, one call each)."""

    def __init__(self, name, size, kept_materials=(), only_materials=None):
        self.name = name
        self.size = size
        self.kept_materials = set(kept_materials)
        self.only_materials = None if only_materials is None else set(only_materials)
        # Box packing suits thousands of small, boxy islands; a few big triangles (roof faces) pack tighter by shape.
        self.pack_shape = "AABB" if only_materials is None else "CONCAVE"

    @property
    def folder(self):
        return TEXTURE_ROOT / self.name

    def bakes(self, material_name):
        if self.only_materials is not None:
            return material_name in self.only_materials
        return material_name not in self.kept_materials


def bake_onto(detailed, slim, spec):
    """Bakes detailed's look onto slim's bakeable faces and joins them back into slim, now with one baked material.
    Bakes from a copy of detailed, which is left whole for the next sheet."""
    source = copy_of(detailed)
    # The original would shadow the slim house it overlaps in the occlusion pass, as the copy would (bake_occlusion).
    detailed.hide_render = True
    bake_sheet(source, slim, spec)
    detailed.hide_render = False
    mesh = source.data
    bpy.data.objects.remove(source)
    bpy.data.meshes.remove(mesh)


def copy_of(obj):
    copy = obj.copy()
    copy.data = obj.data.copy()
    bpy.context.collection.objects.link(copy)
    return copy


def bake_sheet(detailed, slim, spec):
    strip_kept(detailed, spec)
    target = split_bakeable(slim, spec)
    unwrap(target, spec)
    images = {role: new_image(spec, role, colour) for role, colour in
              (("albedo", True), ("normal", False), ("roughness", False), ("occlusion", False))}
    material = baked_material(spec, images)
    target.data.materials.clear()
    target.data.materials.append(material)
    configure_cycles()
    bake_from(detailed, target, (images["albedo"], "DIFFUSE"), material)
    bake_from(detailed, target, (images["normal"], "NORMAL"), material)
    bake_from(detailed, target, (images["roughness"], "ROUGHNESS"), material)
    bake_occlusion(detailed, target, images["occlusion"], material)
    show_bake(material, images)
    write_texture_set(spec, images)
    join(slim, target)


def strip_kept(detailed, spec):
    """Deletes the kept materials' faces from the detailed copy: bake rays ignore transparency, so its glass would
    otherwise stand in front of the curtains and frames behind it."""
    kept = kept_slots(detailed, spec)
    mesh = bmesh.new()
    mesh.from_mesh(detailed.data)
    bmesh.ops.delete(mesh, geom=[face for face in mesh.faces if face.material_index in kept], context="FACES")
    mesh.to_mesh(detailed.data)
    mesh.free()


def kept_slots(obj, spec):
    return {index for index, slot in enumerate(obj.material_slots) if slot.material is None or not spec.bakes(slot.material.name)}


def split_bakeable(slim, spec):
    """Moves the faces to bake (every material not kept) into their own object, so the bake writes only to them."""
    kept = kept_slots(slim, spec)
    activate(slim)
    bpy.ops.object.mode_set(mode="EDIT")
    mesh = bmesh.from_edit_mesh(slim.data)
    for face in mesh.faces:
        face.select = face.material_index not in kept
    bmesh.update_edit_mesh(slim.data)
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    target = next(obj for obj in bpy.context.selected_objects if obj is not slim)
    target.name = f"{slim.name}Baked"
    report_area(target)
    return target


def report_area(target):
    """Prints how much surface each material brings to the sheet: the bake's pixels per metre depend on the total."""
    area = {}
    for polygon in target.data.polygons:
        name = target.material_slots[polygon.material_index].material.name
        area[name] = area.get(name, 0.0) + polygon.area
    total = sum(area.values())
    print(f"Bake area {total:.0f} m2: " + ", ".join(f"{name} {value:.0f}" for name, value in sorted(area.items(), key=lambda item: -item[1])[:10]))


def unwrap(target, spec):
    """One unique UV layout: islands at a single texel density, packed into the sheet."""
    activate(target)
    # With selection sync, every selected face counts as a selected UV, so packing scales all islands to fill the sheet.
    bpy.context.scene.tool_settings.use_uv_select_sync = True
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=np.radians(SMART_PROJECT_ANGLE_DEGREES), island_margin=ISLAND_MARGIN,
                             scale_to_bounds=False)
    # A fixed gap (not scaled by island size).
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method="FRACTION", margin=ISLAND_MARGIN,
                            shape_method=spec.pack_shape)
    bpy.ops.object.mode_set(mode="OBJECT")


def new_image(spec, role, colour):
    image = bpy.data.images.new(f"{spec.name}_{role}", spec.size, spec.size, alpha=False, float_buffer=False)
    image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    return image


def baked_material(spec, images):
    """The material the bake writes through: one image node per map, left unconnected while baking (a material that
    reads the image it bakes into is a circular dependency); show_bake connects them afterwards."""
    material = bpy.data.materials.new(spec.name)
    material.use_nodes = True
    for image in images.values():
        image_node(material.node_tree.nodes, image)
    return material


def show_bake(material, images):
    """Connects the baked colour, normal and roughness, so the .blend and previews show the bake."""
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    node_of = {node.image: node for node in nodes if node.type == "TEX_IMAGE"}
    links.new(node_of[images["albedo"]].outputs["Color"], bsdf.inputs["Base Color"])
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(node_of[images["normal"]].outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    links.new(node_of[images["roughness"]].outputs["Color"], bsdf.inputs["Roughness"])


def image_node(nodes, image):
    node = nodes.new("ShaderNodeTexImage")
    node.image = image
    return node


def configure_cycles():
    """Cycles on the GPU when there is one (baking a 4K sheet from ~800k triangles is slow on the CPU)."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    preferences = bpy.context.preferences.addons["cycles"].preferences
    for device_type in ("OPTIX", "CUDA", "HIP", "ONEAPI", "METAL"):
        try:
            preferences.compute_device_type = device_type
        except TypeError:
            continue
        preferences.get_devices()
        gpus = [device for device in preferences.devices if device.type != "CPU"]
        if gpus:
            for device in preferences.devices:
                device.use = device.type != "CPU"
            scene.cycles.device = "GPU"
            print(f"Baking on {device_type}: {', '.join(device.name for device in gpus)}")
            return
    scene.cycles.device = "CPU"
    print("Baking on the CPU")


def bake_from(detailed, target, job, material):
    """One pass from the detailed model onto the target's UVs, written to the job's image."""
    image, pass_type = job
    select_image(material, image)
    scene = bpy.context.scene
    scene.cycles.samples = COLOUR_SAMPLES
    bpy.ops.object.select_all(action="DESELECT")
    detailed.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    options = dict(type=pass_type, use_selected_to_active=True, cage_extrusion=CAGE_EXTRUSION,
                   max_ray_distance=MAX_RAY_DISTANCE, margin=BAKE_MARGIN_PIXELS)
    if pass_type == "DIFFUSE":
        options["pass_filter"] = {"COLOR"}
    if pass_type == "NORMAL":
        options["normal_space"] = "TANGENT"
    bpy.ops.object.bake(**options)
    print(f"Baked {pass_type}")


def bake_occlusion(detailed, target, image, material):
    """Occlusion from the slim model, the rest of the slim house (roof, kept parts) and the ground: the detailed copy
    is hidden so it doesn't shadow the surface it overlaps."""
    select_image(material, image)
    detailed.hide_render = True
    scene = bpy.context.scene
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Bake")
    scene.world.light_settings.distance = OCCLUSION_DISTANCE_METRES
    scene.cycles.samples = OCCLUSION_SAMPLES
    bpy.ops.mesh.primitive_plane_add(size=GROUND_PLANE_METRES, location=(0.0, 0.0, 0.0))
    ground = bpy.context.active_object
    activate(target)
    bpy.ops.object.bake(type="AO", margin=BAKE_MARGIN_PIXELS)
    bpy.data.objects.remove(ground)
    detailed.hide_render = False
    print("Baked AO")


def select_image(material, image):
    """Bake writes to the material's active image node."""
    nodes = material.node_tree.nodes
    node = next(n for n in nodes if n.type == "TEX_IMAGE" and n.image == image)
    nodes.active = node


def write_texture_set(spec, images):
    """albedo and normal as JPEG, and the HDRP mask map (R metallic, G occlusion, B detail mask, A smoothness) as PNG."""
    spec.folder.mkdir(parents=True, exist_ok=True)
    save(images["albedo"], spec.folder / f"{spec.name}_albedo.jpg", "JPEG")
    save(images["normal"], spec.folder / f"{spec.name}_normal.jpg", "JPEG")
    occlusion = channel(images["occlusion"])
    smoothness = 1.0 - channel(images["roughness"])
    pixels = np.stack([np.full_like(occlusion, NEUTRAL_METALLIC), occlusion, np.full_like(occlusion, FULL_DETAIL_MASK),
                       smoothness], axis=-1)
    mask = bpy.data.images.new(f"{spec.name}_mask", spec.size, spec.size, alpha=True, float_buffer=False)
    mask.colorspace_settings.name = "Non-Color"
    mask.alpha_mode = "STRAIGHT"
    mask.pixels.foreach_set(pixels.ravel())
    save(mask, spec.folder / f"{spec.name}_mask.png", "PNG")


def channel(image):
    """The image's red channel as a flat float array (bakes of greyscale passes are the same in R, G and B)."""
    pixels = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(pixels)
    return pixels[0::4]


def save(image, path, file_format):
    image.filepath_raw = str(path.resolve())
    image.file_format = file_format
    if file_format == "JPEG":
        image.save(quality=JPEG_QUALITY)
    else:
        image.save()
    print(f"Wrote {path}")


def join(slim, target):
    """Puts the baked faces back into slim and drops the material slots no face uses any more."""
    bpy.ops.object.select_all(action="DESELECT")
    slim.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = slim
    bpy.ops.object.join()
    bpy.ops.object.material_slot_remove_unused()


def activate(obj):
    if bpy.context.object is not None and bpy.context.object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
