"""A ruin's dressed stone after a century: corners, cornice, openings and the balcony, and what is left of a window
frame here and there.

Stones above a broken wall top went down with it. Of the rest most stayed, some shifted out of line or slipped, and a
few fell and lie at the wall's foot. Which ones fell is drawn once per build (StoneFates), the shifts come from fixed
per-stone numbers (broken_wall.chance), so the detailed and slim builds agree.
"""
import math
from dataclasses import dataclass

from mathutils import Vector

from kit import state
from kit.broken_wall import chance
from kit.masonry import (ARCH_THICK, SURROUND_PROUD, bed_in_mortar, build_doorstep, corner_overrun, jamb_stones,
                         quoin_stones, voussoirs)
from kit.openings import (BALCONY_BAR, BALCONY_BAR_SPACING, BALCONY_BOTTOM_RAIL, BALCONY_DEPTH, BALCONY_RAIL_HEIGHT,
                          BALCONY_RAIL_INSET, BALCONY_SLAB, BALCONY_TOP_RAIL, balcony_slab_extent,
                          build_balcony_corbels, build_balcony_return)
from kit.state import Ledge

STANDING, LINTEL_FAILED, BROKEN = "standing", "lintel_failed", "broken"
SURROUND_REACH = 0.35  # the surround's stones reach this far past an opening's sides
JAMB, ARCH, SILL, QUOIN = range(4)
# Shifted stones: this share of them, standing out and dropped by up to these (metres) and turned by up to this.
SHIFTED_SHARE = 0.5
SHIFT_OUT = (0.008, 0.06)
SHIFT_DROP = (0.0, 0.03)
SHIFT_TILT_DEGREES = 6.0
# A century wore the corner and jamb stones back towards the brick: each stands this far proud (metres; less would not
# show from the RTS camera), its front edges worn back in a broad chamfer this wide, each edge its own, and its front
# stays at least this deep before the chamfer starts. A shifted one stands out by only this share of the shift. The
# arch's wedges wore down by the same share, and round the same way.
WORN_PROUD = (0.04, 0.05)
WORN_CHAMFER = (0.025, 0.04)
WORN_SIDE = 0.004
WORN_CHAMFER_SHARE = 0.4  # of a stone's smaller face size, at most
WORN_SHIFT_OUT = 0.35
WORN_ARCH_PROUD = sum(WORN_PROUD) / 2 / SURROUND_PROUD
# A keystone that slipped (this share of arches) drops this far (metres); its neighbours follow it by half.
SLIPPED_KEY_SHARE = 0.4
KEY_SLIP = (0.03, 0.08)
FAILED_ARCH_LOST = 3  # wedges gone from the middle of an arch over a rotted lintel
CRACKED_SILL_SHARE = 0.3
SILL_SETTLE = (0.015, 0.04)
# A window sill, as kit.masonry.build_surround lays it: its top this far below the opening, its middle this far off
# the wall, its height and depth, how much longer than the opening is wide; the drip course under it: (height, depth,
# longer than the opening) and its top this far below the sill's bottom; a cracked sill's halves this far apart, split
# within this share of the opening's width of its middle.
SILL_TOP_BELOW = 0.01
SILL_MIDDLE_OUT = 0.07
SILL_SIZE = (0.12, 0.14)
SILL_LONGER = 0.5
DRIP_COURSE = (0.06, 0.07, 0.38)
SILL_CRACK_GAP = 0.01
SILL_SPLIT_RANGE = 0.6
CORNICE_BANDS = ((0.12, 0.06), (0.08, 0.12), (0.1, 0.2))  # (height, proud), as kit.masonry.build_cornice
CORNICE_STONE = (0.5, 0.9)
CORNICE_JOINT = 0.012
CORNICE_NEAR_BREAK = 0.9  # stones this close to a broken top are loose: this share fell, the rest lean out by up to
CORNICE_LOOSE_LOST = 0.5  # (out, down) metres
CORNICE_LOOSE_SHIFT = (0.02, 0.03)
CORNICE_LOST = 0.08  # share of the stones gone even where the wall stands, and shifted a little
CORNICE_SHIFTED = 0.3
CORNICE_SHIFT = (0.012, 0.015)
FALLEN_STONE_OUT = (0.25, 0.8)  # how far from the wall a fallen stone came to rest
FALLEN_STONE_SCATTER = 0.6  # metres along the wall it may lie from where it fell
FALLEN_STONE_SINK = 0.02
# A rusted railing: bars rusted through (this share, leaving a stub this tall), and the front rail broken this far
# along from its left end, its loose end hanging.
RUSTED_BAR_SHARE = 0.25
BAR_STUB = (0.06, 0.3)
RAIL_BREAK = 0.38
# The standing rails sag by this much (metres) between the return and the break, and drop by this much more at the
# broken end; the bottom rail by this share of the top's. Built in this many straight pieces. A third of the bars are
# gone; the rest lean by up to this much (metres along) where the rails dragged them.
RAIL_SAG = (0.05, 0.15)
RAIL_END_DROP = (0.04, 0.1)
RAIL_BOTTOM_SAG = 0.35
RAIL_SEGMENTS = 5
MISSING_BAR_SHARE = 0.35
BAR_LEAN = 0.03
RUSTED_IRON = "RustedIron"
# The slab's front corners broke off: one badly, one chipped (metres back along its end), the break slanting this share
# of that along its front; its front arris worn back this far.
SLAB_BROKEN_CORNER = (0.08, 0.18)
SLAB_CHIPPED_CORNER = (0.02, 0.05)
SLAB_CUT_SLANT = 1.3
SLAB_ARRIS_WEAR = (0.015, 0.03)
# The loose end reaches back this share of the way to the railing's left end, down to this far above the slab and this
# far out past the railing; bars still hang from it at these shares of its length, this long (metres).
HANGING_RAIL_END = (0.75, 0.25, 0.3)
HANGING_BARS = ((0.3, 0.3), (0.6, 0.26))
# A window frame's remnant: one rotten stile, leaning in, with a stub of the sill rail and sometimes of the head.
FRAME_SECTION = (0.07, 0.05)
FRAME_SET_BACK = 0.1  # the frame sat this far into the opening's reveal
FRAME_STILE_KEPT = (0.55, 1.0)  # share of its height
FRAME_LEAN_DEGREES = (2.0, 7.0)
FRAME_RAIL_KEPT = (0.25, 0.6)  # share of the width
FRAME_HEAD_SHARE = 0.5
FRAME_HEAD_KEPT = 0.6  # share of the sill rail's stub the head's stub reaches
FRAME_HEAD_SAG = 0.08


@dataclass(frozen=True)
class RuinedOpening:
    """An opening of a ruin: its index along its side, and how it fared (standing, lintel_failed or broken: its head
    went with a broken wall top)."""

    opening: object
    index: int
    fate: str


def ruined_openings(side, holes, outline, failed_lintels):
    """How each opening on a side fared, from the wall's outline and the damage plan's failed lintels."""
    result = []
    for index, opening in enumerate(holes):
        if outline.lowest_over(opening.left, opening.right) < opening.top + ARCH_THICK:
            fate = BROKEN
        elif any(k == side.index and abs(s - opening.s) < 1e-3 and abs(b - opening.bottom) < 1e-3
                 for k, s, b in failed_lintels):
            fate = LINTEL_FAILED
        else:
            fate = STANDING
        result.append(RuinedOpening(opening, index, fate))
    return result


class StoneFates:
    """Which dressed stones fell (keys: (side, opening index or 0, part, number)); and how the rest shifted."""

    def __init__(self, lost):
        self.lost = frozenset(lost)

    def is_lost(self, key):
        return key in self.lost

    @staticmethod
    def shift(key):
        """(out, drop, tilt): metres off the wall and down, radians turned; many stones sit as they were laid."""
        if chance(*key, 31) >= SHIFTED_SHARE:
            return 0.0, 0.0, 0.0
        out = SHIFT_OUT[0] + (SHIFT_OUT[1] - SHIFT_OUT[0]) * chance(*key, 32)
        drop = SHIFT_DROP[0] + (SHIFT_DROP[1] - SHIFT_DROP[0]) * chance(*key, 33)
        return out, drop, math.radians(SHIFT_TILT_DEGREES * (2 * chance(*key, 34) - 1))


def surround_keys(side, ruined):
    """Every stone a standing (or lintel-failed) opening's surround could lose."""
    opening = ruined.opening
    keys = [(side.index, ruined.index, JAMB, k) for k in range(2 * len(opening.jamb_courses()))]
    keys += [(side.index, ruined.index, ARCH, k) for k in range(9 if opening.kind == "door" else 7)]
    if opening.kind == "window" and not opening.balcony:
        keys.append((side.index, ruined.index, SILL, 0))
    return keys


def quoin_keys(side, outline):
    """Every corner stone still below the wall's top on a side. Laying them out draws on the layout stream, so it is
    put back as it was."""
    drawn = state.rng.getstate()
    keys = [(side.index, 0, QUOIN, k) for k, stone in enumerate(quoin_stones(side)) if stands_below(stone, outline)]
    state.rng.setstate(drawn)
    return keys


def stands_below(stone, outline):
    (s, h), (along, up, _) = stone.centre, stone.size
    return h + up / 2 <= outline.lowest_over(s - along / 2, s + along / 2) + 1e-6


def is_below(corners, outline):
    """Whether every (s, h) corner of a stone is under the wall's top: the rest fell with the wall."""
    return all(h <= outline.top_at(s) + 1e-6 for s, h in corners)


def build_ruined_quoins(masonry, side, outline, fates):
    for k, stone in enumerate(quoin_stones(side)):
        if not stands_below(stone, outline):
            continue
        key = (side.index, 0, QUOIN, k)
        if fates.is_lost(key):
            lay_fallen_stone(masonry, side, stone.centre[0], stone.size, key)
            continue
        lay_worn_stone(masonry, side, stone, (fates.shift(key), key))


def lay_worn_stone(masonry, side, stone, fate):
    """A dressed stone worn back towards the brick, its front edges chamfered back each its own way, in its mortar
    bed. fate: its shift (out, drop, tilt; kit.ruined_masonry.StoneFates.shift) and its key."""
    (out, drop, tilt), key = fate
    (s, h), (along, up, _) = stone.centre, stone.size
    proud = WORN_PROUD[0] + (WORN_PROUD[1] - WORN_PROUD[0]) * chance(*key, 91)
    cos, sin = math.cos(tilt), math.sin(tilt)
    # Corners counter-clockwise from the bottom left, so edge k runs bottom, right, top, left.
    outline = [(s + a * cos - u * sin, h - drop + a * sin + u * cos)
               for a, u in ((-along / 2, -up / 2), (along / 2, -up / 2), (along / 2, up / 2), (-along / 2, up / 2))]
    lay_worn_block(masonry, side, (outline, stone.material), (out * WORN_SHIFT_OUT, proud, key))
    (bed_s, bed_h), (bed_along, bed_up, _) = stone.bed
    bed_in_mortar(masonry, side, (bed_s, bed_h), (bed_along, bed_up, proud))


def lay_worn_block(masonry, side, block, wear):
    """A block of dressed stone, worn: block: its outline (four (s, h) corners, convex) and material; wear: how far
    off the wall its back stands, how proud its front stands of that, and its key. Each front edge is chamfered back
    by its own width. Every face is flat: each ring of the loft lies at one depth, its edges parallel to the outline's."""
    outline, material = block
    out, proud, key = wear
    shortest = min((Vector(b) - Vector(a)).length for a, b in zip(outline, outline[1:] + outline[:1]))
    widest = min(proud - WORN_SIDE, WORN_CHAMFER_SHARE * shortest)
    low, high = WORN_CHAMFER
    chamfers = [min(widest, low + (high - low) * chance(*key, 92, edge)) for edge in range(len(outline))]
    front = out + proud

    def ring(corners, d):
        return [side.point(s, h, d) for s, h in corners]

    masonry.loft([ring(outline, out), ring(outline, front - sum(chamfers) / len(chamfers)),
                  ring(inset_outline(outline, chamfers), front)], material)


def inset_outline(outline, insets):
    """A convex outline with each edge k (corner k to k + 1) moved in by insets[k]."""
    count = len(outline)
    points = [Vector(p) for p in outline]
    area = sum(a.x * b.y - b.x * a.y for a, b in zip(points, points[1:] + points[:1]))
    turn = 1.0 if area > 0.0 else -1.0
    lines = []
    for k in range(count):
        direction = (points[(k + 1) % count] - points[k]).normalized()
        inward = Vector((-direction.y, direction.x)) * turn
        lines.append((points[k] + inward * insets[k], direction))
    corners = []
    for k in range(count):
        (a, da), (b, db) = lines[k - 1], lines[k]
        cross = da.x * db.y - da.y * db.x
        if abs(cross) < 1e-6:
            corners.append(tuple(b))
            continue
        t = ((b.x - a.x) * db.y - (b.y - a.y) * db.x) / cross
        corners.append(tuple(a + da * t))
    return corners


def build_ruined_cornice(masonry, side, outline):
    """The cornice's three stepped bands, stone by stone, only where the wall still stands to the eaves; next to a
    broken top some stones have dropped and the rest lean out."""
    layout = state.layout
    bottom = layout.eaves - layout.cornice
    for band, (height, proud) in enumerate(CORNICE_BANDS):
        overrun = corner_overrun(side, proud)
        s, piece = -overrun, 0
        while s < side.length + overrun - 1e-6:
            key = (side.index, band, piece)
            low, high = CORNICE_STONE
            s1 = min(s + low + (high - low) * chance(*key, 21), side.length + overrun)
            span = (max(s, 0.0), min(s1, side.length))
            loose = outline.lowest_over(span[0] - CORNICE_NEAR_BREAK, span[1] + CORNICE_NEAR_BREAK) < outline.eaves
            lost = CORNICE_LOOSE_LOST if loose else CORNICE_LOST
            if outline.lowest_over(*span) >= outline.eaves and chance(*key, 22) >= lost:
                out, drop = CORNICE_LOOSE_SHIFT if loose else CORNICE_SHIFT
                if not loose and chance(*key, 25) >= CORNICE_SHIFTED:
                    out, drop = 0.0, 0.0
                out, drop = out * chance(*key, 23), drop * chance(*key, 24)
                side.box(masonry, (s + s1) / 2, bottom + height / 2 - drop, proud / 2 + out,
                         (s1 - s - CORNICE_JOINT, height, proud), "Stone")
            s, piece = s1, piece + 1
        bottom += height


def build_ruined_opening(detail, masonry, side, ruined, outline, fates):
    """An opening's stone after a century (its sides through the wall are the brick's, kit.broken_wall): a broken one
    keeps only the jamb stones below the wall's top; over a rotted lintel the arch has lost its middle; the rest keep
    their surround, shifted, slipped and with gaps."""
    opening = ruined.opening
    if ruined.fate == BROKEN:
        for k, stone in enumerate(jamb_stones(opening)):
            if stands_below(stone, outline):
                lay_worn_stone(masonry, side, stone, ((0.0, 0.0, 0.0), (side.index, ruined.index, JAMB, k)))
        return
    for k, stone in enumerate(jamb_stones(opening)):
        key = (side.index, ruined.index, JAMB, k)
        if fates.is_lost(key):
            lay_fallen_stone(masonry, side, stone.centre[0], stone.size, key)
            continue
        lay_worn_stone(masonry, side, stone, (fates.shift(key), key))
    build_ruined_arch(masonry, side, ruined, (outline, fates))
    if opening.kind == "window" and not opening.balcony:
        build_ruined_sill(masonry, side, ruined, fates)
    if opening.kind == "door":
        side.box(detail, opening.s, opening.bottom / 2, -opening.reveal_depth / 2,
                 (opening.width + 0.04, opening.bottom, opening.reveal_depth), "StoneDark")
        build_doorstep(masonry, side, opening)


def build_ruined_arch(masonry, side, ruined, wall):
    """The arch's wedges still under the wall's top (wall: its outline and the stone fates), the keystone slipped in
    some, the middle gone over a rotted lintel."""
    outline, fates = wall
    opening = ruined.opening
    wedges = list(voussoirs(opening))
    middle = len(wedges) // 2
    arch_key = (side.index, ruined.index, ARCH)
    slip = 0.0
    if chance(*arch_key, 41) < SLIPPED_KEY_SHARE:
        slip = KEY_SLIP[0] + (KEY_SLIP[1] - KEY_SLIP[0]) * chance(*arch_key, 42)
    for k, wedge in enumerate(wedges):
        key = (*arch_key, k)
        if ruined.fate == LINTEL_FAILED and abs(k - middle) <= FAILED_ARCH_LOST // 2:
            continue
        if fates.is_lost(key) or not is_below(wedge.outline, outline):
            continue
        out, drop, _ = fates.shift(key)
        drop += slip if k == middle else (slip / 2 if abs(k - middle) == 1 else 0.0)
        corners = [(s, h - drop) for s, h in wedge.outline]
        lay_worn_block(masonry, side, (corners, wedge.material), (out * WORN_SHIFT_OUT, wedge.proud * WORN_ARCH_PROUD,
                                                                   key))


def build_ruined_sill(masonry, side, ruined, fates):
    """The sill on its drip course; one in a few has cracked in two and one half has settled."""
    opening = ruined.opening
    key = (side.index, ruined.index, SILL, 0)
    width = opening.width + SILL_LONGER
    height, depth = SILL_SIZE
    middle = opening.bottom - SILL_TOP_BELOW - height / 2
    if fates.is_lost(key):
        lay_fallen_stone(masonry, side, opening.s, (width, height, depth), key)
    elif chance(*key, 51) < CRACKED_SILL_SHARE:
        split = opening.s + (chance(*key, 52) - 0.5) * opening.width * SILL_SPLIT_RANGE
        left, right = opening.s - width / 2, opening.s + width / 2
        settle = SILL_SETTLE[0] + (SILL_SETTLE[1] - SILL_SETTLE[0]) * chance(*key, 53)
        side.box(masonry, (left + split) / 2, middle, SILL_MIDDLE_OUT, (split - left - SILL_CRACK_GAP, height, depth),
                 "Stone")
        side.box(masonry, (split + right) / 2, middle - settle, SILL_MIDDLE_OUT + settle / 2,
                 (right - split - SILL_CRACK_GAP, height, depth), "Stone")
    else:
        out, drop, _ = fates.shift(key)
        side.box(masonry, opening.s, middle - drop, SILL_MIDDLE_OUT + out, (width, height, depth), "Stone")
    drip_height, drip_depth, drip_longer = DRIP_COURSE
    drip_top = middle - height / 2
    side.box(masonry, opening.s, drip_top - drip_height / 2, drip_depth / 2,
             (opening.width + drip_longer, drip_height, drip_depth), "StoneDark")
    state.ledges.append(Ledge(side.index, (opening.s - width / 2, opening.s + width / 2), drip_top - drip_height))


def build_frame_remnant(detail, side, opening, key):
    """What is left of a window's frame: one grey, rotten stile still in the reveal, leaning in, and stubs of the sill
    rail and (sometimes) the head off its foot and top."""
    sign = -1 if chance(*key, 81) < 0.5 else 1
    edge = opening.s + sign * (opening.width / 2 - FRAME_SECTION[0] / 2)
    d = -FRAME_SET_BACK
    low, high = FRAME_STILE_KEPT
    height = opening.height * (low + (high - low) * chance(*key, 82))
    low, high = FRAME_LEAN_DEGREES
    lean = math.radians(low + (high - low) * chance(*key, 83))
    foot = side.point(edge, opening.bottom, d)
    head = side.point(edge - sign * height * math.sin(lean), opening.bottom + height * math.cos(lean), d)
    detail.beam(foot, head, FRAME_SECTION, "RotWood", up=tuple(side.outward))
    low, high = FRAME_RAIL_KEPT
    rail = opening.width * (low + (high - low) * chance(*key, 84))
    detail.beam(foot, side.point(edge - sign * rail, opening.bottom + 0.01, d), FRAME_SECTION, "RotWood",
                up=(0, 0, 1))
    if chance(*key, 85) < FRAME_HEAD_SHARE and height > opening.height * FRAME_STILE_KEPT[1] * 0.9:
        head_end = head - side.along * sign * rail * FRAME_HEAD_KEPT - Vector((0, 0, FRAME_HEAD_SAG))
        detail.beam(head, head_end, FRAME_SECTION, "RotWood", up=(0, 0, 1))


def lay_fallen_stone(masonry, side, s, size, key):
    """A stone that fell from the facade, come to rest on the ground below where it was, tipped over."""
    along, up, out = size
    rest = FALLEN_STONE_OUT[0] + (FALLEN_STONE_OUT[1] - FALLEN_STONE_OUT[0]) * chance(*key, 61)
    yaw = (chance(*key, 62) - 0.5) * math.pi
    direction = side.along * math.cos(yaw) + side.outward * math.sin(yaw)
    centre = side.point(s + (chance(*key, 63) - 0.5) * FALLEN_STONE_SCATTER, out / 2 - FALLEN_STONE_SINK, rest)
    tilt = Vector((0.0, 0.0, 1.0)) + side.outward * (chance(*key, 64) - 0.5)
    masonry.beam(centre - direction * along / 2, centre + direction * along / 2, (up, out), "StoneGrime", up=tilt)


def build_ruined_balcony(detail, masonry, side, opening):
    """The stone slab, its edge chipped, still on its corbels; the iron railing rusted thin: its front rail sagging and
    broken a third of the way along, its loose end hanging off the slab, a third of its bars gone and others rusted
    to stubs, the left return gone."""
    width, top = build_chipped_slab(masonry, side, opening)
    run = width - BALCONY_RAIL_INSET
    left, right = opening.s - run / 2, opening.s + run / 2
    split = left + run * RAIL_BREAK
    rail = SaggingRail(side, (split, right), top, (side.index, round(opening.s * 100), 72))
    rail.build(detail)
    build_rail_bars(detail, rail, (left, run))
    build_hanging_rail(detail, rail, left)
    build_balcony_return(detail, side, right, (top, top + BALCONY_RAIL_HEIGHT, rail.front), RUSTED_IRON)


class SaggingRail:
    """A balcony's front rails from where they broke (span[0]) to the standing return (span[1]), sagging between
    and dropped most at the broken end. key: whole numbers that make its sag its own."""

    def __init__(self, side, span, top, key):
        self.side, self.span, self.top = side, span, top
        self.front = BALCONY_DEPTH - BALCONY_RAIL_INSET
        self.sag = RAIL_SAG[0] + (RAIL_SAG[1] - RAIL_SAG[0]) * chance(*key, 1)
        self.end_drop = RAIL_END_DROP[0] + (RAIL_END_DROP[1] - RAIL_END_DROP[0]) * chance(*key, 2)

    def drop_at(self, s):
        """How far the top rail sank at s; the bottom rail sank by RAIL_BOTTOM_SAG of it."""
        broken, standing = self.span
        t = min(max((standing - s) / (standing - broken), 0.0), 1.0)  # 0 at the return, 1 at the broken end
        return self.sag * math.sin(math.pi * t) + self.end_drop * t * t

    def point(self, s, is_top):
        """The middle of the top or bottom rail at s."""
        drop = self.drop_at(s)
        if is_top:
            return self.side.point(s, self.top + BALCONY_RAIL_HEIGHT - drop, self.front)
        return self.side.point(s, self.top + BALCONY_BOTTOM_RAIL[1] - drop * RAIL_BOTTOM_SAG, self.front)

    def build(self, mesh):
        broken, standing = self.span
        stations = [broken + (standing - broken) * k / RAIL_SEGMENTS for k in range(RAIL_SEGMENTS + 1)]
        rail_up, rail_out = BALCONY_TOP_RAIL
        bottom, _ = BALCONY_BOTTOM_RAIL
        for a, b in zip(stations, stations[1:]):
            mesh.beam(self.point(a, True), self.point(b, True), (rail_out, rail_up), RUSTED_IRON)
            mesh.beam(self.point(a, False), self.point(b, False), (bottom, bottom), RUSTED_IRON)


def build_rail_bars(mesh, rail, extent):
    """The railing's bars along it (extent: its left end and run): left of the break only stubs; under the sagging
    rails a share gone, some rusted to stubs, the rest leaning a little as the rails dragged them."""
    left, run = extent
    side, top = rail.side, rail.top
    bars = int(run / BALCONY_BAR_SPACING)
    for i in range(bars + 1):
        s = left + i * run / bars
        key = (side.index, i, 71)
        if chance(*key, 2) < MISSING_BAR_SHARE:
            continue
        if s < rail.span[0] - 1e-3 or chance(*key) < RUSTED_BAR_SHARE:
            stub = BAR_STUB[0] + (BAR_STUB[1] - BAR_STUB[0]) * chance(*key, 1)
            side.box(mesh, s, top + stub / 2, rail.front, (BALCONY_BAR, stub, BALCONY_BAR), RUSTED_IRON)
            continue
        lean = BAR_LEAN * (2 * chance(*key, 3) - 1)
        mesh.beam(rail.point(s, False), rail.point(s + lean, True), (BALCONY_BAR, BALCONY_BAR), RUSTED_IRON)


def build_hanging_rail(mesh, rail, left):
    """The top rail's loose end, hanging off the slab from where it broke, with a few bars still on it."""
    back, down_to, out = HANGING_RAIL_END
    split = rail.span[0]
    broken_at = rail.point(split, True)
    hanging_end = rail.side.point(split - (split - left) * back, rail.top + down_to, rail.front + out)
    rail_up, rail_out = BALCONY_TOP_RAIL
    mesh.beam(broken_at, hanging_end, (rail_out, rail_up), RUSTED_IRON)
    for along, length in HANGING_BARS:
        attach = broken_at.lerp(hanging_end, along)
        mesh.beam(attach, attach - Vector((0.0, 0.0, length)), (BALCONY_BAR, BALCONY_BAR), RUSTED_IRON)


def build_chipped_slab(masonry, side, opening):
    """The balcony slab, its front corners broken off (one badly) and its front arris worn round, on its corbels;
    returns its width and the height of its top."""
    width, top = balcony_slab_extent(opening)
    key = (side.index, round(opening.s * 100), 73)
    left, right = opening.s - width / 2, opening.s + width / 2
    big = SLAB_BROKEN_CORNER[0] + (SLAB_BROKEN_CORNER[1] - SLAB_BROKEN_CORNER[0]) * chance(*key, 1)
    small = SLAB_CHIPPED_CORNER[0] + (SLAB_CHIPPED_CORNER[1] - SLAB_CHIPPED_CORNER[0]) * chance(*key, 2)
    cut_left, cut_right = (big, small) if chance(*key, 3) < 0.5 else (small, big)
    wear = SLAB_ARRIS_WEAR[0] + (SLAB_ARRIS_WEAR[1] - SLAB_ARRIS_WEAR[0]) * chance(*key, 4)
    depth = BALCONY_DEPTH
    # Plan corners (s, out) round the slab from the back left; the front ones are worn back at the top.
    plan = [(left, 0.0, 0.0), (left, depth - cut_left, 1.0), (left + cut_left * SLAB_CUT_SLANT, depth, 1.0),
            (right - cut_right * SLAB_CUT_SLANT, depth, 1.0), (right, depth - cut_right, 1.0), (right, 0.0, 0.0)]

    def ring(h, inset):
        return [side.point(s, h, out - inset * is_front) for s, out, is_front in plan]

    masonry.loft([ring(top - BALCONY_SLAB, 0.0), ring(top - wear, 0.0), ring(top, wear)], "Stone")
    build_balcony_corbels(masonry, side, opening)
    return width, top
