"""Builds the hand flashlight from the Poly Haven CC0 `small_plastic_torch`, as a dull olive survivor's torch.

The wrist cord is dropped (rigid, it would stick out through the hand), the mesh is decimated, the yellow plastic is
repainted in the albedo with its grime kept, and the maps are repacked for HDRP beside the FBX:
Flashlight_albedo/_normal/_mask.png.

Conventions (Blender space, metres): the beam runs along -Y, which the kit's FBX axes turn into Unity +Z; Z (the switch)
is up; the origin is on the barrel axis where the hand grips it.
Two material slots: Flashlight, and FlashlightLens for the glass disc, which Unity can make glow.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_flashlight.py -- --preview Builds/Previews/flashlight
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from kit.build import apply_modifiers, export, render_view, save_blend, setup_render_scene  # noqa: E402
from kit.props import SHARP_ANGLE  # noqa: E402

NAME = "Flashlight"
SOURCE = Path("Tools/Art/Sources/small_plastic_torch")
SOURCE_MAPS = SOURCE / "textures" / "small_plastic_torch"
OUTPUT = Path("Assets/_Project/Art/Models") / NAME
BLEND = Path("Tools/Art/Blend") / f"{NAME}.blend"

BODY_SLOT, LENS_SLOT = 0, 1
SLOT_NAMES = (NAME, f"{NAME}Lens")
TRIANGLE_BUDGET = 4900
# Connected pieces reaching further sideways than this are the wrist cord and its ring.
CORD_REACH = 0.03
# In the source's space: the middle of the plain barrel behind the switch.
GRIP_CENTRE = Vector((0.0, 0.015, 0.0))

# Stored (sRGB) albedo values, 0..1.
OLIVE = np.array((80, 84, 60), dtype=np.float32) / 255
LUMA = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)
# How yellow a pixel is (min(red, green) - blue): not repainted below the first value, fully from the second.
YELLOW_RAMP = (0.04, 0.2)
CLEAN_YELLOW_CHROMA = 0.5
WEAR_CONTRAST = 1.6
# The maker's script on the barrel, as a pixel box (left, top, right, bottom) of the 1k albedo.
LETTERING_BOX = (40, 715, 330, 800)
LETTERING_STRENGTH = 0.06
# Darker stored values are squeezed into FLOOR..KNEE, so no plastic is pure black.
ALBEDO_FLOOR, ALBEDO_KNEE = 30 / 255, 60 / 255

PREVIEW_VIEWS = {
    "side": ((1, 0, 0), 0.27),
    "top": ((0, 0, 1), 0.27),
    "lens": ((0, -1, 0), 0.085),
    "front_quarter": ((0.7, -1, 0.6), 0.22),
    "back_quarter": ((-0.8, 1, 0.7), 0.24),
    "from_game_camera": ((0.2, -0.6, 1), 0.6),
    "grip_detail": ((0.8, -0.3, 0.7), 0.13),
}
PREVIEW_SIZE = (500, 500)


def load_torch():
    bpy.ops.import_scene.fbx(filepath=str((SOURCE / "small_plastic_torch.fbx").resolve()))
    torch = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    bpy.context.view_layer.update()
    torch.data.transform(torch.matrix_world)
    torch.matrix_world = Matrix.Identity(4)
    torch.name = torch.data.name = NAME
    return torch


def connected_pieces(mesh):
    seen = set()
    for start in mesh.verts:
        if start in seen:
            continue
        seen.add(start)
        piece, stack = [], [start]
        while stack:
            vert = stack.pop()
            piece.append(vert)
            for edge in vert.link_edges:
                other = edge.other_vert(vert)
                if other not in seen:
                    seen.add(other)
                    stack.append(other)
        yield piece


def remove_cord(torch):
    mesh = bmesh.new()
    mesh.from_mesh(torch.data)
    cord = [vert for piece in connected_pieces(mesh) if max(v.co.x for v in piece) > CORD_REACH for vert in piece]
    bmesh.ops.delete(mesh, geom=cord, context="VERTS")
    mesh.to_mesh(torch.data)
    mesh.free()


def triangle_count(torch):
    return sum(len(polygon.vertices) - 2 for polygon in torch.data.polygons)


def decimate(torch):
    modifier = torch.modifiers.new("Decimate", "DECIMATE")
    modifier.ratio = TRIANGLE_BUDGET / triangle_count(torch)
    modifier.use_collapse_triangulate = True
    apply_modifiers([torch])


def shade(torch):
    """Smooth plastic with creased rims; face-area weighting keeps the flat grip facets flat."""
    bpy.context.view_layer.objects.active = torch
    torch.select_set(True)
    bpy.ops.mesh.customdata_custom_splitnormals_clear()
    torch.data.shade_smooth()
    torch.data.set_sharp_from_angle(angle=SHARP_ANGLE)
    modifier = torch.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    modifier.keep_sharp = True
    apply_modifiers([torch])


def name_slots(torch):
    for slot, name in zip((BODY_SLOT, LENS_SLOT), SLOT_NAMES):
        torch.data.materials[slot].name = name


def read_pixels(path, colorspace):
    """The file's stored values as (height, width, 4), top row first."""
    image = bpy.data.images.load(str(path.resolve()))
    image.colorspace_settings.name = colorspace
    image.alpha_mode = "CHANNEL_PACKED"
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return np.flipud(pixels.reshape(height, width, 4))


def write_png(name, pixels, colorspace):
    """Writes (height, width, 3 or 4) stored values as they are, top row first."""
    height, width, channels = pixels.shape
    image = bpy.data.images.new(name, width, height, alpha=channels == 4)
    image.colorspace_settings.name = colorspace
    image.alpha_mode = "CHANNEL_PACKED"
    rgba = np.ones((height, width, 4), dtype=np.float32)
    rgba[..., :channels] = np.clip(pixels, 0, 1)
    image.pixels.foreach_set(np.flipud(rgba).ravel())
    scene_settings = bpy.context.scene.render.image_settings
    scene_settings.file_format = "PNG"
    scene_settings.color_mode = "RGBA" if channels == 4 else "RGB"
    image.filepath_raw = str((OUTPUT / f"{name}.png").resolve())
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def smoothstep(low, high, values):
    t = np.clip((values - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def repaint(albedo):
    """Yellow plastic turns olive, shaded by how dark each pixel was against clean yellow, so grime stays."""
    chroma = np.minimum(albedo[..., 0], albedo[..., 1]) - albedo[..., 2]
    luminance = albedo @ LUMA
    shade_of_clean = luminance / np.median(luminance[chroma > CLEAN_YELLOW_CHROMA])
    weight = smoothstep(*YELLOW_RAMP, chroma)

    left, top, right, bottom = LETTERING_BOX
    lettering = (slice(top, bottom), slice(left, right))
    weight[lettering] = 1
    shade_of_clean[lettering] = 1 - (1 - np.minimum(shade_of_clean[lettering], 1)) * LETTERING_STRENGTH

    painted = OLIVE * (shade_of_clean ** WEAR_CONTRAST)[..., None]
    mixed = albedo + (painted - albedo) * weight[..., None]
    lifted = ALBEDO_FLOOR + mixed * (ALBEDO_KNEE - ALBEDO_FLOOR) / ALBEDO_KNEE
    return np.where(mixed < ALBEDO_KNEE, lifted, mixed)


def mask_map(arm):
    """HDRP mask (metallic, occlusion, detail mask, smoothness) from Poly Haven's occlusion/roughness/metal map."""
    occlusion, roughness, metallic = arm[..., 0], arm[..., 1], arm[..., 2]
    return np.stack((metallic, occlusion, np.ones_like(occlusion), 1 - roughness), axis=-1)


def write_textures():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    albedo = read_pixels(Path(f"{SOURCE_MAPS}_diff_1k.jpg"), "sRGB")[..., :3]
    write_png(f"{NAME}_albedo", repaint(albedo), "sRGB")
    normal = read_pixels(Path(f"{SOURCE_MAPS}_nor_gl_1k.exr"), "Non-Color")[..., :3]
    write_png(f"{NAME}_normal", normal, "Non-Color")
    write_png(f"{NAME}_mask", mask_map(read_pixels(Path(f"{SOURCE_MAPS}_arm_1k.png"), "Non-Color")), "Non-Color")


def texture_node(material, suffix, colorspace):
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str((OUTPUT / f"{NAME}_{suffix}.png").resolve()), check_existing=True)
    node.image.colorspace_settings.name = colorspace
    node.image.alpha_mode = "CHANNEL_PACKED"
    return node


def preview_material(material):
    """The exported maps on a Principled shader, so the previews show what Unity gets."""
    material.use_nodes = True
    tree = material.node_tree
    tree.nodes.clear()
    output = tree.nodes.new("ShaderNodeOutputMaterial")
    shader = tree.nodes.new("ShaderNodeBsdfPrincipled")
    tree.links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    tree.links.new(texture_node(material, "albedo", "sRGB").outputs["Color"], shader.inputs["Base Color"])

    mask = texture_node(material, "mask", "Non-Color")
    channels = tree.nodes.new("ShaderNodeSeparateColor")
    roughness = tree.nodes.new("ShaderNodeMath")
    roughness.operation = "SUBTRACT"
    roughness.inputs[0].default_value = 1.0
    tree.links.new(mask.outputs["Color"], channels.inputs["Color"])
    tree.links.new(channels.outputs["Red"], shader.inputs["Metallic"])
    tree.links.new(mask.outputs["Alpha"], roughness.inputs[1])
    tree.links.new(roughness.outputs["Value"], shader.inputs["Roughness"])

    bump = tree.nodes.new("ShaderNodeNormalMap")
    tree.links.new(texture_node(material, "normal", "Non-Color").outputs["Color"], bump.inputs["Color"])
    tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])


def render_previews(torch, folder):
    for material in torch.data.materials:
        preview_material(material)
    setup_render_scene()
    for name, (direction, scale) in PREVIEW_VIEWS.items():
        location = Vector(direction).normalized()
        render_view(folder, name, location, (0, 0, 0), ortho_scale=scale, size=PREVIEW_SIZE)


def to_unity(point):
    """Where a Blender point lands in the imported model's local space (FBX -Z forward, Y up, X mirrored)."""
    return tuple(round(value, 4) + 0.0 for value in (-point.x, point.z, -point.y))


def report(torch):
    verts = [vertex.co for vertex in torch.data.vertices]
    size = [max(v[axis] for v in verts) - min(v[axis] for v in verts) for axis in range(3)]
    lens = {index for polygon in torch.data.polygons if polygon.material_index == LENS_SLOT for index in polygon.vertices}
    centre = sum((torch.data.vertices[index].co for index in lens), Vector()) / len(lens)
    lowest = min(v.z for v in verts)
    print(f"REPORT triangles {triangle_count(torch)}, slots {[m.name for m in torch.data.materials]}")
    print(f"REPORT size in Unity x, y, z (m): {size[0]:.4f}, {size[2]:.4f}, {size[1]:.4f}")
    print(f"REPORT lens centre in Unity local (m): {to_unity(centre)}; underside at y {lowest:.4f}")


def preview_folder():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return Path(arguments[arguments.index("--preview") + 1]).resolve() if "--preview" in arguments else None


def run():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    torch = load_torch()
    source_triangles = triangle_count(torch)
    remove_cord(torch)
    print(f"REPORT source triangles {source_triangles}, without cord {triangle_count(torch)}")
    decimate(torch)
    torch.data.transform(Matrix.Translation(-GRIP_CENTRE))
    shade(torch)
    name_slots(torch)
    write_textures()
    export(torch, OUTPUT / f"{NAME}.fbx")
    report(torch)
    save_blend(BLEND)
    folder = preview_folder()
    if folder:
        render_previews(torch, folder)


run()
