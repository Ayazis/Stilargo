"""What lies about on a quay: anchor, capstan, sluice gear, fallen quay stones, nets, an outboard and chain."""
import math

from mathutils import Matrix, Vector, noise

from kit import stone_ruin
from kit.props import at, lathe, new_mesh, rounded_box, sheet, tube
from remains_waterside_forms import (DARK, PALE, RUST, bezier, chain, disc, extrude, gear, jittered, ring_points,
                                     rivet, strip, tufts)

# ---------------------------------------------------------------- anchor

def anchor_rusted():
    mesh = new_mesh()
    crown, eye = Vector((0.0, 0.42, 0.07)), Vector((0.02, -0.55, 0.13))
    tube(mesh, [eye, crown.lerp(eye, 0.5), crown], lambda s: 0.038 + 0.03 * s, RUST, sides=10)
    for side in (-1, 1):
        arm = bezier(crown, crown + Vector((side * 0.22, 0.02, -0.01)), crown + Vector((side * 0.38, -0.08, 0.0)),
                     crown + Vector((side * 0.41, -0.3, 0.02 if side < 0 else 0.14)), 12)
        tube(mesh, arm, lambda s: 0.062 - 0.028 * s, RUST, sides=10)
        tip = arm[-1]
        heading = (arm[-1] - arm[-3]).normalized()
        turn = heading.to_track_quat("Z", "Y").to_matrix().to_4x4()
        extrude(mesh, ((-0.11, -0.1), (0.0, -0.06), (0.11, -0.1), (0.0, 0.16)), 0.035, DARK,
                Matrix.Translation(tip) @ turn @ at(rz=0.0))
    disc(mesh, crown + Vector((0, 0.04, 0)), 0.085, 0.11, DARK, axis="Z")
    neck = eye + Vector((0.0, 0.13, -0.005))
    low, high = neck + Vector((-0.25, 0.02, -0.12)), neck + Vector((0.23, -0.02, 0.36))
    tube(mesh, [low, neck, high], 0.028, DARK, sides=8)
    for end in (low, high):
        disc(mesh, end, 0.048, 0.05, DARK, sides=10, axis="X")
    tube(mesh, ring_points(eye + Vector((0.0, -0.09, -0.02)), 0.1, 18, (1, 0, 0), (0, 1, -0.25)), 0.02, RUST,
         sides=7, closed=True)
    links = bezier((0.02, -0.73, 0.08), (0.05, -0.9, 0.0), (0.42, -0.75, 0.02), (0.45, -0.35, 0.02))
    chain(mesh, links, RUST, 0.09, 0.013)
    stone_ruin.rng.seed(71)
    rng = jittered("anchor")
    tufts(mesh, [(rng.uniform(-0.45, 0.45), rng.uniform(-0.6, 0.55)) for _ in range(10)], (0.07, 0.18))
    return mesh


# ---------------------------------------------------------------- capstan

def capstan_iron():
    mesh = new_mesh()
    lathe(mesh, ((0.0, 0.0), (0.4, 0.0), (0.4, 0.05), (0.33, 0.09), (0.31, 0.13), (0.22, 0.17), (0.16, 0.34),
                 (0.155, 0.46), (0.2, 0.62), (0.3, 0.66), (0.33, 0.7), (0.33, 0.83), (0.3, 0.87), (0.14, 0.89),
                 (0.11, 0.93), (0.0, 0.94)), DARK, sides=32)
    for k in range(8):
        a = math.tau * k / 8
        way = Vector((math.cos(a), math.sin(a), 0.0))
        rib = [way * r + Vector((0, 0, z)) for r, z in ((0.27, 0.16), (0.185, 0.34), (0.18, 0.46), (0.25, 0.64))]
        strip(mesh, rib, 0.055, 0.035, RUST, normal=way)
        socket = way * 0.332 + Vector((0, 0, 0.765))
        strip(mesh, [socket - way * 0.02, socket + way * 0.004], 0.075, 0.075, "Shade", normal=(0, 0, 1))
        rim = [socket + Vector((0, 0, z)) + way.cross(Vector((0, 0, 1))) * s
               for s, z in ((-0.047, -0.047), (0.047, -0.047), (0.047, 0.047), (-0.047, 0.047))]
        strip(mesh, rim, 0.016, 0.016, RUST, normal=way, closed=True)
        rivet(mesh, way * 0.365 + Vector((0, 0, 0.052)), (0, 0, 1), RUST, 0.028)
        pawl = math.tau * (k + 0.5) / 8
        strip(mesh, [Vector((math.cos(pawl), math.sin(pawl), 0)) * r + Vector((0, 0, 0.11)) for r in (0.3, 0.39)],
              0.05, 0.05, RUST)
    bar = [(0.3, 0.0, 0.765), (0.56, 0.03, 0.73), (0.66, 0.05, 0.69)]
    tube(mesh, bar, 0.027, RUST, sides=8)
    stone_ruin.moss(mesh, [(0.06, 0.04, 0.16), (-0.15, -0.1, 0.09), (-0.3, 0.2, 0.08), (0.25, -0.25, 0.07)])
    stone_ruin.rng.seed(72)
    rng = jittered("capstan")
    tufts(mesh, [(0.46 * math.cos(a), 0.46 * math.sin(a)) for a in (rng.uniform(0, 6.3) for _ in range(14))],
          (0.09, 0.22))
    return mesh


# ---------------------------------------------------------------- sluice gear

def sluice_gear():
    mesh = new_mesh()
    stone_ruin.rng.seed(73)
    stone_ruin.block(mesh, (0.92, 0.36, 0.18), (0.0, 0.08, 0.05), slot=stone_ruin.STONE_GRIME)
    for x in (-0.34, 0.34):
        for y in (0.02, 0.14):
            strip(mesh, [(x, y, 0.1), (x, y, 1.12)], 0.09, 0.025, DARK, normal=(0, 1, 0))
        strip(mesh, [(x, 0.08, 0.1), (x, 0.08, 1.12)], 0.025, 0.12, DARK, normal=(0, 1, 0))
        strip(mesh, [(x * 0.62, -0.02, 0.14), (x, 0.0, 0.55)], 0.05, 0.02, RUST, normal=(0, 1, 0))
    strip(mesh, [(-0.45, 0.08, 1.14), (0.45, 0.08, 1.14)], 0.17, 0.09, DARK)
    for x in (-0.34, 0.34):
        rivet(mesh, (x, 0.08, 1.19), (0, 0, 1), RUST, 0.04)
    strip(mesh, [(-0.04, 0.08, 0.45), (-0.04, 0.08, 1.47)], 0.06, 0.05, RUST, normal=(0, 1, 0))
    for k in range(17):
        z = 0.6 + 0.052 * k
        strip(mesh, [(-0.012, 0.08, z), (0.028, 0.08, z)], 0.05, 0.024, RUST)
    big = Vector((0.17, -0.06, 0.86))
    gear(mesh, Matrix.Translation(big), 0.17, 18, 0.06)
    tube(mesh, [big + Vector((0, 0.16, 0)), big + Vector((0, -0.1, 0))], 0.022, RUST, sides=8)
    crank = Vector((-0.02, -0.28, 0.68))
    strip(mesh, [big + Vector((0, -0.09, 0)), Vector((big.x, -0.15, big.z)), Vector((crank.x, -0.15, crank.z))], 0.05,
          0.025, DARK, normal=(0, 1, 0))
    tube(mesh, [Vector((crank.x, -0.15, crank.z)), crank], 0.024, RUST, sides=8)
    wheel_centre = Vector((-0.2, -0.05, 0.68))
    gear(mesh, Matrix.Translation(wheel_centre), 0.1, 11, 0.06, spokes=4, tooth=0.026)

    def gate(u, v):
        return (-0.3 + 0.6 * u, 0.085 + noise.noise(Vector((u * 3, v * 3, 0))) * 0.02, 0.13 + 0.37 * v)

    sheet(mesh, (12, 8), gate, lambda u, v: noise.noise(Vector((u * 5, v * 4, 7.0))) < 0.28 and v < 0.96 - 0.2 * u,
          0.016, RUST, (0.6, 0.37), stray=0.1)
    strip(mesh, [(-0.31, 0.06, 0.4), (0.31, 0.06, 0.4)], 0.06, 0.03, DARK, normal=(0, 1, 0))
    stone_ruin.moss(mesh, [(-0.36, -0.05, 0.1), (0.39, 0.16, 0.08), (0.1, 0.1, 0.09)])
    return mesh


# ---------------------------------------------------------------- quay stones

STONES = (((0.72, 0.46, 0.36), (-0.85, 0.35, 0.16), (4, -3, 8)), ((0.66, 0.44, 0.34), (-0.1, 0.42, 0.1), (-6, 5, -4)),
          ((0.7, 0.48, 0.36), (0.72, 0.3, 0.17), (3, 14, 17)), ((0.62, 0.46, 0.33), (-0.55, 0.3, 0.4), (10, -12, -14)),
          ((0.68, 0.42, 0.35), (-0.5, -0.32, 0.1), (38, 8, 31)),
          ((0.55, 0.45, 0.34), (0.35, -0.2, 0.11), (-9, -24, -38)),
          ((0.6, 0.4, 0.3), (0.95, -0.42, 0.0), (21, 6, 66)), ((0.36, 0.34, 0.28), (0.05, -0.62, 0.02), (14, 31, 12)),
          ((0.3, 0.26, 0.22), (-1.1, -0.35, 0.03), (-28, 17, 52)))


def quay_stones_fallen():
    mesh = new_mesh()
    stone_ruin.rng.seed(74)
    for index, (size, centre, turn) in enumerate(STONES):
        slot = stone_ruin.STONE_GRIME if index % 3 else stone_ruin.STONE_DARK
        stone_ruin.block(mesh, size, centre, turn, slot, stone_ruin.BATTERED)
    cramp = [(-0.62, 0.36, 0.3), (-0.6, 0.37, 0.43), (-0.34, 0.41, 0.42), (-0.3, 0.42, 0.3)]
    tube(mesh, cramp, 0.018, RUST, sides=6)
    tube(mesh, ring_points((0.73, 0.06, 0.2), 0.085, 16, (1, 0, 0), (0, 0.2, 1)), 0.016, RUST, sides=6, closed=True)
    stone_ruin.moss(mesh, [(x + 0.1, y, 0.16) for _, (x, y, _z), _t in STONES[:8]])
    rng = jittered("stones")
    tufts(mesh, [(rng.uniform(-1.2, 1.2), rng.uniform(-0.7, 0.7)) for _ in range(14)], (0.1, 0.25))
    return mesh


# ---------------------------------------------------------------- nets

def _net_height(x, y):
    hump = sum(h * math.exp(-(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2))
               for cx, cy, rx, ry, h in ((-0.2, 0.05, 0.3, 0.24, 0.26), (0.28, -0.12, 0.24, 0.2, 0.18),
                                         (0.15, 0.22, 0.2, 0.18, 0.13)))
    return max(0.012, hump + 0.04 * noise.noise(Vector((x * 7, y * 7, 0.4))))


def _net_point(u, v):
    x = (u - 0.5) * 1.3 + 0.07 * noise.noise(Vector((u * 4, v * 4, 1.0)))
    y = (v - 0.5) * 1.0 + 0.07 * noise.noise(Vector((u * 4, v * 4, 5.0)))
    edge = 1.0 - 0.18 * max(0.0, (2 * u - 1) ** 2 + (2 * v - 1) ** 2 - 1.0)
    return Vector((x * edge, y * edge, _net_height(x * edge, y * edge) + 0.008))


def net_heap_old():
    rng = jittered("net")
    mesh = new_mesh()

    def bundle(u, v):
        point = _net_point(0.1 + 0.8 * u, 0.1 + 0.8 * v)
        point.z = max(0.0, point.z - 0.03 + 0.02 * noise.noise(point * 14))
        return point

    sheet(mesh, (30, 24), bundle, lambda u, v: (u - 0.5) ** 2 + (v - 0.5) ** 2 < 0.24, 0.012, "RottenCanvas",
          (1.0, 0.8), stray=0.3)
    lines = 17
    for along in (0, 1):
        for k in range(lines + 1):
            run = []
            for i in range(29):
                a, b = i / 28, k / lines
                uv = (a, b + 0.35 * (a - 0.5)) if along == 0 else (b - 0.35 * (a - 0.5), a)
                inside = 0.0 <= uv[0] <= 1.0 and 0.0 <= uv[1] <= 1.0 and rng.random() > 0.03
                if inside:
                    run.append(_net_point(*uv))
                if (not inside or i == 28) and len(run) > 1:
                    tube(mesh, run, 0.0055, "Burlap", sides=3)
                if not inside:
                    run = []
    head = [_net_point(u / 30, 0.04 + 0.05 * math.sin(u * 0.4)) + Vector((0, 0, 0.012)) for u in range(31)]
    head += [_net_point(1.0 - u / 30, 0.3 + 0.55 * (u / 30)) + Vector((0, 0, 0.03)) for u in range(4, 26)]
    tube(mesh, head, 0.019, "Burlap", sides=6)
    for k in range(3, len(head) - 2, 5):
        along = (head[k + 1] - head[k - 1]).normalized()
        turn = along.to_track_quat("Z", "Y").to_matrix().to_4x4()
        lathe(mesh, ((0.0, -0.06), (0.028, -0.055), (0.048, -0.02), (0.048, 0.02), (0.028, 0.055), (0.0, 0.06)),
              "GreyWood", Matrix.Translation(head[k] + Vector((0, 0, 0.02))) @ turn, 10)
    return mesh


# ---------------------------------------------------------------- outboard

def outboard_rusted():
    """An outboard motor left standing against a rotten trestle post."""
    mesh = new_mesh()
    lean = at(y=-0.05, rx=-9.0)
    rounded_box(mesh, (0.3, 0.44, 0.27), 0.09, PALE, lean @ at(0.0, 0.02, 0.93))
    rounded_box(mesh, (0.27, 0.4, 0.09), 0.035, DARK, lean @ at(0.0, 0.01, 0.76))
    tube(mesh, [lean @ Vector((0.0, -0.13, 1.08)), lean @ Vector((0.0, 0.0, 1.11)), lean @ Vector((0.0, 0.15, 1.08))],
         0.014, DARK, sides=6)
    leg = [lean @ Vector(p) for p in ((0.0, 0.03, 0.74), (0.0, 0.03, 0.22))]
    strip(mesh, leg, lambda s: 0.13 - 0.04 * s, 0.065, RUST, normal=(1, 0, 0))
    strip(mesh, [lean @ Vector((0.0, -0.12, 0.27)), lean @ Vector((0.0, 0.2, 0.27))], 0.15, 0.014, DARK)
    lathe(mesh, ((0.0, -0.17), (0.03, -0.14), (0.058, -0.05), (0.06, 0.07), (0.035, 0.12), (0.0, 0.13)), RUST,
          lean @ at(0.0, 0.04, 0.16, rx=-90.0), 14)
    strip(mesh, [lean @ Vector((0.0, 0.0, 0.12)), lean @ Vector((0.0, 0.05, 0.015))], 0.09, 0.012, DARK,
          normal=(1, 0, 0))
    hub = Vector((0.0, 0.2, 0.16))
    for k in range(3):
        blade = lean @ Matrix.Translation(hub) @ at(ry=120.0 * k + 15.0) @ at(rz=28.0)
        extrude(mesh, ((-0.012, 0.02), (0.02, 0.02), (0.075, 0.08), (0.055, 0.15), (0.0, 0.16), (-0.045, 0.1)), 0.009,
                DARK, blade)
    disc(mesh, lean @ hub, 0.03, 0.07, DARK)
    for side in (-0.09, 0.09):
        strip(mesh, [lean @ Vector((side, -0.14, 0.82)), lean @ Vector((side, -0.25, 0.78)),
                     lean @ Vector((side, -0.25, 0.55)), lean @ Vector((side, -0.16, 0.52))], 0.035, 0.028, DARK,
              normal=(1, 0, 0))
        tube(mesh, [lean @ Vector((side, -0.29, 0.56)), lean @ Vector((side, -0.14, 0.56))], 0.011, RUST, sides=6)
    tube(mesh, [lean @ Vector((0.0, -0.18, 0.8)), lean @ Vector((0.03, -0.44, 0.86)),
                lean @ Vector((0.05, -0.56, 0.87))], 0.019, DARK, sides=8)
    tube(mesh, [lean @ Vector((0.05, -0.53, 0.868)), lean @ Vector((0.06, -0.66, 0.875))], 0.028, "GreyWoodDark",
         sides=8)
    for x in (-0.19, 0.19):
        strip(mesh, [(x, -0.3, -0.04), (x, -0.25, 0.75)], 0.07, 0.07, "GreyWoodDark", normal=(0, 1, 0))
    strip(mesh, [(-0.29, -0.245, 0.72), (0.29, -0.245, 0.72)], 0.11, 0.045, "GreyWoodDark", normal=(0, 1, 0))
    return mesh


# ---------------------------------------------------------------- chain heap

def chain_heap_rusted():
    mesh = new_mesh()
    rng = jittered("chain heap")
    path = []
    for k in range(150):
        share = k / 149
        a = share * math.tau * 5.3
        r = 0.34 * (1.0 - 0.72 * share) + 0.07 * noise.noise(Vector((a * 0.7, 0.3, 0.0)))
        z = 0.02 + 0.19 * share ** 1.3 + 0.045 * max(0.0, noise.noise(Vector((a * 1.9, 2.0, 0.0))))
        path.append((r * math.cos(a) * 1.25 + 0.05 * math.sin(a * 0.37), r * math.sin(a), z))
    path = [(0.5, -0.24, 0.02), (0.44, -0.02, 0.02)] + path + [(-0.08, -0.12, 0.2), (-0.3, -0.4, 0.02),
                                                                 (-0.44, -0.3, 0.02)]
    chain(mesh, path, RUST, 0.1, 0.016)
    shackle = [(0.5 + dx, -0.29 + dy, 0.025) for dx, dy in
               ((-0.04, 0.05), (-0.06, -0.02), (-0.03, -0.08), (0.03, -0.08), (0.06, -0.02), (0.04, 0.05))]
    tube(mesh, shackle, 0.022, DARK, sides=8)
    tube(mesh, [(0.44, -0.24, 0.025), (0.56, -0.24, 0.025)], 0.016, DARK, sides=8)
    stone_ruin.rng.seed(75)
    tufts(mesh, [(rng.uniform(-0.45, 0.45), rng.uniform(-0.35, 0.35)) for _ in range(8)], (0.08, 0.2))
    return mesh
