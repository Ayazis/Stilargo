"""An old London plane that blew over years ago (build_trees.py): the trunk lying along +X from its torn root plate,
broken limbs, moss cushions along the top and a few living shoots. The origin is at the foot of the trunk.
"""
import math

from mathutils import Matrix, Vector, noise

import bmesh

import canal_kit
import card_atlas
from kit import foliage_cards
from kit.tree_wood import (UP, Branch, arched_branch, build_tube, horizontal, random_direction, skin_rings,
                           transport_frames, tube_ring)

rng = canal_kit.rng

BARK = "Bark"
DARK = "BarkDark"
SHOOT_CARDS = "PlaneLeafCard"
SHOOT_ATLAS = "plane_leaf_cards"

TRUNK = ((0.0, 0.0, 1.0), (1.9, 0.12, 0.62), (3.9, 0.3, 0.42), (5.6, 0.15, 0.42), (7.0, -0.1, 0.46))
TRUNK_RADII = (0.6, 0.5, 0.44, 0.39, 0.33)

PLATE_CENTRE = Vector((-0.3, 0.0, 0.95))
PLATE_RADII = (0.55, 1.45, 1.35)
PLATE_RAGGEDNESS = 0.55
ROOT_COUNT = 17
CLOD_COUNT = 24
CUSHION_COUNT = 95
BURL_COUNT = 9

# Limbs as (points, base radius, is broken off).
LIMBS = (
    (((2.3, 0.1, 0.8), (2.6, -0.35, 1.6), (2.75, -0.5, 2.45)), 0.2, True),
    (((3.9, 0.45, 0.5), (4.6, 1.3, 0.85), (5.1, 2.2, 0.3), (5.9, 2.8, 0.12)), 0.19, False),
    (((5.2, -0.05, 0.6), (5.9, -0.8, 1.5), (6.6, -1.4, 1.9), (7.4, -1.9, 2.0)), 0.17, False),
    (((6.9, -0.1, 0.46), (8.0, 0.55, 0.7), (8.9, 1.2, 1.25), (9.6, 1.9, 1.35)), 0.24, False),
    (((6.9, -0.1, 0.46), (8.2, -0.4, 0.38), (9.3, -0.8, 0.22), (10.2, -0.9, 0.1)), 0.23, False),
    (((6.6, -0.05, 0.55), (7.4, 0.15, 1.5), (7.7, 0.35, 2.35)), 0.19, True),
    (((8.0, 0.55, 0.7), (8.9, 0.2, 1.1), (9.8, 0.25, 0.95)), 0.11, False),
)
BARE_BRANCHES_PER_LIMB = 5
# Living shoots as (limb or -1 for the trunk, share of its length, height).
SHOOTS = ((-1, 0.55, 1.7), (-1, 0.62, 1.2), (-1, 0.86, 1.4), (1, 0.45, 1.5), (2, 0.55, 1.1), (3, 0.4, 1.4),
          (3, 0.5, 0.9), (4, 0.6, 1.2))

MOSS_THICKNESS = 0.11
MOSS_ACROSS = 8
MOSS_STEP = 0.2
MOSS_HALF_ANGLE = math.radians(78)


def smooth_branch(points, radii, segment, crook):
    """A branch through `points`, resampled every `segment` metres along a Catmull-Rom curve and roughened."""
    knots = [Vector(p) for p in points]
    padded = [knots[0] * 2 - knots[1]] + knots + [knots[-1] * 2 - knots[-2]]
    out, widths = [], []
    for k in range(len(knots) - 1):
        steps = max(1, math.ceil((knots[k + 1] - knots[k]).length / segment))
        for step in range(steps):
            t = step / steps
            point = catmull_rom(padded[k:k + 4], t)
            if out:
                point += random_direction() * crook
            out.append(point)
            widths.append(radii[k] + (radii[k + 1] - radii[k]) * t)
    return Branch(out + [knots[-1]], widths + [radii[-1]], 0)


def catmull_rom(four, t):
    a, b, c, d = four
    return 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)


def build_broken_tube(mesh, branch, sides, material):
    """A tube that ends in a splintered break: long teeth round the rim over dark rotten heartwood."""
    frames = transport_frames(branch.points)
    rings = [tube_ring(mesh, p, f, r, sides) for p, r, f in zip(branch.points, branch.radii, frames)]
    for a, b in zip(rings, rings[1:]):
        skin_rings(mesh, a, b, material)
    end, along, radius = branch.tip, branch.heading, branch.radii[-1]
    rim = [vert.co.copy() for vert in rings[-1]]
    hollow = end - along * radius * 0.6
    for k, corner in enumerate(rim):
        following = rim[(k + 1) % sides]
        middle = (corner + following) / 2
        tooth = middle.lerp(end, 0.25) + along * radius * rng.uniform(0.1, 1.9)
        outward = (middle - end).normalized()
        mesh.poly((corner, following, tooth), material, outward)
        mesh.poly((corner, tooth, hollow), DARK, along - outward)
        mesh.poly((tooth, following, hollow), DARK, along - outward)


def bare_branch(mesh, limb, share):
    """A dead side branch reaching up and out of a limb, forking once or twice."""
    start, radius, heading = limb.at(share)
    side = horizontal(heading.cross(UP)) * rng.choice((-1, 1))
    direction = (side + heading * rng.uniform(0.2, 0.9) + UP * rng.uniform(0.0, 1.3)).normalized()
    length = rng.uniform(0.7, 1.8)
    end = start + direction * length
    end.z = max(0.08, end.z)
    branch = arched_branch(start, end, (min(0.07, radius * 0.6), 0.012), 0.35, rng.uniform(-0.1, 0.35), 0.09)
    build_tube(mesh, branch, 4, BARK)
    for fork_share in (0.45, 0.75):
        point = branch.at(fork_share)[0]
        tip = point + (direction * 0.6 + random_direction()).normalized() * length * rng.uniform(0.25, 0.45)
        tip.z = max(0.05, tip.z)
        twig = arched_branch(point, tip, (0.022, 0.005), 0.25, 0.05, 0.06)
        build_tube(mesh, twig, 3, DARK)


def build_limbs(mesh):
    limbs = []
    for points, radius, is_broken in LIMBS:
        radii = [radius * (1 - (0.3 if is_broken else 0.72) * k / (len(points) - 1)) for k in range(len(points))]
        limb = smooth_branch(points, radii, 0.35, 0.05)
        if is_broken:
            build_broken_tube(mesh, limb, 9, BARK)
        else:
            build_tube(mesh, limb, 8, BARK)
        for k in range(BARE_BRANCHES_PER_LIMB if not is_broken else 2):
            bare_branch(mesh, limb, 0.25 + 0.75 * (k + rng.random()) / BARE_BRANCHES_PER_LIMB)
        limbs.append(limb)
    return limbs


# ---------------------------------------------------------------- root plate

def lump(mesh, centre, radii, material, roughness, subdivisions):
    """A rough clod: an ellipsoid of soil pushed in and out by noise."""
    result = bmesh.ops.create_icosphere(mesh.bm, subdivisions=subdivisions, radius=1.0)
    offset = random_direction() * 7.0
    for vert in result["verts"]:
        direction = vert.co.normalized()
        swell = 1 + roughness * (noise.noise(direction * 2.3 + offset) + 0.5 * noise.noise(direction * 6.0 + offset))
        vert.co = centre + Vector((direction.x * radii[0], direction.y * radii[1], direction.z * radii[2])) * swell
    for face in {f for v in result["verts"] for f in v.link_faces}:
        face.material_index = canal_kit.MATERIAL_INDEX[material]
        face.smooth = material != "Soil"


def plate_point(angle, reach, depth):
    """A point of the root plate: `angle` round the trunk, `reach` out as a share of the plate, `depth` along X."""
    return PLATE_CENTRE + Vector((depth, math.cos(angle) * PLATE_RADII[1] * reach,
                                  math.sin(angle) * PLATE_RADII[2] * reach))


def build_roots(mesh):
    """Torn roots spreading over the upturned underside of the plate and past its rim."""
    for k in range(ROOT_COUNT):
        angle = math.tau * (k + rng.uniform(-0.3, 0.3)) / ROOT_COUNT
        start = plate_point(angle, 0.05, -PLATE_RADII[0] * 1.35)
        over = plate_point(angle + rng.uniform(-0.25, 0.25), 0.65, -PLATE_RADII[0] * rng.uniform(1.05, 1.45))
        end = plate_point(angle + rng.uniform(-0.3, 0.3), rng.uniform(1.15, 1.65), rng.uniform(-0.9, 0.3))
        end.z = max(-0.1, end.z)
        thickness = rng.uniform(0.08, 0.18)
        root = smooth_branch((start, over, end), (thickness, thickness * 0.55, 0.012), 0.3, 0.08)
        build_tube(mesh, root, 5, BARK if thickness > 0.11 else DARK)
        for share in (0.55, 0.8):
            point = root.at(share)[0]
            tip = point + random_direction() * rng.uniform(0.25, 0.6) - Vector((0.2, 0, 0))
            tip.z = max(-0.05, tip.z)
            build_tube(mesh, arched_branch(point, tip, (thickness * 0.3, 0.004), 0.2, 0.0, 0.07), 3, DARK)


def build_root_plate(mesh):
    lump(mesh, PLATE_CENTRE, PLATE_RADII, "Soil", PLATE_RAGGEDNESS, 4)
    for _ in range(CLOD_COUNT):
        angle = rng.uniform(0, math.tau)
        centre = plate_point(angle, rng.uniform(0.3, 1.15), rng.uniform(-0.55, 0.45))
        centre.z = max(0.0, centre.z)
        size = rng.uniform(0.07, 0.3)
        material = "StoneDark" if rng.random() < 0.25 else "Soil"
        lump(mesh, centre, (size * 0.8, size, size * 0.85), material, 0.45, 2)
    # The earth heaved up and slumped off round the hole the roots left.
    for x, y, width in ((-1.0, -0.3, 0.9), (-0.85, 0.85, 0.6), (-0.3, -1.3, 0.5), (0.35, 0.8, 0.45)):
        lump(mesh, Vector((x, y, -0.04)), (width * 0.8, width, 0.22), "Soil", 0.6, 3)
    for _ in range(CLOD_COUNT):
        spot = Vector((rng.uniform(-1.9, 0.5), rng.uniform(-1.8, 1.8), 0.0))
        size = rng.uniform(0.04, 0.16)
        lump(mesh, spot, (size, size, size * 0.6), "Soil", 0.45, 1)
    build_roots(mesh)


# ---------------------------------------------------------------- moss

def moss_row(branch, frame_point, tangent, radius, offset):
    """One row of the moss shell across the top of the bark; where the noise is low it dips inside the wood."""
    up = (UP - tangent * UP.dot(tangent)).normalized()
    side = tangent.cross(up)
    row = []
    for k in range(MOSS_ACROSS + 1):
        angle = (k / MOSS_ACROSS * 2 - 1) * MOSS_HALF_ANGLE
        out = up * math.cos(angle) + side * math.sin(angle)
        point = frame_point + out * radius
        cover = noise.noise(point * 1.4 + offset) + 0.55 * math.cos(angle) - 0.14
        tufts = 0.6 + 0.5 * noise.noise(point * 7.0 + offset) + 0.3 * noise.noise(point * 17.0)
        height = MOSS_THICKNESS * min(1.0, cover * 2.2) * tufts if cover > 0 else -0.04
        row.append(frame_point + out * (radius + height))
    return row


def grow_moss(mesh, branch, share_end=1.0):
    offset = random_direction() * 11.0
    steps = max(2, math.ceil(branch.length * share_end / MOSS_STEP))
    rows = []
    for k in range(steps + 1):
        point, radius, tangent = branch.at(share_end * k / steps)
        rows.append(moss_row(branch, point, tangent, radius, offset))
    verts = [[mesh.bm.verts.new(p) for p in row] for row in rows]
    for a, b in zip(verts, verts[1:]):
        for k in range(MOSS_ACROSS):
            face = mesh.bm.faces.new((a[k], b[k], b[k + 1], a[k + 1]))
            face.normal_update()
            if face.normal.z < 0:
                face.normal_flip()
            face.material_index = canal_kit.MATERIAL_INDEX["Moss"]
            face.smooth = True


def moss_cushions(mesh, branch, count):
    """Rounded tufts sitting on the shell, so the moss has relief from above."""
    for _ in range(count):
        point, radius, along = branch.at(rng.uniform(0.02, 0.75))
        up = (UP - along * UP.dot(along)).normalized()
        out = Matrix.Rotation(rng.uniform(-0.9, 0.9), 3, along) @ up
        size = rng.uniform(0.05, 0.14)
        lump(mesh, point + out * (radius + size * 0.15), (size * 1.3, size, size * 0.55), "Moss", 0.45, 1)


# ---------------------------------------------------------------- living shoots

class ShootLeaves:
    def __init__(self):
        path = (canal_kit.TEXTURE_ROOT / SHOOT_ATLAS / f"{SHOOT_ATLAS}_albedo.png").resolve()
        alpha = foliage_cards.read_alpha(path)
        grid = card_atlas.PLANE_LEAF_GRID
        self.near = [foliage_cards.CardCell(grid, cell, alpha, (0.0, 0.5, 1.0)) for cell in grid.twig_cells[:3]]
        self.far = [foliage_cards.CardCell(grid, cell, alpha, (0.0, 0.5, 1.0)) for cell in grid.bough_cells]
        self.foliage = foliage_cards.CardFoliage(canal_kit.Mesh(), SHOOT_CARDS, rng)

    def add(self, cells, stem, axis, height, volume, lod):
        facing = UP * 0.8 + volume(stem) * 0.6 + random_direction() * 0.3
        self.foliage.add(foliage_cards.Card(rng.choice(cells), stem, axis, facing, height, 0.2, volume, lod))


def sprout(mesh, leaves, start, height):
    """A water sprout: an upright whip from the old wood, big young leaves up its length."""
    end = start + Vector((rng.uniform(-0.35, 0.35), rng.uniform(-0.35, 0.35), height))
    whip = arched_branch(start, end, (0.035, 0.006), 0.25, 0.1, 0.04)
    build_tube(mesh, whip, 4, DARK)
    volume = foliage_cards.BoughVolume(start.lerp(end, 0.65), (0.5, 0.5, height * 0.6), 0.5, 0.65)
    count = round(height * 14)
    for k in range(count):
        point = whip.at(0.3 + 0.7 * k / count)[0]
        azimuth = k * 2.4
        axis = Vector((math.cos(azimuth), math.sin(azimuth), rng.uniform(0.0, 0.7)))
        leaves.add(leaves.near, point, axis, rng.uniform(0.5, 0.75), volume, foliage_cards.NEAR)
    for k in range(3):
        azimuth = k * 2.1 + rng.random()
        axis = Vector((math.cos(azimuth) * 0.5, math.sin(azimuth) * 0.5, 1.0))
        leaves.add(leaves.far, whip.at(0.3)[0], axis, height * 0.9, volume, foliage_cards.FAR)


def burls(mesh, trunk):
    """Knots and swellings, so the old stem is not a smooth pipe."""
    for _ in range(BURL_COUNT):
        point, radius, along = trunk.at(rng.uniform(0.05, 0.9))
        out = (random_direction().cross(along).normalized() + UP * 0.3).normalized()
        size = radius * rng.uniform(0.3, 0.55)
        lump(mesh, point + out * (radius - size * 0.5), (size * 1.3, size, size), BARK, 0.35, 2)


def build_fallen_plane(parts):
    mesh = parts.roof
    trunk = smooth_branch(TRUNK, TRUNK_RADII, 0.4, 0.035)
    build_tube(mesh, trunk, 14, BARK)
    burls(mesh, trunk)
    limbs = build_limbs(mesh)
    build_root_plate(mesh)
    grow_moss(mesh, trunk)
    moss_cushions(mesh, trunk, CUSHION_COUNT)
    for limb, (_, _, is_broken) in zip(limbs, LIMBS):
        grow_moss(mesh, limb, 0.55 if is_broken else 0.75)
    leaves = ShootLeaves()
    for index, share, height in SHOOTS:
        branch = trunk if index < 0 else limbs[index]
        point, radius, _ = branch.at(share)
        sprout(mesh, leaves, point + UP * radius * 0.6, height)
    parts.extra.append(leaves.foliage.to_object())
