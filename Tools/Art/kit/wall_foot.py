"""Where the wall meets the street: soil and grit piled against the plinth, moss cushions on its ledge, and around a
ruin, the soil a century built up against its walls.

The damp band at the wall's foot is in the materials (add_damp), baked into the sheet.
"""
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
BANK_RINGS = 5
BANK_CORNER_STEPS = 6
BANK_DOOR_CLEARANCE = (0.3, 0.6)
# Its edge sinks this far under the street, so the paving runs over it along a wavy line instead of the soil ending
# on top of it; grit, soil and moss lumps scattered across that line (this many per cross-section, this far either
# side of it, this wide and tall, metres) break it up further.
BANK_EDGE_SINK = 0.03
BANK_FLAT = 0.005  # metres: no higher than this all across, a stretch of bank is not built
EDGE_LUMPS = 2
EDGE_LUMP_SCATTER = 0.35
EDGE_LUMP_WIDTH = (0.08, 0.3)
EDGE_LUMP_HEIGHT = (0.015, 0.05)
EDGE_LUMP_MATERIALS = ("Grit", "Grit", "Soil", "MossClump")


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
        return BANK_REACH[0] + (BANK_REACH[1] - BANK_REACH[0]) * self.wander(s, 7.3)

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
        """`point` (on the ground by this wall) raised onto the bank."""
        offset = Vector(point) - self.side.origin
        out = offset.dot(self.side.outward) - state.layout.plinth_proud
        return Vector((point[0], point[1], point[2] + self.height_at(offset.dot(self.side.along), out)))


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
    """Quads between neighbouring cross-sections; flat stretches (in front of a door) are left out."""
    for a, b in zip(rows, rows[1:]):
        if max(point.z for point in (*a, *b)) < BANK_FLAT:
            continue
        for ring in range(BANK_RINGS):
            mesh.poly([a[ring], b[ring], b[ring + 1], a[ring + 1]], "Soil", (0, 0, 1))
        build_edge_lumps(mesh, a[-1], a[-2])


def build_edge_lumps(mesh, edge, inner):
    """Lumps of grit, soil and moss scattered across the bank's edge at `edge`, out from `inner`, its ring inside."""
    outward = (edge - inner).normalized()
    across = outward.cross(Vector((0.0, 0.0, 1.0)))
    key = (round(edge.x * 1000), round(edge.y * 1000))
    for n in range(EDGE_LUMPS):
        out = (chance(*key, n, 1) * 2.0 - 1.0) * EDGE_LUMP_SCATTER
        side = (chance(*key, n, 2) * 2.0 - 1.0) * BANK_STEP
        width = EDGE_LUMP_WIDTH[0] + (EDGE_LUMP_WIDTH[1] - EDGE_LUMP_WIDTH[0]) * chance(*key, n, 3)
        tall = EDGE_LUMP_HEIGHT[0] + (EDGE_LUMP_HEIGHT[1] - EDGE_LUMP_HEIGHT[0]) * chance(*key, n, 4)
        material = EDGE_LUMP_MATERIALS[int(chance(*key, n, 5) * len(EDGE_LUMP_MATERIALS))]
        centre = Vector((edge.x, edge.y, 0.0)) + outward * out + across * side
        mesh.lump(centre, (width, width * 0.8, tall), material)
