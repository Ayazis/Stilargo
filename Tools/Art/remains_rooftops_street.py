"""Street furniture: the bus shelter and stop, the stopped clock, the advertising column and a sunk drain."""
import math
import random

from mathutils import Vector, noise

from kit.foot_bank import foot_bank
from kit.props import at, box, lathe, lump, new_mesh, paint_face, sheet, tube
from remains_rooftops_parts import bar, merged_slots, moved, ring

IRON = "RustedMetal"
DARK = "CastIron"
PAINT = "RustedPaint"
ZINC = "CorrugatedIron"
STONE = "OldConcrete"


def _footing(mesh, x, y, rng, size=0.19):
    box(mesh, (size, size, 0.09), STONE, at(x, y, 0.025, rx=rng.uniform(-6, 6), ry=rng.uniform(-6, 6),
                                             rz=rng.uniform(-20, 20)), 0.015)


# ---------------------------------------------------------------- bus shelter

SHELTER_HALF_WIDTH = 1.45
SHELTER_HALF_DEPTH = 0.66
SHELTER_BACK = 2.34
SHELTER_FRONT = 2.26
# The fallen roof sheet, seen from the front: (x, height) along its length.
ROOF_FOLD = ((1.50, 2.39), (0.55, 2.38), (-0.05, 2.33), (-0.42, 1.78), (-0.74, 1.05), (-0.98, 0.42), (-1.22, 0.05),
             (-1.48, 0.035))


def _along(path, share):
    """The point and the upward normal at `share` of the way along an (x, z) polyline."""
    lengths = [math.dist(a, b) for a, b in zip(path, path[1:])]
    walked = share * sum(lengths)
    for (a, b), length in zip(zip(path, path[1:]), lengths):
        if walked <= length or b == path[-1]:
            t = min(1.0, walked / length)
            direction = (Vector((b[0], 0, b[1])) - Vector((a[0], 0, a[1]))).normalized()
            normal = Vector((direction.z, 0, -direction.x))
            normal = normal if normal.z > 0 else -normal
            return Vector((a[0] + (b[0] - a[0]) * t, 0, a[1] + (b[1] - a[1]) * t)), normal
        walked -= length
    return Vector((path[-1][0], 0, path[-1][1])), Vector((0, 0, 1))


def _fallen_roof(mesh, rng):
    def point(u, v):
        place, normal = _along(ROOF_FOLD, u)
        y = -0.68 + 1.36 * v
        ridge = math.sin(v * math.tau * 8) * 0.018
        wave = noise.noise(Vector((u * 4.0, v * 3.0, 2.0))) * 0.05
        skew = (1 - v) * 0.16 * max(0.0, u - 0.3)
        return place + normal * (ridge + wave) + Vector((-skew, y, 0))

    holes = [(rng.uniform(0.1, 0.8), rng.random(), rng.uniform(0.03, 0.09)) for _ in range(9)]

    def kept(u, v):
        edge = 0.035 + 0.05 * noise.noise(Vector((v * 9.0, u * 3.0, 5.0)))
        if u < edge or (v < 0.04 + 0.08 * noise.noise(Vector((u * 11.0, 1.0, 1.0))) and u < 0.45):
            return False
        return all(math.hypot((u - a) * 2.0, (v - b) * 1.4) > r for a, b, r in holes)

    sheet(mesh, (44, 48), point, kept, 0.006, ZINC, (2.7, 1.36), stray=0.12)


def _glazing_bars(mesh, rng):
    """The back wall's rails and mullions; the glass is long gone."""
    y = SHELTER_HALF_DEPTH
    for height in (0.42, 1.98):
        bar(mesh, [(-SHELTER_HALF_WIDTH, y, height), (SHELTER_HALF_WIDTH, y, height)], 0.024, IRON)
    for x in (-0.95, -0.48, 0.48, 0.95):
        top = Vector((x, y, 1.98))
        if x == -0.48:
            bar(mesh, [(x, y, 0.42), (x, y - 0.02, 0.95), (x + 0.13, y - 0.14, 1.32)], 0.015, IRON)
            continue
        tube(mesh, [Vector((x, y, 0.42)), top], 0.015, IRON, 6)
    bar(mesh, [(0.0, y, 1.18), (0.62, y - 0.03, 1.02), (0.93, y - 0.12, 0.72)], 0.015, IRON)


def bus_shelter_frame():
    mesh = new_mesh()
    rng = random.Random("shelter")
    for x in (-SHELTER_HALF_WIDTH, 0.0, SHELTER_HALF_WIDTH):
        box(mesh, (0.075, 0.075, SHELTER_BACK), IRON, at(x, SHELTER_HALF_DEPTH, SHELTER_BACK / 2), 0.008)
        _footing(mesh, x, SHELTER_HALF_DEPTH, rng)
    for x in (-SHELTER_HALF_WIDTH, SHELTER_HALF_WIDTH):
        box(mesh, (0.075, 0.075, SHELTER_FRONT), IRON, at(x, -SHELTER_HALF_DEPTH, SHELTER_FRONT / 2), 0.008)
        _footing(mesh, x, -SHELTER_HALF_DEPTH, rng)
        bar(mesh, [(x, -SHELTER_HALF_DEPTH, SHELTER_FRONT), (x, SHELTER_HALF_DEPTH, SHELTER_BACK)], 0.03, IRON)
        bar(mesh, [(x, -SHELTER_HALF_DEPTH, 1.0), (x, SHELTER_HALF_DEPTH, 1.0)], 0.02, IRON)
    for y, height in ((-SHELTER_HALF_DEPTH, SHELTER_FRONT), (-0.2, 2.29), (0.24, 2.31),
                      (SHELTER_HALF_DEPTH, SHELTER_BACK)):
        bar(mesh, [(-SHELTER_HALF_WIDTH - 0.04, y, height), (SHELTER_HALF_WIDTH + 0.04, y, height)], 0.028, IRON)
    bar(mesh, [(SHELTER_HALF_WIDTH, -SHELTER_HALF_DEPTH, 1.0), (SHELTER_HALF_WIDTH, 0.55, 2.24)], 0.016, IRON)
    _glazing_bars(mesh, rng)
    _fallen_roof(mesh, rng)
    for x in (0.15, 0.75, 1.3):
        bar(mesh, [(x, 0.64, 0.45), (x, 0.30, 0.45)], 0.018, DARK)
    for y in (0.34, 0.50):
        bar(mesh, [(0.05, y, 0.475), (1.38, y, 0.475)], 0.014, DARK)
    for x, y in ((-1.45, 0.66), (1.45, -0.66), (-1.2, -0.2), (0.0, 0.66)):
        foot_bank(mesh, (0.2, 0.2), f"shelter {x} {y}", reach=0.07, centre=(x, y))
    return merged_slots(mesh, {"CastIron": IRON, "GardenSoil": "Moss"})


# ---------------------------------------------------------------- bus stop

def bus_stop_post():
    mesh = new_mesh()
    rng = random.Random("stop")
    _footing(mesh, 0, 0, rng, 0.30)
    bar(mesh, [(0, 0, 0), (0.0, 0, 1.0), (0.07, 0.0, 2.42)], 0.036, IRON, 0.2, 10)
    with moved(mesh, at(0.075, 0, 2.38, ry=9, rz=-12)):
        lathe(mesh, [(0.0, -0.008), (0.215, -0.008), (0.215, 0.008), (0.0, 0.008)], PAINT, at(rx=90), 36)
        ring(mesh, (0, 0, 0), 0.22, 0.016, IRON, "Y", 36)
        for height in (0.06, -0.06):
            box(mesh, (0.28, 0.024, 0.035), IRON, at(0, 0, height), 0.004)
        box(mesh, (0.06, 0.05, 0.14), DARK, at(0, 0, -0.24), 0.008)
    with moved(mesh, at(0.03, -0.06, 1.42, ry=4, rz=8)):
        for x in (-0.16, 0.16):
            box(mesh, (0.028, 0.045, 0.46), IRON, at(x, 0, 0), 0.005)
        for height in (-0.23, 0.23):
            box(mesh, (0.35, 0.045, 0.028), IRON, at(0, 0, height), 0.005)
        box(mesh, (0.30, 0.008, 0.20), PAINT, at(0, 0.012, 0.10), 0.002)
        box(mesh, (0.40, 0.11, 0.02), IRON, at(0, -0.01, 0.27, rx=14), 0.004)
    bar(mesh, [(0.01, 0.0, 0.92), (0.0, -0.17, 0.90), (-0.02, -0.16, 0.74)], 0.01, DARK)
    foot_bank(mesh, (0.3, 0.3), "stop", reach=0.1)
    return merged_slots(mesh, {"CastIron": IRON, "GardenSoil": "Moss"})


# ---------------------------------------------------------------- stopped clock

CLOCK_HEIGHT = 2.96
CLOCK_RADIUS = 0.335


def _clock_face(mesh, side, rng, torn):
    """One empty dial looking along -y (side -1) or +y; `torn` leaves only part of the plate."""
    y = side * 0.135

    def point(u, v):
        angle, reach = u * math.tau * -side, 0.02 + v * (CLOCK_RADIUS - 0.05)
        return Vector((math.cos(angle) * reach, y, CLOCK_HEIGHT + math.sin(angle) * reach))

    def kept(u, v):
        return not torn or noise.noise(Vector((math.cos(u * math.tau) * v * 2.2, math.sin(u * math.tau) * v * 2.2,
                                               3.0))) < 0.08

    sheet(mesh, (48, 10), point, kept, 0.006, PAINT, (1.8, 0.3), stray=0.1)
    for hour in range(12):
        if torn and rng.random() < 0.4:
            continue
        angle = math.tau * hour / 12
        long = 0.075 if hour % 3 == 0 else 0.045
        reach = CLOCK_RADIUS - 0.055 - long / 2
        box(mesh, (long, 0.008, 0.018), DARK,
            at(math.cos(angle) * reach, y + side * 0.008, CLOCK_HEIGHT + math.sin(angle) * reach,
               ry=-math.degrees(angle)), 0.002)


def _hand(mesh, degrees, length, width, y):
    """A clock hand hanging from the arbor, `degrees` clockwise from twelve."""
    with moved(mesh, at(0, y, CLOCK_HEIGHT, ry=degrees)):
        box(mesh, (width, 0.006, length), DARK, at(0, 0, length / 2 - 0.04), 0.002)
        box(mesh, (width * 2.4, 0.006, width * 2.4), DARK, at(0, 0, length - 0.06, ry=45), 0.002)


def street_clock_stopped():
    mesh = new_mesh()
    rng = random.Random("clock")
    lathe(mesh, [(0.0, 0.0), (0.21, 0.0), (0.21, 0.07), (0.17, 0.11), (0.15, 0.42), (0.17, 0.45), (0.17, 0.49),
                 (0.11, 0.56), (0.085, 0.66), (0.10, 0.70), (0.072, 0.74), (0.05, 2.34), (0.075, 2.38),
                 (0.05, 2.43), (0.045, 2.54), (0.13, 2.62), (0.10, 2.66), (0.0, 2.66)], DARK, sides=20)
    for i in range(10):
        angle = math.tau * i / 10
        tube(mesh, [Vector((math.cos(angle) * 0.076, math.sin(angle) * 0.076, 0.76)),
                    Vector((math.cos(angle) * 0.056, math.sin(angle) * 0.056, 2.30))], 0.012, DARK, 5)
    drum = [(CLOCK_RADIUS - 0.035, -0.14), (CLOCK_RADIUS, -0.15), (CLOCK_RADIUS + 0.018, -0.10),
            (CLOCK_RADIUS + 0.018, 0.10), (CLOCK_RADIUS, 0.15), (CLOCK_RADIUS - 0.035, 0.14),
            (CLOCK_RADIUS - 0.03, 0.0), (CLOCK_RADIUS - 0.035, -0.14)]
    lathe(mesh, drum, IRON, at(0, 0, CLOCK_HEIGHT, rx=-90), 40)
    for y in (-0.15, 0.15):
        ring(mesh, (0, y, CLOCK_HEIGHT), CLOCK_RADIUS - 0.012, 0.022, DARK, "Y", 40)
    lathe(mesh, [(0.0, -0.02), (0.30, -0.02), (0.30, 0.0), (0.0, 0.0)], DARK, at(0, 0, CLOCK_HEIGHT, rx=-90), 32)
    _clock_face(mesh, -1, rng, torn=False)
    _clock_face(mesh, 1, rng, torn=True)
    _hand(mesh, 186, 0.19, 0.030, -0.157)
    _hand(mesh, 163, 0.27, 0.020, -0.166)
    bar(mesh, [(0, 0, CLOCK_HEIGHT + 0.34), (0, 0, CLOCK_HEIGHT + 0.40)], 0.05, DARK)
    lathe(mesh, [(0.0, 0.0), (0.085, 0.015), (0.055, 0.05), (0.022, 0.065), (0.035, 0.10), (0.008, 0.14),
                 (0.0, 0.15)], DARK, at(0, 0, CLOCK_HEIGHT + 0.35), 14)
    for side in (-1, 1):
        bar(mesh, [(side * 0.04, 0, 2.45), (side * 0.19, 0, 2.55), (side * 0.20, 0, 2.66), (side * 0.12, 0, 2.66)],
            0.012, DARK, 0.05)
    foot_bank(mesh, (0.4, 0.4), "clock", reach=0.14)
    return merged_slots(mesh, {"GardenSoil": "Moss"})


# ---------------------------------------------------------------- advertising column

COLUMN_RADIUS = 0.585
COLUMN_LOW, COLUMN_HIGH = 0.26, 2.72
SPALL_DEPTH = 0.075
AROUND, UPWARD = 72, 48
# Where the concrete has broken away: (turns round, height, radius in metres).
SPALLS = ((0.70, 1.75, 0.42), (0.78, 1.38, 0.26), (0.13, 0.62, 0.36), (0.42, 2.45, 0.34), (0.30, 1.35, 0.17),
          (0.93, 2.3, 0.2))


def _spalled(turn, height):
    """How far inside a spall the place is, 0 outside; the outline is torn by noise."""
    angle = turn * math.tau
    ragged = noise.fractal(Vector((math.cos(angle) * 3.4, math.sin(angle) * 3.4, height * 3.4)), 1.0, 2.0, 4) * 0.16
    deepest = 0.0
    for centre, level, radius in SPALLS:
        across = ((turn - centre + 0.5) % 1.0 - 0.5) * math.tau * COLUMN_RADIUS
        deepest = max(deepest, radius + ragged - math.hypot(across, height - level))
    return deepest


def _column_shaft(mesh):
    rows = []
    for j in range(UPWARD + 1):
        height = COLUMN_LOW + (COLUMN_HIGH - COLUMN_LOW) * j / UPWARD
        row = []
        for i in range(AROUND):
            angle = math.tau * i / AROUND
            depth = _spalled(i / AROUND, height)
            rough = noise.noise(Vector((i * 0.9, j * 0.9, 0.5))) * 0.04
            radius = COLUMN_RADIUS - (SPALL_DEPTH + rough if depth > 0 else 0.0)
            row.append(mesh.bm.verts.new((math.cos(angle) * radius, math.sin(angle) * radius, height)))
        rows.append(row)
    for j in range(UPWARD):
        for i in range(AROUND):
            n = (i + 1) % AROUND
            u0, u1 = i / AROUND * 3.7, (i + 1) / AROUND * 3.7
            z0, z1 = rows[j][i].co.z, rows[j + 1][i].co.z
            broken = _spalled((i + 0.5) / AROUND, (j + 0.5) / UPWARD * (COLUMN_HIGH - COLUMN_LOW) + COLUMN_LOW) > 0.03
            paint_face(mesh, [rows[j][i], rows[j][n], rows[j + 1][n], rows[j + 1][i]],
                       "GardenSoil" if broken else STONE, [(u0, z0), (u1, z0), (u1, z1), (u0, z1)])


def _rebar_point(turn, height, radius):
    angle = turn * math.tau
    return Vector((math.cos(angle) * radius, math.sin(angle) * radius, height))


def _rebar_run(mesh, places, rng):
    """Bars only where the cover has gone; here and there one has sprung loose."""
    run = []
    for turn, height in (*places, (None, None)):
        if turn is not None and _spalled(turn, height) > -0.02:
            sprung = 0.05 if noise.noise(Vector((turn * 40, height * 6, 0))) > 0.3 else 0.0
            run.append(_rebar_point(turn, height, COLUMN_RADIUS - 0.035 + sprung))
            continue
        if len(run) > 1:
            tube(mesh, run, 0.012, IRON, 4)
        run = []


def advertising_column():
    mesh = new_mesh()
    rng = random.Random("column")
    lathe(mesh, [(0.0, 0.0), (0.70, 0.0), (0.70, 0.17), (0.66, 0.22), (0.62, 0.23), (0.61, 0.27), (0.0, 0.27)],
          STONE, sides=40)
    _column_shaft(mesh)
    for i in range(22):
        turn = i / 22
        _rebar_run(mesh, [(turn, COLUMN_LOW + k * 0.1) for k in range(25)], rng)
    for k in range(10):
        height = 0.38 + k * 0.24
        _rebar_run(mesh, [(i / 40, height) for i in range(41)], rng)
    lathe(mesh, [(0.0, 2.70), (0.62, 2.70), (0.69, 2.76), (0.69, 2.84), (0.63, 2.87), (0.0, 2.87)], STONE, sides=40)
    lathe(mesh, [(0.0, 2.86), (0.70, 2.87), (0.71, 2.91), (0.60, 2.93), (0.50, 3.02), (0.34, 3.10), (0.14, 3.15),
                 (0.07, 3.17), (0.06, 3.22), (0.10, 3.26), (0.06, 3.31), (0.0, 3.34)], DARK, sides=24)
    for i in range(24):
        if i % 7 == 3:
            continue
        angle = math.tau * i / 24
        bar(mesh, [(math.cos(angle) * 0.70, math.sin(angle) * 0.70, 2.90),
                   (math.cos(angle) * 0.69, math.sin(angle) * 0.69, 2.99),
                   (math.cos(angle) * 0.66, math.sin(angle) * 0.66, 3.02)], 0.013, IRON, 0.02)
    for _ in range(7):
        angle = rng.uniform(3.6, 5.6)
        lump(mesh, (math.cos(angle) * rng.uniform(0.68, 0.82), math.sin(angle) * rng.uniform(0.68, 0.82), 0.02),
             (rng.uniform(0.05, 0.11), rng.uniform(0.04, 0.09), rng.uniform(0.03, 0.06)), STONE, rng)
    foot_bank(mesh, (1.3, 1.3), "column", reach=0.12)
    return merged_slots(mesh, {"CastIron": IRON})


# ---------------------------------------------------------------- drain

def street_drain_sunk():
    mesh = new_mesh()
    rng = random.Random("drain")
    with moved(mesh, at(ry=1.5, rz=4)):
        box(mesh, (0.46, 0.46, 0.004), "Shade", at(0, 0, 0.004), 0.001)
        for side in (-1, 1):
            box(mesh, (0.05, 0.50, 0.035), DARK, at(side * 0.225, 0, 0.0175), 0.006)
            box(mesh, (0.40, 0.05, 0.035), DARK, at(0, side * 0.225, 0.0175), 0.006)
        for i in range(6):
            box(mesh, (0.033, 0.40, 0.028), IRON, at(-0.163 + i * 0.065, 0, 0.018), 0.005)
        box(mesh, (0.40, 0.03, 0.022), IRON, at(0, 0, 0.015), 0.004)
    for side in range(4):
        with moved(mesh, at(rz=90 * side)):
            for x in (-0.19, 0.04, 0.24):
                box(mesh, (rng.uniform(0.17, 0.22), 0.11, 0.05), "Cobble",
                    at(x - 0.02, 0.29, 0.0, rz=rng.uniform(-4, 4), rx=rng.uniform(-3, 3)), 0.012)
    for _ in range(9):
        lump(mesh, (rng.uniform(-0.3, 0.3), rng.uniform(-0.28, -0.16), 0.015),
             (rng.uniform(0.02, 0.05), rng.uniform(0.015, 0.035), rng.uniform(0.008, 0.02)),
             "Moss", rng)
    return merged_slots(mesh, {"CastIron": IRON})
