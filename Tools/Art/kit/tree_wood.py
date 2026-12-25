"""The wood of trees: branches as polylines with a radius per point, built as smooth tubes without UVs (Unity maps
scanned bark on triplanar), and the small vector helpers growing them needs.
"""
import math

from mathutils import Matrix, Vector

import canal_kit

rng = canal_kit.rng

UP = Vector((0.0, 0.0, 1.0))
NEGLIGIBLE = 1e-4  # lengths below this count as zero (parallel vectors, a point on a centre)
ROOT_SWELL = 0.55  # how much wider than the trunk the foot is
ROOT_SWELL_HEIGHT = 0.4  # metres over which the root flare fades into the trunk
ROOT_LOBES = 5  # buttress roots round the foot


def random_direction():
    return Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()


def horizontal(vector):
    flat = Vector((vector.x, vector.y, 0.0))
    return flat.normalized() if flat.length > NEGLIGIBLE else Vector((1.0, 0.0, 0.0))


def splay(axis, azimuth, angle):
    """`axis` tilted by `angle`, the tilt turned `azimuth` round the axis."""
    side = Matrix.Rotation(azimuth, 3, axis) @ axis.orthogonal().normalized()
    return axis * math.cos(angle) + side * math.sin(angle)


class Branch:
    """A polyline with a radius per point."""

    def __init__(self, points, radii, level):
        self.points = points
        self.radii = radii
        self.level = level
        self.distances = [0.0]
        for a, b in zip(points, points[1:]):
            self.distances.append(self.distances[-1] + (b - a).length)

    @property
    def length(self):
        return self.distances[-1]

    @property
    def tip(self):
        return self.points[-1]

    @property
    def heading(self):
        return (self.points[-1] - self.points[-2]).normalized()

    def at(self, t):
        """Point, radius and heading at fraction t of the branch's length."""
        target = t * self.length
        k = next((k for k in range(1, len(self.points)) if self.distances[k] >= target), len(self.points) - 1)
        span = self.distances[k] - self.distances[k - 1]
        f = min(1.0, max(0.0, (target - self.distances[k - 1]) / span)) if span > 0 else 0.0
        a, b = self.points[k - 1], self.points[k]
        return a.lerp(b, f), self.radii[k - 1] + (self.radii[k] - self.radii[k - 1]) * f, (b - a).normalized()


def arched_branch(start, end, radii, segment, rise, crook):
    """A branch from start to end along an arch bent at random by `crook`, tapering from radii[0] to radii[1]."""
    control = start.lerp(end, 0.5) + UP * rise
    steps = max(1, math.ceil((end - start).length / segment))
    points = []
    for k in range(steps + 1):
        t = k / steps
        point = start.lerp(control, t).lerp(control.lerp(end, t), t)
        if 0 < k < steps:
            point += random_direction() * crook
        points.append(point)
    return Branch(points, [radii[0] + (radii[1] - radii[0]) * k / steps for k in range(steps + 1)], 0)


def root_flare(height, angle):
    """Wider at the foot, with buttresses where the big roots go into the ground."""
    swell = ROOT_SWELL * math.exp(-max(0.0, height) / ROOT_SWELL_HEIGHT)
    return 1 + swell * (0.6 + 0.4 * math.cos(ROOT_LOBES * angle))


def transport_frames(points):
    """(tangent, normal, binormal) per point, the normal carried along without twisting the tube."""
    last = len(points) - 1
    tangents = [(points[min(k + 1, last)] - points[max(k - 1, 0)]).normalized() for k in range(len(points))]
    normal = tangents[0].orthogonal().normalized()
    frames = []
    for k, tangent in enumerate(tangents):
        if k > 0:
            normal = tangents[k - 1].rotation_difference(tangent) @ normal
            normal = (normal - tangent * normal.dot(tangent)).normalized()
        frames.append((tangent, normal, tangent.cross(normal)))
    return frames


def tube_ring(mesh, point, frame, radius, sides, has_flare=False):
    _, normal, binormal = frame
    ring = []
    for j in range(sides):
        angle = 2 * math.pi * j / sides
        scale = root_flare(point.z, angle) if has_flare else 1.0
        ring.append(mesh.bm.verts.new(point + (normal * math.cos(angle) + binormal * math.sin(angle)) * radius * scale))
    return ring


def skin_rings(mesh, a, b, material):
    """Faces between two rings; `b` may be a single vertex closing the tube."""
    sides = len(a)
    for j in range(sides):
        n = (j + 1) % sides
        # Wound so the face normal points out of the tube (Unity culls back faces).
        verts = [a[j], a[n], b[0]] if len(b) == 1 else [a[j], a[n], b[n], b[j]]
        face = mesh.bm.faces.new(verts)
        face.material_index = canal_kit.MATERIAL_INDEX[material]
        face.smooth = True


def build_tube(mesh, branch, sides, material, has_flare=False):
    """A smooth tube along the branch that closes to a point at its tip; its open base sits inside the parent."""
    rings = []
    last = len(branch.points) - 1
    frames = transport_frames(branch.points)
    for k, (point, radius, frame) in enumerate(zip(branch.points, branch.radii, frames)):
        if k == last:
            rings.append([mesh.bm.verts.new(point)])
            continue
        rings.append(tube_ring(mesh, point, frame, radius, sides, has_flare))
    for a, b in zip(rings, rings[1:]):
        skin_rings(mesh, a, b, material)
