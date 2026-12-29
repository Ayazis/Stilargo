"""A ruin's shell: walls of real thickness around open holes, and the rooms inside them, with their faded plaster,
floors on joists, a partition and the chimney breast. Replaces the solid core and fake dark rooms of an intact house.
Everything that varies comes from position noise or the damage plan, so the detailed and slim builds match."""
import math
from dataclasses import dataclass

from mathutils import Vector, noise

from kit import state

# Brick walls, thinner above the ground floor (metres).
WALL_THICKNESS = (0.45, 0.35, 0.35)
PLASTER_CELL = 0.1  # the detailed build's grid; the plaster's edge is cut through its cells, so it needs no finer
SLIM_WALL_CELL = 2.0  # the slim build's partitions are big flat faces: the bake carries the plaster onto them
PLASTER_DEPTH = 0.015  # the lime coat's thickness over the brick
# Cover noise (scales per metre): broad patches, a ragged outline on them, and a crumbling edge on that.
PLASTER_PATCH_SCALE = 0.85
PLASTER_DETAIL_SCALE = 3.7
PLASTER_DETAIL_SHARE = 0.35
PLASTER_EDGE_SCALE = 11.0
PLASTER_EDGE_SHARE = 0.12
PLASTER_BARE_BELOW = -0.12  # cover noise below this has lost its plaster: about a third bare brick
DAMP_PLASTER_HEIGHT = 0.7  # metres above the floor the rising damp reached
DAMP_PLASTER_LOSS = 0.45  # how much less cover there is at the floor
BOARD_WIDTH = 0.21
BOARD_GAP = 0.012
BOARD_THICKNESS = 0.035
BOARD_PIECE = 1.8  # floorboards run a few metres between their butt joints
JOIST_PIECE = 0.45  # a joist rots through over about this length
BOARD_TRIM_STEP = 0.06  # how finely a board's broken end follows a hole's edge
BOARD_SHORTEST_STUB = 0.1
BOARD_END_RAGGEDNESS = 0.25  # metres a board's broken end may stand out from or back off the hole's outline
BROKEN_BOARD_DROOP = 0.1  # the most a broken board end hangs into a hole
JOIST_PITCH = 0.55
JOIST_SECTION = (0.1, 0.18)
HOLE_RAGGEDNESS = 0.35
JOIST_SURVIVES_ABOVE = 0.1  # noise above this leaves a joist standing across a hole
GROUND_FLOOR_HEIGHT = 0.18
PARTITION_X = 0.35
PARTITION_THICKNESS = 0.12
DOORWAY = (0.95, 2.15)  # width, height
DOOR_CASING = 0.04  # the timber lining a doorway's sides and head
FIREPLACE = (0.5, 0.85)  # width, height
FIREPLACE_DEPTH = 0.3
BREAST_ABOVE_EAVES = 0.9  # up into the roof, where the stack itself begins
SURROUND_JAMB = (0.18, 0.12)  # width, depth of the stone chimneypiece's jambs
SURROUND_SHELF = (0.5, 0.18, 0.1)  # overhang past the opening, depth, thickness of its mantel shelf
SURROUND_SET_IN = 0.02  # how far the chimneypiece sits into the breast
COPLANAR_CLEARANCE = 0.002  # keeps a surface laid over a box's face from fighting with it


@dataclass(frozen=True)
class Storeys:
    """floors: each storey's floor height from the ground up; the walls end at the eaves."""

    floors: tuple
    eaves: float

    def span(self, storey):
        top = self.floors[storey + 1] if storey + 1 < len(self.floors) else self.eaves
        return self.floors[storey], top

    def of_height(self, h):
        return max(k for k, floor in enumerate(self.floors) if floor <= h)


def build_inside_face(mesh, grid, storeys, storey, thickness=None):
    """The wall's inner side on one storey (grid: its kit.broken_wall.WallGrid), open wherever the wall is broken
    through: its openings and holes. The detailed build plasters it in places; the slim one is one face per run of
    brick, as the bake carries the plaster onto it. The wall's top is the grid's. thickness: of this wall, where it
    is not the storey's usual one."""
    side = grid.side
    thickness = thickness or WALL_THICKNESS[storey]
    bottom, top = storeys.span(storey)
    inward = -side.outward
    if state.fidelity.has_plaster_damage:
        cut = grid.through_holes()
        outline = grid.outline
        surface = Surface(lambda s, h: side.point(s, h, -thickness), tuple(inward),
                          (thickness, side.length - thickness), (bottom, top),
                          tuple(hole for hole in cut if hole[2] < top and hole[3] > bottom), outline.top_at,
                          tuple(outline.cuts))
        build_plaster_mosaic(mesh, surface, storey)
    else:
        grid.build_inside(mesh, (bottom, top), "InsideBrick")


def breakpoints(low, high, cuts, cell):
    count = max(1, round((high - low) / cell))
    regular = [low + (high - low) * k / count for k in range(count + 1)]
    kept = [v for v in regular if all(abs(v - cut) > cell / 3 for cut in cuts)]
    return sorted(set(kept) | {cut for cut in cuts if low < cut < high} | {low, high})


@dataclass(frozen=True)
class Surface:
    """A flat wall surface to plaster: at(s, h) the point on it, facing the side it is seen from, s_range and h_range
    its extent and holes the (left, right, bottom, top) rectangles left open; a broken wall's top_at(s) cuts it off
    below its top, which changes height at top_cuts."""

    at: object
    facing: tuple
    s_range: tuple
    h_range: tuple
    holes: tuple = ()
    top_at: object = None
    top_cuts: tuple = ()

    def top_over(self, s):
        if self.top_at is None:
            return self.h_range[1]
        return min(self.h_range[1], self.top_at(s))


def build_plaster_mosaic(mesh, surface, storey):
    """A wall surface still plastered in the storey's paint in places, bare brick in others. The detailed build cuts
    the cells along the cover's ragged edge and stands the plaster coat off the brick; the slim one is a few flat
    faces that the bake paints."""
    s_cuts = [edge for hole in surface.holes for edge in hole[:2]] + list(surface.top_cuts)
    h_cuts = [edge for hole in surface.holes for edge in hole[2:]]
    cell = PLASTER_CELL if state.fidelity.has_plaster_damage else SLIM_WALL_CELL
    ss = breakpoints(*surface.s_range, s_cuts, cell)
    low = surface.h_range[0]
    tops = [surface.top_over((s0 + s1) / 2) for s0, s1 in zip(ss, ss[1:])]
    fixed = ({*surface.s_range, *s_cuts}, {*surface.h_range, *h_cuts, *tops})
    for (s0, s1), top in zip(zip(ss, ss[1:]), tops):
        if top <= low + 1e-6:
            continue
        hs = breakpoints(low, top, [h for h in h_cuts if low < h < top], cell)
        for h0, h1 in zip(hs, hs[1:]):
            sc, hc = (s0 + s1) / 2, (h0 + h1) / 2
            if any(left < sc < right and bottom < hc < high for left, right, bottom, high in surface.holes):
                continue
            corners = ((s0, h0), (s1, h0), (s1, h1), (s0, h1))
            if state.fidelity.has_plaster_damage:
                build_plaster_cell(mesh, surface, corners, storey, fixed)
            else:
                mesh.poly([surface.at(s, h) for s, h in corners], "InsideBrick", surface.facing)


def plaster_cover(surface, s, h):
    """Above zero the plaster still holds here. It comes off in broad patches with ragged edges, and most of all in
    a band along the floor, where the damp rose."""
    point = surface.at(s, h)
    cover = (noise.noise(point * PLASTER_PATCH_SCALE) + PLASTER_DETAIL_SHARE * noise.noise(point * PLASTER_DETAIL_SCALE)
             + PLASTER_EDGE_SHARE * noise.noise(point * PLASTER_EDGE_SCALE) - PLASTER_BARE_BELOW)
    above_floor = h - surface.h_range[0]
    return cover - DAMP_PLASTER_LOSS * max(0.0, 1.0 - above_floor / DAMP_PLASTER_HEIGHT)


def build_plaster_cell(mesh, surface, corners, storey, fixed):
    """One cell, cut along the plaster's edge: the plastered part stands the coat's thickness off the brick, with its
    broken edge as a narrow face down to the brick. fixed: the (s, h) lines where the surface ends, at which the coat
    thins to nothing."""
    covers = [plaster_cover(surface, s, h) for s, h in corners]
    ring = cell_ring(corners, covers)
    fixed_s, fixed_h = fixed
    lift = Vector(surface.facing) * PLASTER_DEPTH

    def plaster_point(s, h):
        # The coat thins out to nothing at the surface's edges, so it never leaves a slot beside a reveal or a corner.
        return surface.at(s, h) + (Vector() if s in fixed_s or h in fixed_h else lift)

    paint = f"InsidePaint{storey}"
    if all(cover < 0.0 for cover in covers):
        mesh.poly([surface.at(s, h) for s, h in corners], "InsideBrick", surface.facing)
        return
    mesh.poly([plaster_point(*point) for point, is_plastered in ring if is_plastered is not False], paint,
              surface.facing)
    for run in bare_runs(ring):
        mesh.poly([surface.at(*point) for point in run], "InsideBrick", surface.facing)
        build_plaster_edge(mesh, surface, run, plaster_point, paint)


def cell_ring(corners, covers):
    """The cell's corners in order, with the points where the plaster's edge crosses its sides between them: (point,
    True if plastered, False if bare, None on the edge)."""
    ring = []
    for k, (corner, cover) in enumerate(zip(corners, covers)):
        following, next_cover = corners[(k + 1) % 4], covers[(k + 1) % 4]
        ring.append((corner, cover >= 0.0))
        if (cover >= 0.0) != (next_cover >= 0.0):
            t = cover / (cover - next_cover)
            crossing = tuple(a + t * (b - a) for a, b in zip(corner, following))
            ring.append((crossing, None))
    return ring


def bare_runs(ring):
    """The bare parts of a cell the plaster's edge crosses, each a run of bare corners between the two edge points
    around it."""
    runs = []
    for k, (point, is_plastered) in enumerate(ring):
        if is_plastered is None and ring[(k + 1) % len(ring)][1] is False:
            run, j = [point], (k + 1) % len(ring)
            while ring[j][1] is False:
                run.append(ring[j][0])
                j = (j + 1) % len(ring)
            runs.append(run + [ring[j][0]])
    return runs


def build_plaster_edge(mesh, surface, bare, plaster_point, paint):
    """The plaster's broken edge along a bare run (between its two edge points), facing the bare brick."""
    (s0, h0), (s1, h1) = bare[-1], bare[0]
    bare_centre = Vector((sum(s for s, _ in bare) / len(bare), sum(h for _, h in bare) / len(bare)))
    towards_bare = surface.at(*bare_centre) - surface.at((s0 + s1) / 2, (h0 + h1) / 2)
    mesh.poly([surface.at(s0, h0), surface.at(s1, h1), plaster_point(s1, h1), plaster_point(s0, h0)], paint,
              towards_bare + Vector(surface.facing) * PLASTER_DEPTH)


def sag_at(x, y, half, depth):
    """How far the floor has dropped here: most in the middle, nothing at the walls."""
    across = max(0.0, 1.0 - (x / half[0]) ** 2)
    along = max(0.0, 1.0 - (y / half[1]) ** 2)
    return depth * across * along


def is_in_hole(x, y, holes):
    ragged = HOLE_RAGGEDNESS * noise.noise(Vector((x * 2.3, y * 2.3, 0.7)))
    return any(math.hypot(x - hole.x, y - hole.y) < hole.radius * (1.0 + ragged) for hole in holes)


def surviving_stretches(span, y, keeps):
    """The stretches of a board piece across span (x from, to) still there, where keeps(x, y); short stubs have
    fallen too. A board rots off raggedly at a hole's edge, not at its own joints."""
    steps = max(1, round((span[1] - span[0]) / BOARD_TRIM_STEP))
    xs = [span[0] + (span[1] - span[0]) * k / steps for k in range(steps + 1)]
    stretches, start = [], None
    for a, b in zip(xs, xs[1:]):
        if keeps((a + b) / 2, y):
            start = a if start is None else start
        elif start is not None:
            stretches.append((start, a))
            start = None
    if start is not None:
        stretches.append((start, span[1]))
    return [(a, b) for a, b in stretches if b - a >= BOARD_SHORTEST_STUB]


def broken_end_droop(x, y, span):
    """How far a board's end at x hangs down: only where it broke off, not at the piece's own ends (span)."""
    if x in span:
        return 0.0
    return BROKEN_BOARD_DROOP * (0.5 + 0.5 * noise.noise(Vector((x * 5.3, y * 5.3, 1.9))))


def sagging_beam(mesh, start, end, section, material, drop):
    """A board or joist piece from start to end (plan points at its top), following the floor's sag."""
    (x0, y0, z0), (x1, y1, z1) = start, end
    width, thickness = section
    along = Vector((x1 - x0, y1 - y0, 0.0)).normalized()
    across = Vector((-along.y, along.x, 0.0)) * (width / 2)
    a = Vector((x0, y0, z0 - drop(x0, y0)))
    b = Vector((x1, y1, z1 - drop(x1, y1)))
    down = Vector((0, 0, thickness))
    mesh.hexahedron([a - across - down, b - across - down, b - across, a - across],
                    [a + across - down, b + across - down, b + across, a + across], material)


def build_floor(mesh, half, height, holes, sag, covers=None):
    """Boards across the joists of one floor, inside half (the room's half width and depth). Pieces in a hole are gone;
    some joists still span it. covers(x, y): where there is a floor at all."""
    def drop(x, y):
        return sag_at(x, y, half, sag)

    def keeps(x, y):
        # Each board rotted back its own way: the hole's edge shifts board by board.
        shift = BOARD_END_RAGGEDNESS * noise.noise(Vector((x * 1.3, y * 9.1, height)))
        return not is_in_hole(x + shift, y, holes) and (covers is None or covers(x, y))

    boards = int(2 * half[1] / BOARD_WIDTH)
    for k in range(boards):
        y = -half[1] + (k + 0.5) * 2 * half[1] / boards
        x = -half[0]
        piece = BOARD_PIECE * (1.0 + 0.4 * noise.noise(Vector((k * 1.7, height, 0.0))))
        while x < half[0] - 1e-3:
            end = min(x + piece, half[0])
            span = (x, end - BOARD_GAP / 2)
            for start, stop in surviving_stretches(span, y, keeps):
                sagging_beam(mesh, (start, y, height - broken_end_droop(start, y, span)),
                             (stop, y, height - broken_end_droop(stop, y, span)),
                             (BOARD_WIDTH - BOARD_GAP, BOARD_THICKNESS), "RotWood", drop)
            x = end
    joists = int(2 * half[0] / JOIST_PITCH)
    for k in range(joists + 1):
        x = -half[0] + JOIST_SECTION[0] / 2 + k * (2 * half[0] - JOIST_SECTION[0]) / joists
        pieces = int(2 * half[1] / JOIST_PIECE)
        for i in range(pieces):
            y0 = -half[1] + 2 * half[1] * i / pieces
            y1 = -half[1] + 2 * half[1] * (i + 1) / pieces
            middle = (y0 + y1) / 2
            broken = is_in_hole(x, middle, holes) and noise.noise(Vector((x * 3.0, height, 0.3))) < JOIST_SURVIVES_ABOVE
            if not broken and (covers is None or covers(x, middle)):
                top = height - BOARD_THICKNESS
                sagging_beam(mesh, (x, y0, top), (x, y1, top), JOIST_SECTION, "RotWood", drop)


def build_ground_floor(mesh, half):
    mesh.poly([(sx * half[0], sy * half[1], GROUND_FLOOR_HEIGHT) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
              "InsideSoil", (0, 0, 1))


def build_partition(mesh, half_depth, storeys, storey, chimney_front):
    """One brick wall front to back, with a doorway, behind the chimney breast's front line, up to the joists above."""
    bottom, top = storeys.span(storey)
    top -= BOARD_THICKNESS + JOIST_SECTION[1]
    start, end = chimney_front, half_depth
    middle = (start + end) / 2
    doorway = (middle - DOORWAY[0] / 2, middle + DOORWAY[0] / 2, bottom, bottom + DOORWAY[1])
    for sign in (-1, 1):
        x = PARTITION_X + sign * PARTITION_THICKNESS / 2
        surface = Surface(lambda y, h, x=x: Vector((x, y, h)), (sign, 0, 0), (start, end), (bottom, top), (doorway,))
        build_plaster_mosaic(mesh, surface, storey)
    half = PARTITION_THICKNESS / 2
    mesh.poly([(PARTITION_X + sx * half, y, top) for sx, y in ((-1, start), (1, start), (1, end), (-1, end))],
              "InsideBrick", (0, 0, 1))
    for y in (start, doorway[0], doorway[1]):
        mesh.box((PARTITION_X, y, bottom + DOORWAY[1] / 2), (PARTITION_THICKNESS, DOOR_CASING, DOORWAY[1]), "RotWood")
    mesh.box((PARTITION_X, middle, doorway[3] + DOOR_CASING / 2), (PARTITION_THICKNESS, DOORWAY[0], DOOR_CASING),
             "RotWood")


def build_chimney_breast(mesh, masonry, position, size, storeys):
    """The stack coming down through the house, with a fireplace on every storey facing the open side (-x)."""
    for storey in range(len(storeys.floors)):
        bottom, top = storeys.span(storey)
        base = bottom + (GROUND_FLOOR_HEIGHT if storey == 0 else 0.0)
        stack_top = top + (BREAST_ABOVE_EAVES if storey == len(storeys.floors) - 1 else 0.0)
        build_breast_brickwork(mesh, position, size, (bottom, base, stack_top))
        build_chimneypiece(masonry, (position[0] - size[0] / 2, position[1]), base)
        if state.fidelity.has_plaster_damage:
            plaster_breast(mesh, position, size, (base, top), storey)


def build_breast_brickwork(mesh, position, size, heights):
    """One storey of the breast around its fireplace; heights: the storey's bottom, the hearth, the top."""
    (x, y), (size_x, size_y) = position, size
    bottom, base, top = heights
    width, height = FIREPLACE
    jamb = (size_y - width) / 2
    for sign in (-1, 1):
        mesh.box((x, y + sign * (width + jamb) / 2, (bottom + top) / 2), (size_x, jamb, top - bottom), "InsideBrick")
    mesh.box((x, y, (base + height + top) / 2), (size_x, width, top - base - height), "InsideBrick")
    mesh.box((x + FIREPLACE_DEPTH / 2, y, base + height / 2), (size_x - FIREPLACE_DEPTH, width, height),
             "InsideSoot")


def build_chimneypiece(masonry, face, base):
    """The stone jambs and mantel shelf around a fireplace; face: the breast's front (x) and the fireplace's middle
    (y)."""
    (x, y), (width, height) = face, FIREPLACE
    jamb_width, jamb_depth = SURROUND_JAMB
    for sign in (-1, 1):
        masonry.box((x - jamb_depth / 2 + SURROUND_SET_IN, y + sign * (width + jamb_width) / 2, base + height / 2),
                    (jamb_depth, jamb_width, height), "StoneGrime")
    overhang, shelf_depth, shelf_thickness = SURROUND_SHELF
    masonry.box((x - shelf_depth / 2 + SURROUND_SET_IN, y, base + height + shelf_thickness / 2),
                (shelf_depth, width + overhang, shelf_thickness), "Stone")


def plaster_breast(mesh, position, size, h_range, storey):
    """The breast's plaster on its four sides, just off the brick, open over the fireplace."""
    (x, y), width = position, FIREPLACE[0]
    half_x, half_y = size[0] / 2 + COPLANAR_CLEARANCE, size[1] / 2 + COPLANAR_CLEARANCE
    across, along = (y - half_y, y + half_y), (x - half_x, x + half_x)
    fireplace = (y - width / 2, y + width / 2, h_range[0], h_range[0] + FIREPLACE[1])
    surfaces = [Surface(lambda s, h: Vector((x - half_x, s, h)), (-1, 0, 0), across, h_range, (fireplace,)),
                Surface(lambda s, h: Vector((x + half_x, s, h)), (1, 0, 0), across, h_range)]
    surfaces += [Surface(lambda s, h, sign=sign: Vector((s, y + sign * half_y, h)), (0, sign, 0), along, h_range)
                 for sign in (-1, 1)]
    for surface in surfaces:
        build_plaster_mosaic(mesh, surface, storey)
