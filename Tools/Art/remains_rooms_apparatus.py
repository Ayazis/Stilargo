"""Household and pharmacy apparatus no scan exists of: telephone, valve radio, sewing machine, balance."""
import math

from mathutils import Matrix, Vector

from kit.props import at, box, lathe, move_since, new_mesh, rod, tube
from kit.swept_tube import bent_tube, sagging
from remains_base_parts import vert_count
from remains_rooms_moulding import disc, facing, oval, ring_path, skin
from remains_rooms_sheets import plain_sheet

RUSTY = "RustedMetal"


def _bakelite():
    return plain_sheet("Bakelite", (0.045, 0.038, 0.032), 0.55, dirt=(0.16, 0.14, 0.11), dirt_share=0.35)


def _ivory():
    return plain_sheet("DialIvory", (0.55, 0.50, 0.38), 0.3, dirt_share=0.5)


def _brass():
    return plain_sheet("TarnishedBrass", (0.30, 0.22, 0.09), 0.45, metallic=0.85, dirt=(0.09, 0.11, 0.08),
                       dirt_share=0.55)


def _veneer():
    return plain_sheet("RadioVeneer", (0.17, 0.095, 0.05), 0.35, texture_set="grey_boards", dirt_share=0.15)


# ---------------------------------------------------------------- telephone

def _telephone_body(mesh, slot):
    levels = ((0.0, 0.215, 0.195, 0.0), (0.008, 0.228, 0.208, 0.0), (0.035, 0.215, 0.19, 0.004),
              (0.07, 0.168, 0.15, 0.016), (0.1, 0.135, 0.105, 0.035), (0.114, 0.12, 0.08, 0.04))
    skin(mesh, [oval(w, d, z, (0.0, y), power=3.4, count=40) for z, w, d, y in levels], slot)
    for side in (-1.0, 1.0):
        horn = [oval(w, 0.055, z, (side * 0.062, 0.042), power=3.0, count=16)
                for z, w in ((0.108, 0.034), (0.14, 0.028), (0.147, 0.022))]
        skin(mesh, horn, slot)
        tube(mesh, [(side * 0.062, 0.018, 0.145), (side * 0.062, 0.018, 0.16)], 0.008, slot, sides=8)


def _dial(mesh, slot):
    centre, normal = Vector((0.0, -0.052, 0.072)), Vector((0.0, -0.68, 0.73)).normalized()
    place = facing(centre, normal)
    disc(mesh, centre, normal, 0.054, 0.012, _ivory())
    disc(mesh, centre + normal * 0.012, normal, 0.047, 0.007, slot)
    for k in range(10):
        angle = math.radians(20 + k * 29)
        hole = place @ Vector((math.cos(angle) * 0.033, math.sin(angle) * 0.033, 0.0185))
        disc(mesh, hole, normal, 0.0082, 0.0022, _ivory(), 10)
    disc(mesh, centre + normal * 0.019, normal, 0.016, 0.004, _ivory(), 16)


def _handset(mesh, slot):
    """Off the hook, lying on its back beside the set."""
    start = vert_count(mesh)
    span = [(-0.1, 0.0, 0.032), (-0.07, 0.0, 0.052), (0.0, 0.0, 0.058), (0.07, 0.0, 0.052), (0.1, 0.0, 0.032)]
    bent_tube(mesh, span, 0.0165, slot, bend_radius=0.04, sides=12)
    for x in (-0.103, 0.103):
        lathe(mesh, [(0.0, 0.0), (0.03, 0.0), (0.036, 0.008), (0.031, 0.022), (0.018, 0.036), (0.0, 0.038)], slot,
              at(x, 0.0, 0.0), 24)
    move_since(mesh, start, at(-0.2, -0.07, 0.0, rz=62.0))


def _cord(mesh, slot, start, end):
    """The curled lead: a helix wound round a slack path along the floor."""
    start, end = Vector(start), Vector(end)
    knee = Vector(((start.x + end.x) / 2 - 0.06, max(start.y, end.y) + 0.07, 0.014))
    steps, turns = 420, 46
    points = []
    for k in range(steps + 1):
        share = k / steps
        path = start.lerp(knee, share).lerp(knee.lerp(end, share), share)
        along = (knee - start).lerp(end - knee, share).normalized()
        side = along.cross(Vector((0.0, 0.0, 1.0))).normalized()
        angle = math.tau * turns * share
        offset = (side * math.cos(angle) + Vector((0.0, 0.0, 1.0)) * math.sin(angle)) * 0.011
        points.append(path + offset)
    tube(mesh, points, 0.0028, slot, sides=5)


def telephone_rotary():
    mesh = new_mesh()
    slot = _bakelite()
    _telephone_body(mesh, slot)
    _dial(mesh, slot)
    _handset(mesh, slot)
    _cord(mesh, slot, (-0.09, 0.07, 0.02), (-0.246, -0.158, 0.03))
    return mesh


# ---------------------------------------------------------------- valve radio

def _arch(width, height, shoulder, y, count=12):
    """The outline of a tabletop set seen from the front: upright sides under a flat round arch."""
    half = width / 2
    points = [Vector((-half, y, 0.0)), Vector((half, y, 0.0)), Vector((half, y, shoulder * 0.5))]
    for k in range(count + 1):
        angle = math.pi * k / count
        c, s = math.cos(angle), math.sin(angle)
        points.append(Vector((math.copysign(abs(c) ** 0.6, c) * half, y,
                              shoulder + (height - shoulder) * abs(s) ** 0.75)))
    points.append(Vector((-half, y, shoulder * 0.5)))
    return points


def _radio_case(mesh, slot):
    skin(mesh, [_arch(0.44, 0.33, 0.2, -0.095), _arch(0.47, 0.345, 0.205, -0.08),
                _arch(0.47, 0.345, 0.205, 0.085), _arch(0.43, 0.32, 0.2, 0.105)], slot, at(z=0.018))
    for x in (-0.18, 0.18):
        for y in (-0.06, 0.07):
            lathe(mesh, [(0.0, 0.0), (0.018, 0.0), (0.026, 0.02), (0.0, 0.022)], slot, at(x, y, 0.0), 12)


def _radio_grille(mesh, veneer):
    cloth = plain_sheet("GrilleCloth", (0.34, 0.28, 0.17), 0.08, texture_set="hessian_230", dirt_share=0.55)
    skin(mesh, [_arch(0.34, 0.15, 0.08, -0.095), _arch(0.34, 0.15, 0.08, -0.101)], cloth, at(z=0.155),
         caps=(False, True))
    for x, top in ((-0.09, 0.27), (-0.03, 0.29), (0.03, 0.29), (0.09, 0.27)):
        box(mesh, (0.014, 0.01, top - 0.155), veneer, at(x, -0.104, (top + 0.155) / 2))
    bent_tube(mesh, [(-0.178, -0.1, 0.153), (-0.175, -0.1, 0.27), (-0.08, -0.1, 0.313), (0.08, -0.1, 0.313),
                     (0.175, -0.1, 0.27), (0.178, -0.1, 0.153), (-0.178, -0.1, 0.153)], 0.008, veneer,
              bend_radius=0.03, sides=8)


def _radio_controls(mesh):
    front = (0.0, -1.0, 0.0)
    centre = Vector((0.0, -0.095, 0.092))
    disc(mesh, centre, front, 0.056, 0.008, _ivory(), 32)
    tube(mesh, ring_path(centre + Vector((0.0, -0.01, 0.0)), front, 0.058), 0.006, _brass(), 8, closed=True)
    for k in range(9):
        angle = math.radians(20 + k * 17.5)
        mark = centre + Vector((math.cos(angle) * 0.043, -0.0085, math.sin(angle) * 0.043))
        box(mesh, (0.003, 0.002, 0.008), _bakelite(), Matrix.Translation(mark)
            @ Matrix.Rotation(math.pi / 2 - angle, 4, "Y"))
    rod(mesh, centre + Vector((0.0, -0.01, 0.0)), centre + Vector((-0.022, -0.01, 0.04)), 0.0022, RUSTY, 6)
    for x in (-0.135, 0.135):
        knob = Vector((x, -0.095, 0.07))
        disc(mesh, knob, front, 0.028, 0.008, _brass())
        disc(mesh, knob + Vector((0.0, -0.008, 0.0)), front, 0.021, 0.024, _bakelite())


def radio_valve():
    mesh = new_mesh()
    veneer = _veneer()
    _radio_case(mesh, veneer)
    _radio_grille(mesh, veneer)
    _radio_controls(mesh)
    bent_tube(mesh, sagging((0.1, 0.106, 0.06), (0.36, 0.14, 0.008), 0.02), 0.005, "PerishedRubber", sides=6)
    return mesh


# ---------------------------------------------------------------- sewing machine

def _upright(levels, slot, mesh, centre_x):
    skin(mesh, [oval(w, d, z, (centre_x, 0.0), power=2.6, count=24) for z, w, d in levels], slot)


def _arm(mesh, slot):
    """The swan neck: a fat cast arm from the pillar over to the needle head."""
    path = ((0.135, 0.245, 0.052), (0.1, 0.285, 0.046), (0.04, 0.3, 0.036), (-0.05, 0.3, 0.033),
            (-0.11, 0.285, 0.04))
    rings = []
    for x, z, r in path:
        rings.append([Vector((x, math.cos(math.tau * k / 20) * r * 0.85, z + math.sin(math.tau * k / 20) * r))
                      for k in range(20)])
    skin(mesh, list(reversed(rings)), slot)


def _handwheel(mesh, slot):
    hub = Vector((0.2, 0.0, 0.255))
    rim = ring_path(hub, (1.0, 0.0, 0.0), 0.062)
    tube(mesh, rim, 0.011, slot, 10, closed=True)
    for k in range(0, 24, 4):
        rod(mesh, hub, rim[k], 0.006, slot, 8)
    disc(mesh, Vector((0.155, 0.0, 0.255)), (1.0, 0.0, 0.0), 0.02, 0.05, RUSTY)


def sewing_machine():
    mesh = new_mesh()
    black = plain_sheet("JapanBlack", (0.038, 0.034, 0.03), 0.45, dirt=(0.20, 0.12, 0.06), dirt_share=0.45,
                        chips=((0.14, 0.085, 0.05), 0.1))
    wood = plain_sheet("SewingWood", (0.22, 0.14, 0.08), 0.2, texture_set="grey_boards")
    skin(mesh, [oval(w, d, z, power=7.0) for z, w, d in ((0.0, 0.5, 0.23), (0.05, 0.5, 0.23), (0.058, 0.48, 0.21))],
         wood)
    skin(mesh, [oval(w, d, z, (-0.01, 0.0), power=5.0) for z, w, d in ((0.058, 0.4, 0.17), (0.082, 0.4, 0.17),
                                                                       (0.09, 0.38, 0.15))], black)
    _upright(((0.09, 0.12, 0.11), (0.11, 0.092, 0.088), (0.23, 0.082, 0.08), (0.3, 0.09, 0.088),
              (0.315, 0.06, 0.06)), black, mesh, 0.13)
    _arm(mesh, black)
    _upright(((0.165, 0.042, 0.05), (0.19, 0.066, 0.07), (0.3, 0.076, 0.078), (0.33, 0.055, 0.058)), black, mesh,
             -0.125)
    for x, low, radius in ((-0.13, 0.092, 0.006), (-0.11, 0.105, 0.008)):
        rod(mesh, (x, 0.0, low), (x, 0.0, 0.17), radius, RUSTY, 8)
    box(mesh, (0.045, 0.028, 0.008), _brass(), at(-0.135, 0.0, 0.096))
    _handwheel(mesh, black)
    rod(mesh, (0.02, 0.0, 0.33), (0.02, 0.0, 0.39), 0.004, RUSTY, 6)
    lathe(mesh, [(0.0, 0.0), (0.018, 0.0), (0.018, 0.006), (0.009, 0.008), (0.009, 0.04), (0.018, 0.042),
                 (0.018, 0.048), (0.0, 0.048)], wood, at(0.02, 0.0, 0.335), 16)
    return mesh


# ---------------------------------------------------------------- pharmacy balance

PAN_PROFILE = ((0.0, 0.0), (0.055, 0.0), (0.085, 0.014), (0.092, 0.024), (0.086, 0.024), (0.078, 0.017),
               (0.05, 0.006), (0.0, 0.006))


def _hanging_pan(mesh, brass, tip, drop):
    foot = Vector((tip.x, tip.y, tip.z - drop))
    lathe(mesh, PAN_PROFILE, brass, Matrix.Translation(foot), 32)
    for k in range(3):
        angle = math.tau * k / 3 + 0.5
        rim = foot + Vector((math.cos(angle) * 0.086, math.sin(angle) * 0.086, 0.022))
        rod(mesh, tip, rim, 0.0022, brass, 5)


def pharmacy_scales():
    mesh = new_mesh()
    brass = _brass()
    plinth = plain_sheet("ScalePlinth", (0.13, 0.075, 0.045), 0.3, texture_set="grey_boards")
    skin(mesh, [oval(w, d, z, power=8.0) for z, w, d in ((0.0, 0.46, 0.17), (0.035, 0.46, 0.17),
                                                         (0.05, 0.43, 0.14))], plinth)
    lathe(mesh, [(0.0, 0.0), (0.05, 0.0), (0.05, 0.012), (0.022, 0.03), (0.014, 0.1), (0.02, 0.13), (0.01, 0.17),
                 (0.012, 0.34), (0.022, 0.355), (0.0, 0.37)], brass, at(z=0.05), 24)
    left, right = Vector((-0.2, 0.0, 0.362)), Vector((0.2, 0.0, 0.438))
    bent_tube(mesh, [left, Vector((0.0, 0.0, 0.405)), right], 0.007, brass, sides=8)
    rod(mesh, (0.0, -0.014, 0.4), (0.03, -0.014, 0.28), 0.003, RUSTY, 5)
    for tip, drop in ((left, 0.25), (right, 0.23)):
        disc(mesh, tip, (0.0, -1.0, 0.0), 0.012, 0.01, brass, 12)
        _hanging_pan(mesh, brass, tip, drop)
    for x, y, size in ((-0.06, -0.055, 1.0), (-0.015, -0.06, 0.75), (0.02, -0.055, 0.55), (0.1, -0.14, 0.9)):
        base = 0.05 if y > -0.1 else 0.0
        lathe(mesh, [(0.0, 0.0), (0.022, 0.0), (0.022, 0.03), (0.008, 0.036), (0.006, 0.044), (0.011, 0.052),
                     (0.0, 0.054)], brass, at(x, y, base) @ Matrix.Scale(size, 4), 16)
    return mesh


MODELS = {
    "TelephoneRotary": telephone_rotary,
    "RadioValve": radio_valve,
    "SewingMachineRusted": sewing_machine,
    "PharmacyScales": pharmacy_scales,
}
