"""Ages a scan's texture set in texture space: each texel's place and normal on the finished model are rasterised through
its UVs, so grime, damp, dust and rust sit where a century would put them and run across UV seams.

Sheets are read and written with Blender's image API (pixel rows bottom up, so a row is V * height); colours are the
stored sRGB values. Writes the HDRP set Unity looks up by slot name: <slot>_albedo.jpg, _normal.jpg and _mask.png."""
import itertools
import math
import os
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import bpy
import numpy as np

from canal_kit import TEXTURE_ROOT

PADDING_TEXELS = 8
NOISE_CHUNK = 1 << 16
LATTICE = 128  # cells before the value noise repeats; a power of two
EDGE_VOXEL = 0.004
EDGE_SAMPLE_STEP = 0.002
EDGE_ANGLE = math.radians(35)
INPAINT_PASSES = 600
_NOISE_THREADS = ThreadPoolExecutor(os.cpu_count())
JPEG_QUALITY = 95


def read(path):
    """An image as (height, width, 4) floats, untransformed."""
    image = bpy.data.images.load(str(Path(path).resolve()))
    image.colorspace_settings.name = "Non-Color"
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)


def write(path, rgb, alpha=None):
    height, width = rgb.shape[:2]
    pixels = np.ones((height, width, 4), dtype=np.float32)
    pixels[..., :3] = np.clip(rgb[..., :3], 0.0, 1.0)
    if alpha is not None:
        pixels[..., 3] = np.clip(alpha, 0.0, 1.0)
    image = bpy.data.images.new("sheet", width, height, alpha=alpha is not None)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = str(Path(path).resolve())
    image.file_format = "PNG" if str(path).endswith(".png") else "JPEG"
    image.save(quality=JPEG_QUALITY)
    bpy.data.images.remove(image)


def inpaint(image, box, is_inside=None):
    """Paints out a logo: the box (left, top, right, bottom in texels, top-left origin) is filled from its rim, then
    given the rim's grain. `is_inside(x, y)` narrows the box to a shape."""
    height = image.shape[0]
    left, top, right, bottom = box
    region = image[height - bottom:height - top, left:right, :3]
    ys, xs = np.mgrid[0:region.shape[0], 0:region.shape[1]]
    mask = np.ones(region.shape[:2], dtype=bool)
    if is_inside is not None:
        mask = is_inside(xs + left, bottom - 1 - ys)
    mask[[0, -1], :] = False
    mask[:, [0, -1]] = False
    rim = region[~mask]
    grain = np.random.default_rng(3).normal(0.0, 0.012, region.shape[:2]).astype(np.float32)
    region[mask] = np.median(rim, axis=0)
    for _ in range(INPAINT_PASSES):
        blurred = region.copy()
        blurred[1:-1, 1:-1] = (region[:-2, 1:-1] + region[2:, 1:-1] + region[1:-1, :-2] + region[1:-1, 2:]) / 4
        region[mask] = blurred[mask]
    region[mask] += grain[mask][:, None]


def _surface(obj, slot, size):
    """(position, normal, covered) maps of the slot's faces in a `size` x `size` sheet."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    index = [m.name for m in mesh.materials].index(slot)
    uvs = mesh.uv_layers[0].data
    position = np.zeros((size, size, 3), dtype=np.float32)
    normal = np.zeros((size, size, 3), dtype=np.float32)
    covered = np.zeros((size, size), dtype=bool)
    for triangle in mesh.loop_triangles:
        if triangle.material_index != index:
            continue
        corners = np.array([uvs[l].uv for l in triangle.loops], dtype=np.float64) * size - 0.5
        low = np.maximum(np.floor(corners.min(axis=0)).astype(int) - 1, 0)
        high = np.minimum(np.ceil(corners.max(axis=0)).astype(int) + 2, size)
        if np.any(high <= low):
            continue
        a, b, c = corners
        area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(area) < 1e-9:
            continue
        x, y = np.meshgrid(np.arange(low[0], high[0]), np.arange(low[1], high[1]))
        wb = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / area
        wc = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / area
        wa = 1.0 - wb - wc
        inside = (wa >= -0.02) & (wb >= -0.02) & (wc >= -0.02)
        if not inside.any():
            continue
        points = np.array([mesh.vertices[v].co for v in triangle.vertices], dtype=np.float32)
        weights = np.stack((wa[inside], wb[inside], wc[inside]), axis=1).astype(np.float32)
        position[y[inside], x[inside]] = weights @ points
        normal[y[inside], x[inside]] = triangle.normal
        covered[y[inside], x[inside]] = True
    return position, normal, covered


def _padded(covered):
    """For each texel within the padding of a covered one, the flat index of that covered texel; -1 elsewhere."""
    size = covered.shape[0]
    source = np.where(covered, np.arange(size * size, dtype=np.int64).reshape(size, size), -1)
    for _ in range(PADDING_TEXELS):
        for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
            source = np.where(source < 0, np.roll(source, step, axis=axis), source)
    return source


_VALUES = np.random.default_rng(1).random(LATTICE ** 3).astype(np.float32)


def _value_noise(points, seed):
    base = np.floor(points)
    f = points - base
    f = f * f * (3.0 - 2.0 * f)
    cell = (base.astype(np.int32) + np.int32(seed * 37)) & (LATTICE - 1)
    above = (cell + 1) & (LATTICE - 1)
    x = (cell[:, 0], above[:, 0])
    y = (cell[:, 1] * LATTICE, above[:, 1] * LATTICE)
    z = (cell[:, 2] * LATTICE * LATTICE, above[:, 2] * LATTICE * LATTICE)
    fx, fy, fz = f[:, 0], f[:, 1], f[:, 2]

    def along_x(row):
        low = _VALUES.take(x[0] + row)
        return low + (_VALUES.take(x[1] + row) - low) * fx

    def along_y(slab):
        low = along_x(y[0] + slab)
        return low + (along_x(y[1] + slab) - low) * fy

    low = along_y(z[0])
    return low + (along_y(z[1]) - low) * fz


def smooth_step(value, low, high):
    t = np.clip((value - low) / (high - low), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


class Sheet:
    """One scan's texture set being aged. Weights and colours are per covered texel."""

    def __init__(self, slot, albedo, normal, smoothness, metallic):
        self.slot = slot
        self.albedo = albedo[..., :3].copy()
        self.normal = normal[..., :3]
        self.smoothness = smoothness.copy()
        self.metallic = metallic.copy()

    def lay_on(self, obj, max_edge_voxels=None):
        """Reads where each texel sits on the finished model; call before painting."""
        size = self.albedo.shape[0]
        position, normal, covered = _surface(obj, self.slot, size)
        source = _padded(covered)
        self._texels = np.flatnonzero(source.ravel() >= 0)
        origin = source.ravel()[self._texels]
        self.position = position.reshape(-1, 3)[origin]
        self.up = normal.reshape(-1, 3)[origin][:, 2]
        self.colour = self.albedo.reshape(-1, 3)[self._texels]
        self.smooth = self.smoothness.ravel()[self._texels]
        self.metal = self.metallic.ravel()[self._texels]
        self._edges = _EdgeField(obj, max_edge_voxels)

    def noise(self, cell, seed, octaves=4, stretch=(1.0, 1.0, 1.0)):
        """Fractal noise in 0..1 with its largest features `cell` metres across."""
        result = np.zeros(len(self.position), dtype=np.float32)
        total, gain = 0.0, 1.0
        for octave in range(octaves):
            scale = (2 ** octave) / cell

            def add(start):
                chunk = self.position[start:start + NOISE_CHUNK] * np.array(stretch, dtype=np.float32) * scale
                result[start:start + NOISE_CHUNK] += _value_noise(chunk + 17.3 * octave, seed + octave) * gain

            # numpy releases the GIL and the chunks do not overlap, so they run side by side.
            list(_NOISE_THREADS.map(add, range(0, len(result), NOISE_CHUNK)))
            total += gain
            gain *= 0.55
        return result / total

    def near_edges(self, reach):
        """1 on a creased or open edge of the model, 0 at `reach` metres from it."""
        return np.clip(1.0 - self._edges.distance(self.position) / reach, 0.0, 1.0)

    def grey(self, amount):
        luminance = self.colour @ np.array((0.3, 0.59, 0.11), dtype=np.float32)
        self.colour += (luminance[:, None] - self.colour) * amount

    def tone(self, factor):
        self.colour *= np.array(factor, dtype=np.float32)

    def paint(self, weight, colour, smooth=None, metal=None):
        """Blends an sRGB colour (one, or one per texel) over the sheet by `weight`."""
        weight = np.clip(weight, 0.0, 1.0).astype(np.float32)
        self.colour += (np.asarray(colour, dtype=np.float32) - self.colour) * weight[:, None]
        if smooth is not None:
            self.smooth += (smooth - self.smooth) * weight
        if metal is not None:
            self.metal += (metal - self.metal) * weight

    def mottle(self, cell, seed, amount):
        """Uneven brightness, as from years of water standing and drying."""
        self.colour *= (1.0 + (self.noise(cell, seed) - 0.5) * 2.0 * amount)[:, None]

    def wood(self, texture_set, metres):
        """The colours of a tiling wood scan laid over the model, its grain along the longer way of each face."""
        image = read(TEXTURE_ROOT / texture_set / f"{texture_set}_albedo.jpg")[..., :3]
        height, width = image.shape[:2]
        p = self.position
        flat = np.abs(self.up) > 0.7
        u = np.where(flat, p[:, 1], p[:, 0] + p[:, 1]) / metres
        v = np.where(flat, p[:, 0], p[:, 2]) / metres
        return image[(v * height).astype(int) % height, (u * width).astype(int) % width]

    def save(self):
        folder = TEXTURE_ROOT / self.slot
        folder.mkdir(parents=True, exist_ok=True)
        for full, values in ((self.albedo.reshape(-1, 3), self.colour),
                             (self.smoothness.ravel(), self.smooth), (self.metallic.ravel(), self.metal)):
            full[self._texels] = values
        write(folder / f"{self.slot}_albedo.jpg", self.albedo)
        write(folder / f"{self.slot}_normal.jpg", self.normal)
        ones = np.ones_like(self.metallic)
        write(folder / f"{self.slot}_mask.png", np.stack((self.metallic, ones, ones), axis=2), self.smoothness)


class _EdgeField:
    """Distance to the model's creased and open edges, sampled on a voxel grid."""

    def __init__(self, obj, max_voxels=None):
        mesh = obj.data
        points = np.array([v.co for v in mesh.vertices], dtype=np.float32)
        self.voxel = EDGE_VOXEL
        if max_voxels is not None:
            # Big models get coarser voxels, so their sheet takes seconds instead of minutes.
            volume = float(np.prod(np.ptp(points, axis=0) + EDGE_VOXEL * 16))
            self.voxel = max(EDGE_VOXEL, (volume / max_voxels) ** (1 / 3))
        self.origin = points.min(axis=0) - self.voxel * 8
        shape = ((points.max(axis=0) - self.origin) / self.voxel).astype(int) + 10
        normals = {}
        for polygon in mesh.polygons:
            for key in polygon.edge_keys:
                normals.setdefault(key, []).append(polygon.normal.copy())
        samples = []
        for (a, b), around in normals.items():
            if len(around) == 2 and around[0].angle(around[1], 0.0) < EDGE_ANGLE:
                continue
            count = max(2, int(np.linalg.norm(points[b] - points[a]) / EDGE_SAMPLE_STEP))
            samples.append(points[a] + (points[b] - points[a]) * np.linspace(0, 1, count, dtype=np.float32)[:, None])
        self.steps = 14
        self.grid = np.full(shape, self.steps, dtype=np.int8)
        if samples:
            cells = ((np.concatenate(samples) - self.origin) / self.voxel).astype(int)
            self.grid[cells[:, 0], cells[:, 1], cells[:, 2]] = 0
        for _ in range(self.steps):
            for axis in range(3):
                for step in (1, -1):
                    self.grid = np.minimum(self.grid, np.roll(self.grid, step, axis=axis) + 1)

    def distance(self, position):
        """Blended between the eight nearest voxels, so wear along an edge has no steps."""
        scaled = np.clip((position - self.origin) / self.voxel - 0.5, 0.0, np.array(self.grid.shape) - 1.001)
        base = scaled.astype(np.int32)
        f = scaled - base
        result = np.zeros(len(position), dtype=np.float32)
        for corner in itertools.product((0, 1), repeat=3):
            weight = np.prod([f[:, a] if corner[a] else 1.0 - f[:, a] for a in range(3)], axis=0)
            cell = base + np.array(corner, dtype=np.int32)
            result += self.grid[cell[:, 0], cell[:, 1], cell[:, 2]].astype(np.float32) * weight
        return result * self.voxel
