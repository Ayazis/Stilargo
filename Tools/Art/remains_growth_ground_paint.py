"""The sheet's cells for the low growth on paving and at wall feet: dense turf, a fern frond, a mossy joint, a tuft and
a rosette seen from above, and moss. Painted light: the game multiplies the sheet down to about a third."""
import math

from remains_growth_paint import bezier, leaf_shape, noise_field, ribbon, speck, stamp, taper, toned, varied

TURF = ((0.55, 0.66, 0.40), (0.65, 0.73, 0.48), (0.46, 0.57, 0.35), (0.58, 0.69, 0.43), (0.70, 0.72, 0.50))
DEAD_STRAW = (0.78, 0.70, 0.50)
MOSS_PATCH_TONE = (1.22, 1.16, 0.95)  # cushions catch the light: warmer and paler than the leaves round them
FERN_GREENS = ((0.55, 0.66, 0.40), (0.47, 0.59, 0.36), (0.63, 0.70, 0.45))
MOSS_GREENS = ((0.45, 0.53, 0.30), (0.58, 0.63, 0.37), (0.35, 0.43, 0.25), (0.56, 0.52, 0.36))


def _turf_blade(canvas, rng, foot_x, height):
    w = canvas.width
    tip = (min(max(foot_x + rng.uniform(-0.2, 0.2) * w, 8.0), w - 8.0), height)
    control = ((foot_x * 0.6 + tip[0] * 0.4), height * rng.uniform(0.75, 1.1))
    colour = DEAD_STRAW if rng.random() < 0.08 else rng.choice(TURF)
    ribbon(canvas, bezier((foot_x, 0.0), control, tip), taper(rng.uniform(3.5, 6.0)), varied(colour, rng),
           rng.randrange(90))


def _turf(canvas, _, rng):
    """A foot so thick that nothing shows through, thinning to single blades at a ragged top."""
    w, h = canvas.width, canvas.height
    for low, high, count in ((0.62, 0.98, 30), (0.38, 0.7, 70), (0.14, 0.42, 110)):
        for _ in range(count):
            foot_x = w * rng.uniform(0.07, 0.93)
            off_centre = (2.0 * foot_x / w - 1.0) ** 2
            _turf_blade(canvas, rng, foot_x, h * rng.uniform(low, high) * (1.0 - 0.35 * off_centre))


def _fern(canvas, _, rng):
    w, h = canvas.width, canvas.height
    rachis = bezier((w / 2, 0), (w * 0.45, h * 0.5), (w * 0.55, h * 0.97), 24)
    for k in range(2, 23):
        base = rachis[k]
        side = 1 if k % 2 else -1
        reach = w * 0.47 * (1.0 - (k / 24) ** 2 * 0.85)
        tip = (base[0] + side * reach, base[1] + h * rng.uniform(0.04, 0.08))
        ribbon(canvas, bezier(base, ((base[0] + tip[0]) / 2, base[1] + 3), tip, 8), leaf_shape(7.5),
               varied(rng.choice(FERN_GREENS), rng), k)
    ribbon(canvas, rachis, taper(3.0, 3), FERN_GREENS[1])


def _moss_specks(canvas, rng, count, place):
    for _ in range(count):
        speck(canvas, place(rng), (rng.uniform(3.5, 6.5), rng.uniform(2.5, 4.5)), rng.uniform(0, math.pi),
              varied(rng.choice(MOSS_GREENS), rng))


def _blade_star(canvas, rng, centre, blades, reach):
    """Grass seen from above: blades radiating from one root."""
    for k in range(blades):
        angle = math.tau * k / blades + rng.uniform(-0.35, 0.35)
        length = reach * rng.uniform(0.55, 1.0)
        tip = (centre[0] + math.cos(angle) * length, centre[1] + math.sin(angle) * length)
        bow = (centre[0] + math.cos(angle + 0.45) * length * 0.55, centre[1] + math.sin(angle + 0.45) * length * 0.55)
        colour = DEAD_STRAW if rng.random() < 0.1 else rng.choice(TURF)
        ribbon(canvas, bezier(centre, bow, tip, 9), taper(rng.uniform(2.8, 4.2)), varied(colour, rng), k)


def _joint(canvas, _, rng):
    """A crack's growth seen from above, running along the cell: a ragged seam of moss with tufts in it."""
    w, h = canvas.width, canvas.height

    def along_seam(x):
        return h / 2 + math.sin(x / w * math.tau * 1.5) * h * 0.09

    def in_seam(rng):
        x = rng.uniform(8, w - 8)
        return (x, along_seam(x) + rng.gauss(0, h * 0.11))

    _moss_specks(canvas, rng, 850, in_seam)
    for k in range(7):
        x = w * (0.1 + 0.13 * k) + rng.uniform(-12, 12)
        _blade_star(canvas, rng, (x, along_seam(x)), 7, rng.uniform(18, 34))
    for _ in range(28):
        speck(canvas, in_seam(rng), (rng.uniform(7, 11), rng.uniform(4, 7)), rng.uniform(0, math.pi),
              varied(rng.choice(MOSS_GREENS), rng))


def _tuft_top(canvas, _, rng):
    centre = (canvas.width / 2, canvas.height / 2)
    for blades, reach in ((19, canvas.width * 0.48), (15, canvas.width * 0.36), (11, canvas.width * 0.22)):
        _blade_star(canvas, rng, centre, blades, reach)


def _rosette(canvas, sprites, rng):
    middle = (canvas.width / 2, canvas.height / 2)
    for count, length in ((11, 122), (8, 80)):
        for k in range(count):
            angle = math.tau * k / count + rng.uniform(-0.25, 0.25)
            colour = DEAD_STRAW if rng.random() < 0.08 else rng.choice(TURF)
            stamp(canvas, toned(sprites.dandelion, varied(colour, rng)), middle,
                  length * rng.uniform(0.8, 1.02), length * 0.44, angle)


def _moss_patch(canvas, _, rng):
    size = canvas.width
    broad = noise_field(size, size, 34.0, 11) * 0.65 + noise_field(size, size, 11.0, 12) * 0.35

    def on_patch(rng):
        while True:
            x, y = rng.uniform(3, size - 3), rng.uniform(3, size - 3)
            out = math.hypot(x - size / 2, y - size / 2) / (size / 2)
            if broad[int(y), int(x)] >= 0.27 + out * 0.42 and out <= 0.97:
                return (x, y)

    _moss_specks(canvas, rng, 2300, on_patch)
    canvas.rgb *= MOSS_PATCH_TONE


GROUND_PAINTERS = {"turf": _turf, "fern": _fern, "joint": _joint, "tuft_top": _tuft_top, "rosette": _rosette,
                   "moss_patch": _moss_patch}
