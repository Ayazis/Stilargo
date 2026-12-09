"""Plastered walls: a render a few centimetres proud of the brick, fallen off in patches, with stucco trim bands, and
the facade's grime (streaks below every ledge, rising damp with its tide mark, patch repairs, hairline cracks) painted
into an image the render reads through its facade UVs.

The slim build gets the render as one flat surface around the openings; the detailed build cuts the fallen patches out
of it (showing the brick, or the render's rough core where only the top coat went) and the bake carries them over.
"""
import math
from dataclasses import dataclass

import numpy as np
from mathutils import Vector

from kit import state
from kit.masonry import build_backing
from kit.materials import facade_grime_image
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

# The grime image: pixels per metre of facade, and a margin between facades so they don't bleed into each other.
GRIME_PIXELS_PER_METRE = 48
GRIME_FACADE_GAP = 0.5
GRIME_SEED = 31
MOTTLE = 0.06  # +- brightness of the render's broad blotches
STREAK_STRENGTH = 0.38
STREAK_THRESHOLD = 0.5  # share of a ledge's length that stays clean, roughly
STREAK_LENGTH = (0.6, 2.2)  # metres a streak runs below its ledge
STREAK_COLOUR = np.array((0.8, 0.76, 0.68))
SILL_END_STREAK = 0.07  # metres wide: rain runs off a sill's ends hardest
DAMP_RISE = (0.3, 0.85)  # metres above the plinth the damp reaches
DAMP_COLOUR = np.array((0.82, 0.8, 0.76))
TIDE_LINE = 0.06  # metres: the darker band where the damp stops
TIDE_COLOUR = np.array((0.7, 0.68, 0.63))
SALT_HALO = 0.05
SALT_COLOUR = np.array((1.05, 1.05, 1.04))
EAVES_SOOT = (0.6, 0.15)  # metres below the cornice, darkening at the top
REPAIRS_PER_FACADE = (1, 3)
REPAIR_COLOURS = (np.array((1.05, 1.04, 1.02)), np.array((0.92, 0.93, 0.95)))
CRACK_LENGTH = (0.3, 1.0)
CRACK_DARKNESS = 0.55
CRACKED_OPENING_SHARE = 0.35
SPALL_RING = (0.12, 0.88)  # metres around a patch, and how dark the render there is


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


class FacadeAtlas:
    """Lays the facades side by side in the grime image: u runs along each facade in turn, v up from the ground."""

    def __init__(self, sides, height):
        self.offsets = {}
        u = GRIME_FACADE_GAP
        for side in sides:
            self.offsets[side.index] = u + PLASTER_THICKNESS
            u += side.length + 2 * PLASTER_THICKNESS + GRIME_FACADE_GAP
        self.width = u
        self.height = height

    def uv(self, side, s, h):
        return (self.offsets[side.index] + s) / self.width, h / self.height

    def uv_of(self, side):
        """uv(position) for points on this facade."""
        def at(co):
            offset = co - side.origin
            return self.uv(side, offset.dot(side.along), offset.z)
        return at

    def pixels(self):
        return int(self.width * GRIME_PIXELS_PER_METRE), int(self.height * GRIME_PIXELS_PER_METRE)


def facade_atlas(sides):
    layout = state.layout
    tallest = max([layout.eaves] + [h for side in sides for _, h in gable_outline(side)])
    return FacadeAtlas(sides, tallest + 0.5)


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


# ---------------------------------------------------------------- grime

def paint_facade_grime(atlas, facades, spalls_by_side):
    """Paints every facade's grime into the render's grime image. facades: (side, openings) pairs."""
    width, height = atlas.pixels()
    image = np.ones((height, width, 3), dtype=np.float32)
    rng = np.random.default_rng(GRIME_SEED)
    for side, holes in facades:
        if not holes:
            continue  # blind party walls have a plain render of their own
        s0, s1 = render_extent(side)
        x0 = int(round((atlas.offsets[side.index] + s0) * GRIME_PIXELS_PER_METRE))
        columns = int((s1 - s0) * GRIME_PIXELS_PER_METRE)
        facade = FacadePainter(side, (s0, columns), height, rng)
        facade.paint(holes, spalls_by_side.get(side.index, []))
        image[:, x0:x0 + columns] *= facade.colour
    grime = facade_grime_image()
    grime.scale(width, height)
    rgba = np.concatenate([image, np.ones((height, width, 1), dtype=np.float32)], axis=-1)
    grime.pixels.foreach_set(rgba.ravel())
    print(f"Painted facade grime {width}x{height}")


class FacadePainter:
    """One facade's grime, a colour multiplier per pixel; row 0 is the ground."""

    def __init__(self, side, extent, rows, rng):
        self.side = side
        self.s0, columns = extent
        self.rng = rng
        self.colour = np.ones((rows, columns, 3), dtype=np.float32)
        self.s = self.s0 + (np.arange(columns) + 0.5) / GRIME_PIXELS_PER_METRE
        self.h = (np.arange(rows) + 0.5) / GRIME_PIXELS_PER_METRE

    @property
    def shape(self):
        return self.colour.shape[:2]

    def paint(self, holes, spalls):
        layout = state.layout
        self.mottle()
        for _ in range(int(self.rng.integers(REPAIRS_PER_FACADE[0], REPAIRS_PER_FACADE[1] + 1))):
            self.repair()
        self.rising_damp(layout.plinth)
        for ledge in state.ledges:
            if ledge.side_index == self.side.index:
                self.streaks(ledge)
        self.streaks(Ledge(self.side.index, (self.s[0], self.s[-1]), layout.eaves - layout.cornice), soot=True)
        for spall in spalls:
            self.spall_ring(spall)
        for opening in holes:
            if self.rng.random() < CRACKED_OPENING_SHARE:
                self.crack_from(opening)

    def tint(self, amount, colour):
        """Blends the facade towards `colour` (a multiplier) by amount (per pixel, 0-1)."""
        self.colour *= 1.0 + amount[..., None] * (colour - 1.0)

    def mottle(self):
        noise = fbm(self.shape, 1.5, self.rng) * 2.0 - 1.0
        self.colour *= (1.0 + MOTTLE * noise)[..., None]

    def repair(self):
        rows, columns = self.shape
        w, h = self.rng.uniform(0.6, 2.0), self.rng.uniform(0.4, 1.5)
        s = self.rng.uniform(self.s[0], self.s[-1] - w)
        bottom = self.rng.uniform(state.layout.plinth, state.layout.eaves - h)
        edge = fbm(self.shape, 0.25, self.rng) * 0.3
        inside_s = smooth_step(self.s[None, :] - s, edge) * smooth_step(s + w - self.s[None, :], edge)
        inside_h = smooth_step(self.h[:, None] - bottom, edge) * smooth_step(bottom + h - self.h[:, None], edge)
        self.tint(inside_s * inside_h, REPAIR_COLOURS[int(self.rng.integers(len(REPAIR_COLOURS)))])

    def rising_damp(self, plinth):
        along = fbm((1, self.shape[1]), 1.2, self.rng)[0]
        top = plinth + DAMP_RISE[0] + (DAMP_RISE[1] - DAMP_RISE[0]) * along
        below = top[None, :] - self.h[:, None]  # metres below the damp's top edge
        self.tint(np.clip(below / 0.15, 0.0, 1.0), DAMP_COLOUR)
        self.tint(np.exp(-((below - TIDE_LINE / 2) / (TIDE_LINE / 2)) ** 2), TIDE_COLOUR)
        self.tint(np.exp(-((below + SALT_HALO) / SALT_HALO) ** 2) * 0.6, SALT_COLOUR)

    def streaks(self, ledge, soot=False):
        """Dark streaks running down from a ledge, uneven along it, strongest off its ends."""
        columns = (self.s >= ledge.s0) & (self.s <= ledge.s1)
        if not columns.any():
            return
        # A few soft streaks where the ledge drips most (broad and fine noise along it), not a comb of lines.
        along = 0.6 * fbm((1, self.shape[1]), 0.3, self.rng)[0] + 0.4 * fbm((1, self.shape[1]), 0.06, self.rng)[0]
        reach = STREAK_LENGTH[0] + (STREAK_LENGTH[1] - STREAK_LENGTH[0]) * fbm((1, self.shape[1]), 0.5, self.rng)[0]
        weight = np.clip((along - STREAK_THRESHOLD) / 0.25, 0.0, 1.0) * 0.8 + 0.1
        ends = np.maximum(np.exp(-((self.s - ledge.s0) / SILL_END_STREAK) ** 2),
                          np.exp(-((self.s - ledge.s1) / SILL_END_STREAK) ** 2))
        weight = np.where(columns, np.maximum(weight, ends * 1.3), 0.0)
        below = ledge.h - self.h[:, None]
        fade = np.clip(1.0 - below / reach[None, :], 0.0, 1.0) ** 1.6 * (below > 0)
        drips = 0.7 + 0.3 * fbm(self.shape, (0.4, 0.03), self.rng)
        strength = STREAK_STRENGTH * (0.6 if soot else 1.0)
        self.tint(np.clip(weight[None, :] * fade * drips * strength / (1.0 - STREAK_COLOUR.mean()), 0.0, 1.0),
                  STREAK_COLOUR)
        if soot:
            depth, darkening = EAVES_SOOT
            self.tint(np.clip(1.0 - below / depth, 0.0, 1.0) * (below > 0) * darkening / 0.3, np.array((0.7, 0.7, 0.7)))

    def spall_ring(self, spall):
        """The render around a fallen patch is dirtier: water gets in behind it there."""
        (cs, ch), (left, bottom, right, top) = spall.centre, spall.bounds
        rs, rh = (right - left) / 2 + SPALL_RING[0], (top - bottom) / 2 + SPALL_RING[0]
        distance = np.sqrt(((self.s[None, :] - cs) / rs) ** 2 + ((self.h[:, None] - ch) / rh) ** 2)
        self.tint(np.clip((1.0 - distance) / 0.3, 0.0, 1.0), np.full(3, SPALL_RING[1]))

    def crack_from(self, opening):
        """A hairline crack running from one of the opening's corners up or down and away from it, as walls settle."""
        sign = 1 if self.rng.random() < 0.5 else -1
        up = self.rng.random() < 0.6
        s = opening.s + sign * opening.width / 2
        h = opening.top if up else opening.bottom
        angle = math.radians(self.rng.uniform(35, 65))
        direction = np.array((sign * math.cos(angle), math.sin(angle) if up else -math.sin(angle)))
        length = self.rng.uniform(*CRACK_LENGTH)
        step = 1.0 / GRIME_PIXELS_PER_METRE
        point = np.array((s, h)) + direction * 0.2
        rows, columns = self.shape
        for _ in range(int(length / step)):
            direction = rotate(direction, self.rng.normal(0.0, 0.12))
            point = point + direction * step
            column, row = int((point[0] - self.s0) / step), int(point[1] / step)
            if 0 <= row < rows and 0 <= column < columns:
                self.colour[row, column] *= CRACK_DARKNESS


def rotate(vector, angle):
    c, s = math.cos(angle), math.sin(angle)
    return np.array((c * vector[0] - s * vector[1], s * vector[0] + c * vector[1]))


def smooth_step(x, width):
    """0 below 0, 1 above `width` (metres, or an array of them), smooth between."""
    t = np.clip(x / np.maximum(width, 1e-3), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def fbm(shape, cell_metres, rng, octaves=4):
    """Fractal value noise (0-1) over `shape` pixels with features of about cell_metres (one size, or (up, along))."""
    cell_h, cell_w = cell_metres if isinstance(cell_metres, tuple) else (cell_metres, cell_metres)
    total, amplitude, weight = np.zeros(shape, dtype=np.float32), 1.0, 0.0
    for _ in range(octaves):
        total += amplitude * value_noise(shape, (cell_h, cell_w), rng)
        weight += amplitude
        amplitude *= 0.5
        cell_h, cell_w = cell_h / 2, cell_w / 2
    return total / weight


def value_noise(shape, cell_metres, rng):
    rows, columns = shape
    cell_h = max(1.0, cell_metres[0] * GRIME_PIXELS_PER_METRE)
    cell_w = max(1.0, cell_metres[1] * GRIME_PIXELS_PER_METRE)
    grid = rng.random((int(rows / cell_h) + 2, int(columns / cell_w) + 2))
    y, x = np.arange(rows) / cell_h, np.arange(columns) / cell_w
    y0, x0 = y.astype(int), x.astype(int)
    fy, fx = (y - y0)[:, None], (x - x0)[None, :]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    a, b = grid[y0][:, x0], grid[y0][:, x0 + 1]
    c, d = grid[y0 + 1][:, x0], grid[y0 + 1][:, x0 + 1]
    return a * (1 - fx) * (1 - fy) + b * fx * (1 - fy) + c * (1 - fx) * fy + d * fx * fy
