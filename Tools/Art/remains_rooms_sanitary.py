"""Cracked bathroom ceramics, lofted from rounded cross-sections, with their own glaze sheet."""
import math
from typing import NamedTuple

import bpy
import numpy as np
from mathutils import Vector

from kit.aged_scan import EDGE_VOXELS, cracks, rust, settle, show_sheet
from kit.props import at, new_mesh, paint_face, rounded_rect, tube
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import Sheet, smooth_step
from remains_rooms_parts import shards
from remains_rooms_surgery import assemble

GLAZE = (0.74, 0.73, 0.68)
LIMESCALE = (0.45, 0.33, 0.2)
CORNER_STEPS = 8
TILE = 0.6  # metres of ceramic per sheet tile


class Section(NamedTuple):
    width: float
    depth: float
    z: float
    y: float = 0.0
    corner: float = 0.45  # share of the smaller side rounded off


class Chip(NamedTuple):
    """A bite out of a rim: every vert higher than `above` near `angle` degrees is pulled down."""
    angle: float
    spread: float
    depth: float
    above: float


def loft(mesh, slot, sections, chips=()):
    """A skin over the sections in order; the last one is closed."""
    rings = []
    for section in sections:
        corner = min(section.width, section.depth) * section.corner
        ring = rounded_rect(section.width, section.depth, corner, section.z, (0.0, section.y), CORNER_STEPS)
        rings.append([mesh.bm.verts.new(_chipped(point, section.y, chips)) for point in ring])
    count = len(rings[0])
    along = 0.0
    for n, (lower, upper) in enumerate(zip(rings, rings[1:])):
        step = (upper[0].co - lower[0].co).length
        for i in range(count):
            j = (i + 1) % count
            uvs = [(i / count, along / TILE), ((i + 1) / count, along / TILE),
                   ((i + 1) / count, (along + step) / TILE), (i / count, (along + step) / TILE)]
            paint_face(mesh, [lower[i], lower[j], upper[j], upper[i]], slot, uvs)
        along += step
    paint_face(mesh, rings[-1], slot, [(0.5 + 0.1 * math.cos(math.tau * i / count),
                                        0.5 + 0.1 * math.sin(math.tau * i / count)) for i in range(count)])


def _chipped(point, centre_y, chips):
    angle = math.degrees(math.atan2(point.y - centre_y, point.x))
    for chip in chips:
        away = abs((angle - chip.angle + 180.0) % 360.0 - 180.0)
        if point.z > chip.above and away < chip.spread:
            jagged = 0.7 + 0.3 * math.sin(away * 0.9)
            return Vector((point.x, point.y, point.z - chip.depth * jagged * (1.0 - (away / chip.spread) ** 2)))
    return point


def paint_glaze_sheet(obj, slot, size=1024):
    """Crazed white glaze gone grey, with brown water marks."""
    albedo = np.full((size, size, 3), GLAZE, dtype=np.float32)
    flat = np.broadcast_to(np.array((0.5, 0.5, 1.0), dtype=np.float32), (size, size, 3)).copy()
    sheet = Sheet(slot, albedo, flat, np.full((size, size), 0.75, np.float32), np.zeros((size, size), np.float32))
    sheet.lay_on(obj, EDGE_VOXELS)
    sheet.seed = 431
    marks = smooth_step(sheet.noise(0.09, 7, 5, (1.0, 1.0, 0.25)), 0.55, 0.68)
    sheet.paint(marks * 0.75, LIMESCALE, smooth=0.25)
    cracks(sheet, 0.9, 0.06, sheet.seed)
    settle(sheet, grime=0.5, dust=0.5, damp=0.45, damp_height=0.2)
    rust(sheet, 0.04, 0.4, 19)
    sheet.save()
    show_sheet(slot)


def washbasin():
    """A pedestal basin with a corner of its rim knocked out."""
    slot = register_scan_slot("WashbasinCracked")
    mesh = new_mesh()
    loft(mesh, slot, (Section(0.24, 0.22, 0.0), Section(0.22, 0.2, 0.04), Section(0.15, 0.14, 0.14),
                      Section(0.13, 0.13, 0.45), Section(0.17, 0.15, 0.68), Section(0.19, 0.17, 0.7)))
    chips = (Chip(-38.0, 34.0, 0.085, 0.8), Chip(150.0, 14.0, 0.03, 0.82))
    loft(mesh, slot, (Section(0.18, 0.18, 0.68, 0.0), Section(0.34, 0.3, 0.72, 0.0),
                      Section(0.54, 0.42, 0.79, -0.02, 0.35), Section(0.58, 0.45, 0.84, -0.02, 0.3),
                      Section(0.575, 0.445, 0.858, -0.02, 0.3), Section(0.54, 0.41, 0.862, -0.025, 0.3),
                      Section(0.46, 0.31, 0.852, -0.06, 0.45), Section(0.42, 0.28, 0.81, -0.06),
                      Section(0.3, 0.2, 0.752, -0.055), Section(0.12, 0.09, 0.738, -0.04),
                      Section(0.04, 0.04, 0.734, -0.04)), chips)
    for side in (-0.14, 0.14):
        tube(mesh, [(side, 0.14, 0.855), (side, 0.14, 0.93), (side, 0.075, 0.945), (side, 0.07, 0.91)],
             0.013, "CorrugatedIron", sides=8)
    tube(mesh, [(0.0, 0.05, 0.68), (0.0, 0.05, 0.5), (0.0, 0.14, 0.45), (0.0, 0.19, 0.45)], 0.02,
         "CorrugatedIron", sides=8)
    shards(mesh, (0.24, -0.3), (0.12, 0.1), slot, "washbasin", count=7, size=0.09)
    return assemble(mesh=mesh)


def toilet():
    """A floor pan and its low cistern, seat and lid long gone, the cistern lid slid askew."""
    slot = register_scan_slot("ToiletCracked")
    mesh = new_mesh()
    chips = (Chip(-118.0, 30.0, 0.075, 0.33),)
    loft(mesh, slot, (Section(0.25, 0.4, 0.0, 0.02), Section(0.23, 0.37, 0.05, 0.02), Section(0.17, 0.27, 0.15, 0.03),
                      Section(0.2, 0.3, 0.23, 0.0), Section(0.33, 0.45, 0.33, -0.06), Section(0.37, 0.5, 0.385, -0.07),
                      Section(0.365, 0.495, 0.41, -0.07), Section(0.33, 0.46, 0.415, -0.07),
                      Section(0.26, 0.36, 0.405, -0.09), Section(0.23, 0.32, 0.34, -0.085),
                      Section(0.15, 0.2, 0.24, -0.06), Section(0.07, 0.08, 0.2, -0.03)), chips)
    loft(mesh, slot, (Section(0.22, 0.14, 0.33, 0.17), Section(0.28, 0.17, 0.41, 0.2)))
    loft(mesh, slot, (Section(0.4, 0.15, 0.41, 0.24, 0.2), Section(0.44, 0.17, 0.44, 0.24, 0.16),
                      Section(0.46, 0.18, 0.76, 0.24, 0.16), Section(0.43, 0.15, 0.762, 0.24, 0.16),
                      Section(0.41, 0.13, 0.66, 0.24, 0.16)))
    lid = new_mesh()
    loft(lid, slot, (Section(0.47, 0.19, 0.0, 0.0, 0.16), Section(0.49, 0.21, 0.015, 0.0, 0.16),
                     Section(0.47, 0.19, 0.04, 0.0, 0.16), Section(0.3, 0.08, 0.048, 0.0, 0.3)))
    _append(mesh, lid, at(0.07, 0.21, 0.768, ry=4.0, rz=17.0))
    tube(mesh, [(-0.19, 0.26, 0.46), (-0.26, 0.27, 0.36), (-0.26, 0.3, 0.12), (-0.26, 0.33, 0.1)], 0.012,
         "CorrugatedIron", sides=8)
    shards(mesh, (-0.22, -0.34), (0.1, 0.09), slot, "toilet", count=7, size=0.08)
    return assemble(mesh=mesh)


def _append(mesh, other, matrix):
    data = bpy.data.meshes.new("part")
    other.bm.to_mesh(data)
    data.transform(matrix)
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)
