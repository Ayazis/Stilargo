"""The solid scans of the wild package: dead wood, rocks and branches, reduced, copied and piled."""
import math
import random

import bpy
import numpy as np
from mathutils import Matrix

from kit.aged_scan import Pose, Scanned, _foot, add_scan, bleach, cracks, moss_on_top, settle, smooth_step
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh


# ---------------------------------------------------------------- recipes

def dead_wood(sheet, damage):
    """Fallen timber gone silver-grey, split, green where it faces the sky."""
    sheet.grey(0.2)
    bleach(sheet, 0.12)
    cracks(sheet, 0.5, 0.06, sheet.seed + 7)
    sheet.smooth *= 0.55
    settle(sheet, grime=0.3, dust=0.0, damp=0.55, damp_height=_foot(sheet, 0.25))
    moss_on_top(sheet, damage, sheet.seed + 31)


def mossy_rock(sheet, damage):
    sheet.grey(0.12)
    sheet.smooth *= 0.6
    settle(sheet, grime=0.3, dust=0.0, damp=0.6, damp_height=_foot(sheet, 0.25))
    lichen = smooth_step(sheet.noise(0.05, sheet.seed, 6), 0.63, 0.68)
    sheet.paint(lichen * 0.5, (0.55, 0.57, 0.45), smooth=0.06)
    moss_on_top(sheet, damage, sheet.seed + 31)


# ---------------------------------------------------------------- mesh handling

def scan_mesh(name, scan_id, recipe, **fields):
    """One scan, posed and centred on the floor, in a mesh of its own."""
    mesh = new_mesh()
    add_scan(mesh, name, Scanned(scan_id, recipe, **fields))
    return mesh


def triangles(mesh):
    return sum(len(face.verts) - 2 for face in mesh.bm.faces)


def decimated(mesh, budget):
    """The mesh collapsed to about `budget` triangles."""
    count = triangles(mesh)
    if count <= budget:
        return mesh
    data = bpy.data.meshes.new("full")
    mesh.bm.to_mesh(data)
    obj = bpy.data.objects.new("full", data)
    bpy.context.collection.objects.link(obj)
    modifier = obj.modifiers.new("reduce", "DECIMATE")
    modifier.ratio = budget / count
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    reduced = bpy.data.meshes.new_from_object(evaluated)
    result = new_mesh()
    result.bm.from_mesh(reduced)
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)
    bpy.data.meshes.remove(reduced)
    mesh.bm.free()
    return result


def merge(target, source, matrix=None):
    """A copy of `source`, moved by `matrix`, added to `target`."""
    data = bpy.data.meshes.new("copy")
    source.bm.to_mesh(data)
    if matrix is not None:
        data.transform(matrix)
    target.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def bank_round(mesh, reach, seed, tufts=None):
    """Soil, moss and grass round whatever of the mesh stands on the ground."""
    low = [v.co for v in mesh.bm.verts if v.co.z < 0.08]
    xs, ys = [p.x for p in low], [p.y for p in low]
    foot_bank(mesh, (max(xs) - min(xs), max(ys) - min(ys)), seed, reach=reach,
              centre=((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2), tufts=tufts)


def _single(name, scan_id, budget, bank=0.0, **fields):
    mesh = decimated(scan_mesh(name, scan_id, fields.pop("recipe", dead_wood), **fields), budget)
    if bank:
        bank_round(mesh, bank, name)
    return mesh


# ---------------------------------------------------------------- models

def trunk_fallen():
    return _single("TrunkFallen", "dead_tree_trunk_02", 22000, damage=0.55, pose=Pose(sunk=0.12),
                   parts=["dead_tree_trunk_02_LOD1"])


def trunk_fallen_thin():
    return _single("TrunkFallenThin", "dead_tree_trunk", 16000, damage=0.6, pose=Pose(sunk=0.08))


def _rock_group(name, scan_id, rocks, budget):
    """`rocks` is (part, scale, x, y, turn, sunk share) per rock, the largest first."""
    mesh = new_mesh()
    areas = [scale ** 1.4 for _, scale, *_ in rocks]
    for (part, scale, x, y, turn, sunk), area in zip(rocks, areas):
        rock = scan_mesh(name, scan_id, mossy_rock, damage=0.55, parts=[part])
        rock = decimated(rock, int(budget * area / sum(areas)))
        top = max(v.co.z for v in rock.bm.verts)
        merge(mesh, rock, at(x, y, -top * scale * sunk, rz=turn) @ Matrix.Scale(scale, 4))
        rock.bm.free()
    bank_round(mesh, 0.04, name)
    return mesh


def rocks_mossy_a():
    rock = "rock_moss_set_02_rock"
    return _rock_group("RocksMossyA", "rock_moss_set_02",
                       [(rock + "11", 0.68, 0.0, 0.1, 20, 0.22), (rock + "08", 0.6, 0.78, -0.25, 140, 0.25),
                        (rock + "09", 0.36, -0.62, -0.42, 70, 0.2), (rock + "12", 0.22, 0.35, -0.62, 200, 0.25)],
                       17000)


def rocks_mossy_b():
    rock = "rock_moss_set_02_rock"
    return _rock_group("RocksMossyB", "rock_moss_set_02",
                       [(rock + "10", 0.62, -0.25, 0.05, 195, 0.28), (rock + "07", 0.45, 0.7, 0.18, 75, 0.25),
                        (rock + "13", 0.3, 0.35, -0.5, 330, 0.2)],
                       15000)


def rocks_mossy_c():
    rock = "rock_moss_set_01_rock0"
    return _rock_group("RocksMossyC", "rock_moss_set_01",
                       [(rock + "4", 0.5, 0.05, 0.12, 0, 0.3), (rock + "3", 0.34, -0.72, -0.2, 110, 0.3),
                        (rock + "6", 0.24, 0.62, -0.3, 40, 0.25), (rock + "1", 0.17, -0.2, -0.65, 250, 0.2)],
                       18000)


def boulder_sunk():
    return _single("BoulderSunk", "boulder_01", 14000, bank=0.14, recipe=mossy_rock, damage=0.7,
                   pose=Pose(tip=6.0, roll=8.0, sunk=0.3), parts=["boulder_01_LOD2"])


def branch_heap():
    """Dry branches thrown over each other, the upper ones resting on the lower."""
    rng = random.Random("branch heap")
    branches = [decimated(scan_mesh("BranchHeap", "dry_branches_medium_01", dead_wood, damage=0.2,
                                    parts=[f"dry_branches_medium_01_{letter}"]), 2200)
                for letter in "abc"]
    mesh = new_mesh()
    for k in range(11):
        layer = k / 10
        spread = 0.45 * (1 - layer * 0.6)
        matrix = (at(rng.uniform(-spread, spread), rng.uniform(-spread, spread), layer * 0.3,
                     rz=k * 67 + rng.uniform(-25, 25))
                  @ at(rx=rng.uniform(-9, 9), ry=rng.uniform(-25, 25))
                  @ Matrix.Scale(rng.uniform(0.85, 1.2), 4))
        merge(mesh, branches[k % len(branches)], matrix)
    for branch in branches:
        branch.bm.free()
    _rest_on_ground(mesh)
    return mesh


def _rest_on_ground(mesh):
    """Lifts whatever the random tilts pushed under the floor."""
    for v in mesh.bm.verts:
        if v.co.z < 0.0:
            v.co.z *= 0.1


MODELS = {
    "TrunkFallen": trunk_fallen,
    "TrunkFallenThin": trunk_fallen_thin,
    "RocksMossyA": rocks_mossy_a,
    "RocksMossyB": rocks_mossy_b,
    "RocksMossyC": rocks_mossy_c,
    "BoulderSunk": boulder_sunk,
    "BranchHeap": branch_heap,
}
