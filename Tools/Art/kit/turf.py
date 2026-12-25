"""Earth and growth on and round things on the ground, as low-poly geometry: soil or turf mounds, moss cushions
draped over whatever lies below them and tufts of grass blades. Uses only the slots it is given.

Every function writes into a canal_kit.Mesh; rng is a random.Random."""
import math

import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

WELD_DISTANCE = 1e-4
DRAPE_FROM = 3.0  # metres: above anything moss or grass may land on
MOSS_SIDES = 7
MOSS_LIFT = 0.007
MOSS_SWELL = 0.018
MOSS_LOWEST = 0.06  # metres: moss here goes on stones, not on the bare ground beside them
MOSS_STEP = 0.09  # metres a cushion's rim may climb or drop before it is pulled in to its middle
BLADE_HALF_WIDTH = 0.015
BLADE_SPREAD = 0.05
BLADE_LEAN = (0.15, 0.7)  # sideways per metre of height


def earth_mound(mesh, mound, slot_at, rings=3, segments=12, sink=0.09):
    """A smooth-shaded mound running `sink` below its base at its rim; slot_at(middle, rise) picks each face's slot."""
    def point(ring, segment):
        angle = math.tau * (segment % segments) / segments
        r = ring / rings * mound.reach(angle)
        x = mound.centre.x + r * math.cos(angle) * mound.radii[0]
        y = mound.centre.y + r * math.sin(angle) * mound.radii[1]
        z = mound.centre.z + (mound.surface_at(x, y) if ring < rings else -sink)
        return Vector((x, y, z))

    faces = []
    for ring in range(rings):
        for segment in range(segments):
            quad = [point(ring, segment), point(ring + 1, segment), point(ring + 1, segment + 1),
                    point(ring, segment + 1)]
            triangles = [quad[:3]] if ring == 0 else [quad[:3], [quad[0], quad[2], quad[3]]]
            for corners in triangles:
                middle = sum(corners, Vector()) / 3
                rise = (middle.z - mound.centre.z) / mound.height
                faces.append(mesh.poly(corners, slot_at(middle, rise), (0, 0, 1)))
    bmesh.ops.remove_doubles(mesh.bm, verts=list({v for face in faces for v in face.verts}), dist=WELD_DISTANCE)
    for face in faces:
        if face.is_valid:
            face.smooth = True


class Surface:
    """What has been built so far, to lay moss and root grass on."""

    def __init__(self, mesh):
        self.tree = BVHTree.FromBMesh(mesh.bm)

    def height_at(self, x, y):
        """The top of whatever stands at a plan point; the ground (0) where nothing does."""
        hit = self.tree.ray_cast(Vector((x, y, DRAPE_FROM)), Vector((0.0, 0.0, -1.0)))[0]
        return 0.0 if hit is None else max(hit.z, 0.0)


def moss_cushions(mesh, spots, slot, rng):
    """A cushion for every (x, y, radius), lying on the surface under it."""
    surface = Surface(mesh)
    for x, y, radius in spots:
        _cushion(mesh, surface, (x, y, radius), slot, rng)
        # A second, smaller patch beside it: one round patch reads as a stuck-on scrap.
        angle = rng.uniform(0.0, math.tau)
        beside = (x + math.cos(angle) * radius, y + math.sin(angle) * radius, radius * 0.55)
        _cushion(mesh, surface, beside, slot, rng)


def _cushion(mesh, surface, spot, slot, rng):
    x, y, radius = spot
    middle = surface.height_at(x, y)
    if middle < MOSS_LOWEST:
        return
    rim = []
    for k in range(MOSS_SIDES):
        angle = math.tau * k / MOSS_SIDES
        reach = radius * rng.uniform(0.4, 1.4)
        px, py = x + math.cos(angle) * reach, y + math.sin(angle) * reach
        z = surface.height_at(px, py)
        if abs(z - middle) > MOSS_STEP:
            px, py = x + math.cos(angle) * reach * 0.3, y + math.sin(angle) * reach * 0.3
            z = surface.height_at(px, py)
        rim.append(Vector((px, py, z + MOSS_LIFT)))
    top = Vector((x, y, middle + MOSS_SWELL))
    for k in range(MOSS_SIDES):
        mesh.poly([rim[k], rim[(k + 1) % MOSS_SIDES], top], slot, (0, 0, 1))


def grass_tufts(mesh, tufts, slot, rng, half_width=BLADE_HALF_WIDTH):
    """A tuft for every (x, y, blade count, height), rooted on the surface under it."""
    surface = Surface(mesh)
    for x, y, blades, height in tufts:
        z = surface.height_at(x, y)
        for _ in range(blades):
            _blade(mesh, Vector((x, y, z - 0.02)), height * rng.uniform(0.6, 1.15), (slot, half_width), rng)


def _blade(mesh, root, height, look, rng):
    """A thin three-sided spike, so it is seen from every side without two-sided materials."""
    slot, half_width = look
    angle = rng.uniform(0.0, math.tau)
    outward = Vector((math.cos(angle), math.sin(angle), 0.0))
    base = root + outward * rng.uniform(0.0, BLADE_SPREAD)
    tip = base + outward * height * rng.uniform(*BLADE_LEAN) + Vector((0.0, 0.0, height))
    corners = [base + Vector((math.cos(angle + k * math.tau / 3), math.sin(angle + k * math.tau / 3), 0.0))
               * half_width for k in range(3)]
    for k in range(3):
        a, b = corners[k], corners[(k + 1) % 3]
        mesh.poly([a, b, tip], slot, (a + b) / 2 - base)
