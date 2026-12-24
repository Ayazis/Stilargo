"""Adding and arranging the Civic package's scans: stripping what a century removes (glass, labels), sheet sizes, and
the recipes the kit does not have."""

import bmesh
import numpy as np
from mathutils import Matrix

from canal_kit import MATERIAL_INDEX
from kit import aged_scan
from kit.aged_scan import UPRIGHT, Scanned, add_scan, settle, moss_on_top
from kit.props import at, new_mesh
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import smooth_step
from remains_street_moves import bounds, decimated, merge, reslotted, scan_in_place

SHEET = 1024
SMALL_SHEET = 512
# Nothing in this package is big enough to earn a 2K sheet.
aged_scan.LARGE_SHEET = SHEET

PLASTER_WHITE = (0.60, 0.58, 0.52)
CEMENT = (0.44, 0.42, 0.37)
LIMESTONE = (0.42, 0.41, 0.36)
SLATE = (0.17, 0.20, 0.18)
CHALK_SMEAR = (0.45, 0.46, 0.42)
BOTTLE_GREEN = (0.13, 0.16, 0.10)
BOTTLE_BROWN = (0.17, 0.11, 0.06)
DUST_FILM = (0.42, 0.40, 0.34)
GRIME = (0.19, 0.17, 0.13)
RUST = (0.28, 0.16, 0.09)
OLD_LEATHER = (0.22, 0.17, 0.13)
LEATHER_CRACK = (0.40, 0.35, 0.27)


def piece(name, scan_id, recipe, pose=UPRIGHT, *, height=None, damage=0.5, parts=None, strip=(), size=None,
          limit=None):
    """One posed scan as its own mesh. `strip` names material endings whose faces are gone."""
    mesh = new_mesh()
    slots = add_scan(mesh, name, Scanned(scan_id, recipe, pose, height, damage, parts))
    _strip(mesh, slots, strip)
    _resize(slots, size)
    return mesh if limit is None else decimated(mesh, limit)


def part_of(name, scan_id, recipe, parts, *, damage=0.5):
    """Named parts of a set, left where the set has them, so they keep fitting together."""
    return scan_in_place(name, Scanned(scan_id, recipe, UPRIGHT, None, damage, parts))


def _strip(mesh, slots, endings):
    for material, slot in slots.items():
        if not material.lower().endswith(tuple(endings) or ("\0",)):
            continue
        index = MATERIAL_INDEX[slot]
        gone = [face for face in mesh.bm.faces if face.material_index == index]
        bmesh.ops.delete(mesh.bm, geom=gone, context="FACES")
        aged_scan._jobs.pop(slot, None)


def one_slot(mesh, name):
    """All the model's scan slots called `name...` become `Scan<name>`: for scans whose materials share one packed
    sheet (UVs stay true) or get one painted sheet."""
    used = {face.material_index for face in mesh.bm.faces}
    others = [slot for slot, index in MATERIAL_INDEX.items() if index in used and slot.startswith(f"Scan{name}")]
    job = next(aged_scan._jobs.pop(slot) for slot in others if slot in aged_scan._jobs)
    keeper = register_scan_slot(name)
    for face in mesh.bm.faces:
        if face.material_index in used and face.material_index in {MATERIAL_INDEX[slot] for slot in others}:
            face.material_index = MATERIAL_INDEX[keeper]
    for slot in others:
        aged_scan._jobs.pop(slot, None)
    aged_scan._jobs[keeper] = job
    return keeper


def _resize(slots, size):
    if size is None:
        return
    for slot in slots.values():
        if slot in aged_scan._jobs:
            job = aged_scan._jobs[slot]
            aged_scan._jobs[slot] = (*job[:5], size)


def restyle(slot, recipe):
    job = aged_scan._jobs[slot]
    aged_scan._jobs[slot] = (*job[:3], recipe, *job[4:])


def repainted_as(slot, material):
    """Points a slot's sheet at another map set of its scan (for materials that ship none of their own)."""
    job = aged_scan._jobs[slot]
    aged_scan._jobs[slot] = (job[0], job[1], material, *job[3:])


def as_kit(mesh, material):
    """The whole piece in a tiling kit slot instead of its scan's."""
    used = {face.material_index for face in mesh.bm.faces}
    names = [name for name, index in MATERIAL_INDEX.items() if index in used]
    for name in names:
        aged_scan._jobs.pop(name, None)
    reslotted(list(mesh.bm.faces), mesh, material)
    return mesh


def put(target, part, x=0.0, y=0.0, z=None, turn=0.0, tip=0.0, roll=0.0):
    """Merges a copy of `part` turned about its middle, standing on the floor at (x, y) unless z is given."""
    turned = new_mesh()
    low, high = bounds(part)
    merge(turned, part, at(rz=turn) @ at(rx=tip) @ at(ry=roll) @ Matrix.Translation(-(low + high) / 2))
    low, high = bounds(turned)
    merge(target, turned, at(x - (low.x + high.x) / 2, y - (low.y + high.y) / 2, -low.z if z is None else z))
    return target


def centred(mesh, sink=0.0):
    low, high = bounds(mesh)
    mesh.bm.transform(Matrix.Translation((-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z - sink)))
    return mesh


# ---------------------------------------------------------------- recipes

def _flat_tone(sheet, colour, variation):
    """Replaces the scan's colours by one dull tone that keeps a little of their light and shade."""
    luminance = sheet.colour @ np.array((0.3, 0.59, 0.11), dtype=np.float32)
    shade = 1.0 + (luminance - np.median(luminance)) * variation
    sheet.colour[:] = np.clip(np.asarray(colour, dtype=np.float32) * shade[:, None], 0.03, 0.85)


def PLASTER(sheet, damage):
    _flat_tone(sheet, PLASTER_WHITE, 0.25)
    sheet.smooth *= 0.25
    sheet.metal *= 0.0
    creases = sheet.near_edges(0.012) * smooth_step(sheet.noise(0.05, sheet.seed + 3), 0.3, 0.6)
    sheet.paint(creases * 0.6, GRIME)
    runs = smooth_step(sheet.noise(0.03, sheet.seed + 9, 4, (1.0, 1.0, 0.15)), 0.55, 0.72)
    sheet.paint(runs * 0.35, GRIME)
    settle(sheet, grime=0.3, dust=0.4, damp=0.5, damp_height=0.1)


def SET_CEMENT(sheet, damage):
    _flat_tone(sheet, CEMENT, 0.0)
    sheet.paint((sheet.noise(0.14, sheet.seed, 6) - 0.4) * 1.4, GRIME, smooth=0.1)
    sheet.paint(smooth_step(sheet.noise(0.012, sheet.seed + 5, 3), 0.6, 0.72) * 0.45, PLASTER_WHITE)
    sheet.smooth *= 0.2
    sheet.metal *= 0.0
    settle(sheet, grime=0.4, dust=0.35, damp=0.7, damp_height=0.12)
    moss_on_top(sheet, 0.12, sheet.seed + 31)


def STONE_GREY(sheet, damage):
    """Weathered limestone, whatever the scan was cast in: dull, matt, lichen and moss only in patches."""
    _flat_tone(sheet, LIMESTONE, 0.35)
    sheet.smooth[:] = 0.12
    sheet.metal[:] = 0.0
    sheet.paint((sheet.noise(0.22, sheet.seed, 5) - 0.42) * 1.6, GRIME)
    runs = smooth_step(sheet.noise(0.05, sheet.seed + 9, 4, (1.0, 1.0, 0.12)), 0.55, 0.72)
    sheet.paint(runs * 0.4, GRIME)
    settle(sheet, grime=0.35, dust=0.15, damp=0.55, damp_height=0.35)
    moss_on_top(sheet, 0.22, sheet.seed + 31)


def SLATE_BOARD(sheet, damage):
    _flat_tone(sheet, SLATE, 0.0)
    smears = smooth_step(sheet.noise(0.16, sheet.seed, 5, (1.0, 1.0, 2.5)), 0.48, 0.75)
    sheet.paint(smears * 0.22, CHALK_SMEAR)
    sheet.paint(smooth_step(sheet.noise(0.05, sheet.seed + 7, 5), 0.6, 0.72) * 0.35, DUST_FILM)
    sheet.smooth[:] = 0.18
    sheet.metal *= 0.0
    settle(sheet, grime=0.3, dust=0.35, damp=0.4, damp_height=0.5)


def DUSTY_BOTTLE(sheet, damage):
    sheet.colour[:] = np.asarray(BOTTLE_GREEN, dtype=np.float32)
    sheet.paint(smooth_step(sheet.noise(0.22, sheet.seed, 2), 0.48, 0.54), BOTTLE_BROWN)
    sheet.smooth[:] = 0.75
    sheet.metal[:] = 0.0
    film = smooth_step(sheet.noise(0.05, sheet.seed + 3, 5), 0.4, 0.7)
    dust = np.clip(film * 0.55 + smooth_step(sheet.up, 0.1, 0.9) * 0.6, 0.0, 0.85)
    sheet.paint(dust, DUST_FILM, smooth=0.12)


def BARBER_CHAIR(sheet, damage):
    """Rusted pedestal and arms, the leather dried, split and bleached to a grey brown."""
    metal = smooth_step(sheet.metal, 0.3, 0.6)
    leather = 1.0 - metal
    _flat_tone(sheet, OLD_LEATHER, 0.5)
    rust_spots = smooth_step(sheet.noise(0.07, sheet.seed, 5), 0.34, 0.6)
    sheet.paint(metal * (0.35 + 0.6 * rust_spots), RUST, smooth=0.2)
    splits = 1.0 - smooth_step(np.abs(sheet.noise(0.07, sheet.seed + 5, 3) - 0.5), 0.004, 0.018)
    sheet.paint(splits * leather * 0.75, LEATHER_CRACK, smooth=0.05)
    worn = sheet.near_edges(0.03) * smooth_step(sheet.noise(0.05, sheet.seed + 8), 0.45, 0.62)
    sheet.paint(worn * leather * 0.8, LEATHER_CRACK)
    sheet.smooth *= 0.6
    sheet.metal *= 0.5
    settle(sheet, grime=0.45, dust=0.4, damp=0.5, damp_height=0.3)
