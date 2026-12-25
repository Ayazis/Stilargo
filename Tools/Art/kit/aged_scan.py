"""CC0 scans left outside for a century: loaded, posed and given their own aged `Scan<Model>` sheet.

A package script lists them as `ModelName: (scan id, recipe[, pose[, height[, damage[, parts[, bank]]]]])`, or as
`Scanned(...)`; kit.remains builds them. The sheet is painted in texture space once the model is finished, so grime,
rust and moss sit where the posed model would collect them.

A scan is found as `<id>.fbx` in Assets/_Project/Art/Models/Scanned/<id>/ or Tools/Art/Sources/<id>/, with either
<id>_albedo.png, _normal.png and _mask.png beside it (one material) or a raw Poly Haven textures/ folder."""
import math
import re
import zlib
from pathlib import Path
from typing import NamedTuple

import bpy
import numpy as np
from mathutils import Matrix

from canal_kit import MATERIAL_INDEX, MODEL_ROOT, TEXTURE_ROOT, UV_LAYER
from kit import scan_props
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import Sheet, read, smooth_step

SCAN_FOLDERS = (MODEL_ROOT / "Scanned", Path("Tools/Art/Sources"))
LARGE_SHEET, SMALL_SHEET = 2048, 1024
LARGE_FROM = 0.6  # metres: a model longer than this gets the large sheet
EDGE_VOXELS = 8_000_000
BURIED = -0.05  # metres: faces wholly this deep are deleted
FLAT_NORMAL = (0.5, 0.5, 1.0)
DEFAULT_ROUGHNESS = 0.8

GRIME = (0.19, 0.17, 0.13)
DUST = (0.49, 0.47, 0.41)
DAMP = (0.14, 0.14, 0.10)
RUST = (0.33, 0.17, 0.08)
RUST_DARK = (0.17, 0.09, 0.055)
MOULD = (0.20, 0.22, 0.14)
MOSS = (0.23, 0.26, 0.10)
MOSS_DARK = (0.12, 0.15, 0.07)
LICHEN = (0.55, 0.57, 0.45)
CHALK = (0.74, 0.72, 0.66)
STAIN = (0.25, 0.18, 0.11)
BARE_STEEL = (0.42, 0.40, 0.37)


# ---------------------------------------------------------------- ageing steps (colours are sRGB)

def settle(sheet, grime=0.6, dust=0.55, damp=0.6, damp_height=0.3):
    """What every abandoned thing carries: blotched grime, pale dust on top, a damp mouldy foot."""
    sheet.mottle(0.09, 5, 0.22)
    blotches = smooth_step(sheet.noise(0.16, 11, 5), 0.42, 0.68)
    sheet.paint(blotches * grime, GRIME, smooth=0.1)
    streaks = smooth_step(sheet.noise(0.05, 23, 4, (1.0, 1.0, 0.14)), 0.52, 0.72)
    sheet.paint(streaks * grime * 0.8, GRIME, smooth=0.12)
    low = 1.0 - smooth_step(sheet.position[:, 2] + (sheet.noise(0.12, 29) - 0.5) * 0.35, 0.02, damp_height)
    sheet.paint(low * damp, DAMP, smooth=0.25)
    sheet.paint(low * smooth_step(sheet.noise(0.035, 31), 0.55, 0.7) * damp, MOULD)
    settled = smooth_step(sheet.up, 0.55, 0.92) * (0.35 + 0.65 * smooth_step(sheet.noise(0.07, 37, 5), 0.35, 0.65))
    sheet.paint(settled * dust, DUST, smooth=0.08)
    speckle = smooth_step(sheet.noise(0.012, 41, 3), 0.66, 0.76)
    sheet.paint(speckle * 0.55, GRIME)


def rust(sheet, share, edge_bias=0.45, seed=51):
    """Rust blooming from the creases and breaking out in patches; `share` is roughly how much is taken."""
    patches = sheet.noise(0.085, seed, 5) + edge_bias * sheet.near_edges(0.022) * sheet.noise(0.02, seed + 3) * 1.6
    threshold = 0.74 - share * 0.4
    halo = smooth_step(patches, threshold - 0.08, threshold + 0.02)
    core = smooth_step(patches, threshold + 0.01, threshold + 0.06)
    sheet.paint(halo * 0.6, RUST, smooth=0.2)
    crust = RUST_DARK + (np.array(RUST) - RUST_DARK) * smooth_step(sheet.noise(0.01, seed + 7), 0.35, 0.65)[:, None]
    sheet.paint(core, crust, smooth=0.14, metal=0.05)


def peeled(sheet, share, seed, paint_colour):
    """Old paint mostly gone, silver-grey weathered wood under what is left of it."""
    sheet.grey(0.9)
    sheet.tone(paint_colour)
    wood = sheet.wood("grey_boards", 1.5) * 1.12
    bare = smooth_step(sheet.noise(0.11, seed, 6) + 0.3 * sheet.near_edges(0.018), 0.56 - share * 0.3, 0.6 - share * 0.3)
    rim = smooth_step(sheet.noise(0.11, seed, 6) + 0.3 * sheet.near_edges(0.018), 0.53 - share * 0.3, 0.56 - share * 0.3)
    sheet.paint(rim * (1 - bare) * 0.6, GRIME)
    sheet.paint(bare, wood, smooth=0.14)


def bleach(sheet, amount):
    """Sun-bleached: the colour washed out and chalked over, most on what faces the sky."""
    sheet.grey(amount * 0.65)
    exposure = 0.55 + 0.45 * smooth_step(sheet.up, -0.2, 0.9)
    patchy = 0.6 + 0.8 * sheet.noise(0.22, 61)
    sheet.paint(amount * 0.45 * exposure * patchy, CHALK, smooth=0.12)


def run_off(sheet, amount, seed=67):
    """Rust streaks running down the upright faces."""
    upright = 1.0 - smooth_step(np.abs(sheet.up), 0.35, 0.8)
    streaks = smooth_step(sheet.noise(0.028, seed, 4, (1.0, 1.0, 0.07)), 0.56, 0.72)
    sources = smooth_step(sheet.noise(0.19, seed + 5, 3, (1.0, 1.0, 0.4)), 0.4, 0.62)
    sheet.paint(upright * streaks * sources * amount, RUST, smooth=0.18, metal=0.05)
    cores = smooth_step(sheet.noise(0.011, seed + 9, 3, (1.0, 1.0, 0.07)), 0.62, 0.74)
    sheet.paint(upright * streaks * sources * cores * amount, RUST_DARK)


def moss_on_top(sheet, amount, seed=73):
    """Cushions of moss on whatever faces the sky and along the damp foot."""
    top = smooth_step(sheet.up, 0.35, 0.85)
    foot = 1.0 - smooth_step(sheet.position[:, 2], 0.02, 0.12)
    patches = sheet.noise(0.1, seed, 5) + 0.12 * sheet.noise(0.008, seed + 2, 2)
    threshold = 0.74 - amount * 0.28
    weight = smooth_step(patches, threshold, threshold + 0.05) * np.maximum(top, foot * 0.8)
    grain = smooth_step(sheet.noise(0.007, seed + 4, 3), 0.35, 0.68)[:, None]
    colour = MOSS_DARK + (np.array(MOSS, dtype=np.float32) - MOSS_DARK) * grain * 1.3
    sheet.paint(weight, colour.astype(np.float32), smooth=0.08, metal=0.0)


def cracks(sheet, amount, cell, seed):
    """Fine meandering cracks, as in brittle plastic, perished rubber or crazed glaze."""
    lines = 1.0 - smooth_step(np.abs(sheet.noise(cell, seed, 3) - 0.5), 0.002, 0.007)
    where = smooth_step(sheet.noise(cell * 3.0, seed + 1, 3), 0.62 - amount * 0.3, 0.72 - amount * 0.3)
    sheet.paint(lines * where * 0.8, GRIME, smooth=0.1)


def _crust(sheet, amount, seed):
    """Scanned rust breaking through in large patches."""
    scan = sheet.wood("rusty_metal_04", 0.8)
    patches = sheet.noise(0.2, seed, 6) + 0.2 * sheet.near_edges(0.022)
    threshold = 0.72 - amount * 0.32
    sheet.paint(smooth_step(patches, threshold - 0.05, threshold) * 0.55, RUST, smooth=0.18)
    sheet.paint(smooth_step(patches, threshold, threshold + 0.035), scan, smooth=0.2, metal=0.2)


def _foot(sheet, metres):
    """A damp foot no higher than a third of the thing."""
    return max(0.03, min(metres, float(sheet.position[:, 2].max()) * 0.35))


# ---------------------------------------------------------------- recipes: recipe(sheet, damage 0..1)

def RUSTED_METAL(sheet, damage):
    sheet.grey(0.3)
    bleach(sheet, 0.3)
    _crust(sheet, 0.45 + 0.55 * damage, sheet.seed)
    rust(sheet, 0.2 + 0.35 * damage, 0.5, sheet.seed + 11)
    run_off(sheet, 0.5, sheet.seed + 23)
    sheet.metal *= 0.6
    sheet.smooth *= 0.7
    settle(sheet, grime=0.4, dust=0.25, damp=0.5, damp_height=_foot(sheet, 0.22))
    moss_on_top(sheet, 0.3 * damage, sheet.seed + 31)


def PAINTED_METAL(sheet, damage):
    bleach(sheet, 0.6)
    _crust(sheet, 0.1 + 0.6 * damage, sheet.seed)
    rust(sheet, 0.05 + 0.3 * damage, 0.6, sheet.seed + 11)
    run_off(sheet, 0.4 + 0.5 * damage, sheet.seed + 23)
    sheet.smooth *= 0.65
    settle(sheet, grime=0.42, dust=0.3, damp=0.55, damp_height=_foot(sheet, 0.28))
    moss_on_top(sheet, 0.3 * damage, sheet.seed + 31)


def WOOD(sheet, damage):
    peeled(sheet, 0.3 + 0.5 * damage, sheet.seed, (0.86, 0.87, 0.8))
    sheet.tone((0.8, 0.77, 0.71))
    sheet.smooth *= 0.55
    cracks(sheet, damage, 0.05, sheet.seed + 7)
    settle(sheet, grime=0.5, dust=0.25, damp=0.65, damp_height=_foot(sheet, 0.3))
    moss_on_top(sheet, 0.45 * damage, sheet.seed + 31)


def PLASTIC(sheet, damage):
    bleach(sheet, 0.55 + 0.3 * damage)
    sheet.smooth *= 0.6
    sheet.metal *= 0.0
    cracks(sheet, damage, 0.07, sheet.seed)
    settle(sheet, grime=0.55, dust=0.4, damp=0.45, damp_height=_foot(sheet, 0.2))
    moss_on_top(sheet, 0.3 * damage, sheet.seed + 31)


def CERAMIC(sheet, damage):
    bleach(sheet, 0.2)
    sheet.smooth *= 0.7
    cracks(sheet, damage, 0.06, sheet.seed)
    creases = sheet.near_edges(0.016) * (0.4 + sheet.noise(0.05, sheet.seed + 3))
    sheet.paint(creases * (0.5 + 0.4 * damage), GRIME, smooth=0.1)
    settle(sheet, grime=0.35, dust=0.45, damp=0.4, damp_height=_foot(sheet, 0.15))


def CLOTH(sheet, damage):
    sheet.grey(0.35)
    bleach(sheet, 0.4)
    stains = smooth_step(sheet.noise(0.13, sheet.seed, 5), 0.64 - 0.2 * damage, 0.68 - 0.2 * damage)
    sheet.paint(stains * 0.6, STAIN)
    mould = smooth_step(sheet.noise(0.014, sheet.seed + 5, 3), 0.66, 0.74)
    sheet.paint(mould * (0.4 + 0.5 * damage), MOULD)
    sheet.smooth *= 0.3
    sheet.metal *= 0.0
    settle(sheet, grime=0.55, dust=0.3, damp=0.7, damp_height=_foot(sheet, 0.35))
    moss_on_top(sheet, 0.35 * damage, sheet.seed + 31)


def RUBBER(sheet, damage):
    sheet.grey(0.6)
    bleach(sheet, 0.2 + 0.2 * damage)
    cracks(sheet, 0.5 + 0.5 * damage, 0.03, sheet.seed)
    sheet.smooth *= 0.45
    sheet.metal *= 0.2
    settle(sheet, grime=0.45, dust=0.5, damp=0.5, damp_height=_foot(sheet, 0.18))
    moss_on_top(sheet, 0.3 * damage, sheet.seed + 31)


def STONE(sheet, damage):
    sheet.grey(0.2)
    sheet.smooth *= 0.6
    settle(sheet, grime=0.55, dust=0.12, damp=0.65, damp_height=_foot(sheet, 0.3))
    lichen = smooth_step(sheet.noise(0.045, sheet.seed, 6), 0.62, 0.66)
    sheet.paint(lichen * (0.4 + 0.4 * damage), LICHEN, smooth=0.06)
    moss_on_top(sheet, 0.35 + 0.6 * damage, sheet.seed + 31)


def STILL_USED(sheet, damage):
    """Carried and looked after as far as anything is: worn and dirty, rust only in spots."""
    sheet.grey(0.15)
    sheet.mottle(0.07, sheet.seed, 0.12)
    worn = sheet.near_edges(0.008) * smooth_step(sheet.noise(0.03, sheet.seed + 3), 0.45, 0.65)
    sheet.paint(worn * (0.35 + 0.4 * damage), BARE_STEEL, smooth=0.4)
    rust(sheet, 0.02 + 0.18 * damage, 0.35, sheet.seed + 11)
    grime = smooth_step(sheet.noise(0.06, sheet.seed + 13, 5), 0.45, 0.7)
    sheet.paint(grime * (0.3 + 0.35 * damage), GRIME, smooth=0.18)
    sheet.paint(smooth_step(sheet.noise(0.006, sheet.seed + 17, 3), 0.66, 0.75) * 0.5, GRIME)
    sheet.smooth *= 0.8


# ---------------------------------------------------------------- table entries and poses

class Pose(NamedTuple):
    """Degrees: roll about Y (onto a side), then tip about X (positive leans back), then turn about Z. `sunk` is the
    share of the posed height under ground."""
    tip: float = 0.0
    roll: float = 0.0
    turn: float = 0.0
    sunk: float = 0.0


UPRIGHT = Pose()
ON_SIDE = Pose(roll=90.0)
ON_BACK = Pose(tip=-90.0)
ON_FACE = Pose(tip=90.0)
HALF_SUNK = Pose(tip=8.0, roll=5.0, sunk=0.4)


class Scanned(NamedTuple):
    scan_id: str
    recipe: object = RUSTED_METAL  # recipe(sheet, damage)
    pose: Pose = UPRIGHT
    height: float = None  # metres the upright scan is scaled to; None keeps its size
    damage: float = 0.5
    parts: object = None  # object names to keep, or a predicate on the name; None keeps all
    bank: float = 0.0  # metres a soil and moss bank reaches out round the foot; 0 is none


# ---------------------------------------------------------------- loading

def find_scan(scan_id):
    """The scan's folder and FBX, from the first of SCAN_FOLDERS that has it."""
    for root in SCAN_FOLDERS:
        folder = root / scan_id
        if (folder / f"{scan_id}.fbx").exists():
            return folder, folder / f"{scan_id}.fbx"
        found = sorted(folder.glob("*.fbx"))
        if found:
            return folder, found[0]
    raise FileNotFoundError(f"no FBX for scan '{scan_id}' in {[str(root) for root in SCAN_FOLDERS]}")


def _wanted(parts, name):
    if parts is None:
        return True
    return parts(name) if callable(parts) else name in parts


def _best_lod(names):
    """A scan that ships several levels of detail lies on top of itself: keep its most detailed one."""
    levels = [int(found.group(1)) for found in (re.search(r"_LOD(\d)$", name) for name in names) if found]
    if not levels:
        return None
    return lambda name: not re.search(r"_LOD\d$", name) or name.endswith(f"_LOD{min(levels)}")


def load_scan(scan_id, parts=None):
    """({material name: bmesh data list}, folder) of the wanted objects of a scan, in world space."""
    folder, path = find_scan(scan_id)
    loaded = scan_props.load(path)
    print(f"SCAN {scan_id}: parts {sorted(loaded)}")
    keep = _best_lod(loaded) if parts is None else parts
    pieces = []
    for name, (part, materials) in loaded.items():
        if _wanted(keep, name):
            pieces.append((part, [re.sub(r"\.\d{3}$", "", material) for material in materials]))
        else:
            part.free()
    if not pieces:
        raise ValueError(f"{scan_id}: no part matches {parts}")
    return pieces, folder


def _wrap_uvs(data):
    """Shifts faces that lie in a repeat of the texture back onto the first tile, where the sheet is painted."""
    uvs = np.empty(len(data.loops) * 2, dtype=np.float32)
    data.uv_layers[0].data.foreach_get("uv", uvs)
    uvs = uvs.reshape(-1, 2)
    totals = np.array([polygon.loop_total for polygon in data.polygons])
    starts = np.array([polygon.loop_start for polygon in data.polygons])
    middles = np.add.reduceat(uvs, starts, axis=0) / totals[:, None]
    uvs -= np.repeat(np.floor(middles), totals, axis=0)
    data.uv_layers[0].data.foreach_set("uv", uvs.ravel())


def _scan_data(part, slots, matrix):
    """The part as a mesh datablock in place, its UVs under the kit's layer and its faces in the scan's slots."""
    data = bpy.data.meshes.new("scan")
    part.to_mesh(data)
    data.transform(matrix)
    while len(data.uv_layers) > 1:
        data.uv_layers.remove(data.uv_layers[-1])
    data.uv_layers[0].name = UV_LAYER
    _wrap_uvs(data)
    indices = [MATERIAL_INDEX[slots[min(p.material_index, len(slots) - 1)]] for p in data.polygons]
    data.polygons.foreach_set("material_index", indices)
    return data


def _placement(pieces, entry):
    """Scales to the wanted height, poses, centres the footprint on the origin and sinks."""
    points = np.array([v.co for part, _ in pieces for v in part.verts], dtype=np.float64)
    low, high = points.min(axis=0), points.max(axis=0)
    scale = 1.0 if entry.height is None else entry.height / (high[2] - low[2])
    pose = entry.pose or UPRIGHT
    turned = at(rz=pose.turn) @ at(rx=-pose.tip) @ at(ry=pose.roll) @ Matrix.Scale(scale, 4)
    rotation = np.array(turned.to_3x3())
    posed = points @ rotation.T
    low, high = posed.min(axis=0), posed.max(axis=0)
    offset = (-(low[0] + high[0]) / 2, -(low[1] + high[1]) / 2, -low[2] - pose.sunk * (high[2] - low[2]))
    return Matrix.Translation(offset) @ turned, high - low


def _delete_buried(mesh, face_count):
    mesh.bm.faces.ensure_lookup_table()
    buried = [face for face in mesh.bm.faces[face_count:] if max(v.co.z for v in face.verts) < BURIED]
    for face in buried:
        mesh.bm.faces.remove(face)


# ---------------------------------------------------------------- building and painting

_jobs = {}  # slot: (scan id, folder, material, recipe, damage, sheet size)


def add_scan(mesh, name, entry):
    """Adds a posed scan to a prop's mesh under `Scan<name>` (plus the material's own suffix when the scan has several)
    and queues its sheet. `entry` is a Scanned or the tuple of its fields; `name` must be unique across all packages."""
    entry = Scanned(*entry)
    pieces, folder = load_scan(entry.scan_id, entry.parts)
    materials = sorted({material for _, names in pieces for material in names})
    slots = {material: register_scan_slot(name + _suffix(material, materials, entry.scan_id))
             for material in materials}
    matrix, size = _placement(pieces, entry)
    face_count = len(mesh.bm.faces)
    for part, names in pieces:
        data = _scan_data(part, [slots[material] for material in names], matrix)
        mesh.bm.from_mesh(data)
        bpy.data.meshes.remove(data)
        part.free()
    _delete_buried(mesh, face_count)
    sheet_size = LARGE_SHEET if max(size) > LARGE_FROM else SMALL_SHEET
    for material, slot in slots.items():
        _jobs[slot] = (entry.scan_id, folder, material, entry.recipe, entry.damage, sheet_size)
    return slots


def _suffix(material, materials, scan_id):
    if len(materials) == 1:
        return ""
    short = material.removeprefix(scan_id) or "Main"
    return "".join(word[:1].upper() + word[1:] for word in re.split(r"[^0-9A-Za-z]+", short) if word)


def aged_scan(name, entry):
    """A new prop mesh holding one posed, aged scan (and its foot bank); kit.remains finishes and paints it."""
    entry = Scanned(*entry)
    mesh = new_mesh()
    add_scan(mesh, name, entry)
    if entry.bank > 0.0:
        xs = [v.co.x for v in mesh.bm.verts if v.co.z < 0.1]
        ys = [v.co.y for v in mesh.bm.verts if v.co.z < 0.1]
        centre = ((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2)
        foot_bank(mesh, (max(xs) - min(xs), max(ys) - min(ys)), name, reach=entry.bank, centre=centre)
    return mesh


def paint_sheets(obj, keep=False):
    """Paints the queued sheets of the object's slots and shows them on its materials; `keep` leaves existing files."""
    for slot in [material.name for material in obj.data.materials]:
        if slot not in _jobs:
            continue
        if not (keep and (TEXTURE_ROOT / slot / f"{slot}_mask.png").exists()):
            _paint(obj, slot, _jobs[slot])
        show_sheet(slot)


def _paint(obj, slot, job):
    scan_id, folder, material, recipe, damage, size = job
    sheet = Sheet(slot, *_source_maps(folder, scan_id, material, size))
    sheet.lay_on(obj, EDGE_VOXELS)
    sheet.seed = zlib.crc32(slot.encode()) % 900 + 100
    recipe(sheet, damage)
    sheet.save()


# ---------------------------------------------------------------- source maps

def _resized(image, size):
    """Square `size` texels: whole-factor shrinking averages blocks, anything else picks the nearest texel."""
    height, width = image.shape[:2]
    if (height, width) == (size, size):
        return image
    if height == width and height % size == 0:
        step = height // size
        return image.reshape(size, step, size, step, -1).mean(axis=(1, 3))
    rows = (np.arange(size) * height) // size
    columns = (np.arange(size) * width) // size
    return image[rows[:, None], columns]


def _flat(size, value):
    return np.broadcast_to(np.array(value, dtype=np.float32), (size, size, len(value))).copy()


def _source_maps(folder, scan_id, material, size):
    """(albedo, normal, smoothness, metallic) at the sheet's size."""
    packed = folder / f"{scan_id}_albedo.png"
    if packed.exists():
        mask = _resized(read(folder / f"{scan_id}_mask.png"), size)
        return (_resized(read(packed), size), _resized(read(folder / f"{scan_id}_normal.png"), size),
                mask[..., 3].copy(), mask[..., 0].copy())
    albedo = _raw_map(folder, material, "diff", size)
    if albedo is None:
        raise FileNotFoundError(f"{folder}: no diffuse map for material {material}")
    normal = _raw_map(folder, material, "nor_gl", size)
    rough = _raw_map(folder, material, "rough*", size)
    metal = _raw_map(folder, material, "metal*", size)
    return (albedo, _flat(size, FLAT_NORMAL) if normal is None else normal,
            np.full((size, size), 1.0 - DEFAULT_ROUGHNESS, np.float32) if rough is None else 1.0 - rough[..., 0],
            np.zeros((size, size), np.float32) if metal is None else metal[..., 0].copy())


def _raw_map(folder, material, kind, size):
    """A Poly Haven map `<material>_<kind>_<res>`; a looser name (Barrel_01_explosive_diff) is the fallback."""
    textures = folder / "textures"
    found = sorted(textures.glob(f"{material}_{kind}_?k.*")) or sorted(textures.glob(f"{material}_*{kind}_?k.*"))
    return _resized(read(found[0]), size) if found else None


# ---------------------------------------------------------------- preview

def show_sheet(slot):
    """The slot's painted sheet on its Blender material, for the .blend and the contact sheet."""
    material = bpy.data.materials[slot]
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    folder = (TEXTURE_ROOT / slot).resolve()

    def image(suffix, colour_space):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(folder / f"{slot}_{suffix}"), check_existing=False)
        node.image.colorspace_settings.name = colour_space
        return node

    links.new(image("albedo.jpg", "sRGB").outputs["Color"], bsdf.inputs["Base Color"])
    normal = nodes.new("ShaderNodeNormalMap")
    links.new(image("normal.jpg", "Non-Color").outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], bsdf.inputs["Normal"])
    mask = image("mask.png", "Non-Color")
    mask.image.alpha_mode = "CHANNEL_PACKED"
    split = nodes.new("ShaderNodeSeparateColor")
    links.new(mask.outputs["Color"], split.inputs["Color"])
    links.new(split.outputs["Red"], bsdf.inputs["Metallic"])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    links.new(mask.outputs["Alpha"], rough.inputs[1])
    links.new(rough.outputs["Value"], bsdf.inputs["Roughness"])
