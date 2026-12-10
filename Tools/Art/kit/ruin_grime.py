"""A ruin's facade grime: what a century of rain, damp, fire and iron left on its bare brick, painted into the facade
grime image (kit.grime) and read by the brick (kit.materials.Weathering.grimed) through the walls' facade UVs.

With the roof and gutters gone, rain soaks the broken wall tops and runs down below them, and below every sill and
broken pocket, darkening the brick and greening it. The walls the sun reaches least stay damp and green low down; the
brick under the ivy stays damp too. A fire blackened the brick above a few windows, and the iron bled rust.
"""
import numpy as np

from kit import state
from kit.broken_wall import FACE
from kit.grime import GRIME_PIXELS_PER_METRE, FacadeAtlas, FacadePainter, fbm, smooth_step, store_grime
from kit.mesh import BACK, FRONT, LEFT, RIGHT, sides
from kit.openings import BALCONY_SLAB
from kit.ruined_masonry import BROKEN

RUIN_GRIME_SEED = 47
GRIME_HEADROOM = 0.5  # metres of image above the eaves
WALL_OVERRUN = 0.6  # metres of each facade's image past its corners: more than any wall is thick
# Rain running down the brick: how far (metres, shortest and longest, varying along the wall) below the broken wall top,
# and below sills and broken pockets; its colour (a multiplier: darker and a little greener) and strength.
RUN_OFF_REACH = (1.2, 3.5)
LEDGE_REACH = (0.6, 2.0)
RUN_OFF_LOOK = (np.array((0.3, 0.34, 0.28)), 1.0)
LEDGE_LOOK = (np.array((0.42, 0.47, 0.38)), 0.9)
POCKET_BELOW_TOP = 0.3  # metres: up-facing broken faces this far below the wall top are pockets, not the top itself
STREAK_FADE = 1.1  # how quickly run-off fades over its reach (a power)
# Green algae low on the walls the sun reaches least: how high (metres), its colour and strength per side.
ALGAE_RISE = (0.8, 2.2)
ALGAE_COLOUR = np.array((0.74, 0.84, 0.66))
ALGAE_BY_SIDE = {FRONT: 0.35, RIGHT: 0.6, BACK: 1.0, LEFT: 0.85}
# Damp brick under the ivy: how far round a stem it reaches (metres), the depths (metres out from the wall's face; a stem
# may lie in a broken pocket) between which a stem marks the wall, and its colour.
IVY_DAMP_REACH = 0.35
IVY_AGAINST_WALL = (-0.15, 0.4)
IVY_DAMP_COLOUR = np.array((0.68, 0.74, 0.62))
# Soot above the windows of the rooms that burned: the share of windows, its rise (metres), how much wider than the
# window it spreads per metre of rise, how ragged its tongues are, and its colour.
SOOT_SHARE = 0.2
SOOT_RISE = (1.0, 1.8)
SOOT_SPREAD = 0.35
SOOT_TONGUES = (0.5, 0.12)  # metres up and across a tongue of smoke
SOOT_RAGGED = 2.0
SOOT_COLOUR = np.array((0.4, 0.4, 0.42))
# Rust bled from the iron: below a balcony's slab, and below the gutter's brackets under the eaves, where they stood.
RUST_LOOK = (np.array((0.86, 0.64, 0.46)), 1.0)
RUST_WIDTH = 0.06
RUST_REACH = (0.3, 1.1)
GUTTER_BRACKET_SPACING = 0.9
GUTTER_RUST_SHARE = 0.55
INTACT_TOP = 0.01  # metres below the eaves a wall top may be and still carry its gutter


def ruin_atlas():
    """Where each facade lies in the grime image; the walls' UVs and the painter both take it from here."""
    return FacadeAtlas(sides(), state.layout.eaves + GRIME_HEADROOM, WALL_OVERRUN)


def paint_ruin_grime(walls, ivy):
    """Paints every wall's grime. walls: side index -> (grid, ruined openings); ivy: how the ivy grew."""
    atlas = ruin_atlas()
    width, height = atlas.pixels()
    image = np.ones((height, width, 3), dtype=np.float32)
    rng = np.random.default_rng(RUIN_GRIME_SEED)
    for index in sorted(walls):
        grid, ruined = walls[index]
        x0 = int(round((atlas.offsets[index] - WALL_OVERRUN) * GRIME_PIXELS_PER_METRE))
        columns = int((grid.side.length + 2 * WALL_OVERRUN) * GRIME_PIXELS_PER_METRE)
        wall = RuinWall(FacadePainter(grid.side, (-WALL_OVERRUN, columns), height, rng), grid)
        wall.weather(ruined, ivy)
        image[:, x0:x0 + columns] *= wall.painter.colour
    store_grime(image)


class RuinWall:
    """One wall's century, painted through its facade painter."""

    def __init__(self, painter, grid):
        self.painter = painter
        self.grid = grid
        self.side = grid.side

    def weather(self, ruined, ivy):
        self.painter.mottle()
        self.painter.rising_damp(state.layout.plinth)
        self.algae()
        self.under_ivy(ivy)
        self.run_off()
        self.streak(self.fade_below(self.ledges(), LEDGE_REACH), LEDGE_LOOK)
        self.streak(self.fade_below(self.gutter_brackets(), RUST_REACH), RUST_LOOK)
        standing = [r.opening for r in ruined if r.fate != BROKEN]
        self.streak(self.fade_below(self.balcony_consoles(standing), RUST_REACH), RUST_LOOK)
        for opening in standing:
            if opening.kind == "window" and self.painter.rng.random() < SOOT_SHARE:
                self.soot_above(opening)

    def algae(self):
        painter = self.painter
        rise = ALGAE_RISE[0] + (ALGAE_RISE[1] - ALGAE_RISE[0]) * fbm((1, painter.shape[1]), 1.5, painter.rng)[0]
        patches = np.clip((fbm(painter.shape, 0.6, painter.rng) - 0.3) / 0.3, 0.0, 1.0)
        below = rise[None, :] - painter.h[:, None]
        painter.tint(smooth_step(below, 0.6) * patches * ALGAE_BY_SIDE[self.side.index], ALGAE_COLOUR)

    def under_ivy(self, ivy):
        """Keeps the brick round every stem on this wall damp: darker and greener, fading over IVY_DAMP_REACH."""
        painter = self.painter
        cover = np.zeros(painter.shape, dtype=np.float32)
        radius = int(2 * IVY_DAMP_REACH * GRIME_PIXELS_PER_METRE)
        offsets = np.arange(-radius, radius + 1) / GRIME_PIXELS_PER_METRE
        kernel = np.exp(-(offsets[:, None] ** 2 + offsets[None, :] ** 2) / IVY_DAMP_REACH ** 2)
        for row, column in self.stem_pixels(ivy):
            r0, c0 = max(0, row - radius), max(0, column - radius)
            r1, c1 = min(cover.shape[0], row + radius + 1), min(cover.shape[1], column + radius + 1)
            patch = kernel[r0 - row + radius:r1 - row + radius, c0 - column + radius:c1 - column + radius]
            cover[r0:r1, c0:c1] = np.maximum(cover[r0:r1, c0:c1], patch)
        painter.tint(cover * (0.5 + 0.5 * fbm(painter.shape, 0.4, painter.rng)), IVY_DAMP_COLOUR)

    def stem_pixels(self, ivy):
        """The (row, column) of the ivy's stem points that lie against this wall."""
        side, painter = self.side, self.painter
        for points, _, _ in ivy.stems:
            for point in points:
                offset = point - side.origin
                s = offset.dot(side.along)
                if IVY_AGAINST_WALL[0] <= offset.dot(side.outward) <= IVY_AGAINST_WALL[1] and painter.s[0] <= s <= painter.s[-1]:
                    yield int(point.z * GRIME_PIXELS_PER_METRE), int((s - painter.s0) * GRIME_PIXELS_PER_METRE)

    def run_off(self):
        """Rain soaking the broken wall top runs down the brick below it."""
        painter = self.painter
        tops = np.array([self.grid.outline.top_at(s) for s in painter.s])
        below = tops[None, :] - painter.h[:, None]
        reach = self.reach_along(RUN_OFF_REACH)
        self.streak(np.clip(1.0 - below / reach[None, :], 0.0, 1.0) ** STREAK_FADE * (below > 0), RUN_OFF_LOOK)

    def ledges(self):
        """(s0, s1, h) of everything rain runs off onto the brick below: the sills, the balconies' slabs and the
        bottoms of broken pockets in the wall's face."""
        result = [(ledge.s0, ledge.s1, ledge.h) for ledge in state.ledges if ledge.side_index == self.side.index]
        outline = self.grid.outline
        for s0, s1, h, shallow, _, is_open in self.grid.ledges:
            if shallow == FACE and not is_open and h < outline.top_at((s0 + s1) / 2) - POCKET_BELOW_TOP:
                result.append((s0, s1, h))
        return result

    def gutter_brackets(self):
        """(s0, s1, h) of the gutter brackets that bled rust, every GUTTER_BRACKET_SPACING where the top still stands."""
        layout, outline = state.layout, self.grid.outline
        h = layout.eaves - layout.cornice
        result = []
        for s in np.arange(GUTTER_BRACKET_SPACING / 2, self.side.length, GUTTER_BRACKET_SPACING):
            if outline.top_at(s) >= layout.eaves - INTACT_TOP and self.painter.rng.random() < GUTTER_RUST_SHARE:
                result.append((s - RUST_WIDTH / 2, s + RUST_WIDTH / 2, h))
        return result

    @staticmethod
    def balcony_consoles(openings):
        """(s0, s1, h) under a balcony slab's ends and middle, where its iron is fixed."""
        result = []
        for opening in openings:
            if opening.balcony:
                h = opening.bottom - BALCONY_SLAB
                for s in (opening.s - opening.width / 2, opening.s, opening.s + opening.width / 2):
                    result.append((s - RUST_WIDTH / 2, s + RUST_WIDTH / 2, h))
        return result

    def fade_below(self, sources, reach):
        """How strongly rain off each source (s0, s1, h) marks the brick: 1 just below it, fading over `reach` (metres,
        shortest and longest, varying along the wall); the strongest source counts."""
        painter = self.painter
        amount = np.zeros(painter.shape, dtype=np.float32)
        length = self.reach_along(reach)
        for s0, s1, h in sources:
            c0, c1 = (int(np.clip((s - painter.s0) * GRIME_PIXELS_PER_METRE, 0, painter.shape[1])) for s in (s0, s1))
            r0, r1 = (int(np.clip(v * GRIME_PIXELS_PER_METRE, 0, painter.shape[0])) for v in (h - reach[1], h))
            if c1 <= c0 or r1 <= r0:
                continue
            below = h - painter.h[r0:r1, None]
            fade = np.clip(1.0 - below / length[None, c0:c1], 0.0, 1.0) ** STREAK_FADE
            amount[r0:r1, c0:c1] = np.maximum(amount[r0:r1, c0:c1], fade)
        return amount

    def reach_along(self, reach):
        painter = self.painter
        return reach[0] + (reach[1] - reach[0]) * fbm((1, painter.shape[1]), 0.5, painter.rng)[0]

    def streak(self, amount, look):
        """Tints the brick by `amount` in uneven streaks: where it drips most along the wall, in fine runs down it."""
        colour, strength = look
        painter = self.painter
        along = np.clip((fbm((1, painter.shape[1]), 0.25, painter.rng)[0] - 0.4) / 0.2, 0.35, 1.0)
        drips = 0.6 + 0.4 * fbm(painter.shape, (0.5, 0.04), painter.rng)
        painter.tint(np.clip(amount * along[None, :] * drips * strength, 0.0, 1.0), colour)

    def soot_above(self, opening):
        """Smoke from a burning room blackened the brick above its window, widening as it rose."""
        painter = self.painter
        above = painter.h[:, None] - opening.top
        rise = np.clip(above / painter.rng.uniform(*SOOT_RISE), 0.0, 1.0)
        half_width = opening.width / 2 + SOOT_SPREAD * rise
        across = np.abs(painter.s[None, :] - opening.s) / half_width
        ragged = SOOT_RAGGED * (fbm(painter.shape, SOOT_TONGUES, painter.rng) - 0.5)
        amount = (above > 0) * (1.0 - rise) ** 1.5 * smooth_step(1.0 - across + ragged * (0.4 + rise), 0.4)
        painter.tint(amount, SOOT_COLOUR)

