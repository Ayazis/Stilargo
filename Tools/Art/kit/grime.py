"""A facade's painted grime (streaks below every ledge, rising damp with its tide mark, patch repairs, hairline cracks,
dirt around fallen patches): a colour multiplier image that a wall's material reads through its facade UVs
(kit.materials.FACADE_GRIME_SLOTS). Any wall finish can use it.
"""
import math

import numpy as np

from kit import state
from kit.materials import facade_grime_image
from kit.state import Ledge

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


class FacadeAtlas:
    """Lays the facades side by side in the grime image: u runs along each facade in turn, v up from the ground. overrun:
    how far (metres) a wall's finish reaches past each of its corners."""

    def __init__(self, sides, height, overrun):
        self.offsets = {}
        u = GRIME_FACADE_GAP
        for side in sides:
            self.offsets[side.index] = u + overrun
            u += side.length + 2 * overrun + GRIME_FACADE_GAP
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


def paint_facade_grime(atlas, facades, spalls_by_side, extent_of):
    """Paints every facade's grime into the grime image. facades: (side, openings) pairs; extent_of(side): the s range
    of the wall's finish on that side."""
    width, height = atlas.pixels()
    image = np.ones((height, width, 3), dtype=np.float32)
    rng = np.random.default_rng(GRIME_SEED)
    for side, holes in facades:
        if not holes:
            continue  # blind party walls have a plain render of their own
        s0, s1 = extent_of(side)
        x0 = int(round((atlas.offsets[side.index] + s0) * GRIME_PIXELS_PER_METRE))
        columns = int((s1 - s0) * GRIME_PIXELS_PER_METRE)
        facade = FacadePainter(side, (s0, columns), height, rng)
        facade.paint(holes, spalls_by_side.get(side.index, []))
        image[:, x0:x0 + columns] *= facade.colour
    store_grime(image)


def store_grime(image):
    """Writes a painted grime image (rows from the ground up, RGB multipliers) into the one the walls read."""
    height, width = image.shape[:2]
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
