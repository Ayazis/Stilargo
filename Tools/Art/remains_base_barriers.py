"""Barricades, window plates and the obstacles round a camp: scavenged sheet, old boards, welded beams and wire."""
import math

from mathutils import Matrix, Vector

from kit.aged_scan import RUSTED_METAL
from kit.bent_sheet import Damage, bent_sheet
from kit.foot_bank import foot_bank
from kit.props import at, move_since, new_mesh, paint_face, rod
from kit.swept_tube import barbed_wire, sagging
from remains_base_parts import (bolt, lashing, noisy_log, old_board, scan_at, seeded, standing_sheet,
                                vert_count)

PATCHED = Damage(dents=5, dent_depth=0.03, bend=6.0, curl=0.04, ragged=0.05, holes=0.25)
PLATE = Damage(dents=3, dent_depth=0.012, bend=0.0, curl=0.012, ragged=0.018, holes=0.0)


def _post(mesh, foot, top, seed):
    noisy_log(mesh, foot, top, 0.045, "GreyWoodDark", seed)


def _stray_wire(mesh, start, end, seed, sag=0.08):
    barbed_wire(mesh, sagging(start, end, sag, 24), seed, radius=0.004)


def barricade_scrap():
    mesh = new_mesh()
    for n, (x, tall) in enumerate(((-1.12, 1.3), (-0.2, 1.42), (0.62, 1.2), (1.14, 1.34))):
        _post(mesh, (x, 0.09, 0.0), (x + 0.03, 0.08, tall), f"scrap post {n}")
    standing_sheet(mesh, (0.82, 1.32), (-0.78, -0.02, 0.02, 3.0, 2.0), "CorrugatedIron", "bs a", PATCHED)
    standing_sheet(mesh, (0.7, 1.12), (-0.14, -0.075, 0.0, -4.0, -1.5), "CorrugatedIron", "bs b", PATCHED, None)
    standing_sheet(mesh, (0.85, 1.24), (0.42, -0.025, 0.03, 2.0, 3.0), "RustedMetal", "bs c", PATCHED)
    bent_sheet(mesh, (0.66, 1.05), "CorrugatedIron", "bs flat", damage=PATCHED,
               matrix=at(-0.55, -0.1, 0.55, ry=93.0) @ at(rx=90.0))
    rng = seeded("scrap boards")
    old_board(mesh, (-1.18, -0.12, 0.98), (0.55, -0.12, 1.1), 0.14, 0.03, rng)
    old_board(mesh, (-0.45, -0.13, 0.28), (0.85, -0.11, 0.72), 0.12, 0.028, rng)
    for x, z in ((-1.1, 0.99), (-0.25, 1.05), (0.47, 1.09), (-0.33, 0.32), (0.66, 0.66)):
        bolt(mesh, (x, -0.14, z), (0.0, -1.0, 0.0), 0.012)
    scan_at(mesh, "BarricadeScrapDrum", ("barrel_03", RUSTED_METAL, None, None, 0.7),
            at(0.9, -0.01, 0.0, rz=25.0) @ Matrix.Scale(0.8, 4))
    _stray_wire(mesh, (-1.18, 0.05, 1.34), (-0.2, 0.05, 1.42), "bs wire a")
    _stray_wire(mesh, (-0.2, 0.05, 1.42), (1.14, 0.05, 1.33), "bs wire b", 0.16)
    return mesh


def barricade_boards():
    mesh = new_mesh()
    rng = seeded("board barricade")
    for n, x in enumerate((-1.08, -0.05, 1.08)):
        _post(mesh, (x, 0.08, 0.0), (x - 0.02, 0.09, 1.36), f"boards post {n}")
    height = 0.04
    for row in range(7):
        width = rng.uniform(0.13, 0.19)
        left, right = -1.2 + rng.uniform(0.0, 0.12), 1.2 - rng.uniform(0.0, 0.14)
        if row == 4:
            right = 0.25
        tilt = rng.uniform(-0.04, 0.04)
        z = height + width / 2
        old_board(mesh, (left, 0.015, z - tilt), (right, 0.015, z + tilt), width, 0.03, rng,
                  rng.choice(("GreyWood", "GreyWoodDark")))
        for x in (-1.08, -0.05, 1.08):
            if left < x < right:
                bolt(mesh, (x, -0.005, z + tilt * x), (0.0, -1.0, 0.0), 0.008)
        height += width + rng.uniform(0.005, 0.035)
    old_board(mesh, (-1.15, -0.04, 0.2), (0.3, -0.04, 1.3), 0.15, 0.03, rng)
    old_board(mesh, (0.15, -0.045, 1.22), (1.17, -0.04, 0.35), 0.13, 0.03, rng)
    standing_sheet(mesh, (0.62, 0.8), (0.68, -0.075, 0.02, -3.0, 4.0), "CorrugatedIron", "bb patch", PATCHED)
    scan_at(mesh, "BarricadeBoardsDrum", ("barrel_03", RUSTED_METAL, None, None, 0.75),
            at(-0.82, -0.02, 0.0, rz=-40.0) @ Matrix.Scale(0.72, 4))
    _stray_wire(mesh, (-1.1, 0.07, 1.34), (-0.06, 0.07, 1.34), "bb wire a", 0.07)
    _stray_wire(mesh, (-0.06, 0.07, 1.34), (1.06, 0.07, 1.34), "bb wire b", 0.12)
    old_board(mesh, (0.25, -0.2, 0.02), (1.1, -0.17, 0.05), 0.12, 0.03, rng, front=(0.0, 0.0, 1.0))
    return mesh


def _plate_panel(mesh, centre, size, slot, seed, tilt=0.0):
    """A thick flat plate facing -Y."""
    x, y, z = centre
    bent_sheet(mesh, size, slot, seed, None, PLATE, 0.012, at(x, y, z, ry=tilt) @ at(rx=90.0))


def _angle_bar(mesh, start, end, width=0.045):
    """A length of angle iron: two thin flanges."""
    old = vert_count(mesh)
    start, end = Vector(start), Vector(end)
    length = (end - start).length
    bent_sheet(mesh, (width, length), "RustedMetal", f"angle {start}", None, PLATE, 0.006)
    bent_sheet(mesh, (width, length), "RustedMetal", f"flange {start}", None, PLATE, 0.006,
               Matrix.Translation((width / 2, 0.0, 0.0)) @ at(ry=90.0))
    along = (end - start).normalized()
    out = Vector((0.0, -1.0, 0.0))
    out = (out - along * out.dot(along)).normalized()
    frame = Matrix((along.cross(out), along, out)).transposed().to_4x4()
    move_since(mesh, old, Matrix.Translation((start + end) / 2) @ frame)


def window_plate_scrap():
    mesh = new_mesh()
    _plate_panel(mesh, (0.0, 0.01, 0.34), (1.2, 0.68), "CorrugatedIron", "wps low")
    _plate_panel(mesh, (-0.03, 0.0, 1.01), (1.17, 0.42), "RustedMetal", "wps high", 1.2)
    _plate_panel(mesh, (-0.45, -0.012, 0.74), (0.3, 0.3), "CorrugatedIron", "wps left")
    _plate_panel(mesh, (0.43, -0.012, 0.74), (0.36, 0.28), "RustedPaint", "wps right", -3.0)
    _plate_panel(mesh, (0.2, -0.022, 0.28), (0.56, 0.42), "RustedMetal", "wps patch", 8.0)
    for x in (-0.52, 0.52):
        _angle_bar(mesh, (x, -0.035, 0.05), (x + 0.02, -0.035, 1.17))
        for z in (0.12, 0.42, 0.74, 1.02, 1.14):
            bolt(mesh, (x, -0.044, z), (0.0, -1.0, 0.0), 0.016)
    for x in (-0.22, 0.02, 0.26):
        bolt(mesh, (x, -0.03, 0.12), (0.0, -1.0, 0.0))
        bolt(mesh, (x, -0.02, 1.15), (0.0, -1.0, 0.0))
    for z in (0.7, 0.81):
        rod(mesh, (-0.31, -0.03, z), (0.27, -0.03, z - 0.005), 0.012, "RustedMetal", 6)
    return mesh


def window_plate_boards():
    mesh = new_mesh()
    rng = seeded("window boards")
    rows = ((0.11, 0.19), (0.31, 0.18), (0.49, 0.16), (0.65, 0.13), (0.89, 0.14), (1.06, 0.17))
    for z, width in rows:
        half = 0.6 - rng.uniform(0.0, 0.05)
        tilt = rng.uniform(-0.016, 0.016)
        old_board(mesh, (-half, 0.02, z - tilt), (half, 0.02, z + tilt), width, 0.032, rng,
                  rng.choice(("GreyWood", "GreyWoodDark")))
        for x in (-0.44, 0.44):
            bolt(mesh, (x, -0.035, z), (0.0, -1.0, 0.0), 0.008)
    for x in (-0.44, 0.44):
        old_board(mesh, (x, -0.02, 0.02), (x + rng.uniform(-0.04, 0.04), -0.02, 1.18), 0.11, 0.03, rng)
    old_board(mesh, (-0.58, -0.05, 0.08), (0.55, -0.05, 0.58), 0.12, 0.028, rng)
    _plate_panel(mesh, (0.16, -0.075, 0.2), (0.5, 0.3), "RustedMetal", "wpb patch", -5.0)
    for x in (-0.04, 0.36):
        bolt(mesh, (x, -0.085, 0.2), (0.0, -1.0, 0.0), 0.012)
    return mesh


def _crossed_post(mesh, x, seed):
    for n, lean in enumerate((-1.0, 1.0)):
        noisy_log(mesh, (x + 0.02 * n, -0.36 * lean, 0.0), (x + 0.02 * n, 0.3 * lean, 0.82), 0.032,
                  "GreyWoodDark", f"{seed} {n}", tip=0.12)
    lashing(mesh, (x + 0.01, -0.033, 0.45), (1.0, 0.0, 0.0), 0.05, 4)


def barbed_wire_coil():
    mesh = new_mesh()
    rng = seeded("wire coil")
    turns, steps = 8, 22
    path = []
    wobble = [(rng.uniform(0.82, 1.14), rng.uniform(-0.09, 0.09), rng.uniform(-0.04, 0.04))
              for _ in range(turns + 2)]
    for i in range(turns * steps + 1):
        share = i / steps
        n, part = int(share), share - int(share)
        radius, lean, drop = (wobble[n][k] * (1.0 - part) + wobble[n + 1][k] * part for k in range(3))
        angle = math.tau * share
        x = -0.95 + 1.9 * i / (turns * steps) + lean * math.sin(angle + 1.0)
        z = max(0.012, 0.4 + drop + 0.37 * radius * math.sin(angle))
        path.append((x, 0.37 * radius * math.cos(angle), z))
    barbed_wire(mesh, path, "coil", radius=0.0045, spacing=0.11)
    for n, x in enumerate((-0.9, 0.02, 0.92)):
        _crossed_post(mesh, x, f"coil post {n}")
    return mesh


def _i_beam(mesh, length, seed):
    """A rusted I-section along X round the origin, its ends torn by the cutting torch."""
    rng = seeded(seed)
    flange, web, depth = 0.055, 0.008, 0.06
    profile = ((-flange, -depth), (flange, -depth), (flange, -depth + 0.012), (web, -depth + 0.012),
               (web, depth - 0.012), (flange, depth - 0.012), (flange, depth), (-flange, depth),
               (-flange, depth - 0.012), (-web, depth - 0.012), (-web, -depth + 0.012), (-flange, -depth + 0.012))
    stations = 16
    rings = []
    for i in range(stations + 1):
        x = (i / stations - 0.5) * length
        ragged = 0.035 if i in (0, stations) else 0.0
        rings.append([mesh.bm.verts.new((x + rng.uniform(-ragged, ragged), y + rng.uniform(-0.003, 0.003),
                                         z + rng.uniform(-0.003, 0.003))) for y, z in profile])
    girth = [0.0]
    for a, b in zip(profile, profile[1:] + profile[:1]):
        girth.append(girth[-1] + math.dist(a, b))
    for low, high in zip(rings, rings[1:]):
        for k in range(len(profile)):
            n = (k + 1) % len(profile)
            corners = (low[k], low[n], high[n], high[k])
            paint_face(mesh, corners, "RustedMetal",
                       [(girth[k + (corner in (1, 2))], v.co.x) for corner, v in enumerate(corners)])
    for ring in (rings[0][::-1], rings[-1]):
        paint_face(mesh, ring, "RustedMetal", [(v.co.y, v.co.z) for v in ring])


def tank_trap():
    mesh = new_mesh()
    length = 1.6
    # The three axes of a cube stood on its corner: every beam rests one end on the ground.
    stand = Vector((1.0, 1.0, 1.0)).rotation_difference(Vector((0.0, 0.0, 1.0))).to_matrix().to_4x4()
    middle = length / 2 / math.sqrt(3.0) + 0.02
    turns = (Matrix(), at(rz=90.0) @ at(rx=90.0), at(ry=90.0) @ at(rx=90.0))
    for n, turn in enumerate(turns):
        start = vert_count(mesh)
        _i_beam(mesh, length, f"trap beam {n}")
        move_since(mesh, start, Matrix.Translation((0.0, 0.0, middle)) @ stand @ turn)
    start = vert_count(mesh)
    for axis in range(3):
        for sign in (-1.0, 1.0):
            point = Vector()
            point[axis] = 0.066 * sign
            point[(axis + 1) % 3] = 0.066
            bolt(mesh, point, point, 0.022)
    move_since(mesh, start, Matrix.Translation((0.0, 0.0, middle)) @ stand)
    foot_bank(mesh, (0.8, 0.8), "tank trap", reach=0.2, height=0.06)
    return mesh


def _stake(mesh, centre, reach, seed):
    """A sharpened stake through `centre`, pointing along `reach`."""
    centre, reach = Vector(centre), Vector(reach)
    back = -reach * (centre.z / max(reach.z, 0.2))
    noisy_log(mesh, centre + back * 0.9, centre + reach, 0.036, "GreyWood", seed, tip=0.24, sides=8)
    lashing(mesh, centre, (1.0, 0.0, 0.0), 0.085, 3)


def spike_barrier():
    mesh = new_mesh()
    rng = seeded("spikes")
    noisy_log(mesh, (-1.0, 0.0, 0.48), (1.0, 0.0, 0.5), 0.085, "GreyWoodDark", "spike beam", sides=12)
    for n, x in enumerate((-0.82, -0.56, -0.3, -0.02, 0.27, 0.55, 0.8)):
        forward = (rng.uniform(-0.12, 0.12), -rng.uniform(0.44, 0.56), rng.uniform(0.28, 0.46))
        _stake(mesh, (x, 0.0, 0.49), forward, f"spike {n}")
    for n, x in enumerate((-0.9, 0.9)):
        for side, lean in enumerate((-1.0, 1.0)):
            noisy_log(mesh, (x + 0.05 * side, -0.32 * lean, 0.0), (x + 0.05 * side, 0.2 * lean, 0.74), 0.042,
                      "GreyWoodDark", f"spike leg {n} {side}")
    return mesh
