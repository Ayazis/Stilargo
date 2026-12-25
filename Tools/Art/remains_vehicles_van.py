"""A 1970s panel van: the side door run back, a bare load floor, the cab's two seats."""
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit.props import at, new_mesh, slab
from kit.swept_tube import bent_tube
from remains_street_moves import merge, subdivided
from remains_vehicles_cars import skin_slot
from remains_vehicles_paint import Finish
from remains_vehicles_shapes import VAN

CREAM = Finish((0.49, 0.47, 0.39), 0.56, 613)
CAB_FLOOR = 0.52
LOAD_FLOOR = 0.56
RIB_YS = (-0.66, 0.50, 1.02, 1.62, 2.18)


def van():
    shape = VAN
    fate = wreck.Fate(
        skin_slot("VanWreck"), seed=15.0, rust=0.95, sag=0.06,
        dents=(((-0.9, 0.5, 1.2), 0.8, (0.09, 0.0, 0.0)), ((0.6, -2.25, 0.9), 0.5, (-0.05, 0.11, 0.0)),
               ((0.3, 1.3, 2.0), 0.7, (0.0, 0.0, -0.05)), ((-0.85, 1.7, 1.7), 0.45, (0.06, 0.0, -0.02))),
        hinged={"slide_right": at(x=0.075, y=1.08, z=-0.025, rx=0.6),
                "cab_left": wreck.door_hinge(shape, "cab_left", 16.0),
                "bonnet": wreck.hinge((0.0, -1.84, 1.2), rx=-6.0)})
    car = new_mesh()
    wreck.body(car, shape, fate, _ends(shape))
    wreck.front_face(car, shape, fate)
    _cab(car, shape)
    _load_space(car, shape, fate)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.52, front_drop=8.0)
    for side in (-1, 1):
        parts.mirror(car, side * 0.9, -1.66, 1.27, side)
    wreck.wheels(car, shape, ("rags", "rags", "rim", "rags"))
    mesh = wreck.settled(car, at(z=-0.14, rx=-0.5, ry=-1.4))
    _overgrow(mesh)
    return mesh


def _ends(shape):
    nose_open, tail_open = wreck.car_ends(shape)

    def rear_doors(x, z):
        window = 0.1 < abs(x) < 0.66 and 1.38 < z < 1.74
        return window or tail_open(x, z) or (abs(x) < 0.012 and z > 0.62)
    return nose_open, rear_doors


def _cab(mesh, shape):
    half = shape.half_width(0.0) - 0.08
    parts.floor_pan(mesh, -1.82, -0.68, half, CAB_FLOOR, seed=31.0, holes=0.25)
    parts.bulkhead(mesh, -1.83, half, CAB_FLOOR - 0.12, 1.14, seed=32.0)
    parts.bulkhead(mesh, -0.69, half, CAB_FLOOR, 1.16, seed=33.0, holes=0.3)
    parts.dashboard(mesh, -1.77, half, 1.17)
    parts.steering_wheel(mesh, (-0.45, -1.42, 1.27), tilt=58.0, radius=0.22, column_to=(-0.45, -1.72, 0.8))
    parts.levers(mesh, -1.36, CAB_FLOOR + 0.05)
    parts.seat(mesh, -0.45, -1.02, CAB_FLOOR, width=0.48, recline=7.0, seed=11, scraps=2)
    parts.seat(mesh, 0.45, -1.02, CAB_FLOOR, width=0.48, recline=13.0, seed=12, sagged=0.05, scraps=1)
    for side in (-1, 1):
        for wheel in shape.wheel_ys:
            parts.wheel_well(mesh, wheel, side, shape.half_width(wheel), shape.arch_radius - 0.005,
                             shape.wheel_radius)


def _load_space(mesh, shape, fate):
    """The empty steel floor, the pressed ribs of the walls and the bows under the roof, bent with the walls."""
    inside = new_mesh()
    _ribs(inside, shape)
    inside = subdivided(inside, 0.3)
    warp = wreck.aged(shape, fate)
    for vert in inside.bm.verts:
        vert.co = warp(vert.co)
    merge(mesh, inside)


def _ribs(mesh, shape):
    half = shape.half_width(0.0) - 0.07
    parts.floor_pan(mesh, -0.68, shape.rear - 0.07, half, LOAD_FLOOR - 0.012, seed=34.0, holes=0.14)
    for k in range(9):
        x = -0.56 + k * 0.14
        bent_tube(mesh, [(x, -0.62, LOAD_FLOOR), (x, 2.16, LOAD_FLOOR)], 0.012, parts.RUST, sides=4)
    for y in RIB_YS:
        inner = shape.half_width(y) - 0.075
        roof = shape.top(y) - 0.08
        bow = [(-inner, y, LOAD_FLOOR), (-inner, y, 1.22), (-inner + 0.1, y, roof - 0.07),
               (0.0, y, roof - 0.015), (inner - 0.1, y, roof - 0.07), (inner, y, 1.22), (inner, y, LOAD_FLOOR)]
        if -0.66 < y < 0.45:
            bow = bow[:5]
        bent_tube(mesh, bow, 0.018, parts.RUST, bend_radius=0.12, sides=4)
    for z in (0.92, 1.24):
        slab(mesh, (-half + 0.012, -0.66, z - 0.02), (-half + 0.032, 2.2, z + 0.02), parts.RUST)


def _overgrow(mesh):
    ground.moss(mesh, ((-0.2, 0.7, 0.35), (0.35, 1.7, 0.25), (0.0, -0.95, 0.15)), "van")
    ground.soil(mesh, ((0.0, 0.0, 1.6, 4.2, 0.12),), "van")
    ground.tufts(mesh, ground.around(0.98, 2.4, 70, "van"), "van", blades=(6, 11), height=(0.14, 0.42))
    ground.tufts(mesh, ((0.5, -1.0), (-0.3, -1.5), (0.55, 0.3), (-0.4, 1.4)), "van inside", height=(0.55, 0.85))
    ground.weeds(mesh, ((-1.05, -1.0, 2.8), (1.05, 0.95, 2.6), (-0.95, 1.7, 3.0), (0.3, -2.45, 2.4),
                        (0.98, -0.3, 2.0), (0.6, 2.4, 2.4)), "van")
