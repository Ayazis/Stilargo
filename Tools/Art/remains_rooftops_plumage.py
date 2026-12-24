"""The painted sheets of the crows and pigeons, one each, laid out as remains_rooftops_birds maps them."""
import functools

import numpy as np

from canal_kit import TEXTURE_ROOT
from kit.aged_scan import show_sheet
from kit.remains_slots import register_scan_slot
from kit.scan_sheets import smooth_step, write
from remains_rooftops_birds import BILL, BODY, COVERT, EYE, FEATHERS, LEG

SIZE = 1024


def _noise(shape, cell, seed):
    """Soft value noise over a texel grid with features `cell` texels across."""
    height, width = shape
    rng = np.random.default_rng(seed)
    grid = rng.random((int(height / cell) + 3, int(width / cell) + 3)).astype(np.float32)
    y, x = np.arange(height) / cell, np.arange(width) / cell
    iy, ix = y.astype(int), x.astype(int)
    fy, fx = (y - iy)[:, None], (x - ix)[None, :]
    low = grid[iy][:, ix] * (1 - fx) + grid[iy][:, ix + 1] * fx
    high = grid[iy + 1][:, ix] * (1 - fx) + grid[iy + 1][:, ix + 1] * fx
    return low * (1 - fy) + high * fy


class _Canvas:
    def __init__(self):
        self.colour = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
        self.height = np.zeros((SIZE, SIZE), dtype=np.float32)
        self.smooth = np.full((SIZE, SIZE), 0.3, dtype=np.float32)

    def window(self, region):
        """(rows, columns) of a UV rectangle, and its own u and v in 0..1 per texel."""
        rows = slice(int(region.v0 * SIZE), int(region.v1 * SIZE))
        columns = slice(int(region.u0 * SIZE), int(region.u1 * SIZE))
        v, u = np.mgrid[rows, columns].astype(np.float32)
        u = (u / SIZE - region.u0) / (region.u1 - region.u0)
        v = (v / SIZE - region.v0) / (region.v1 - region.v0)
        return (rows, columns), u, v

    def fill(self, window, colour, smooth):
        self.colour[window] = colour
        self.smooth[window] = smooth


def _blend(colour, weight, target):
    colour += (np.asarray(target, dtype=np.float32) - colour) * np.clip(weight, 0.0, 1.0)[..., None]


def _scallops(u, v, columns, rows):
    """Overlapping contour feathers: returns how near each texel is to a feather's free edge, and a per-feather
    random value."""
    y = v * rows
    row = np.floor(y)
    x = u * columns + 0.5 * (row % 2)
    column = np.floor(x)
    fx, fy = x - column - 0.5, y - row - 0.5
    reach = np.sqrt((fx * 1.5) ** 2 + (fy * 1.0) ** 2)
    edge = smooth_step(reach + fx * 0.6, 0.34, 0.62)
    chance = np.modf(np.sin(column * 12.9898 + row * 78.233) * 43758.5453)[0]
    return edge, np.abs(chance)


def _feather_field(canvas, window, u, v, columns, rows, base, edge_colour, variation, contrast=0.5):
    edge, chance = _scallops(u, v, columns, rows)
    colour = np.empty(u.shape + (3,), dtype=np.float32)
    colour[:] = base
    colour *= (1.0 + (chance - 0.5) * variation)[..., None]
    u_warp = (_noise(u.shape, 11.0, 3) - 0.5) * 0.5
    _blend(colour, edge * contrast * (1.0 + u_warp * 2.0), edge_colour)
    canvas.colour[window] = colour
    canvas.height[window] = (1.0 - edge) * 0.8 + _noise(u.shape, 3.0, 5) * 0.2


def _flight_feathers(canvas, base, edge_colour, tip_colour, smooth, barred=()):
    for index, region in enumerate(FEATHERS):
        window, u, v = canvas.window(region)
        across = np.abs(v - 0.5) * 2.0
        colour = np.empty(u.shape + (3,), dtype=np.float32)
        colour[:] = base
        colour *= (0.9 + 0.12 * index / len(FEATHERS))
        barbs = np.sin((u * 46.0 - across * 7.0) * np.pi) * _noise(u.shape, 5.0, 11 + index)
        colour += (barbs * 0.022)[..., None]
        _blend(colour, smooth_step(across, 0.55, 0.95) * 0.8, edge_colour)
        _blend(colour, (1.0 - smooth_step(across, 0.03, 0.1)) * (1.0 - u) * 0.7, edge_colour)
        _blend(colour, smooth_step(u, 0.6, 0.92) * 0.85, tip_colour)
        if index in barred:
            _blend(colour, 1.0 - smooth_step(np.abs(u - 0.26), 0.07, 0.11), (0.13, 0.135, 0.16))
        canvas.fill(window, colour, smooth)
        canvas.height[window] = barbs * 0.25 + (1.0 - across) * 0.5


def _eye(canvas, iris, pupil_radius, iris_radius, ring):
    window, u, v = canvas.window(EYE)
    radius = np.sqrt((u - 0.5) ** 2 + (v - 0.5) ** 2) * 2.0
    colour = np.empty(u.shape + (3,), dtype=np.float32)
    colour[:] = ring
    _blend(colour, 1.0 - smooth_step(radius, iris_radius - 0.05, iris_radius), iris)
    _blend(colour, 1.0 - smooth_step(radius, pupil_radius - 0.05, pupil_radius), (0.05, 0.045, 0.045))
    glint = 1.0 - smooth_step(np.sqrt((u - 0.62) ** 2 + (v - 0.66) ** 2), 0.04, 0.09)
    _blend(colour, glint, (0.75, 0.77, 0.8))
    canvas.fill(window, colour, 0.82)


def _horn(canvas, region, colour, bands, smooth):
    window, u, v = canvas.window(region)
    surface = np.empty(u.shape + (3,), dtype=np.float32)
    surface[:] = colour
    surface += ((_noise(u.shape, 7.0, 21) - 0.5) * 0.08)[..., None]
    scutes = smooth_step(np.abs(np.modf(u * bands)[0] - 0.5), 0.36, 0.5)
    _blend(surface, scutes * 0.4, np.array(colour) * 0.55)
    canvas.fill(window, surface, smooth)
    canvas.height[window] = 1.0 - scutes


def _paint_crow(canvas):
    window, u, v = canvas.window(BODY)
    _feather_field(canvas, window, u, v, 34, 16, (0.135, 0.138, 0.152), (0.225, 0.235, 0.275), 0.3, 0.42)
    colour = canvas.colour[window]
    _blend(colour, (1.0 - smooth_step(v, 0.15, 0.6)) * 0.45, (0.12, 0.135, 0.2))
    _blend(colour, smooth_step(v, 0.55, 0.95) * 0.5, (0.175, 0.165, 0.16))
    _blend(colour, smooth_step(u, 0.72, 0.82) * 0.55, (0.12, 0.122, 0.135))
    canvas.smooth[window] = 0.36
    window, u, v = canvas.window(COVERT)
    _feather_field(canvas, window, u, v, 9, 6, (0.14, 0.148, 0.18), (0.25, 0.265, 0.31), 0.25)
    canvas.smooth[window] = 0.42
    _flight_feathers(canvas, (0.135, 0.14, 0.165), (0.23, 0.24, 0.28), (0.12, 0.12, 0.13), 0.42)
    _horn(canvas, BILL, (0.15, 0.142, 0.14), 1.0, 0.5)
    window, u, v = canvas.window(BILL)
    _blend(canvas.colour[window], (1.0 - smooth_step(u, 0.05, 0.3)) * (1.0 - smooth_step(v, 0.1, 0.45)),
           (0.09, 0.09, 0.1))
    _horn(canvas, LEG, (0.19, 0.175, 0.165), 7.0, 0.35)
    _eye(canvas, (0.2, 0.13, 0.09), 0.45, 0.66, (0.085, 0.085, 0.095))


def _paint_pigeon(canvas):
    window, u, v = canvas.window(BODY)
    _feather_field(canvas, window, u, v, 24, 12, (0.415, 0.43, 0.475), (0.5, 0.52, 0.56), 0.18)
    colour = canvas.colour[window]
    _blend(colour, smooth_step(u, 0.70, 0.80), (0.285, 0.30, 0.35))
    neck = smooth_step(u, 0.55, 0.62) * (1.0 - smooth_step(u, 0.72, 0.80))
    sheen = _noise(u.shape, 34.0, 31)
    _blend(colour, neck * smooth_step(sheen, 0.3, 0.6) * 0.8, (0.22, 0.36, 0.30))
    _blend(colour, neck * smooth_step(v, 0.35, 0.8) * (1.0 - smooth_step(sheen, 0.35, 0.55)) * 0.8,
           (0.36, 0.27, 0.38))
    rump = smooth_step(u, 0.08, 0.13) * (1.0 - smooth_step(u, 0.24, 0.30)) * (1.0 - smooth_step(v, 0.35, 0.6))
    _blend(colour, rump * 0.95, (0.76, 0.76, 0.74))
    canvas.smooth[window] = 0.3
    window, u, v = canvas.window(COVERT)
    _feather_field(canvas, window, u, v, 10, 6, (0.56, 0.575, 0.61), (0.66, 0.67, 0.7), 0.14)
    colour = canvas.colour[window]
    for place in (0.50, 0.73):
        slant = u - place + (v - 0.5) * 0.22 + (_noise(u.shape, 9.0, 41) - 0.5) * 0.05
        _blend(colour, 1.0 - smooth_step(np.abs(slant), 0.055, 0.085), (0.13, 0.135, 0.16))
    canvas.smooth[window] = 0.3
    _flight_feathers(canvas, (0.40, 0.42, 0.47), (0.54, 0.555, 0.59), (0.14, 0.145, 0.17), 0.3, barred=(2, 3))
    _horn(canvas, BILL, (0.2, 0.18, 0.18), 1.0, 0.45)
    window, u, v = canvas.window(BILL)
    cere = (1.0 - smooth_step(u, 0.28, 0.4)) * (1.0 - smooth_step(v, 0.3, 0.45))
    _blend(canvas.colour[window], cere, (0.74, 0.72, 0.68))
    _horn(canvas, LEG, (0.50, 0.28, 0.27), 8.0, 0.3)
    _eye(canvas, (0.66, 0.34, 0.08), 0.34, 0.68, (0.44, 0.42, 0.42))


PAINTERS = {"Crow": _paint_crow, "Pigeon": _paint_pigeon}


@functools.lru_cache(maxsize=None)
def plumage(species):
    """Registers, paints and shows the species' sheet once per run; returns its slot."""
    slot = register_scan_slot(species)
    canvas = _Canvas()
    PAINTERS[species](canvas)
    canvas.colour += ((_noise((SIZE, SIZE), 2.0, 7) - 0.5) * 0.025)[..., None]
    folder = TEXTURE_ROOT / slot
    folder.mkdir(parents=True, exist_ok=True)
    dy, dx = np.gradient(canvas.height)
    normal = np.stack((-dx * 1.8, -dy * 1.8, np.ones_like(dx)), axis=2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    write(folder / f"{slot}_albedo.jpg", canvas.colour)
    write(folder / f"{slot}_normal.jpg", normal * 0.5 + 0.5)
    ones = np.ones((SIZE, SIZE), dtype=np.float32)
    write(folder / f"{slot}_mask.png", np.stack((ones * 0.0, ones, ones), axis=2), canvas.smooth)
    show_sheet(slot)
    return slot
