"""The scans' aged texture sheets (build_room_props.py): logos painted out, then a century of grime, damp, dust, rust
and lost paint laid over each, placed by where every texel sits on the finished model. Colours are sRGB."""
import numpy as np

from canal_kit import MODEL_ROOT
from kit.scan_sheets import Sheet, inpaint, read, smooth_step

SCANNED = MODEL_ROOT / "Scanned"
COOKER = "Tools/Art/Sources/electric_stove/textures/electric_stove"

GRIME = (0.19, 0.17, 0.13)
DUST = (0.49, 0.47, 0.41)
DAMP = (0.14, 0.14, 0.10)
RUST = (0.33, 0.17, 0.08)
RUST_DARK = (0.17, 0.09, 0.055)
MOULD = (0.20, 0.22, 0.14)
BAKELITE = (0.11, 0.09, 0.075)
KNOB_X = (-0.107, -0.049, 0.068, 0.126, 0.186)
KNOB_Z = 0.787


def _scanned_sheet(slot, model):
    path = SCANNED / model / f"{model}_"
    mask = read(f"{path}mask.png")
    return Sheet(slot, read(f"{path}albedo.png"), read(f"{path}normal.png"), mask[..., 3], mask[..., 0])


def _settle(sheet, grime=0.6, dust=0.55, damp=0.6, damp_height=0.3):
    """What every abandoned thing carries: blotched grime, pale dust on top, a damp mouldy foot."""
    sheet.mottle(0.09, 5, 0.22)
    blotches = smooth_step(sheet.noise(0.16, 11, 5), 0.42, 0.68)
    sheet.paint(blotches * grime, GRIME, smooth=0.1)
    streaks = smooth_step(sheet.noise(0.05, 23, 4, (1.0, 1.0, 0.14)), 0.52, 0.72)
    sheet.paint(streaks * grime * 0.8, GRIME, smooth=0.12)
    low = 1.0 - smooth_step(sheet.position[:, 2] + (sheet.noise(0.12, 29) - 0.5) * 0.35, 0.02, damp_height)
    sheet.paint(low * damp, DAMP, smooth=0.25)
    sheet.paint(low * smooth_step(sheet.noise(0.035, 31), 0.55, 0.7) * damp, MOULD)
    settled = smooth_step(sheet.up, 0.55, 0.92) * (0.35 + 0.65 * smooth_step(sheet.noise(0.07, 37, 5), 0.35, 0.65))
    sheet.paint(settled * dust, DUST, smooth=0.08)
    speckle = smooth_step(sheet.noise(0.012, 41, 3), 0.66, 0.76)
    sheet.paint(speckle * 0.55, GRIME)


def _rust(sheet, share, edge_bias=0.45, seed=51):
    """Rust blooming from the creases and breaking out in patches; `share` is roughly how much is taken."""
    patches = sheet.noise(0.085, seed, 5) + edge_bias * sheet.near_edges(0.022) * sheet.noise(0.02, seed + 3) * 1.6
    threshold = 0.74 - share * 0.4
    halo = smooth_step(patches, threshold - 0.08, threshold + 0.02)
    core = smooth_step(patches, threshold + 0.01, threshold + 0.06)
    sheet.paint(halo * 0.6, RUST, smooth=0.2)
    crust = RUST_DARK + (np.array(RUST) - RUST_DARK) * smooth_step(sheet.noise(0.01, seed + 7), 0.35, 0.65)[:, None]
    sheet.paint(core, crust, smooth=0.14, metal=0.05)


def _peeled(sheet, share, seed, paint_colour):
    """Old paint mostly gone, silver-grey weathered wood under what is left of it."""
    sheet.grey(0.9)
    sheet.tone(paint_colour)
    wood = sheet.wood("grey_boards", 1.5) * 1.12
    bare = smooth_step(sheet.noise(0.11, seed, 6) + 0.3 * sheet.near_edges(0.018), 0.56 - share * 0.3, 0.6 - share * 0.3)
    rim = smooth_step(sheet.noise(0.11, seed, 6) + 0.3 * sheet.near_edges(0.018), 0.53 - share * 0.3, 0.56 - share * 0.3)
    sheet.paint(rim * (1 - bare) * 0.6, GRIME)
    sheet.paint(bare, wood, smooth=0.14)


def age_television(obj):
    sheet = _scanned_sheet("ScanTelevision", "Television_01")
    for box in ((752, 1402, 962, 1466), (1028, 1484, 1072, 1694), (1696, 96, 1770, 246)):
        inpaint(sheet.albedo, box)
    sheet.lay_on(obj)
    sheet.grey(0.6)
    # Sun-bleached and chalked over: the case reads grey, not black.
    sheet.colour = 0.2 + sheet.colour * 0.78
    sheet.tone((0.98, 1.0, 0.92))
    sheet.smooth *= 0.55
    sheet.metal *= 0.3
    _settle(sheet, grime=0.65, dust=0.6, damp=0.5, damp_height=0.16)
    sheet.save()


def _cooker_knobs(position):
    """The knobs on the finished model, so they stay dark against the enamel."""
    off_centre = np.min([np.hypot(position[:, 0] - x, position[:, 2] - KNOB_Z) for x in KNOB_X], axis=0)
    return (1.0 - smooth_step(off_centre, 0.021, 0.024)) * (position[:, 1] < -0.265)


def age_cooker(obj):
    maps = {name: read(f"{COOKER}_{name}_2k.exr") for name in ("rough", "metal", "nor_gl")}
    sheet = Sheet("ScanCooker", read(f"{COOKER}_diff_2k.jpg"), maps["nor_gl"], 1.0 - maps["rough"][..., 0],
                  maps["metal"][..., 0])
    inpaint(sheet.albedo, (1350, 1968, 1382, 2038))
    sheet.lay_on(obj)
    sheet.grey(0.5)
    sheet.tone((0.8, 0.78, 0.68))
    sheet.smooth *= 0.7
    sheet.metal *= 0.5
    _settle(sheet, grime=0.62, dust=0.45, damp=0.65, damp_height=0.34)
    _rust(sheet, 0.12, edge_bias=0.6)
    chips = sheet.noise(0.032, 71, 4) + 0.1 * sheet.near_edges(0.03)
    sheet.paint(smooth_step(chips, 0.69, 0.705), (0.24, 0.22, 0.2), smooth=0.3, metal=0.0)
    sheet.paint(smooth_step(chips, 0.72, 0.735), RUST_DARK, smooth=0.12)
    sheet.paint(_cooker_knobs(sheet.position), BAKELITE, smooth=0.45, metal=0.0)
    sheet.save()


def age_toolbox(obj):
    sheet = _scanned_sheet("ScanToolbox", "metal_toolbox")
    centre, radius = np.array((441.0, 163.0)), 56.0
    inpaint(sheet.albedo, (383, 105, 499, 221), lambda x, y: np.hypot(x - centre[0], y - centre[1]) < radius)
    sheet.lay_on(obj)
    sheet.grey(0.45)
    sheet.tone((0.86, 0.87, 0.82))
    sheet.smooth *= 0.6
    _settle(sheet, grime=0.55, dust=0.4, damp=0.45, damp_height=0.08)
    _rust(sheet, 0.24, edge_bias=0.6, seed=83)
    sheet.save()


def age_chair(obj):
    sheet = _scanned_sheet("ScanChair", "painted_wooden_chair_02")
    sheet.lay_on(obj)
    _peeled(sheet, 0.35, 91, (0.72, 0.74, 0.69))
    sheet.smooth *= 0.6
    _settle(sheet, grime=0.55, dust=0.35, damp=0.55, damp_height=0.25)
    sheet.save()


def age_table(obj):
    sheet = _scanned_sheet("ScanTable", "painted_wooden_table")
    sheet.lay_on(obj)
    _peeled(sheet, 0.5, 97, (0.98, 1.0, 0.92))
    sheet.smooth *= 0.55
    _settle(sheet, grime=0.4, dust=0.35, damp=0.6, damp_height=0.3)
    sheet.paint(smooth_step(sheet.noise(0.2, 101, 5), 0.56, 0.68) * smooth_step(sheet.up, 0.7, 0.9) * 0.3, GRIME)
    sheet.save()


def age_bed(obj):
    sheet = _scanned_sheet("ScanBed", "old_bed_frame")
    sheet.lay_on(obj)
    sheet.grey(0.25)
    sheet.tone((0.66, 0.64, 0.58))
    sheet.smooth *= 0.65
    _settle(sheet, grime=0.5, dust=0.25, damp=0.45, damp_height=0.3)
    _rust(sheet, 0.55, edge_bias=0.25, seed=107)
    sheet.save()


def age_nightstand(obj):
    sheet = _scanned_sheet("ScanNightstand", "painted_wooden_nightstand")
    sheet.lay_on(obj)
    _peeled(sheet, 0.45, 113, (0.94, 0.95, 0.88))
    sheet.smooth *= 0.55
    _settle(sheet, grime=0.6, dust=0.4, damp=0.55, damp_height=0.2)
    sheet.save()


# Slot: (the model its sheet is laid out on, how it ages).
SHEETS = {
    "ScanTelevision": ("Television", age_television),
    "ScanCooker": ("Cooker", age_cooker),
    "ScanToolbox": ("Toolbox", age_toolbox),
    "ScanChair": ("TableSet", age_chair),
    "ScanTable": ("TableSet", age_table),
    "ScanBed": ("BedSingle", age_bed),
    "ScanNightstand": ("BedsideTable", age_nightstand),
}
