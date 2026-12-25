"""Second tries at three weak stone models: the fallen chimney stack, the fallen stretch of garden wall and the
milestone. Each takes the mesh of a stone_ruin piece."""
import math

from mathutils import Matrix, Vector, noise

from kit import stone_ruin as ruin
from remains_debris_core import (BRICK_HEIGHT, BRICK_WIDTH, Pile, block, brick, in_disc, moss, pick, place, rng, solid,
                                 spread, stone)
from remains_debris_figures import extruded, fused, round_head, stone_coat, weathered
from remains_debris_turned import pot, pot_shard
from remains_street_moves import decimated, merge
from kit.props import new_mesh

JOINT = 0.012
COURSE = BRICK_HEIGHT + JOINT
STACK_HALF_X, STACK_HALF_Y = 0.28, 0.24


def stack_faces():
    """The four faces of the stack as (along axis, outward axis, outward sign, half run, half depth)."""
    return ((0, 1, -1, STACK_HALF_X, STACK_HALF_Y), (0, 1, 1, STACK_HALF_X, STACK_HALF_Y),
            (1, 0, -1, STACK_HALF_Y, STACK_HALF_X), (1, 0, 1, STACK_HALF_Y, STACK_HALF_X))


def torn_end(face, u, end, depth):
    """How far back from an end the brickwork is torn away, at u along a face."""
    return max(0.0, noise.noise(Vector((u * 6.0 + face * 3.1, end * 7.0, 0.7))) + 0.35) * depth


def stack_shell(mesh, matrix, length, torn):
    """A square brick flue along local z from 0 to length, hollow, its ends torn as deep as torn = (low, high)."""
    rows = int(length / COURSE)
    for row in range(rows):
        z = (row + 0.5) * COURSE
        for index, (along, out, sign, run, depth) in enumerate(stack_faces()):
            # The corner brick belongs to one face in one course and to the other in the next.
            reach = run if (row + along) % 2 == 0 else run - BRICK_WIDTH - JOINT
            count = max(1, round(2 * reach / 0.21))
            step = 2 * reach / count
            for k in range(count):
                u = -reach + step * (k + 0.5)
                if z < torn_end(index, u, 0, torn[0]) or z > length - torn_end(index, u, 1, torn[1]):
                    continue
                centre = [0.0, 0.0, z]
                centre[along] = u + spread(0.004)
                centre[out] = sign * (depth - BRICK_WIDTH / 2) + spread(0.004)
                turn = (spread(1.5), spread(1.5), (0.0 if along == 0 else 90.0) + spread(2.0))
                brick(mesh, matrix @ place(centre, turn), pick(("OldBrick", "OldBrick", "OldBrick", "OldBrickDark")),
                      length=step - JOINT)
    z0, z1 = torn[0] * 0.4 + 0.01, length - torn[1] * 0.4 - 0.01
    for along, out, sign, run, depth in stack_faces():
        size = [0.0, 0.0, z1 - z0]
        size[along], size[out] = 2 * run - 0.05, 0.07
        centre = [0.0, 0.0, (z0 + z1) / 2]
        centre[out] = sign * (depth - 0.056)
        block(mesh, size, matrix @ place(centre), "Mortar", chip=0.006, jitter=0.003)


def lead_flashing(mesh, matrix, at):
    """The lead apron round the stack where it left the roof: stepped up the sides, its free edge torn and curled."""
    hx, hy = STACK_HALF_X + 0.012, STACK_HALF_Y + 0.012
    corners = ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy))
    per_side = 9
    ring = []
    for side in range(4):
        (x0, y0), (x1, y1) = corners[side], corners[(side + 1) % 4]
        for k in range(per_side):
            share = k / per_side
            stepped = 0.075 * int(share * 3.0) if side % 2 else 0.0
            ring.append((x0 + (x1 - x0) * share, y0 + (y1 - y0) * share, at + stepped))
    count = len(ring)
    points = []
    for k, (x, y, z) in enumerate(ring):
        outward = Vector((x / hx if abs(x) >= hx - 1e-6 else 0.0, y / hy if abs(y) >= hy - 1e-6 else 0.0, 0.0))
        outward.normalize()
        curl = max(0.0, noise.noise(Vector((k * 0.45, 2.0, 0.0))) * 1.5 - 0.1) * 0.14
        low = at - 0.15 + noise.noise(Vector((k * 0.8, 5.0, 0.0))) * 0.09
        top, bottom = Vector((x, y, z + 0.035)), Vector((x, y, low)) + outward * curl
        points += [top, bottom, bottom + outward * 0.012, top + outward * 0.012]
    faces = [(k * 4 + j, k * 4 + (j + 1) % 4, (k + 1) % count * 4 + (j + 1) % 4, (k + 1) % count * 4 + j)
             for k in range(count) for j in range(4)]
    solid(mesh, points, faces, "Zinc", matrix)


def crown(mesh, matrix, length):
    """Two courses stepping out, the stone cap and the pot still bedded on it."""
    for k, out in enumerate((0.035, 0.07)):
        z = length + (k + 0.5) * COURSE
        for sx, sy in ((-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)):
            if k == 1 and (sx, sy) == (1, -1):
                continue
            brick(mesh, matrix @ place((sx * (STACK_HALF_X + out - 0.1), sy * (STACK_HALF_Y + out - 0.06), z),
                                       (0, 0, 90 if sy == 0 else 0)), "OldBrick", length=0.19 if sx == 0 else 0.2)
    top = length + 2 * COURSE
    block(mesh, (2 * STACK_HALF_X + 0.2, 2 * STACK_HALF_Y + 0.2, 0.09), matrix @ place((0.0, 0.0, top + 0.045)),
          "Stone", chip=0.022)
    pot(mesh, matrix @ place((-0.05, 0.0, top + 0.09)) @ Matrix.Scale(1.1, 4), rise=0.1)


def lying(centre, yaw, roll, length):
    """Lays a length built along z on its side along x, its middle at `centre`."""
    return (place(centre, (0, 0, yaw)) @ place(turn=(roll, 0, 0)) @ place(turn=(0, 90, 0))
            @ Matrix.Translation((0.0, 0.0, -length / 2)))


def build_chimney(mesh):
    """A stack that broke in three as it hit the ground: the flashed foot, a middle drum, the crown with its pot."""
    foot = lying((-0.72, 0.03, 0.22), -5, 5, 0.95)
    stack_shell(mesh, foot, 0.95, (0.04, 0.17))
    lead_flashing(mesh, foot, 0.3)
    stack_shell(mesh, lying((0.27, -0.09, 0.2), 14, -22, 0.6), 0.6, (0.14, 0.15))
    head = lying((0.94, 0.08, 0.24), -15, 14, 0.4)
    stack_shell(mesh, head, 0.4, (0.13, 0.0))
    crown(mesh, head, 0.4)
    bed = ruin.bank(mesh, (0.1, 0.0), (1.45, 0.62), 0.07, detail=(4, 22))
    pile = Pile(lambda x, y: 0.04)
    for x, y in ((-0.2, -0.42), (-0.14, 0.36), (0.6, -0.4), (0.55, 0.42), (-1.25, -0.4)):
        for _ in range(7):
            matrix = pile.rest(x + spread(0.2), y + spread(0.13), rng.uniform(0, 360), (0.22, 0.105, 0.065),
                               jitter=18.0)
            brick(mesh, matrix, pick(("OldBrick", "OldBrick", "OldBrickDark")), broken=rng.random() < 0.35)
    pot(mesh, place((1.28, -0.4, 0.14), (0, 95, -30)), share=0.72, start=math.pi * 0.7)
    for _ in range(6):
        pot_shard(mesh, pile.rest(1.1 + spread(0.3), -0.42 + spread(0.2), rng.uniform(0, 360), (0.13, 0.1, 0.04)))
    for _ in range(70):
        x, y = in_disc((1.5, 0.66), (0.05, 0.0))
        side = rng.uniform(0.025, 0.08)
        shape = (side, side * 0.75, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=30.0), pick(("Mortar", "OldBrick")),
              points=6)
    moss(mesh, [(rng.uniform(-1.1, 0.9), spread(0.15), rng.uniform(0.07, 0.12)) for _ in range(8)])
    ruin.grass(mesh, [(x * bed.radii[0], y * bed.radii[1]) for x, y in ruin.ring_of((0.07, 0.0), 0.95, 24, 0.1)],
               (4, 8), (0.08, 0.18))


WALL_COURSE, WALL_DEPTH = 0.145, 0.36


def dressed_course(mesh, x0, x1, z, depth=WALL_DEPTH, y=0.0, loose=1.2):
    """A row of squared stones from x0 to x1 with their bed at z."""
    x = x0
    while x1 - x > 0.06:
        length = rng.uniform(0.17, 0.3)
        if x1 - x - length < 0.11:
            length = x1 - x
        block(mesh, (length - JOINT, depth + spread(0.02), WALL_COURSE - JOINT),
              place((x + length / 2, y + spread(0.008), z + WALL_COURSE / 2), (spread(loose), spread(loose),
                    spread(loose))), pick(("Stone", "Stone", "Stone", "StoneDark")), chip=0.012, jitter=0.005)
        x += length


def wall_end(mesh, side, reaches):
    """What still stands at one end: as high as its neighbour there, stepping down towards the gap.
    reaches: how far each course, from the ground up, runs in from the end."""
    end = side * ruin.GARDEN_WALL_LENGTH / 2
    for row, reach in enumerate(reaches):
        stagger = 0.04 * (row % 2)
        x0, x1 = sorted((end, end - side * (reach - stagger)))
        dressed_course(mesh, x0, x1, row * WALL_COURSE - 0.01)
    core = reaches[2]
    block(mesh, (core - 0.1, WALL_DEPTH * 0.6, WALL_COURSE * 3.2), place((end - side * core / 2, 0.0, WALL_COURSE * 1.5)),
          "Mortar", chip=0.01)


def build_wall_fallen(mesh):
    """The middle of the stretch went over towards the front in one piece and lies course by course."""
    wall_end(mesh, -1, (0.66, 0.6, 0.5, 0.34, 0.27))
    wall_end(mesh, 1, (0.56, 0.5, 0.45, 0.4, 0.24))
    body = ruin.bank(mesh, (0.02, -0.4), (0.78, 0.6), 0.05)
    for row, reach in enumerate((0.44, 0.52, 0.56, 0.46)):
        y = -0.24 - row * 0.165 - (0.05 if row > 1 else 0.0)
        flat = row * 0.004
        x = -reach + 0.05 * (row % 2) - 0.02
        while x < reach:
            length = rng.uniform(0.17, 0.3)
            if rng.random() > 0.06 * row:
                loose = 1.0 + row * 1.5
                block(mesh, (length - JOINT, WALL_COURSE - JOINT, 0.17),
                      place((x + length / 2 + spread(0.01), y + spread(0.008 * loose), 0.075 - flat),
                            (spread(loose), spread(loose), spread(loose))),
                      pick(("Stone", "Stone", "Stone", "StoneDark")), chip=0.014)
            x += length
    pile = Pile(lambda x, y: 0.03)
    for x, y in ((-0.62, -0.32), (0.66, -0.42), (0.14, -0.88), (-0.34, -0.86), (-0.55, 0.26), (0.38, 0.24)):
        size = (rng.uniform(0.17, 0.27), 0.15, 0.12)
        block(mesh, size, pile.rest(x, y, rng.uniform(0, 360), size, jitter=14.0), "Stone", chip=0.022)
    for _ in range(40):
        x, y = in_disc((0.85, 0.62), (0.0, -0.3))
        side = rng.uniform(0.03, 0.09)
        shape = (side, side * 0.7, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=30.0), "Mortar", points=6)
    moss(mesh, [(-0.84, 0.0, 0.11), (0.82, 0.02, 0.1), (-0.3, -0.4, 0.09), (0.25, -0.62, 0.11), (0.05, -0.25, 0.07)])
    ruin.grass(mesh, [(spread(0.55), rng.choice((0.02, -0.1, -0.56, -0.96))) for _ in range(14)], (5, 8), (0.08, 0.2))
    ruin.grass(mesh, [(side * rng.uniform(0.4, 0.95), rng.choice((-0.24, 0.24))) for side in (-1, 1) for _ in range(4)],
               (5, 9), (0.12, 0.26))
    ruin.weed(mesh, (0.02, 0.14), 0.4)


def milestone_stone():
    """A dressed stone with a raised margin round a blank face, a crack across it and its surface spalled."""
    rough = new_mesh()
    extruded(rough, round_head(0.48, 1.08), 0.28)
    skin = fused(rough, 0.012)
    rough.bm.free()

    def shape(point, normal):
        front = normal.y < -0.7
        dome = max(0.0, 0.24 - math.hypot(point.x, max(0.0, point.z - 0.84)))
        if front and 0.3 < point.z and abs(point.x) < 0.17 and dome > 0.065:
            point.y += 0.028
        if front and abs(point.z - 0.62) < 0.012 and abs(point.x) < 0.11:
            point.y += 0.012
        crack = abs(point.z - (0.46 + point.x * 0.35 + 0.035 * noise.noise(Vector((point.x * 14.0, point.y * 14.0, 0.0)))))
        if crack < 0.014:
            point -= normal * (0.02 * (1.0 - crack / 0.014))
        spall = noise.noise(point * 6.5 + Vector((4.0, 0.0, 9.0)))
        point -= normal * max(0.0, spall - 0.36) * 0.07
        point += normal * noise.noise(point * 17.0) * 0.0025
        corner = point - Vector((0.24, -0.14, 0.86))
        if corner.length < 0.15:
            point -= corner.normalized() * -(0.15 - corner.length) * 0.55
        return point

    return decimated(weathered(skin, shape, 0.0025), 4200)


def build_milestone(mesh):
    """Leaning, sunk and blank: whatever was cut into it has weathered away."""
    part = milestone_stone()
    part.bm.transform(place((0.0, 0.02, -0.08), (5, -8, 6)))
    merge(mesh, stone_coat(part, moss_amount=0.14))
    ruin.bank(mesh, (0.0, 0.0), (0.42, 0.36), 0.11, detail=(3, 16))
    block(mesh, (0.2, 0.17, 0.12), place((0.31, -0.17, 0.07), (18, -24, 30)), "Stone", chip=0.03)
    pile = Pile(lambda x, y: 0.05)
    for _ in range(16):
        x, y = in_disc((0.42, 0.34), (0.0, -0.06), bias=0.3)
        side = rng.uniform(0.03, 0.09)
        shape = (side, side * 0.7, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone", points=8)
    moss(mesh, ((-0.1, -0.2, 0.09), (0.16, 0.19, 0.09), (-0.24, 0.1, 0.07)))
    ruin.grass(mesh, ruin.ring_of((0, 0), 0.31, 15), (5, 10), (0.12, 0.3))
    ruin.weed(mesh, (-0.3, 0.1), 0.28)
