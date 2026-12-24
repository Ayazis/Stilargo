"""The smaller things of the rooms package: clocks, lamps, kitchen ware, books, luggage."""
import random

from mathutils import Vector

from kit.aged_scan import CERAMIC, RUSTED_METAL
from kit.props import at, new_mesh
from remains_rooms_canvases import hang_canvas, paint_canvases
from remains_rooms_parts import bottle, curled_cable, lying, shards, standing
from remains_rooms_recipes import (ENAMEL, GILT, METAL_INDOORS, PAPER, PLASTIC_INDOORS, TARNISHED, UPHOLSTERY,
                                   WOOD_INDOORS, calmed, painted_out, toned)
from remains_rooms_surgery import assemble, bounds_of, scan



# ---------------------------------------------------------------- clocks and apparatus

def _glassless(piece):
    return piece.remove(piece.of_slot("Glass"))

def clock_grandfather():
    clock = scan("ClockGrandfather", "vintage_grandfather_clock_01", calmed(WOOD_INDOORS), 0.45)
    return assemble(_glassless(clock).turn(ry=3.0))


def clock_mantel():
    clock = scan("ClockMantel", "mantel_clock_01", GILT, 0.55, tris=6000)
    return assemble(_glassless(clock).turn(rz=-9.0))


def clock_alarm():
    clock = scan("ClockAlarm", "alarm_clock_01", calmed(METAL_INDOORS), 0.55, tris=5000)
    return assemble(_glassless(clock).turn(rz=24.0))


def clock_wall_fallen():
    clock = scan("ClockWallFallen", "wall_clock", GILT, 0.7)
    _glassless(clock).turn(rx=-82.0).turn(rz=24.0)
    mesh = new_mesh()
    shards(mesh, (0.12, -0.19), (0.12, 0.05), "Glass", "wall clock", count=7, size=0.05)
    return assemble(clock.settle(0.0, 0.0), mesh=mesh)


def telephone_wall():
    telephone = scan("TelephoneWall", "vintage_telephone_wall_clock", painted_out(GILT), 0.55, tris=7500)
    return assemble(_glassless(telephone))


def radio_old():
    radio = scan("RadioOld", "boombox", painted_out(PLASTIC_INDOORS), 0.6, height=0.36, tris=7500)
    return assemble(radio.turn(rz=7.0))


def microwave_old():
    oven = scan("MicrowaveOld", "vintage_microwave", painted_out(calmed(ENAMEL)), 0.35, height=0.33)
    return assemble(oven.turn(rz=5.0))


def kettle_old():
    kettle = scan("KettleOld", "vintage_electric_kettle", calmed(METAL_INDOORS), 0.6, tris=6000)
    return assemble(kettle.turn(ry=7.0, rz=-37.0))


# ---------------------------------------------------------------- lamps, mirror, pictures

def lamp_hanging_fallen():
    lamp = scan("LampHangingFallen", "hanging_industrial_lamp", calmed(METAL_INDOORS), 0.6)
    lamp.remove(lamp.of_slot("Glass"))
    lamp.remove([face for island in lamp.islands() if island.low.z > 0.63 and island.size.x < 0.1
                 for face in island.faces])
    lamp.turn(rx=108.0).turn(rz=58.0).settle(0.0, 0.0)
    _, high = lamp.bounds()
    mesh = new_mesh()
    curled_cable(mesh, (high.x * 0.6, high.y * 0.6, 0.2), (0.34, -0.22), "hanging lamp")
    shards(mesh, (-0.3, -0.25), (0.14, 0.1), "Glass", "hanging lamp", count=9, size=0.05)
    return assemble(lamp, mesh=mesh)


def lamp_desk():
    lamp = scan("LampDesk", "desk_lamp_arm_01", calmed(METAL_INDOORS), 0.55,
                lambda part: not part.startswith("cur_"), height=0.62, tris=7500)
    return assemble(lamp.turn(ry=88.0).turn(rz=17.0))


def mirror_broken():
    mirror = scan("MirrorBroken", "ornate_mirror_01", GILT, 0.55)
    low, high = mirror.bounds()
    middle = (low.z + high.z) / 2 - 0.03
    mirror.remove([face for face in mirror.bm.faces
                   if (face.calc_center_median().x / 0.17) ** 2
                   + ((face.calc_center_median().z - middle) / 0.27) ** 2 < 1.0])
    mirror.turn(rx=-11.0).settle(0.0, 0.04)
    mesh = new_mesh()
    shards(mesh, (0.0, -0.12), (0.22, 0.07), "Glass", "mirror", count=12, size=0.08)
    return assemble(mirror, mesh=mesh)


def _picture(name, scan_id, tris, subject):
    frame = scan("PictureFramesFallen" + name, scan_id, GILT, 0.65, tris=tris)
    frame.remove(frame.of_slot("Glass"))
    hang_canvas(frame, frame.of_slot("Canvas", "Artwork"), subject)
    return frame


def picture_frames_fallen():
    paint_canvases()
    flat = _picture("", "fancy_picture_frame_01", 2000, 0)
    leaning = _picture("Hung", "hanging_picture_frame_02", 3000, 1)
    ornate = _picture("Ornate", "fancy_picture_frame_02", 4500, 2)
    ornate.remove([face for island in ornate.islands() if len(island.faces) < 20 for face in island.faces])
    flat.turn(rx=-90.0).turn(rz=22.0).settle(-0.28, -0.16)
    leaning.turn(rx=-16.0).turn(rz=-4.0).settle(0.14, 0.22)
    ornate.turn(rx=-83.0).turn(rz=-31.0).settle(0.36, -0.14, 0.012)
    mesh = new_mesh()
    shards(mesh, (0.05, -0.32), (0.25, 0.07), "Glass", "frames", count=8, size=0.06)
    return assemble(flat, leaning, ornate, mesh=mesh)


# ---------------------------------------------------------------- kitchen

def pots_enamel():
    pot = scan("PotsEnamel", "pot_enamel_01", ENAMEL, 0.6, tris=4000)
    brass = scan("PotsEnamelBrass", "brass_pot_01", TARNISHED, 0.6, tris=4000)
    pan = scan("PotsEnamelPan", "brass_pan_01", TARNISHED, 0.75, tris=3000)
    pot.turn(rz=30.0).settle(-0.17, 0.05)
    brass.turn(ry=97.0).turn(rz=-24.0).settle(0.17, 0.0)
    pan.turn(rz=68.0).settle(0.0, -0.22)
    return assemble(pot, brass, pan)


def jugs_old():
    jug = scan("JugsOld", "jug_01", CERAMIC, 0.7, tris=4000)
    can = scan("JugsOldMetal", "metal_jug", calmed(METAL_INDOORS), 0.55, tris=4000)
    jug.settle(-0.13, 0.05)
    can.turn(ry=92.0).turn(rz=-38.0).settle(0.14, -0.06)
    return assemble(jug, can)


def vase_cracked():
    vase = scan("VaseCracked", "ceramic_vase_02", CERAMIC, 0.85)
    _, high = vase.bounds()
    broken = vase.where(lambda c: c.z - (high.z * 0.62 + 0.6 * abs(c.x - 0.02)) > 0.0 and c.y < 0.03)
    piece = vase.take(broken)
    piece.turn(rx=92.0).turn(rz=34.0).settle(0.12, -0.19)
    return assemble(vase, piece)


TEA_SET = {  # corners round each piece of the set, footprint centred
    "cup": ((0.07, -0.17, -0.01), (0.2, 0.0, 0.08)),
    "other_cup": ((0.31, -0.17, -0.01), (0.46, 0.0, 0.08)),
    "plate": ((-0.23, 0.03, -0.01), (0.0, 0.27, 0.03)),
    "other_plate": ((-0.48, 0.03, -0.01), (-0.25, 0.27, 0.03)),
    "saucer": ((0.29, 0.05, -0.01), (0.48, 0.24, 0.03)),
    "other_saucer": ((0.04, 0.05, -0.01), (0.23, 0.24, 0.03)),
    "sugar": ((-0.18, -0.19, -0.01), (-0.05, -0.01, 0.12)),
    "teapot": ((-0.47, -0.27, -0.01), (-0.26, 0.06, 0.18)),
}


def _crockery(name, damage, tris):
    whole = scan(name, "tea_set_01", toned(CERAMIC, 0.68), damage, tris=tris)
    return {kind: whole.take(whole.inside(*corners)).settle(0.0, 0.0) for kind, corners in TEA_SET.items()}


def crockery_dusty():
    set_ = _crockery("CrockeryDusty", 0.45, 8000)
    set_["plate"].settle(-0.13, 0.06)
    set_["other_plate"].settle(-0.125, 0.065, 0.016)
    set_["teapot"].turn(rz=-20.0).settle(0.11, 0.08)
    set_["sugar"].settle(0.0, -0.09)
    set_["saucer"].settle(-0.17, -0.13)
    set_["cup"].turn(rz=40.0).settle(-0.17, -0.13, 0.008)
    set_["other_saucer"].settle(0.17, -0.09)
    set_["other_cup"].turn(ry=98.0).turn(rz=-50.0).settle(0.14, -0.16, 0.01)
    return assemble(*set_.values())


def _halves(piece, offset, turn):
    """A plate broken in two."""
    low, high = piece.bounds()
    middle = (low.x + high.x) / 2
    piece.slice(0, middle + 0.012)
    other = piece.take(piece.where(lambda c: c.x > middle + 0.012))
    other.turn(rz=turn).move(at(*offset))
    return piece, other


def crockery_broken():
    set_ = _crockery("CrockeryBroken", 0.85, 8000)
    set_["plate"].settle(-0.14, 0.03)
    set_["other_plate"].settle(0.12, -0.1)
    halves = [*_halves(set_["plate"], (0.04, -0.035, 0.0), 24.0), *_halves(set_["other_plate"], (0.05, 0.02,
                       0.0), -37.0)]
    set_["teapot"].turn(rx=83.0).turn(rz=52.0).settle(0.12, 0.11)
    set_["cup"].turn(ry=104.0).turn(rz=70.0).settle(-0.04, -0.17)
    set_["saucer"].turn(rx=13.0).settle(-0.2, -0.14)
    mesh = new_mesh()
    shards(mesh, (0.0, -0.04), (0.24, 0.17), "CanvasA", "crockery", count=16, size=0.045)
    return assemble(*halves, set_["teapot"], set_["cup"], set_["saucer"], mesh=mesh)


def bottles_standing():
    mesh = new_mesh()
    for shape, glass, x, y, turn in (("wine", 0, -0.09, 0.04, 10), ("wine", 1, 0.0, 0.07, 130),
                                     ("beer", 1, 0.085, 0.02, 40), ("flask", 2, -0.03, -0.055, 200),
                                     ("beer", 3, 0.055, -0.07, 300)):
        bottle(mesh, shape, glass, standing(x, y, turn))
    bottle(mesh, "beer", 1, lying(0.19, -0.04, 65.0, 0.032))
    return assemble(mesh=mesh)


def bottles_fallen():
    mesh = new_mesh()
    for shape, glass, x, y, turn, radius in (("wine", 0, -0.14, 0.05, 14, 0.038), ("wine", 3, 0.02, 0.15, 164, 0.038),
                                             ("beer", 1, 0.09, -0.06, -48, 0.032), ("flask", 2, -0.05, -0.13,
                                              82, 0.052),
                                             ("beer", 1, 0.23, 0.1, 108, 0.032)):
        bottle(mesh, shape, glass, lying(x, y, turn, radius))
    bottle(mesh, "wine", 1, standing(-0.24, 0.14))
    shards(mesh, (0.22, -0.13), (0.07, 0.06), "Glass", "bottles", count=9, size=0.04)
    return assemble(mesh=mesh)


# ---------------------------------------------------------------- household goods

def baskets_old():
    first = scan("BasketsOld", "wicker_basket_01", calmed(WOOD_INDOORS), 0.55, tris=6000)
    second = scan("BasketsOldDeep", "wicker_basket_02", calmed(WOOD_INDOORS), 0.7, tris=6000)
    first.turn(rz=20.0).settle(-0.2, -0.03)
    second.turn(rx=96.0).turn(rz=-38.0).settle(0.2, 0.04)
    return assemble(first, second)


def _books(whole):
    """The set taken apart into single books, left to right: cover and pages stay together."""
    spans = []
    for island in sorted(whole.islands(), key=lambda i: i.centre.x):
        if spans and island.centre.x - spans[-1][0] < 0.012:
            spans[-1][1].extend(island.faces)
        else:
            spans.append((island.centre.x, list(island.faces)))
    edges = [(bounds_of([v for f in faces for v in f.verts])) for _, faces in spans]
    return [whole.take(whole.inside(low - Vector((0.001,) * 3), high + Vector((0.001,) * 3))) for low, high in edges]


def books_heap():
    whole = scan("BooksHeap", "book_encyclopedia_set_01", painted_out(PAPER), 0.6, tris=9000)
    books = [book for book in _books(whole) if book.bm.faces]
    rng = random.Random("books")
    placed_books = []
    spots = ((-0.14, 0.05), (0.03, 0.08), (0.17, 0.02), (-0.03, -0.09), (0.13, -0.11), (-0.18, -0.08))
    for index, book in enumerate(books[:14]):
        x, y = spots[index % len(spots)]
        layer = index // len(spots)
        book.turn(ry=90.0 + rng.uniform(-9, 9)).turn(rz=rng.uniform(0, 180))
        book.settle(x * (1.0 - 0.3 * layer) + rng.uniform(-0.03, 0.03), y + rng.uniform(-0.03, 0.03), layer * 0.031)
        placed_books.append(book)
    for index, book in enumerate(books[14:17]):
        book.turn(ry=18.0 + 6.0 * index).settle(-0.27 - 0.035 * index, 0.11)
        placed_books.append(book)
    return assemble(*placed_books)


def suitcase_open():
    case = scan("SuitcaseOpen", "vintage_suitcase", calmed(UPHOLSTERY), 0.55,
                lambda name: name.startswith("vintage_suitcase_01"), tris=7500)
    low, high = case.bounds()
    hinge_y = (low.y + high.y) / 2
    lid = case.inside((low.x - 0.01, low.y - 0.01, -0.01), (high.x + 0.01, hinge_y + 0.012, high.z + 0.01))
    case.swing(lid, (0.0, hinge_y, low.z), rx=112.0)
    case.turn(rx=-90.0).turn(rz=171.0).settle(0.0, 0.0)
    return assemble(case)


def broom_dustpan():
    broom = scan("BroomDustpan", "wooden_broom", calmed(WOOD_INDOORS), 0.6, tris=6000)
    pan = scan("BroomDustpanPan", "dustpan", RUSTED_METAL, 0.5, tris=2500)
    broom.turn(rx=-14.0).settle(-0.1, 0.1)
    pan.turn(rz=-34.0).settle(0.25, -0.12)
    return assemble(broom, pan)
