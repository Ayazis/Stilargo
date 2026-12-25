"""A saloon left under its canvas until the tyres went flat and the cloth rotted open: the car is the vehicles
package's own, built only where the openings let it be seen."""
import bmesh

import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh
from kit.remains_slots import register_scan_slot
from remains_street_moves import merge
from remains_street_tarp import drape, paint_canvas, strap, tear_distance
from remains_vehicles_paint import Finish, Layout, paint_skin
from remains_vehicles_shapes import SALOON

NAME = "CarUnderTarp"
SEEN_REACH = 1.45  # in opening radii: how far past a rim the car can still be looked at
SEEN_BELOW = 0.45  # metres: what shows under the hem
SAND = Finish((0.45, 0.43, 0.37), 0.42, 953)
STRAP_AT = 1.62


def _slots():
    return register_scan_slot(NAME), register_scan_slot(NAME + "Body")


def sheets():
    """The canvas and the car's skin, as kit.remains wants them: {slot: (model, paint(obj))}."""
    canvas, skin = _slots()
    return {canvas: (NAME, lambda obj: paint_canvas(obj, canvas, SALOON)),
            skin: (NAME, lambda obj: paint_skin(obj, skin, SAND, Layout(SALOON.atlas_metres)))}


def _fate(paint_slot):
    """The door on the torn side stands ajar, so it reads as a door through the opening."""
    return wreck.Fate(
        paint_slot, seed=61.0, rust=1.1, sag=0.09,
        dents=(((-0.83, 0.55, 0.62), 0.36, (0.06, 0.0, 0.0)), ((0.35, 0.45, 1.36), 0.4, (0.0, 0.0, -0.04))),
        hinged={"front_right": wreck.door_hinge(SALOON, "front_right", 17.0, droop=2.0)})


def _hidden_removed(mesh):
    """Drops what the canvas covers for good."""
    bm = mesh.bm
    hidden = [face for face in bm.faces
              if face.calc_center_median().z > SEEN_BELOW and tear_distance(face.calc_center_median()) > SEEN_REACH]
    bmesh.ops.delete(bm, geom=hidden, context="FACES")
    return mesh


def _car(fate):
    shape = SALOON
    car = new_mesh()
    wreck.body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    cowl = shape.doors["front_left"][1]
    half = shape.half_width(0.0) - 0.075
    parts.floor_pan(car, cowl - 0.05, 0.9, half, 0.27, seed=3.0)
    parts.seat(car, 0.36, cowl + 0.74, 0.27, seed=8, scraps=0)
    parts.dashboard(car, cowl + 0.01, half, shape.deck(cowl) - 0.05)
    parts.engine_bay(car, shape)
    wreck.bumpers(car, shape, 0.47)
    _hidden_removed(car)
    wreck.wheels(car, shape, ("rags", "rags", "rags", "rags"))
    return car


def car_under_tarp():
    canvas_slot, skin_slot = _slots()
    fate = _fate(skin_slot)
    warp = wreck.aged(SALOON, fate)
    car = _car(fate)
    drape(car, SALOON, canvas_slot, warp)
    strap(car, SALOON, STRAP_AT, warp)
    mesh = new_mesh()
    merge(mesh, car, at(z=-0.075, ry=1.2, rx=-0.4))
    foot_bank(mesh, (1.6, 4.0), "tarp car", reach=0.2, height=0.05, tufts=60)
    return mesh
