"""Drums, boxes on posts, road barriers, tyres, rims, dustbins and a hydrant."""
import math
import random

from mathutils import Matrix, Vector

from kit.aged_scan import PAINTED_METAL, RUBBER, RUSTED_METAL, STONE, Pose, Scanned, smooth_step
from kit.foot_bank import foot_bank
from kit.props import at, lump, new_mesh
from kit.stone_ruin import moss
from kit.swept_tube import bent_tube
from remains_street_moves import (bounds, copied, crumpled, cut, decimated, dented, merge, rested, scan_in_place,
                                  scan_mesh, subdivided)

BARE_CONCRETE = (0.52, 0.50, 0.46)
TYRE_THICKNESS = 0.155


def _drum(name, scan_id, recipe=RUSTED_METAL, damage=0.75):
    drum = scan_mesh(name, Scanned(scan_id, recipe, damage=damage))
    subdivided(drum, 0.12)
    return decimated(drum, 6000)


def rusted_drum():
    drum = dented(_drum("DrumRusted", "barrel_03"), (0.1, -0.31, 0.6), 0.34, (-0.02, 0.09, 0.0))
    mesh = new_mesh()
    merge(mesh, drum, at(z=-0.04, rx=3, ry=-4))
    foot_bank(mesh, (0.56, 0.56), "drum", reach=0.16, height=0.08)
    return mesh


def _lain(drum, turn, sink):
    lain = copied(drum)
    lain.bm.transform(at(rz=turn) @ at(ry=90))
    return rested(lain, sink)


def tumbled_drums():
    standing = _drum("DrumsTumbled", "barrel_03")
    lying = dented(_drum("DrumsTumbledLain", "barrel_03"), (0.0, -0.3, 0.45), 0.4, (0.0, 0.1, 0.0))
    other = _drum("DrumsTumbledOil", "Barrel_01", PAINTED_METAL, 0.95)
    mesh = new_mesh()
    merge(mesh, standing, at(x=-0.55, y=0.28, z=-0.05, ry=3))
    merge(mesh, _lain(lying, 22, 0.09), at(x=0.42, y=0.16))
    merge(mesh, _lain(other, 112, 0.12), at(x=-0.15, y=-0.5))
    foot_bank(mesh, (0.56, 0.56), "tumbled a", reach=0.16, height=0.08, centre=(-0.55, 0.28))
    foot_bank(mesh, (0.8, 0.5), "tumbled b", reach=0.14, height=0.07, centre=(0.42, 0.16))
    foot_bank(mesh, (0.45, 0.75), "tumbled c", reach=0.14, height=0.07, centre=(-0.15, -0.5))
    return mesh


def drum_stove():
    mesh = new_mesh()
    merge(mesh, scan_mesh("DrumStove", Scanned("barrel_stove", RUSTED_METAL, damage=0.6)), at(z=-0.03, ry=3, rz=10))
    foot_bank(mesh, (0.55, 0.55), "stove", reach=0.18, height=0.07)
    return mesh


def power_box():
    """A meter box on two posts, its door swung open and its cables hanging out."""
    height = 0.95
    box = scan_in_place("PowerBox", Scanned("power_box_01", PAINTED_METAL, damage=0.7, parts=("power_box_01_box",)),
                        (0.0, 0.0, -0.25))
    door = scan_in_place("PowerBoxDoor", Scanned("power_box_01", PAINTED_METAL, damage=0.8,
                                                 parts=("power_box_01_door",)), (0.0, 0.0, -0.25))
    hinge = Vector((-0.17, -0.05, 0.0))
    swing = Matrix.Translation(hinge) @ at(rz=-118, ry=4) @ Matrix.Translation(-hinge)
    head = new_mesh()
    merge(head, decimated(box, 5000))
    merge(head, door, swing)
    for index, x in enumerate((-0.1, 0.02, 0.09)):
        bent_tube(head, [(x, -0.02, 0.08), (x + 0.02, -0.13, -0.06), (x * 2.2, -0.09, -0.28 - 0.1 * index)],
                  0.008, "PerishedRubber", sides=6)
    mesh = new_mesh()
    merge(mesh, head, at(z=height, ry=-3))
    for x in (-0.14, 0.14):
        bent_tube(mesh, [(x, 0.08, -0.1), (x, 0.08, height + 0.52)], 0.022, "RustedMetal", sides=8)
    bent_tube(mesh, [(0.0, 0.05, height), (0.01, 0.07, 0.4), (0.05, 0.02, -0.05)], 0.02, "RustedMetal", sides=8)
    foot_bank(mesh, (0.34, 0.1), "power box", reach=0.18, height=0.07, centre=(0.0, 0.07))
    return mesh


# ---------------------------------------------------------------- road barriers

def _weathered_concrete(sheet, damage):
    """The warning stripes all but gone, then a century of lichen and moss."""
    sheet.grey(0.93)
    cover = 0.55 + 0.4 * smooth_step(sheet.noise(0.14, sheet.seed + 41, 5), 0.35, 0.6)
    sheet.paint(cover, BARE_CONCRETE, smooth=0.08)
    sheet.mottle(0.05, sheet.seed + 43, 0.2)
    STONE(sheet, damage)


def _barrier(name, scan_id, level, damage=0.6):
    return scan_mesh(name, Scanned(scan_id, _weathered_concrete, damage=damage,
                                   parts=(f"{scan_id}_LOD{level}",)))


def mossy_barrier():
    mesh = new_mesh()
    merge(mesh, _barrier("RoadBarrierMossy", "concrete_road_barrier", 1, 0.85), at(z=-0.07, ry=2, rz=-3))
    rng = random.Random("mossy barrier")
    moss(mesh, [(rng.uniform(-0.72, 0.72), rng.uniform(-0.22, 0.18), rng.uniform(0.04, 0.1)) for _ in range(30)])
    foot_bank(mesh, (1.55, 0.6), "mossy", reach=0.16, height=0.09)
    return mesh


def _rubble(mesh, centre, count, seed):
    rng = random.Random(seed)
    for _ in range(count):
        size = rng.uniform(0.04, 0.13)
        x, y = centre[0] + rng.uniform(-0.25, 0.25), centre[1] + rng.uniform(-0.18, 0.18)
        lump(mesh, (x, y, size * 0.25), (size, size * 0.8, size * 0.55), "OldConcrete", rng, 0.45)


def spalled_barrier():
    """A top corner knocked off, the bars of its reinforcement showing."""
    barrier = _barrier("RoadBarrierSpalled", "concrete_road_barrier_02", 0)
    cut(barrier, (0.52, 0.0, 0.8), (0.75, -0.2, 0.65), "OldConcrete", ragged=0.035, seed="spall")
    dented(barrier, (-0.3, -0.2, 0.55), 0.26, (0.0, 0.07, 0.0))
    mesh = new_mesh()
    merge(mesh, barrier, at(z=-0.05, ry=-2))
    for y, lean in ((-0.05, 0.02), (0.07, -0.03)):
        bent_tube(mesh, [(0.5, y, 0.62), (0.62, y, 0.84), (0.72 + lean, y - lean * 2, 0.94)], 0.009, "RustedMetal",
                  bend_radius=0.04, sides=6)
    _rubble(mesh, (0.85, -0.3), 12, "spall rubble")
    foot_bank(mesh, (1.55, 0.45), "spalled", reach=0.18, height=0.08)
    return mesh


def _fallen_half(mesh, half, bars, placement):
    """Lays one half of the barrier on its back with its torn bars, then stands its middle at `placement`."""
    steel = new_mesh()
    for path in bars:
        bent_tube(steel, path, 0.011, "RustedMetal", bend_radius=0.04, sides=6)
    half.bm.transform(at(rx=-93))
    steel.bm.transform(at(rx=-93))
    low, high = bounds(half)
    centred = Matrix.Translation((-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z - 0.07))
    merge(mesh, half, placement @ centred)
    merge(mesh, steel, placement @ centred)


def toppled_barrier():
    """Fallen on its back and broken in two, the halves thrown apart."""
    whole = _barrier("RoadBarrierToppled", "concrete_road_barrier_02", 1, 0.55)
    left = cut(copied(whole), (0.12, 0, 0), (1, 0, 0.3), "OldConcrete", ragged=0.045, seed="left")
    right = cut(whole, (0.12, 0, 0), (-1, 0, -0.3), "OldConcrete", ragged=0.045, seed="right")
    mesh = new_mesh()
    _fallen_half(mesh, left, (((-0.02, 0.03, 0.3), (0.2, 0.03, 0.31), (0.3, -0.06, 0.38)),
                              ((-0.14, 0.02, 0.68), (0.1, 0.02, 0.7), (0.17, 0.1, 0.66))),
                 at(x=-0.62, y=0.05, rz=-13))
    _fallen_half(mesh, right, (((0.24, 0.0, 0.46), (0.0, 0.0, 0.47), (-0.07, -0.09, 0.52)),),
                 at(x=0.62, y=-0.1, z=0.01, ry=-4, rz=21))
    _rubble(mesh, (0.08, -0.15), 14, "break")
    foot_bank(mesh, (0.9, 1.0), "toppled left", reach=0.14, height=0.07, centre=(-0.62, 0.05))
    foot_bank(mesh, (0.6, 1.0), "toppled right", reach=0.14, height=0.07, centre=(0.62, -0.1))
    return mesh


# ---------------------------------------------------------------- tyres and rims

def _flat_tyre(name):
    tyre = scan_mesh(name, Scanned("old_tyre", RUBBER, Pose(tip=90.0), damage=0.7))
    return rested(tyre)


def tyre_pile():
    tyre = _flat_tyre("TyrePile")
    mesh = new_mesh()
    merge(mesh, tyre, at(z=-0.06, ry=2))
    merge(mesh, tyre, at(x=0.05, y=0.03, z=0.085, rx=-3, rz=70))
    merge(mesh, tyre, at(x=-0.06, y=-0.02, z=0.235, rx=5, ry=4, rz=200))
    merge(mesh, tyre, at(x=0.63, y=-0.12, z=-0.07, ry=-5, rz=130))
    merge(mesh, tyre, at(x=-0.5, y=-0.14, z=0.17, ry=52, rz=14))
    foot_bank(mesh, (1.3, 0.75), "tyres", reach=0.16, height=0.09, centre=(0.05, -0.05))
    return mesh


def buried_tyre():
    tyre = scan_mesh("TyreHalfBuried", Scanned("old_tyre", RUBBER, damage=0.7))
    mesh = new_mesh()
    merge(mesh, tyre, at(z=-0.24, rx=-9, ry=7))
    foot_bank(mesh, (0.56, 0.18), "buried tyre", reach=0.2, height=0.09)
    return mesh


def wheel_rims():
    flat = scan_mesh("WheelRims", Scanned("rusted_wheel_rim_01", RUSTED_METAL, Pose(tip=90.0), damage=0.7))
    leaning = scan_mesh("WheelRimsSmall", Scanned("rusted_wheel_rim_02", RUSTED_METAL, damage=0.8))
    mesh = new_mesh()
    merge(mesh, rested(decimated(flat, 4000)), at(x=-0.08, z=-0.04, rx=3))
    merge(mesh, decimated(leaning, 4000), at(x=0.18, y=-0.06, z=-0.015, rx=-6, ry=-30, rz=75))
    foot_bank(mesh, (0.55, 0.4), "rims", reach=0.12, height=0.045, centre=(0.03, -0.02))
    return mesh


# ---------------------------------------------------------------- dustbins and hydrant

def _bin_parts(suffixes):
    return Scanned("metal_trash_can", RUSTED_METAL, damage=0.7, parts=tuple(
        f"metal_trash_can_rust{suffix}" for suffix in suffixes))


BIN_AXIS = (-0.495, 0.0, 0.0)  # where the set stands its rusty bin
BIN_BODY = ("", "_handle_left", "_handle_right")


def rusted_dustbin():
    bin_ = scan_in_place("DustbinRusted", _bin_parts(BIN_BODY), BIN_AXIS)
    lid = scan_mesh("DustbinRusted", _bin_parts(("_lid",)))
    mesh = new_mesh()
    merge(mesh, bin_, at(z=-0.025, ry=3, rz=12))
    merge(mesh, lid, at(x=0.4, y=-0.16, z=-0.02, ry=-24, rz=-28))
    foot_bank(mesh, (0.56, 0.54), "bin", reach=0.14, height=0.06)
    return mesh


def crushed_dustbin():
    """On its side, stamped nearly flat in the middle and buckled all over."""
    bin_ = scan_in_place("DustbinCrushed", _bin_parts(BIN_BODY), BIN_AXIS)
    subdivided(bin_, 0.07)
    bin_.bm.transform(at(rz=24) @ at(ry=90))
    rested(bin_)
    low, high = bounds(bin_)
    for vert in bin_.bm.verts:
        along = (vert.co.x - low.x) / (high.x - low.x)
        pinch = 1.0 - 0.62 * math.exp(-((along - 0.55) / 0.27) ** 2)
        vert.co.y *= 1.0 + (1.0 - pinch) * 0.45
        vert.co.z *= pinch
    dented(bin_, (-0.3, -0.25, 0.4), 0.3, (0.05, 0.14, -0.08))
    crumpled(bin_, 0.028, 0.09, 8.0)
    mesh = new_mesh()
    merge(mesh, rested(decimated(bin_, 9000), 0.03))
    lid = scan_mesh("DustbinCrushed", _bin_parts(("_lid",)))
    lid.bm.transform(at(ry=90))
    merge(mesh, rested(lid, 0.02), at(x=0.62, y=-0.2, rz=40))
    foot_bank(mesh, (0.9, 0.55), "crushed", reach=0.14, height=0.05)
    return mesh


def rusted_hydrant():
    hydrant = scan_mesh("HydrantRusted", Scanned(
        "fire_hydrant", RUSTED_METAL, damage=0.55,
        parts=lambda name: name.endswith("_aged") and "chain" not in name))
    mesh = new_mesh()
    merge(mesh, decimated(hydrant, 14000), at(z=-0.06, rx=-3, ry=5))
    foot_bank(mesh, (0.26, 0.28), "hydrant", reach=0.2, height=0.08)
    return mesh
