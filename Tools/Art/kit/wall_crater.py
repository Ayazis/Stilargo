"""A hole through a brick wall the way brick really breaks round a blow: a roughly round crater whose reveal splays
from a wide, ragged rim on the face down to a smaller hole through the back, the bricks round the rim snapped off at
angles, and broken brick lying on its floor.

The wall's brick grid (kit.broken_wall.WallGrid) leaves the crater's cells out; this module lines them: a flat
ring of wall face from the cells' outline in to the rim, the splayed reveal in rings stepping back into the wall, and
the same ring of brick behind, round the hole through the back. Every face is a triangle, so it stays flat whatever
moves its corners (kit.broken_wall.rag_break).
"""
import math
from dataclasses import dataclass

from mathutils import Vector, noise

# The reveal's rings from the face back: (share of the rim's radius, share of the wall's thickness). The rim's own
# bricks snapped back just behind the face; the reveal then narrows to the hole through the back. A crater blown by a
# shell has a broad dish; a hole that crumbled through has a shorter splay.
SHELL_PROFILE = ((1.0, 0.0), (0.86, 0.1), (0.58, 0.45), (0.36, 1.0))
CRUMBLED_PROFILE = ((1.0, 0.0), (0.8, 0.22), (0.55, 1.0))
# Corners round the rim about this far apart (metres), and at least and at most this many.
RIM_SPACING = 0.08
RIM_CORNERS = (14, 36)
# The rim wanders broadly round the hole (a share of its radius, waves round it), and each corner on it snapped by its
# own share in or out: the bricks broke at angles, not round a circle. Inside the rim the wander fades.
RIM_WANDER = 0.22
RIM_WAVES = 1.7
RIM_JAG = 0.22
INNER_JAG = 0.12
# Each ring's corners break their own depth: up to this share of the gap to the next ring, either way.
DEPTH_JAG = 0.35
# The cells left out stand clear of the rim by this much (metres), so the face ring never folds.
RIM_CLEARANCE = 0.02
BROKEN_FACE = "BrickBroken"
WALL_FACE = "Brick"
# Broken brick lying on the crater's floor: this many pieces, round its lowest stretch (radians either side of
# straight down), and their sizes (length, width, thickness) in metres.
FLOOR_PIECES = (2, 4)
FLOOR_SPREAD = 0.9
FLOOR_PIECE_SIZES = ((0.11, 0.1, 0.06), (0.08, 0.07, 0.05), (0.06, 0.05, 0.04))


@dataclass(frozen=True)
class CraterShape:
    """A crater on a wall: its middle (s, h), the rim's radii (along, up) in metres, its reveal's profile and a whole
    number that makes its breaks its own."""

    centre: tuple
    radii: tuple
    profile: tuple
    key: int

    @property
    def widest(self):
        """The most the rim can reach out, as a share of its radii."""
        return 1.0 + RIM_WANDER + RIM_JAG / 2

    def rim_share(self, angle, corner):
        """How far out the rim lies at this angle and corner, as a share of its radii."""
        wander = noise.noise(Vector((math.cos(angle) * RIM_WAVES, math.sin(angle) * RIM_WAVES, self.key % 101)))
        jag = RIM_JAG * (chance(self.key, corner, 1) - 0.5)
        return 1.0 + RIM_WANDER * max(-1.0, min(1.0, wander)) + jag


@dataclass(frozen=True)
class OpenCrater:
    """A crater as the grid holds it: its shape, its cells' outline ((s, h) corners, counter-clockwise) and the wall's
    thickness there."""

    shape: CraterShape
    outline: tuple
    thickness: float


def chance(*keys):
    # Imported late: kit.broken_wall imports this module.
    from kit.broken_wall import chance as fixed_chance
    return fixed_chance(*keys)


def crater_cells(grid, shape):
    """The grid cells the crater takes: every one its rim could reach into, with clearance; None where one of them is
    not plain standing wall of one thickness (an opening, a corner's pier, a floor line)."""
    (s, h), (along, up) = shape.centre, shape.radii
    reach = shape.widest
    clear_along, clear_up = RIM_CLEARANCE / along, RIM_CLEARANCE / up
    cells = []
    for i in grid.columns(s - along * (reach + 1.0), s + along * (reach + 1.0)):
        for j in grid.rows(h - up * (reach + 1.0), h + up * (reach + 1.0)):
            nearest_s = min(max(s, grid.ss[i]), grid.ss[i + 1])
            nearest_h = min(max(h, grid.hs[j]), grid.hs[j + 1])
            if math.hypot((nearest_s - s) / along, (nearest_h - h) / up) < reach + max(clear_along, clear_up):
                cells.append((i, j))
    if not cells or any(grid.pier[i][j] or grid.cells[i][j] != 0.0 or grid.is_crater[i][j] for i, j in cells):
        return None
    if len({grid.thickness[j] for _, j in cells}) != 1:
        return None
    return cells


def cells_outline(grid, cells):
    """The outline of a block of cells with no holes or pinches, counter-clockwise, its straight runs merged."""
    taken = set(cells)
    following = {}
    for i, j in cells:
        for (di, dj), start, end in (((0, -1), (i, j), (i + 1, j)), ((1, 0), (i + 1, j), (i + 1, j + 1)),
                                     ((0, 1), (i + 1, j + 1), (i, j + 1)), ((-1, 0), (i, j + 1), (i, j))):
            if (i + di, j + dj) not in taken:
                following[start] = end
    first = next(iter(following))
    loop, corner = [first], following[first]
    while corner != first:
        loop.append(corner)
        corner = following[corner]
    return tuple((grid.ss[a], grid.hs[b]) for a, b in without_straight_runs(loop))


def without_straight_runs(loop):
    count = len(loop)
    kept = []
    for k in range(count):
        (ax, ay), (bx, by), (cx, cy) = loop[k - 1], loop[k], loop[(k + 1) % count]
        if (bx - ax) * (cy - by) - (by - ay) * (cx - bx) != 0:
            kept.append(loop[k])
    return kept


def open_crater(grid, shape):
    """Takes the crater's cells out of the grid's wall (it lines them when it builds); False if they are not all
    plain standing wall, so the caller can break the wall another way."""
    cells = crater_cells(grid, shape)
    if cells is None:
        return False
    for i, j in cells:
        grid.is_crater[i][j] = True
    grid.craters.append(OpenCrater(shape, cells_outline(grid, cells), grid.thickness[cells[0][1]]))
    return True


def corner_count(shape):
    along, up = shape.radii
    low, high = RIM_CORNERS
    return min(high, max(low, round(math.pi * (along + up) / RIM_SPACING)))


def rings(shape, thickness):
    """Every ring of the reveal as (s, h, d) corners, from the rim on the face to the hole through the back."""
    (s, h), (along, up) = shape.centre, shape.radii
    count = corner_count(shape)
    angles = [math.tau * (n + 0.4 * (chance(shape.key, n, 2) - 0.5)) / count for n in range(count)]
    rims = [shape.rim_share(angle, n) for n, angle in enumerate(angles)]
    profile = shape.profile
    result = []
    for k, (share, depth_share) in enumerate(profile):
        fade = 1.0 if k == 0 else INNER_JAG / RIM_JAG
        ring = []
        for n, angle in enumerate(angles):
            out = share * (1.0 + (rims[n] - 1.0) * fade)
            if 0 < k < len(profile) - 1:
                gap = min(depth_share - profile[k - 1][1], profile[k + 1][1] - depth_share)
                depth_share += DEPTH_JAG * gap * (2 * chance(shape.key, k, n, 3) - 1)
                depth_share = profile[k][1] + (depth_share - profile[k][1])
            ring.append((s + along * out * math.cos(angle), h + up * out * math.sin(angle),
                         -thickness * depth_of(profile, k, (shape.key, n))))
        result.append(ring)
    return result


def depth_of(profile, k, key):
    """The k-th ring's depth (share of the thickness) at a corner: the face and the back stay flat, between them each
    corner broke its own depth."""
    share = profile[k][1]
    if k == 0 or k == len(profile) - 1:
        return share
    gap = min(share - profile[k - 1][1], profile[k + 1][1] - share)
    return share + DEPTH_JAG * gap * (2 * chance(*key, k, 3) - 1)


def build_crater(mesh, side, crater):
    """The crater's face ring, splayed reveal and the ring of brick round it behind; returns its faces."""
    outline, thickness = crater.outline, crater.thickness
    reveal = rings(crater.shape, thickness)
    faces = annulus(mesh, side, (outline, [(s, h) for s, h, _ in reveal[0]]), (0.0, WALL_FACE, side.outward))
    faces += annulus(mesh, side, (outline, [(s, h) for s, h, _ in reveal[-1]]),
                     (-thickness, BROKEN_FACE, -side.outward))
    middle = side.point(*crater.shape.centre, -thickness / 2)
    for near, far in zip(reveal, reveal[1:]):
        faces += band(mesh, side, (near, far), middle)
    return faces


def annulus(mesh, side, loops, plane):
    """A flat ring at depth d between the cells' outline and a ring of corners inside it. plane: (d, material,
    facing)."""
    d, material, facing = plane
    outer, inner = loops
    return mesh.fill([[side.point(s, h, d) for s, h in outer], [side.point(s, h, d) for s, h in inner]], material,
                     tuple(facing))


def band(mesh, side, pair, middle):
    """The reveal between two rings, as triangles facing in towards the crater's axis."""
    near, far = ([side.point(*corner) for corner in ring] for ring in pair)
    count = len(near)
    faces = []
    for n in range(count):
        a, b, c, d = near[n], near[(n + 1) % count], far[(n + 1) % count], far[n]
        for tri in ((a, b, c), (a, c, d)):
            centre = sum(tri, Vector()) / 3
            axis_point = middle + side.outward * (centre - middle).dot(side.outward)
            faces.append(mesh.poly(list(tri), BROKEN_FACE, tuple(axis_point - centre)))
    return faces


def floor_pieces(crater):
    """Where broken brick lies on the crater's floor: (point on the reveal (s, h, d), size, key) per piece."""
    shape = crater.shape
    reveal = rings(shape, crater.thickness)
    low, high = FLOOR_PIECES
    pieces = []
    for n in range(low + int((high - low + 1) * chance(shape.key, 51))):
        key = (shape.key, n, 52)
        angle = -math.pi / 2 + FLOOR_SPREAD * (2 * chance(*key, 1) - 1)
        ring = 1 + int(chance(*key, 2) * (len(reveal) - 1))
        corner = lowest_corner_near(reveal[ring], shape.centre, angle)
        size = FLOOR_PIECE_SIZES[int(chance(*key, 3) * len(FLOOR_PIECE_SIZES))]
        pieces.append((corner, size, key))
    return pieces


def lowest_corner_near(ring, centre, angle):
    """The ring's corner whose direction from the middle lies nearest the angle."""
    s, h = centre
    return min(ring, key=lambda c: abs(math.remainder(math.atan2(c[1] - h, c[0] - s) - angle, math.tau)))
