"""A shopfront in a ground-floor opening: painted pilasters and a fascia with the shop's name in raised letters, a
display window over a panelled stall riser with goods on shelves behind the glass, a glazed shop door, and a striped
canvas awning on iron arms."""
from mathutils import Vector

from kit import state
from kit.state import Ledge

PILASTER = (0.18, 0.12)  # width, proud
FASCIA = (0.5, 0.16)  # height, proud
FASCIA_CAP = (0.06, 0.22)
SIGN_LETTER_SIZE = 0.26
STALL_RISER = 0.55
GLASS_SET_BACK = 0.08
FRAME_BAR = 0.05
MULLION_SPACING = 0.6
TRANSOM = 2.1
SHOP_DOOR_WIDTH = 0.9
DISPLAY_DEPTH = 0.9  # the display behind the glass, back to a dark wall
SHELF_HEIGHTS = (0.95, 1.45)
SHELF_DEPTH = 0.3
GOODS_PER_METRE = 7
GOODS = ("BoxWood", "Terracotta", "CanvasA", "Wood")
AWNING_REACH = 1.3
AWNING_DROP = 0.55
AWNING_STRIPE = 0.25
AWNING_VALANCE = 0.2
AWNING_THICKNESS = 0.012


def build_shopfront(mesh, side, opening):
    """The whole shopfront for `opening` (kind "shop"); opening.shop_name, if any, goes on the fascia."""
    build_frame(mesh, side, opening)
    door_left = opening.right - SHOP_DOOR_WIDTH
    build_display(mesh, side, opening, door_left - FRAME_BAR)
    build_shop_door(mesh, side, (door_left, opening.right), opening.top)
    if opening.has_awning:
        build_awning(mesh, side, opening)


def build_frame(mesh, side, opening):
    width, proud = PILASTER
    top = opening.top
    for s in (opening.left - width / 2, opening.right + width / 2):
        side.box(mesh, s, (top + FASCIA[0]) / 2, proud / 2, (width, top + FASCIA[0], proud), "ShopPaint")
        side.box(mesh, s, 0.15, proud / 2 + 0.01, (width + 0.04, 0.3, proud + 0.02), "Stone")
    length = opening.width + 2 * width + 0.1
    height, fascia_proud = FASCIA
    side.box(mesh, opening.s, top + height / 2, fascia_proud / 2, (length, height, fascia_proud), "ShopPaint")
    cap_height, cap_proud = FASCIA_CAP
    side.box(mesh, opening.s, top + height + cap_height / 2, cap_proud / 2, (length + 0.08, cap_height, cap_proud), "Stone")
    state.ledges.append(Ledge(side.index, (opening.s - length / 2, opening.s + length / 2), top + height))
    if opening.shop_name:
        state.lettering.append((opening.shop_name, side.point(opening.s, top + height / 2, fascia_proud + 0.003),
                                side.outward, SIGN_LETTER_SIZE))


def build_display(mesh, side, opening, right):
    """Stall riser, glazing in a painted frame, and the display behind it."""
    left, top = opening.left, opening.top
    back = -DISPLAY_DEPTH
    glass_d = -GLASS_SET_BACK
    side.box(mesh, (left + right) / 2, STALL_RISER / 2, glass_d / 2, (right - left, STALL_RISER, -glass_d), "ShopPaint")
    side.box(mesh, (left + right) / 2, STALL_RISER + 0.025, glass_d / 2 + 0.02, (right - left, 0.05, -glass_d + 0.06), "Wood")
    bottom = STALL_RISER + 0.05
    for h in (bottom + FRAME_BAR / 2, TRANSOM, top - FRAME_BAR / 2):
        side.box(mesh, (left + right) / 2, h, glass_d + 0.02, (right - left, FRAME_BAR, 0.05), "ShopPaint")
    bays = max(1, round((right - left) / MULLION_SPACING))
    for k in range(bays + 1):
        s = left + (right - left) * k / bays
        side.box(mesh, s, (bottom + top) / 2, glass_d + 0.02, (FRAME_BAR, top - bottom, 0.05), "ShopPaint")
    mesh.poly([side.point(s, h, glass_d) for s, h in ((left, bottom), (right, bottom), (right, top), (left, top))],
              "Glass", side.outward)
    mesh.poly([side.point(s, h, back) for s, h in ((left, 0.0), (right, 0.0), (right, top), (left, top))],
              "Interior", side.outward)
    for s, facing in ((left, side.along), (right, -side.along)):
        mesh.poly([side.point(s, 0.0, 0.0), side.point(s, 0.0, back), side.point(s, top, back), side.point(s, top, 0.0)],
                  "Interior", facing)
    mesh.poly([side.point(s, bottom, d) for s, d in ((left, glass_d), (right, glass_d), (right, back), (left, back))],
              "Wood", Vector((0, 0, 1)))
    build_goods(mesh, side, (left, right), back)


def build_goods(mesh, side, extent, back):
    """Shelves on the display's back wall, stocked with crates, pots and bolts of cloth."""
    left, right = extent
    rng = state.rng
    for h in SHELF_HEIGHTS:
        side.box(mesh, (left + right) / 2, h, back + SHELF_DEPTH / 2, (right - left - 0.1, 0.03, SHELF_DEPTH), "Wood")
        count = int((right - left) * GOODS_PER_METRE)
        for k in range(count):
            if rng.random() < 0.25:
                continue
            size = (rng.uniform(0.08, 0.16), rng.uniform(0.08, 0.2), rng.uniform(0.1, 0.22))
            s = left + 0.1 + (right - left - 0.2) * (k + 0.5) / count
            side.box(mesh, s, h + 0.015 + size[1] / 2, back + 0.05 + size[2] / 2, size, rng.choice(GOODS))


def build_shop_door(mesh, side, extent, top):
    """A panelled door with a glazed upper half, under a glazed transom, set back like the glass."""
    left, right = extent
    d = -GLASS_SET_BACK
    mid = (left + right) / 2
    side.box(mesh, mid, 0.5, d, (right - left - 0.06, 1.0, 0.05), "ShopPaint")
    for h in (1.0, TRANSOM - 0.03):
        side.box(mesh, mid, h, d + 0.01, (right - left - 0.06, 0.07, 0.06), "ShopPaint")
    for s in (left + 0.06, right - 0.06):
        side.box(mesh, s, top / 2, d + 0.01, (0.09, top, 0.06), "ShopPaint")
    mesh.poly([side.point(s, h, d) for s, h in ((left, 1.0), (right, 1.0), (right, top), (left, top))], "Glass",
              side.outward)
    mesh.poly([side.point(s, h, -DISPLAY_DEPTH) for s, h in ((left, 0.0), (right, 0.0), (right, top), (left, top))],
              "Interior", side.outward)
    side.box(mesh, mid + 0.3, 1.05, d + 0.05, (0.12, 0.025, 0.03), "Iron")


def build_awning(mesh, side, opening):
    """Striped canvas sloping out from under the fascia, with a valance hanging off its front edge."""
    top = opening.top
    s0, s1 = opening.left - 0.05, opening.right + 0.05
    stripes = max(2, round((s1 - s0) / AWNING_STRIPE))
    for k in range(stripes):
        a, b = s0 + (s1 - s0) * k / stripes, s0 + (s1 - s0) * (k + 1) / stripes
        material = "CanvasA" if k % 2 == 0 else "CanvasB"
        slope = [side.point(a, top, 0.02), side.point(b, top, 0.02), side.point(b, top - AWNING_DROP, AWNING_REACH),
                 side.point(a, top - AWNING_DROP, AWNING_REACH)]
        mesh.hexahedron(slope, [p - Vector((0, 0, AWNING_THICKNESS)) for p in slope], material)
        edge = top - AWNING_DROP
        side.box(mesh, (a + b) / 2, edge - AWNING_VALANCE / 2, AWNING_REACH, (b - a, AWNING_VALANCE, AWNING_THICKNESS),
                 material)
    for s in (s0 + 0.05, s1 - 0.05):
        mesh.cylinder(side.point(s, top - 0.9, 0.0), side.point(s, top - AWNING_DROP, AWNING_REACH - 0.02), 0.015,
                      "Iron", segments=6)
