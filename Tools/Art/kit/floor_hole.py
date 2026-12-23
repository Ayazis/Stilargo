"""A floor module with a hole right through it, six holes of their own shape and size: boards broken off at different
lengths with splintered ends or torn away along the grain, some hanging or fallen into the hole, the joists still
crossing it, rotten or snapped, and a broken edge down to the floor's underside. Nothing is under it: what lies
below (the ground floor's old paving, or the room below) shows through."""
import math
import random
from dataclasses import dataclass, field

from mathutils import Matrix, Vector

from kit.mesh import Mesh
from kit.old_floor import (BOARD_END_GAP, BOARD_GAPS, BOARD_THICKNESS, BOARD_WIDTHS, FLOOR_HALF_RUN,
                           FLOOR_HALF_SPAN, JOIST_BOTTOM, JOIST_TOP, JOIST_XS, SUBFLOOR_DEPTH, BittenBoard, Bite,
                           Board, FloorDamage, board_row, lay_board, row_ends)

BOTTOM = -0.2  # the floor's underside
SHORTEST_BOARD = 0.12
END_JITTER = 0.03  # how far each part's broken ends draw in from the drawn outline
SPLINTER_WIDTH = (0.012, 0.03)
SPLINTER_DROOP = (0.004, 0.03)
JOIST_HALF_WIDTH = 0.045
ROT_STATIONS = 9
ROT_BITE = 0.45  # share of a rotten joist's width the rot has eaten at worst
JOIST_SAG = 0.07
LATHS_PER_METRE = 4
LATH_LENGTH = (0.1, 0.24)
WOOD, DARK = "RotWood", "WallCut"


@dataclass(frozen=True)
class Flap:
    """A broken board still caught at one side of the hole, hanging into it and swung askew."""

    row: int
    from_low: bool  # hanging from the hole's -x side
    length: float
    droop: float  # how far its free end has dropped
    swing: float  # radians it has turned towards +y


@dataclass(frozen=True)
class HoleDesign:
    """rows: {row of boards: (from, to) along x that is gone}. bites: {row: (from, to, y it reaches)} pieces torn off a
    board along the grain beside those. jag: how far a broken end's splinters reach. splinters: (per end, length).
    loose: boards lying in the hole, ((from), (to), width). snapped: {joist x: (from, to) along y that is gone}."""

    rows: dict
    bites: dict = field(default_factory=dict)
    jag: float = 0.1
    splinters: tuple = (2, (0.05, 0.14))
    flaps: tuple = ()
    loose: tuple = ()
    snapped: dict = field(default_factory=dict)


HOLES = {
    # A large collapse, a joist gone in the middle.
    1: HoleDesign({2: (-0.92, 0.1), 3: (-1.05, 0.28), 4: (-1.1, 0.2), 5: (-1.08, 0.35), 6: (-1.1, 0.35),
                   7: (-0.98, 0.35), 8: (-0.86, 0.26), 9: (-0.74, -0.02)},
                  {1: (-0.65, -0.15, -0.75), 10: (-0.5, -0.25, 0.6)}, jag=0.12, splinters=(3, (0.07, 0.2)),
                  flaps=(Flap(3, True, 0.55, -0.1, 0.2), Flap(7, False, 0.5, -0.11, 0.22),
                         Flap(5, True, 0.3, -0.06, -0.25)),
                  loose=(((0.28, 0.32, 0.012), (-0.5, -0.22, -0.14), 0.15),
                         ((-0.77, -0.45, -0.02), (-0.66, 0.08, -0.03), 0.11)),
                  snapped={-0.25: (-0.45, 0.22)}),
    # Three boards gone over a long stretch.
    2: HoleDesign({8: (-0.8, 1.05), 9: (-0.55, 0.98)},
                  {10: (-0.72, 0.3, 0.65), 7: (-0.1, 0.45, 0.2)},
                  flaps=(Flap(9, True, 0.55, -0.08, -0.14), Flap(9, False, 0.32, -0.06, 0.1))),
    # Two short boards, rotted off nearly square, one of them pried up and left askew.
    3: HoleDesign({2: (0.35, 0.94), 3: (0.37, 0.95)}, {4: (0.46, 0.82, -0.35)}, jag=0.025, splinters=(0, (0.0, 0.0)),
                  loose=(((0.36, -0.5, 0.035), (0.66, -0.68, -0.07), 0.09),)),
    # Broken through, the boards hanging down from both sides.
    4: HoleDesign({5: (0.44, 0.98), 6: (0.06, 0.82), 7: (0.2, 1.1), 8: (0.05, 0.96), 9: (0.3, 1.08),
                   10: (0.12, 0.74)},
                  {4: (0.62, 0.9, -0.25), 11: (0.36, 0.6, 0.8)}, jag=0.09, splinters=(2, (0.06, 0.16)),
                  flaps=(Flap(6, True, 0.6, -0.09, 0.3), Flap(8, False, 0.55, -0.1, -0.34),
                         Flap(9, True, 0.45, -0.08, -0.4))),
    # A small ragged hole.
    5: HoleDesign({9: (-1.04, -0.5), 10: (-0.9, -0.54)}, {8: (-0.82, -0.6, 0.3), 11: (-1.02, -0.84, 0.8)},
                  jag=0.1, splinters=(4, (0.05, 0.16))),
    # One or two boards missing along the grain, one slipped down into the gap.
    6: HoleDesign({2: (-1.1, 0.45)}, {1: (-0.9, 0.25, -0.8), 3: (-0.6, 0.35, -0.5)}, jag=0.05,
                  splinters=(2, (0.05, 0.14)), loose=(((-0.46, -0.64, 0.012), (-0.98, -0.6, -0.14), 0.09),)),
}


@dataclass(frozen=True)
class HoledFloor:
    """staggered: which ends interlock. hole: the number of its HoleDesign. seed: this part's own breaks."""

    staggered: tuple
    hole: int
    seed: int


def holed_floor_model(spec):
    mesh = Mesh()
    rng = random.Random(spec.seed)
    design = HOLES[spec.hole]
    spans = _jittered(design, spec.staggered, rng)
    _boards(mesh, spec, (design, spans), rng)
    bands = _bands(design, spans)
    _dark_panel(mesh, bands)
    _broken_edge(mesh, bands, rng)
    _joists(mesh, design, bands, rng)
    _hanging_boards(mesh, design, spans, rng)
    for loose in design.loose:
        _loose_board(mesh, loose, rng)
    return mesh


def _row_bounds(row):
    low = -FLOOR_HALF_SPAN + sum(BOARD_WIDTHS[:row])
    return low, low + BOARD_WIDTHS[row]


def _jittered(design, staggered, rng):
    """{row: (from, to)} this part's own breaks, drawn in from the design's, and never leaving a board's end so short
    that it would have to be left out."""
    spans = {}
    for row, (low, high) in design.rows.items():
        low += rng.uniform(0.0, END_JITTER)
        high -= rng.uniform(0.0, END_JITTER)
        start, end = row_ends(row, staggered)
        if 0.0 < low - start < SHORTEST_BOARD + BOARD_END_GAP:
            low = start + SHORTEST_BOARD + BOARD_END_GAP
        if 0.0 < end - high < SHORTEST_BOARD + BOARD_END_GAP:
            high = end - SHORTEST_BOARD - BOARD_END_GAP
        spans[row] = (low, high)
    return spans


def _boards(mesh, spec, hole, rng):
    design, spans = hole
    damage = FloorDamage(spec.seed, (0, 0))
    for row in range(len(BOARD_WIDTHS)):
        if row in spans:
            _broken_row(mesh, row, (row_ends(row, spec.staggered), spans[row]), (design, rng))
        elif row in design.bites:
            _bitten_row(mesh, row, (row_ends(row, spec.staggered), design), rng)
        else:
            board_row(mesh, row, row_ends(row, spec.staggered), damage, rng)


def _span_across(row, rng):
    low, high = _row_bounds(row)
    gap = rng.uniform(*BOARD_GAPS)
    return low + gap / 2, high - gap / 2


def _bite_of(design, row):
    x0, x1, reach = design.bites[row]
    return Bite(x0, x1, reach, from_low=row > max(design.rows))


def _bitten_row(mesh, row, place, rng):
    ends, design = place
    start, end = ends[0] + BOARD_END_GAP / 2, ends[1] - BOARD_END_GAP / 2
    board = BittenBoard(((start, False), (end, False)), _span_across(row, rng), rng, (_bite_of(design, row),))
    lay_board(mesh, board)


def _broken_row(mesh, row, cuts, hole):
    """What is left of a row on either side of the hole, each end broken and splintered."""
    ends, (low, high) = cuts
    design, rng = hole
    start, end = ends[0] + BOARD_END_GAP / 2, ends[1] - BOARD_END_GAP / 2
    across = _span_across(row, rng)
    count, lengths = design.splinters
    for piece, edge, into in ((((start, False), (low + design.jag, True)), low, 1),
                              (((high - design.jag, True), (end, False)), high, -1)):
        if not start < edge < end:
            continue
        board = Board(piece, across, rng, design.jag)
        lay_board(mesh, board)
        for _ in range(count):
            _splinter(mesh, board, (edge + into * design.jag * 0.3, into, lengths), rng)


def _splinter(mesh, board, root, rng):
    """A thin wedge torn out along the grain, its tip drooping into the hole."""
    x, into, lengths = root
    x += into * rng.uniform(-0.006, 0.006)  # so that no two splinters share a base line
    width = rng.uniform(*SPLINTER_WIDTH)
    y = rng.uniform(board.low + width / 2, board.high - width / 2)
    top = board.base - 0.002
    thickness = BOARD_THICKNESS * rng.uniform(0.35, 0.7)
    tip = Vector((x + into * rng.uniform(*lengths), y + rng.uniform(-0.01, 0.01),
                  top - rng.uniform(*SPLINTER_DROOP)))
    a, b = Vector((x, y - width / 2, top)), Vector((x, y + width / 2, top))
    under_a, under_b = a - Vector((0, 0, thickness)), b - Vector((0, 0, thickness))
    for corners, facing in (((a, b, tip), (0, 0, 1)), ((under_a, under_b, tip), (0, 0, -1)),
                            ((a, under_a, tip), (0, -1, 0)), ((b, under_b, tip), (0, 1, 0))):
        mesh.poly_uv(list(corners), [board.uv(c) for c in corners], board.slot, facing)


def _bands(design, spans):
    """(y from, y to, gone stretch or none) bands across the module, from -y to +y."""
    bands = []
    for row in range(len(BOARD_WIDTHS)):
        low, high = _row_bounds(row)
        if row in spans:
            bands.append((low, high, spans[row]))
        elif row in design.bites:
            bite = _bite_of(design, row)
            torn = (low, bite.reach, (bite.x0, bite.x1) if bite.from_low else None)
            left = (bite.reach, high, None if bite.from_low else (bite.x0, bite.x1))
            bands += [torn, left]
        else:
            bands.append((low, high, None))
    return bands


def _dark_panel(mesh, bands):
    """The dark under the boards, but for the hole."""
    for y0, y1, gone in bands:
        pieces = [(-FLOOR_HALF_RUN, FLOOR_HALF_RUN)]
        if gone is not None:
            pieces = [(-FLOOR_HALF_RUN, gone[0]), (gone[1], FLOOR_HALF_RUN)]
        for x0, x1 in pieces:
            mesh.poly([(x0, y0, -SUBFLOOR_DEPTH), (x1, y0, -SUBFLOOR_DEPTH), (x1, y1, -SUBFLOOR_DEPTH),
                       (x0, y1, -SUBFLOOR_DEPTH)], DARK, (0, 0, 1))


def _wall_down(mesh, start, end, facing):
    """A face of the hole's side from just under the boards down to the floor's underside."""
    top, bottom = -BOARD_THICKNESS, BOTTOM
    mesh.poly([(*start, top), (*end, top), (*end, bottom), (*start, bottom)], DARK, facing)


def _broken_edge(mesh, bands, rng):
    """The floor's thickness all round the hole, with ends of laths sticking out of it."""
    for y0, y1, gone in bands:
        if gone is not None:
            _wall_down(mesh, (gone[0], y0), (gone[0], y1), (1, 0, 0))
            _wall_down(mesh, (gone[1], y0), (gone[1], y1), (-1, 0, 0))
    for before, after in zip(bands, bands[1:]):
        y = before[1]
        for gone, other, facing in ((before[2], after[2], -1), (after[2], before[2], 1)):
            for x0, x1 in _not_shared(gone, other):
                _wall_down(mesh, (x0, y), (x1, y), (0, facing, 0))
    _laths(mesh, bands, rng)


def _laths(mesh, bands, rng):
    open_bands = [band for band in bands if band[2] is not None]
    width = sum(y1 - y0 for y0, y1, _ in open_bands)
    for _ in range(round(width * LATHS_PER_METRE) + 1):
        y0, y1, gone = rng.choice(open_bands)
        side = rng.randrange(2)
        x, into = gone[side], 1 if side == 0 else -1
        y = rng.uniform(y0, y1)
        z = rng.uniform(BOTTOM + 0.1, BOTTOM + 0.15)
        reach = min(rng.uniform(*LATH_LENGTH), (gone[1] - gone[0]) * 0.45)
        tip = (x + into * reach, y + rng.uniform(-0.03, 0.03), z - rng.uniform(0.0, 0.04))
        mesh.beam((x, y, z), tip, (0.028, 0.009), WOOD)


def _not_shared(gone, other):
    """The parts of the stretch `gone` that the neighbouring band does not also have open."""
    if gone is None:
        return []
    if other is None:
        return [gone]
    parts = ((gone[0], min(gone[1], other[0])), (max(gone[0], other[1]), gone[1]))
    return [(low, high) for low, high in parts if high - low > 0.005]


def _joists(mesh, design, bands, rng):
    """All the joists; one under the hole may have snapped, the others it lays open are eaten by rot."""
    for x in JOIST_XS:
        lies_open = any(gone is not None and gone[0] - 0.03 < x < gone[1] + 0.03 for _, _, gone in bands)
        if x in design.snapped:
            _snapped_joist(mesh, (x, design.snapped[x]), rng)
        elif lies_open:
            _rotten_joist(mesh, x, rng)
        else:
            mesh.box((x, 0, (JOIST_TOP + JOIST_BOTTOM) / 2), (0.1, 2 * FLOOR_HALF_SPAN, JOIST_TOP - JOIST_BOTTOM),
                     WOOD)


def _rotten_joist(mesh, x, rng):
    """Whole, but its flanks and top eaten unevenly."""
    ys = [-FLOOR_HALF_SPAN, *sorted(rng.uniform(-0.8, 0.8) for _ in range(ROT_STATIONS)), FLOOR_HALF_SPAN]
    rings = []
    for k, y in enumerate(ys):
        is_end = k in (0, len(ys) - 1)
        eaten = [0.0, 0.0] if is_end else [rng.uniform(0.0, ROT_BITE) for _ in range(2)]
        top = JOIST_TOP - (0.0 if is_end else rng.uniform(0.0, 0.025))
        rings.append(_joist_ring((x, y), (eaten, top), JOIST_BOTTOM + (0.0 if is_end else 0.03)))
    _skin(mesh, rings)


def _joist_ring(centre, wear, bottom):
    (x, y), ((left, right), top) = centre, wear
    return [Vector((x - JOIST_HALF_WIDTH * (1 - left), y, bottom)),
            Vector((x + JOIST_HALF_WIDTH * (1 - right), y, bottom)),
            Vector((x + JOIST_HALF_WIDTH * (1 - right), y, top)),
            Vector((x - JOIST_HALF_WIDTH * (1 - left), y, top))]


def _skin(mesh, rings):
    outwards = ((0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0))
    for first, second in zip(rings, rings[1:]):
        for k, facing in enumerate(outwards):
            j = (k + 1) % 4
            mesh.poly([first[k], first[j], second[j]], WOOD, facing)
            mesh.poly([first[k], second[j], second[k]], WOOD, facing)


def _snapped_joist(mesh, place, rng):
    """Two stubs sagging towards the stretch that has gone, their ends split into tongues."""
    x, (gap_low, gap_high) = place
    for end, stop, towards in ((-FLOOR_HALF_SPAN, gap_low, 1), (FLOOR_HALF_SPAN, gap_high, -1)):
        sag = rng.uniform(JOIST_SAG * 0.6, JOIST_SAG)
        near = _joist_ring((x, end), ([0.0, 0.0], JOIST_TOP), JOIST_BOTTOM)
        far = _joist_ring((x, stop), ([0.25, 0.1], JOIST_TOP - sag), BOTTOM + 0.002)
        _skin(mesh, [near, far])
        for corner in (far[2], far[3], far[0]):
            tip = Vector((x + rng.uniform(-0.02, 0.02), stop + towards * rng.uniform(0.04, 0.12),
                          max(corner.z - rng.uniform(0.0, 0.05), BOTTOM + 0.002)))
            _tongue(mesh, far, (corner, tip))


def _tongue(mesh, ring, tongue):
    """A spike from the broken end: three faces from the tip to a corner and its neighbours."""
    corner, tip = tongue
    middle = sum(ring, Vector()) / 4
    others = [(corner + other) / 2 for other in ring if (other - corner).length > 1e-4][:2]
    for first, second in ((corner, others[0]), (others[1], corner), (others[0], others[1])):
        facing = (first + second + tip) / 3 - (middle + tip) / 2
        mesh.poly([first, second, tip], WOOD, facing)


def _hanging_boards(mesh, design, spans, rng):
    for flap in design.flaps:
        low, high = spans[flap.row]
        length = min(flap.length * rng.uniform(0.85, 1.1), (high - low) * 0.92)
        into = 1.0 if flap.from_low else -1.0
        across = _span_across(flap.row, rng)
        root = Vector(((low if flap.from_low else high) - into * 0.03, sum(across) / 2, -0.012))
        swing = flap.swing * rng.uniform(0.75, 1.15)
        reach = Vector((into * math.cos(swing), math.sin(swing), 0.0)) * length
        tip = root + reach + Vector((0.0, 0.0, flap.droop * rng.uniform(0.85, 1.15)))
        _loose_board(mesh, (root, tip, across[1] - across[0]), rng)


def _loose_board(mesh, loose, rng):
    """A board lying askew in the hole from one point of its top to another."""
    start, end, width = (Vector(loose[0]), Vector(loose[1]), loose[2])
    start += Vector((rng.uniform(-0.02, 0.02), rng.uniform(-0.01, 0.01), 0.0))
    heading = end - start
    length = heading.length
    board = Board(((0.0, True), (length, True)), (-width / 2, width / 2), rng, 0.06)
    board.base = board.tilt = 0.0
    before = set(mesh.bm.verts)
    lay_board(mesh, board)
    turn = heading.to_track_quat("X", "Z").to_matrix() @ Matrix.Rotation(rng.uniform(-0.3, 0.3), 3, "X")
    for vert in mesh.bm.verts:
        if vert not in before:
            vert.co = start + turn @ vert.co
