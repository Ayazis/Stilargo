"""Renders the wheat-card atlas the countryside wheat fields are dressed with (build_countryside.py, `WheatPatch`).

Ripe bearded wheat is modelled stalk by stalk (a thin straw stem, a few dry leaves, an ear of grains in two zigzag rows
with awns) and rendered side-on: the camera looks horizontally at the cards' plane, so each cell is what a vertical card
shows. Every cell holds 1 m x 1 m of wheat, the ground along its bottom edge. The atlas is 2 x 2 cells:
    (0, 0) dense: many upright stalks, the bulk of a field;
    (1, 0) sparse: fewer, paler stalks with more leaf, for thinner patches;
    (0, 1) leaning: stalks bent one way by wind and the weight of their ears;
    (1, 1) heavy: long ears nodding over, deep gold.
Writes Assets/_Project/Art/Textures/wheat_cards/wheat_cards_{albedo,normal,mask}.png: albedo alpha = coverage; normal
in tangent space (+X right, +Y up the card, +Z towards the viewer); mask = HDRP mask map with the shade deep among the
stalks as ambient occlusion and the straw's sheen as smoothness. Procedural colours, no source textures.
Run headless from the repo root (--output renders a trial set elsewhere):
    blender --background --factory-startup --python Tools/Art/make_wheat_cards.py -- [--output <folder>]
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402

NAME = "wheat_cards"
SIZE = 2048
SAMPLES = 32
DILATE_STEPS = 24
CELLS = 2  # per atlas side
CAMERA_DISTANCE = 5.0
SMOOTHNESS = 0.4  # ripe straw has a waxy sheen

# Ambient occlusion: the crevices of an ear (from the render), and the shade deep down among the stalks of a field,
# which grows towards the ground (a height ramp over the cell).
CREVICE_DISTANCE = 0.012
CREVICE_SAMPLES = 16
GROUND_OCCLUSION = 0.3  # light left at the foot of the stalks
OCCLUSION_RAMP = (0.1, 0.72)  # cell heights over which the shade lifts

# Sizes in metres, from ripe bread wheat.
STEM_RADIUS = (0.0022, 0.0015)  # foot, top
STEM_SIDES = 6
STEM_STEPS = 12
SPIKELET_SPACING = 0.005  # along the ear, between the alternating spikelets
SPIKELET_SPLAY = math.radians(30)  # spikelets angle out of the ear's axis
GRAINS_PER_SPIKELET = 3
GRAIN_SIZE = (0.003, 0.0024, 0.0052)  # semi-axes: across the ear, through it, along the spikelet
GRAIN_GAP = 0.0024  # sideways spacing of the grains in a spikelet
AWN_RADIUS = (0.0007, 0.0003)  # thick enough to survive the atlas resolution (about a millimetre per texel)
AWN_SIDES = 3
AWN_STEPS = 3
LEAF_WIDTH = 0.009
LEAF_STEPS = 6
DEPTH_SPREAD = 0.1  # stalks are staggered towards and away from the camera so they overlap in a fixed order
TILLERS = (2, 5)  # stalks grown from one seed; their feet stand close together and they fan out a little
TILLER_SPREAD = 0.02
TILLER_FAN = math.radians(3)  # extra lean per TILLER_SPREAD a stalk's foot is off the plant's centre

# Linear albedo, PBR-valid. Ears are golden; the straw paler; the stem foot greyer where it stays in shade and damp.
EAR_GOLD = Vector((0.63, 0.43, 0.14))
EAR_DEEP = Vector((0.6, 0.37, 0.1))
EAR_PALE = Vector((0.68, 0.55, 0.28))
STRAW = Vector((0.66, 0.54, 0.29))
STRAW_FOOT = Vector((0.33, 0.28, 0.15))
LEAF_DRY = Vector((0.46, 0.37, 0.2))
AWN_LIGHTEN = 1.08
MAX_ALBEDO = 0.85

rng = random.Random(29)


@dataclass
class Variant:
    """How the stalks of one atlas cell grow. Lengths in metres, angles in degrees."""
    stalks: int
    stem_length: tuple  # ground to the foot of the ear
    lean: tuple  # off vertical at the top of the stem; positive leans right
    nod: tuple  # how much further the ear bends over along its length
    ear_length: tuple
    awn_length: tuple
    leaves: tuple  # per stalk
    ear: Vector  # colour of most ears
    pale_share: float  # stalks in the paler, bleached colour instead


# Enough stalks of nearly even height that the ears form a dense golden band along the top of each card: a ripe crop
# is a level sea of ears with the straw hidden below.
DENSE = Variant(stalks=48, stem_length=(0.7, 0.84), lean=(-6, 6), nod=(6, 22), ear_length=(0.075, 0.095),
                awn_length=(0.03, 0.05), leaves=(0, 1), ear=EAR_GOLD, pale_share=0.25)
SPARSE = Variant(stalks=28, stem_length=(0.64, 0.8), lean=(-8, 8), nod=(6, 26), ear_length=(0.07, 0.09),
                 awn_length=(0.03, 0.045), leaves=(1, 2), ear=EAR_GOLD, pale_share=0.55)
LEANING = Variant(stalks=40, stem_length=(0.7, 0.82), lean=(10, 22), nod=(15, 35), ear_length=(0.075, 0.095),
                  awn_length=(0.03, 0.05), leaves=(0, 1), ear=EAR_GOLD, pale_share=0.35)
HEAVY = Variant(stalks=46, stem_length=(0.72, 0.84), lean=(-7, 7), nod=(25, 55), ear_length=(0.09, 0.11),
                awn_length=(0.035, 0.055), leaves=(0, 1), ear=EAR_DEEP, pale_share=0.1)
CELL_VARIANTS = {(0, 0): DENSE, (1, 0): SPARSE, (0, 1): LEANING, (1, 1): HEAVY}
STALK_MARGIN = 0.08  # stalk feet stay this far inside the cell's sides
EAR_MARGIN = 0.035  # and so do the ears and awns, so no cell bleeds into the next


def unit_sphere(segments, rings):
    """Points and outward-wound faces of a UV sphere of radius 1, copied for every grain.

    bmesh's own sphere operator walks the whole mesh on every call, far too slow for thousands of grains.
    """
    points = [Vector((0.0, 0.0, -1.0))]
    for r in range(1, rings):
        phi = -math.pi / 2 + math.pi * r / rings
        points += [Vector((math.cos(phi) * math.cos(a), math.cos(phi) * math.sin(a), math.sin(phi)))
                   for a in (2 * math.pi * j / segments for j in range(segments))]
    points.append(Vector((0.0, 0.0, 1.0)))
    ring = lambda r, j: 1 + (r - 1) * segments + j % segments
    faces = [(0, ring(1, j), ring(1, j + 1)) for j in range(segments)]
    faces += [(ring(r, j), ring(r + 1, j), ring(r + 1, j + 1), ring(r, j + 1))
              for r in range(1, rings - 1) for j in range(segments)]
    faces += [(ring(rings - 1, j), len(points) - 1, ring(rings - 1, j + 1)) for j in range(segments)]
    outward = []
    for face in faces:
        a, b, c = (points[i] for i in face[:3])
        centre = sum((points[i] for i in face), Vector()) / len(face)
        outward.append(face if (b - a).cross(c - a).dot(centre) > 0 else tuple(reversed(face)))
    return points, outward


UNIT_SPHERE_POINTS, UNIT_SPHERE_FACES = unit_sphere(segments=8, rings=6)


def clamp_colour(colour):
    return Vector([min(MAX_ALBEDO, max(0.02, c)) for c in colour])


def jitter(colour, amount):
    return clamp_colour(Vector([c * rng.uniform(1 - amount, 1 + amount) for c in colour]))


# ---------------------------------------------------------------- geometry

class WheatMesh:
    """One bmesh for the whole atlas, with a colour per face corner the material shows as emission."""

    def __init__(self):
        self.bm = bmesh.new()
        self.colour = self.bm.loops.layers.float_color.new("colour")

    def _paint(self, faces, colour):
        for face in faces:
            face.smooth = True
            for loop in face.loops:
                loop[self.colour] = (*colour, 1.0)

    def tube(self, points, radii, sides, colour):
        """A round tube along `points` with a radius per point, closed at neither end (both ends are hidden)."""
        rings = []
        last = len(points) - 1
        normal = (points[1] - points[0]).orthogonal().normalized()
        for k, point in enumerate(points):
            tangent = (points[min(k + 1, last)] - points[max(k - 1, 0)]).normalized()
            normal = (normal - tangent * normal.dot(tangent)).normalized()
            binormal = tangent.cross(normal)
            rings.append([self.bm.verts.new(point + (normal * math.cos(a) + binormal * math.sin(a)) * radii[k])
                          for a in (2 * math.pi * j / sides for j in range(sides))])
        faces = []
        for a, b in zip(rings, rings[1:]):
            for j in range(sides):
                n = (j + 1) % sides
                faces.append(self.bm.faces.new([a[j], a[n], b[n], b[j]]))
        self._paint(faces, colour)

    def ellipsoid(self, centre, axis, across, semi_axes, colour):
        """An ellipsoid with its long semi-axis along `axis` and its first one along `across`."""
        z = axis.normalized()
        x = (across - z * across.dot(z)).normalized()
        y = z.cross(x)
        basis = Matrix((x * semi_axes[0], y * semi_axes[1], z * semi_axes[2])).transposed()
        verts = [self.bm.verts.new(centre + basis @ point) for point in UNIT_SPHERE_POINTS]
        self._paint([self.bm.faces.new([verts[i] for i in face]) for face in UNIT_SPHERE_FACES], colour)

    def ribbon(self, points, widths, facing, colour):
        """A flat strip along `points`, turned towards `facing` as far as its path allows."""
        left, right = [], []
        last = len(points) - 1
        for k, point in enumerate(points):
            tangent = (points[min(k + 1, last)] - points[max(k - 1, 0)]).normalized()
            side = tangent.cross(facing).normalized() * widths[k] / 2
            left.append(self.bm.verts.new(point - side))
            right.append(self.bm.verts.new(point + side))
        faces = [self.bm.faces.new([left[k], right[k], right[k + 1], left[k + 1]]) for k in range(last)]
        self._paint(faces, colour)

    def to_object(self, material):
        mesh = bpy.data.meshes.new("Wheat")
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(material)
        obj = bpy.data.objects.new("Wheat", mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def bend(direction, angle):
    """`direction` turned by `angle` (radians) in the card's plane (XZ), clockwise, so positive leans right."""
    return Matrix.Rotation(angle, 3, "Y") @ direction


def arc(start, direction, length, turn, steps):
    """Points along a path that turns steadily by `turn` radians over its length; returns points and end direction."""
    points, d = [start.copy()], direction.normalized()
    for _ in range(steps):
        d = bend(d, turn / steps)
        points.append(points[-1] + d * length / steps)
    return points, d


# ---------------------------------------------------------------- one stalk

@dataclass
class StalkColours:
    ear: Vector
    straw: Vector
    leaf: Vector


def stalk_colours(variant):
    """A colour set per stalk: ripe stalks differ in how golden or bleached they are and in their brightness."""
    ear = EAR_PALE if rng.random() < variant.pale_share else variant.ear
    shade = rng.uniform(0.86, 1.08)
    tone = Vector((rng.uniform(0.97, 1.03), 1.0, rng.uniform(0.82, 1.12)))
    tint = lambda c: clamp_colour(Vector([a * b * shade for a, b in zip(c, tone)]))
    return StalkColours(tint(ear), tint(STRAW), tint(LEAF_DRY))


def stem_path(foot, variant, fan):
    """The straw's centre line from the ground to the ear, its lean (plus `fan` radians) growing with height."""
    lean = math.radians(rng.uniform(*variant.lean)) + fan
    length = rng.uniform(*variant.stem_length)
    points, _ = arc(foot, Vector((0, 0, 1)), length, lean, STEM_STEPS)
    for point in points:
        point.y += rng.uniform(-0.002, 0.002)
    return points


def grow_stem(mesh, points, colours):
    """A tube along the stem path, fading from the shaded foot to the sunlit straw."""
    radii = [STEM_RADIUS[0] + (STEM_RADIUS[1] - STEM_RADIUS[0]) * k / STEM_STEPS for k in range(STEM_STEPS + 1)]
    # One tube per stretch, each in its own colour.
    for k in range(STEM_STEPS):
        t = (k + 0.5) / STEM_STEPS
        colour = STRAW_FOOT.lerp(colours.straw, min(1.0, t * 2.2))
        mesh.tube(points[k:k + 2], radii[k:k + 2], STEM_SIDES, colour)


def leaf_path(node, side):
    """A blade rising out of the stem towards `side` (-1 left, 1 right), then arching over and down."""
    start_angle = math.radians(rng.uniform(25, 50)) * side
    length = rng.uniform(0.13, 0.24)
    droop = math.radians(rng.uniform(70, 130)) * side
    return arc(node, bend(Vector((0, 0, 1)), start_angle), length, droop, LEAF_STEPS)[0]


def grow_leaves(mesh, stem, variant, colours, bounds):
    """Dry, drooping blades from the lower nodes of the stem, each to the side where it stays within `bounds` (x)."""
    count = rng.randint(*variant.leaves)
    for _ in range(count):
        node = stem[int(rng.uniform(0.18, 0.6) * (len(stem) - 1))]
        side = rng.choice((-1, 1))
        points = leaf_path(node, side)
        if shift_inside(points, *bounds) != 0.0:
            points = leaf_path(node, -side)
        if shift_inside(points, *bounds) != 0.0:
            continue
        for j, point in enumerate(points):
            point.y += math.sin(j * 0.9) * 0.01
        widths = [LEAF_WIDTH * math.sin(math.pi * min(0.95, 0.15 + j / LEAF_STEPS)) for j in range(LEAF_STEPS + 1)]
        facing = Vector((rng.uniform(-0.3, 0.3), -1.0, rng.uniform(-0.2, 0.2)))
        mesh.ribbon(points, widths, facing, jitter(colours.leaf, 0.1))


@dataclass
class Spikelet:
    """Where a spikelet sits on the ear: its foot on the rachis, the ear's axis and face there, the row it is in (-1 or
    1) and how far up the ear it is (0..1)."""
    base: Vector
    axis: Vector
    face: Vector
    side: int
    t: float


@dataclass
class EarLook:
    colour: Vector
    awn_length: float
    nod: float


def grow_ear(mesh, stem, variant, colours):
    """Spikelets alternating up both sides of the rachis, each a fan of grains with awns; the ear nods over."""
    length = rng.uniform(*variant.ear_length)
    direction = (stem[-1] - stem[-2]).normalized()
    nod = math.radians(rng.uniform(*variant.nod)) * (1 if direction.x >= 0 else -1)
    count = max(6, round(length / SPIKELET_SPACING))
    rachis, _ = arc(stem[-1], direction, length, nod, count)
    # The ear is flat: seen face-on its two rows of spikelets zigzag wide, seen edge-on it is a narrow braid.
    roll = rng.uniform(0, math.pi)
    look = EarLook(colours.ear, rng.uniform(*variant.awn_length), nod)
    for k in range(count):
        axis = (rachis[k + 1] - rachis[k]).normalized()
        face = Matrix.Rotation(roll, 3, axis) @ bend(axis, math.pi / 2)
        grow_spikelet(mesh, Spikelet(rachis[k], axis, face, 1 if k % 2 else -1, k / (count - 1)), look)


def grow_spikelet(mesh, spikelet, look):
    """A fan of grains angled out of the ear, the outer ones carrying an awn."""
    axis, face, side, t = spikelet.axis, spikelet.face, spikelet.side, spikelet.t
    through = axis.cross(face)
    swell = 0.7 + 0.3 * math.sin(math.pi * min(1.0, 0.25 + t))  # narrower at the base and the tip of the ear
    out = (axis * math.cos(SPIKELET_SPLAY) + face * side * math.sin(SPIKELET_SPLAY)).normalized()
    grains = 2 if t > 0.85 else GRAINS_PER_SPIKELET
    for g in range(grains):
        spread = g - (grains - 1) / 2
        centre = spikelet.base + out * GRAIN_SIZE[2] * swell + through * spread * GRAIN_GAP * swell
        grain_axis = (out + through * spread * 0.35).normalized()
        size = tuple(s * swell * rng.uniform(0.9, 1.08) for s in GRAIN_SIZE)
        mesh.ellipsoid(centre, grain_axis, face, size, jitter(look.colour, 0.06))
        if spread == 0:
            continue
        awn = (axis + face * side * 0.28 + Vector([rng.uniform(-0.08, 0.08) for _ in range(3)])).normalized()
        reach = look.awn_length * (0.6 + 0.5 * t) * rng.uniform(0.85, 1.15)
        points, _ = arc(centre + grain_axis * size[2], awn, reach, look.nod * 0.3, AWN_STEPS)
        radii = [AWN_RADIUS[0] + (AWN_RADIUS[1] - AWN_RADIUS[0]) * j / AWN_STEPS for j in range(AWN_STEPS + 1)]
        mesh.tube(points, radii, AWN_SIDES, clamp_colour(look.colour * AWN_LIGHTEN))


def ear_reach(variant):
    """How far an ear and its awns can stick out sideways from the top of its stem, for keeping it in the cell."""
    lean = math.radians(max(abs(a) for a in variant.lean) + max(variant.nod))
    return math.sin(lean) * (variant.ear_length[1] + variant.awn_length[1]) + 0.02


def shift_inside(points, low, high):
    """How far to move a stem sideways so it stays between `low` and `high`."""
    xs = [point.x for point in points]
    return max(0.0, low - min(xs)) - max(0.0, max(xs) - high)


def plant_cell(mesh, column, row, variant):
    """The cell's stalks in plants of a few tillers each, spread evenly across it, every ear kept inside the cell."""
    origin = Vector((column, 0.0, row))
    reach = ear_reach(variant)
    low, high = column + EAR_MARGIN + reach, column + 1 - EAR_MARGIN - reach
    plants = math.ceil(variant.stalks / (sum(TILLERS) / 2))
    planted = 0
    for k in range(plants):
        centre = STALK_MARGIN + (1 - 2 * STALK_MARGIN) * (k + rng.uniform(0.1, 0.9)) / plants
        depth = rng.uniform(-DEPTH_SPREAD, DEPTH_SPREAD)
        for _ in range(min(rng.randint(*TILLERS), variant.stalks - planted)):
            offset = rng.gauss(0, TILLER_SPREAD)
            foot = origin + Vector((centre + offset, depth + rng.uniform(-TILLER_SPREAD, TILLER_SPREAD), 0.0))
            stem = stem_path(foot, variant, offset / TILLER_SPREAD * TILLER_FAN)
            shift = Vector((shift_inside(stem, low, high), 0.0, 0.0))
            stem = [point + shift for point in stem]
            colours = stalk_colours(variant)
            grow_stem(mesh, stem, colours)
            grow_leaves(mesh, stem, variant, colours, (column + EAR_MARGIN, column + 1 - EAR_MARGIN))
            grow_ear(mesh, stem, variant, colours)
            planted += 1


# ---------------------------------------------------------------- material and passes

def wheat_material():
    """Flat emission of the face colour, or of the tangent normal or the crevice occlusion, chosen per pass."""
    material = bpy.data.materials.new("Wheat")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    colour = nodes.new("ShaderNodeAttribute")
    colour.attribute_type = "GEOMETRY"
    colour.attribute_name = "colour"
    occlusion = nodes.new("ShaderNodeAmbientOcclusion")
    occlusion.samples = CREVICE_SAMPLES
    occlusion.inputs["Distance"].default_value = CREVICE_DISTANCE
    occlusion_colour = nodes.new("ShaderNodeCombineXYZ")
    for channel in ("X", "Y", "Z"):
        links.new(occlusion.outputs["AO"], occlusion_colour.inputs[channel])
    result = colour.outputs["Color"]
    for pass_name, value in (("NormalPass", tangent_normal_as_colour(nodes, links)),
                             ("OcclusionPass", occlusion_colour.outputs["Vector"])):
        switch = nodes.new("ShaderNodeValue")
        switch.name = pass_name
        switch.outputs[0].default_value = 0.0
        choose = nodes.new("ShaderNodeMix")
        choose.data_type = "RGBA"
        links.new(switch.outputs[0], choose.inputs["Factor"])
        links.new(result, choose.inputs["A"])
        links.new(value, choose.inputs["B"])
        result = choose.outputs["Result"]
    emission = nodes.new("ShaderNodeEmission")
    links.new(result, emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def tangent_normal_as_colour(nodes, links):
    """The shading normal in the card's tangent space mapped to 0..1: +X right, +Y up (world Z), +Z to the camera."""
    geometry = nodes.new("ShaderNodeNewGeometry")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geometry.outputs["Normal"], split.inputs["Vector"])
    towards_camera = nodes.new("ShaderNodeMath")
    towards_camera.operation = "MULTIPLY"
    towards_camera.inputs[1].default_value = -1.0
    links.new(split.outputs["Y"], towards_camera.inputs[0])
    tangent = nodes.new("ShaderNodeCombineXYZ")
    links.new(split.outputs["X"], tangent.inputs["X"])
    links.new(split.outputs["Z"], tangent.inputs["Y"])
    links.new(towards_camera.outputs["Value"], tangent.inputs["Z"])
    scale = nodes.new("ShaderNodeVectorMath")
    scale.operation = "MULTIPLY_ADD"
    scale.inputs[1].default_value = (0.5, 0.5, 0.5)
    scale.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(tangent.outputs["Vector"], scale.inputs[0])
    return scale.outputs["Vector"]


def select_pass(material, pass_name):
    for name in ("NormalPass", "OcclusionPass"):
        material.node_tree.nodes[name].outputs[0].default_value = 1.0 if name == pass_name else 0.0


def setup_scene():
    """An orthographic camera looking horizontally (+Y) at the 2 x 2 m wall of cells, Z up."""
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
    camera_data = bpy.data.cameras.new("Side")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = float(CELLS)
    camera = bpy.data.objects.new("Side", camera_data)
    camera.location = (CELLS / 2, -CAMERA_DISTANCE, CELLS / 2)
    camera.rotation_euler = (math.pi / 2, 0.0, 0.0)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera


def field_shade(occlusion_render):
    """Crevice occlusion times the shade that deepens towards the ground in every cell."""
    occlusion = atlas.unpremultiply(occlusion_render, 1.0)[..., 0]
    rows = np.arange(SIZE, dtype=np.float32)
    height_in_cell = (rows % (SIZE / CELLS)) / (SIZE / CELLS)  # pixel rows run bottom-up, like the cells
    low, high = OCCLUSION_RAMP
    t = np.clip((height_in_cell - low) / (high - low), 0.0, 1.0)
    ramp = GROUND_OCCLUSION + (1 - GROUND_OCCLUSION) * t * t * (3 - 2 * t)
    return occlusion * ramp[:, None]


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup_scene()
    material = wheat_material()
    mesh = WheatMesh()
    for (column, row), variant in CELL_VARIANTS.items():
        plant_cell(mesh, column, row, variant)
    mesh.to_object(material)

    output = atlas.output_folder(NAME)
    output.mkdir(parents=True, exist_ok=True)
    temp = atlas.scratch_folder(NAME)
    for pass_name in ("AlbedoPass", "NormalPass", "OcclusionPass"):
        select_pass(material, pass_name)
        atlas.render(temp / f"{pass_name}.exr")

    albedo = atlas.read_exr(temp / "AlbedoPass.exr")
    atlas.save_albedo(albedo, output / f"{NAME}_albedo.png", DILATE_STEPS)
    atlas.save_normal(atlas.read_exr(temp / "NormalPass.exr"), output / f"{NAME}_normal.png")
    atlas.save_mask(field_shade(atlas.read_exr(temp / "OcclusionPass.exr")), SMOOTHNESS, output / f"{NAME}_mask.png")
    print(f"Wheat cards written to {output}")


main()
