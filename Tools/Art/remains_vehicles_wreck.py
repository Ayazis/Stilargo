"""Puts a wreck together from a CarShape and what happened to it: the aged skin and its panels, what is inside and
underneath, and the wheels it sank on."""
import math
from dataclasses import dataclass, field

from mathutils import Matrix, Vector, noise

import remains_vehicles_parts as parts
from kit.aged_scan import RUBBER, RUSTED_METAL, Scanned
from kit.props import about, at, new_mesh
from remains_street_moves import decimated, merge, scan_mesh, triangles
from remains_vehicles_skin import Loft, emit, rust_holes, smooth

PLAN_ROUNDING = 0.11  # metres the corners of nose and tail are drawn back
ROOF_SAG_REACH = 0.42
RIM_TRIANGLES = 750
TYRE_TRIANGLES = 1100
TYRE_SCAN_HEIGHT = 0.6  # metres; no larger, so its shared sheet stays at 1K
LINING_KEPT = 0.45  # the bare inside of the skin needs far less shape than its painted outside
RIM_SHARE = 0.62  # of the wheel radius
FLAT_SHARE = 0.74  # of the wheel radius: how low a flat tyre's axle sits over its foot


@dataclass
class Fate:
    """What happened to one wreck."""
    paint_slot: str
    seed: float = 0.0
    rust: float = 1.0  # how far the holes have spread
    sag: float = 0.07
    dents: tuple = ()  # (centre, radius, push)
    gone: tuple = ()  # panel names
    hinged: dict = field(default_factory=dict)  # panel: Matrix
    bends: dict = field(default_factory=dict)  # panel: function(Vector) -> Vector


def hinge(pivot, rx=0.0, ry=0.0, rz=0.0):
    point = Vector(pivot)
    return Matrix.Translation(point) @ at(rx=rx, ry=ry, rz=rz) @ Matrix.Translation(-point)


def door_hinge(shape, name, opened, droop=2.0):
    """A door swung `opened` degrees on its front edge, hanging a little on tired hinges."""
    side, front, _ = shape.doors[name]
    pivot = (side * (shape.half_width(front) - 0.02), front, shape.belt(front) - 0.1)
    return hinge(pivot, rx=-droop, rz=-side * opened)


def buckle(y, lift, slant=0.2, reach=0.22):
    """A fold across a panel."""
    def bend(v):
        ridge = max(0.0, 1.0 - abs(v.y - y - slant * v.x) / reach)
        return v + Vector((0.0, 0.0, lift * ridge))
    return bend


def aged(shape, fate):
    """The warp a century and its blows leave on every panel."""
    roof_y = (shape.screens[0][1] + shape.screens[-1][0]) / 2 if len(shape.screens) > 1 else 0.4
    glass_line = shape.belt(roof_y) + 0.2

    def warp(v):
        v = v.copy()
        for end, inward in ((shape.front, 1.0), (shape.rear, -1.0)):
            near = 1.0 - smooth(abs(v.y - end), 0.0, 0.4)
            share = min(1.0, abs(v.x) / shape.half_width(end))
            v.y += inward * PLAN_ROUNDING * share ** 4 * near
        if v.z > glass_line:
            fall = math.exp(-((v.y - roof_y) / ROOF_SAG_REACH) ** 2 - (v.x / ROOF_SAG_REACH) ** 2)
            v.z -= fate.sag * fall * smooth(v.z, glass_line, glass_line + 0.15)
        for centre, radius, push in fate.dents:
            distance = (v - Vector(centre)).length / radius
            if distance < 1.0:
                v += Vector(push) * (1.0 - distance * distance) ** 2
        probe = v * 3.1 + Vector((fate.seed, 0.0, 0.0))
        v += noise.noise_vector(probe) * 0.006 + noise.noise_vector(probe * 3.7) * 0.0022
        return v
    return warp


def body(mesh, shape, fate, ends):
    """The painted skin into `mesh`; `ends` are is_open(x, z) for nose and tail."""
    loft = Loft(shape)
    skins = loft.panels(rust_holes(loft, fate.rust, fate.seed))
    skins["nose"] = loft.end(False, ends[0])
    skins["tail"] = loft.end(True, ends[1])
    warp = aged(shape, fate)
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
    merge(mesh, decimated(backing, int(triangles(backing) * LINING_KEPT)))
    for name, (side, front, back) in shape.doors.items():
        if name not in fate.gone:
            y = back - 0.13
            x = side * (shape.half_width(y) + 0.004)
            handle = new_mesh()
            parts.handle(handle, x, y, shape.belt(y) - 0.11, side)
            merge(mesh, handle, fate.hinged.get(name))
    return loft


def car_ends(shape):
    """Grille and headlamp holes in the nose, lamp holes in the tail."""
    lamp_x = shape.half_width(shape.front) - 0.19
    low, high = shape.belt(shape.front) - 0.19, shape.belt(shape.front) - 0.03
    tail = shape.belt(shape.rear)

    def nose_open(x, z):
        grille = abs(x) < lamp_x - 0.13 and low < z < high
        return grille or math.hypot(abs(x) - lamp_x, z - (low + high) / 2) < 0.092

    def tail_open(x, z):
        return lamp_x - 0.14 < abs(x) < lamp_x + 0.13 and tail - 0.2 < z < tail - 0.07
    return nose_open, tail_open


def front_face(mesh, shape, fate):
    """Behind the nose openings: lamp bowls and what is left of the grille."""
    lamp_x = shape.half_width(shape.front) - 0.19
    low, high = shape.belt(shape.front) - 0.19, shape.belt(shape.front) - 0.03
    y = shape.front + 0.02
    warp = aged(shape, fate)
    for side in (-1, 1):
        lamp = warp(Vector((side * lamp_x, shape.front, (low + high) / 2)))
        parts.headlamp(mesh, lamp.x, lamp.y + 0.03, lamp.z)
    centre = warp(Vector((0.0, shape.front, (low + high) / 2))).y
    parts.grille(mesh, centre + 0.035, lamp_x - 0.11, low, high, seed=int(shape.rear * 100))
    tail = shape.belt(shape.rear)
    for side in (-1, 1):
        parts.box(mesh, (0.27, 0.03, 0.13), parts.IRON, at(side * lamp_x, shape.rear - 0.06, tail - 0.135),
                  chamfer=0.01)


def cabin(mesh, shape, scraps=2, seed=0):
    """Floor, bulkheads, dash, wheel, seats of a car; the driver sits on the left (-X)."""
    cowl = shape.doors["front_left"][1]
    half = shape.half_width(0.0) - 0.075
    floor = 0.27
    rear_seat = shape.wheel_ys[1] - 0.45
    parts.floor_pan(mesh, cowl - 0.05, rear_seat + 0.22, half, floor, seed=seed + 1.0)
    parts.floor_pan(mesh, rear_seat + 0.22, shape.rear - 0.12, half - 0.14, floor + 0.19, seed=seed + 4.0, holes=0.14)
    parts.bulkhead(mesh, cowl - 0.05, half, floor, shape.deck(cowl - 0.05) - 0.07, seed=seed + 2.0)
    parts.bulkhead(mesh, rear_seat + 0.22, half - 0.1, floor, floor + 0.2, seed=seed + 6.0)
    for side in (-1, 1):
        for wheel in shape.wheel_ys:
            parts.wheel_well(mesh, wheel, side, shape.half_width(wheel), shape.arch_radius - 0.005,
                             shape.wheel_radius)
    parts.dashboard(mesh, cowl + 0.01, half, shape.deck(cowl) - 0.05)
    wheel_at = (-0.36, cowl + 0.34, shape.belt(cowl) - 0.01)
    parts.steering_wheel(mesh, wheel_at, column_to=(-0.36, cowl + 0.05, shape.belt(cowl) - 0.16))
    parts.levers(mesh, cowl + 0.42, floor + 0.07)
    front_seat = cowl + 0.72
    parts.seat(mesh, -0.36, front_seat, floor, seed=seed, scraps=scraps)
    parts.seat(mesh, 0.36, front_seat + 0.06, floor, seed=seed + 1, recline=27.0, sagged=0.04, scraps=scraps)
    parts.bench(mesh, min(rear_seat, shape.side_windows[-1][1] - 0.15), floor, half - 0.12, seed=seed, scraps=scraps)
    shelf_y = shape.screens[-1][1]
    parts.floor_pan(mesh, rear_seat + 0.26, shelf_y + 0.12, half - 0.05, shape.belt(shelf_y) - 0.04, seed=seed + 8.0,
                    holes=0.3)


def tyre_rags(radius, seed, share, foot_share=FLAT_SHARE):
    """What rubber is left on the rim: the scan with pieces rotted out and its foot spread flat below
    `foot_share` of the radius under the axle (1.0 for a wheel that carries nothing)."""
    tyre = decimated(scan_mesh("CarWreckTyre", Scanned("old_tyre", RUBBER, height=TYRE_SCAN_HEIGHT, damage=0.8)),
                     TYRE_TRIANGLES)
    grown = radius * 2 / TYRE_SCAN_HEIGHT
    tyre.bm.transform(Matrix.Translation((0.0, 0.0, -radius)) @ Matrix.Scale(grown, 4))
    gone = [face for face in tyre.bm.faces
            if noise.noise(face.calc_center_median() * 9.0 + Vector((seed, 0.0, 0.0))) <= share - 0.55]
    for face in gone:
        tyre.bm.faces.remove(face)
    for vert in [v for v in tyre.bm.verts if not v.link_faces]:
        tyre.bm.verts.remove(vert)
    foot = -radius * foot_share
    for vert in tyre.bm.verts:
        if vert.co.z < foot:
            spread = (foot - vert.co.z) / radius
            vert.co.z = foot - (foot - vert.co.z) * 0.15
            vert.co.y *= 1.0 + spread * 2.2
            vert.co.x *= 1.0 + spread * 0.5
    return tyre


def scanned_rim(radius):
    rim = scan_mesh("CarWreckRim", Scanned("rusted_wheel_rim_01", RUSTED_METAL, height=radius * 2 * RIM_SHARE,
                                           damage=0.8))
    rim = decimated(rim, RIM_TRIANGLES)
    rim.bm.transform(Matrix.Translation((0.0, 0.0, -radius * RIM_SHARE)))
    return rim


def wheels(mesh, shape, states):
    """`states` for front left, front right, rear left, rear right: "rags", "rim" or "gone"."""
    radius = shape.wheel_radius + 0.01
    rim = scanned_rim(radius)
    places = [(side, y) for y in shape.wheel_ys for side in (-1, 1)]
    for k, ((side, y), state) in enumerate(zip(places, states)):
        x = side * shape.track
        if state == "gone":
            parts.lathe(mesh, ((0.0, -0.04), (0.13, -0.03), (0.12, 0.02), (0.05, 0.04), (0.0, 0.05)), parts.IRON,
                        at(x, y, shape.wheel_radius, ry=90 * side), sides=18)
            continue
        height = shape.wheel_radius if state == "rags" else radius * RIM_SHARE
        place = at(x, y, height, rz=90 * side)
        merge(mesh, rim, place)
        if state == "rags":
            merge(mesh, tyre_rags(radius, k * 7.0 + y, 0.33 + 0.06 * k), place)


def bumpers(mesh, shape, height, front_drop=None, gone=()):
    """Front and rear bumpers; `front_drop` degrees lets the front one hang from its left bracket."""
    if "rear" not in gone:
        parts.bumper(mesh, shape.rear, shape.half_width(shape.rear), height + 0.04, 1)
    if "front" not in gone:
        half = shape.half_width(shape.front)
        hung = about((-half, shape.front - 0.02, height), ry=front_drop, rz=-2.0) if front_drop else None
        parts.bumper(mesh, shape.front, half, height, -1, hung)


def settled(mesh, matrix):
    """The whole wreck leaning and sunk as one."""
    result = new_mesh()
    merge(result, mesh, matrix)
    return result
