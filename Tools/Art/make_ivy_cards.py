"""Renders the ivy-card atlas a ruin's ivy is dressed with (Tools/Art/kit/ivy.py).

Common ivy (Hedera helix), modelled here: climbing shoots with three- to five-lobed leaves 5-10 cm long, dark glossy
green with pale veins, and the rounder, unlobed leaves and black berry clusters of old, bushy ivy. The atlas is 2 x 2
cells (keep in step with kit/ivy.py):
    (0, 0) shoot A, (1, 0) shoot B: a stem with leaves on both sides, its foot at the bottom centre of the cell;
    (0, 1) bush: old ivy's round leaves and berries spreading from the cell centre, for the heads on wall tops;
    (1, 1) old shoot: a shoot with yellowed, red-brown and dead leaves, for the tenth of the ivy that is dying back.
Writes Assets/_Project/Art/Textures/ivy_cards/ivy_cards_{albedo,normal,mask}.png (albedo alpha = coverage; normal in
tangent space, +Y towards the tip). Run headless from the repo root (--output renders a trial set elsewhere):
    blender --background --factory-startup --python Tools/Art/make_ivy_cards.py -- [--output <folder>]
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

NAME = "ivy_cards"
SIZE = 1024  # cards seen from the RTS camera need no more; a quarter of the memory of 2048
SAMPLES = 16
DILATE_STEPS = 24
IVY_SMOOTHNESS = 0.55  # ivy leaves are waxy and catch the light
# Linear albedo of the leaves: ivy is a deep, slightly blue green, dark on old shoots; a few leaves yellowed, reddened
# or dead, and those dull too.
GREENS = ((0.026, 0.045, 0.024), (0.03, 0.053, 0.027), (0.035, 0.061, 0.03), (0.043, 0.072, 0.034))
YELLOWED = (0.09, 0.095, 0.035)
REDDENED = (0.08, 0.04, 0.025)
DEAD = (0.1, 0.07, 0.045)
VEIN_LIFT = 1.7  # veins are this many times lighter than their leaf
STEM_COLOUR = (0.07, 0.05, 0.03)
BERRY_COLOUR = (0.03, 0.03, 0.035)
# A juvenile leaf's outline round its blade's middle: (degrees from the tip, reach), the base notch at 180.
LOBED = ((0, 1.0), (24, 0.5), (48, 0.8), (76, 0.42), (102, 0.55), (150, 0.36), (180, 0.3))
# An old leaf: unlobed, a pointed oval.
UNLOBED = ((0, 1.0), (30, 0.82), (60, 0.66), (100, 0.6), (140, 0.48), (180, 0.36))
VEIN_ANGLES = {LOBED: (0, 48, -48, 102, -102), UNLOBED: (0, 40, -40)}
OUTLINE_STEPS = 12  # points between neighbouring outline entries
FOLD = 0.18  # the leaf's halves lift along its midrib by this share of their width
VEIN_WIDTH = 0.006
STEM_WIDTH = 0.02
PETIOLE_WIDTH = 0.008
# Everything stays inside its cell, so no card shows a neighbour's leaves: a shoot's stem and leaves (cell units), the
# bush's two rings of leaves (start, length) and the leaves filling its middle.
SHOOT_STEM = 0.74
SHOOT_LEAF = (0.17, 0.23)
SHOOT_TIP_LEAF = 0.1
BUSH_RINGS = ((13, 0.07, 0.21), (9, 0.12, 0.16))
BUSH_MIDDLE_LEAVES = 5

rng = random.Random(29)


def emission_material(name):
    """Flat colour from the object's 'tint', switchable to its world normal for the normal pass."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    tint = nodes.new("ShaderNodeAttribute")
    tint.attribute_type = "OBJECT"
    tint.attribute_name = "tint"
    mottle = nodes.new("ShaderNodeTexNoise")
    mottle.inputs["Scale"].default_value = 60.0
    shade = nodes.new("ShaderNodeMapRange")
    shade.inputs["To Min"].default_value = 0.85
    shade.inputs["To Max"].default_value = 1.15
    links.new(mottle.outputs["Fac"], shade.inputs["Value"])
    mottled = nodes.new("ShaderNodeVectorMath")
    mottled.operation = "SCALE"
    links.new(tint.outputs["Vector"], mottled.inputs[0])
    links.new(shade.outputs["Result"], mottled.inputs["Scale"])
    pass_switch = nodes.new("ShaderNodeValue")
    pass_switch.name = "NormalPass"
    geometry = nodes.new("ShaderNodeNewGeometry")
    as_colour = nodes.new("ShaderNodeVectorMath")
    as_colour.operation = "MULTIPLY_ADD"
    as_colour.inputs[1].default_value = (0.5, 0.5, 0.5)
    as_colour.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(geometry.outputs["Normal"], as_colour.inputs[0])
    choose = nodes.new("ShaderNodeMix")
    choose.data_type = "RGBA"
    links.new(pass_switch.outputs[0], choose.inputs["Factor"])
    links.new(mottled.outputs["Vector"], choose.inputs["A"])
    links.new(as_colour.outputs["Vector"], choose.inputs["B"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(choose.outputs["Result"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def set_normal_pass(enabled):
    for material in bpy.data.materials:
        node = material.node_tree.nodes.get("NormalPass")
        if node is not None:
            node.outputs[0].default_value = 1.0 if enabled else 0.0


def add_object(name, verts, faces, material, colour):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    obj["tint"] = colour
    bpy.context.collection.objects.link(obj)
    for polygon in mesh.polygons:
        if polygon.normal.z < 0:
            polygon.flip()
    return obj


def outline(shape):
    """The leaf's reach all the way round, from the tip clockwise and back: (angle radians, reach)."""
    full = list(shape) + [(-angle, reach) for angle, reach in reversed(shape[1:-1])]
    full = [(math.radians(angle % 360), reach) for angle, reach in full] + [(2 * math.pi, shape[0][1])]
    points = []
    for (a0, r0), (a1, r1) in zip(full, full[1:]):
        for k in range(OUTLINE_STEPS):
            t = k / OUTLINE_STEPS
            # Lobes are pointed, sinuses rounded: the reach eases out of the troughs and runs straight to the tips.
            eased = t if r1 > r0 else 1 - (1 - t) ** 2
            points.append((a0 + (a1 - a0) * t, r0 + (r1 - r0) * eased))
    return points


def leaf(material, base, heading, length, shape, colour):
    """One leaf on the cell floor: its petiole joins at `base`, its tip lies along `heading` (a unit 2D vector)."""
    axis = Vector((*heading, 0.0)).normalized()
    side = Vector((-axis.y, axis.x, 0.0))
    centre = Vector((*base, 0.0)) + axis * length * shape[-1][1]
    verts = [centre + Vector((0, 0, 0.02))]
    for angle, reach in outline(shape):
        across = math.sin(angle) * reach * length
        along = math.cos(angle) * reach * length
        lift = FOLD * abs(across) - 0.08 * length * (along / length) ** 2
        verts.append(centre + axis * along + side * across + Vector((0, 0, 0.02 + lift)))
    count = len(verts) - 1
    faces = [(0, 1 + k, 1 + (k + 1) % count) for k in range(count)]
    add_object("Leaf", verts, faces, material, colour)
    vein_colour = tuple(min(1.0, c * VEIN_LIFT + 0.01) for c in colour)
    for degrees in VEIN_ANGLES[shape]:
        angle = math.radians(degrees)
        reach = shape_reach(shape, degrees) * 0.85 * length
        tip = centre + axis * math.cos(angle) * reach + side * math.sin(angle) * reach
        ribbon(material, [centre + Vector((0, 0, 0.025)), tip + Vector((0, 0, 0.025 + FOLD * abs(math.sin(angle)) * reach))],
               VEIN_WIDTH, vein_colour)


def shape_reach(shape, degrees):
    for (a0, r0), (a1, r1) in zip(shape, shape[1:]):
        if a0 <= abs(degrees) <= a1:
            return r0 + (r1 - r0) * (abs(degrees) - a0) / (a1 - a0)
    return shape[-1][1]


def ribbon(material, points, width, colour):
    """A flat strip along points facing up, tapering: stems, petioles and veins."""
    verts, faces = [], []
    for k, point in enumerate(points):
        nxt, prv = points[min(k + 1, len(points) - 1)], points[max(k - 1, 0)]
        d = Vector((nxt.x - prv.x, nxt.y - prv.y, 0)).normalized()
        half = Vector((-d.y, d.x, 0)) * width * (1 - 0.6 * k / max(1, len(points) - 1)) / 2
        verts += [point - half, point + half]
        if k:
            faces.append((2 * k - 2, 2 * k - 1, 2 * k + 1, 2 * k))
    add_object("Strip", verts, faces, material, colour)


def stem_curve(start, length, bend, steps=10):
    points, heading = [], Vector((rng.uniform(-0.1, 0.1), 1.0)).normalized()
    p = Vector(start)
    for k in range(steps + 1):
        points.append(Vector((p.x, p.y, 0.01)))
        heading = (heading + Vector((-heading.y, heading.x)) * bend / steps).normalized()
        p = p + heading * length / steps
    return points


def pick_colour(dying):
    roll = rng.random()
    if roll < dying:
        return rng.choice((YELLOWED, REDDENED, DEAD))
    return rng.choice(GREENS)


def shoot(origin, material, count, dying):
    """A climbing shoot through the cell, leaves alternating on long petioles, smaller towards the tip."""
    ox, oy = origin
    stem = stem_curve((ox + 0.5, oy + 0.03), SHOOT_STEM, rng.uniform(-0.4, 0.4))
    ribbon(material, stem, STEM_WIDTH, STEM_COLOUR)
    for k in range(count):
        t = 0.08 + 0.86 * k / count
        index = min(len(stem) - 2, int(t * (len(stem) - 1)))
        a, b = stem[index], stem[index + 1]
        along = (b - a).normalized()
        sign = 1 if k % 2 else -1
        angle = math.radians(rng.uniform(40, 75)) * sign
        out = Vector((along.x * math.cos(angle) - along.y * math.sin(angle),
                      along.x * math.sin(angle) + along.y * math.cos(angle), 0.0))
        petiole = rng.uniform(0.06, 0.11) * (1.1 - 0.5 * t)
        foot = a + (b - a) * rng.random()
        joint = foot + out * petiole
        ribbon(material, [foot, joint], PETIOLE_WIDTH, STEM_COLOUR)
        heading = (out + along * rng.uniform(0.2, 0.7)).normalized()
        length = rng.uniform(*SHOOT_LEAF) * (1.15 - 0.5 * t)
        leaf(material, (joint.x, joint.y), (heading.x, heading.y), length, LOBED, pick_colour(dying))
    tip = stem[-1]
    leaf(material, (tip.x, tip.y), (0.0, 1.0), SHOOT_TIP_LEAF, LOBED, pick_colour(dying))


def bush(origin, material):
    """Old ivy's round leaves crowding out from the middle in two layers, with clusters of black berries."""
    cx, cy = origin[0] + 0.5, origin[1] + 0.5
    for layer, (count, start, length) in enumerate(BUSH_RINGS):
        for k in range(count):
            a = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / count + layer * 0.35
            direction = (math.cos(a), math.sin(a))
            foot = (cx + direction[0] * start, cy + direction[1] * start)
            leaf(material, foot, direction, length * rng.uniform(0.85, 1.1), UNLOBED, pick_colour(0.08))
    for _ in range(BUSH_MIDDLE_LEAVES):
        a = rng.uniform(0, 2 * math.pi)
        leaf(material, (cx - math.cos(a) * 0.05, cy - math.sin(a) * 0.05), (math.cos(a), math.sin(a)),
             rng.uniform(0.11, 0.14), UNLOBED, pick_colour(0.0))
    for _ in range(3):
        bx, by = cx + rng.uniform(-0.12, 0.12), cy + rng.uniform(-0.12, 0.12)
        for _ in range(9):
            berry(material, (bx + rng.uniform(-0.04, 0.04), by + rng.uniform(-0.04, 0.04)))


def berry(material, centre):
    """A small black berry: a squashed dome."""
    x, y = centre
    radius = rng.uniform(0.011, 0.016)
    ring = [Vector((x + math.cos(a) * radius, y + math.sin(a) * radius, 0.12))
            for a in (2 * math.pi * k / 8 for k in range(8))]
    top = Vector((x, y, 0.12 + radius))
    add_object("Berry", [top, *ring], [(0, 1 + k, 1 + (k + 1) % 8) for k in range(8)], material, BERRY_COLOUR)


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
    material = emission_material("Ivy")
    shoot((0, 0), material, count=11, dying=0.05)
    shoot((1, 0), material, count=14, dying=0.12)
    bush((0, 1), material)
    shoot((1, 1), material, count=10, dying=0.85)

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
    atlas.save_mask(np.ones_like(albedo[..., 3]), IVY_SMOOTHNESS, output / f"{NAME}_mask.png")
    print(f"Ivy cards written to {output}")


if __name__ == "__main__":
    main()
