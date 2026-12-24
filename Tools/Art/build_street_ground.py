"""Builds the half-buried kerbs between the street cobbles and the lawns (docs/city-visual-upgrade-plan.md, step 3a).

`KerbWorn`, `KerbSunken`, `KerbBroken` and `KerbBuried`: each exactly 2 m along x, origin on the ground in the middle
of the kerb, the street and its gutter towards -y (Unity +Z) and the lawn towards +y. They are laid end to end.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_street_ground.py -- [--preview <folder>] [--no-export]
"""
import math
import sys
from pathlib import Path

from mathutils import noise

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit  # noqa: E402
import street_ground_preview  # noqa: E402
from kit import ground_piece, kerb, loose_stone, turf  # noqa: E402

rng = canal_kit.rng
SEED = 83
STONE, SOIL, GRASS = ground_piece.RUIN_STONE, "Soil", "Grass"
JOINT = 0.03
STRAY = 0.012  # metres each end of a stone stands off the line
SETTLE = 0.018
SETT_NEAR_KERB = -0.11


def lay_stone(mesh, start, end, y=(0.0, 0.0), sink=(0.0, 0.0), roll=0.0):
    """A kerbstone from x `start` to `end`, half a joint short at both; y, sink and roll (degrees) move it."""
    ends = [(x, offset + rng.uniform(-STRAY, STRAY), -depth - rng.uniform(0.0, SETTLE))
            for x, offset, depth in zip((start + JOINT / 2, end - JOINT / 2), y, sink)]
    kerb.kerb_stone(mesh, ends, STONE, rng, math.radians(roll))


def lay_gutter(mesh, stretches):
    """The setts still left in the gutter, each over its (x from, x to); washed-out ones leave holes."""
    for left, right in stretches:
        near = SETT_NEAR_KERB + rng.uniform(-0.025, 0.01)
        far = near - rng.uniform(0.11, 0.22)
        kerb.sett(mesh, ((left, right), (far, near)), rng.uniform(0.01, 0.019), STONE, rng)


def turf_or_soil(bare_before, patchiness=0.08):
    """Bare earth along the stones, turf from there into the lawn, with a ragged line between."""
    def slot_at(middle):
        return GRASS if middle.y + patchiness * noise.noise(middle * 5.1) > bare_before else SOIL
    return slot_at


def lay_soil(mesh, stations, seed, bare_before=0.07):
    kerb.soil_strip(mesh, stations, seed, turf_or_soil(bare_before))


def even_stations(*covers):
    """(x, cover) stations spread evenly from end to end."""
    step = 2 * kerb.HALF_LENGTH / (len(covers) - 1)
    return [(-kerb.HALF_LENGTH + step * index, cover) for index, cover in enumerate(covers)]


def build_worn(mesh):
    lay_stone(mesh, -1.0, -0.42)
    lay_stone(mesh, -0.42, 0.04, sink=(0.006, 0.02))
    lay_stone(mesh, 0.04, 0.55, y=(-0.055, 0.0), sink=(0.0, 0.012), roll=-8)
    lay_stone(mesh, 0.55, 1.0)
    lay_gutter(mesh, ((-0.97, -0.66), (-0.61, -0.42), (-0.2, 0.22), (0.6, 0.95)))
    lay_soil(mesh, even_stations(0.0, 0.2, 0.0, 0.1, 0.0, 0.25, 0.0), 1.7)
    turf.moss_cushions(mesh, ((-0.34, 0.07, 0.11),), GRASS, rng)
    turf.grass_tufts(mesh, ((-0.68, 0.14, 3, 0.07), (-0.14, 0.12, 4, 0.065), (0.46, 0.14, 3, 0.07)), GRASS, rng)


def build_sunken(mesh):
    lay_stone(mesh, -1.0, -0.52)
    lay_stone(mesh, -0.52, -0.01, y=(0.0, -0.03), sink=(0.0, 0.055), roll=18)
    lay_stone(mesh, -0.01, 0.5, y=(-0.025, 0.012), sink=(0.05, 0.025), roll=-22)
    lay_stone(mesh, 0.5, 1.0, sink=(0.025, 0.0), roll=6)
    lay_gutter(mesh, ((-0.96, -0.62), (-0.55, -0.34), (0.2, 0.52), (0.62, 0.94)))
    lay_soil(mesh, even_stations(0.0, 0.0, 0.1, 0.15, 0.1, 0.0, 0.0), 4.1)
    turf.moss_cushions(mesh, ((0.08, 0.04, 0.11),), GRASS, rng)
    turf.grass_tufts(mesh, ((-0.63, 0.14, 3, 0.07), (-0.05, 0.08, 4, 0.065), (0.66, 0.15, 3, 0.07)), GRASS, rng)


def build_broken(mesh):
    lay_stone(mesh, -1.0, -0.5)
    # The next stone is gone. The one after it has split and its halves have parted and tipped.
    lay_stone(mesh, 0.01, 0.28, y=(0.0, -0.045), sink=(0.0, 0.035), roll=-12)
    lay_stone(mesh, 0.31, 0.58, y=(0.015, 0.035), sink=(0.055, 0.005), roll=18)
    lay_stone(mesh, 0.58, 1.0)
    lay_gutter(mesh, ((-0.95, -0.56), (0.12, 0.42), (0.66, 0.97)))
    lay_soil(mesh, even_stations(0.0, 0.0, 0.0, 0.0, 0.0, 0.1, 0.0), 6.3, bare_before=0.1)
    for size, centre in (((0.17, 0.13, 0.11), (-0.33, -0.02, 0.035)), ((0.1, 0.11, 0.08), (-0.14, -0.15, 0.015))):
        turn = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4), rng.uniform(0.0, math.tau))
        loose_stone.chunk(mesh, size, loose_stone.placement(centre, turn), STONE, rng, points=7)
    turf.grass_tufts(mesh, ((-0.66, 0.15, 3, 0.07), (-0.2, 0.05, 4, 0.065), (0.72, 0.15, 3, 0.065)), GRASS, rng)


def build_buried(mesh):
    lay_stone(mesh, -1.0, -0.47, sink=(0.0, 0.02))
    lay_stone(mesh, -0.47, 0.03, sink=(0.015, 0.0), roll=-6)
    lay_stone(mesh, 0.03, 0.54, sink=(0.0, 0.015), roll=4)
    lay_stone(mesh, 0.54, 1.0, sink=(0.02, 0.0))
    lay_gutter(mesh, ((-0.94, -0.7), (-0.3, -0.02), (0.4, 0.62)))
    # Full cover but for two places where the soil has washed thin and the stone shows.
    covers = ((-1.0, 0.0), (-0.8, 0.9), (-0.55, 1.05), (-0.34, 0.15), (-0.12, 0.95), (0.14, 1.1), (0.36, 0.2),
              (0.58, 1.0), (0.8, 0.85), (1.0, 0.0))
    # Turf has taken the whole ridge but its washed front.
    lay_soil(mesh, covers, 8.9, bare_before=-0.085)
    turf.grass_tufts(mesh, ((-0.62, 0.19, 3, 0.035), (0.08, 0.21, 3, 0.035), (0.62, 0.19, 3, 0.035)), GRASS, rng)


PIECES = {
    "KerbWorn": build_worn,
    "KerbSunken": build_sunken,
    "KerbBroken": build_broken,
    "KerbBuried": build_buried,
}


def build_piece(name):
    rng.seed(f"{SEED}:{name}")
    mesh = canal_kit.Mesh()
    PIECES[name](mesh)
    return ground_piece.finish(mesh, name)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--preview" in args:
        ground_piece.new_scene()
        street_ground_preview.render([build_piece(name) for name in PIECES], args[args.index("--preview") + 1])
    if "--no-export" not in args:
        for name in PIECES:
            ground_piece.export(name, build_piece)


main()
