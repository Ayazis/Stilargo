"""Brick and stone: the wall face, plinth, quoins, cornice, and the stone surrounds, arches and steps of openings."""
import math

from kit import state
from kit.mesh import BACK, FRONT
from kit.state import Ledge

STONE_JITTER = 0.012
# Gap between masonry blocks: wide enough that the rough edges don't close it and blocks don't merge into a strip.
MORTAR_JOINT = 0.03
# Each block sits in a mortar bed this share of its depth, so a joint reads as mortar set back from the stone face,
# not as a slit into the wall.
MORTAR_BED_SHARE = 0.55
QUOIN_COURSE = 0.34
REVEAL = 0.22
ARCH_THICK = 0.3
SURROUND_PROUD = 0.08  # deep enough for the masonry bevel; the clamp caps a bevel at about half the depth
DOORSTEP_BLOCKS = 3
DOORSTEP_SETTLE = 0.012  # each step block has sunk or lifted by up to this much


def lowness(h):
    """1 at the ground fading to 0 at 3 m: splash-back, damp and moss gather low on the wall."""
    return max(0.0, 1.0 - h / 3.0)


def stone_material(h):
    roll = state.rng.random()
    if roll < 0.4 * lowness(h):
        return "Moss"
    if roll < 0.25 + 0.35 * lowness(h):
        return "StoneGrime"
    return "Stone" if state.rng.random() > 0.15 else "StoneDark"


def jamb_width(course):
    return 0.2 if course % 2 == 0 else 0.32


def quoin_course_width(course):
    return 0.6 if course % 2 == 0 else 0.34


def reaching_below_plinth(holes):
    """The openings that come down through the plinth (doors, shopfronts): it stops either side of them."""
    return [o for o in holes if o.bottom < state.layout.plinth]


def owns_corners(side):
    """Front and back run past the corners; the sides stop flush against them.

    If both facades ran past a corner, each block's end face would lie in the other's front face and z-fight.
    """
    return side.index in (FRONT, BACK)


def corner_overrun(side, proud):
    return proud if owns_corners(side) else 0.0


def build_core(mesh, front_recess=0.0):
    """The solid block inside the walls (detailed build only), so nothing shows through gaps into an empty house;
    front_recess keeps its front face that far behind the front wall (a ground-floor arcade needs the room)."""
    if not state.fidelity.has_core:
        return
    layout = state.layout
    inset = 2 * layout.core_inset
    if front_recess <= layout.core_inset:
        mesh.box((0, 0, layout.eaves / 2), (layout.width - inset, layout.depth - inset, layout.eaves), "Mortar")
        return
    depth = layout.depth - layout.core_inset - front_recess
    centre_y = layout.depth / 2 - layout.core_inset - depth / 2
    mesh.box((0, centre_y, layout.eaves / 2), (layout.width - inset, depth, layout.eaves), "Mortar")


def build_backing(mesh, side, holes):
    """The brick face of the wall (a scanned brick texture), cut around every opening so windows stay recessed."""
    xs = sorted({0.0, side.length} | {o.left for o in holes} | {o.right for o in holes})
    zs = sorted({0.0, state.layout.eaves} | {o.bottom for o in holes} | {o.top for o in holes})
    for s0, s1 in zip(xs, xs[1:]):
        for h0, h1 in zip(zs, zs[1:]):
            sc, hc = (s0 + s1) / 2, (h0 + h1) / 2
            if not any(o.left < sc < o.right and o.bottom < hc < o.top for o in holes):
                side.quad(mesh, s0, s1, h0, h1, 0.0, "Brick")


def build_plinth(mesh, side, holes):
    """Two courses of stone blocks along the wall's foot, broken for doors."""
    plinth_proud = state.layout.plinth_proud
    doors = reaching_below_plinth(holes)
    courses = (0.0, 0.38, state.layout.plinth)
    for row, (h0, h1) in enumerate(zip(courses, courses[1:])):
        overrun = corner_overrun(side, plinth_proud)
        s = -overrun - (0.25 if row % 2 else 0.0)
        while s < side.length + overrun:
            length = state.rng.uniform(0.45, 0.85)
            s0, s1 = max(s, -overrun), min(s + length, side.length + overrun)
            s += length
            if any(d.left - 0.02 < (s0 + s1) / 2 < d.right + 0.02 for d in doors):
                continue
            material = stone_material((h0 + h1) / 2)
            proud = plinth_proud + state.rng.uniform(-STONE_JITTER, STONE_JITTER) * 0.5
            side.box(mesh, (s0 + s1) / 2, (h0 + h1) / 2, proud / 2, (s1 - s0 - MORTAR_JOINT, h1 - h0 - MORTAR_JOINT, proud), material)
            bed_in_mortar(mesh, side, ((s0 + s1) / 2, (h0 + h1) / 2), (s1 - s0, h1 - h0, plinth_proud))


def build_quoins(mesh, side):
    """Long and short stones up both corners, from the plinth to the cornice."""
    for quoin in quoin_stones(side):
        lay_stone(mesh, side, quoin)


class DressedStone:
    """One dressed block of a facade: its centre (s, h), size (along, up, out), material, and the mortar bed it is
    laid in: the bed's centre (s, h) and size (along, up, out)."""

    def __init__(self, centre, size, material, bed):
        self.centre = centre
        self.size = size
        self.material = material
        self.bed = bed


def lay_stone(mesh, side, stone, out=0.0, drop=0.0, tilt=0.0):
    """Lays a stone in its bed, standing `out` further off the wall, `drop` lower and turned by `tilt` (radians, in
    the wall's plane) from how it was set."""
    (s, h), (along, up, proud) = stone.centre, stone.size
    if tilt == 0.0:
        side.box(mesh, s, h - drop, proud / 2 + out, stone.size, stone.material)
    else:
        cos, sin = math.cos(tilt), math.sin(tilt)
        corners = [(sa * along / 2, su * up / 2) for sa, su in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        side.block(mesh, [(s + a * cos - u * sin, h - drop + a * sin + u * cos) for a, u in corners], out, proud + out,
                   stone.material)
    bed_in_mortar(mesh, side, *stone.bed)


def quoin_stones(side):
    """The corner stones of a facade, course by course from the plinth to the cornice, each course's two (its left
    corner, then its right)."""
    layout = state.layout
    course, h = 0, layout.plinth
    while h + QUOIN_COURSE <= layout.eaves - layout.cornice + 0.01:
        # Offsetting the course by side alternates long and short stones around each corner.
        width = quoin_course_width(course + side.index)
        height = QUOIN_COURSE - MORTAR_JOINT
        overrun = corner_overrun(side, SURROUND_PROUD)
        for s in (width / 2 - overrun, side.length - width / 2 + overrun):
            material = stone_material(h)
            proud = SURROUND_PROUD + state.rng.uniform(-STONE_JITTER, STONE_JITTER)
            size = (width + state.rng.uniform(-0.03, 0.0), height, proud)
            yield DressedStone((s, h + height / 2), size, material,
                               ((s, h + QUOIN_COURSE / 2), (width, QUOIN_COURSE, SURROUND_PROUD)))
        h += QUOIN_COURSE
        course += 1


def bed_in_mortar(mesh, side, centre, size):
    """The mortar a block is laid in: its course's full size (s, h), set back from the stone's depth."""
    depth = size[2] * MORTAR_BED_SHARE
    side.box(mesh, centre[0], centre[1], depth / 2, (size[0], size[1], depth), "Mortar")


def build_cornice(mesh, side):
    """Three stepped stone bands under the eaves."""
    bottom = state.layout.eaves - state.layout.cornice
    for height, proud in ((0.12, 0.06), (0.08, 0.12), (0.1, 0.2)):
        length = side.length + 2 * corner_overrun(side, proud)
        side.box(mesh, side.length / 2, bottom + height / 2, proud / 2, (length, height, proud), "Stone")
        bottom += height


def build_reveal(mesh, side, opening):
    """The opening goes back into the wall; its sides and arched head are lined with stone."""
    build_reveal_sides(mesh, side, opening)
    build_reveal_head(mesh, side, opening)


def reveal_lining(opening):
    return "PlasterTrim" if opening.surround == "band" else "StoneDark"


def build_reveal_sides(mesh, side, opening):
    """The opening's sides through the wall and, for a window, the stone at its foot."""
    lining, depth = reveal_lining(opening), opening.reveal_depth
    mid = opening.bottom + opening.height / 2
    for s in (opening.left - 0.02, opening.right + 0.02):
        side.box(mesh, s, mid, -depth / 2, (0.04, opening.height, depth), lining)
    if opening.kind == "window":
        side.box(mesh, opening.s, opening.bottom - 0.02, -depth / 2, (opening.width + 0.04, 0.04, depth), "Stone")


def build_reveal_head(mesh, side, opening):
    """The underside of the arched head, through the wall."""
    lining, depth = reveal_lining(opening), opening.reveal_depth
    arc = opening.arc(opening.radius, 10)
    for (s0, h0, _), (s1, h1, _) in zip(arc, arc[1:]):
        mesh.poly([side.point(s0, h0, 0.0), side.point(s1, h1, 0.0), side.point(s1, h1, -depth), side.point(s0, h0, -depth)],
                  lining, side.point(opening.s, opening.centre_h, 0.0) - side.point(s0, h0, 0.0))


def build_surround(mesh, side, opening):
    """Alternating jamb stones up both sides, the arch, and (windows without a balcony) a sill on a drip course."""
    for stone in jamb_stones(opening):
        lay_stone(mesh, side, stone)
    build_arch(mesh, side, opening)
    if opening.kind == "window" and not opening.balcony:
        side.box(mesh, opening.s, opening.bottom - 0.07, 0.07, (opening.width + 0.5, 0.12, 0.14), "Stone")
        side.box(mesh, opening.s, opening.bottom - 0.16, 0.035, (opening.width + 0.38, 0.06, 0.07), "StoneDark")
        state.ledges.append(Ledge(side.index, (opening.s - opening.width / 2 - 0.25, opening.s + opening.width / 2 + 0.25),
                                  opening.bottom - 0.19))


def jamb_stones(opening):
    """The jamb stones course by course from the bottom, each course's left stone, then its right."""
    for bottom, top, width in opening.jamb_courses():
        height = top - bottom - MORTAR_JOINT
        material = stone_material(bottom)
        for edge, sign in ((opening.left, -1), (opening.right, 1)):
            s = edge + sign * width / 2
            yield DressedStone((s, bottom + MORTAR_JOINT / 2 + height / 2), (width, height, SURROUND_PROUD), material,
                               ((s, (bottom + top) / 2), (width, top - bottom, SURROUND_PROUD)))


def build_arch(mesh, side, opening):
    """Voussoirs fanned around the arch with a taller, prouder keystone in the middle."""
    for voussoir in voussoirs(opening):
        side.block(mesh, voussoir.outline, 0.0, voussoir.proud, voussoir.material)


class Voussoir:
    """One wedge of an arch: its four (s, h) corners (inner edge first), how proud it stands and its material."""

    def __init__(self, outline, proud, material, is_key):
        self.outline = outline
        self.proud = proud
        self.material = material
        self.is_key = is_key


def voussoirs(opening):
    """The arch's wedges from its left spring to its right, the keystone taller and prouder in the middle."""
    count = 9 if opening.kind == "door" else 7
    inner = opening.arc(opening.radius, count)
    outer = opening.arc(opening.radius + ARCH_THICK, count)
    gap = 0.006
    for k in range(count):
        is_key = k == count // 2
        lift = 0.1 if is_key else 0.0
        proud = SURROUND_PROUD * (1.8 if is_key else 1.0)
        (s0, h0, a0), (s1, h1, a1) = inner[k], inner[k + 1]
        (t0, g0, _), (t1, g1, _) = outer[k], outer[k + 1]
        ext = lambda s, h, a: (s + math.cos(a) * lift, h + math.sin(a) * lift)
        t0, g0 = ext(t0, g0, a0)
        t1, g1 = ext(t1, g1, a1)
        shrink = lambda p, q: (p[0] + (q[0] - p[0]) * gap * 10, p[1] + (q[1] - p[1]) * gap * 10)
        a, b = shrink((s0, h0), (s1, h1)), shrink((s1, h1), (s0, h0))
        c, d = shrink((t1, g1), (t0, g0)), shrink((t0, g0), (t1, g1))
        material = "Stone" if is_key else stone_material(opening.spring)
        yield Voussoir([a, b, c, d], proud, material, is_key)


def build_doorstep(masonry, side, opening):
    """A few worn stone blocks, each settled a little differently, instead of one slab."""
    length = opening.width + 0.7
    piece = length / DOORSTEP_BLOCKS
    for k in range(DOORSTEP_BLOCKS):
        s = opening.s - length / 2 + (k + 0.5) * piece
        height = 0.22 + state.wear_rng.uniform(-DOORSTEP_SETTLE, DOORSTEP_SETTLE)
        side.box(masonry, s, height / 2, 0.18, (piece - MORTAR_JOINT, height, 0.36), "Stone")
