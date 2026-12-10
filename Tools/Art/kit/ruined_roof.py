"""A ruin's roof after a century. The part the damage plan names fell in; the rest sags, has lost tiles in patches
and its hip tiles in runs, and its gutters are gone. Along the break grey rafters and battens stick out past the last
tiles, a few rafters still hang from where they were nailed, others lie on the top floor. The chimney still stands,
its top courses gone, open to the sky.
"""
import math

from mathutils import Vector, noise

from kit import state
from kit.broken_wall import chance
from kit.damage_plan import BRICK_COURSE, is_inside, roof_break
from kit.roof import (TILE_DECK_DEPTH, build_ridge_tiles, build_tiled_surface, eave_height, roof_faces,
                      roof_height_at, roof_shape)
from kit.weeds import FERN, GRASS, WeedSpot

# The break wanders off the plan's straight line, broadly and finely: (waves per metre, metres).
BREAK_RAGGEDNESS = ((0.35, 0.45), (1.7, 0.16))
TILE_EDGE_JITTER = 0.3  # each tile at the edge held on a little longer or shorter than its neighbours
DECK_BACK = 0.35  # the boards under the tiles have rotted back this far behind the last tiles
DECK_GRID = (28, 18)
# Missing tiles on the surviving roof: in patches (noise over the roof above this), and more along the break.
MISSING_PATCH_SCALE = 0.75
MISSING_PATCH_ABOVE = 0.3
MISSING_PATCH_SHARE = 0.8
NEAR_BREAK = 0.7
NEAR_BREAK_MISSING = 0.45
RIDGE_RUN_SCALE = 1.1  # runs of lost hip tiles
RIDGE_RUN_ABOVE = 0.22
RIDGE_BACK = 0.2  # hip tiles end this far behind the break
# Timbers: rafters under the battens under the deck.
RAFTER_SPACING = 0.55
RAFTER_SECTION = (0.08, 0.14)
BATTEN_SECTION = (0.045, 0.03)
BATTEN_SPACING = 0.36
TIMBER_SAMPLE = 0.08  # metres between the points a timber is tested at against the break
RAFTER_STUB = (0.15, 1.3)  # how far a broken rafter sticks out past the break
BATTEN_STUB = (0.05, 0.55)
NEAR_EDGE_TIMBERS = 2.6  # timbers are modelled this far back under the surviving roof, as far as the eye reaches in
STUB_DROOP_DEGREES = (0.0, 28.0)
HANGING_SHARE = 0.45  # of the rafters that fell, those still hanging from their top end
HANGING_REACH = 0.9  # a rafter can hang only if its top end was this close to the surviving roof
HANGING_LENGTH = (0.9, 2.3)
HANGING_SWING = (0.1, 0.45)  # they hang nearly straight down, swung in this far (metres per metre) under the roof
HANGING_INSIDE = 0.4  # only rafters nailed this far inside the walls can hang free of them
FALLEN_RAFTERS = 5
FALLEN_RAFTER_LENGTH = (1.8, 3.4)
FALLEN_RAFTER_LIFT = (0.1, 0.9)
# The chimney: its top lost this many courses, more on one side than the other, a brick up or down here and there.
CHIMNEY_BRICK = 0.225
CHIMNEY_WALL = 0.22
CHIMNEY_LOST_COURSES = (2, 8)
CHIMNEY_LOSS_ANGLE = math.radians(200.0)  # the side that lost most: towards the fallen roof
FLUE_SOOT_DEPTH = 0.7
# Weeds on the surviving roof: tested every this far, rooted in the holes of missing tiles with this chance, and on
# the tiles along the lowest courses (this far up from the eave), where moss and silt gather, with this chance.
ROOF_WEED_STEP = 0.45
ROOF_WEED_IN_HOLES = 0.45
ROOF_WEED_AT_EAVES = 0.1
EAVES_BAND = 1.2
ROOF_WEED_BACK = 0.4  # none this close to the break
ROOF_WEED_SCALE = (0.45, 0.95)
ROOF_FERN_SHARE = 0.15
ON_TILES = 0.04  # a tuft on the tiles roots this far above their reference sheet


class FallenRoof:
    """How far a plan point lies into the part of the roof that fell: positive inside it, negative under the
    surviving roof, in metres from the break, which wanders off the plan's line."""

    def __init__(self, plan):
        self.outline = plan.fallen_roof
        self.line = roof_break(plan)
        xs, ys = [x for x, _ in self.outline], [y for _, y in self.outline]
        self.bounds = (min(xs), max(xs), min(ys), max(ys))

    def depth(self, point):
        x, y = point[0], point[1]
        x0, x1, y0, y1 = self.bounds
        inside = is_inside((min(max(x, x0 + 1e-3), x1 - 1e-3), min(max(y, y0 + 1e-3), y1 - 1e-3)), self.outline)
        distance = min(distance_to_segment((x, y), a, b) for a, b in zip(self.line, self.line[1:]))
        ragged = sum(metres * noise.noise(Vector((x * waves, y * waves, 1.3))) for waves, metres in BREAK_RAGGEDNESS)
        return (distance if inside else -distance) + ragged


def distance_to_segment(point, a, b):
    (px, py), (ax, ay), (bx, by) = point, a, b
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def point_key(point, salt):
    return round(point[0] * 100), round(point[1] * 100), round(point[2] * 100), salt


class SurfaceKeeps:
    """Which parts of a roof face are left (kit.roof.build_tiled_surface)."""

    grid = DECK_GRID

    def __init__(self, fallen):
        self.fallen = fallen

    def deck(self, point):
        return self.fallen.depth(point) < -DECK_BACK

    def tile(self, point, kind):
        depth = self.fallen.depth(point)
        if depth > (chance(*point_key(point, 1)) - 0.5) * TILE_EDGE_JITTER:
            return False
        missing = MISSING_PATCH_SHARE if self.is_in_patch(point) else 0.0
        if depth > -NEAR_BREAK:
            missing = max(missing, NEAR_BREAK_MISSING * (1.0 + depth / NEAR_BREAK))
        return chance(*point_key(point, 2)) >= missing

    @staticmethod
    def is_in_patch(point):
        """Whether a point lies in one of the patches where the roof lost most of its tiles."""
        patch = noise.noise(Vector((point.x * MISSING_PATCH_SCALE, point.y * MISSING_PATCH_SCALE, 7.7)))
        return patch > MISSING_PATCH_ABOVE

    def ridge(self, point):
        if self.fallen.depth(point) > -RIDGE_BACK:
            return False
        run = noise.noise(Vector((point.x * RIDGE_RUN_SCALE, point.y * RIDGE_RUN_SCALE, point.z * 0.3 + 2.9)))
        return run < RIDGE_RUN_ABOVE


def build_ruined_roof(roof, timber, plan, decay):
    """The roof's tiles and deck into `roof`, its rafters and battens into `timber`; returns where weeds grow on it
    (kit.weeds)."""
    fallen = FallenRoof(plan)
    keeps = SurfaceKeeps(fallen)
    shape = roof_shape()
    spots = []
    for index, (face_plan, face) in enumerate(roof_faces(shape)):
        lift = build_tiled_surface(roof, face, decay.sag_metres, keeps)
        spots += roof_weed_spots(face, lift, keeps, index)
        build_ridge_tiles(roof, face.at(0, 0), face.at(face_plan.run, face_plan.run), keeps.ridge)
        build_ridge_tiles(roof, face.at(face_plan.length, 0),
                          face.at(face_plan.length - face_plan.run, face_plan.run), keeps.ridge)
        build_rafters(timber, face, lift, fallen, index)
        build_battens(timber, face, lift, fallen, index)
    layout = state.layout
    w, d = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
    half = abs(w - d)
    ridge = Vector((0, half, 0)) if d >= w else Vector((half, 0, 0))
    ridge_h = Vector((0, 0, eave_height() + shape.ridge_run() * math.tan(layout.roof_pitch)))
    build_ridge_tiles(roof, ridge_h - ridge, ridge_h + ridge, keeps.ridge)
    return spots


def roof_weed_spots(face, lift, keeps, index):
    """Tufts in the holes where tiles are missing and along the lowest courses, away from the break."""
    spots = []
    for i in range(int(face.length / ROOF_WEED_STEP)):
        for j in range(int(face.run / ROOF_WEED_STEP)):
            key = (index, i, j, 701)
            u = (i + chance(*key, 1)) * ROOF_WEED_STEP
            p = (j + chance(*key, 2)) * ROOF_WEED_STEP
            start, width = face.span_at(p)
            point = face.at(u, p)
            if not start <= u <= start + width or keeps.fallen.depth(point) > -ROOF_WEED_BACK:
                continue
            in_hole = keeps.is_in_patch(point)
            at_eaves = p * face.slope_len < EAVES_BAND
            if chance(*key, 3) >= (ROOF_WEED_IN_HOLES if in_hole else ROOF_WEED_AT_EAVES if at_eaves else 0.0):
                continue
            root = face.at(u, p, lift(u, p) - (TILE_DECK_DEPTH if in_hole else -ON_TILES))
            kind = FERN if chance(*key, 4) < ROOF_FERN_SHARE else GRASS
            low, high = ROOF_WEED_SCALE
            up = (face.normal + Vector((0.0, 0.0, 1.0))).normalized()
            spots.append(WeedSpot(tuple(root), kind, low + (high - low) * chance(*key, 5), key, tuple(up)))
    return spots


def timber_point(face, lift, u, p, below):
    """A point `below` metres under the deck at (u, p) of a face, following its sag."""
    return face.at(u, p, lift(u, p) - TILE_DECK_DEPTH - below)


def kept_stretches(samples, keep):
    """Runs of consecutive sample indices where keep(index), as (first, last) inclusive."""
    runs, start = [], None
    for k in range(len(samples)):
        if keep(k):
            start = k if start is None else start
        elif start is not None:
            runs.append((start, k - 1))
            start = None
    if start is not None:
        runs.append((start, len(samples) - 1))
    return runs


def build_rafters(mesh, face, lift, fallen, face_index):
    """The rafters that cross the break: what is left of them under the surviving roof, a broken end sticking out
    past it, drooping; and of those that fell, some still hang from their top end."""
    count = max(1, round(face.length / RAFTER_SPACING))
    below = BATTEN_SECTION[1] + RAFTER_SECTION[1] / 2
    for k in range(count):
        u = (k + 0.5) * face.length / count
        p_top = face.top_at(u) / face.slope_len
        steps = max(2, round(p_top * face.slope_len / TIMBER_SAMPLE))
        ps = [p_top * t / steps for t in range(steps + 1)]
        depths = [fallen.depth(face.at(u, p)) for p in ps]
        key = (face_index, k, 81)
        if max(depths) < -0.05:
            continue
        if min(depths) > 0.0:
            top = timber_point(face, lift, u, p_top, below)
            if depths[-1] < HANGING_REACH and chance(*key) < HANGING_SHARE and is_well_inside(top):
                build_hanging_rafter(mesh, face, top, key)
            continue
        stub = RAFTER_STUB[0] + (RAFTER_STUB[1] - RAFTER_STUB[0]) * chance(*key, 1)
        for first, last in kept_stretches(ps, lambda t: -NEAR_EDGE_TIMBERS < depths[t] < stub):
            points = [timber_point(face, lift, u, ps[t], below) for t in range(first, last + 1, 3)]
            points.append(timber_point(face, lift, u, ps[last], below))
            free_end = last if last < len(ps) - 1 and depths[last + 1] >= stub else None
            build_broken_timber(mesh, points, RAFTER_SECTION, key, free_end is not None, face.normal)


def build_battens(mesh, face, lift, fallen, face_index):
    """The battens near the break: on the surviving side under the last tiles, and broken off past them."""
    rows = int(face.run * face.slope_len / BATTEN_SPACING)
    for row in range(1, rows):
        p = row * BATTEN_SPACING / face.slope_len
        start, width = face.span_at(p)
        steps = max(2, round(width / TIMBER_SAMPLE))
        us = [start + width * t / steps for t in range(steps + 1)]
        depths = [fallen.depth(face.at(u, p)) for u in us]
        key = (face_index, row, 91)
        stub = BATTEN_STUB[0] + (BATTEN_STUB[1] - BATTEN_STUB[0]) * chance(*key)
        for first, last in kept_stretches(us, lambda t: -NEAR_EDGE_TIMBERS < depths[t] < stub):
            if last - first < 2:
                continue
            points = [timber_point(face, lift, u, p, BATTEN_SECTION[1] / 2) for u in us[first:last + 1:4]]
            points.append(timber_point(face, lift, us[last], p, BATTEN_SECTION[1] / 2))
            is_free = (last < len(us) - 1 and depths[last + 1] >= stub) or (first > 0 and depths[first - 1] >= stub)
            if first > 0 and depths[first - 1] >= stub:
                points.reverse()
            build_broken_timber(mesh, points, BATTEN_SECTION, (*key, first), is_free, face.normal)


def build_broken_timber(mesh, points, section, key, has_free_end, up):
    """A timber along points, its last stretch bent down where it broke off (if has_free_end)."""
    if has_free_end and len(points) >= 2:
        low, high = STUB_DROOP_DEGREES
        droop = math.radians(low + (high - low) * chance(*key, 2))
        end, before = points[-1], points[-2]
        length = (end - before).length
        points[-1] = before + (end - before).normalized() * length * math.cos(droop) - Vector((0, 0, length * math.sin(droop)))
    for a, b in zip(points, points[1:]):
        if (b - a).length > 1e-3:
            mesh.beam(a, b, section, "RotWood", up=up)


def is_well_inside(point):
    layout = state.layout
    return (abs(point.x) < layout.width / 2 - HANGING_INSIDE and abs(point.y) < layout.depth / 2 - HANGING_INSIDE)


def build_hanging_rafter(mesh, face, top, key):
    """A rafter that lost its foot, hanging from where it was nailed at the top, swung in under the roof."""
    low, high = HANGING_LENGTH
    length = low + (high - low) * chance(*key, 3)
    low, high = HANGING_SWING
    inward = Vector((face.slope.x, face.slope.y, 0.0)).normalized() * (low + (high - low) * chance(*key, 4))
    direction = (inward + Vector((0, 0, -1))).normalized()
    mesh.beam(top, top + direction * length, RAFTER_SECTION, "RotWood", up=face.slope)


def build_fallen_rafters(mesh, floor_at, area, rng):
    """Rafters that fell onto the top floor and lie there, one end propped up on the rubble. floor_at(x, y): the
    floor's height there, or None where there is no floor; area: (x0, x1, y0, y1) to drop them in."""
    x0, x1, y0, y1 = area
    laid = 0
    for _ in range(FALLEN_RAFTERS * 10):
        if laid == FALLEN_RAFTERS:
            break
        x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
        angle = rng.uniform(0.0, math.pi)
        length = rng.uniform(*FALLEN_RAFTER_LENGTH)
        lift = rng.uniform(*FALLEN_RAFTER_LIFT)
        direction = Vector((math.cos(angle), math.sin(angle), 0.0))
        a, b = Vector((x, y, 0.0)), Vector((x, y, 0.0)) + direction * length
        if not (x0 < b.x < x1 and y0 < b.y < y1):
            continue
        floor_a, floor_b = floor_at(a.x, a.y), floor_at(b.x, b.y)
        if floor_a is None or floor_b is None:
            continue
        a.z = floor_a + RAFTER_SECTION[1] / 2
        b.z = floor_b + RAFTER_SECTION[1] / 2 + lift
        mesh.beam(a, b, RAFTER_SECTION, "RotWood")
        laid += 1


def build_ruined_chimney(mesh, position, size):
    """The brick stack from below the roof, open at the top around its flue, its top courses lost brick column by
    brick column. No pot and no smoke."""
    layout = state.layout
    (x, y), (size_x, size_y) = position, size
    corners = [(x + sx * size_x / 2, y + sy * size_y / 2) for sx in (-1, 1) for sy in (-1, 1)]
    bottom = min(roof_height_at(cx, cy) for cx, cy in corners) - 0.3
    full_top = layout.eaves + roof_shape().ridge_run() * math.tan(layout.roof_pitch) + 0.45
    low, high = CHIMNEY_LOST_COURSES
    base = full_top - high * BRICK_COURSE
    wall = CHIMNEY_WALL
    walls = [((x, y - size_y / 2 + wall / 2), (size_x, wall), (1, 0)),
             ((x, y + size_y / 2 - wall / 2), (size_x, wall), (1, 0)),
             ((x - size_x / 2 + wall / 2, y), (wall, size_y - 2 * wall), (0, 1)),
             ((x + size_x / 2 - wall / 2, y), (wall, size_y - 2 * wall), (0, 1))]
    towards = Vector((math.cos(CHIMNEY_LOSS_ANGLE), math.sin(CHIMNEY_LOSS_ANGLE), 0.0))
    reach = max(size_x, size_y) / 2
    for k, ((cx, cy), (wx, wy), (ax, ay)) in enumerate(walls):
        mesh.box((cx, cy, (bottom + base) / 2), (wx, wy, base - bottom), "Brick")
        length = wx if ax else wy
        columns = max(1, round(length / CHIMNEY_BRICK))
        for c in range(columns):
            along = -length / 2 + (c + 0.5) * length / columns
            px, py = cx + ax * along, cy + ay * along
            # 0 on the side that lost least, 1 on the side that lost most.
            lean = 0.5 + 0.5 * ((px - x) * towards.x + (py - y) * towards.y) / reach
            jitter = 0 if chance(k, c, 102) < 0.6 else (1 if chance(k, c, 103) < 0.5 else -1)
            lost = min(high, max(low, round(low + (high - low) * lean) + jitter))
            courses = high - lost
            if courses <= 0:
                continue
            centre = (px, py, base + courses * BRICK_COURSE / 2)
            piece = (length / columns - 0.004, wy, courses * BRICK_COURSE) if ax else \
                (wx, length / columns - 0.004, courses * BRICK_COURSE)
            mesh.box(centre, piece, "Brick")
    flue = (size_x - 2 * wall, size_y - 2 * wall)
    soot = base - FLUE_SOOT_DEPTH
    mesh.poly([(x + sx * flue[0] / 2, y + sy * flue[1] / 2, soot) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
              "InsideSoot", (0, 0, 1))
