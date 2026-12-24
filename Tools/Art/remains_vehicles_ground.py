"""What a century puts round and through a wreck: soil banks at the wheels and sills, grass, weeds and moss."""
import math
import random

import bpy
from mathutils import Matrix, Vector

from kit import aged_scan, stone_ruin
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh
from remains_street_moves import decimated, merge
from remains_wild_plants import _show, register_plant_slot

stone_ruin.BLADES = ("Moss", "Olive", "Olive", "Olive")  # duller than a ruin's reeds: it stands by dark rust


def soil(mesh, spots, seed, reach=0.2):
    """`spots` are (x, y, width, depth, height): a low bank of earth and moss at each."""
    for k, (x, y, width, depth, height) in enumerate(spots):
        foot_bank(mesh, (width, depth), f"{seed} {k}", reach=reach, height=height, centre=(x, y))


WEED_SLOT = "WeedPatch"  # the wild package's painted card sheet, shared to save texture memory
WEED_PARTS = tuple(f"weed_plant_02_{letter}_LOD0" for letter in "abcde")
WEED_TRIANGLES = 420
_weed_pieces = []


def _load_weeds():
    slot = register_plant_slot(WEED_SLOT)
    for part in WEED_PARTS:
        loaded, _ = aged_scan.load_scan("weed_plant_02", [part])
        matrix, _ = aged_scan._placement(loaded, aged_scan.Scanned("weed_plant_02"))
        (bm, materials), = loaded
        data = aged_scan._scan_data(bm, [slot] * len(materials), matrix)
        piece = new_mesh()
        piece.bm.from_mesh(data)
        bpy.data.meshes.remove(data)
        bm.free()
        _weed_pieces.append(decimated(piece, WEED_TRIANGLES))
    _show(slot)


def tufts(mesh, spots, seed, blades=(9, 15), height=(0.18, 0.46)):
    """Grass at (x, y) spots rooted on the ground, whatever stands above: it grows up through floors and bonnets."""
    stone_ruin.rng.seed(f"tufts {seed}")
    apart = new_mesh()
    stone_ruin.grass(apart, [(x, y, 0.02) for x, y in spots], blades=blades, height=height)
    merge(mesh, apart)


def tufts_at(mesh, roots, seed, blades=(9, 15), height=(0.18, 0.46)):
    """Grass rooted at exact points, wherever dirt has lodged above the ground."""
    stone_ruin.rng.seed(f"tufts {seed}")
    stone_ruin.grass(mesh, [tuple(root) for root in roots], blades=blades, height=height)


def weeds(mesh, spots, seed):
    """Scanned weeds at (x, y, scale) spots."""
    if not _weed_pieces or not _weed_pieces[0].bm.is_valid:
        _weed_pieces.clear()
        _load_weeds()
    rng = random.Random(f"weeds {seed}")
    for x, y, scale in spots:
        piece = rng.choice(_weed_pieces)
        merge(mesh, piece, at(x, y, 0.02, rz=rng.uniform(0.0, 360.0)) @ Matrix.Scale(scale, 4))


def moss(mesh, spots, seed):
    """Cushions on whatever is highest at each (x, y, radius)."""
    stone_ruin.rng.seed(f"moss {seed}")
    rng = random.Random(f"moss {seed}")
    scattered = []
    for x, y, radius in spots:
        for _ in range(5):
            scattered.append((x + rng.uniform(-radius, radius), y + rng.uniform(-radius, radius),
                              radius * rng.uniform(0.2, 0.55)))
    stone_ruin.moss(mesh, scattered)


def around(half_width, half_length, count, seed, reach=0.28):
    """Spots unevenly spaced round a rectangle, gathered in clumps as grass grows."""
    rng = random.Random(f"around {seed}")
    spots = []
    while len(spots) < count:
        angle = rng.uniform(0.0, math.tau)
        c, s = math.cos(angle), math.sin(angle)
        squarish = (abs(c) ** 4 + abs(s) ** 4) ** -0.25
        middle = Vector((c * squarish * half_width, s * squarish * half_length))
        for _ in range(rng.randint(2, 4)):
            spots.append((middle.x + rng.uniform(-0.08, reach) * c + rng.uniform(-0.12, 0.12),
                          middle.y + rng.uniform(-0.08, reach) * s + rng.uniform(-0.12, 0.12)))
    return spots[:count]
