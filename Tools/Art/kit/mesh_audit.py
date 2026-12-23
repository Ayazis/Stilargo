"""Finds the faces of an exported mesh that Unity's FBX import would drop ("A polygon ... is self-intersecting and has
been discarded"), so a build can report them before Unity does: faces that cover no area, polygons whose outline
crosses itself, and polygons bent so far out of their plane that a triangulation of them folds. clean_for_export
triangulates a mesh so that none of them is left."""
from collections import Counter
from dataclasses import dataclass, field

import bmesh
from mathutils import Vector

DEGENERATE_AREA = 1e-8  # square metres: a face smaller than this covers nothing
SHORTEST_EDGE = 1e-5  # metres: corners closer than this are one corner to Unity
# A polygon bent out of its plane by more than this share of its size folds over when it is triangulated.
WARP_SHARE = 0.25
DEGENERATE = "degenerate"
SELF_INTERSECTING = "self-intersecting"
WARPED = "warped"
SAMPLES_PER_GROUP = 3  # face centres reported per material and kind, to find where they come from


@dataclass
class AuditResult:
    """Bad faces counted per (kind, material), and a few face centres of each group."""

    counts: Counter = field(default_factory=Counter)
    samples: dict = field(default_factory=dict)

    def add(self, kind, material, centre):
        key = (kind, material)
        self.counts[key] += 1
        found = self.samples.setdefault(key, [])
        if len(found) < SAMPLES_PER_GROUP:
            found.append(tuple(round(value, 2) for value in centre))

    @property
    def total(self):
        return sum(self.counts.values())

    def report(self, name):
        print(f"Polygon audit of {name}: {self.total} faces Unity would drop")
        for (kind, material), count in sorted(self.counts.items(), key=lambda item: -item[1]):
            print(f"    {kind:18} {material:24} {count:6}  e.g. at {self.samples[(kind, material)]}")


def audit_mesh(obj):
    """Every face of the object's mesh that would not survive Unity's import, by kind and material."""
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    names = [slot.material.name if slot.material else "-" for slot in obj.material_slots]
    result = AuditResult()
    for face in mesh.faces:
        kind = fault_of(face)
        if kind is not None:
            material = names[face.material_index] if face.material_index < len(names) else "-"
            result.add(kind, material, obj.matrix_world @ face.calc_center_median())
    mesh.free()
    return result


def clean_for_export(obj):
    """Cuts every face into triangles and drops those that cover nothing, so Unity has no polygon to discard; fails if
    any faulty face is left."""
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.triangulate(mesh, faces=mesh.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
    empty = [face for face in mesh.faces if fault_of(face) == DEGENERATE]
    bmesh.ops.delete(mesh, geom=empty, context="FACES")
    mesh.to_mesh(obj.data)
    mesh.free()
    result = audit_mesh(obj)
    if result.total:
        result.report(obj.name)
        raise ValueError(f"{obj.name} still has {result.total} faces Unity would drop")


def fault_of(face):
    """What is wrong with a face (DEGENERATE, SELF_INTERSECTING or WARPED), or None."""
    corners = [vert.co for vert in face.verts]
    if face.calc_area() < DEGENERATE_AREA or any((a - b).length < SHORTEST_EDGE
                                                 for a, b in zip(corners, corners[1:] + corners[:1])):
        return DEGENERATE
    if len(corners) == 3:
        return None
    normal = newell_normal(corners)
    if normal.length < DEGENERATE_AREA:
        return SELF_INTERSECTING
    normal.normalize()
    outline = projected(corners, normal)
    if crosses_itself(outline):
        return SELF_INTERSECTING
    if is_warped(corners, normal):
        return WARPED
    return None


def newell_normal(corners):
    """The polygon's area-weighted normal; near zero where its outline doubles back over itself."""
    normal = Vector()
    for a, b in zip(corners, corners[1:] + corners[:1]):
        normal += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
    return normal / 2


def projected(corners, normal):
    """The corners in 2D, in the polygon's plane."""
    across = normal.orthogonal().normalized()
    up = normal.cross(across)
    return [(corner.dot(across), corner.dot(up)) for corner in corners]


def crosses_itself(outline):
    """Whether any two edges of the outline that share no corner cross."""
    edges = list(zip(outline, outline[1:] + outline[:1]))
    count = len(edges)
    for i in range(count):
        for j in range(i + 2, count):
            if i == 0 and j == count - 1:
                continue
            if segments_cross(edges[i], edges[j]):
                return True
    return False


def segments_cross(first, second):
    (a, b), (c, d) = first, second
    return side_of(a, b, c) * side_of(a, b, d) < 0 and side_of(c, d, a) * side_of(c, d, b) < 0


def side_of(a, b, point):
    return (b[0] - a[0]) * (point[1] - a[1]) - (b[1] - a[1]) * (point[0] - a[0])


def is_warped(corners, normal):
    """Whether the corners stray from the polygon's plane by more than WARP_SHARE of its size."""
    middle = sum(corners, Vector()) / len(corners)
    size = max((corner - middle).length for corner in corners)
    return max(abs((corner - middle).dot(normal)) for corner in corners) > WARP_SHARE * size
