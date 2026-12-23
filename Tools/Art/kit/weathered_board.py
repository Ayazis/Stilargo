"""Boards that have stood a hundred years in the damp, as real geometry: bowed, twisted and cupped, with raised grain,
wandering and chipped edges, ragged ends and splits running in from an end. Every face carries UVs in metres (U across
the grain, V along it) with its own offset, for scans mapped through the mesh's UVs (Blender space, Z up)."""
import math
from dataclasses import dataclass, replace

import bmesh
from mathutils import Vector

from canal_kit import MATERIAL_INDEX, UV_LAYER

STATION_SPACING = 0.065  # along the grain: fine enough for a bow and a chip to read
COLUMN_SPACING = 0.022  # across the face: one raised grain ridge each
EDGE_CHAMFER = 0.0045
SPLIT_DEPTH_SHARE = 0.75  # of the board's thickness
SPLIT_OPENING = 0.0055  # half the width of a split at the board's end
SPLIT_CLOSED = 0.0004  # keeps the closed tip of a split from collapsing into faces of no area
EDGE_WANDER = 0.0028
CHIP_DEPTH = (0.006, 0.013)
END_RAGGED = 0.007
# The grey board scan is five planks of this width with a row of nails; a board's UVs stay clear of both.
SCAN_PLANK = 0.3
SCAN_PLANKS = 5
SCAN_PLANK_MARGIN = 0.012
SCAN_TILE = 1.5
SCAN_NAIL_HEIGHT = 1.27


@dataclass(frozen=True)
class Wear:
    """How far one board has gone, in metres."""

    bow: float = 0.0
    twist: float = 0.0
    cup: float = 0.0
    grain: float = 0.0013
    chips: int = 1
    split: float = 0.0  # length of the split from one end; none at 0
    split_material: str = "GreyWoodDark"


def aged(rng, strength=1.0, split_chance=0.18, length=0.5):
    """A random Wear; `strength` scales the warping, `length` bounds a split."""
    split = rng.uniform(0.25, 0.55) * length if rng.random() < split_chance else 0.0
    return Wear(bow=rng.uniform(-0.0032, 0.0032) * strength, twist=rng.uniform(-0.003, 0.003) * strength,
                cup=rng.uniform(-0.0022, 0.0022) * strength, chips=rng.randint(0, 2), split=split)


def split_board(wear, length):
    return replace(wear, split=length)


@dataclass(frozen=True)
class _Point:
    """One corner of the cross-section: across (w), through the thickness (t), its U and which surface it is on."""

    w: float
    t: float
    u: float
    part: str = "face"


def board(mesh, centre, size, grain, face, material, rng, wear=Wear(), turn=None):
    """A board filling `size` around `centre`; `grain` is the axis it runs along (0, 1 or 2), `face` = (axis, sign) its
    seen side, and `turn` an optional rotation about the centre for a board that has worked loose."""
    normal_axis, normal_sign = face
    width_axis = 3 - grain - normal_axis
    frame = [Vector(), Vector(), Vector()]
    frame[0][width_axis], frame[1][grain], frame[2][normal_axis] = 1.0, 1.0, float(normal_sign)
    length, width, thickness = size[grain], size[width_axis], size[normal_axis]

    def place(w, s, t):
        offset = frame[0] * w + frame[1] * (s - length / 2) + frame[2] * t
        return Vector(centre) + (turn @ offset if turn is not None else offset)

    u0, v0 = _scan_offset(rng, width, length)
    profile, split_at = _profile(width, thickness, u0, wear)
    rings = _rings(profile, split_at, length, width, thickness, wear, rng)
    _stitch(mesh, rings, profile, split_at, place, (u0, v0, width), material, wear.split_material)


def _scan_offset(rng, width, length):
    """A UV origin inside one plank of the scan and clear of its nail row."""
    room = SCAN_PLANK - SCAN_PLANK_MARGIN * 2 - width
    inset = SCAN_PLANK_MARGIN + rng.uniform(0.0, room) if room > 0 else (SCAN_PLANK - width) / 2
    u0 = rng.randrange(SCAN_PLANKS) * SCAN_PLANK + inset
    free = SCAN_TILE - 0.06 - length
    v0 = SCAN_NAIL_HEIGHT + 0.03 - SCAN_TILE + rng.uniform(0.0, max(free, 0.0))
    return u0, v0


def _profile(width, thickness, u0, wear):
    """The cross-section counter-clockwise, front face first; returns it with the index of the split's middle."""
    half_w, half_t = width / 2, thickness / 2
    cut = min(EDGE_CHAMFER, thickness * 0.28, width * 0.2)
    columns = max(2, round((width - cut * 2) / COLUMN_SPACING))
    across = [-half_w + cut + (width - cut * 2) * i / columns for i in range(columns + 1)]
    split_at = None
    if wear.split > 0.0 and columns >= 3:
        split_at = columns // 2
        middle = across[split_at]
        across[split_at:split_at + 1] = [middle - SPLIT_CLOSED, middle, middle + SPLIT_CLOSED]
        split_at += 1
    points = [_Point(w, half_t, u0 + w + half_w) for w in across]
    right, left = u0 + width, u0
    points += [_Point(half_w, half_t - cut, right + cut, "right"),
               _Point(half_w, -half_t + cut, right + thickness - cut, "right"),
               _Point(half_w - cut, -half_t, right - cut, "back"),
               _Point(-half_w + cut, -half_t, left + cut, "back"),
               _Point(-half_w, -half_t + cut, left - thickness + cut, "left"),
               _Point(-half_w, half_t - cut, left - cut, "left")]
    return points, split_at


def _stations(length):
    cut = min(EDGE_CHAMFER, length * 0.1)
    count = max(3, math.ceil(length / STATION_SPACING))
    inner = [cut + (length - cut * 2) * i / count for i in range(count + 1)]
    return [0.0, *inner, length], cut


def _rings(profile, split_at, length, width, thickness, wear, rng):
    """(w, s, t) of every profile point at every station."""
    stations, cut = _stations(length)
    count = len(stations)
    grain = [rng.uniform(0.0, wear.grain) for _ in profile]
    spacing = (width - EDGE_CHAMFER * 2) / max(2, round(width / COLUMN_SPACING))
    wear_back = min(EDGE_WANDER, max(0.0, spacing) * 0.4)
    edges = {"left": _wander(rng, count, wear_back), "right": _wander(rng, count, wear_back)}
    ragged = [(rng.uniform(0.0, END_RAGGED), rng.uniform(0.0, END_RAGGED)) for _ in profile]
    if split_at is not None:
        # The split's three columns lie less than a millimetre apart where it closes: they must wear alike.
        for column in (split_at - 1, split_at + 1):
            grain[column], ragged[column] = grain[split_at], ragged[split_at]
    rings = []
    for index, s in enumerate(stations):
        ring = []
        for i, point in enumerate(profile):
            w, t = point.w, point.t
            if w < 0 and abs(w) >= width / 2 - EDGE_CHAMFER - 1e-6:
                w += edges["left"][index]
            elif w > 0 and w >= width / 2 - EDGE_CHAMFER - 1e-6:
                w -= edges["right"][index]
            if point.t > 0:
                t -= grain[i] * (1.0 if index % 2 else 0.7)
            end_s = s
            if index < 2:
                end_s += ragged[i][0]
            elif index >= count - 2:
                end_s -= ragged[i][1]
            if index in (0, count - 1):
                w, t = w * max(0.0, 1 - cut * 2 / width), t * max(0.0, 1 - cut * 2 / thickness)
            ring.append([w, end_s, t])
        if split_at is not None:
            _open_split(ring, split_at, s, wear.split, thickness)
        rings.append(ring)
    # A bite must not reach past the next grain column or through the board.
    bite = max(0.0, min(spacing * 0.7, thickness * 0.45))
    _chip(rings, profile, (wear.chips, bite), rng)
    for ring in rings:
        for corner in ring:
            w, s, t = corner
            share = w / (width / 2)
            corner[2] = (t + wear.bow * math.sin(math.pi * s / length) + wear.twist * (s / length - 0.5) * share
                         + wear.cup * (share * share - 0.5))
    return rings


def _wander(rng, count, deepest):
    """How far an edge has worn back at each station: a slow random walk."""
    value, result = rng.uniform(0.0, deepest), []
    for _ in range(count):
        value = min(deepest, max(0.0, value + rng.uniform(-deepest, deepest) * 0.6))
        result.append(value)
    return result


def _open_split(ring, split_at, s, split_length, thickness):
    share = max(0.0, 1.0 - s / split_length)
    opening = max(SPLIT_CLOSED, SPLIT_OPENING * share)
    middle = ring[split_at][0]
    ring[split_at - 1][0] = middle - opening
    ring[split_at + 1][0] = middle + opening
    ring[split_at][2] -= max(0.0002, thickness * SPLIT_DEPTH_SHARE * share)


def _chip(rings, profile, damage, rng):
    """Bites out of the front edges: the corner pulls in at one station and half as far at its neighbours;
    damage = (how many, deepest)."""
    chips, deepest = damage
    for _ in range(chips):
        if len(rings) < 7:
            return
        station = rng.randrange(2, len(rings) - 2)
        side = rng.choice(("left", "right"))
        edge = [i for i, point in enumerate(profile) if point.part == side and point.t > 0]
        neighbour = 0 if side == "left" else edge[0] - 1
        depth = min(rng.uniform(*CHIP_DEPTH), deepest)
        inward = 1.0 if side == "left" else -1.0
        for offset, share in ((-1, 0.45), (0, 1.0), (1, 0.3)):
            ring = rings[station + offset]
            for i in (*edge, neighbour):
                ring[i][0] += inward * depth * share * 0.8
                ring[i][2] -= depth * share * 0.6 if profile[i].t > 0 else 0.0


def _stitch(mesh, rings, profile, split_at, place, scan, material, split_material):
    layer = mesh.bm.loops.layers.uv.get(UV_LAYER) or mesh.bm.loops.layers.uv.new(UV_LAYER)
    u0, v0, width = scan
    verts = [[mesh.bm.verts.new(place(*corner)) for corner in ring] for ring in rings]
    faces = []
    count = len(profile)
    for r in range(len(rings) - 1):
        for i in range(count):
            j = (i + 1) % count
            quad = ((r, i), (r, j), (r + 1, j), (r + 1, i))
            face = mesh.bm.faces.new([verts[a][b] for a, b in quad])
            in_split = split_at is not None and i in (split_at - 1, split_at)
            face.material_index = MATERIAL_INDEX[split_material if in_split else material]
            for loop, (a, b) in zip(face.loops, quad):
                loop[layer].uv = (profile[b].u, v0 + rings[a][b][1])
            faces.append(face)
    for ring_verts, ring in ((verts[0], rings[0]), (verts[-1], rings[-1])):
        faces += _cap(mesh, layer, ring_verts, ring, (u0 + width / 2, v0), material)
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)


def _cap(mesh, layer, ring_verts, ring, uv_origin, material):
    """A fan over one sawn end."""
    middle = [sum(corner[a] for corner in ring) / len(ring) for a in range(3)]
    centre = mesh.bm.verts.new(sum((v.co for v in ring_verts), Vector()) / len(ring_verts))
    faces = []
    for i in range(len(ring_verts)):
        j = (i + 1) % len(ring_verts)
        face = mesh.bm.faces.new((ring_verts[i], ring_verts[j], centre))
        face.material_index = MATERIAL_INDEX[material]
        for loop, corner in zip(face.loops, (ring[i], ring[j], middle)):
            loop[layer].uv = (uv_origin[0] + corner[0], uv_origin[1] + corner[2])
        faces.append(face)
    return faces


def project_missing_uvs(mesh, rng):
    """Box-projects, in metres, every face no board gave UVs: hardware and turned parts."""
    layer = mesh.bm.loops.layers.uv.get(UV_LAYER) or mesh.bm.loops.layers.uv.new(UV_LAYER)
    shift = Vector((rng.uniform(0.0, SCAN_TILE), rng.uniform(0.0, SCAN_TILE)))
    mesh.bm.normal_update()
    for face in mesh.bm.faces:
        if any(loop[layer].uv.length_squared > 0.0 for loop in face.loops):
            continue
        dominant = max(range(3), key=lambda a: abs(face.normal[a]))
        u_axis, v_axis = [a for a in range(3) if a != dominant]
        for loop in face.loops:
            loop[layer].uv = Vector((loop.vert.co[u_axis], loop.vert.co[v_axis])) + shift
