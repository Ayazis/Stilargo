"""Makes the start house's stain decals (RGBA) from the ambientCG sources in Tools/Art/Sources (CC0).

Usage: python -I Tools/Art/make_stain_decals.py   (from the repo root)
How the game projects them: on a floor the image's bottom edge is at the wall and its top points into the room; on a
wall the bottom edge is at the floor. stain_corner is a floor stain whose bottom-right corner sits in the room corner.
stain_runoff hangs from the sill at its top edge; stain_rust is centred under its object.
"""
from pathlib import Path

import numpy as np
from PIL import Image

SOURCE_ROOT = Path("Tools/Art/Sources")
OUTPUT = Path("Assets/_Project/Art/Textures/room_stains")
WIDE = (2048, 1024)  # width, height
SQUARE = (2048, 2048)
SEED = 17
AT_WALL = None  # a border_fade margin: this edge lies against a wall or floor, so the stain runs into it

# Neutral grey-brown dirt (sRGB); only the rust is orange.
DIRT_DARK = (50.0, 46.0, 39.0)
DIRT_LIGHT = (92.0, 85.0, 73.0)
MOSS_DARK = (44.0, 49.0, 30.0)
MOSS_LIGHT = (92.0, 98.0, 66.0)
RUST_DARK = (56.0, 36.0, 27.0)
RUST_LIGHT = (112.0, 68.0, 42.0)

CORNER_MAX_ALPHA = 0.6
FLECK_FIELD, FLECK_PATCHES = 1280, 70  # pixels across the field the rust patches are scattered over
CORNER_SHADE = 0.75  # darker than the wall-foot damp: a corner no light or broom reaches


def periodic_noise(size, cycles, rng):
    """Smooth noise of unit deviation with about `cycles` blobs across the width; size is (width, height)."""
    width, height = size
    rows = np.fft.fftfreq(height) * width
    columns = np.fft.rfftfreq(width) * width
    falloff = np.exp(-(rows[:, None] ** 2 + columns[None, :] ** 2) / (2.0 * cycles ** 2))
    falloff[0, 0] = 0.0
    spectrum = np.fft.rfft2(rng.standard_normal((height, width))) * falloff
    noise = np.fft.irfft2(spectrum, s=(height, width))
    return (noise / noise.std()).astype(np.float32)


def fractal_noise(size, cycles, rng):
    octaves = sum(periodic_noise(size, cycles * 2 ** i, rng) * 0.55 ** i for i in range(6))
    return octaves / octaves.std()


def smoothstep(low, high, values):
    t = np.clip((values - low) / (high - low), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def axes(size):
    """Each pixel's position, 0..1 from the left and from the top."""
    width, height = size
    across = (np.arange(width, dtype=np.float32) + 0.5) / width
    down = (np.arange(height, dtype=np.float32) + 0.5) / height
    return np.meshgrid(across, down)


def border_fade(size, margins, rng, ragged=0.35):
    """1 inside, 0 at the faded borders; margins (left, right, top, bottom) are fade widths as image fractions.

    The noise only ever narrows the window, so the alpha still reaches 0 at every faded border.
    """
    across, down = axes(size)
    wobble = np.clip(fractal_noise(size, 5, rng) * 0.5 + 0.5, 0.0, 1.0) * ragged
    window = np.ones_like(across)
    for distance, margin in zip((across, 1.0 - across, down, 1.0 - down), margins):
        if margin is AT_WALL:
            continue
        reach = distance / margin
        edge = 0.5 / max(size) / margin  # the outermost pixel centres sit this far in; they must be exactly clear
        window *= smoothstep(edge, 1.0, reach - wobble * smoothstep(0.0, 1.0, reach))
    return window


def source_map(name, kind, size=None):
    """A source map as 0..1 floats, resized to size (width, height) if given."""
    image = Image.open(SOURCE_ROOT / name / f"{name}_2K-PNG_{kind}.png")
    if image.mode.startswith("I"):
        values = np.asarray(image, dtype=np.float32)
        image = Image.fromarray(((values - values.min()) / (values.max() - values.min()) * 255).astype(np.uint8))
    image = image.convert("RGB" if kind == "Color" else "L")
    if size is not None:
        image = image.resize(size, Image.LANCZOS)
    return np.asarray(image, dtype=np.float32) / 255.0


def normalised(values):
    low, high = np.percentile(values, (2, 98))
    return np.clip((values - low) / max(high - low, 1e-4), 0.0, 1.0)


def strip_at_foot(name, size, rise):
    """A source strip's opacity laid along the bottom edge, `rise` of the image high."""
    width, height = size
    strip_height = int(height * rise)
    canvas = np.zeros((height, width), dtype=np.float32)
    canvas[height - strip_height:] = normalised(source_map(name, "Opacity", (width, strip_height)))
    return canvas


def layered(*alphas):
    """Alphas laid over each other."""
    clear = 1.0
    for alpha in alphas:
        clear = clear * (1.0 - np.clip(alpha, 0.0, 1.0))
    return 1.0 - clear


def mix(dark, light, amount):
    dark = np.asarray(dark, dtype=np.float32)
    return dark + (np.asarray(light, dtype=np.float32) - dark) * amount[..., None]


def save(name, colour, alpha):
    rgba = np.dstack((colour, np.clip(alpha, 0.0, 1.0) * 255.0))
    OUTPUT.mkdir(parents=True, exist_ok=True)
    pixels = np.rint(rgba).astype(np.uint8)
    Image.fromarray(pixels, "RGBA").save(OUTPUT / f"{name}.png")
    edges = {"left": pixels[:, 0, 3], "right": pixels[:, -1, 3], "top": pixels[0, :, 3], "bottom": pixels[-1, :, 3]}
    print(name, pixels.shape[1], "x", pixels.shape[0], "max alpha", round(float(alpha.max()), 2),
          "edge max", {side: int(values.max()) for side, values in edges.items()})


def dirt_colour(size, rng):
    return mix(DIRT_DARK, DIRT_LIGHT, np.clip(fractal_noise(size, 6, rng) * 0.3 + 0.45, 0.0, 1.0))


def rising_damp(size, tide_height, strips, rng):
    """Alpha of damp climbing from the bottom edge: a mottled body, a dried tide line, splashed dirt at the foot."""
    _, down = axes(size)
    rise = 1.0 - down
    tide = tide_height + periodic_noise(size, 4, rng) * 0.07 + fractal_noise(size, 14, rng) * 0.035
    mottle = np.clip(fractal_noise(size, 9, rng) * 0.35 + 0.65, 0.0, 1.0)
    body = smoothstep(tide + 0.02, tide - 0.3, rise) * 0.55 * mottle
    tide_line = np.exp(-((rise - tide) / 0.016) ** 2) * 0.4 * mottle
    foot = np.exp(-rise / 0.11) * 0.62 * (0.6 + 0.4 * mottle)
    splashes = [strip_at_foot(name, size, height) * strength for name, height, strength in strips]
    return layered(body, tide_line, foot, *splashes)


def make_damp_a(rng):
    strips = (("Leaking007", 0.72, 0.75), ("Leaking008", 0.45, 0.6))
    alpha = rising_damp(WIDE, 0.55, strips, rng)
    window = border_fade(WIDE, (0.2, 0.2, 0.08, AT_WALL), rng)
    save("stain_damp_a", dirt_colour(WIDE, rng), np.minimum(alpha, 0.82) * window)


def moss_patches(size, rng):
    """Alpha and colour of moss cushions along the foot, broken up by the moss scan's own height."""
    _, down = axes(size)
    tuft = normalised(source_map("Moss002", "Displacement", size))
    reach = 0.14 + periodic_noise(size, 7, rng) * 0.08
    near_foot = smoothstep(reach + 0.1, reach - 0.06, 1.0 - down)
    clumps = smoothstep(0.1, 0.9, fractal_noise(size, 8, rng))
    alpha = near_foot * clumps * smoothstep(0.35, 0.65, tuft) * 0.9
    shade = normalised(source_map("Moss002", "Color", size).mean(axis=2))
    return alpha, mix(MOSS_DARK, MOSS_LIGHT, shade)


def make_damp_b(rng):
    strips = (("Leaking009", 0.6, 0.85), ("Leaking007", 0.35, 0.5))
    damp = rising_damp(WIDE, 0.4, strips, rng)
    moss, moss_colour = moss_patches(WIDE, rng)
    alpha = layered(damp, moss)
    share = (moss / np.maximum(alpha, 1e-4))[..., None]
    colour = dirt_colour(WIDE, rng) * (1.0 - share) + moss_colour * share
    window = border_fade(WIDE, (0.22, 0.22, 0.08, AT_WALL), rng)
    save("stain_damp_b", colour, np.minimum(alpha, 0.85) * window)


def make_corner(rng):
    across, down = axes(SQUARE)
    to_right = 1.0 - across + fractal_noise(SQUARE, 4, rng) * 0.05
    to_bottom = 1.0 - down + fractal_noise(SQUARE, 4, rng) * 0.05
    from_corner = np.hypot(to_right, to_bottom)
    along_walls = np.exp(-np.minimum(np.abs(to_right), np.abs(to_bottom)) / 0.09)
    grain = normalised(source_map("Moss003", "Displacement", SQUARE))
    mottle = np.clip(fractal_noise(SQUARE, 7, rng) * 0.22 + 0.82 + (grain - 0.5) * 0.35, 0.0, 1.2)
    heap = np.exp(-(from_corner / 0.66) ** 2) * 0.72
    skirting = along_walls * np.exp(-(from_corner / 0.9) ** 2) * 0.4
    alpha = layered(heap, skirting) * mottle
    window = border_fade(SQUARE, (0.3, AT_WALL, 0.3, AT_WALL), rng)
    save("stain_corner", dirt_colour(SQUARE, rng) * CORNER_SHADE, np.minimum(alpha, CORNER_MAX_ALPHA) * window)


def rust_flecks(size, rng):
    """Round patches cut from the flaking rust along the foot of the Rust001 strip, turned and scattered."""
    opacity = source_map("Rust001", "Opacity")
    band = opacity[opacity.shape[0] // 3:]
    patch = band.shape[0]
    across, down = np.meshgrid(np.linspace(-1.0, 1.0, patch), np.linspace(-1.0, 1.0, patch))
    window = smoothstep(1.0, 0.5, np.hypot(across, down))
    field = np.zeros((FLECK_FIELD, FLECK_FIELD), dtype=np.float32)
    for _ in range(FLECK_PATCHES):
        left = rng.integers(0, band.shape[1] - patch)
        piece = np.rot90(band[:, left:left + patch], rng.integers(4)) * window
        y, x = rng.integers(0, FLECK_FIELD - patch, size=2)
        spot = field[y:y + patch, x:x + patch]
        np.maximum(spot, piece, out=spot)
    image = Image.fromarray((field * 255).astype(np.uint8)).resize(size, Image.LANCZOS)
    return np.asarray(image, dtype=np.float32) / 255.0


def make_rust(rng):
    across, down = axes(SQUARE)
    warp = fractal_noise(SQUARE, 5, rng) * 0.045
    distance = np.hypot(across - 0.5, down - 0.5) + warp
    mottle = np.clip(fractal_noise(SQUARE, 8, rng) * 0.3 + 0.6, 0.0, 1.0)
    broken = smoothstep(-1.2, 1.0, fractal_noise(SQUARE, 18, rng))
    pool = smoothstep(0.34, 0.2, distance) * (0.15 + 0.5 * mottle) * (0.45 + 0.55 * broken)
    dried_rim = np.exp(-((distance - 0.29) / 0.016) ** 2) * 0.45 * mottle
    specks = rust_flecks(SQUARE, rng) * smoothstep(0.45, 0.22, distance) * 0.85
    core = smoothstep(0.2, 0.02, distance) * smoothstep(-0.3, 1.2, fractal_noise(SQUARE, 14, rng)) * 0.6
    alpha = layered(pool, dried_rim, specks, core)
    shade = np.clip(fractal_noise(SQUARE, 9, rng) * 0.35 + 0.5 - core * 0.5, 0.0, 1.0)
    window = border_fade(SQUARE, (0.14, 0.14, 0.14, 0.14), rng)
    save("stain_rust", mix(RUST_DARK, RUST_LIGHT, shade), np.minimum(alpha, 0.85) * window)


def make_runoff(rng):
    _, down = axes(WIDE)
    long_drips = source_map("Leaking001", "Opacity", WIDE)
    short_drips = source_map("Leaking004", "Opacity", (WIDE[0], WIDE[1] // 2))
    short_drips = np.vstack((short_drips, np.zeros_like(short_drips)))[:, ::-1]
    sill_line = np.exp(-down / 0.05) * np.clip(fractal_noise(WIDE, 12, rng) * 0.25 + 0.55, 0.0, 1.0)
    alpha = layered(long_drips * 0.8, short_drips * 0.6, sill_line)
    window = border_fade(WIDE, (0.14, 0.14, 0.015, 0.2), rng)
    save("stain_runoff", dirt_colour(WIDE, rng), np.minimum(alpha, 0.8) * window)


def main():
    rng = np.random.default_rng(SEED)
    for make in (make_damp_a, make_damp_b, make_corner, make_rust, make_runoff):
        make(rng)


if __name__ == "__main__":
    main()
