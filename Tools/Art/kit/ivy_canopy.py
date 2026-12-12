"""The leaves of the ivy's curtains, and its heads on the wall tops: cards laid along the strands (kit.ivy_curtains).

Leaf cards (kit.ivy_atlas) follow every strand end to end, a little overlapping like roof tiles, one lane of them per
lane of the strand, so the leaves hang along curves and forks and the brick shows between the curtains. Each card stands
a few centimetres off the wall (kit.ivy.STANDOFF), tipped a little so its lower end stands out; a curtain's tip is a
hanging strand that stands further out. Cards that would stack over others are left out (Layers): every card is an
alpha-cut quad the GPU draws in full, so a spot of wall is covered by one card, rarely two.

Where a wall's top is broken and a curtain hangs from it, a head grows over the crest: small cards leaning out along it.
Mats also lie on every eave climb.

Every card is drawn from a fixed seed, so every build is the same.
"""
import math
import random

from kit import ivy_atlas
from kit.broken_wall import chance
from kit.ivy import (CARD_SEED, KEEP_OUTLINE, NORMAL_UP, STANDOFF, UP, IvyCard, as_drape, card_corners, jitter,
                     standoff, surface_card, tip_card, wall_card)
from kit.ivy_curtains import END_INSET, rect_distance
from kit.ivy_mass import CLIMB_RIM, EMPTY, FIELD_CELL, Rim

CANOPY_SEED = CARD_SEED + 4
KEEP_CANOPY = 0.6  # the coarser Mesh LODs thin the middle of the curtain before its rims
# A card: its height, the share of it a strand advances per card, how wide a lane is (metres) and how far a card
# strays across it (metres), its tilt off the wall (degrees; its lower end stands out), its turn off the strand's
# direction (degrees, up to MAX_TURN), and the chance it is left out.
CARD_HEIGHT = (0.78, 1.0)
ADVANCE = 0.8
LANE_METRES = 0.34
STRAY_ACROSS = 0.05
TILT_DEGREES = (1.0, 7.0)
TURN_DEGREES = 8.0
MAX_TURN_DEGREES = 55.0
DROP_OUT = 0.1
LOWEST_ADVANCE = 0.5  # a strand running nearly flat still advances at least this share of the usual step
# Which mat: single-lane strands, then wider ones: (cell, chance), the chances summing to 1.
THIN_MATS = ((ivy_atlas.YOUNG_MAT, 0.5), (ivy_atlas.EDGE_MAT, 0.5))
THICK_MATS = ((ivy_atlas.DENSE_MAT, 0.35), (ivy_atlas.EDGE_MAT, 0.35), (ivy_atlas.YOUNG_MAT, 0.3))
# A curtain's tip: this chance of ending in a hanging strand (kit.ivy_atlas.DRAPE) that stands this far off the wall,
# tipped this many degrees; climbers end in a finger tip.
TAIL_CHANCE = 0.55
TAIL_STANDOFF = (0.08, 0.15)
TAIL_DEGREES = (8.0, 16.0)
TAIL_CLEARANCE = 0.15  # metres a tail keeps from an opening
CARD_CLEARANCE = 0.3  # metres a card's middle keeps from an opening the ivy left clear
# What may overlap (Layers): a card is left out if more than this share of its core samples are already under a card,
# or if any are already under this many.
RASTER_METRES = 0.1
CORE_SAMPLES = ((-0.3, -0.35, 0.0, 0.35, 0.3), (-0.4, -0.2, 0.0, 0.2, 0.4))  # across share, along share (core)
MAX_OVERLAP = 0.4
MAX_LAYERS = 2
# Heads: a card every this far along a broken top (jittered by this share of it) that has a hanging curtain this near,
# with this chance; the card: height, how far it leans out of upright (degrees), how far its middle lies above the
# top, and out of the wall's outer face (metres).
CREST_SPACING = 0.5
CREST_JITTER = 0.5
CREST_REACH = 0.8
CREST_CHANCE = 0.8
CREST_HEIGHT = (0.45, 0.7)
CREST_LEAN_DEGREES = (55.0, 80.0)
CREST_RISE = 0.08
CREST_OUT = -0.1


class Layers:
    """How many cards stand over each spot of each wall, on a RASTER_METRES grid in the wall's frame."""

    def __init__(self):
        self.counts = {}
        self.refused = 0

    def fits(self, wall, samples):
        counts = [self.counts.get((wall, *self.cell(sample)), 0) for sample in samples]
        fits = max(counts) < MAX_LAYERS and sum(1 for count in counts if count > 0) <= MAX_OVERLAP * len(counts)
        self.refused += 0 if fits else 1
        return fits

    def add(self, wall, samples):
        for sample in samples:
            key = (wall, *self.cell(sample))
            self.counts[key] = self.counts.get(key, 0) + 1

    def share_covered(self, ivy_field):
        """The share of a wall's standing area that has a card's core over it."""
        index = ivy_field.side.index
        covered = sum(1 for wall, *_ in self.counts if wall == index) * RASTER_METRES ** 2
        return covered / (float((ivy_field.values > EMPTY).sum()) * FIELD_CELL ** 2)

    @staticmethod
    def cell(sample):
        return int(sample[0] // RASTER_METRES), int(sample[1] // RASTER_METRES)


def dress_canopy(growth):
    """Cards along every wall's strands, heads on its broken tops, and mats on the eave climbs."""
    rng = random.Random(CANOPY_SEED)
    layers = Layers()
    before = len(growth.cards)
    for ivy_field in growth.mass.fields.values():
        cards = strand_cards(ivy_field, rng, layers)
        heads = wall_heads(ivy_field, rng)
        growth.cards += cards + heads
        print(f"Ivy on side {ivy_field.side.index}: {len(ivy_field.strands)} strands, {len(cards)} cards, "
              f"{len(heads)} head cards, {layers.share_covered(ivy_field):.0%} of its wall under cards, "
              f"{sum(Path(strand).length for strand in ivy_field.strands):.0f} m of strands, "
              f"{layers.refused} cards refused for overlap so far")
    growth.cards += climb_canopy(growth.mass.shell, rng)
    print(f"Ivy canopy: {len(growth.cards) - before} cards")


def strand_cards(ivy_field, rng, layers):
    """The cards along every strand of one wall, the thickest strands first so they take their room."""
    cards = []
    for strand in sorted(ivy_field.strands, key=lambda strand: -max(strand.lanes)):
        cards += cards_along(ivy_field, strand, rng, layers)
    return cards


def cards_along(ivy_field, strand, rng, layers):
    """The cards along one strand: a column of them for each of its lanes, staggered, and a tail at its tip."""
    path = Path(strand)
    cards = []
    for lane in range(max(strand.lanes)):
        height = rng.uniform(*CARD_HEIGHT)
        distance = height * ADVANCE * (0.5 + 0.5 * rng.random())
        while distance < path.length:
            point, tangent, lanes = path.at(distance)
            height = rng.uniform(*CARD_HEIGHT)
            step = height * ADVANCE * max(LOWEST_ADVANCE, abs(tangent[1]))
            if lane < lanes and rng.random() >= DROP_OUT:
                across = (lane - (lanes - 1) / 2) * LANE_METRES + rng.uniform(-STRAY_ACROSS, STRAY_ACROSS)
                card = lane_card(ivy_field, (point, tangent, across), (height, lanes), (rng, layers))
                if card is not None:
                    cards.append(card)
            distance += step
    cards += tail_cards(ivy_field, strand, path, rng)
    return cards


class Path:
    """A strand's polyline by distance along it: its point, direction (s, h) and lanes there."""

    def __init__(self, strand):
        self.strand = strand
        points = strand.points
        self.stops = [0.0]
        for a, b in zip(points, points[1:]):
            self.stops.append(self.stops[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        self.length = self.stops[-1]

    def at(self, distance):
        points = self.strand.points
        k = max(1, next((k for k, stop in enumerate(self.stops) if stop >= distance), len(points) - 1))
        a, b = points[k - 1], points[k]
        span = max(self.stops[k] - self.stops[k - 1], 1e-6)
        t = (distance - self.stops[k - 1]) / span
        tangent = ((b[0] - a[0]) / span, (b[1] - a[1]) / span)
        return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), tangent, self.strand.lanes[k]


def lane_card(ivy_field, place, size, tools):
    """A mat at `place` (point, tangent, across: metres across the strand) of this height and, for this many lanes, or
    None where it would stand over an opening, off the wall or over other cards. tools: rng, layers."""
    (point, tangent, across), (height, lanes) = place, size
    rng, layers = tools
    s, h = point[0] + tangent[1] * across, point[1] - tangent[0] * across
    if not is_on_wall(ivy_field, (s, h)):
        return None
    cell = pick_cell(rng, lanes)
    heading = hanging_heading(tangent, rng)
    tip = math.radians(rng.uniform(*TILT_DEGREES))
    base = ivy_field.offset(s, h) + standoff(rng) + 0.5 * height * math.sin(tip)
    card = wall_card(ivy_field, (s, h, base), (heading, tip), (height, cell, KEEP_CANOPY), rng)
    samples = core_samples((s, h), heading, (height, height * cell.leafy_aspect()))
    if not layers.fits(ivy_field.side.index, samples):
        return None
    layers.add(ivy_field.side.index, samples)
    return card


def is_on_wall(ivy_field, point):
    """Whether a card's middle may stand at (s, h): on standing wall, clear of the openings the ivy left clear."""
    s, h = point
    if not END_INSET < s < ivy_field.side.length - END_INSET or h < 0.0 or h > ivy_field.top_at(s):
        return False
    return ivy_field.has_brick(s, h) and all(rect_distance(rect, point) >= CARD_CLEARANCE
                                             for rect in ivy_field.clear_openings)


def hanging_heading(tangent, rng):
    """The way a card's leaves hang, radians off upright (pi is straight down): along the strand but never past
    MAX_TURN_DEGREES off hanging."""
    along = tangent[0] if tangent[1] <= 0.0 else -tangent[0]
    off = math.atan2(along, abs(tangent[1]))
    off = max(-math.radians(MAX_TURN_DEGREES), min(math.radians(MAX_TURN_DEGREES), off))
    return math.pi - off + math.radians(rng.uniform(-TURN_DEGREES, TURN_DEGREES))


def pick_cell(rng, lanes):
    roll = rng.random()
    choices = THIN_MATS if lanes == 1 else THICK_MATS
    for cell, share in choices:
        roll -= share
        if roll < 0.0:
            return cell
    return choices[-1][0]


def core_samples(middle, heading, size):
    """Points over the core of a card hanging at heading (radians off upright, pi down) with its middle at (s, h): its
    height and width (the leaves fill the middle of its box). Each is (s, h)."""
    height, width = size
    axis = (math.sin(heading), math.cos(heading))
    across = (axis[1], -axis[0])
    return [(middle[0] + axis[0] * v * height + across[0] * u * width, middle[1] + axis[1] * v * height
             + across[1] * u * width) for v in CORE_SAMPLES[1] for u in CORE_SAMPLES[0]]


def tail_cards(ivy_field, strand, path, rng):
    """The tip of a strand: a hanging strand where a curtain ends over clear wall (sometimes), a finger tip where a
    climber ends."""
    s, h = strand.points[-1]
    if strand.direction > 0:
        return [tip_card(ivy_field, (s, h), rng)] if is_on_wall(ivy_field, (s, h)) else []
    if rng.random() >= TAIL_CHANCE or not is_on_wall(ivy_field, (s, h)):
        return []
    reach = (s, h - ivy_atlas.CELL_METRES * CARD_HEIGHT[1])
    if any(rect_distance(rect, reach) < TAIL_CLEARANCE for rect in ivy_field.clear_openings):
        return []
    heading = math.pi + math.radians(rng.uniform(-TURN_DEGREES, TURN_DEGREES))
    tip = math.radians(rng.uniform(*TAIL_DEGREES))
    look = (rng.uniform(*CARD_HEIGHT), ivy_atlas.DRAPE, KEEP_OUTLINE)
    off = ivy_field.offset(s, h) + rng.uniform(*TAIL_STANDOFF)
    return [as_drape(wall_card(ivy_field, (s, h, off), (heading, tip), look, rng))]


def wall_heads(ivy_field, rng):
    """The head cards along a wall's broken tops where a curtain hangs: small cards leaning out over the crest."""
    outline, side = ivy_field.wall.grid.outline, ivy_field.side
    seeds = [strand.points[0][0] for strand in ivy_field.strands if strand.direction < 0]
    cards = []
    for column in range(int(side.length / CREST_SPACING) + 1):
        key = (side.index, column, 861)
        s = (column + CREST_JITTER * (chance(*key, 1) - 0.5)) * CREST_SPACING
        if not END_INSET < s < side.length - END_INSET or not outline.is_broken_at(s):
            continue
        if min((abs(s - seed) for seed in seeds), default=math.inf) > CREST_REACH or chance(*key, 2) >= CREST_CHANCE:
            continue
        cards.append(crest_card(ivy_field, (s, outline.top_at(s)), rng))
    return cards


def crest_card(ivy_field, crest, rng):
    """A card leaning out over the wall's top at crest (s, top): its middle on the crest, growing up and out."""
    s, top = crest
    side = ivy_field.side
    lean = math.radians(rng.uniform(*CREST_LEAN_DEGREES))
    axis = (UP * math.cos(lean) + side.outward * math.sin(lean)).normalized()
    across = axis.cross(side.outward).normalized()
    cell = pick_cell(rng, 1)
    height = rng.uniform(*CREST_HEIGHT)
    corners, uvs = card_corners(side.point(s, top + CREST_RISE, CREST_OUT), (axis, across), height, cell)
    facing = (UP + side.outward).normalized()
    shading = (facing + UP * NORMAL_UP + jitter(rng)).normalized()
    return IvyCard(corners, uvs, facing, (shading,) * 4, KEEP_OUTLINE, side.index)


def climb_canopy(shell, rng):
    """A mat on every spot of an eave climb, lying on the cornice, eave and tiles."""
    cards = []
    for point, up, across, out in shell.climb_spots:
        rim = Rim(point, 0.0, up, out, CLIMB_RIM)
        lift = rng.uniform(*STANDOFF) * 0.5
        cards.append(surface_card(rim, (out, KEEP_CANOPY, lift), rng))
    return cards
