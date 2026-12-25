"""The iron off the fronts: a balcony with its broken slab, an awning's frame, gutters and downpipes, a bent cross."""
import math

from mathutils import Matrix, Vector, noise

from kit.props import sheet
from remains_debris_core import (Pile, block, earth, in_disc, loft, moss, place, rng, rod, seeded, solid,
                                 spread, stone, tufts)
from remains_debris_heaps import crumbs, loose_brick

IRON = "CastIron"


def bar(mesh, matrix, points, radius=0.009, slot=IRON, sides=4):
    rod(mesh, [matrix @ Vector(p) for p in points], radius, slot, sides)


def scroll(mesh, matrix, centre, radius, turns=1.4, handed=1):
    """A curl of flat iron in the local xy plane."""
    steps = int(turns * 12)
    points = []
    for k in range(steps + 1):
        share = k / steps
        angle = handed * share * turns * math.tau
        r = radius * (1.0 - 0.7 * share)
        points.append(Vector(centre) + Vector((math.cos(angle) * r, math.sin(angle) * r, 0.0)))
    bar(mesh, matrix, points, 0.006)


def slab_piece(mesh, matrix, outline, thickness, slot="Stone"):
    """A broken flat of dressed stone from its plan outline, the upper arris worn."""
    n = len(outline)
    middle = sum((Vector((x, y, 0.0)) for x, y in outline), Vector()) / n

    def ring(z, inset):
        return [Vector((x, y, z)).lerp(Vector((middle.x, middle.y, z)), inset)
                + Vector((spread(0.008), spread(0.008), spread(0.005))) for x, y in outline]

    loft(mesh, [ring(0.0, 0.03), ring(thickness * 0.3, 0.0), ring(thickness * 0.82, 0.0), ring(thickness, 0.025)],
         slot, matrix)


def railing(mesh, matrix, width, height, lost=()):
    """A balcony rail lying in the local xy plane: two flats, upright bars and curls between them."""
    for y in (0.0, height * 0.14, height):
        bar(mesh, matrix, [(x, y + 0.02 * math.sin(x * 3.0 + y), 0.0) for x in
                           (-width / 2, -width / 4, 0.0, width / 4, width / 2)], 0.016)
    count = int(width / 0.12)
    for k in range(count + 1):
        x = -width / 2 + width * k / count
        if k in lost:
            bar(mesh, matrix, [(x, 0.0, 0.0), (x + spread(0.03), height * rng.uniform(0.2, 0.5), spread(0.03))])
            continue
        heavy = k in (0, count // 2, count)
        bend = spread(0.025)
        bar(mesh, matrix, [(x, -0.03 if heavy else 0.0, 0.0), (x + bend, height * 0.55, abs(bend)),
                           (x, height + (0.07 if heavy else 0.0), 0.0)], 0.017 if heavy else 0.009)
        if k % 3 == 1 and k + 1 <= count:
            gap = width / count
            scroll(mesh, matrix, (x + gap / 2, height * 0.74, 0.0), gap * 0.55, handed=1)
            scroll(mesh, matrix, (x + gap / 2, height * 0.34, 0.0), gap * 0.55, handed=-1)


@seeded
def balcony_fallen(mesh):
    earth(mesh, (0.0, 0.0), (1.15, 0.72), 0.09, grit="Soil")
    left = place((-0.45, 0.12, 0.09), (4, -7, 6))
    slab_piece(mesh, left, ((-0.52, -0.36), (0.3, -0.36), (0.44, -0.17), (0.3, 0.02), (0.4, 0.17), (0.27, 0.35),
                            (-0.52, 0.35)), 0.14)
    slab_piece(mesh, left @ place((0.0, -0.015, -0.05)), ((-0.46, -0.3), (0.22, -0.3), (0.28, 0.28), (-0.46, 0.28)),
               0.06)
    right = place((0.5, 0.02, 0.1), (-9, 13, -17))
    slab_piece(mesh, right, ((-0.3, -0.34), (0.38, -0.36), (0.38, 0.35), (-0.24, 0.36), (-0.14, 0.15), (-0.27, 0.0),
                             (-0.13, -0.16)), 0.14)
    for x, y, yaw in ((-0.85, 0.55, 25), (0.82, 0.48, -70)):
        for k, (length, height) in enumerate(((0.36, 0.1), (0.27, 0.09), (0.16, 0.08))):
            block(mesh, (length, 0.14, height), place((x, y, 0.06), (8, 4, yaw)) @ place((-(0.36 - length) / 2, 0.0,
                  0.08 * k - 0.02)), "Stone", chip=0.025)
    railing(mesh, place((-0.08, -0.72, 0.1), (13, 3, 3)), 1.5, 0.82, lost={4, 8, 9})
    railing(mesh, place((-0.93, 0.06, 0.27), (4, -16, -82)) @ place((0.1, -0.28, 0.0)), 0.62, 0.8, lost={2})
    ground = Pile()
    for _ in range(9):
        x, y = in_disc((1.05, 0.65))
        side = rng.uniform(0.07, 0.2)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, ground.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    for _ in range(8):
        loose_brick(mesh, ground, *in_disc((0.95, 0.55), (0.1, 0.25)))
    crumbs(mesh, ground, (1.2, 0.8), 55, ("Stone", "Mortar", "OldBrick"))
    moss(mesh, [(-0.7, 0.2, 0.1), (0.62, 0.05, 0.11), (-0.3, 0.0, 0.07), (0.3, 0.45, 0.09), (-0.9, -0.3, 0.08)])
    tufts(mesh, 20, (1.15, 0.8))


@seeded
def awning_frame_fallen(mesh):
    """The roller and its folding arms, one end still on a wall bracket, rags of canvas rotting off the roller."""
    earth(mesh, (0.0, 0.15), (1.1, 0.5), 0.04, grit="Soil")
    roller_a, roller_b = Vector((-1.15, 0.45, 0.09)), Vector((1.1, 0.3, 0.32))
    rod(mesh, [roller_a, roller_b], 0.04, IRON, sides=10)
    front = [Vector((-1.1, -0.55, 0.035)), Vector((-0.35, -0.62, 0.04)), Vector((0.3, -0.5, 0.12)),
             Vector((1.0, -0.28, 0.05))]
    rod(mesh, front, 0.022, IRON, sides=8)
    for start, elbow, end in ((roller_a, Vector((-0.6, -0.02, 0.06)), front[0]),
                              (roller_b, Vector((0.55, -0.05, 0.42)), front[3])):
        rod(mesh, [start, elbow], 0.018, IRON, sides=6)
        rod(mesh, [elbow, end], 0.018, IRON, sides=6)
        block(mesh, (0.06, 0.06, 0.05), place(elbow), IRON, chip=0.015, jitter=0.002)
    for end, turn in ((roller_a, (90, 0, -4)), (roller_b, (68, -14, 10))):
        plate = place(end, turn)
        block(mesh, (0.14, 0.22, 0.012), plate @ place((0.0, 0.0, 0.05)), IRON, chip=0.004, jitter=0.002)
        rod(mesh, [plate @ Vector((0, 0.08, 0.05)), plate @ Vector((0, -0.02, -0.02))], 0.014, IRON, sides=6)
    stone(mesh, (0.34, 0.26, 0.3), place((1.12, 0.36, 0.11), (6, 9, 20)), "Stone")
    canvas(mesh, roller_a, roller_b)
    flat = Matrix.Translation((-0.55, -0.48, 0.03))

    def rag(u, v):
        return flat @ Vector((u * 0.75 + 0.08 * math.sin(v * 7.0), v * 0.48,
                              0.02 * math.sin(u * 11.0) * math.sin(v * 8.0) + 0.02))

    sheet(mesh, (16, 11), rag, lambda u, v: _whole(u * 3.1, v * 3.1, 0.3), 0.004, "RottenCanvas", (0.75, 0.48))
    for k in range(3):
        x = -0.75 + k * 0.7 + spread(0.1)
        rod(mesh, [Vector((x, -0.45, 0.03)), Vector((x + spread(0.2), 0.05, 0.05)), Vector((x + spread(0.3), 0.3, 0.02))],
            0.008, IRON, sides=4)
    ground = Pile()
    crumbs(mesh, ground, (1.3, 0.8), 45, ("Stone", "Mortar", "Mortar"))
    moss(mesh, [(*in_disc((1.0, 0.5)), rng.uniform(0.05, 0.09)) for _ in range(8)])
    tufts(mesh, 18, (1.25, 0.75))


def _whole(u, v, holes):
    return noise.noise(Vector((u * 2.0, v * 2.0, 0.4))) > -holes


def canvas(mesh, a, b):
    """Rags hanging from the roller to the ground, longest where the roller lies low."""
    def point(u, v):
        top = a.lerp(b, 0.04 + 0.92 * u) + Vector((0.0, -0.02, 0.035))
        drop = v * 0.62
        down = min(drop, top.z - 0.03)
        out = drop - down
        return top + Vector((0.02 * math.sin(v * 9 + u * 23), -out - 0.04 * math.sin(u * 17.0) * v - 0.03 * v, -down))

    def keep(u, v):
        hem = 0.45 + 0.55 * noise.noise(Vector((u * 7.0, 2.0, 0.0))) + 0.25 * math.sin(u * 4.0)
        return v < max(0.12, hem) and _whole(u * 2.2, v, 0.34)

    sheet(mesh, (44, 13), point, keep, 0.004, "RottenCanvas", (2.2, 0.62))


def gutter(mesh, points, radius=0.075, slot=IRON):
    """A half-round gutter along the points, open upwards, its two walls and lips."""
    points = [Vector(p) for p in points]
    steps = 7
    rings = []
    for i, point in enumerate(points):
        ahead = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        side = ahead.cross(Vector((0, 0, 1))).normalized()
        up = side.cross(ahead).normalized()
        roll = Matrix.Rotation(spread(0.05) + 0.3 * math.sin(i * 1.3 + points[0].x * 5.0), 3, ahead)
        side, up = roll @ side, roll @ up
        arc = [math.pi + math.pi * k / steps for k in range(steps + 1)]
        outer = [point + side * math.cos(a) * radius + up * math.sin(a) * radius for a in arc]
        inner = [point + side * math.cos(a) * radius * 0.84 + up * math.sin(a) * radius * 0.84 for a in reversed(arc)]
        rings.append(outer + inner)
    count = len(rings[0])
    flat = [p for ring in rings for p in ring]
    faces = [(r * count + k, r * count + (k + 1) % count, (r + 1) * count + (k + 1) % count, (r + 1) * count + k)
             for r in range(len(rings) - 1) for k in range(count)]
    for r in (0, len(rings) - 1):
        faces += [(r * count + k, r * count + k + 1, r * count + count - 2 - k, r * count + count - 1 - k)
                  for k in range(steps)]
    solid(mesh, flat, faces, slot)


def pipe(mesh, points, radius=0.048, slot=IRON, sides=10):
    """A hollow downpipe through the points, its open ends showing the dark inside."""
    points = [Vector(p) for p in points]
    outer, inner = [], []
    for i, point in enumerate(points):
        ahead = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        side = ahead.orthogonal().normalized() if abs(ahead.z) > 0.9 else ahead.cross(Vector((0, 0, 1))).normalized()
        up = side.cross(ahead)
        for rings, r in ((outer, radius), (inner, radius * 0.8)):
            rings.append([point + (side * math.cos(math.tau * k / sides) + up * math.sin(math.tau * k / sides)) * r
                          for k in range(sides)])
    loft(mesh, outer + inner[::-1] + [outer[0]], slot, caps=False)
    for end, inward in ((0, points[1] - points[0]), (-1, points[-2] - points[-1])):
        collar = [points[end] + (p - points[end]) * 1.16 for p in outer[end]]
        loft(mesh, [collar, [p + inward.normalized() * 0.04 for p in collar]], slot, caps=False)


@seeded
def gutter_pipe_heap(mesh):
    earth(mesh, (0.0, 0.0), (0.82, 0.55), 0.05, grit="Soil")
    gutter(mesh, [(-1.05, -0.28, 0.1), (-0.55, -0.2, 0.09), (-0.05, -0.08, 0.14), (0.45, 0.1, 0.13),
                  (0.92, 0.33, 0.1)], slot="CorrugatedIron")
    gutter(mesh, [(-0.85, 0.42, 0.1), (-0.3, 0.3, 0.13), (0.2, -0.02, 0.24), (0.5, -0.45, 0.12)])
    gutter(mesh, [(0.15, 0.5, 0.11), (0.55, 0.42, 0.1), (0.9, 0.22, 0.09)])
    gutter(mesh, [(-0.55, -0.55, 0.09), (-0.15, -0.5, 0.085), (0.2, -0.55, 0.09)], slot="CorrugatedIron")
    pipe(mesh, [(-0.95, 0.12, 0.07), (-0.2, 0.08, 0.18), (0.5, 0.0, 0.3), (0.66, -0.03, 0.31), (0.78, -0.15, 0.24),
                (0.86, -0.42, 0.08)])
    pipe(mesh, [(-0.55, 0.55, 0.055), (-0.62, 0.05, 0.2), (-0.66, -0.45, 0.11)])
    pipe(mesh, [(0.25, -0.33, 0.07), (0.95, -0.12, 0.055)], slot="CorrugatedIron")
    pipe(mesh, [(-0.3, -0.33, 0.09), (-0.12, -0.3, 0.11), (-0.05, -0.2, 0.19), (-0.02, 0.0, 0.3)])
    for _ in range(6):
        x, y = in_disc((0.85, 0.55))
        hoop = place((x, y, rng.uniform(0.03, 0.14)), (spread(30), spread(30), rng.uniform(0, 360)))
        curve = [Vector((math.cos(a) * 0.085, math.sin(a) * 0.085, 0.0)) for a in
                 (math.pi * k / 6 for k in range(8))]
        bar(mesh, hoop, curve + [Vector((-0.1, -0.13, 0.0))], 0.007)
    ground = Pile()
    crumbs(mesh, ground, (1.1, 0.7), 40, ("Stone", "Mortar", "Mortar"))
    moss(mesh, [(*in_disc((0.8, 0.5)), rng.uniform(0.05, 0.09)) for _ in range(9)])
    tufts(mesh, 18, (1.0, 0.68))


@seeded
def cross_iron_bent(mesh):
    """A wrought cross torn from its footing: bent over in its stem, its ring and curls still on it."""
    earth(mesh, (0.0, 0.0), (0.62, 0.48), 0.09, grit="Soil")
    base = place((0.0, 0.05, 0.1), (5, -8, 14))
    block(mesh, (0.44, 0.4, 0.22), base, "Stone", chip=0.035)
    block(mesh, (0.3, 0.28, 0.1), base @ place((0.0, 0.0, 0.15)), "Stone", chip=0.03)
    stem = [base @ Vector((0, 0, 0.16)), Vector((0.02, 0.05, 0.62)), Vector((0.1, 0.02, 0.86)),
            Vector((0.27, -0.03, 1.04))]
    rod(mesh, stem, 0.026, IRON, sides=6)
    up = (stem[-1] - stem[-2]).normalized()
    across = up.cross(Vector((0.0, -1.0, 0.0))).normalized()
    head = Matrix((across, up, across.cross(up))).transposed().to_4x4()
    head.translation = stem[-1]
    bar(mesh, head, [(0, 0, 0), (0, 0.34, 0.0), (0.02, 0.68, 0.0)], 0.024)
    bar(mesh, head, [(-0.33, 0.33, 0), (0.0, 0.34, 0), (0.22, 0.35, 0), (0.32, 0.27, 0.03)], 0.022)
    ring = [(math.cos(math.tau * k / 20) * 0.17, 0.34 + math.sin(math.tau * k / 20) * 0.17, 0.0) for k in range(20)]
    bar(mesh, head, ring[2:] + ring[:1], 0.012)
    for x, y in ((-0.35, 0.33), (0.02, 0.72)):
        for dx, dy in ((0.04, 0.0), (-0.04, 0.0), (0.0, 0.045)):
            rod(mesh, [head @ Vector((x, y, 0)), head @ Vector((x + dx, y + dy, 0))], lambda s: 0.022 - 0.016 * s, IRON, 5)
    for side in (-1, 1):
        flip = head @ place((side * 0.085, 0.055, 0.0))
        scroll(mesh, flip, (0.0, 0.0, 0.0), 0.08, handed=side)
        curl = base @ place((side * 0.09, 0.0, 0.3), (90, 0, 0))
        scroll(mesh, curl, (0.0, 0.0, 0.0), 0.085, handed=-side)
    ground = Pile()
    for _ in range(14):
        x, y = in_disc((0.66, 0.5))
        side = rng.uniform(0.05, 0.15)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, ground.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    moss(mesh, [(0.0, 0.1, 0.1), (-0.14, -0.05, 0.08), (0.3, -0.2, 0.08)])
    tufts(mesh, 14, (0.52, 0.42))
