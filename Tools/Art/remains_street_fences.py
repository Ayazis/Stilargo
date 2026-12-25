"""Iron gates hanging and fallen, and chain link gone slack."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit.aged_scan import RUSTED_METAL, Scanned
from kit.foot_bank import foot_bank
from kit.props import at, lathe, new_mesh, tube
from kit.scan_props import bounds as piece_bounds, delete, loose_parts
from kit.swept_tube import bent_tube
from remains_street_moves import merge, rested, scan_mesh, subdivided

GATE_LEAF = ("large_iron_gate_left_door",)
GATE_WIDTH = 1.43
POST_RADIUS = 0.07
HINGE_HEIGHT = 2.1
BAR_HEIGHT, BAR_WIDTH = 1.0, 0.09
BARS_LOST = 0.35
WIRE_RADIUS = 0.0055
DIAMOND = 0.11
KNOT_RISE = 0.06
FENCE_HEIGHT = 1.8
FENCE_POSTS = (-2.0, 0.0, 2.0)
FENCE_POST_RADIUS = 0.03


def _broken_leaf(name, seed):
    """One gate leaf, upright with its foot centred on the origin, some of its bars gone."""
    leaf = scan_mesh(name, Scanned("large_iron_gate", RUSTED_METAL, damage=0.7, parts=GATE_LEAF))
    rng = random.Random(seed)
    bars = []
    for piece in loose_parts(leaf.bm):
        low, high = piece_bounds(piece)
        if high.z - low.z > BAR_HEIGHT and high.x - low.x < BAR_WIDTH and abs(low.x + high.x) < GATE_WIDTH * 0.8:
            bars.append(piece)
    lost = rng.sample(bars, round(len(bars) * BARS_LOST))
    print(f"GATE {name}: {len(bars)} bars, {len(lost)} gone")
    delete(leaf.bm, [vert for piece in lost for vert in piece])
    return leaf


def _gate_post(mesh, matrix):
    post = new_mesh()
    tube(post, [(0, 0, -0.2), (0, 0, 2.55)], POST_RADIUS, "RustedMetal", sides=4)
    lathe(post, [(0.0, 2.55), (0.095, 2.55), (0.095, 2.6), (0.045, 2.63), (0.085, 2.71), (0.06, 2.78), (0.0, 2.82)],
          "RustedMetal", sides=14)
    merge(mesh, post, matrix)


def hanging_gate():
    """One leaf left on its top hinge, its free end dropped into the soil; the other leaf is long gone."""
    leaf = _broken_leaf("GateHanging", "hanging")
    mesh = new_mesh()
    # Turned about the top hinge until the free end rests on the ground, and swung half open.
    hinge = Matrix.Translation((-GATE_WIDTH + 0.06, 0.0, HINGE_HEIGHT))
    place = hinge @ at(rz=-34) @ at(ry=13, rx=5) @ Matrix.Translation((GATE_WIDTH / 2, 0.0, -HINGE_HEIGHT))
    merge(mesh, leaf, place)
    _gate_post(mesh, at(x=-GATE_WIDTH - 0.03, rz=45))
    _gate_post(mesh, at(x=GATE_WIDTH + 0.03, rx=5, ry=8, rz=45))
    for index, x in enumerate((-GATE_WIDTH, GATE_WIDTH)):
        foot_bank(mesh, (0.14, 0.14), f"gate post {index}", reach=0.25, height=0.1, centre=(x, 0.0))
    foot_bank(mesh, (0.45, 0.1), "gate tip", reach=0.2, height=0.07, centre=(-0.65, -0.55))
    return mesh


def fallen_gate():
    leaf = _broken_leaf("GateFallen", "fallen")
    subdivided(leaf, 0.35, rounds=2)
    leaf.bm.transform(at(rx=-90) @ Matrix.Translation((0, 0, -1.45)))
    for vert in leaf.bm.verts:
        kink = max(0.0, vert.co.y - 0.35)
        vert.co.z += kink * kink * 0.3 + noise.noise(vert.co * 1.3) * 0.05
    rested(leaf, 0.025)
    mesh = new_mesh()
    merge(mesh, leaf, at(rz=14))
    for index, (x, y) in enumerate(((-0.4, -0.9), (0.45, -0.4), (-0.15, 0.25), (0.3, -1.25), (-0.65, 0.05))):
        foot_bank(mesh, (0.22, 0.18), f"through {index}", reach=0.14, height=0.04, centre=(x, y), tufts=7)
    return mesh


# ---------------------------------------------------------------- chain link

def _wire(mesh, surface, column, keep):
    """One upright zig-zag wire of the mesh; `keep(u, v)` cuts it where the fence is torn."""
    path = []
    rows = round(FENCE_HEIGHT / KNOT_RISE)
    for row in range(rows + 1):
        u = column * DIAMOND + DIAMOND / 2 * (1 if (row + column) % 2 else -1)
        v = row * KNOT_RISE
        if keep(u, v):
            path.append(surface(u, v))
            continue
        _run(mesh, path)
        path = []
    _run(mesh, path)


def _run(mesh, path):
    if len(path) > 1:
        tube(mesh, path, WIRE_RADIUS, "RustedMetal", sides=3)


def _netting(mesh, surface, keep):
    left, right = FENCE_POSTS[0], FENCE_POSTS[-1]
    for column in range(round(left / DIAMOND) + 1, round(right / DIAMOND)):
        _wire(mesh, surface, column, keep)


def _torn(u, v, hole, radii):
    ragged = 1.0 + 0.5 * noise.noise(Vector((u * 7.0, v * 7.0, 0.0)))
    return math.hypot((u - hole[0]) / radii[0], (v - hole[1]) / radii[1]) < ragged


def sagging_fence():
    """The middle post pushed over, the netting bellied, slack at the top and torn low down."""
    lean = 0.32

    def surface(u, v):
        bay = abs(u) / 2.0
        share = v / FENCE_HEIGHT
        belly = math.sin(math.pi * min(bay, 1.0))
        back = lean * share * (1.0 - min(bay, 1.0)) - 0.2 * belly * math.sin(math.pi * share)
        droop = 0.34 * belly * share ** 3 if u > 0 else 0.1 * belly * share ** 2
        return Vector((u, back + 0.02 * noise.noise(Vector((u * 3, v * 3, 1.0))), max(0.015, v - droop)))

    mesh = new_mesh()
    _netting(mesh, surface, lambda u, v: not _torn(u, v, (1.15, 0.25), (0.55, 0.6)))
    for x in FENCE_POSTS:
        top = lean if x == 0.0 else 0.0
        bent_tube(mesh, [(x, 0, -0.2), (x, top, FENCE_HEIGHT + 0.08)], FENCE_POST_RADIUS, "RustedMetal")
        foot_bank(mesh, (0.08, 0.08), f"fence {x}", reach=0.18, height=0.07, centre=(x, 0.0))
    bent_tube(mesh, [surface(-2.0, 1.8), surface(-1.0, 1.8), surface(0.0, 1.8)], 0.02, "RustedMetal")
    bent_tube(mesh, [(0.0, lean, 1.8), (0.7, 0.1, 1.15), (1.75, -0.22, 0.07)], 0.02, "RustedMetal")
    foot_bank(mesh, (1.3, 0.12), "fence line", reach=0.16, height=0.05, centre=(-1.0, -0.05), tufts=16)
    return mesh


def flattened_fence():
    """Driven down: the netting lies rumpled on the ground, posts folded over at the foot."""
    def surface(u, v):
        away = 0.93 * v + 0.12 * noise.noise(Vector((u * 1.1, v * 1.1, 2.0))) * v
        hump = abs(noise.noise(Vector((u * 2.2, v * 2.2, 4.0)))) * 0.16
        lift = 0.3 * max(0.0, 1.0 - v / 0.45) if u > 0.6 else 0.0
        return Vector((u, -away + 0.8, 0.012 + hump * min(1.0, v * 2.0) + lift))

    mesh = new_mesh()
    _netting(mesh, surface, lambda u, v: not _torn(u, v, (-0.7, 1.35), (0.5, 0.4)))
    for x, twist in zip(FENCE_POSTS, (4.0, -9.0, 0.0)):
        drift = math.tan(math.radians(twist))
        if x < FENCE_POSTS[-1]:
            bent_tube(mesh, [(x, 0.8, -0.15), (x, 0.78, 0.1), (x + drift, -0.95, 0.06)], FENCE_POST_RADIUS,
                      "RustedMetal")
        else:
            bent_tube(mesh, [(x, 0.8, -0.15), (x, 0.74, 0.62), (x + 0.1, 0.35, 0.75)], FENCE_POST_RADIUS,
                      "RustedMetal")
        foot_bank(mesh, (0.1, 0.1), f"flat {x}", reach=0.2, height=0.08, centre=(x, 0.8))
    for index, (x, y) in enumerate(((-1.3, -0.3), (-0.3, -0.7), (0.4, 0.2), (1.3, -0.5))):
        foot_bank(mesh, (0.3, 0.25), f"weeds {index}", reach=0.18, height=0.05, centre=(x, y), tufts=9)
    return mesh
