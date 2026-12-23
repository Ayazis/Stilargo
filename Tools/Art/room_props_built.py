"""The room props modelled from scratch (build_room_props.py): box stove, tube armchair, kitchen counter with its sink,
fridge, radiator and the loose boards. Layouts only; the shapes come from kit.props."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit.furniture import chamfer_box, loft, torus
from kit.props import (about, at, box, dent, fillet, helix, lathe, lump, move_since, new_mesh, paint_face, placed,
                       plank, rod, rounded_box, rounded_rect, sheet, slab, tube)


# ---------------------------------------------------------------- box stove

PIPE_X, PIPE_Y = -0.085, 0.09
PIPE_RADIUS = 0.062
PIPE_TOP = 2.4
FLANGE_RADIUS = 0.085
ELBOW = 0.14
BACK_WALL = 0.25
BODY_FRONT = -0.17


def build_stove():
    """A cast iron box stove on curved legs, its door hanging open a crack, the pipe turning back into the wall."""
    rng = random.Random("stove")
    mesh = new_mesh()
    _stove_body(mesh)
    _stove_top(mesh)
    for sx in (-1, 1):
        for y, lean in ((-0.15, -1), (0.16, 1)):
            _cabriole_leg(mesh, sx, y, lean)
    _stove_door(mesh)
    _stove_sides(mesh)
    move_since(mesh, 0, about((0.0, 0.0, 0.0), ry=1.1))
    _stove_pipe(mesh)
    for _ in range(26):
        size = (rng.uniform(0.02, 0.08), rng.uniform(0.02, 0.06), rng.uniform(0.008, 0.025))
        lump(mesh, (rng.uniform(-0.1, 0.12), rng.uniform(-0.2, -0.18), 0.008), size, "FadedPlastic", rng, 0.5)
    return mesh


def _stove_body(mesh):
    slab(mesh, (-0.23, BODY_FRONT, 0.215), (0.23, 0.2, 0.68), "CastIron", 0.012)
    slab(mesh, (-0.252, -0.195, 0.19), (0.252, 0.218, 0.22), "CastIron", 0.012)
    slab(mesh, (-0.242, -0.182, 0.218), (0.242, 0.21, 0.235), "CastIron", 0.007)
    for x in (-0.228, 0.228):
        for y in (BODY_FRONT + 0.004, 0.196):
            rod(mesh, (x, y, 0.22), (x, y, 0.68), 0.016, "CastIron")


def _stove_top(mesh):
    slab(mesh, (-0.245, -0.19, 0.668), (0.245, 0.215, 0.69), "CastIron", 0.008)
    slab(mesh, (-0.266, -0.222, 0.688), (0.266, 0.232, 0.722), "CastIron", 0.013)
    plate = [(0.0, 0.0), (0.112, 0.0), (0.112, 0.012), (0.098, 0.018), (0.09, 0.011), (0.072, 0.011), (0.066, 0.02),
             (0.02, 0.022), (0.0, 0.022)]
    lathe(mesh, plate, "CastIron", at(0.085, -0.075, 0.72))
    slab(mesh, (0.045, -0.084, 0.741), (0.125, -0.066, 0.749), "RustedMetal", 0.003)
    collar = [(0.0, 0.0), (0.092, 0.0), (0.092, 0.012), (0.076, 0.018), (0.072, 0.045), (0.0, 0.045)]
    lathe(mesh, collar, "CastIron", at(PIPE_X, PIPE_Y, 0.72))


def _cabriole_leg(mesh, sx, y, lean):
    knee = (sx * 0.224, y + lean * 0.03, 0.14)
    path = fillet([(sx * 0.2, y, 0.215), knee, (sx * 0.212, y + lean * 0.01, 0.055),
                   (sx * 0.236, y + lean * 0.04, 0.012)], 0.06)
    tube(mesh, path, lambda s: 0.038 - 0.024 * math.sin(math.pi * min(1.0, s * 1.15)) * s - 0.012 * s, "CastIron")
    lathe(mesh, [(0.0, 0.0), (0.024, 0.0), (0.02, 0.018), (0.0, 0.022)], "CastIron",
          at(sx * 0.238, y + lean * 0.042, 0.0), sides=16)


def _stove_door(mesh):
    """The fire door with its wheel rosette, swung a little on its hinges over the dark mouth."""
    slab(mesh, (-0.142, BODY_FRONT - 0.004, 0.302), (0.142, BODY_FRONT + 0.01, 0.6), "Shade", 0.002)
    for low, high in (((-0.172, 0.6), (0.172, 0.632)), ((-0.172, 0.27), (0.172, 0.302)),
                      ((-0.172, 0.302), (-0.142, 0.6)), ((0.142, 0.302), (0.172, 0.6))):
        slab(mesh, (low[0], BODY_FRONT - 0.022, low[1]), (high[0], BODY_FRONT, high[1]), "CastIron", 0.007)
    start = len(mesh.bm.verts)
    face = BODY_FRONT - 0.034
    slab(mesh, (-0.14, face, 0.305), (0.14, face + 0.018, 0.597), "CastIron", 0.007)
    centre = (0.0, face - 0.004, 0.451)
    upright = Matrix.Translation(centre) @ Matrix.Rotation(math.pi / 2, 4, "X")
    for radius, thickness in ((0.085, 0.009), (0.062, 0.005), (0.02, 0.009)):
        with placed(mesh, upright):
            torus(mesh, Matrix(), radius, thickness, "CastIron", segments=36, sides=8)
    for i in range(6):
        angle = math.tau * i / 6
        tip = (centre[0] + 0.062 * math.cos(angle), centre[1], centre[2] + 0.062 * math.sin(angle))
        rod(mesh, centre, tip, 0.007, "CastIron", 8)
    for z in (0.35, 0.55):
        rod(mesh, (-0.15, face, z - 0.028), (-0.15, face, z + 0.028), 0.011, "RustedMetal")
    rod(mesh, (0.112, face, 0.45), (0.112, face - 0.016, 0.45), 0.007, "RustedMetal")
    tube(mesh, [(0.112, face - 0.016, 0.45), (0.116, face - 0.018, 0.40)], 0.008, "RustedMetal")
    move_since(mesh, start, about((-0.15, face, 0.45), rz=-5))
    slab(mesh, (-0.12, BODY_FRONT - 0.014, 0.236), (0.12, BODY_FRONT, 0.268), "CastIron", 0.005)
    lathe(mesh, [(0.0, 0.0), (0.012, 0.004), (0.014, 0.016), (0.0, 0.022)], "RustedMetal",
          at(0.0, BODY_FRONT - 0.014, 0.252, rx=90), sides=14)


def _stove_sides(mesh):
    for side in (-1, 1):
        x = side * 0.234
        for low, high in (((-0.13, 0.28), (0.16, 0.3)), ((-0.13, 0.6), (0.16, 0.62)),
                          ((-0.13, 0.3), (-0.11, 0.6)), ((0.14, 0.3), (0.16, 0.6))):
            slab(mesh, (x - 0.007, low[0], low[1]), (x + 0.007, high[0], high[1]), "CastIron", 0.005)
        upright = Matrix.Translation((x, 0.015, 0.45)) @ Matrix.Rotation(math.pi / 2, 4, "Y")
        with placed(mesh, upright):
            torus(mesh, Matrix(), 0.072, 0.007, "CastIron", segments=32, sides=8)


def _stove_pipe(mesh):
    centre_line = PIPE_TOP - FLANGE_RADIUS
    turn = (PIPE_Y + ELBOW, centre_line - ELBOW)
    path = [(PIPE_X, PIPE_Y, 0.74), (PIPE_X - 0.012, PIPE_Y + 0.004, 1.45), (PIPE_X, PIPE_Y, turn[1])]
    path += [(PIPE_X, turn[0] - ELBOW * math.cos(a), turn[1] + ELBOW * math.sin(a))
             for a in (math.pi / 2 * i / 10 for i in range(1, 11))]
    path.append((PIPE_X, BACK_WALL, centre_line))
    tube(mesh, path, PIPE_RADIUS, "CastIron", sides=24)
    for x, z, height in ((PIPE_X, 0.765, 0.05), (PIPE_X - 0.008, 1.2, 0.03), (PIPE_X - 0.01, 1.62, 0.045),
                         (PIPE_X, turn[1] - 0.02, 0.04)):
        band = [(0.0, 0.0), (PIPE_RADIUS + 0.006, 0.0), (PIPE_RADIUS + 0.01, height / 2),
                (PIPE_RADIUS + 0.006, height), (0.0, height)]
        lathe(mesh, band, "RustedMetal", at(x, PIPE_Y, z - height / 2), sides=24)
    flange = [(0.0, 0.0), (FLANGE_RADIUS, 0.0), (FLANGE_RADIUS - 0.006, 0.012), (PIPE_RADIUS + 0.008, 0.016), (0.0, 0.016)]
    lathe(mesh, flange, "CastIron", at(PIPE_X, BACK_WALL, centre_line, rx=90), sides=28)


# ---------------------------------------------------------------- tube armchair

ARM_TUBE = 0.019
SEAT_TUBE = 0.015
SEAT_Z = 0.33
SEAT_FRONT, SEAT_BACK = -0.3, 0.2
SEAT_HALF = 0.285
BACK_TOP = (0.34, 0.83)


def build_armchair():
    """A rusted tube frame: bent arm loops, a barred back and a sprung seat that has rotted to rags."""
    rng = random.Random("armchair")
    mesh = new_mesh()
    for side in (-1, 1):
        _arm_loop(mesh, side)
    _chair_back(mesh, rng)
    _chair_seat(mesh, rng)
    _chair_rags(mesh, rng)
    for vert in mesh.bm.verts:
        # The back right leg has buckled, so the frame has settled onto that corner.
        u = min(1.0, max(0.0, vert.co.x / 0.62 + 0.5))
        v = min(1.0, max(0.0, vert.co.y / 0.7 + 0.5))
        vert.co.z = max(0.0, vert.co.z - 0.045 * u * v * min(1.0, vert.co.z / 0.2))
    return mesh


def _arm_loop(mesh, side):
    """One side: front leg up, bent back into the arm, down behind and splayed out into the rear leg."""
    x = side * 0.325
    points = [(side * 0.33, -0.345, 0.012), (x, -0.325, 0.545), (x, 0.17, 0.565), (x, 0.255, 0.31),
              (side * 0.33, 0.35, 0.012)]
    tube(mesh, fillet(points, 0.085, 8), ARM_TUBE, "RustedMetal", sides=14)
    for y in (-0.345, 0.35):
        lathe(mesh, [(0.0, 0.0), (0.024, 0.0), (0.022, 0.02), (0.0, 0.022)], "Shade",
              at(side * 0.33, y, 0.0), sides=14)
    rod(mesh, (x, -0.33, SEAT_Z - 0.012), (side * SEAT_HALF, -0.29, SEAT_Z - 0.012), 0.012, "RustedMetal")
    rod(mesh, (x, 0.245, SEAT_Z), (side * SEAT_HALF, SEAT_BACK, SEAT_Z), 0.012, "RustedMetal")


def _chair_back(mesh, rng):
    half = 0.27
    top_y, top_z = BACK_TOP
    foot = (SEAT_BACK - 0.01, SEAT_Z - 0.02)
    outline = [(-half, foot[0], foot[1]), (-half, top_y, top_z), (half, top_y, top_z), (half, foot[0], foot[1])]
    tube(mesh, fillet(outline, 0.08, 8), ARM_TUBE - 0.002, "RustedMetal", sides=14)
    point = lambda x, share: (x, foot[0] + (top_y - foot[0]) * share, foot[1] + (top_z - foot[1]) * share)
    for share in (0.14, 0.9):
        rod(mesh, point(-half, share), point(half, share), 0.009, "RustedMetal")
    for i, x in enumerate((-0.18, -0.09, 0.0, 0.09, 0.18)):
        belly = lambda s: (x + rng.uniform(-0.004, 0.004), point(x, s)[1] + 0.035 * math.sin(math.pi * s), point(x, s)[2])
        if i == 3:
            # One bar has let go at the top and sprung out.
            path = [belly(0.14 + 0.5 * s / 6) for s in range(7)]
            path.append((x + 0.05, path[-1][1] - 0.06, path[-1][2] + 0.03))
        else:
            path = [belly(0.14 + 0.76 * s / 10) for s in range(11)]
        tube(mesh, path, 0.0075, "RustedMetal", sides=8)


def _seat_dip(x, y):
    across = math.cos(math.pi / 2 * min(1.0, abs(x) / SEAT_HALF)) ** 2
    along = math.cos(math.pi / 2 * min(1.0, abs(y + 0.05) / 0.25)) ** 2
    return 0.09 * across * along


def _chair_seat(mesh, rng):
    ring = [(-SEAT_HALF, SEAT_FRONT, SEAT_Z), (SEAT_HALF, SEAT_FRONT, SEAT_Z),
            (SEAT_HALF, SEAT_BACK, SEAT_Z), (-SEAT_HALF, SEAT_BACK, SEAT_Z)]
    tube(mesh, fillet(ring, 0.045, 6, closed=True), SEAT_TUBE, "RustedMetal", sides=12, closed=True)
    for i in range(7):
        x = -0.225 + i * 0.075
        if i == 5:
            tube(mesh, [(x, SEAT_FRONT, SEAT_Z), (x + 0.01, -0.2, SEAT_Z - 0.07), (x + 0.035, -0.1, SEAT_Z - 0.18)],
                 0.006, "RustedMetal", sides=7)
            continue
        path = [(x, y, SEAT_Z - _seat_dip(x, y)) for y in (SEAT_FRONT + (SEAT_BACK - SEAT_FRONT) * s / 12
                                                          for s in range(13))]
        tube(mesh, path, 0.006, "RustedMetal", sides=7)
    for y in (-0.19, -0.07, 0.07):
        path = [(x, y, SEAT_Z - _seat_dip(x, y) - 0.008) for x in (-SEAT_HALF + 2 * SEAT_HALF * s / 12
                                                                  for s in range(13))]
        tube(mesh, path, 0.006, "RustedMetal", sides=7)
    for x, y in ((-0.14, -0.17), (0.0, -0.04), (-0.15, 0.09), (0.14, 0.08), (0.12, -0.2)):
        base = (x, y, SEAT_Z - _seat_dip(x, y))
        tube(mesh, helix(base, 0.046, rng.uniform(0.04, 0.09), 2.7), 0.0038, "RustedMetal", sides=6)


def _chair_rags(mesh, rng):
    """What is left of the upholstery: a torn flap of seat cover over the front rail and a rag on the back."""
    def seat(u, v):
        x = -0.27 + 0.34 * u
        y = -0.33 + 0.4 * v
        lift = 0.025 + 0.012 * noise.noise(Vector((x * 11, y * 11, 0.4)))
        z = SEAT_Z - _seat_dip(x, y) * 0.9 + lift
        if y < SEAT_FRONT:
            z -= (SEAT_FRONT - y) * 4.0
        return (x, y, z)

    def back(u, v):
        x = -0.265 + 0.33 * u
        share = 0.93 - 0.55 * (1 - v)
        y = SEAT_BACK + (BACK_TOP[0] - SEAT_BACK) * share - 0.02 + 0.015 * noise.noise(Vector((u * 5, v * 5, 2)))
        return (x, y + 0.03 * math.sin(math.pi * share), SEAT_Z + (BACK_TOP[1] - SEAT_Z) * share)

    ragged = lambda seed: lambda u, v: noise.noise(Vector((u * 4.5, v * 4.5, seed))) - 0.5 * u - 0.2 * (v > 0.85) > -0.27
    sheet(mesh, (18, 22), seat, ragged(1.7), 0.012, "FadedPlastic", (0.34, 0.4))
    sheet(mesh, (18, 22), back, lambda u, v: noise.noise(Vector((u * 4, v * 4, 6.2))) + (v - 0.6) - 0.3 * u > -0.12,
          0.009, "FadedPlastic", (0.33, 0.28))
    for _ in range(9):
        x, y = rng.uniform(-0.22, 0.18), rng.uniform(-0.22, 0.14)
        size = (rng.uniform(0.04, 0.09), rng.uniform(0.04, 0.07), rng.uniform(0.02, 0.04))
        lump(mesh, (x, y, SEAT_Z - _seat_dip(x, y) + 0.01), size, "LitterPlaster", rng, 0.6)


# ---------------------------------------------------------------- kitchen counter

COUNTER_FRONT, COUNTER_BACK = -0.262, 0.275
TILE_PITCH = 1.0 / 12.0  # one tile of the Tiles133D sheet, which covers 1 m
WORKTOP_Z = 0.86
SINK_X = (-0.69, -0.13)
SINK_Y = (-0.272, 0.15)
SINK_BOTTOM = 0.6
# (column, row from the top) of whole tiles in the Tiles133D sheet.
WHOLE_TILES = ((0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (5, 0), (6, 0), (0, 1), (1, 1), (2, 1), (3, 1), (5, 1), (6, 1),
               (0, 4), (2, 6), (3, 6), (4, 6), (5, 7), (6, 7), (7, 7), (3, 8), (4, 8), (2, 2), (3, 2), (5, 3),
               # cracked and stained ones
               (0, 2), (1, 2), (7, 2), (1, 4), (6, 4), (8, 5), (1, 6), (2, 7), (8, 8), (0, 9), (3, 10), (6, 10))


def build_kitchen_counter():
    """A tiled worktop with a Belfast sink and bib tap over a plank carcass that has lost a door and a drawer."""
    rng = random.Random("counter")
    mesh = new_mesh()
    _counter_carcass(mesh, rng)
    _counter_drawers(mesh, rng)
    _counter_doors(mesh, rng)
    _worktop(mesh, rng)
    _belfast_sink(mesh, rng)
    _splashback_and_tap(mesh, rng)
    _under_sink(mesh, rng)
    return mesh


def _upright(x, y, z, roll=0.0):
    """A board standing on end: its length (local X) up, its width along X, its face to the front."""
    return at(x, y, z) @ at(ry=roll) @ at(rz=90) @ at(ry=-90)


def _side_board(x, y, z):
    """A board standing on end with its width along Y, for the carcass's sides."""
    return at(x, y, z) @ at(ry=-90)


def _counter_carcass(mesh, rng):
    top = WORKTOP_Z - 0.055
    for x in (-0.732, -0.108, 0.732):
        for i, y in enumerate((-0.165, -0.015, 0.135)):
            plank(mesh, (top - 0.02, 0.148, 0.024), "GreyWood", _side_board(x, y, (top + 0.02) / 2), rng, 0.004, 0.012)
    for i in range(9):
        x = -0.66 + i * 0.165
        if i not in (2, 6):
            plank(mesh, (top - 0.09, 0.16, 0.016), "GreyWoodDark", _upright(x, 0.245, (top + 0.09) / 2), rng, 0.006, 0.02)
    for i, y in enumerate((-0.16, -0.01, 0.14)):
        plank(mesh, (1.44, 0.146, 0.022), "GreyWoodDark", at(0.0, y, 0.095), rng, 0.004, 0.015)
    for x in (-0.705, -0.108, 0.705):
        box(mesh, (0.055, 0.05, 0.09), "GreyWoodDark", at(x, -0.19, 0.045, rz=rng.uniform(-4, 4)))
        box(mesh, (0.055, 0.05, 0.09), "GreyWoodDark", at(x, 0.2, 0.045))
    for x in (-0.732, -0.108, 0.732):
        box(mesh, (0.052, 0.04, top - 0.08), "GreyWood", at(x, COUNTER_FRONT + 0.045, (top + 0.08) / 2))
    for z in (0.095, 0.648):
        plank(mesh, (1.5, 0.04, 0.042), "GreyWood", at(0.0, COUNTER_FRONT + 0.047, z) @ at(rx=90), rng, 0.003, 0.01)
    plank(mesh, (0.86, 0.04, 0.03), "GreyWood", at(0.31, COUNTER_FRONT + 0.047, top - 0.014) @ at(rx=90), rng, 0.002)


def _front_panel(mesh, rng, size, matrix):
    """A frame-and-plank door or drawer front, built around its own centre facing -Y."""
    width, height = size
    start = len(mesh.bm.verts)
    count = max(2, int(width / 0.1))
    for i in range(count):
        x = -width / 2 + width * (i + 0.5) / count
        plank(mesh, (height - 0.012, width / count - 0.006, 0.016), "GreyWood", _upright(x, 0.006, 0.0), rng, 0.002, 0.008)
    for z in (-height / 2 + 0.03, height / 2 - 0.03):
        plank(mesh, (width, 0.052, 0.016), "GreyWoodDark", at(0.0, -0.008, z) @ at(rx=90), rng, 0.002, 0.006)
    move_since(mesh, start, matrix)


def _counter_drawers(mesh, rng):
    front = COUNTER_FRONT + 0.018
    _front_panel(mesh, rng, (0.385, 0.125), at(0.095, front - 0.012, 0.728, ry=-2.0, rz=3))
    start = len(mesh.bm.verts)
    slab(mesh, (-0.075, front - 0.004, 0.668), (0.265, 0.14, 0.68), "GreyWoodDark")
    slab(mesh, (0.32, 0.12, 0.66), (0.71, 0.14, 0.79), "Shade")
    slab(mesh, (0.32, -0.2, 0.664), (0.71, 0.14, 0.676), "GreyWoodDark")
    _knob(mesh, (0.095, front - 0.03, 0.728))


def _knob(mesh, at_point):
    lathe(mesh, [(0.0, 0.0), (0.008, 0.0), (0.008, 0.007), (0.018, 0.013), (0.012, 0.019), (0.0, 0.02)],
          "RustedMetal", at(*at_point, rx=90), sides=14)


def _counter_doors(mesh, rng):
    """The right door shut askew, its neighbour hanging from its bottom hinge; the one under the sink is gone."""
    front = COUNTER_FRONT + 0.018
    _front_panel(mesh, rng, (0.385, 0.525), at(0.515, front, 0.372, ry=1.2))
    _knob(mesh, (0.37, front - 0.018, 0.40))
    hinge = (-0.1, front, 0.14)
    hanging = about(hinge, ry=14, rz=-1.5)
    start = len(mesh.bm.verts)
    _front_panel(mesh, rng, (0.385, 0.515), at(0.095, front, 0.375))
    _knob(mesh, (0.24, front - 0.018, 0.40))
    move_since(mesh, start, hanging)
    for x, z in ((-0.1, 0.16), (-0.72, 0.56), (0.715, 0.2), (0.715, 0.56)):
        rod(mesh, (x, front - 0.014, z - 0.035), (x, front - 0.014, z + 0.035), 0.009, "RustedMetal")
    # Shelf and leftovers behind the open door.
    plank(mesh, (0.8, 0.3, 0.022), "GreyWoodDark", at(0.31, 0.05, 0.37, ry=3.5), rng, 0.012, 0.02)
    lathe(mesh, [(0.0, 0.0), (0.07, 0.0), (0.09, 0.1), (0.096, 0.104), (0.082, 0.104), (0.065, 0.012), (0.0, 0.012)],
          "ChippedEnamel", at(0.08, -0.05, 0.115, ry=4), sides=28)


def _tile(mesh, rng, corner, size, z):
    """One tile with the colours of one whole tile of the sheet; `size` below the pitch cuts it down."""
    column, row = rng.choice(WHOLE_TILES)
    gap = 0.0035
    width, depth = size[0] - gap, size[1] - gap
    u0 = column * TILE_PITCH + gap / 2
    v0 = 1.0 - (row + 1) * TILE_PITCH + gap / 2
    turn = at(corner[0] + size[0] / 2, corner[1] + size[1] / 2, z + rng.uniform(-0.0012, 0.0012),
              rx=rng.uniform(-0.9, 0.9), ry=rng.uniform(-0.9, 0.9))
    start = len(mesh.bm.verts)
    hw, hd, h, c = width / 2, depth / 2, 0.011, 0.003
    bottom = [(-hw, -hd, 0), (hw, -hd, 0), (hw, hd, 0), (-hw, hd, 0)]
    middle = [(x, y, h - c) for x, y, _ in bottom]
    top = [(x - math.copysign(c, x), y - math.copysign(c, y), h) for x, y, _ in bottom]
    uv_of = lambda p: (u0 + p[0] + hw, v0 + p[1] + hd)
    for i in range(4):
        n = (i + 1) % 4
        for low, high in ((bottom, middle), (middle, top)):
            quad = [low[i], low[n], high[n], high[i]]
            _uv_face(mesh, quad, [uv_of(p) for p in quad], "KitchenTile")
    _uv_face(mesh, top, [uv_of(p) for p in top], "KitchenTile")
    move_since(mesh, start, turn)


def _uv_face(mesh, corners, uvs, material):
    paint_face(mesh, [mesh.bm.verts.new(c) for c in corners], material, uvs)


def _worktop(mesh, rng):
    """Mortar bed and boards, then the tiles: a few gone, a few cracked through and sunk."""
    top = WORKTOP_Z
    for low, high in (((SINK_X[1], COUNTER_FRONT + 0.004), (0.748, COUNTER_BACK)),
                      ((-0.748, SINK_Y[1]), (SINK_X[1], COUNTER_BACK)),
                      ((-0.748, COUNTER_FRONT + 0.004), (SINK_X[0], SINK_Y[1]))):
        slab(mesh, (low[0], low[1], top - 0.06), (high[0], high[1], top - 0.035), "GreyWoodDark")
        slab(mesh, (low[0] + 0.003, low[1] + 0.003, top - 0.036), (high[0] - 0.003, high[1] - 0.003, top - 0.011),
             "LitterPlaster", 0.004)
    gone = {(3, 0), (4, 0), (13, 2), (17, 0), (9, 5), (5, 3), (6, 3), (14, 0), (0, 5), (10, 5)}
    cracked = {(6, 1), (11, 3), (15, 4), (2, 0), (4, 2), (8, 1), (13, 5), (16, 3)}
    y_lines = [COUNTER_FRONT + i * TILE_PITCH for i in range(6)] + [COUNTER_BACK]
    for i in range(18):
        x = -0.75 + i * TILE_PITCH
        for j, (y0, y1) in enumerate(zip(y_lines, y_lines[1:])):
            in_sink = SINK_X[0] - 0.05 < x < SINK_X[1] - 0.02 and y0 < SINK_Y[1] - 0.02
            if in_sink or (i - 7, j) in gone:
                continue
            size = (TILE_PITCH, y1 - y0)
            if (i, j) in cracked:
                _tile(mesh, rng, (x, y0), (size[0] * 0.55, size[1]), top - 0.012)
                _tile(mesh, rng, (x + size[0] * 0.6, y0 + 0.004), (size[0] * 0.4, size[1] * 0.8), top - 0.017)
                continue
            _tile(mesh, rng, (x, y0), size, top - 0.011)
    plank(mesh, (0.875, 0.04, 0.026), "GreyWood", at(0.31, COUNTER_FRONT - 0.006, top - 0.022) @ at(rx=90), rng, 0.003)
    for i in range(7):
        size = (rng.uniform(0.02, 0.05), rng.uniform(0.02, 0.04), 0.009)
        lump(mesh, (rng.uniform(-0.05, 0.7), rng.uniform(-0.22, 0.2), top + 0.003), size, "LitterPlaster", rng, 0.5)


def _belfast_sink(mesh, rng):
    """A deep thick-walled ceramic sink standing proud of the front, with grit and a drain."""
    centre = ((SINK_X[0] + SINK_X[1]) / 2, (SINK_Y[0] + SINK_Y[1]) / 2)
    width, depth = SINK_X[1] - SINK_X[0], SINK_Y[1] - SINK_Y[0]
    rim = WORKTOP_Z + 0.012
    ring = lambda inset, z, corner: rounded_rect(width - 2 * inset, depth - 2 * inset, corner, z, centre, 7)
    rings = [ring(0.025, SINK_BOTTOM, 0.03), ring(0.006, SINK_BOTTOM + 0.012, 0.042), ring(0.0, SINK_BOTTOM + 0.04, 0.046),
             ring(0.002, rim - 0.022, 0.046), ring(0.006, rim - 0.006, 0.043), ring(0.018, rim, 0.04),
             ring(0.034, rim - 0.005, 0.036), ring(0.043, rim - 0.022, 0.035), ring(0.05, SINK_BOTTOM + 0.08, 0.05),
             ring(0.075, SINK_BOTTOM + 0.052, 0.05), ring(0.16, SINK_BOTTOM + 0.045, 0.04)]
    with placed(mesh):
        loft(mesh, rings, "Ceramic")
    drain = (centre[0], centre[1] + 0.05, SINK_BOTTOM + 0.046)
    lathe(mesh, [(0.0, 0.0), (0.034, 0.0), (0.03, 0.005), (0.018, 0.003), (0.0, 0.003)], "RustedMetal", at(*drain), 22)
    lathe(mesh, [(0.0, 0.0), (0.017, 0.0), (0.0, 0.001)], "Shade", at(drain[0], drain[1], drain[2] + 0.0035), 16)
    for _ in range(24):
        size = (rng.uniform(0.015, 0.06), rng.uniform(0.012, 0.045), rng.uniform(0.004, 0.012))
        spot = (rng.uniform(SINK_X[0] + 0.1, SINK_X[1] - 0.1), rng.uniform(SINK_Y[0] + 0.1, SINK_Y[1] - 0.1),
                SINK_BOTTOM + 0.05)
        lump(mesh, spot, size, "LitterPlaster", rng, 0.5)


def _splashback_and_tap(mesh, rng):
    centre = (SINK_X[0] + SINK_X[1]) / 2
    slab(mesh, (SINK_X[0] - 0.05, 0.253, WORKTOP_Z - 0.03), (SINK_X[1] + 0.05, 0.275, 1.04), "LitterPlaster", 0.004)
    upright = lambda x, z: at(x, 0.253, z, rx=90)
    for i in range(8):
        for j in range(2):
            if (i, j) in ((1, 1), (5, 1), (6, 0), (7, 1)):
                continue
            x = SINK_X[0] - 0.05 + i * TILE_PITCH
            start = len(mesh.bm.verts)
            _tile(mesh, rng, (-TILE_PITCH / 2, -TILE_PITCH / 2), (TILE_PITCH, TILE_PITCH), 0.0)
            move_since(mesh, start, upright(x + TILE_PITCH / 2, WORKTOP_Z + 0.008 + (j + 0.5) * TILE_PITCH))
    z = 0.985
    lathe(mesh, [(0.0, 0.0), (0.034, 0.0), (0.03, 0.012), (0.0, 0.016)], "RustedMetal", at(centre, 0.243, z, rx=90), 20)
    spout = fillet([(centre, 0.243, z), (centre, 0.13, z), (centre, 0.09, z - 0.015), (centre, 0.085, z - 0.075)], 0.04)
    tube(mesh, spout, 0.0145, "RustedMetal", sides=14)
    rod(mesh, (centre, 0.085, z - 0.075), (centre, 0.085, z - 0.095), 0.018, "RustedMetal", 14)
    rod(mesh, (centre, 0.135, z), (centre, 0.135, z + 0.055), 0.01, "RustedMetal")
    for turn in (20, 110):
        offset = Vector((math.cos(math.radians(turn)), math.sin(math.radians(turn)), 0)) * 0.04
        head = Vector((centre, 0.135, z + 0.055))
        rod(mesh, head - offset, head + offset, 0.0065, "RustedMetal", 8)
        for end in (head - offset, head + offset):
            lathe(mesh, [(0.0, -0.01), (0.01, 0.0), (0.0, 0.01)], "RustedMetal", Matrix.Translation(end), 10)


def _under_sink(mesh, rng):
    """What shows where the door is gone: the waste pipe with its trap, and a tipped pail."""
    x = (SINK_X[0] + SINK_X[1]) / 2
    pipe = fillet([(x, -0.01, SINK_BOTTOM), (x, -0.01, 0.4), (x + 0.02, -0.01, 0.35), (x + 0.07, -0.01, 0.37),
                   (x + 0.09, -0.01, 0.43), (x + 0.11, 0.05, 0.45), (x + 0.12, 0.25, 0.44)], 0.05)
    tube(mesh, pipe, 0.022, "RustedMetal", sides=12)
    pail = [(0.0, 0.0), (0.072, 0.0), (0.092, 0.17), (0.097, 0.176), (0.085, 0.175), (0.068, 0.012), (0.0, 0.012)]
    lathe(mesh, pail, "ChippedEnamel", at(-0.47, -0.04, 0.2, rx=90, rz=38), sides=28)
    for i in range(10):
        size = (rng.uniform(0.03, 0.1), rng.uniform(0.03, 0.08), rng.uniform(0.012, 0.035))
        lump(mesh, (rng.uniform(-0.66, -0.2), rng.uniform(-0.17, 0.14), 0.115), size, "LitterPlaster", rng, 0.5)


# ---------------------------------------------------------------- fridge

FRIDGE_HALF = 0.298
FRIDGE_FRONT, FRIDGE_BACK = -0.245, 0.308
FRIDGE_BOTTOM, FRIDGE_TOP = 0.07, 1.55
OPENING_HALF = 0.232
OPENING_Z = (0.17, 1.445)
DOOR_DEPTH = 0.062
DOOR_SWING = 78.0


def build_fridge():
    """A rounded 1940s refrigerator with its door ajar: liner, wire shelves fallen out of level, dented sides."""
    rng = random.Random("fridge")
    mesh = new_mesh()
    _cabinet(mesh)
    _liner(mesh)
    _shelves(mesh, rng)
    _fridge_door(mesh, rng)
    _fridge_base(mesh)
    move_since(mesh, 0, about((-0.26, 0.0, 0.0), ry=0.35))
    return mesh


def _cabinet(mesh):
    size = (FRIDGE_HALF * 2, FRIDGE_BACK - FRIDGE_FRONT, FRIDGE_TOP - FRIDGE_BOTTOM)
    middle = Vector((0.0, (FRIDGE_FRONT + FRIDGE_BACK) / 2, (FRIDGE_TOP + FRIDGE_BOTTOM) / 2))
    cut_z = [z - middle.z for z in OPENING_Z]
    opening = lambda axis, sign, c: not (axis == 1 and sign < 0 and abs(c.x) < OPENING_HALF and cut_z[0] < c.z < cut_z[1])
    verts = rounded_box(mesh, size, 0.062, "ChippedEnamel", Matrix.Translation(middle),
                        cuts=((-OPENING_HALF, OPENING_HALF), (), cut_z), keep=opening)
    dent(verts, (FRIDGE_HALF, 0.0, 0.55), 0.19, (-0.028, 0.0, 0.004))
    dent(verts, (-FRIDGE_HALF, 0.1, 1.2), 0.13, (0.018, 0.0, -0.006))
    dent(verts, (0.12, 0.05, FRIDGE_TOP), 0.16, (0.0, 0.0, -0.022))


def _liner(mesh):
    """The inside walls, facing in, stepped back from the jamb by a dark gasket."""
    z0, z1 = OPENING_Z
    front, back = FRIDGE_FRONT, 0.235
    half = OPENING_HALF
    corners = lambda y: [Vector((-half, y, z0)), Vector((half, y, z0)), Vector((half, y, z1)), Vector((-half, y, z1))]
    near, far = corners(front), corners(back)
    middle = Vector((0, (front + back) / 2, (z0 + z1) / 2))
    walls = [(near[i], near[(i + 1) % 4], far[(i + 1) % 4], far[i]) for i in range(4)] + [tuple(far)]
    for wall in walls:
        centre = sum(wall, Vector()) / 4
        u = lambda p: (p.x + p.y, p.z)
        mesh.poly_uv(wall, [u(p) for p in wall], "Ceramic", middle - centre)
    ring = [(-half, front, z0), (half, front, z0), (half, front, z1), (-half, front, z1)]
    tube(mesh, fillet(ring, 0.02, 4, closed=True), 0.011, "Shade", sides=8, closed=True)
    # The ice box, its flap hanging open.
    for low, high in (((-half, 1.24), (0.06, 1.255)), ((0.045, 1.255), (0.06, z1))):
        slab(mesh, (low[0], -0.19, low[1]), (high[0], back, high[1]), "ChippedEnamel", 0.004)
    box(mesh, (0.27, 0.012, 0.15), "ChippedEnamel", at(-0.095, -0.2, 1.19, rx=34, ry=5))


def _shelves(mesh, rng):
    for z, tilt, drop in ((0.45, 0.0, 0.0), (0.72, 14.0, -0.07), (0.99, 0.0, 0.0)):
        start = len(mesh.bm.verts)
        for i in range(9):
            x = -0.2 + i * 0.05
            rod(mesh, (x, -0.2, 0.0), (x, 0.225, 0.0), 0.0045, "RustedMetal", 7)
        for y in (-0.205, 0.0, 0.228):
            rod(mesh, (-0.228, y, -0.006), (0.228, y, -0.006), 0.0065, "RustedMetal", 8)
        move_since(mesh, start, at(0.0, 0.0, z + drop, ry=tilt))
    slab(mesh, (-0.21, -0.2, 0.175), (0.21, 0.21, 0.29), "ChippedEnamel", 0.012)
    for _ in range(14):
        size = (rng.uniform(0.02, 0.09), rng.uniform(0.02, 0.07), rng.uniform(0.008, 0.025))
        lump(mesh, (rng.uniform(-0.18, 0.18), rng.uniform(-0.16, 0.2), 0.3), size, "FadedPlastic", rng, 0.6)


def _fridge_door(mesh, rng):
    """Built shut, then swung on its left edge."""
    start = len(mesh.bm.verts)
    height = FRIDGE_TOP - 0.02 - 0.125
    centre = Vector((0.0, FRIDGE_FRONT - DOOR_DEPTH / 2 - 0.004, 0.125 + height / 2))
    verts = rounded_box(mesh, (FRIDGE_HALF * 2 - 0.006, DOOR_DEPTH, height), 0.028, "ChippedEnamel",
                        Matrix.Translation(centre))
    dent(verts, (0.1, centre.y - DOOR_DEPTH / 2, 0.5), 0.17, (0.0, 0.022, 0.0))
    inner = centre.y + DOOR_DEPTH / 2
    rounded_box(mesh, (0.43, 0.035, 1.18), 0.015, "Ceramic", at(0.0, inner + 0.008, 0.805))
    for z in (0.42, 0.75, 1.08):
        for x in (-0.19, 0.19):
            rod(mesh, (x, inner + 0.02, z), (x, inner + 0.085, z + 0.005), 0.006, "RustedMetal", 7)
        if z != 0.75:
            rod(mesh, (-0.19, inner + 0.085, z + 0.005), (0.19, inner + 0.085, z + 0.005), 0.007, "RustedMetal", 8)
    ring = [(-0.232, inner, 0.17), (0.232, inner, 0.17), (0.232, inner, 1.445), (-0.232, inner, 1.445)]
    tube(mesh, fillet(ring, 0.03, 5, closed=True), 0.009, "Shade", sides=8, closed=True)
    _fridge_handle(mesh, centre.y - DOOR_DEPTH / 2)
    pivot = (-FRIDGE_HALF + 0.015, FRIDGE_FRONT - 0.02, 0.0)
    move_since(mesh, start, about(pivot, ry=-1.4, rz=-DOOR_SWING))
    for z in (0.28, 1.36):
        rod(mesh, (pivot[0], pivot[1], z - 0.04), (pivot[0], pivot[1], z + 0.04), 0.014, "RustedMetal", 12)


def _fridge_handle(mesh, face):
    x = 0.215
    path = fillet([(x, face, 1.01), (x, face - 0.045, 0.99), (x, face - 0.05, 0.84), (x, face, 0.82)], 0.03)
    tube(mesh, path, 0.014, "RustedMetal", sides=12)
    lathe(mesh, [(0.0, 0.0), (0.028, 0.0), (0.022, 0.01), (0.0, 0.013)], "RustedMetal", at(x, face, 1.04, rx=90), 18)
    for i in range(3):
        slab(mesh, (-0.09 + i * 0.008, face - 0.005, 1.31 - i * 0.014), (0.09 - i * 0.008, face + 0.004, 1.316 - i * 0.014),
             "RustedMetal", 0.002)


def _fridge_base(mesh):
    slab(mesh, (-0.27, -0.215, 0.035), (0.27, 0.28, 0.09), "Shade", 0.008)
    for i in range(6):
        z = 0.04 + i * 0.009
        slab(mesh, (-0.2, -0.228, z), (0.2, -0.214, z + 0.004), "RustedMetal", 0.0015)
    for x in (-0.24, 0.24):
        for y in (-0.19, 0.26):
            lathe(mesh, [(0.0, 0.0), (0.02, 0.0), (0.028, 0.04), (0.0, 0.045)], "RustedMetal", at(x, y, 0.0), 14)


# ---------------------------------------------------------------- radiator

SECTIONS = 13
SECTION_PITCH = 0.069
COLUMN_Y = 0.04
COLUMN_LOW, COLUMN_HIGH = 0.1, 0.62


def build_radiator():
    """A cast iron column radiator: looped sections on a pair of nipples, one knocked askew, a foot broken."""
    rng = random.Random("radiator")
    mesh = new_mesh()
    left = -SECTION_PITCH * (SECTIONS - 1) / 2
    for i in range(SECTIONS):
        x = left + i * SECTION_PITCH
        start = len(mesh.bm.verts)
        _section(mesh, x)
        if i in (0, SECTIONS - 1):
            _section_feet(mesh, x, broken=i == SECTIONS - 1)
        yaw = 7.0 if i == 9 else rng.uniform(-1.2, 1.2)
        move_since(mesh, start, about((x, 0.0, 0.36), rx=rng.uniform(-0.6, 0.6), rz=yaw))
    for z in (COLUMN_LOW + 0.045, COLUMN_HIGH - 0.045):
        rod(mesh, (left - 0.01, 0.0, z), (-left + 0.01, 0.0, z), 0.024, "CastIron", 14)
        for x in (left - 0.03, -left + 0.03):
            lathe(mesh, [(0.0, -0.018), (0.028, -0.018), (0.032, 0.0), (0.028, 0.018), (0.0, 0.018)], "CastIron",
                  at(x, 0.0, z, ry=90), 6)
    _valve(mesh, left - 0.045)
    move_since(mesh, 0, about((left, 0.0, 0.0), ry=0.9))
    span = [vert.co.x for vert in mesh.bm.verts]
    move_since(mesh, 0, Matrix.Translation((-(min(span) + max(span)) / 2, 0.0, 0.0)))
    return mesh


def _section(mesh, x):
    loop = [(x, -COLUMN_Y, COLUMN_LOW), (x, COLUMN_Y, COLUMN_LOW), (x, COLUMN_Y, COLUMN_HIGH),
            (x, -COLUMN_Y, COLUMN_HIGH)]
    tube(mesh, fillet(loop, 0.042, 7, closed=True), 0.022, "CastIron", sides=14, closed=True)
    tube(mesh, [(x, 0.0, COLUMN_LOW + 0.01), (x, 0.0, COLUMN_HIGH - 0.01)], 0.012, "CastIron", sides=10)
    for z in (COLUMN_LOW + 0.045, COLUMN_HIGH - 0.045):
        lathe(mesh, [(0.0, -0.03), (0.03, -0.03), (0.034, 0.0), (0.03, 0.03), (0.0, 0.03)], "CastIron",
              at(x, 0.0, z, ry=90), 16)


def _section_feet(mesh, x, broken):
    for side in (-1, 1):
        bottom = 0.03 if broken and side < 0 else 0.0
        path = fillet([(x, side * COLUMN_Y, COLUMN_LOW), (x, side * COLUMN_Y, 0.04), (x, side * 0.056, bottom + 0.008)],
                      0.03)
        tube(mesh, path, lambda s: 0.02 - 0.006 * math.sin(math.pi * s), "CastIron", sides=12)
        if not (broken and side < 0):
            lathe(mesh, [(0.0, 0.0), (0.018, 0.0), (0.016, 0.012), (0.0, 0.014)], "CastIron", at(x, side * 0.05, 0.0), 14)


def _valve(mesh, x):
    z = COLUMN_LOW + 0.045
    tube(mesh, fillet([(x + 0.02, 0.0, z), (x - 0.03, 0.0, z), (x - 0.03, 0.0, 0.0)], 0.03), 0.014, "RustedMetal")
    rod(mesh, (x - 0.03, 0.0, z), (x - 0.03, 0.0, z + 0.075), 0.01, "RustedMetal")
    wheel = Matrix.Translation((x - 0.03, 0.0, z + 0.075))
    with placed(mesh, wheel):
        torus(mesh, Matrix(), 0.033, 0.006, "RustedMetal", segments=24, sides=8)
    for turn in (0, 60, 120):
        offset = Vector((math.cos(math.radians(turn)), math.sin(math.radians(turn)), 0)) * 0.033
        rod(mesh, wheel.translation - offset, wheel.translation + offset, 0.004, "RustedMetal", 6)


# ---------------------------------------------------------------- loose boards

def build_loose_planks():
    """Three lifted floor boards, warped and split, one lying across the others, their nails still in."""
    rng = random.Random("planks")
    mesh = new_mesh()
    boards = (((1.74, 0.172, 0.034), "GreyWood", at(-0.01, -0.115, 0.021, rz=1.3), 0.012),
              ((1.58, 0.15, 0.032), "GreyWoodDark", at(0.07, 0.105, 0.02, rz=-2.8), 0.016),
              ((1.24, 0.163, 0.033), "GreyWood", at(-0.19, 0.0, 0.063, rx=5, ry=-1.4, rz=8.5), 0.014))
    for size, material, matrix, warp in boards:
        start = len(mesh.bm.verts)
        plank(mesh, size, material, Matrix(), rng, warp, 0.11)
        for share in (-0.44, -0.4, 0.36):
            x = share * size[0] + rng.uniform(-0.02, 0.02)
            y = rng.uniform(-0.05, 0.05)
            top = size[2] / 2 + warp * 0.4
            lean = rng.uniform(-0.01, 0.01)
            rod(mesh, (x, y, top - 0.02), (x + lean, y, top + rng.uniform(0.004, 0.022)), 0.0028, "RustedMetal", 7)
            rod(mesh, (x + lean, y, top + 0.012), (x + lean, y, top + 0.015), 0.007, "RustedMetal", 8)
        move_since(mesh, start, matrix)
    for _ in range(11):
        size = (rng.uniform(0.05, 0.16), rng.uniform(0.008, 0.02), rng.uniform(0.006, 0.012))
        spot = at(rng.uniform(-0.8, 0.8), rng.uniform(-0.19, 0.19), 0.006, rz=rng.uniform(-60, 60))
        plank(mesh, size, "GreyWood", spot, rng, 0.0, 0.03, 0.002)
    low = min(v.co.z for v in mesh.bm.verts)
    for vert in mesh.bm.verts:
        vert.co.z -= low
    return mesh
