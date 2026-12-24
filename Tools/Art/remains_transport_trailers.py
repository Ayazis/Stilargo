"""A caravan slumped over its rotted frame, a flatbed trailer and a tipped car trailer."""
import math

import numpy as np
from mathutils import Vector, noise

import remains_transport_ground as dressing
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
from kit.aged_scan import moss_on_top, run_off, settle, show_sheet
from kit.props import at, box, new_mesh, tube
from kit.scan_sheets import Sheet, smooth_step
from kit.swept_tube import bent_tube
from remains_street_moves import merge, rested
from remains_transport_panels import Shell, flat, fold_slots, paint_slot, rusting, weathered
from remains_transport_running import RUST, axle, leaf_spring, strip, wheel

FRONT, REAR, BASE, TOP, HALF = -1.45, 2.15, 0.56, 2.42, 1.0
FRONT_ROUND, REAR_ROUND = 0.62, 0.42
TIMBER = "GardenSoil"  # what is left of the wooden frame is as dark and soft as earth
SHEET_TEXELS = 2048
CARAVAN_WINDOWS = ((-1.0, -0.15, 1.35, 1.98), (1.02, 1.82, 1.35, 1.98))  # y from/to, z from/to


def _roof_line(y):
    """Height of the side silhouette at y."""
    for end, radius, towards in ((FRONT, FRONT_ROUND, 1.0), (REAR, REAR_ROUND, -1.0)):
        into = radius - (y - end) * towards
        if into > 0.0:
            return TOP - radius + math.sqrt(max(0.0, radius ** 2 - into ** 2))
    return TOP


def _wrap_path():
    """(y, z) from the foot of the front, over the roof, to the foot of the tail."""
    path = [(FRONT, BASE + (TOP - FRONT_ROUND - BASE) * k / 8) for k in range(8)]
    for centre, radius, first in ((FRONT + FRONT_ROUND, FRONT_ROUND, 180), (REAR - REAR_ROUND, REAR_ROUND, 90)):
        for k in range(9):
            angle = math.radians(first - 90 * k / 8)
            path.append((centre + radius * math.cos(angle), TOP - radius + radius * math.sin(angle)))
        if first == 180:
            path += [(FRONT + FRONT_ROUND + (REAR - REAR_ROUND - FRONT - FRONT_ROUND) * k / 16, TOP)
                     for k in range(1, 16)]
    path += [(REAR, TOP - REAR_ROUND - (TOP - REAR_ROUND - BASE) * k / 8) for k in range(1, 9)]
    return path


def _slump(v):
    """The frame has rotted: the roof falls into the middle, the walls belly out, the whole box racks backwards."""
    share = min(1.0, max(0.0, (v.z - BASE) / (TOP - BASE)))
    along = min(1.0, max(0.0, (v.y - FRONT) / (REAR - FRONT)))
    across = max(0.0, 1.0 - (v.x / (HALF * 1.15)) ** 2)
    droop = share ** 2 * math.sin(math.pi * along) ** 1.4 * (0.22 + 0.28 * across)
    belly = 1.0 + math.sin(math.pi * share) * (0.07 + 0.09 * noise.noise(Vector((v.y * 1.3, v.x, 4.0))))
    crease = noise.noise_vector(v * 4.5) * 0.028 * share
    return Vector((v.x * belly, v.y + share * 0.09, v.z - droop)) + crease


def _caravan_skin(shell):
    holed = rusting(141.0, 0.25, 0.7)

    def burst(p):
        ragged = noise.noise(p * 3.3) * 0.3 + noise.noise(p * 9.0) * 0.1
        return (((p.y - 0.55) / 0.85) ** 2 + ((p.z - 1.3) / 0.68) ** 2 + ragged < 1.0 and p.x > 0.0) or holed(p)
    windows = {1: CARAVAN_WINDOWS[:1], -1: CARAVAN_WINDOWS}
    door = (0.15, 0.82, BASE + 0.03, 1.98)
    for side in (-1, 1):
        def opening(p, side=side):
            spans = windows[side] + ((door,) if side < 0 else ())
            return any(a < p.y < b and lo < p.z < hi for a, b, lo, hi in spans)

        def point(u, v, side=side):
            y = FRONT + (REAR - FRONT) * (u if side > 0 else 1.0 - u)
            return Vector((side * HALF, y, BASE + v * (_roof_line(y) - BASE)))
        edges = [y for span in windows[side] + (door,) for y in span[:2]]
        breaks = [(y - FRONT) if side > 0 else (REAR - y) for y in edges]
        shell.panel(point, (REAR - FRONT, TOP - BASE), opening, burst if side > 0 else holed, (breaks, ()))
    path = _wrap_path()
    lengths = [0.0]
    for a, b in zip(path, path[1:]):
        lengths.append(lengths[-1] + math.dist(a, b))

    def wrap(u, v):
        wanted = v * lengths[-1]
        k = next((i for i in range(len(path) - 1) if wanted <= lengths[i + 1]), len(path) - 2)
        t = (wanted - lengths[k]) / (lengths[k + 1] - lengths[k])
        y, z = (path[k][axis] + (path[k + 1][axis] - path[k][axis]) * t for axis in (0, 1))
        return Vector(((2 * u - 1) * HALF, y, z))

    def front_window(p):
        return p.y < FRONT + 0.3 and abs(p.x) < 0.68 and 1.4 < p.z < 1.88
    shell.panel(wrap, (2 * HALF, lengths[-1]), front_window, holed, ((0.32, 1.68), (0.84, 1.32)))
    flap = at(HALF + 0.1, 0.6, 0.72, rz=90) @ at(rx=138.0, ry=6.0)
    shell.panel(flat(flap, 1.15, 0.8), (1.15, 0.8), None, rusting(143.0, 1.1, 0.0))
    leaf = at(-HALF - 0.04, door[0], BASE, rz=38.0) @ at(rz=-90) @ at(x=-0.33)
    shell.panel(flat(leaf, 0.66, door[3] - door[2]), (0.66, door[3] - door[2]), None, holed)


def _window_frames(mesh):
    """The rubber-set frames stand out dark against the pale skin, and move with the slump."""
    for side, spans in ((1, CARAVAN_WINDOWS[:1]), (-1, CARAVAN_WINDOWS)):
        for a, b, low, high in spans:
            x = side * (HALF + 0.015)
            ring = [(x, a, low), (x, b, low), (x, b, high), (x, a, high), (x, a, low)]
            _bent_with_the_wall(mesh, ring)
    y = FRONT - 0.015
    _bent_with_the_wall(mesh, [(-0.68, y, 1.4), (0.68, y, 1.4), (0.68, y, 1.88), (-0.68, y, 1.88), (-0.68, y, 1.4)])


def _bent_with_the_wall(mesh, ring):
    points = [Vector(a).lerp(Vector(b), k / 5) for a, b in zip(ring, ring[1:]) for k in range(5)]
    tube(mesh, [_slump(p) for p in (*points, Vector(ring[-1]))], 0.032, "PerishedRubber", sides=5)


def _caravan_inside(mesh):
    parts.floor_pan(mesh, FRONT + 0.05, REAR - 0.05, HALF - 0.04, BASE + 0.02, seed=145.0, holes=0.12)
    for side in (-1, 1):
        strip(mesh, [(side * 0.96, FRONT, BASE - 0.03), (side * 0.96, REAR, BASE - 0.03)], 0.06, 0.12)
        for k, y in enumerate((-1.3, -0.95, -0.1, 0.1, 1.0, 1.9)):
            height = 0.35 + 0.55 * abs(noise.noise(Vector((k * 1.7, side, 0.5)))) * 2
            box(mesh, (0.05, 0.06, height), TIMBER, at(side * 0.95, y, BASE + height / 2, ry=side * 7, rx=k * 3 - 8))
    for k, (x, y, turn) in enumerate(((1.25, 0.3, 25), (1.45, 0.95, -60), (1.15, 1.3, 80))):
        box(mesh, (0.05, 0.9, 0.04), TIMBER, at(x, y, 0.1 + 0.04 * k, rz=turn, ry=8))
    box(mesh, (0.5, 0.55, 0.75), RUST, at(-0.65, -0.5, BASE + 0.39, ry=4, rz=3), chamfer=0.03)
    for y in (1.35, 2.05):
        bent_tube(mesh, [(-0.9, y, BASE), (-0.9, y, BASE + 0.38), (0.9, y, BASE + 0.34), (0.9, y, BASE)], 0.02, RUST,
                  sides=5)
    for k in range(9):
        x = -0.85 + k * 0.21
        tube(mesh, [(x, 1.35, BASE + 0.38), (x, 1.7, BASE + 0.3), (x, 2.05, BASE + 0.37)], 0.008, RUST, sides=4)


def _caravan_chassis(mesh):
    for side in (-1, 1):
        strip(mesh, [(side * 0.7, 1.9, 0.48), (side * 0.7, -1.4, 0.48), (side * 0.05, -2.14, 0.42)], 0.07, 0.11)
        leaf_spring(mesh, side * 0.72, 0.55, 0.27, 0.8, 3)
        wheel(mesh, (side * 0.93, 0.55, 0.27), 0.32, 0.17, side, 147.0 + side, torn=0.45 if side < 0 else 1.0)
    axle(mesh, 0.55, 0.27, 0.93, thickness=0.035)
    bent_tube(mesh, [(0.0, -2.05, 0.42), (0.0, -2.18, 0.42), (0.0, -2.2, 0.52)], 0.04, RUST, sides=8)
    tube(mesh, [(0.12, -1.85, 0.5), (0.12, -1.85, 0.03)], 0.025, RUST, sides=8)


def caravan():
    car = new_mesh()
    shell = Shell(paint_slot("CaravanRotten"))
    _caravan_skin(shell)
    shell.emit(car, weathered(149.0, dents=(((-1.0, 1.6, 1.0), 0.8, (0.14, 0.0, 0.0)),), ripple=0.012))
    for vert in car.bm.verts:
        vert.co = _slump(vert.co)
    _window_frames(car)
    _caravan_inside(car)
    _caravan_chassis(car)
    result = new_mesh()
    merge(result, car, at(z=-0.1, rx=0.8, ry=1.8))
    ground.moss(result, ((0.0, 0.2, 0.6), (-0.3, 1.3, 0.35)), "caravan")
    dressing.surround(result, 1.08, 1.95, "caravan", grass=70, weeds=7)
    dressing.inside(result, ((0.45, 0.4), (0.75, 1.0), (0.1, -0.7)), BASE - 0.1, "caravan", height=(0.4, 0.75),
                    scale=(2.6, 3.4))
    dressing.perches(result, "CaravanRotten", ((0.0, -0.9), (0.55, 0.5), (-0.4, 1.8)))
    return fold_slots(result)


def paint_aluminium(obj):
    """Dull oxidised aluminium: chalky grey, streaked and grimed, green where it lies flat."""
    slot = paint_slot("CaravanRotten")
    size = SHEET_TEXELS
    sheet = Sheet(slot, np.full((size, size, 3), (0.43, 0.43, 0.40), np.float32),
                  np.full((size, size, 3), (0.5, 0.5, 1.0), np.float32), np.full((size, size), 0.34, np.float32),
                  np.full((size, size), 0.35, np.float32))
    sheet.lay_on(obj, 8_000_000)
    sheet.paint(smooth_step(sheet.noise(0.3, 151, 5), 0.45, 0.66) * 0.7, (0.41, 0.41, 0.39), smooth=0.2, metal=0.2)
    sheet.paint(smooth_step(sheet.noise(0.06, 153, 4), 0.55, 0.7) * 0.2, (0.47, 0.47, 0.44), metal=0.1)
    band = (np.abs(sheet.position[:, 2] - 1.05) < 0.07).astype(np.float32)
    sheet.paint(band * smooth_step(sheet.noise(0.1, 155, 4), 0.35, 0.55) * 0.7, (0.37, 0.42, 0.40), metal=0.0)
    settle(sheet, grime=0.2, dust=0.2, damp=0.55, damp_height=0.8)
    run_off(sheet, 0.5, 157)
    sheet.paint(sheet.near_edges(0.03) * smooth_step(sheet.noise(0.08, 159, 4), 0.45, 0.62) * 0.6, (0.30, 0.22, 0.16),
                smooth=0.2, metal=0.1)
    moss_on_top(sheet, 0.02, 161)
    sheet.save()
    show_sheet(slot)


def trailer_flat():
    """Only the frame of a farm trailer: rails, cross members, drawbar, headboard and two axles."""
    frame = new_mesh()
    deck = 0.82
    for side in (-1, 1):
        x = side * 1.05
        strip(frame, [(x, -1.45, deck), (x, 0.6, deck - 0.05), (x, 2.48, deck - (0.14 if side > 0 else 0.02))], 0.08, 0.15)
        strip(frame, [(side * 0.45, -1.45, deck - 0.14), (side * 0.45, 2.45, deck - 0.14)], 0.08, 0.14)
        strip(frame, [(side * 0.5, -1.4, 0.62), (side * 0.05, -2.45, 0.52)], 0.08, 0.1)
        for y in (0.35, 1.5):
            leaf_spring(frame, side * 0.5, y, 0.3, 0.9, 4)
        for y, lean in ((-1.45, 0.02), (0.4, 0.14), (2.46, 0.05)):
            foot = (x, y, deck - (0.12 if side > 0 and y > 2 else 0.0))
            strip(frame, [foot, (x + side * lean, y, foot[2] + (0.5 if y < 0 else 0.34))], 0.07, 0.07, up=(0, 1, 0))
    for k in range(8):
        y = -1.45 + k * 0.56
        middle = [(0.45, y, deck - 0.06)] if k != 5 else [(0.4, y + 0.12, 0.55)]
        ends = [(1.05, y, deck - 0.03 - (0.1 if k > 5 else 0.0))] if k != 5 else [(0.95, y + 0.4, 0.2)]
        strip(frame, [(-1.05, y, deck - 0.02), (-0.45, y, deck - 0.06), *middle, *ends], 0.07, 0.07)
    bent_tube(frame, [(-1.05, -1.47, deck), (-1.05, -1.5, 1.32), (1.05, -1.5, 1.32), (1.05, -1.47, deck)], 0.035, RUST,
              sides=7)
    for x in (-0.55, 0.0, 0.55):
        tube(frame, [(x, -1.49, deck - 0.05), (x, -1.5, 1.32)], 0.022, RUST, sides=5)
    bent_tube(frame, [(0.0, -2.42, 0.52), (0.0, -2.56, 0.52), (0.07, -2.6, 0.52), (0.0, -2.66, 0.52)], 0.028, RUST,
              bend_radius=0.03, sides=7)
    for y, torn in ((0.35, (0.4, 1.0)), (1.5, (1.0, 0.5))):
        axle(frame, y, 0.3, 0.98, thickness=0.045)
        for side, share in zip((-1, 1), torn):
            wheel(frame, (side * 0.93, y, 0.3), 0.42, 0.2, side, 163.0 + y + side, torn=share)
    result = new_mesh()
    merge(result, frame, at(z=-0.04, ry=0.8))
    dressing.surround(result, 1.1, 2.45, "trailer", grass=65, weeds=7)
    dressing.inside(result, ((0.1, -0.5), (-0.2, 1.9), (0.3, 0.9)), 0.0, "trailer", height=(0.55, 0.95),
                    scale=(2.8, 3.8))
    return fold_slots(result)


def _box_body(shell, mesh):
    """The pressed tub of a car trailer: four sides and a floor."""
    half, front, rear, low, high = 0.62, -0.7, 0.95, 0.46, 0.92
    holed = rusting(171.0, 0.7, 0.55)
    for matrix, width in ((at(0, front, low), 2 * half), (at(0, rear, low, rz=180), 2 * half),
                          (at(half, (front + rear) / 2, low, rz=90), rear - front),
                          (at(-half, (front + rear) / 2, low, rz=-90), rear - front)):
        height = high - low
        shell.panel(flat(matrix, width, height), (width, height), None, holed, spacing=0.085)
        bent_tube(mesh, [matrix @ Vector((x, -0.005, height)) for x in (-width / 2, 0.0, width / 2)], 0.022, RUST, sides=6)
    for x in (-half, half):
        for y in (front, rear):
            strip(mesh, [(x, y, low - 0.02), (x, y, high + 0.01)], 0.05, 0.05, up=(0, 1, 0))
    parts.floor_pan(mesh, front, rear, half, low, seed=173.0, holes=0.12)


def trailer_tipped():
    car = new_mesh()
    shell = Shell(paint_slot("TrailerCarTipped"))
    _box_body(shell, car)
    for side in (-1, 1):
        def arc(u, v, side=side):
            angle = math.radians(160 - 140 * v)
            x = side * (0.66 + 0.2 * (u if side > 0 else 1 - u))
            return Vector((x, 0.25 + 0.37 * math.cos(angle), 0.32 + 0.37 * math.sin(angle)))
        shell.panel(arc, (0.2, 0.95), None, rusting(175.0 + side, 0.6, 0.0), spacing=0.085)
    shell.emit(car, weathered(177.0, dents=(((0.62, 0.3, 0.7), 0.5, (-0.09, 0.0, 0.0)),)))
    for side in (-1, 1):
        strip(car, [(side * 0.45, 0.9, 0.42), (side * 0.45, -0.7, 0.42), (side * 0.03, -1.55, 0.42)], 0.05, 0.08)
    bent_tube(car, [(0.0, -1.52, 0.42), (0.0, -1.66, 0.42), (0.0, -1.68, 0.5)], 0.032, RUST, sides=8)
    axle(car, 0.25, 0.32, 0.76, thickness=0.032)
    wheel(car, (-0.77, 0.25, 0.32), 0.32, 0.16, -1, 179.0, torn=0.35)
    result = new_mesh()
    merge(result, car, at(z=0.02, ry=25.0, rx=-3.0))
    result = rested(result, sink=0.06)
    wheel(result, (0.95, 1.0, 0.04), 0.32, 0.16, 1, 181.0, torn=1.0)
    dressing.surround(result, 0.75, 1.2, "car trailer", grass=38, weeds=4)
    return fold_slots(result)
