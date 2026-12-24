"""Metal street furniture a century on: signs, a phone kiosk, a post box, a stall, terrace chairs, a pole and a
bicycle."""
import math

from mathutils import Matrix, Vector, noise

from kit.bent_sheet import Damage, bent_sheet
from kit.foot_bank import foot_bank
from kit.props import at, dent, lathe, lump, move_since, new_mesh, paint_face, rod, rounded_box, sheet, tube
from kit.swept_tube import bent_tube, sagging
from remains_loot_painted import slot_for
from remains_rooms_sheets import plain_sheet
from remains_base_parts import bolt, heap, old_board, seeded, vert_count

IRON = "RustedMetal"
BRICK_NAME = "BrickEnamel"
# The kit's red slot reads as fresh paint under an overcast sky; these things take a dull brick sheet instead.
BRICK_RED = f"Scan{BRICK_NAME}"
slot_for(BRICK_NAME)


def _paint_brick_red():
    plain_sheet(BRICK_NAME, (0.30, 0.15, 0.10), 0.2, metallic=0.2, dirt=(0.16, 0.10, 0.06), dirt_share=0.55,
                chips=((0.23, 0.13, 0.07), 0.14))


# The RustedPaint scan is red-brown under every tint, so bleached sign faces are chipped enamel.
ENAMEL = "ChippedEnamel"
PANEL = Damage(dents=3, dent_depth=0.015, bend=0.0, curl=0.02, ragged=0.04, holes=0.15)
PLATE_RINGS = 16
PLATE_SEGMENTS = 72
POST_HEIGHT = 2.5


def round_outline(radius):
    return lambda angle: radius


def triangle_outline(radius):
    def outline(angle):
        sector = (angle - math.pi / 2) % (math.tau / 3) - math.pi / 3
        return radius * 0.5 / math.cos(sector)
    return outline


def box_outline(width, height):
    def outline(angle):
        c, s = abs(math.cos(angle)), abs(math.sin(angle))
        return ((c / (width / 2)) ** 10 + (s / (height / 2)) ** 10) ** -0.1
    return outline


def _plate(mesh, outline, matrix, face_slot, seed, rim_slot=None, inner=0.76):
    """A dented, rust-holed sign plate facing -Y; outside `inner` of its radius it is painted `rim_slot`."""
    offset = Vector((seeded(seed).uniform(0.0, 50.0), 0.0, 0.0))
    start = vert_count(mesh)

    def point(ring, segment, depth):
        angle = math.tau * segment / PLATE_SEGMENTS
        out = ring / PLATE_RINGS
        r = outline(angle) * out
        x, z = math.cos(angle) * r, math.sin(angle) * r
        ragged = 0.03 * noise.noise(Vector((x * 4.0, z * 4.0, 0.0)) + offset)
        corner_fold = 0.09 * max(0.0, x * 0.8 + z * 0.7 - 0.18)
        return mesh.bm.verts.new((x, depth + ragged + corner_fold, z))

    def lost(ring, segment):
        angle = math.tau * (segment + 0.5) / PLATE_SEGMENTS
        r = outline(angle) * (ring + 0.5) / PLATE_RINGS
        spot = Vector((math.cos(angle) * r, math.sin(angle) * r, 0.0)) + offset
        rot = noise.noise(spot * 9.0) + 0.5 * noise.noise(spot * 23.0)
        return rot > (0.55 if ring > PLATE_RINGS - 3 else 0.72)

    front = [[point(r, s, -0.004) for s in range(PLATE_SEGMENTS)] for r in range(PLATE_RINGS + 1)]
    back = [[point(r, s, 0.004) for s in range(PLATE_SEGMENTS)] for r in range(PLATE_RINGS + 1)]
    kept = {(r, s) for r in range(PLATE_RINGS) for s in range(PLATE_SEGMENTS) if not lost(r, s)}
    for r, s in kept:
        _plate_cell(mesh, (front, back), (r, s), kept,
                    rim_slot if rim_slot and r >= PLATE_RINGS * inner else face_slot)
    move_since(mesh, start, matrix)
    rim = [matrix @ Vector((math.cos(a) * outline(a), 0.09 * max(
        0.0, outline(a) * (0.8 * math.cos(a) + 0.7 * math.sin(a)) - 0.18), math.sin(a) * outline(a)))
        for a in (math.tau * s / PLATE_SEGMENTS for s in range(PLATE_SEGMENTS))]
    tube(mesh, rim, 0.009, IRON, 6, closed=True)


def _plate_cell(mesh, faces, cell, kept, slot):
    front, back = faces
    r, s = cell
    n = (s + 1) % PLATE_SEGMENTS
    corners = ((r, s), (r + 1, s), (r + 1, n), (r, n))
    if r == 0:
        corners = corners[:3]
    for side, verts, painted in ((front, corners, slot), (back, corners[::-1], IRON)):
        ring = list(dict.fromkeys(side[a][b] for a, b in verts))
        paint_face(mesh, ring, painted, [(v.co.x, v.co.z) for v in ring])
    neighbours = ((r, (s - 1) % PLATE_SEGMENTS), (r + 1, s), (r, n), (r - 1, s))
    edges = (((r, s), (r + 1, s)), ((r + 1, s), (r + 1, n)), ((r + 1, n), (r, n)), ((r, n), (r, s)))
    for neighbour, (a, b) in zip(neighbours, edges):
        if neighbour in kept or neighbour[0] < 0:
            continue
        wall = (front[b[0]][b[1]], front[a[0]][a[1]], back[a[0]][a[1]], back[b[0]][b[1]])
        paint_face(mesh, wall, IRON, [(v.co.x, v.co.z) for v in wall])


def _sign_post(mesh, path, seed):
    tube(mesh, path, 0.032, IRON, 10)
    foot = Vector(path[0])
    heap(mesh, (foot.x, foot.y, -0.01), (0.2, 0.18), 0.07, "OldConcrete", seed, 0.6)


def _clamps(mesh, points):
    for point in points:
        bolt(mesh, point, (0.0, -1.0, 0.0), 0.018)


def road_sign_bent():
    """Hit low down: the post kinked, the triangle twisted round."""
    _paint_brick_red()
    mesh = new_mesh()
    path = [(0.0, 0.0, 0.0), (0.01, 0.0, 0.75), (0.17, -0.04, 1.02), (0.52, -0.1, 2.24)]
    _sign_post(mesh, path, "bent foot")
    place = at(0.49, -0.14, 1.99, rz=17.0) @ at(rx=-5.0, ry=19.0)
    _plate(mesh, triangle_outline(0.54), place, ENAMEL, "bent sign", BRICK_RED, 0.68)
    _clamps(mesh, [place @ Vector((0.0, -0.012, z)) for z in (-0.13, 0.19)])
    foot_bank(mesh, (0.2, 0.2), "bent sign", reach=0.2)
    return mesh


def road_sign_round():
    _paint_brick_red()
    mesh = new_mesh()
    _sign_post(mesh, [(0.0, 0.0, 0.0), (0.04, 0.02, 1.2), (0.09, 0.05, POST_HEIGHT - 0.1)], "round foot")
    place = at(0.084, 0.004, 2.25, rz=-7.0) @ at(ry=4.0)
    _plate(mesh, round_outline(0.34), place, ENAMEL, "round sign", BRICK_RED)
    _clamps(mesh, [place @ Vector((0.0, -0.012, z)) for z in (-0.17, 0.12)])
    lower = at(0.063, -0.016, 1.72, rz=11.0) @ at(ry=-9.0)
    _plate(mesh, box_outline(0.46, 0.2), lower, ENAMEL, "round plate")
    _clamps(mesh, [lower @ Vector((0.0, -0.012, 0.0))])
    foot_bank(mesh, (0.2, 0.2), "round sign", reach=0.2)
    return mesh


def road_sign_fallen():
    """Torn out with its concrete foot and lying where it fell."""
    mesh = new_mesh()
    path = [(-1.2, 0.05, 0.16), (-0.1, 0.03, 0.05), (0.3, 0.0, 0.14), (1.2, -0.06, 0.08)]
    tube(mesh, path, 0.032, IRON, 10)
    lump(mesh, (-1.25, 0.05, 0.14), (0.36, 0.34, 0.32), "OldConcrete", seeded("fallen foot"), 0.25)
    place = at(0.95, -0.05, 0.13, rz=12.0) @ at(rx=-82.0, ry=8.0)
    _plate(mesh, box_outline(0.8, 0.56), place, ENAMEL, "fallen sign", "RustedPaintBlue", 0.84)
    foot_bank(mesh, (2.2, 0.4), "fallen sign", reach=0.14, height=0.05, tufts=22)
    return mesh


def _scroll(centre, radius, turns, sense):
    """An iron curl in the YZ plane, winding in towards `centre`."""
    cx, cy, cz = centre
    steps = int(turns * 20)
    return [(cx, cy + math.cos(sense * math.tau * turns * i / steps) * radius * (1.0 - 0.7 * i / steps),
             cz + math.sin(sense * math.tau * turns * i / steps) * radius * (1.0 - 0.7 * i / steps))
            for i in range(steps + 1)]


def shop_sign_hanging():
    """A wrought bracket on the wall behind (+Y), its sign hanging by one chain."""
    mesh = new_mesh()
    wall, top = 0.45, 2.95
    bent_sheet(mesh, (0.1, 0.62), IRON, "wall plate", None, Damage(1, 0.005, 0.0, 0.004, 0.006, 0.0), 0.012,
               at(0.0, wall, top - 0.25, rx=90.0))
    for z in (top - 0.5, top - 0.25, top):
        bolt(mesh, (0.0, wall - 0.012, z), (0.0, -1.0, 0.0), 0.016)
    rod(mesh, (0.0, wall, top), (0.0, -0.5, top - 0.02), 0.018, IRON, 8)
    bent_tube(mesh, [(0.0, wall, top - 0.52), (0.0, 0.05, top - 0.2), (0.0, -0.22, top - 0.03)], 0.014, IRON, 0.2)
    tube(mesh, _scroll((0.0, 0.22, top - 0.14), 0.12, 1.6, 1), 0.009, IRON, 6)
    tube(mesh, _scroll((0.0, -0.5, top - 0.09), 0.07, 1.4, -1), 0.009, IRON, 6)
    hook = Vector((0.0, -0.36, top - 0.03))
    corner = Vector((0.0, -0.31, top - 0.3))
    _chain(mesh, hook, corner)
    _chain(mesh, Vector((0.0, 0.14, top - 0.01)), Vector((0.0, 0.14, top - 0.17)))
    place = Matrix.Translation(corner) @ at(rx=38.0) @ Matrix.Translation((0.0, 0.3, -0.2)) @ at(rz=90.0)
    _plate(mesh, box_outline(0.7, 0.44), place, ENAMEL, "hanging sign", "RustedPaintGreen", 0.8)
    return mesh


def _chain(mesh, start, end):
    links = max(2, int((end - start).length / 0.035))
    for i in range(links):
        centre = start.lerp(end, (i + 0.5) / links)
        side = Vector((1.0, 0.0, 0.0)) if i % 2 else Vector((0.0, 1.0, 0.0))
        ring = [centre + side * math.cos(a) * 0.012 + Vector((0.0, 0.0, math.sin(a) * 0.024))
                for a in (math.tau * k / 8 for k in range(8))]
        tube(mesh, ring, 0.004, IRON, 4, closed=True)


def shop_sign_fallen():
    """A long fascia sign in its iron frame, propped on the piece of bracket it brought down."""
    _paint_brick_red()
    mesh = new_mesh()
    start = vert_count(mesh)
    _plate(mesh, box_outline(1.75, 0.5), at(), ENAMEL, "fascia", BRICK_RED, 0.8)
    for x in (-0.55, 0.0, 0.55):
        rod(mesh, (x, 0.02, -0.27), (x + 0.03, 0.02, 0.27), 0.012, IRON, 6)
    move_since(mesh, start, at(0.0, 0.0, 0.2, rz=4.0) @ at(rx=-68.0, ry=-5.0))
    bent_tube(mesh, [(-0.7, -0.35, 0.02), (-0.2, 0.05, 0.05), (0.1, 0.38, 0.12), (0.45, 0.4, 0.03)],
              0.016, IRON, 0.1)
    tube(mesh, [(x, 0.38 + z, 0.03) for _, z, x in _scroll((0.0, 0.0, 0.62), 0.14, 1.5, 1)], 0.009, IRON, 6)
    lump(mesh, (-0.72, -0.34, 0.05), (0.2, 0.16, 0.12), "OldConcrete", seeded("fascia rubble"), 0.4)
    foot_bank(mesh, (1.6, 0.5), "fascia", reach=0.12, height=0.05, tufts=18)
    return mesh


def phone_kiosk_frame():
    _paint_brick_red()
    mesh = new_mesh()
    half, top = 0.43, 2.12
    for x in (-half, half):
        for y in (-half, half):
            bent_sheet(mesh, (0.07, top), BRICK_RED, f"post a {x} {y}", None, PANEL, 0.008,
                       at(x, y, top / 2, rx=90.0))
            bent_sheet(mesh, (0.07, top), BRICK_RED, f"post b {x} {y}", None, PANEL, 0.008,
                       at(x, y, top / 2, rz=90.0) @ at(rx=90.0))
    _kiosk_walls(mesh, half)
    _kiosk_roof(mesh, half, top)
    _kiosk_telephone(mesh, half)
    _kiosk_door(mesh, half)
    foot_bank(mesh, (0.95, 0.95), "kiosk", reach=0.18)
    return mesh


def _kiosk_walls(mesh, half):
    """Sheet below, empty glazing bars above, on the three sides that keep them."""
    for turn in (90.0, 180.0, 270.0):
        start = vert_count(mesh)
        bent_sheet(mesh, (2 * half, 0.62), BRICK_RED, f"panel {turn}", None, PANEL, 0.006,
                   at(0.0, -half, 0.42, rx=90.0))
        for z in (0.1, 0.74, 1.14, 1.54, 1.94):
            rod(mesh, (-half, -half, z), (half, -half, z + (0.012 if turn == 90.0 else 0.0)), 0.016,
                BRICK_RED, 6)
        if turn != 270.0:
            rod(mesh, (0.0, -half, 0.74), (0.01, -half, 1.94), 0.012, BRICK_RED, 6)
        move_since(mesh, start, at(rz=turn))


def _kiosk_roof(mesh, half, top):
    for turn in (0.0, 90.0, 180.0, 270.0):
        start = vert_count(mesh)
        bent_sheet(mesh, (2 * half + 0.1, 0.16), BRICK_RED, f"fascia {turn}", None, PANEL, 0.008,
                   at(0.0, -half - 0.02, top + 0.02, rx=90.0))
        move_since(mesh, start, at(rz=turn))
    reach = half + 0.06

    def dome(u, v):
        x, y = (u - 0.5) * 2 * reach, (v - 0.5) * 2 * reach
        rise = 0.17 * max(0.0, 1.0 - (x / reach) ** 4) * max(0.0, 1.0 - (y / reach) ** 4)
        sag = 0.05 * math.exp(-((x - 0.15) ** 2 + (y + 0.1) ** 2) / 0.03)
        return (x, y, top + 0.1 + rise - sag)

    def keeps(u, v):
        return noise.noise(Vector((u * 6.0, v * 6.0, 9.0))) < 0.42

    sheet(mesh, (28, 28), dome, keeps, 0.008, BRICK_RED, (2 * reach, 2 * reach), stray=0.15)


def _kiosk_telephone(mesh, half):
    start = vert_count(mesh)
    rounded_box(mesh, (0.3, 0.16, 0.42), 0.035, IRON, at(0.02, half - 0.12, 1.28))
    mesh.bm.verts.ensure_lookup_table()
    dent(mesh.bm.verts[start:], (0.1, half - 0.2, 1.35), 0.14, (-0.02, 0.035, 0.0))
    lathe(mesh, [(0.0, 0.0), (0.085, 0.0), (0.085, 0.012), (0.06, 0.018), (0.0, 0.018)], "CastIron",
          at(0.02, half - 0.2, 1.25, rx=90.0), sides=24)
    cord = sagging((-0.12, half - 0.2, 1.3), (-0.2, half - 0.28, 0.66), -0.06, 24)
    tube(mesh, cord, 0.009, "PerishedRubber", 6)
    bent_tube(mesh, [(-0.2, half - 0.28, 0.66), (-0.2, half - 0.3, 0.62), (-0.2, half - 0.34, 0.5),
                     (-0.2, half - 0.31, 0.46)], 0.022, "PerishedRubber", 0.03, 8)
    rod(mesh, (0.02, half - 0.02, 1.06), (0.02, half - 0.16, 1.06), 0.02, IRON, 8)


def _kiosk_door(mesh, half):
    """Off its hinges and leaning against the front corner."""
    start = vert_count(mesh)
    width, height = 0.78, 1.95
    for x in (-width / 2, width / 2):
        rod(mesh, (x, 0.0, 0.0), (x, 0.0, height), 0.024, BRICK_RED, 8)
    for z in (0.02, 0.62, 1.05, 1.48, height):
        rod(mesh, (-width / 2, 0.0, z), (width / 2, 0.0, z), 0.018, BRICK_RED, 6)
    bent_sheet(mesh, (width, 0.58), BRICK_RED, "door panel", None, PANEL, 0.006,
               at(0.0, 0.0, 0.32, rx=90.0))
    bent_tube(mesh, [(0.3, -0.03, 0.95), (0.3, -0.08, 0.98), (0.3, -0.08, 1.18), (0.3, -0.03, 1.21)], 0.012,
              IRON, 0.03, 8)
    move_since(mesh, start, at(0.64, -half - 0.02, 0.0, rz=72.0) @ at(rx=-9.0, ry=3.0))


def post_box_rusted():
    """A pillar box: fluted cap, hooded slot, a door that no longer closes."""
    _paint_brick_red()
    mesh = new_mesh()
    start = vert_count(mesh)
    lathe(mesh, [(0.0, 0.0), (0.27, 0.0), (0.27, 0.09), (0.235, 0.12), (0.235, 0.14), (0.215, 0.16),
                 (0.215, 1.22), (0.232, 1.25), (0.215, 1.28), (0.215, 1.33), (0.26, 1.35), (0.265, 1.4),
                 (0.235, 1.43), (0.19, 1.49), (0.11, 1.535), (0.04, 1.55), (0.045, 1.585), (0.0, 1.6)],
          BRICK_RED, sides=48)
    mesh.bm.verts.ensure_lookup_table()
    dent(mesh.bm.verts[start:], (0.2, -0.1, 0.55), 0.3, (-0.035, 0.02, 0.0))
    _curved_patch(mesh, (0.224, 0.3, 0.86), 54.0, BRICK_RED, "box door")
    _curved_patch(mesh, (0.223, 1.02, 1.18), 40.0, IRON, "box notice")
    bent_tube(mesh, [(-0.13, -0.18, 1.255), (-0.1, -0.265, 1.255), (0.1, -0.265, 1.255), (0.13, -0.18, 1.255)],
              0.022, BRICK_RED, 0.06, 8)
    rod(mesh, (-0.09, -0.222, 1.215), (0.09, -0.222, 1.215), 0.014, "PerishedRubber", 8)
    for z in (0.42, 0.74):
        rod(mesh, (-0.1, -0.2, z - 0.05), (-0.1, -0.2, z + 0.05), 0.016, IRON, 8)
    bolt(mesh, (0.06, -0.226, 0.62), (0.2, -1.0, 0.0), 0.02)
    move_since(mesh, start, at(rx=3.0, ry=-5.0))
    foot_bank(mesh, (0.5, 0.5), "post box", reach=0.2)
    return mesh


def _curved_patch(mesh, extent, degrees, slot, seed):
    """A plate on the front of the pillar; `extent` = (radius, low, high)."""
    radius, low, high = extent
    half = math.radians(degrees) / 2

    def point(u, v):
        angle = -math.pi / 2 + (u - 0.5) * 2 * half
        swing = 0.012 * u if slot == BRICK_RED else 0.0
        return (math.cos(angle) * (radius + swing), math.sin(angle) * (radius + swing), low + v * (high - low))

    sheet(mesh, (14, 14), point, lambda u, v: True, 0.01, slot, (radius * 2 * half, high - low), stray=0.02)


def market_stall_frame():
    """Bent tube stall: the frame of its roof, one end buckled, boards of the counter left."""
    mesh = new_mesh()
    paint = "RustedPaintGreen"
    for x, lean in ((-1.1, 0.0), (1.1, 0.34)):
        for y in (-0.55, 0.55):
            bent_tube(mesh, [(x, y, 0.0), (x + lean * 0.15, y, 0.95), (x + lean, y * 0.96, 2.0 - lean * 0.9)],
                      0.026, paint, 0.2)
        bent_tube(mesh, [(x + lean, -0.53, 2.0 - lean * 0.9), (x + lean, 0.0, 2.35 - lean * 1.1),
                         (x + lean, 0.53, 2.0 - lean * 0.9)], 0.022, paint, 0.1)
        rod(mesh, (x + lean * 0.14, -0.55, 0.88), (x + lean * 0.14, 0.55, 0.88), 0.022, IRON, 8)
    for y, z in ((-0.53, 2.0), (0.53, 2.0), (0.0, 2.35)):
        drop = 0.3 if z < 2.2 else 0.38
        tube(mesh, sagging((-1.1, y, z), (1.44, y, z - drop - (0.02 if y else 0.0)), 0.07), 0.022, paint, 8)
    for y in (-0.55, 0.55):
        rod(mesh, (-1.12, y, 0.88), (1.16, y, 0.88), 0.022, IRON, 8)
        rod(mesh, (-1.1, y, 0.25), (-0.45, y, 0.88), 0.012, IRON, 6)
    rng = seeded("stall boards")
    for y, width in ((-0.36, 0.22), (-0.11, 0.2), (0.36, 0.21)):
        old_board(mesh, (-1.14, y, 0.93), (0.95 - rng.uniform(0.0, 0.3), y, 0.93), width, 0.035, rng,
                  "GreyWoodDark", (0.0, 0.0, 1.0))
    old_board(mesh, (0.2, 0.12, 0.03), (1.1, 0.15, 0.9), 0.2, 0.035, rng, front=(-0.7, 0.0, 0.7))
    old_board(mesh, (-0.55, -0.72, 0.03), (0.5, -0.66, 0.04), 0.18, 0.03, rng, front=(0.0, 0.0, 1.0))
    foot_bank(mesh, (2.3, 1.1), "stall", reach=0.1, height=0.035, tufts=26)
    return mesh


def _cafe_chair(mesh, place, slot, seed):
    """A bent-tube terrace chair standing at the origin, then put at `place`."""
    start = vert_count(mesh)
    rng = seeded(seed)
    seat = 0.45
    for x in (-0.19, 0.19):
        bent_tube(mesh, [(x * 1.12, -0.21, 0.0), (x, -0.18, seat), (x, -0.17, seat + 0.005)], 0.013, slot, 0.05, 8)
        bent_tube(mesh, [(x * 1.12, 0.25, 0.0), (x, 0.18, seat), (x * 0.97, 0.22, 0.7)], 0.013, slot, 0.12, 8)
    bent_tube(mesh, [(-0.184, 0.22, 0.7), (-0.16, 0.25, 0.86), (0.0, 0.265, 0.9), (0.16, 0.25, 0.86),
                     (0.184, 0.22, 0.7)], 0.013, slot, 0.12, 8)
    ring = [(math.cos(a) * 0.215, math.sin(a) * 0.205, seat) for a in (math.tau * i / 28 for i in range(28))]
    tube(mesh, ring, 0.014, slot, 8, closed=True)
    for n, x in enumerate((-0.14, -0.07, 0.0, 0.07, 0.14)):
        if rng.random() < 0.2:
            continue
        reach = math.sqrt(max(0.0, 0.21 ** 2 - x ** 2))
        tube(mesh, sagging((x, -reach, seat), (x, reach, seat), rng.uniform(0.0, 0.04), 6), 0.009, slot, 5)
    for x in (-0.07, 0.0, 0.07):
        rod(mesh, (x, 0.185, 0.47), (x * 1.1, 0.262, 0.89), 0.007, slot, 5)
    for x in (-0.2, 0.2):
        rod(mesh, (x, -0.195, 0.18), (x, 0.22, 0.18), 0.008, slot, 6)
    move_since(mesh, start, place)


def _cafe_table(mesh, place):
    start = vert_count(mesh)
    for turn in (0.0, 120.0, 240.0):
        leg = vert_count(mesh)
        bent_tube(mesh, [(0.3, 0.0, 0.0), (0.06, 0.0, 0.22), (0.035, 0.0, 0.55), (0.2, 0.0, 0.7)], 0.016,
                  IRON, 0.14, 8)
        move_since(mesh, leg, at(rz=turn))
    for radius, z in ((0.34, 0.72), (0.2, 0.7), (0.06, 0.3)):
        ring = [(math.cos(a) * radius, math.sin(a) * radius, z) for a in (math.tau * i / 40 for i in range(40))]
        tube(mesh, ring, 0.014, IRON, 8, closed=True)
    for turn in range(0, 180, 45):
        a = math.radians(turn)
        rod(mesh, (-math.cos(a) * 0.34, -math.sin(a) * 0.34, 0.72), (math.cos(a) * 0.34, math.sin(a) * 0.34, 0.72),
            0.008, IRON, 6)
    move_since(mesh, start, place)


def terrace_chairs_rusted():
    mesh = new_mesh()
    _cafe_table(mesh, at(0.05, 0.18, 0.3, rz=20.0) @ at(rx=68.0) @ Matrix.Translation((0.0, 0.0, -0.45)))
    _cafe_chair(mesh, at(-0.68, -0.05, 0.0, rz=55.0), "RustedPaintGreen", "chair a")
    _cafe_chair(mesh, at(0.62, -0.28, 0.23, rz=-25.0) @ at(ry=92.0) @ Matrix.Translation((0.0, 0.0, -0.45)),
                "RustedPaint", "chair b")
    _cafe_chair(mesh, at(-0.12, -0.5, 0.25, rz=160.0) @ at(rx=-112.0) @ Matrix.Translation((0.0, 0.0, -0.45)),
                IRON, "chair c")
    foot_bank(mesh, (1.5, 0.9), "terrace", reach=0.1, height=0.04, centre=(0.0, -0.1), tufts=20)
    return mesh
