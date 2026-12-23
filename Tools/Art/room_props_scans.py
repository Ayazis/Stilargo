"""The room props that start from a CC0 scan (build_room_props.py): television, cooker, toolbox, the two chairs, table,
beds and bedside table. Each is broken, sagged or posed here; their aged sheets are painted in room_prop_sheets.py."""
import math
import random
from pathlib import Path

import bmesh
from mathutils import Matrix, Vector, noise

from canal_kit import MODEL_ROOT
from kit import scan_props
from kit.props import about, at, box, helix, lump, move_since, new_mesh, rod, sheet, tube

SCANNED = MODEL_ROOT / "Scanned"
COOKER_SOURCE = Path("Tools/Art/Sources/electric_stove/electric_stove.fbx")


def scan(model):
    return scan_props.load(SCANNED / model / f"{model}.fbx")


# ---------------------------------------------------------------- television

SCREEN_X = (-0.257, 0.126)
SCREEN_Z = (0.114, 0.404)
SCREEN_Y = -0.168
CAVITY_BACK = 0.12


def build_television():
    """A shell with its tube smashed out: a dark cavity with the remains of the chassis, one foot gone."""
    rng = random.Random("tv")
    mesh = new_mesh()
    shell = scan_props.merged(scan("Television_01"))
    scan_props.delete_where(shell, _is_screen)
    scan_props.delete_where(shell, lambda low, high: high.z < 0.012 and low.x > 0 and low.y < 0)
    _open_behind_screen(shell)
    scan_props.append(mesh, shell, "ScanTelevision")
    _television_cavity(mesh)
    _television_remains(mesh, rng)
    move_since(mesh, 0, about((-0.24, 0.0, 0.0), ry=1.3))
    return mesh


def _is_screen(low, high):
    return (abs(low.x - SCREEN_X[0]) < 0.01 and abs(high.x - SCREEN_X[1]) < 0.01
            and abs(low.z - SCREEN_Z[0]) < 0.01 and high.y < -0.15)


def _open_behind_screen(shell):
    """Drops any shell face that would close the screen's hole."""
    behind = [face for face in shell.faces
              if face.calc_center_median().y < -0.12 and face.normal.y < -0.7
              and SCREEN_X[0] + 0.02 < face.calc_center_median().x < SCREEN_X[1] - 0.02
              and SCREEN_Z[0] + 0.02 < face.calc_center_median().z < SCREEN_Z[1] - 0.02]
    bmesh.ops.delete(shell, geom=behind, context="FACES")


def _television_cavity(mesh):
    """The inside of the case: five walls facing inwards, narrowing towards the back like the tube's shroud."""
    x0, x1, z0, z1 = SCREEN_X[0] + 0.004, SCREEN_X[1] - 0.004, SCREEN_Z[0] + 0.004, SCREEN_Z[1] - 0.004
    front = [(x0, -0.183, z0), (x1, -0.183, z0), (x1, -0.183, z1), (x0, -0.183, z1)]
    back = [(x0 + 0.03, CAVITY_BACK, z0), (x1 - 0.03, CAVITY_BACK, z0),
            (x1 - 0.03, CAVITY_BACK, z1 - 0.06), (x0 + 0.03, CAVITY_BACK, z1 - 0.06)]
    middle = sum((Vector(p) for p in front + back), Vector()) / 8
    walls = [(front[i], front[(i + 1) % 4], back[(i + 1) % 4], back[i]) for i in range(4)] + [tuple(back)]
    for wall in walls:
        face = mesh.poly(wall, "Shade", middle - sum((Vector(p) for p in wall), Vector()) / 4)
        face.normal_update()


def _television_remains(mesh, rng):
    floor = SCREEN_Z[0] + 0.006
    box(mesh, (0.13, 0.1, 0.008), "CastIron", at(-0.1, 0.01, floor + 0.016, rx=6, ry=-11, rz=14))
    for x, y, height in ((-0.14, -0.03, 0.05), (-0.07, 0.0, 0.08), (0.0, -0.07, 0.035)):
        rod(mesh, (x, y, floor), (x + 0.012, y, floor + height), 0.014, "RustedMetal")
    rod(mesh, (-0.06, CAVITY_BACK, 0.27), (-0.06, 0.03, 0.25), 0.028, "Shade", sides=14)
    wire = [(-0.2, 0.08, 0.3), (-0.17, -0.04, 0.2), (-0.1, -0.1, floor + 0.01), (0.02, -0.12, floor + 0.008),
            (0.06, -0.18, floor), (0.075, -0.2, 0.06)]
    tube(mesh, wire, 0.004, "Shade", sides=6)
    for i in range(9):
        x = SCREEN_X[0] + 0.02 + i * 0.041
        tip = (x + rng.uniform(-0.01, 0.02), -0.178, floor + rng.uniform(0.012, 0.055))
        shard = [(x, -0.181, floor), (x + rng.uniform(0.025, 0.04), -0.181, floor), tip]
        mesh.two_sided(shard, "DarkGlass", (0, -1, 0))


# ---------------------------------------------------------------- cooker and toolbox

def build_cooker():
    """The electric cooker: a knob gone, the warming drawer dropped on one runner, standing out of true."""
    mesh = new_mesh()
    parts = scan_props.load(COOKER_SOURCE)
    del parts["dial_3"]
    drawer = parts["handle_bottom_attachment"][0]
    scan_props.transform(drawer, about((0.24, -0.29, 0.22), ry=2.6))
    for part, materials in parts.values():
        slots = ["DarkGlass" if "glass" in name else "ScanCooker" for name in materials]
        scan_props.append(mesh, part, slots)
    move_since(mesh, 0, about((-0.23, 0.0, 0.0), ry=0.9))
    _centre_footprint(mesh)
    return mesh


LID_HINGE = (0.0, 0.103, 0.12)
LID_OPEN_DEGREES = 56.5


def build_toolbox():
    """Closed: the lid and everything on it turned back down about its hinge."""
    mesh = new_mesh()
    parts = scan("metal_toolbox")
    del parts["metal_toolbox_tray"]
    closing = about(LID_HINGE, rx=LID_OPEN_DEGREES)
    for name, (part, _) in parts.items():
        if name != "metal_toolbox":
            scan_props.transform(part, closing)
        scan_props.append(mesh, part, "ScanToolbox")
    _centre_footprint(mesh)
    return mesh


# ---------------------------------------------------------------- chairs and table

CHAIR_SCALE = 0.96 / 1.264
TABLE_SCALE = 0.76 / 0.958


def _chair():
    """The scan at 0.96 m, its middle back slat and one side stretcher gone."""
    chair = scan_props.merged(scan("painted_wooden_chair_02"))
    chair.transform(Matrix.Scale(CHAIR_SCALE, 4))
    scan_props.delete_where(chair, lambda low, high: 0.63 < low.z < 0.68 and high.x - low.x > 0.3)
    scan_props.delete_where(chair, lambda low, high: high.x < -0.15 and high.z < 0.19 and high.y - low.y > 0.3)
    return chair


def _front_leg(chair, side):
    for piece in scan_props.loose_parts(chair):
        low, high = scan_props.bounds(piece)
        if high.z - low.z > 0.35 and high.y < 0 and (low.x + high.x) * side > 0:
            return piece
    raise RuntimeError("chair scan: front leg not found")


def build_fallen_chair():
    """On its back, one front leg wrenched off and lying beside it, the other snapped short."""
    mesh = new_mesh()
    chair = _chair()
    scan_props.bisect_off(chair, (0, 0, 0.2), (0, 0, -1), _front_leg(chair, 1))
    loose_leg = chair.copy()
    scan_props.delete(chair, _front_leg(chair, -1))
    keep = _front_leg(loose_leg, -1)
    scan_props.delete(loose_leg, [v for v in loose_leg.verts if v not in set(keep)])
    # +Y (the back) turns down, then the head of the chair points towards -X.
    scan_props.transform(chair, at(rz=90) @ at(rx=-90))
    scan_props.stand_on_floor(chair)
    scan_props.transform(loose_leg, at(rz=68) @ at(rx=-90))
    scan_props.stand_on_floor(loose_leg, (-0.2, -0.16))
    scan_props.append(mesh, chair, "ScanChair")
    scan_props.append(mesh, loose_leg, "ScanChair")
    return mesh


def build_table_set():
    """A shortened table against the wall, one end dropped a little, and a chair left standing askew in front."""
    mesh = new_mesh()
    table = scan_props.merged(scan("painted_wooden_table"))
    table.transform(Matrix.Scale(TABLE_SCALE, 4))
    scan_props.move_sides(table.verts, 0, (1.4 - 2 * 1.2025 * TABLE_SCALE) / 2, 0.5)
    scan_props.move_sides(table.verts, 1, (0.8 - 2 * 0.5685 * TABLE_SCALE) / 2, 0.15)
    top = [v for piece in scan_props.loose_parts(table)
           if scan_props.bounds(piece)[0].z > 0.69 for v in piece]
    scan_props.transform(table, about((-0.4, 0.0, 0.73), rx=-1.2, ry=1.8, rz=0.8), top)
    scan_props.stand_on_floor(table, (0.0, 0.245))
    chair = _chair()
    scan_props.transform(chair, at(rz=163))
    scan_props.stand_on_floor(chair, (-0.14, -0.35))
    scan_props.append(mesh, table, "ScanTable")
    scan_props.append(mesh, chair, "ScanChair")
    return mesh


# ---------------------------------------------------------------- beds

BED_HALF = 0.4525
DOUBLE_HALF = 0.70
SPRING_HEIGHT = 0.49
SPRING_SAG = 0.1
MATTRESS_FOOT, MATTRESS_HEAD = -0.42, 0.88
CORNER_DROP = 0.13


def build_single_bed():
    return _build_bed("single", BED_HALF)


def build_double_bed():
    return _build_bed("double", DOUBLE_HALF)


def _build_bed(name, half):
    rng = random.Random(f"bed {name}")
    mesh = new_mesh()
    bed = scan_props.merged(scan("old_bed_frame"))
    _lower_headboard(bed)
    _break_bed(bed)
    if half > BED_HALF:
        _widen_bed(bed, half)
    _sag_springs(bed, half)
    scan_props.append(mesh, bed, "ScanBed")
    _mattress_remains(mesh, half, rng)
    _rest_on_three_legs(mesh, half)
    return mesh


def _lower_headboard(bed):
    """From the scan's 1.2 m to 1.0 m: the straight posts give up the height, the bends and rails keep their shape."""
    def lowered(z):
        if z <= 0.55:
            return z
        if z <= 1.05:
            return 0.55 + (z - 0.55) * 0.6
        return z - 0.2

    for piece in scan_props.loose_parts(bed):
        low, high = scan_props.bounds(piece)
        if low.y < 0.8:
            continue
        if high.z - low.z < 0.08:
            shift = lowered((low.z + high.z) / 2) - (low.z + high.z) / 2
            for vert in piece:
                vert.co.z += shift
        else:
            for vert in piece:
                vert.co.z = lowered(vert.co.z)


def _break_bed(bed):
    """A foot-end leg gone with its caster, two bars out of the footboard and one head bar bent."""
    scan_props.delete(bed, [v for v in bed.verts if v.co.x < -0.3 and v.co.y < -0.8 and v.co.z < CORNER_DROP])
    bars = [piece for piece in scan_props.loose_parts(bed) if _is_bar(piece)]
    foot = sorted((p for p in bars if scan_props.bounds(p)[0].y < -0.8), key=lambda p: p[0].co.x)
    head = sorted((p for p in bars if scan_props.bounds(p)[0].y > 0.8), key=lambda p: p[0].co.x)
    if len(head) > 2:
        for vert in head[len(head) // 2 + 1]:
            vert.co.y -= 0.05 * math.sin(math.pi * min(1.0, max(0.0, (vert.co.z - 0.5) / 0.35)))
    if len(foot) > 3:
        scan_props.delete(bed, foot[2] + foot[3])


def _is_bar(piece):
    low, high = scan_props.bounds(piece)
    return high.x - low.x < 0.06 and high.z - low.z > 0.15 and high.y - low.y < 0.08


def _widen_bed(bed, half):
    """Thin pieces move rigidly and only the middles of the cross rails stretch, so no tube gets thicker."""
    shift = half - BED_HALF
    moved = set()
    for piece in scan_props.loose_parts(bed):
        low, high = scan_props.bounds(piece)
        if high.x - low.x > 0.12:
            continue
        centre = (low.x + high.x) / 2
        offset = math.copysign(shift, centre) if abs(centre) > 0.34 else centre * (half / BED_HALF - 1)
        for vert in piece:
            vert.co.x += offset
        moved.update(piece)
    scan_props.move_sides([v for v in bed.verts if v not in moved], 0, shift, 0.3)


def _sag(x, y, half):
    across = math.cos(math.pi / 2 * min(1.0, abs(x) / (half - 0.02))) ** 2
    along = math.cos(math.pi / 2 * min(1.0, abs(y - 0.05) / 0.92)) ** 2
    return SPRING_SAG * across * along


def _sag_springs(bed, half):
    for vert in bed.verts:
        if 0.4 < vert.co.z < 0.53 and abs(vert.co.y) < 0.93:
            vert.co.z -= _sag(vert.co.x, vert.co.y, half)


def _springs_top(x, y, half):
    return SPRING_HEIGHT - _sag(x, y, half)


def _mattress_remains(mesh, half, rng):
    """Rotten ticking with its holes over the head two thirds, stained lining beneath, springs and clods of filling."""
    inner = half - 0.035
    length = MATTRESS_HEAD - MATTRESS_FOOT

    def place(u, v, lift):
        x = -inner + 2 * inner * u
        y = MATTRESS_FOOT + length * v
        swell = noise.noise(Vector((x * 6.0, y * 6.0, half))) * 0.03 + noise.noise(Vector((x * 17, y * 17, 0))) * 0.01
        edge = min(1.0, 5 * min(u, 1 - u)) * min(1.0, 6 * (1 - v))
        return (x, y, _springs_top(x, y, half) + lift * (0.4 + 0.6 * edge) + swell)

    def torn(seed, share):
        def keep(u, v):
            tear = noise.noise(Vector((u * 2 * half * 4.2 + seed, v * length * 4.2, seed)))
            fine = noise.noise(Vector((u * 19 + seed, v * 27, 2.0)))
            return tear + fine * 0.22 + (v - 0.5) * 0.55 > share
        return keep

    cells = (int(2 * inner / 0.019), int(length / 0.019))
    sheet(mesh, cells, lambda u, v: place(u, v, 0.038), torn(3.1, -0.3), 0.014, "LitterPlaster", (2 * inner, length))
    sheet(mesh, cells, lambda u, v: place(u, v, 0.075), torn(8.7, -0.12), 0.012, "FadedPlastic", (2 * inner, length))
    _hanging_flap(mesh, half)
    _coil_springs(mesh, half, rng)
    for _ in range(int(14 * half / BED_HALF)):
        x, y = rng.uniform(0.1 - inner, inner - 0.1), rng.uniform(-0.8, 0.6)
        size = (rng.uniform(0.05, 0.13), rng.uniform(0.05, 0.1), rng.uniform(0.025, 0.05))
        lump(mesh, (x, y, _springs_top(x, y, half) + 0.012), size, "LitterPlaster", rng, 0.55)
    lump(mesh, (rng.uniform(-0.1, 0.1), 0.66, _springs_top(0, 0.66, half) + 0.09), (0.5, 0.29, 0.065),
         "FadedPlastic", rng, 0.55)


def _hanging_flap(mesh, half):
    """A torn strip of ticking slid over one side of the frame."""
    def place(u, v):
        out = min(1.0, u * 2.2)
        down = max(0.0, u - 0.4) / 0.6
        x = half - 0.16 + 0.155 * out + 0.012 * noise.noise(Vector((u * 4, v * 5, 1)))
        y = -0.02 + 0.55 * v + 0.05 * u
        return (x, y, _springs_top(half - 0.16, y, half) + 0.085 - 0.04 * out - 0.33 * down)

    keep = lambda u, v: u < 0.75 + 0.35 * noise.noise(Vector((v * 9, 0.3, 4)))
    sheet(mesh, (14, 16), place, keep, 0.01, "FadedPlastic", (0.45, 0.55))


def _coil_springs(mesh, half, rng):
    columns = int(2 * half / 0.17)
    for i in range(columns):
        for j in range(7):
            if rng.random() < 0.3:
                continue
            x = -half + 0.1 + i * (2 * half - 0.2) / max(1, columns - 1) + rng.uniform(-0.012, 0.012)
            y = -0.78 + j * 0.25 + rng.uniform(-0.012, 0.012)
            height = 0.028 if y > MATTRESS_FOOT else rng.uniform(0.04, 0.075)
            base = (x, y, _springs_top(x, y, half) - 0.01)
            tube(mesh, helix(base, 0.038, height, 2.6, 12), 0.0035, "RustedMetal", sides=5)


def _rest_on_three_legs(mesh, half):
    """Settles the corner that lost its leg, leaving the other three feet where they are."""
    for vert in mesh.bm.verts:
        u = min(1.0, max(0.0, (half - vert.co.x) / (2 * half)))
        v = min(1.0, max(0.0, (1.0 - vert.co.y) / 2.0))
        vert.co.z -= CORNER_DROP * u * v


# ---------------------------------------------------------------- bedside table

NIGHTSTAND_SCALE = 0.68
NIGHTSTAND_LEAN = -16.0
STUB_HEIGHT = 0.1


def build_bedside_table():
    """Two legs snapped short: the carcass has dropped on that side, the top slid and the drawer hangs out."""
    mesh = new_mesh()
    parts = scan("painted_wooden_nightstand")
    stand, drawer = parts["painted_wooden_nightstand"][0], parts["painted_wooden_nightstand_drawer"][0]
    for part in (stand, drawer):
        part.transform(Matrix.Scale(NIGHTSTAND_SCALE, 4))
    left_legs = [p for p in scan_props.loose_parts(stand) if _is_leg(p) and scan_props.bounds(p)[1].x < 0]
    broken_off = stand.copy()
    for side in (-1, 1):
        leg = next(p for p in scan_props.loose_parts(stand)
                   if _is_leg(p) and scan_props.bounds(p)[1].x < 0 and scan_props.bounds(p)[0].y * side >= -0.01 * side)
        scan_props.bisect_off(stand, (0, 0, STUB_HEIGHT), (0, 0, -1), leg)
    piece = next(p for p in scan_props.loose_parts(broken_off)
                 if _is_leg(p) and scan_props.bounds(p)[1].x < 0 and scan_props.bounds(p)[1].y < 0)
    scan_props.delete(broken_off, [v for v in broken_off.verts if v not in set(piece)])
    scan_props.bisect_off(broken_off, (0, 0, STUB_HEIGHT), (0, 0, 1))
    top = [v for p in scan_props.loose_parts(stand) if scan_props.bounds(p)[0].z > 0.38 for v in p]
    scan_props.transform(stand, at(0.012, 0.028, 0.0) @ about((0.0, 0.0, 0.4), rz=11), top)
    lean = about((0.12, 0.0, 0.0), ry=NIGHTSTAND_LEAN)
    scan_props.transform(stand, lean)
    scan_props.transform(drawer, lean @ at(0.0, -0.072, -0.012, rz=-6) @ about((0.0, 0.1, 0.34), rx=13))
    scan_props.transform(broken_off, at(rz=78) @ at(rx=-90))
    scan_props.stand_on_floor(broken_off, (-0.07, -0.14))
    for part in (stand, drawer):
        part.transform(Matrix.Translation((0.04, 0.02, 0.0)))
    low = min(v.co.z for v in stand.verts)
    for part in (stand, drawer):
        part.transform(Matrix.Translation((0.0, 0.0, -low)))
        scan_props.append(mesh, part, "ScanNightstand")
    scan_props.append(mesh, broken_off, "ScanNightstand")
    _centre_footprint(mesh)
    return mesh


def _is_leg(piece):
    low, high = scan_props.bounds(piece)
    return high.z - low.z > 0.3 and high.x - low.x < 0.08


# ---------------------------------------------------------------- shared

def _centre_footprint(mesh):
    low = [min(v.co[a] for v in mesh.bm.verts) for a in range(3)]
    high = [max(v.co[a] for v in mesh.bm.verts) for a in range(3)]
    offset = Vector((-(low[0] + high[0]) / 2, -(low[1] + high[1]) / 2, -low[2]))
    for vert in mesh.bm.verts:
        vert.co += offset
