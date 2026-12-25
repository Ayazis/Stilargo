"""The waterside's scans (buoy, pickaxe, stump, roots, barrels) and what drifted or sank with them."""
import math

from mathutils import Matrix, Vector, noise

from kit import stone_ruin
from canal_kit import MATERIAL_INDEX
from kit.aged_scan import PAINTED_METAL, Pose, Scanned
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh, plank, tube
from remains_base_relics import (FRONT_HUB, REAR_HUB, _cockpit, _drivetrain, _frame_tubes, _mudguard, _wheel)
from remains_street_moves import bounds, decimated, merge, rested, scan_mesh
from remains_waterside_forms import jittered, ring_points, strip, tufts
from remains_waterside_recipes import bare_roots, old_cask, pick_left_out, sawn_stump

# ---------------------------------------------------------------- scans

STUMP_TRIANGLES, ROOT_TRIANGLES, BARREL_TRIANGLES, BUOY_TRIANGLES = 14000, 17000, 9000, 9000


def _weathered_buoy(sheet, damage):
    sheet.grey(0.65)
    PAINTED_METAL(sheet, damage)


def buoy_beached():
    mesh = scan_mesh("BuoyBeached", Scanned("ocean_buoy", _weathered_buoy, Pose(roll=82.0, turn=80.0), None, 0.7))
    mesh = rested(decimated(mesh, BUOY_TRIANGLES), 0.09)
    low, high = bounds(mesh)
    foot_bank(mesh, ((high.x - low.x) * 0.6, (high.y - low.y) * 0.55), "buoy", reach=0.16, height=0.1, tufts=34)
    return mesh


def pickaxe_rusted():
    mesh = rested(scan_mesh("PickaxeRusted", Scanned("picke_dirty_01", pick_left_out, Pose(tip=-90.0, turn=32.0), None,
                                                     0.55)), 0.01)
    stone_ruin.rng.seed(91)
    rng = jittered("pickaxe")
    tufts(mesh, [(rng.uniform(-0.3, 0.3), rng.uniform(-0.45, 0.45)) for _ in range(7)], (0.05, 0.13))
    return mesh


def stump_broad():
    mesh = scan_mesh("StumpBroad", Scanned("tree_stump_01", sawn_stump, Pose(), None, 0.6))
    mesh = rested(decimated(mesh, STUMP_TRIANGLES), 0.07)
    low, high = bounds(mesh)
    foot_bank(mesh, ((high.x - low.x) * 0.62, (high.y - low.y) * 0.62), "stump broad", reach=0.14, height=0.06,
              tufts=30)
    return mesh


def roots_flat():
    mesh = scan_mesh("RootsFlat", Scanned("pine_roots", bare_roots, Pose(), None, 0.6))
    return rested(decimated(mesh, ROOT_TRIANGLES), 0.035)


def _barrel(part, pose, limit):
    name = "BarrelsCellar"
    return decimated(scan_mesh(name, Scanned("wooden_barrels_01", old_cask, pose, None, 0.6, (part,))), limit)


# ---------------------------------------------------------------- drift

def _driftwood(mesh, rng, start, end, radius, slot):
    start, end = Vector(start), Vector(end)
    points = []
    for k in range(9):
        share = k / 8
        point = start.lerp(end, share)
        point += noise.noise_vector(point * 2.3 + Vector((radius * 31, 0, 0))) * 0.13 * math.sin(share * 3.0)
        points.append(point)
    tube(mesh, points, lambda s: radius * (1.0 - 0.55 * s), slot, sides=7)
    for _ in range(rng.randint(0, 2)):
        root = points[rng.randint(2, 6)]
        out = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0.0, 0.8))).normalized()
        reach = rng.uniform(0.2, 0.45)
        tube(mesh, [root, root + out * reach * 0.6, root + out * reach + Vector((0, 0, -0.06))],
             lambda s: radius * 0.45 * (1.0 - 0.7 * s), slot, sides=5)


def drift_heap():
    rng = jittered("drift")
    stone_ruin.rng.seed(92)
    mesh = new_mesh()
    stone_ruin.bank(mesh, (0.0, 0.0, -0.04), (1.0, 0.48), 0.2, lambda *_: "GardenSoil", detail=(5, 26))
    for k in range(17):
        x, y = rng.uniform(-0.75, 0.75), rng.uniform(-0.38, 0.38)
        angle = rng.uniform(-1.3, 1.3) if k % 3 == 0 else rng.uniform(-0.5, 0.5)
        half = rng.uniform(0.3, 0.6)
        height = 0.22 * max(0.0, 1.0 - (x / 1.15) ** 2 - (y / 0.6) ** 2) + rng.uniform(0.0, 0.11)
        way = Vector((math.cos(angle), math.sin(angle), 0.0)) * half
        middle = Vector((x, y, height))
        tip = middle + way + Vector((0, 0, rng.uniform(-0.04, 0.12)))
        _driftwood(mesh, rng, middle - way + Vector((0, 0, -0.08)), tip,
                   rng.uniform(0.022, 0.065), "GreyWood" if k % 3 else "GreyWoodDark")
    for _ in range(5):
        matrix = at(rng.uniform(-0.8, 0.8), rng.uniform(-0.4, 0.4), rng.uniform(0.16, 0.3), rx=rng.uniform(-14, 14),
                    ry=rng.uniform(-14, 14), rz=rng.uniform(60, 120))
        plank(mesh, (0.13, rng.uniform(0.45, 0.85), 0.03), "GreyWoodDark", matrix, rng, warp=0.015, splinter=0.06)
    tyre = at(0.55, -0.22, 0.11, rx=66.0, rz=24.0)
    tube(mesh, [tyre @ p for p in ring_points((0, 0, 0), 0.26, 24)], 0.075, "PerishedRubber", sides=10, closed=True)
    for _ in range(24):
        x, y = rng.uniform(-1.0, 1.0), rng.uniform(-0.45, 0.45)
        z = 0.2 * max(0.0, 1.0 - (x / 1.15) ** 2 - (y / 0.55) ** 2) + 0.02
        way = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.1)).normalized() * rng.uniform(0.1, 0.24)
        tube(mesh, [Vector((x, y, z)), Vector((x, y, z + 0.03)) + way * 0.5, Vector((x, y, z)) + way], 0.008,
             "GreyWood", sides=4)
    return mesh


# ---------------------------------------------------------------- sunk bicycle

def _bare_slots(mesh):
    """The paint and tyre slots join the iron ones: nothing of either shows after the canal."""
    merged = {MATERIAL_INDEX["RustedPaintGreen"]: MATERIAL_INDEX["RustedMetal"],
              MATERIAL_INDEX["PerishedRubber"]: MATERIAL_INDEX["CastIron"]}
    for face in mesh.bm.faces:
        face.material_index = merged.get(face.material_index, face.material_index)


def bicycle_sunk():
    """The street's roadster again, standing askew in the silt with only its upper half clear."""
    mesh = new_mesh()
    _wheel(mesh, REAR_HUB, 0.006, "rear wheel")
    _wheel(mesh, FRONT_HUB, 0.07, "front wheel")
    _frame_tubes(mesh)
    _cockpit(mesh)
    _drivetrain(mesh)
    _mudguard(mesh, REAR_HUB, (35.0, 170.0))
    low, high = bounds(mesh)
    mesh.bm.transform(at(rx=-24.0, ry=9.0) @ Matrix.Translation((-(low.x + high.x) / 2, 0.0, -low.z)))
    mesh.bm.transform(Matrix.Translation((0.0, 0.0, -0.25)))
    foot_bank(mesh, (1.35, 0.35), "bicycle sunk", reach=0.16, height=0.09, centre=(0.0, 0.1), tufts=36)
    _bare_slots(mesh)
    return mesh


# ---------------------------------------------------------------- barrels

def _stave_piece(number, matrix, mesh):
    part = f"wooden_barrels_01_piece{number:02d}"
    piece = scan_mesh("BarrelsCellarStaves", Scanned("wooden_barrels_01", old_cask, Pose(), None, 0.7, (part,)))
    merge(mesh, decimated(piece, 900), matrix)


def barrels_cellar():
    """Two casks still whole, one standing and one rolled over, and a third burst to staves and hoops."""
    mesh = new_mesh()
    barrel = decimated(scan_mesh("BarrelsCellar", Scanned("wooden_barrels_01", old_cask, Pose(), None, 0.6,
                                                          ("wooden_barrels_01_barrel01",))), BARREL_TRIANGLES)
    merge(mesh, barrel, at(-0.5, 0.2, -0.04, ry=3.0, rz=20.0))
    merge(mesh, barrel, at(0.34, 0.34, 0.33, rz=-16.0) @ at(ry=90.0) @ at(z=-0.46, rz=130.0))
    for number, place in ((1, at(0.2, -0.45, -0.02, rz=64.0)), (2, at(-0.55, -0.5, 0.0, ry=8.0, rz=-25.0)),
                          (3, at(0.68, -0.3, 0.02, ry=-12.0, rz=105.0)), (10, at(-0.1, -0.7, 0.01, rz=20.0)),
                          (11, at(0.6, -0.7, 0.01, rz=-30.0)), (13, at(-0.7, -0.2, 0.02, rz=80.0))):
        _stave_piece(number, place, mesh)
    for matrix in (at(-0.18, -0.58, 0.035, rx=4.0), at(0.5, -0.5, 0.13, rx=16.0, ry=-12.0)):
        ring = [matrix @ p for p in ring_points((0, 0, 0), 0.31, 28, (1, 0, 0), (0, 0.9, 0))]
        for a, b in zip(ring, ring[1:] + ring[:1]):
            strip(mesh, [a, b], 0.045, 0.007, "RustedMetal", normal=(a + b) / 2 - matrix.translation)
    stone_ruin.rng.seed(93)
    rng = jittered("barrels")
    tufts(mesh, [(rng.uniform(-0.85, 0.85), rng.uniform(-0.6, 0.55)) for _ in range(10)], (0.06, 0.15))
    return mesh
