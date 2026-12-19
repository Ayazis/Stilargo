"""Low-poly rustic furniture on canal_kit's mesh and slots: chamfered boards and plank runs, panelled drawer fronts,
iron hardware, and the assembly of a piece into a floor-centred FBX with separate moving parts and socket empties.

Boards are chamfered by construction (44 triangles each) instead of by a Bevel modifier, so triangle counts stay
predictable. Conventions (Blender space, metres): Z up, the front faces -Y."""
import itertools
import math

import bmesh
import bpy
from bpy_extras.io_utils import axis_conversion
from io_scene_fbx import parse_fbx
from mathutils import Euler, Matrix, Vector

from canal_kit import MATERIAL_INDEX, Mesh
from kit.mesh_audit import audit_mesh

CHAMFER = 0.006
PLANK_GAP = 0.004
PLANK_PROUD_JITTER = 0.003  # how far a plank may sit off its neighbours' face
PLANK_WIDTH_JITTER = 0.12  # share of a plank's width
PULL_LENGTH = 0.16
PULL_THICKNESS = 0.014
PULL_STANDOFF = 0.022
KNUCKLE_RADIUS = 0.012
KNUCKLE_LENGTH = 0.09
STRAP_HEIGHT = 0.04
STRAP_THICKNESS = 0.006
AXES = (0, 1, 2)
FBX_FORWARD, FBX_UP = "-Z", "Y"
TRANSFORM_TOLERANCE = 1e-3


def chamfer_box(mesh, centre, size, material, chamfer=CHAMFER):
    """A closed box with every edge cut at 45 degrees."""
    centre, half = Vector(centre), Vector(size) / 2
    cut = min(chamfer, min(half) * 0.6)
    corners = list(itertools.product((-1, 1), repeat=3))
    verts = {}
    for corner in corners:
        for face_axis in AXES:
            point = [centre[a] + corner[a] * (half[a] - (0.0 if a == face_axis else cut)) for a in AXES]
            verts[corner, face_axis] = mesh.bm.verts.new(point)
    loops = []
    for axis in AXES:
        u, v = [a for a in AXES if a != axis]
        for sign in (-1, 1):
            loops.append([verts[_corner(axis, sign, u, a, v, b), axis] for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        for a, b in itertools.product((-1, 1), repeat=2):
            low, high = _corner(axis, -1, u, a, v, b), _corner(axis, 1, u, a, v, b)
            loops.append([verts[low, u], verts[high, u], verts[high, v], verts[low, v]])
    loops += [[verts[corner, a] for a in AXES] for corner in corners]
    for loop in loops:
        _outward_face(mesh, loop, material, centre)


def _corner(axis, sign, u, a, v, b):
    corner = [0, 0, 0]
    corner[axis], corner[u], corner[v] = sign, a, b
    return tuple(corner)


def _outward_face(mesh, verts, material, middle):
    face = mesh.bm.faces.new(verts)
    face.material_index = MATERIAL_INDEX[material]
    face.normal_update()
    if face.normal.dot(face.calc_center_median() - middle) < 0:
        face.normal_flip()


def planks(mesh, centre, size, material, rng, across, count):
    """A board face made of `count` planks laid side by side along axis `across`, of uneven width and seating."""
    proud_axis = min(AXES, key=lambda a: size[a])
    weights = [1.0 + rng.uniform(-PLANK_WIDTH_JITTER, PLANK_WIDTH_JITTER) for _ in range(count)]
    usable = size[across] - PLANK_GAP * (count - 1)
    start = centre[across] - size[across] / 2
    for weight in weights:
        width = usable * weight / sum(weights)
        plank_centre, plank_size = list(centre), list(size)
        plank_centre[across], plank_size[across] = start + width / 2, width
        plank_centre[proud_axis] += rng.uniform(-PLANK_PROUD_JITTER, PLANK_PROUD_JITTER) / 2
        chamfer_box(mesh, plank_centre, plank_size, material)
        start += width + PLANK_GAP


def recessed_slab(mesh, centre, size, material, border, depth):
    """A drawer front facing -Y: a slab of size (width, thickness, height) with a sunk panel inside a raised border."""
    width, thickness, height = size
    cx, cy, cz = centre
    front, back = cy - thickness / 2, cy + thickness / 2

    def ring(inset, y):
        half_w, half_h = width / 2 - inset, height / 2 - inset
        return [mesh.bm.verts.new((cx + sx * half_w, y, cz + sz * half_h))
                for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]

    rings = [ring(0.0, back), ring(0.0, front + CHAMFER), ring(CHAMFER, front),
             ring(border, front), ring(border + depth, front + depth)]
    loops = [[low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i]]
             for low, high in zip(rings, rings[1:]) for i in range(4)]
    for loop in (*loops, rings[-1], rings[0]):
        face = mesh.bm.faces.new(loop)
        face.material_index = MATERIAL_INDEX[material]
    faces = [face for face in {f for r in rings for v in r for f in v.link_faces}]
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)


def loft(mesh, rings, material):
    """A closed solid through rings of points (as many in each, wound alike), capped at both ends."""
    layers = [[mesh.bm.verts.new(point) for point in ring] for ring in rings]
    count = len(layers[0])
    loops = [[low[i], low[(i + 1) % count], high[(i + 1) % count], high[i]]
             for low, high in zip(layers, layers[1:]) for i in range(count)]
    faces = [mesh.bm.faces.new(loop) for loop in (*loops, layers[0], layers[-1])]
    for face in faces:
        face.material_index = MATERIAL_INDEX[material]
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)


def torus(mesh, frame, radius, tube, material, segments=10, sides=4):
    """A closed ring around the Z axis of `frame` (a 4x4 placement)."""
    rings = []
    for i in range(segments):
        angle = math.tau * i / segments
        radial = Vector((math.cos(angle), math.sin(angle), 0.0))
        rings.append([mesh.bm.verts.new(frame @ (radial * (radius + tube * math.cos(turn))
                                                 + Vector((0, 0, tube * math.sin(turn)))))
                      for turn in (math.tau * k / sides for k in range(sides))])
    faces = [mesh.bm.faces.new((a[k], b[k], b[(k + 1) % sides], a[(k + 1) % sides]))
             for a, b in zip(rings, rings[1:] + rings[:1]) for k in range(sides)]
    for face in faces:
        face.material_index = MATERIAL_INDEX[material]
    bmesh.ops.recalc_face_normals(mesh.bm, faces=faces)


def bar_pull(mesh, centre, material="Iron"):
    """A horizontal bar handle on two posts; `centre` is on the face it is screwed to, facing -Y."""
    x, y, z = centre
    half = PULL_LENGTH / 2
    mesh.box((x, y - PULL_STANDOFF, z), (PULL_LENGTH, PULL_THICKNESS, PULL_THICKNESS * 1.5), material)
    for side in (-1, 1):
        post = x + side * (half - PULL_THICKNESS)
        mesh.box((post, y - PULL_STANDOFF / 2, z), (PULL_THICKNESS, PULL_STANDOFF, PULL_THICKNESS), material)
        mesh.box((post, y - 0.003, z), (PULL_THICKNESS * 2.4, 0.006, PULL_THICKNESS * 2.8), material)


def strap_hinge(mesh, axis_point, face_y, reach, material="Iron"):
    """A knuckle on the hinge axis through `axis_point` and an iron strap on the face at face_y, running `reach` metres
    from the axis (negative: towards -X), with a pointed tip."""
    x, y, z = axis_point
    mesh.cylinder((x, y, z - KNUCKLE_LENGTH / 2), (x, y, z + KNUCKLE_LENGTH / 2), KNUCKLE_RADIUS, material, segments=8)
    towards = math.copysign(1.0, reach)
    end = x + reach
    y0, y1 = face_y - STRAP_THICKNESS, face_y
    tip = end + towards * STRAP_HEIGHT
    half = STRAP_HEIGHT / 2
    mesh.box(((x + end) / 2, (y0 + y1) / 2, z), (abs(reach), STRAP_THICKNESS, STRAP_HEIGHT), material)
    loft(mesh, [[(end, y0, z - half), (end, y1, z - half), (end, y1, z + half), (end, y0, z + half)],
                [(tip, y0, z - 0.004), (tip, y1, z - 0.004), (tip, y1, z + 0.004), (tip, y0, z + 0.004)]], material)


def new_root(name):
    return _link(bpy.data.objects.new(name, None))


def add_part(name, mesh, parent, origin=(0.0, 0.0, 0.0)):
    """The mesh (built in the piece's space) as a child of `parent` with its origin at `origin`, keeping only the
    material slots it uses."""
    obj = mesh.to_object(name)
    obj.data.transform(Matrix.Translation(-Vector(origin)))
    _drop_unused_slots(obj)
    return _attach(obj, parent, origin)


def add_socket(name, parent, position, rotation=None):
    """A named empty at `position` (piece space) under `parent`; rotation is a 3x3 matrix in piece space."""
    socket = _link(bpy.data.objects.new(name, None))
    socket.empty_display_size = 0.08
    if rotation is not None:
        socket.rotation_euler = rotation.to_euler()
    return _attach(socket, parent, position)


def _link(obj):
    bpy.context.collection.objects.link(obj)
    return obj


def _attach(obj, parent, position):
    """Parents without a parent-inverse, so the local position is what the FBX (and Unity) gets."""
    obj.parent = parent
    obj.location = Vector(position) - piece_position(parent)
    return obj


def piece_position(obj):
    """Where an object of an unrotated hierarchy sits, relative to the piece's root."""
    position = Vector()
    while obj.parent is not None:
        position += obj.location
        obj = obj.parent
    return position


def _drop_unused_slots(obj):
    mesh = obj.data
    used = sorted({polygon.material_index for polygon in mesh.polygons})
    materials = [mesh.materials[index] for index in used]
    indices = [used.index(polygon.material_index) for polygon in mesh.polygons]
    mesh.materials.clear()
    for material in materials:
        mesh.materials.append(material)
    mesh.polygons.foreach_set("material_index", indices)


def hierarchy(root):
    return [root, *root.children_recursive]


def triangle_count(obj):
    return sum(len(polygon.vertices) - 2 for polygon in obj.data.polygons)


def report(root):
    """Prints triangles, slots and audit faults of every mesh in the piece, then the piece's totals."""
    meshes = [obj for obj in hierarchy(root) if obj.type == "MESH"]
    slots = set()
    for obj in meshes:
        names = [material.name for material in obj.data.materials]
        slots.update(names)
        print(f"PART {root.name}/{obj.name}: {triangle_count(obj)} tris, slots {names}")
        result = audit_mesh(obj)
        if result.total:
            result.report(f"{root.name}/{obj.name}")
    lock_tris = {obj.name: triangle_count(obj) for obj in meshes if obj.name.startswith("Lock_")}
    # The game shows only one lock at a time.
    shown = sum(triangle_count(obj) for obj in meshes) - min(lock_tris.values(), default=0)
    print(f"PIECE {root.name}: {shown} tris shown, slots {sorted(slots)}, "
          f"audit faults {sum(audit_mesh(obj).total for obj in meshes)}")


def export_model(root, path):
    """Same FBX settings as canal_kit.export, for the root and everything under it; fails if the file's node
    transforms are not the built ones."""
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.view_layer.update()
    to_fbx = axis_conversion(to_forward=FBX_FORWARD, to_up=FBX_UP).to_4x4()
    built = {obj.name: obj.matrix_local.copy() for obj in hierarchy(root)[1:]}
    nested = [obj for obj in hierarchy(root) if obj.parent not in (None, root)]
    _offset_exporter_error(nested, to_fbx)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in hierarchy(root):
        obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward=FBX_FORWARD,
        axis_up=FBX_UP,
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="STRIP",
    )
    for obj in nested:
        obj.matrix_basis = built[obj.name]
    bpy.context.view_layer.update()
    _check_node_transforms(path, {name: to_fbx @ local @ to_fbx.inverted() for name, local in built.items()})
    print(f"Exported {path}")


def _offset_exporter_error(nested, to_fbx):
    """Blender's exporter with bake_space_transform writes a wrong transform for children of a moved child (it composes
    the parent's Blender-space transform with its FBX-space inverse). Pre-apply the inverse of that error."""
    for obj in nested:
        parent = obj.parent.matrix_local
        obj.matrix_basis = parent.inverted() @ to_fbx @ parent @ obj.matrix_local
    bpy.context.view_layer.update()


def _check_node_transforms(path, expected):
    root, _ = parse_fbx.parse(str(path))
    objects = next(element for element in root.elems if element.id == b"Objects")
    found = {}
    for model in (element for element in objects.elems if element.id == b"Model"):
        values = {prop.props[0]: Vector(prop.props[4:7]) for block in model.elems if block.id == b"Properties70"
                  for prop in block.elems if prop.props[0].startswith(b"Lcl")}
        turn = Euler([math.radians(angle) for angle in values.get(b"Lcl Rotation", Vector((0, 0, 0)))], "XYZ")
        matrix = Matrix.Translation(values.get(b"Lcl Translation", Vector())) @ turn.to_matrix().to_4x4()
        found[model.props[1].split(b"\x00")[0].decode()] = matrix
    for name, wanted in expected.items():
        if any(abs(wanted[r][c] - found[name][r][c]) > TRANSFORM_TOLERANCE for r in range(4) for c in range(4)):
            raise RuntimeError(f"{path.name}: node {name} exported as {found[name]} instead of {wanted}")
