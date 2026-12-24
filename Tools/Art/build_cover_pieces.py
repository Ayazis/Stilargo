"""Builds the ruined cover pieces that stand at every cover point (docs/city-visual-upgrade-plan.md, step 2).

`CoverKerbStone`, `CoverWallStub`, `CoverRubbleHeap`, `CoverSunkenBlock`, `CoverSoilBank` and `CoverToppledPost`:
each about 1.2 m along x and 0.45-0.6 m high, origin on the ground in its middle, running SINK below it so a slight
tilt leaves no gap. Each is one mass, its gaps filled with soil and no loose bits round it, so that it still reads
as cover from the RTS camera.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_cover_pieces.py -- [--preview <folder>] [--no-export]
"""
import math
import sys
from pathlib import Path

from mathutils import Vector, noise

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit  # noqa: E402
import cover_pieces_preview  # noqa: E402
from kit import ground_piece, loose_stone, turf  # noqa: E402
from kit.loose_stone import BROKEN, DRESSED, Bar, Wear, placement  # noqa: E402
from kit.rubble import Mound  # noqa: E402

rng = canal_kit.rng
SEED = 71
SINK = 0.09
LARGEST = (1.3, 0.6, 0.6)  # along x, across and above ground: what a cover point has room for
# Stones carry dark moss: bright grass on them breaks a piece up into specks at the RTS camera's distance.
STONE, SOIL, GRASS, MOSS = ground_piece.RUIN_STONE, "Soil", "Grass", "Moss"
FILL_RINGS = 2
WALL_STONE = Wear(chip=(0.015, 0.05), jitter=0.028, belly=0.032, broken_corners=2, broken_share=(0.3, 0.6))


def block(mesh, size, centre, turn=(0.0, 0.0, 0.0), slot=STONE, wear=DRESSED):
    """A worn block; turn in degrees about x, y and z."""
    matrix = placement(centre, [math.radians(a) for a in turn])
    loose_stone.worn_block(mesh, size, matrix, slot, rng, wear)


def chunk(mesh, size, centre, slot=STONE):
    turn = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(0.0, math.tau))
    loose_stone.chunk(mesh, size, placement(centre, turn), slot, rng)


def fill_with_soil(mesh, mound):
    """Earth that has washed in between and under the stones: it closes their gaps into one silhouette."""
    turf.earth_mound(mesh, mound, lambda middle, rise: SOIL, rings=FILL_RINGS)


def build_kerb_stone(mesh):
    kerb = ((-0.14, -0.2), (0.14, -0.2), (0.14, 0.16), (0.1, 0.2), (-0.04, 0.2), (-0.14, 0.11))
    fill_with_soil(mesh, Mound((-0.02, 0.01, 0.0), (0.57, 0.25), 0.22))
    block(mesh, (0.38, 0.42, 0.38), (0.34, 0.03, 0.09), (0, -10, 14), wear=BROKEN)
    loose_stone.worn_bar(mesh, ((-0.6, -0.05, 0.08), (-0.14, -0.03, 0.21), (0.46, -0.01, 0.35)),
                         Bar(kerb, ragged=(0.035, 0.05), roll=math.radians(-12)), STONE, rng)
    loose_stone.worn_bar(mesh, ((-0.46, 0.13, 0.08), (0.14, 0.11, 0.15)),
                         Bar(kerb, ragged=(0.05, 0.05), roll=math.radians(68)), STONE, rng)
    chunk(mesh, (0.24, 0.2, 0.18), (0.08, -0.14, 0.06))
    turf.moss_cushions(mesh, ((-0.2, -0.03, 0.09), (0.34, 0.0, 0.08)), MOSS, rng)
    turf.grass_tufts(mesh, ((-0.42, -0.15, 6, 0.17), (0.28, -0.17, 7, 0.19), (-0.1, 0.19, 6, 0.16)), MOSS, rng)

def build_wall_stub(mesh):
    # (start x, end x, bottom, top) of each stone: rough courses, the break stepping down to one end.
    stones = ((-0.61, -0.31, -SINK, 0.21), (-0.31, 0.19, -SINK, 0.16), (0.19, 0.61, -SINK, 0.2),
              (-0.59, -0.13, 0.2, 0.37), (-0.14, 0.42, 0.15, 0.33),
              (-0.57, -0.34, 0.36, 0.49), (-0.35, -0.08, 0.36, 0.53))
    fill_with_soil(mesh, Mound((0.0, 0.0, 0.0), (0.6, 0.26), 0.17))
    for start, end, bottom, top in stones:
        size = (end - start, rng.uniform(0.34, 0.4), top - bottom)
        centre = ((start + end) / 2, rng.uniform(-0.025, 0.025), (bottom + top) / 2)
        turn = (rng.uniform(-3, 3), rng.uniform(-3, 3), rng.uniform(-6, 6))
        block(mesh, size, centre, turn, wear=WALL_STONE)
    block(mesh, (0.26, 0.2, 0.15), (-0.02, 0.01, 0.39), (8, 24, 20), wear=BROKEN)
    block(mesh, (0.32, 0.24, 0.2), (0.4, -0.12, 0.08), (14, 20, 28), wear=BROKEN)
    turf.moss_cushions(mesh, ((-0.4, 0.0, 0.11), (0.24, -0.02, 0.12)), MOSS, rng)
    turf.grass_tufts(mesh, ((-0.48, -0.18, 6, 0.18), (-0.06, -0.19, 5, 0.15), (-0.3, 0.19, 5, 0.19)), MOSS, rng)

def build_rubble_heap(mesh):
    fill_with_soil(mesh, Mound((0.0, 0.0, 0.0), (0.58, 0.27), 0.31))
    block(mesh, (0.68, 0.4, 0.18), (-0.1, 0.02, 0.33), (8, -23, 10), wear=BROKEN)
    block(mesh, (0.38, 0.32, 0.3), (0.21, -0.03, 0.23), (-12, 18, -30), wear=BROKEN)
    block(mesh, (0.32, 0.28, 0.25), (-0.3, -0.07, 0.14), (16, 8, 40), wear=BROKEN)
    for size, centre in (((0.28, 0.23, 0.21), (0.03, -0.13, 0.18)), ((0.3, 0.24, 0.2), (0.4, -0.02, 0.09)),
                         ((0.28, 0.24, 0.19), (-0.43, 0.04, 0.08)), ((0.3, 0.24, 0.2), (0.1, 0.13, 0.19))):
        chunk(mesh, size, centre)
    turf.moss_cushions(mesh, ((-0.02, 0.05, 0.1), (0.3, 0.07, 0.1), (-0.36, 0.1, 0.11)), MOSS, rng)

def build_sunken_block(mesh):
    fill_with_soil(mesh, Mound((0.0, 0.0, 0.0), (0.58, 0.26), 0.23))
    tilt = (-9, 17, 6)
    block(mesh, (0.8, 0.37, 0.4), (-0.13, 0.0, 0.09), tilt, STONE,
          Wear(chip=(0.02, 0.05), jitter=0.022, broken_corners=2, broken_share=(0.4, 0.75)))
    # The projecting course of a fallen dressing: a step in the outline no brick has.
    block(mesh, (0.64, 0.43, 0.09), (-0.125, -0.025, 0.32), tilt, STONE,
          Wear(chip=(0.012, 0.03), broken_corners=2, broken_share=(0.6, 1.0)))
    block(mesh, (0.34, 0.3, 0.3), (0.35, 0.02, 0.09), (10, -26, -24), wear=BROKEN)
    turf.moss_cushions(mesh, ((-0.3, 0.05, 0.11), (0.37, 0.03, 0.1)), MOSS, rng)
    turf.grass_tufts(mesh, ((-0.48, -0.14, 7, 0.2), (-0.2, -0.2, 6, 0.17), (-0.32, 0.19, 7, 0.19),
                            (0.24, 0.18, 6, 0.18)), MOSS, rng)

def turf_or_soil(soil_below):
    """Turf on top, bare earth low down and in ragged patches."""
    def slot_at(middle, rise):
        return GRASS if rise + 0.6 * noise.noise(middle * 4.3) > soil_below else SOIL
    return slot_at


def build_soil_bank(mesh):
    turf.earth_mound(mesh, Mound((-0.12, 0.02, 0.0), (0.47, 0.25), 0.43), turf_or_soil(0.42), rings=4, segments=14)
    turf.earth_mound(mesh, Mound((0.27, -0.02, 0.0), (0.34, 0.22), 0.31), turf_or_soil(0.42), segments=11)
    for size, centre in (((0.48, 0.24, 0.26), (0.05, -0.15, 0.14)), ((0.3, 0.22, 0.22), (0.42, -0.04, 0.11)),
                         ((0.32, 0.22, 0.2), (-0.36, -0.11, 0.09)), ((0.34, 0.2, 0.2), (-0.12, 0.14, 0.18))):
        block(mesh, size, centre, (rng.uniform(-15, 15), rng.uniform(-15, 15), rng.uniform(-30, 30)), wear=BROKEN)
    turf.grass_tufts(mesh, ((-0.3, 0.0, 6, 0.2), (-0.1, 0.05, 7, 0.17), (0.05, -0.04, 6, 0.15),
                            (0.26, 0.0, 6, 0.19), (-0.44, 0.04, 6, 0.19), (-0.22, 0.15, 5, 0.17),
                            (0.17, 0.12, 4, 0.15)), GRASS, rng)

def build_toppled_post(mesh):
    shaft = loose_stone.chamfered_square(0.3, 0.05)
    # Soil has banked up under the leaning shaft: without it the post is two thin strokes from above.
    fill_with_soil(mesh, Mound((0.04, -0.01, 0.0), (0.54, 0.24), 0.24))
    # The stump still stands on its base; the shaft has broken off and leans from it to the ground.
    block(mesh, (0.44, 0.46, 0.2), (-0.4, 0.0, 0.0), (0, 0, 6))
    loose_stone.worn_bar(mesh, ((-0.41, 0.0, 0.05), (-0.4, 0.0, 0.47)),
                         Bar(loose_stone.chamfered_square(0.33, 0.055), ragged=(0.0, 0.07)), STONE, rng)
    foot, head = Vector((-0.27, -0.01, 0.41)), Vector((0.37, -0.05, 0.14))
    loose_stone.worn_bar(mesh, (foot, foot.lerp(head, 0.5), head), Bar(shaft, ragged=(0.065, 0.0),
                         roll=math.radians(10)), STONE, rng)
    along = (head - foot).normalized()
    collar = Bar(loose_stone.chamfered_square(0.39, 0.06), roll=math.radians(10))
    loose_stone.worn_bar(mesh, (head, head + along * 0.11), collar, STONE, rng)
    cap = Bar(loose_stone.chamfered_square(0.28, 0.06), roll=math.radians(10))
    loose_stone.worn_bar(mesh, (head + along * 0.1, head + along * 0.17), cap, STONE, rng)
    chunk(mesh, (0.28, 0.22, 0.2), (-0.14, -0.08, 0.08))
    turf.moss_cushions(mesh, ((-0.4, 0.02, 0.09), (-0.02, -0.03, 0.09), (0.41, -0.05, 0.09)), MOSS, rng)
    turf.grass_tufts(mesh, ((-0.54, 0.14, 7, 0.21), (-0.2, -0.19, 5, 0.17), (0.14, -0.18, 6, 0.17),
                            (0.14, 0.17, 6, 0.19)), MOSS, rng)

PIECES = {
    "CoverKerbStone": build_kerb_stone,
    "CoverWallStub": build_wall_stub,
    "CoverRubbleHeap": build_rubble_heap,
    "CoverSunkenBlock": build_sunken_block,
    "CoverSoilBank": build_soil_bank,
    "CoverToppledPost": build_toppled_post,
}


def build_piece(name):
    rng.seed(f"{SEED}:{name}")
    mesh = canal_kit.Mesh()
    PIECES[name](mesh)
    fit_to_room(mesh)
    return ground_piece.finish(mesh, name)


def fit_to_room(mesh):
    """Draws a piece that outgrew LARGEST (grass and belly stick out past the stones) back inside it."""
    verts = mesh.bm.verts
    extents = [max(v.co[axis] for v in verts) - min(v.co[axis] for v in verts) for axis in (0, 1)]
    extents.append(max(v.co.z for v in verts))
    factors = [min(1.0, largest / extent) for largest, extent in zip(LARGEST, extents)]
    for vert in verts:
        vert.co = Vector([vert.co[axis] * factors[axis] for axis in range(3)])


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--preview" in args:
        ground_piece.new_scene()
        cover_pieces_preview.render([build_piece(name) for name in PIECES], args[args.index("--preview") + 1])
    if "--no-export" not in args:
        for name in PIECES:
            ground_piece.export(name, build_piece)


main()
