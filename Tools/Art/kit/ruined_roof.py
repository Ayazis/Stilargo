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
from kit.materials import ROOF_MOSS_ATTRIBUTE
from kit.roof import (TILE_DECK_DEPTH, build_ridge_tiles, build_tiled_surface, eave_height, roof_faces,
                      roof_height_at, roof_shape)
from kit.weeds import FERN, GRASS, KEEP_LEDGE, WeedSpot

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
CHIMNEY_ABOVE_RIDGE = 0.45  # how high a whole stack stood above the ridge; a building may give its own
CHIMNEY_BRICK = 0.225
CHIMNEY_WALL = 0.22
CHIMNEY_LOST_COURSES = (2, 8)
CHIMNEY_LOSS_ANGLE = math.radians(200.0)  # the side that lost most: towards the fallen roof
# The top wanders a course or two round the stack (waves per metre), so it breaks in a ragged slope, not in steps.
CHIMNEY_WANDER_COURSES = 1.6
CHIMNEY_WANDER_WAVES = 3.5
CHIMNEY_JOINT = 0.008
# This share of the top bricks came loose: one end lifted by up to this much, out by up to that (metres), tilted.
CHIMNEY_LOOSE_SHARE = 0.25
CHIMNEY_LOOSE_LIFT = 0.04
CHIMNEY_LOOSE_OUT = 0.03
CHIMNEY_LOOSE_TILT = 0.5
# A fragment of the stone crown (length, width, thickness), this share of the stack's reach in from the side that lost
# least, tipped this much; loose bricks lying on the side that lost most; the tuft on top.
CHIMNEY_CROWN = (0.5, 0.28, 0.07)
CHIMNEY_CROWN_OUT = 0.55
CHIMNEY_CROWN_TIP = 0.2
CHIMNEY_LOOSE_BRICKS = 3
CHIMNEY_BRICK_SECTION = (0.105, 0.065)
CHIMNEY_WEED_SCALE = 0.55
CHIMNEY_KEY = 105
# The body's corners weathered brick by brick: each corner is a column a half brick along the walls that run along x
# and a wall thick along y, laid course by course from where the roof meets it. Of its courses a share (at the roof,
# at the top) is worn back on both faces by up to this much (metres), and of those this share lost nearly whole.
CHIMNEY_CORNER = CHIMNEY_BRICK / 2
CHIMNEY_CORNER_DAMAGED = (0.2, 0.5)
CHIMNEY_CORNER_WEAR = (0.015, 0.04)
CHIMNEY_CORNER_LOST = 0.3
CHIMNEY_CORNER_LOST_DEPTH = (0.6, 1.0)  # share of the column's width, along x and along y
CHIMNEY_CORNERS = ((-1, -1), (1, -1), (1, 1), (-1, 1))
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
# The roof's moss field (kit.materials.RoofMoss): moss where low-frequency noise over the roof (in [-1, 1], mostly
# within +-0.6) rises above a threshold set by how good the spot is for moss: at this threshold where moss would cover
# everything, at minus it where nothing; the patches' edges this soft (noise units).
MOSS_THRESHOLD_SPREAD = 0.35
MOSS_PATCH_EDGE = 0.14
MOSS_NOISE_OFFSET = Vector((3.1, 7.9, 1.7))
# Moss cushions on the tiles (kit.ruin.RoofDecay.moss): tested every this far (metres), where the field is at least
# this thick, with this chance; this wide, this much longer than wide and tall.
CUSHION_STEP = 0.5
CUSHION_THICK = 0.8
CUSHION_CHANCE = 0.3
CUSHION_WIDTH = (0.16, 0.34)
CUSHION_ASPECT = 0.75
CUSHION_HEIGHT = 0.07

SLIPPED_TILE = (0.4, (0.19, 0.045))  # length, (width, thickness)
SLIPPED_LIFT = 0.09
SLIPPED_TWIST = 2.2  # how far a slipped tile may turn across the slope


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


def build_ruined_roof(roof, timber, plan, decay, lay_ridge=build_ridge_tiles, *, fallen=None, slipped=0):
    """The roof's tiles and deck into `roof`, its rafters and battens into `timber`; returns where weeds grow on it
    (kit.weeds). fallen: what of the roof fell, where it is not the plan's one break (kit.roof_holes); slipped: loose
    tiles slid out of their courses on each face."""
    fallen = fallen or FallenRoof(plan)
    keeps = SurfaceKeeps(fallen)
    shape = roof_shape()
    moss = MossField(decay.moss) if decay.moss is not None else None
    spots = []
    for index, (face_plan, face) in enumerate(roof_faces(shape)):
        lift = build_tiled_surface(roof, face, decay.sag_metres, keeps)
        spots += roof_weed_spots(face, lift, keeps, index)
        if moss is not None:
            build_moss_cushions(timber, (face, lift), keeps, (index, moss))
        for a, b in face_edges(shape, face_plan):
            lay_ridge(roof, face.at(*a), face.at(*b), keeps.ridge)
        build_rafters(timber, face, lift, fallen, index)
        build_battens(timber, face, lift, fallen, index)
        build_slipped_tiles(roof, (face, lift), keeps, (index, slipped))
    lay_ridge(roof, *ridge_line(shape), keeps.ridge)
    if moss is not None:
        moss.paint(roof)
    return spots


def face_edges(shape, plan):
    """The two side edges of a roof face that round tiles cover, each as two (u, p) points: its hips, or under a
    gable roof its verges."""
    inset = plan.run if shape.is_hipped else 0.0
    return (((0, 0), (inset, plan.run)), ((plan.length, 0), (plan.length - inset, plan.run)))


def ridge_line(shape):
    """The ridge's two ends: between the hips, or under a gable roof from verge to verge."""
    layout = state.layout
    w, d = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
    if shape.is_hipped:
        half = abs(w - d)
        ridge = Vector((0, half, 0)) if d >= w else Vector((half, 0, 0))
    else:
        ridge = Vector((w, 0, 0))
    ridge_h = Vector((0, 0, eave_height() + shape.ridge_run() * math.tan(layout.roof_pitch)))
    return ridge_h - ridge, ridge_h + ridge


def build_slipped_tiles(mesh, surface, keeps, plan):
    """Tiles that lost their hold and came to rest askew on the courses below. plan: the face's index and how many."""
    face, lift = surface
    index, count = plan
    for k in range(count):
        key = (index, k, 721)
        u = face.length * chance(*key, 1)
        p = face.run * chance(*key, 2) ** 1.4
        start, width = face.span_at(p)
        if not start <= u <= start + width or keeps.fallen.depth(face.at(u, p)) > -ROOF_WEED_BACK:
            continue
        centre = face.at(u, p, lift(u, p) + SLIPPED_LIFT)
        twist = (chance(*key, 3) - 0.5) * SLIPPED_TWIST
        along = (face.slope + (face.at(1.0, p) - face.at(0.0, p)).normalized() * twist).normalized()
        length, section = SLIPPED_TILE
        mesh.beam(centre - along * length / 2, centre + along * length / 2, section, "RoofTile", up=face.normal)


class MossField:
    """How thick the moss grows at a point of the roof (0 bare to 1 thick), from a kit.materials.RoofMoss: in broad
    patches, more of them low on the roof and on its shaded side. A smooth field over the roof, so it follows no tile
    channel or barrel."""

    def __init__(self, moss):
        layout = state.layout
        self.moss = moss
        self.eaves = eave_height()
        towards = Vector((*moss.shaded_towards, 0.0)).normalized()
        self.towards = towards
        self.reach = abs(towards.x) * (layout.width / 2 + layout.verge) + abs(towards.y) * (layout.depth / 2 +
                                                                                             layout.overhang)

    def goodness(self, point):
        """How good a spot is for moss, as the share of it moss would cover (0-1)."""
        moss = self.moss
        rise = min(max((point.z - self.eaves) / moss.bare_height, 0.0), 1.0)
        by_height = 1.0 + (moss.ridge_share - 1.0) * rise
        shade = min(max(0.5 + 0.5 * Vector((point.x, point.y, 0.0)).dot(self.towards) / self.reach, 0.0), 1.0)
        by_shade = moss.sunny_share + (1.0 - moss.sunny_share) * shade
        return moss.share * by_height * by_shade

    def at(self, point):
        threshold = MOSS_THRESHOLD_SPREAD * (1.0 - 2.0 * self.goodness(point))
        patch = noise.noise(Vector(point) * self.moss.patch_waves + MOSS_NOISE_OFFSET)
        x = min(max((patch - threshold + MOSS_PATCH_EDGE) / (2 * MOSS_PATCH_EDGE), 0.0), 1.0)
        return x * x * (3.0 - 2.0 * x)

    def paint(self, mesh):
        """Writes the field into the mesh's corners (kit.materials.ROOF_MOSS_ATTRIBUTE), for its material."""
        layer = mesh.bm.verts.layers.float.new(ROOF_MOSS_ATTRIBUTE)
        total = 0.0
        for vert in mesh.bm.verts:
            vert[layer] = self.at(vert.co)
            total += vert[layer]
        print(f"Roof moss: {total / max(1, len(mesh.bm.verts)):.2f} of the roof's corners mossed")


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
            spots.append(WeedSpot(tuple(root), kind, low + (high - low) * chance(*key, 5), key, tuple(up), KEEP_LEDGE))
    return spots


def build_moss_cushions(mesh, surface, keeps, moss):
    """Cushions of moss on the tiles where the roof's moss field is thick, none near the break. surface: the face and
    its sag (lift); moss: the face's index and the roof's MossField."""
    face, lift = surface
    index, field = moss
    for i in range(int(face.length / CUSHION_STEP)):
        for j in range(int(face.run * face.slope_len / CUSHION_STEP)):
            key = (index, i, j, 711)
            u = (i + chance(*key, 1)) * CUSHION_STEP
            p = (j + chance(*key, 2)) * CUSHION_STEP / face.slope_len  # up the slope, as a plan run
            if p >= face.run:
                continue
            start, width = face.span_at(p)
            point = face.at(u, p)
            if not start <= u <= start + width or keeps.fallen.depth(point) > -ROOF_WEED_BACK:
                continue
            centre = face.at(u, p, lift(u, p) + ON_TILES)
            if keeps.is_in_patch(point) or field.at(centre) < CUSHION_THICK or chance(*key, 3) >= CUSHION_CHANCE:
                continue
            low, high = CUSHION_WIDTH
            size = low + (high - low) * chance(*key, 4)
            mesh.lump(centre, (size, size * CUSHION_ASPECT, CUSHION_HEIGHT), "MossClump")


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


def build_ruined_chimney(mesh, position, size, above_ridge=CHIMNEY_ABOVE_RIDGE):
    """The brick stack from below the roof, open at the top around its flue, its top lost brick by brick: courses in
    running bond, lower towards the fallen roof, a few top bricks loosened and tilted, a fragment of the stone crown
    still lying on the side that lost least and loose bricks on the side that lost most. No pot and no smoke. Returns
    the tuft rooted on its top (kit.weeds)."""
    stack = ChimneyStack(position, size, above_ridge)
    for k, wall in enumerate(stack.walls()):
        build_chimney_wall(mesh, stack, wall, k)
    for k, corner in enumerate(CHIMNEY_CORNERS):
        build_chimney_corner(mesh, stack, corner, k)
    build_chimney_crown(mesh, stack)
    build_chimney_loose_bricks(mesh, stack)
    (x, y), (size_x, size_y) = position, size
    flue = (size_x - 2 * CHIMNEY_WALL, size_y - 2 * CHIMNEY_WALL)
    soot = stack.base - FLUE_SOOT_DEPTH
    mesh.poly([(x + sx * flue[0] / 2, y + sy * flue[1] / 2, soot) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
              "InsideSoot", (0, 0, 1))
    return [stack.weed_spot()]


class ChimneyStack:
    """A ruined chimney's stack: where it stands, its solid body's top (base) and how many courses above that are left
    at any point of its top."""

    def __init__(self, position, size, above_ridge=CHIMNEY_ABOVE_RIDGE):
        layout = state.layout
        (self.x, self.y), (self.size_x, self.size_y) = position, size
        corners = [(self.x + sx * self.size_x / 2, self.y + sy * self.size_y / 2) for sx in (-1, 1) for sy in (-1, 1)]
        self.bottom = min(roof_height_at(cx, cy) for cx, cy in corners) - 0.3
        full_top = layout.eaves + roof_shape().ridge_run() * math.tan(layout.roof_pitch) + above_ridge
        self.courses = CHIMNEY_LOST_COURSES[1]
        self.base = full_top - self.courses * BRICK_COURSE
        self.towards = Vector((math.cos(CHIMNEY_LOSS_ANGLE), math.sin(CHIMNEY_LOSS_ANGLE), 0.0))
        self.reach = max(self.size_x, self.size_y) / 2

    def walls(self):
        """Each wall's body: its middle (x, y), its size (x, y) and the axis it runs along. The walls along x stop a
        corner column short of the stack's corners (build_chimney_corner)."""
        x, y, sx, sy, wall = self.x, self.y, self.size_x, self.size_y, CHIMNEY_WALL
        along = sx - 2 * CHIMNEY_CORNER
        return [((x, y - sy / 2 + wall / 2), (along, wall), (1, 0)), ((x, y + sy / 2 - wall / 2), (along, wall), (1, 0)),
                ((x - sx / 2 + wall / 2, y), (wall, sy - 2 * wall), (0, 1)),
                ((x + sx / 2 - wall / 2, y), (wall, sy - 2 * wall), (0, 1))]

    def lean(self, px, py):
        """0 on the side that lost least, 1 on the side that lost most."""
        return 0.5 + 0.5 * ((px - self.x) * self.towards.x + (py - self.y) * self.towards.y) / self.reach

    def courses_left(self, px, py):
        """Whole courses still standing above the body at a point of the top: fewer towards the fallen roof, wandering
        a course or two around the stack."""
        low, high = CHIMNEY_LOST_COURSES
        wander = CHIMNEY_WANDER_COURSES * noise.noise(Vector((px * CHIMNEY_WANDER_WAVES, py * CHIMNEY_WANDER_WAVES,
                                                              4.4)))
        lost = round(low + (high - low) * self.lean(px, py) + wander)
        return self.courses - min(high, max(low, lost))

    def top_at(self, px, py):
        return self.base + self.courses_left(px, py) * BRICK_COURSE

    def weed_spot(self):
        """A tuft on the top that lost least, by the crown fragment."""
        px, py = self.x - self.towards.x * self.reach * 0.8, self.y - self.towards.y * self.reach * 0.8
        px = min(max(px, self.x - self.size_x / 2 + CHIMNEY_WALL / 2), self.x + self.size_x / 2 - CHIMNEY_WALL / 2)
        py = min(max(py, self.y - self.size_y / 2 + CHIMNEY_WALL / 2), self.y + self.size_y / 2 - CHIMNEY_WALL / 2)
        return WeedSpot((px, py, self.top_at(px, py)), GRASS, CHIMNEY_WEED_SCALE, (CHIMNEY_KEY, 1), keep=KEEP_LEDGE)


def build_chimney_wall(mesh, stack, wall, k):
    """One wall of the stack: its solid body, then course by course the bricks still there, in running bond; the top
    brick of a column now and then loosened, standing a little out and tilted."""
    (cx, cy), (wx, wy), (ax, ay) = wall
    mesh.box((cx, cy, (stack.bottom + stack.base) / 2), (wx, wy, stack.base - stack.bottom), "Brick")
    if ax:
        wx += 2 * CHIMNEY_CORNER  # the coursed top runs over the corner columns
    length, thick = (wx, wy) if ax else (wy, wx)
    along = Vector((ax, ay, 0.0))
    outward = Vector((cx - stack.x, cy - stack.y, 0.0)).normalized()
    for course in range(stack.courses):
        z = stack.base + (course + 0.5) * BRICK_COURSE
        start = -length / 2 - (course % 2) * CHIMNEY_BRICK / 2
        while start < length / 2 - 1e-3:
            a, b = max(start, -length / 2), min(start + CHIMNEY_BRICK, length / 2)
            start += CHIMNEY_BRICK
            middle = Vector((cx, cy, z)) + along * (a + b) / 2
            left = stack.courses_left(middle.x, middle.y)
            if course >= left:
                continue
            key = (CHIMNEY_KEY, k, course, round(a * 1000))
            ends = [Vector((cx, cy, z)) + along * a, Vector((cx, cy, z)) + along * (b - CHIMNEY_JOINT)]
            up = Vector((0.0, 0.0, 1.0))
            if course == left - 1 and chance(*key, 1) < CHIMNEY_LOOSE_SHARE:
                ends[int(chance(*key, 2) * 2)] += Vector((0.0, 0.0, CHIMNEY_LOOSE_LIFT * chance(*key, 3)))
                ends = [end + outward * CHIMNEY_LOOSE_OUT * chance(*key, 4) for end in ends]
                up = up + outward * CHIMNEY_LOOSE_TILT * (chance(*key, 5) - 0.3)
            mesh.beam(ends[0], ends[1], (thick, BRICK_COURSE - CHIMNEY_JOINT), "Brick", up=up)


def build_chimney_corner(mesh, stack, corner, k):
    """One corner column of the stack's body: whole below the roof, above it course by course, runs of sound courses
    as one block, the others worn back or lost nearly whole, more of them towards the top."""
    sign_x, sign_y = corner
    x, y = stack.x + sign_x * stack.size_x / 2, stack.y + sign_y * stack.size_y / 2
    roof = roof_height_at(x, y)
    first = math.ceil((roof - stack.bottom) / BRICK_COURSE)
    courses = math.floor((stack.base - stack.bottom) / BRICK_COURSE)
    sound_from = stack.bottom
    low, high = CHIMNEY_CORNER_DAMAGED
    for course in range(first, courses):
        bottom = stack.bottom + course * BRICK_COURSE
        top = stack.base if course == courses - 1 else bottom + BRICK_COURSE
        key = (CHIMNEY_KEY, 20 + k, course)
        if chance(*key, 1) >= low + (high - low) * (course - first) / max(1, courses - first):
            continue
        lay_corner_piece(mesh, (x, y, corner), (sound_from, bottom), (0.0, 0.0))
        lay_corner_piece(mesh, (x, y, corner), (bottom, top), corner_wear(key))
        sound_from = top
    lay_corner_piece(mesh, (x, y, corner), (sound_from, stack.base), (0.0, 0.0))


def corner_wear(key):
    """How far a damaged corner course is worn back (along x, along y; metres)."""
    if chance(*key, 2) < CHIMNEY_CORNER_LOST:
        low, high = CHIMNEY_CORNER_LOST_DEPTH
        return (CHIMNEY_CORNER * (low + (high - low) * chance(*key, 3)),
                CHIMNEY_WALL * (low + (high - low) * chance(*key, 4)))
    low, high = CHIMNEY_CORNER_WEAR
    return low + (high - low) * chance(*key, 5), low + (high - low) * chance(*key, 6)


def lay_corner_piece(mesh, corner, heights, wear):
    """A block of a corner column between two heights, its outer faces worn back by wear (along x, along y)."""
    x, y, (sign_x, sign_y) = corner
    z0, z1 = heights
    wear_x, wear_y = wear
    width_x, width_y = CHIMNEY_CORNER - wear_x, CHIMNEY_WALL - wear_y
    if z1 - z0 < 1e-3 or width_x < 1e-3 or width_y < 1e-3:
        return
    centre = (x - sign_x * (wear_x + width_x / 2), y - sign_y * (wear_y + width_y / 2), (z0 + z1) / 2)
    mesh.box(centre, (width_x, width_y, z1 - z0), "Brick")


def build_chimney_crown(mesh, stack):
    """A fragment of the stone crown, still lying on the top that lost least, tipped towards the fallen side."""
    length, width, thick = CHIMNEY_CROWN
    centre = Vector((stack.x, stack.y, 0.0)) - stack.towards * stack.reach * CHIMNEY_CROWN_OUT
    centre.z = stack.top_at(centre.x, centre.y) + thick / 2
    across = Vector((-stack.towards.y, stack.towards.x, 0.0))
    up = Vector((0.0, 0.0, 1.0)) + stack.towards * CHIMNEY_CROWN_TIP
    mesh.beam(centre - across * length / 2, centre + across * length / 2, (width, thick), "Stone", up=up)


def build_chimney_loose_bricks(mesh, stack):
    """A few bricks that came loose and lie across the top on the side that lost most."""
    for n in range(CHIMNEY_LOOSE_BRICKS):
        key = (CHIMNEY_KEY, 9, n)
        spread = Vector((-stack.towards.y, stack.towards.x, 0.0)) * stack.reach * (chance(*key, 1) - 0.5)
        centre = Vector((stack.x, stack.y, 0.0)) + stack.towards * stack.reach * 0.75 + spread
        centre.z = stack.top_at(centre.x, centre.y) + CHIMNEY_BRICK_SECTION[1] / 2
        yaw = math.tau * chance(*key, 2)
        direction = Vector((math.cos(yaw), math.sin(yaw), 0.0))
        up = Vector((chance(*key, 3) - 0.5, chance(*key, 4) - 0.5, 2.0))
        mesh.beam(centre - direction * CHIMNEY_BRICK / 2, centre + direction * CHIMNEY_BRICK / 2,
                  CHIMNEY_BRICK_SECTION, "BrickBroken", up=up)
