"""Old floor boards on their joists, butted, split, lifted and broken: modules 3 m long, 2 m wide and 0.2 m thick, their
boards along x. A staggered end uses the same offsets per board in every module, so any two interlock."""
import math
import random
from dataclasses import dataclass

from mathutils import Vector, noise

from kit.mesh import Mesh

BOARD_WIDTHS = (0.17, 0.145, 0.165, 0.135, 0.18, 0.15, 0.155, 0.14, 0.175, 0.15, 0.135, 0.16, 0.14)
# How far past (or short of) a module's end each row's board reaches where the end is staggered.
STAGGER = (0.31, -0.22, 0.05, -0.41, 0.22, -0.09, 0.43, -0.3, 0.12, -0.17, 0.37, -0.36, -0.02)
FLOOR_HALF_RUN, FLOOR_HALF_SPAN = 1.5, 1.0
BOARD_THICKNESS = 0.032
BOARD_GAPS = (0.007, 0.018)
BOARD_END_GAP = 0.004
BOARD_STATION = 0.18
BOARD_CUP = (0.0, 0.004)
BOARD_HEIGHT_JITTER = 0.006
BOARD_LIFT = (0.012, 0.024)
BOARD_WARP = 0.0035
SPLIT_LENGTH = (0.25, 0.7)
SPLIT_WIDTH = (0.009, 0.022)
BREAK_JAG = 0.11
BOARD_PIECE_SHORTEST = 0.35
PLANK_METRES = 0.3  # the grey-board scan's planks lie this far apart across it: a modelled board stays inside one
SUBFLOOR_DEPTH = 0.06
JOIST_XS = (-1.25, -0.75, -0.25, 0.25, 0.75, 1.25)
JOIST_TOP, JOIST_BOTTOM = -0.037, -0.2
DARK_BOARD_SHARE = 0.34
ACROSS = (0.0, 0.25, 0.5, 0.5, 0.75, 1.0)  # stations across a board; the two middle ones part where it split
SPLIT_SEAM = 2
BITE_RAMP = (0.02, 0.18)  # how long the slanting ends of a bite out of a board's edge are
BITE_STATION = 0.07
BITE_RAGGEDNESS = 0.035  # how far short of its reach a bite's ragged edge stays in places
BITE_RAGGED_WAVES = 19.0  # noise per metre along the board
NICK_LENGTH = (0.06, 0.13)
NICK_DEPTH = (0.022, 0.045)


class Board:
    """One floor board: its stretch along x and across y, how it lies, and its damage. An end is (x, whether it
    broke off)."""

    def __init__(self, ends, span, rng, jag_depth=BREAK_JAG):
        (self.start, self.is_broken_start), (self.end, self.is_broken_end) = ends
        self.low, self.high = span
        self.base = rng.uniform(-BOARD_HEIGHT_JITTER, BOARD_HEIGHT_JITTER * 0.5)
        self.cup = rng.uniform(*BOARD_CUP)
        self.tilt = rng.uniform(-BOARD_WARP, BOARD_WARP)
        self.slot = "GreyBoardsDark" if rng.random() < DARK_BOARD_SHARE else "GreyBoards"
        width = self.high - self.low
        self.u = PLANK_METRES * rng.randrange(5) + rng.uniform(0.012, max(0.013, PLANK_METRES - width - 0.012))
        self.v = rng.uniform(0.0, 1.5)
        self.lift, self.lifted_end = 0.0, 1
        self.split, self.split_end = None, 1
        self.jag = [[rng.uniform(0.0, jag_depth) for _ in ACROSS] for _ in range(2)]
        for jags in self.jag:
            jags[SPLIT_SEAM + 1] = jags[SPLIT_SEAM]

    def stations(self):
        count = max(2, math.ceil((self.end - self.start) / BOARD_STATION))
        return [k / count for k in range(count + 1)]

    def gap(self, x):
        """How wide the board's split gapes at x."""
        if self.split is None:
            return 0.0
        length, width = self.split
        from_end = (self.end - x) if self.split_end else (x - self.start)
        return width * max(0.0, 1.0 - from_end / length)

    def edges(self, x):
        """(low, high) across the board at x."""
        return self.low, self.high

    def point(self, along, k):
        """The top surface at the share `along` of its length and station k across."""
        start = self.start + (self.jag[0][k] if self.is_broken_start else 0.0)
        end = self.end - (self.jag[1][k] if self.is_broken_end else 0.0)
        x = start + (end - start) * along
        t = ACROSS[k]
        side = -1 if k == SPLIT_SEAM else 1 if k == SPLIT_SEAM + 1 else 0
        low, high = self.edges(x)
        y = low + (high - low) * t + side * self.gap(x) / 2
        towards_lifted = along if self.lifted_end else 1.0 - along
        z = self.base + self.cup * (2 * t - 1) ** 2 + self.tilt * (t - 0.5) * 2 + self.lift * towards_lifted ** 2
        return Vector((x, y, z))

    def uv(self, point, across=None):
        return (self.u + (point.y - self.low if across is None else across), self.v + point.x)


@dataclass(frozen=True)
class Bite:
    """A piece torn out of one edge of a board between x0 and x1, down to (or up to) y = reach."""

    x0: float
    x1: float
    reach: float
    from_low: bool


class BittenBoard(Board):
    """A board with pieces torn out of its edges."""

    def __init__(self, ends, span, rng, bites):
        super().__init__(ends, span, rng)
        self.bites = [(bite, rng.uniform(*BITE_RAMP), rng.uniform(*BITE_RAMP)) for bite in bites]

    def stations(self):
        start, end = self.start, self.end
        marks = set(super().stations())
        for bite, first, last in self.bites:
            inner = math.ceil((bite.x1 - bite.x0) / BITE_STATION)
            ragged = [bite.x0 + (bite.x1 - bite.x0) * k / inner for k in range(1, inner)]
            for x in (bite.x0, bite.x0 + first, *ragged, bite.x1 - last, bite.x1):
                if start + 0.01 < x < end - 0.01:
                    marks.add((x - start) / (end - start))
        return _spaced(sorted(marks))

    def edges(self, x):
        low, high = self.low, self.high
        for bite, first, last in self.bites:
            share = min(max(min((x - bite.x0) / first, (bite.x1 - x) / last), 0.0), 1.0)
            kept = abs(noise.noise(Vector((x * BITE_RAGGED_WAVES, bite.reach * 31.0, 0.5)))) * BITE_RAGGEDNESS * 2
            if bite.from_low:
                low += max(0.0, bite.reach - kept - self.low) * share
            else:
                high -= max(0.0, self.high - bite.reach - kept) * share
        return low, high


def _spaced(stations):
    """The stations without those so close to the one before that their faces would be slivers."""
    kept = [stations[0]]
    for station in stations[1:-1]:
        if station - kept[-1] > 0.008 and stations[-1] - station > 0.008:
            kept.append(station)
    return [*kept, stations[-1]]


def board_face(mesh, board, corners, facing):
    uvs = [board.uv(c) if abs(facing[2]) > 0.5 else board.uv(c, c.z) if abs(facing[1]) > 0.5
           else (board.u + c.y - board.low, board.v + c.z) for c in corners]
    return mesh.poly_uv(corners, uvs, board.slot, facing)


def lay_board(mesh, board):
    down = Vector((0, 0, -BOARD_THICKNESS))
    stations = board.stations()
    faces = []
    for a, b in zip(stations, stations[1:]):
        for k in range(len(ACROSS) - 1):
            if k != SPLIT_SEAM:
                quad = [board.point(a, k), board.point(b, k), board.point(b, k + 1), board.point(a, k + 1)]
                faces.append(board_face(mesh, board, quad, (0, 0, 1)))
        for k, outward in ((0, -1), (len(ACROSS) - 1, 1), (SPLIT_SEAM, 1), (SPLIT_SEAM + 1, -1)):
            p, q = board.point(a, k), board.point(b, k)
            is_shut = k in (SPLIT_SEAM, SPLIT_SEAM + 1) and board.gap(p.x) + board.gap(q.x) <= 0.0
            if not is_shut:
                board_face(mesh, board, [p, q, q + down, p + down], (0, outward, 0))
    for along, outward in ((0.0, -1), (1.0, 1)):
        for k in range(len(ACROSS) - 1):
            if k != SPLIT_SEAM:
                p, q = board.point(along, k), board.point(along, k + 1)
                board_face(mesh, board, [p, q, q + down, p + down], (outward, 0, 0))
    mesh.weld(faces)


@dataclass(frozen=True)
class Wear:
    """How many boards are lifted, split and butted, and how many have a nick out of an edge."""

    lifted: int = 2
    split: int = 4
    butted: int = 3
    nicks: int = 0


class FloorDamage:
    """What time did to one floor model: the chances of its boards splitting, lifting and losing pieces."""

    def __init__(self, seed, losses, wear=Wear()):
        """losses: how many boards have lost a piece, and how many have a broken end."""
        rng = random.Random(seed)
        rows = list(range(len(BOARD_WIDTHS)))
        rng.shuffle(rows)
        missing, broken = losses
        self.missing = set(rows[:missing])
        self.broken = set(rows[missing:missing + broken])
        self.lifted = set(rows[3:3 + wear.lifted])
        self.split = set(rows[5:5 + wear.split])
        self.butted = self.missing | self.broken | set(rows[9:9 + wear.butted]) | set(rows[5:5 + min(wear.split, 2)])
        self.nicks = _nicks(rng, wear.nicks, self.missing | self.broken)


def _nicks(rng, count, taken):
    """{row: Bite} small notches out of board edges, well inside the module."""
    nicks = {}
    for row in rng.sample([row for row in range(len(BOARD_WIDTHS)) if row not in taken], count):
        low = -FLOOR_HALF_SPAN + sum(BOARD_WIDTHS[:row])
        from_low = rng.random() < 0.5
        depth = rng.uniform(*NICK_DEPTH)
        x = rng.uniform(-1.0, 0.85)
        reach = low + depth if from_low else low + BOARD_WIDTHS[row] - depth
        nicks[row] = Bite(x, x + rng.uniform(*NICK_LENGTH), reach, from_low)
    return nicks


def board_row(mesh, row, ends, damage, rng):
    """The boards of one row, from ends[0] to ends[1], butted, split, broken or short of a piece."""
    low = -FLOOR_HALF_SPAN + sum(BOARD_WIDTHS[:row])
    gap = rng.uniform(*BOARD_GAPS)
    span = (low + gap / 2, low + BOARD_WIDTHS[row] - gap / 2)
    start, end = ends[0] + BOARD_END_GAP / 2, ends[1] - BOARD_END_GAP / 2
    pieces = [((start, False), (end, False))]
    if row in damage.butted:
        butt = rng.uniform(start + BOARD_PIECE_SHORTEST + 0.4, end - BOARD_PIECE_SHORTEST - 0.4)
        hole = rng.uniform(0.2, 0.42) if row in damage.missing else BOARD_END_GAP
        broken = row in damage.broken or row in damage.missing
        if row in damage.broken:
            hole = rng.uniform(0.035, 0.1)
        pieces = [((start, False), (butt, broken)), ((butt + hole, broken), (end, False))]
    for k, piece in enumerate(pieces):
        nick = damage.nicks.get(row)
        board = Board(piece, span, rng) if nick is None else BittenBoard(piece, span, rng, (nick,))
        length = board.end - board.start
        if row in damage.lifted and k == 0:
            board.lift, board.lifted_end = rng.uniform(*BOARD_LIFT), len(pieces) > 1
        if row in damage.split and k == len(pieces) - 1:
            board.split = (min(rng.uniform(*SPLIT_LENGTH), length), rng.uniform(*SPLIT_WIDTH))
            board.split_end = rng.randrange(2)
        lay_board(mesh, board)


def under_floor(mesh):
    """Joists and the dark under the boards, so gaps show depth."""
    corners = [(-FLOOR_HALF_RUN, -FLOOR_HALF_SPAN), (FLOOR_HALF_RUN, -FLOOR_HALF_SPAN),
               (FLOOR_HALF_RUN, FLOOR_HALF_SPAN), (-FLOOR_HALF_RUN, FLOOR_HALF_SPAN)]
    mesh.poly([(x, y, -SUBFLOOR_DEPTH) for x, y in corners], "WallCut", (0, 0, 1))
    for x in JOIST_XS:
        mesh.box((x, 0, (JOIST_TOP + JOIST_BOTTOM) / 2), (0.1, 2 * FLOOR_HALF_SPAN, JOIST_TOP - JOIST_BOTTOM), "RotWood")


def row_ends(row, staggered):
    """(-X, +X) ends of a row's boards; staggered: whether each end interlocks with a neighbouring module."""
    return tuple(side * FLOOR_HALF_RUN + (STAGGER[row] if is_staggered else 0.0)
                 for side, is_staggered in zip((-1, 1), staggered))


def floor_model(staggered, seed, losses, wear=Wear()):
    mesh = Mesh()
    rng = random.Random(seed)
    damage = FloorDamage(seed, losses, wear)
    under_floor(mesh)
    for row in range(len(BOARD_WIDTHS)):
        board_row(mesh, row, row_ends(row, staggered), damage, rng)
    return mesh
