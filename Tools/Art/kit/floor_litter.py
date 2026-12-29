"""What lies on a ruin's floors after a century: shards of tile, slabs of fallen plaster, bricks, splintered boards
and whole beams off the roof. All of it flat and low where people stand. Varies by fixed numbers, so the detailed and
slim builds match."""
import math
from dataclasses import dataclass

from mathutils import Vector, noise

from kit.broken_wall import chance

PIECE_SPACING = 0.3  # open floor: up to eleven pieces a square metre, in drifts
COVERED_SPACING = 0.55  # under a roof or floor, seen only through openings
# (share, material or None for the storey's plaster, length, width, thickness)
PIECES = ((0.26, "Terracotta", 0.22, 0.15, 0.025), (0.1, None, 0.34, 0.24, 0.03),
          (0.26, "InsideBrick", 0.22, 0.11, 0.065), (0.24, "RotWood", 0.8, 0.09, 0.035),
          (0.14, "InsideSoil", 0.3, 0.26, 0.04))
DRIFT_WAVES = 0.9  # per metre: the litter lies in drifts, with bare board between
DRIFT_ABOVE = -0.12
# Dirt that settled on the open floors and rotted the boards under it: irregular flat patches.
PATCHES_PER_SQUARE_METRE = 0.22
PATCH_RADIUS = (0.25, 0.85)
PATCH_CORNERS = 9
PATCH_LIFT = 0.012
FLAT_THICKNESS = 0.045  # where people stand nothing is thicker than this
BEAM_SECTION = (0.12, 0.14)
BEAM_LENGTH = (1.4, 3.2)
BEAM_PROP = (0.25, 1.0)  # how high a propped beam's end rests
BEAM_PROP_SHARE = 0.4
BEAMS_PER_SQUARE_METRE = 0.24
BEAM_CLEARANCE = 0.35


@dataclass(frozen=True)
class Floor:
    """One storey's floor to strew. area: (x0, x1, y0, y1); height_at(x, y): the floor there, or None where it is
    gone; is_open(x, y): whether it lies under the sky; is_clear(x, y, margin): whether people stand there."""

    storey: int
    area: tuple
    height_at: object
    is_open: object
    is_clear: object


def strew_floor(mesh, floor, key):
    x0, x1, y0, y1 = floor.area
    for i in range(int((x1 - x0) / PIECE_SPACING)):
        for j in range(int((y1 - y0) / PIECE_SPACING)):
            x = x0 + (i + chance(*key, i, j, 1)) * PIECE_SPACING
            y = y0 + (j + chance(*key, i, j, 2)) * PIECE_SPACING
            height = floor.height_at(x, y)
            covered_share = (PIECE_SPACING / COVERED_SPACING) ** 2
            if height is None or noise.noise(Vector((x * DRIFT_WAVES, y * DRIFT_WAVES, height))) < DRIFT_ABOVE:
                continue
            if not floor.is_open(x, y) and chance(*key, i, j, 3) >= covered_share:
                continue
            lay_piece(mesh, floor, (x, y, height), (*key, i, j))
    lay_patches(mesh, floor, key)
    lay_beams(mesh, floor, key)


def lay_patches(mesh, floor, key):
    x0, x1, y0, y1 = floor.area
    for k in range(round((x1 - x0) * (y1 - y0) * PATCHES_PER_SQUARE_METRE)):
        x = x0 + (x1 - x0) * chance(*key, k, 21)
        y = y0 + (y1 - y0) * chance(*key, k, 22)
        radius = PATCH_RADIUS[0] + (PATCH_RADIUS[1] - PATCH_RADIUS[0]) * chance(*key, k, 23) ** 2
        ring = []
        for corner in range(PATCH_CORNERS):
            angle = 2 * math.pi * corner / PATCH_CORNERS
            reach = radius * (0.55 + 0.9 * chance(*key, k, 24, corner))
            px, py = x + reach * math.cos(angle), y + reach * math.sin(angle)
            height = floor.height_at(px, py)
            if height is None:
                break
            ring.append((px, py, height + PATCH_LIFT + 0.002 * (k % 4)))
        if len(ring) == PATCH_CORNERS and floor.is_open(x, y):
            mesh.poly(ring, "InsideSoil", (0, 0, 1))


def lay_piece(mesh, floor, at, key):
    x, y, height = at
    roll, total = chance(*key, 4), 0.0
    for share, material, length, width, thickness in PIECES:
        total += share
        if roll < total:
            break
    material = material or f"InsidePaint{floor.storey % 3}"
    size = 0.55 + 0.8 * chance(*key, 5)
    if floor.is_clear(x, y, 0.2):
        thickness = min(thickness, FLAT_THICKNESS)
        size = min(size, 1.0)
    yaw = 2 * math.pi * chance(*key, 6)
    along = Vector((math.cos(yaw), math.sin(yaw), 0.0)) * (length * size / 2)
    centre = Vector((x, y, height + thickness / 2))
    mesh.beam(centre - along, centre + along, (width * size, thickness), material)


def lay_beams(mesh, floor, key):
    """Timbers off the roof and the floor above, some resting one end on what is heaped there."""
    x0, x1, y0, y1 = floor.area
    for k in range(round((x1 - x0) * (y1 - y0) * BEAMS_PER_SQUARE_METRE)):
        x = x0 + (x1 - x0) * chance(*key, k, 11)
        y = y0 + (y1 - y0) * chance(*key, k, 12)
        yaw = math.pi * chance(*key, k, 13)
        length = BEAM_LENGTH[0] + (BEAM_LENGTH[1] - BEAM_LENGTH[0]) * chance(*key, k, 14)
        direction = Vector((math.cos(yaw), math.sin(yaw), 0.0))
        start = Vector((x, y, 0.0))
        points = [start + direction * length * t / 6 for t in range(7)]
        heights = [floor.height_at(p.x, p.y) for p in points]
        if any(h is None for h in heights) or not floor.is_open(*points[3].xy):
            continue
        if any(floor.is_clear(p.x, p.y, BEAM_CLEARANCE) for p in points):
            continue
        a = Vector((points[0].x, points[0].y, heights[0] + BEAM_SECTION[1] / 2))
        b = Vector((points[-1].x, points[-1].y, heights[-1] + BEAM_SECTION[1] / 2))
        if chance(*key, k, 15) < BEAM_PROP_SHARE:
            b.z += BEAM_PROP[0] + (BEAM_PROP[1] - BEAM_PROP[0]) * chance(*key, k, 16)
        mesh.beam(a, b, BEAM_SECTION, "RotWood")
