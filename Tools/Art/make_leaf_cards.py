"""Renders the leaf-card atlas the canal-town trees are dressed with (build_trees.py).

Real scanned leaves (Poly Haven island_tree_02, CC0, under Tools/Art/Sources) are laid along twigs and rendered top-down,
so a single card carries a whole sprig of leaves with a broken outline. The atlas is 2 x 2 cells:
    (0, 0) sprig A, (1, 0) sprig B: a twig with leaves on both sides, stem at the bottom centre of the cell;
    (0, 1) cluster: leaves radiating from the centre, for filling a crown;
    (1, 1) pine tuft: needles round a twig, stem at the bottom centre.
Writes Assets/_Project/Art/Textures/leaf_cards/leaf_cards_{albedo,normal,mask}.png (albedo alpha = coverage; normal in
tangent space, +Y towards the tip). Run headless from the repo root (--output renders a trial set elsewhere):
    blender --background --factory-startup --python Tools/Art/make_leaf_cards.py -- [--output <folder>]
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402

SOURCE = Path("Tools/Art/Sources/island_tree_02").resolve()
LEAF_COLOUR = SOURCE / "island_tree_02_leaves_diff_2k.png"
LEAF_ALPHA = SOURCE / "island_tree_02_leaves_alpha_2k.png"
NAME = "leaf_cards"
SIZE = 2048
SAMPLES = 24
DILATE_STEPS = 24
LEAF_SMOOTHNESS = 0.38

# Leaf islands in the scan, (u0, v0, u1, v1) with the tip at the top; found from the alpha map.
LEAVES = [
    (0.016, 0.598, 0.145, 0.980), (0.164, 0.609, 0.336, 0.980), (0.695, 0.586, 0.816, 0.977),
    (0.359, 0.641, 0.480, 0.965), (0.516, 0.637, 0.648, 0.949), (0.219, 0.000, 0.355, 0.422),
    (0.422, 0.000, 0.562, 0.387), (0.016, 0.023, 0.180, 0.371),
]
TWIG_COLOUR = (0.16, 0.11, 0.07)

rng = random.Random(11)


def leaf_material():
    material = bpy.data.materials.new("Leaf")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    uv = nodes.new("ShaderNodeUVMap")
    colour = nodes.new("ShaderNodeTexImage")
    colour.image = bpy.data.images.load(str(LEAF_COLOUR))
    alpha = nodes.new("ShaderNodeTexImage")
    alpha.image = bpy.data.images.load(str(LEAF_ALPHA))
    alpha.image.colorspace_settings.name = "Non-Color"
    for texture in (colour, alpha):
        links.new(uv.outputs["UV"], texture.inputs["Vector"])
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_type = "OBJECT"
    tint.attribute_name = "tint"
    multiply = nodes.new("ShaderNodeMix")
    multiply.data_type = "RGBA"
    multiply.blend_type = "MULTIPLY"
    multiply.inputs["Factor"].default_value = 1.0
    links.new(colour.outputs["Color"], multiply.inputs["A"])
    links.new(tint.outputs["Color"], multiply.inputs["B"])
    pass_switch = nodes.new("ShaderNodeValue")
    pass_switch.name = "NormalPass"
    pass_switch.outputs[0].default_value = 0.0
    normal_colour = normal_as_colour(nodes, links)
    choose = nodes.new("ShaderNodeMix")
    choose.data_type = "RGBA"
    links.new(pass_switch.outputs[0], choose.inputs["Factor"])
    links.new(multiply.outputs["Result"], choose.inputs["A"])
    links.new(normal_colour, choose.inputs["B"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(choose.outputs["Result"], emission.inputs["Color"])
    transparent = nodes.new("ShaderNodeBsdfTransparent")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(alpha.outputs["Color"], mix.inputs["Fac"])
    links.new(transparent.outputs["BSDF"], mix.inputs[1])
    links.new(emission.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], output.inputs["Surface"])
    return material


def flat_material(name, colour):
    """Opaque emission for twigs and needles, with the same normal-pass switch as the leaves."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_type = "OBJECT"
    tint.attribute_name = "tint"
    base = nodes.new("ShaderNodeMix")
    base.data_type = "RGBA"
    base.blend_type = "MULTIPLY"
    base.inputs["Factor"].default_value = 1.0
    base.inputs["A"].default_value = (*colour, 1.0)
    links.new(tint.outputs["Color"], base.inputs["B"])
    pass_switch = nodes.new("ShaderNodeValue")
    pass_switch.name = "NormalPass"
    choose = nodes.new("ShaderNodeMix")
    choose.data_type = "RGBA"
    links.new(pass_switch.outputs[0], choose.inputs["Factor"])
    links.new(base.outputs["Result"], choose.inputs["A"])
    links.new(normal_as_colour(nodes, links), choose.inputs["B"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(choose.outputs["Result"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def normal_as_colour(nodes, links):
    """World normal mapped to 0..1; seen from straight above this is the card's tangent-space normal."""
    geometry = nodes.new("ShaderNodeNewGeometry")
    scale = nodes.new("ShaderNodeVectorMath")
    scale.operation = "MULTIPLY_ADD"
    scale.inputs[1].default_value = (0.5, 0.5, 0.5)
    scale.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(geometry.outputs["Normal"], scale.inputs[0])
    return scale.outputs["Vector"]


def set_normal_pass(enabled):
    for material in bpy.data.materials:
        node = material.node_tree.nodes.get("NormalPass")
        if node is not None:
            node.outputs[0].default_value = 1.0 if enabled else 0.0


def add_object(name, verts, faces, uvs, material, tint):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    if uvs is not None:
        layer = mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    obj["tint"] = tint
    bpy.context.collection.objects.link(obj)
    return obj


def leaf(material, base, direction, length, lift, fold=0.2):
    """One scanned leaf from `base` along `direction` (cell units), folded along its midrib, its tip `lift` higher."""
    u0, v0, u1, v1 = rng.choice(LEAVES)
    width = length * (u1 - u0) / (v1 - v0)
    axis = Vector((*direction, 0)).normalized()
    side = Vector((-axis.y, axis.x, 0))
    up = Vector((0, 0, 1))
    b = Vector((*base, 0))
    tip = b + axis * length + up * lift
    edge_drop = up * (-fold * width)
    half = side * width / 2
    # The whole scanned rectangle, folded down from the midrib, so the leaf keeps its own outline.
    verts = [b + half + edge_drop, b, b - half + edge_drop, tip + half + edge_drop, tip, tip - half + edge_drop]
    um = (u0 + u1) / 2
    uvs = [(u0, v0), (um, v0), (u1, v0), (u0, v1), (um, v1), (u1, v1)]
    faces = [(0, 1, 4, 3), (1, 2, 5, 4)]
    shade = rng.uniform(0.8, 1.08)
    tint = (shade * rng.uniform(0.94, 1.04), shade, shade * rng.uniform(0.85, 1.0), 1.0)
    obj = add_object("Leaf", [tuple(v) for v in verts], faces, uvs, material, tint)
    for polygon in obj.data.polygons:
        if polygon.normal.z < 0:
            polygon.flip()
    return obj


def ribbon(material, points, width, tint=(1, 1, 1, 1)):
    """A flat strip along `points` facing up, for twigs and needles."""
    verts, faces = [], []
    for k, (x, y, z) in enumerate(points):
        nxt = points[min(k + 1, len(points) - 1)]
        prv = points[max(k - 1, 0)]
        d = Vector((nxt[0] - prv[0], nxt[1] - prv[1], 0)).normalized()
        side = Vector((-d.y, d.x, 0)) * width * (1 - 0.7 * k / max(1, len(points) - 1)) / 2
        verts += [(x - side.x, y - side.y, z), (x + side.x, y + side.y, z)]
        if k:
            faces.append((2 * k - 2, 2 * k - 1, 2 * k + 1, 2 * k))
    obj = add_object("Twig", verts, faces, None, material, tint)
    for polygon in obj.data.polygons:
        if polygon.normal.z < 0:
            polygon.flip()
    return obj


def curve(start, direction, length, bend, steps=8, z0=0.0, z1=0.0):
    points, d = [], Vector(direction).normalized()
    p = Vector(start)
    for k in range(steps + 1):
        t = k / steps
        points.append((p.x, p.y, z0 + (z1 - z0) * t))
        d = (d + Vector((-d.y, d.x)) * bend / steps).normalized()
        p = p + d * length / steps
    return points


def sprig(origin, leaf_mat, twig_mat, density, droop):
    """A twig rising through the cell with leaves alternating on both sides, larger towards the base."""
    ox, oy = origin
    stem = curve((ox + 0.5, oy + 0.04), (rng.uniform(-0.08, 0.08), 1.0), 0.86, rng.uniform(-0.35, 0.35), z0=0.0, z1=0.02)
    ribbon(twig_mat, stem, 0.018)
    count = density
    for k in range(count):
        t = 0.12 + 0.86 * k / count
        index = min(len(stem) - 2, int(t * (len(stem) - 1)))
        a, b = Vector(stem[index][:2]), Vector(stem[index + 1][:2])
        along = (b - a).normalized()
        side = 1 if k % 2 else -1
        angle = math.radians(rng.uniform(35, 65)) * side
        direction = Vector((along.x * math.cos(angle) - along.y * math.sin(angle), along.x * math.sin(angle) + along.y * math.cos(angle)))
        length = rng.uniform(0.2, 0.28) * (1.15 - 0.45 * t)
        base = a + (b - a) * rng.random()
        leaf(leaf_mat, (base.x, base.y), direction, length, lift=0.02 + 0.03 * t - droop * length)
    tip = Vector(stem[-1][:2])
    leaf(leaf_mat, (tip.x, tip.y - 0.03), (stem[-1][0] - stem[-3][0], stem[-1][1] - stem[-3][1]), 0.16, lift=0.06)


def cluster(origin, leaf_mat):
    """Leaves radiating from the cell centre in two layers, for dense crown fill."""
    cx, cy = origin[0] + 0.5, origin[1] + 0.5
    for layer, (count, length, lift) in enumerate(((11, 0.36, 0.0), (8, 0.27, 0.06))):
        for k in range(count):
            a = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / count + layer * 0.4
            direction = (math.cos(a), math.sin(a))
            start = (cx + direction[0] * 0.03, cy + direction[1] * 0.03)
            leaf(leaf_mat, start, direction, length * rng.uniform(0.85, 1.1), lift=lift + 0.02)


def pine_tuft(origin, twig_mat, needle_mat):
    """A bottlebrush of needles round a short twig, the way a stone pine's shoots look from above."""
    ox, oy = origin
    stem = curve((ox + 0.5, oy + 0.2), (0, 1), 0.62, rng.uniform(-0.2, 0.2))
    ribbon(twig_mat, stem, 0.03)
    for k in range(190):
        t = rng.uniform(0.0, 1.0)
        index = min(len(stem) - 2, int(t * (len(stem) - 1)))
        base = Vector(stem[index][:2])
        along = (Vector(stem[index + 1][:2]) - base).normalized()
        a = rng.uniform(-math.pi, math.pi)
        spread = Vector((math.cos(a), math.sin(a)))
        direction = (spread * 0.8 + along * 0.8).normalized()
        length = rng.uniform(0.12, 0.18) * (1.0 - 0.35 * t)
        end = base + direction * length
        shade = rng.uniform(0.75, 1.15)
        ribbon(needle_mat, [(base.x, base.y, 0.01), (end.x, end.y, 0.02 + 0.03 * rng.random())], 0.011,
               tint=(shade, shade, shade, 1.0))


def setup_scene():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = SAMPLES
    scene.cycles.use_denoising = False
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    camera_data = bpy.data.cameras.new("Top")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 2.0
    camera = bpy.data.objects.new("Top", camera_data)
    camera.location = (1.0, 1.0, 5.0)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup_scene()
    leaf_mat = leaf_material()
    twig_mat = flat_material("Twig", TWIG_COLOUR)
    needle_mat = flat_material("Needle", (0.09, 0.17, 0.06))
    sprig((0, 0), leaf_mat, twig_mat, density=22, droop=0.05)
    sprig((1, 0), leaf_mat, twig_mat, density=30, droop=0.1)
    cluster((0, 1), leaf_mat)
    pine_tuft((1, 1), twig_mat, needle_mat)

    output = atlas.output_folder(NAME)
    output.mkdir(parents=True, exist_ok=True)
    temp = atlas.scratch_folder(NAME)
    set_normal_pass(False)
    atlas.render(temp / "albedo.exr")
    set_normal_pass(True)
    atlas.render(temp / "normal.exr")

    albedo = atlas.read_exr(temp / "albedo.exr")
    atlas.save_albedo(albedo, output / f"{NAME}_albedo.png", DILATE_STEPS)
    atlas.save_normal(atlas.read_exr(temp / "normal.exr"), output / f"{NAME}_normal.png")
    atlas.save_mask(np.ones_like(albedo[..., 3]), LEAF_SMOOTHNESS, output / f"{NAME}_mask.png")
    print(f"Leaf cards written to {output}")


main()
