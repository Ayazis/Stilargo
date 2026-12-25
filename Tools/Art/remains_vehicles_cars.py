"""The car wrecks left standing: one saloon body left two ways, and a hatchback of the same years."""
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit.props import at, new_mesh
from kit.remains_slots import register_scan_slot
from remains_vehicles_paint import Finish
from remains_vehicles_shapes import HATCHBACK, SALOON

SAGE = Finish((0.44, 0.47, 0.41), 0.56, 311)
SOOTED = Finish((0.30, 0.28, 0.26), 0.0, 523, burnt=True)
MUSTARD = Finish((0.50, 0.45, 0.33), 0.55, 719)
GREY_BLUE = Finish((0.39, 0.45, 0.48), 0.56, 877)

SALOON_DOORS = tuple(SALOON.doors)


def skin_slot(model):
    return register_scan_slot(model + "Body")


def saloon():
    """Left where it was parked: nose crumpled, bonnet sprung, the driver's door hanging open."""
    shape = SALOON
    fate = wreck.Fate(
        skin_slot("CarWreckSaloon"), seed=4.0, rust=1.12, sag=0.085,
        dents=(((0.62, -1.95, 0.72), 0.45, (-0.07, 0.09, -0.04)), ((-0.83, 0.55, 0.62), 0.36, (0.07, 0.0, 0.0)),
               ((0.35, 0.45, 1.36), 0.4, (0.0, 0.0, -0.04)), ((0.55, 1.85, 0.9), 0.35, (-0.02, -0.04, -0.06))),
        hinged={"front_left": wreck.door_hinge(shape, "front_left", 34.0, droop=2.5),
                "rear_right": wreck.door_hinge(shape, "rear_right", 9.0, droop=1.0),
                "bonnet": wreck.hinge((0.0, -0.78, 0.9), rx=-4.5, ry=1.5),
                "boot": wreck.hinge((0.0, 1.40, 0.95), rx=3.5)},
        bends={"bonnet": wreck.buckle(-1.45, 0.07)})
    car = new_mesh()
    wreck.body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    wreck.cabin(car, shape, seed=1)
    parts.engine_bay(car, shape)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.47, front_drop=11.0)
    parts.mirror(car, -0.8, -0.62, 0.93, -1)
    wreck.wheels(car, shape, ("rags", "rags", "rags", "rim"))
    mesh = wreck.settled(car, at(z=-0.125, rx=0.6, ry=1.3))
    _overgrow(mesh, shape, "saloon", moss=((-0.35, 1.8, 0.18), (0.4, -0.85, 0.12)),
              weeds=((0.25, -1.66, 2.8), (-0.95, 1.6, 2.6), (0.98, -0.55, 2.2), (-0.55, -2.3, 2.0),
                     (0.9, 1.95, 2.8), (-0.95, 0.2, 1.8)))
    return mesh


def burnt():
    """Burnt out and stripped: no doors, bonnet or boot lid, down on its rims."""
    shape = SALOON
    fate = wreck.Fate(
        skin_slot("CarWreckBurnt"), seed=21.0, rust=1.25, sag=0.15,
        dents=(((-0.6, 1.6, 0.92), 0.55, (0.04, -0.03, -0.13)), ((0.84, -1.3, 0.75), 0.45, (-0.09, 0.0, -0.03)),
               ((-0.62, -0.1, 1.33), 0.5, (0.04, 0.0, -0.08))),
        gone=(*SALOON_DOORS, "bonnet", "boot"))
    car = new_mesh()
    wreck.body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    wreck.cabin(car, shape, scraps=0, seed=2)
    parts.engine_bay(car, shape)
    parts.running_gear(car, shape, 0.19)
    wreck.bumpers(car, shape, 0.47, gone=("front",))
    wreck.wheels(car, shape, ("rim", "rim", "gone", "rim"))
    mesh = wreck.settled(car, at(z=-0.11, rx=-0.9, ry=-2.0))
    _overgrow(mesh, shape, "burnt", moss=((0.2, 0.4, 0.12),),
              weeds=((-0.25, -1.1, 2.4), (0.4, 1.75, 2.6), (-1.0, -0.4, 2.0), (0.2, -2.3, 2.4), (-0.6, 0.45, 2.8)))
    return mesh


def hatchback():
    """Short tail, the passenger door swung wide, one wheel gone so it kneels."""
    shape = HATCHBACK
    fate = wreck.Fate(
        skin_slot("CarWreckHatchback"), seed=9.0, rust=1.1, sag=0.06,
        dents=(((-0.55, -1.7, 0.75), 0.5, (0.06, 0.1, -0.05)), ((0.8, 0.9, 0.7), 0.4, (-0.08, 0.0, 0.0))),
        hinged={"front_right": wreck.door_hinge(shape, "front_right", 52.0, droop=4.0),
                "bonnet": wreck.hinge((0.0, -0.74, 0.9), rx=-3.0, ry=-1.0)},
        bends={"bonnet": wreck.buckle(-1.3, 0.05, slant=-0.25)})
    car = new_mesh()
    wreck.body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    wreck.cabin(car, shape, seed=3)
    parts.engine_bay(car, shape)
    parts.running_gear(car, shape, shape.wheel_radius)
    wreck.bumpers(car, shape, 0.47, gone=("front",))
    parts.bumper(car, shape.front - 0.1, 0.72, 0.16, -1, at(x=0.1, rz=7.0))
    parts.mirror(car, -0.78, -0.58, 0.95, -1)
    wreck.wheels(car, shape, ("gone", "rags", "rags", "rags"))
    mesh = wreck.settled(car, at(z=-0.13, rx=1.6, ry=-2.6))
    _overgrow(mesh, shape, "hatchback", moss=((0.0, 0.8, 0.25), (-0.3, -1.2, 0.15)),
              weeds=((-0.95, -1.2, 2.8), (0.3, -1.5, 2.4), (0.9, 1.5, 2.4), (-0.85, 0.7, 2.0), (0.4, 2.0, 2.2)))
    return mesh


def _overgrow(mesh, shape, seed, moss, weeds):
    half_width, half_length = shape.half_width(0.0), (shape.rear - shape.front) / 2
    ground.moss(mesh, moss, seed)
    ground.soil(mesh, ((0.0, 0.0, half_width * 1.75, half_length * 1.8, 0.11),), seed)
    ground.tufts(mesh, ground.around(half_width + 0.05, half_length + 0.05, 64, seed), seed, blades=(6, 11),
                 height=(0.12, 0.34))
    ground.tufts(mesh, ((0.42, 0.1), (-0.3, -1.4), (0.2, -1.3), (0.5, 0.7)), seed + " inside", height=(0.35, 0.65))
    ground.weeds(mesh, weeds, seed)
