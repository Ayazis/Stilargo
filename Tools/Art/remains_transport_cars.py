"""More cars on the lines of the wrecked saloon: a pickup, an estate, a stripped shell and an ambulance."""
import math
import random

from mathutils import Vector, noise

import remains_transport_ground as dressing
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit.props import at, new_mesh, paint_face, tube
from kit.swept_tube import bent_tube
from remains_street_moves import decimated, merge, triangles
from remains_transport_panels import fold_slots, paint_slot
from remains_transport_running import RUST, strip, wheel
from remains_vehicles_shapes import SALOON, CarShape, Curve
from remains_vehicles_skin import END_CENTRES, Loft, Skin, emit, rust_holes

SOIL = "Soil"
CAR_TYRE_WIDTH = 0.17


def _half(front, rear, half):
    return Curve(((front, half - 0.055), (front + 0.25, half - 0.015), (front + 0.9, half), (rear - 0.9, half),
                  (rear - 0.25, half - 0.018), (rear, half - 0.055)))


PICKUP = CarShape(
    sill=Curve(((-2.3, 0.45), (-1.9, 0.38), (-1.0, 0.32), (1.0, 0.36), (2.3, 0.52))),
    belt=Curve(((-2.3, 0.86), (-2.15, 0.96), (-0.9, 1.05), (2.3, 1.08))),
    deck=Curve(((-2.3, 0.87), (-2.18, 0.99), (-0.95, 1.10, True), (0.68, 1.11, True), (2.3, 1.10))),
    top=Curve(((-2.3, 0.87), (-2.18, 0.99), (-0.95, 1.10, True), (-0.5, 1.58), (-0.2, 1.68), (0.38, 1.67),
               (0.55, 1.58, True), (0.68, 1.11, True), (2.3, 1.10))),
    half_width=_half(-2.3, 2.3, 0.85),
    wheel_ys=(-1.45, 1.45), wheel_radius=0.34, arch_radius=0.43, track=0.73,
    roof_half_width=0.68, glass_height=0.56,
    side_windows=((-0.66, 0.34),),
    screens=((-0.88, -0.46), (0.57, 0.66)),
    doors={"front_left": (-1, -0.88, 0.45), "front_right": (1, -0.88, 0.45)},
    bonnet=(-2.18, -0.98), boot=(0.8, 2.2))

ESTATE = CarShape(
    sill=SALOON.sill, belt=SALOON.belt,
    deck=Curve(((-2.1, 0.69), (-2.0, 0.775), (-1.3, 0.855), (-0.74, 0.92, True), (1.99, 0.95, True), (2.1, 0.85))),
    top=Curve(((-2.1, 0.69), (-2.0, 0.775), (-1.3, 0.855), (-0.74, 0.92, True), (-0.17, 1.33), (0.15, 1.39),
               (1.0, 1.40), (1.74, 1.37, True), (1.99, 0.95, True), (2.1, 0.85))),
    half_width=SALOON.half_width,
    wheel_ys=(-1.30, 1.27), wheel_radius=0.29, arch_radius=0.365, track=0.69,
    roof_half_width=0.64, glass_height=0.43,
    side_windows=((-0.60, 0.16), (0.30, 0.98), (1.14, 1.68)),
    screens=((-0.66, -0.22), (1.78, 1.95)),
    doors=SALOON.doors,
    bonnet=(-2.0, -0.78), boot=(1.75, 2.02))

AMBULANCE = CarShape(
    sill=Curve(((-2.35, 0.45), (-1.95, 0.36), (-0.9, 0.33), (1.65, 0.36), (2.35, 0.45))),
    belt=Curve(((-2.35, 0.98), (-2.2, 1.10), (-1.83, 1.17), (2.35, 1.19))),
    deck=Curve(((-2.35, 1.00), (-2.23, 1.13), (-1.85, 1.22, True), (2.35, 1.24))),
    top=Curve(((-2.35, 1.00), (-2.23, 1.13), (-1.85, 1.22, True), (-1.43, 1.84), (-1.18, 1.97), (-0.86, 2.02, True),
               (-0.62, 2.26), (-0.3, 2.32), (2.17, 2.32), (2.29, 2.28, True), (2.35, 2.16))),
    half_width=Curve(((-2.35, 0.82), (-2.1, 0.885), (-1.5, 0.90), (2.15, 0.90), (2.35, 0.87))),
    wheel_ys=(-1.6, 1.45), wheel_radius=0.34, arch_radius=0.42, track=0.77,
    roof_half_width=0.80, glass_height=0.95,
    side_windows=((-1.65, -0.86),),
    screens=((-1.78, -1.47),),
    doors={"cab_left": (-1, -1.73, -0.78), "cab_right": (1, -1.73, -0.78)},
    bonnet=(-2.23, -1.89), boot=None,
    atlas_metres=7.0, atlas_middle=2.8, atlas_end_row=5.3)
AMBULANCE_WINDOWS = ((-0.35, 0.45), (0.75, 1.55))


def _body(mesh, shape, fate, ends, cut=lambda point: False):
    """As remains_vehicles_wreck.body, with further openings cut by `cut(point)`."""
    loft = Loft(shape)
    rusted = rust_holes(loft, fate.rust, fate.seed)
    skins = loft.panels(lambda point, cell: cut(point) or rusted(point, cell))
    skins["nose"] = loft.end(False, ends[0])
    skins["tail"] = loft.end(True, ends[1])
    warp = wreck.aged(shape, fate)
    backing = new_mesh()
    for name, skin in skins.items():
        if name in fate.gone:
            continue
        skin = skin.warped(warp)
        if name in fate.bends:
            skin = skin.warped(fate.bends[name])
        if name in fate.hinged:
            skin = skin.moved(fate.hinged[name])
        emit(mesh, skin, fate.paint_slot, backing=backing)
    merge(mesh, decimated(backing, int(triangles(backing) * 0.4)))


def _hatch(mesh, shape, slot, matrix, size, window=None, shift=0.0):
    """A loose door or gate, painted from the sheet region the missing tail panel would have used."""
    width, height = size
    columns, rows = max(4, round(width / 0.09)), max(3, round(height / 0.09))
    skin = Skin()
    for i in range(columns):
        for j in range(rows):
            x, z = ((i + 0.5) / columns - 0.5) * width, (j + 0.5) / rows * height
            if window and window(x, z):
                continue
            keys = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
            local = [(a / columns * width - width / 2, b / rows * height) for a, b in keys]
            uvs = [((END_CENTRES[1] + shift + x) / shape.atlas_metres,
                    (shape.atlas_end_row + z) / shape.atlas_metres) for x, z in local]
            skin.face(keys, [matrix @ Vector((x, 0.012 * math.sin(math.pi * z / height), z)) for x, z in local], uvs)
    emit(mesh, skin, slot)


def _wheels(mesh, shape, states):
    """`states` front left, front right, rear left, rear right: the share of tyre torn away, 1 for a bare rim,
    None for no wheel."""
    places = [(side, y) for y in shape.wheel_ys for side in (-1, 1)]
    for k, ((side, y), torn) in enumerate(zip(places, states)):
        if torn is None:
            tube(mesh, [(side * (shape.track - 0.1), y, shape.wheel_radius),
                        (side * (shape.track + 0.02), y, shape.wheel_radius)], 0.09, RUST, sides=10)
            continue
        height = shape.wheel_radius if torn < 1.0 else shape.wheel_radius * 0.66
        wheel(mesh, (side * shape.track, y, height), shape.wheel_radius + 0.01, CAR_TYRE_WIDTH, side, k * 7.0 + y, torn)


def _settled(mesh, matrix):
    result = new_mesh()
    merge(result, mesh, matrix)
    return result


def _dress(mesh, shape, seed, grass=55, weeds=6, banks=()):
    half_length = (shape.rear - shape.front) / 2
    dressing.surround(mesh, shape.half_width(0.0) + 0.08, half_length - 0.12, seed, grass, weeds, banks=banks)


def _soil_load(mesh, y_from, y_to, half_width, height, seed):
    """Earth that blew and rotted into a load bed, lumpy, higher in the middle."""
    columns, rows = 14, 18

    def point(i, j):
        u, v = i / columns, j / rows
        heap = math.sin(math.pi * u) * math.sin(math.pi * v)
        rough = noise.noise(Vector((u * 5 + seed, v * 7, 0.0)))
        return Vector((-half_width + 2 * half_width * u, y_from + (y_to - y_from) * v,
                       height + heap * (0.12 + rough * 0.12)))
    grid = [[mesh.bm.verts.new(point(i, j)) for j in range(rows + 1)] for i in range(columns + 1)]
    for i in range(columns):
        for j in range(rows):
            face = (grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])
            paint_face(mesh, face, SOIL, [(v.co.x, v.co.y) for v in face])
    rng = random.Random(f"load {seed}")
    roots = [point(rng.randint(2, columns - 2), rng.randint(2, rows - 2)) for _ in range(26)]
    ground.tufts_at(mesh, roots, f"load {seed}", blades=(9, 15), height=(0.2, 0.55))
    grown = new_mesh()
    ground.weeds(grown, [(-0.3, y_from + 0.35, 2.4), (0.25, (y_from + y_to) / 2, 3.0), (-0.15, y_to - 0.3, 2.0)],
                 f"load {seed}")
    merge(mesh, grown, at(z=height + 0.08))


def _cab_interior(mesh, shape, floor, rear, seed):
    half = shape.half_width(0.0) - 0.08
    cowl = min(front for _, front, _ in shape.doors.values())
    parts.floor_pan(mesh, cowl, rear, half, floor, seed=seed + 1.0)
    parts.bulkhead(mesh, cowl - 0.04, half, floor - 0.06, shape.deck(cowl) - 0.07, seed=seed + 2.0)
    parts.bulkhead(mesh, rear, half, floor, shape.deck(rear) - 0.06, seed=seed + 3.0)
    parts.dashboard(mesh, cowl + 0.02, half, shape.deck(cowl) - 0.05)
    parts.steering_wheel(mesh, (-0.38, cowl + 0.34, shape.belt(cowl)), column_to=(-0.38, cowl + 0.05, floor + 0.4))
    for x in (-0.38, 0.38):
        parts.seat(mesh, x, cowl + 0.85, floor, seed=seed + int(x > 0), recline=10.0, scraps=2)


def _wells(mesh, shape):
    for side in (-1, 1):
        for y in shape.wheel_ys:
            parts.wheel_well(mesh, y, side, shape.half_width(y), shape.arch_radius - 0.005, shape.wheel_radius)


def pickup():
    """The bed a planter now: full of earth and grass."""
    shape = PICKUP
    fate = wreck.Fate(
        paint_slot("PickupWreck"), seed=27.0, rust=1.05, sag=0.06,
        dents=(((-0.75, -1.9, 0.9), 0.45, (0.08, 0.08, -0.04)), ((0.85, 1.9, 0.85), 0.5, (-0.09, 0.0, 0.0))),
        gone=("boot",), hinged={"front_right": wreck.door_hinge(shape, "front_right", 30.0, droop=3.0),
                                "bonnet": wreck.hinge((0.0, -0.98, 1.1), rx=-3.0, ry=1.0)})
    car = new_mesh()
    _body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    _cab_interior(car, shape, 0.45, 0.62, 3)
    bed = 0.8
    parts.floor_pan(car, 0.72, 2.24, 0.72, bed - 0.04, seed=51.0, holes=0.05)
    for y in (0.72, 2.24):
        parts.bulkhead(car, y, 0.74, bed - 0.05, 1.06, seed=52.0 + y, holes=0.08)
    for side in (-1, 1):
        rail = [(side * 0.75, 0.72, 1.1), (side * 0.75, 1.5, 1.09), (side * 0.75, 2.26, 1.09)]
        bent_tube(car, rail, 0.03, RUST, sides=6)
        strip(car, [(side * 0.73, 0.74, 0.9), (side * 0.73, 2.22, 0.9)], 0.02, 0.26)
    _soil_load(car, 0.76, 2.2, 0.72, 0.93, 5)
    _wells(car, shape)
    parts.engine_bay(car, shape)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.55)
    for side in (-1, 1):
        parts.mirror(car, side * 0.84, -0.8, 1.16, side)
    _wheels(car, shape, (0.35, 1.0, 0.4, 0.3))
    result = _settled(car, at(z=-0.12, rx=0.3, ry=-1.1))
    ground.moss(result, ((0.0, 0.0, 0.25), (-0.3, -1.6, 0.12)), "pickup")
    _dress(result, shape, "pickup")
    return fold_slots(result)


def estate():
    """Tailgate left up, a rack still on the roof."""
    shape = ESTATE
    fate = wreck.Fate(
        paint_slot("EstateWreck"), seed=33.0, rust=1.1, sag=0.05,
        dents=(((0.8, -0.2, 0.7), 0.5, (-0.08, 0.0, 0.0)), ((-0.5, -1.8, 0.75), 0.4, (0.05, 0.08, -0.05))),
        gone=("boot", "tail"), hinged={"rear_left": wreck.door_hinge(shape, "rear_left", 26.0),
                                       "bonnet": wreck.hinge((0.0, -0.78, 0.9), rx=-4.0)})
    car = new_mesh()
    _body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    wreck.cabin(car, shape, seed=6)
    gate = at(0.0, 1.76, 1.36, rx=103.0)
    _hatch(car, shape, fate.paint_slot, gate, (1.22, 0.74), lambda x, z: abs(x) < 0.5 and 0.1 < z < 0.44)
    for side in (-1, 1):
        tube(car, [(side * 0.6, 1.8, 1.0), tuple(gate @ Vector((side * 0.57, 0.0, 0.5)))], 0.012, RUST, sides=5)
    for x in (-0.52, 0.52):
        bent_tube(car, [(x, -0.05, 1.37), (x, -0.02, 1.47), (x, 1.55, 1.47), (x, 1.58, 1.37)], 0.018, RUST,
                  bend_radius=0.04, sides=6)
    for y in (0.0, 0.5, 1.0, 1.5):
        tube(car, [(-0.56, y, 1.47), (0.56, y, 1.47)], 0.014, RUST, sides=5)
    parts.engine_bay(car, shape)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.47, front_drop=9.0)
    _wheels(car, shape, (0.4, 0.35, 1.0, 0.45))
    result = _settled(car, at(z=-0.11, rx=-0.4, ry=1.4))
    ground.moss(result, ((0.1, 0.9, 0.2), (-0.3, -1.4, 0.12)), "estate")
    _dress(result, shape, "estate")
    return fold_slots(result)


def shell_stripped():
    """No doors, bonnet, boot lid or wheels; down to its sills in the soil."""
    shape = SALOON
    fate = wreck.Fate(
        paint_slot("CarShellStripped"), seed=39.0, rust=1.3, sag=0.13,
        dents=(((0.3, 0.3, 1.36), 0.8, (0.03, 0.0, -0.14)), ((-0.8, 1.5, 0.8), 0.5, (0.1, 0.0, -0.04))),
        gone=(*SALOON.doors, "bonnet", "boot"))
    car = new_mesh()
    _body(car, shape, fate, wreck.car_ends(shape))
    wreck.cabin(car, shape, scraps=0, seed=9)
    parts.engine_bay(car, shape, engine=False)
    result = _settled(car, at(z=-0.21, rx=0.5, ry=2.4))
    ground.moss(result, ((0.0, 0.3, 0.3), (0.4, -0.9, 0.2)), "shell")
    _dress(result, shape, "shell", grass=65, weeds=8)
    dressing.inside(result, ((0.3, -1.4), (-0.3, 0.2), (0.2, 1.6)), 0.0, "shell", height=(0.45, 0.8),
                    scale=(2.4, 3.2))
    return fold_slots(result)


def ambulance():
    """A van ambulance: side windows, raised roof, both rear doors open on the stretcher rails."""
    shape = AMBULANCE
    fate = wreck.Fate(
        paint_slot("AmbulanceWreck"), seed=45.0, rust=0.85, sag=0.07,
        dents=(((-0.9, 0.3, 1.6), 0.8, (0.08, 0.0, 0.0)), ((0.55, -2.3, 0.9), 0.45, (-0.04, 0.1, 0.0))),
        gone=("tail",), hinged={"cab_left": wreck.door_hinge(shape, "cab_left", 20.0),
                                "bonnet": wreck.hinge((0.0, -1.89, 1.2), rx=-5.0)})

    def windows(p):
        return abs(p.x) > 0.6 and 1.42 < p.z < 1.95 and any(a < p.y < b for a, b in AMBULANCE_WINDOWS)
    car = new_mesh()
    _body(car, shape, fate, wreck.car_ends(shape), windows)
    wreck.front_face(car, shape, fate)
    _cab_interior(car, shape, 0.55, -0.72, 12)
    _ward(car, shape)
    _wells(car, shape)
    for side, swing in ((-1, 112.0), (1, 74.0)):
        hinge = at(side * 0.87, 2.34, 0.55, rz=side * swing) @ at(x=-side * 0.42)
        _hatch(car, shape, fate.paint_slot, hinge, (0.84, 1.62),
               lambda x, z: abs(x) < 0.26 and 0.95 < z < 1.38, shift=side * 0.43)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.52)
    for side in (-1, 1):
        parts.mirror(car, side * 0.9, -1.72, 1.27, side)
    _wheels(car, shape, (0.35, 0.4, 1.0, 0.4))
    result = _settled(car, at(z=-0.12, rx=-0.3, ry=-1.2))
    ground.moss(result, ((0.1, 0.5, 0.3), (-0.3, 1.8, 0.2)), "ambulance")
    _dress(result, shape, "ambulance")
    return fold_slots(result)


def _ward(mesh, shape):
    """The load floor with the stretcher rails, a stretcher half run out and the ribs of the walls."""
    floor = 0.56
    parts.floor_pan(mesh, -0.68, shape.rear - 0.06, 0.8, floor - 0.012, seed=61.0, holes=0.1)
    for x in (-0.55, -0.1):
        strip(mesh, [(x, -0.55, floor + 0.03), (x, 2.35, floor + 0.03)], 0.045, 0.04)
    for x in (-0.54, -0.11):
        bent_tube(mesh, [(x, 0.6, floor + 0.16), (x, 2.4, floor + 0.14), (x, 2.95, 0.36)], 0.018, RUST, sides=6)
    for y in (0.7, 1.3, 1.9, 2.45):
        z = floor + 0.15 if y < 2.4 else floor + 0.1
        tube(mesh, [(-0.54, y, z), (-0.11, y, z)], 0.012, RUST, sides=5)
    for y in (-0.62, 0.6, 1.65):
        half = shape.half_width(y) - 0.075
        bent_tube(mesh, [(-half, y, floor), (-half, y, 1.9), (0.0, y, 2.2), (half, y, 1.9), (half, y, floor)], 0.02,
                  RUST, bend_radius=0.2, sides=4)
    for z in (0.95, 1.3):
        for side in (-1, 1):
            slat = [(side * 0.83, -0.66, z), (side * 0.83, 2.25, z)]
            strip(mesh, slat, 0.02, 0.06)
    parts.seat(mesh, 0.45, -0.4, floor + 0.12, width=0.45, recline=4.0, seed=19, scraps=1)
