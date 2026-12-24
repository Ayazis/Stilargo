"""Gear left behind: a coil of rope and a slumped canvas pack."""
import math

from mathutils import Matrix, Vector, noise

from kit.props import at, box, new_mesh, sheet, tube
from kit.swept_tube import bent_tube
from remains_rooms_moulding import disc, oval, skin
from remains_rooms_sheets import plain_sheet

ROPE_RADIUS = 0.018


def rope_coil():
    mesh = new_mesh()
    rope = plain_sheet("OldRope", (0.36, 0.30, 0.20), 0.05, texture_set="hessian_230", dirt_share=0.2)
    turns, per_turn = 9, 40
    points = []
    for k in range(turns * per_turn + 1):
        turn = k / per_turn
        angle = math.tau * turn
        wander = noise.noise(Vector((turn * 1.7, 0.0, 0.0))), noise.noise(Vector((turn * 1.3, 5.0, 0.0)))
        radius = 0.2 + 0.045 * math.sin(turn * 2.4) + 0.03 * wander[0]
        height = ROPE_RADIUS + min(turn * 0.014, 0.1) + 0.012 * wander[1]
        points.append(Vector((math.cos(angle) * radius + 0.02 * wander[1], math.sin(angle) * radius,
                              max(ROPE_RADIUS, height))))
    last = points[-1]
    tail = [last + Vector(offset) for offset in ((-0.08, 0.1, -0.02), (-0.24, 0.06, -0.08), (-0.34, -0.1, -0.1),
                                                 (-0.3, -0.3, -0.1))]
    tail = [Vector((p.x, p.y, max(ROPE_RADIUS, p.z))) for p in tail]
    tube(mesh, points + tail, ROPE_RADIUS, rope, sides=7)
    for k in range(6):
        end = tail[-1]
        tube(mesh, [end, end + Vector((0.02 + k * 0.008, -0.05 - 0.006 * k, -0.01))], 0.004, rope, sides=4)
    return mesh


def _bulge(ring, seed, amount):
    offset = Vector((seed, 0.0, 0.0))
    return [p + Vector((p.x, p.y, 0.0)).normalized() * noise.noise(p * 9.0 + offset) * amount for p in ring]


def _soft_body(mesh, slot, levels, seed, matrix=None):
    """A stuffed bag: levels of (height, width, depth, lean towards the back)."""
    rings = [_bulge(oval(w, d, z, (0.0, lean), power=3.2, count=36), seed, 0.022) for z, w, d, lean in levels]
    skin(mesh, rings, slot, matrix)


def _strap(mesh, path, slot):
    bent_tube(mesh, path, 0.014, slot, bend_radius=0.05, sides=6)


def backpack_old():
    mesh = new_mesh()
    canvas = plain_sheet("PackCanvas", (0.22, 0.23, 0.14), 0.05, texture_set="hessian_230", dirt_share=0.55)
    leather = plain_sheet("PackLeather", (0.17, 0.10, 0.055), 0.25, dirt_share=0.45)
    lean = at(rx=-9.0, ry=4.0)
    _soft_body(mesh, canvas, ((0.012, 0.3, 0.17, 0.0), (0.07, 0.4, 0.26, 0.0), (0.2, 0.39, 0.25, 0.008),
                              (0.33, 0.34, 0.2, 0.025), (0.43, 0.3, 0.16, 0.045), (0.47, 0.18, 0.08, 0.05)), 3, lean)
    _soft_body(mesh, canvas, ((0.05, 0.22, 0.06, -0.15), (0.09, 0.27, 0.1, -0.15), (0.2, 0.25, 0.085, -0.145),
                              (0.235, 0.19, 0.04, -0.135)), 8, lean)

    def flap(u, v):
        x = (u - 0.5) * 0.32 * (1.0 - 0.15 * v)
        angle = v * math.pi * 0.8
        y = 0.06 - math.sin(angle) * 0.15 - max(0.0, v - 0.6) * 0.07
        z = 0.4 + math.cos(angle * 0.9) * 0.085 - max(0.0, v - 0.55) * 0.12
        return lean @ Vector((x, y + 0.012 * noise.noise(Vector((u * 5, v * 5, 1))), z))

    sheet(mesh, (16, 20), flap, lambda u, v: True, 0.014, canvas, (0.32, 0.36), stray=0.1)
    for x in (-0.09, 0.09):
        _strap(mesh, [lean @ Vector(p) for p in ((x, -0.09, 0.4), (x, -0.17, 0.31), (x, -0.2, 0.2),
                                                 (x, -0.19, 0.09))], leather)
        box(mesh, (0.045, 0.012, 0.035), "RustedMetal", lean @ at(x, -0.205, 0.215))
    for x, sway in ((-0.14, -0.26), (0.14, 0.3)):
        _strap(mesh, [(x, 0.13, 0.4), (x * 1.2, 0.2, 0.2), (sway, 0.24, 0.016), (sway * 1.5, 0.08, 0.014)], leather)
    disc(mesh, (0.0, -0.205, 0.13), (0.0, -1.0, 0.0), 0.016, 0.006, "RustedMetal", 10)
    for x in (-0.215, 0.215):
        _soft_body(mesh, canvas, ((0.04, 0.05, 0.09, 0.0), (0.09, 0.09, 0.15, 0.0), (0.18, 0.08, 0.13, 0.0),
                                  (0.21, 0.04, 0.07, 0.0)), 13, lean @ Matrix.Translation((x, 0.0, 0.0)))
    return mesh


MODELS = {"RopeCoil": rope_coil, "BackpackOld": backpack_old}
