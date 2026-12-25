"""Moves the street package makes with scans: stand them somewhere, repeat, thin, dent, cut and snap them."""
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX, UV_LAYER
from kit.aged_scan import Scanned, add_scan, load_scan
from kit.props import new_mesh

CUT_REACH = 0.002


def scan_mesh(name, entry):
    """A prop mesh holding one posed scan, its footprint centred on the origin and standing on the ground."""
    mesh = new_mesh()
    add_scan(mesh, name, entry)
    loose = [vert for vert in mesh.bm.verts if not vert.link_faces]
    bmesh.ops.delete(mesh.bm, geom=loose, context="VERTS")
    return mesh


def scan_in_place(name, entry, origin=(0.0, 0.0, 0.0)):
    """Upright scan parts left where the scan set has them, measured from `origin`, so parts keep fitting together."""
    pieces, _ = load_scan(entry.scan_id, entry.parts)
    points = [vert.co.copy() for part, _ in pieces for vert in part.verts]
    for part, _ in pieces:
        part.free()
    low, high = bounds_of(points)
    mesh = scan_mesh(name, entry)
    offset = Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, low.z)) - Vector(origin)
    mesh.bm.transform(Matrix.Translation(offset))
    return mesh


def bounds_of(points):
    return (Vector([min(p[a] for p in points) for a in range(3)]),
            Vector([max(p[a] for p in points) for a in range(3)]))


def bounds(mesh):
    return bounds_of([vert.co for vert in mesh.bm.verts])


def merge(target, part, matrix=None):
    """Adds a copy of `part`, moved by `matrix`, to `target`; the part can be merged again elsewhere."""
    data = bpy.data.meshes.new("part")
    part.bm.to_mesh(data)
    if matrix is not None:
        data.transform(matrix)
    target.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def copied(mesh):
    result = new_mesh()
    merge(result, mesh)
    return result


def rested(mesh, sink=0.0):
    """Sets the mesh down so its lowest point is `sink` under the ground."""
    low, _ = bounds(mesh)
    mesh.bm.transform(Matrix.Translation((0.0, 0.0, -low.z - sink)))
    return mesh


def triangles(mesh):
    return sum(len(face.verts) - 2 for face in mesh.bm.faces)


def decimated(mesh, limit):
    """The mesh collapsed to about `limit` triangles, UVs and slots kept."""
    if triangles(mesh) <= limit:
        return mesh
    data = bpy.data.meshes.new("dense")
    mesh.bm.to_mesh(data)
    obj = bpy.data.objects.new("dense", data)
    bpy.context.collection.objects.link(obj)
    modifier = obj.modifiers.new("thin", "DECIMATE")
    modifier.ratio = limit / triangles(mesh)
    thinned = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    result = new_mesh()
    result.bm.from_mesh(thinned)
    bpy.data.objects.remove(obj)
    bpy.data.meshes.remove(data)
    bpy.data.meshes.remove(thinned)
    return result


def subdivided(mesh, longest_edge, rounds=2):
    for _ in range(rounds):
        long_edges = [edge for edge in mesh.bm.edges if edge.calc_length() > longest_edge]
        if long_edges:
            bmesh.ops.subdivide_edges(mesh.bm, edges=long_edges, cuts=1, use_grid_fill=True)
    return mesh


def dented(mesh, centre, radius, push):
    """Pushes the verts within `radius` of `centre` along the vector `push`, most in the middle."""
    centre, push = Vector(centre), Vector(push)
    for vert in mesh.bm.verts:
        share = 1.0 - (vert.co - centre).length / radius
        if share > 0.0:
            vert.co += push * share * share * (3.0 - 2.0 * share)
    return mesh


def crumpled(mesh, amount, cell, seed):
    """Every vert shoved about by smooth noise with features `cell` metres across."""
    for vert in mesh.bm.verts:
        vert.co += noise.noise_vector(vert.co / cell + Vector((seed, 0.0, 0.0))) * amount
    return mesh


def reslotted(faces, mesh, slot):
    """Gives faces another slot and clears their UVs, so kit.remains maps them afresh in metres."""
    uv = mesh.bm.loops.layers.uv.get(UV_LAYER)
    for face in faces:
        face.material_index = MATERIAL_INDEX[slot]
        for loop in face.loops:
            loop[uv].uv = (0.0, 0.0)


def cut(mesh, point, normal, cap_slot, ragged=0.0, seed="cut"):
    """Removes everything on the `normal` side of the plane, closes the wound with `cap_slot` and roughens its rim."""
    rng = random.Random(seed)
    point, normal = Vector(point), Vector(normal).normalized()
    geometry = list(mesh.bm.verts) + list(mesh.bm.edges) + list(mesh.bm.faces)
    bmesh.ops.bisect_plane(mesh.bm, geom=geometry, plane_co=point, plane_no=normal, clear_outer=True)
    rim = [edge for edge in mesh.bm.edges
           if edge.is_boundary and all(abs((v.co - point).dot(normal)) < CUT_REACH for v in edge.verts)]
    caps = bmesh.ops.holes_fill(mesh.bm, edges=rim)["faces"]
    reslotted(caps, mesh, cap_slot)
    for vert in {v for edge in rim for v in edge.verts}:
        vert.co += normal * rng.uniform(-ragged, ragged)
    return mesh


def washed(sheet, share, colour, smooth=None):
    """Paints the whole sheet `share` of the way to a colour."""
    sheet.paint(np.full(len(sheet.position), share, dtype=np.float32), colour, smooth=smooth)
