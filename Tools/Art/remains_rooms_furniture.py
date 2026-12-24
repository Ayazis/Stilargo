"""The furniture of the rooms package. Every model stands with its back towards +Y, its front towards -Y."""
from mathutils import Vector

from kit.aged_scan import RUSTED_METAL
from kit.props import about, at, new_mesh
from remains_rooms_parts import burst_seat, scraps, shards
from remains_rooms_recipes import (GREY_BLUE, CHALKY_CREAM, GREY_GREEN, METAL_INDOORS, UPHOLSTERY, WOOD_INDOORS,
                                   brick_paint, calmed, painted, painted_metal_indoors)
from remains_rooms_surgery import assemble, scan

X, Y, Z = 0, 1, 2
# Indoors nothing may sit in two strong tones: the wood, cloth and metal recipes are pulled together.
DRY_WOOD = calmed(WOOD_INDOORS, 0.35)
ROTTEN_CLOTH = calmed(UPHOLSTERY, 0.3)
DULL_METAL = calmed(METAL_INDOORS, 0.45)


def _on_floor(piece, x, y, rx=0.0, ry=0.0, rz=0.0):
    """A broken-off piece turned as it fell and laid on the floor at (x, y)."""
    return piece.turn(rx, ry, rz).settle(x, y)


def _legs(piece, height, where):
    """Cuts the legs below `height` whose centre passes `where(x, y)` and returns them as a piece."""
    piece.slice(Z, height)
    return piece.take(piece.where(lambda c: c.z < height and where(c.x, c.y)))


# ---------------------------------------------------------------- seats

def sofa_rotten():
    sofa = scan("SofaRotten", "Sofa_01", ROTTEN_CLOTH, 0.7)
    legs = [i for i in sofa.islands() if i.high.z < 0.2 and i.centre.x < 0.1]
    fallen = sofa.take([face for island in legs for face in island.faces])
    sofa.sag((-0.38, -0.08, 0.38), 0.42, 0.11).sag((0.42, -0.1, 0.38), 0.3, 0.05)
    sofa.turn(ry=-4.4).settle(0.0, 0.0)
    mesh = new_mesh()
    burst_seat(mesh, sofa, [(-0.38, -0.08)], "sofa rotten")
    scraps(mesh, (-0.55, -0.38), (0.25, 0.08), "sofa rotten")
    fallen.keep(fallen.islands()[0].faces)
    _on_floor(fallen, -0.5, -0.42, ry=88.0, rz=35.0)
    return assemble(sofa, fallen, mesh=mesh)


def sofa_torn():
    sofa = scan("SofaTorn", "sofa_02", ROTTEN_CLOTH, 0.85)
    for across in (-0.45, -0.15, 0.15, 0.45):
        sofa.slice(X, across)
    sofa.warp(lambda p: Vector((p.x, p.y, max(0.004, p.z - 0.27 * max(0.0, 1.0 - abs(p.x - 0.18) / 0.72)))))
    sofa.turn(rz=-2.0).settle(0.0, 0.0)
    mesh = new_mesh()
    burst_seat(mesh, sofa, [(-0.42, -0.08), (0.12, -0.04), (0.45, -0.12)], "sofa torn", spread=0.13)
    scraps(mesh, (-0.6, -0.42), (0.3, 0.1), "sofa torn", count=14)
    return assemble(sofa, mesh=mesh)


def sofa_long():
    sofa = scan("SofaLong", "sofa_03", ROTTEN_CLOTH, 0.6)
    seat = sofa.take(sofa.inside((0.28, -0.5, 0.29), (0.96, 0.32, 0.6)))
    back = sofa.take(sofa.inside((0.2, -0.22, 0.5), (0.8, 0.32, 1.04)))
    legs = [i for i in sofa.islands() if i.high.z < 0.12 and i.centre.x > 0.9]
    sofa.remove([face for island in legs for face in island.faces])
    sofa.sag((-0.35, -0.1, 0.56), 0.45, 0.07)
    sofa.turn(ry=2.4).settle(0.0, 0.0)
    seat.turn(rx=68.0, rz=-14.0).settle(0.68, -0.64)
    back.swing(list(back.bm.faces), (0.5, -0.05, 0.55), rx=52.0, ry=12.0).move(at(0.0, -0.12, -0.14))
    mesh = new_mesh()
    burst_seat(mesh, sofa, [(0.6, -0.08)], "sofa long")
    scraps(mesh, (0.95, -0.55), (0.3, 0.12), "sofa long")
    return assemble(sofa, seat, back, mesh=mesh)


def sofa_wooden():
    sofa = scan("SofaWooden", "painted_wooden_sofa", painted(GREY_GREEN), 0.75)
    post = sofa.take(sofa.inside((1.1, -0.4, 0.54), (1.25, -0.27, 0.95)))
    rail = sofa.take(sofa.inside((-1.2, 0.33, 0.9), (1.2, 0.41, 1.3)))
    stumps = _legs(sofa, 0.24, lambda x, y: x > 0.85)
    sofa.turn(ry=6.0).settle(0.0, 0.0)
    rail.swing(list(rail.bm.faces), (-1.15, 0.37, 0.95), ry=9.0).move(at(0.0, 0.03, -0.07))
    _on_floor(post, 0.7, -0.66, ry=90.0, rz=24.0)
    stumps.keep(stumps.islands()[0].faces)
    _on_floor(stumps, 1.15, -0.55, rx=85.0, rz=-40.0)
    return assemble(sofa, rail, post, stumps)


def armchair_rotten():
    chair = scan("ArmchairRotten", "ArmChair_01", ROTTEN_CLOTH, 0.75)
    legs = [i for i in chair.islands() if i.high.z < 0.35 and i.centre.y > 0.2]
    loose = chair.take([face for island in legs for face in island.faces])
    chair.sag((0.0, -0.05, 0.45), 0.3, 0.06)
    chair.turn(rx=-15.0).settle(0.0, 0.0)
    mesh = new_mesh()
    burst_seat(mesh, chair, [(0.02, -0.1)], "armchair", spread=0.08)
    scraps(mesh, (-0.2, -0.45), (0.3, 0.1), "armchair")
    loose.keep(loose.islands()[0].faces)
    _on_floor(loose, 0.52, -0.25, ry=90.0, rz=55.0)
    return assemble(chair, loose, mesh=mesh)


def chair_green_tipped():
    chair = scan("ChairGreenTipped", "GreenChair_01", ROTTEN_CLOTH, 0.6)
    leg = _legs(chair, 0.27, lambda x, y: x < -0.1 and y < -0.1)
    chair.turn(ry=96.0).turn(rz=-22.0).settle(0.0, 0.0)
    _on_floor(leg, -0.55, -0.3, rx=88.0, rz=50.0)
    mesh = new_mesh()
    scraps(mesh, (0.1, -0.35), (0.3, 0.1), "green chair", count=6)
    return assemble(chair, leg, mesh=mesh)


def rocking_chair():
    chair = scan("RockingChairOld", "Rockingchair_01", DRY_WOOD, 0.65)
    slat = chair.take(chair.inside((-0.22, 0.06, 0.38), (-0.12, 0.25, 0.95)))
    rung = chair.take(chair.inside((-0.24, -0.34, 0.25), (0.24, -0.25, 0.34)))
    chair.turn(rx=-9.0, rz=7.0).settle(0.0, 0.0)
    _on_floor(slat, -0.44, -0.18, rx=90.0, rz=28.0)
    _on_floor(rung, 0.1, -0.55, rz=-17.0)
    return assemble(chair, slat, rung)


def day_bed():
    bed = scan("DayBedOld", "vintage_day_bed", ROTTEN_CLOTH, 0.65)
    bolster = bed.take(bed.inside((0.1, -0.45, 0.4), (0.96, 0.38, 0.8)))
    leg = _legs(bed, 0.24, lambda x, y: x < -0.7)
    bed.sag((-0.1, -0.05, 0.55), 0.5, 0.09)
    bed.turn(ry=-7.0).settle(0.0, 0.0)
    _on_floor(bolster, 0.55, -0.68, rx=14.0, rz=-19.0)
    mesh = new_mesh()
    burst_seat(mesh, bed, [(0.35, -0.02)], "day bed")
    scraps(mesh, (-0.6, -0.5), (0.3, 0.1), "day bed")
    leg.keep(leg.islands()[0].faces)
    _on_floor(leg, -1.05, -0.3, rx=88.0, rz=30.0)
    return assemble(bed, bolster, leg, mesh=mesh)


# ---------------------------------------------------------------- storage

def cabinet_peeled():
    cabinet = scan("CabinetPeeled", "painted_wooden_cabinet", painted(GREY_BLUE), 0.7)
    drawer = cabinet.take(cabinet.inside((-0.55, -0.34, 0.88), (0.0, 0.14, 1.14)))
    door = cabinet.inside((-0.02, -0.35, 0.13), (0.6, -0.17, 0.9))
    cabinet.swing(door, (0.57, -0.22, 0.5), rz=108.0)
    cabinet.turn(ry=1.5).settle(0.0, 0.0)
    _on_floor(drawer, -0.34, -0.66, rx=-6.0, rz=23.0)
    return assemble(cabinet, drawer)


def cabinet_tall():
    cabinet = scan("CabinetTall", "painted_wooden_cabinet_02", painted(CHALKY_CREAM), 0.6, height=2.02)
    door = cabinet.take(cabinet.inside((-0.3, -0.45, 0.0), (0.3, -0.15, 0.72)))
    drawer = cabinet.take(cabinet.inside((-0.48, -0.42, 0.68), (0.48, 0.16, 0.92)))
    cabinet.turn(ry=-2.0).settle(0.0, 0.0)
    door.turn(rx=80.0, rz=-16.0).settle(0.3, -0.72)
    _on_floor(drawer, -0.33, -0.6, rz=-28.0)
    return assemble(cabinet, door, drawer)


def cabinet_glass_gone():
    cabinet = scan("CabinetGlassGone", "vintage_cabinet_01", painted(CHALKY_CREAM), 0.3)
    cabinet.remove(cabinet.of_slot("Glass"))
    cabinet.reduce(22000)
    fallen = cabinet.take(cabinet.inside((-0.93, -0.4, 0.12), (-0.47, -0.22, 0.86)))
    hanging = cabinet.inside((0.31, -0.17, 1.3), (0.93, -0.02, 2.02))
    cabinet.swing(hanging, (0.89, -0.07, 1.96), ry=17.0)
    opened = cabinet.inside((0.01, -0.4, 0.12), (0.47, -0.22, 0.86))
    cabinet.swing(opened, (0.45, -0.28, 0.5), rz=96.0)
    cabinet.settle(0.0, 0.0)
    fallen.turn(rx=88.0).turn(rz=18.0).settle(-0.66, -0.82)
    mesh = new_mesh()
    shards(mesh, (0.45, -0.5), (0.4, 0.14), "Glass", "cabinet", count=14, size=0.09)
    return assemble(cabinet, fallen, mesh=mesh)


# (bottom, top) of the bookshelf scan's boards.
BOARDS = ((0.35, 0.39), (0.63, 0.67), (0.92, 0.96), (1.23, 1.28), (1.62, 1.66))


def _take_board(case, level):
    low, high = BOARDS[level]
    return case.take([face for face in case.bm.faces
                      if all(low - 0.012 < v.co.z < high + 0.012 and abs(v.co.x) < 0.625 for v in face.verts)])


def bookshelf_worn():
    case = scan("BookshelfWorn", "wooden_bookshelf_worn", DRY_WOOD, 0.45)
    sloping = _take_board(case, 2)
    missing = _take_board(case, 3)
    sloping.swing(list(sloping.bm.faces), (-0.6, 0.0, 0.94), ry=24.0)
    case.turn(ry=-1.5).settle(0.0, 0.0)
    _on_floor(missing, 0.25, -0.6, rz=19.0)
    return assemble(case, sloping, missing)


SIDE_FROM = 0.57  # metres from the middle: the bookshelf scan's two upright sides lie beyond this


def _take_side(case, side):
    return case.take([face for face in case.bm.faces if all(v.co.x * side > SIDE_FROM for v in face.verts)])


def bookshelf_collapsed():
    """Come apart: the back down, one side flat, the other propped on the heap, the shelves slid every way."""
    case = scan("BookshelfCollapsed", "wooden_bookshelf_worn", DRY_WOOD, 0.85)
    boards = [_take_board(case, level) for level in range(len(BOARDS))]
    left, right = _take_side(case, -1.0), _take_side(case, 1.0)
    case.turn(rx=-90.0).turn(rz=9.0).settle(0.1, 0.15)
    left.turn(ry=90.0).turn(rz=-58.0).settle(-0.85, -0.25)
    right.turn(ry=-68.0).turn(rz=24.0).settle(0.62, -0.05, 0.02)
    places = ((-0.35, 0.55, 0.14, 8.0, 34.0), (0.2, -0.45, 0.02, 0.0, -12.0), (0.05, -0.1, 0.1, -9.0, 71.0),
              (-0.3, -0.75, 0.0, 0.0, 17.0), (0.72, -0.7, 0.03, 4.0, -49.0))
    for board, (x, y, z, tilt, turn) in zip(boards, places):
        board.turn(ry=tilt).turn(rz=turn).settle(x, y, z)
    return assemble(case, left, right, *boards)


def shelves_peeled():
    shelves = scan("ShelvesPeeled", "painted_wooden_shelves", painted(GREY_GREEN), 0.65)
    boards = shelves.islands()[1:]
    fallen = shelves.take(boards[0].faces)
    shelves.turn(ry=4.0, rz=3.0).settle(0.0, 0.0)
    _on_floor(fallen, 0.12, -0.48, rz=24.0)
    return assemble(shelves, fallen)


def _rack(name, damage):
    rack = scan(name, "worn_metal_rack", DULL_METAL, damage)
    boards = sorted((i for i in rack.islands() if 100 < len(i.faces) < 400), key=lambda i: i.centre.z)
    return rack, boards


def rack_rusted():
    rack, boards = _rack("RackRusted", 0.75)
    rack.swing(boards[-1].faces, (-0.43, 0.0, 1.39), ry=27.0)
    rack.warp(lambda p: p + Vector((0.035 * p.z, 0.0, 0.0)))
    return assemble(rack.settle(0.0, 0.0))


def rack_toppled():
    rack, boards = _rack("RackToppled", 0.9)
    fallen = rack.take(boards[1].faces)
    rack.warp(lambda p: p + Vector((0.09 * p.z, 0.0, 0.0)))
    rack.turn(ry=84.0).turn(rz=-7.0).settle(0.0, 0.0)
    _on_floor(fallen, 0.2, -0.66, rz=31.0)
    return assemble(rack, fallen)


# ---------------------------------------------------------------- tables and seats without cloth

def table_round():
    table = scan("TableRound", "round_wooden_table_01", DRY_WOOD, 0.6, height=0.79)
    feet = [i for i in table.islands() if i.high.z < 0.3 and i.centre.x > 0.0 and i.centre.y < 0.0]
    foot = table.take(feet[0].faces)
    table.topple((0.6, -0.8), 80.0).turn(rz=115.0).settle(0.0, 0.0)
    _on_floor(foot, -0.45, -0.55, rx=80.0, rz=50.0)
    return assemble(table, foot)


def table_low():
    table = scan("TableLow", "WoodenTable_01", DRY_WOOD, 0.6)
    table.slice(X, 0.55)
    table.slice(Y, 0.0)
    leg = _legs(table, 0.34, lambda x, y: x > 0.55 and y < 0.0)
    table.topple((1.0, -0.5), 9.0).settle(0.0, 0.0)
    _on_floor(leg, 0.95, -0.52, ry=90.0, rz=34.0)
    return assemble(table, leg)


def table_side():
    table = scan("TableSide", "WoodenTable_03", DRY_WOOD, 0.55)
    drawer = table.take(table.inside((0.2, -0.3, 0.55), (0.63, 0.18, 0.8)))
    door = table.inside((-0.62, -0.3, 0.06), (-0.18, -0.23, 0.8))
    table.swing(door, (-0.6, -0.25, 0.4), rz=-97.0)
    table.settle(0.0, 0.0)
    _on_floor(drawer, 0.3, -0.62, rz=-31.0)
    return assemble(table, drawer)


def table_overturned():
    table = scan("TableOverturned", "wooden_table_02", DRY_WOOD, 0.7)
    legs = [i for i in table.islands() if len(i.faces) < 30 and i.centre.x > 0.0 and i.centre.y < 0.0]
    leg = table.take(legs[0].faces)
    table.turn(rx=94.0).turn(rz=8.0).settle(0.0, 0.0)
    _on_floor(leg, 0.5, -0.66, ry=90.0, rz=-26.0)
    return assemble(table, leg)


def stool_peeled():
    return assemble(scan("StoolPeeled", "painted_wooden_stool", painted(GREY_BLUE), 0.75).turn(rz=17.0))


def stool_tipped():
    stool = scan("StoolTipped", "wooden_stool_01", DRY_WOOD, 0.6, tris=5000)
    return assemble(stool.turn(ry=101.0).turn(rz=33.0))


def bench_indoor():
    bench = scan("BenchIndoor", "painted_wooden_bench", painted(CHALKY_CREAM), 0.7)
    stump = _legs(bench, 0.3, lambda x, y: x < -0.3 and y < 0.05)
    bench.topple((-1.0, -0.25), 14.0).settle(0.0, 0.0)
    if stump.bm.faces:
        _on_floor(stump, -0.72, -0.45, rx=88.0, rz=-48.0)
    return assemble(bench, stump)


def office_desk():
    desk = scan("OfficeDeskRusted", "metal_office_desk", painted_metal_indoors(GREY_GREEN), 0.7)
    fallen = desk.take(desk.within((-0.94, -0.5, 0.2), (-0.49, 0.33, 0.395)))
    opened = desk.inside((0.49, -0.5, 0.53), (0.94, 0.33, 0.72))
    desk.move(at(0.0, -0.27, -0.02) @ about((0.7, -0.4, 0.62), rx=7.0), opened)
    desk.settle(0.0, 0.0)
    _on_floor(fallen, -0.5, -0.82, ry=-4.0, rz=26.0)
    return assemble(desk, fallen)


def school_desk_set():
    desk = scan("SchoolDeskSet", "SchoolDesk_01", DRY_WOOD, 0.55)
    chair = scan("SchoolDeskSetChair", "SchoolChair_01", DRY_WOOD, 0.55)
    desk.turn(rz=-3.0).settle(0.0, 0.2)
    chair.turn(rz=157.0).settle(0.13, -0.48)
    return assemble(desk, chair)


def school_chair_tipped():
    chair = scan("SchoolChairTipped", "SchoolChair_01", DRY_WOOD, 0.7)
    return assemble(chair.turn(rx=-101.0).turn(rz=38.0))


def tool_chest():
    return assemble(scan("ToolChestRusted", "metal_tool_chest", brick_paint, 0.6, tris=16000).turn(rz=-6.0))


# ---------------------------------------------------------------- sickroom and shop

def wheelchair():
    chair = scan("WheelchairRusted", "wheelchair_01", RUSTED_METAL, 0.45, tris=22000)
    wheel = [i for i in chair.islands() if i.centre.x > 0.33 and i.high.z < 0.75 and i.low.y > -0.25]
    loose = chair.take([face for island in wheel for face in island.faces])
    chair.turn(ry=11.0).settle(0.0, 0.0)
    if loose.bm.faces:
        loose.turn(ry=93.0).turn(rz=15.0).settle(0.82, -0.1)
    return assemble(chair, loose)


def crutches():
    first = scan("CrutchesLeft", "vintage_crutches_01", DRY_WOOD, 0.5, {"vintage_crutches_01_crutch01"}, tris=4000)
    second = scan("CrutchesLeft", "vintage_crutches_01", DRY_WOOD, 0.5, {"vintage_crutches_01_crutch02"},
                  tris=4000)
    first.turn(rx=90.0).turn(rz=64.0).settle(0.0, 0.0)
    second.turn(rx=90.0).turn(rz=103.0).settle(0.12, -0.06, 0.03)
    return assemble(first, second)


def cash_register():
    register = scan("CashRegisterOld", "CashRegister_01", DULL_METAL, 0.55)
    register.remove(register.of_slot("Glass"))
    register.reduce(9000)
    return assemble(register.turn(rz=-8.0))
