"""The scans of the Rooftops package: terrace set, plastic chair, cables and a wall lamp."""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX
from kit.aged_scan import MOSS, ON_FACE, RUSTED_METAL, Pose, Scanned, add_scan, settle, bleach, cracks
from kit.props import at, lump, new_mesh, tube
from kit.scan_sheets import smooth_step

ALGAE = (0.27, 0.31, 0.17)


def _islands(bm, verts):
    seen = set()
    for start in verts:
        if start in seen:
            continue
        island, open_ = [], [start]
        seen.add(start)
        while open_:
            vert = open_.pop()
            island.append(vert)
            for edge in vert.link_edges:
                other = edge.other_vert(vert)
                if other not in seen:
                    seen.add(other)
                    open_.append(other)
        yield island


def _is_slat(island):
    """The set's boards are plain boxes of 16 or 20 corners, a forearm long and under 2 cm thick."""
    if len(island) not in (16, 20):
        return False
    size = [max(v.co[a] for v in island) - min(v.co[a] for v in island) for a in range(3)]
    return 0.3 < max(size) < 0.6


def _strip_slats(mesh, rng, keep_share):
    """Takes the wooden boards off the iron frames; a few hang on, askew."""
    bm = mesh.bm
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=0.0004)
    doomed = []
    for island in list(_islands(bm, list(bm.verts))):
        if not _is_slat(island):
            continue
        if rng.random() > keep_share:
            doomed.extend(island)
            continue
        centre = sum((v.co for v in island), Vector()) / len(island)
        turn = Matrix.Rotation(math.radians(rng.uniform(-14, 14)), 4, "Z")
        for vert in island:
            vert.co = centre + turn @ (vert.co - centre) - Vector((0, 0, 0.012))
    bmesh.ops.delete(bm, geom=doomed, context="VERTS")


def _part(name, scan_id, part, recipe, damage):
    """One scanned piece on its own, centred on the origin."""
    mesh = new_mesh()
    add_scan(mesh, name, Scanned(scan_id, recipe, damage=damage, parts=part))
    return mesh


def _appended(target, source, matrix):
    """Adds `source`'s geometry to `target`, moved by `matrix`, keeping UVs and slots."""
    data = bpy.data.meshes.new("part")
    source.bm.to_mesh(data)
    source.bm.free()
    start = len(target.bm.verts)
    target.bm.from_mesh(data)
    bpy.data.meshes.remove(data)
    target.bm.verts.ensure_lookup_table()
    for vert in target.bm.verts[start:]:
        vert.co = matrix @ vert.co


def terrace_set_rusted():
    """The terrace table and two chairs down to their iron, one chair on its back."""
    rng = random.Random("terrace")
    mesh = new_mesh()
    table = _part("TerraceSetRustedTable", "outdoor_table_chair_set_01",
                  ["outdoor_table_chair_set_01_table"], RUSTED_METAL, 0.75)
    _strip_slats(table, rng, 0.25)
    _appended(mesh, table, at(0, 0.0, 0, rz=8))
    chairs = new_mesh()
    add_scan(chairs, "TerraceSetRustedChair", Scanned("outdoor_table_chair_set_01", RUSTED_METAL, damage=0.75,
                                                      parts=["outdoor_table_chair_set_01_chair_01"]))
    _strip_slats(chairs, rng, 0.2)
    spare = new_mesh()
    spare.bm.free()
    spare.bm = chairs.bm.copy()
    _appended(mesh, chairs, at(-0.06, -0.62, 0, rz=-6))
    spare.bm.verts.ensure_lookup_table()
    tipped = at(rz=205) @ at(rx=-88)
    for vert in spare.bm.verts:
        vert.co = tipped @ vert.co
    low = min(v.co.z for v in spare.bm.verts)
    _appended(mesh, spare, at(0.12, 0.78, -low))
    for leg_x, leg_y in ((-0.3, -0.3), (0.22, -0.2), (-0.2, 0.25), (0.25, 0.2)):
        for _ in range(3):
            lump(mesh, (leg_x + rng.uniform(-0.06, 0.06), leg_y + rng.uniform(-0.06, 0.06), 0.006),
                 (rng.uniform(0.03, 0.06), rng.uniform(0.025, 0.05), rng.uniform(0.01, 0.022)), "Moss", rng)
    return mesh


def _chalky_green(sheet, damage):
    """White garden plastic after a century: chalked, crazed and green where the rain lies."""
    sheet.grey(0.7)
    sheet.tone((0.86, 0.86, 0.82))
    bleach(sheet, 0.5)
    settle(sheet, grime=0.55, dust=0.25, damp=0.7, damp_height=0.35)
    patches = smooth_step(sheet.noise(0.14, 71, 5), 0.40, 0.66)
    sheet.paint(patches * (0.45 + 0.4 * damage), ALGAE, smooth=0.1)
    sheet.paint(smooth_step(sheet.noise(0.05, 77, 4), 0.56, 0.7) * sheet.near_edges(0.03), MOSS, smooth=0.05)
    cracks(sheet, 0.5, 0.05, 81)


def cables_down():
    """Fallen cabling snaking over the ground, its junction boxes still on."""
    rng = random.Random("cables")
    mesh = new_mesh()
    ends = []
    for index, (x, length, wander) in enumerate(((-0.22, 3.1, 0.20), (0.05, 2.4, 0.32), (0.24, 1.7, 0.18))):
        phase = rng.uniform(0, 6)
        points = []
        for i in range(33):
            t = i / 32
            y = (t - 0.5) * length + (index - 1) * 0.25
            swing = math.sin(t * 7.0 + phase) * wander * math.sin(math.pi * t) + math.sin(t * 19 + phase) * 0.03
            height = 0.014 + max(0.0, math.sin(t * 11 + phase * 2)) ** 6 * 0.07
            points.append(Vector((x + swing, y, height)))
        tube(mesh, points, 0.014 if index < 2 else 0.009, "PerishedRubber", 6)
        ends.extend((points[0], points[-1]))
    coil = [Vector((0.02 + math.cos(a * 0.42) * (0.17 + a * 0.0012), -0.2 + math.sin(a * 0.42) * (0.15 - a * 0.001),
                    0.016 + a * 0.0009)) for a in range(52)]
    tube(mesh, coil, 0.013, "PerishedRubber", 6)
    box_mesh = _part("CablesDownBox", "modular_electric_cables", ["cable_box_4way"], RUSTED_METAL, 0.55)
    flat = Matrix.Rotation(math.radians(-90), 4, "X")
    for place, turn in ((ends[0], 4), (ends[3], 70), (ends[5], -35)):
        piece = new_mesh()
        piece.bm.free()
        piece.bm = box_mesh.bm.copy()
        _appended(mesh, piece, at(place.x, place.y, 0.03, rz=turn) @ Matrix.Scale(1.6, 4) @ flat)
    box_mesh.bm.free()
    for _ in range(12):
        lump(mesh, (rng.uniform(-0.3, 0.3), rng.uniform(-1.3, 1.3), 0.008),
             (rng.uniform(0.02, 0.05), rng.uniform(0.02, 0.04), rng.uniform(0.008, 0.02)), "Moss", rng)
    return mesh


def wall_lamp_fallen():
    """A wall lamp come off its bracket, lying on its side with its glass gone."""
    mesh = new_mesh()
    slots = add_scan(mesh, "WallLampFallen", Scanned("industrial_wall_lamp", RUSTED_METAL,
                                                     Pose(tip=14, roll=104, turn=35), damage=0.7))
    glass = [MATERIAL_INDEX[slot] for material, slot in slots.items() if "glass" in material]
    bmesh.ops.delete(mesh.bm, geom=[f for f in mesh.bm.faces if f.material_index in glass], context="FACES")
    low = min(v.co.z for v in mesh.bm.verts)
    bmesh.ops.translate(mesh.bm, verts=list(mesh.bm.verts), vec=(0, 0, -low - 0.01))
    return mesh


SCANS = {
    "TerraceSetRusted": terrace_set_rusted,
    "ChairPlasticTipped": ("plastic_monobloc_chair_01", _chalky_green, Pose(roll=97, turn=28), None, 0.6),
    "CablesDown": cables_down,
    "WallLampFallen": wall_lamp_fallen,
}
