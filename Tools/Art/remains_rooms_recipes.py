"""How things age indoors: no rain and little moss, but dust, damp, mould, peeling paint and dull metal."""
import numpy as np

from kit.aged_scan import CERAMIC, MOULD, STAIN, bleach, cracks, rust, run_off, settle, _foot
from kit.scan_sheets import smooth_step

VERDIGRIS = (0.23, 0.31, 0.26)
TARNISH = (0.17, 0.13, 0.08)
GRIME = (0.19, 0.17, 0.13)
VARNISH = (0.2, 0.13, 0.085)
DRY_WOOD_TINT = (0.9, 0.79, 0.66)
GREY_GREEN = (0.40, 0.45, 0.37)
GREY_BLUE = (0.39, 0.44, 0.47)
CHALKY_CREAM = (0.57, 0.53, 0.43)
DULL_RUST = (0.24, 0.15, 0.09)
BRICK = (0.34, 0.18, 0.12)
DARK_CLOTH = 0.3  # median brightness below which a scan is lifted, so that its damage shows
LUMINANCE = (0.3, 0.59, 0.11)


def _soften(sheet, amount):
    """Pulls the scan's own lights and darks together, so that the damage painted next stays legible."""
    middle = np.median(sheet.colour, axis=0)
    sheet.colour += (middle - sheet.colour) * amount


def _level(sheet, brightness):
    """Scales the scan so that its median has the wanted brightness, whatever wood or paint it started as."""
    middle = float(np.median(sheet.colour @ np.array(LUMINANCE, dtype=np.float32)))
    sheet.tone((brightness / max(middle, 0.05),) * 3)


def _grain(sheet):
    return sheet.wood("grey_boards", 1.5) * np.array(DRY_WOOD_TINT, dtype=np.float32)


def _flakes(sheet, share):
    """Ragged patches, drawn out along the upright grain, that cover roughly `share` of the model."""
    noise = sheet.noise(0.045, sheet.seed, 6, (1.0, 1.0, 0.3)) + 0.2 * sheet.near_edges(0.016)
    threshold = 0.68 - share * 0.36
    return smooth_step(noise, threshold, threshold + 0.025)


def WOOD_INDOORS(sheet, damage):
    """Grey-brown dry wood with the last dark varnish flaking off it."""
    sheet.grey(0.7)
    _soften(sheet, 0.25)
    _level(sheet, 0.33)
    sheet.paint(np.full(len(sheet.colour), 0.45), _grain(sheet))
    sheet.paint(_flakes(sheet, 0.45 - 0.35 * damage) * 0.6, VARNISH, smooth=0.3)
    sheet.smooth *= 0.55
    cracks(sheet, damage, 0.05, sheet.seed + 7)
    settle(sheet, grime=0.3, dust=0.32, damp=0.5, damp_height=_foot(sheet, 0.3))


def _chalky_remnants(sheet, colour, damage):
    """What is left of paint after a century: a thin greyed film in short flecks, thickest at edges and creases."""
    flecks = smooth_step(sheet.noise(0.022, sheet.seed + 13, 4, (1.0, 1.0, 0.25)), 0.42, 0.62)
    hold = 0.35 + 0.65 * sheet.near_edges(0.035)
    thin = 0.28 + 0.62 * flecks * hold
    sheet.paint(thin * (1.0 - 0.35 * damage), colour, smooth=0.18)


def painted(colour):
    """A recipe for painted furniture: grey wood with chalky remnants of `colour`, close to it in value."""
    def recipe(sheet, damage):
        sheet.grey(0.95)
        _soften(sheet, 0.55)
        _level(sheet, 0.38)
        sheet.paint(np.full(len(sheet.colour), 0.35), _grain(sheet) * 0.85)
        _chalky_remnants(sheet, colour, damage)
        sheet.smooth *= 0.55
        cracks(sheet, damage, 0.04, sheet.seed + 7)
        settle(sheet, grime=0.22, dust=0.18, damp=0.45, damp_height=_foot(sheet, 0.25))
        _calm(sheet, 0.2)
    return recipe


def painted_metal_indoors(colour):
    """A recipe for enamelled office metal: one greyed coat, rust only along the edges and in small specks."""
    def recipe(sheet, damage):
        sheet.grey(1.0)
        _soften(sheet, 0.8)
        _level(sheet, 0.4)
        _chalky_remnants(sheet, colour, damage * 0.5)
        specks = smooth_step(sheet.noise(0.018, sheet.seed + 3, 4), 0.62 - 0.08 * damage, 0.7 - 0.08 * damage)
        sheet.paint(specks * 0.55, DULL_RUST, smooth=0.2)
        edges = sheet.near_edges(0.022) * smooth_step(sheet.noise(0.03, sheet.seed + 5), 0.35, 0.65)
        sheet.paint(edges * 0.85, DULL_RUST, smooth=0.2, metal=0.1)
        sheet.smooth *= 0.6
        settle(sheet, grime=0.28, dust=0.2, damp=0.4, damp_height=_foot(sheet, 0.2))
        _calm(sheet, 0.15)
    return recipe


def _calm(sheet, amount):
    """Low value and hue contrast over the whole thing: from the game camera large patches read as camouflage."""
    middle = np.median(sheet.colour, axis=0)
    sheet.colour += (middle - sheet.colour) * amount


def calmed(recipe, amount=0.45):
    """`recipe` with its patches pulled towards the sheet's own middle tone."""
    def age(sheet, damage):
        recipe(sheet, damage)
        _calm(sheet, amount)
    return age


def greyed(recipe, amount):
    """`recipe`, then drained of `amount` of its colour."""
    def age(sheet, damage):
        recipe(sheet, damage)
        sheet.grey(amount)
    return age


def toned(recipe, factor):
    """`recipe`, then darkened by `factor`: things that came out too white."""
    def age(sheet, damage):
        recipe(sheet, damage)
        sheet.tone((factor, factor * 0.97, factor * 0.92))
    return age


def brick_paint(sheet, damage):
    """What was bright red: now a dull dirty brick, darker with rust, never pink. Pale parts stay a dirty grey."""
    saturation = np.ptp(sheet.colour, axis=1)
    reddish = smooth_step(saturation, 0.1, 0.25)[:, None]
    light = (sheet.colour @ np.array(LUMINANCE, dtype=np.float32))[:, None]
    middle = max(float(np.median(light)), 0.05)
    shade = np.clip(0.75 + 0.25 * light / middle, 0.5, 1.2)
    brick = np.array(BRICK, dtype=np.float32) * shade
    pale = np.clip(light * 0.75, 0.1, 0.45) * np.array((1.0, 0.97, 0.9), dtype=np.float32)
    sheet.colour[:] = brick * reddish + pale * (1.0 - reddish)
    specks = smooth_step(sheet.noise(0.03, sheet.seed, 5), 0.6 - 0.14 * damage, 0.68 - 0.14 * damage)
    sheet.paint(specks * 0.7, DULL_RUST, smooth=0.2)
    edges = sheet.near_edges(0.016) * smooth_step(sheet.noise(0.03, sheet.seed + 5), 0.35, 0.65)
    sheet.paint(edges * 0.75, DULL_RUST, smooth=0.2, metal=0.1)
    sheet.smooth *= 0.55
    sheet.metal *= 0.4
    settle(sheet, grime=0.4, dust=0.15, damp=0.5, damp_height=_foot(sheet, 0.15))


def UPHOLSTERY(sheet, damage):
    """Rotten cloth over dry wood: faded, water-ringed, mouldy."""
    middle = float(np.median(sheet.colour @ np.array(LUMINANCE, dtype=np.float32)))
    if middle < DARK_CLOTH:
        sheet.tone((DARK_CLOTH / max(middle, 0.08),) * 3)
    sheet.grey(0.4)
    bleach(sheet, 0.3)
    sheet.tone((0.86, 0.8, 0.72))
    rings = sheet.noise(0.17, sheet.seed, 5)
    threshold = 0.6 - 0.15 * damage
    sheet.paint(smooth_step(rings, threshold, threshold + 0.03) * 0.55, STAIN)
    edge = 1.0 - smooth_step(np.abs(rings - threshold), 0.004, 0.02)
    sheet.paint(edge * 0.6, GRIME)
    mould = smooth_step(sheet.noise(0.016, sheet.seed + 5, 3), 0.64, 0.73)
    blooms = smooth_step(sheet.noise(0.2, sheet.seed + 9, 4), 0.45, 0.62)
    sheet.paint(mould * blooms * 0.8, MOULD)
    sheet.smooth *= 0.3
    sheet.metal *= 0.0
    settle(sheet, grime=0.6, dust=0.35, damp=0.75, damp_height=_foot(sheet, 0.4))


def METAL_INDOORS(sheet, damage):
    """Lacquered or enamelled metal in a damp house: rust from the edges, dust on top."""
    bleach(sheet, 0.45)
    sheet.paint(smooth_step(sheet.noise(0.17, sheet.seed, 6), 0.68 - 0.25 * damage, 0.72 - 0.25 * damage),
                sheet.wood("rusty_metal_04", 0.8), smooth=0.2, metal=0.2)
    rust(sheet, 0.1 + 0.3 * damage, 0.6, sheet.seed + 11)
    run_off(sheet, 0.3 + 0.4 * damage, sheet.seed + 23)
    sheet.smooth *= 0.65
    settle(sheet, grime=0.45, dust=0.4, damp=0.45, damp_height=_foot(sheet, 0.2))


def PLASTIC_INDOORS(sheet, damage):
    """Yellowed, brittle plastic under dust."""
    sheet.grey(0.65)
    sheet.tone((0.78, 0.73, 0.6))
    sheet.smooth *= 0.6
    sheet.metal *= 0.0
    cracks(sheet, damage, 0.07, sheet.seed)
    settle(sheet, grime=0.55, dust=0.45, damp=0.3, damp_height=_foot(sheet, 0.1))


def TARNISHED(sheet, damage):
    """Brass and copper gone brown, green in blotches."""
    sheet.grey(0.25)
    sheet.paint(smooth_step(sheet.noise(0.06, sheet.seed, 5), 0.3, 0.7) * 0.6, TARNISH, smooth=0.3)
    green = smooth_step(sheet.noise(0.045, sheet.seed + 3, 5), 0.66 - 0.18 * damage, 0.72 - 0.18 * damage)
    sheet.paint(green * 0.85, VERDIGRIS, smooth=0.15, metal=0.0)
    sheet.paint(sheet.near_edges(0.008) * 0.45, GRIME, smooth=0.15)
    sheet.smooth *= 0.7
    settle(sheet, grime=0.4, dust=0.4, damp=0.2, damp_height=_foot(sheet, 0.08))


def ENAMEL(sheet, damage):
    """Chipped enamel: crazed and greasy, rust where it has flaked."""
    CERAMIC(sheet, damage)
    rust(sheet, 0.06 + 0.2 * damage, 0.8, sheet.seed + 11)


def PAPER(sheet, damage):
    """Swollen, browned paper and cloth bindings."""
    sheet.grey(0.45)
    bleach(sheet, 0.25)
    sheet.tone((0.84, 0.76, 0.63))
    stains = smooth_step(sheet.noise(0.07, sheet.seed, 5), 0.62 - 0.2 * damage, 0.66 - 0.2 * damage)
    sheet.paint(stains * 0.6, STAIN)
    sheet.paint(smooth_step(sheet.noise(0.009, sheet.seed + 5, 3), 0.68, 0.76) * 0.7, MOULD)
    sheet.smooth *= 0.3
    sheet.metal *= 0.0
    settle(sheet, grime=0.5, dust=0.45, damp=0.55, damp_height=_foot(sheet, 0.1))


def GILT(sheet, damage):
    """A picture frame or clock case whose gold and varnish have gone dull."""
    sheet.grey(0.35)
    sheet.tone((0.82, 0.76, 0.66))
    flaked = smooth_step(sheet.noise(0.04, sheet.seed, 5), 0.66 - 0.15 * damage, 0.69 - 0.15 * damage)
    sheet.paint(flaked, sheet.wood("grey_boards", 1.0), smooth=0.15, metal=0.0)
    sheet.paint(sheet.near_edges(0.01) * 0.35, GRIME)
    sheet.smooth *= 0.6
    sheet.metal *= 0.6
    settle(sheet, grime=0.55, dust=0.5, damp=0.35, damp_height=_foot(sheet, 0.12))


def painted_out(recipe):
    """`recipe` after every bright mark (lettering, logos, labels) is pulled into the surrounding tone."""
    def cleaned(sheet, damage):
        luminance = sheet.colour @ np.array(LUMINANCE, dtype=np.float32)
        middle = float(np.median(luminance))
        bright = smooth_step(luminance, middle + 0.1, middle + 0.2)
        saturated = smooth_step(np.ptp(sheet.colour, axis=1), 0.18, 0.3)
        sheet.paint(np.maximum(bright, saturated), np.median(sheet.colour, axis=0))
        recipe(sheet, damage)
    return cleaned
