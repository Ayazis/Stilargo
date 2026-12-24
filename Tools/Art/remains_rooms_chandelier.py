"""The chandelier that came off the ceiling and landed on one side: the scan taken apart into its stem and six arms,
each put down its own way, with its broken glass cups, the chain and the plaster it tore out."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit.props import at, lump, new_mesh, tube
from kit.swept_tube import bent_tube
from remains_rooms_recipes import TARNISHED, calmed
from remains_rooms_surgery import assemble, scan

ARMS = 6
ARM_PITCH = math.tau / ARMS
FIRST_ARM = math.radians(-90.0)  # the direction of the scan's arm number 0
HUB_RADIUS = 0.115  # islands centred further out belong to an arm
HUB_HEIGHT = 0.2  # where the arms leave the stem, on the upright scan
ARM_ROOT = 0.05  # how far out they leave it
BEND_LENGTH = 0.15  # an arm bends over this much of its reach; the cup beyond moves with its end
NECK = Vector((0.24, 0.0, -0.01))  # where a cup sits on its arm, in the arm's own frame
STUB_LENGTH = 0.09
LAMP_TRIANGLES = 10500
SHADE_CUTS = (0.25, 0.5, 0.75)
FLOOR_GIVE = 0.08  # how much of its depth below the floor a crushed part keeps

# Where the hub came to rest, and the stem running from it: towards the side that hit, still propped a little.
HUB = Vector((0.08, 0.0, 0.13))
STEM_AZIMUTH, STEM_ELEVATION = 197.0, 17.0
STEM_LENGTH = 0.57

# Arms still on the hub, by number: azimuth, lift at the end (degrees), cup tipped sideways, share of the glass left.
HELD_ARMS = {
    4: (158.0, -24.0, 92.0, 0.0),  # under the stem, pressed flat
    5: (232.0, -21.0, -78.0, 0.3),  # under the stem, pressed flat
    2: (38.0, 34.0, 12.0, 0.75),  # sprung up on the far side
    3: (96.0, 5.0, -38.0, 0.45),
}
STUB_ARMS = {0: (-64.0, -15.0), 1: (-8.0, 14.0)}  # where the two snapped arms left the hub
# The snapped-off arms, where they ended up: (x, y), yaw, roll onto their side, share of the glass left.
LOOSE_ARMS = {0: ((0.24, -0.44), 12.0, 84.0, 0.55), 1: ((0.52, 0.27), 108.0, -88.0, 0.2)}

SHARD_CENTRE, SHARD_SPREAD = (-0.3, -0.22), (0.3, 0.2)
CHAIN_PATH = ((-0.47, -0.17, 0.2), (-0.58, -0.17, 0.03), (-0.68, 0.0, 0.008), (-0.6, 0.15, 0.008),
              (-0.45, 0.12, 0.02), (-0.4, 0.27, 0.008), (-0.5, 0.39, 0.03))
LINK_PITCH = 0.04
LINK_HALF = (0.029, 0.015)
LINK_WIRE = 0.0048


def _angle_of(point):
    return math.atan2(point.y, point.x)


def _arm_number(island):
    return round((_angle_of(island.centre) - FIRST_ARM) / ARM_PITCH) % ARMS


def _take_arm(lamp, number):
    """Arm `number` as a piece in its own frame: reaching along +X from the origin."""
    faces = [face for island in lamp.islands()
             if math.hypot(island.centre.x, island.centre.y) > HUB_RADIUS and _arm_number(island) == number
             for face in island.faces]
    arm = lamp.take(faces)
    direction = FIRST_ARM + number * ARM_PITCH
    return arm.move(at(-ARM_ROOT, 0.0, -HUB_HEIGHT) @ Matrix.Rotation(-direction, 4, "Z"))


def _is_wire(island):
    return max(island.size) > 0.25


def _is_shade(island):
    return min(island.size) > 0.12


def _break_shade(arm, kept, rng):
    """Cuts the glass cup down to a jagged remnant; returns what came off, or None."""
    shade = next(island for island in arm.islands() if _is_shade(island))
    low, height, axis = shade.low.z, shade.size.z, shade.centre
    for share in SHADE_CUTS:
        arm.slice(2, low + height * share)
    seed = rng.uniform(0.0, 40.0)

    def broken_off(face):
        centre = face.calc_center_median()
        around = Vector((centre.x - axis.x, centre.y - axis.y, 0.0))
        if not (centre.z > low - 0.001 and 0.02 < around.length < 0.13):
            return False
        ragged = noise.noise(Vector((around.x * 28.0, around.y * 28.0, seed)))
        return centre.z > low + height * (kept + 0.7 * ragged)

    cup = [face for island in arm.islands() if _is_shade(island) for face in island.faces]
    lost = [face for face in cup if broken_off(face)]
    return arm.take(lost) if lost else None


def _pose_cup(arm, tipped):
    """Turns everything above the neck (cup, glass, pendants) over sideways."""
    faces = [face for island in arm.islands() if not _is_wire(island) and island.centre.x > 0.19
             and island.size.x < 0.16 or _is_shade(island) for face in island.faces]
    arm.swing(faces, NECK, rx=tipped)


def _bend(arm, lift):
    """Bends the arm up (or down, negative `lift` in degrees) over its first stretch."""
    def curve(point):
        share = min(1.0, max(0.0, point.x / BEND_LENGTH))
        return Matrix.Rotation(math.radians(-lift) * share * share * (3.0 - 2.0 * share), 4, "Y") @ point
    return arm.warp(curve)


def _press_to_floor(piece):
    """Nothing goes through the floor: what would is squashed flat against it."""
    def pressed(point):
        if point.z < 0.0:
            point.z *= FLOOR_GIVE
        return point
    return piece.warp(pressed)


def _held_arm(lamp, number, shards, rng):
    azimuth, lift, tipped, kept = HELD_ARMS[number]
    arm = _take_arm(lamp, number)
    if kept < 0.3:
        arm.remove([face for island in arm.islands() if _is_wire(island) for face in island.faces])
    shards.append(_break_shade(arm, kept, rng))
    _pose_cup(arm, tipped)
    _bend(arm, lift)
    arm.move(at(*HUB, rz=azimuth))
    return _press_to_floor(arm)


def _loose_arm(lamp, number, shards, rng):
    """A snapped arm lying on its side, and the stub it left behind on the hub."""
    arm = _take_arm(lamp, number)
    arm.remove([face for island in arm.islands() if _is_wire(island) for face in island.faces])
    arm.slice(0, STUB_LENGTH)
    tube_faces = arm.within((-1.0, -1.0, -1.0), (STUB_LENGTH + 0.001, 1.0, 1.0))
    stub = arm.take(tube_faces)
    azimuth, lift = STUB_ARMS[number]
    _bend(stub, lift).move(at(*HUB, rz=azimuth))
    (x, y), yaw, roll, kept = LOOSE_ARMS[number]
    shards.append(_break_shade(arm, kept, rng))
    arm.turn(rx=roll).turn(rz=yaw).settle(x, y, -0.015)
    return stub, _press_to_floor(arm)


def _stem(lamp):
    """What is left after the arms: rose, rod, column and finial, laid over."""
    lamp.move(at(*HUB, rz=STEM_AZIMUTH) @ at(ry=90.0 - STEM_ELEVATION) @ at(0.0, 0.0, -HUB_HEIGHT))
    return _press_to_floor(lamp)


def _scatter(piece, mesh, rng):
    """Lays each face of the broken glass flat on the floor, strewn towards the side that hit."""
    piece.bm.normal_update()
    for face in list(piece.bm.faces):
        if rng.random() > 0.5 or face.calc_area() < 0.0004:
            piece.remove([face])
            continue
        centre = face.calc_center_median()
        flat = face.normal.rotation_difference(Vector((0.0, 0.0, 1.0))).to_matrix().to_4x4()
        spot = (SHARD_CENTRE[0] + rng.gauss(0.0, SHARD_SPREAD[0] / 2), SHARD_CENTRE[1] + rng.gauss(0.0, 0.08),
                rng.uniform(0.003, 0.012))
        piece.move(at(*spot, rz=rng.uniform(0.0, 360.0), rx=rng.uniform(-14.0, 14.0)) @ flat
                   @ Matrix.Translation(-centre), [face])
    piece.into(mesh)


def _link(mesh, centre, along, upright):
    """One chain link, flat or standing on edge, its long axis `along`."""
    across = Vector((0.0, 0.0, 1.0)) if upright else along.orthogonal().normalized()
    across = (across - along * across.dot(along)).normalized()
    ring = [centre + along * math.cos(math.tau * i / 10) * LINK_HALF[0]
            + across * math.sin(math.tau * i / 10) * LINK_HALF[1] for i in range(11)]
    tube(mesh, ring, LINK_WIRE, "Iron", 4)


def _chain(mesh):
    points = [Vector(point) for point in CHAIN_PATH]
    travelled, count = 0.0, 0
    for start, end in zip(points, points[1:]):
        length = (end - start).length
        while travelled < length:
            centre = start.lerp(end, travelled / length)
            _link(mesh, centre + Vector((0.0, 0.0, LINK_HALF[1] if count % 2 else LINK_WIRE)),
                  (end - start).normalized(), count % 2 == 1)
            travelled += LINK_PITCH
            count += 1
        travelled -= length


def _torn_plaster(mesh, rng):
    """The hook still at the chain's end, with the lump of ceiling it pulled out."""
    end = Vector(CHAIN_PATH[-1])
    lump(mesh, (end.x + 0.04, end.y + 0.02, 0.035), (0.24, 0.2, 0.08), "OldConcrete", rng, 0.24)
    lump(mesh, (end.x + 0.08, end.y - 0.01, 0.075), (0.13, 0.1, 0.05), "OldConcrete", rng, 0.3)
    bent_tube(mesh, [end, end + Vector((0.03, 0.01, 0.07)), end + Vector((0.07, 0.03, 0.09)),
                     end + Vector((0.07, 0.03, 0.045))], 0.009, "Iron", 0.025, 6)
    for _ in range(6):
        size = rng.uniform(0.02, 0.055)
        spot = (end.x + rng.uniform(-0.12, 0.17), end.y + rng.uniform(-0.13, 0.08), size * 0.2)
        lump(mesh, spot, (size, size * 0.8, size * 0.45), "OldConcrete", rng, 0.4)


def _flex(mesh):
    """The torn-out wire, trailing from the rose beside the chain."""
    bent_tube(mesh, [(-0.45, -0.17, 0.21), (-0.52, -0.29, 0.02), (-0.4, -0.34, 0.007), (-0.27, -0.27, 0.007),
                     (-0.2, -0.36, 0.007)], 0.006, "Iron", 0.07, 5)


def chandelier_fallen():
    lamp = scan("ChandelierFallen", "Chandelier_01", calmed(TARNISHED, 0.45), 0.5)
    lamp.reduce(LAMP_TRIANGLES)
    rng = random.Random("chandelier")
    mesh = new_mesh()
    broken, pieces = [], []
    for number in HELD_ARMS:
        pieces.append(_held_arm(lamp, number, broken, rng))
    for number in LOOSE_ARMS:
        pieces.extend(_loose_arm(lamp, number, broken, rng))
    pieces.append(_stem(lamp))
    for glass in broken:
        if glass is not None:
            _scatter(glass, mesh, rng)
    _chain(mesh)
    _torn_plaster(mesh, rng)
    _flex(mesh)
    return assemble(*pieces, mesh=mesh)
