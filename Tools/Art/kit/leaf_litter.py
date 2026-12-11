"""Leaf litter: Boston ivy's fallen leaves lying flat on the ground round a ruin, densest in its corners, where the
wind drops them, under the ivy's drapes and along the edge of the soil banks, where they blur the soil's line on the
paving. Each is a single leaf, a card from one part of the ivy atlas's litter cell (kit.ivy_atlas.litter_leaves) in
the IvyLeaf slot, so it costs two triangles and no material of its own; the coarser Mesh LODs drop it first.
"""
import math
import random

from mathutils import Vector

from kit import ivy_atlas, state
from kit.ivy import DRAPE, IvyCard, card_corners

LITTER_SEED = 61
LITTER_CARDS = 320
# Where the cards fall: a share in the corners (within this far of them along both walls), a share under the drapes
# (this far either side of one), a share along the soil banks' edges, the rest along the walls, up to this far out,
# most of them close in.
CORNER_SHARE = 0.3
DRAPE_SHARE = 0.2
EDGE_SHARE = 0.3
EDGE_STEP = 0.1  # metres between the bank edge points litter is drawn from
CORNER_REACH = 1.2
DRAPE_SCATTER = 0.5
WALL_REACH = 2.0
# A card is this long (a part of the litter grid holds one true-size leaf in 0.2 m), lies this far over the ground and
# tips by up to this (rise per unit) off flat.
CARD_LENGTH = (0.16, 0.24)
LIFT = 0.008
TILT = 0.04
KEEP_LITTER = 0.15
UP = Vector((0.0, 0.0, 1.0))


def scatter_litter(sides, ivy_cards, ground):
    """The litter cards round a building. sides: its walls (kit.mesh.Side); ivy_cards: the ivy's cards (it gathers under
    those whose role is DRAPE); ground: its kit.wall_foot.GroundSurface."""
    rng = random.Random(LITTER_SEED)
    hanging = [card for card in ivy_cards if card.role == DRAPE]
    edges = [point for k, bank in enumerate(ground.banks) for point in bank.edge_points(EDGE_STEP, (k, 861))]
    leaves = ivy_atlas.litter_leaves()
    cards = []
    for _ in range(LITTER_CARDS):
        roll = rng.random()
        if roll < CORNER_SHARE:
            x, y = in_a_corner(sides, rng)
        elif roll < CORNER_SHARE + DRAPE_SHARE and hanging:
            x, y = under_a_drape(rng.choice(hanging), sides, rng)
        elif roll < CORNER_SHARE + DRAPE_SHARE + EDGE_SHARE and edges:
            x, y = tuple(rng.choice(edges))[:2]
        else:
            x, y = along_a_wall(sides, rng)
        cards.append(litter_card(Vector((x, y, ground.height_at(x, y) + LIFT)), rng.choice(leaves), rng))
    return cards


def in_a_corner(sides, rng):
    """A spot in the angle outside a corner, closer to it more often."""
    side = rng.choice(sides)
    following = sides[(sides.index(side) + 1) % len(sides)]
    corner = side.point(side.length, 0.0, state.layout.plinth_proud) + side.along * state.layout.plinth_proud
    spot = corner + side.outward * CORNER_REACH * rng.random() ** 2 + following.outward * CORNER_REACH * rng.random() ** 2
    return spot.x, spot.y


def under_a_drape(card, sides, rng):
    """A spot on the ground below a drape, pushed out of the wall it hangs on."""
    middle = sum(card.corners, Vector()) / len(card.corners)
    side = sides[card.wall] if card.wall is not None else None
    if side is not None:
        out = (middle - side.origin).dot(side.outward)
        middle += side.outward * (state.layout.plinth_proud - min(out, 0.0) + DRAPE_SCATTER * rng.random())
    angle = rng.uniform(0.0, math.tau)
    return middle.x + math.cos(angle) * DRAPE_SCATTER * rng.random(), middle.y + math.sin(angle) * DRAPE_SCATTER * rng.random()


def along_a_wall(sides, rng):
    side = rng.choice(sides)
    spot = side.point(rng.uniform(0.0, side.length), 0.0, state.layout.plinth_proud + WALL_REACH * rng.random() ** 2)
    return spot.x, spot.y


def litter_card(middle, leaf, rng):
    """One fallen leaf (its kit.ivy_atlas cell) lying nearly flat, turned any way."""
    yaw = rng.uniform(0.0, math.tau)
    axis = Vector((math.cos(yaw), math.sin(yaw), rng.uniform(-TILT, TILT))).normalized()
    across = axis.cross(UP).normalized()
    facing = across.cross(axis).normalized()
    corners, uvs = card_corners(middle, (axis, across), rng.uniform(*CARD_LENGTH), leaf)
    return IvyCard(corners, uvs, facing, (UP,) * 4, KEEP_LITTER)
