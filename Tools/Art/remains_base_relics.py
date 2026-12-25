"""The two big relics of the street: a spalled concrete power pole and a bicycle left where it fell."""
import math

from mathutils import Matrix, Vector, noise

from kit.foot_bank import foot_bank
from kit.props import at, lathe, lump, move_since, new_mesh, paint_face, rod, sheet, tube
from kit.swept_tube import bent_tube, sagging
from remains_base_parts import seeded, vert_count

IRON = "RustedMetal"
CORE = "OldBrick"  # rust-stained aggregate under the skin

POLE_HEIGHT = 8.0
POLE_SIDES = 20
POLE_RINGS = 100
POLE_FOOT_RADIUS = 0.19
POLE_TOP_RADIUS = 0.12
POLE_LEAN = 9.0


def _pole_radius(z):
    return POLE_FOOT_RADIUS + (POLE_TOP_RADIUS - POLE_FOOT_RADIUS) * z / POLE_HEIGHT


def _spall(angle, z):
    """0 on sound concrete, up to 1 where it has burst off the bars."""
    spot = Vector((math.cos(angle) * 1.3, math.sin(angle) * 1.3, z * 1.1))
    rot = noise.noise(spot) + 0.4 * noise.noise(spot * 3.7)
    worst = max(math.exp(-((z - 0.5) / 0.5) ** 2), math.exp(-((z - 5.6) / 0.7) ** 2),
                math.exp(-((z - POLE_HEIGHT) / 0.6) ** 2))
    return max(0.0, min(1.0, (rot - 0.34 + 0.45 * worst) * 4.0))


def _pole_shaft(mesh):
    rings, broken = [], []
    for i in range(POLE_RINGS + 1):
        ring, gone = [], []
        for k in range(POLE_SIDES):
            angle = math.tau * k / POLE_SIDES
            z = POLE_HEIGHT * i / POLE_RINGS
            if i == POLE_RINGS:
                z += 0.16 * noise.noise(Vector((k * 0.7, 0.0, 3.0)))
            loss = _spall(angle, z)
            rough = 0.012 * noise.noise(Vector((math.cos(angle) * 9.0, math.sin(angle) * 9.0, z * 14.0)))
            radius = _pole_radius(z) * (1.0 - 0.42 * loss) + rough * (0.3 + 2.0 * loss)
            ring.append(mesh.bm.verts.new((math.cos(angle) * radius, math.sin(angle) * radius, z)))
            gone.append(loss)
        rings.append(ring)
        broken.append(gone)
    for i in range(POLE_RINGS):
        for k in range(POLE_SIDES):
            n = (k + 1) % POLE_SIDES
            bare = (broken[i][k] + broken[i + 1][n]) / 2 > 0.3
            u = math.tau * _pole_radius(0.0) * k / POLE_SIDES, math.tau * _pole_radius(0.0) * (k + 1) / POLE_SIDES
            v = POLE_HEIGHT * i / POLE_RINGS, POLE_HEIGHT * (i + 1) / POLE_RINGS
            paint_face(mesh, (rings[i][k], rings[i][n], rings[i + 1][n], rings[i + 1][k]),
                       CORE if bare else "OldConcrete",
                       ((u[0], v[0]), (u[1], v[0]), (u[1], v[1]), (u[0], v[1])))
    paint_face(mesh, rings[-1], CORE, [(v.co.x, v.co.y) for v in rings[-1]])


def _pole_bars(mesh):
    """Reinforcement just under the skin, so it shows wherever the concrete has gone, and splays out of the top."""
    rng = seeded("pole bars")
    for n in range(8):
        angle = math.tau * n / 8 + 0.2
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        path = [out * _pole_radius(z) * 0.82 + Vector((0.0, 0.0, z)) for z in (0.0, 2.0, 4.0, 6.0, POLE_HEIGHT)]
        end = path[-1]
        path.append(end + out * rng.uniform(0.02, 0.12) + Vector((0.0, 0.0, rng.uniform(0.12, 0.3))))
        path.append(path[-1] + out * rng.uniform(0.08, 0.3) + Vector((0.0, 0.0, rng.uniform(-0.05, 0.2))))
        tube(mesh, path, 0.011, IRON, 6)
    for z in [0.2 + 0.16 * i for i in range(6)] + [5.2 + 0.18 * i for i in range(6)]:
        radius = _pole_radius(z) * 0.85
        ring = [(math.cos(a) * radius, math.sin(a) * radius, z + 0.02 * math.sin(a))
                for a in (math.tau * i / 20 for i in range(20))]
        tube(mesh, ring, 0.005, IRON, 4, closed=True)


def _insulator(mesh, place):
    lathe(mesh, [(0.0, 0.0), (0.014, 0.0), (0.014, 0.07), (0.045, 0.07), (0.052, 0.095), (0.03, 0.11),
                 (0.042, 0.13), (0.028, 0.16), (0.0, 0.17)], "Ceramic", place, sides=14)


def _pole_crossarm(mesh):
    for z, width, droop in ((7.55, 1.5, 6.0), (6.95, 1.05, -3.0)):
        start = vert_count(mesh)
        for y in (-0.16, 0.16):
            rod(mesh, (-width / 2, y, 0.0), (width / 2, y, 0.0), 0.026, IRON, 6)
        for x in (-width / 2 + 0.06, -width / 4, width / 4, width / 2 - 0.06):
            rod(mesh, (x, -0.18, 0.0), (x, 0.18, 0.0), 0.016, IRON, 6)
        for x in (-width / 2 + 0.1, -width / 2 + 0.36, width / 2 - 0.36, width / 2 - 0.1):
            _insulator(mesh, at(x, -0.16, 0.0))
        rod(mesh, (-width / 3, 0.0, 0.0), (0.0, 0.0, -0.42), 0.014, IRON, 6)
        move_since(mesh, start, at(0.0, 0.0, z, ry=droop))


def concrete_pole_leaning():
    mesh = new_mesh()
    start = vert_count(mesh)
    _pole_shaft(mesh)
    _pole_bars(mesh)
    _pole_crossarm(mesh)
    move_since(mesh, start, at(ry=POLE_LEAN))
    top = at(ry=POLE_LEAN) @ Vector((0.62, -0.16, 7.5))
    tube(mesh, sagging(top, (top.x + 0.5, -0.5, 0.05), -0.5, 28), 0.007, "PerishedRubber", 4)
    rng = seeded("pole rubble")
    for _ in range(16):
        size = rng.uniform(0.06, 0.2)
        angle = rng.uniform(0.0, math.tau)
        spot = (math.cos(angle) * rng.uniform(0.3, 0.7), math.sin(angle) * rng.uniform(0.3, 0.7), size * 0.25)
        lump(mesh, spot, (size, size * 0.8, size * 0.5), rng.choice(("OldConcrete", CORE)), rng, 0.4)
    foot_bank(mesh, (0.45, 0.45), "pole", reach=0.35, height=0.14)
    return mesh


WHEEL_RADIUS = 0.33
REAR_HUB = Vector((-0.54, 0.0, 0.33))
FRONT_HUB = Vector((0.58, 0.0, 0.33))
CRANK = Vector((-0.09, 0.0, 0.28))
SEAT_TOP = Vector((-0.24, 0.0, 0.83))
HEAD_TOP = Vector((0.37, 0.0, 0.86))
HEAD_FOOT = Vector((0.42, 0.0, 0.69))


def _circle(centre, radius, count, warp=0.0):
    """A ring in the XZ plane; `warp` buckles it out of plane."""
    return [Vector(centre) + Vector((math.cos(a) * radius, warp * math.sin(2 * a + 0.6), math.sin(a) * radius))
            for a in (math.tau * i / count for i in range(count))]


def _wheel(mesh, hub, warp, seed):
    rng = seeded(seed)
    rim = _circle(hub, WHEEL_RADIUS - 0.012, 48, warp)
    tube(mesh, rim, 0.014, IRON, 8, closed=True)
    for n in range(28):
        if rng.random() < 0.14:
            continue
        flange = Vector((0.0, 0.03 if n % 2 else -0.03, 0.0))
        lead = math.tau * (n + (3 if n % 2 else -3)) / 28
        start = hub + flange + Vector((math.cos(lead), 0.0, math.sin(lead))) * 0.028
        tube(mesh, [start, rim[round(n * 48 / 28) % 48]], 0.0028, "CastIron", 4)
    rod(mesh, hub + Vector((0.0, -0.06, 0.0)), hub + Vector((0.0, 0.06, 0.0)), 0.022, IRON, 10)
    for y in (-0.03, 0.03):
        tube(mesh, _circle(hub + Vector((0.0, y, 0.0)), 0.03, 14), 0.006, IRON, 5, closed=True)


def _frame_tubes(mesh):
    paint = "RustedPaintGreen"
    for start, end, radius in ((CRANK, SEAT_TOP, 0.017), (CRANK, HEAD_FOOT, 0.019), (SEAT_TOP, HEAD_TOP, 0.015),
                               (HEAD_FOOT, HEAD_TOP, 0.022)):
        rod(mesh, start, end, radius, paint, 10)
    for y in (-0.055, 0.055):
        side = Vector((0.0, y, 0.0))
        rod(mesh, CRANK + side * 0.4, REAR_HUB + side, 0.011, paint, 8)
        rod(mesh, SEAT_TOP + side * 0.3, REAR_HUB + side, 0.01, paint, 8)
        bent_tube(mesh, [HEAD_FOOT + side * 0.6, HEAD_FOOT + Vector((0.05, y, -0.17)), FRONT_HUB + side],
                  0.013, paint, 0.12, 8)


def _cockpit(mesh):
    stem = HEAD_TOP + Vector((-0.015, 0.0, 0.1))
    rod(mesh, HEAD_TOP, stem, 0.012, IRON, 8)
    bent_tube(mesh, [stem + Vector((-0.12, -0.28, 0.02)), stem + Vector((0.02, -0.2, 0.0)), stem,
                     stem + Vector((0.02, 0.2, 0.0)), stem + Vector((-0.12, 0.28, 0.02))], 0.012, IRON, 0.06, 8)
    for y in (-0.28, 0.28):
        rod(mesh, stem + Vector((-0.12, y, 0.02)), stem + Vector((-0.21, y, 0.025)), 0.019, "PerishedRubber", 8)
    post = SEAT_TOP + Vector((-0.04, 0.0, 0.1))
    rod(mesh, SEAT_TOP, post, 0.012, IRON, 8)

    def saddle(u, v):
        x = (u - 0.5) * 0.28
        half = 0.085 - 0.066 * u
        y = (v - 0.5) * 2 * half
        return (post.x + x, y, post.z + 0.035 - 0.9 * y * y - 0.3 * x * x)

    sheet(mesh, (12, 8), saddle, lambda u, v: noise.noise(Vector((u * 7, v * 7, 1.0))) < 0.45, 0.02,
          "PerishedRubber", (0.28, 0.17), stray=0.05)


def _drivetrain(mesh):
    for y, radius in ((-0.06, 0.095), (-0.06, 0.072)):
        tube(mesh, _circle(CRANK + Vector((0.0, y, 0.0)), radius, 40), 0.006, IRON, 5, closed=True)
    for n in range(5):
        a = math.tau * n / 5 + 0.3
        rod(mesh, CRANK + Vector((0.0, -0.06, 0.0)),
            CRANK + Vector((math.cos(a) * 0.092, -0.06, math.sin(a) * 0.092)), 0.007, IRON, 5)
    rod(mesh, CRANK + Vector((0.0, -0.085, 0.0)), CRANK + Vector((0.0, 0.085, 0.0)), 0.014, IRON, 8)
    for sign, reach in ((-1.0, Vector((0.14, 0.0, -0.09))), (1.0, Vector((-0.14, 0.0, 0.09)))):
        root = CRANK + Vector((0.0, sign * 0.085, 0.0))
        rod(mesh, root, root + reach, 0.011, IRON, 8)
        pedal = root + reach + Vector((0.0, sign * 0.06, 0.0))
        rod(mesh, root + reach, pedal, 0.007, IRON, 6)
        for dx in (-0.03, 0.03):
            rod(mesh, pedal + Vector((dx, -0.045, 0.0)), pedal + Vector((dx, 0.045, 0.0)), 0.01,
                "PerishedRubber", 6)


def _mudguard(mesh, hub, sweep):
    start, end = (math.radians(a) for a in sweep)
    radius = WHEEL_RADIUS + 0.035

    def point(u, v):
        angle = start + (end - start) * u
        across = (v - 0.5) * 0.065
        r = radius - 6.0 * across * across
        return (hub.x + math.cos(angle) * r, across, hub.z + math.sin(angle) * r)

    sheet(mesh, (30, 5), point, lambda u, v: noise.noise(Vector((u * 9, v * 3, hub.x * 7))) < 0.5, 0.003,
          "RustedPaintGreen", (radius * (end - start), 0.065), stray=0.2)


def bicycle_rusted():
    """A roadster lying almost flat where it fell, its front wheel buckled, sunk into the growth."""
    mesh = new_mesh()
    start = vert_count(mesh)
    _wheel(mesh, REAR_HUB, 0.006, "rear wheel")
    _wheel(mesh, FRONT_HUB, 0.04, "front wheel")
    _frame_tubes(mesh)
    _cockpit(mesh)
    _drivetrain(mesh)
    _mudguard(mesh, REAR_HUB, (35.0, 170.0))
    _mudguard(mesh, FRONT_HUB, (55.0, 130.0))
    for y in (-0.06, 0.06):
        rod(mesh, REAR_HUB + Vector((0.0, y, 0.0)), REAR_HUB + Vector((-0.12, y * 0.9, 0.38)), 0.007, IRON, 6)
        rod(mesh, REAR_HUB + Vector((-0.2, y, 0.38)), REAR_HUB + Vector((0.14, y, 0.38)), 0.008, IRON, 6)
    move_since(mesh, start, Matrix.Translation((0.0, -0.4, 0.09)) @ at(rx=-76.0))
    foot_bank(mesh, (1.5, 0.8), "bicycle", reach=0.08, height=0.035, tufts=28)
    return mesh
