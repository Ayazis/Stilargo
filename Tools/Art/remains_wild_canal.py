"""What the canal left: a sunken rowing boat, a bare bow, the stumps of a pier, mooring iron, a buoy and an
outfall pipe."""
import math
import random

import bmesh
import numpy as np
from mathutils import Matrix, Vector

import canal_kit
from kit import stone_ruin
from kit.aged_scan import ON_BACK, RUSTED_METAL, Pose, cracks, moss_on_top
from kit.foot_bank import foot_bank
from kit.props import at, lathe, new_mesh, paint_face, plank, rod, tube
from kit.scan_props import loose_parts
from remains_loot_painted import slot_for
from remains_rooms_recipes import brick_paint
from remains_rooms_sheets import blend, levelled, save_sheet, texture, tiling_noise
from remains_wild_plants import moss_on_faces
from remains_wild_scans import dead_wood, decimated, merge, scan_mesh

METAL, MUD = "RustedMetal", "GardenSoil"


def _rowing_boat():
    """build_rowing_boat's hull functions; importing it would otherwise build and export the boat."""
    run, canal_kit.run = canal_kit.run, lambda *args, **kwargs: None
    try:
        import build_rowing_boat
    finally:
        canal_kit.run = run
    return build_rowing_boat


BOAT = _rowing_boat()
SODDEN = "BoatBoards"
WOOD = f"Scan{SODDEN}"
WET_WOOD = WOOD
slot_for(SODDEN)
PLANK = 0.024
CLINKER = 0.012


def _paint_sodden_boards():
    """Boards that have lain in water: dark, blotched with algae, a little shine where they stay wet."""
    boards = levelled(texture("grey_boards"), 0.22, 0.4)
    damp = tiling_noise(5, 3)
    boards *= (0.7 + 0.6 * damp)[..., None]
    algae = np.clip((tiling_noise(9, 7) + 0.35 * tiling_noise(40, 9) - 0.68) * 6.0, 0.0, 1.0)
    boards = blend(boards, algae * 0.75, (0.16, 0.19, 0.08))
    save_sheet(WOOD, boards, 0.12 + 0.25 * np.clip(0.55 - damp, 0.0, 1.0), normal_from="grey_boards")


def _hull_point(x, t, side, inset=0.0):
    """A point `inset` metres inside the boat's hull (negative stands proud of it)."""
    point = BOAT.section_point(x, t, side)
    step = 0.02
    along = BOAT.section_point(x + step, t, side) - BOAT.section_point(x - step, t, side)
    up = BOAT.section_point(x, min(t + step, 1.0), side) - BOAT.section_point(x, max(t - step, 0.0), side)
    normal = along.cross(up)
    if normal.length < 1e-7:
        return point - Vector((0.0, side * inset, 0.0))
    normal.normalize()
    if normal.y * side - normal.z < 0.0:
        normal.negate()
    return point - normal * inset


def _strake(mesh, side, band, span, rng, matrix):
    """One plank of the clinker hull from span[0] to span[1], its broken ends slanting and splintered."""
    t0, t1 = band / BOAT.STRAKES, (band + 1) / BOAT.STRAKES - 0.012
    proud = CLINKER * band * 0.5
    start, end = span
    limit = BOAT.LENGTH / 2 - 0.01
    jag = lambda x: x if abs(x) >= limit else x + rng.uniform(-0.13, 0.13)
    starts, ends = (jag(start), jag(start)), (jag(end), jag(end))
    steps = max(2, int((end - start) / 0.14))
    rings = []
    for k in range(steps + 1):
        share = k / steps
        xs = [s + (e - s) * share for s, e in zip(starts, ends)]
        corners = [_hull_point(xs[0], t0, side, -proud - 0.006), _hull_point(xs[1], t1, side, -proud),
                   _hull_point(xs[1], t1, side, PLANK - proud), _hull_point(xs[0], t0, side, PLANK - proud - 0.006)]
        rings.append(([mesh.bm.verts.new(matrix @ c) for c in corners], xs[0]))
    slot = WET_WOOD if band < 2 else WOOD
    widths = (0.0, 0.16, 0.19, 0.35, 0.38)
    offset = rng.uniform(0.0, 3.0)
    for (low, xa), (high, xb) in zip(rings, rings[1:]):
        for k in range(4):
            n = (k + 1) % 4
            v0, v1 = widths[k] + offset, widths[k + 1] + offset
            paint_face(mesh, (low[k], low[n], high[n], high[k]), slot,
                       ((xa, v0), (xa, v1), (xb, v1), (xb, v0)))
    for ring in (rings[0][0][::-1], rings[-1][0]):
        paint_face(mesh, ring, WET_WOOD, [(v.co.y, v.co.z) for v in ring])


def _timber(mesh, points, radius, matrix, slot=WOOD):
    tube(mesh, [matrix @ p for p in points], radius, slot, sides=4)


def _rib(mesh, x, side, reach, matrix):
    points = [_hull_point(x, reach * k / 8, side, PLANK + 0.02) for k in range(9)]
    _timber(mesh, points, lambda share: 0.033 - 0.012 * share, matrix, WET_WOOD)


def _edge_timber(mesh, side, t, span, inset, matrix, radius=0.03):
    steps = max(2, int((span[1] - span[0]) / 0.18))
    xs = [span[0] + (span[1] - span[0]) * k / steps for k in range(steps + 1)]
    _timber(mesh, [_hull_point(x, t, side, inset) for x in xs], radius, matrix)


def _silt(mesh, span, level, matrix, rng):
    """Mud settled inside a swamped hull: level across, ending where the planks are."""
    steps = max(2, int((span[1] - span[0]) / 0.16))
    rows = []
    for k in range(steps + 1):
        x = span[0] + (span[1] - span[0]) * k / steps
        ends = []
        for side in (-1, 1):
            inner = [matrix @ _hull_point(x, t / 24, side, PLANK * 0.5) for t in range(25)]
            below = [p for p in inner if p.z <= level]
            ends.append(below[-1] if below else inner[0])
        row = [ends[0].lerp(ends[1], j / 6) for j in range(7)]
        for j, point in enumerate(row):
            point.z = level + (rng.uniform(-0.025, 0.035) if 0 < j < 6 else -0.01)
        rows.append([mesh.bm.verts.new(p) for p in row])
    for near, far in zip(rows, rows[1:]):
        for j in range(6):
            corners = (near[j], far[j], far[j + 1], near[j + 1])
            if len({tuple(round(c, 4) for c in v.co) for v in corners}) == 4:
                face = paint_face(mesh, corners, MUD, [(v.co.x, v.co.y) for v in corners])
                face.normal_update()
                if face.normal.z < 0.0:
                    face.normal_flip()


def _board(mesh, size, matrix, rng, splinter=0.05):
    plank(mesh, size, WOOD, matrix, rng, warp=0.012, splinter=splinter)


def boat_sunken():
    """Heeled over in the mud, its back broken: the stern half has swung and settled on its own."""
    rng = random.Random("boat sunken")
    _paint_sodden_boards()
    mesh = new_mesh()
    half = BOAT.LENGTH / 2
    split = -0.35
    fore = at(z=0.04) @ at(rx=11.0)
    pivot = Matrix.Translation((split, 0.0, -BOAT.DRAUGHT))
    aft = at(x=-0.14, y=0.05, z=-0.02) @ pivot @ at(rz=8.0) @ at(rx=-7.0, ry=-4.0) @ pivot.inverted() @ fore
    for side in (-1, 1):
        for band in range(BOAT.STRAKES):
            _strake(mesh, side, band, (-half, split - 0.04 * band * (side < 0)), rng, aft)
            spans = [(split + 0.05, half)]
            if side < 0 and band == 4:
                spans = [(split + 0.05, 0.05), (1.15, half)]
            if side < 0 and band == 5:
                spans = [(0.9, half)]
            for span in spans:
                _strake(mesh, side, band, span, rng, fore)
    for matrix, span, ribs in ((aft, (-half, split - 0.15), (-1.55, -1.05, -0.6)),
                               (fore, (split + 0.15, half), (0.1, 0.55, 1.0, 1.45))):
        for x in ribs:
            for side in (-1, 1):
                _rib(mesh, x, side, rng.uniform(0.92, 1.08) if x > -1.5 else 1.0, matrix)
        _timber(mesh, [_hull_point(span[0] + (span[1] - span[0]) * k / 12, 0.0, 1, -0.02) for k in range(13)],
                0.042, matrix, WET_WOOD)
        _edge_timber(mesh, 1, 1.0, span, 0.0, matrix)
        _silt(mesh, (span[0] + 0.15, span[1] - 0.15), 0.1, matrix, rng)
    _edge_timber(mesh, -1, 1.0, (-half, -0.6), 0.0, aft)
    _edge_timber(mesh, -1, 1.0, (0.95, half), 0.0, fore)
    for matrix, end in ((aft, -half), (fore, half)):
        sign = math.copysign(1.0, end)
        keel, top = BOAT.section_point(end, 0, 1), BOAT.section_point(end, 1, 1)
        _timber(mesh, [keel - Vector((sign * 0.04, 0, 0)), keel.lerp(top, 0.5) + Vector((sign * 0.035, 0, 0)),
                       top + Vector((sign * 0.03, 0, 0.09))], 0.045, matrix)
    _boat_fittings(mesh, fore, aft, rng)
    foot_bank(mesh, (3.5, 0.95), "boat sunken", reach=0.18, height=0.09, tufts=60)
    moss_on_faces(mesh, 120, 51)
    return mesh


def _boat_fittings(mesh, fore, aft, rng):
    seat = BOAT.section_point(0.85, 0.72, 1)
    _board(mesh, (0.22, seat.y * 2 - 0.04, 0.035), fore @ at(0.85, 0.0, seat.z), rng, splinter=0.0)
    _board(mesh, (0.95, 0.2, 0.033), at(0.15, -0.12, 0.17, ry=6.0, rz=58.0), rng)
    stern = BOAT.section_point(-1.15, 0.72, 1)
    _board(mesh, (0.22, stern.y * 2 - 0.06, 0.035), aft @ at(-1.15, 0.0, stern.z), rng, splinter=0.0)
    _board(mesh, (1.25, 0.16, 0.025), at(0.6, -0.92, 0.07, rx=5.0, ry=3.0, rz=-17.0), rng)
    for matrix, x in ((fore, 0.45), (aft, -0.7)):
        for side in (-1, 1):
            lock = matrix @ BOAT.section_point(x, 1, side)
            rod(mesh, lock, lock + Vector((0, 0, 0.09)), 0.014, METAL, sides=6)


def boat_bow_ribs():
    """Only the bow is left, nosing up out of the mud: stem, keel, bare ribs and the lowest planks."""
    rng = random.Random("boat bow")
    _paint_sodden_boards()
    mesh = new_mesh()
    half = BOAT.LENGTH / 2
    lean = at(x=-1.15, z=0.1) @ at(rx=13.0) @ at(ry=-11.0)
    for side in (-1, 1):
        for band, start in enumerate((0.75, 1.05)):
            _strake(mesh, side, band, (start + 0.15 * (side > 0), half), rng, lean)
    _strake(mesh, 1, 2, (1.3, half), rng, lean)
    _strake(mesh, 1, 5, (1.55, half), rng, lean)
    for x, reaches in ((0.25, (0.55, 0.85)), (0.62, (0.95, 0.7)), (0.98, (0.75, 1.1)), (1.35, (1.12, 0.9)),
                       (1.72, (0.9, 1.1))):
        for side, reach in zip((-1, 1), reaches):
            _rib(mesh, x, side, reach, lean)
    _timber(mesh, [_hull_point(x, 0.0, 1, -0.02) for x in (0.0, 0.5, 1.0, 1.4, 1.8, half)], 0.048, lean, WET_WOOD)
    _edge_timber(mesh, 1, 1.0, (1.05, half), 0.0, lean)
    keel, top = BOAT.section_point(half, 0, 1), BOAT.section_point(half, 1, 1)
    _timber(mesh, [keel - Vector((0.05, 0, 0)), keel.lerp(top, 0.5) + Vector((0.04, 0, 0)),
                   top + Vector((0.05, 0, 0.16))], 0.052, lean)
    _board(mesh, (0.85, 0.17, 0.028), at(-0.45, -0.55, 0.05, ry=-4.0, rz=28.0), rng)
    _board(mesh, (0.6, 0.13, 0.025), at(-0.55, 0.45, 0.05, rx=8.0, rz=-40.0), rng)
    foot_bank(mesh, (1.7, 0.85), "boat bow", reach=0.28, height=0.14, centre=(0.1, 0.0), tufts=55)
    moss_on_faces(mesh, 75, 53)
    return mesh


# ---------------------------------------------------------------- the pier

PIER = "modular_wooden_pier"


def _islands(mesh):
    """The connected pieces of a mesh, each as a mesh of its own centred on its bounds."""
    for index, vert in enumerate(mesh.bm.verts):
        vert.index = index
    groups = [{v.index for v in group} for group in loose_parts(mesh.bm)]
    pieces = []
    for keep in groups:
        piece = new_mesh()
        merge(piece, mesh)
        bmesh.ops.delete(piece.bm, geom=[v for i, v in enumerate(piece.bm.verts) if i not in keep], context="VERTS")
        low, high = (Vector([pick(v.co[a] for v in piece.bm.verts) for a in range(3)]) for pick in (min, max))
        bmesh.ops.translate(piece.bm, vec=-(low + high) / 2, verts=list(piece.bm.verts))
        pieces.append((piece, high - low))
    return pieces


def _pier_pieces(name, part):
    return _islands(scan_mesh(name + part.title(), PIER, dead_wood, damage=0.6,
                              parts=[f"{PIER}_{part}"]))


def _snapped(piece, axis, keep, rng, jagged, hollow):
    """A copy of `piece` broken off at `keep` along `axis`, its end splintered and closed."""
    result = new_mesh()
    merge(result, piece)
    bm = result.bm
    normal = Vector((0, 0, 0))
    normal[axis] = 1.0
    geometry = list(bm.verts) + list(bm.edges) + list(bm.faces)
    cut = bmesh.ops.bisect_plane(bm, geom=geometry, plane_co=normal * keep, plane_no=normal, clear_outer=True)
    rim = [e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary]
    if not rim:
        return result
    uv = bm.loops.layers.uv.active
    for vert in {v for e in rim for v in e.verts}:
        vert.co[axis] += rng.uniform(-jagged, jagged)
    middle = sum((v.co for e in rim for v in e.verts), Vector()) / (2 * len(rim))
    middle[axis] -= hollow
    centre = bm.verts.new(middle)
    for edge in rim:
        loop = edge.link_loops[0]
        face = bm.faces.new((loop.link_loop_next.vert, loop.vert, centre))
        face.material_index = loop.face.material_index
        ends = (loop.link_loop_next[uv].uv.copy(), loop[uv].uv.copy())
        for corner, value in zip(face.loops, (*ends, (ends[0] + ends[1]) / 2 + Vector((0.03, 0.03)))):
            corner[uv].uv = value
    return result


def _post(mesh, posts, index, spot, height, rng, lean=(0.0, 0.0)):
    """A post standing `height` out of the ground, its top rotted away."""
    piece, size = posts[index % len(posts)]
    sunk = 0.12
    stump = _snapped(piece, 2, -size.z / 2 + height + sunk, rng, 0.07, 0.06)
    stand = at(spot[0], spot[1], -sunk) @ at(rx=lean[0], ry=lean[1], rz=rng.uniform(0, 360))
    merge(mesh, stump, stand @ at(z=size.z / 2))
    stump.bm.free()


def _pier_board(mesh, boards, index, matrix, rng, length=None):
    piece, size = boards[index % len(boards)]
    broken = piece if length is None else _snapped(piece, 0, -size.x / 2 + length, rng, 0.09, -0.03)
    merge(mesh, broken, matrix)


def pier_remains():
    rng = random.Random("pier remains")
    mesh = new_mesh()
    posts = _pier_pieces("PierRemains", "poles")
    boards = _pier_pieces("PierRemains", "planks")
    for index, (spot, height, lean) in enumerate((((-0.95, -1.25), 0.62, (0, 0)), ((0.95, -1.25), 0.62, (0, 2)),
                                                  ((-0.93, 0.05), 0.82, (-3, -2)), ((0.96, 0.1), 0.5, (6, 9)),
                                                  ((-0.9, 1.35), 0.34, (-12, 4)), ((0.92, 1.4), 1.05, (2, -4)))):
        _post(mesh, posts, index, spot, height, rng, lean)
    _pier_board(mesh, boards, 0, at(0.0, -1.25, 0.65, rz=1.5), rng)
    _pier_board(mesh, boards, 1, at(-0.12, -0.95, 0.62, rx=4.0, ry=2.0, rz=-5.0), rng, length=1.75)
    _pier_board(mesh, boards, 2, at(-0.05, 0.05, 0.43, ry=21.0, rz=4.0), rng, length=2.0)
    _pier_board(mesh, boards, 3, at(0.15, 0.8, 0.05, rx=3.0, rz=34.0), rng, length=1.6)
    _pier_board(mesh, boards, 4, at(-0.25, -0.35, 0.035, rz=-72.0), rng, length=1.2)
    foot_bank(mesh, (1.7, 2.5), "pier remains", reach=0.2, height=0.06, tufts=45)
    moss_on_faces(mesh, 55, 57)
    return mesh


def pier_posts():
    rng = random.Random("pier posts")
    mesh = new_mesh()
    posts = _pier_pieces("PierPosts", "poles")
    boards = _pier_pieces("PierPosts", "planks")
    for index, (spot, height, lean) in enumerate((((-1.35, 0.05), 0.95, (2, -3)), ((-0.55, -0.12), 0.55, (8, 6)),
                                                  ((0.2, 0.1), 1.25, (-2, 2)), ((0.95, -0.05), 0.28, (0, 14)),
                                                  ((1.45, 0.2), 0.72, (-5, -18)))):
        _post(mesh, posts, index + 1, spot, height, rng, lean)
    _pier_board(mesh, boards, 5, at(-0.62, -0.3, 0.4, rx=72.0, ry=-27.0, rz=-3.0), rng, length=1.5)
    _pier_board(mesh, boards, 6, at(0.55, -0.45, 0.04, rz=23.0), rng, length=1.1)
    for x, y in ((-1.35, 0.05), (0.2, 0.1), (1.0, 0.0)):
        foot_bank(mesh, (0.32, 0.32), f"post {x}", reach=0.13, height=0.05, centre=(x, y), tufts=7)
    moss_on_faces(mesh, 40, 59)
    return mesh


# ---------------------------------------------------------------- mooring iron, buoy and pipes

BOLLARD = [(0.0, 0.0), (0.2, 0.0), (0.2, 0.045), (0.14, 0.065), (0.115, 0.11), (0.095, 0.29), (0.1, 0.41),
           (0.135, 0.455), (0.19, 0.49), (0.19, 0.53), (0.15, 0.575), (0.07, 0.6), (0.0, 0.607)]


def mooring_bollard():
    mesh = new_mesh()
    stone_ruin.block(mesh, (0.5, 0.78, 0.24), (-0.22, 0.0, 0.07), turn=(1.5, -3.0, 2.0), slot=stone_ruin.STONE_DARK,
                     wear=stone_ruin.BATTERED)
    stone_ruin.block(mesh, (0.33, 0.74, 0.23), (0.23, 0.02, 0.05), turn=(-2.0, 7.0, -5.0), slot=stone_ruin.STONE_DARK,
                     wear=stone_ruin.BATTERED)
    stand = at(-0.1, 0.02, 0.185) @ at(rx=3.0, ry=-4.0)
    lathe(mesh, BOLLARD, METAL, stand, sides=28)
    for k in range(4):
        angle = math.tau * (k + 0.5) / 4
        bolt = stand @ at(math.cos(angle) * 0.163, math.sin(angle) * 0.163, 0.04)
        lathe(mesh, [(0.0, 0.0), (0.022, 0.0), (0.022, 0.022), (0.009, 0.026), (0.009, 0.04), (0.0, 0.04)],
              METAL, bolt, sides=6)
    foot_bank(mesh, (0.85, 0.7), "bollard", reach=0.1, height=0.06, centre=(-0.02, 0.0), tufts=22)
    moss_on_faces(mesh, 40, 61, below=0.3)
    return mesh


LINK_LENGTH, LINK_WIDTH, WIRE = 0.112, 0.074, 0.012
LINK_PITCH = LINK_LENGTH - 4 * WIRE + 0.004


def _link(mesh, matrix):
    straight = (LINK_LENGTH - LINK_WIDTH) / 2
    bend = LINK_WIDTH / 2 - WIRE
    points = []
    for end, start in ((1, -90), (-1, 90)):
        for k in range(4):
            angle = math.radians(start + 60 * k)
            points.append(matrix @ Vector((end * straight + bend * math.cos(angle), bend * math.sin(angle), 0.0)))
    tube(mesh, points, WIRE, METAL, sides=5, closed=True)


def _heap_path(rng):
    """Where the chain runs: out from the ring, then round and round into a pile."""
    points = [Vector((-0.75, -0.28, 0.0)), Vector((-0.55, -0.3, 0.0)), Vector((-0.34, -0.22, 0.0))]
    angle = math.radians(215)
    for k in range(70):
        radius = 0.27 - 0.17 * (k / 70) + 0.07 * math.sin(k * 0.55) + rng.uniform(-0.015, 0.015)
        centre = Vector((0.08 * math.sin(k * 0.11), 0.06 * math.cos(k * 0.17) - 0.05, 0.0))
        angle += 0.095 / max(radius, 0.08)
        lift = 0.14 * (k / 70) + 0.02 * math.sin(k * 0.9)
        points.append(centre + Vector((math.cos(angle) * radius, math.sin(angle) * radius, max(lift, 0.0))))
    points += [points[-1] + Vector((0.2, 0.14, -0.07)), points[-1] + Vector((0.42, 0.18, -0.16))]
    return points


def _along(points, step):
    """(point, direction) every `step` metres along a polyline."""
    carried = 0.0
    for start, end in zip(points, points[1:]):
        length = (end - start).length
        while carried < length:
            yield start.lerp(end, carried / length), (end - start).normalized()
            carried += step
        carried -= length


def mooring_chain():
    rng = random.Random("mooring chain")
    mesh = new_mesh()
    for k, (point, direction) in enumerate(_along(_heap_path(rng), LINK_PITCH)):
        roll = (12.0 if k % 2 else 78.0) + rng.uniform(-9, 9)
        rest = WIRE + (LINK_WIDTH / 2 - WIRE) * math.sin(math.radians(roll))
        aim = direction.to_track_quat("X", "Z").to_matrix().to_4x4()
        _link(mesh, Matrix.Translation(point + Vector((0, 0, rest - 0.006))) @ aim @ at(rx=roll))
    ring = [(-0.85 + 0.1 * math.cos(math.tau * k / 20), -0.28 + 0.1 * math.sin(math.tau * k / 20), 0.018)
            for k in range(20)]
    tube(mesh, ring, 0.02, METAL, sides=8, closed=True)
    foot_bank(mesh, (0.5, 0.45), "chain", reach=0.08, height=0.02, centre=(0.02, -0.04), tufts=16)
    return mesh


def _buoy_recipe(sheet, damage):
    brick_paint(sheet, damage * 0.6)
    cracks(sheet, 0.9, 0.05, sheet.seed)
    cracks(sheet, 0.7, 0.13, sheet.seed + 5)
    moss_on_top(sheet, 0.25 * damage, sheet.seed + 31)


def lifebuoy_old():
    flat = Pose(tip=ON_BACK.tip + 4.0, roll=3.0, sunk=0.14)
    mesh = decimated(scan_mesh("LifebuoyOld", "lifebuoy", _buoy_recipe, damage=0.7, pose=flat), 5000)
    foot_bank(mesh, (0.7, 0.7), "buoy", reach=0.07, height=0.03, tufts=20)
    moss_on_faces(mesh, 7, 63)
    return mesh


PIPES = "modular_industrial_pipes_01"
BORE = 0.145  # the outfall pipe's outer radius


def _broken_pipe(mesh, length, matrix, rng, sides=28):
    """A thick-walled rusted pipe along -Y from the matrix's origin, its far end broken off ragged."""
    wall = 0.018
    reach = [length - 0.14 * rng.random() - (0.1 if sides // 3 < k < sides // 2 else 0.0) for k in range(sides)]
    rings = []
    for radius, far in ((BORE, False), (BORE, True), (BORE - wall, True), (BORE - wall, False)):
        ring = []
        for k in range(sides):
            angle = math.tau * k / sides
            y = -reach[k] if far else 0.0
            ring.append(mesh.bm.verts.new(matrix @ Vector((radius * math.cos(angle), y, radius * math.sin(angle)))))
        rings.append(ring)
    for r, (near, far) in enumerate(zip(rings, rings[1:] + rings[:1])):
        for k in range(sides):
            n = (k + 1) % sides
            u0, u1 = math.tau * BORE * k / sides, math.tau * BORE * (k + 1) / sides
            v0, v1 = r * 0.4, r * 0.4 + (length if r % 2 == 0 else wall)
            paint_face(mesh, (near[k], near[n], far[n], far[k]), METAL,
                       ((u0, v0), (u1, v0), (u1, v1), (u0, v1)))


def _collar(mesh, matrix):
    lathe(mesh, [(BORE, 0.0), (BORE + 0.045, 0.0), (BORE + 0.045, 0.07), (BORE, 0.07)], METAL,
          matrix @ at(rx=90.0), sides=28)


def pipes_broken():
    """An outfall through what is left of its stone headwall, one length broken off and fallen."""
    rng = random.Random("pipes broken")
    mesh = new_mesh()
    seats = (((0.52, 0.34, 0.26), (-0.43, 0.62, 0.11), 3), ((0.5, 0.36, 0.25), (0.45, 0.63, 0.1), -4),
             ((0.46, 0.33, 0.24), (-0.4, 0.64, 0.35), -2), ((0.4, 0.31, 0.22), (0.44, 0.66, 0.33), 5),
             ((0.42, 0.34, 0.2), (0.02, 0.65, 0.04), 1), ((0.55, 0.32, 0.22), (-0.14, 0.66, 0.57), -5))
    for size, centre, turn in seats:
        stone_ruin.block(mesh, size, centre, turn=(rng.uniform(-3, 3), turn, rng.uniform(-4, 4)),
                         slot=stone_ruin.STONE_DARK, wear=stone_ruin.BATTERED)
    mouth = at(0.02, 0.86, 0.31) @ at(rx=4.0)
    _broken_pipe(mesh, 1.3, mouth, rng)
    _collar(mesh, mouth @ at(y=-0.42))
    _collar(mesh, mouth @ at(y=-0.02))
    _broken_pipe(mesh, 0.72, at(0.55, -0.32, 0.11) @ at(rz=62.0, ry=18.0), rng)
    elbow = scan_mesh("PipesBroken", PIPES, RUSTED_METAL, damage=0.8, height=0.6,
                      parts=[f"{PIPES}_pipe04"])
    merge(mesh, elbow, at(-0.72, -0.22, 0.1) @ at(rz=35.0) @ at(rx=90.0) @ at(z=-0.3))
    for spot, turn in (((-0.45, -0.55, 0.05), 25), ((0.2, -0.75, 0.03), 70), ((0.75, 0.25, 0.06), 140),
                       ((-0.3, 0.3, 0.05), 200)):
        stone_ruin.block(mesh, (0.22, 0.16, 0.12), spot, turn=(rng.uniform(-12, 12), rng.uniform(-12, 12), turn),
                         slot=stone_ruin.STONE_DARK)
    foot_bank(mesh, (1.3, 1.4), "pipes", reach=0.2, height=0.09, centre=(0.02, 0.05), tufts=45)
    moss_on_faces(mesh, 40, 67)
    return mesh


MODELS = {
    "BoatSunken": boat_sunken,
    "BoatBowRibs": boat_bow_ribs,
    "PierRemains": pier_remains,
    "PierPosts": pier_posts,
    "MooringBollard": mooring_bollard,
    "MooringChain": mooring_chain,
    "LifebuoyOld": lifebuoy_old,
    "PipesBroken": pipes_broken,
}
