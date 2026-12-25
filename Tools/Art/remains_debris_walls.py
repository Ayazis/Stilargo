"""Broken walls of the plastered brick houses, a broken stone arch and a pillar stump: every brick its own, the render
left in ragged islands, dressed stone at the corners and openings."""
import math
from dataclasses import dataclass

from mathutils import Matrix, Vector, noise

from kit import loose_stone, stone_ruin as ruin
from remains_debris_core import (BRICK_HEIGHT, BRICK_LENGTH, BRICK_WIDTH, Pile, block, brick, earth, in_disc, loft,
                                 moss, pick, place, rng, seeded, spread, stone, timber, tufts)
from remains_debris_heaps import crumbs, loose_brick, lump_of_wall, plaster_piece

JOINT = 0.012
COURSE = BRICK_HEIGHT + JOINT
THICKNESS = 0.32
QUOIN_HEIGHT = COURSE * 3
QUOIN_LONG = 0.52
PLINTH = COURSE * 3


def profile(points, wander=0.11, seed=0.0):
    """A broken top: straight between (x, height) points, wandering a little."""
    def top_at(x):
        for (x0, h0), (x1, h1) in zip(points, points[1:]):
            if x <= x1:
                share = max(0.0, (x - x0) / (x1 - x0))
                return h0 + (h1 - h0) * share + noise.noise(Vector((x * 4.0, seed, 0.5))) * wander * 2
        return points[-1][1]
    return top_at


@dataclass(frozen=True)
class Wall:
    """A straight stretch: local x from 0 to length, thickness about local y = 0, standing on z = 0 in `matrix`.
    holes are (x0, x1, z0, z1) where no brick is laid."""

    matrix: Matrix
    length: float
    top_at: object
    holes: tuple = ()

    def point(self, x, y, z):
        return self.matrix @ Vector((x, y, z))

    def open_at(self, x, z):
        return any(x0 < x < x1 and z0 < z < z1 for x0, x1, z0, z1 in self.holes)

    def clear_of_holes(self, a, b, z):
        """What is left of the stretch a..b at height z."""
        stretches = [(a, b)]
        for x0, x1, z0, z1 in self.holes:
            if z0 < z < z1:
                stretches = [part for s0, s1 in stretches for part in ((s0, min(s1, x0)), (max(s0, x1), s1))]
        return [(s0, s1) for s0, s1 in stretches if s1 - s0 > 0.06]


def lay_bricks(mesh, wall):
    row = 0
    while row * COURSE < 3.0:
        z = row * COURSE + BRICK_HEIGHT / 2
        for wythe in (-1, 1):
            x = -(row % 2) * (BRICK_LENGTH + JOINT) / 2
            while x < wall.length:
                for a, b in wall.clear_of_holes(max(x, 0.0), min(x + BRICK_LENGTH, wall.length), z):
                    lay_one(mesh, wall, (a, b), z, wythe * (THICKNESS - BRICK_WIDTH) / 2)
                x += BRICK_LENGTH + JOINT
        row += 1


def lay_one(mesh, wall, stretch, z, y):
    a, b = stretch
    middle = (a + b) / 2
    above = wall.top_at(middle) + spread(0.04) - z
    if above < 0.0:
        return
    exposed = above < COURSE * 2.2
    loose = 7.0 if above < COURSE else 1.0
    matrix = wall.matrix @ place((middle + spread(0.004), y + spread(0.005), z),
                                 (spread(loose) * 0.5, spread(loose) * 0.5, spread(loose)))
    if exposed:
        brick(mesh, matrix, length=b - a, broken=rng.random() < 0.2)
    else:
        plain_brick(mesh, matrix, b - a)


def plain_brick(mesh, matrix, length):
    """A brick hemmed in by others: eight corners are all it shows."""
    half = (length / 2, BRICK_WIDTH / 2, BRICK_HEIGHT / 2)
    points = [matrix @ Vector((sx * half[0] + spread(0.004), sy * half[1] + spread(0.004), sz * half[2] + spread(0.003)))
              for sz in (-1, 1) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    mesh.hexahedron(points[:4], points[4:], pick(("OldBrick", "OldBrick", "OldBrick", "OldBrickDark")))


def mortar_core(mesh, wall):
    """What fills the joints and the middle, a finger's depth behind the faces."""
    step = 0.11
    edges = sorted({0.02, wall.length - 0.02, *(e for hole in wall.holes for e in hole[:2] if 0 < e < wall.length)})
    for left, right in zip(edges, edges[1:]):
        count = max(1, round((right - left) / step))
        for k in range(count):
            a, b = left + (right - left) * k / count, left + (right - left) * (k + 1) / count
            top = min(wall.top_at(a), wall.top_at(b), wall.top_at((a + b) / 2)) - COURSE * 1.1
            for z0, z1 in heights_between_holes(wall, (a + b) / 2, top):
                half = THICKNESS / 2 - 0.014
                front = [wall.point(a, -half, z0), wall.point(b, -half, z0), wall.point(b, -half, z1),
                         wall.point(a, -half, z1)]
                back = [wall.point(a, half, z0), wall.point(b, half, z0), wall.point(b, half, z1),
                        wall.point(a, half, z1)]
                mesh.hexahedron(front, back, "Mortar")


def heights_between_holes(wall, x, top):
    stretches = [(-0.03, top)]
    for x0, x1, z0, z1 in wall.holes:
        if x0 < x < x1:
            stretches = [part for s0, s1 in stretches for part in ((s0, min(s1, z0)), (max(s0, z1), s1))]
    return [(s0, s1) for s0, s1 in stretches if s1 - s0 > 0.04]


def render_skin(mesh, wall, side, share, slot, cell=0.11):
    """What is left of the plaster on one face (side -1: local front, 1: back): ragged islands with a broken edge."""
    columns = max(1, round(wall.length / cell))
    rows = int(2.8 / cell)
    offset = side * (THICKNESS / 2 + 0.014)
    grid = {}

    def corner(i, j):
        if (i, j) not in grid:
            jag = noise.noise_vector(Vector((i * 1.7, j * 1.7, side * 3.0 + wall.length)))
            x = wall.length * i / columns + (jag.x * cell * 0.7 if 0 < i < columns else 0.0)
            z = max(0.02, j * cell + jag.y * cell * 0.7)
            grid[i, j] = (x, z)
        return grid[i, j]

    def kept(i, j):
        if not (0 <= i < columns and 0 <= j < rows):
            return False
        x, z = (i + 0.5) * wall.length / columns, (j + 0.5) * cell
        if any(x0 - 0.04 < x < x1 + 0.04 and z0 - 0.04 < z < z1 + 0.04 for x0, x1, z0, z1 in wall.holes):
            return False
        ragged = noise.noise(Vector((x * 5.0, z * 5.0, side + 0.4)))
        if z > wall.top_at(x) - 0.24 - 0.2 * ragged:
            return False
        worn = noise.noise(Vector((x * 1.3 + side * 7.0, z * 1.3, wall.length))) + 0.45 * ragged
        low = max(0.0, 0.45 - z)
        return worn - low < (share - 0.5) * 1.3

    for i in range(columns):
        for j in range(rows):
            if not kept(i, j):
                continue
            quad = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
            face = [wall.point(corner(*q)[0], offset, corner(*q)[1]) for q in quad]
            outward = wall.matrix.to_3x3() @ Vector((0.0, side, 0.0))
            mesh.poly(face, slot, outward)
            for edge, (di, dj) in enumerate(((0, -1), (1, 0), (0, 1), (-1, 0))):
                if kept(i + di, j + dj):
                    continue
                (xa, za), (xb, zb) = corner(*quad[edge]), corner(*quad[(edge + 1) % 4])
                under = side * (THICKNESS / 2 - 0.004)
                rim = [wall.point(xa, offset, za), wall.point(xb, offset, zb), wall.point(xb, under, zb),
                       wall.point(xa, under, za)]
                away = wall.matrix.to_3x3() @ Vector((di, 0.0, dj))
                mesh.poly(rim, "Mortar", away)


def plinth_stones(mesh, wall):
    x = 0.0
    while x < wall.length - 0.1:
        length = min(rng.uniform(0.34, 0.62), wall.length - x)
        for a, b in wall.clear_of_holes(x, x + length, -1.0):
            z_top = min(PLINTH, wall.top_at((a + b) / 2))
            block(mesh, (b - a - JOINT, THICKNESS + 0.07, z_top - 0.01),
                  wall.matrix @ place(((a + b) / 2, spread(0.008), z_top / 2 - 0.01), (0, 0, spread(1.0))),
                  "Stone", chip=0.018)
        x += length


def dressed(mesh, wall, x_from, direction, courses, long=0.4, short=0.24):
    """Alternating long and short stones up a jamb or a free end, and the holes the bricks leave for them."""
    holes = []
    for k in range(courses):
        reach = long if k % 2 == 0 else short
        z0 = k * QUOIN_HEIGHT
        x0, x1 = sorted((x_from, x_from + direction * reach))
        holes.append((x0 - 0.005, x1 + 0.005, z0, z0 + QUOIN_HEIGHT))
        block(mesh, (reach - JOINT, THICKNESS + 0.05, QUOIN_HEIGHT - JOINT),
              wall.matrix @ place(((x0 + x1) / 2, spread(0.006), z0 + QUOIN_HEIGHT / 2), (0, spread(0.8), spread(1.0))),
              "Stone", chip=0.016)
    return tuple(holes)


def raise_wall(mesh, wall, renders=(0.62, 0.42), slot="PlasterSand"):
    lay_bricks(mesh, wall)
    mortar_core(mesh, wall)
    for side, share in zip((-1, 1), renders):
        render_skin(mesh, wall, side, share, slot)


def wall_moss(mesh, wall, count):
    spots = []
    for _ in range(count):
        x = rng.uniform(0.1, wall.length - 0.1)
        point = wall.point(x, spread(0.08), 0.0)
        spots.append((point.x, point.y, rng.uniform(0.05, 0.1)))
    moss(mesh, spots)


def fallen_at_foot(mesh, centre, radii, bricks, lumps=1, plaster=8):
    """What came off the wall, lying at its foot."""
    pile = Pile(earth(mesh, centre, (radii[0] * 0.85, radii[1] * 0.8), 0.09))
    for _ in range(lumps):
        lump_of_wall(mesh, pile, *in_disc((radii[0] * 0.6, radii[1] * 0.6), centre), pick((2, 3)), pick((2, 3)))
    for _ in range(bricks):
        loose_brick(mesh, pile, *in_disc(radii, centre))
    for _ in range(plaster):
        side = rng.uniform(0.06, 0.16)
        matrix = pile.rest(*in_disc(radii, centre), rng.uniform(0, 360), (side * 2, side, 0.03), jitter=15.0)
        plaster_piece(mesh, matrix, side, corners=7)
    crumbs(mesh, pile, (radii[0] * 1.15, radii[1] * 1.15), bricks, ("Mortar", "Mortar", "OldBrick"))
    tufts(mesh, int((radii[0] + radii[1]) * 7), radii, centre)


@seeded
def wall_corner_ruin(mesh):
    corner_x, front_y = 0.95, -0.55
    front_length, side_length = 2.0, 1.45
    window = (0.55, 1.22, COURSE * 12, COURSE * 26)
    front_holes = [window, (window[0] - 0.16, window[1] + 0.16, window[3], window[3] + COURSE * 2),
                   (window[0] - 0.08, window[1] + 0.08, window[2] - COURSE, window[2])]
    side_holes = []
    courses = 11
    for k in range(courses):
        z0, z1 = k * QUOIN_HEIGHT, (k + 1) * QUOIN_HEIGHT
        along_front = QUOIN_LONG if k % 2 == 0 else THICKNESS
        front_holes.append((front_length - along_front - 0.01, front_length + 1, z0, z1))
        if k % 2:
            side_holes.append((side_length - (QUOIN_LONG - THICKNESS) - 0.01, side_length + 1, z0, z1))
        z = z0 + QUOIN_HEIGHT / 2
        if z < 2.45:
            size = (QUOIN_LONG, THICKNESS + 0.05) if k % 2 == 0 else (THICKNESS + 0.05, QUOIN_LONG)
            centre = ((corner_x - QUOIN_LONG / 2, front_y) if k % 2 == 0
                      else (corner_x - THICKNESS / 2, front_y + (QUOIN_LONG - THICKNESS) / 2))
            block(mesh, (*size, QUOIN_HEIGHT - JOINT), place((*centre, z), (spread(0.8), spread(0.8), spread(0.8))),
                  "Stone", chip=0.018)
    front = Wall(place((corner_x - front_length, front_y, 0.0)), front_length,
                 profile(((0.0, 0.75), (0.3, 1.2), (0.45, 2.15), (0.9, 2.36), (1.3, 2.2), (1.55, 2.55), (2.0, 2.55))),
                 tuple(front_holes))
    side_start = (corner_x - THICKNESS / 2, front_y + THICKNESS / 2 + side_length, 0.0)
    side = Wall(place(side_start, (0, 0, -90)), side_length,
                profile(((0.0, 0.6), (0.4, 1.25), (0.75, 1.55), (1.1, 2.3), (1.45, 2.5)), seed=3.0), tuple(side_holes))
    raise_wall(mesh, front, renders=(0.62, 0.5))
    raise_wall(mesh, side, renders=(0.45, 0.6))
    window_dressing(mesh, front, window)
    wall_moss(mesh, front, 9)
    wall_moss(mesh, side, 7)
    fallen_at_foot(mesh, (-0.1, 0.12), (0.75, 0.42), bricks=36, lumps=2)
    fallen_at_foot(mesh, (-0.3, -0.92), (0.6, 0.22), bricks=14, lumps=0)


def window_dressing(mesh, wall, window):
    """A worn stone sill and lintel, and what hangs on of the wooden frame."""
    x0, x1, z0, z1 = window
    middle = (x0 + x1) / 2
    block(mesh, (x1 - x0 + 0.18, THICKNESS + 0.14, COURSE), wall.matrix @ place((middle, -0.03, z0 - COURSE / 2),
          (0, 0.8, 0)), "Stone", chip=0.014)
    block(mesh, (x1 - x0 + 0.34, THICKNESS + 0.03, COURSE * 2 - JOINT),
          wall.matrix @ place((middle, 0.0, z1 + COURSE), (0, -1.2, 0)), "Stone", chip=0.02)
    for start, end in (((x0 + 0.03, 0.05, z0), (x0 + 0.03, 0.05, z1)), ((x0, 0.05, z1 - 0.03), (x1, 0.05, z1 - 0.03)),
                       ((x1 - 0.03, 0.05, z0), (x1 - 0.06, 0.05, z0 + 0.62)),
                       ((x0 + 0.03, 0.05, z0 + 0.03), (middle + 0.12, 0.05, z0 + 0.03)),
                       ((middle, 0.05, z1 - 0.04), (middle + 0.07, 0.04, z0 + 0.55))):
        timber(mesh, wall.point(*start), wall.point(*end), (0.05, 0.05), "GreyWood", (0.0, 0.02))


@seeded
def wall_stub_long(mesh):
    length = 4.0
    end_holes = []
    wall = Wall(place((-length / 2, 0.0, 0.0)), length,
                profile(((0.0, 0.55), (0.35, 1.35), (0.9, 1.15), (1.4, 0.62), (2.1, 0.8), (2.55, 1.4), (3.15, 1.32),
                         (3.5, 0.85), (4.0, 0.95)), wander=0.09, seed=8.0))
    end_holes += dressed(mesh, wall, length, -1, 4, long=0.42, short=0.25)
    plinth_holes = (0.0 - 1, length + 1, -1.0, PLINTH)
    wall = Wall(wall.matrix, length, wall.top_at, (plinth_holes, *end_holes))
    plinth_stones(mesh, Wall(wall.matrix, length - 0.45, wall.top_at))
    raise_wall(mesh, wall, renders=(0.6, 0.4))
    wall_moss(mesh, wall, 18)
    fallen_at_foot(mesh, (-0.45, -0.38), (0.75, 0.24), bricks=26)
    fallen_at_foot(mesh, (0.85, 0.4), (0.6, 0.22), bricks=18, lumps=1)
    ruin.grass(mesh, [(spread(2.0), side * rng.uniform(0.2, 0.3)) for side in (-1, 1) for _ in range(16)], (4, 8),
               (0.08, 0.2))


@seeded
def wall_stub_door(mesh):
    length = 2.7
    door = (0.95, 1.95, 0.0, COURSE * 28)
    top_at = profile(((0.0, 1.45), (0.25, 2.2), (0.55, 2.62), (1.0, 2.55), (1.25, 2.3), (1.55, 1.9), (2.0, 0.8),
                      (2.35, 0.95), (2.7, 0.45)), wander=0.08, seed=5.0)
    matrix = place((-length / 2, 0.0, 0.0))
    jamb = dressed(mesh, Wall(matrix, length, top_at), door[0], -1, 9, long=0.36, short=0.22)
    lintel = (door[0] - 0.34, door[1] - 0.1, door[3], door[3] + COURSE * 2)
    low_side = (door[1], door[1] + 0.02, 0.0, 3.0)
    wall = Wall(matrix, length, top_at, (door, lintel, low_side, (door[1], length + 1, -1.0, PLINTH), *jamb))
    plinth_stones(mesh, Wall(matrix, length, top_at, ((-1.0, door[1], -1.0, 1.0),)))
    raise_wall(mesh, wall, renders=(0.6, 0.45))
    z = door[3] + COURSE
    timber(mesh, wall.point(lintel[0], 0.0, z + 0.01), wall.point(door[1] - 0.12, 0.02, z - 0.09),
           (THICKNESS * 0.95, COURSE * 2), "GreyWoodDark", (0.0, 0.14))
    block(mesh, (1.02, 0.52, 0.12), matrix @ place(((door[0] + door[1]) / 2, -0.06, 0.035), (1.5, -1.0, 1.0)), "Stone",
          chip=0.025)
    timber(mesh, wall.point(door[0] + 0.04, 0.0, 0.1), wall.point(door[0] + 0.05, 0.0, 1.75), (0.09, 0.07), "GreyWood",
           (0.0, 0.1))
    for height in (0.42, 1.45):
        block(mesh, (0.2, 0.025, 0.035), wall.matrix @ place((door[0] + 0.12, -0.05, height), (0, spread(8), 0)),
              "CastIron", chip=0.004, jitter=0.002)
    wall_moss(mesh, wall, 9)
    fallen_at_foot(mesh, (0.75, -0.3), (0.55, 0.36), bricks=30, lumps=2)
    fallen_at_foot(mesh, (-0.65, 0.36), (0.5, 0.22), bricks=14, lumps=0)


def worn_wedge(mesh, corners, slot, chip=0.016):
    """A six-sided stone from its eight corners (bottom four round, then top four), its edges worn off."""
    neighbours = {k: ((k + 1) % 4 + k // 4 * 4, (k - 1) % 4 + k // 4 * 4, (k + 4) % 8) for k in range(8)}
    points = []
    for k, others in neighbours.items():
        corner = Vector(corners[k]) + Vector((spread(0.007), spread(0.007), spread(0.007)))
        depth = chip * rng.uniform(0.6, 1.6) * (3.0 if rng.random() < 0.1 else 1.0)
        points += [corner + (Vector(corners[other]) - Vector(corners[k])).normalized() * depth for other in others]
    loose_stone.add_hull(mesh, points, slot)


def voussoir(mesh, matrix, radii, angles, depth, slot="Stone"):
    """A wedge stone of an arch round the local y axis."""
    (inner, outer), (a0, a1) = radii, angles

    def point(radius, angle, y):
        return matrix @ Vector((radius * math.cos(angle), y, radius * math.sin(angle)))

    corners = [point(inner, a0, -depth / 2), point(outer, a0, -depth / 2), point(outer, a0, depth / 2),
               point(inner, a0, depth / 2), point(inner, a1, -depth / 2), point(outer, a1, -depth / 2),
               point(outer, a1, depth / 2), point(inner, a1, depth / 2)]
    worn_wedge(mesh, corners, slot)


def pier(mesh, x, height, width, depth):
    z = 0.0
    while z < height - 0.05:
        course = min(rng.uniform(0.24, 0.3), height - z)
        split = rng.uniform(0.35, 0.65)
        for share, start in ((split, 0.0), (1.0 - split, split)):
            block(mesh, (width * share - JOINT, depth + spread(0.02), course - JOINT),
                  place((x - width / 2 + width * (start + share / 2), spread(0.008), z + course / 2),
                        (0, spread(1.0), spread(1.4))), pick(("Stone", "Stone", "StoneDark")), chip=0.022)
        z += course


ARCH_RADII, ARCH_DEPTH = (0.84, 1.16), 0.42


@seeded
def arch_broken(mesh):
    spring = 1.36
    centre_x = 0.2
    left = centre_x - sum(ARCH_RADII) / 2
    pier(mesh, left - 0.04, spring - 0.12, 0.46, 0.46)
    block(mesh, (0.6, 0.56, 0.12), place((left - 0.02, 0.0, spring - 0.06)), "Stone", chip=0.025)
    step = math.radians(13.5)
    for k in range(6):
        a0 = math.pi - k * step
        slip = (0.0, -0.025) if k == 5 else (0.0, 0.0)
        voussoir(mesh, place((centre_x + slip[0], spread(0.012), spring + slip[1]), (0, spread(0.8), 0)), ARCH_RADII,
                 (a0 - step + 0.012, a0 - 0.004), ARCH_DEPTH + spread(0.02))
    pier(mesh, centre_x + sum(ARCH_RADII) / 2 + 0.04, 0.42, 0.46, 0.46)
    fallen = (((0.05, -0.34), 24, (8, 12, 0)), ((0.55, 0.22), 140, (-10, 6, 0)), ((0.35, -0.02), 80, (16, -30, 0)),
              ((0.82, -0.45), 200, (0, 9, 0)), ((-0.35, 0.3), 300, (22, 4, 0)))
    for (x, y), yaw, (rx, ry, _) in fallen:
        middle = math.pi / 2
        radius = sum(ARCH_RADII) / 2
        matrix = place((x, y, 0.15), (90 + rx, ry, yaw)) @ Matrix.Translation((0.0, 0.0, -radius))
        voussoir(mesh, matrix, ARCH_RADII, (middle - step / 2, middle + step / 2), ARCH_DEPTH * 0.9)
    pile = Pile(earth(mesh, (0.2, 0.0), (0.95, 0.5), 0.08))
    for _ in range(46):
        x, y = in_disc((1.05, 0.55), (0.2, 0.0))
        side = rng.uniform(0.04, 0.17)
        shape = (side, side * 0.7, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0))
    moss(mesh, [(left, spread(0.1), 0.14), (-0.3, 0.0, 0.1), (0.0, 0.0, 0.1), (0.94, 0.0, 0.15), (0.3, -0.2, 0.09),
                (-0.5, 0.0, 0.1)])
    tufts(mesh, 18, (1.1, 0.6), (0.15, 0.0))
    ruin.weed(mesh, (0.75, 0.22), 0.34, slot="Olive")


def shaft(mesh, matrix, radius, length, break_height, sides=8):
    """A length of eight-sided stone shaft from its joint (local z = 0) up to a slanting, rough break."""
    rings = []
    for level, z in enumerate((0.0, 0.03, length * 0.5, length)):
        ring = []
        for k in range(sides):
            angle = math.tau * (k + 0.5) / sides
            r = radius * (0.92 if level == 0 else 1.0) + spread(0.007)
            top = level == 3
            rise = math.cos(angle - 0.7) * break_height * 0.6 + spread(break_height * 0.25) if top else 0.0
            ring.append(Vector((math.cos(angle) * r, math.sin(angle) * r, z + rise)))
        rings.append(ring)
    loft(mesh, rings, "Stone", matrix)


@seeded
def pillar_stump(mesh):
    earth(mesh, (0.05, 0.0), (0.72, 0.6), 0.08, grit="Stone")
    block(mesh, (0.72, 0.72, 0.16), place((0.0, 0.0, 0.06), (2.5, -2.0, 4.0)), "Stone", chip=0.03)
    block(mesh, (0.56, 0.56, 0.12), place((0.0, 0.0, 0.2), (2.5, -2.0, 4.0)), "Stone", chip=0.022)
    ruin.drum(mesh, 0.245, 0.09, place((0.0, -0.006, 0.255), (2.5, -2.0, 4.0)), sides=24, slot="Stone")
    shaft(mesh, place((0.004, -0.01, 0.33), (2.5, -2.0, 8.0)), 0.21, 0.66, break_height=0.2)
    shaft(mesh, place((0.02, -0.55, 0.17), (90, 84, 18)), 0.2, 0.7, break_height=0.07)
    block(mesh, (0.5, 0.5, 0.15), place((-0.52, -0.3, 0.09), (16, -11, 32)), "Stone", chip=0.05)
    pile = Pile()
    for _ in range(34):
        x, y = in_disc((0.75, 0.62))
        side = rng.uniform(0.035, 0.13)
        shape = (side, side * 0.7, side * 0.55)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    moss(mesh, [(0.0, 0.05, 0.12), (-0.22, -0.2, 0.09), (0.3, -0.5, 0.11), (-0.5, -0.28, 0.1), (0.2, 0.28, 0.1)])
    tufts(mesh, 14, (0.62, 0.52), (0.05, -0.05))
    ruin.creeper(mesh, ((0.1, -0.24, 0.05), (0.2, -0.14, 0.35), (0.16, -0.17, 0.62), (0.0, -0.22, 0.82)), size=0.055,
                 spread=0.035, slot="Olive")
