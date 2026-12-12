"""Tiled roofs: every Roman tile modelled, hip, ridge and verge tiles, gable walls, gutters, downpipes and a chimney.

The roof's shape is the layout's `roof` ("hip" or "gable"); roof_shape() gives its builder.
"""
import math

from mathutils import Vector

from kit import state
from kit.mesh import LEFT, RIGHT, sides

# Old roofs settle between the rafters: each face dips by up to this much in its middle (metres; below ROOF_COVER so
# the tiles never meet the deck), on a grid of this many cells along the eave and up the slope.
ROOF_SAG = (0.025, 0.05)
ROOF_SAG_GRID = (12, 8)
ROOF_COVER = 0.06  # the tiled surface sits this far above the roof deck
ROOF_BASE = 0.02  # the deck's eave line above the top of the walls
# Both builds lay every tile, Roman style: rows of concave channel tiles with convex covers over their joints, each
# course lapping the one below. The slim build's curves are coarser (Fidelity.tile_arc_segments), and the roof bake
# carries the detailed tiles' colour and roundness onto them. Metres; "across" runs along the eave, heights are off a
# sagging reference sheet at ROOF_COVER.
TILE_PITCH = 0.21  # from one cover row to the next
TILE_LENGTH = 0.45  # down the slope
TILE_EXPOSURE = 0.36  # each course starts this far up the slope from the one below
TILE_EAVE_OVERHANG = 0.03  # the first course reaches past the eave line
COVER_RADIUS = 0.065
COVER_BASE = -0.03
CHANNEL_RADIUS = 0.1
CHANNEL_HALF_ARC = math.radians(55)
CHANNEL_RIM = -0.005
TILE_THICKNESS = 0.015
TILE_DECK_DEPTH = 0.055  # the deck under the tiles, below the channels' bottoms and within the bake's reach
TILE_TOE_LIFT = 0.012  # a tile's lower end rests on the course below
SHORTEST_TILE = 0.1  # tiles cut shorter than this at a hip are left out
TILE_SHIFT = (0.01, 0.015, 0.005)  # random offset per tile: across, down the slope, up
TILE_TWIST_DEGREES = 1.5
SLIPPED_TILE_CHANCE = 0.015
SLIPPED_TILE_DROP = 0.07
RIDGE_TILE_LENGTH = 0.36
RIDGE_TILE_RADIUS = 0.1
# A gable's verge: the cut ends of the tile rows sit in a mortar bed this thick (metres) and deep below the deck, with
# a row of round tiles on top, as Mediterranean verges are finished.
VERGE_BED_THICKNESS = 0.1
VERGE_BED_DEPTH = 0.16
DRAINPIPE_BRACKETS = (1.6, 3.8, 6.2, 8.6)  # heights of the iron brackets holding each downpipe to the wall
DRAINPIPE_FROM_CORNER = 0.3
CHIMNEY_POT_TOP = 0.58  # the pot's rim above the stack's top, where the smoke starts
GABLE_SIDES = (LEFT, RIGHT)
DRAINPIPE_OFF_WALL = 0.1


class RoofFace:
    """One roof face: at(u, p, lift) gives a point u along the eave, p up the slope in plan and lift off the deck; the
    face's normal, along (eave) and slope (uphill) directions; and its eave length, run to the ridge in plan and slope
    length per plan metre. A hipped face narrows towards the ridge (its ends are hips); a gable face doesn't."""

    def __init__(self, at, frame, extent):
        self.at = at
        self.normal, self.along, self.slope = frame
        self.length, self.run, self.slope_len, self.is_hipped = extent

    def facing(self, across, up):
        """A direction in the face's cross-section (across the eave, off the deck) as a world vector."""
        return self.along * across + self.normal * up

    def span_at(self, p):
        """(start, width) of the face along the eave at p up the slope."""
        if self.is_hipped:
            return p, self.length - 2 * p
        return 0.0, self.length

    def top_at(self, u):
        """How far up the slope (metres along it) the face reaches at u along the eave: to a hip or the ridge."""
        if self.is_hipped:
            return min(u, self.length - u, self.run) * self.slope_len
        return self.run * self.slope_len


class TilePlacement:
    """Which tile ("cover" or "channel"), its row's centre along the eave and its span down the slope (metres from
    the eave, lower end first)."""

    def __init__(self, kind, centre, span):
        self.kind = kind
        self.centre = centre
        self.low, self.high = span


class FacePlan:
    """A roof face in plan: its eave's start corner, the direction along the eave and the one inward to the ridge, its
    eave length and its run (plan distance) to the ridge."""

    def __init__(self, start, along, inward, extent):
        self.start = Vector(start)
        self.along = Vector(along)
        self.inward = Vector(inward)
        self.length, self.run = extent


class HipRoof:
    """Four tiled faces meeting at hips and a ridge along the longer side, with gutters along every eave. Its left
    and right faces reach past the side walls by the layout's verge overhang (a row house keeps them flush)."""

    is_hipped = True

    @staticmethod
    def faces():
        layout = state.layout
        w, d = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
        run = min(w, d)
        return [
            FacePlan((-w, -d, 0), (1, 0, 0), (0, 1, 0), (2 * w, run)),
            FacePlan((w, d, 0), (-1, 0, 0), (0, -1, 0), (2 * w, run)),
            FacePlan((w, -d, 0), (0, 1, 0), (-1, 0, 0), (2 * d, run)),
            FacePlan((-w, d, 0), (0, -1, 0), (1, 0, 0), (2 * d, run)),
        ]

    def build(self, mesh):
        for plan, face in roof_faces(self):
            build_tiled_surface(mesh, face)
            build_ridge_tiles(mesh, face.at(0, 0), face.at(plan.run, plan.run))
            build_ridge_tiles(mesh, face.at(plan.length, 0), face.at(plan.length - plan.run, plan.run))
            build_gutter(mesh, face.at(0, 0) - plan.inward * 0.08, face.at(plan.length, 0) - plan.inward * 0.08)
        layout = state.layout
        w, d = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
        half = abs(w - d)
        ridge = Vector((0, half, 0)) if d >= w else Vector((half, 0, 0))
        ridge_h = Vector((0, 0, eave_height() + self.ridge_run() * math.tan(layout.roof_pitch)))
        build_ridge_tiles(mesh, ridge_h - ridge, ridge_h + ridge)

    @staticmethod
    def ridge_run():
        layout = state.layout
        return min(layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang)

    @staticmethod
    def run_at(x, y):
        """Plan distance from a point to the nearest eave."""
        layout = state.layout
        return min(layout.width / 2 + layout.verge - abs(x), layout.depth / 2 + layout.overhang - abs(y))

    @staticmethod
    def downpipes():
        """(x, y) of each downpipe and the plan direction from it to its wall, one near each corner."""
        layout = state.layout
        w, d = layout.width / 2, layout.depth / 2
        corner, off = DRAINPIPE_FROM_CORNER, DRAINPIPE_OFF_WALL
        return [((-w + corner, -d - off), (0, 1)), ((w - corner, -d - off), (0, 1)),
                ((w + off, d - corner), (-1, 0)), ((-w - off, d - corner), (1, 0))]


class GableRoof:
    """Two tiled faces from the front and back eaves to a ridge parallel to the front, with brick gables on the left
    and right walls under mortared verges, as a row house stands between its neighbours."""

    is_hipped = False

    @staticmethod
    def faces():
        layout = state.layout
        w, d = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
        return [
            FacePlan((-w, -d, 0), (1, 0, 0), (0, 1, 0), (2 * w, d)),
            FacePlan((w, d, 0), (-1, 0, 0), (0, -1, 0), (2 * w, d)),
        ]

    def build(self, mesh):
        for plan, face in roof_faces(self):
            build_tiled_surface(mesh, face)
            build_gutter(mesh, face.at(0, 0) - plan.inward * 0.08, face.at(plan.length, 0) - plan.inward * 0.08)
            for u, inward in ((0.0, 1.0), (plan.length, -1.0)):
                build_verge(mesh, face, u, inward)
        w = state.layout.width / 2 + state.layout.verge
        ridge_h = eave_height() + self.ridge_run() * math.tan(state.layout.roof_pitch)
        build_ridge_tiles(mesh, Vector((-w, 0, ridge_h)), Vector((w, 0, ridge_h)))
        if state.layout.is_plastered:
            return  # kit.plaster renders the gables with the walls below them
        for side in sides():
            if side.index in GABLE_SIDES:
                build_gable_wall(mesh, side)

    @staticmethod
    def ridge_run():
        return state.layout.depth / 2 + state.layout.overhang

    @staticmethod
    def run_at(x, y):
        return state.layout.depth / 2 + state.layout.overhang - abs(y)

    @staticmethod
    def downpipes():
        """Two downpipes under each eave, near the corners of the front and back walls."""
        layout = state.layout
        w, d = layout.width / 2, layout.depth / 2
        corner, off = DRAINPIPE_FROM_CORNER, DRAINPIPE_OFF_WALL
        return [((-w + corner, -d - off), (0, 1)), ((w - corner, -d - off), (0, 1)),
                ((w - corner, d + off), (0, -1)), ((-w + corner, d + off), (0, -1))]


ROOF_SHAPES = {"hip": HipRoof, "gable": GableRoof}


def roof_shape():
    """The builder for the build's roof shape."""
    shape = ROOF_SHAPES.get(state.layout.roof)
    if shape is None:
        raise ValueError(f"Unknown roof shape {state.layout.roof!r}; expected one of {sorted(ROOF_SHAPES)}")
    return shape()


def eave_height():
    return state.layout.eaves + ROOF_BASE


def roof_faces(shape):
    """Each of the shape's faces as (plan, RoofFace)."""
    pitch = state.layout.roof_pitch
    base = eave_height()
    rise = math.tan(pitch)
    slope_len = 1 / math.cos(pitch)
    up = Vector((0, 0, 1))
    result = []
    for plan in shape.faces():
        slope = (plan.inward + up * rise).normalized()
        normal = plan.along.cross(slope).normalized()
        if normal.z < 0:
            normal = -normal

        def at(u, p, lift=0.0, plan=plan, normal=normal):
            return plan.start + plan.along * u + plan.inward * p + up * (base + p * rise) + normal * lift

        extent = (plan.length, plan.run, slope_len, shape.is_hipped)
        result.append((plan, RoofFace(at, (normal, plan.along, slope), extent)))
    return result


def build_roof(mesh):
    roof_shape().build(mesh)


def build_tiled_surface(mesh, face, sag_range=ROOF_SAG, keeps=None):
    """The tiled surface, sagging a little in the middle between eave, hips and ridge: every tile on a dark deck that
    shows in the gaps. A flat sheet with the tiles baked on read as a picture from above: real barrels catch the light
    along one side and shade the channel beside them. keeps: a ruin's SurfaceKeeps (which tiles and deck are left);
    returns the sheet's lift(u, p) off the deck."""
    sag = state.wear_rng.uniform(*sag_range)
    run = face.run

    def sheet_lift(u, p):
        """Height of the sheet above the deck: ROOF_COVER, less the sag in the middle of the face."""
        start, width = face.span_at(p)
        along = min(1.0, max(0.0, (u - start) / width)) if width > 0 else 0.5
        return ROOF_COVER - sag * math.sin(math.pi * along) * math.sin(math.pi * min(1.0, max(0.0, p / run)))

    if keeps is None:
        build_sheet(mesh, face, lambda u, p: sheet_lift(u, p) - TILE_DECK_DEPTH, "RoofUnder")
        build_tiles(mesh, face, sheet_lift)
    else:
        build_sheet(mesh, face, lambda u, p: sheet_lift(u, p) - TILE_DECK_DEPTH, "RoofUnder", keeps.deck, keeps.grid)
        build_tiles(mesh, face, sheet_lift, keeps.tile)
    return sheet_lift


def build_sheet(mesh, face, lift, material, keeps=None, grid=ROOF_SAG_GRID):
    """The face as one smooth sheet, lift(u, p) off the deck, on a grid fine enough to follow the sag; keeps(point):
    whether a cell is there, by its middle."""
    cells_u, cells_p = grid

    def plan(i, j):
        """Grid point i along the eave, j up the slope (a hipped face narrows towards its ridge)."""
        p = face.run * j / cells_p
        start, width = face.span_at(p)
        return start + width * i / cells_u, p

    cells = []
    for i in range(cells_u):
        for j in range(cells_p):
            points = [plan(a, b) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            if keeps is not None and not keeps(face.at(*plan(i + 0.5, j + 0.5))):
                continue
            cells.append(mesh.poly_uv([face.at(u, p, lift(u, p)) for u, p in points],
                                      [(u, p * face.slope_len) for u, p in points], material, face.normal))
    mesh.weld(cells)


def build_tiles(mesh, face, sheet_lift, keeps=None):
    """Rows of channel tiles down the slope with cover rows over their joints, course by course from the eave; each
    row stops at the hips (or the ridge), where the hip or ridge tiles cover its cut ends. keeps(point, kind): whether
    a tile is still there, by its middle."""
    rows = int(face.length / TILE_PITCH)
    first = (face.length - (rows - 1) * TILE_PITCH) / 2
    for row in range(-1, rows):
        for kind, centre in (("cover", first + row * TILE_PITCH), ("channel", first + (row + 0.5) * TILE_PITCH)):
            if kind == "cover" and row < 0:
                continue
            top = face.top_at(centre)
            start = -TILE_EAVE_OVERHANG
            while start < top - SHORTEST_TILE:
                placement = TilePlacement(kind, centre, (start, min(start + TILE_LENGTH, top)))
                middle = face.at(centre, (placement.low + placement.high) / 2 / face.slope_len)
                if keeps is None or keeps(middle, kind):
                    build_tile(mesh, face, sheet_lift, placement)
                start += TILE_EXPOSURE


def tile_profile(kind):
    """The tile's cross-section as (across, up, facing across, facing up) points from one rim to the other, and its
    lower edge's underside, as many points: the tile's thickness towards its inside face."""
    segments = state.fidelity.tile_arc_segments
    if kind == "cover":
        angles = [math.pi * k / segments for k in range(segments + 1)]
        radius, centre_up, outward = COVER_RADIUS, COVER_BASE, 1.0
    else:
        low, high = 1.5 * math.pi - CHANNEL_HALF_ARC, 1.5 * math.pi + CHANNEL_HALF_ARC
        angles = [low + (high - low) * k / segments for k in range(segments + 1)]
        radius, centre_up, outward = CHANNEL_RADIUS, CHANNEL_RIM + CHANNEL_RADIUS * math.cos(CHANNEL_HALF_ARC), -1.0
    top = [(radius * math.cos(a), centre_up + radius * math.sin(a), outward * math.cos(a), outward * math.sin(a))
           for a in angles]
    inner = radius - outward * TILE_THICKNESS
    under = [(inner * math.cos(a), centre_up + inner * math.sin(a)) for a in angles]
    return top, under


def build_tile(mesh, face, sheet_lift, tile):
    """One curved tile, a little out of line with its neighbours; now and then one has slipped down the slope."""
    rng = state.tile_rng
    shift = [rng.uniform(-limit, limit) for limit in TILE_SHIFT]
    twist = math.radians(rng.uniform(-TILE_TWIST_DEGREES, TILE_TWIST_DEGREES))
    slipped = rng.random() < SLIPPED_TILE_CHANCE
    drop = SLIPPED_TILE_DROP if slipped else 0.0
    middle = (tile.low + tile.high) / 2
    top, under = tile_profile(tile.kind)

    def point(across, up, along_slope, toe):
        u = tile.centre + shift[0] + across + twist * (along_slope - middle)
        p = (along_slope + shift[1] - drop) / face.slope_len
        return face.at(u, p, sheet_lift(u, p) + up + shift[2] + toe)

    low = [point(a, z, tile.low, TILE_TOE_LIFT) for a, z, _, _ in top]
    high = [point(a, z, tile.high, 0.0) for a, z, _, _ in top]
    lip = [point(a, z, tile.low, TILE_TOE_LIFT) for a, z in under]
    facings = [face.facing((fa + fb) / 2, (ua + ub) / 2) for (_, _, fa, ua), (_, _, fb, ub) in zip(top, top[1:])]
    material = "RoofTile" if tile.kind == "cover" else "RoofTileChannel"
    mesh.tile((low, high, lip), material, facings, -face.slope)


def build_ridge_tiles(mesh, a, b, keeps=None):
    """Round tiles laid end to end along a hip, ridge or verge from a to b, covering the cut ends of the rows;
    keeps(point): whether a tile is still there, by its middle."""
    pieces = max(1, int((b - a).length / RIDGE_TILE_LENGTH))
    for k in range(pieces):
        s0 = a + (b - a) * (k / pieces)
        s1 = a + (b - a) * ((k + 0.97) / pieces)
        if keeps is not None and not keeps((s0 + s1) / 2):
            continue
        mesh.cylinder(s0 + Vector((0, 0, 0.1)), s1 + Vector((0, 0, 0.1)), RIDGE_TILE_RADIUS, "RoofTileC", segments=8)


def build_verge(mesh, face, u, inward):
    """A gable face's edge at u along the eave: the tile rows' cut ends bedded in mortar, a row of round tiles on top.
    inward: +1 where the face runs on along +u from this edge, -1 where it runs back."""
    width = VERGE_BED_THICKNESS * inward
    low, high = ROOF_COVER - VERGE_BED_DEPTH, ROOF_COVER

    def edge(p, lift):
        return [face.at(u, p, lift), face.at(u + width, p, lift)]

    outline = [*edge(0.0, low), *reversed(edge(0.0, high))]
    ridge = [*edge(face.run, low), *reversed(edge(face.run, high))]
    mesh.hexahedron(outline, ridge, "Mortar")
    build_ridge_tiles(mesh, face.at(u + width / 2, 0.0, ROOF_COVER - 0.1), face.at(u + width / 2, face.run, ROOF_COVER - 0.1))


def gable_outline(side):
    """The gable on a side wall under a gable roof, as (s, h) points above the eaves from the wall's right end to its
    left one (up to the roof deck; the verge's mortar bed covers the top), or none where the wall has no gable."""
    layout = state.layout
    if layout.roof != "gable" or side.index not in GABLE_SIDES:
        return []
    rise = math.tan(layout.roof_pitch)
    corner_h = eave_height() + layout.overhang * rise
    apex_h = eave_height() + GableRoof.ridge_run() * rise
    return [(side.length, corner_h), (side.length / 2, apex_h), (0.0, corner_h)]


def build_gable_wall(mesh, side):
    """The brick gable above the eaves on a side wall."""
    outline = [(0.0, state.layout.eaves), (side.length, state.layout.eaves), *gable_outline(side)]
    mesh.poly([side.point(s, h, 0.0) for s, h in outline], "Brick", side.outward)


def build_gutter(mesh, a, b):
    drop = Vector((0, 0, -0.06))
    mesh.cylinder(a + drop, b + drop, 0.07, "Zinc", segments=8)


def roof_height_at(x, y):
    """Height of the roof deck above a plan point."""
    return eave_height() + roof_shape().run_at(x, y) * math.tan(state.layout.roof_pitch)


def build_chimney(mesh, position, size):
    """A brick stack at plan position (x, y) of plan size (x, y), from below the roof to above the ridge, with a stone
    cap and a terracotta pot."""
    layout = state.layout
    (x, y), (size_x, size_y) = position, size
    corners = [(x + sx * size_x / 2, y + sy * size_y / 2) for sx in (-1, 1) for sy in (-1, 1)]
    bottom = min(roof_height_at(cx, cy) for cx, cy in corners) - 0.3
    ridge = layout.eaves + roof_shape().ridge_run() * math.tan(layout.roof_pitch)
    top = ridge + 0.45
    mesh.box((x, y, (bottom + top) / 2), (size_x, size_y, top - bottom), "Brick")
    mesh.box((x, y, top + 0.06), (size_x + 0.14, size_y + 0.14, 0.12), "Stone")
    mesh.box((x, y, top + 0.16), (size_x - 0.1, size_y - 0.1, 0.08), "Stone")
    mesh.cylinder((x, y, top + 0.2), (x, y, top + 0.55), 0.13, "Terracotta", segments=12)
    mesh.cylinder((x, y, top + 0.5), (x, y, top + CHIMNEY_POT_TOP), 0.16, "Terracotta", segments=12)
    state.chimney_tops.append((x, y, top + CHIMNEY_POT_TOP))


def build_drainpipes(mesh):
    """A zinc downpipe from each of the roof's gutters to a shoe at the ground, held by iron brackets."""
    layout = state.layout
    gutter = layout.eaves - 0.04
    for (x, y), (nx, ny) in roof_shape().downpipes():
        out = Vector((-nx, -ny, 0)) * (layout.overhang - 0.1)
        mesh.cylinder((x, y, 0.05), (x, y, gutter - 0.35), 0.05, "Zinc", segments=8)
        mesh.cylinder((x, y, gutter - 0.35), Vector((x, y, gutter - 0.05)) + out * 0.5, 0.05, "Zinc", segments=8)
        mesh.cylinder((x, y, 0.05), (x, y, 0.2), 0.065, "Zinc", segments=8)
        for z in DRAINPIPE_BRACKETS:
            mesh.box((x + nx * 0.06, y + ny * 0.06, z), (0.12 if ny else 0.1, 0.1 if ny else 0.12, 0.04), "Iron")
