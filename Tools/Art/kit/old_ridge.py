"""Old half-round tiles over a roof's hips and ridge: each a little tapered and lapping the one below, lying unevenly,
some cracked, slipped or gone, their ends chipped, with what is left of the mortar bed and moss along their edges.
They are laid in the roof tiles' own slot, so that they are faded, mossed and baked with them."""
import math
import random

from mathutils import Matrix, Vector, noise

from kit import state

TILE_LENGTH = 0.42
TILE_PITCH = 0.345  # from one tile to the next: the rest laps
RADII = (0.118, 0.096)  # at the lower end and the upper
LAP_LIFT = 0.022  # the lower end rests on the tile below
THICKNESS = 0.016
ARC_DROOP = math.radians(24)  # the rims reach this far below the level
AXIS_HEIGHT = 0.09  # of the half round's axis above the line it is laid along
YAW, ROLL, PITCH_JITTER = 0.11, 0.22, 0.04  # radians
SHIFT = (0.016, 0.012)  # (sideways, up)
MISSING_SHARE, SLIPPED_SHARE, CRACKED_SHARE = 0.09, 0.09, 0.2
SLIP = (0.06, 0.13)
CRACK_GAP = 0.025
CRACK_TWIST = 0.14
CHIP_DEPTH = 0.06
CHIP_WAVES = 2.6  # noise per radian round an end
BED_HALF_WIDTH = 0.098
BED_HEIGHTS = (0.035, 0.135)  # its foot and its crest, above the line
BED_JITTER = 0.018
BEDDING_LUMPS = 2  # per tile, along its rims
LUMP_SIZE = (0.035, 0.075)
MOSS_CHANCE = 0.3
MOSS_SIZE = (0.05, 0.11)
TILE_SLOT, MORTAR_SLOT, MOSS_SLOT = "RoofTile", "Mortar", "MossClump"


class OldRidge:
    """lay() takes the place of kit.roof.build_ridge_tiles; a hip that two faces share is laid once."""

    def __init__(self):
        self.laid = set()

    def lay(self, mesh, a, b, keeps=None):
        key = tuple(round(value * 20) for value in (a + b) / 2)
        if key in self.laid:
            return
        self.laid.add(key)
        _Line(mesh, a, b).lay(keeps)


class _Line:
    def __init__(self, mesh, a, b):
        if b.z < a.z:
            a, b = b, a
        self.mesh, self.start = mesh, a
        self.length = (b - a).length
        self.along = (b - a) / self.length
        self.side = self.along.cross(Vector((0, 0, 1))).normalized()
        self.up = self.side.cross(self.along)
        self.rng = random.Random(round(a.x * 100) * 73 + round(a.y * 100) * 179 + round(b.z * 100))

    def lay(self, keeps):
        count = max(1, round((self.length - TILE_LENGTH) / TILE_PITCH) + 1)
        for k in range(count):
            low = k * TILE_PITCH
            high = min(low + TILE_LENGTH, self.length)
            if keeps is not None and not keeps(self.start + self.along * (low + high) / 2):
                continue
            self._bed(low, min(low + TILE_PITCH, self.length))
            self._bedding((low, high))
            if self.rng.random() >= MISSING_SHARE:
                self._tile(low, high)

    def point(self, along, across, up):
        return self.start + self.along * along + self.side * across + self.up * up

    def _tile(self, low, high):
        rng = self.rng
        slipped = rng.random() < SLIPPED_SHARE
        slip = rng.uniform(*SLIP) if slipped else 0.0
        centre = self.point((low + high) / 2 - slip, rng.uniform(-SHIFT[0], SHIFT[0]) * (3 if slipped else 1),
                            AXIS_HEIGHT + rng.uniform(-SHIFT[1], SHIFT[1]))
        frame = Matrix((self.side, self.along, self.up)).transposed()
        turn = (frame @ Matrix.Rotation(rng.uniform(-YAW, YAW) * (3 if slipped else 1), 3, "Z")
                @ Matrix.Rotation(rng.uniform(-ROLL, ROLL) * (2 if slipped else 1), 3, "Y")
                @ Matrix.Rotation(rng.uniform(-PITCH_JITTER, PITCH_JITTER), 3, "X"))
        half = (high - low) / 2
        if rng.random() >= CRACKED_SHARE:
            self._shell((centre, turn, half), (0.0, 1.0))
            return
        split = rng.uniform(0.3, 0.7)
        twist = turn @ Matrix.Rotation(rng.choice((-1, 1)) * CRACK_TWIST, 3, "Y")
        self._shell((centre, turn, half), (0.0, split - CRACK_GAP / half / 4))
        self._shell((centre - self.up * 0.008, twist, half), (split + CRACK_GAP / half / 4, 1.0))

    def _shell(self, pose, stretch):
        """A piece of the half round between two shares of its length, chipped at both ends, closed by the lips that
        show its thickness."""
        centre, turn, half = pose
        segments = max(4, state.fidelity.tile_arc_segments)
        angles = [-ARC_DROOP + (math.pi + 2 * ARC_DROOP) * k / segments for k in range(segments + 1)]
        phase = self.rng.uniform(0.0, 40.0)
        rows = []
        for end, inwards in ((0, 1.0), (1, -1.0)):
            share = stretch[end]
            radius = RADII[0] + (RADII[1] - RADII[0]) * share
            lift = LAP_LIFT * (1.0 - share)
            outer, inner = [], []
            for angle in angles:
                chip = max(0.0, noise.noise(Vector((angle * CHIP_WAVES, share * 7.0, phase)))) * CHIP_DEPTH * 1.8
                along = -half + 2 * half * share + inwards * min(chip, CHIP_DEPTH)
                for row, reach in ((outer, radius), (inner, radius - THICKNESS)):
                    row.append(centre + turn @ Vector((math.cos(angle) * reach, along,
                                                       math.sin(angle) * reach + lift)))
            rows.append((outer, inner))
        self._faces(rows, angles, turn)

    def _faces(self, rows, angles, turn):
        (low, low_in), (high, high_in) = rows
        faces = []
        for i, (a0, a1) in enumerate(zip(angles, angles[1:])):
            middle = (a0 + a1) / 2
            outwards = turn @ Vector((math.cos(middle), 0.0, math.sin(middle)))
            faces.append(self.mesh.poly([low[i], low[i + 1], high[i + 1], high[i]], TILE_SLOT, outwards))
            for outer, inner, end in ((low, low_in, -1.0), (high, high_in, 1.0)):
                faces.append(self.mesh.poly([outer[i], inner[i], inner[i + 1], outer[i + 1]], TILE_SLOT,
                                            turn @ Vector((0.0, end, 0.0))))
        self.mesh.weld(faces)

    def _bed(self, low, high):
        """The mortar the tile was bedded in: a rough ridge, seen where tiles have gone and between chipped ends."""
        rng = self.rng

        def section(along):
            return [self.point(along, -BED_HALF_WIDTH + rng.uniform(-BED_JITTER, BED_JITTER), BED_HEIGHTS[0]),
                    self.point(along, rng.uniform(-BED_JITTER, BED_JITTER),
                               BED_HEIGHTS[1] + rng.uniform(-BED_JITTER, BED_JITTER)),
                    self.point(along, BED_HALF_WIDTH + rng.uniform(-BED_JITTER, BED_JITTER), BED_HEIGHTS[0])]

        first, second = section(low), section(high)
        for k, facing in ((0, -1.0), (1, 1.0)):
            self.mesh.poly([first[k], first[k + 1], second[k + 1], second[k]], MORTAR_SLOT,
                           self.side * facing + self.up)
        self.mesh.poly(first, MORTAR_SLOT, -self.along)
        self.mesh.poly(second, MORTAR_SLOT, self.along)

    def _bedding(self, stretch):
        """Lumps of old mortar and moss along the rims."""
        rng = self.rng
        for _ in range(BEDDING_LUMPS):
            size = rng.uniform(*LUMP_SIZE)
            centre = self.point(rng.uniform(*stretch), rng.choice((-1, 1)) * rng.uniform(0.09, 0.125),
                                rng.uniform(0.045, 0.07))
            self.mesh.lump(centre, (size, size, size * 0.6), MORTAR_SLOT)
        if rng.random() < MOSS_CHANCE:
            size = rng.uniform(*MOSS_SIZE)
            centre = self.point(rng.uniform(*stretch), rng.choice((-1, 1)) * rng.uniform(0.09, 0.14),
                                rng.uniform(0.06, 0.09))
            self.mesh.lump(centre, (size, size * 1.2, size * 0.5), MOSS_SLOT)
