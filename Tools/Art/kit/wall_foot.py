"""Where the wall meets the street: soil and grit piled against the plinth, moss cushions on its ledge.

The damp band at the wall's foot is in the materials (add_damp), baked into the sheet.
"""
from kit import state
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
