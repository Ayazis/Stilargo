"""A model's mirror image as a model of its own, sharing its sheets: the geometry is really mirrored (no negative
scale), its winding and normals turned right, its UVs and material slots kept."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

MIRROR_X = Matrix.Scale(-1.0, 4, (1.0, 0.0, 0.0))
TANGENT_TOLERANCE_DEGREES = 5.0


def mirrored_twin(source, name):
    """A new object, the source mirrored in x."""
    mesh = source.data.copy()
    mesh.name = name
    mesh.transform(MIRROR_X)
    mesh.flip_normals()
    twin = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(twin)
    return twin


def check_twin(source):
    """Mirrors a triangulated copy of the source (tangents need triangles) and fails unless the twin's normals are the
    source's mirrored; returns the worst normal angle (degrees), the share of corners whose tangent is more than
    TANGENT_TOLERANCE_DEGREES off the source's mirrored, and the share whose bitangent sign flipped."""
    probe = triangulated_copy(source)
    twin = mirrored_twin(probe, "TwinProbe")
    a, b = corner_frames(probe), corner_frames(twin)
    bpy.data.objects.remove(probe)
    bpy.data.objects.remove(twin)
    worst_normal, astray, flipped = 0.0, 0, 0
    for key, (normal, tangent, sign) in a.items():
        twin_normal, twin_tangent, twin_sign = b[key]
        worst_normal = max(worst_normal, angle_between(MIRROR_X @ normal, twin_normal))
        astray += angle_between(MIRROR_X @ tangent, twin_tangent) > TANGENT_TOLERANCE_DEGREES
        flipped += sign != twin_sign
    if worst_normal > 1.0:
        raise ValueError(f"The mirrored twin's normals are off by {worst_normal:.1f} degrees")
    return worst_normal, astray / len(a), flipped / len(a)


def triangulated_copy(source):
    mesh = source.data.copy()
    edit = bmesh.new()
    edit.from_mesh(mesh)
    bmesh.ops.triangulate(edit, faces=edit.faces[:])
    edit.to_mesh(mesh)
    edit.free()
    copy = bpy.data.objects.new("MirrorSource", mesh)
    bpy.context.collection.objects.link(copy)
    return copy


def angle_between(a, b):
    if a.length < 1e-6 or b.length < 1e-6:
        return 0.0
    return math.degrees(a.angle(b))


def corner_frames(obj):
    """(polygon, vertex) -> the corner's (normal, tangent, bitangent sign); quads and triangles only, as the tangents
    need them."""
    mesh = obj.data
    mesh.calc_tangents(uvmap=mesh.uv_layers.active.name)
    frames = {}
    for polygon in mesh.polygons:
        for loop_index in polygon.loop_indices:
            loop = mesh.loops[loop_index]
            frames[polygon.index, loop.vertex_index] = (Vector(loop.normal), Vector(loop.tangent), loop.bitangent_sign)
    mesh.free_tangents()
    return frames
