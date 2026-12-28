"""Builds the rowing boat (docs/CanalTownArtList.md #14), concept: canal-boatyard.png.

A 4.2 m clinker-built wooden boat, the same at both ends, with a painted top strake, a boarded floor soldiers can
stand on, three thwarts, two pairs of oarlocks and two oars shipped on the thwarts. The oars are child objects
(OarLeft, OarRight) so the game can row with them: their origin is where they rest in an oarlock, the shaft runs
along local X with the grip towards -X, and the blade lies flat in local XY.
Conventions: the boat points along X, the origin is at the waterline in the middle of the hull.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_rowing_boat.py -- [--preview <folder>]
"""
import math
import sys
from pathlib import Path

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402
from kit.furniture import loft  # noqa: E402
from kit.props import tube  # noqa: E402
from mathutils import Vector  # noqa: E402

NAME = "RowingBoat"
LENGTH = 4.2
BEAM = 1.4
DEPTH = 0.62
DRAUGHT = 0.18  # how deep the keel sits below the waterline
SHEER = 0.10  # how much the gunwale rises towards bow and stern, low because soldiers step over it
ROCKER = 0.10  # how much the keel rises towards bow and stern
STATIONS = 24
STATION_PITCH = LENGTH / STATIONS
STATION_XS = [-LENGTH / 2 + STATION_PITCH * k for k in range(STATIONS + 1)]
STRAKES = 6
SECTION_FULLNESS = 0.85  # below 1 the hull's cross-section is fuller than an ellipse
CLINKER_STEP = 0.012  # each plank's lower edge stands this proud of the plank below
PLANK = 0.022  # thickness of the hull planking
SIDES = (-1, 1)

FLOOR_TOP = 0.06
BOARD_THICKNESS = 0.015
BOARD_PITCH = 0.145
BOARD_GAP = 0.01
BOARDS_PER_SIDE = 3  # besides the middle board
BOARD_SLIVER = 0.004  # how narrow a board is where the hull's side cuts it off
BILGE_LEVEL = 0.038  # the dark skin under the boards, above the water so none can show inside
# Frames (a batten across the floor with a rib up each side) stand on plank stations, so they meet the planking.
FRAMES = tuple(STATION_PITCH * k for k in (-9, -4, 4, 9))
BATTEN_WIDTH = 0.05
BATTEN_HEIGHT = 0.014
RIB_WIDTH = 0.045
RIB_DEPTH = 0.025
RIB_FOOT_STRAKE = 2  # ribs start under the floor

THWARTS = (-1.15, 0.0, 1.15)
THWART_TOP = 0.32
THWART_DEPTH = 0.26
THWART_THICKNESS = 0.035
THWART_WEAR = 0.006
THWART_SHARES = (-1.0, -0.6, -0.2, 0.2, 0.6, 1.0)  # cross-sections from one side of the boat to the other
RISER_REACH = 1.45  # how far fore and aft of amidships the rail under the thwarts runs
RISER_SIZE = (0.035, 0.05)  # out from the planking, height

RAIL_OVERHANG = 0.015
RAIL_UNDER, RAIL_OVER = 0.02, 0.025  # below and above the top of the planking
KEEL_WIDTH, KEEL_DEPTH = 0.05, 0.035
STEM_THICKNESS = 0.07
STEM_RAKE = 0.03  # how much the stem posts lean out
STEM_RISE = 0.04  # how far they stand above the planking

OARLOCKS = (-0.34, 0.34)
PAD_SIZE = (0.12, 0.06, 0.018)
FORK_BAR = 0.009
# (along the gunwale, up from the base): the U an oar's shaft rests in
FORK_OUTLINE = ((-0.038, 0.07), (-0.034, 0.02), (-0.018, 0.0), (0.018, 0.0), (0.034, 0.02), (0.038, 0.07))

OAR_LENGTH = 2.5
OAR_INBOARD = 0.75  # from the grip end to the oarlock, the oar's own origin
BLADE_LENGTH = 0.6
GRIP_LENGTH = 0.2
GRIP_SHOULDER = 0.03  # over which the grip swells to the shaft
BLADE_SOCKET = 0.02  # how far the shaft runs into the blade
GRIP_RADIUS = 0.016
SHAFT_RADIUS = 0.0225
# (share of the blade's length, half width, half thickness along the spine)
BLADE_PROFILE = ((0.0, 0.022, 0.02), (0.25, 0.055, 0.012), (0.55, 0.068, 0.009), (0.93, 0.07, 0.006),
                 (1.0, 0.05, 0.004))
SHIPPED_OFFSET = 0.38  # from the centreline, clear of the ribs and leaving the middle of the thwarts free
SHIPPED_X = -OAR_LENGTH / 2 + OAR_INBOARD


def half_beam(x):
    """Half the hull's width at a point along it: full amidships, pinched to a point at bow and stern."""
    t = min(1.0, abs(x) / (LENGTH / 2))
    return BEAM / 2 * (1 - t ** 2.2) ** 0.7


def keel_height(x):
    return -DRAUGHT + ROCKER * (2 * x / LENGTH) ** 2


def gunwale_height(x):
    return -DRAUGHT + DEPTH + SHEER * (2 * x / LENGTH) ** 2


def section_point(x, t, side):
    """A point on the hull at station x, t = 0 at the keel to 1 at the gunwale, side = +1 or -1."""
    bottom, top = keel_height(x), gunwale_height(x)
    angle = t * math.pi / 2
    y = side * half_beam(x) * math.sin(angle)
    z = bottom + (top - bottom) * (1 - math.cos(angle)) ** SECTION_FULLNESS
    return Vector((x, y, z))


def inside_point(x, t, side):
    """The point on the inner face of the planking that backs section_point."""
    point = section_point(x, t, side)
    point.y = side * max(0.0, abs(point.y) - PLANK)
    return point


def station_half_width(x, z):
    bottom, top = keel_height(x), gunwale_height(x)
    rise = min(1.0, max(0.0, (z - bottom) / (top - bottom)))
    angle = math.acos(1 - rise ** (1 / SECTION_FULLNESS))
    return max(0.0, half_beam(x) * math.sin(angle) - PLANK)


def inner_half_width(x, z):
    """Half the width inside the planking at height z, straight between stations like the planks themselves."""
    k = min(int((x + LENGTH / 2) / STATION_PITCH), STATIONS - 1)
    x0, x1 = STATION_XS[k], STATION_XS[k + 1]
    share = (x - x0) / (x1 - x0)
    return station_half_width(x0, z) * (1 - share) + station_half_width(x1, z) * share


def stations_between(x0, x1):
    return [x0] + [x for x in STATION_XS if x0 + 0.01 < x < x1 - 0.01] + [x1]


def build(parts):
    planking = parts.roof  # the kit's unbevelled mesh: bevelling thin boards would widen the gaps between them
    build_hull(planking)
    build_floor(planking)
    build_frames(parts.detail)
    for side in SIDES:
        build_gunwale(parts.detail, side)
        build_riser(parts.detail, side)
        for x in OARLOCKS:
            build_oarlock(parts.detail, x, side)
    for x in THWARTS:
        build_thwart(parts.detail, x)
    build_keel_and_stems(parts.detail)
    build_oar(parts.child("OarLeft", shipped_location(1)))
    build_oar(parts.child("OarRight", shipped_location(-1)))


def build_hull(mesh):
    """Closed clinker planking from the keel to the gunwale on both sides."""
    for strake in range(STRAKES):
        for side in SIDES:
            build_strake(mesh, strake, side)


def build_strake(mesh, strake, side):
    """One plank from stern to stem: its outer face, the lap under it and its inner face."""
    t0, t1 = strake / STRAKES, (strake + 1) / STRAKES
    material = "BoatPaint" if strake == STRAKES - 1 else ("Timber" if strake % 2 else "Wood")
    outward = Vector((0, side, -0.4 if strake < 2 else 0.2))
    lower = [proud_point(x, t0, side, outward) for x in STATION_XS]
    mesh.smooth_strip((lower, [section_point(x, t1, side) for x in STATION_XS]), material, outward)
    if strake > 0:
        mesh.smooth_strip((lower, [section_point(x, t0, side) for x in STATION_XS]), material, (0, side * 0.3, -1))
    inner = tuple([inside_point(x, t, side) for x in STATION_XS] for t in (t0, t1))
    mesh.smooth_strip(inner, "Wood", -outward)


def proud_point(x, t, side, outward):
    """The lower outer edge of a plank; it closes up to nothing at the keel and the stems."""
    point = section_point(x, t, side)
    return point + outward.normalized() * CLINKER_STEP * min(1.0, abs(point.y) * 6)


def build_floor(mesh):
    build_bilge(mesh)
    for k in range(-BOARDS_PER_SIDE, BOARDS_PER_SIDE + 1):
        build_floor_board(mesh, k * BOARD_PITCH)


def build_bilge(mesh):
    """One unbroken dark skin from side to side and stem to stem, seen through the gaps between the boards."""
    edge = lambda x, side: Vector((x, side * (inner_half_width(x, BILGE_LEVEL) + PLANK / 2), BILGE_LEVEL))
    for x0, x1 in zip(STATION_XS, STATION_XS[1:]):
        mesh.poly([edge(x0, -1), edge(x1, -1), edge(x1, 1), edge(x0, 1)], "Shade", (0, 0, 1))


def build_floor_board(mesh, centre):
    """A lengthwise bottom board, trimmed to the curve of the hull's side."""
    half = (BOARD_PITCH - BOARD_GAP) / 2
    left, right = centre - half, centre + half
    end = board_end(max(0.0, left, -right) + BOARD_SLIVER)
    rings = []
    for x in stations_between(-end, end):
        low, high = (inner_half_width(x, z) for z in (FLOOR_TOP - BOARD_THICKNESS, FLOOR_TOP))
        clip = lambda y, width: max(-width, min(width, y))
        underside = FLOOR_TOP - BOARD_THICKNESS
        rings.append([(x, clip(left, low), underside), (x, clip(right, low), underside),
                      (x, clip(right, high), FLOOR_TOP), (x, clip(left, high), FLOOR_TOP)])
    loft(mesh, rings, "Timber")


def board_end(width):
    """How far from amidships the floor is still `width` metres wide on each side of the centreline."""
    ahead = [x for x in STATION_XS if x >= -0.001]
    for x0, x1 in zip(ahead, ahead[1:]):
        wide, narrow = (inner_half_width(x, FLOOR_TOP) for x in (x0, x1))
        if narrow <= width:
            return x0 + (x1 - x0) * (wide - width) / (wide - narrow)
    return LENGTH / 2


def build_frames(mesh):
    for x in FRAMES:
        build_batten(mesh, x)
        for side in SIDES:
            build_rib(mesh, x, side)


def build_batten(mesh, x):
    reach = inner_half_width(x, FLOOR_TOP)
    size = (BATTEN_WIDTH, reach * 2, BATTEN_HEIGHT)
    mesh.box((x, 0, FLOOR_TOP + BATTEN_HEIGHT / 2), size, "Wood")


def build_rib(mesh, x, side):
    rings = []
    for strake in range(RIB_FOOT_STRAKE, STRAKES + 1):
        foot = inside_point(x, strake / STRAKES, side)
        proud = foot - Vector((0, side * RIB_DEPTH, 0))
        along = Vector((RIB_WIDTH / 2, 0, 0))
        rings.append([foot - along, foot + along, proud + along, proud - along])
    loft(mesh, rings, "Timber")


def build_gunwale(mesh, side):
    """The rail that caps the planking, following the sheer."""
    rings = []
    for x in STATION_XS:
        top = section_point(x, 1, side)
        outer = side * (abs(top.y) + RAIL_OVERHANG)
        inner = side * max(0.0, abs(top.y) - PLANK - RAIL_OVERHANG)
        rings.append([(x, inner, top.z - RAIL_UNDER), (x, outer, top.z - RAIL_UNDER),
                      (x, outer, top.z + RAIL_OVER), (x, inner, top.z + RAIL_OVER)])
    loft(mesh, rings, "Wood")


def build_riser(mesh, side):
    """The stringer along the inside that the thwarts rest on."""
    reach, height = RISER_SIZE
    top = THWART_TOP - THWART_THICKNESS
    rings = []
    for x in stations_between(-RISER_REACH, RISER_REACH):
        ring = []
        for z, out in ((top - height, 0.0), (top, 0.0), (top, reach), (top - height, reach)):
            ring.append((x, side * (inner_half_width(x, z) - out), z))
        rings.append(ring)
    loft(mesh, rings, "Wood")


def build_thwart(mesh, x):
    """A seat plank across the boat, its ends cut to the hull and its top worn unevenly."""
    bottom = THWART_TOP - THWART_THICKNESS
    rings = []
    for share in THWART_SHARES:
        worn = 0.0 if abs(share) == 1.0 else THWART_WEAR
        corners = []
        for end, z in ((-1, bottom), (1, bottom), (1, THWART_TOP), (-1, THWART_TOP)):
            edge_x = x + end * THWART_DEPTH / 2
            wear = kit.rng.uniform(0.0, worn)
            lowered = wear if z == THWART_TOP else 0.0
            corners.append((edge_x - end * wear, share * inner_half_width(edge_x, z), z - lowered))
        rings.append(corners)
    loft(mesh, rings, "Wood")


def build_keel_and_stems(mesh):
    keel = []
    for x in STATION_XS:
        top, half = keel_height(x), KEEL_WIDTH / 2
        keel.append([(x, -half, top - KEEL_DEPTH), (x, half, top - KEEL_DEPTH), (x, half, top), (x, -half, top)])
    loft(mesh, keel, "Wood")
    for end in (-LENGTH / 2, LENGTH / 2):
        rake = math.copysign(STEM_RAKE, end)
        foot, head = keel_height(end) - KEEL_DEPTH, gunwale_height(end) + STEM_RISE
        mesh.beam((end, 0, foot), (end + rake, 0, head), STEM_THICKNESS, "Wood")


def oarlock_point(x, side):
    """Where an oar's shaft rests in the oarlock at station x: the oar's origin while rowing."""
    top = section_point(x, 1, side)
    y = side * (abs(top.y) - PLANK / 2)
    fork_base = top.z + RAIL_OVER + PAD_SIZE[2] + FORK_BAR
    return Vector((x, y, fork_base + FORK_BAR + SHAFT_RADIUS))


def build_oarlock(mesh, x, side):
    """A bronze U on a wooden pad on the gunwale, open upwards."""
    rest = oarlock_point(x, side)
    base = rest.z - SHAFT_RADIUS - FORK_BAR
    pad_top = base - FORK_BAR
    mesh.box((x, rest.y, pad_top - PAD_SIZE[2] / 2), PAD_SIZE, "Wood")
    tube(mesh, [(x + along, rest.y, base + up) for along, up in FORK_OUTLINE], FORK_BAR, "Bronze", sides=6)


def shipped_location(side):
    """The oar's origin while it lies on the thwarts, blade towards +X."""
    return Vector((SHIPPED_X, side * SHIPPED_OFFSET, THWART_TOP + SHAFT_RADIUS))


def build_oar(mesh):
    """An oar around its own origin, where it rests in the oarlock."""
    grip_end = -OAR_INBOARD
    neck = OAR_LENGTH - OAR_INBOARD - BLADE_LENGTH
    xs = (grip_end, grip_end + GRIP_LENGTH, grip_end + GRIP_LENGTH + GRIP_SHOULDER, neck + BLADE_SOCKET)
    shaft_length = xs[-1] - grip_end
    radius = lambda share: GRIP_RADIUS if share * shaft_length <= GRIP_LENGTH + 0.001 else SHAFT_RADIUS
    tube(mesh, [(x, 0, 0) for x in xs], radius, "Timber", sides=8)
    build_blade(mesh, neck)


def build_blade(mesh, neck):
    """A flat blade with a raised spine, bevelled to thin edges."""
    rings = []
    for share, half_width, spine in BLADE_PROFILE:
        x = neck + share * BLADE_LENGTH
        edge, ridge = half_width, half_width * 0.35
        rings.append([(x, -edge, 0), (x, -ridge, spine), (x, ridge, spine), (x, edge, 0),
                      (x, ridge, -spine), (x, -ridge, -spine)])
    loft(mesh, rings, "BoatPaint")


kit.run(NAME, build, seed=14, preview_ground=-1.0, preview_water=(0.0, -30.0, 30.0))
