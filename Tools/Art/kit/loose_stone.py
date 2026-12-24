"""Loose and fallen stones for things lying on the ground: worn blocks with chipped corners, rough chunks and worn
bars (kerbs, posts) with broken ends. Low-poly geometry, so the shape reads from the RTS camera.

Every function writes into a canal_kit.Mesh; rng is a random.Random."""
from dataclasses import dataclass

import bmesh
from mathutils import Euler, Matrix, Vector

CORNER_SIGNS = [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
UP = Vector((0.0, 0.0, 1.0))


@dataclass(frozen=True)
class Wear:
    """What weather and falls do to a block (metres): how far its corners are chamfered and wander, how far its faces
    belly out, and how many corners are knocked off (broken_share of the block's smallest side)."""

    chip: tuple = (0.012, 0.04)
    jitter: float = 0.014
    belly: float = 0.012
    broken_corners: int = 1
    broken_share: tuple = (0.3, 0.55)


DRESSED = Wear()
BROKEN = Wear(chip=(0.015, 0.05), jitter=0.03, belly=0.025, broken_corners=2)


def placement(centre, turn=(0.0, 0.0, 0.0)):
    """Where a stone lies: its centre and its turn about x, y and z (radians)."""
    return Matrix.Translation(centre) @ Euler(turn).to_matrix().to_4x4()


def worn_block(mesh, size, matrix, slot, rng, wear=DRESSED):
    half = [s / 2 for s in size]
    broken = rng.sample(range(len(CORNER_SIGNS)), wear.broken_corners)
    points = []
    for index, signs in enumerate(CORNER_SIGNS):
        corner = [signs[a] * half[a] + rng.uniform(-wear.jitter, wear.jitter) for a in range(3)]
        break_depth = min(size) * rng.uniform(*wear.broken_share) if index in broken else 0.0
        for axis in range(3):
            cut = list(corner)
            cut[axis] -= signs[axis] * (break_depth or rng.uniform(*wear.chip))
            points.append(Vector(cut))
    for axis in range(3):
        for sign in (-1, 1):
            face = [rng.uniform(-0.5, 0.5) * half[a] for a in range(3)]
            face[axis] = sign * (half[axis] + rng.uniform(0.0, wear.belly))
            points.append(Vector(face))
    add_hull(mesh, [matrix @ point for point in points], slot)


def chunk(mesh, size, matrix, slot, rng, points=11):
    """A rough broken lump: the hull of random points near the surface of a box."""
    cloud = []
    for index in range(points):
        signs = CORNER_SIGNS[index % len(CORNER_SIGNS)]
        cloud.append(Vector([signs[a] * size[a] / 2 * rng.uniform(0.5, 1.1) for a in range(3)]))
    add_hull(mesh, [matrix @ point for point in cloud], slot)


def add_hull(mesh, points, slot):
    """The convex hull of the points as flat-shaded faces."""
    hull = bmesh.new()
    verts = [hull.verts.new(point) for point in points]
    bmesh.ops.convex_hull(hull, input=verts)
    middle = sum(points, Vector()) / len(points)
    for face in hull.faces:
        corners = [vert.co.copy() for vert in face.verts]
        outward = face.calc_center_median() - middle
        face.normal_update()
        mesh.poly(corners, slot, face.normal if face.normal.dot(outward) >= 0 else -face.normal)
    hull.free()


@dataclass(frozen=True)
class Bar:
    """A long worn stone: its cross-section (across, up) in order round it, how ragged its two ends are broken
    (metres along it, at the start and the end), its roll about its own length (radians) and how far its surface
    wanders."""

    section: tuple
    ragged: tuple = (0.0, 0.0)
    roll: float = 0.0
    jitter: float = 0.008


def chamfered_square(width, chamfer):
    half, cut = width / 2, width / 2 - chamfer
    return ((-cut, -half), (cut, -half), (half, -cut), (half, cut), (cut, half), (-cut, half), (-half, cut),
            (-half, -cut))


def worn_bar(mesh, path, bar, slot, rng):
    """The bar's section swept through the path's points (its ends and any bends or joints between)."""
    path = [Vector(point) for point in path]
    along = (path[-1] - path[0]).normalized()
    across = along.cross(UP)
    across = across.normalized() if across.length > 1e-3 else Vector((0.0, 1.0, 0.0))
    turn = Matrix.Rotation(bar.roll, 3, along)
    across, over = turn @ across, turn @ across.cross(along).normalized()
    rings = []
    for index, centre in enumerate(path):
        ragged = bar.ragged[0] if index == 0 else (bar.ragged[1] if index == len(path) - 1 else 0.0)
        rings.append([centre + across * (u + rng.uniform(-bar.jitter, bar.jitter))
                      + over * (v + rng.uniform(-bar.jitter, bar.jitter)) + along * rng.uniform(-ragged, ragged)
                      for u, v in bar.section])
    _skin_bar(mesh, rings, path, slot)
    _cap(mesh, rings[0], path[0] - along * rng.uniform(0.0, bar.ragged[0]), -along, slot)
    _cap(mesh, rings[-1], path[-1] + along * rng.uniform(0.0, bar.ragged[1]), along, slot)


def _skin_bar(mesh, rings, path, slot):
    count = len(rings[0])
    for (near, far), (start, end) in zip(zip(rings, rings[1:]), zip(path, path[1:])):
        for k in range(count):
            corners = [near[k], near[(k + 1) % count], far[(k + 1) % count], far[k]]
            outward = sum(corners, Vector()) / 4 - (start + end) / 2
            mesh.poly(corners[:3], slot, outward)
            mesh.poly([corners[0], corners[2], corners[3]], slot, outward)


def _cap(mesh, ring, centre, facing, slot):
    for k in range(len(ring)):
        mesh.poly([ring[k], ring[(k + 1) % len(ring)], centre], slot, facing)
