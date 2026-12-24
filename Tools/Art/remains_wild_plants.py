"""The plants of the wild package. Their leaves are alpha-cut, so they live in `Plant<Model>` slots (Unity draws
every such slot alpha-clipped and two-sided) with a tired, slightly dry tint of the scan's own colours."""
import math
import random
import sys
from typing import NamedTuple

import bpy
import numpy as np
from mathutils import Matrix, Vector

import canal_kit
from kit import aged_scan
from kit.aged_scan import Scanned
from kit.props import at, new_mesh
from kit.scan_sheets import read, write, _value_noise
from remains_wild_scans import decimated, merge

TEXELS = 1024
ALPHA_CLIP = 0.45
STRAW = (0.52, 0.42, 0.22)
STAND_IN = (0.14, 0.17, 0.07)


class Tint(NamedTuple):
    tone: tuple = (1.04, 0.97, 0.8)
    desaturate: float = 0.18
    dry: float = 0.3  # share of the leaves gone to straw


# ---------------------------------------------------------------- slots and textures

def register_plant_slot(name):
    """Adds `Plant<name>` to canal_kit's table for this run, like kit.remains_slots.register_scan_slot."""
    slot = "Plant" + name
    if slot not in canal_kit.MATERIALS:
        canal_kit.MATERIALS[slot] = STAND_IN
        canal_kit.MATERIAL_INDEX[slot] = len(canal_kit.MATERIAL_INDEX)
    if slot not in bpy.data.materials:
        material = bpy.data.materials.new(slot)
        material.use_nodes = True
        material.diffuse_color = (*STAND_IN, 1.0)
    return slot


def _tired(albedo, tint, seed):
    """The leaf colours of a sheet (height, width, 3), greyed, warmed and browned in blotches."""
    height, width = albedo.shape[:2]
    luminance = (albedo @ np.array((0.3, 0.59, 0.11), dtype=np.float32))[..., None]
    colour = albedo + (luminance - albedo) * tint.desaturate
    colour *= np.array(tint.tone, dtype=np.float32)
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    points = np.stack((x, y, np.zeros_like(x)), axis=2).reshape(-1, 3)
    noise = (_value_noise(points / 70.0, seed) * 0.7 + _value_noise(points / 17.0, seed + 1) * 0.3)
    edge = np.quantile(noise, 1.0 - tint.dry)
    dried = np.clip((noise.reshape(height, width) - edge) / 0.08, 0.0, 1.0)[..., None]
    straw = np.array(STRAW, dtype=np.float32) * np.clip(luminance * 2.2, 0.35, 1.25)
    return colour + (straw - colour) * dried * 0.85


def paint_plant(slot, source, tint):
    """Writes the slot's PNG set from (albedo rgba, normal, smoothness, metallic) and shows it on the material."""
    folder = canal_kit.TEXTURE_ROOT / slot
    if not ("--keep-sheets" in sys.argv and (folder / f"{slot}_mask.png").exists()):
        albedo, normal, smoothness, metallic = source
        folder.mkdir(parents=True, exist_ok=True)
        write(folder / f"{slot}_albedo.png", _tired(albedo[..., :3].astype(np.float32), tint, len(slot)),
              albedo[..., 3])
        write(folder / f"{slot}_normal.png", normal[..., :3])
        ones = np.ones_like(metallic)
        write(folder / f"{slot}_mask.png", np.stack((metallic * 0.0, ones, ones), axis=2), smoothness * 0.8)
    _show(slot)


def _show(slot):
    material = bpy.data.materials[slot]
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    folder = (canal_kit.TEXTURE_ROOT / slot).resolve()

    def image(suffix, colour_space):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(folder / f"{slot}_{suffix}.png"), check_existing=False)
        node.image.colorspace_settings.name = colour_space
        return node

    albedo = image("albedo", "sRGB")
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    clip = nodes.new("ShaderNodeMath")
    clip.operation = "GREATER_THAN"
    clip.inputs[1].default_value = ALPHA_CLIP
    links.new(albedo.outputs["Alpha"], clip.inputs[0])
    links.new(clip.outputs["Value"], bsdf.inputs["Alpha"])
    normal = nodes.new("ShaderNodeNormalMap")
    links.new(image("normal", "Non-Color").outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.65


def darken_bark_preview():
    """Unity draws `BarkDark` with a pine bark scan; without this the contact sheet shows it near white."""
    bsdf = bpy.data.materials["BarkDark"].node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.06, 0.045, 0.035, 1.0)


# ---------------------------------------------------------------- scanned plant pieces

class PlantScan:
    """The pieces of one plant scan as meshes in one Plant slot, loaded once and copied where wanted."""

    def __init__(self, model, scan_id, parts, tint=Tint()):
        self.slot = register_plant_slot(model)
        self.pieces = {}
        for part in parts:
            loaded, folder = aged_scan.load_scan(scan_id, [part])
            matrix, _ = aged_scan._placement(loaded, Scanned(scan_id))
            (bm, materials), = loaded
            data = aged_scan._scan_data(bm, [self.slot] * len(materials), matrix)
            piece = new_mesh()
            piece.bm.from_mesh(data)
            bpy.data.meshes.remove(data)
            bm.free()
            self.pieces[part] = piece
        paint_plant(self.slot, self._source(folder, scan_id, materials[0]), tint)

    @staticmethod
    def _source(folder, scan_id, material):
        albedo, normal, smoothness, metallic = aged_scan._source_maps(folder, scan_id, material, TEXELS)
        cut = aged_scan._raw_map(folder, material, "alpha", TEXELS)
        if cut is not None:
            albedo = albedo.copy()
            albedo[..., 3] = cut[..., 0]
        return albedo, normal, smoothness, metallic

    def reduce(self, budgets):
        for part, budget in budgets.items():
            self.pieces[part] = decimated(self.pieces[part], budget)

    def place(self, mesh, part, spot, turn=0.0, scale=1.0, lean=0.0):
        matrix = at(spot[0], spot[1], spot[2] if len(spot) > 2 else 0.0, rz=turn) @ at(rx=lean)
        merge(mesh, self.pieces[part], matrix @ Matrix.Scale(scale, 4))


def _fern(name, clumps):
    scan = PlantScan(name, "fern_02", sorted({f"fern_02_{letter}" for letter, *_ in clumps}), Tint(dry=0.3))
    mesh = new_mesh()
    for letter, spot, turn, scale in clumps:
        scan.place(mesh, f"fern_02_{letter}", spot, turn, scale)
    return mesh


def fern_large():
    return _fern("FernLarge", [("b", (0.0, 0.0), 0, 1.25), ("c", (0.12, 0.1, 0.03), 130, 1.1),
                               ("a", (-0.18, -0.08), 250, 1.1)])


def fern_small():
    return _fern("FernSmall", [("a", (0.0, 0.0), 20, 1.0), ("d", (0.1, 0.08, 0.02), 200, 0.95)])


def _nettles(name, stems, seed):
    """`stems` is (part, x, y, scale)."""
    budgets = {"tall_a": 1100, "tall_b": 1100, "medium_a": 800, "medium_b": 800, "small_a": 450}
    names = sorted({part for part, *_ in stems})
    full = lambda part: f"nettle_plant_{part}_LOD0"
    scan = PlantScan(name, "nettle_plant", [full(part) for part in names], Tint(dry=0.2))
    scan.reduce({full(part): budgets[part] for part in names})
    rng = random.Random(seed)
    mesh = new_mesh()
    for part, x, y, scale in stems:
        scan.place(mesh, full(part), (x, y), rng.uniform(0, 360), scale, rng.uniform(-7, 7))
    return mesh


def nettles_a():
    return _nettles("NettlesA", [("tall_a", 0.0, 0.02, 4.4), ("tall_b", 0.2, 0.1, 4.0), ("tall_a", -0.18, 0.14, 3.6),
                                 ("medium_a", -0.1, -0.16, 4.2), ("medium_b", 0.18, -0.14, 4.0),
                                 ("small_a", 0.02, -0.3, 4.0), ("small_a", -0.3, -0.04, 4.5)], 3)


def nettles_b():
    return _nettles("NettlesB", [("tall_b", 0.0, 0.0, 3.6), ("medium_a", 0.2, -0.05, 4.4),
                                 ("medium_b", -0.19, 0.06, 4.2), ("medium_a", 0.05, 0.22, 3.4),
                                 ("small_a", -0.08, -0.2, 4.2), ("small_a", 0.3, 0.17, 3.8)], 5)


def shrub_dry_a():
    scan = PlantScan("ShrubDryA", "shrub_02", ["shrub_02_a_LOD0"], Tint((1.08, 0.95, 0.72), 0.25, 0.5))
    scan.reduce({"shrub_02_a_LOD0": 6000})
    mesh = new_mesh()
    scan.place(mesh, "shrub_02_a_LOD0", (0.0, 0.0))
    return mesh


def _bush(name, scan_id, stems, tint, budget, seed):
    """A bush of single scanned stems leaning out from one root; `stems` is (letter, scale, lean) per stem."""
    full = lambda letter: f"{scan_id}_{letter}_LOD0"
    letters = sorted({letter for letter, _, _ in stems})
    scan = PlantScan(name, scan_id, [full(letter) for letter in letters], tint)
    scan.reduce({full(letter): budget // len(stems) for letter in letters})
    rng = random.Random(seed)
    mesh = new_mesh()
    for k, (letter, scale, lean) in enumerate(stems):
        heading = math.tau * k / len(stems) + rng.uniform(-0.4, 0.4)
        radius = 0.03 + lean * 0.004
        spot = (math.cos(heading) * radius, math.sin(heading) * radius)
        # Leaning is about the piece's own X, so turn it to point the lean away from the root.
        scan.place(mesh, full(letter), spot, math.degrees(heading) + 90, scale, lean)
    return mesh


def shrub_dry_b():
    return _bush("ShrubDryB", "shrub_03",
                 [("a", 2.3, 4), ("b", 2.1, 22), ("c", 2.0, 28), ("d", 2.2, 30), ("a", 1.7, 34), ("b", 1.6, 16),
                  ("c", 1.5, 38)], Tint((1.1, 0.96, 0.7), 0.2, 0.55), 6000, 7)


def shrub_dry_c():
    return _bush("ShrubDryC", "shrub_04",
                 [("d", 2.6, 6), ("c", 2.4, 24), ("b", 2.3, 34), ("a", 2.2, 38), ("c", 1.8, 30), ("b", 1.7, 14)],
                 Tint((1.06, 0.97, 0.75), 0.22, 0.4), 6000, 9)


def _scattered(mesh, scan, parts, count, radius, scales, seed, lean=8.0):
    rng = random.Random(seed)
    for k in range(count):
        heading = k * 2.4 + rng.uniform(-0.3, 0.3)
        out = radius * math.sqrt((k + 0.3) / count)
        scan.place(mesh, parts[k % len(parts)], (math.cos(heading) * out, math.sin(heading) * out),
                   rng.uniform(0, 360), rng.uniform(*scales), rng.uniform(-lean, lean))


def sorrel_clump():
    parts = [f"shrub_sorrel_01_{letter}" for letter in "abcde"]
    scan = PlantScan("SorrelClump", "shrub_sorrel_01", parts, Tint((1.03, 0.98, 0.82), 0.12, 0.18))
    mesh = new_mesh()
    _scattered(mesh, scan, parts, 12, 0.2, (1.8, 2.7), 11, lean=12.0)
    return mesh


def dandelion_patch():
    parts = ["dandelion_01_a_LOD1", "dandelion_01_b_LOD1", "dandelion_01_c_LOD1", "dandelion_01_e_LOD1",
             "dandelion_01_d_LOD1"]
    scan = PlantScan("DandelionPatch", "dandelion_01", parts, Tint(dry=0.15, desaturate=0.1))
    scan.reduce({part: 700 for part in parts})
    mesh = new_mesh()
    _scattered(mesh, scan, parts, 8, 0.42, (0.9, 1.35), 13)
    return mesh


def weed_patch():
    parts = [f"weed_plant_02_{letter}_LOD0" for letter in "abcde"]
    scan = PlantScan("WeedPatch", "weed_plant_02", parts, Tint(dry=0.3))
    scan.reduce({part: 500 for part in parts})
    mesh = new_mesh()
    _scattered(mesh, scan, parts, 13, 0.45, (1.3, 2.1), 17)
    return mesh


# ---------------------------------------------------------------- moss

MOSS_TUFTS = [f"moss_01_{letter}_LOD0" for letter in ("a", "b", "c", "d", "e", "f", "g", "tall_a", "tall_b")]
_moss_scan = None


def moss_scan():
    """The shared moss tufts; every model that grows moss uses the one `PlantMossCarpet` set."""
    global _moss_scan
    if _moss_scan is None:
        _moss_scan = PlantScan("MossCarpet", "moss_01", MOSS_TUFTS, Tint((1.0, 0.96, 0.75), 0.1, 0.2))
    return _moss_scan


def grow_moss(mesh, spots, seed, scales=(2.0, 3.5)):
    """A tuft of scanned moss at every spot."""
    scan = moss_scan()
    rng = random.Random(seed)
    for spot in spots:
        scan.place(mesh, rng.choice(MOSS_TUFTS), spot, rng.uniform(0, 360), rng.uniform(*scales),
                   rng.uniform(-20, 20))


def moss_on_faces(mesh, count, seed, below=10.0, patch=(5, 0.035)):
    """Clumps of moss on the sky-facing faces of what is already built, up to the height `below`."""
    rng = random.Random(seed)
    faces = [f for f in mesh.bm.faces if f.normal_update() is None and f.normal.z > 0.5
             and 0.0 < f.calc_center_median().z < below]
    if not faces:
        return
    weights = [f.calc_area() for f in faces]
    spots = []
    for face in rng.choices(faces, weights, k=count):
        centre = face.calc_center_median()
        normal = face.normal.copy()
        for _ in range(patch[0]):
            offset = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0)) * patch[1]
            offset -= normal * offset.dot(normal)
            spots.append(centre + offset - normal * 0.008)
    grow_moss(mesh, spots, seed)


def moss_carpet():
    """A thin ragged mat, humped like the ground under it, thick with scanned tufts."""
    rng = random.Random("moss carpet")
    mesh = new_mesh()
    sides, rings = 48, 5
    turn = lambda k: math.tau * k / sides
    reach = [0.56 + 0.1 * math.sin(2 * turn(k)) + 0.07 * math.sin(5 * turn(k) + 1.0) + rng.uniform(-0.05, 0.05)
             for k in range(sides)]

    def point(k, share):
        angle = math.tau * k / sides
        radius = reach[k % sides] * share
        x, y = math.cos(angle) * radius * 1.15, math.sin(angle) * radius * 0.85
        hump = 0.035 * (1 - share ** 2) + 0.012 * math.sin(x * 11) * math.sin(y * 13) * (1 - share)
        return Vector((x, y, hump - 0.004 * (share >= 1.0)))

    ring_points = [[point(k, 0.82 * r / rings) for k in range(sides)] for r in range(1, rings + 1)]
    centre = point(0, 0.0)
    up = (0.0, 0.0, 1.0)
    for k in range(sides):
        n = (k + 1) % sides
        mesh.poly([centre, ring_points[0][k], ring_points[0][n]], "Moss", up)
        for inner, outer in zip(ring_points, ring_points[1:]):
            mesh.poly([inner[k], outer[k], outer[n], inner[n]], "Moss", up)
    spots = []
    for _ in range(600):
        k = rng.randrange(sides)
        spot = point(k, math.sqrt(rng.random()) * rng.uniform(0.9, 1.12))
        spot.x += rng.uniform(-0.05, 0.05)
        spot.y += rng.uniform(-0.05, 0.05)
        spot.z = max(spot.z - 0.012, -0.004)
        spots.append(spot)
    grow_moss(mesh, spots, 23, (1.6, 3.0))
    return mesh


MODELS = {
    "FernLarge": fern_large,
    "FernSmall": fern_small,
    "NettlesA": nettles_a,
    "NettlesB": nettles_b,
    "ShrubDryA": shrub_dry_a,
    "ShrubDryB": shrub_dry_b,
    "ShrubDryC": shrub_dry_c,
    "SorrelClump": sorrel_clump,
    "DandelionPatch": dandelion_patch,
    "WeedPatch": weed_patch,
    "MossCarpet": moss_carpet,
}
