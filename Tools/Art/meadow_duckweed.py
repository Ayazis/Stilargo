"""The tileable duckweed set for the canal: rafts of tiny fronds with ragged holes, in the colours of a top-down
photo (commons_duckweed, public domain). The fronds are stamped procedurally, wrapping round the edges, because the
photo itself does not tile.

Writes Assets/_Project/Art/Textures/duckweed/duckweed_{albedo,normal,mask}.png.
"""
import math
from pathlib import Path

import numpy as np

import card_atlas as atlas
from meadow_atlas import LUMINANCE_WEIGHTS, load_pixels

NAME = "duckweed"
PHOTO = Path("Tools/Art/Sources/commons_duckweed/commons_duckweed.jpg").resolve()
SIZE = 1024
MEAN_LUMINANCE = 0.145  # linear, of the fronds; the plan asks for 0.12-0.18
SMOOTHNESS = 0.45  # wet, waxy leaflets
FROND_SPACING = 8  # texels between the jittered fronds
FROND_RADIUS = (4.0, 7.0)  # texels, along the frond
FROND_ROUNDNESS = (0.65, 0.85)  # width over length
# (noise cells per tile, weight): large rafts, then the ragged holes and edges inside them.
NOISE_OCTAVES = ((3, 1.0), (7, 0.55), (17, 0.3), (41, 0.15))
COVERAGE = 0.68  # share of candidate fronds that grow
STRAY_SHARE = 0.012  # single fronds drifting in open water
NORMAL_STRENGTH = 2.0
DILATE_STEPS = 12

rng = np.random.default_rng(7)


def frond_colours():
    """sRGB colours of the fronds in the photo: its bright, green-dominated pixels."""
    pixels = load_pixels(PHOTO)[..., :3].reshape(-1, 3)
    green = (pixels[:, 1] > 0.38) & (pixels[:, 1] > pixels[:, 2] * 1.35) & (pixels[:, 0] < pixels[:, 1] * 1.08)
    if green.sum() < 1000:
        raise RuntimeError("Found no duckweed in the photo")
    return pixels[green]


def periodic_noise(cells):
    """Smooth value noise that wraps round the tile."""
    lattice = rng.random((cells, cells))
    t = np.arange(SIZE) * cells / SIZE
    low = t.astype(int)
    f = t - low
    f = f * f * (3 - 2 * f)
    high = (low + 1) % cells
    rows = lattice[low] * (1 - f[:, None]) + lattice[high] * f[:, None]
    return rows[:, low] * (1 - f) + rows[:, high] * f


def raft_density():
    return sum(weight * periodic_noise(cells) for cells, weight in NOISE_OCTAVES)


def frond_sites():
    """Centres of the fronds that grow: a jittered grid thinned to the rafts, plus a few strays."""
    steps = SIZE // FROND_SPACING
    grid = (np.indices((steps, steps)).reshape(2, -1).T + rng.random((steps * steps, 2))) * FROND_SPACING
    density = raft_density()
    at_site = density[grid[:, 1].astype(int) % SIZE, grid[:, 0].astype(int) % SIZE]
    grows = at_site > np.quantile(at_site, 1 - COVERAGE)
    grows |= rng.random(len(grid)) < STRAY_SHARE
    return rng.permutation(grid[grows])


class Raft:
    def __init__(self):
        self.colour = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
        self.alpha = np.zeros((SIZE, SIZE), dtype=np.float32)
        self.height = np.zeros((SIZE, SIZE), dtype=np.float32)

    def stamp(self, centre, radius, angle, colour):
        """One domed oval frond over whatever lies below."""
        reach = int(math.ceil(radius)) + 1
        xs = np.arange(int(centre[0]) - reach, int(centre[0]) + reach + 1)
        ys = np.arange(int(centre[1]) - reach, int(centre[1]) + reach + 1)
        dx, dy = xs[None, :] - centre[0], ys[:, None] - centre[1]
        along = dx * math.cos(angle) + dy * math.sin(angle)
        across = dy * math.cos(angle) - dx * math.sin(angle)
        q = np.hypot(along / radius, across / (radius * rng.uniform(*FROND_ROUNDNESS)))
        cover = np.clip((1.0 - q) * radius * 0.8 + 0.5, 0.0, 1.0).astype(np.float32)
        dome = np.sqrt(np.clip(1.0 - q * q, 0.0, 1.0))
        shade = 0.78 + 0.28 * dome - 0.1 * np.exp(-(across / (0.14 * radius)) ** 2)  # darker rim and midline
        window = np.ix_(ys % SIZE, xs % SIZE)
        self.colour[window] += cover[..., None] * (colour * shade[..., None] - self.colour[window])
        self.alpha[window] += cover * (1 - self.alpha[window])
        self.height[window] += cover * (dome * radius * 0.5 + 1.0 - self.height[window])


def grow_raft():
    colours = frond_colours()
    raft = Raft()
    age = periodic_noise(5)  # whole patches of a raft are yellower or darker than their neighbours
    for centre in frond_sites():
        patch = age[int(centre[1]) % SIZE, int(centre[0]) % SIZE] - 0.5
        warmth = np.array((1 + 0.25 * patch, 1 + 0.08 * patch, 1.0))
        colour = colours[rng.integers(len(colours))] * rng.uniform(0.82, 1.1) * warmth
        raft.stamp(centre, rng.uniform(*FROND_RADIUS), rng.uniform(0, math.tau), colour)
    return raft


def srgb_to_linear(c):
    return np.where(c <= 0.04045, c / 12.92, np.power((c + 0.055) / 1.055, 2.4))


def toned(colour, visible):
    """sRGB colours scaled so the visible fronds average MEAN_LUMINANCE in linear light."""
    linear = srgb_to_linear(np.clip(colour, 0, 1))
    linear *= MEAN_LUMINANCE / float((linear[visible] @ LUMINANCE_WEIGHTS).mean())
    return atlas.linear_to_srgb(np.clip(linear, 0, 1)).astype(np.float32)


def normal_map(height):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * NORMAL_STRENGTH
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * NORMAL_STRENGTH
    normal = np.dstack([-dx, -dy, np.ones_like(height)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    return (normal * 0.5 + 0.5).astype(np.float32)


def write_duckweed():
    """Returns (folder, mean linear luminance of the visible texels, coverage)."""
    raft = grow_raft()
    visible = raft.alpha > 0.5
    albedo = toned(raft.colour / np.maximum(raft.alpha, 1e-4)[..., None], visible)
    albedo = atlas.dilate(albedo, raft.alpha, DILATE_STEPS)
    folder = atlas.output_folder(NAME)
    folder.mkdir(parents=True, exist_ok=True)
    atlas.save_png(np.dstack([albedo, raft.alpha]), folder / f"{NAME}_albedo.png")
    atlas.save_png(np.dstack([normal_map(raft.height), np.ones_like(raft.alpha)]), folder / f"{NAME}_normal.png")
    occlusion = np.where(visible, np.clip(0.75 + raft.height / 16.0, 0, 1), 1.0).astype(np.float32)
    atlas.save_mask(occlusion, SMOOTHNESS, folder / f"{NAME}_mask.png")
    luminance = float((srgb_to_linear(albedo[visible]) @ LUMINANCE_WEIGHTS).mean())
    return folder, luminance, float(visible.mean())
