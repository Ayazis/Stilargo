"""Builds the stone remains strewn through the abandoned town: overgrown rubble mounds, broken garden walls, a fallen
chimney and column, orphaned front steps and cracked planters.

`RubbleMoundA`-`D` (1.5, 2.5, 4 and 6 m across), `GardenWallGap`, `GardenWallFallen` (2 m, as GardenWall),
`ChimneyFallen`, `ColumnBroken`, `StepsOrphaned`, `PlanterBroken`, `PotsBroken`.
Exported to Assets/_Project/Art/Models/Remains/Stone/<Name>.fbx, pivot at the floor centre, front towards -Y, metres.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_remains_stone.py -- [--piece RubbleMoundA] [--preview <folder>]
"""
import math
import sys
from pathlib import Path

import bmesh
from mathutils import Matrix, Vector, noise

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit  # noqa: E402
from kit import scan_props, stone_ruin as ruin, turf  # noqa: E402
from kit.loose_stone import Wear  # noqa: E402
from kit.stone_ruin import RUIN, SOIL, STONE, STONE_DARK, STONE_GRIME, rng  # noqa: E402
from remains_debris_relaid import build_chimney, build_wall_fallen  # noqa: E402
from remains_debris_slots import with_merged_exports  # noqa: E402

SEED = 91
MODEL_FOLDER = canal_kit.MODEL_ROOT / "Remains" / "Stone"
SCAN_FOLDER = canal_kit.MODEL_ROOT / "Scanned"
FLAT_DISSOLVE = math.radians(9)
LARGE, SMALL = 8, 5  # material slots a model may keep
SMALL_PIECES = ("RubbleMoundA", "PlanterBroken", "PotsBroken")


def on_mound(body, reach=0.9):
    """A random plan point on a mound."""
    angle = rng.uniform(0.0, math.tau)
    r = math.sqrt(rng.random()) * reach * body.reach(angle)
    return (body.centre.x + r * math.cos(angle) * body.radii[0], body.centre.y + r * math.sin(angle) * body.radii[1])


def settle(mesh, body, count, sizes, sink=0.4, tilt=28.0, reach=0.85):
    """Stones bedded at all angles into what is there; sizes: smallest and largest length."""
    surface = turf.Surface(mesh)
    for _ in range(count):
        x, y = on_mound(body, reach)
        side = rng.uniform(*sizes)
        size = (side, side * rng.uniform(0.55, 0.85), side * rng.uniform(0.35, 0.65))
        centre = (x, y, surface.height_at(x, y) + size[2] * (0.5 - sink))
        turn = (rng.uniform(-tilt, tilt), rng.uniform(-tilt, tilt), rng.uniform(0, 360))
        if rng.random() < 0.6:
            ruin.block(mesh, size, centre, turn, rng.choice(ruin.RUBBLE_STONES), ruin.BATTERED)
        else:
            ruin.lump(mesh, size, centre)


def loose_bricks(mesh, body, count):
    surface = turf.Surface(mesh)
    for _ in range(count):
        x, y = on_mound(body, 1.0)
        ruin.brick(mesh, (x, y, surface.height_at(x, y) + 0.012),
                   (rng.uniform(-30, 30), rng.uniform(-30, 30), rng.uniform(0, 360)))


def roof_shards(mesh, body, count):
    surface = turf.Surface(mesh)
    for _ in range(count):
        x, y = on_mound(body, 1.0)
        ruin.block(mesh, (rng.uniform(0.11, 0.24), rng.uniform(0.09, 0.15), 0.022),
                   (x, y, surface.height_at(x, y) + 0.012),
                   (rng.uniform(-35, 35), rng.uniform(-35, 35), rng.uniform(0, 360)),
                   rng.choice(("TileLichen", "TileDark", "RoofTileC")), ruin.WEATHERED)


def overgrow(mesh, body, tufts, weeds, brambles=0, cushions=0):
    """Grass in the gaps and round the foot, weeds and brambles taking root, moss over the stones."""
    ruin.moss(mesh, [(*on_mound(body, 0.95), rng.uniform(0.14, 0.3)) for _ in range(cushions)])
    ruin.grass(mesh, [on_mound(body, 1.0) for _ in range(tufts)], (6, 10), (0.12, 0.28))
    foot = max(body.radii)
    ruin.grass(mesh, ruin.ring_of((0, 0), foot * 0.95, round(foot * 11), 0.14), (5, 9), (0.12, 0.26))
    for _ in range(weeds):
        ruin.weed(mesh, on_mound(body, 0.85), rng.uniform(0.25, 0.5))
    for _ in range(brambles):
        ruin.bramble(mesh, on_mound(body, 0.65), reach=rng.uniform(0.45, 0.8), height=rng.uniform(0.3, 0.55))


def bank_of(mesh, radius, height, detail):
    return ruin.bank(mesh, (0.0, 0.0), (radius, radius * 0.82), height,
                     ruin.mixed_earth(grass_from=0.05, moss_from=0.32), detail)


def build_mound_a(mesh):
    body = bank_of(mesh, 0.66, 0.33, (5, 18))
    settle(mesh, body, 9, (0.26, 0.46), sink=0.45, reach=0.7)
    settle(mesh, body, 16, (0.12, 0.24), sink=0.5, reach=0.95)
    loose_bricks(mesh, body, 10)
    roof_shards(mesh, body, 6)
    ruin.chips(mesh, (0, 0), (0.7, 0.58), 40)
    overgrow(mesh, body, tufts=20, weeds=2, cushions=10)


def build_mound_b(mesh):
    body = bank_of(mesh, 1.1, 0.52, (6, 22))
    settle(mesh, body, 14, (0.34, 0.66), sink=0.48, reach=0.7)
    settle(mesh, body, 30, (0.16, 0.32), sink=0.5)
    ruin.brickwork(mesh, (0.75, 6), (-0.2, -0.25, 0.34), (-24, 9, 17))
    loose_bricks(mesh, body, 22)
    roof_shards(mesh, body, 12)
    ruin.chips(mesh, (0, 0), (1.15, 0.95), 70)
    overgrow(mesh, body, tufts=48, weeds=5, brambles=1, cushions=22)


def build_mound_c(mesh):
    body = bank_of(mesh, 1.8, 0.68, (8, 28))
    fallen_wall(mesh, (1.25, 0.8), (-0.55, 0.2, 0.5), (-42, 6, 24))
    settle(mesh, body, 20, (0.42, 0.8), sink=0.5, reach=0.72)
    settle(mesh, body, 50, (0.18, 0.38), sink=0.5)
    ruin.brickwork(mesh, (0.95, 6), (0.65, -0.7, 0.3), (-32, -8, -28))
    ruin.brickwork(mesh, (0.6, 4), (-0.95, -0.55, 0.3), (-55, 12, 52))
    ruin.iron_bar(mesh, ((0.2, 0.1, 0.3), (0.75, 0.5, 0.95), (1.3, 0.7, 0.9)), 0.022)
    loose_bricks(mesh, body, 36)
    roof_shards(mesh, body, 24)
    ruin.chips(mesh, (0, 0), (1.9, 1.55), 110)
    overgrow(mesh, body, tufts=80, weeds=8, brambles=3, cushions=36)


def build_mound_d(mesh):
    body = bank_of(mesh, 2.65, 0.82, (9, 36))
    fallen_wall(mesh, (1.7, 0.95), (-0.8, 0.45, 0.66), (-36, 5, 18))
    fallen_wall(mesh, (1.2, 0.75), (1.2, -0.35, 0.55), (-48, -10, -52))
    settle(mesh, body, 30, (0.5, 0.95), sink=0.52, reach=0.74)
    settle(mesh, body, 66, (0.22, 0.44), sink=0.5)
    ruin.brickwork(mesh, (1.2, 7), (0.3, -1.3, 0.38), (-30, 6, -8))
    ruin.brickwork(mesh, (0.8, 5), (-1.7, -0.5, 0.32), (-52, -14, 64))
    # Carved dressings: a lintel and a sill, long shapes that read as a house among the lumps.
    ruin.block(mesh, (1.35, 0.26, 0.22), (0.15, -0.55, 0.86), (6, 17, 24), STONE)
    ruin.block(mesh, (1.05, 0.34, 0.14), (-1.35, -1.1, 0.34), (-14, -12, -38), STONE_DARK)
    ruin.iron_bar(mesh, ((0.4, 0.4, 0.6), (1.05, 0.9, 1.2), (1.75, 1.05, 1.12)), 0.028)
    ruin.iron_bar(mesh, ((-0.2, 0.9, 0.5), (-0.5, 1.6, 0.95)), 0.022)
    loose_bricks(mesh, body, 50)
    roof_shards(mesh, body, 36)
    ruin.chips(mesh, (0, 0), (2.8, 2.3), 100)
    overgrow(mesh, body, tufts=130, weeds=12, brambles=5, cushions=60)


def fallen_wall(mesh, size, centre, turn):
    """A stretch of wall that came down in one piece and lies leaning in the heap; size = (length, height)."""
    length, height = size
    mark = ruin.built_so_far(mesh)
    ruin.coursed_run(mesh, (-length / 2, 0), (length / 2, 0), ruin.ragged_top(height * 0.5, height, length),
                     ruin.Masonry(thickness=0.34, course=0.2))
    ruin.moved(mesh, mark, (centre[0], centre[1], centre[2] - height / 2), turn)


def wall_foot(mesh, stretches, side_spread=0.36):
    """Earth, grass and moss gathered along a wall's foot, between the given (x0, x1) along x."""
    for x0, x1 in stretches:
        middle, half = (x0 + x1) / 2, (x1 - x0) / 2
        ruin.bank(mesh, (middle, 0.0), (half * 0.92, side_spread), 0.12, detail=(3, 16))
        spots = [(rng.uniform(x0 + 0.08, x1 - 0.08), side * rng.uniform(0.22, 0.34))
                 for side in (-1, 1) for _ in range(max(1, round((x1 - x0) * 3.5)))]
        ruin.grass(mesh, spots, (5, 10), (0.12, 0.3))


def build_wall_gap(mesh):
    half = ruin.GARDEN_WALL_LENGTH / 2
    ruin.coursed_run(mesh, (-half, 0), (-0.28, 0), lambda s: ruin.GARDEN_WALL_JOINT if s < 0.25 else 1.0 - 1.2 * s,
                     ruin.GARDEN_WALL)
    ruin.coursed_run(mesh, (0.34, 0), (half, 0), lambda s: ruin.GARDEN_WALL_JOINT if s > 0.75 else 0.2 + 0.8 * s,
                     ruin.GARDEN_WALL)
    wall_foot(mesh, ((-half, -0.3), (0.35, half)))
    body = ruin.bank(mesh, (0.03, -0.05), (0.5, 0.6), 0.2)
    settle(mesh, body, 18, (0.13, 0.27), sink=0.3, reach=0.9)
    ruin.chips(mesh, (0.0, -0.2), (0.5, 0.55), 30)
    ruin.moss(mesh, [(x, 0.0, 0.16) for x in (-0.8, -0.45, 0.55, 0.85)])
    ruin.grass(mesh, [on_mound(body) for _ in range(9)])
    ruin.weed(mesh, (0.05, 0.12), 0.45)
    ruin.creeper(mesh, ((-0.92, -0.23, 0.02), (-0.75, -0.24, 0.45), (-0.62, -0.22, 0.7), (-0.5, 0.0, 0.68)))


def lying(centre, yaw, roll=0.0, dip=0.0):
    """A drum on its side: its axis towards yaw, dipping, rolled about itself (degrees)."""
    turn = ruin.placement(centre, (0.0, math.radians(90 + dip), math.radians(yaw)))
    return turn @ ruin.placement((0, 0, 0), (0.0, 0.0, math.radians(roll)))


def build_column(mesh):
    body = ruin.bank(mesh, (0.2, -0.05), (1.3, 0.85), 0.1, detail=(4, 24))
    ruin.block(mesh, (0.78, 0.78, 0.2), (-0.65, 0.12, 0.06), (3, -4, 9), STONE_DARK)
    ruin.block(mesh, (0.64, 0.64, 0.12), (-0.65, 0.12, 0.22), (3, -4, 9), STONE)
    ruin.drum(mesh, 0.26, 0.78, ruin.placement((-0.66, 0.13, 0.26), (math.radians(3), math.radians(-4), 0.3)), ragged=0.1)
    ruin.drum(mesh, 0.245, 0.62, lying((-0.3, -0.42, 0.18), -14, 11, 4))
    ruin.drum(mesh, 0.235, 0.55, lying((0.45, -0.36, 0.14), 12, 37, -3))
    ruin.drum(mesh, 0.225, 0.5, lying((0.55, 0.3, 0.16), 58, 5, 8), ragged=0.03)
    mark = ruin.built_so_far(mesh)
    ruin.block(mesh, (0.62, 0.62, 0.11), (0.0, 0.0, 0.2), slot=STONE)
    ruin.drum(mesh, 0.29, 0.13, ruin.placement((0.0, 0.0, 0.02)))
    ruin.moved(mesh, mark, (1.12, -0.12, 0.08), (58, 14, 31))
    settle(mesh, body, 12, (0.12, 0.26), reach=1.0)
    ruin.chips(mesh, (0.2, 0.0), (1.2, 0.75), 40)
    ruin.moss(mesh, ((-0.66, 0.13, 0.17), (-0.05, -0.45, 0.15), (0.6, 0.35, 0.14), (-0.9, 0.3, 0.14)))
    ruin.grass(mesh, ruin.ring_of((-0.65, 0.12), 0.48, 11))
    ruin.grass(mesh, [on_mound(body, 1.0) for _ in range(26)])
    ruin.creeper(mesh, ((-0.66, -0.18, 0.05), (-0.45, -0.1, 0.45), (-0.5, 0.18, 0.75), (-0.68, 0.33, 0.98)))
    ruin.weed(mesh, (0.1, 0.02), 0.38)


STEP_WIDTH, STEP_RISE, STEP_GOING = 1.6, 0.17, 0.32


STEP_WEAR = Wear(chip=(0.008, 0.02), jitter=0.008, belly=0.008, broken_corners=1, broken_share=(0.25, 0.6))


def build_steps(mesh):
    """Three worn steps and the foot of a doorway, climbing from -Y to a door that is no longer there."""
    for step, widths in enumerate(((0.62, 0.98), (0.92, 0.68), (0.5, 0.58, 0.52))):
        y = -0.46 + step * STEP_GOING
        top = STEP_RISE * (step + 1)
        x = -STEP_WIDTH / 2
        for width in widths:
            sag = -0.03 if abs(x + width / 2) < 0.35 else 0.0
            ruin.block(mesh, (width - 0.025, STEP_GOING + 0.05, STEP_RISE),
                       (x + width / 2, y + rng.uniform(-0.015, 0.015), top - STEP_RISE / 2 + sag),
                       (rng.uniform(-2, 2), rng.uniform(-3, 3), rng.uniform(-2.5, 2.5)),
                       rng.choice((STONE, STONE, STONE_DARK)), STEP_WEAR)
            x += width
        ruin.bank(mesh, (0.0, y + 0.06), (0.74, 0.12), STEP_RISE * step + 0.06, lambda middle, rise: SOIL, (2, 14))
    for x, height in ((-0.66, 0.98), (0.66, 0.66)):
        ruin.coursed_run(mesh, (x - 0.18, 0.4), (x + 0.18, 0.4), ruin.ragged_top(height * 0.8, height, x, 1.5),
                         ruin.Masonry(thickness=0.28, course=0.16, lengths=(0.2, 0.36), slots=(RUIN, STONE_GRIME)))
    body = ruin.bank(mesh, (0.0, 0.6), (1.05, 0.34), 0.24, detail=(4, 22))
    settle(mesh, body, 8, (0.12, 0.24), reach=1.0)
    loose_bricks(mesh, body, 14)
    for x in (-0.92, 0.92):
        ruin.bank(mesh, (x, -0.02), (0.24, 0.5), 0.13, detail=(3, 14))
    ruin.chips(mesh, (0.0, -0.52), (0.95, 0.22), 20)
    ruin.moss(mesh, [(x, y, 0.13) for x, y in ((-0.62, -0.44), (0.58, -0.14), (-0.4, 0.2), (0.66, 0.4), (-0.66, 0.4))])
    ruin.grass(mesh, [(side * rng.uniform(0.82, 1.1), rng.uniform(-0.55, 0.6)) for side in (-1, 1) for _ in range(13)])
    ruin.grass(mesh, [(rng.uniform(-0.9, 0.9), rng.uniform(0.55, 0.88)) for _ in range(12)])
    ruin.grass(mesh, [(rng.uniform(-0.7, 0.7), y) for y in (-0.62, -0.3, 0.02) for _ in range(3)], (3, 6), (0.05, 0.12))
    ruin.weed(mesh, (0.2, 0.62), 0.45)
    ruin.weed(mesh, (-0.92, -0.3), 0.3)


def load_scan(name, scale, dissolve=FLAT_DISSOLVE):
    """A scanned prop as one thinned bmesh, standing on the floor. Its UVs go unused: it takes a canal slot."""
    part = scan_props.merged(scan_props.load(SCAN_FOLDER / name / f"{name}.fbx"))
    bmesh.ops.remove_doubles(part, verts=list(part.verts), dist=0.0005)
    if dissolve:
        bmesh.ops.dissolve_limit(part, angle_limit=dissolve, verts=list(part.verts), edges=list(part.edges))
    for face in part.faces:
        face.smooth = False
    scan_props.transform(part, Matrix.Scale(scale, 4))
    scan_props.stand_on_floor(part)
    return part


def fall_outwards(verts, pivot, axis, degrees):
    turn = Matrix.Rotation(math.radians(degrees), 3, axis)
    for vert in verts:
        vert.co = pivot + turn @ (vert.co - pivot)


def build_planter(mesh):
    """A rotten planter box burst at one end, its soil slumped out to the front."""
    part = load_scan("planter_box_01", 1.25)
    scatter_planks(part)
    for vert in part.verts:
        vert.co.z = max(vert.co.z, 0.005 + 0.02 * rng.random())
    upright, burst = split(part, 0.04, 0.28)
    fall_outwards(upright.verts, Vector((-0.55, 0.0, 0.0)), "Y", 5)
    fall_outwards(burst.verts, Vector((0.55, 0.0, 0.0)), "Y", 38)
    scan_props.transform(burst, Matrix.Translation((0.14, -0.05, -0.05)) @ Matrix.Rotation(math.radians(-9), 4, "Z"))
    floor = scan_props.bounds(burst.verts)[0].z
    scan_props.transform(burst, Matrix.Translation((0.0, 0.0, -floor - 0.03)))
    for half in (upright, burst):
        scan_props.append(mesh, half, "Wood")
        half.free()
    part.free()
    spill_soil(mesh)


def split(part, at, slant):
    """The two sides of a crack across the box at x = at, slanting by `slant` metres of x per metre of height."""
    halves = []
    for keep_beyond in (False, True):
        half = part.copy()
        bmesh.ops.bisect_plane(half, geom=[*half.verts, *half.edges, *half.faces], plane_co=(at, 0.0, 0.0),
                               plane_no=(1.0, 0.0, -slant), clear_inner=keep_beyond, clear_outer=not keep_beyond)
        halves.append(half)
    return halves


def scatter_planks(part):
    """Rot lets go of the fixings: end and front boards drop, others shift."""
    for index, piece in enumerate(scan_props.loose_parts(part)):
        low, high = scan_props.bounds(piece)
        middle = (low + high) / 2
        if high.z - low.z < 0.02 and low.z < 0.05:
            continue
        if middle.x > 0.3:
            fall_outwards(piece, Vector((middle.x, middle.y, 0.02)), "Y", rng.uniform(52, 86))
        elif middle.y < -0.18 and middle.x > -0.15:
            fall_outwards(piece, Vector((middle.x, middle.y, 0.02)), "X", rng.uniform(48, 82))
        elif index % 9 == 0:
            fall_outwards(piece, Vector((middle.x, middle.y, 0.03)), "Z", rng.uniform(-14, 14))


def spill_soil(mesh):
    soil = lambda middle, rise: SOIL
    ruin.bank(mesh, (-0.1, 0.0), (0.46, 0.2), 0.36, soil, detail=(4, 18))
    ruin.bank(mesh, (0.12, -0.2), (0.44, 0.34), 0.24, soil, detail=(4, 18))
    ruin.bank(mesh, (0.12, 0.02), (0.3, 0.24), 0.3, soil, detail=(3, 14))
    ruin.chips(mesh, (0.3, -0.35), (0.35, 0.2), 14, (0.02, 0.07))
    ruin.weed(mesh, (-0.25, 0.02), 0.5)
    ruin.weed(mesh, (0.08, 0.04), 0.32)
    ruin.grass(mesh, [(rng.uniform(-0.42, 0.15), rng.uniform(-0.1, 0.1)) for _ in range(11)], (6, 10), (0.14, 0.3))
    ruin.grass(mesh, ruin.ring_of((0.05, -0.05), 0.6, 16, 0.14), (5, 9), (0.1, 0.22))
    ruin.moss(mesh, ((-0.3, 0.0, 0.14), (0.3, -0.26, 0.13)))


def pot_piece(source, keeps):
    """The faces of a pot that keeps(centre) holds, so its break is as ragged as its mesh."""
    part = source.copy()
    doomed = [face for face in part.faces if not keeps(face.calc_center_median())]
    bmesh.ops.delete(part, geom=doomed, context="FACES")
    return part


def ragged(centre, waves=23.0):
    return noise.noise(centre * waves)


def lay_shard(mesh, source, bearing, height, at):
    """One curved shard out of the pot's wall, lying on the ground."""
    def keeps(c):
        turn = (math.atan2(c.y, c.x) - bearing + math.pi) % math.tau - math.pi
        return abs(turn) < 0.55 + 0.35 * ragged(c) and abs(c.z - height) < 0.06 + 0.04 * ragged(c, 31.0)

    part = pot_piece(source, keeps)
    if not part.faces:
        part.free()
        return
    outward = Vector((math.cos(bearing), math.sin(bearing), 0.0))
    flat = outward.rotation_difference(Vector((0.0, 0.0, rng.choice((-1.0, 1.0))))).to_matrix().to_4x4()
    scan_props.transform(part, Matrix.Rotation(rng.uniform(0, math.tau), 4, "Z") @ flat)
    scan_props.stand_on_floor(part, at)
    scan_props.append(mesh, part, "Terracotta")
    part.free()


def half_pot(mesh, source, at, lean, spill):
    part = pot_piece(source, lambda c: c.z < 0.13 + 0.2 * max(0.0, c.y * 4) + 0.05 * ragged(c) or c.z < 0.03)
    scan_props.transform(part, Matrix.Translation((at[0], at[1], -0.02)) @ Matrix.Rotation(math.radians(lean), 4, spill))
    scan_props.append(mesh, part, "Terracotta")
    part.free()


def build_pots(mesh):
    """One pot broken to half its height, another to shards round it, their soil gone to weeds."""
    source = load_scan("planter_pot_clay", 1.6, dissolve=0.0)
    half_pot(mesh, source, (-0.14, 0.08), 9, "X")
    for bearing, height, at in ((0.2, 0.2, (0.26, -0.08)), (1.4, 0.12, (0.36, 0.18)), (2.5, 0.26, (0.1, -0.3)),
                                (3.6, 0.18, (-0.3, -0.24)), (4.6, 0.28, (0.44, -0.24)), (5.5, 0.1, (0.08, 0.3))):
        lay_shard(mesh, source, bearing, height, at)
    small = load_scan("planter_pot_clay", 1.05, dissolve=math.radians(14))
    scan_props.transform(small, Matrix.Translation((0.24, 0.08, 0.1)) @ Matrix.Rotation(math.radians(100), 4, "X")
                         @ Matrix.Rotation(1.0, 4, "Y"))
    scan_props.append(mesh, small, "Terracotta")
    source.free()
    small.free()
    soil = lambda middle, rise: SOIL
    ruin.bank(mesh, (-0.14, 0.08), (0.17, 0.17), 0.17, soil, detail=(3, 12))
    ruin.bank(mesh, (0.05, -0.08), (0.34, 0.28), 0.06, soil, detail=(3, 16))
    ruin.chips(mesh, (0.05, -0.05), (0.45, 0.33), 18, (0.02, 0.05), "Terracotta")
    ruin.weed(mesh, (-0.14, 0.08), 0.34)
    ruin.grass(mesh, [(-0.2, 0.12), (-0.08, 0.02), (0.02, -0.12), (0.18, 0.02)], (5, 9), (0.1, 0.24))
    ruin.grass(mesh, ruin.ring_of((0.02, 0.0), 0.44, 9, 0.14), (4, 8), (0.07, 0.16))


PIECES = {
    "PlanterBroken": build_planter,
    "PotsBroken": build_pots,
    "RubbleMoundA": build_mound_a,
    "RubbleMoundB": build_mound_b,
    "RubbleMoundC": build_mound_c,
    "RubbleMoundD": build_mound_d,
    "GardenWallGap": build_wall_gap,
    "GardenWallFallen": build_wall_fallen,
    "ChimneyFallen": build_chimney,
    "ColumnBroken": build_column,
    "StepsOrphaned": build_steps,
}


def export(name):
    piece = ruin.export_piece(name, PIECES[name], SEED)
    # canal_kit writes a folder per model; the remains of one package share a folder.
    nested = canal_kit.MODEL_ROOT / name
    (nested / f"{name}.fbx").replace(canal_kit.MODEL_ROOT / f"{name}.fbx")
    nested.rmdir()
    ruin.preview_if_asked(piece, name)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    canal_kit.MODEL_ROOT = MODEL_FOLDER
    with_merged_exports({name: SMALL if name in SMALL_PIECES else LARGE for name in PIECES})
    for name in [args[args.index("--piece") + 1]] if "--piece" in args else PIECES:
        export(name)


main()
