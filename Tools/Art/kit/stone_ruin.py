"""Stone things a century after anyone looked after them: coursed masonry with its top gone, soil that fills every
hollow, and grass, broadleaf weeds and brambles as real geometry. Uses only slots canal_kit knows.

Every function writes into a canal_kit.Mesh and draws from canal_kit.rng, so each build of a piece is the same."""
import math
import sys
from dataclasses import dataclass

import bpy
from mathutils import Euler, Matrix, Vector, noise

import canal_kit
from kit import ground_piece, loose_stone, turf
from kit.loose_stone import Wear, placement
from kit.rubble import Mound

rng = canal_kit.rng

STONE, STONE_DARK, STONE_GRIME, RUIN = "Stone", "StoneDark", "StoneGrime", ground_piece.RUIN_STONE
SOIL, GRASS, MOSS, MORTAR, IRON = "Soil", "Grass", "Moss", "Mortar", "Iron"
WALL_STONES = (STONE, STONE, STONE_DARK, RUIN, STONE_GRIME)
RUBBLE_STONES = (RUIN, RUIN, STONE, STONE_DARK, STONE_GRIME)
BLADES = ("Reed", "Reed", "Reed", "Reed", "Straw", "Moss", "Moss", "Olive")
LEAVES = ("Foliage", "Foliage", "Leaf", "Olive")

WEATHERED = Wear(chip=(0.012, 0.035), jitter=0.016, belly=0.018, broken_corners=1, broken_share=(0.2, 0.45))
BATTERED = Wear(chip=(0.015, 0.045), jitter=0.026, belly=0.025, broken_corners=3, broken_share=(0.25, 0.55))
LAID = Wear(chip=(0.008, 0.022), jitter=0.01, belly=0.016, broken_corners=1, broken_share=(0.15, 0.35))
TOPPLING = Wear(chip=(0.012, 0.035), jitter=0.02, belly=0.022, broken_corners=2, broken_share=(0.2, 0.5))
JOINT = 0.012
BLADE_WIDTH = 0.016
LEAF_FOLD = 0.18


def block(mesh, size, centre, turn=(0.0, 0.0, 0.0), slot=STONE, wear=WEATHERED):
    """A worn stone block; turn in degrees about x, y and z."""
    matrix = placement(centre, [math.radians(a) for a in turn])
    loose_stone.worn_block(mesh, size, matrix, slot, rng, wear)


def lump(mesh, size, centre, slot=None, points=11):
    """A broken lump lying any way up."""
    turn = (rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), rng.uniform(0.0, math.tau))
    loose_stone.chunk(mesh, size, placement(centre, turn), slot or rng.choice(RUBBLE_STONES), rng, points)


def chips(mesh, centre, spread, count, size=(0.04, 0.12), slot=None):
    """Small broken bits strewn on whatever lies there; spread: half widths along x and y."""
    surface = turf.Surface(mesh)
    for _ in range(count):
        x = centre[0] + rng.uniform(-spread[0], spread[0])
        y = centre[1] + rng.uniform(-spread[1], spread[1])
        side = rng.uniform(*size)
        lump(mesh, (side, side * rng.uniform(0.6, 1.0), side * rng.uniform(0.35, 0.7)),
             (x, y, surface.height_at(x, y) + side * 0.1), slot, points=7)


@dataclass(frozen=True)
class Masonry:
    """How a wall is laid (metres): its thickness, course height, stone lengths and the slots its stones draw from."""

    thickness: float
    course: float = 0.22
    lengths: tuple = (0.24, 0.52)
    slots: tuple = WALL_STONES
    base: float = -0.05


def coursed_run(mesh, start, end, top_at, spec):
    """A broken stretch of coursed wall from start to end (plan points). top_at(share) is how high it still stands at
    a share 0..1 along it; the topmost stones have shifted. Its core is mortar, so it is never seen through."""
    start, end = Vector((start[0], start[1], 0.0)), Vector((end[0], end[1], 0.0))
    length = (end - start).length
    along = (end - start) / length
    yaw = math.degrees(math.atan2(along.y, along.x))
    z, row = spec.base, 0
    highest = max(top_at(k / 20) for k in range(21))
    while z < highest:
        height = spec.course * rng.uniform(0.82, 1.18)
        s = -spec.lengths[0] * 0.6 * (row % 2)
        while s < length:
            stone = rng.uniform(*spec.lengths)
            s0, s1 = max(s, 0.0), min(s + stone, length)
            s += stone
            if s1 - s0 < 0.07 or z + height * 0.55 > top_at((s0 + s1) / 2 / length):
                continue
            is_top = z + height * 1.6 > top_at((s0 + s1) / 2 / length)
            _lay_stone(mesh, (start + along * (s0 + s1) / 2, s1 - s0, z, height, yaw), spec, is_top)
        z, row = z + height, row + 1
    _core(mesh, (start, along, length, yaw), top_at, spec)


def _lay_stone(mesh, seat, spec, is_top):
    middle, length, z, height, yaw = seat
    loose = 7.0 if is_top else 1.5
    shift = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0)) * (0.03 if is_top else 0.012)
    size = (length - JOINT, spec.thickness * rng.uniform(0.86, 1.1), height - JOINT)
    block(mesh, size, middle + shift + Vector((0.0, 0.0, z + height / 2)),
          (rng.uniform(-loose, loose) * 0.6, rng.uniform(-loose, loose), yaw + rng.uniform(-loose, loose) * 0.7),
          rng.choice(spec.slots), TOPPLING if is_top else LAID)


def _core(mesh, run, top_at, spec):
    start, along, length, yaw = run
    pieces = max(1, round(length / 0.25))
    for k in range(pieces):
        top = min(top_at(k / pieces), top_at((k + 1) / pieces), top_at((k + 0.5) / pieces)) - spec.course * 0.8
        if top <= 0.04:
            continue
        middle = start + along * length * (k + 0.5) / pieces
        turn = Matrix.Rotation(math.radians(yaw), 3, "Z")
        half = Vector((length / pieces / 2, spec.thickness * 0.3, 0.0))
        front, back = [], []
        for side, ring in ((-1, front), (1, back)):
            for x, z in ((-1, spec.base), (1, spec.base), (1, top), (-1, top)):
                ring.append(middle + turn @ Vector((x * half.x, side * half.y, 0.0)) + Vector((0.0, 0.0, z)))
        mesh.hexahedron(front, back, MORTAR)


def ragged_top(low, high, seed, waves=3.0):
    """A broken wall's top as top_at for coursed_run: wanders between low and high."""
    def top_at(share):
        value = 0.5 + 1.2 * noise.noise(Vector((share * waves, seed, 0.3)))
        return low + (high - low) * min(1.0, max(0.0, value))
    return top_at


def meeting(height, top_at, ends=0.2):
    """top_at that comes to `height` at both ends, so tiled wall segments meet."""
    def joined(share):
        own = min(1.0, min(share, 1.0 - share) / ends)
        return height * (1.0 - own) + top_at(share) * own
    return joined


GARDEN_WALL = Masonry(thickness=0.38, course=0.15, lengths=(0.18, 0.42))
GARDEN_WALL_LENGTH = 2.0
GARDEN_WALL_JOINT = 0.72  # how high every segment stands where it meets the next


def mixed_earth(grass_from=0.1, moss_from=0.3):
    """A slot chooser for earth: grass turf and moss patches over soil, by noise."""
    def slot_at(middle, *_):
        value = noise.noise(middle * 2.1 + Vector((0.0, 0.0, 4.2)))
        if value > moss_from:
            return MOSS
        return GRASS if value > grass_from else SOIL
    return slot_at


def bank(mesh, centre, radii, height, slot_at=None, detail=(4, 14)):
    """A low heap of earth washed and grown into place; returns its Mound."""
    mound = Mound((centre[0], centre[1], centre[2] if len(centre) > 2 else 0.0), radii, height)
    turf.earth_mound(mesh, mound, slot_at or mixed_earth(), rings=detail[0], segments=detail[1])
    return mound


def earth_bed(mesh, outline, height_at, slot_at=None, detail=(5, 24)):
    """Earth filling a hollow: a disc round the origin with outline(angle) as its radius and height_at(x, y)."""
    slot_at = slot_at or mixed_earth()
    rings, segments = detail

    def point(ring, segment):
        angle = math.tau * (segment % segments) / segments
        r = ring / rings * outline(angle)
        x, y = r * math.cos(angle), r * math.sin(angle)
        return Vector((x, y, height_at(x, y)))

    for ring in range(rings):
        for segment in range(segments):
            quad = [point(ring, segment), point(ring + 1, segment), point(ring + 1, segment + 1),
                    point(ring, segment + 1)]
            for corners in ([quad[:3]] if ring == 0 else [quad[:3], [quad[0], quad[2], quad[3]]]):
                mesh.poly(corners, slot_at(sum(corners, Vector()) / 3), (0, 0, 1))


def grass(mesh, spots, blades=(7, 12), height=(0.14, 0.32)):
    """A tuft of arching blades at every (x, y) or (x, y, z) spot, rooted on what lies there."""
    surface = turf.Surface(mesh)
    for spot in spots:
        z = spot[2] if len(spot) > 2 else surface.height_at(spot[0], spot[1])
        root = Vector((spot[0], spot[1], z - 0.02))
        tall = rng.uniform(*height)
        slot = rng.choice(BLADES)
        for _ in range(rng.randint(*blades)):
            _blade(mesh, root, tall * rng.uniform(0.6, 1.2), slot)


def _blade(mesh, root, height, slot):
    angle = rng.uniform(0.0, math.tau)
    out = Vector((math.cos(angle), math.sin(angle), 0.0))
    across = Vector((-out.y, out.x, 0.0)) * BLADE_WIDTH / 2
    base = root + out * rng.uniform(0.0, 0.06)
    lean = rng.uniform(0.2, 0.75)
    middle = base + out * height * lean * 0.35 + Vector((0.0, 0.0, height * 0.7))
    tip = base + out * height * lean + Vector((0.0, 0.0, height * rng.uniform(0.7, 1.0)))
    mesh.two_sided([base - across, base + across, middle + across * 0.7, middle - across * 0.7], slot, out)
    mesh.two_sided([middle - across * 0.7, middle + across * 0.7, tip], slot, out)


def leaf(mesh, at, direction, size, slot):
    """One pointed leaf folded along its midrib."""
    along = Vector(direction).normalized()
    across = along.cross(Vector((0.0, 0.0, 1.0)))
    across = across.normalized() if across.length > 1e-3 else Vector((1.0, 0.0, 0.0))
    fold = across.cross(along).normalized() * size * LEAF_FOLD
    at = Vector(at)
    tip, waist = at + along * size, at + along * size * 0.45
    for side in (-1, 1):
        mesh.two_sided([at, waist + across * side * size * 0.32 + fold, tip], slot, (0.0, 0.0, 1.0))


def weed(mesh, spot, height=0.35, leaves=18, slot=None):
    """A broadleaf weed (nettle, dock, young sapling): a few stalks with leaves up them."""
    surface = turf.Surface(mesh)
    z = spot[2] if len(spot) > 2 else surface.height_at(spot[0], spot[1])
    root = Vector((spot[0], spot[1], z - 0.02))
    slot = slot or rng.choice(LEAVES)
    stalks = 3
    for _ in range(stalks):
        top = root + Vector((rng.uniform(-0.35, 0.35) * height, rng.uniform(-0.35, 0.35) * height,
                             height * rng.uniform(0.6, 1.1)))
        mesh.cylinder(root, top, 0.006, "Reed", segments=3)
        for k in range(leaves // stalks):
            share = (k + 1.0) / (leaves // stalks)
            angle = k * 2.4 + rng.uniform(-0.4, 0.4)
            leaf(mesh, root.lerp(top, share), (math.cos(angle), math.sin(angle), rng.uniform(-0.2, 0.5)),
                 height * rng.uniform(0.16, 0.3), slot)


def creeper(mesh, path, size=0.07, per_metre=26, spread=0.06, slot=None):
    """A woody strand along the path's points, hung with leaves."""
    slot = slot or rng.choice(LEAVES)
    path = [Vector(point) for point in path]
    for a, b in zip(path, path[1:]):
        mesh.cylinder(a, b, 0.008, "BarkDark", segments=3)
        for _ in range(round((b - a).length * per_metre)):
            jitter = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * spread
            at = a.lerp(b, rng.random()) + jitter
            leaf(mesh, at, (rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.8, 0.3)),
                 size * rng.uniform(0.7, 1.4), slot)


def bramble(mesh, spot, reach=0.6, height=0.45, canes=7):
    """Arching canes from one root, leafy all along."""
    surface = turf.Surface(mesh)
    root = Vector((spot[0], spot[1], surface.height_at(spot[0], spot[1]) - 0.02))
    slot = rng.choice(LEAVES)
    for k in range(canes):
        angle = math.tau * k / canes + rng.uniform(-0.4, 0.4)
        out = Vector((math.cos(angle), math.sin(angle), 0.0)) * reach * rng.uniform(0.6, 1.1)
        rise = Vector((0.0, 0.0, height * rng.uniform(0.6, 1.2)))
        path = (root, root + out * 0.3 + rise * 0.85, root + out * 0.7 + rise, root + out + rise * 0.45)
        creeper(mesh, path, size=0.065, per_metre=30, spread=0.05, slot=slot)


def iron_bar(mesh, path, radius=0.018):
    """A thin rusted bar, bent through the path's points."""
    for a, b in zip(path, path[1:]):
        mesh.cylinder(Vector(a), Vector(b), radius, IRON, segments=4)


MOSS_SIDES = 8
MOSS_LOWEST = 0.05  # metres: moss grows on stones, not on the bare ground beside them
MOSS_DRAPE = 0.05  # how far a cushion's rim follows the surface down or up before it stops


def moss(mesh, spots, slot=MOSS):
    """A low cushion at every (x, y, radius) on what lies under it, with a smaller patch beside it. Unlike
    turf.moss_cushions its rim never runs far down a drop, which would draw a green spike off a narrow top."""
    surface = turf.Surface(mesh)
    for x, y, radius in spots:
        _cushion(mesh, surface, (x, y, radius), slot)
        angle = rng.uniform(0.0, math.tau)
        _cushion(mesh, surface, (x + math.cos(angle) * radius, y + math.sin(angle) * radius, radius * 0.55), slot)


def _cushion(mesh, surface, spot, slot):
    x, y, radius = spot
    middle = surface.height_at(x, y)
    if middle < MOSS_LOWEST:
        return
    rim = []
    for k in range(MOSS_SIDES):
        angle = math.tau * k / MOSS_SIDES
        reach = radius * rng.uniform(0.4, 1.2)
        px, py = x + math.cos(angle) * reach, y + math.sin(angle) * reach
        z = surface.height_at(px, py)
        if abs(z - middle) > MOSS_DRAPE:
            px, py, z = x + (px - x) * 0.35, y + (py - y) * 0.35, middle - MOSS_DRAPE * 0.4
        rim.append(Vector((px, py, z + 0.008)))
    top = Vector((x, y, middle + 0.022))
    for k in range(MOSS_SIDES):
        mesh.poly([rim[k], rim[(k + 1) % MOSS_SIDES], top], slot, (0, 0, 1))


def ring_of(centre, radius, count, wander=0.2, start=0.0):
    """Plan points round a centre, unevenly spaced: where growth gathers at a foot."""
    points = []
    for k in range(count):
        angle = start + math.tau * (k + rng.uniform(-0.35, 0.35)) / count
        r = radius * (1.0 + rng.uniform(-wander, wander))
        points.append((centre[0] + math.cos(angle) * r, centre[1] + math.sin(angle) * r))
    return points


def built_so_far(mesh):
    """A mark for moved() and tilt_about(). A set, because bmesh reuses the places of removed vertices."""
    return set(mesh.bm.verts)


def built_since(mesh, mark):
    return [vert for vert in mesh.bm.verts if vert not in mark]


def tilt_about(mesh, mark, pivot, degrees):
    """Leans everything built after the mark about the pivot (degrees about x, y, z)."""
    turn = Euler([math.radians(a) for a in degrees]).to_matrix()
    pivot = Vector(pivot)
    for vert in built_since(mesh, mark):
        vert.co = pivot + turn @ (vert.co - pivot)


def moved(mesh, mark, centre, turn):
    """Turns everything built round the origin after the mark (degrees) and carries it to centre."""
    matrix = placement(centre, [math.radians(a) for a in turn])
    for vert in built_since(mesh, mark):
        vert.co = matrix @ vert.co


BRICK = (0.22, 0.105, 0.065)
BRICK_SLOTS = ("Brick", "Brick", "Brick", "Brick", "Brick", "Terracotta")
BRICK_JITTER = 0.008


def brick(mesh, centre, turn=(0.0, 0.0, 0.0), slot=None):
    """One weathered brick with crumbled corners; turn in degrees."""
    matrix = placement(centre, [math.radians(a) for a in turn])
    length, width, thick = (side / 2 for side in BRICK)
    length *= rng.uniform(0.7, 1.0)

    def corner(x, y, z):
        jitter = Vector([rng.uniform(-BRICK_JITTER, BRICK_JITTER) for _ in range(3)])
        return matrix @ (Vector((x * length, y * width, z * thick)) + jitter)

    front = [corner(-1, -1, -1), corner(1, -1, -1), corner(1, -1, 1), corner(-1, -1, 1)]
    back = [corner(-1, 1, -1), corner(1, 1, -1), corner(1, 1, 1), corner(-1, 1, 1)]
    mesh.hexahedron(front, back, slot or rng.choice(BRICK_SLOTS))


def brickwork(mesh, size, centre, turn=(0.0, 0.0, 0.0)):
    """A lump of wall that fell in one piece: size = (length, courses), one brick thick, its ends stepped."""
    length, courses = size
    mark = built_so_far(mesh)
    step = BRICK[0] + JOINT
    for row in range(courses):
        count = round(length / step)
        for k in range(count):
            if (k in (0, count - 1) and rng.random() < 0.45) or (row == courses - 1 and rng.random() < 0.3):
                continue
            x = -length / 2 + step * (k + 0.5 + 0.5 * (row % 2))
            brick(mesh, (x, 0.0, row * (BRICK[2] + JOINT)), (0.0, 0.0, rng.uniform(-2, 2)))
    mesh.box((0.0, 0.0, (courses - 2) * (BRICK[2] + JOINT) / 2), (length * 0.7, BRICK[1] * 0.7,
             (courses - 1) * (BRICK[2] + JOINT)), MORTAR)
    moved(mesh, mark, centre, turn)


def drum(mesh, radius, length, matrix, sides=32, ragged=0.0, slot=STONE):
    """A column drum along its own z from 0 to length, chipped round its joints; ragged: how broken its top is."""
    rings = []
    for level, z in enumerate((0.0, 0.035, length - 0.035, length)):
        inset = 0.025 if level in (0, 3) else 0.0
        ring = []
        for k in range(sides):
            angle = math.tau * k / sides
            r = radius - inset - rng.uniform(0.0, 0.006) - (0.022 if k % 2 else 0.0)
            if rng.random() < 0.04:
                r -= rng.uniform(0.02, 0.05)
            height = z + (rng.uniform(-ragged, ragged) if level >= 2 else 0.0)
            ring.append(matrix @ Vector((r * math.cos(angle), r * math.sin(angle), height)))
        rings.append(ring)
    centre = matrix @ Vector((0.0, 0.0, length / 2))
    for near, far in zip(rings, rings[1:]):
        for k in range(sides):
            corners = [near[k], near[(k + 1) % sides], far[(k + 1) % sides], far[k]]
            outward = sum(corners, Vector()) / 4 - centre
            mesh.poly(corners[:3], slot, outward)
            mesh.poly([corners[0], corners[2], corners[3]], slot, outward)
    for ring, z in ((rings[0], 0.0), (rings[-1], length)):
        middle = matrix @ Vector((rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), z + (ragged if z else 0.0)))
        for k in range(sides):
            mesh.poly([ring[k], ring[(k + 1) % sides], middle], RUIN if ragged and z else slot, middle - centre)


def build_piece(name, build, seed):
    """One finished object in the current scene."""
    rng.seed(f"{seed}:{name}")
    mesh = canal_kit.Mesh()
    build(mesh)
    return ground_piece.finish(mesh, name)


def export_piece(name, build, seed):
    """Builds one piece in an empty scene and writes its FBX (at canal_kit's path for the name) and .blend."""
    ground_piece.new_scene()
    piece = build_piece(name, build, seed)
    canal_kit.export(piece, name)
    save_blend(name)
    return piece


def save_blend(name):
    canal_kit.BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((canal_kit.BLEND_ROOT / f"{name}.blend").resolve()))


def preview_if_asked(piece, name):
    """canal_kit's preview renders of the piece when the script was run with -- --preview <folder>."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--preview" in args:
        canal_kit.render_previews(piece, args[args.index("--preview") + 1], name, canal_kit.PreviewStaging())


def run_pieces(ruins, others, seed):
    """Runs a multi-model script whose `ruins` are built here and whose `others` (canal_kit.Piece) by canal_kit;
    -- --piece <name> picks one, --ruins all of the ruins."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--piece" in args:
        names = [args[args.index("--piece") + 1]]
    else:
        names = list(ruins) if "--ruins" in args else [*ruins, *others]
    for name in names:
        if name in ruins:
            preview_if_asked(export_piece(name, ruins[name], seed), name)
        else:
            canal_kit.run(name, others[name].build, seed, staging=others[name].staging)
