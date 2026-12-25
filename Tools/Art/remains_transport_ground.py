"""What grows round and in the transport wrecks, and where birds may sit on them."""
import random

import remains_vehicles_ground as ground
from kit.props import at, new_mesh
from remains_street_moves import merge


def surround(mesh, half_width, half_length, seed, grass=60, weeds=6, centre=(0.0, 0.0), banks=()):
    """Small drifts of earth at the corners, grass round the outline and a few weeds against the sides."""
    x0, y0 = centre
    corners = [(x0 + side * half_width * 0.66, y0 + end * half_length * 0.62, half_width * 0.3, half_length * 0.22,
                0.07) for side in (-1, 1) for end in (-1, 1)]
    ground.soil(mesh, (*corners, *banks), seed, reach=0.16)
    spots = ground.around(half_width - 0.08, half_length, grass, seed, reach=0.2)
    ground.tufts(mesh, [(x + x0, y + y0) for x, y in spots], seed, blades=(6, 11), height=(0.12, 0.36))
    rng = random.Random(f"surround {seed}")
    plants = []
    for k in range(weeds):
        y = y0 - half_length + 2 * half_length * (k + rng.random()) / weeds
        plants.append((x0 + rng.choice((-1, 1)) * (half_width - rng.uniform(0.05, 0.3)), y, rng.uniform(1.6, 2.6)))
    ground.weeds(mesh, plants, seed)


def grass_round(mesh, half_width, half_length, count, seed):
    """Grass alone, for things too small to have gathered earth."""
    spots = ground.around(half_width - 0.08, half_length, count, seed, reach=0.14)
    ground.tufts(mesh, spots, seed, blades=(5, 9), height=(0.1, 0.28))


def inside(mesh, spots, floor, seed, height=(0.25, 0.6), scale=(1.8, 2.8)):
    """Fern-like weeds and grass that found dirt on a floor `floor` metres up; `spots` are (x, y)."""
    rng = random.Random(f"inside {seed}")
    grown = new_mesh()
    ground.weeds(grown, [(x, y, rng.uniform(*scale)) for x, y in spots], seed)
    ground.tufts(grown, [(x + 0.15, y - 0.1) for x, y in spots], seed, blades=(8, 13), height=height)
    merge(mesh, grown, at(z=floor))


def perches(mesh, name, spots):
    """Prints the highest point of the finished model near each (x, y)."""
    found = []
    for x, y in spots:
        near = [v.co for v in mesh.bm.verts if abs(v.co.x - x) < 0.18 and abs(v.co.y - y) < 0.18]
        top = max(near, key=lambda co: co.z)
        found.append(f"({top.x:.2f}, {top.y:.2f}, {top.z:.2f})")
    print(f"PERCH {name}: {' '.join(found)}", flush=True)
