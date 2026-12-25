"""Surgery on aged scans for the rooms package: take a scan apart, break, bend and drop its pieces, and put the
model together again. A piece is a scan placed upright, footprint centred, bottom at z = 0, front towards -Y."""
import math
from typing import NamedTuple

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

from canal_kit import MATERIAL_INDEX
from kit.aged_scan import UPRIGHT, Scanned, add_scan
from kit.props import about, at, dent, new_mesh

WELD_DIGITS = 3


class Island(NamedTuple):
    """Faces that hang together: a leg, a cushion, a door panel."""
    faces: list
    low: Vector
    high: Vector

    @property
    def centre(self):
        return (self.low + self.high) / 2

    @property
    def size(self):
        return self.high - self.low


def scan(name, scan_id, recipe, damage=0.5, parts=None, height=None, tris=None):
    """An aged scan as a piece; the same `name` shares one sheet. `tris` caps the triangle count."""
    mesh = new_mesh()
    add_scan(mesh, name, Scanned(scan_id, recipe, UPRIGHT, height, damage, parts))
    piece = Piece(mesh.bm)
    if tris:
        piece.reduce(tris)
    return piece


def bounds_of(verts):
    points = [vert.co for vert in verts]
    return (Vector([min(p[a] for p in points) for a in range(3)]),
            Vector([max(p[a] for p in points) for a in range(3)]))


def _verts_of(faces):
    return list({vert for face in faces for vert in face.verts})


class Piece:
    def __init__(self, bm):
        self.bm = bm

    # ------------------------------------------------------------ looking

    def bounds(self):
        return bounds_of(self.bm.verts)

    def islands(self, faces=None):
        """Connected faces, welded by position, biggest first."""
        faces = list(self.bm.faces) if faces is None else faces
        parent = {}

        def root(key):
            while parent.setdefault(key, key) != key:
                parent[key] = parent[parent[key]]
                key = parent[key]
            return key

        def key_of(vert):
            return tuple(round(c, WELD_DIGITS) for c in vert.co)

        for face in faces:
            first = root(key_of(face.verts[0]))
            for vert in face.verts[1:]:
                parent[root(key_of(vert))] = first
        groups = {}
        for face in faces:
            groups.setdefault(root(key_of(face.verts[0])), []).append(face)
        found = [Island(group, *bounds_of(_verts_of(group))) for group in groups.values()]
        return sorted(found, key=lambda island: -len(island.faces))

    def inside(self, low, high):
        """The faces of every island that lies wholly between the corners."""
        return [face for island in self.islands()
                if all(low[a] <= island.low[a] and island.high[a] <= high[a] for a in range(3))
                for face in island.faces]

    def within(self, low, high):
        """The faces whose every corner lies between the corners, whatever they hang on to."""
        return [face for face in self.bm.faces
                if all(low[a] <= vert.co[a] <= high[a] for vert in face.verts for a in range(3))]

    def where(self, predicate):
        """The faces whose centre passes `predicate(centre)`."""
        return [face for face in self.bm.faces if predicate(face.calc_center_median())]

    def of_slot(self, *words):
        """The faces in a scan slot whose material suffix is one of `words`."""
        wanted = {index for name, index in MATERIAL_INDEX.items()
                  if name.startswith("Scan") and name.endswith(words)}
        return [face for face in self.bm.faces if face.material_index in wanted]

    def height_at(self, x, y):
        """The top of the piece above (x, y), or the floor."""
        tree = BVHTree.FromBMesh(self.bm)
        hit = tree.ray_cast(Vector((x, y, 10.0)), Vector((0.0, 0.0, -1.0)))
        return hit[0].z if hit[0] is not None else 0.0

    # ------------------------------------------------------------ cutting

    def slice(self, axis, value):
        """Adds a cut line where the plane axis = value crosses, so that faces can be told apart there."""
        point, normal = [0.0, 0.0, 0.0], [0.0, 0.0, 0.0]
        point[axis], normal[axis] = value, 1.0
        geom = list(self.bm.verts) + list(self.bm.edges) + list(self.bm.faces)
        bmesh.ops.bisect_plane(self.bm, geom=geom, plane_co=point, plane_no=normal)

    def remove(self, faces):
        bmesh.ops.delete(self.bm, geom=list(faces), context="FACES")
        return self

    def take(self, faces):
        """Splits the faces off into a piece of their own, where they were."""
        self.bm.faces.index_update()
        wanted = {face.index for face in faces}
        other = self.bm.copy()
        bmesh.ops.delete(other, geom=[f for i, f in enumerate(other.faces) if i not in wanted], context="FACES")
        bmesh.ops.delete(self.bm, geom=list(faces), context="FACES")
        return Piece(other)

    def keep(self, faces):
        kept = set(faces)
        return self.remove([face for face in self.bm.faces if face not in kept])

    def reduce(self, tris):
        count = sum(len(face.verts) - 2 for face in self.bm.faces)
        if count <= tris:
            return self
        data = bpy.data.meshes.new("reduce")
        self.bm.to_mesh(data)
        obj = bpy.data.objects.new("reduce", data)
        bpy.context.collection.objects.link(obj)
        obj.modifiers.new("reduce", "DECIMATE").ratio = tris / count
        evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        reduced = bpy.data.meshes.new_from_object(evaluated)
        self.bm.free()
        self.bm = bmesh.new()
        self.bm.from_mesh(reduced)
        bpy.data.objects.remove(obj)
        bpy.data.meshes.remove(data)
        bpy.data.meshes.remove(reduced)
        return self

    def repaint(self, faces, material):
        for face in faces:
            face.material_index = MATERIAL_INDEX[material]
        return self

    # ------------------------------------------------------------ moving

    def move(self, matrix, faces=None):
        """Transforms the whole piece, or only `faces`, which are then torn free."""
        if faces is None:
            verts = list(self.bm.verts)
        else:
            torn = bmesh.ops.split(self.bm, geom=list(faces))["geom"]
            verts = [item for item in torn if isinstance(item, bmesh.types.BMVert)]
        bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)
        return self

    def swing(self, faces, point, rx=0.0, ry=0.0, rz=0.0):
        """Turns `faces` around a hinge point."""
        return self.move(about(point, rx=rx, ry=ry, rz=rz), faces)

    def turn(self, rx=0.0, ry=0.0, rz=0.0):
        """Turns the whole piece about its middle."""
        low, high = self.bounds()
        return self.move(about((low + high) / 2, rx=rx, ry=ry, rz=rz))

    def topple(self, towards, degrees):
        """Leans the whole piece over in the floor direction (x, y)."""
        axis = Vector((0.0, 0.0, 1.0)).cross(Vector((towards[0], towards[1], 0.0))).normalized()
        return self.move(Matrix.Rotation(math.radians(degrees), 4, axis))

    def settle(self, x=None, y=None, z=0.0):
        """Rests the piece's lowest point at height z, centred on x and y where given."""
        low, high = self.bounds()
        shift = Vector((0.0 if x is None else x - (low.x + high.x) / 2,
                        0.0 if y is None else y - (low.y + high.y) / 2, z - low.z))
        return self.move(at(*shift))

    def sag(self, centre, radius, depth):
        dent(list(self.bm.verts), centre, radius, (0.0, 0.0, -depth))
        return self

    def warp(self, function):
        """Moves every vert to function(co)."""
        for vert in self.bm.verts:
            vert.co = function(vert.co.copy())
        return self

    def into(self, mesh):
        data = bpy.data.meshes.new("piece")
        self.bm.to_mesh(data)
        mesh.bm.from_mesh(data)
        bpy.data.meshes.remove(data)


def assemble(*pieces, mesh=None):
    """One grounded model from the pieces (and whatever `mesh` already holds): footprint centred, lowest point on
    the floor."""
    mesh = new_mesh() if mesh is None else mesh
    for piece in pieces:
        piece.into(mesh)
    low, high = bounds_of(mesh.bm.verts)
    shift = at(-(low.x + high.x) / 2, -(low.y + high.y) / 2, -low.z)
    bmesh.ops.transform(mesh.bm, matrix=shift, verts=list(mesh.bm.verts))
    return mesh
