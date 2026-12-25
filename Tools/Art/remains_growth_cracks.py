"""Weeds that have pushed up through paving: moss and grass along an irregular net of joints, tufts and flat rosettes
where the joints meet, all thinning out towards the edges. No soil; the paving is at z = 0."""
import math
from typing import NamedTuple

from mathutils import Vector

from remains_growth_geometry import Growth, narrowed
from remains_growth_grass import clump

JOINT_PITCH = 0.4
ROW_SHARE = 0.87  # row spacing of a triangular lattice, in pitches
NODE_JITTER = 0.14
GAP_SHARE = 0.5  # chance that the outermost joints are bare in a place
NEIGHBOURS = ((1, 0), (0, 1), (-1, 1))


class Net(NamedTuple):
    half: tuple  # half width and half depth of the patch
    turn: float  # radians the lattice is turned
    squint: float  # how far the patch is skewed into a slant


def _nodes(plant, net):
    """The joint crossings: {(column, row): point}, a jittered triangular lattice."""
    rng = plant.rng
    rows = int(net.half[1] / (JOINT_PITCH * ROW_SHARE)) + 1
    columns = int(net.half[0] / JOINT_PITCH) + 2
    turn = math.cos(net.turn), math.sin(net.turn)
    nodes = {}
    for row in range(-rows, rows + 1):
        for column in range(-columns - rows, columns + rows + 1):
            x = (column + row / 2) * JOINT_PITCH + rng.uniform(-NODE_JITTER, NODE_JITTER)
            y = row * JOINT_PITCH * ROW_SHARE + rng.uniform(-NODE_JITTER, NODE_JITTER)
            point = Vector((x * turn[0] - y * turn[1], x * turn[1] + y * turn[0], 0.0))
            point.x += point.y * net.squint
            nodes[(column, row)] = point
    return nodes


def _fullness(net, point):
    """1 in the middle of the patch, falling to nothing on an ellipse round it."""
    x = (point.x - point.y * net.squint) / net.half[0]
    return max(0.0, 1.0 - (x * x + (point.y / net.half[1]) ** 2) ** 1.5 * 0.85)


def _seam(plant, start, end, fullness):
    """Overlapping pieces of mossy joint along one bent edge of the net."""
    rng = plant.rng
    across = Vector((start.y - end.y, end.x - start.x, 0.0)).normalized()
    middle = (start + end) / 2 + across * rng.uniform(-0.11, 0.11)
    for low, high in ((start, middle), (middle, end)):
        run = high - low
        yaw = math.atan2(run.y, run.x)
        for share in (0.2, 0.75):
            if rng.random() < GAP_SHARE * (1.0 - fullness):
                continue
            spot = low + run * share + Vector((0, 0, rng.uniform(0.004, 0.014)))
            size = (0.14 + 0.15 * fullness) * rng.uniform(0.75, 1.25)
            plant.flat("joint", spot, size, yaw=yaw + rng.uniform(-0.12, 0.12))
    if rng.random() < 0.75 * fullness:
        clump(plant, (middle.x, middle.y), 0.025, rng.uniform(0.06, 0.13), 5, ("turf", "turf", "grass_mixed"), 1.6)


def _tuft(plant, point, size):
    """A tuft that has had room: blades in a flat star below, standing ones above."""
    rng = plant.rng
    plant.flat("tuft_top", point + Vector((0, 0, 0.03)), size * 1.5, tilt=rng.uniform(-0.15, 0.15), cup=0.3)
    clump(plant, (point.x, point.y), size * 0.2, size, 11, ("turf", "grass_mixed", "grass_mixed", "grass_green"), 2.0)


def _rosette(plant, point, size):
    plant.flat("rosette", point + Vector((0, 0, 0.025)), size, tilt=plant.rng.uniform(-0.12, 0.12), cup=0.3)


def _meeting(plant, point, fullness):
    """What grows where joints meet: more and bigger in the middle of the patch."""
    rng = plant.rng
    plant.flat("moss_patch", point + Vector((0, 0, 0.008)), 0.12 + 0.14 * fullness)
    roll = rng.random()
    if roll < 0.55 * fullness + 0.05:
        _tuft(plant, point, (0.11 + 0.09 * fullness) * rng.uniform(0.8, 1.0))
    elif roll < fullness + 0.2:
        _rosette(plant, point, rng.uniform(0.19, 0.31))


def _spot(plant, net):
    """A random point of the patch."""
    x, y, _z = plant.in_disc(1.0)
    return Vector((x * net.half[0] + y * net.half[1] * net.squint, y * net.half[1], 0.0))


def _strays(plant, net, rosettes):
    """Rosettes rooted away from the crossings, so the net does not read as drawn with a ruler."""
    for _ in range(rosettes):
        _rosette(plant, _spot(plant, net), plant.rng.uniform(0.1, 0.19))


def _old_tufts(plant, net, count):
    """The oldest, biggest tufts near the middle, with last year's straw still on them."""
    rng = plant.rng
    for _ in range(count):
        point = _spot(plant, net) * 0.6
        _tuft(plant, point, rng.uniform(0.15, 0.19))
        clump(plant, (point.x, point.y), 0.05, rng.uniform(0.12, 0.18), 4, ("grass_straw",), 2.0)


def _litter(plant, net, leaves):
    rng = plant.rng
    for _ in range(leaves):
        spot = _spot(plant, net) + Vector((0, 0, rng.uniform(0.012, 0.025)))
        plant.flat(rng.choice(("dead_leaf_a", "dead_leaf_b")), spot, rng.uniform(0.06, 0.1),
                   tilt=rng.uniform(-0.3, 0.3))


def _paving_weeds(seed, net):
    plant = Growth(seed)
    nodes = _nodes(plant, net)
    met = set()
    for (column, row), start in nodes.items():
        for across, up in NEIGHBOURS:
            end = nodes.get((column + across, row + up))
            if end is None:
                continue
            fullness = _fullness(net, (start + end) / 2)
            if fullness > 0 and plant.rng.random() < 0.18 + 0.52 * fullness:
                _seam(plant, start, end, fullness)
                met.update(((column, row), (column + across, row + up)))
    for key in sorted(met):
        _meeting(plant, nodes[key], _fullness(net, nodes[key]))
    _strays(plant, net, 7)
    _old_tufts(plant, net, 4)
    _litter(plant, net, 22)
    return narrowed(plant.mesh, 1.0)


def crack_weeds_a():
    return _paving_weeds("paving a", Net((0.92, 0.7), 0.25, 0.0))


def crack_weeds_b():
    return _paving_weeds("paving b", Net((1.05, 0.56), -0.5, 0.45))


MODELS = {
    "CrackWeedsA": crack_weeds_a,
    "CrackWeedsB": crack_weeds_b,
}
