"""Loose finds as separate meshes: a scan posed the way it would come to rest, thinned to a budget, merged into a
model and dropped onto whatever already lies there."""
import math
from typing import NamedTuple

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

from canal_kit import MATERIAL_INDEX, TEXTURE_ROOT
from kit import aged_scan
from kit.aged_scan import Pose, Scanned, add_scan, load_scan, show_sheet
from kit.props import move_since, new_mesh

HAND_BUDGET = 7000  # triangles: most finds are hand sized and barely seen
FACING_TOLERANCE = 0.02  # metres the centre of mass may lie outside the face a thing rests on
RAY_HEIGHT = 5.0


class Find(NamedTuple):
    """One scanned find. `pose` None lets it come to rest on its flattest stable side, its length along X."""
    scan_id: str
    recipe: object
    parts: object = None
    pose: Pose = None
    turn: float = 0.0
    damage: float = 0.5
    budget: int = HAND_BUDGET


def own_piece(name, find):
    """The find as its own mesh under `Scan<name>`, its sheet queued."""
    mesh, _ = _piece(name, find)
    return mesh


def shared_piece(name, find):
    """The same find reusing the sheet its own model has painted, so groups add no textures."""
    mesh, slots = _piece(name, find)
    for slot in slots:
        _borrow(slot)
    return mesh


def _piece(name, find):
    mesh = new_mesh()
    pose = find.pose or _resting_pose(find)
    pose = pose._replace(turn=pose.turn + find.turn)
    slots = add_scan(mesh, name, Scanned(find.scan_id, find.recipe, pose, None, find.damage, find.parts))
    kept = [slot for material, slot in slots.items() if not _stripped(mesh, material, slot)]
    _thin(mesh, find.budget)
    return mesh, kept


def curl(mesh, start, end, angle):
    """Bends what trails along +X (a hose) round on the floor: the arc begins at `start` and has turned `angle` degrees
    at `end`; whatever lies beyond stays rigid."""
    radius = (end - start) / math.radians(angle)
    for vert in mesh.bm.verts:
        along = vert.co.x - start
        if along <= 0.0:
            continue
        turned = min(along, end - start) / radius
        rigid = max(0.0, along - (end - start))
        across = radius - vert.co.y
        vert.co.x = start + across * math.sin(turned) + rigid * math.cos(turned)
        vert.co.y = radius - across * math.cos(turned) + rigid * math.sin(turned)


def _stripped(mesh, material, slot):
    """Flames, chimneys and the panes of broken lanterns are gone: their faces and sheet are dropped."""
    if not material.lower().endswith(("flame", "lantern_01_glass", "oil_lamp_glass")):
        return False
    index = MATERIAL_INDEX[slot]
    gone = [face for face in mesh.bm.faces if face.material_index == index]
    bmesh.ops.delete(mesh.bm, geom=gone, context="FACES")
    aged_scan._jobs.pop(slot, None)
    return True


def _borrow(slot):
    if not (TEXTURE_ROOT / slot / f"{slot}_mask.png").exists():
        return
    aged_scan._jobs.pop(slot, None)
    nodes = bpy.data.materials[slot].node_tree.nodes
    if not any(node.type == "TEX_IMAGE" for node in nodes):
        show_sheet(slot)


def centre_on_floor(mesh):
    low = [min(vert.co[a] for vert in mesh.bm.verts) for a in range(3)]
    high = [max(vert.co[a] for vert in mesh.bm.verts) for a in range(3)]
    offset = Vector((-(low[0] + high[0]) / 2, -(low[1] + high[1]) / 2, -low[2]))
    bmesh.ops.translate(mesh.bm, vec=offset, verts=mesh.bm.verts)


# ---------------------------------------------------------------- resting

def _resting_pose(find):
    """Stands the scan on the stable hull face that brings its centre of mass lowest, length along X."""
    points, centre = _points_and_centre(find)
    down = _resting_face(points, centre)
    level = down.rotation_difference(Vector((0.0, 0.0, -1.0))).to_matrix()
    flat = (points @ np.array(level).T)[:, :2]
    flat -= flat.mean(axis=0)
    _, _, axes = np.linalg.svd(flat, full_matrices=False)
    turn = Matrix.Rotation(-math.atan2(axes[0][1], axes[0][0]), 3, "Z")
    euler = (turn @ level).to_euler("YXZ")
    return Pose(tip=-math.degrees(euler.x), roll=math.degrees(euler.y), turn=math.degrees(euler.z))


def _points_and_centre(find):
    pieces, _ = load_scan(find.scan_id, find.parts)
    points, centroids, areas = [], [], []
    for part, _ in pieces:
        points.extend(vert.co.copy() for vert in part.verts)
        for face in part.faces:
            centroids.append(face.calc_center_median())
            areas.append(face.calc_area())
        part.free()
    centre = sum((c * a for c, a in zip(centroids, areas)), Vector()) / sum(areas)
    return np.array(points), centre


def _resting_face(points, centre):
    hull = bmesh.new()
    for point in points:
        hull.verts.new(point)
    bmesh.ops.convex_hull(hull, input=hull.verts)
    hull.normal_update()
    middle = Vector(points.mean(axis=0))
    best_height, best_normal = math.inf, Vector((0.0, 0.0, -1.0))
    for face in hull.faces:
        if len(face.verts) != 3 or face.calc_area() < 1e-7:
            continue
        a, b, c = (vert.co for vert in face.verts)
        normal = face.normal.copy()
        if normal.dot(a - middle) < 0:
            normal.negate()
        height = normal.dot(a - centre)
        if height < best_height and _is_over(centre + normal * height, (a, b, c)):
            best_height, best_normal = height, normal
    hull.free()
    return best_normal


def _is_over(point, triangle):
    a, b, c = triangle
    normal = (b - a).cross(c - a).normalized()
    for start, end in ((a, b), (b, c), (c, a)):
        inward = normal.cross(end - start).normalized()
        if inward.dot(point - start) < -FACING_TOLERANCE:
            return False
    return True


# ---------------------------------------------------------------- thinning and combining

def _thin(mesh, budget):
    triangles = sum(len(face.verts) - 2 for face in mesh.bm.faces)
    if triangles <= budget:
        return
    data = bpy.data.meshes.new("thin")
    mesh.bm.to_mesh(data)
    obj = bpy.data.objects.new("thin", data)
    bpy.context.scene.collection.objects.link(obj)
    obj.modifiers.new("thin", "DECIMATE").ratio = budget / triangles
    thinned = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    mesh.bm.clear()
    mesh.bm.from_mesh(thinned)
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(thinned)
    bpy.data.meshes.remove(data)


def merge(mesh, piece, matrix=None):
    """Copies a piece into the model, placed by `matrix`."""
    data = bpy.data.meshes.new("piece")
    piece.bm.to_mesh(data)
    if matrix is not None:
        data.transform(matrix)
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def nest(mesh, piece, matrix, depth):
    """Drops the piece and lets it settle `depth` into what it lands on, never under the ground."""
    start = len(mesh.bm.verts)
    drop(mesh, piece, matrix)
    mesh.bm.verts.ensure_lookup_table()
    lowest = min(vert.co.z for vert in mesh.bm.verts[start:])
    move_since(mesh, start, Matrix.Translation((0.0, 0.0, -min(depth, max(0.0, lowest)))))


def drop(mesh, piece, matrix):
    """Merges the piece at `matrix` and lets it fall (or lifts it) until it touches the ground or what lies there."""
    start = len(mesh.bm.verts)
    below = BVHTree.FromBMesh(mesh.bm)
    under = [vert.co.copy() for vert in mesh.bm.verts]
    merge(mesh, piece, matrix)
    mesh.bm.verts.ensure_lookup_table()
    mesh.bm.faces.ensure_lookup_table()
    fallen = [vert.co.copy() for vert in mesh.bm.verts[start:]]
    lift = max(_height_under(below, point) - point.z for point in fallen)
    above = _tree_of(piece, matrix)
    for point in under:
        hit = above.ray_cast(Vector((point.x, point.y, -RAY_HEIGHT)), Vector((0.0, 0.0, 1.0)))[0]
        if hit is not None:
            lift = max(lift, point.z - hit.z)
    move_since(mesh, start, Matrix.Translation((0.0, 0.0, lift)))


def _height_under(tree, point):
    hit = tree.ray_cast(Vector((point.x, point.y, RAY_HEIGHT)), Vector((0.0, 0.0, -1.0)))[0]
    return 0.0 if hit is None else max(0.0, hit.z)


def _tree_of(piece, matrix):
    vertices = [matrix @ vert.co for vert in piece.bm.verts]
    piece.bm.verts.index_update()
    polygons = [[vert.index for vert in face.verts] for face in piece.bm.faces]
    return BVHTree.FromPolygons(vertices, polygons)
