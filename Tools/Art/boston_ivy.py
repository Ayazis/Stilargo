"""Boston ivy (Parthenocissus tricuspidata) leaves for the ivy textures: make_ivy_cards.py and make_ivy_mass_texture.py.

Every blade is modelled: three lobes, toothed edges, cupped along its midrib and lobe ribs, tips curling down, a tilt of
its own, on a long petiole. The ambientCG leaf scan LeafSet029 (CC0, fetched with fetch_cc0_textures.py --leaf-scans)
is projected onto the blades for their veins, normal, roughness and scattering; our outline replaces its opacity. Its
healthy leaves dress the living roles, its spotted ones the old and fallen. A leaf's colour is its role's tint (mature,
young, red, old, dying, litter; picked from the season's palette) times the scan's luminance detail, so an autumn set
is a re-render with -- --season autumn.

The scene is flat emission in Cycles, rendered once per pass into 32-bit EXRs (card_atlas.py): albedo, normal (the
blade's world normal with the scan's normal map), occlusion (leaves shading each other), smoothness and thickness.
bake_leaf_shading darkens the albedo where leaves shade each other and where their margins curl under, because seen
from the RTS camera a mat of leaves only reads as leaves through that contrast.
Lengths are metres; the camera looks down -Z, so world +X/+Y are the texture's +U/+V.
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np

sys.path.append(str(Path(__file__).resolve().parent))
import card_atlas as atlas  # noqa: E402

# --- The scans ------------------------------------------------------------------------------------------------------
SCAN_ROOT = Path("Builds/Assets/ivy_boston").resolve()  # Blender reads relative paths against the .blend
SCAN_SIZE = 1024  # a scanned leaf spans ~250 texels at this size, more than a leaf ever gets in our textures
SCAN_DILATE_STEPS = 48  # the scans' leaves are pushed out this far, so a blade wider than its scan finds leaf colour
OPAQUE = 0.5
SMOOTHNESS_SCALE = 0.7  # the scans' waxy gloss, damped: a wall of leaves at every angle scatters the sheen
FLAT_SMOOTHNESS = 0.25  # stems, petioles, tendrils
FLAT_THICKNESS = 1.0  # stems let no light through
DEFAULT_THICKNESS = 0.5  # scans without a scattering map
LUMINANCE = np.array((0.2126, 0.7152, 0.0722), dtype=np.float32)


@dataclass(frozen=True)
class ScanSet:
    """A leaf scan: its leaves in a grid of (columns, rows), their tips pointing along +U or +V, the petiole joining
    base_inset of the leaf's length in from its bounding box; damaged: the (column, row from the bottom) of the leaves
    that are old or damaged."""
    name: str
    resolution: str
    grid: tuple
    tip_axis: int
    base_inset: float
    damaged: tuple
    has_scattering: bool

    def map_path(self, suffix):
        return SCAN_ROOT / self.name / f"{self.name}_{self.resolution}-JPG_{suffix}.jpg"


U_AXIS, V_AXIS = 0, 1
LEAFSET_029 = ScanSet("LeafSet029", "4K", (3, 3), U_AXIS, 0.13, ((1, 0), (2, 0)), True)
# LeafSet017 (English ivy, white-veined) read grey-white among the Boston ivy, so only LeafSet029 is used.
SCANS = (LEAFSET_029,)


@dataclass(frozen=True)
class ScanLeaf:
    """One scanned leaf: its scan's material, where its petiole joins and where its tip is (scan UVs)."""
    material: str
    base: tuple
    tip: tuple
    is_damaged: bool


# --- Colour (linear albedo) -----------------------------------------------------------------------------------------
# Boston ivy after a century in a damp city: mature leaves a deep, slightly blue-green (mean linear albedo about
# (0.06, 0.105, 0.042): red 0.57 and blue 0.4 of green), varied from near-black shade to sunlit; new growth at the edges
# lighter and yellower; a few single leaves deep red all year (not orange: orange patches read as stickers). Old leaves
# are a dull olive-brown.
SUMMER = {
    "mature": ((0.055, 0.1, 0.04), (0.07, 0.125, 0.05), (0.045, 0.085, 0.038), (0.082, 0.14, 0.05),
               (0.036, 0.066, 0.03), (0.06, 0.11, 0.048), (0.05, 0.088, 0.045), (0.028, 0.052, 0.024)),
    "young": ((0.082, 0.15, 0.04), (0.075, 0.14, 0.045), (0.09, 0.15, 0.035)),
    "red": ((0.17, 0.045, 0.03), (0.14, 0.04, 0.03), (0.16, 0.06, 0.028)),
    "old": ((0.06, 0.058, 0.028), (0.065, 0.055, 0.03), (0.05, 0.055, 0.026)),
    "dying": ((0.28, 0.05, 0.025), (0.36, 0.12, 0.02), (0.2, 0.15, 0.035), (0.16, 0.08, 0.035), (0.12, 0.065, 0.04)),
    "litter": ((0.14, 0.085, 0.045), (0.18, 0.11, 0.05), (0.12, 0.075, 0.045), (0.22, 0.07, 0.03)),
}
AUTUMN_REDS = ((0.3, 0.05, 0.025), (0.26, 0.04, 0.03), (0.36, 0.11, 0.02), (0.2, 0.04, 0.035))
AUTUMN = {
    "mature": AUTUMN_REDS,
    "young": ((0.38, 0.16, 0.02), (0.33, 0.2, 0.025)),
    "red": AUTUMN_REDS,
    "old": SUMMER["old"],
    "dying": SUMMER["litter"],
    "litter": SUMMER["litter"],
}
SEASONS = {"summer": SUMMER, "autumn": AUTUMN}
ON_SPOTTED_SCAN = ("old", "dying", "litter")  # roles dressed with the scan's spotted, damaged leaves
OLD_SHARE = 0.04
RED_SHARE = 0.02
STEM_COLOUR = (0.11, 0.075, 0.045)
PETIOLE_COLOUR = (0.16, 0.075, 0.04)  # Boston ivy's petioles run red
TENDRIL_COLOUR = (0.15, 0.1, 0.055)

# --- The blade ------------------------------------------------------------------------------------------------------
# Outline round the blade's centre, (degrees from the tip, reach as a share of the leaf's length), mirrored; 180 is the
# notch the petiole joins. Three lobes: the middle one at the tip, the side lobes spread at ~64 degrees.
BLADE = ((0, 0.68), (34, 0.32), (64, 0.56), (104, 0.38), (148, 0.4), (180, 0.3))
BLADE_CENTRE = 0.3  # the outline's centre lies this share of the length from the petiole towards the tip
VEIN_DEGREES = (0.0, 64.0, -64.0, 148.0, -148.0)  # the main ribs the blade folds along
LOBE_JITTER = 0.12  # each lobe's reach varies by this share
SIDE_LOBE_JITTER_DEGREES = 6.0
OUTLINE_POINTS = 120
TEETH_PER_SIDE = 11
TOOTH_DEPTH = 0.07
TOOTHLESS_DEGREES = 25.0  # the margin by the notch is smooth
RINGS = (0.4, 0.75, 1.0)
CUP = 0.45  # the blade rises this many metres per metre away from its nearest rib...
CUP_LIMIT = 0.55  # ...up to this angle (radians) off the rib
DROOP = 0.22  # the margin curls down by this share of the length at the tip
TILT = 0.3  # each blade is tilted by up to this slope, so no two catch the light alike
SURFACE_LIFT = 0.002  # leaves stand this far above their own petiole
PETIOLE_SHARE = (0.5, 0.95)  # Boston ivy's petiole is nearly as long as its blade
PETIOLE_WIDTH = 0.006
PETIOLE_BEND = 0.4  # radians the petiole curves over its length
RIBBON_STEPS = 6


@dataclass(frozen=True)
class Leaf:
    """A leaf to model: where its petiole joins the blade, the way its tip points (radians), its length (metres, base
    to tip), how far towards the camera it lies, its role in the palette, and the seed of its own variation (copies of
    a leaf share it)."""
    base: tuple
    heading: float
    length: float
    lift: float
    role: str
    seed: int


def pick_role(rng, role):
    """The role a leaf gets: a few of every kind are old or red whatever their place."""
    roll = rng.random()
    if roll < OLD_SHARE:
        return "old"
    if roll < OLD_SHARE + RED_SHARE:
        return "red"
    return role


# --- Scan preparation -----------------------------------------------------------------------------------------------
def load_scan_map(path):
    """A scan map at SCAN_SIZE as raw 0..1 values (rows bottom first)."""
    image = bpy.data.images.load(str(path))
    image.colorspace_settings.name = "Non-Color"
    image.scale(SCAN_SIZE, SCAN_SIZE)
    pixels = np.empty(SCAN_SIZE * SCAN_SIZE * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(SCAN_SIZE, SCAN_SIZE, 4)


def srgb_to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, np.power((c + 0.055) / 1.055, 2.4))


def grid_slices(scan, column, row):
    columns, rows = scan.grid
    x0, x1 = SCAN_SIZE * column // columns, SCAN_SIZE * (column + 1) // columns
    y0, y1 = SCAN_SIZE * row // rows, SCAN_SIZE * (row + 1) // rows
    return slice(y0, y1), slice(x0, x1)


def leaf_ends(scan, mask, origin):
    """Where a scanned leaf's petiole joins and where its tip is, in scan UVs."""
    ys, xs = np.nonzero(mask)
    ys, xs = ys + origin[0], xs + origin[1]
    along, across = (xs, ys) if scan.tip_axis == U_AXIS else (ys, xs)
    low, high = along.min(), along.max()
    tip_across = across[along >= high - (high - low) * 0.03].mean()
    base = (low + scan.base_inset * (high - low), across.mean())
    tip = (high, tip_across)
    if scan.tip_axis == V_AXIS:
        base, tip = base[::-1], tip[::-1]
    return tuple((np.array(base) + 0.5) / SCAN_SIZE), tuple((np.array(tip) + 0.5) / SCAN_SIZE)


def prepare_scan(scan):
    """The scan as three float images for the leaf material, its leaves normalised to a mean luminance of 1:
    colour (RGB the leaf's colour, A its luminance detail), normal (OpenGL) and surface (R smoothness, G thickness);
    and its leaves."""
    opacity = load_scan_map(scan.map_path("Opacity"))[..., 0]
    colour = srgb_to_linear(load_scan_map(scan.map_path("Color"))[..., :3])
    normal = load_scan_map(scan.map_path("NormalGL"))[..., :3]
    smoothness = SMOOTHNESS_SCALE * (1.0 - load_scan_map(scan.map_path("Roughness"))[..., 0])
    thickness = (1.0 - load_scan_map(scan.map_path("Scattering"))[..., :3].mean(axis=2) if scan.has_scattering
                 else np.full_like(opacity, DEFAULT_THICKNESS))
    normalised = np.zeros((SCAN_SIZE, SCAN_SIZE, 4), dtype=np.float32)
    leaves = []
    columns, rows = scan.grid
    for column in range(columns):
        for row in range(rows):
            ys, xs = grid_slices(scan, column, row)
            mask = opacity[ys, xs] > OPAQUE
            luminance = colour[ys, xs] @ LUMINANCE
            mean = luminance[mask].mean()
            normalised[ys, xs, :3] = colour[ys, xs] / mean
            normalised[ys, xs, 3] = luminance / mean
            base, tip = leaf_ends(scan, mask, (ys.start, xs.start))
            leaves.append(ScanLeaf(scan.name, base, tip, (column, row) in scan.damaged))
    stacked = np.dstack([normalised, normal, smoothness, thickness])
    filled = atlas.dilate(stacked, opacity, SCAN_DILATE_STEPS)
    images = {"colour": float_image(f"{scan.name}_colour", filled[..., :4]),
              "normal": float_image(f"{scan.name}_normal", padded(filled[..., 4:7])),
              "surface": float_image(f"{scan.name}_surface", padded(filled[..., 7:9]))}
    return images, leaves


def padded(channels):
    """RGBA from fewer channels (zeros after, alpha 1)."""
    height, width, count = channels.shape
    rgba = np.zeros((height, width, 4), dtype=np.float32)
    rgba[..., :count] = channels
    rgba[..., 3] = 1.0
    return rgba


def float_image(name, rgba):
    image = bpy.data.images.new(name, rgba.shape[1], rgba.shape[0], alpha=True, float_buffer=True)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(rgba.astype(np.float32).ravel())
    image.pack()
    return image


# --- Material and passes --------------------------------------------------------------------------------------------
PASSES = ("albedo", "normal", "occlusion", "smoothness", "thickness")
HEIGHT_PASS = "height"
# Height for parallax is a leaf's own relief (cup, droop, tilt) round its base, not the shingling that orders the
# leaves (that ramps up the whole patch): a blade's base sits at BLADE_BASE_HEIGHT, this many metres span 0..1 (cups and
# tilts mostly rise); stems sit at STEM_HEIGHT.
HEIGHT_RANGE_METRES = 0.1
BLADE_BASE_HEIGHT = 0.4
STEM_HEIGHT = 0.2
OCCLUSION_SAMPLES = 64
FLAT_SAMPLES = 16


class ShaderGraph:
    """A few vector-math helpers over a material's node tree; inputs are sockets or constants."""

    def __init__(self, material):
        self.nodes, self.links = material.node_tree.nodes, material.node_tree.links

    def feed(self, socket, value):
        if isinstance(value, bpy.types.NodeSocket):
            self.links.new(value, socket)
        elif isinstance(value, (int, float)):
            socket.default_value = (value,) * 3 if len(getattr(socket, "default_value", ())) == 3 else value
        else:
            socket.default_value = value

    def vector_math(self, operation, *values):
        node = self.nodes.new("ShaderNodeVectorMath")
        node.operation = operation
        for socket, value in zip(node.inputs, values):
            self.feed(socket, value)
        return node.outputs["Vector"]

    def lerp(self, a, b, t):
        return self.vector_math("MULTIPLY_ADD", self.vector_math("SUBTRACT", b, a), t, a)

    def attribute(self, name):
        node = self.nodes.new("ShaderNodeAttribute")
        node.attribute_type = "GEOMETRY"
        node.attribute_name = name
        return node

    def texture(self, image, uv):
        node = self.nodes.new("ShaderNodeTexImage")
        node.image = image
        node.interpolation = "Linear"
        self.links.new(uv, node.inputs["Vector"])
        return node

    def channel(self, colour, index):
        split = self.nodes.new("ShaderNodeSeparateColor")
        self.links.new(colour, split.inputs["Color"])
        return split.outputs[index]

    def pass_output(self, name, socket):
        reroute = self.nodes.new("NodeReroute")
        reroute.name = f"Pass_{name}"
        self.links.new(socket, reroute.inputs[0])


def leaf_material(name, images, occlusion_metres):
    """Flat emission of one pass at a time (show_pass): leaves textured by their scan, ribbons flat."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    material.node_tree.nodes.clear()
    graph = ShaderGraph(material)
    uv = graph.nodes.new("ShaderNodeUVMap").outputs["UV"]
    colour = graph.texture(images["colour"], uv)
    normal_map_colour = graph.texture(images["normal"], uv).outputs["Color"]
    surface = graph.texture(images["surface"], uv).outputs["Color"]
    tint = graph.attribute("tint").outputs["Color"]
    textured = graph.attribute("textured").outputs["Fac"]

    detail = colour.outputs["Alpha"]
    graph.pass_output("albedo", graph.lerp(tint, graph.vector_math("MULTIPLY", tint, detail), textured))
    normal_map = graph.nodes.new("ShaderNodeNormalMap")
    normal_map.uv_map = "UVMap"
    graph.links.new(textured, normal_map.inputs["Strength"])
    graph.links.new(normal_map_colour, normal_map.inputs["Color"])
    graph.pass_output("normal", graph.vector_math("MULTIPLY_ADD", normal_map.outputs["Normal"], 0.5, 0.5))
    occlusion = graph.nodes.new("ShaderNodeAmbientOcclusion")
    occlusion.inputs["Distance"].default_value = occlusion_metres
    graph.pass_output("occlusion", occlusion.outputs["AO"])
    graph.pass_output("smoothness", graph.lerp(FLAT_SMOOTHNESS, graph.channel(surface, 0), textured))
    graph.pass_output("thickness", graph.lerp(FLAT_THICKNESS, graph.channel(surface, 1), textured))
    depth = graph.channel(graph.nodes.new("ShaderNodeNewGeometry").outputs["Position"], 2)
    relief = graph.vector_math("SUBTRACT", depth, graph.attribute("lift").outputs["Fac"])
    blade_height = graph.vector_math("MULTIPLY_ADD", relief, 1.0 / HEIGHT_RANGE_METRES, BLADE_BASE_HEIGHT)
    graph.pass_output(HEIGHT_PASS, graph.lerp(STEM_HEIGHT, blade_height, textured))

    emission = graph.nodes.new("ShaderNodeEmission")
    output = graph.nodes.new("ShaderNodeOutputMaterial")
    graph.links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def show_pass(name):
    for material in bpy.data.materials:
        nodes = material.node_tree.nodes
        source, emission = nodes.get(f"Pass_{name}"), nodes.get("Emission")
        if source is not None and emission is not None:
            material.node_tree.links.new(source.outputs[0], emission.inputs["Color"])


def setup_scene(centre, span, size):
    """Cycles looking straight down on a square `span` metres wide round `centre`, rendering size x size."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 0
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    camera_data = bpy.data.cameras.new("Top")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = span
    camera = bpy.data.objects.new("Top", camera_data)
    camera.location = (centre[0], centre[1], 5.0)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera


def render_passes(scratch, passes=PASSES):
    """The passes as premultiplied RGBA arrays (rows bottom first)."""
    scene = bpy.context.scene
    renders = {}
    for name in passes:
        show_pass(name)
        scene.cycles.samples = OCCLUSION_SAMPLES if name == "occlusion" else FLAT_SAMPLES
        path = scratch / f"{name}.exr"
        atlas.render(path)
        renders[name] = atlas.read_exr(path)
    return renders


def season():
    """The palette to render with: -- --season autumn, summer by default."""
    return atlas.script_argument("--season") or "summer"


# --- Geometry -------------------------------------------------------------------------------------------------------
class MeshBatch:
    """Triangles for one material, gathered and turned into a single mesh at the end."""

    def __init__(self, material):
        self.material = material
        self.verts, self.faces, self.uvs = [], [], []
        self.tints, self.textured, self.lifts = [], [], []
        self.count = 0

    def add(self, verts, faces, uvs, look):
        """look: (tint, textured by the scan, the lift it was laid at) for every vertex."""
        tint, textured, lift = look
        n = len(verts)
        self.verts.append(np.asarray(verts, dtype=np.float32))
        self.faces.append(np.asarray(faces, dtype=np.int64) + self.count)
        self.uvs.append(np.asarray(uvs, dtype=np.float32))
        self.tints.append(np.tile((*tint, 1.0), (n, 1)))
        self.textured.append(np.full(n, float(textured)))
        self.lifts.append(np.full(n, float(lift)))
        self.count += n

    def build(self, name):
        if not self.verts:
            return None
        verts, faces = np.concatenate(self.verts), np.concatenate(self.faces)
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts.tolist(), [], faces.tolist())
        mesh.uv_layers.new(name="UVMap").data.foreach_set("uv", np.concatenate(self.uvs)[faces.ravel()].ravel())
        mesh.attributes.new("tint", "FLOAT_COLOR", "POINT").data.foreach_set(
            "color", np.concatenate(self.tints).astype(np.float32).ravel())
        for attribute, values in (("textured", self.textured), ("lift", self.lifts)):
            mesh.attributes.new(attribute, "FLOAT", "POINT").data.foreach_set(
                "value", np.concatenate(values).astype(np.float32))
        mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), dtype=bool))
        mesh.materials.append(self.material)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def blade_outline(rng):
    """Reach (share of the length) at OUTLINE_POINTS angles round the blade's centre, counter-clockwise from the tip,
    toothed along the margin and varied per leaf."""
    side = SIDE_LOBE_JITTER_DEGREES * rng.uniform(-1.0, 1.0)
    shape = [(degrees + (side if 0 < degrees < 180 else 0.0),
              reach * (1.0 if degrees in (0, 180) else 1.0 + LOBE_JITTER * rng.uniform(-1.0, 1.0)))
             for degrees, reach in BLADE]
    angles = np.linspace(0.0, 360.0, OUTLINE_POINTS, endpoint=False)
    from_tip = np.where(angles <= 180.0, angles, 360.0 - angles)
    reach = np.array([eased_reach(shape, a) for a in from_tip])
    phase = (from_tip / 180.0 * TEETH_PER_SIDE) % 1.0
    toothed = from_tip < 180.0 - TOOTHLESS_DEGREES
    reach *= 1.0 + np.where(toothed, TOOTH_DEPTH * (0.5 - phase), 0.0)
    return np.radians(angles), reach


def eased_reach(shape, degrees):
    """Lobes are pointed, sinuses rounded: the reach eases out of the troughs and runs straight to the tips."""
    for (a0, r0), (a1, r1) in zip(shape, shape[1:]):
        if a0 <= degrees <= a1:
            t = (degrees - a0) / (a1 - a0)
            eased = t if r1 > r0 else 1 - (1 - t) ** 2
            return r0 + (r1 - r0) * eased
    return shape[-1][1]


def blade_mesh(rng, length):
    """The blade in its own frame: (along from the petiole, across to the left, up) per vertex, and its triangles."""
    angles, reach = blade_outline(rng)
    tilt = np.array((rng.uniform(-TILT, TILT), rng.uniform(-TILT, TILT)))
    ribs = np.radians(VEIN_DEGREES)
    off_rib = np.abs((angles[:, None] - ribs[None, :] + math.pi) % (2 * math.pi) - math.pi).min(axis=1)
    rings = []
    for t in RINGS:
        r = t * reach * length
        along, across = np.cos(angles) * r, np.sin(angles) * r
        up = CUP * r * np.minimum(off_rib, CUP_LIMIT) - DROOP * length * (r / length) ** 2
        rings.append(np.stack([along, across, up], axis=1))
    local = np.concatenate([np.zeros((1, 3)), *rings])
    local[:, 0] += BLADE_CENTRE * length
    local[:, 2] += tilt[0] * local[:, 0] + tilt[1] * local[:, 1]
    return local, ring_faces(len(angles), len(RINGS))


def ring_faces(points, rings):
    k = np.arange(points)
    nxt = (k + 1) % points
    faces = [np.stack([np.zeros(points, dtype=np.int64), 1 + k, 1 + nxt], axis=1)]
    for ring in range(rings - 1):
        inner, outer = 1 + ring * points, 1 + (ring + 1) * points
        faces.append(np.stack([inner + k, outer + k, outer + nxt], axis=1))
        faces.append(np.stack([inner + k, outer + nxt, inner + nxt], axis=1))
    return np.concatenate(faces)


def place(local, base, heading, lift):
    """World positions of points given in a leaf's frame (along, across, up)."""
    axis = np.array((math.cos(heading), math.sin(heading)))
    side = np.array((-axis[1], axis[0]))
    xy = np.asarray(base) + local[:, :1] * axis + local[:, 1:2] * side
    return np.column_stack([xy, local[:, 2] + lift])


def scan_uvs(local, length, scan_leaf):
    """The scan's leaf laid on the blade: petiole on petiole, tip towards tip, at the blade's size."""
    base, tip = np.array(scan_leaf.base), np.array(scan_leaf.tip)
    along = tip - base
    across = np.array((-along[1], along[0]))
    return base + local[:, :1] / length * along + local[:, 1:2] / length * across


class IvyModel:
    """The leaves, petioles and stems of one texture, gathered per scan material."""

    def __init__(self, palette, occlusion_metres):
        self.palette = palette
        self.scan_leaves = {"healthy": [], "damaged": []}
        self.batches = {}
        for scan in SCANS:
            images, leaves = prepare_scan(scan)
            self.batches[scan.name] = MeshBatch(leaf_material(scan.name, images, occlusion_metres))
            for scan_leaf in leaves:
                self.scan_leaves["damaged" if scan_leaf.is_damaged else "healthy"].append(scan_leaf)
        self.flat = self.batches[LEAFSET_029.name]

    def add_leaf(self, leaf):
        """A blade, its scan, its colour from its role; everything random about it comes from its seed."""
        rng = random.Random(leaf.seed)
        scan_leaf = rng.choice(self.scan_leaves["damaged" if leaf.role in ON_SPOTTED_SCAN else "healthy"])
        tint = rng.choice(self.palette[leaf.role])
        local, faces = blade_mesh(rng, leaf.length)
        verts = place(local, leaf.base, leaf.heading, leaf.lift + SURFACE_LIFT)
        self.batches[scan_leaf.material].add(verts, faces, scan_uvs(local, leaf.length, scan_leaf),
                                             (tint, True, leaf.lift + SURFACE_LIFT))

    def add_petiole(self, leaf, width=PETIOLE_WIDTH):
        """The leaf's stalk, running back from the blade's base, gently curved; returns where it starts."""
        rng = random.Random(leaf.seed + 1)
        length = leaf.length * rng.uniform(*PETIOLE_SHARE)
        bend = PETIOLE_BEND * rng.uniform(-1.0, 1.0)
        points, heading = [np.array(leaf.base, dtype=float)], leaf.heading + math.pi
        for _ in range(RIBBON_STEPS):
            heading += bend / RIBBON_STEPS
            points.append(points[-1] + length / RIBBON_STEPS * np.array((math.cos(heading), math.sin(heading))))
        self.add_ribbon(points[::-1], width, (PETIOLE_COLOUR, leaf.lift))
        return tuple(points[-1])

    def add_ribbon(self, points, width, look):
        """A flat strip along 2D points, tapering to 40 % at the end: stems, petioles, tendrils. look: (colour,
        lift). Its UVs are just its position: it isn't textured, but the normal map needs tangents that exist."""
        colour, lift = look
        points = np.asarray(points, dtype=float)
        ahead = np.gradient(points, axis=0)
        ahead /= np.maximum(np.linalg.norm(ahead, axis=1, keepdims=True), 1e-9)
        left = np.column_stack([-ahead[:, 1], ahead[:, 0]])
        taper = 1.0 - 0.6 * np.linspace(0.0, 1.0, len(points))
        half = left * (width * taper / 2)[:, None]
        right_side, left_side = points - half, points + half
        verts = np.column_stack([np.concatenate([right_side, left_side]), np.full(2 * len(points), lift)])
        n = len(points)
        k = np.arange(n - 1)
        faces = np.concatenate([np.stack([k, k + 1, n + k + 1], axis=1), np.stack([k, n + k + 1, n + k], axis=1)])
        self.flat.add(verts, faces, verts[:, :2], (colour, False, lift))

    def add_disc(self, centre, radius, look):
        """A small round pad: the sticky foot of a tendril."""
        colour, lift = look
        angles = np.linspace(0.0, 2 * math.pi, 8, endpoint=False)
        rim = np.column_stack([centre[0] + radius * np.cos(angles), centre[1] + radius * np.sin(angles)])
        verts = np.column_stack([np.vstack([centre, rim]), np.full(9, lift)])
        k = np.arange(8)
        faces = np.stack([np.zeros(8, dtype=np.int64), 1 + k, 1 + (k + 1) % 8], axis=1)
        self.flat.add(verts, faces, verts[:, :2], (colour, False, lift))

    def build(self):
        for name, batch in self.batches.items():
            obj = batch.build(f"Ivy_{name}")
            if obj is not None:
                flip_downward_faces(obj.data)


def flip_downward_faces(mesh):
    """Every face must look at the camera: the normal pass reads the side it sees."""
    normals = np.empty(len(mesh.polygons) * 3, dtype=np.float32)
    mesh.polygons.foreach_get("normal", normals)
    for index in np.nonzero(normals[2::3] < 0.0)[0]:
        mesh.polygons[int(index)].flip()
    mesh.update()


# --- Reading the renders --------------------------------------------------------------------------------------------
def luminance(rgb):
    return rgb @ LUMINANCE


# Contrast is measured as in the reviews: the spread (standard deviation) of log10 luminance, and the darkest
# DARK_PERCENTILE of it.
DARK_PERCENTILE = 5
LOG_FLOOR = 1e-4


def leaf_contrast(rgb):
    """(spread of log10 luminance, luminance of the darkest DARK_PERCENTILE) over an array of linear RGB texels."""
    y = luminance(rgb.reshape(-1, 3))
    return float(np.log10(y + LOG_FLOOR).std()), float(np.percentile(y, DARK_PERCENTILE))


# --- Baked shading --------------------------------------------------------------------------------------------------
# Leaves under others darken with the occlusion pass to this power; a margin curling below its blade's base darkens by up
# to CURL_SHADE once it is CURL_SPAN (height-pass units) below it. Then the leaves are brought back to their own mean
# luminance, so the shading adds contrast without darkening the ivy.
SHADE_POWER = 2.4
CURL_SHADE = 0.55
CURL_SPAN = 0.2


def bake_leaf_shading(albedo, occlusion, height, leaves):
    """The leaves' linear albedo darkened where they shade each other and where their margins curl under. albedo:
    unpremultiplied RGB; occlusion, height: the passes, unpremultiplied; leaves: the mask the mean is kept over."""
    curl = np.clip((BLADE_BASE_HEIGHT - height) / CURL_SPAN, 0.0, 1.0)
    shade = np.clip(occlusion, 0.0, 1.0) ** SHADE_POWER * (1.0 - CURL_SHADE * curl)
    shaded = albedo * shade[..., None]
    before, after = luminance(albedo[leaves]).mean(), luminance(shaded[leaves]).mean()
    return np.clip(shaded * (before / max(after, LOG_FLOOR)), 0.0, 1.0)


# --- Previews -------------------------------------------------------------------------------------------------------
PREVIEW_LIGHT = np.array((0.35, 0.45, 0.82)) / np.linalg.norm((0.35, 0.45, 0.82))
PREVIEW_AMBIENT = 0.25
PREVIEW_EXPOSURE = 2.5
PREVIEW_BACKGROUND = 0.5  # sRGB grey behind the leaves


def shaded_preview(albedo, normal, occlusion, alpha):
    """sRGB RGBA of the leaves lit from the upper right, over grey: how the maps read together."""
    direction = normal * 2.0 - 1.0
    lambert = np.clip(direction @ PREVIEW_LIGHT, 0.0, 1.0)
    lit = albedo * ((PREVIEW_AMBIENT + lambert) * occlusion * PREVIEW_EXPOSURE)[..., None]
    rgb = atlas.linear_to_srgb(np.clip(lit, 0.0, 1.0))
    over = rgb * alpha[..., None] + PREVIEW_BACKGROUND * (1.0 - alpha[..., None])
    return np.dstack([over, np.ones_like(alpha)])
