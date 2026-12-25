"""Small 2D painter for the growth atlas: photo sprites stamped at an angle, ribbons for blades and stalks, specks for
tiny leaves. Rows run bottom up like Blender images, so y = 0 is the foot of a card."""
import math

import numpy as np

from kit.scan_sheets import read, _value_noise

LUMINANCE = np.array((0.3, 0.59, 0.11), dtype=np.float32)
SOLID = 0.45
PHOTO_SHARE = 0.15  # how much of a sprite's own hue survives the recolouring


class Canvas:
    def __init__(self, width, height, ground=(0.4, 0.4, 0.3)):
        self.width, self.height = width, height
        self.rgb = np.empty((height, width, 3), dtype=np.float32)
        self.rgb[...] = ground
        self.alpha = np.zeros((height, width), dtype=np.float32)

    def over(self, window, colour, cover):
        """Composites `colour` with coverage `cover` over the window (slice_y, slice_x)."""
        rgb, alpha = self.rgb[window], self.alpha[window]
        share = np.where(alpha < 0.01, 1.0, cover)[..., None]
        rgb += (colour - rgb) * np.where(cover[..., None] > 0.02, share, 0.0)
        alpha += cover * (1.0 - alpha)

    def window(self, low, high):
        """The clipped pixel window of a box, with its pixel coordinates; None when it misses the canvas."""
        x0, y0 = max(0, int(low[0])), max(0, int(low[1]))
        x1, y1 = min(self.width, int(high[0]) + 2), min(self.height, int(high[1]) + 2)
        if x0 >= x1 or y0 >= y1:
            return None
        y, x = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        return (slice(y0, y1), slice(x0, x1)), x, y


def crop(path, box, alpha_path=None):
    """The part of an image inside `box` (x0, y0, x1, y1 as shares, from the top left) as (h, w, 4)."""
    image = read(path)
    if alpha_path is not None:
        image[..., 3] = read(alpha_path)[..., 0]
    height, width = image.shape[:2]
    x0, y0, x1, y1 = box
    return image[int((1 - y1) * height):int((1 - y0) * height), int(x0 * width):int(x1 * width)].copy()


def toned(sprite, colour):
    """The sprite's light and shade in another colour."""
    solid = sprite[..., 3] > SOLID
    light = sprite[..., :3] @ LUMINANCE
    relative = np.clip(light / max(float(light[solid].mean()), 1e-3), 0.3, 1.8)[..., None]
    flat = np.array(colour, dtype=np.float32) * relative
    result = sprite.copy()
    result[..., :3] = flat * (1 - PHOTO_SHARE) + sprite[..., :3] * PHOTO_SHARE
    return result


def stamp(canvas, sprite, foot, length, width, angle=0.0):
    """The sprite standing on `foot`, its bottom-to-top turned `angle` radians clockwise from straight up."""
    up = np.array((math.sin(angle), math.cos(angle)))
    across = np.array((up[1], -up[0]))
    corners = [np.array(foot) + across * s * width / 2 + up * t * length for s in (-1, 1) for t in (0, 1)]
    found = canvas.window(np.min(corners, axis=0), np.max(corners, axis=0))
    if found is None:
        return
    window, x, y = found
    dx, dy = x - foot[0], y - foot[1]
    u = (dx * across[0] + dy * across[1]) / width + 0.5
    v = (dx * up[0] + dy * up[1]) / length
    rows, columns = sprite.shape[:2]
    sample = sprite[np.clip((v * rows).astype(int), 0, rows - 1), np.clip((u * columns).astype(int), 0, columns - 1)]
    inside = (u >= 0) & (u < 1) & (v >= 0) & (v < 1)
    canvas.over(window, sample[..., :3], sample[..., 3] * inside)


def varied(colour, rng, spread=0.1):
    """The colour a little lighter or darker, so no two blades match."""
    value = 1.0 + rng.uniform(-spread, spread)
    return tuple(min(c * value * (1.0 + rng.uniform(-0.03, 0.03)), 0.95) for c in colour)


def taper(width, sharp=1.6):
    return lambda share: width * max(1.0 - share ** sharp, 0.06)


def leaf_shape(width):
    return lambda share: width * max(math.sin(math.pi * min(share * 0.92 + 0.04, 1.0)), 0.0) ** 0.8


def shrunk(canvas, factor):
    """(rgb, alpha) of the canvas, box filtered down `factor` times with the colour weighted by coverage."""
    height, width = canvas.height // factor, canvas.width // factor
    blocks = (height, factor, width, factor)
    alpha = canvas.alpha.reshape(blocks)
    colour = (canvas.rgb * canvas.alpha[..., None]).reshape(blocks + (3,)).sum(axis=(1, 3))
    weight = alpha.sum(axis=(1, 3))
    plain = canvas.rgb.reshape(blocks + (3,)).mean(axis=(1, 3))
    rgb = np.where(weight[..., None] > 0, colour / np.maximum(weight, 1e-6)[..., None], plain)
    return rgb, alpha.mean(axis=(1, 3))


def bezier(start, control, end, steps=20):
    t = np.linspace(0.0, 1.0, steps)[:, None]
    return ((1 - t) ** 2) * np.array(start) + 2 * (1 - t) * t * np.array(control) + t * t * np.array(end)


def ribbon(canvas, points, widths, colour, seed=0):
    """A blade or stalk along `points` with half widths `widths(share)`, shaded with a midrib and streaks."""
    points = np.asarray(points, dtype=np.float32)
    reach = max(widths(s) for s in np.linspace(0, 1, 9)) + 2
    found = canvas.window(points.min(axis=0) - reach, points.max(axis=0) + reach)
    if found is None:
        return
    window, x, y = found
    best = np.full(x.shape, 1e9, dtype=np.float32)
    share = np.zeros_like(best)
    side = np.zeros_like(best)
    for k, (a, b) in enumerate(zip(points, points[1:])):
        axis = b - a
        length = max(float(axis @ axis), 1e-6)
        t = np.clip(((x - a[0]) * axis[0] + (y - a[1]) * axis[1]) / length, 0.0, 1.0)
        dx, dy = x - a[0] - axis[0] * t, y - a[1] - axis[1] * t
        distance = np.hypot(dx, dy)
        nearer = distance < best
        best = np.where(nearer, distance, best)
        share = np.where(nearer, (k + t) / (len(points) - 1), share)
        side = np.where(nearer, np.sign(dx * axis[1] - dy * axis[0]), side)
    half = np.interp(share, np.linspace(0, 1, 33), [widths(s) for s in np.linspace(0, 1, 33)])
    cover = np.clip(half - best + 0.5, 0.0, 1.0)
    offset = best * side / np.maximum(half, 0.5)
    streaks = _noise(offset * 3.0 + seed, share * 6.0, seed)
    shade = 0.86 + 0.28 * streaks + 0.1 * offset - 0.14 * np.exp(-(offset * 5.0) ** 2) + 0.1 * share
    canvas.over(window, np.array(colour, dtype=np.float32) * shade[..., None], cover)


def speck(canvas, centre, radii, angle, colour):
    """A small filled ellipse: a seed, a floret, a duckweed frond."""
    reach = max(radii) + 1
    found = canvas.window((centre[0] - reach, centre[1] - reach), (centre[0] + reach, centre[1] + reach))
    if found is None:
        return
    window, x, y = found
    c, s = math.cos(angle), math.sin(angle)
    u = ((x - centre[0]) * c + (y - centre[1]) * s) / radii[0]
    v = (-(x - centre[0]) * s + (y - centre[1]) * c) / radii[1]
    out = np.sqrt(u * u + v * v)
    cover = np.clip((1.0 - out) * min(radii) + 0.5, 0.0, 1.0)
    shade = (1.08 - 0.22 * out + 0.08 * v)[..., None]
    canvas.over(window, np.array(colour, dtype=np.float32) * np.clip(shade, 0.7, 1.2), cover)


def _noise(x, y, seed):
    points = np.stack((x.ravel(), y.ravel(), np.zeros(x.size, dtype=np.float32)), axis=1).astype(np.float32)
    return _value_noise(points, seed % 97).reshape(x.shape)


def noise_field(width, height, cell, seed):
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    return _noise(x / cell, y / cell, seed)
