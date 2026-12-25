"""A low ragged bank of soil and moss with a few grass tufts round the foot of an object, so it looks sunk in."""
import math
import random
from typing import NamedTuple

import bpy
from mathutils import Vector, noise

from kit.props import new_mesh
from kit.turf import earth_mound, grass_tufts

SEGMENTS_PER_METRE = 13
SEGMENT_RANGE = (14, 48)
RINGS = 4
MIDDLE_HEIGHT = 0.4  # of the bank's height, under the object where it is hardly seen
RAGGED = 0.35
MOSS_SHARE = 0.36
TUFTS_PER_METRE = 3.5
BLADES = 9
BLADE_HEIGHT = 0.11
BLADE_HALF_WIDTH = 0.006


class _Bank(NamedTuple):
    """What turf.earth_mound asks of a mound, shaped to a rectangular footprint with a ridge along its foot."""
    centre: Vector
    radii: tuple
    height: float
    inner: float  # share of the radius where the object's foot is
    seed: int

    def reach(self, angle):
        c, s = math.cos(angle), math.sin(angle)
        squarish = (abs(c) ** 4 + abs(s) ** 4) ** -0.25
        return squarish * (1.0 + RAGGED * noise.noise(Vector((c * 2.3, s * 2.3, self.seed))))

    def surface_at(self, x, y):
        u, v = (x - self.centre.x) / self.radii[0], (y - self.centre.y) / self.radii[1]
        out = min(1.0, (u ** 4 + v ** 4) ** 0.25)
        if out <= self.inner:
            share = MIDDLE_HEIGHT + (1.0 - MIDDLE_HEIGHT) * (out / self.inner) ** 2
        else:
            share = max(0.0, 1.0 - (out - self.inner) / (1.0 - self.inner)) ** 1.4
        rough = 1.0 + 0.55 * noise.noise(Vector((x * 9.0, y * 9.0, self.seed)))
        return self.height * share * rough + 0.004


def foot_bank(mesh, footprint, seed, reach=0.15, height=None, centre=(0.0, 0.0), tufts=None):
    """Banks soil and moss round a `footprint` (width, depth) in metres standing at `centre` on z = 0.

    `reach` is how far the bank runs out from the footprint, `height` its ridge (default 40 % of the reach),
    `tufts` the number of grass tufts (default by the circumference). `seed` is anything random.Random takes.
    About 500 triangles for a 0.6 m footprint."""
    rng = random.Random(f"bank {seed}")
    height = reach * 0.4 if height is None else height
    radii = (footprint[0] / 2 + reach, footprint[1] / 2 + reach)
    around = math.tau * (radii[0] + radii[1]) / 2
    inner = min(footprint[0] / 2 / radii[0], footprint[1] / 2 / radii[1])
    bank = _Bank(Vector((*centre, 0.0)), radii, height, max(inner, 0.3), rng.randrange(1000))

    def slot_at(middle, rise):
        green = noise.noise(middle * 6.0 + Vector((bank.seed, 0, 0))) + (MOSS_SHARE - 0.5)
        return "Moss" if green > 0.0 else "GardenSoil"

    segments = max(SEGMENT_RANGE[0], min(SEGMENT_RANGE[1], round(around * SEGMENTS_PER_METRE)))
    # Built apart from the object, so the tufts root on the bank and never on top of the thing it surrounds.
    apart = new_mesh()
    earth_mound(apart, bank, slot_at, rings=RINGS, segments=segments, sink=0.05)
    count = round(around * TUFTS_PER_METRE) if tufts is None else tufts
    spots = [_on_rim(bank, rng) for _ in range(count)]
    grass_tufts(apart, [(x, y, BLADES, BLADE_HEIGHT * rng.uniform(0.6, 1.5)) for x, y in spots], "Moss", rng,
                BLADE_HALF_WIDTH)
    _merge(mesh, apart)


def _merge(mesh, other):
    data = bpy.data.meshes.new("bank")
    other.bm.to_mesh(data)
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)
    other.bm.free()


def _on_rim(bank, rng):
    angle = rng.uniform(0.0, math.tau)
    out = bank.reach(angle) * rng.uniform(bank.inner, 0.95)
    return (bank.centre.x + math.cos(angle) * out * bank.radii[0],
            bank.centre.y + math.sin(angle) * out * bank.radii[1])
