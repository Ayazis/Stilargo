"""Shapes the Civic package's built models share: extruded outlines, swept mouldings, chains, concrete footings."""
import math
import random

import bmesh
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX
from kit.foot_bank import foot_bank
from kit.props import paint_face, tube

GROUND_SLOTS = {"Grass": "Moss", "GardenSoil": "Moss"}


def prism(mesh, outline, depth, material, matrix=None, bevel=0.0):
    """A (x, z) outline, anticlockwise seen from -Y, pushed `depth` along Y and centred on it, its rim chamfered."""
    part = bmesh.new()
    front = [part.verts.new((x, -depth / 2, z)) for x, z in outline]
    face = part.faces.new(front)
    pushed = bmesh.ops.extrude_face_region(part, geom=[face])
    bmesh.ops.translate(part, vec=(0.0, depth, 0.0),
                        verts=[item for item in pushed["geom"] if isinstance(item, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(part, faces=part.faces)
    if bevel > 0.0:
        sharp = [edge for edge in part.edges
                 if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > math.radians(35)]
        bmesh.ops.bevel(part, geom=sharp, offset=bevel, segments=2, affect="EDGES", profile=0.6,
                        clamp_overlap=True)
    return adopt(mesh, part, material, matrix)


def adopt(mesh, part, material, matrix=None):
    """Copies a plain bmesh into the prop under one slot, moved by `matrix`; returns the new verts."""
    part.verts.index_update()
    matrix = Matrix.Identity(4) if matrix is None else matrix
    verts = [mesh.bm.verts.new(matrix @ vert.co) for vert in part.verts]
    for face in part.faces:
        paint_face(mesh, [verts[vert.index] for vert in face.verts], material)
    part.free()
    return verts


def sweep(mesh, path, profile, material, closed=False, up=(0.0, 0.0, 1.0)):
    """Runs a closed (across, up) profile along the path, mitred at the corners: mouldings, stone bars, rails."""
    points = [Vector(p) for p in path]
    up = Vector(up)
    rings = []
    for i, point in enumerate(points):
        before = points[i - 1] if i > 0 or closed else point
        after = points[(i + 1) % len(points)] if i < len(points) - 1 or closed else point
        incoming = (point - before).normalized() if point != before else (after - point).normalized()
        outgoing = (after - point).normalized() if after != point else incoming
        tangent = (incoming + outgoing).normalized()
        side = up.cross(tangent).normalized()
        widen = 1.0 / max(0.4, tangent.dot(outgoing))
        lift = tangent.cross(side)
        rings.append([mesh.bm.verts.new(point + side * a * widen + lift * b) for a, b in profile])
    count = len(profile)
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for low, high in pairs:
        for k in range(count):
            n = (k + 1) % count
            paint_face(mesh, [low[k], low[n], high[n], high[k]], material)
    if not closed:
        paint_face(mesh, rings[0][::-1], material)
        paint_face(mesh, rings[-1], material)
    verts = [vert for ring in rings for vert in ring]
    faces = list({face for vert in verts for face in vert.link_faces})
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)
    return verts


def arc(centre, radius, start, end, steps, plane="xz"):
    """Points of an arc, degrees anticlockwise, in the named plane."""
    across, along = "xyz".index(plane[0]), "xyz".index(plane[1])
    points = []
    for i in range(steps + 1):
        angle = math.radians(start + (end - start) * i / steps)
        point = list(centre)
        point[across] += radius * math.cos(angle)
        point[along] += radius * math.sin(angle)
        points.append(Vector(point))
    return points


def chain(mesh, path, link=0.07, wire=0.006, material="RustedMetal"):
    """Oval links threaded along the path, each turned a quarter against its neighbour."""
    points = [Vector(p) for p in path]
    lengths = [(b - a).length for a, b in zip(points, points[1:])]
    total = sum(lengths)
    step = link * 0.68
    for i in range(int(total / step)):
        walked, segment = i * step + link * 0.4, 0
        while segment < len(lengths) - 1 and walked > lengths[segment]:
            walked -= lengths[segment]
            segment += 1
        direction = (points[segment + 1] - points[segment]).normalized()
        centre = points[segment] + direction * walked
        side = direction.orthogonal().normalized()
        side = Matrix.Rotation(math.radians(90 * (i % 2) + 12), 3, direction) @ side
        oval = [centre + direction * (link / 2) * math.cos(a) + side * (link * 0.27) * math.sin(a)
                for a in (math.tau * k / 8 for k in range(8))]
        tube(mesh, oval, wire, material, sides=5, closed=True)


def footing(mesh, at_point, size, tilt=(0.0, 0.0), seed=1):
    """A rough cast concrete block round the foot of a post; its top sits at `at_point` + half a height."""
    rng = random.Random(f"footing {seed}")
    part = bmesh.new()
    sides = 9
    rings = []
    for height, swell in ((-0.5, 0.82), (-0.2, 1.05), (0.34, 1.0), (0.5, 0.78)):
        rings.append([part.verts.new((math.cos(a) * size / 2 * swell * rng.uniform(0.88, 1.12),
                                      math.sin(a) * size / 2 * swell * rng.uniform(0.88, 1.12),
                                      height * size + rng.uniform(-0.012, 0.012)))
                      for a in (math.tau * k / sides for k in range(sides))])
    for low, high in zip(rings, rings[1:]):
        for k in range(sides):
            n = (k + 1) % sides
            part.faces.new((low[k], low[n], high[n], high[k]))
    part.faces.new(rings[0][::-1])
    part.faces.new(rings[-1])
    matrix = Matrix.Translation(at_point) @ Matrix.Rotation(math.radians(tilt[0]), 4, "X") \
        @ Matrix.Rotation(math.radians(tilt[1]), 4, "Y")
    return adopt(mesh, part, "OldConcrete", matrix)


def soil(mesh, centre, footprint, seed, reach=0.14, height=None):
    """A small moss and soil bank, without tufts of its own slot."""
    foot_bank(mesh, footprint, seed, reach=reach, height=height, centre=centre, tufts=0)


def fold(mesh, moves=GROUND_SLOTS):
    """Faces of one slot join another, to stay within the draw-call budget."""
    table = {MATERIAL_INDEX[old]: MATERIAL_INDEX[new] for old, new in moves.items()}
    for face in mesh.bm.faces:
        face.material_index = table.get(face.material_index, face.material_index)
    return mesh
