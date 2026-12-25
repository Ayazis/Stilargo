"""A lived-in shelter: canvas pitched over a ridge pole on two pairs of crossed poles, pegged and weighed down behind,
propped open as an awning in front, with a bed, a crate and a pot under it."""
import math

from mathutils import Vector, noise

from canal_kit import UV_LAYER
from kit.props import at, box, lathe, lump, new_mesh, sheet, tube
from kit.swept_tube import bent_tube, sagging
from remains_base_canvas import AWNING_ZONE, BACK_ZONE, BLANKET_ZONE, PATCH_ZONE, paint_canvas
from remains_base_parts import lashing, noisy_log, old_board, seeded

RIDGE_Y, RIDGE_HEIGHT, RIDGE_HALF = 0.2, 1.48, 1.43
RIDGE_SAG = 0.09
POLE_DROP = 0.095  # how far the ridge pole lies under the cloth's top line
SUPPORT_X = 1.3
HEM_Y, HEM_HALF = 1.28, 1.58
SKIRT_SHARE, SKIRT_LENGTH = 0.9, 0.14  # the last of the cloth lies out flat on the ground
AWNING_Y, AWNING_HEIGHT, AWNING_HALF = -0.46, 1.23, 1.5
PEGS = (0.0, 0.34, 0.66, 1.0)  # where along its width the back is pegged out
CLOTH = 0.008
FOLD_WIDTH = 0.026  # of the cloth's width: a little over one cell of its grid, or folds fall between
BRICK = (0.22, 0.105, 0.065)
AWNING_ANCHORS = (0.02, 0.36, 0.67, 0.98)  # where the awning's creases are pulled from
# Which side of the roof, then u from, u to, down from, down to.
PATCHES = (("awning", 0.56, 0.72, 0.28, 0.82), ("back", 0.18, 0.34, 0.3, 0.55))
PATCH_LIFT = 0.012


def _wrinkle(x, y, scale, seed):
    return noise.noise(Vector((x * scale, y * scale, seed)))


def _bay_of(u, anchors=PEGS):
    """0 at an anchor, 1 half way between two."""
    for low, high in zip(anchors, anchors[1:]):
        if low <= u <= high:
            return math.sin(math.pi * (u - low) / (high - low))
    return 0.0


def _folds(u, down, anchors=PEGS):
    """Tension ridges fanning from every anchor up towards the ridge pole."""
    lift = 0.0
    for peg in anchors:
        for lean in (-0.11, 0.0, 0.09):
            off = u - peg - lean * (1.0 - down) - 0.012 * _wrinkle(peg * 9.0, down, 3.0, lean * 20.0)
            lift += math.exp(-(off / FOLD_WIDTH) ** 2) * (0.075 if lean == 0.0 else 0.05)
    return lift * math.sin(min(1.0, down * 1.15) * math.pi * 0.72)


def _ridge_height(u):
    return RIDGE_HEIGHT - RIDGE_SAG * math.sin(math.pi * min(1.0, max(0.0, u * 1.1 - 0.05)))


def _back_point(u, down):
    x = (u - 0.5) * 2.0 * (RIDGE_HALF + (HEM_HALF - RIDGE_HALF) * down)
    slope = min(1.0, down / SKIRT_SHARE)
    skirt = max(0.0, down - SKIRT_SHARE) / (1.0 - SKIRT_SHARE)
    spot = Vector((x, RIDGE_Y + (HEM_Y - RIDGE_Y) * slope + SKIRT_LENGTH * skirt, _ridge_height(u) * (1.0 - slope)))
    out = Vector((0.0, RIDGE_HEIGHT, HEM_Y - RIDGE_Y)).normalized()
    belly = -0.15 * _bay_of(u) ** 2 * math.sin(math.pi * slope) ** 1.6
    creases = 0.015 * math.sin(x * 19.0 + 4.0 * _wrinkle(x, down, 2.5, 1.0)) * math.sin(math.pi * slope)
    spot += out * (belly + creases + _folds(u, slope) * (1.0 - skirt))
    spot.z += 0.1 * _bay_of(u) ** 2 * slope ** 7 * (1.0 - skirt) + 0.02 * skirt * _wrinkle(x, down * 4.0, 6.0, 2.0)
    spot.z = max(0.014, spot.z)
    return spot


def _awning_point(u, down):
    x = (u - 0.5) * 2.0 * (RIDGE_HALF + (AWNING_HALF - RIDGE_HALF) * down)
    y = RIDGE_Y + (AWNING_Y - RIDGE_Y) * down
    z = _ridge_height(u) + (AWNING_HEIGHT - _ridge_height(u)) * down
    between = math.sin(math.pi * u)
    hollow = 0.09 * _bay_of(u, AWNING_ANCHORS) * math.sin(math.pi * down)
    belly = hollow + 0.1 * between * math.sin(math.pi * down) + 0.14 * between ** 2 * down ** 3
    ripple = 0.026 * math.sin(x * 11.0 + 5.0 * _wrinkle(x, down, 2.0, 4.0)) * math.sin(math.pi * down * 0.8)
    creases = 1.3 * _folds(u, down, AWNING_ANCHORS)
    return Vector((x, y + 0.04 * between * down ** 3, z - belly + ripple + creases))


# Each side of the roof: its surface and the way out of it.
ROOF_SIDES = {"back": (_back_point, Vector((0.0, RIDGE_HEIGHT, HEM_Y - RIDGE_Y)).normalized()),
              "awning": (_awning_point, Vector((0.0, -0.3, 1.0)).normalized())}


def _back_shade(u, down):
    """Creases catch the light and the hollows between hold grime: the folds still read under an overcast sky."""
    return 0.94 + 3.0 * _folds(u, down) - 0.14 * _bay_of(u) ** 2 * math.sin(math.pi * down)


def _awning_shade(u, down):
    return 0.95 + 2.2 * _folds(u, down, AWNING_ANCHORS) - 0.12 * _bay_of(u, AWNING_ANCHORS) * math.sin(math.pi * down)


def _zoned(mesh, cells, point, keep, material, zone):
    """A cloth whose UVs fill one zone of the shared sheet."""
    first = len(mesh.bm.faces)
    sheet(mesh, cells, point, keep, CLOTH, material, (1.0, zone[1] - zone[0]), stray=0.25)
    uv = mesh.bm.loops.layers.uv[UV_LAYER]
    mesh.bm.faces.ensure_lookup_table()
    for face in mesh.bm.faces[first:]:
        for loop in face.loops:
            loop[uv].uv.y += zone[0]


def _frayed(u, down):
    edge = min(u, 1.0 - u)
    if edge < 0.035 * _wrinkle(u * 3.0, down * 9.0, 1.0, 8.0):
        return False
    return down < 0.99 or _wrinkle(u * 30.0, 0.0, 1.0, 5.0) > -0.2


def _canvas(mesh, canvas):
    _zoned(mesh, (60, 22), _back_point, _frayed, canvas, BACK_ZONE)
    _zoned(mesh, (58, 12), _awning_point, _frayed, canvas, AWNING_ZONE)


def _patch(mesh, canvas, place, rng):
    """A square of other canvas sewn over a hole, riding on the roof's folds."""
    side, left, right, top, bottom = place
    surface, out = ROOF_SIDES[side]

    def point(a, b):
        skew = 0.014 * _wrinkle(a * 2.0, b * 2.0, 1.0, left * 30.0)
        return surface(left + (right - left) * a + skew, top + (bottom - top) * b + skew) + out * PATCH_LIFT

    _zoned(mesh, (8, 8), point, lambda a, b: True, canvas, PATCH_ZONE)
    edge = [(i / 9.0, 0.06) for i in range(10)] + [(0.94, i / 9.0) for i in range(10)]
    edge += [(1.0 - i / 9.0, 0.94) for i in range(10)] + [(0.06, 1.0 - i / 9.0) for i in range(10)]
    for a, b in edge:
        start = point(a, b) + out * 0.009
        lean = Vector((rng.uniform(-0.02, 0.02), rng.uniform(-0.012, 0.012), rng.uniform(-0.012, 0.012)))
        tube(mesh, [start - lean, start + lean], 0.0035, "Rope", 4)


def _ridge_and_supports(mesh):
    ridge = [(x, RIDGE_Y, _ridge_height(x / (2.0 * RIDGE_HALF) + 0.5) - POLE_DROP)
             for x in (-1.56, -1.3, -0.65, 0.0, 0.65, 1.3, 1.56)]
    bent_tube(mesh, ridge, 0.036, "GreyWoodDark", 0.3, 8)
    for x in (-SUPPORT_X, SUPPORT_X):
        for n, (foot, lean) in enumerate(((-0.55, 0.11), (0.62, -0.11))):
            shift = x + (0.035 if n else -0.035)
            noisy_log(mesh, (shift, RIDGE_Y + foot, -0.02), (shift, RIDGE_Y + lean, 1.66), 0.036,
                      "GreyWoodDark", f"support {x} {n}", sides=8)
        lashing(mesh, (x, RIDGE_Y, 1.35), (1.0, 0.0, 0.0), 0.06, 3)


def _peg(mesh, spot, name):
    noisy_log(mesh, (spot[0], spot[1], -0.03), (spot[0] * 1.03, spot[1] * 1.04, 0.15), 0.022, "GreyWoodDark", name)


def _props_and_ropes(mesh):
    for side in (-1.0, 1.0):
        corner = _awning_point(0.5 + side * 0.48, 1.0)
        noisy_log(mesh, (corner.x + side * 0.03, corner.y - 0.08, -0.02), (corner.x, corner.y, corner.z + 0.09),
                  0.028, "GreyWoodDark", f"awning prop {side}", sides=8)
        lashing(mesh, (corner.x, corner.y, corner.z), (0.0, 0.0, 1.0), 0.03, 3)
        peg = (side * 1.68, AWNING_Y - 0.66, 0.05)
        tube(mesh, sagging(corner, peg, 0.05), 0.007, "Burlap", 4)
        _peg(mesh, peg, f"front peg {side}")
        ridge_end = (side * 1.56, RIDGE_Y, _ridge_height(0.5 + side * 0.5) - POLE_DROP)
        back = (side * 1.7, RIDGE_Y + 0.75, 0.05)
        tube(mesh, sagging(ridge_end, back, 0.04), 0.007, "Burlap", 4)
        _peg(mesh, back, f"ridge peg {side}")


def _brick(mesh, centre, turn):
    box(mesh, BRICK, "Brick", at(*centre, rz=turn[2], rx=turn[0], ry=turn[1]), 0.012)


def _weights(mesh, rng):
    """Bricks and stones along the flat of the hem, and a few spare beside it."""
    for n, u in enumerate((0.03, 0.15, 0.28, 0.4, 0.52, 0.68, 0.79, 0.88, 0.97)):
        spot = _back_point(u, 0.955)
        centre = (spot.x + rng.uniform(-0.04, 0.04), spot.y + rng.uniform(-0.02, 0.03), spot.z + 0.045)
        if n % 3 == 2:
            size = rng.uniform(0.15, 0.22)
            lump(mesh, centre, (size, size * 0.8, size * 0.6), "OldConcrete", rng, 0.25)
        else:
            _brick(mesh, centre, (rng.uniform(-8, 8), rng.uniform(-6, 6), rng.uniform(-35, 35)))
    for x, y, z, turn in ((-1.56, 0.98, 0.033, 72.0), (-1.53, 0.96, 0.1, 104.0), (1.55, 1.12, 0.033, -55.0)):
        _brick(mesh, (x, y, z), (0.0, 0.0, turn))


def _blanket_point(u, v):
    x = -1.05 + 1.6 * u
    y = -0.5 + 0.68 * v
    fold = 0.04 * math.exp(-((u - 0.62 - 0.1 * v) / 0.05) ** 2)
    rumple = 0.022 * _wrinkle(x, y, 5.0, 9.0) + 0.012 * _wrinkle(x, y, 13.0, 3.0)
    return Vector((x, y + 0.035 * _wrinkle(x, y, 2.0, 6.0), 0.07 + fold + rumple - 0.05 * (2.0 * v - 1.0) ** 6))


def _bed(mesh, canvas, rng):
    _zoned(mesh, (22, 10), _blanket_point, lambda u, v: True, canvas, BLANKET_ZONE)
    noisy_log(mesh, (0.72, -0.46, 0.13), (0.7, 0.14, 0.13), 0.125, "Burlap", "shelter roll", sides=14)
    for y in (-0.3, -0.02):
        lashing(mesh, (0.71, y, 0.13), (0.0, 1.0, 0.0), 0.125, 2, "Rope")
    lump(mesh, (-0.84, -0.16, 0.12), (0.32, 0.46, 0.13), "Burlap", rng, 0.16)


def _crate(mesh, centre, turn, rng):
    """An open crate of old planks, with something rolled up in it."""
    spin = at(*centre, 0.0, rz=turn)
    width, depth = 0.54, 0.4

    def plank(start, end, breadth, front):
        old_board(mesh, spin @ Vector(start), spin @ Vector(end), breadth, 0.018, rng, "GreyWoodDark",
                  spin.to_3x3() @ Vector(front), 0.8)

    for y, face in ((-depth / 2, -1.0), (depth / 2, 1.0)):
        for z in (0.07, 0.21):
            plank((-width / 2, y, z), (width / 2, y, z), 0.11, (0.0, face, 0.0))
    for x, face in ((-width / 2, -1.0), (width / 2, 1.0)):
        for z in (0.07, 0.21):
            plank((x, -depth / 2, z), (x, depth / 2, z), 0.11, (face, 0.0, 0.0))
    for n in range(3):
        y = (n - 1) * 0.13
        plank((-width / 2, y, 0.025), (width / 2, y, 0.025), 0.115, (0.0, 0.0, 1.0))
    noisy_log(mesh, spin @ Vector((-0.2, 0.05, 0.11)), spin @ Vector((0.19, 0.01, 0.12)), 0.085, "Burlap",
              "crate roll", sides=12)


def _pot(mesh, spot, rng):
    """A cooking pot on three stones with its bail laid over, and a mug beside it."""
    x, y = spot
    lathe(mesh, [(0.0, 0.07), (0.1, 0.07), (0.14, 0.1), (0.15, 0.2), (0.135, 0.245), (0.152, 0.26),
                 (0.136, 0.262), (0.122, 0.24), (0.13, 0.14), (0.0, 0.11)], "RustedMetal", at(x, y, 0.0), sides=20)
    bent_tube(mesh, [(x - 0.148, y, 0.235), (x - 0.11, y - 0.14, 0.27), (x + 0.11, y - 0.14, 0.27),
                     (x + 0.148, y, 0.235)], 0.007, "RustedMetal", 0.08, 5)
    for n in range(3):
        angle = math.tau * n / 3 + 0.5
        lump(mesh, (x + 0.13 * math.cos(angle), y + 0.13 * math.sin(angle), 0.035), (0.12, 0.1, 0.085),
             "OldConcrete", rng, 0.25)
    lathe(mesh, [(0.0, 0.0), (0.042, 0.0), (0.046, 0.095), (0.039, 0.095), (0.036, 0.012), (0.0, 0.012)],
          "RustedMetal", at(x - 0.29, y + 0.05, 0.0), sides=14)


def tarp_shelter():
    mesh = new_mesh()
    rng = seeded("shelter")
    canvas = paint_canvas(((BACK_ZONE, _back_shade), (AWNING_ZONE, _awning_shade)))
    _canvas(mesh, canvas)
    for place in PATCHES:
        _patch(mesh, canvas, place, rng)
    _ridge_and_supports(mesh)
    _props_and_ropes(mesh)
    _weights(mesh, rng)
    _bed(mesh, canvas, rng)
    _crate(mesh, (0.92, -0.72), 17.0, rng)
    _pot(mesh, (-0.45, -0.88), rng)
    return mesh
