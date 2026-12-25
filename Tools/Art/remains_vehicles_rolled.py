"""A saloon thrown on its side long ago: it rests on its flank and roof edge, its underside to the air, soil washed up
against it and growth coming out through the windows."""
import random

from mathutils import Vector

import remains_vehicles_cars as cars
import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit import stone_ruin
from kit.props import at, new_mesh
from kit.swept_tube import bent_tube
from remains_street_moves import bounds, merge
from remains_vehicles_drift import drift
from remains_vehicles_shapes import SALOON
from remains_vehicles_underbody import FLOOR, underside

ROLL = 104.0  # degrees about the length axis: past upright, so the underside looks a little skyward
BEDDED = 0.1  # metres the flank has settled into the ground
LEAVES_PER_METRE = 34
HANGING_DROP = 0.08  # metres a wheel without load hangs below its axle
# Grass rooted on the soil washed in under these car points grows out through the screens.
SCREEN_TUFTS = ((0.45, -0.5, 1.1), (0.15, -0.42, 1.14), (0.5, 1.12, 1.1), (0.2, 1.05, 1.16))
# Grass rooted in the dirt caught on the ledges of the upper side windows.
LEDGE_TUFTS = ((-0.6, -0.4, 0.97), (-0.62, -0.18, 0.95), (-0.6, 0.02, 0.98), (-0.62, 0.45, 0.98),
               (-0.6, 0.68, 0.96), (-0.6, 0.9, 0.99))
CREEPERS = (
    ((0.72, -0.35, 0.5), (0.25, -0.3, 0.85), (-0.45, -0.22, 1.1), (-0.86, -0.12, 1.12), (-0.92, 0.12, 0.62),
     (-0.9, 0.3, 0.35)),
    ((0.72, 0.55, 0.55), (0.1, 0.6, 0.95), (-0.55, 0.66, 1.12), (-0.88, 0.8, 0.98), (-0.9, 1.02, 0.55)),
    ((0.75, -0.2, 0.7), (0.3, -0.1, 1.2), (-0.2, 0.2, 1.33), (-0.66, 0.5, 1.2)),
)


def _fate():
    shape = SALOON
    return wreck.Fate(
        cars.skin_slot("CarWreckRolled"), seed=33.0, rust=1.08, sag=0.12,
        dents=(((0.62, 0.1, 1.33), 0.85, (-0.15, 0.0, -0.1)), ((0.82, -1.6, 0.7), 0.6, (-0.1, 0.05, -0.05)),
               ((0.6, 1.8, 0.9), 0.5, (-0.08, -0.05, -0.08))),
        hinged={"bonnet": wreck.hinge((0.0, -0.78, 0.9), rx=-7.0),
                "boot": wreck.hinge((0.0, 1.40, 0.95), rx=9.0, ry=-3.0),
                "rear_left": wreck.door_hinge(shape, "rear_left", 7.0, droop=0.0)},
        bends={"bonnet": wreck.buckle(-1.4, 0.08)})


def _wheel(mesh, side, y, seed, pose):
    """One wheel hanging free: `pose` is (steer, camber) in degrees."""
    shape = SALOON
    radius = shape.wheel_radius + 0.01
    steer, camber = pose
    place = at(side * (shape.track + 0.05), y, shape.wheel_radius - HANGING_DROP, ry=camber, rz=steer)
    place = place @ at(rz=90 * side)
    merge(mesh, wreck.scanned_rim(radius), place)
    merge(mesh, wreck.tyre_rags(radius, seed, 0.14, foot_share=1.0), place)


def _wheels(mesh):
    """Two hang from the upper side, the lower front one is gone, the lower rear rim lies under the car."""
    shape = SALOON
    front, rear = shape.wheel_ys
    _wheel(mesh, -1, front, 3.0, (-24.0, -14.0))
    _wheel(mesh, -1, rear, 11.0, (3.0, 9.0))
    merge(mesh, wreck.scanned_rim(shape.wheel_radius), at(shape.track, rear, shape.wheel_radius, rz=90))


def _interior(mesh):
    """Only what still shows through the openings from outside: floor, bulkheads, dash, wheel and one seat."""
    shape = SALOON
    cowl = shape.doors["front_left"][1]
    half = shape.half_width(0.0) - 0.075
    rear_seat = shape.wheel_ys[1] - 0.45
    parts.floor_pan(mesh, cowl - 0.05, rear_seat + 0.22, half, FLOOR, seed=5.0)
    parts.floor_pan(mesh, rear_seat + 0.22, shape.rear - 0.12, half - 0.14, FLOOR + 0.19, seed=8.0, holes=0.14)
    parts.bulkhead(mesh, cowl - 0.05, half, FLOOR, shape.deck(cowl - 0.05) - 0.07, seed=6.0)
    for side in (-1, 1):
        for wheel in shape.wheel_ys:
            parts.wheel_well(mesh, wheel, side, shape.half_width(wheel), shape.arch_radius - 0.005,
                             shape.wheel_radius)
    parts.dashboard(mesh, cowl + 0.01, half, shape.deck(cowl) - 0.05)
    parts.steering_wheel(mesh, (-0.36, cowl + 0.34, shape.belt(cowl) - 0.01),
                         column_to=(-0.36, cowl + 0.05, shape.belt(cowl) - 0.16))
    parts.seat(mesh, -0.36, cowl + 0.72, FLOOR, seed=4, scraps=0)


def _vine(mesh, path):
    """A woody stem through `path` with leaves all along it."""
    bent_tube(mesh, path, 0.012, "Olive", bend_radius=0.1, sides=4)
    rng = random.Random(f"vine {path[0][0]:.2f} {path[0][1]:.2f}")
    for start, end in zip(path, path[1:]):
        for _ in range(int((end - start).length * LEAVES_PER_METRE)):
            out = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.3, 0.8))).normalized()
            spot = start.lerp(end, rng.random()) + out * 0.05
            stone_ruin.leaf(mesh, spot, out, rng.uniform(0.06, 0.12), rng.choice(("Olive", "Olive", "Moss")))


def _car():
    shape = SALOON
    fate = _fate()
    car = new_mesh()
    wreck.body(car, shape, fate, wreck.car_ends(shape))
    wreck.front_face(car, shape, fate)
    _interior(car)
    parts.engine_bay(car, shape, engine=False)
    underside(car, shape)
    wreck.bumpers(car, shape, 0.47)
    parts.mirror(car, -0.8, -0.62, 0.93, -1)
    _wheels(car)
    return car


def _lie_down(car):
    """(the car on its side over the origin, the matrix that put it there)."""
    turn = at(ry=ROLL, rx=2.0)
    low, high = bounds(wreck.settled(car, turn))
    place = at(x=-(low.x + high.x) / 2, z=-low.z - BEDDED) @ turn
    return wreck.settled(car, place), place


def _growth(soil, place):
    """Grass and creepers rooted in the drift, led out through the openings of the lying car."""
    low, high = bounds(soil)
    stone_ruin.rng.seed("rolled growth")
    screens = [(place @ Vector(point)).to_2d() for point in SCREEN_TUFTS]
    ground.tufts(soil, [(p.x, p.y) for p in screens], "rolled screens", blades=(9, 14), height=(0.55, 0.95))
    ledges = [place @ Vector(point) for point in LEDGE_TUFTS]
    ground.tufts_at(soil, ledges, "rolled ledges", blades=(10, 15), height=(0.22, 0.46))
    spots = ground.around(0.8, (high.y - low.y) / 2 - 0.55, 50, "rolled")
    ground.tufts(soil, spots, "rolled", blades=(6, 11), height=(0.14, 0.42))
    for path in CREEPERS:
        _vine(soil, [place @ Vector(point) for point in path])


def rolled():
    mesh, place = _lie_down(_car())
    soil = new_mesh()
    drift(soil, mesh)
    _growth(soil, place)
    merge(mesh, soil)
    ground.moss(mesh, ((-0.2, 1.6, 0.16), (0.1, -0.2, 0.14), (-0.3, -1.3, 0.1)), "rolled")
    return mesh
