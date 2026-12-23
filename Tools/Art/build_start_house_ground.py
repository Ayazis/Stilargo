"""The ground at the foot of the start house's outer walls and the litter inside its rooms
(docs/start-house-model-contract.md, "Ground and litter").

blender --background --factory-startup --python Tools/Art/build_start_house_ground.py [-- --preview <folder>]
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import ivy_atlas, materials, state
from kit.build import export, join, save_blend
from kit.ivy import IVY_LEAF, atlas_path, load_atlas
from kit.layout import HouseLayout
from kit.litter import HeightStack, SlotMesh, card, chunk, crumb, plaster_slab, pose
from kit.soil_bank import DEPTH, STRIP_LENGTH, Corner, Strip
from kit.weeds import BRAMBLE, FERN, GRASS, KEEP_FOOT, MEADOW, TUFT, WeedSpot, build_weeds, cutout_material

OUTPUT = Path("Assets/_Project/Art/Models/StartHouseGround")
BLEND = Path("Tools/Art/Blend/start_house_ground.blend")
LAYOUT = HouseLayout(18.0, 14.0, 0.0, roof_pitch=math.radians(27))
MEADOW_HEIGHT = 0.04  # where the game lays the grass, above the pivot plane
PLANT_CEILING = 0.74  # plants are pressed down from here, so windows (sill at 0.9 m) stay clear
OVERHANG_FROM = STRIP_LENGTH / 2 + 0.1  # past here a plant is pulled in, so it can't hang far into the doorway
SOIL = "GardenSoil"
# Fallen brickwork: (slot, how often). Mostly the roof tiles' plain fired clay (a brick scan puts mortar joints across
# a single piece), some in the wall's own brick and some furred with old lime.
BRICK_SLOTS = (("RoofTile", 4), ("RoofTileChannel", 3), ("Brick", 2), ("Mortar", 1))
BRICK = (0.21, 0.1, 0.062)
MORTAR_CRUST_SHARE = 0.45
RUBBLE_STONES = ("Mortar", "Stone", "PlasterEdge", SOIL, SOIL, SOIL)
# Fallen plaster: the painted flakes, and the duller render and lime under them.
PLASTER_SLOTS = (("LitterPlaster", 3), ("Mortar", 6), ("PlasterEdge", 1))
TWIG_SLOT = "RotWood"
# Dead leaves: the part of a litter cell the leaf fills, and the one too orange for a year-old drift.
LEAF_CROP = (0.27, 0.2, 0.79, 0.82)
BRIGHT_LEAVES = ("litter_0_1", "litter_1_2")
LEAF_SLOT = "LitterLeaf"
LEAF_SIZE = (0.05, 0.095)
LITTER_HALF = (0.6, 0.2)  # half the footprint of a litter strip
CORNER_HALF = 0.25
STRAY = 0.1


def leaf_rects():
    u_low, v_low, u_high, v_high = LEAF_CROP
    rects = []
    for cell in ivy_atlas.litter_leaves():
        if cell.name not in BRIGHT_LEAVES:
            u0, v0, u1, v1 = cell.leafy_uv_rect()
            rects.append((u0 + (u1 - u0) * u_low, v0 + (v1 - v0) * v_low,
                          u0 + (u1 - u0) * u_high, v0 + (v1 - v0) * v_high))
    return rects


def dead_leaf(mesh, position, rng, lift):
    """One curled leaf; lift (0..1): how high in its drift it lies, which decides how much it may tilt."""
    size = rng.uniform(*LEAF_SIZE)
    tilt = 0.18 + 0.7 * lift
    matrix = pose(position, rng.uniform(0, math.tau), rng.uniform(-tilt, tilt), rng.uniform(-tilt, tilt))
    curl = (rng.uniform(0.05, 0.36), rng.uniform(-0.12, 0.3), rng.uniform(-0.14, 0.14))
    card(mesh, matrix, (size * 0.93, size), rng.choice(leaf_rects()), LEAF_SLOT, curl)


def weighted_slot(choices, rng):
    slots, weights = zip(*choices)
    return rng.choices(slots, weights)[0]


def brick_piece(mesh, stack, spot, rng, length_share):
    """A whole or broken brick coming to rest at spot (x, y)."""
    x, y = spot
    length = BRICK[0] * length_share
    width, thickness = BRICK[1] * rng.uniform(0.85, 1.05), BRICK[2] * rng.uniform(0.85, 1.05)
    base = stack.rest(x, y, min(length, width) / 2, thickness)
    broken = 0 if length_share > 0.9 else (1 if length_share > 0.4 else 2)
    matrix = pose((x, y, base + thickness * 0.36), rng.uniform(0, math.tau), rng.uniform(-0.3, 0.3),
                  rng.uniform(-0.3, 0.3))
    chunk(mesh, matrix, (length, width, thickness), weighted_slot(BRICK_SLOTS, rng), rng, broken)
    if rng.random() < MORTAR_CRUST_SHARE:
        for _ in range(rng.randint(4, 9)):
            stuck = matrix @ Vector((rng.uniform(-0.38, 0.38) * length, rng.uniform(-0.3, 0.3) * width, thickness * 0.5))
            crumb(mesh, stuck, rng.uniform(0.018, 0.04), "Mortar", rng)


def plaster_piece(mesh, stack, spot, radius, rng):
    x, y = spot
    thickness = rng.uniform(0.014, 0.026)
    base = stack.rest(x, y, radius * 0.7, thickness)
    tilt = rng.uniform(0.0, 0.35)
    matrix = pose((x, y, base + thickness * 0.5 + radius * tilt * 0.25), rng.uniform(0, math.tau), tilt)
    plaster_slab(mesh, matrix, radius, thickness, rng, (weighted_slot(PLASTER_SLOTS, rng), "PlasterEdge"))


def twig(mesh, stack, spot, rng):
    """A dry stick: two thin lengths meeting at a kink."""
    x, y = spot
    yaw, length = rng.uniform(0, math.tau), rng.uniform(0.07, 0.22)
    thickness = rng.uniform(0.003, 0.007)
    z = stack.top_at(x, y) + thickness
    for part, turn in ((-0.5, 0.0), (0.5, rng.uniform(-1.0, 1.0))):
        along = Vector((math.cos(yaw + turn), math.sin(yaw + turn), 0.0))
        centre = Vector((x, y, z)) + along * part * length * 0.5
        matrix = pose(centre, yaw + turn, 0.0, rng.uniform(-0.2, 0.2))
        chunk(mesh, matrix, (length * 0.55, thickness, thickness), TWIG_SLOT, rng)


# --- Wall foot ---------------------------------------------------------------------------------------------------

def bank_ground(bank):
    """Where things by the wall come to rest: on the soil, or on the meadow where the soil has sunk under it."""
    return lambda x, y: max(bank.height(x, y), MEADOW_HEIGHT - 0.01)


HEAP_OUT = 0.22  # metres from the wall to a heap's middle
HEAP_RADIUS = 0.3
THICKET_REACH = 0.55


class Patch:
    """The plan area a wall-foot module covers, to draw spots from by their distance to the wall or the corner."""

    def __init__(self, is_corner, features=((), ())):
        """features: (heaps, thickets), the x along the wall of each: where rubble lies bare and where the growth
        stands tall."""
        self.is_corner = is_corner
        self.heaps, self.thickets = features

    def is_heap(self, spot):
        return any(math.hypot(spot[0] - x, spot[1] + HEAP_OUT) < HEAP_RADIUS for x in self.heaps)

    def vigour(self, x):
        """How tall the growth stands at x (0..1): high in a thicket, low between."""
        if self.is_corner:
            return 0.8
        return max((max(0.0, 1.0 - abs(x - centre) / THICKET_REACH) for centre in self.thickets), default=0.0)

    def spot(self, rng, near, far, edge=0.04):
        """A point between near and far metres out."""
        distance = rng.uniform(near, far)
        if self.is_corner:
            angle = rng.uniform(0.04, math.pi / 2 - 0.04)
            return (distance * math.cos(angle), -distance * math.sin(angle))
        half = STRIP_LENGTH / 2 - edge
        return (rng.uniform(-half, half), -distance)

    def count(self, per_strip):
        return round(per_strip * (0.6 if self.is_corner else 1.0))


def rubble(mesh, stack, patch, rng):
    """Fallen brick, plaster and tile: a few heaps against the wall, more strewn about, strays out in the grass."""
    for x in patch.heaps:
        heap_of_rubble(mesh, stack, (x, -HEAP_OUT), rng)
    for _ in range(patch.count(9)):
        brick_piece(mesh, stack, patch.spot(rng, 0.08, 0.6, 0.12), rng, rng.choice((1.0, 1.0, 0.65, 0.5, 0.3)))
    for _ in range(patch.count(4)):
        brick_piece(mesh, stack, patch.spot(rng, 0.55, 0.98, 0.12), rng, rng.choice((1.0, 0.5, 0.3)))
    for _ in range(patch.count(26)):
        radius = 0.025 + 0.085 * rng.random() ** 2.5
        plaster_piece(mesh, stack, patch.spot(rng, radius + 0.03, 0.75, 0.1), radius, rng)
    for _ in range(patch.count(12)):
        x, y = patch.spot(rng, 0.1, 0.75, 0.08)
        base = stack.rest(x, y, 0.035, 0.014)
        matrix = pose((x, y, base + 0.012), rng.uniform(0, math.tau), rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4))
        chunk(mesh, matrix, (rng.uniform(0.06, 0.13), rng.uniform(0.04, 0.09), 0.013), "RoofTile", rng, 2)


def heap_of_rubble(mesh, stack, centre, rng):
    """What came down in one go: bricks, sheets of plaster and a stone or two, piled against the wall."""
    def near(spread):
        return (centre[0] + rng.gauss(0.0, spread), min(-0.07, centre[1] + rng.gauss(0.0, spread * 0.7)))

    for _ in range(3):
        x, y = near(0.1)
        size = rng.uniform(0.11, 0.2)
        base = stack.rest(x, y, size * 0.4, size * 0.5)
        matrix = pose((x, y, base + size * 0.2), rng.uniform(0, math.tau), rng.uniform(-0.3, 0.3),
                      rng.uniform(-0.3, 0.3))
        chunk(mesh, matrix, (size, size * rng.uniform(0.6, 0.8), size * 0.5), "Stone", rng, 2)
    for _ in range(22):
        brick_piece(mesh, stack, near(0.11), rng, rng.choice((1.0, 1.0, 0.7, 0.5, 0.35)))
    for _ in range(9):
        plaster_piece(mesh, stack, near(0.14), rng.uniform(0.04, 0.11), rng)


def grit(mesh, bank, patch, rng):
    """Clods and pebbles that break up the soil's surface and its edge."""
    ground = bank_ground(bank)
    for _ in range(patch.count(520)):
        x, y = patch.spot(rng, 0.03, 1.05, 0.02)
        size = 0.012 + 0.04 * rng.random() ** 3
        if ground(x, y) <= MEADOW_HEIGHT and rng.random() < 0.7:
            continue
        crumb(mesh, (x, y, bank.height(x, y) + size * 0.12), size, rng.choice(RUBBLE_STONES), rng)


def sticks(mesh, stack, patch, rng):
    for _ in range(patch.count(14)):
        twig(mesh, stack, patch.spot(rng, 0.1, 0.9, 0.12), rng)


def fallen_leaves(mesh, stack, patch, rng):
    for _ in range(patch.count(280)):
        x, y = patch.spot(rng, 0.02, 0.6, 0.03)
        y = -0.02 - (-y) * rng.random()
        dead_leaf(mesh, (x, min(y, -0.03), stack.top_at(x, y) + 0.008), rng, 0.2)


def creepers(mesh, bank, patch, rng):
    """Low ivy creeping over the rubble and up the foot of the wall: what breaks the line between them most."""
    cells = ivy_atlas.MAT_CELLS
    for k in range(patch.count(7)):
        x, y = patch.spot(rng, 0.1, 0.55, 0.2)
        for _ in range(rng.randint(2, 3)):
            cell = rng.choice(cells)
            length = rng.uniform(0.3, 0.46)
            cx, cy = x + rng.uniform(-0.18, 0.18), min(-0.08, y + rng.uniform(-0.13, 0.13))
            matrix = pose((cx, cy, max(bank.height(cx, cy), MEADOW_HEIGHT) + rng.uniform(0.035, 0.1)),
                          rng.uniform(0, math.tau), rng.uniform(-0.45, 0.45), rng.uniform(-0.45, 0.45))
            card(mesh, matrix, (length * cell.leafy_aspect(), length), cell.leafy_uv_rect(), IVY_LEAF,
                 (rng.uniform(-0.15, 0.05), rng.uniform(-0.15, 0.05), rng.uniform(-0.06, 0.06)))
        if k % 3 != 2 and not patch.is_corner:
            climbing_sprig(mesh, bank, x, rng)


def climbing_sprig(mesh, bank, x, rng):
    """Ivy shoots up the brick from the soil, to uneven heights."""
    base = bank.height(x, -0.04)
    reach = rng.uniform(0.45, 0.72)
    for _ in range(rng.randint(2, 4)):
        cell = rng.choice((ivy_atlas.TIP, ivy_atlas.TIP, ivy_atlas.EDGE_MAT))
        length = reach * rng.uniform(0.65, 1.0)
        centre = (x + rng.uniform(-0.3, 0.3), -rng.uniform(0.008, 0.045), min(0.7 - length / 2, base + length * 0.42))
        matrix = pose(centre, 0.0, math.pi / 2 + rng.uniform(-0.15, 0.1), rng.uniform(-0.5, 0.5))
        card(mesh, matrix, (length * cell.leafy_aspect(), length), cell.leafy_uv_rect(), IVY_LEAF,
             (rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.05), 0.0))


def plant(bank, spot, kind, scale, key, shape=None):
    x, y = spot
    root = (x, y, max(bank.height(x, y), MEADOW_HEIGHT - 0.02))
    return WeedSpot(root, kind, scale, key, keep=KEEP_FOOT, shape=shape)


def weed_spots(bank, patch, rng, seed):
    """Grass in uneven clumps along the wall, ferns and bramble here and there, short tufts fraying the soil's
    edge."""
    spots = []

    def key():
        return (seed, len(spots), 7)

    for _ in range(patch.count(30)):
        x, y = patch.spot(rng, 0.06, 0.45)
        if not patch.is_heap((x, y)):
            scale = 0.3 + 0.75 * patch.vigour(x) * rng.uniform(0.7, 1.1)
            spots.append(plant(bank, (x, y), GRASS, scale, key(), MEADOW))
    for x in patch.thickets:
        for _ in range(5):
            spot = (x + rng.uniform(-0.18, 0.18), -rng.uniform(0.12, 0.42))
            spots.append(plant(bank, spot, GRASS, rng.uniform(0.9, 1.15), key(), MEADOW))
    for _ in range(patch.count(70)):
        spots.append(plant(bank, patch.spot(rng, 0.3, 1.05), GRASS, rng.uniform(0.7, 2.0), key(), TUFT))
    for _ in range(patch.count(34)):
        spots.append(plant(bank, patch.spot(rng, 0.4, 1.02), GRASS, rng.uniform(0.2, 0.48), key(), MEADOW))
    for _ in range(patch.count(5)):
        spots.append(plant(bank, patch.spot(rng, 0.14, 0.55, 0.2), FERN, rng.uniform(0.5, 0.9), key()))
    for x in patch.thickets or (0.3,):
        spot = (x, -rng.uniform(0.16, 0.32))
        spots.append(plant(bank, spot, BRAMBLE, rng.uniform(0.7, 0.95), key()))
    return spots


def keep_out_of_wall(is_corner):
    """Presses whatever grew into the wall or the house back against its face, and tall plants down."""
    def inside(point):
        x, y, z = point
        if z > PLANT_CEILING:
            z = PLANT_CEILING + (z - PLANT_CEILING) * 0.15
        if y < -DEPTH:
            y = -DEPTH + (y + DEPTH) * 0.3
        if not is_corner:
            if abs(x) > OVERHANG_FROM:
                x = math.copysign(OVERHANG_FROM + (abs(x) - OVERHANG_FROM) * 0.3, x)
            return Vector((x, min(y, 0.03), z))
        if x < -0.03 and y > 0.03:
            x, y = (-0.03, y) if x > -y else (x, 0.03)
        return Vector((x, y, z))

    return inside


def clamp_object(obj, inside):
    for vertex in obj.data.vertices:
        vertex.co = inside(vertex.co)


def share_materials(obj):
    """kit.weeds makes new materials on every call; a model's slot must be `WeedGrass`, never `WeedGrass.001`."""
    for index, material in enumerate(obj.data.materials):
        base = material.name.split(".")[0]
        if material.name != base:
            obj.data.materials[index] = bpy.data.materials[base]
            bpy.data.materials.remove(material)


def wall_foot(name, bank, seed, features):
    rng = random.Random(seed)
    is_corner = isinstance(bank, Corner)
    patch = Patch(is_corner, features)
    mesh = SlotMesh()
    bank.build(mesh, SOIL)
    stack = HeightStack(bank_ground(bank))
    rubble(mesh, stack, patch, rng)
    grit(mesh, bank, patch, rng)
    sticks(mesh, stack, patch, rng)
    fallen_leaves(mesh, stack, patch, rng)
    creepers(mesh, bank, patch, rng)
    ground = mesh.to_object(name)
    weeds = build_weeds(weed_spots(bank, patch, rng, seed))
    share_materials(weeds)
    model = join((ground, weeds), ground, name)
    clamp_object(model, keep_out_of_wall(is_corner))
    return model


# --- Litter inside -----------------------------------------------------------------------------------------------

def floor_stack():
    return HeightStack(lambda x, y: 0.0)


def wall_spot(rng, spread, margin):
    """A spot in a litter strip, crowding towards the wall (y = +0.2), in heaps along it; a few stray further out."""
    half_x, half_y = LITTER_HALF
    while True:
        x = rng.uniform(-half_x + margin, half_x - margin)
        if rng.random() < 0.35 + noise.noise(Vector((x * 4.0, spread, 0.3))) * 1.3 + 0.45 * (1 - abs(x) / half_x):
            break
    out = 2 * half_y * rng.random() ** 1.9
    if rng.random() < 0.04:
        out = 2 * half_y + rng.uniform(0.0, STRAY - margin)
    return (x, half_y - max(margin, out))


def indoors(point):
    """Nothing through the floor or the wall behind."""
    return Vector((point.x, min(point.y, LITTER_HALF[1]), max(point.z, 0.001)))


def fines(mesh, stack, rng, slots, count):
    for _ in range(count):
        x, y = wall_spot(rng, 5.0, 0.01)
        size = 0.006 + 0.018 * rng.random() ** 2
        crumb(mesh, (x, y, stack.top_at(x, y) + size * 0.2), size, rng.choice(slots), rng)


def plaster_litter(name, seed):
    rng = random.Random(seed)
    mesh, stack = SlotMesh(), floor_stack()
    for radius in sorted((0.014 + 0.068 * rng.random() ** 2.2 for _ in range(130)), reverse=True):
        plaster_piece(mesh, stack, wall_spot(rng, seed, radius), radius, rng)
    for _ in range(3):
        brick_piece(mesh, stack, wall_spot(rng, seed, 0.08), rng, rng.uniform(0.25, 0.4))
    for k in range(2):
        leaning_slab(mesh, rng, rng.uniform(-0.45, 0.0) + k * 0.45)
    for _ in range(6):
        twig(mesh, stack, wall_spot(rng, seed, 0.12), rng)
    fines(mesh, stack, rng, ("Mortar", "PlasterEdge", "Mortar", SOIL, SOIL), 750)
    mesh.clamp(indoors)
    return mesh.to_object(name)


def leaning_slab(mesh, rng, x):
    """A larger sheet of plaster that slid down and still leans on the wall."""
    radius = rng.uniform(0.07, 0.11)
    lean = rng.uniform(0.7, 1.05)
    centre = (x, LITTER_HALF[1] - radius * math.cos(lean) * 0.75, radius * math.sin(lean) * 0.7)
    plaster_slab(mesh, pose(centre, 0.0, lean, rng.uniform(-0.2, 0.2)), radius, 0.02, rng)


def brick_litter(name, seed):
    rng = random.Random(seed)
    mesh, stack = SlotMesh(), floor_stack()
    for share in sorted((rng.choice((1.0, 1.0, 0.7, 0.55, 0.4, 0.3, 0.3, 0.22)) for _ in range(30)), reverse=True):
        brick_piece(mesh, stack, wall_spot(rng, seed, 0.11 if share > 0.6 else 0.06), rng, share)
    for _ in range(55):
        x, y = wall_spot(rng, seed, 0.03)
        size = 0.02 + 0.035 * rng.random() ** 2
        matrix = pose((x, y, stack.rest(x, y, size / 2, size * 0.6) + size * 0.25), rng.uniform(0, math.tau),
                      rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5))
        chunk(mesh, matrix, (size, size * rng.uniform(0.6, 0.9), size * 0.6), weighted_slot(BRICK_SLOTS, rng), rng, 2)
    for _ in range(14):
        radius = rng.uniform(0.02, 0.055)
        plaster_piece(mesh, stack, wall_spot(rng, seed, radius), radius, rng)
    fines(mesh, stack, rng, ("Mortar", "Mortar", "RoofTile", "RoofTileChannel", SOIL, SOIL), 700)
    mesh.clamp(indoors)
    return mesh.to_object(name)


def leaf_spot(rng, seed, margin):
    """Like wall_spot, but without bare gaps: thick along the wall, thinning into single leaves outward."""
    half_x, half_y = LITTER_HALF
    while True:
        x = rng.uniform(-half_x + margin, half_x - margin)
        heap = 0.95 + noise.noise(Vector((x * 4.5, seed, 0.3))) * 0.7 - 0.5 * max(0.0, abs(x) / half_x - 0.6) / 0.4
        if rng.random() < heap:
            break
    taper = min(1.0, 0.3 + (half_x - abs(x)) / 0.22)
    reach = 2 * half_y * taper * (0.75 + 0.55 * noise.noise(Vector((x * 7.0, seed, 4.0))))
    out = reach * rng.random() ** 2.0
    if rng.random() < 0.06:
        out = rng.uniform(0.2, 2 * half_y + STRAY - margin)
    return (x, half_y - max(margin * rng.random(), out))


def drift(mesh, rng, count, spot, depth):
    """Leaves lying on each other: spot() -> (x, y), depth(x, y) the drift's height there."""
    for _ in range(count):
        x, y = spot()
        height = depth(x, y)
        lift = rng.random() ** 0.8
        dead_leaf(mesh, (x, y, 0.006 + height * lift), rng, lift if height > 0.02 else 0.0)


def leaf_litter(name, seed):
    rng = random.Random(seed)
    mesh = SlotMesh()
    half_x, half_y = LITTER_HALF
    margin = LEAF_SIZE[1] / 2

    def depth(x, y):
        heap = 0.55 + noise.noise(Vector((x * 3.3, seed, 1.0))) * 1.0
        ends = min(1.0, (half_x - abs(x)) / 0.3)
        out = max(0.0, 1.0 - (half_y - y) / (2 * half_y))
        return max(0.0, 0.11 * heap * ends * out ** 1.8)

    drift(mesh, rng, 540, lambda: leaf_spot(rng, seed, margin), depth)
    stack = floor_stack()
    for _ in range(9):
        x, y = wall_spot(rng, seed, 0.11)
        twig(mesh, HeightStack(depth), (x, y), rng)
    for _ in range(12):
        radius = rng.uniform(0.01, 0.028)
        plaster_piece(mesh, stack, wall_spot(rng, seed, radius), radius, rng)
    fines(mesh, stack, rng, (SOIL, SOIL, "Mortar"), 260)
    mesh.clamp(indoors)
    return mesh.to_object(name)


def corner_leaves(name, seed):
    """A drift in an inside corner: the walls are at -X and +Y."""
    rng = random.Random(seed)
    mesh = SlotMesh()
    size, margin = 2 * CORNER_HALF, LEAF_SIZE[1] / 2

    def spot():
        while True:
            u, v = size * rng.random() ** 1.4, size * rng.random() ** 1.4
            if math.hypot(u, v) < size * (1.0 + 0.3 * noise.noise(Vector((u * 7, v * 7, seed)))):
                return (-CORNER_HALF + max(margin, u), CORNER_HALF - max(margin, v))

    def depth(x, y):
        distance = math.hypot(x + CORNER_HALF, CORNER_HALF - y)
        return 0.15 * max(0.0, 1.0 - distance / size) ** 1.5

    def in_corner(point):
        return Vector((max(point.x, -CORNER_HALF), min(point.y, CORNER_HALF), max(point.z, 0.001)))

    drift(mesh, rng, 320, spot, depth)
    for _ in range(5):
        x, y = spot()
        twig(mesh, HeightStack(depth), (x * 0.7, y * 0.7 + 0.05), rng)
    for _ in range(60):
        x, y = spot()
        crumb(mesh, (x, y, 0.004), rng.uniform(0.008, 0.02), rng.choice((SOIL, "LitterPlaster")), rng)
    mesh.clamp(in_corner)
    return mesh.to_object(name)


# --- Build -------------------------------------------------------------------------------------------------------

# (name, bank, seed, (x of each rubble heap, x of each thicket))
WALL_FEET = (("WallFootA_200", Strip(12.7), 31, ((0.3,), (-0.55,))),
             ("WallFootB_200", Strip(48.2), 57, ((-0.68,), (-0.05, 0.6))),
             ("WallFootCorner", Corner(23.9), 83, ((), ())))
LITTER = (("LitterPlasterA", plaster_litter, 101), ("LitterPlasterB", plaster_litter, 137),
          ("LitterBrickA", brick_litter, 151), ("LitterBrickB", brick_litter, 179),
          ("LitterLeavesA", leaf_litter, 191), ("LitterLeavesB", leaf_litter, 223),
          ("LitterLeavesC", leaf_litter, 241), ("LitterLeavesCorner", corner_leaves, 263))


def report(obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    points = [v.co for v in mesh.vertices]
    low = [min(p[k] for p in points) for k in range(3)]
    high = [max(p[k] for p in points) for k in range(3)]
    size = " x ".join(f"{b - a:.2f}" for a, b in zip(low, high))
    bounds = ", ".join(f"{axis} {a:.2f}..{b:.2f}" for axis, a, b in zip("xyz", low, high))
    slots = sorted({mesh.materials[p.material_index].name for p in mesh.polygons})
    print(f"MODEL {obj.name}: {len(mesh.loop_triangles)} tris, {size} m ({bounds}), slots {slots}")


def prepare_materials():
    # The town's damp band on wall feet is a bake look these slots don't have in Unity.
    materials.DAMP_DARKENING = 0.0
    materials.make_materials(LAYOUT)
    cutout_material(IVY_LEAF, load_atlas("albedo"), (atlas_path("normal"), (1.0, 1.0, 1.0)))


def build_all():
    state.begin(LAYOUT, None)
    models = {name: wall_foot(name, bank, seed, features) for name, bank, seed, features in WALL_FEET}
    models.update({name: build(name, seed) for name, build, seed in LITTER})
    for name, obj in models.items():
        report(obj)
        export(obj, OUTPUT / f"{name}.fbx")
    return models


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    prepare_materials()
    models = build_all()
    save_blend(BLEND)
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--preview" in arguments:
        from start_house_ground_preview import render
        render(models, Path(arguments[arguments.index("--preview") + 1]))


if __name__ == "__main__":
    main()
