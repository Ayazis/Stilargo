"""Outlines that damage is drawn with: rough ellipses on a wall's face."""
import math
from dataclasses import dataclass


@dataclass(frozen=True)
class Patch:
    """A loss or a remnant, roughly elliptical: its middle (along the wall from its centre, height above the floor)
    and its half width and half height."""

    x: float
    z: float
    rx: float
    rz: float
    tear_share: float = 1.0  # of the usual raggedness with which plaster comes away round it (kit.torn_plaster)

    def depth_inside(self, x, z):
        """Metres the point lies inside the outline (negative outside), roughly."""
        return (1.0 - math.hypot((x - self.x) / self.rx, (z - self.z) / self.rz)) * min(self.rx, self.rz)


def smoothstep(low, high, value):
    t = min(max((value - low) / (high - low), 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)
