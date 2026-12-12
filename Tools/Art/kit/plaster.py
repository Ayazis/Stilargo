"""Plastered walls: a render a few centimetres proud of the brick, fallen off in patches, with stucco trim bands, and
the facade's grime painted into an image the render reads through its facade UVs (kit.grime).

The slim build gets the render as one flat surface around the openings; the detailed build cuts the fallen patches out
of it (showing the brick, or the render's rough core where only the top coat went) and the bake carries them over.
"""
import math
from dataclasses import dataclass

from mathutils import Vector

from kit import state
from kit.grime import FacadeAtlas
from kit.masonry import build_backing
from kit.mesh import BACK, FRONT
from kit.roof import gable_outline
from kit.state import Ledge

PLASTER_THICKNESS = 0.025
# Fallen patches: about this many per metre of facade with openings, each this wide (metres) and this much taller or
# wider than round; most low on the wall, where rising damp blows the render off.
SPALLS_PER_METRE = 0.9
SPALL_SIZE = (0.18, 0.75)
SPALL_ASPECT = (0.55, 1.5)
SPALL_LOW_SHARE = 0.5
SPALL_LOW_BAND = 1.3  # metres above the plinth
SPALL_POINTS = 28
SPALL_WOBBLE = (0.2, 0.13, 0.08, 0.05)  # amplitude of the outline's waves, from broad to fine
SPALL_JITTER = 0.06
SPALL_CLEARANCE = 0.12  # between patches, and from the trim around openings
SPALL_EDGE_MARGIN = 0.1  # from the render's own edges
SPALL_ATTEMPTS = 40
SHALLOW_SPALL_SHARE = 0.35  # only the top coat gone: the rough core shows instead of brick
SHALLOW_SPALL_DEPTH = 0.4  # share of the render's thickness left on a shallow patch
OPENING_KEEP_OUT = 0.22  # patches stay this far from an opening's edge (its trim and sill are in the way)
# Stucco trim around openings: a flat band this wide and proud of the render, and a sill.
BAND_WIDTH = 0.14
BAND_PROUD = 0.035
BAND_ARCH_SEGMENTS = 8
STRING_COURSE = (0.16, 0.05)  # height, proud of the render



@dataclass(frozen=True)
class PlasterDamage:
    """How badly a building's render has come off: patches per metre of facade, their size range (metres across),
    the share low on the wall, how far (metres) above the plinth "low" reaches, and how far they keep from the
    facade's ends (wider where quoins stand)."""

    per_metre: float = SPALLS_PER_METRE
    size: tuple = SPALL_SIZE
    low_share: float = SPALL_LOW_SHARE
    low_band: float = SPALL_LOW_BAND
    edge_margin: float = SPALL_EDGE_MARGIN


DEFAULT_DAMAGE = PlasterDamage()


class Spall:
    """A patch where the render has fallen off: its outline (s, h), centre, and whether only the top coat went."""

    def __init__(self, outline, centre, is_shallow):
        self.outline = outline
        self.centre = centre
        self.is_shallow = is_shallow

    @property
    def bounds(self):
        ss = [s for s, _ in self.outline]
        hs = [h for _, h in self.outline]
        return min(ss), min(hs), max(ss), max(hs)


def facade_atlas(sides):
    layout = state.layout
    tallest = max([layout.eaves] + [h for side in sides for _, h in gable_outline(side)])
    return FacadeAtlas(sides, tallest + 0.5, PLASTER_THICKNESS)


def render_extent(side):
    """The render's s range: front and back run on over the side walls' render, so the corners close."""
    overrun = PLASTER_THICKNESS if side.index in (FRONT, BACK) else 0.0
    return -overrun, side.length + overrun


def build_plastered_wall(mesh, side, holes, atlas, damage=DEFAULT_DAMAGE):
    """The wall: brick (detailed build only, where patches show it), the render over it with its fallen patches
    (`damage`), and the patches' broken edges. Returns the patches."""
    spalls = place_spalls(side, holes, damage) if state.fidelity.has_plaster_damage else []
    if state.fidelity.has_plaster_damage:
        build_backing(mesh, side, holes)
    outline = render_outline(side, holes)
    loops = [outline] + [opening_hole(o) for o in holes if o.bottom > state.layout.plinth] + [sp.outline for sp in spalls]
    faces = mesh.fill([[side.point(s, h, PLASTER_THICKNESS) for s, h in loop] for loop in loops], "Plaster",
                      side.outward)
    mesh.set_uvs(faces, atlas.uv_of(side))
    for spall in spalls:
        build_spall(mesh, side, spall)
    return spalls


def build_party_wall(mesh, side):
    """A side wall its neighbours hide: plain render from the ground to the eaves (and the gable), left out of the
    bake (kit.build.UNBAKED_SLOTS) so the baked sheet spends no pixels on it."""
    layout = state.layout
    outline = [(0.0, 0.0), (side.length, 0.0), (side.length, layout.eaves), *gable_outline(side), (0.0, layout.eaves)]
    mesh.fill([[side.point(s, h, PLASTER_THICKNESS) for s, h in outline]], "PartyWall", side.outward)


def render_outline(side, holes):
    """The render's outline (s, h), counter-clockwise: from the plinth up to the eaves (and the gable), with a notch for
    every opening that reaches below the plinth (doors), so the outline never crosses a hole."""
    layout = state.layout
    s0, s1 = render_extent(side)
    bottom = [(s0, layout.plinth)]
    for door in sorted((o for o in holes if o.bottom <= layout.plinth), key=lambda o: o.s):
        bottom.append((door.left, layout.plinth))
        bottom += [(s, h) for s, h, _ in door.arc(door.radius, 10)]
        bottom.append((door.right, layout.plinth))
    top = [(s1, layout.plinth), (s1, layout.eaves)] + gable_outline(side) + [(s0, layout.eaves)]
    return bottom + top


def opening_hole(opening):
    """A window's outline (s, h), clockwise like every hole: sill, then over the arched head."""
    arc = opening.arc(opening.radius, 10)
    return [(opening.left, opening.bottom), (opening.right, opening.bottom)] + [(s, h) for s, h, _ in reversed(arc)]


def place_spalls(side, holes, damage):
    """Fallen patches on a facade with openings (none on the blind party walls), clear of the openings, the render's
    edges and each other."""
    if not holes:
        return []
    rng = state.plaster_rng
    layout = state.layout
    s_min, s_max = render_extent(side)
    field = (s_min + damage.edge_margin, layout.plinth + SPALL_EDGE_MARGIN,
             s_max - damage.edge_margin, layout.eaves - layout.cornice - SPALL_EDGE_MARGIN)
    keep_out = [(o.left - OPENING_KEEP_OUT, o.bottom - OPENING_KEEP_OUT, o.right + OPENING_KEEP_OUT,
                 o.top + OPENING_KEEP_OUT) for o in holes]
    spalls = []
    for _ in range(round(side.length * damage.per_metre)):
        for _ in range(SPALL_ATTEMPTS):
            spall = random_spall(rng, field, damage)
            box = spall.bounds
            if inside(box, field) and not any(overlaps(box, other, SPALL_CLEARANCE) for other in keep_out) and \
                    not any(overlaps(box, other.bounds, SPALL_CLEARANCE) for other in spalls):
                spalls.append(spall)
                break
    return spalls


def random_spall(rng, field, damage):
    s_min, h_min, s_max, h_max = field
    size = rng.uniform(*damage.size)
    aspect = rng.uniform(*SPALL_ASPECT)
    rs, rh = size / 2, size / 2 * aspect
    s = rng.uniform(s_min + rs, s_max - rs)
    if rng.random() < damage.low_share:
        h = rng.uniform(h_min + rh, min(h_max, h_min + damage.low_band))
    else:
        h = rng.uniform(h_min + rh, h_max - rh)
    phases = [rng.uniform(0, math.tau) for _ in SPALL_WOBBLE]
    outline = []
    for k in range(SPALL_POINTS):
        # Clockwise, as a hole in the render.
        angle = -math.tau * k / SPALL_POINTS
        radius = 1.0 + sum(a * math.sin((i + 2) * angle + p) for i, (a, p) in enumerate(zip(SPALL_WOBBLE, phases)))
        radius = max(0.4, radius + rng.uniform(-SPALL_JITTER, SPALL_JITTER))
        outline.append((s + rs * radius * math.cos(angle), h + rh * radius * math.sin(angle)))
    return Spall(outline, (s, h), rng.random() < SHALLOW_SPALL_SHARE)


def inside(box, field):
    return box[0] >= field[0] and box[1] >= field[1] and box[2] <= field[2] and box[3] <= field[3]


def overlaps(a, b, gap):
    return a[0] < b[2] + gap and b[0] < a[2] + gap and a[1] < b[3] + gap and b[1] < a[3] + gap


def build_spall(mesh, side, spall):
    """The patch's broken edge down to the brick, or, where only the top coat went, to the rough core left on it."""
    floor = PLASTER_THICKNESS * SHALLOW_SPALL_DEPTH if spall.is_shallow else 0.0
    centre = side.point(*spall.centre, 0.0)
    loop = spall.outline
    for (s0, h0), (s1, h1) in zip(loop, loop[1:] + loop[:1]):
        mid = side.point((s0 + s1) / 2, (h0 + h1) / 2, 0.0)
        mesh.poly([side.point(s0, h0, PLASTER_THICKNESS), side.point(s1, h1, PLASTER_THICKNESS),
                   side.point(s1, h1, floor), side.point(s0, h0, floor)], "PlasterCore", centre - mid)
    if spall.is_shallow:
        mesh.poly([side.point(s, h, floor) for s, h in loop], "PlasterCore", side.outward)


def build_band_surround(mesh, side, opening):
    """Trim around an opening: flat bands up the jambs and round the arched head, in stucco (surround "band") or
    stone (an architrave, surround "architrave"), and a stone sill under a window. Its ledges drip onto the render
    below (Ledge)."""
    trim = "Stone" if opening.surround == "architrave" else "PlasterTrim"
    proud = PLASTER_THICKNESS + BAND_PROUD
    for edge, sign in ((opening.left, -1), (opening.right, 1)):
        side.box(mesh, edge + sign * BAND_WIDTH / 2, (opening.bottom + opening.spring) / 2, proud / 2,
                 (BAND_WIDTH, opening.spring - opening.bottom, proud), trim)
    inner = opening.arc(opening.radius, BAND_ARCH_SEGMENTS)
    outer = opening.arc(opening.radius + BAND_WIDTH, BAND_ARCH_SEGMENTS)
    for (s0, h0, _), (s1, h1, _), (t1, g1, _), (t0, g0, _) in zip(inner, inner[1:], outer[1:], outer):
        side.block(mesh, [(s0, h0), (s1, h1), (t1, g1), (t0, g0)], 0.0, proud, trim)
    side.box(mesh, opening.s, opening.top + BAND_WIDTH * 0.7, proud * 0.75, (0.12, 0.2, proud * 1.5), trim)
    if opening.kind == "door":
        return
    sill_width = opening.width + 2 * BAND_WIDTH + 0.1
    side.box(mesh, opening.s, opening.bottom - 0.05, 0.065, (sill_width, 0.1, 0.13), "Stone")
    state.ledges.append(Ledge(side.index, (opening.s - sill_width / 2, opening.s + sill_width / 2), opening.bottom - 0.1))


def build_string_course(mesh, side, h):
    """A plain trim band along the whole facade at height h, the line between two storeys."""
    height, proud = STRING_COURSE
    s0, s1 = render_extent(side)
    side.box(mesh, (s0 + s1) / 2, h, (PLASTER_THICKNESS + proud) / 2, (s1 - s0, height, PLASTER_THICKNESS + proud),
             "PlasterTrim")
    state.ledges.append(Ledge(side.index, (s0, s1), h - height / 2))
