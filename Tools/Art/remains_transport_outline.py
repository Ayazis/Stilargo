"""Walls and roofs over a rounded rectangle plan, shared by the lorry cab and the bus."""
import math
from dataclasses import dataclass

from mathutils import Vector

END_LINES = (0.02, 0.06, 0.12, 0.2, 0.32, 0.46)  # fine where the roof rolls down at its ends


@dataclass(frozen=True)
class Outline:
    """Plan of a body: faces "front" (-Y), "right" (+X), "rear" and "left"; the end faces own the round corners."""
    half_width: float
    front: float
    rear: float
    radius: float

    def length(self, face):
        if face in ("front", "rear"):
            return math.pi * self.radius + 2 * (self.half_width - self.radius)
        return self.rear - self.front - 2 * self.radius

    def at(self, face, coordinate):
        """Metres along a face of a point given by x (end faces) or y (sides)."""
        arc, inner = math.pi * self.radius / 2, self.half_width - self.radius
        return {"front": arc + coordinate + inner, "rear": arc + inner - coordinate,
                "right": coordinate - self.front - self.radius, "left": self.rear - self.radius - coordinate}[face]

    def point(self, face, t):
        radius, inner = self.radius, self.half_width - self.radius
        if face == "right":
            return self.half_width, self.front + radius + t
        if face == "left":
            return -self.half_width, self.rear - radius - t
        arc, straight = math.pi * radius / 2, 2 * inner
        towards = 1.0 if face == "front" else -1.0
        centre_y = self.front + radius if face == "front" else self.rear - radius
        if arc < t < arc + straight:
            return towards * (t - arc - inner), centre_y - towards * radius
        first = t <= arc
        angle = (t if first else t - arc - straight) / radius + (0.0 if first else math.pi / 2)
        side = -inner if first else inner
        x = side - radius * math.cos(angle)
        y = -radius * math.sin(angle)
        return towards * x, centre_y + towards * y

    def width_at(self, y):
        into = max(self.front + self.radius - y, y - self.rear + self.radius, 0.0)
        into = min(into, self.radius)
        return self.half_width - self.radius + math.sqrt(self.radius ** 2 - into ** 2)


def wall(shell, outline, face, heights, windows=(), holed=None, snap=None):
    """One face from heights[0] to heights[1]; `windows` are (from, to, low, high) with x or y as `Outline.at`."""
    low, high = heights
    length = outline.length(face)
    across = [outline.at(face, c) for a, b, _, _ in windows for c in (a, b)]
    up = [z - low for *_, z0, z1 in windows for z in (z0, z1)]
    axis = 0 if face in ("front", "rear") else 1

    def opening(p):
        return any(a < p[axis] < b and z0 < p.z < z1 for a, b, z0, z1 in windows)

    def point(u, v):
        x, y = outline.point(face, u * length)
        return Vector((x, y, low + v * (high - low)))
    shell.panel(point, (length, high - low), opening, holed, (across, up), snap=snap)


def roof(shell, outline, eave, top, holed=None, lines=(), snap=None):
    length = outline.rear - outline.front

    def point(u, v):
        y = outline.front + v * length
        share = 2 * u - 1
        into = min(1.0, min(v, 1 - v) * length / 0.45)
        rise = math.sqrt(max(0.0, 1 - share ** 4)) * math.sqrt(1 - (1 - into) ** 2)
        return Vector((share * outline.width_at(y), y, eave + (top - eave) * rise))
    breaks = [*END_LINES, *[length - e for e in END_LINES], *[y - outline.front for y in lines]]
    shell.panel(point, (2 * outline.half_width + 0.1, length), None, holed, ((), breaks), snap=snap)
