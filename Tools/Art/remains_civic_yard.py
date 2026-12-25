"""The school yard: swing, slide, climbing dome, roundabout, table tennis and goal, all rusted thin."""
import math
import random

import bmesh
from mathutils import Matrix, Vector

from kit.bent_sheet import Damage, bent_sheet
from kit.props import at, box, move_since, new_mesh, rod, sheet, tube
from kit.stone_ruin import moss
from kit.swept_tube import bent_tube, sagging
from remains_civic_parts import adopt, arc, chain, fold, footing, prism, soil

POST = 0.024
RAIL = 0.017


def _mark(mesh):
    mesh.bm.verts.ensure_lookup_table()
    return len(mesh.bm.verts)


def _since(mesh, mark):
    mesh.bm.verts.ensure_lookup_table()
    return mesh.bm.verts[mark:]


def _warp(verts, function):
    for vert in verts:
        vert.co = function(vert.co.copy())


def swing_frame():
    mesh = new_mesh()
    top, half = 2.24, 1.52
    frame = _mark(mesh)
    for side, lift in ((-1.0, 0.0), (1.0, 0.13)):
        x = side * half
        feet = ((x + side * 0.05, -0.74, 0.03), (x + side * 0.05, 0.74, 0.03 + lift))
        for foot in feet:
            bent_tube(mesh, (foot, (x, 0.0, top)), POST, "RustedMetal", sides=9)
        rod(mesh, (x + side * 0.031, -0.40, 1.03), (x + side * 0.031, 0.40, 1.03 + lift * 0.45), RAIL, "RustedMetal", 7)
        footing(mesh, (feet[0][0], feet[0][1], -0.02), 0.26, seed=int(side * 3) + 5)
        footing(mesh, (feet[1][0], feet[1][1], -0.02 + lift), 0.26, tilt=(lift * 130, 8.0), seed=int(side * 3) + 6)
    bar = [(-half - 0.08, 0.0, top + 0.01), (-0.5, 0.0, top - 0.025), (0.4, 0.0, top - 0.045),
           (half + 0.08, 0.0, top + 0.01)]
    bent_tube(mesh, bar, POST * 1.15, "RustedMetal", bend_radius=0.5, sides=10)
    for x in (-0.95, -0.4, 0.42, 0.97):
        tube(mesh, arc((x, 0.0, top - 0.045), 0.045, 0.0, 360.0, 10, "yz")[:-1], 0.008, "RustedMetal", 5, closed=True)
    # The frame leans out of square towards one side.
    _warp(_since(mesh, frame), lambda co: co + Vector((0.07 * max(co.z, 0.0) / top, 0.0, 0.0)))
    # One seat still hangs by one chain, the far end of it on the ground.
    hook = Vector((-0.88, 0.0, top - 0.1))
    seat_end = Vector((-0.80, -0.03, 0.56))
    chain(mesh, sagging(hook, seat_end, 0.015))
    plank = _mark(mesh)
    box(mesh, (0.46, 0.17, 0.034), "GreyWood", at(), chamfer=0.008)
    for end in (-0.205, 0.205):
        box(mesh, (0.035, 0.19, 0.046), "RustedMetal", at(end, 0.0, 0.0), chamfer=0.004)
    move_since(mesh, plank, Matrix.Translation((seat_end.x + 0.04, -0.03, 0.34)) @ at(ry=68.0))
    chain(mesh, sagging((-0.34, 0.0, top - 0.1), (-0.33, 0.01, 1.62), 0.0))
    chain(mesh, ((0.50, 0.0, top - 0.11), (0.50, 0.0, 1.95)))
    chain(mesh, ((0.35, -0.32, 0.015), (0.62, -0.16, 0.015), (0.55, 0.12, 0.015), (0.86, 0.2, 0.015)))
    soil(mesh, (-half, -0.74), (0.2, 0.2), "swing a", reach=0.12)
    soil(mesh, (half, -0.74), (0.2, 0.2), "swing b", reach=0.12)
    soil(mesh, (-half, 0.74), (0.2, 0.2), "swing c", reach=0.12)
    return fold(mesh)


# ---------------------------------------------------------------- slide

CHUTE_PATH = ((0.42, 1.36), (0.20, 1.30), (-0.35, 0.93), (-0.85, 0.57), (-1.22, 0.36), (-1.50, 0.28), (-1.80, 0.27))
CHUTE_PROFILE = ((-0.29, 0.15), (-0.255, 0.155), (-0.235, 0.03), (-0.19, 0.0), (-0.07, -0.004), (0.07, -0.004),
                 (0.19, 0.0), (0.235, 0.03), (0.255, 0.155), (0.29, 0.15))


def _along(path, share):
    lengths = [math.dist(a, b) for a, b in zip(path, path[1:])]
    walked = share * sum(lengths)
    for (a, b), length in zip(zip(path, path[1:]), lengths):
        if walked <= length or (a, b) == (path[-2], path[-1]):
            t = walked / length
            return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        walked -= length


def _chute(mesh):
    def point(u, v):
        index = u * (len(CHUTE_PROFILE) - 1)
        low = min(int(index), len(CHUTE_PROFILE) - 2)
        t = index - low
        (ax, az), (bx, bz) = CHUTE_PROFILE[low], CHUTE_PROFILE[low + 1]
        y, z = _along(CHUTE_PATH, v)
        dent = math.sin(v * 23.0 + u * 7.0) * math.sin(v * 9.0) * 0.012
        return (ax + (bx - ax) * t, y, z + az + (bz - az) * t + dent)

    def keep(u, v):
        holes = ((0.47, 0.83, 0.13, 0.055), (0.62, 0.90, 0.09, 0.035), (0.36, 0.38, 0.08, 0.04))
        return all(((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2 > 1.0 for cu, cv, ru, rv in holes)

    sheet(mesh, (27, 56), point, keep, 0.007, "CastIron", (0.75, 2.5), stray=0.2)
    for side in (CHUTE_PROFILE[0], CHUTE_PROFILE[-1]):
        lip = [(side[0], y, z + side[1]) for y, z in CHUTE_PATH]
        bent_tube(mesh, lip, 0.019, "RustedMetal", bend_radius=0.2, sides=8)


def slide():
    mesh = new_mesh()
    _chute(mesh)
    for x in (-0.29, 0.29):
        # Ladder stringer, hand rail hoop over the platform, and the posts under it.
        bent_tube(mesh, ((x, 1.58, 0.02), (x, 0.86, 1.42)), POST, "RustedMetal", sides=9)
        bent_tube(mesh, ((x, 1.60, 0.55), (x, 0.98, 1.72), (x, 0.72, 1.90), (x, 0.45, 1.86), (x, 0.40, 1.40)),
                  RAIL, "RustedMetal", bend_radius=0.14, sides=8)
        rod(mesh, (x, 0.83, 1.40), (x, 0.66, 0.02), POST, "RustedMetal", 8)
        rod(mesh, (x, 0.44, 1.38), (x, 0.66, 0.02), RAIL, "RustedMetal", 7)
        rod(mesh, (x * 0.85, -1.38, 0.30), (x * 0.95, -1.42, 0.0), POST, "RustedMetal", 8)
        footing(mesh, (x, 1.58, -0.04), 0.2, seed=int(x * 10) + 20)
        footing(mesh, (x, 0.66, -0.03), 0.22, seed=int(x * 10) + 30)
    for i in (1, 2, 3, 5, 6):
        t = i / 6.5
        rod(mesh, (-0.29, 1.58 - 0.72 * t, 0.02 + 1.40 * t), (0.29, 1.58 - 0.72 * t, 0.02 + 1.40 * t), RAIL,
            "RustedMetal", 7)
    rod(mesh, (-0.29, 1.10, 0.02), (0.14, 1.02, 0.05), RAIL, "RustedMetal", 7)  # a fallen rung
    bent_sheet(mesh, (0.56, 0.44), "RustedMetal", "platform", damage=Damage(dents=3, dent_depth=0.015, holes=2),
               matrix=at(0.0, 0.64, 1.405))
    soil(mesh, (0.0, -1.55), (0.4, 0.45), "slide foot", reach=0.16)
    soil(mesh, (0.0, 1.55), (0.6, 0.15), "slide ladder", reach=0.14)
    return fold(mesh)


# ---------------------------------------------------------------- climbing dome

def climbing_dome():
    mesh = new_mesh()
    rng = random.Random("climbing dome")
    shell = bmesh.new()
    bmesh.ops.create_icosphere(shell, subdivisions=2, radius=1.5)
    bmesh.ops.rotate(shell, verts=shell.verts, matrix=Matrix.Rotation(math.radians(31.72), 3, "Y"))
    crush = Vector((0.9, -0.6, 1.0))
    spots = {}
    for vert in shell.verts:
        if vert.co.z < -0.1:
            continue
        co = Vector((vert.co.x, vert.co.y, max(vert.co.z, 0.0) * 1.07))
        share = max(0.0, 1.0 - (co - crush).length / 1.15)
        spots[vert] = co + Vector((0.18, -0.12, -0.62)) * share
    edges = [edge for edge in shell.edges if all(vert in spots for vert in edge.verts)
             and not all(spots[vert].z < 0.01 for vert in edge.verts)]
    broken = set(rng.sample(range(len(edges)), 5))
    for i, edge in enumerate(edges):
        a, b = (spots[vert] for vert in edge.verts)
        if i in broken:
            start = a if a.z > b.z else b
            end = start.lerp(b if start == a else a, rng.uniform(0.35, 0.6)) - Vector((0.0, 0.0, 0.18))
            bent_tube(mesh, (start, end), 0.021, "RustedMetal", sides=7)
            continue
        bow = Vector((0.0, 0.0, -0.05 if (a - crush).length < 1.2 else 0.0))
        tube(mesh, (a, a.lerp(b, 0.5) + bow, b), 0.022, "RustedMetal", 7)
    for vert, co in spots.items():
        lump_ball = bmesh.new()
        bmesh.ops.create_icosphere(lump_ball, subdivisions=1, radius=0.045)
        adopt(mesh, lump_ball, "RustedMetal", Matrix.Translation(co))
        if co.z < 0.05:
            footing(mesh, (co.x, co.y, -0.03), 0.24, seed=len(mesh.bm.verts) % 97)
            soil(mesh, (co.x, co.y), (0.2, 0.2), f"dome {len(mesh.bm.verts)}", reach=0.09)
    shell.free()
    return fold(mesh)


# ---------------------------------------------------------------- roundabout

def roundabout():
    mesh = new_mesh()
    rng = random.Random("roundabout")
    radius, deck = 0.88, 0.2
    platform = _mark(mesh)
    for k in range(8):
        start = k * 45.0
        if k == 5:
            continue
        outline = [(0.14 * math.cos(math.radians(start + 2)), 0.14 * math.sin(math.radians(start + 2)))]
        outline += [(p.x, p.y) for p in arc((0, 0, 0), radius - 0.02, start + 1.2, start + 43.8, 5, "xy")]
        outline.append((0.14 * math.cos(math.radians(start + 43)), 0.14 * math.sin(math.radians(start + 43))))
        sag = rng.uniform(-0.012, 0.012) - (0.07 if k == 2 else 0.0)
        verts = prism(mesh, outline, 0.012, "RustedMetal", bevel=0.002)
        _warp(verts, lambda co, sag=sag: Vector((co.x, co.z, deck - co.y + sag * Vector((co.x, co.z)).length)))
    bmesh.ops.recalc_face_normals(mesh.bm, faces=list(mesh.bm.faces))
    tube(mesh, arc((0, 0, deck - 0.01), radius, 0, 360, 48, "xy")[:-1], 0.028, "RustedMetal", 8, closed=True)
    tube(mesh, arc((0, 0, deck - 0.09), radius * 0.55, 0, 360, 24, "xy")[:-1], 0.018, "RustedMetal", 6, closed=True)
    for k in range(8):
        angle = math.radians(k * 45.0)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        rod(mesh, out * 0.1 + Vector((0, 0, deck - 0.04)), out * radius + Vector((0, 0, deck - 0.03)), 0.02,
            "RustedMetal", 6)
    rod(mesh, (0, 0, -0.05), (0, 0, 0.66), 0.055, "RustedMetal", 12)
    tube(mesh, arc((0, 0, 0.67), 0.19, 0, 360, 20, "xy")[:-1], 0.018, "RustedPaint", 7, closed=True)
    for k in range(4):
        angle = math.radians(k * 90.0 + 22.5)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        rod(mesh, Vector((0, 0, 0.66)), out * 0.19 + Vector((0, 0, 0.67)), 0.012, "RustedMetal", 6)
        foot = out * (radius - 0.07) + Vector((0, 0, deck))
        top = out * (radius - 0.12) + Vector((0, 0, 0.72))
        inner = out * 0.2 + Vector((0, 0, 0.66))
        if k == 3:
            bent_tube(mesh, (foot, foot + out * 0.16 + Vector((0, 0, 0.3)), foot + out * 0.3 + Vector((0, 0, 0.22))),
                      RAIL, "RustedPaint", bend_radius=0.1, sides=8)
            continue
        bent_tube(mesh, (foot, top, inner), RAIL, "RustedPaint", bend_radius=0.16, sides=8)
    move_since(mesh, platform, Matrix.Translation((0, 0, -0.015)) @ at(ry=8.5, rx=-2.0))
    soil(mesh, (0.62, 0.0), (0.35, 0.9), "roundabout low", reach=0.2, height=0.09)
    footing(mesh, (0.0, 0.0, -0.05), 0.42, tilt=(0.0, 8.5), seed=41)
    return fold(mesh)


# ---------------------------------------------------------------- table tennis

def table_tennis():
    mesh = new_mesh()
    rng = random.Random("table tennis")
    half_long, half_wide, top = 1.37, 0.762, 0.76

    def slab(outline, tilt):
        verts = prism(mesh, outline, 0.065, "OldConcrete", bevel=0.008)
        _warp(verts, lambda co: Vector((co.x, co.z, top - 0.033 - co.y)))
        _warp(verts, lambda co: co + Vector((0.0, 0.0, tilt * co.x)))

    slab([(-half_long, -half_wide), (-0.012, -half_wide), (0.03, -0.3), (-0.02, 0.1), (0.018, half_wide),
          (-half_long, half_wide)], 0.0)
    slab([(0.006, -half_wide), (1.05, -half_wide), (1.13, -0.60), (1.27, -0.57), (half_long, -0.42),
          (half_long, half_wide), (0.036, half_wide), (-0.002, 0.1), (0.048, -0.3)], -0.022)
    corner = prism(mesh, [(0.0, 0.0), (0.30, 0.02), (0.25, 0.14), (0.12, 0.17)], 0.065, "OldConcrete", bevel=0.008)
    _warp(corner, lambda co: at(1.12, -0.98, 0.05, rz=28.0) @ Vector((co.x, co.z, -co.y)))
    for side in (-1.0, 1.0):
        x = side * 0.86
        leg = prism(mesh, [(-0.52, 0.0), (0.52, 0.0), (0.40, 0.17), (0.34, 0.69), (-0.34, 0.69), (-0.40, 0.17)],
                    0.13, "OldConcrete", bevel=0.012)
        _warp(leg, lambda co, x=x: Vector((x + co.y, co.x, co.z - 0.015)))
        for border in (-half_wide + 0.022, half_wide - 0.022):
            box(mesh, (0.95, 0.018, 0.002), "ChippedEnamel",
                at(side * rng.uniform(0.5, 0.8), border, top + 0.001 - 0.022 * max(side, 0.0) * 0.75), chamfer=0.0)
    for y in (-half_wide - 0.02, half_wide + 0.02):
        rod(mesh, (0.0, y, top - 0.06), (0.0, y * 1.02, top + 0.165), 0.018, "RustedMetal", 8)
    net = [(0.0, -half_wide - 0.02, top + 0.155), (0.01, -0.35, top + 0.145), (0.09, 0.02, top + 0.085),
           (0.03, 0.4, top + 0.135), (0.0, half_wide + 0.02, top + 0.155)]
    bent_tube(mesh, net, 0.010, "RustedMetal", bend_radius=0.2, sides=7)
    bent_tube(mesh, [(x * 0.5, y, z - 0.125) for x, y, z in net], 0.008, "RustedMetal", bend_radius=0.2, sides=6)
    for i in range(1, 22):
        t = i / 22.0
        y = -half_wide - 0.02 + t * 2 * (half_wide + 0.02)
        if 0.56 < t < 0.68:
            continue
        lean = 0.09 * max(0.0, 1.0 - abs(y - 0.02) / 0.45)
        rod(mesh, (lean, y, top + 0.15 - lean * 0.75), (lean * 0.5, y + rng.uniform(-0.01, 0.01), top + 0.025),
            0.004, "RustedMetal", 4)
    moss(mesh, [(0.02, -0.62, 0.07), (0.01, -0.45, 0.05), (0.03, 0.55, 0.09), (-1.2, 0.6, 0.12), (-1.05, 0.68, 0.07),
                (1.15, 0.2, 0.06), (-0.5, -0.66, 0.05)])
    for x in (-0.86, 0.86):
        soil(mesh, (x, 0.0), (0.16, 1.05), f"table leg {x}", reach=0.11)
    return fold(mesh)


# ---------------------------------------------------------------- goal

def goal_frame():
    mesh = new_mesh()
    rng = random.Random("goal net")
    half, high, back = 1.48, 1.96, 1.02
    front = -0.5
    bar = [(-half, front, high), (-0.4, front + 0.01, high - 0.07), (0.35, front + 0.03, high - 0.14),
           (half + 0.06, front, high - 0.015)]
    bent_tube(mesh, [(-half, front, -0.03)] + bar[:1] + bar[1:] + [(half + 0.02, front, 0.11)], 0.044, "RustedMetal",
              bend_radius=0.07, sides=12)
    for side in (-1.0, 1.0):
        x = side * half + (0.05 if side > 0 else 0.0)
        bent_tube(mesh, ((x, front, high - 0.03), (x, front + 0.42, high - 0.1), (x, front + back, 0.05),
                         (x, front, 0.04 + (0.08 if side > 0 else 0.0))), 0.022, "RustedMetal", bend_radius=0.12,
                  sides=8)
    bent_tube(mesh, ((-half, front + back, 0.045), (-0.3, front + back + 0.06, 0.03),
                     (half + 0.05, front + back - 0.03, 0.05)), 0.022, "RustedMetal", bend_radius=0.3, sides=8)
    footing(mesh, (-half, front, -0.05), 0.27, seed=51)
    footing(mesh, (half + 0.04, front, 0.04), 0.27, tilt=(9.0, -14.0), seed=52)
    # What is left of the net: cords hanging from the bar and the rear stays, a few still tied across.
    hangs = []
    for i in range(19):
        x = -half + 0.12 + i * 0.152
        t = (x + half) / (2 * half)
        top = Vector((x, front + 0.02, high - 0.14 * math.sin(math.pi * t) - 0.04))
        length = rng.choice((0.12, 0.25, 0.4, 0.75, 1.1, 0.3))
        end = top + Vector((rng.uniform(-0.1, 0.1), rng.uniform(0.0, 0.25), -length))
        path = sagging(top, end, -0.03, 6)
        tube(mesh, path, 0.004, "Burlap", 4)
        hangs.append(path)
    for a, b in zip(hangs, hangs[1:]):
        for step in (2, 4):
            if rng.random() < 0.55 and (a[step] - b[step]).length < 0.4:
                tube(mesh, sagging(a[step], b[step], rng.uniform(0.02, 0.09), 5), 0.0035, "Burlap", 4)
    heap = [(-1.3, 0.35, 0.02), (-0.95, 0.15, 0.05), (-0.7, 0.4, 0.015), (-1.05, 0.5, 0.04), (-0.55, 0.18, 0.02),
            (-1.25, 0.1, 0.03), (-0.8, 0.0, 0.015)]
    for offset in (0.0, 0.07, -0.08):
        bent_tube(mesh, [(x + offset, y + offset * rng.uniform(-1, 1), z) for x, y, z in heap], 0.0045, "Burlap",
                  bend_radius=0.12, sides=4)
    soil(mesh, (-half, front), (0.22, 0.22), "goal left", reach=0.12)
    soil(mesh, (0.0, front + back), (2.7, 0.08), "goal back", reach=0.1, height=0.04)
    return fold(mesh)


YARD_MODELS = {
    "SwingFrameRusted": swing_frame, "SlideRusted": slide, "ClimbingDomeRusted": climbing_dome,
    "RoundaboutRusted": roundabout, "TableTennisConcrete": table_tennis, "GoalFrameRusted": goal_frame,
}
