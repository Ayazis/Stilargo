"""A ground-floor arcade: the arches (openings of kind "arcade", with rusticated stone piers) open into a vaulted
gallery running behind them, with a shopfront in its back wall behind every arch and a lantern hanging in each bay.
Lit only by what bounces in, the gallery reads as deep shade from the street, as real porticoes do."""
import math

from mathutils import Vector

from kit.mesh import Side
from kit.openings import Opening
from kit.shopfront import build_shopfront

PIER_DEPTH = 0.45  # the front wall's thickness at the arcade: how deep the arches' reveals are
VAULT_SEGMENTS = 8
VAULT_SPRING_ABOVE_ARCHES = 0.1
VAULT_RISE = 0.3
END_MARGIN = 0.45  # the gallery runs on past the outer arches by this much
SHOP = ((0.0, 2.6, 0.02), 1.5)
LANTERN_DROP = 0.55


def arcade_arch(s, spec, width):
    """An arch of the arcade at s: spec = (bottom, height to the spring, rise)."""
    arch = Opening(s, spec, width, "arcade")
    arch.reveal_depth = PIER_DEPTH
    return arch


def build_gallery(mesh, side, arches, extent):
    """The gallery behind `arches` on `side`: extent = (depth back from the front wall, the shops' names, one per
    arch)."""
    depth, shop_names = extent
    s0 = max(0.3, min(a.left for a in arches) - END_MARGIN)
    s1 = min(side.length - 0.3, max(a.right for a in arches) + END_MARGIN)
    spring = max(a.top for a in arches) + VAULT_SPRING_ABOVE_ARCHES
    build_pier_backs(mesh, side, arches, (s0, s1, spring))
    build_floor(mesh, side, arches, (s0, s1, depth))
    build_vault(mesh, side, (s0, s1), (spring, depth))
    back = Side(side.index, side.point(0.0, 0.0, -depth), side.along, side.outward, side.length)
    shops = []
    for arch, name in zip(arches, shop_names):
        (bottom, height, rise), width = SHOP
        shop = Opening(arch.s, (bottom, height, rise), width, "shop")
        shop.shop_name = name
        shop.has_awning = False
        shops.append(shop)
    build_back_wall(mesh, back, shops, (s0, s1, spring))
    for s, facing in ((s0, side.along), (s1, -side.along)):
        mesh.poly([side.point(s, 0.0, 0.0), side.point(s, 0.0, -depth), side.point(s, spring, -depth),
                   side.point(s, spring, 0.0)], "PlasterTrim", facing)
    for shop in shops:
        build_shopfront(mesh, back, shop)
    for arch in arches:
        build_hanging_lantern(mesh, side.point(arch.s, spring + VAULT_RISE, -(PIER_DEPTH + depth) / 2))


def notched_outline(openings, extent):
    """A wall's outline (s, h) from s0 to s1 up to `top`, notched round openings that stand on the ground."""
    s0, s1, top = extent
    outline = [(s0, 0.0)]
    for opening in sorted(openings, key=lambda o: o.s):
        outline.append((opening.left, 0.0))
        outline += [(s, h) for s, h, _ in opening.arc(opening.radius, 10)]
        outline.append((opening.right, 0.0))
    return outline + [(s1, 0.0), (s1, top), (s0, top)]


def build_pier_backs(mesh, side, arches, extent):
    """The back of the arcade's front wall, seen from inside the gallery through the other arches."""
    outline = notched_outline(arches, extent)
    mesh.fill([[side.point(s, h, -PIER_DEPTH) for s, h in outline]], "PlasterTrim", -side.outward)


def build_back_wall(mesh, back, shops, extent):
    outline = notched_outline(shops, extent)
    mesh.fill([[back.point(s, h, 0.0) for s, h in outline]], "PlasterTrim", back.outward)


def build_floor(mesh, side, arches, extent):
    """Stone paving through the arches and along the gallery."""
    s0, s1, depth = extent
    up = Vector((0, 0, 1))
    lift = 0.01
    mesh.poly([side.point(s, lift, d) for s, d in ((s0, -PIER_DEPTH), (s1, -PIER_DEPTH), (s1, -depth), (s0, -depth))],
              "Stone", up)
    for arch in arches:
        mesh.poly([side.point(s, lift, d) for s, d in ((arch.left, 0.0), (arch.right, 0.0), (arch.right, -PIER_DEPTH),
                                                       (arch.left, -PIER_DEPTH))], "Stone", up)


def build_vault(mesh, side, extent, section):
    """A shallow barrel vault along the gallery, springing from the front wall's back and the back wall."""
    s0, s1 = extent
    spring, depth = section
    front, back = -PIER_DEPTH, -depth
    middle = Vector((0, 0, -1))
    for k in range(VAULT_SEGMENTS):
        a0, a1 = math.pi * k / VAULT_SEGMENTS, math.pi * (k + 1) / VAULT_SEGMENTS
        d0, d1 = (front + back) / 2 + (front - back) / 2 * math.cos(a0), (front + back) / 2 + (front - back) / 2 * math.cos(a1)
        h0, h1 = spring + VAULT_RISE * math.sin(a0), spring + VAULT_RISE * math.sin(a1)
        mesh.poly([side.point(s0, h0, d0), side.point(s1, h0, d0), side.point(s1, h1, d1), side.point(s0, h1, d1)],
                  "PlasterTrim", middle)


def build_hanging_lantern(mesh, top):
    bottom = top - Vector((0, 0, LANTERN_DROP))
    mesh.cylinder(top, bottom, 0.012, "Iron", segments=6)
    mesh.box(bottom - Vector((0, 0, 0.12)), (0.18, 0.18, 0.24), "LampGlow")
    mesh.box(bottom - Vector((0, 0, 0.01)), (0.22, 0.22, 0.03), "Iron")
    mesh.box(bottom - Vector((0, 0, 0.25)), (0.2, 0.2, 0.03), "Iron")
