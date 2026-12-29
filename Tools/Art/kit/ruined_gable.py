"""A ruin's gable under a gable roof: brick of real thickness above the eaves, standing whole under the surviving
roof and broken off in courses where the roof fell."""
import math
from dataclasses import dataclass

from kit import state
from kit.broken_wall import BRICK_LENGTH, BROKEN_FACE, chance, course_line, interpolate
from kit.roof import gable_outline

COLUMN = BRICK_LENGTH
LEAST_HEIGHT = 0.05
TOOTH_METRES = 0.15  # a broken column stands up to this much above or below its profile
UNDER_DECK = 0.02


@dataclass(frozen=True)
class Gable:
    """side_index: the wall it stands on; thickness in metres; profile: (s, height) points the wall broke off along,
    s along that side, or none for a whole gable."""

    side_index: int
    thickness: float
    profile: tuple = ()


def build_gable(mesh, side, gable, outline):
    """The gable, only where the wall below still stands to the eaves (outline); returns its outer faces."""
    eaves = state.layout.eaves
    slope = gable_outline(side)
    (length, corner_h), (middle, apex_h), _ = slope

    def under_roof(s):
        return corner_h + (apex_h - corner_h) * (1.0 - abs(s - middle) / (length / 2)) - UNDER_DECK

    count = math.ceil(length / COLUMN)
    edges = sorted({*(length * k / count for k in range(count + 1)), middle})
    faces, heights = [], []
    for k, (s0, s1) in enumerate(zip(edges, edges[1:])):
        tops = column_tops(gable, (s0, s1), (under_roof(s0), under_roof(s1)), k)
        if outline.top_at((s0 + s1) / 2) < eaves - LEAST_HEIGHT or max(tops) < eaves + LEAST_HEIGHT:
            heights.append(None)
            continue
        heights.append((s0, s1, *tops))
        faces += build_column(mesh, side, gable.thickness, heights[-1])
    build_steps(mesh, side, gable.thickness, heights)
    return faces


def column_tops(gable, span, slope, key):
    """The column's top at its two edges: along the roof's slope, or flat on a bed joint where it broke off."""
    s0, s1 = span
    if not gable.profile:
        return slope
    middle = (s0 + s1) / 2
    broken = interpolate(gable.profile, middle, gable.profile[-1][1])
    broken = course_line(broken + TOOTH_METRES * (2.0 * chance(gable.side_index, key, 211) - 1.0))
    if broken >= min(slope):
        return slope
    return broken, broken


def build_column(mesh, side, thickness, column):
    s0, s1, top0, top1 = column
    eaves = state.layout.eaves

    def face(d, material, facing):
        corners = [side.point(s0, eaves, d), side.point(s1, eaves, d), side.point(s1, top1, d), side.point(s0, top0, d)]
        return mesh.poly(corners, material, tuple(facing))

    outer = face(0.0, "Brick", side.outward)
    face(-thickness, "InsideBrick", -side.outward)
    mesh.poly([side.point(s0, top0, 0.0), side.point(s1, top1, 0.0), side.point(s1, top1, -thickness),
               side.point(s0, top0, -thickness)], BROKEN_FACE, (0, 0, 1))
    return [outer]


def build_steps(mesh, side, thickness, heights):
    """The faces where one column stands higher than the next, and the gable's two ends."""
    eaves = state.layout.eaves
    columns = [None, *heights, None]
    for before, after in zip(columns, columns[1:]):
        if before is None and after is None:
            continue
        s = after[0] if after else before[1]
        low = before[3] if before else eaves
        high = after[2] if after else eaves
        if abs(high - low) < 1e-3:
            continue
        facing = side.along if low > high else -side.along
        bottom, top = sorted((low, high))
        mesh.poly([side.point(s, bottom, 0.0), side.point(s, top, 0.0), side.point(s, top, -thickness),
                   side.point(s, bottom, -thickness)], BROKEN_FACE, tuple(facing))
