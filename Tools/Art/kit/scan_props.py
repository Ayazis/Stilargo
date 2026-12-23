"""Scanned props: loaded into an editable bmesh, deformed (shortened, widened, broken, posed) and appended to a prop's
mesh under one `Scan<Model>` slot, keeping the scan's own UVs."""
import bmesh
import bpy
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX


def load(path):
    """The FBX's meshes as {name: (bmesh, material names)} in world space; the imported objects are removed again."""
    before = set(bpy.data.objects)
    materials_before = set(bpy.data.materials)
    bpy.ops.import_scene.fbx(filepath=str(path))
    imported = [obj for obj in bpy.data.objects if obj not in before]
    bpy.context.view_layer.update()
    parts = {}
    for obj in imported:
        if obj.type != "MESH":
            continue
        part = bmesh.new()
        part.from_mesh(obj.data)
        part.transform(obj.matrix_world)
        parts[obj.name] = (part, [slot.name for slot in obj.data.materials])
    for obj in imported:
        bpy.data.objects.remove(obj)
    for material in set(bpy.data.materials) - materials_before:
        bpy.data.materials.remove(material)
    return parts


def merged(parts):
    """All parts of a loaded scan as one bmesh."""
    result = bmesh.new()
    for part, _ in parts.values():
        data = bpy.data.meshes.new("part")
        part.to_mesh(data)
        result.from_mesh(data)
        bpy.data.meshes.remove(data)
    return result


def append(mesh, part, slot_of, matrix=None):
    """Adds the part to a prop's mesh; `slot_of` is a slot name, or one per material index of the scan."""
    data = bpy.data.meshes.new("scan")
    part.to_mesh(data)
    if matrix is not None:
        data.transform(matrix)
    slots = [slot_of] if isinstance(slot_of, str) else slot_of
    indices = [MATERIAL_INDEX[slots[min(p.material_index, len(slots) - 1)]] for p in data.polygons]
    data.polygons.foreach_set("material_index", indices)
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def loose_parts(part):
    """The connected pieces of a bmesh, largest first, each as a list of verts."""
    seen, pieces = set(), []
    for start in part.verts:
        if start in seen:
            continue
        seen.add(start)
        piece, queue = [], [start]
        while queue:
            vert = queue.pop()
            piece.append(vert)
            for edge in vert.link_edges:
                other = edge.other_vert(vert)
                if other not in seen:
                    seen.add(other)
                    queue.append(other)
        pieces.append(piece)
    return sorted(pieces, key=len, reverse=True)


def bounds(verts):
    low = Vector([min(v.co[a] for v in verts) for a in range(3)])
    high = Vector([max(v.co[a] for v in verts) for a in range(3)])
    return low, high


def delete(part, verts):
    bmesh.ops.delete(part, geom=list(verts), context="VERTS")


def delete_where(part, predicate):
    """Deletes every loose piece whose (low, high) bounds satisfy `predicate`; returns how many went."""
    doomed = [piece for piece in loose_parts(part) if predicate(*bounds(piece))]
    delete(part, [v for piece in doomed for v in piece])
    return len(doomed)


def move_sides(verts, axis, shift, keep):
    """Moves everything beyond `keep` from the middle by `shift` and stretches only the middle, so legs, posts and tube
    sections keep their thickness while the piece gets longer (or, with a negative shift, shorter)."""
    for vert in verts:
        value = vert.co[axis]
        if abs(value) >= keep:
            vert.co[axis] += shift if value > 0 else -shift
        else:
            vert.co[axis] += shift * value / keep


def move_bars(part, axis, factor, max_width):
    """Spreads the thin pieces (bars, wires) rigidly, so their sections stay round; returns the verts it moved."""
    moved = set()
    for piece in loose_parts(part):
        low, high = bounds(piece)
        if high[axis] - low[axis] > max_width:
            continue
        offset = (low[axis] + high[axis]) / 2 * (factor - 1.0)
        for vert in piece:
            vert.co[axis] += offset
        moved.update(piece)
    return moved


def bisect_off(part, point, normal, verts=None):
    """Cuts the part (or only the given verts' piece) with a plane and throws away the side the normal points to."""
    chosen = list(verts) if verts is not None else list(part.verts)
    edges = {e for v in chosen for e in v.link_edges}
    faces = {f for v in chosen for f in v.link_faces}
    result = bmesh.ops.bisect_plane(part, geom=chosen + list(edges) + list(faces), plane_co=Vector(point),
                                    plane_no=Vector(normal), clear_outer=True)
    rim = [item for item in result["geom_cut"] if isinstance(item, bmesh.types.BMEdge)]
    if rim:
        bmesh.ops.holes_fill(part, edges=rim)


def transform(part, matrix, verts=None):
    bmesh.ops.transform(part, matrix=matrix, verts=list(verts) if verts is not None else list(part.verts))


def stand_on_floor(part, centre=(0.0, 0.0)):
    """Moves the part so it rests on z = 0 with the middle of its footprint at `centre`."""
    low, high = bounds(part.verts)
    offset = Vector((centre[0] - (low.x + high.x) / 2, centre[1] - (low.y + high.y) / 2, -low.z))
    part.transform(Matrix.Translation(offset))
