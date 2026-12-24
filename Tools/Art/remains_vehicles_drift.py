"""Soil washed up against a thing lying on the ground, and the shallow scrape it left sliding there.

The drift follows the thing's own outline near the ground: it is banked high against the +X side, low and uneven
against -X, where two lips of spoil mark the way it came."""
import math

from mathutils import Vector, noise

GRID = 0.13
FOOT_HEIGHT = 0.75  # metres: what of the thing counts as its outline on the ground
BAND = 0.3  # metres along Y over which the outline is taken
SCRAPE_LENGTH = 1.5
LIP_HEIGHT = 0.11
SHOWS = 0.02  # metres: the drift is bedded this deep, so its edge runs smoothly into the ground


def _smooth(value, low, high):
    t = min(1.0, max(0.0, (value - low) / (high - low)))
    return t * t * (3.0 - 2.0 * t)


class _Outline:
    """The least and greatest x of the thing near the ground, along y."""

    def __init__(self, mesh):
        low = [vert.co for vert in mesh.bm.verts if vert.co.z < FOOT_HEIGHT]
        self.start, self.stop = min(p.y for p in low), max(p.y for p in low)
        bands = {}
        for point in low:
            bands.setdefault(int((point.y - self.start) / BAND), []).append(point.x)
        keys = range(int((self.stop - self.start) / BAND) + 1)
        nearest = [min(bands, key=lambda b: abs(b - k)) for k in keys]
        self.low = self._smoothed([min(bands[k]) for k in nearest])
        self.high = self._smoothed([max(bands[k]) for k in nearest])

    @staticmethod
    def _smoothed(values):
        padded = [values[0], *values, values[-1]]
        return [(a + 2 * b + c) / 4 for a, b, c in zip(padded, padded[1:], padded[2:])]

    def at(self, values, y):
        place = min(len(values) - 1.0, max(0.0, (y - self.start) / BAND - 0.5))
        k = min(len(values) - 2, int(place))
        return values[k] + (values[k + 1] - values[k]) * (place - k)


class _Drift:
    def __init__(self, outline, high, low, seed):
        self.outline = outline
        self.high = high  # metres against +X
        self.low = low  # metres against -X
        self.seed = seed

    def height(self, x, y):
        outline = self.outline
        left, right = outline.at(outline.low, y), outline.at(outline.high, y)
        beyond = max(0.0, outline.start - y, y - outline.stop)
        along = 1.0 - _smooth(beyond + noise.noise(Vector((x * 2.0, y * 2.0, self.seed))) * 0.2, 0.0, 0.45)
        swell = noise.noise(Vector((y * 1.4, self.seed, 0.0)))
        crest_high = right - 0.12
        bank = self.high * (1.0 + 0.45 * swell) * (1.0 - _smooth(x - crest_high, 0.0, 0.72)) ** 1.1
        bank *= _smooth(x, left + 0.1, crest_high)
        drift = self.low * max(0.0, 1.0 + 1.6 * noise.noise(Vector((y * 1.9, self.seed + 5.0, 0.0))))
        drift *= (1.0 - _smooth(left + 0.12 - x, 0.0, 0.6)) * (1.0 - _smooth(x - left, 0.3, 0.9))
        rough = 1.0 + 0.45 * noise.noise(Vector((x * 4.5, y * 4.5, self.seed)))
        clods = 0.018 * noise.noise(Vector((x * 13.0, y * 13.0, self.seed)))
        return (max(bank, drift) + max(0.0, clods)) * along * rough + self._lips(x, y, left)

    def _lips(self, x, y, left):
        """Two ridges of spoil with a trough between, running out from under the -X side and dying away."""
        out = left - x
        if not -0.2 < out < SCRAPE_LENGTH:
            return 0.0
        fade = 1.0 - _smooth(out, SCRAPE_LENGTH * 0.35, SCRAPE_LENGTH)
        wander = noise.noise(Vector((x * 2.2, self.seed, y))) * 0.12
        ridges = sum(math.exp(-((y - centre - wander - out * 0.35) / 0.13) ** 2) for centre in (-1.25, 0.95))
        churn = max(0.0, noise.noise(Vector((x * 7.0, y * 7.0, self.seed)))) * 0.025
        between = 1.0 if -1.25 < y - out * 0.35 < 0.95 else 0.0
        return (ridges * LIP_HEIGHT + (churn + 0.038) * between) * fade


def _slot(centre, seed):
    green = noise.noise(centre * 1.7 + Vector((seed, 0.0, 0.0))) + 0.9 * noise.noise(centre * 7.3)
    return "Moss" if green > 0.55 - max(0.0, centre.z - 0.15) * 0.2 else "GardenSoil"


def drift(mesh, against, high=0.8, low=0.28, seed=12.0):
    """Lays the drift round `against` into `mesh`."""
    outline = _Outline(against)
    shape = _Drift(outline, high, low, seed)
    x_from = min(outline.low) - SCRAPE_LENGTH
    x_to = max(outline.high) + 0.8
    y_from, y_to = outline.start - 0.55, outline.stop + 0.55
    columns, rows = int((x_to - x_from) / GRID) + 1, int((y_to - y_from) / GRID) + 1
    points = {}
    for i in range(columns + 1):
        for j in range(rows + 1):
            x = x_from + (x_to - x_from) * i / columns + noise.noise(Vector((i * 0.7, j * 0.7, 1.0))) * GRID * 0.5
            y = y_from + (y_to - y_from) * j / rows + noise.noise(Vector((i * 0.7, j * 0.7, 9.0))) * GRID * 0.5
            points[i, j] = Vector((x, y, shape.height(x, y) - SHOWS))
    verts = {}
    for i in range(columns):
        for j in range(rows):
            keys = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
            if max(points[k].z for k in keys) <= 0.0:
                continue
            for k in keys:
                if k not in verts:
                    point = points[k]
                    verts[k] = mesh.bm.verts.new(point)
            centre = sum((points[k] for k in keys), Vector()) / 4
            mesh._face([verts[k] for k in keys], _slot(centre, seed), Vector((0.0, 0.0, 1.0)))
