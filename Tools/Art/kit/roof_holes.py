"""What fell of a ruin's roof, as holes drawn in plan, any shape and anywhere on it; a hole may cover the whole roof.
Stands in for kit.ruined_roof.FallenRoof."""
import math

from mathutils import Vector, noise

from kit import state
from kit.damage_plan import is_inside
from kit.ruined_roof import BREAK_RAGGEDNESS, distance_to_segment

# Round a spot where people stand on a floor, the roof is gone this far: a broken rafter sticks 1.3 m back in.
CLEAR_REACH = 2.25
FAR = 10.0
ON_EDGE = 0.03


class RoofHoles:
    """holes: polygons of (x, y); clear: (x, y) of the spots that must see the sky."""

    def __init__(self, holes, clear=()):
        layout = state.layout
        half = layout.width / 2 + layout.verge, layout.depth / 2 + layout.overhang
        self.holes = tuple((hole, break_edges(hole, half)) for hole in holes)
        self.clear = clear

    def depth(self, point):
        """How far a plan point lies into what fell: positive inside, negative under the roof, in metres."""
        x, y = point[0], point[1]
        depth = -FAR
        for outline, edges in self.holes:
            distance = min((distance_to_segment((x, y), a, b) for a, b in edges), default=FAR)
            inside = is_inside((x, y), outline) or (not edges)
            depth = max(depth, distance if inside else -distance)
        depth += sum(metres * noise.noise(Vector((x * waves, y * waves, 1.3))) for waves, metres in BREAK_RAGGEDNESS)
        for cx, cy in self.clear:
            depth = max(depth, CLEAR_REACH - math.hypot(x - cx, y - cy))
        return depth


def break_edges(hole, half):
    """The edges of a hole where the roof broke: not those running along the roof's own edge or beyond it."""
    def on_border(a, b):
        return any((a[axis] >= half[axis] - ON_EDGE and b[axis] >= half[axis] - ON_EDGE) or
                   (a[axis] <= -half[axis] + ON_EDGE and b[axis] <= -half[axis] + ON_EDGE) for axis in (0, 1))

    return tuple((a, b) for a, b in zip(hole, hole[1:] + hole[:1]) if not on_border(a, b))
