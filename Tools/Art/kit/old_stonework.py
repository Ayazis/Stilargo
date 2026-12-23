"""Dressed blocks a century old, one by one: rounded and chipped arrises, uneven faces, now and then a corner gone, a
crack right through or a block that has settled out of line. Stone for surrounds, sills and courses; with small wear
also the bricks of an arch.

A block is laid on a Side: its outline is four (s, h) corners, counter-clockwise from the bottom left, and it stands
`proud` off the wall's face."""
import math
from dataclasses import dataclass, replace

from kit.moss import cushion

EMBED = 0.04  # how far a block reaches back into the wall so nothing floats off it
CORNERS = 4


@dataclass(frozen=True)
class Weathering:
    """What a century does to a block of one kind. Lengths in metres, shares as chances per block."""

    spacing: float = 0.085  # between outline points: as fine as the chips
    rounding: tuple = (0.006, 0.013)
    jitter: float = 0.004  # of the outline
    unevenness: float = 0.004  # of the face
    tilt: float = 0.018  # of the face, metres per metre
    proud: float = 0.009  # how much blocks stand in or out of line
    chips_per_block: tuple = (0, 2)
    chip_depth: tuple = (0.01, 0.028)
    missing_corner_share: float = 0.14
    missing_corner: tuple = (0.05, 0.1)
    sunken_share: float = 0.12
    sunken: tuple = (0.014, 0.026)  # how far it has settled back
    cracked_share: float = 0.09


STONE = Weathering()
ARCH_BRICK = Weathering(rounding=(0.004, 0.008), jitter=0.003, unevenness=0.003, tilt=0.025, chips_per_block=(0, 1),
                        chip_depth=(0.008, 0.02), missing_corner=(0.025, 0.05), cracked_share=0.08)
# The half blocks that two modules share across a joint: nothing about them may differ from module to module.
SHARED = Weathering(jitter=0.0, unevenness=0.0, tilt=0.0, proud=0.0, chips_per_block=(0, 0),
                    missing_corner_share=0.0, sunken_share=0.0, cracked_share=0.0)

CRACK_GAP = 0.007
CRACK_SLANT = 0.18  # of the width
CRACK_SHORTEST = 0.22  # narrower blocks do not split
CRACK_SLIP = (0.006, 0.014)  # how far one half has dropped and stepped back


@dataclass(frozen=True)
class Stone:
    """One block: its outline, how proud it stands, its slot. cut: the outline's edges (0 bottom, 1 right, 2 top,
    3 left) sawn flat where the block goes on in the neighbouring module."""

    outline: tuple
    proud: float
    slot: str
    cut: tuple = ()


def rectangle(stretch, heights):
    (start, end), (low, high) = stretch, heights
    return ((start, low), (end, low), (end, high), (start, high))


def lay_worn_stone(mesh, side, stone, rng, weathering=STONE):
    if rng.random() < weathering.cracked_share and _width(stone.outline) > CRACK_SHORTEST:
        for half in _split(stone, rng):
            _WornBlock(half, rng, replace(weathering, cracked_share=0.0)).lay(mesh, side)
        return
    _WornBlock(stone, rng, weathering).lay(mesh, side)


def _width(outline):
    return max(s for s, _ in outline) - min(s for s, _ in outline)


def _between(a, b, share):
    return (a[0] + (b[0] - a[0]) * share, a[1] + (b[1] - a[1]) * share)


def _split(stone, rng):
    """The two halves of a block cracked from foot to head, the second slipped a little."""
    bottom_left, bottom_right, top_right, top_left = stone.outline
    middle = rng.uniform(0.35, 0.65)
    slant = rng.uniform(-CRACK_SLANT, CRACK_SLANT)
    gap = CRACK_GAP / 2 / _width(stone.outline)
    low, high = middle - slant / 2, middle + slant / 2
    left = (bottom_left, _between(bottom_left, bottom_right, low - gap),
            _between(top_left, top_right, high - gap), top_left)
    slip = rng.uniform(*CRACK_SLIP)
    right = tuple((s, h - slip * 0.6) for s, h in (_between(bottom_left, bottom_right, low + gap), bottom_right,
                                                    top_right, _between(top_left, top_right, high + gap)))
    return (replace(stone, outline=left, cut=tuple(e for e in stone.cut if e == 3)),
            replace(stone, outline=right, proud=stone.proud - slip, cut=tuple(e for e in stone.cut if e == 1)))


class _Point:
    """A point of the outline: (s, h), the way into the block from it, and whether it lies on a sawn edge."""

    def __init__(self, at, inward, is_cut):
        self.s, self.h = at
        self.inward = inward
        self.is_cut = is_cut
        self.chip = 0.0


class _WornBlock:
    """Rings of the outline from the wall to the face: the back, the shoulder, the rounded arris and an inner ring,
    closed by a fan."""

    def __init__(self, stone, rng, weathering):
        self.stone, self.rng, self.weathering = stone, rng, weathering
        self.round = rng.uniform(*weathering.rounding)
        self.proud = stone.proud + rng.uniform(-weathering.proud, weathering.proud)
        self.tilt = (rng.uniform(-weathering.tilt, weathering.tilt), rng.uniform(-weathering.tilt, weathering.tilt))
        if rng.random() < weathering.sunken_share:
            self.proud -= rng.uniform(*weathering.sunken)
        self.centre = tuple(sum(c[k] for c in stone.outline) / CORNERS for k in range(2))
        self.points = self._outline_points()
        self._chip()

    def _outline_points(self):
        corners = self.stone.outline
        edges = [(corners[k], corners[(k + 1) % CORNERS]) for k in range(CORNERS)]
        lengths = [math.dist(*edge) for edge in edges]
        directions = [((b[0] - a[0]) / length, (b[1] - a[1]) / length) for (a, b), length in zip(edges, lengths)]
        cuts = self._corner_cuts(min(lengths))
        points = []
        for k, ((a, b), (ds, dh), length) in enumerate(zip(edges, directions, lengths)):
            inward = (-dh, ds)
            start, end = cuts[k], length - cuts[(k + 1) % CORNERS]
            count = max(1, round((end - start) / self.weathering.spacing))
            for i in range(count + 1):
                along = start + (end - start) * i / count
                points.append(_Point((a[0] + ds * along, a[1] + dh * along), inward, k in self.stone.cut))
        return self._merged(points)

    def _corner_cuts(self, shortest):
        cuts = [self.round * 1.6] * CORNERS
        if self.rng.random() < self.weathering.missing_corner_share:
            cuts[self.rng.randrange(CORNERS)] = self.rng.uniform(*self.weathering.missing_corner)
        cuts = [min(cut, shortest * 0.4) for cut in cuts]
        for k in range(CORNERS):
            # Corners on a sawn edge stay sharp, so both halves of a shared block meet.
            if k in self.stone.cut or (k - 1) % CORNERS in self.stone.cut:
                cuts[k] = 0.0
        return cuts

    @staticmethod
    def _merged(points):
        """Sharp corners give the same point twice: once, on both edges."""
        kept = []
        for point in points:
            if kept and math.dist((kept[-1].s, kept[-1].h), (point.s, point.h)) < 1e-4:
                _join(kept[-1], point)
            else:
                kept.append(point)
        if math.dist((kept[0].s, kept[0].h), (kept[-1].s, kept[-1].h)) < 1e-4:
            _join(kept[0], kept.pop())
        return kept

    def _chip(self):
        free = [i for i, point in enumerate(self.points) if not point.is_cut]
        for _ in range(self.rng.randint(*self.weathering.chips_per_block)):
            index = self.rng.choice(free)
            depth = self.rng.uniform(*self.weathering.chip_depth)
            for offset, share in ((-1, 0.35), (0, 1.0), (1, 0.35)):
                point = self.points[(index + offset) % len(self.points)]
                if not point.is_cut:
                    point.chip = max(point.chip, depth * share)

    def _face_depth(self, s, h):
        uneven = self.weathering.unevenness
        return (self.proud + (s - self.centre[0]) * self.tilt[0] + (h - self.centre[1]) * self.tilt[1]
                + self.rng.uniform(-uneven, uneven))

    def _moved(self, point, distance):
        jitter = 0.0 if point.is_cut else self.weathering.jitter
        return (point.s + point.inward[0] * distance + self.rng.uniform(-jitter, jitter),
                point.h + point.inward[1] * distance + self.rng.uniform(-jitter, jitter))

    def _rings(self, side):
        back, shoulder, arris, inner = [], [], [], []
        for point in self.points:
            back.append(side.point(point.s, point.h, -EMBED))
            s, h = self._moved(point, point.chip)
            shoulder.append(side.point(s, h, self._face_depth(s, h) - self.round - point.chip * 0.4))
            s, h = self._moved(point, point.chip + self.round)
            arris.append(side.point(s, h, self._face_depth(s, h) - point.chip * 0.6))
            share = min(0.3, self.round * 1.1 / max(math.dist((s, h), self.centre), 1e-3))
            s, h = _between((s, h), self.centre, share)
            inner.append(side.point(s, h, self._face_depth(s, h)))
        return back, shoulder, arris, inner

    def lay(self, mesh, side):
        rings = self._rings(side)
        apex = side.point(*self.centre, self._face_depth(*self.centre))
        faces = []
        for i, point in enumerate(self.points):
            j = (i + 1) % len(self.points)
            out = side.along * -point.inward[0]
            out.z -= point.inward[1]
            for (low, high), facing in zip(zip(rings, rings[1:]), (out, out + side.outward, side.outward)):
                faces.append(mesh.poly([low[i], low[j], high[j]], self.stone.slot, facing))
                faces.append(mesh.poly([low[i], high[j], high[i]], self.stone.slot, facing))
            faces.append(mesh.poly([rings[-1][i], rings[-1][j], apex], self.stone.slot, side.outward))
        mesh.weld(faces)


def _join(point, other):
    inward = (point.inward[0] + other.inward[0], point.inward[1] + other.inward[1])
    if point.inward != other.inward:
        point.inward = inward
    point.is_cut = point.is_cut or other.is_cut


# Moss on ledges ------------------------------------------------------------------------------------------------

LEDGE_MOSS_SHARE = 0.55  # of the places along a ledge
LEDGE_MOSS_PER_METRE = 5
LEDGE_MOSS_HALF_LENGTH = (0.035, 0.11)
LEDGE_MOSS_HALF_DEPTH = (0.02, 0.035)
LEDGE_MOSS_HEIGHT = (0.015, 0.032)


def moss_on_ledge(mesh, side, ledge, rng):
    """Cushions along a ledge = (start, end, height, depth off the wall's face of their middle)."""
    start, end, height, depth = ledge
    for _ in range(round((end - start) * LEDGE_MOSS_PER_METRE)):
        half_length = rng.uniform(*LEDGE_MOSS_HALF_LENGTH)
        if rng.random() > LEDGE_MOSS_SHARE or end - start < half_length * 3:
            continue
        s = rng.uniform(start + half_length * 1.3, end - half_length * 1.3)
        size = (half_length, rng.uniform(*LEDGE_MOSS_HALF_DEPTH), rng.uniform(*LEDGE_MOSS_HEIGHT))
        cushion(mesh, side.point(s, height, depth), size, rng)
