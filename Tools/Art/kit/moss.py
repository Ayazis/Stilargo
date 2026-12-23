"""Moss grown in low, ragged cushions on ledges and wall tops: thin at the edges, softly rounded, with small tufts
creeping out round them."""
import math

from mathutils import Vector

MOSS_SLOT = "MossClump"
OUTLINE_POINTS = 13
OUTLINE_REACH = (0.55, 1.2)  # of the half size, per point of the outline: deep bays and tongues
RINGS = ((1.0, 0.0), (0.74, 0.34), (0.4, 0.62))  # (share of the reach, share of the height) from the rim inwards
FLATNESS = 0.55  # of the asked height
SKIRT_SINK = 0.006  # the rim goes this far below the cushion's base, so it sits on an uneven surface
HEIGHT_JITTER = 0.2
TUFTS = 2
TUFT_POINTS = 6
TUFT_SIZE = (0.14, 0.22)  # of the half size
TUFT_HEIGHT = 0.3  # of the cushion's
WIDEST_REACH = OUTLINE_REACH[1]

SHORTEST_STRETCH = 0.04
STRETCH_LENGTHS = (0.1, 0.45)


def cushion(mesh, base, size, rng):
    """A cushion standing on `base`, size = (half length along x, half depth along y, height)."""
    half_x, half_y, height = size
    height *= FLATNESS
    base = Vector(base)
    turns = [2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / OUTLINE_POINTS for k in range(OUTLINE_POINTS)]
    reaches = [rng.uniform(*OUTLINE_REACH) for _ in turns]

    def ring(share, rise):
        # Inner rings follow the outline less and less.
        lift = height * rise if rise > 0.0 else -SKIRT_SINK
        return [base + Vector((math.cos(a) * half_x * (r * share + (1.0 - share) * 0.3),
                               math.sin(a) * half_y * (r * share + (1.0 - share) * 0.3),
                               lift * (1.0 - rng.uniform(0.0, HEIGHT_JITTER))))
                for a, r in zip(turns, reaches)]

    rings = [ring(share, rise) for share, rise in RINGS]
    apex = base + Vector((rng.uniform(-0.2, 0.2) * half_x, rng.uniform(-0.2, 0.2) * half_y, height * 0.7))
    faces = []
    for k in range(OUTLINE_POINTS):
        j = (k + 1) % OUTLINE_POINTS
        for outer, inner in zip(rings, rings[1:]):
            faces.append(mesh.poly([outer[k], outer[j], inner[j], inner[k]], MOSS_SLOT, (0.0, 0.0, 1.0)))
        faces.append(mesh.poly([rings[-1][k], rings[-1][j], apex], MOSS_SLOT, (0.0, 0.0, 1.0)))
    mesh.weld(faces)
    for _ in range(TUFTS):
        _tuft(mesh, base, (half_x, half_y, height * TUFT_HEIGHT), rng)


def _tuft(mesh, base, size, rng):
    """A small flat spot of moss just off the cushion's edge, within its widest reach."""
    half_x, half_y, height = size
    turn = rng.uniform(0.0, 2 * math.pi)
    reach = rng.uniform(0.75, 0.95)
    centre = base + Vector((math.cos(turn) * half_x * reach, math.sin(turn) * half_y * reach, 0.0))
    radius = rng.uniform(*TUFT_SIZE)
    rim = [centre + Vector((math.cos(a) * half_x * radius * rng.uniform(0.6, 1.0),
                            math.sin(a) * half_y * radius * rng.uniform(0.6, 1.0), 0.001))
           for a in (2 * math.pi * k / TUFT_POINTS for k in range(TUFT_POINTS))]
    top = centre + Vector((0.0, 0.0, height))
    faces = [mesh.poly([rim[k], rim[(k + 1) % TUFT_POINTS], top], MOSS_SLOT, (0.0, 0.0, 1.0))
             for k in range(TUFT_POINTS)]
    mesh.weld(faces)


def mossy_stretches(half_run, share, rng):
    """(start, end) stretches within ±half_run that together cover about `share` of the run, unevenly spaced."""
    wanted = 2 * half_run * share
    if wanted <= 0.0 or (wanted < STRETCH_LENGTHS[0] and rng.random() > wanted / STRETCH_LENGTHS[0]):
        return ()
    stretches = []
    while wanted > SHORTEST_STRETCH:
        length = min(rng.uniform(*STRETCH_LENGTHS), max(wanted, STRETCH_LENGTHS[0]), 2 * half_run)
        start = rng.uniform(-half_run, half_run - length)
        stretches.append((start, start + length))
        wanted -= length
    return tuple(stretches)
