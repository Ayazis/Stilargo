"""Builds the park, garden and yard pieces (docs/CanalTownArtList.md #20, #21 and #22), concept: park-and-courtyards.png.

Park: `Gazebo` (an octagonal iron bandstand), `Monument` (a stepped plinth with a column and sphere). They and
`GardenWall` are a century abandoned: broken, rusted and grown over (kit.stone_ruin).
Garden: `HedgeSegment` and `GardenWall` (2 m, tileable along X), `VegetableBed` (2 × 1 m), `WashingLine` (4 m).
Yard: `FarmCart` (a two-wheeled cart with hay), `HayStack`, `WoodPile`.
Origin at ground level in the middle of each piece.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_garden_props.py -- [--preview <folder>] [--piece Gazebo | --ruins]
"""
import math
import sys
from pathlib import Path

from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402
from kit import merged_ruins  # noqa: E402
from kit import stone_ruin as ruin  # noqa: E402

rng = kit.rng
SEGMENT = 2.0
GAZEBO_RADIUS = 2.2
GAZEBO_SIDES = 8
GAZEBO_EAVES = 3.0


def gazebo_corner(index, radius=GAZEBO_RADIUS, z=0.0):
    angle = math.pi / GAZEBO_SIDES + math.tau * index / GAZEBO_SIDES
    return Vector((math.cos(angle) * radius, math.sin(angle) * radius, z))


GAZEBO_BASE = ruin.Masonry(thickness=0.3, course=0.19, lengths=(0.34, 0.7),
                           slots=("Stone", "StoneDark", "StoneDark", "RuinStone"))
GAZEBO_SLAB = 0.56
BROKEN_POST = 5
# (radius, height) along a roof rib from the eaves to the finial.
GAZEBO_RIB = ((2.22, 3.0), (1.95, 3.5), (1.45, 3.95), (0.8, 4.27), (0.06, 4.42))


def build_gazebo(mesh):
    """The bandstand a century on: a cracked, overgrown floor and the bare rusted ribs of its roof."""
    build_gazebo_floor(mesh)
    build_gazebo_posts(mesh)
    build_gazebo_eaves(mesh)
    build_gazebo_ribs(mesh)
    grow_gazebo(mesh)


def build_gazebo_floor(mesh):
    for side in range(GAZEBO_SIDES):
        a, b = gazebo_corner(side, GAZEBO_RADIUS + 0.08), gazebo_corner(side + 1, GAZEBO_RADIUS + 0.08)
        top = ruin.ragged_top(0.18, 0.62, side + 0.5) if side % 3 == 1 else (lambda share: 0.34)
        ruin.coursed_run(mesh, a, b, top, GAZEBO_BASE)
    ruin.earth_bed(mesh, lambda angle: GAZEBO_RADIUS * 0.97, lambda x, y: 0.31)
    reach = int(GAZEBO_RADIUS / GAZEBO_SLAB) + 1
    for i in range(-reach, reach):
        for j in range(-reach, reach):
            x, y = (i + 0.5) * GAZEBO_SLAB, (j + 0.5) * GAZEBO_SLAB
            if math.hypot(x, y) > GAZEBO_RADIUS - 0.12 or rng.random() < 0.16:
                continue
            ruin.block(mesh, (GAZEBO_SLAB - 0.035, GAZEBO_SLAB - 0.035, 0.12),
                       (x, y, 0.35 + rng.uniform(-0.035, 0.015)),
                       (rng.uniform(-3, 3), rng.uniform(-3, 3), rng.uniform(-4, 4)),
                       rng.choice(("Stone", "StoneDark", "RuinStone")))
    for x, turn in ((-0.45, 3), (0.42, -9)):
        ruin.block(mesh, (0.8, 0.36, 0.17), (x, -GAZEBO_RADIUS - 0.02, 0.07), (-5, rng.uniform(-6, 6), turn), "Stone")


def build_gazebo_posts(mesh):
    for k in range(GAZEBO_SIDES):
        lean = Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 0.0))
        foot = gazebo_corner(k, z=0.36)
        if k == BROKEN_POST:
            ruin.iron_bar(mesh, (foot, gazebo_corner(k, z=0.95), gazebo_corner(k, 2.3, 1.12)), 0.045)
            ruin.iron_bar(mesh, ((-1.7, -1.2, 0.45), (-0.5, -0.4, 0.47), (0.2, -0.3, 0.55)), 0.045)
            continue
        ruin.iron_bar(mesh, (foot, gazebo_corner(k, z=1.7) + lean * 0.4, gazebo_corner(k, z=GAZEBO_EAVES) + lean),
                      0.045)
        for z, size in ((0.42, 0.14), (2.55, 0.1)):
            mesh.box(gazebo_corner(k, z=z), (size, size, 0.08), "Iron")
        if k in (0, 1, 3, 6):
            build_gazebo_rail(mesh, k)


def build_gazebo_rail(mesh, k):
    a, b = gazebo_corner(k), gazebo_corner(k + 1)
    if k == BROKEN_POST - 1:
        return
    sag = Vector((0.0, 0.0, -0.22 if k == 3 else 0.0))
    for z in (0.5, 1.28):
        ruin.iron_bar(mesh, (a + Vector((0, 0, z)), a.lerp(b, 0.5) + Vector((0, 0, z)) + sag, b + Vector((0, 0, z))),
                      0.02)
    for share in (0.16, 0.33, 0.5, 0.67, 0.84):
        if rng.random() < 0.2:
            continue
        foot = a.lerp(b, share)
        bent = Vector((rng.uniform(-0.07, 0.07), rng.uniform(-0.07, 0.07), 0.0))
        ruin.iron_bar(mesh, (foot + Vector((0, 0, 0.5)), foot + bent + Vector((0, 0, 0.9)),
                             foot + Vector((0, 0, 1.28)) + sag * math.sin(share * math.pi)), 0.011)


def build_gazebo_eaves(mesh):
    for k in range(GAZEBO_SIDES):
        a, b = gazebo_corner(k, z=GAZEBO_EAVES - 0.06), gazebo_corner(k + 1, z=GAZEBO_EAVES - 0.06)
        if k == BROKEN_POST:
            ruin.iron_bar(mesh, (b, b.lerp(a, 0.55) + Vector((0, 0, -0.8))), 0.03)
            continue
        if k == BROKEN_POST - 1:
            ruin.iron_bar(mesh, (a, a.lerp(b, 0.5) + Vector((0, 0, -0.35))), 0.03)
            continue
        ruin.iron_bar(mesh, (a, b), 0.032)
        ruin.iron_bar(mesh, (a + Vector((0, 0, -0.25)), b + Vector((0, 0, -0.25))), 0.016)
        for end, other in ((a, b), (b, a)):
            ruin.iron_bar(mesh, (end + Vector((0, 0, -0.65)), end.lerp(other, 0.08) + Vector((0, 0, -0.35)),
                                 end.lerp(other, 0.25) + Vector((0, 0, -0.04))), 0.014)


def rib_point(k, station):
    radius, z = GAZEBO_RIB[station]
    return gazebo_corner(k, radius, z)


def build_gazebo_ribs(mesh):
    for k in range(GAZEBO_SIDES):
        if k == BROKEN_POST:
            continue
        if k == 2:
            ruin.iron_bar(mesh, (rib_point(k, 0), rib_point(k, 1), rib_point(k, 1) * 0.86 + Vector((0, 0, -0.25))),
                          0.028)
            continue
        ruin.iron_bar(mesh, [rib_point(k, station) for station in range(len(GAZEBO_RIB))], 0.028)
    for station in (2, 3):
        for k in range(GAZEBO_SIDES):
            if k not in (1, 2, BROKEN_POST - 1, BROKEN_POST):
                ruin.iron_bar(mesh, (rib_point(k, station), rib_point(k + 1, station)), 0.016)
    ruin.iron_bar(mesh, ((0.0, 0.0, 4.36), (0.02, 0.0, 4.75), (0.13, 0.03, 5.0)), 0.022)
    mesh.sphere((0.02, 0.0, 4.68), 0.09, "Iron", subdivisions=2)


def grow_gazebo(mesh):
    for side in range(GAZEBO_SIDES):
        a, b = gazebo_corner(side, GAZEBO_RADIUS + 0.2), gazebo_corner(side + 1, GAZEBO_RADIUS + 0.2)
        ruin.grass(mesh, [tuple(a.lerp(b, (k + rng.random()) / 6).xy) for k in range(6)], (6, 10), (0.14, 0.34))
    ruin.grass(mesh, [(rng.uniform(-1.6, 1.6), rng.uniform(-1.6, 1.6)) for _ in range(34)], (5, 9), (0.1, 0.28))
    ruin.chips(mesh, (0.0, 0.0), (2.0, 2.0), 34)
    ruin.moss(mesh, [(*gazebo_corner(k, 2.1).xy, rng.uniform(0.15, 0.3)) for k in range(GAZEBO_SIDES)])
    for x, y in ((0.9, 1.25), (-1.45, 0.7)):
        ruin.weed(mesh, (x, y), 0.6)
    ruin.bramble(mesh, gazebo_corner(2, 2.3).xy, reach=0.8, height=0.6)
    for k in (1, 7):
        path = [gazebo_corner(k, GAZEBO_RADIUS + 0.04, z) for z in (0.1, 0.9, 1.7, 2.4, GAZEBO_EAVES)]
        ruin.creeper(mesh, path + [rib_point(k, 1), rib_point(k, 2)], size=0.085, per_metre=46, spread=0.11)
        ruin.creeper(mesh, (gazebo_corner(k, z=GAZEBO_EAVES), gazebo_corner(k + 1, 2.0, GAZEBO_EAVES - 0.5)),
                     per_metre=40)


MONUMENT_STEPS = ((2.6, 0.0, 3), (2.0, 0.24, 2))  # (width, base height, slabs a side)
MONUMENT_DIE = ruin.Masonry(thickness=0.26, course=0.3, lengths=(0.36, 0.72), base=0.46,
                            slots=("Stone", "StoneDark", "Stone", "RuinStone"))


def build_monument(mesh):
    """A century on: the steps have heaved, the die has lost a corner and the column lies across them."""
    build_monument_steps(mesh)
    build_monument_die(mesh)
    build_fallen_column(mesh)
    grow_monument(mesh)


def build_monument_steps(mesh):
    for width, base, count in MONUMENT_STEPS:
        mesh.box((0, 0, base + 0.07), (width - 0.8, width - 0.8, 0.18), "Soil")
        slab = (width - 0.42) / count
        for side in range(4):
            turn = math.tau * side / 4
            for k in range(count):
                along = -width / 2 + slab * (k + 0.5)
                out = -width / 2 + 0.21
                x = along * math.cos(turn) - out * math.sin(turn)
                y = along * math.sin(turn) + out * math.cos(turn)
                loose = 1.0 if rng.random() > 0.2 else 3.5
                ruin.block(mesh, (slab - 0.02, 0.42, 0.26), (x, y, base + 0.11 - 0.02 * (loose - 1)),
                           (rng.uniform(-2, 2) * loose, rng.uniform(-2, 2) * loose,
                            math.degrees(turn) + rng.uniform(-1.5, 1.5) * loose),
                           rng.choice(("Stone", "Stone", "StoneDark")))


def build_monument_die(mesh):
    runs = (((-0.6, -0.47), (0.6, -0.47)), ((0.47, -0.34), (0.47, 0.34)),
            ((0.6, 0.47), (-0.6, 0.47)), ((-0.47, 0.34), (-0.47, -0.34)))
    tops = (lambda s: 1.92 - 0.7 * max(0.0, s - 0.55) / 0.45, lambda s: 1.3 + 0.62 * s,
            lambda s: 1.92, lambda s: 1.92)
    for (start, end), top in zip(runs, tops):
        ruin.coursed_run(mesh, start, end, top, MONUMENT_DIE)
    ruin.block(mesh, (1.0, 1.44, 0.2), (-0.22, 0.02, 2.01), (0, -2.5, 1), "Stone")
    ruin.block(mesh, (0.55, 0.7, 0.2), (0.93, -0.55, 0.6), (8, 58, -27), "Stone", ruin.BATTERED)
    ruin.block(mesh, (0.5, 0.035, 0.34), (-0.12, -0.72, 0.62), (-22, 7, 3), "Iron")


def build_fallen_column(mesh):
    """The column snapped near its foot: a jagged stump up, the shaft down the steps and the sphere in the grass."""
    ruin.drum(mesh, 0.2, 0.62, ruin.placement((-0.25, 0.05, 2.09), (math.radians(-4), math.radians(-5), 0.0)),
              sides=24, ragged=0.13, slot="Stone")
    foot, head = Vector((0.1, -0.56, 1.32)), Vector((1.16, -1.2, 0.17))
    along = head - foot
    matrix = ruin.Matrix.Translation(foot) @ along.to_track_quat("Z", "Y").to_matrix().to_4x4()
    ruin.drum(mesh, 0.18, along.length / 2 - 0.02, matrix, sides=24, ragged=0.04, slot="Stone")
    slipped = ruin.Matrix.Translation(along * 0.52 + Vector((0.05, 0.06, 0.0))) @ matrix
    ruin.drum(mesh, 0.18, along.length / 2, slipped, sides=24, ragged=0.07, slot="Stone")
    mesh.sphere((-0.92, -1.08, 0.5), 0.28, "StoneDark", subdivisions=3)


def grow_monument(mesh):
    ruin.bank(mesh, (0.1, -1.12), (1.0, 0.26), 0.14, detail=(3, 18))
    ruin.chips(mesh, (0.0, 0.0), (1.3, 1.3), 40)
    ruin.grass(mesh, ruin.ring_of((0, 0), 1.3, 34, 0.06), (6, 11), (0.12, 0.28))
    ruin.grass(mesh, [(rng.uniform(-0.95, 0.95), rng.choice((-1, 1)) * rng.uniform(0.62, 0.95)) for _ in range(16)],
               (4, 8), (0.08, 0.2))
    ruin.moss(mesh, [(x, y, rng.uniform(0.16, 0.26)) for x, y in ((-0.9, -0.9), (0.85, 0.8), (-0.95, 0.5),
                                                                  (0.4, -1.0), (-0.3, 0.1), (0.95, -0.2))])
    ruin.weed(mesh, (-0.78, 0.72), 0.55)
    ruin.weed(mesh, (0.22, 0.2, 2.1), 0.65)
    ruin.creeper(mesh, ((0.95, 1.0, 0.3), (0.62, 0.64, 0.8), (0.6, 0.6, 1.5), (0.52, 0.5, 2.12),
                        (0.1, 0.45, 2.14)), size=0.09, per_metre=48, spread=0.1)


def build_hedge(parts):
    mesh = parts.detail
    mesh.box((0, 0, 0.55), (SEGMENT, 0.7, 1.1), "Hedge")
    for _ in range(26):
        p = Vector((rng.uniform(-SEGMENT / 2 + 0.2, SEGMENT / 2 - 0.2), rng.uniform(-0.32, 0.32), rng.uniform(0.3, 1.1)))
        mesh.sphere(p, rng.uniform(0.18, 0.28), rng.choice(("Hedge", "Hedge", "Foliage")))


def build_garden_wall(mesh):
    """Its top courses gone and its foot banked with earth; every segment meets the next at the same height."""
    half = SEGMENT / 2
    top = ruin.meeting(ruin.GARDEN_WALL_JOINT, ruin.ragged_top(0.46, 1.06, 2.6))
    ruin.coursed_run(mesh, (-half, 0.0), (half, 0.0), top, ruin.GARDEN_WALL)
    for side in (-1, 1):
        for x in (-0.55, 0.5):
            ruin.bank(mesh, (x, side * 0.2), (0.42, 0.2), 0.11, detail=(3, 14))
        ruin.grass(mesh, [(rng.uniform(-0.92, 0.92), side * rng.uniform(0.21, 0.27)) for _ in range(9)],
                   (5, 10), (0.12, 0.3))
    ruin.block(mesh, (0.3, 0.2, 0.13), (0.28, -0.35, 0.05), (14, -18, 33), "Stone", ruin.BATTERED)
    ruin.chips(mesh, (0.0, -0.33), (0.85, 0.14), 14, (0.03, 0.09))
    ruin.moss(mesh, [(x, 0.0, rng.uniform(0.13, 0.22)) for x in (-0.72, -0.3, 0.14, 0.58, 0.85)])
    ruin.grass(mesh, [(-0.45, 0.02), (0.35, -0.03)], (4, 6), (0.1, 0.18))
    ruin.creeper(mesh, ((0.62, -0.24, 0.02), (0.45, -0.23, 0.42), (0.2, -0.22, 0.62), (0.02, -0.08, 0.86),
                        (-0.2, 0.2, 0.7)), per_metre=34)


def build_vegetable_bed(parts):
    mesh = parts.detail
    for y in (-0.5, 0.5):
        mesh.box((0, y, 0.1), (2.0, 0.06, 0.2), "Timber")
    for x in (-1.0, 1.0):
        mesh.box((x, 0, 0.1), (0.06, 1.0, 0.2), "Timber")
    mesh.box((0, 0, 0.08), (1.94, 0.94, 0.16), "Soil")
    for y in (-0.25, 0.25):
        for k in range(6):
            x = -0.8 + k * 0.32
            if y < 0:
                build_cabbage(mesh, Vector((x, y, 0.16)))
            else:
                mesh.cylinder((x, y, 0.16), (x, y, 1.0), 0.012, "Timber", segments=4)
                for _ in range(5):
                    p = Vector((x + rng.uniform(-0.1, 0.1), y + rng.uniform(-0.1, 0.1), rng.uniform(0.3, 0.95)))
                    mesh.sphere(p, rng.uniform(0.06, 0.09), "Greens")
                mesh.sphere((x + 0.06, y, rng.uniform(0.4, 0.8)), 0.035, "Apple")


def build_cabbage(mesh, base):
    for k in range(6):
        a = k * math.pi / 3
        mesh.sphere(base + Vector((math.cos(a) * 0.07, math.sin(a) * 0.07, 0.06)), 0.07, "Greens")
    mesh.sphere(base + Vector((0, 0, 0.1)), 0.07, "FoliageLight")


def build_washing_line(parts):
    mesh = parts.detail
    for x in (-2.0, 2.0):
        mesh.beam((x, 0, 0), (x, 0, 1.9), 0.08, "Timber")
        mesh.beam((x, -0.35, 1.85), (x, 0.35, 1.85), 0.06, "Timber")
    line = [Vector((-2.0 + 4.0 * k / 12, 0, 1.82 - 0.12 * 4 * (k / 12) * (1 - k / 12))) for k in range(13)]
    for a, b in zip(line, line[1:]):
        mesh.cylinder(a, b, 0.006, "Rope", segments=4)
    for k, (x, width, height) in enumerate(((-1.4, 0.6, 0.8), (-0.6, 0.7, 0.5), (0.2, 0.5, 0.9), (1.0, 0.8, 0.6))):
        top = 1.82 - 0.12 * 4 * ((x + 2) / 4) * (1 - (x + 2) / 4)
        sway = rng.uniform(-0.05, 0.05)
        cloth = [Vector((x, 0, top)), Vector((x + width, 0, top)), Vector((x + width, sway, top - height)), Vector((x, sway, top - height))]
        mesh.two_sided(cloth, "Linen" if k % 2 == 0 else "LinenBlue", (0, -1, 0))
        for peg in (x + 0.05, x + width - 0.05):
            mesh.box((peg, 0, top), (0.02, 0.03, 0.08), "Timber")


def build_farm_cart(parts):
    kit.build_cart_body(parts.detail, 2.4, 1.3, 0.7, 0.8, 1.6)
    build_hay_load(parts.detail, Vector((0, 0, 0.84)), (1.1, 0.6, 0.5))


def build_hay_load(mesh, base, size):
    for _ in range(18):
        p = base + Vector((rng.uniform(-size[0], size[0]), rng.uniform(-size[1], size[1]), rng.uniform(0.1, size[2])))
        mesh.sphere(p, rng.uniform(0.25, 0.38), "Hay")


def build_hay_stack(parts):
    mesh = parts.detail
    mesh.cylinder((0, 0, 0), (0, 0, 1.6), 1.4, "Hay", segments=16, radius_end=1.5)
    mesh.cylinder((0, 0, 1.6), (0, 0, 3.0), 1.5, "Hay", segments=16, radius_end=0.15)
    mesh.cylinder((0, 0, 2.9), (0, 0, 3.4), 0.05, "Timber", segments=5)
    for _ in range(20):
        a, z = rng.uniform(0, 2 * math.pi), rng.uniform(0.2, 2.4)
        r = 1.45 if z < 1.6 else 1.5 * (1 - (z - 1.6) / 1.4) + 0.1
        mesh.sphere((math.cos(a) * r, math.sin(a) * r, z), rng.uniform(0.12, 0.25), "Hay")


def build_wood_pile(parts):
    kit.build_woodpile(parts.detail, (0, 0, 0), rows=5)
    parts.detail.box((0.9, 0.6, 0.2), (0.5, 0.5, 0.4), "Timber")
    parts.detail.beam((0.9, 0.6, 0.4), (1.1, 0.55, 0.9), 0.04, "Timber")
    parts.detail.box((1.03, 0.58, 0.68), (0.03, 0.18, 0.12), "Iron")


PIECES = {
    "HedgeSegment": kit.Piece(build_hedge),
    "VegetableBed": kit.Piece(build_vegetable_bed),
    "WashingLine": kit.Piece(build_washing_line),
    "FarmCart": kit.Piece(build_farm_cart),
    "HayStack": kit.Piece(build_hay_stack),
    "WoodPile": kit.Piece(build_wood_pile),
}
SLOT_LIMIT = 7
WALL_SLOT_LIMIT = 5  # wall segments stand by the hundred
RUINS = {"Gazebo": (build_gazebo, SLOT_LIMIT), "Monument": (build_monument, SLOT_LIMIT),
         "GardenWall": (build_garden_wall, WALL_SLOT_LIMIT)}
merged_ruins.run_pieces(RUINS, PIECES, seed=21)
