"""Inside a ruined street house: its floors and what of them fell or rotted, the partition and chimney breast, the
inside of every wall and everything lying on the floors."""
from kit import state
from kit.broken_wall import chance
from kit.damage_plan import Hole
from kit.floor_litter import Floor, strew_floor
from kit.ruin_parts import build_corner_moss
from kit.rubble import build_rubble_fan, build_rubble_mound
from kit.shell import (GROUND_FLOOR_HEIGHT, build_chimney_breast, build_floor, build_ground_floor,
                       build_inside_face, build_partition, is_in_hole, sag_at)
from kit.street_plan import PARTY_THICKNESS, SPOT_RADIUS
from kit.street_walls import thickness_of

ROT_HOLES = 3  # small holes rotted through each upper floor, besides the plan's
ROT_RADIUS = (0.2, 0.45)
SPOT_CLEARANCE = 0.3  # a rotted hole keeps this far beyond a spot's whole floor
FLOOR_SAG = (0.03, 0.07)


class Rooms:
    """The floors of one house as they are now."""

    def __init__(self, site, roof_holes):
        self.site = site
        self.roof_holes = roof_holes
        layout = site.layout
        self.half = layout.width / 2 - PARTY_THICKNESS, layout.depth / 2 - PARTY_THICKNESS
        self.sags = [state.ruin_rng.uniform(*FLOOR_SAG) for _ in range(site.attic + 1)]
        self.holes = [*site.holes, *self._rot_holes()]

    def _rot_holes(self):
        result = []
        for storey in range(1, self.site.attic + 1):
            for k in range(ROT_HOLES):
                key = (storey, k, 901)
                x = (2 * chance(*key, 1) - 1) * self.half[0] * 0.9
                y = (2 * chance(*key, 2) - 1) * self.half[1] * 0.9
                radius = ROT_RADIUS[0] + (ROT_RADIUS[1] - ROT_RADIUS[0]) * chance(*key, 3)
                if not self.is_spot(x, y, radius + SPOT_CLEARANCE):
                    result.append(Hole(storey, x, y, radius))
        return result

    def is_spot(self, x, y, margin=0.0):
        return any((x - sx) ** 2 + (y - sy) ** 2 < (SPOT_RADIUS + margin) ** 2 for _, sx, sy in self.site.spots)

    def holes_of(self, storey):
        return [hole for hole in self.holes if hole.storey == storey]

    def height_of(self, storey):
        return (self.site.storeys.floors[storey] if storey < self.site.attic else self.site.attic_height)

    def floor_at(self, storey, x, y):
        """A floor's height at (x, y), or None where there is none."""
        if abs(x) > self.half[0] or abs(y) > self.half[1]:
            return None
        if storey == 0:
            return GROUND_FLOOR_HEIGHT
        if self.site.has_fallen(storey, x, y) or is_in_hole(x, y, self.holes_of(storey)):
            return None
        return self.height_of(storey) - sag_at(x, y, self.half, self.sags[storey])

    def is_under_sky(self, storey, x, y):
        """Whether nothing is left above a floor at (x, y): neither a floor nor the roof."""
        above = range(storey + 1, self.site.attic + 1)
        if any(self.floor_at(k, x, y) is not None for k in above):
            return False
        return self.roof_holes is None or self.roof_holes.depth((x, y)) > 0.0


def build_rooms(site, meshes, walls, rooms):
    """meshes: detail, masonry and one mesh per storey."""
    detail, masonry, storeys_meshes = meshes
    build_floors(site, storeys_meshes, rooms)
    build_partitions(site, storeys_meshes, rooms)
    for storey in range(len(site.storeys.floors)):
        for wall in walls.values():
            build_inside_face(storeys_meshes[storey], wall.grid, site.storeys, storey,
                              thickness_of(site, wall.side.index)(site.storeys.floors[storey]))
    if site.chimney is not None:
        build_chimney_breast(storeys_meshes[0], masonry, site.chimney.position, site.chimney.size, site.storeys)
    for k, mound in enumerate(site.heaps):
        build_rubble_mound(detail, mound, (k, 301))
    for k, fan in enumerate(site.fans):
        build_rubble_fan(detail, fan, (k, 303))
    strew_floors(site, detail, rooms)
    build_damp_corners(site, detail, rooms)


def build_floors(site, meshes, rooms):
    build_ground_floor(meshes[0], rooms.half)
    for storey in range(1, site.attic + 1):
        build_floor(meshes[min(storey, site.attic - 1)], rooms.half, rooms.height_of(storey), rooms.holes_of(storey),
                    rooms.sags[storey], covers=lambda x, y, storey=storey: not site.has_fallen(storey, x, y))


def build_partitions(site, meshes, rooms):
    """On every storey whose floor still carries it."""
    start, end = site.partition
    for storey in range(len(site.storeys.floors)):
        middle = (start + end) / 2
        if rooms.floor_at(storey, 0.35, middle) is not None or storey == 0:
            build_partition(meshes[storey], end, site.storeys, storey, start)


def strew_floors(site, mesh, rooms):
    half_w, half_d = rooms.half
    area = (-half_w + 0.1, half_w - 0.1, -half_d + 0.1, half_d - 0.1)
    for storey in range(site.attic + 1):
        floor = Floor(storey, area, lambda x, y, storey=storey: rooms.floor_at(storey, x, y),
                      lambda x, y, storey=storey: rooms.is_under_sky(storey, x, y), rooms.is_spot)
        strew_floor(mesh, floor, (storey, 907))


def build_damp_corners(site, mesh, rooms):
    """Moss cushions in the ground floor's corners, and in those of upper floors open to the rain."""
    half_w, half_d = rooms.half
    for storey in range(site.attic + 1):
        for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
            corner = (sx * half_w, sy * half_d)
            height = rooms.floor_at(storey, sx * (half_w - 0.05), sy * (half_d - 0.05))
            if height is None or rooms.is_spot(*corner) or (storey > 0 and not rooms.is_under_sky(storey, *corner)):
                continue
            build_corner_moss(mesh, (corner, height, (sx, sy)), (storey, k, 801))
