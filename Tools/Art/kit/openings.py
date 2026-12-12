"""Windows and doors: frames in layers, old glass, curtains, a dark room behind, louvred shutters, balconies, and how
each window has fared (bricked up, broken and cracked, shutterless)."""
import math

from mathutils import Vector

from kit import state
from kit.masonry import ARCH_THICK, REVEAL, SURROUND_PROUD, build_doorstep, build_reveal, build_surround, jamb_width
from kit.mesh import FRONT, RIGHT
from kit.plaster import build_band_surround
from kit.plants import BOX_DEPTH, BOX_HEIGHT, FlowerBox, place_flower_box
from kit.shopfront import build_shopfront
from kit.state import Ledge

# Shutters hang at the edges of the opening, so the two leaves can close over it; opened, they fold back over the stone
# surround, rest just in front of it, and stand off at their own angle (degrees), as open shutters rarely lie flush.
SHUTTER_OPEN_DEGREES = (5.0, 25.0)
SHUTTER_CLEARANCE = 0.01  # between the opened leaf and the surround stones
SHUTTER_OVERLAP = 0.02  # each leaf is this much wider than half the opening, so closed leaves meet
SHUTTER_BOARD_BACK = 0.0275  # the leaf's back face, measured from its frame in build_shutters
# Window frame layers (metres): outer frame, casement sash, glazing bar widths; panes per casement; how far each
# pane of old glass may tip (degrees).
FRAME_CASING = 0.07
FRAME_SASH = 0.06
FRAME_GLAZING_BAR = 0.032
FRAME_MEETING_GAP = 0.004
FRAME_PANE_HEIGHT = 0.62  # old casements: few, large panes, as many rows as fit about this tall
GLASS_WOBBLE_DEGREES = 1.5
# Each window is lived in differently: its shutters (weights of open, ajar, one leaf closed, both closed) and how far
# its curtains are drawn (share of the window width per side). Picked from look_rng, so the house stays the same.
SHUTTER_STATES = {"open": 0.55, "ajar": 0.15, "one_closed": 0.15, "closed": 0.15}
SHUTTER_AJAR_DEGREES = (60.0, 110.0)
SHUTTER_CLOSED_DEGREES = (176.0, 179.5)
CURTAIN_DRAPE = (0.12, 0.5)
# Pleated curtains (slot: weight; None = no curtain): a fold every CURTAIN_FOLD metres, CURTAIN_FOLD_DEPTH deep.
CURTAINS = {None: 0.2, "Curtain": 0.55, "CurtainRed": 0.25}
CURTAIN_FOLD = 0.06
CURTAIN_FOLD_DEPTH = 0.025
# Behind the glass a dark room, just in front of the house's solid core, so the glass shows curtains and depth.
INTERIOR_DEPTH = 0.215
# Shutter paint per window (slot: weight): fresh green, faded, sun-bleached grey, or bare wood with the paint gone.
SHUTTER_PAINTS = {"Shutter": 0.5, "ShutterFaded": 0.2, "ShutterBleached": 0.2, "ShutterBare": 0.1}
# Window frame paint per window (slot: weight): chipped off-white, green like the shutters, or bare brown wood.
FRAME_PAINTS = {"Frame": 0.45, "FrameGreen": 0.3, "FrameBrown": 0.25}
INFILL_RECESS = 0.03  # a bricked-up window's infill sits this far behind the wall face
BROKEN_PANE_KEEP = 0.45  # share of a broken window's panes still in place
# Cracks step up (or down) through the brick joints from a damaged window: one course high and one or two half
# bricks across per step, tapering from the widest to the narrowest width (metres).
CRACK_STEPS = (9, 15)
CRACK_COURSE = 0.075
CRACK_HALF_BRICK = 0.11
CRACK_WIDTH = (0.015, 0.045)
CRACK_FALLEN_BRICK = 0.3  # chance per step that a brick beside the crack has fallen out
CRACK_BRICK = (0.2, 0.06)  # a fallen brick's gap (along, up)
CRACK_CLEARANCE = 0.75  # cracks stay this far from the corners (the quoins) and off the plinth and cornice
CRACK_PROUD = 0.003
CRACK_START_OUT = 0.4  # beyond the opening's edge, clear of its stone surround
CRACK_DOWN_CHANCE = 0.5  # chance a damaged window also has a crack running down from its sill
# Balcony: a stone slab on stepped corbels with an iron railing (metres), wide enough that the opened shutters fold
# back inside the railing with this much room to spare.
BALCONY_SHUTTER_ROOM = 0.12
BALCONY_PLANTER_GAP = 0.03  # between the railing and the planter hooked over it
BALCONY_PLANTER_RISE = 0.03  # the planter's top above the rail
BALCONY_PLANTER_INSET = 0.25  # each end of the planter short of the balcony's ends
BALCONY_DEPTH = 0.6
BALCONY_SLAB = 0.12
BALCONY_RAIL_HEIGHT = 0.95
BALCONY_BAR_SPACING = 0.12
BALCONY_RAIL_INSET = 0.04  # the railing stands this much in from the slab's front and ends
BALCONY_TOP_RAIL = (0.045, 0.05)  # (up, out)
BALCONY_BOTTOM_RAIL = (0.025, 0.08)  # (thickness, height above the slab)
BALCONY_BAR = 0.018
# A Juliet railing: this much wider than the window, this tall, standing this far off the wall.
JULIET_REACH = 0.1
JULIET_HEIGHT = 0.95
JULIET_DEPTH = 0.08
# A window box: this much shorter than the window at each end, its back this far off the wall.
WINDOW_BOX_SHORTER = 0.03
WINDOW_BOX_WALL_GAP = 0.04


class Opening:
    """A window or door with a segmental (or round) arch head."""

    def __init__(self, s, spec, width, kind, balcony=False):
        self.s = s
        self.bottom, self.height, self.rise = spec
        self.width = width
        self.kind = kind
        self.balcony = balcony
        # How the window has fared and is kept; assign_window_looks sets these for the house as a whole.
        self.fate = "whole"
        self.has_shutters = True
        self.paint = "Shutter"
        self.curtain = "Curtain"
        self.frame = "Frame"
        # How it is dressed, set by the building's layout: "stone" surround (kit.masonry) or stucco "band"
        # (kit.plaster), a Juliet railing across a French window, a flower box on the sill.
        self.surround = "stone"
        self.has_railing = False
        self.has_flower_box = False
        self.shop_name = None  # a shopfront's sign (kind "shop")
        self.has_awning = True  # a shopfront's awning
        self.reveal_depth = REVEAL  # how far the opening goes back into the wall (an arcade's piers are thicker)
        half = width / 2
        self.radius = (half * half + self.rise * self.rise) / (2 * self.rise)
        self.centre_h = self.spring + self.rise - self.radius

    left = property(lambda self: self.s - self.width / 2)
    right = property(lambda self: self.s + self.width / 2)
    spring = property(lambda self: self.bottom + self.height)
    top = property(lambda self: self.spring + self.rise)

    def arc(self, radius, count):
        """Points from the left spring to the right spring on a circle around the arch centre."""
        half_angle = math.asin(min(1.0, (self.width / 2) / self.radius))
        if self.rise >= self.width / 2 - 1e-6:
            half_angle = math.pi / 2
        start, end = math.pi / 2 + half_angle, math.pi / 2 - half_angle
        result = []
        for k in range(count + 1):
            a = start + (end - start) * k / count
            result.append((self.s + math.cos(a) * radius, self.centre_h + math.sin(a) * radius, a))
        return result

    def jamb_courses(self):
        """(bottom, top, width) of the alternating stone blocks up each jamb."""
        count = max(2, round(self.height / 0.32))
        step = self.height / count
        return [(self.bottom + k * step, self.bottom + (k + 1) * step, jamb_width(k)) for k in range(count)]


class WindowFates:
    """How many windows of a building (never a balcony's) are bricked up, broken, or have lost their shutters."""

    def __init__(self, bricked_up, broken, shutterless):
        self.bricked_up = bricked_up
        self.broken = broken
        self.shutterless = shutterless


def in_opening_column(holes, s, h0, h1):
    """True where (s, h0-h1) on the wall is in line with an opening or its surround."""
    return any(o.left - 0.4 < s < o.right + 0.4 and h0 < o.top + ARCH_THICK and h1 > o.bottom - 0.2 for o in holes)


def build_opening(mesh, masonry, side, opening):
    if opening.kind == "shop":
        build_shopfront(mesh, side, opening)
        return
    build_reveal(mesh, side, opening)
    if opening.kind == "arcade":
        build_surround(masonry, side, opening)  # rusticated piers and voussoirs; the gallery is the building's own
        return
    if opening.surround in ("band", "architrave"):
        build_band_surround(mesh, side, opening)
    else:
        build_surround(masonry, side, opening)
    if opening.kind == "door":
        build_door(mesh, side, opening)
        build_doorstep(masonry, side, opening)
        return
    if opening.fate == "bricked":
        build_infill(mesh, side, opening)
        return
    build_glazing(mesh, side, opening)
    if opening.has_shutters:
        build_shutters(mesh, side, opening)
    if opening.has_railing:
        build_juliet_railing(mesh, side, opening)
    if opening.has_flower_box:
        build_window_box(mesh, side, opening)
    if opening.balcony:
        build_balcony(mesh, masonry, side, opening)
    if opening.fate == "broken":
        build_cracks(mesh, side, opening)


def build_glazing(mesh, side, opening):
    back = -REVEAL + 0.07
    mesh.poly([side.point(s, h, -INTERIOR_DEPTH) for s, h in opening_outline(opening)], "Interior", side.outward)
    if opening.curtain is not None:
        build_curtains(mesh, side, opening, back - 0.05)
    build_frame(mesh, side, opening, back)


def opening_outline(opening):
    """The hole's outline (s, h), counter-clockwise: its sill, then back over the arched head."""
    arc = opening.arc(opening.radius, 10)
    return [(opening.left, opening.bottom), (opening.right, opening.bottom)] + [(s, h) for s, h, _ in reversed(arc)]


def build_curtains(mesh, side, opening, d):
    """Two pleated curtains drawn in from the sides, each as far as this household leaves them."""
    drape = opening.width * state.look_rng.uniform(*CURTAIN_DRAPE)
    h0, h1 = opening.bottom + 0.1, opening.spring
    for s0, s1 in ((opening.left, opening.left + drape), (opening.right - drape, opening.right)):
        folds = max(2, int((s1 - s0) / CURTAIN_FOLD))
        xs = [s0 + (s1 - s0) * k / folds for k in range(folds + 1)]
        for k, (a, b) in enumerate(zip(xs, xs[1:])):
            da, db = (d, d + CURTAIN_FOLD_DEPTH) if k % 2 == 0 else (d + CURTAIN_FOLD_DEPTH, d)
            mesh.poly([side.point(a, h0, da), side.point(b, h0, db), side.point(b, h1, db), side.point(a, h1, da)],
                      opening.curtain, side.outward)


def build_infill(mesh, side, opening):
    """A window bricked up long ago: newer brick fills the hole a little behind the wall face; the stone stays."""
    mesh.poly([side.point(s, h, -INFILL_RECESS) for s, h in opening_outline(opening)], "BrickInfill", side.outward)


def build_cracks(mesh, side, opening):
    """Damage: a crack stepping up through the brick joints from one top corner and, sometimes, one down from the sill
    on the same side, both running away from the window."""
    layout = state.layout
    sign = state.look_rng.choice((-1, 1))
    corner = opening.s + sign * (opening.width / 2 + CRACK_START_OUT)
    field = ((CRACK_CLEARANCE, side.length - CRACK_CLEARANCE),
             (layout.plinth + 0.15, layout.eaves - layout.cornice - 0.15))
    build_crack(mesh, side, (corner, opening.top + 0.1), ((sign, 1), field))
    if state.look_rng.random() < CRACK_DOWN_CHANCE:
        build_crack(mesh, side, (corner, opening.bottom - 0.2), ((sign, -1), field))


def build_crack(mesh, side, start, course):
    """A stair-step crack from start, narrowing as it runs; course = ((along, up) as signs, the brick field
    ((s_min, s_max), (h_min, h_max)) it must stay inside). Where a brick beside it has fallen out, a dark gap shows."""
    (s, h), ((along, up), ((s_min, s_max), (h_min, h_max))) = start, course

    def inside(cs, ch):
        return s_min <= cs <= s_max and h_min <= ch <= h_max

    if not inside(s, h):
        return
    points = [(s, h)]
    for _ in range(state.look_rng.randint(*CRACK_STEPS)):
        step_h = h + up * CRACK_COURSE
        step_s = s + along * CRACK_HALF_BRICK * state.look_rng.choice((1, 1, 2))
        if not (inside(s, step_h) and inside(step_s, step_h)):
            break
        h = step_h
        points.append((s, h))
        s = step_s
        points.append((s, h))
        if state.look_rng.random() < CRACK_FALLEN_BRICK:
            width, height = CRACK_BRICK
            side.quad(mesh, s - along * width, s, h, h + up * height, CRACK_PROUD, "Crack")
    if len(points) < 2:
        return
    widest, narrowest = CRACK_WIDTH[1], CRACK_WIDTH[0]
    for k, ((s0, h0), (s1, h1)) in enumerate(zip(points, points[1:])):
        half = (widest + (narrowest - widest) * k / (len(points) - 1)) / 2
        length = math.hypot(s1 - s0, h1 - h0)
        # Offsets across the segment, extended by half a width along it so the steps join without gaps.
        ns, nh = -(h1 - h0) / length * half, (s1 - s0) / length * half
        es, eh = (s1 - s0) / length * half, (h1 - h0) / length * half
        corners = [(s0 - es - ns, h0 - eh - nh), (s1 + es - ns, h1 + eh - nh), (s1 + es + ns, h1 + eh + nh), (s0 - es + ns, h0 - eh + nh)]
        mesh.poly([side.point(cs, ch, CRACK_PROUD) for cs, ch in corners], "Crack", side.outward)


def build_frame(mesh, side, opening, back):
    """A window in layers, each at its own depth: a deep outer frame, two casement sashes standing proud of it, thin
    glazing bars across the glass, and every pane of old glass tipped a little so each catches the light differently."""
    casing, sash, glazing_bar = FRAME_CASING, FRAME_SASH, FRAME_GLAZING_BAR
    transom = opening.spring - 0.05
    inner_left, inner_right = opening.left + casing, opening.right - casing
    casing_d = back + 0.025
    # Outer frame: jambs full height, rails spanning between them, the arched head above the transom.
    # The jambs run up into the arched head (and sit a few mm behind its face) so no gap opens where the two meet.
    jamb_top = opening.spring + casing
    for s in (opening.left + casing / 2, opening.right - casing / 2):
        side.box(mesh, s, (opening.bottom + jamb_top) / 2, casing_d - 0.004, (casing, jamb_top - opening.bottom, 0.062), opening.frame)
    for h in (opening.bottom + casing / 2, transom):
        side.box(mesh, opening.s, h, casing_d, (inner_right - inner_left, casing, 0.07), opening.frame)
    arc = opening.arc(opening.radius - casing / 2, 8)
    for (s0, h0, _), (s1, h1, _) in zip(arc, arc[1:]):
        side.block(mesh, [(s0, h0 - casing / 2), (s1, h1 - casing / 2), (s1, h1 + casing / 2), (s0, h0 + casing / 2)],
                   back - 0.01, back + 0.06, opening.frame)
    # Two casements meeting in the middle, their frames a step in front of the outer frame.
    sash_bottom, sash_top = opening.bottom + casing, transom - casing / 2
    sash_d = back + 0.045
    for s0, s1 in ((inner_left, opening.s - FRAME_MEETING_GAP / 2), (opening.s + FRAME_MEETING_GAP / 2, inner_right)):
        middle = (sash_bottom + sash_top) / 2
        for s in (s0 + sash / 2, s1 - sash / 2):
            side.box(mesh, s, middle, sash_d, (sash, sash_top - sash_bottom, 0.045), opening.frame)
        for h in (sash_bottom + sash / 2, sash_top - sash / 2):
            side.box(mesh, (s0 + s1) / 2, h, sash_d, (s1 - s0 - 2 * sash, sash, 0.045), opening.frame)
        rows = max(2, round((sash_top - sash_bottom) / FRAME_PANE_HEIGHT))
        keep = BROKEN_PANE_KEEP if opening.fate == "broken" else 1.0
        build_panes(mesh, side, (s0 + sash, s1 - sash), (sash_bottom + sash, sash_top - sash), (back + 0.012, rows, keep))
        for k in range(1, rows):
            h = sash_bottom + sash + (sash_top - sash_bottom - 2 * sash) * k / rows
            side.box(mesh, (s0 + s1) / 2, h, back + 0.017, (s1 - s0 - 2 * sash, glazing_bar, 0.035), opening.frame)
    fan = [(inner_left, transom + casing / 2), (inner_right, transom + casing / 2)]
    fan += [(s, h) for s, h, _ in reversed(opening.arc(opening.radius - casing, 8)) if h > transom + casing / 2]
    # A flat-headed window has no room above its transom for a fanlight; a broken one may have lost it.
    if len(fan) >= 3 and (opening.fate != "broken" or state.look_rng.random() < BROKEN_PANE_KEEP):
        mesh.poly([side.point(s, h, back + 0.012) for s, h in fan], "Glass", side.outward)


def build_panes(mesh, side, s_range, h_range, layout):
    """One sheet of glass per pane, each tipped by a fraction of a degree: old glass is never quite flat.
    layout = (depth, rows, share of panes still in place)."""
    d, rows, keep = layout
    (s0, s1), (h0, h1) = s_range, h_range
    step = (h1 - h0) / rows
    tilt = math.tan(math.radians(GLASS_WOBBLE_DEGREES))
    for k in range(rows):
        b, t = h0 + k * step, h0 + (k + 1) * step
        tilt_s, tilt_h = state.wear_rng.uniform(-tilt, tilt), state.wear_rng.uniform(-tilt, tilt)
        if state.look_rng.random() >= keep:
            continue
        sc, hc = (s0 + s1) / 2, (b + t) / 2
        corners = [(s0, b), (s1, b), (s1, t), (s0, t)]
        mesh.poly([side.point(s, h, d + tilt_s * (s - sc) + tilt_h * (h - hc)) for s, h in corners], "Glass", side.outward)


def build_shutters(mesh, side, opening):
    width = opening.width / 2 + SHUTTER_OVERLAP
    height = opening.top - opening.bottom
    mid = opening.bottom + height / 2
    rail = 0.06
    paint = opening.paint
    hinge_d = SURROUND_PROUD + SHUTTER_CLEARANCE - SHUTTER_BOARD_BACK
    for sign, degrees in zip((-1, 1), shutter_angles(opening)):
        if degrees is None:
            continue
        hinge = opening.s + sign * opening.width / 2
        leaf = side.swung(hinge, hinge_d, sign, math.radians(degrees))
        centre = width / 2
        jitter = state.rng.uniform(-0.008, 0.008)
        leaf.box(mesh, centre, mid, 0.04 + jitter, (width, height, 0.025), paint)
        for h in (mid - height / 2 + rail / 2, mid, mid + height / 2 - rail / 2):
            leaf.box(mesh, centre, h, 0.065 + jitter, (width, rail, 0.025), paint)
        for s in (rail / 2, width - rail / 2):
            leaf.box(mesh, s, mid, 0.065 + jitter, (rail, height, 0.025), paint)
        if state.fidelity.has_louvres:
            build_louvres(mesh, leaf, centre, mid, (width - 2 * rail, height - 3 * rail), paint)
        for h in (mid - height * 0.32, mid + height * 0.32):
            leaf.box(mesh, 0.0, h, 0.06, (0.04, 0.025, 0.03), "Iron")


def shutter_angles(opening):
    """How far each leaf (left, right) stands open, in degrees from lying back against the wall (0) to shut (180)."""
    if opening.balcony:
        # The balcony is in use: its shutters stand open, folded back inside the railing.
        return [state.look_rng.uniform(*SHUTTER_OPEN_DEGREES) for _ in range(2)]
    shutter_state = weighted_choice(SHUTTER_STATES)
    opened = [state.look_rng.uniform(*SHUTTER_OPEN_DEGREES) for _ in range(2)]
    if shutter_state == "ajar":
        opened[state.look_rng.randrange(2)] = state.look_rng.uniform(*SHUTTER_AJAR_DEGREES)
    if shutter_state == "one_closed":
        opened[state.look_rng.randrange(2)] = state.look_rng.uniform(*SHUTTER_CLOSED_DEGREES)
    if shutter_state == "closed":
        opened = [state.look_rng.uniform(*SHUTTER_CLOSED_DEGREES) for _ in range(2)]
    if opening.fate == "broken":
        opened[state.look_rng.randrange(2)] = None  # torn off
    return opened


def assign_window_looks(facades, fates):
    """Decides for the whole house which windows are bricked up, broken or without shutters (fates: WindowFates), and
    every window's shutter paint and curtains. facades: (side, openings) pairs. The balcony window stays whole; broken
    windows are on different walls, the first on one the camera sees (front or right)."""
    windows = [(side, o) for side, holes in facades for o in holes if o.kind == "window"]
    if not windows:
        return
    for _, opening in windows:
        opening.paint = weighted_choice(SHUTTER_PAINTS)
        opening.curtain = weighted_choice(CURTAINS)
        opening.frame = weighted_choice(FRAME_PAINTS)
    plain = [(side, o) for side, o in windows if not o.balcony]
    state.look_rng.shuffle(plain)
    plain.sort(key=lambda pair: pair[0].index not in (FRONT, RIGHT))
    damaged_sides = set()
    for side, opening in plain:
        if len(damaged_sides) < fates.broken and side.index not in damaged_sides:
            opening.fate = "broken"
            damaged_sides.add(side.index)
    rest = [(side, o) for side, o in plain if o.fate == "whole"]
    state.look_rng.shuffle(rest)
    for _, opening in rest[:fates.bricked_up]:
        opening.fate = "bricked"
    for _, opening in rest[fates.bricked_up:fates.bricked_up + fates.shutterless]:
        opening.has_shutters = False


def weighted_choice(weights):
    return state.look_rng.choices(list(weights), weights=list(weights.values()))[0]


def build_balcony_structure(mesh, masonry, side, opening):
    """A stone slab on stepped corbels in front of the French window, with an iron railing round its edge. Returns the
    slab's width, the rail's height and how far out the front rail stands."""
    width, top = build_balcony_slab(masonry, side, opening)
    return build_balcony_railing(mesh, side, opening, (width, top))


def balcony_slab_extent(opening):
    """The balcony slab's width and the height of its top."""
    leaf = opening.width / 2 + SHUTTER_OVERLAP
    return opening.width + 2 * (leaf + BALCONY_SHUTTER_ROOM), opening.bottom - 0.01


def build_balcony_slab(masonry, side, opening):
    """The stone slab on its stepped corbels; returns its width and the height of its top."""
    width, top = balcony_slab_extent(opening)
    side.box(masonry, opening.s, top - BALCONY_SLAB / 2, BALCONY_DEPTH / 2, (width, BALCONY_SLAB, BALCONY_DEPTH), "Stone")
    build_balcony_corbels(masonry, side, opening)
    return width, top


def build_balcony_corbels(masonry, side, opening):
    """The stepped stone corbels under the slab's ends, and the ledge under the slab."""
    width, top = balcony_slab_extent(opening)
    state.ledges.append(Ledge(side.index, (opening.s - width / 2, opening.s + width / 2), top - BALCONY_SLAB))
    for s in (opening.s - width / 2 + 0.15, opening.s + width / 2 - 0.15):
        for k, depth in enumerate((0.45, 0.32, 0.2)):
            side.box(masonry, s, top - BALCONY_SLAB - 0.06 - 0.12 * k, depth / 2, (0.18, 0.12, depth), "Stone")


def build_balcony_railing(mesh, side, opening, slab):
    """The iron railing round the slab's edge (slab: its width and top); returns the slab's width, the rail's height
    and how far out the front rail stands."""
    width, top = slab
    rail_top = top + BALCONY_RAIL_HEIGHT
    front = BALCONY_DEPTH - BALCONY_RAIL_INSET
    run = width - BALCONY_RAIL_INSET
    rail_up, rail_out = BALCONY_TOP_RAIL
    bottom, bottom_h = BALCONY_BOTTOM_RAIL
    side.box(mesh, opening.s, rail_top, front, (run, rail_up, rail_out), "Iron")
    side.box(mesh, opening.s, top + bottom_h, front, (run, bottom, bottom), "Iron")
    bars = int(run / BALCONY_BAR_SPACING)
    for i in range(bars + 1):
        s = opening.s - run / 2 + i * run / bars
        side.box(mesh, s, (top + rail_top) / 2, front, (BALCONY_BAR, rail_top - top, BALCONY_BAR), "Iron")
    for edge in (opening.s - run / 2, opening.s + run / 2):
        build_balcony_return(mesh, side, edge, (top, rail_top, front))
    return width, rail_top, front


def build_balcony_return(mesh, side, edge, rail, material="Iron"):
    """The railing's return from the wall to its front at `edge` along the facade; rail: the slab's top, the rail's
    height and how far out the front rail stands."""
    top, rail_top, front = rail
    rail_up, rail_out = BALCONY_TOP_RAIL
    bottom, bottom_h = BALCONY_BOTTOM_RAIL
    side.box(mesh, edge, rail_top, front / 2, (rail_out, rail_up, front), material)
    side.box(mesh, edge, top + bottom_h, front / 2, (bottom, bottom, front), material)
    d = BALCONY_BAR_SPACING
    while d < front:
        side.box(mesh, edge, (top + rail_top) / 2, d, (BALCONY_BAR, rail_top - top, BALCONY_BAR), material)
        d += BALCONY_BAR_SPACING


def build_balcony(mesh, masonry, side, opening):
    """The balcony and the planter on its railing."""
    width, rail_top, front = build_balcony_structure(mesh, masonry, side, opening)
    # A planter hooked over the outside of the railing, its top just above the rail, as balcony boxes hang.
    planter_depth = front + BALCONY_PLANTER_GAP + BOX_DEPTH / 2
    place_flower_box(mesh, FlowerBox(side, opening.s, rail_top + BALCONY_PLANTER_RISE - BOX_HEIGHT,
                                     width / 2 - BALCONY_PLANTER_INSET, planter_depth))


def build_juliet_railing(mesh, side, opening):
    """An iron railing across a French window at its foot, in front of the frame: a balcony without a slab."""
    width = opening.width + JULIET_REACH
    bottom, top = opening.bottom + 0.05, opening.bottom + JULIET_HEIGHT
    d = JULIET_DEPTH
    side.box(mesh, opening.s, top, d, (width, 0.04, 0.045), "Iron")
    side.box(mesh, opening.s, bottom + 0.08, d, (width, 0.025, 0.025), "Iron")
    bars = int(width / BALCONY_BAR_SPACING)
    for i in range(bars + 1):
        s = opening.s - width / 2 + i * width / bars
        side.box(mesh, s, (bottom + top) / 2, d, (0.018, top - bottom, 0.018), "Iron")
    for s in (opening.s - width / 2, opening.s + width / 2):
        side.box(mesh, s, top, d / 2, (0.04, 0.04, d), "Iron")


def build_window_box(mesh, side, opening):
    """A flower box standing on the sill between the shutters, held by two iron brackets."""
    half = opening.width / 2 - WINDOW_BOX_SHORTER
    base = opening.bottom - 0.01
    depth = WINDOW_BOX_WALL_GAP + BOX_DEPTH / 2
    for s in (opening.s - half + 0.1, opening.s + half - 0.1):
        side.box(mesh, s, base - 0.06, depth, (0.03, 0.12, BOX_DEPTH), "Iron")
    place_flower_box(mesh, FlowerBox(side, opening.s, base, half, depth))


def build_louvres(mesh, side, centre, mid, size, paint):
    """Slats tilted about 45 degrees, front edge low, so each casts a dark shadow line like real louvred shutters."""
    width, span = size
    pitch = 0.075
    drop, depth, thickness = 0.06, 0.05, 0.01
    front, back = 0.075, 0.075 - depth
    for half in (-1, 1):
        base = mid + half * (span / 4 + 0.015)
        count = int((span / 2) / pitch)
        for k in range(count):
            h = base - span / 4 + (k + 0.5) * (span / 2) / count
            s0, s1 = centre - width / 2, centre + width / 2
            top = [side.point(s0, h - drop / 2, front), side.point(s1, h - drop / 2, front),
                   side.point(s1, h + drop / 2, back), side.point(s0, h + drop / 2, back)]
            under = [p - Vector((0, 0, thickness)) for p in top]
            mesh.hexahedron(top, under, paint)


def build_door(mesh, side, opening):
    """A panelled double door under the arch, with a knocker and a stone threshold."""
    back = -REVEAL + 0.06
    arc = opening.arc(opening.radius, 12)
    outline = [(opening.left, opening.bottom), (opening.right, opening.bottom)] + [(s, h) for s, h, _ in reversed(arc)]
    mesh.poly([side.point(s, h, back) for s, h in outline], "Wood", side.outward)
    leaf = 0.05
    for k, (h0, h1) in enumerate(((0.15, 1.0), (1.15, 2.1))):
        for s0, s1 in ((opening.left + 0.12, opening.s - 0.06), (opening.s + 0.06, opening.right - 0.12)):
            side.box(mesh, (s0 + s1) / 2, opening.bottom + (h0 + h1) / 2, back + leaf / 2,
                     (s1 - s0, h1 - h0, leaf), "Wood")
    side.box(mesh, opening.s, opening.bottom + opening.height / 2 + opening.rise / 2, back + 0.03,
             (0.05, opening.height + opening.rise, 0.06), "Wood")
    build_knocker(mesh, side.point(opening.s + 0.22, opening.bottom + 1.15, back + 0.07), side)
    side.box(mesh, opening.s, 0.11, -REVEAL / 2, (opening.width + 0.04, 0.22, REVEAL), "StoneDark")


def build_knocker(mesh, centre, side):
    """An iron ring hanging from a boss, not a flat disc."""
    radius, thickness, links = 0.075, 0.014, 12
    middle = centre - Vector((0, 0, radius))
    ring = [middle + side.along * (radius * math.cos(2 * math.pi * k / links)) + Vector((0, 0, radius * math.sin(2 * math.pi * k / links)))
            for k in range(links)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        mesh.cylinder(a, b, thickness, "Iron", segments=6)
    mesh.cylinder(centre - side.outward * 0.03, centre + side.outward * 0.01, 0.028, "Iron", segments=10)
