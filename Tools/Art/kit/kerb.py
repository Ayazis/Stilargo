"""Kerbs along a street's edge as tileable modules: worn kerbstones, the flat setts of a shallow gutter and the soil
that banks up against them, as low-poly geometry. The kerb runs along X, the street lies towards -Y and the lawn
towards +Y. Every module's soil ends in the same cross-section, so modules tile in any order.

Every function writes into a canal_kit.Mesh; rng is a random.Random."""
from mathutils import Vector, noise

from kit import loose_stone
from kit.soil_bank import lumps, smooth

HALF_LENGTH = 1.0
TOP = 0.095
BOTTOM = -0.12
# (towards the street, up): the street side is the more worn one.
SECTION = ((-0.095, BOTTOM), (0.095, BOTTOM), (0.1, 0.04), (0.045, TOP), (-0.085, TOP - 0.008))
STONE_JITTER = 0.011
# (y, z) across the soil: under the stone's street face, up behind it and down into the lawn.
APRON = ((-0.09, -0.03), (-0.065, 0.005), (-0.04, 0.03), (0.125, 0.052), (0.28, -0.02))
RIDGE = ((-0.14, -0.02), (-0.095, 0.08), (0.0, 0.11), (0.13, 0.09), (0.29, -0.02))
END_BLEND = 0.3  # metres over which the soil leaves the shared cross-section
LUMP_SCALE = 0.55
SETT_EDGE_DEPTH = -0.008
SETT_SPREAD = 0.035
EDGE_WANDER = 0.09  # metres the soil's lawn edge strays in and out
LAWN_POINTS = 2  # the last points of a section, which make its edge in the lawn


def kerb_stone(mesh, ends, slot, rng, roll=0.0):
    """One kerbstone between two (x, y, z) points; z sinks it, roll (radians) tips it over its own length."""
    start, end = (Vector(point) for point in ends)
    middle = start.lerp(end, rng.uniform(0.35, 0.65))
    bar = loose_stone.Bar(SECTION, roll=roll, jitter=STONE_JITTER)
    loose_stone.worn_bar(mesh, (start, middle, end), bar, slot, rng)


def sett(mesh, spans, top, slot, rng):
    """A flat, uneven paving stone filling the ((x from, x to), (y from, y to)) spans, about `top` high, with one
    side broken to a point."""
    (left, right), (near, far) = spans
    outline = [(left, near), (right, near), (right, far), (left, far)]
    broken = rng.randrange(len(outline))
    a, b = outline[broken], outline[(broken + 1) % len(outline)]
    share = rng.uniform(0.25, 0.75)
    outline.insert(broken + 1, (a[0] + (b[0] - a[0]) * share, a[1] + (b[1] - a[1]) * share))
    middle = Vector(((left + right) / 2, (near + far) / 2, top))
    corners = []
    for x, y in outline:
        inward = Vector((middle.x - x, middle.y - y, 0.0)).normalized() * rng.uniform(0.0, SETT_SPREAD)
        corners.append(Vector((x, y, top - rng.uniform(0.0, 0.009))) + inward)
    for a, b in zip(corners, corners[1:] + corners[:1]):
        mesh.poly([a, b, middle], slot, (0, 0, 1))
        low_a, low_b = (Vector((p.x, p.y, SETT_EDGE_DEPTH)) for p in (a, b))
        outward = (a + b) / 2 - middle
        mesh.poly([a, b, low_b, low_a], slot, outward)


def soil_section(x, cover, seed):
    """The soil's (x, y, z) points at x: the apron, raised towards the burying ridge by `cover` (0 to 1)."""
    own = smooth((HALF_LENGTH - abs(x)) / END_BLEND)
    points = []
    for index, (apron, ridge) in enumerate(zip(APRON, RIDGE)):
        blend = cover * own
        y = apron[0] + (ridge[0] - apron[0]) * blend
        z = apron[1] + (ridge[1] - apron[1]) * blend
        is_edge = index in (0, len(APRON) - 1)
        if not is_edge:
            z += lumps(x, y, seed) * LUMP_SCALE * own * (1.0 - blend / 2)
        if index >= len(APRON) - LAWN_POINTS:
            y += noise.noise(Vector((x * 3.4, index, seed))) * EDGE_WANDER * own
        points.append(Vector((x, y, z)))
    return points


def soil_strip(mesh, stations, seed, slot_at):
    """The soil through (x, cover) stations running from one end of the module to the other; slot_at(middle) picks
    the slot of each patch (two faces)."""
    rows = [soil_section(x, cover, seed) for x, cover in stations]
    for near, far in zip(rows, rows[1:]):
        for k in range(len(APRON) - 1):
            quad = [near[k], far[k], far[k + 1], near[k + 1]]
            slot = slot_at(sum(quad, Vector()) / 4)
            for corners in (quad[:3], [quad[0], quad[2], quad[3]]):
                mesh.poly(corners, slot, (0, 0, 1))
