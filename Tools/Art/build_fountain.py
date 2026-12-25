"""Builds the square fountain and the courtyard well (docs/CanalTownArtList.md #15 and #16), a century abandoned.

- `Fountain`: 4 x 4 m. The octagonal basin is dry and grown over, its rim breached towards the front, the pedestal
  leans and the upper bowl lies broken inside.
- `Well`: 2 x 2 m. A breached stone wellhead choked with earth; the timber frame and roof are gone, only the rusted
  iron of the winch is left.
Origin at ground level in the middle of each piece.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_fountain.py -- [--piece Well] [--preview <folder>]
"""
import math
import sys
from pathlib import Path

from mathutils import Vector, noise

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402
from kit import merged_ruins  # noqa: E402
from kit import stone_ruin as ruin  # noqa: E402
from kit.stone_ruin import RUIN, SOIL, STONE, STONE_DARK, STONE_GRIME, rng  # noqa: E402

SIDES = 8
SIDE_ANGLE = math.tau / SIDES
RIM_RADIUS = 1.84  # to the corners, in the middle of the basin wall
INNER_APOTHEM = 1.57
BED_HEIGHT = 0.3
FRONT_SIDE = 6  # the side facing -Y, where the rim is breached
BASIN_WALL = ruin.Masonry(thickness=0.3, course=0.2, lengths=(0.36, 0.66), slots=(STONE, STONE, STONE_DARK, RUIN))

WELL_RADIUS = 0.68
WELL_THICKNESS = 0.25
WELL_COURSE = 0.19
WELL_STONES = 11
BREACH = math.radians(285)
SLOT_LIMIT = 7


def corner(index, radius):
    angle = (index - 0.5) * SIDE_ANGLE
    return Vector((radius * math.cos(angle), radius * math.sin(angle), 0.0))


def build_fountain(mesh):
    build_plinth_step(mesh)
    ruin.earth_bed(mesh, inner_outline, bed_height, ruin.mixed_earth(grass_from=0.0, moss_from=0.28))
    build_basin(mesh)
    build_pedestal(mesh)
    build_fallen_bowl(mesh)
    grow_fountain(mesh)


def inner_outline(angle):
    """The inside of the octagonal basin as a radius."""
    off = (angle + SIDE_ANGLE / 2) % SIDE_ANGLE - SIDE_ANGLE / 2
    return INNER_APOTHEM / math.cos(off) + 0.03


def bed_height(x, y):
    """Silt and leaf mould, deepest at the back, washed out towards the breach."""
    return BED_HEIGHT + 0.09 * noise.noise(Vector((x * 1.7, y * 1.7, 2.0))) + 0.07 * y


def build_plinth_step(mesh):
    for side in range(SIDES):
        a, b = corner(side, 2.06), corner(side + 1, 2.06)
        yaw = math.degrees(math.atan2((b - a).y, (b - a).x))
        for share in (0.27, 0.73):
            middle = a.lerp(b, share)
            sunk = 0.07 if rng.random() < 0.25 else 0.0
            ruin.block(mesh, ((b - a).length * 0.46, 0.34, 0.16), (middle.x, middle.y, 0.04 - sunk),
                       (rng.uniform(-3, 3), rng.uniform(-3, 3), yaw + rng.uniform(-3, 3)), STONE_DARK, ruin.LAID)


def build_basin(mesh):
    for side in range(SIDES):
        a, b = corner(side, RIM_RADIUS), corner(side + 1, RIM_RADIUS)
        if side == FRONT_SIDE:
            ruin.coursed_run(mesh, a, b, lambda share: 0.16 + 0.9 * abs(share - 0.5) ** 1.5, BASIN_WALL)
            continue
        ruin.coursed_run(mesh, a, b, lambda share: 0.62, BASIN_WALL)
        build_coping(mesh, a, b, side)
    ruin.bank(mesh, (0.0, -1.82), (0.55, 0.42), 0.24)
    for x, y, turn in ((-0.35, -2.02, 24), (0.42, -1.95, -38), (0.05, -1.62, 61), (-0.62, -1.78, 8)):
        ruin.block(mesh, (0.4, 0.27, 0.19), (x, y, 0.14), (rng.uniform(-22, 22), rng.uniform(-22, 22), turn),
                   STONE, ruin.BATTERED)


def build_coping(mesh, a, b, side):
    yaw = math.degrees(math.atan2((b - a).y, (b - a).x))
    for share in (0.25, 0.75):
        if rng.random() < (0.55 if side in (FRONT_SIDE - 1, FRONT_SIDE + 1) else 0.14):
            continue
        middle = a.lerp(b, share) * 1.01
        slid = rng.random() < 0.18
        ruin.block(mesh, ((b - a).length * 0.49, 0.42, 0.11), (middle.x, middle.y, 0.68),
                   (rng.uniform(-12, 12) if slid else rng.uniform(-2, 2), rng.uniform(-3, 3),
                    yaw + rng.uniform(-9, 9) if slid else yaw), STONE)


def build_pedestal(mesh):
    mark = ruin.built_so_far(mesh)
    ruin.block(mesh, (0.92, 0.92, 0.3), (0.0, 0.0, 0.4), (0, 0, 4), STONE_DARK)
    ruin.block(mesh, (0.66, 0.66, 0.52), (0.01, -0.01, 0.8), (0, 0, -3), STONE)
    ruin.block(mesh, (0.62, 0.62, 0.46), (-0.02, 0.02, 1.29), (0, 2, 5), STONE_GRIME, ruin.BATTERED)
    ruin.block(mesh, (0.82, 0.44, 0.12), (0.0, 0.17, 1.58), (0, -3, 2), STONE, ruin.BATTERED)
    ruin.block(mesh, (0.34, 0.34, 0.1), (-0.2, -0.2, 1.57), (6, -8, 12), STONE, ruin.BATTERED)
    for side, bend in ((-1, 0.12), (1, -0.05)):
        ruin.iron_bar(mesh, ((side * 0.3, 0.0, 1.15), (side * 0.5, 0.02, 1.17), (side * 0.58, bend, 1.05)), 0.028)
    ruin.tilt_about(mesh, mark, (0.0, 0.0, BED_HEIGHT), (4.5, -5.0, 0.0))


def build_fallen_bowl(mesh):
    """The upper bowl in two thirds, tipped into the basin, and the finial beside it."""
    mark = ruin.built_so_far(mesh)
    for k in range(SIDES):
        if k in (2, 3):
            continue
        bowl_wedge(mesh, k * SIDE_ANGLE)
    ruin.drum(mesh, 0.2, 0.12, ruin.placement((0.0, 0.0, -0.05)), sides=16, slot=STONE_DARK)
    ruin.moved(mesh, mark, (0.82, -0.72, 0.36), (17, -13, 8))
    ruin.drum(mesh, 0.09, 0.4, ruin.placement((-1.05, -0.55, 0.38), (0.0, math.radians(82), 2.5)), sides=16,
              ragged=0.02)
    mesh.sphere((-1.3, -0.33, 0.38), 0.13, STONE, subdivisions=2)


def bowl_wedge(mesh, angle):
    def point(turn, radius, z):
        return Vector((radius * math.cos(turn), radius * math.sin(turn), z + rng.uniform(-0.012, 0.012)))

    start, end = angle + 0.015, angle + SIDE_ANGLE - 0.015
    for (r0, z0), (r1, z1) in (((0.14, 0.02), (0.44, 0.08)), ((0.44, 0.08), (0.62, 0.22))):
        front = [point(start, r0, z0), point(end, r0, z0), point(end, r1, z1), point(start, r1, z1)]
        back = [p + Vector((0.0, 0.0, 0.075)) for p in front]
        mesh.hexahedron(front, back, STONE)


def grow_fountain(mesh):
    def inside():
        angle, r = rng.uniform(0, math.tau), math.sqrt(rng.random()) * 1.48
        return (r * math.cos(angle), r * math.sin(angle), bed_height(r * math.cos(angle), r * math.sin(angle)))

    ruin.chips(mesh, (0.0, 0.0), (1.1, 1.1), 26)
    ruin.grass(mesh, [inside() for _ in range(52)], (6, 10), (0.14, 0.36))
    ruin.grass(mesh, ruin.ring_of((0, 0), 1.99, 34, 0.02), (5, 9), (0.1, 0.2))
    for x, y in ((-0.9, 0.85), (0.5, 1.05), (-0.45, -1.1), (1.15, 0.3)):
        ruin.weed(mesh, (x, y, bed_height(x, y)), rng.uniform(0.4, 0.65))
    ruin.bramble(mesh, (-0.85, 0.35), reach=0.75, height=0.55)
    ruin.moss(mesh, [(corner(side, RIM_RADIUS).x, corner(side, RIM_RADIUS).y, rng.uniform(0.14, 0.24))
                     for side in range(SIDES)])
    ruin.creeper(mesh, (corner(2, 2.08), corner(2, 2.0) + Vector((0, 0, 0.62)), Vector((-0.2, 1.62, 0.66)),
                        Vector((-0.45, 1.2, 0.42))), per_metre=38)


def build_well(mesh):
    build_wellhead(mesh)
    ruin.earth_bed(mesh, lambda angle: WELL_RADIUS - 0.08,
                   lambda x, y: 0.24 - 0.16 * x + 0.05 * noise.noise(Vector((x * 4, y * 4, 1.0))),
                   lambda middle: SOIL if middle.x < 0.1 else "Shade", detail=(3, 16))
    build_winch_remains(mesh)
    scatter_well_debris(mesh)


def well_top(angle):
    """How high the wellhead still stands round its circle: breached towards the front."""
    off = abs((angle - BREACH + math.pi) % math.tau - math.pi)
    return 0.2 + 0.62 * min(1.0, max(0.0, (off - 0.3) / 0.75))


def build_wellhead(mesh):
    for course in range(4):
        z = -0.04 + course * WELL_COURSE
        for k in range(WELL_STONES):
            angle = (k + 0.5 * (course % 2)) * math.tau / WELL_STONES
            if z + WELL_COURSE * 0.55 > well_top(angle):
                continue
            arc = math.tau * WELL_RADIUS / WELL_STONES
            ruin.block(mesh, (arc * rng.uniform(0.94, 1.06), WELL_THICKNESS * rng.uniform(0.9, 1.1), WELL_COURSE - 0.012),
                       (WELL_RADIUS * math.cos(angle), WELL_RADIUS * math.sin(angle), z + WELL_COURSE / 2),
                       (rng.uniform(-3, 3), rng.uniform(-3, 3), math.degrees(angle) + 90),
                       rng.choice((STONE, STONE, STONE_DARK, RUIN)), ruin.LAID)
    for k in range(8):
        angle = (k + 0.3) * math.tau / 8
        if well_top(angle) < 0.75:
            continue
        ruin.block(mesh, (0.5, 0.34, 0.1), (WELL_RADIUS * math.cos(angle), WELL_RADIUS * math.sin(angle), 0.76),
                   (rng.uniform(-4, 4), rng.uniform(-3, 3), math.degrees(angle) + 90), STONE)


def build_winch_remains(mesh):
    """One rusted stanchion still up with the bent axle hanging from it, the other snapped off."""
    ruin.iron_bar(mesh, ((-0.82, 0.02, 0.0), (-0.86, 0.04, 1.0), (-0.79, 0.01, 1.72)), 0.032)
    ruin.iron_bar(mesh, ((-0.83, 0.03, 0.5), (-0.97, 0.35, 0.02)), 0.02)
    ruin.iron_bar(mesh, ((0.83, -0.02, 0.0), (0.87, -0.03, 0.62), (0.97, -0.06, 0.76)), 0.032)
    ruin.iron_bar(mesh, ((-0.81, 0.02, 1.52), (-0.1, -0.03, 1.2), (0.48, -0.06, 0.84), (0.6, -0.24, 0.88),
                         (0.78, -0.3, 0.8)), 0.022)
    kit.build_ring(mesh, Vector((-0.79, 0.01, 1.77)), (0, 1, 0), 0.07, 0.014, ruin.IRON, segments=10)
    ruin.creeper(mesh, ((-0.9, -0.05, 0.05), (-0.93, 0.08, 0.7), (-0.8, -0.04, 1.2), (-0.8, 0.02, 1.7),
                        (-0.45, 0.0, 1.38)), per_metre=34)


def scatter_well_debris(mesh):
    ruin.bank(mesh, (0.22, -0.82), (0.42, 0.36), 0.2)
    for x, y, turn in ((0.05, -0.92, 30), (0.55, -0.76, -52), (0.25, -0.62, 74), (0.82, -0.62, 5)):
        ruin.block(mesh, (0.3, 0.2, 0.17), (x, y, 0.12), (rng.uniform(-25, 25), rng.uniform(-25, 25), turn),
                   STONE, ruin.BATTERED)
    for x, y in ((-0.55, -0.92), (0.95, 0.42), (0.6, 0.85), (-0.2, 0.98), (-0.95, -0.4)):
        ruin.block(mesh, (0.22, 0.14, 0.022), (x, y, 0.02), (rng.uniform(-12, 12), rng.uniform(-12, 12),
                   rng.uniform(0, 360)), "TileDark")
    kit.build_ring(mesh, Vector((0.92, -0.18, 0.03)), (0.15, 0.1, 1.0), 0.17, 0.012, ruin.IRON, segments=12)
    ruin.chips(mesh, (0.0, 0.0), (1.0, 1.0), 30)
    ruin.moss(mesh, [(WELL_RADIUS * math.cos(a), WELL_RADIUS * math.sin(a), 0.16) for a in (0.6, 1.9, 2.9, 4.1)])
    ruin.grass(mesh, ruin.ring_of((0, 0), 0.92, 24, 0.08), (6, 11), (0.14, 0.36))
    ruin.grass(mesh, [(-0.2, 0.1), (-0.3, -0.15), (-0.05, 0.3)], (6, 9), (0.16, 0.3))
    ruin.weed(mesh, (-0.62, 0.72), 0.55)
    ruin.weed(mesh, (-0.18, 0.05), 0.5)


merged_ruins.run_pieces({"Fountain": (build_fountain, SLOT_LIMIT), "Well": (build_well, SLOT_LIMIT)}, {}, seed=15)
