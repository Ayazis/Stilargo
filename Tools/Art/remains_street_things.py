"""Benches, carts, a manhole, guttering, a roller shutter and a heap of rubbish."""
import math
import random

import bmesh
from mathutils import Matrix, Vector, noise

from kit.aged_scan import (PAINTED_METAL, RUSTED_METAL, WOOD, Pose, Scanned, settle, smooth_step)
from kit.bent_sheet import Corrugation, Damage, bent_sheet
from kit.foot_bank import foot_bank
from kit.props import at, box, lathe, lump, new_mesh
from kit.swept_tube import bent_tube
from remains_street_moves import (bounds, copied, crumpled, cut, decimated, merge, rested, scan_in_place, scan_mesh,
                                  subdivided, washed)

BENCH_AXIS = (-1.135, 0.0, 0.0)  # middle of the set's one-seat bench
BENCH_IRON = ("legs_single", "legs_double", "arm_rest_01", "arm_rest_02", "back_support_l", "back_support_r",
              "crossbar")
RAIL_RADIUS = 0.016
SEAT_RAILS = (((-1.17, -0.22, 0.42), (0.1, -0.22, 0.4), (1.13, -0.22, 0.42)),
              ((-1.17, 0.18, 0.42), (-0.3, 0.19, 0.34), (1.13, 0.18, 0.42)),
              ((-1.0, 0.31, 0.79), (0.15, 0.33, 0.72), (0.94, 0.31, 0.79)))
HOLE_RADIUS = 0.31
WET_CARD = (0.43, 0.34, 0.23)
BAG_BLACK = (0.13, 0.135, 0.15)
BAG_SLOT = "ScanTrashHeap"


def _bench(name, stub_end):
    """The iron of a street bench and the rotten end of one seat board, left of `stub_end`."""
    iron = scan_in_place(name, Scanned("modular_street_seating", RUSTED_METAL, damage=0.75, parts=BENCH_IRON),
                         BENCH_AXIS)
    board = scan_in_place(f"{name}Wood", Scanned("modular_street_seating", WOOD, damage=0.9, parts=("seat",)),
                          BENCH_AXIS)
    subdivided(board, 0.08)
    cut(board, (stub_end, 0, 0), (1, 0.45, 0), "GreyWoodDark", ragged=0.06, seed=name)
    bmesh.ops.delete(board.bm, context="FACES", geom=[
        face for face in board.bm.faces
        if noise.noise(face.calc_center_median() * 11.0) > 0.35 and face.calc_center_median().y < -0.12])
    merge(iron, crumpled(board, 0.008, 0.06, 2.0))
    for path in SEAT_RAILS:
        bent_tube(iron, path, RAIL_RADIUS, "RustedMetal", sides=6)
    return iron


def iron_bench():
    mesh = new_mesh()
    merge(mesh, _bench("BenchIronOnly", -0.62), at(z=-0.05, ry=1.5))
    foot_bank(mesh, (2.3, 0.55), "bench", reach=0.12, height=0.06, tufts=30)
    return mesh


def tipped_bench():
    """Shoved over onto its back, the seat frame standing on edge and the legs sticking out."""
    bench = _bench("BenchTipped", -0.5)
    bench.bm.transform(at(rx=-97, ry=2))
    mesh = new_mesh()
    merge(mesh, rested(bench, 0.04), at(rz=12))
    low, high = bounds(mesh)
    foot_bank(mesh, (2.1, 0.45), "tipped", reach=0.1, height=0.05,
              centre=((low.x + high.x) / 2, high.y - 0.3), tufts=30)
    return mesh


def _rusted_scan(name, scan_id, placement, limit=16000):
    scan = scan_mesh(name, Scanned(scan_id, placement[0], placement[1], damage=0.75))
    return decimated(scan, limit)


def hand_truck():
    mesh = new_mesh()
    truck = _rusted_scan("HandTruckRusted", "hand_truck", (RUSTED_METAL, Pose(tip=-80.0, roll=4.0)))
    merge(mesh, rested(truck, 0.04), at(rz=16))
    foot_bank(mesh, (0.55, 1.25), "hand truck", reach=0.12, height=0.05)
    return mesh


def storage_cart():
    mesh = new_mesh()
    cart = _rusted_scan("StorageCartRusted", "industrial_storage_cart", (RUSTED_METAL, Pose(roll=4.0)))
    merge(mesh, rested(cart, 0.09))
    foot_bank(mesh, (1.55, 1.0), "storage cart", reach=0.14, height=0.1, tufts=34)
    return mesh


def tool_cart():
    mesh = new_mesh()
    cart = _rusted_scan("ToolCartRusted", "tool_cart", (PAINTED_METAL, Pose(tip=3.0, roll=-5.0)), 18000)
    merge(mesh, rested(cart, 0.07))
    foot_bank(mesh, (1.15, 0.65), "tool cart", reach=0.14, height=0.09)
    return mesh


def manhole():
    """The cover shoved half off its frame over the black of the shaft."""
    frame = scan_mesh("ManholeCover", Scanned("water_manhole_cover", RUSTED_METAL, damage=0.6,
                                              parts=("water_manhole_cover_frame",)))
    cover = scan_mesh("ManholeCoverLid", Scanned("water_manhole_cover", RUSTED_METAL, damage=0.7,
                                                 parts=("water_manhole_cover",)))
    mesh = new_mesh()
    foot_bank(mesh, (0.7, 0.7), "manhole", reach=0.16, height=0.022, tufts=14)
    bmesh.ops.delete(mesh.bm, context="FACES", geom=[
        face for face in mesh.bm.faces if face.calc_center_median().xy.length < HOLE_RADIUS + 0.04])
    lathe(mesh, [(0.0, 0.0), (HOLE_RADIUS, 0.0), (HOLE_RADIUS, 0.006), (0.0, 0.006)], "PerishedRubber", sides=28)
    merge(mesh, rested(frame), at(z=-0.012))
    merge(mesh, decimated(cover, 4000), at(x=0.36, y=-0.22, z=0.035, rx=3, ry=-5, rz=30))
    return mesh


def _gutter_part(part):
    return scan_mesh("GutterFallen", Scanned("modular_metal_gutter", RUSTED_METAL, damage=0.6,
                                             parts=(f"modular_metal_gutter{part}",)))


def fallen_gutter():
    """A run of gutter and downpipe down off the wall, buckled where it struck."""
    trough = subdivided(_gutter_part(""), 0.18)
    for vert in trough.bm.verts:
        vert.co.z += 0.09 * math.exp(-((vert.co.x - 0.2) / 0.16) ** 2)
        vert.co.y += 0.1 * math.exp(-((vert.co.x - 0.2) / 0.25) ** 2)
    pipe = subdivided(_gutter_part("_section"), 0.18)
    pipe.bm.transform(at(ry=90))
    funnel, bend, bracket = _gutter_part("_funnel"), _gutter_part("_bend"), _gutter_part("_bracing")
    funnel.bm.transform(at(rx=104))
    bend.bm.transform(at(ry=90))
    mesh = new_mesh()
    merge(mesh, rested(trough, 0.015), at(x=-0.35, y=0.12, rz=6))
    merge(mesh, trough, at(x=1.12, y=-0.05, rz=-17))
    merge(mesh, rested(pipe, 0.02), at(x=-0.55, y=-0.34, rz=-21))
    merge(mesh, pipe, at(x=0.55, y=-0.5, rz=12))
    merge(mesh, rested(funnel, 0.02), at(x=-1.27, y=-0.16, rz=60))
    merge(mesh, rested(bend, 0.02), at(x=1.25, y=-0.5, rz=50))
    merge(mesh, rested(bracket, 0.01), at(x=0.3, y=-0.18, rz=200))
    for index, (x, y) in enumerate(((-0.8, 0.0), (0.4, 0.15), (1.2, -0.3))):
        foot_bank(mesh, (0.3, 0.2), f"gutter {index}", reach=0.14, height=0.035, centre=(x, y))
    return mesh


def fallen_shutter():
    """The curtain of slats down on the pavement, buckled, one guide rail still beside it."""
    mesh = new_mesh()
    bent_sheet(mesh, (2.3, 1.15), "CorrugatedIron", "shutter", corrugation=Corrugation(0.085, 0.014),
               damage=Damage(dents=5, dent_depth=0.05, bend=16.0, curl=0.18, ragged=0.07, holes=0.3),
               matrix=at(rz=79))
    bent_tube(mesh, [(-0.72, -1.15, 0.02), (-0.64, 0.1, 0.05), (-0.95, 1.05, 0.02)], 0.022, "RustedMetal", sides=4)
    bent_tube(mesh, [(0.7, -0.9, 0.02), (0.8, 0.25, 0.03)], 0.022, "RustedMetal", sides=4)
    # The coil of slats still on its axle, torn off with its end plates.
    lathe(mesh, [(0.0, 0.0), (0.17, 0.0), (0.17, 0.015), (0.125, 0.02), (0.14, 0.6), (0.12, 1.18), (0.17, 1.185),
                 (0.17, 1.2), (0.0, 1.2)], "CorrugatedIron", at(x=-0.55, y=1.36, z=0.13, ry=90, rz=-6), sides=18)
    lathe(mesh, [(0.0, -0.08), (0.028, -0.08), (0.028, 1.28), (0.0, 1.28)], "RustedMetal",
          at(x=-0.55, y=1.36, z=0.13, ry=90, rz=-6), sides=8)
    # The bottom rail that met the pavement, wider than the curtain, with its handle.
    box(mesh, (1.36, 0.11, 0.075), "RustedMetal", at(x=-0.22, y=-1.17, z=0.06, rz=-11))
    bent_tube(mesh, [(-0.4, -1.19, 0.09), (-0.38, -1.27, 0.14), (-0.14, -1.32, 0.14), (-0.1, -1.24, 0.09)], 0.014,
              "RustedMetal", sides=6)
    foot_bank(mesh, (1.1, 2.3), "shutter", reach=0.12, height=0.03, tufts=26)
    return mesh


# ---------------------------------------------------------------- rubbish

def _old_bag(sheet, damage):
    sheet.grey(0.9)
    washed(sheet, 0.82, BAG_BLACK, smooth=0.55)
    settle(sheet, grime=0.25, dust=0.3 * damage, damp=0.3, damp_height=0.12)


def _wet_card(sheet, damage):
    sheet.grey(0.9)
    washed(sheet, 0.85, WET_CARD, smooth=0.05)
    sheet.smooth *= 0.3
    sheet.metal *= 0.0
    sheet.paint(smooth_step(sheet.noise(0.09, sheet.seed, 5), 0.52, 0.64) * 0.7, (0.14, 0.11, 0.07))
    settle(sheet, grime=0.5, dust=0.25, damp=0.8, damp_height=0.14)


def _slumped(part, squash, seed):
    for vert in part.bm.verts:
        spread = 1.0 + 0.35 * (1.0 - squash) * max(0.0, 1.0 - vert.co.z * 3.0)
        vert.co.x *= spread
        vert.co.y *= spread
        vert.co.z *= squash
    return crumpled(part, 0.012, 0.16, seed)


def _tied(bag):
    """The bag with its neck drawn in and two loose ears above the knot."""
    top = bounds(bag)[1].z
    for vert in bag.bm.verts:
        neck = max(0.0, (vert.co.z / top - 0.72) / 0.28)
        vert.co.x *= 1.0 - 0.75 * min(1.0, neck * 2.0)
        vert.co.y *= 1.0 - 0.75 * min(1.0, neck * 2.0)
    for side in (-1.0, 1.0):
        lathe(bag, [(0.0, 0.0), (0.028, 0.01), (0.05, 0.085), (0.012, 0.12), (0.0, 0.11)], BAG_SLOT,
              at(z=top - 0.04, ry=side * 42.0), sides=7)
    return bag


def _split(bag):
    """The front torn open: ragged hole, and the inside of the far wall showing through it."""
    lining = copied(bag)
    lining.bm.transform(Matrix.Scale(0.96, 4))
    bmesh.ops.reverse_faces(lining.bm, faces=list(lining.bm.faces))
    torn = copied(bag)
    for part in (torn, lining):
        hole = []
        for face in part.bm.faces:
            middle = face.calc_center_median()
            ragged = 0.07 * noise.noise(middle * 14.0)
            if middle.y < -0.05 + ragged and 0.08 + ragged < middle.z < 0.4 + ragged and abs(middle.x) < 0.15 + ragged:
                hole.append(face)
        bmesh.ops.delete(part.bm, geom=hole, context="FACES")
    merge(torn, lining)
    return torn


def _bottle(mesh, matrix):
    profile = [(0.0, 0.0), (0.036, 0.004), (0.038, 0.17), (0.033, 0.2), (0.014, 0.235), (0.013, 0.29),
               (0.017, 0.295), (0.0, 0.296)]
    lathe(mesh, profile, "DarkGlass", matrix, sides=14)


def _spill(mesh, can, centre, rng):
    """What fell out of a split bag."""
    for _ in range(4):
        x, y = centre[0] + rng.uniform(-0.14, 0.14), centre[1] + rng.uniform(-0.12, 0.1)
        merge(mesh, can, at(x=x, y=y, z=rng.uniform(0.04, 0.09), ry=rng.uniform(-30, 30), rz=rng.uniform(0, 360)))
    for _ in range(7):
        x, y = centre[0] + rng.uniform(-0.16, 0.16), centre[1] + rng.uniform(-0.12, 0.14)
        size = rng.uniform(0.04, 0.08)
        lump(mesh, (x, y, 0.07), (size, size * 0.7, size * 0.25), "LitterPlaster", rng, 0.6)


def trash_heap():
    rng = random.Random("trash")
    bag = decimated(scan_mesh("TrashHeap", Scanned("trashbag", _old_bag, damage=0.6)), 3200)
    box = decimated(scan_mesh("TrashHeapBox", Scanned("cardboard_box_01", _wet_card, damage=0.8)), 1600)
    can = decimated(scan_mesh("TrashHeapCan", Scanned("can_rusted", RUSTED_METAL, damage=0.8)), 400)
    can.bm.transform(at(ry=90))
    rested(can, 0.0)
    tied = _tied(copied(bag))
    mesh = new_mesh()
    foot_bank(mesh, (1.1, 0.7), "heap", reach=0.22, height=0.07, tufts=18)
    for index, (x, y, squash, turn) in enumerate(((-0.42, 0.16, 1.0, 20), (0.14, 0.26, 0.9, 140))):
        merge(mesh, _slumped(copied(tied), squash, index), at(x=x, y=y, z=0.0, rx=rng.uniform(-7, 7), rz=turn))
    merge(mesh, _slumped(_split(tied), 0.85, 3.0), at(x=-0.12, y=-0.16, rz=8))
    merge(mesh, _slumped(_split(tied), 0.75, 6.0), at(x=0.52, y=0.02, rx=-6, rz=55))
    merge(mesh, _slumped(copied(box), 0.6, 5.0), at(x=-0.6, y=-0.22, z=0.02, ry=-8, rz=-40))
    _spill(mesh, can, (-0.1, -0.45), rng)
    for x, y in ((0.36, -0.36), (-0.38, -0.44)):
        _bottle(mesh, at(x=x, y=y, z=0.09, rx=90 + rng.uniform(-8, 8), rz=rng.uniform(0, 360)))
    return mesh
