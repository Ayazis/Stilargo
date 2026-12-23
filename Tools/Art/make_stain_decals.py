"""Makes the start house's stain decals (RGBA) from the ambientCG sources in Tools/Art/Sources (CC0).

The stain_ decals are for the rooms, the wall_ decals for the weathered brick outside.

Usage: python -I Tools/Art/make_stain_decals.py   (from the repo root)
How the game projects them: on a floor the image's bottom edge is at the wall and its top points into the room; on a
wall the bottom edge is at the floor. stain_corner is a floor stain whose bottom-right corner sits in the room corner.
stain_runoff hangs from the sill at its top edge; stain_rust is centred under its object.
wall_runoff_a/b (2 x 3 m) hang from the wall top, wall_sill_runoff (2 x 1.2 m) from a 1.5 m sill centred on its top
edge, wall_damp_a/b (2 x 1.4 m) rise from the ground.
"""
from pathlib import Path

import numpy as np
from PIL import Image

SOURCE_ROOT = Path("Tools/Art/Sources")
OUTPUT = Path("Assets/_Project/Art/Textures/room_stains")
WIDE = (2048, 1024)  # width, height
SQUARE = (2048, 2048)
SEED = 17
WALL_PIXELS_PER_METRE = 512
WALL_RUNOFF = (2 * WALL_PIXELS_PER_METRE, 3 * WALL_PIXELS_PER_METRE)
WALL_SILL = (2 * WALL_PIXELS_PER_METRE, round(1.2 * WALL_PIXELS_PER_METRE))
WALL_DAMP = (2 * WALL_PIXELS_PER_METRE, round(1.4 * WALL_PIXELS_PER_METRE))
WALL_SEED = 29  # its own stream, so changing the wall decals leaves the room decals as they are
WALL_MAX_ALPHA = 0.8
SILL_END_PLACES = (0.125, 0.875)  # a 1.5 m sill on a 2 m wide decal
CURTAIN_STRETCH = 1.8  # a run-off strip is laid wider than the decal, so each decal can take another part of it
TRAIL_ROWS = (0.09, 0.92)  # the drip scans without the outlet disc at their top
TRAIL_HALF_WIDTH = 0.14  # of the drip scan's width, either side of the trail
AT_WALL = None  # a border_fade margin: this edge lies against a wall or floor, so the stain runs into it

# Neutral grey-brown dirt (sRGB); only the rust is orange.
DIRT_DARK = (50.0, 46.0, 39.0)
DIRT_LIGHT = (92.0, 85.0, 73.0)
MOSS_DARK = (44.0, 49.0, 30.0)
MOSS_LIGHT = (92.0, 98.0, 66.0)
RUST_DARK = (56.0, 36.0, 27.0)
RUST_LIGHT = (112.0, 68.0, 42.0)
# Outdoor walls (sRGB): sooty brown-grey and dull olive, no darker than about 0.03 linear.
SOOT_DARK = (50.0, 47.0, 42.0)
SOOT_LIGHT = (64.0, 60.0, 52.0)
ALGAE_DARK = (50.0, 54.0, 38.0)
ALGAE_LIGHT = (68.0, 72.0, 52.0)
CUSHION_DARK = (58.0, 63.0, 42.0)
CUSHION_LIGHT = (112.0, 115.0, 86.0)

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


def soot_and_algae(size, algae_share, rng):
    """Sooty brown-grey broken by large olive patches; algae_share is 0..1 per pixel or for the whole decal."""
    shade = np.clip(fractal_noise(size, 6, rng) * 0.3 + 0.45, 0.0, 1.0)
    patches = smoothstep(-0.4, 1.0, fractal_noise(size, 3, rng))
    share = np.clip(patches * algae_share, 0.0, 1.0)[..., None]
    return mix(SOOT_DARK, SOOT_LIGHT, shade) * (1.0 - share) + mix(ALGAE_DARK, ALGAE_LIGHT, shade) * share


def column_noise(size, cycles, rng):
    """One noise value per pixel column, for lengths that differ from streak to streak."""
    return fractal_noise(size, cycles, rng)[:1]


def hanging_curtain(name, size, drop, offset):
    """A run-off strip hung from the top edge, `drop` of the image high; offset (0..1) picks the part of its width."""
    width, height = size
    strip_size = (int(width * CURTAIN_STRETCH), int(height * drop))
    strip = normalised(source_map(name, "Opacity", strip_size))
    left = int((strip_size[0] - width) * offset)
    canvas = np.zeros((height, width), dtype=np.float32)
    canvas[:strip_size[1]] = strip[:, left:left + width]
    return canvas


def top_runoff(curtains, rng):
    """Alpha of soot and algae washed down from the wall top: a dark cap, tongues of uneven length, fine streaks."""
    _, down = axes(WALL_RUNOFF)
    reach = 0.5 + column_noise(WALL_RUNOFF, 4, rng) * 0.2 + column_noise(WALL_RUNOFF, 13, rng) * 0.08
    reach = np.clip(reach, 0.22, 0.86)
    mottle = np.clip(fractal_noise(WALL_RUNOFF, 5, rng) * 0.25 + 0.75, 0.0, 1.0)
    grain = np.clip(column_noise(WALL_RUNOFF, 22, rng) * 0.22 + 0.85, 0.4, 1.2)
    tongues = smoothstep(reach + 0.12, reach - 0.3, down) * 0.58 * mottle * grain
    cap = np.exp(-(down / (0.15 + column_noise(WALL_RUNOFF, 7, rng) * 0.055)) ** 2) * 0.62 * grain
    strips = layered(*(hanging_curtain(name, WALL_RUNOFF, drop, offset) * 0.62 for name, drop, offset in curtains))
    streaks = strips * smoothstep(reach + 0.3, reach - 0.15, down)
    return layered(tongues, cap, streaks)


def make_wall_runoff(name, curtains, rng):
    alpha = top_runoff(curtains, rng)
    window = border_fade(WALL_RUNOFF, (0.18, 0.18, AT_WALL, 0.12), rng)
    save(name, soot_and_algae(WALL_RUNOFF, 0.8, rng), np.minimum(alpha, WALL_MAX_ALPHA) * window)


def drip_trail(name, size, place):
    """One drip scan's trail hung from the top edge, centred `place` (0..1) across the image."""
    width, height = size
    opacity = source_map(name, "Opacity")
    rows, columns = opacity.shape
    half = int(columns * TRAIL_HALF_WIDTH)
    trail = opacity[int(rows * TRAIL_ROWS[0]):int(rows * TRAIL_ROWS[1]), columns // 2 - half:columns // 2 + half]
    trail = trail * smoothstep(1.0, 0.4, np.abs(np.linspace(-1.0, 1.0, 2 * half)))
    trail_width = int(width * 0.24)
    image = Image.fromarray((normalised(trail) * 255).astype(np.uint8)).resize((trail_width, height), Image.LANCZOS)
    left = int(width * place) - trail_width // 2
    canvas = np.zeros((height, width), dtype=np.float32)
    canvas[:, left:left + trail_width] = np.asarray(image, dtype=np.float32) / 255.0
    return canvas


def sill_end_stain(place, trails, rng):
    """The heavy wash below one end of a sill, where the water leaves it."""
    across, down = axes(WALL_SILL)
    wander = fractal_noise(WALL_SILL, 5, rng) * 0.018
    spread = 0.062 + down * 0.025
    smear = np.exp(-((across - place + wander) / spread) ** 2) * smoothstep(0.95, 0.05, down) * 0.72
    drips = (drip_trail(name, WALL_SILL, place) * 0.7 for name in trails)
    return layered(smear, *drips)


def make_wall_sill_runoff(rng):
    across, down = axes(WALL_SILL)
    ends = (sill_end_stain(place, trails, rng) for place, trails in zip(
        SILL_END_PLACES, (("Leaking010C", "Leaking011B"), ("Leaking011C", "Leaking010B"))))
    under_sill = smoothstep(0.08, 0.16, across) * smoothstep(0.92, 0.84, across)
    reach = np.clip(0.42 + column_noise(WALL_SILL, 9, rng) * 0.14, 0.12, 0.75)
    curtain = hanging_curtain("Leaking005", WALL_SILL, 0.85, 0.3) * smoothstep(reach + 0.2, reach - 0.2, down)
    drip_line = np.exp(-down / 0.09) * np.clip(fractal_noise(WALL_SILL, 10, rng) * 0.2 + 0.65, 0.0, 1.0)
    wash = smoothstep(reach + 0.25, reach - 0.3, down) * 0.3
    alpha = layered(*ends, layered(wash, curtain * 0.75, drip_line * 0.7) * under_sill)
    window = border_fade(WALL_SILL, (0.1, 0.1, AT_WALL, 0.18), rng)
    save("wall_sill_runoff", soot_and_algae(WALL_SILL, 0.6, rng), np.minimum(alpha, WALL_MAX_ALPHA) * window)


def wall_rising_damp(tide_height, streak_source, rng):
    """Alpha of outdoor rising damp: a body with streaks, a broad tide line and a dark splash band at the foot."""
    width, height = WALL_DAMP
    _, down = axes(WALL_DAMP)
    rise = 1.0 - down
    swell = periodic_noise(WALL_DAMP, 3, rng)[:1] * 0.07 + periodic_noise(WALL_DAMP, 9, rng)[:1] * 0.022
    tide = tide_height + swell + fractal_noise(WALL_DAMP, 11, rng) * 0.012  # one line per column, no loops
    mottle = np.clip(fractal_noise(WALL_DAMP, 6, rng) * 0.25 + 0.75, 0.0, 1.0)
    streaks = normalised(source_map(streak_source, "Opacity", (width, height)))[::-1]
    body = smoothstep(tide + 0.01, tide - 0.28, rise) * (0.55 * mottle + 0.25 * streaks)
    tide_line = np.exp(-((rise - tide) / 0.038) ** 2) * 0.55 * mottle
    foot = np.exp(-(rise / 0.2) ** 2) * 0.66 * (0.75 + 0.25 * mottle)
    return layered(body, tide_line, foot)


def wall_moss(name, reach_height, rng):
    """Alpha and colour of moss along the foot, climbing higher in places; `name` is the moss scan."""
    width, height = WALL_DAMP
    _, down = axes(WALL_DAMP)
    scan_size = (width, width)  # the scans are square
    tuft = normalised(source_map(name, "Displacement", scan_size)[-height:])
    reach = reach_height + periodic_noise(WALL_DAMP, 6, rng) * 0.12
    near_foot = smoothstep(reach + 0.1, reach - 0.1, 1.0 - down)
    clumps = smoothstep(-0.3, 0.35, fractal_noise(WALL_DAMP, 8, rng) + fractal_noise(WALL_DAMP, 34, rng) * 0.35 + (tuft - 0.5) * 0.6)
    alpha = near_foot * clumps * (0.8 + 0.2 * tuft) * 0.85
    shade = normalised(source_map(name, "Color", scan_size).mean(axis=2)[-height:])
    cushion = smoothstep(-0.5, 1.2, fractal_noise(WALL_DAMP, 16, rng))
    return alpha, mix(CUSHION_DARK, CUSHION_LIGHT, np.clip(shade * 0.3 + cushion * 0.6, 0.0, 1.0))


def make_wall_damp(name, damp_alpha, moss_layer, rng):
    moss, moss_colour = moss_layer
    alpha = layered(damp_alpha, moss)
    share = (moss / np.maximum(alpha, 1e-4))[..., None]
    _, down = axes(WALL_DAMP)
    colour = soot_and_algae(WALL_DAMP, smoothstep(0.95, 0.4, down), rng) * (1.0 - share) + moss_colour * share
    window = border_fade(WALL_DAMP, (0.13, 0.13, 0.08, AT_WALL), rng)
    save(name, colour, np.minimum(alpha, WALL_MAX_ALPHA) * window)


def make_wall_decals(rng):
    make_wall_runoff("wall_runoff_a", (("Leaking003", 0.82, 0.1), ("Leaking002", 0.55, 0.9)), rng)
    make_wall_runoff("wall_runoff_b", (("Leaking005", 0.9, 0.75), ("Leaking003", 0.5, 0.45)), rng)
    make_wall_sill_runoff(rng)
    make_wall_damp("wall_damp_a", wall_rising_damp(0.6, "Leaking002", rng), wall_moss("Moss001", 0.2, rng), rng)
    make_wall_damp("wall_damp_b", wall_rising_damp(0.45, "Leaking005", rng), wall_moss("Moss004", 0.3, rng), rng)


def main():
    rng = np.random.default_rng(SEED)
    for make in (make_damp_a, make_damp_b, make_corner, make_rust, make_runoff):
        make(rng)
    make_wall_decals(np.random.default_rng(WALL_SEED))


if __name__ == "__main__":
    main()
