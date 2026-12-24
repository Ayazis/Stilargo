"""Carved stone, sculpted rather than assembled: shapes are fused and smoothed by a voxel remesh, weathered by moving
their surface, then thinned. A fallen robed figure and leaning gravestones."""
import math

import bpy
from mathutils import Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX
from kit import stone_ruin as ruin
from kit.props import new_mesh
from remains_debris_core import (Pile, block, earth, in_disc, loft, moss, place, rng, rod, seeded, solid, spread,
                                 stone, tufts)
from remains_street_moves import copied, cut, decimated, merge


def fused(source, voxel):
    """The overlapping closed shapes of `source` as one smooth skin."""
    data = bpy.data.meshes.new("rough")
    source.bm.to_mesh(data)
    obj = bpy.data.objects.new("rough", data)
    bpy.context.collection.objects.link(obj)
    modifier = obj.modifiers.new("fuse", "REMESH")
    modifier.mode, modifier.voxel_size = "VOXEL", voxel
    skin = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    result = new_mesh()
    result.bm.from_mesh(skin)
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)
    bpy.data.meshes.remove(skin)
    return result


def weathered(mesh, shape, pitting):
    """Moves every vert to shape(position, normal), then pits and rounds the surface."""
    mesh.bm.normal_update()
    moves = [(vert, shape(vert.co.copy(), vert.normal.copy())) for vert in mesh.bm.verts]
    for vert, target in moves:
        erosion = noise.noise(target * 14.0) * 0.6 + noise.noise(target * 41.0) * 0.4
        vert.co = target + vert.normal * min(0.0, erosion) * pitting * 2.0
    return mesh


def stone_coat(mesh, moss_amount=0.2):
    """Pale stone where the rain washes it, grimed beneath, moss lying on top."""
    mesh.bm.normal_update()
    for face in mesh.bm.faces:
        centre = face.calc_center_median()
        patch = noise.noise(centre * 8.5 + Vector((3.0, 1.0, 2.0)))
        if face.normal.z > 0.55 and patch > 0.5 - moss_amount:
            slot = "Moss"
        elif face.normal.z < -0.1 or patch < -0.3:
            slot = "StoneDark"
        else:
            slot = "Stone"
        face.material_index = MATERIAL_INDEX[slot]
    return mesh


def ellipsoid(mesh, centre, radii, rings=8, sides=14):
    levels = [[Vector(centre) + Vector((math.cos(math.tau * k / sides) * math.sin(math.pi * i / rings) * radii[0],
                                        math.sin(math.tau * k / sides) * math.sin(math.pi * i / rings) * radii[1],
                                        -math.cos(math.pi * i / rings) * radii[2])) for k in range(sides)]
              for i in range(1, rings)]
    loft(mesh, levels, "Stone")


def body_of_rings(mesh, levels, sides=24):
    """(height, half width, half depth, back-to-front offset) rings of a standing form."""
    loft(mesh, [[Vector((math.cos(math.tau * k / sides) * w, y + math.sin(math.tau * k / sides) * d, z))
                 for k in range(sides)] for z, w, d, y in levels], "Stone")


def limb(mesh, points, radii):
    def radius(share):
        at = share * (len(radii) - 1)
        low = min(int(at), len(radii) - 2)
        return radii[low] + (radii[low + 1] - radii[low]) * (at - low)

    rod(mesh, points, radius, "Stone", sides=12)


def robed_figure():
    """A figure in a long hooded mantle, hands folded at the breast, 1.8 m, facing -Y."""
    rough = new_mesh()
    body_of_rings(rough, ((0.0, 0.31, 0.25, 0.0), (0.12, 0.28, 0.22, 0.0), (0.5, 0.23, 0.18, 0.0),
                          (0.82, 0.215, 0.16, 0.0), (1.02, 0.175, 0.13, 0.0), (1.22, 0.215, 0.15, -0.01),
                          (1.4, 0.245, 0.13, 0.0), (1.5, 0.17, 0.1, 0.0), (1.56, 0.075, 0.07, 0.0)))
    ellipsoid(rough, (0.0, -0.015, 1.655), (0.098, 0.11, 0.135))
    ellipsoid(rough, (0.0, 0.045, 1.685), (0.14, 0.13, 0.155))
    body_of_rings(rough, ((0.55, 0.2, 0.06, 0.15), (1.0, 0.22, 0.08, 0.11), (1.38, 0.24, 0.09, 0.07),
                          (1.58, 0.13, 0.09, 0.07), (1.74, 0.09, 0.08, 0.06)))
    for side in (-1, 1):
        shoulder, elbow = Vector((side * 0.2, 0.01, 1.4)), Vector((side * 0.285, -0.035, 1.08))
        hand = Vector((side * 0.035, -0.19, 1.21))
        limb(rough, [shoulder, shoulder.lerp(elbow, 0.5) + Vector((side * 0.025, 0, 0)), elbow], (0.085, 0.073, 0.082))
        limb(rough, [elbow, elbow.lerp(hand, 0.55), hand], (0.082, 0.064, 0.032))
        limb(rough, [elbow.lerp(hand, 0.3), elbow + Vector((side * -0.04, -0.04, -0.3))], (0.075, 0.025))
    ellipsoid(rough, (0.0, -0.195, 1.245), (0.048, 0.045, 0.085))
    figure = fused(rough, 0.014)
    rough.bm.free()
    return weathered(figure, _drapery_and_wear, 0.012)


def _drapery_and_wear(point, normal):
    """Deep folds down the skirt and mantle; the face ground flat by a century of weather."""
    angle = math.atan2(point.y, point.x)
    if point.z < 1.02 or (point.z < 1.4 and abs(angle - math.pi / 2) < 0.9):
        hang = min(1.0, (1.08 - min(point.z, 1.0)) * 1.6)
        fold = math.sin(angle * 13.0 + 2.2 * noise.noise(Vector((angle * 2.0, point.z * 1.5, 0.0))))
        flat = Vector((normal.x, normal.y, 0.0))
        point += flat * (fold - 0.25 * fold * fold) * 0.024 * hang
    if point.z > 1.56 and point.y < -0.088:
        point.y = -0.088 + (point.y + 0.088) * 0.2
    return point


BREAK_HEIGHT = 0.52


@seeded
def statue_fallen(mesh):
    """Broken at the knees: its skirts still stand on the plinth, the rest lies on its back in front."""
    figure = robed_figure()
    normal = Vector((0.14, -0.1, 1.0))
    stub = cut(copied(figure), (0.0, 0.0, BREAK_HEIGHT), normal, "Stone", ragged=0.035, seed="knees")
    fallen = cut(figure, (0.0, 0.0, BREAK_HEIGHT), -normal, "Stone", ragged=0.035, seed="knees")
    top = plinth(mesh, place((-0.55, 0.28, 0.0), (1.5, -3.0, 9)))
    merge(mesh, stone_coat(decimated(stub, 1800)), top)
    lying = (place((0.2, -0.16, 0.135), (0, 0, -62)) @ place(turn=(-86, 0, 0)) @ place(turn=(0, 9, 0))
             @ Matrix.Translation((0.0, 0.0, -1.14)))
    merge(mesh, stone_coat(_laid(fallen, lying)))
    earth(mesh, (0.05, -0.05), (1.1, 0.72), 0.055, grit="Stone")
    pile = Pile()
    for _ in range(30):
        x, y = in_disc((1.15, 0.78))
        side = rng.uniform(0.035, 0.14)
        shape = (side, side * 0.7, side * 0.5)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")
    moss(mesh, [(-0.55, 0.0, 0.1), (-0.8, 0.45, 0.1), (0.3, -0.5, 0.1), (0.75, 0.25, 0.1), (-0.1, 0.45, 0.09)])
    tufts(mesh, 24, (1.08, 0.74))
    ruin.weed(mesh, (-0.92, -0.05), 0.33, slot="Olive")


def _laid(part, matrix):
    """The part thinned and moved into place, so a coat put on afterwards puts its moss on what faces the sky."""
    thinned = decimated(part, 6500)
    thinned.bm.transform(matrix)
    return thinned


def plinth(mesh, matrix):
    """A moulded pedestal; returns the matrix of its top."""
    for width, depth, height, z in ((0.82, 0.7, 0.14, 0.05), (0.66, 0.54, 0.08, 0.15), (0.6, 0.5, 0.36, 0.36),
                                    (0.7, 0.58, 0.07, 0.57), (0.64, 0.54, 0.05, 0.63)):
        block(mesh, (width, depth, height), matrix @ place((0.0, 0.0, z)), "Stone", chip=0.018)
    return matrix @ place((0.0, 0.0, 0.64))


def extruded(mesh, outline, depth):
    """An upright slab from its front outline of (x, z) points."""
    n = len(outline)
    points = [(x, side * depth / 2, z) for side in (-1, 1) for x, z in outline]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    faces += [((k + 1) % n, k, n + k, n + (k + 1) % n) for k in range(n)]
    solid(mesh, points, faces, "Stone")


def arc(centre_z, radius, from_degrees, to_degrees, steps=9, squeeze=1.0, centre_x=0.0):
    angles = [math.radians(from_degrees + (to_degrees - from_degrees) * k / steps) for k in range(steps + 1)]
    return [(centre_x + math.cos(a) * radius, centre_z + math.sin(a) * radius * squeeze) for a in angles]


def round_head(width, height):
    half = width / 2
    return [(-half, 0.0), (half, 0.0), *arc(height - half, half, 0, 180)]


def shouldered_head(width, height):
    half, crown = width / 2, width * 0.34
    shoulder = height - crown - 0.04
    return [(-half, 0.0), (half, 0.0), (half, shoulder), (crown, shoulder + 0.02), *arc(height - crown, crown, 0, 180),
            (-crown, shoulder + 0.02), (-half, shoulder)]


def pointed_head(width, height):
    half = width / 2
    spring = height - width * 0.72
    return [(-half, 0.0), (half, 0.0), *arc(spring, width, 0, 58, 7, centre_x=-half)[:-1], (0.0, height),
            *arc(spring, width, 122, 180, 7, centre_x=half)[1:]]


def broken_head(width, height):
    half = width / 2
    return [(-half, 0.0), (half, 0.0), (half, height * 0.72), (half * 0.45, height * 0.9), (half * 0.1, height * 0.66),
            (-half * 0.35, height * 0.62), (-half * 0.6, height * 0.8), (-half, height * 0.76)]


def cross_form(width, height):
    arm, half, low = width * 0.16, width / 2, height - width * 0.82
    return [(-arm * 1.35, 0.0), (arm * 1.35, 0.0), (arm, low), (half, low), (half, low + arm * 2.1), (arm, low + arm * 2.1),
            (arm * 1.15, height), (-arm * 1.15, height), (-arm, low + arm * 2.1), (-half, low + arm * 2.1),
            (-half, low), (-arm, low)]


def headstone(mesh, form, size, matrix, budget=800):
    """One weathered stone with a sunk, blank panel, set by `matrix` at its foot."""
    width, height, depth = size
    rough = new_mesh()
    outline = form(width, height)
    extruded(rough, outline, depth)
    if form is cross_form:
        ring = [(math.cos(math.tau * k / 20) * width * 0.34, 0.0,
                 height - width * 0.82 + width * 0.16 + math.sin(math.tau * k / 20) * width * 0.34) for k in range(21)]
        rod(rough, ring, depth * 0.3, "Stone", sides=8)
    skin = fused(rough, 0.012)
    rough.bm.free()

    def shape(point, normal):
        sunk_panel = (form is not cross_form and normal.y < -0.6 and abs(point.x) < width * 0.33
                      and height * 0.3 < point.z < height * 0.66)
        if sunk_panel:
            point.y += 0.012
        point += normal * noise.noise(point * 9.0 + Vector((width * 31.0, 0.0, 0.0))) * 0.012
        return point

    part = decimated(weathered(skin, shape, 0.01), budget)
    part.bm.transform(matrix)
    merge(mesh, stone_coat(part, moss_amount=0.24))


def grave(mesh, form, size, position, turn, mound=True):
    x, y = position
    headstone(mesh, form, size, place((x, y, -0.1), turn))
    if mound:
        earth(mesh, (x + spread(0.04), y - 0.45), (0.27, 0.42), rng.uniform(0.07, 0.11))
    ruin.grass(mesh, [(x + spread(size[0] * 0.7), y + spread(0.13)) for _ in range(9)], (4, 8), (0.1, 0.24))
    moss(mesh, [(x + spread(0.25), y - 0.12 + spread(0.08), rng.uniform(0.05, 0.09))])


def fragments(mesh, centre, radii, count):
    pile = Pile()
    for _ in range(count):
        x, y = in_disc(radii, centre)
        side = rng.uniform(0.04, 0.13)
        shape = (side, side * 0.7, side * 0.4)
        stone(mesh, shape, pile.rest(x, y, rng.uniform(0, 360), shape, jitter=25.0), "Stone")


@seeded
def gravestones_a(mesh):
    grave(mesh, round_head, (0.52, 0.98, 0.12), (-0.78, 0.18), (-9, -7, 6))
    grave(mesh, shouldered_head, (0.6, 1.08, 0.11), (0.02, 0.3), (6, 3, -4))
    grave(mesh, pointed_head, (0.46, 0.9, 0.11), (0.77, 0.2), (-17, 11, -9))
    fragments(mesh, (0.0, -0.1), (1.05, 0.5), 18)
    tufts(mesh, 18, (1.1, 0.68), (0.0, -0.1))


@seeded
def gravestones_b(mesh):
    grave(mesh, broken_head, (0.56, 0.92, 0.12), (-0.8, 0.22), (7, 5, 9))
    headstone(mesh, round_head, (0.5, 0.42, 0.11), place((-0.72, -0.28, 0.13), (-93, 8, 24)), 450)
    grave(mesh, cross_form, (0.64, 1.3, 0.12), (0.03, 0.34), (-11, -9, 5))
    grave(mesh, round_head, (0.44, 0.7, 0.13), (0.78, 0.2), (14, 17, -12))
    fragments(mesh, (-0.7, -0.15), (0.55, 0.35), 16)
    tufts(mesh, 18, (1.12, 0.7), (0.0, -0.08))
