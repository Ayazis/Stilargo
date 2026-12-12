"""Where the wall meets the street: soil and grit piled against the plinth, moss cushions on its ledge, and around a
ruin, the soil a century built up against its walls: an irregular patch of leaf-strewn soil, lobed and holed, its edge
sunk under the paving and strewn with pebbles (and, by the callers, litter and grass) so it doesn't end on a cut line.

The damp band at the wall's foot is in the materials (add_damp), baked into the sheet.
"""
import math

from mathutils import Vector, noise

from kit import state
from kit.broken_wall import chance
from kit.masonry import reaching_below_plinth
from kit.openings import in_opening_column

# Soil and grit piled against the foot of the walls, so the house doesn't meet the street along one clean line: this
# many lumps per metre of wall, each this wide (along, out) and tall (metres), up to this far out from the plinth.
DEBRIS_PER_METRE = 22
DEBRIS_LUMP_WIDTH = (0.08, 0.3)
DEBRIS_LUMP_HEIGHT = (0.008, 0.03)
DEBRIS_REACH = 0.2
DEBRIS_GRIT_SHARE = 0.25
# Moss on the plinth's ledge grows as low, spreading cushions: (along the wall, out, tall) as shares of a drawn size,
# a quarter sunk into the stone.
MOSS_CUSHION_SHAPE = (4.0, 2.2, 1.0)
MOSS_CUSHION_SINK = 0.25
# Soil a century built up against a ruin's walls: highest against the plinth, sloping out to nothing this far (metres);
# its height there and its reach wander along the wall (noise waves per metre). It rounds the corners (this many steps
# round each) and is flat in front of a door (this far past its sides, rising over the next stretch).
BANK_REACH = (0.9, 1.7)
BANK_WANDER = 0.45
BANK_STEP = 0.2  # metres between its cross-sections along the wall
BANK_RINGS = 7
BANK_CORNER_STEPS = 6
BANK_DOOR_CLEARANCE = (0.3, 0.6)
# Its edge sinks this far under the street, so the paving runs over it along a wavy line instead of the soil ending
# on top of it. That line wanders in lobes (this share of the reach, noise this many waves per metre), and in its outer
# part (past this share of the reach) holes sink under the paving where noise (this many waves per metre) is above
# this, this far down, so the soil thins out into patches.
BANK_EDGE_SINK = 0.03
BANK_FLAT = 0.005  # metres: no higher than this all across, a stretch of bank is not built
BANK_LOBES = 0.35
BANK_LOBE_WAVES = 1.6
BANK_HOLES_FROM = 0.55
BANK_HOLE_WAVES = 1.8
BANK_HOLE_ABOVE = 0.15
BANK_HOLE_SINK = 0.08
BANK_MATERIAL = "LeafSoil"
# Pebbles along the bank's edge, where the soil meets the paving: one every this far along it (metres), this share of
# the reach out (around where the soil dips under the paving), this wide and tall, low pyramids of this many sides
# sunk this share of their height into the ground.
EDGE_PEBBLE_STEP = 0.22
EDGE_SHARE = (0.8, 1.02)
PEBBLE_WIDTH = (0.03, 0.08)
PEBBLE_HEIGHT = (0.012, 0.03)
PEBBLE_SIDES = 5
PEBBLE_SINK = 0.3
PEBBLE_MATERIAL = "Grit"


def build_debris(mesh, side, holes):
    """Soil and grit piled against the plinth, half sunk into the street, so the wall meets the ground along a ragged
    edge. None in front of the door, where the step stands."""
    rng = state.debris_rng
    plinth_proud = state.layout.plinth_proud
    doors = reaching_below_plinth(holes)
    for _ in range(int(side.length * DEBRIS_PER_METRE)):
        s = rng.uniform(-plinth_proud, side.length + plinth_proud)
        along, out = rng.uniform(*DEBRIS_LUMP_WIDTH), rng.uniform(*DEBRIS_LUMP_WIDTH)
        height = rng.uniform(*DEBRIS_LUMP_HEIGHT)
        d = plinth_proud + rng.uniform(-0.02, DEBRIS_REACH) * rng.random()
        material = "Grit" if rng.random() < DEBRIS_GRIT_SHARE else "Soil"
        if any(door.left - 0.4 < s < door.right + 0.4 for door in doors):
            continue
        centre = side.point(s, 0.0, d)
        world_size = side.along * along + side.outward * out
        mesh.lump(centre, (abs(world_size.x) + 0.01, abs(world_size.y) + 0.01, height * 2), material)


def build_moss_cushions(mesh, side, holes):
    """Moss cushions on the ledge of the plinth, flattened against the stone; dirt and run-off come from the bake."""
    rng = state.rng
    plinth = state.layout.plinth
    for _ in range(rng.randint(10, 16)):
        s = rng.uniform(0.1, side.length - 0.1)
        if in_opening_column(holes, s, 0.0, plinth + 0.1):
            continue
        out = rng.uniform(0.02, 0.06)
        size = rng.uniform(0.03, 0.07)
        along, across, tall = (size * share for share in MOSS_CUSHION_SHAPE)
        world_size = side.along * along + side.outward * across
        mesh.lump(side.point(s, plinth + tall * MOSS_CUSHION_SINK, out),
                  (abs(world_size.x) + 0.01, abs(world_size.y) + 0.01, tall), "MossClump")


class SoilBank:
    """The soil built up against one wall of a ruin. build_up: its height against the plinth (metres, lowest and
    highest); doors: the wall's openings at ground level."""

    def __init__(self, side, build_up, doors):
        self.side = side
        self.build_up = build_up
        self.doors = doors

    def height_at(self, s, out):
        """Its height `out` metres out from the plinth's face, at s along the wall."""
        return bank_height(self.top(s), min(1.0, max(0.0, out / self.reach(s))))

    def top(self, s):
        low, high = self.build_up
        return (low + (high - low) * self.wander(s, 1.9)) * self.door_fade(s)

    def reach(self, s):
        lobes = 1.0 + BANK_LOBES * noise.noise(Vector((s * BANK_LOBE_WAVES, self.side.index * 5.9, 3.1)))
        return (BANK_REACH[0] + (BANK_REACH[1] - BANK_REACH[0]) * self.wander(s, 7.3)) * lobes

    def wander(self, s, seed):
        return min(1.0, max(0.0, 0.5 + noise.noise(Vector((s * BANK_WANDER, self.side.index * 3.7, seed)))))

    def door_fade(self, s):
        clear, rise = BANK_DOOR_CLEARANCE
        fade = 1.0
        for door in self.doors:
            past = max(door.left - s, s - door.right)
            fade = min(fade, min(1.0, max(0.0, (past - clear) / rise)))
        return fade

    def build(self, mesh):
        """Its cross-sections along the wall, from one corner of the plinth to the other."""
        side, proud = self.side, state.layout.plinth_proud
        steps = int(round((side.length + 2 * proud) / BANK_STEP))
        rows = []
        for k in range(steps + 1):
            s = -proud + k * (side.length + 2 * proud) / steps
            rows.append(cross_section(side.point(s, 0.0, proud), side.outward, self.shape_at(s)))
        build_bank_strip(mesh, rows)

    def shape_at(self, s):
        """(top, reach) at s along the wall."""
        return self.top(s), self.reach(s)

    def lift(self, point):
        """`point` (on the ground by this wall) raised onto the bank, its holes included."""
        offset = Vector(point) - self.side.origin
        s, out = offset.dot(self.side.along), offset.dot(self.side.outward) - state.layout.plinth_proud
        share = out / self.reach(s)
        height = self.height_at(s, out) - hole_sink(point, share)
        return Vector((point[0], point[1], point[2] + height))

    def edge_point(self, s, share):
        """A point on the street `share` of the bank's reach out from the plinth, at s along the wall."""
        return self.side.point(s, 0.0, state.layout.plinth_proud + self.reach(s) * share)

    def edge_points(self, step, key):
        """Points along the bank's edge, every `step` metres along the wall, wandering in and out across it; none in
        front of a door."""
        points = []
        for k in range(int(self.side.length / step) + 1):
            s = (k + chance(*key, k, 1)) * step
            if s > self.side.length or self.door_fade(s) < 1.0:
                continue
            share = EDGE_SHARE[0] + (EDGE_SHARE[1] - EDGE_SHARE[0]) * chance(*key, k, 2)
            points.append(self.edge_point(s, share))
        return points


def build_edge_pebbles(mesh, bank):
    """Pebbles strewn along the bank's edge, half sunk into the street and the soil."""
    key = (bank.side.index, 851)
    for k, point in enumerate(bank.edge_points(EDGE_PEBBLE_STEP, key)):
        width = PEBBLE_WIDTH[0] + (PEBBLE_WIDTH[1] - PEBBLE_WIDTH[0]) * chance(*key, k, 3)
        height = PEBBLE_HEIGHT[0] + (PEBBLE_HEIGHT[1] - PEBBLE_HEIGHT[0]) * chance(*key, k, 4)
        ground = max(0.0, bank.lift(point).z)
        build_pebble(mesh, (point.x, point.y, ground - height * PEBBLE_SINK), (width, height), (*key, k))


def build_pebble(mesh, base, size, key):
    """A low pyramid: PEBBLE_SIDES faces from an irregular ring round `base` up to an off-centre top."""
    width, height = size
    x, y, z = base
    turn = math.tau * chance(*key, 5)
    ring = []
    for k in range(PEBBLE_SIDES):
        angle = turn + math.tau * k / PEBBLE_SIDES
        reach = width / 2 * (0.7 + 0.6 * chance(*key, k, 6))
        ring.append(Vector((x + math.cos(angle) * reach, y + math.sin(angle) * reach, z)))
    top = Vector((x + width * (chance(*key, 7) - 0.5) * 0.3, y + width * (chance(*key, 8) - 0.5) * 0.3, z + height))
    for k in range(PEBBLE_SIDES):
        mesh.poly([ring[k], ring[(k + 1) % PEBBLE_SIDES], top], PEBBLE_MATERIAL, (0, 0, 1))


def build_bank_corner(mesh, before, after):
    """The bank round the corner where wall `before` ends and wall `after` (the next, counter-clockwise) starts: a fan
    from the plinth's corner between the two walls' outward directions, blending their banks."""
    proud = state.layout.plinth_proud
    corner = before.side.point(before.side.length, 0.0, proud) + before.side.along * proud
    (top_a, reach_a), (top_b, reach_b) = before.shape_at(before.side.length), after.shape_at(0.0)
    rows = []
    for k in range(BANK_CORNER_STEPS + 1):
        t = k / BANK_CORNER_STEPS
        direction = (before.side.outward * (1.0 - t) + after.side.outward * t).normalized()
        rows.append(cross_section(corner, direction, (top_a + (top_b - top_a) * t, reach_a + (reach_b - reach_a) * t)))
    build_bank_strip(mesh, rows)


def cross_section(foot, outward, shape):
    """The bank's points from `foot` (against the plinth) outward: shape is its (top, reach) there."""
    top, reach = shape
    points = []
    for ring in range(BANK_RINGS + 1):
        t = ring / BANK_RINGS
        height = bank_height(top, t)
        points.append(foot + outward * (reach * t) + Vector((0.0, 0.0, height)))
    return points


def bank_height(top, t):
    """The bank's height a share t of the way out: a smooth slope from `top` down to just under the street."""
    return top * (1.0 - t * t * (3.0 - 2.0 * t)) - BANK_EDGE_SINK * t * t


def build_bank_strip(mesh, rows):
    """Quads between neighbouring cross-sections, holed in their outer part; flat stretches (in front of a door) are
    left out."""
    for a, b in zip(rows, rows[1:]):
        if max(point.z for point in (*a, *b)) < BANK_FLAT:
            continue
        a, b = holed(a), holed(b)
        for ring in range(BANK_RINGS):
            mesh.poly([a[ring], b[ring], b[ring + 1], a[ring + 1]], BANK_MATERIAL, (0, 0, 1))


def holed(row):
    """A cross-section with its outer points sunk under the paving where the bank's holes are."""
    return [point - Vector((0.0, 0.0, hole_sink(point, ring / BANK_RINGS))) for ring, point in enumerate(row)]


def hole_sink(point, share):
    """How far the bank's holes sink it at a point (world) `share` of its reach out: only in its outer part, and not at
    its very edge, which is sunk already."""
    if not BANK_HOLES_FROM < share < 1.0:
        return 0.0
    hole = noise.noise(Vector((point[0] * BANK_HOLE_WAVES, point[1] * BANK_HOLE_WAVES, 13.7)))
    return BANK_HOLE_SINK * min(1.0, max(0.0, (hole - BANK_HOLE_ABOVE) / BANK_HOLE_ABOVE))


class GroundSurface:
    """The ground round a building as it is now: its soil banks (SoilBank, with their holes and their edge sunk under
    the street) and the rubble mounds outside (kit.rubble.Mound) over the street at height 0; for plants and litter to
    lie on."""

    def __init__(self, banks, mounds):
        self.banks = banks
        self.mounds = mounds

    def height_at(self, x, y):
        heights = [0.0]
        for bank in self.banks:
            offset = Vector((x, y, 0.0)) - bank.side.origin
            if offset.dot(bank.side.outward) >= 0.0:
                heights.append(bank.lift((x, y, 0.0)).z)
        heights += [mound.centre.z + mound.surface_at(x, y) for mound in self.mounds]
        return max(heights)
