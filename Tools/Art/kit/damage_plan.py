"""Where the damage on one ruined building is. The causes are decided once, here, so that every builder tells the same
story: the corner that collapsed, the roof that fell with it, the floors that rotted under the open sky, and what grew
there. Draws from the ruin's own random stream; nothing here builds any geometry.

Plan coordinates are Blender's x and y (the front faces -y). Only a front-left collapse is planned so far.
"""
from dataclasses import dataclass

from kit.mesh import BACK, FRONT, LEFT, RIGHT
from kit.ruin import FRONT_LEFT

BRICK_COURSE = 0.075
# The break in the roof keeps this far clear of the chimney.
CHIMNEY_CLEARANCE = 0.2
STEPS_PER_WALL = 6
WALL_TOP_POINT_SPACING = 0.6
TOP_HOLE_RADIUS = (0.8, 1.2)
HOLE_RADIUS = (0.35, 0.7)
LOWER_HOLE_SHARE = 0.65  # the hole below the biggest one, as a share of its size
IVY_ROOT_FROM_CORNER = 0.4
# Ivy roots between each wall's corners: most on the damp left side.
IVY_ROOTS_BETWEEN = {FRONT: 1, RIGHT: 1, BACK: 2, LEFT: 3}
# How damp each wall stays (0 sunny and dry, 1 shaded and damp): the ivy's mass is fullest on the damp side.
IVY_DAMPNESS = {FRONT: 0.2, RIGHT: 0.35, BACK: 0.8, LEFT: 1.0}
# The ivy half swallows windows on walls at least this damp, no higher than the first floor; it climbs over the eaves
# up a pier between the openings at least this wide (metres), keeping this far from the corners.
SWALLOW_DAMPNESS = 0.3
SWALLOW_HIGHEST_STOREY = 1
CLIMB_PIER = 0.9
CLIMB_CORNER_CLEARANCE = 1.0
RUBBLE_RADIUS = (0.7, 1.3)
DAMP_CRACK_FROM_CORNER = 1.5  # the crack up the damp left wall starts at least this far from its corners
# The shell struck the front's left bay, between its ground-floor window and the door, at about chest height.
CRATER_RADIUS = (0.38, 0.46)
CRATER_HEIGHT = (1.45, 1.75)
# Stair-step cracks climb through the brick joints: one course at a time, then along by this many quarter bricks.
QUARTER_BRICK = 0.055
CRACK_ALONG_STEP = (1, 3)
CRACK_WIDTH = (0.04, 0.06)  # at the widest end, where the cause is; they narrow as they run
# Old scars of the war: shrapnel around the crater, and bursts of gunfire on the walls the street sees.
CRATER_SCARS = (1.8, 34)  # radius (metres), pits
GUNFIRE_SCARS = ((0.6, 1.1), (12, 22))  # radius range, pits range
GUNFIRE_SIDES = (RIGHT, FRONT)


@dataclass(frozen=True)
class Hole:
    storey: int
    x: float
    y: float
    radius: float


@dataclass(frozen=True)
class Crater:
    side: int
    s: float
    h: float
    radius: float


@dataclass(frozen=True)
class Crack:
    """A stair-step crack on one wall: the corners of its path from its widest end, and its width there (metres)."""

    side: int
    path: tuple
    width: float


@dataclass(frozen=True)
class Scars:
    """A spray of shallow pits on one wall: its middle (s, h), how far it reaches and how many pits."""

    side: int
    s: float
    h: float
    radius: float
    pits: int


@dataclass(frozen=True)
class IvyFieldPlan:
    """What shapes the ivy's mass (kit.ivy_mass): how damp each wall is (side index -> 0-1), the openings it half
    swallowed ((side index, s, bottom), as failed_lintels), where it climbed over the eaves ((side index, s)) and the
    chimney it may climb ((x, y), (size x, size y))."""

    dampness: dict
    swallowed: tuple
    eave_climbs: tuple
    chimney: tuple


@dataclass(frozen=True)
class DamagePlan:
    fallen_roof: tuple  # plan polygon (x, y) of the roof that fell, eaves included
    corner_breaks: dict  # side index -> ((metres from the corner, wall top height), ...), rising away from it
    wall_tops: dict  # side index -> ((s, metres lost), ...) under the fallen roof, beyond the corner's break
    floor_holes: tuple
    failed_lintels: tuple  # (side index, s, bottom) of windows whose lintel gave way
    crater: Crater  # where the shell struck
    cracks: tuple
    scars: tuple
    ivy_roots: tuple  # (side index, s)
    rubble: tuple  # (x, y, radius)
    ivy_field: IvyFieldPlan = None


def plan_damage(layout, facades, floors, chimney, ruin, rng):
    """facades: (side, openings) pairs; floors: each storey's floor height from the ground up; chimney: its
    ((x, y), (size x, size y)); rng: state.ruin_rng."""
    if ruin.roof.fallen != FRONT_LEFT or ruin.shell.collapsed_corner != FRONT_LEFT:
        raise ValueError("Only a front-left collapse is planned so far")
    fallen = fallen_roof_outline(layout, chimney, ruin.roof)
    breaks = corner_breaks(layout, floors, ruin.shell, rng)
    wall_tops = broken_wall_tops(layout, fallen, breaks, ruin.shell, rng)
    holes = floor_holes(layout, floors, fallen, ruin.floors, rng)
    lintels = failed_lintels(facades, floors, breaks, ruin.openings, rng)
    rubble = rubble_mounds(layout, breaks, rng)
    crater = crater_position(facades, rng)
    return DamagePlan(
        fallen_roof=fallen,
        corner_breaks=breaks,
        wall_tops=wall_tops,
        floor_holes=holes,
        failed_lintels=lintels,
        ivy_roots=ivy_roots(layout),
        rubble=rubble,
        crater=crater,
        cracks=wide_cracks(layout, facades, crater, ruin.walls, rng),
        scars=war_scars(layout, crater, ruin.walls, rng),
        # Drawn last, so the ivy's choices shift none of the damage before them.
        ivy_field=ivy_field(facades, (floors, breaks, fallen, chimney), ruin.nature, rng))


def roof_break(plan):
    """The line the surviving roof broke along, from the front eave over the top to the back-left corner: the fallen
    outline without its two eaves."""
    return plan.fallen_roof[1:]


def fallen_roof_outline(layout, chimney, roof):
    """The front and left slopes: from the front eave left of the chimney, in to near the apex, out to the back-left
    corner. The middle point moves until the fallen area is what the surviving share leaves."""
    (cx, cy), (size_x, size_y) = chimney
    half_w = layout.width / 2 + layout.overhang
    half_d = layout.depth / 2 + layout.overhang
    front_x = cx - size_x / 2 - CHIMNEY_CLEARANCE
    fallen_share = 1.0 - roof.surviving_share
    toward_back_right = (8 * half_w * fallen_share - 3 * half_w - front_x) / (3 * half_w + front_x)
    toward_back_right = min(max(toward_back_right, 0.0), 0.6)
    outline = ((-half_w, -half_d), (front_x, -half_d), (half_w * toward_back_right, half_d * toward_back_right),
               (-half_w, half_d))
    corners = [(cx + sx * size_x / 2, cy + sy * size_y / 2) for sx in (-1, 1) for sy in (-1, 1)]
    if any(is_inside(corner, outline) for corner in corners):
        raise ValueError("The chimney must stand on the surviving roof")
    return outline


def is_inside(point, polygon):
    x, y = point
    inside = False
    for (x0, y0), (x1, y1) in zip(polygon, polygon[1:] + polygon[:1]):
        if (y0 > y) != (y1 > y) and x < x0 + (y - y0) * (x1 - x0) / (y1 - y0):
            inside = not inside
    return inside


def corner_breaks(layout, floors, shell, rng):
    """The two walls meeting at the corner step up from its low point, in whole brick courses."""
    bottom = floors[shell.collapse_down_to_storey]
    breaks = {}
    for side_index, length in ((FRONT, layout.width), (LEFT, layout.depth)):
        reach = length * rng.uniform(*shell.corner_reach_share)
        rise = layout.eaves - bottom
        steps = []
        for k in range(STEPS_PER_WALL + 1):
            along = k / STEPS_PER_WALL
            jitter = rng.uniform(-0.3, 0.3) / STEPS_PER_WALL if 0 < k < STEPS_PER_WALL else 0.0
            height = bottom + rise * (along + jitter)
            steps.append((reach * along, round(height / BRICK_COURSE) * BRICK_COURSE))
        breaks[side_index] = tuple(steps)
    return breaks


def broken_wall_tops(layout, fallen, breaks, shell, rng):
    """How much each wall lost off its top where no roof sheltered it."""
    front_end = fallen[1][0] + layout.width / 2
    stretches = {FRONT: (breaks[FRONT][-1][0], front_end), LEFT: (0.0, layout.depth - breaks[LEFT][-1][0])}
    tops = {}
    for side_index, (s0, s1) in stretches.items():
        count = int(max(s1 - s0, 0.0) / WALL_TOP_POINT_SPACING)
        tops[side_index] = tuple((s0 + (s1 - s0) * k / count, rng.uniform(*shell.wall_top_loss_metres))
                                 for k in range(count + 1)) if count else ()
    return tops


def floor_holes(layout, floors, fallen, decay, rng):
    """The biggest hole is in the top floor under the fallen roof, a smaller one right below it, so the eye sees down
    through the storeys; any others are in the upper floors, also under the open sky."""
    top = len(floors) - 1
    count = rng.randint(*decay.rot_holes)
    x, y = point_under(layout, fallen, TOP_HOLE_RADIUS[1], rng)
    radius = rng.uniform(*TOP_HOLE_RADIUS)
    holes = [Hole(top, x, y, radius)]
    if count > 1 and top > 1:
        holes.append(Hole(top - 1, x, y, radius * LOWER_HOLE_SHARE))
    while len(holes) < count:
        px, py = point_under(layout, fallen, HOLE_RADIUS[1], rng)
        holes.append(Hole(rng.randint(1, top), px, py, rng.uniform(*HOLE_RADIUS)))
    return tuple(holes)


def point_under(layout, fallen, margin, rng, attempts=100):
    """A random point inside the walls, `margin` from them, under the fallen roof."""
    half_w = layout.width / 2 - margin
    half_d = layout.depth / 2 - margin
    for _ in range(attempts):
        point = rng.uniform(-half_w, half_w), rng.uniform(-half_d, half_d)
        if is_inside(point, fallen):
            return point
    raise ValueError("No room for a floor hole under the fallen roof")


def failed_lintels(facades, floors, breaks, openings, rng):
    """Upper windows still standing: those the corner's collapse took with it cannot fail again."""
    candidates = []
    for side, holes in facades:
        for opening in holes:
            if opening.kind != "window" or opening.bottom < floors[1]:
                continue
            if side.index in breaks:
                from_corner = opening.s if side.index == FRONT else side.length - opening.s
                if from_corner <= breaks[side.index][-1][0]:
                    continue
            candidates.append((side.index, opening.s, opening.bottom))
    return tuple(rng.sample(candidates, min(openings.lintel_collapses, len(candidates))))


def ivy_roots(layout):
    """Ivy takes hold at every corner, on both walls, and along the walls, most along the damp left side:
    (side index, metres along it) at the wall's foot."""
    roots = []
    for side, length in ((FRONT, layout.width), (RIGHT, layout.depth), (BACK, layout.width), (LEFT, layout.depth)):
        roots += [(side, IVY_ROOT_FROM_CORNER), (side, length - IVY_ROOT_FROM_CORNER)]
        between = IVY_ROOTS_BETWEEN[side]
        roots += [(side, length * (k + 1) / (between + 1)) for k in range(between)]
    return tuple(roots)


def ivy_field(facades, building, nature, rng):
    """The openings the ivy half swallowed and where it climbed over the eaves. building: the floor heights, the
    corner's breaks, the fallen roof's outline and the chimney."""
    if nature is None:
        return IvyFieldPlan(dict(IVY_DAMPNESS), (), (), building[3])
    floors, breaks, fallen, chimney = building
    candidates = []
    for side, holes in facades:
        if IVY_DAMPNESS[side.index] < SWALLOW_DAMPNESS:
            continue
        for opening in holes:
            if opening.kind != "window" or opening.bottom >= floors[SWALLOW_HIGHEST_STOREY + 1]:
                continue
            if side.index in breaks and from_corner(side, opening.s) <= breaks[side.index][-1][0]:
                continue
            candidates.append((side.index, opening.s, opening.bottom))
    swallowed = rng.sample(candidates, min(rng.randint(*nature.swallowed_openings), len(candidates)))
    climbs = eave_climbs(facades, fallen, chimney, rng.randint(*nature.eave_climbs), rng)
    return IvyFieldPlan(dict(IVY_DAMPNESS), tuple(swallowed), climbs, chimney)


def from_corner(side, s):
    """How far s lies from the collapsed corner along a wall that meets it."""
    return s if side.index == FRONT else side.length - s


def eave_climbs(facades, fallen, chimney, count, rng):
    """Piers whose wall still stands to the eaves under the surviving roof: first the front pier nearest the chimney,
    so the ivy can reach it, then piers drawn on the right and back walls."""
    if count <= 0:
        return ()
    piers = {side.index: (side, wide_piers(side, holes)) for side, holes in facades}
    climbs = []
    front_side, front_piers = piers[FRONT]
    chimney_s = chimney[0][0] - front_side.origin.x
    standing = [s for s in front_piers if front_side.point(s, 0.0, 0.0).x > fallen[1][0]]
    if standing:
        climbs.append((FRONT, min(standing, key=lambda s: abs(s - chimney_s))))
    others = [(index, s) for index in (RIGHT, BACK) for s in piers[index][1]]
    climbs += rng.sample(others, min(max(0, count - len(climbs)), len(others)))
    return tuple(climbs[:count])


def wide_piers(side, holes):
    """The middles of the stretches of wall between openings at least CLIMB_PIER wide, clear of the corners."""
    spans = []
    for left, right in sorted((o.left, o.right) for o in holes):
        if spans and left <= spans[-1][1]:
            spans[-1] = (spans[-1][0], max(spans[-1][1], right))
        else:
            spans.append((left, right))
    edges = [CLIMB_CORNER_CLEARANCE - CLIMB_PIER / 2]
    for left, right in spans:
        edges += [left, right]
    edges.append(side.length - CLIMB_CORNER_CLEARANCE + CLIMB_PIER / 2)
    gaps = zip(edges[0::2], edges[1::2])
    return [(a + b) / 2 for a, b in gaps if b - a >= CLIMB_PIER]


def rubble_mounds(layout, breaks, rng):
    """Mounds at the foot of the collapsed corner and part way along both broken walls."""
    x, y = -layout.width / 2, -layout.depth / 2
    along_front = x + breaks[FRONT][-1][0] / 2
    along_left = y + breaks[LEFT][-1][0] / 2
    spots = ((x, y), (along_front, y), (x, along_left))
    return tuple((px, py, rng.uniform(*RUBBLE_RADIUS)) for px, py in spots)


def crater_position(facades, rng):
    """Between the front's ground-floor window and its door: the shell hit beside the corner it weakened."""
    side, holes = next((side, holes) for side, holes in facades if side.index == FRONT)
    ground = sorted((o for o in holes if o.bottom < 1.0), key=lambda o: o.s)
    window, door = ground[0], ground[1]
    radius = rng.uniform(*CRATER_RADIUS)
    s = (window.right + door.left) / 2 + rng.uniform(-0.1, 0.1)
    return Crater(FRONT, s, rng.uniform(*CRATER_HEIGHT), radius)


def wide_cracks(layout, facades, crater, walls, rng):
    """Each crack has its cause: the shell (from the crater up towards the corner it brought down), the damp (up the
    left wall from its foot, where the wet ground settled), and the stress around openings (from the corners of windows on the right wall
    and above the front's balcony)."""
    openings = dict(facades)
    by_index = {side.index: side for side in openings}
    front, right, left = (by_index[k] for k in (FRONT, RIGHT, LEFT))
    damp_s = rng.uniform(DAMP_CRACK_FROM_CORNER, layout.depth - DAMP_CRACK_FROM_CORNER)
    starts = [
        (FRONT, (crater.s - crater.radius * 0.6, crater.h + crater.radius * 0.8), (-1, 1), 2.6),
        (LEFT, (damp_s, layout.plinth), (rng.choice((-1, 1)), 1), 3.2),
        (RIGHT, window_corner(openings[right], 0, 1, rng), (1, 1), 2.4),
        (FRONT, window_corner(openings[front], 1, 1, rng), (1, 1), 1.6),
    ]
    return tuple(trace_crack(index, start, direction, length, rng) for index, start, direction, length in
                 starts[:walls.wide_cracks])


def window_corner(holes, bay, storey, rng):
    """The top corner, on a random side, of the window in this bay (0 left, 1 right) and storey (0 ground)."""
    columns = sorted({round(o.s, 3) for o in holes})
    column = [o for o in holes if round(o.s, 3) == columns[bay] and o.kind == "window"]
    opening = sorted(column, key=lambda o: o.bottom)[storey]
    sign = rng.choice((-1, 1))
    return opening.s + sign * (opening.width / 2 + 0.3), opening.top + 0.3


def trace_crack(side_index, start, direction, length, rng):
    """Up (or down) one or two courses, along one to three quarter bricks, over and over: through the bed and head
    joints, as cracks run in brickwork."""
    along, up = direction
    s, h = start
    path = [(s, h)]
    climbed = 0.0
    while climbed < length:
        rise = BRICK_COURSE * rng.choice((1, 1, 2))
        h += up * rise
        path.append((s, h))
        s += along * QUARTER_BRICK * rng.randint(*CRACK_ALONG_STEP)
        path.append((s, h))
        climbed += rise
    return Crack(side_index, tuple(path), rng.uniform(*CRACK_WIDTH))


def war_scars(layout, crater, walls, rng):
    """Shrapnel scars around the crater, then bursts of gunfire on the right wall and the front, the walls the street
    sees, at about the height a rifle fires."""
    if walls.scar_sprays == 0:
        return ()
    radius, pits = CRATER_SCARS
    scars = [Scars(crater.side, crater.s, crater.h, radius, pits)]
    for k in range(walls.scar_sprays - 1):
        side = GUNFIRE_SIDES[k % len(GUNFIRE_SIDES)]
        length = layout.width if side in (FRONT, BACK) else layout.depth
        (low, high), (fewest, most) = GUNFIRE_SCARS
        scars.append(Scars(side, rng.uniform(1.0, length - 1.0), rng.uniform(1.4, 4.5), rng.uniform(low, high),
                           rng.randint(fewest, most)))
    return tuple(scars)
