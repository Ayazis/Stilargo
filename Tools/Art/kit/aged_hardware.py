"""Old furniture ironmongery and turned wood on canal_kit's mesh: knobs, pulls, bolt heads, hinge plates, hasps and a
padlock (Blender space, metres; fronts face -Y)."""
import math

import bmesh
from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX
from kit.furniture import chamfer_box, loft, torus

IRON = "RustedMetal"
DARK_IRON = "CastIron"
KNOB_PROFILE = ((0.011, 0.0), (0.009, 0.007), (0.017, 0.01), (0.025, 0.014), (0.022, 0.019), (0.01, 0.022))
ROSETTE_RADIUS = 0.022
RING_RADIUS = 0.032
RING_TUBE = 0.006
BOLT_RADIUS = 0.0075
KNUCKLE_RADIUS = 0.012
KNUCKLE_LENGTH = 0.085
FRONT = Vector((0.0, -1.0, 0.0))


def lathe(mesh, origin, direction, profile, material, segments=12):
    """A turned solid: (radius, height) pairs spun about the axis from `origin` along `direction`."""
    axis = Vector(direction).normalized()
    side = axis.orthogonal().normalized()
    other = axis.cross(side)
    rings = [[Vector(origin) + axis * height
              + (side * math.cos(angle) + other * math.sin(angle)) * radius
              for angle in (math.tau * k / segments for k in range(segments))]
             for radius, height in profile]
    loft(mesh, rings, material)


def bolt(mesh, point, facing=FRONT, radius=BOLT_RADIUS, material=DARK_IRON):
    """A domed head on the face at `point`."""
    lathe(mesh, point, facing, ((radius, -0.002), (radius * 0.9, 0.003), (radius * 0.45, 0.006)), material, 8)


def knob(mesh, point):
    """A turned iron knob on a rosette, standing off the face at `point`."""
    lathe(mesh, point, FRONT, ((ROSETTE_RADIUS, -0.001), (ROSETTE_RADIUS * 0.85, 0.0045)), IRON)
    lathe(mesh, point, FRONT, KNOB_PROFILE, DARK_IRON)


def lost_knob(mesh, point):
    """What a knob leaves: the sheared screw in its hole."""
    lathe(mesh, point, FRONT, ((0.008, -0.001), (0.006, 0.002)), IRON, 8)
    lathe(mesh, point, FRONT, ((0.003, 0.0), (0.002, 0.008)), DARK_IRON, 6)


def ring_pull(mesh, point, swing=0.0):
    """A drop ring hanging from a boss on a backplate; `swing` tilts it, in radians."""
    x, y, z = point
    chamfer_box(mesh, (x, y - 0.002, z + 0.006), (0.075, 0.005, 0.045), IRON, 0.0015)
    for side in (-1, 1):
        bolt(mesh, (x + side * 0.027, y - 0.004, z + 0.006), radius=0.005)
    lathe(mesh, (x, y, z + 0.012), FRONT, ((0.011, 0.0), (0.009, 0.014), (0.004, 0.018)), DARK_IRON, 8)
    hang = (Matrix.Translation((x, y - 0.014, z + 0.012)) @ Matrix.Rotation(swing, 4, "Y")
            @ Matrix.Translation((0.0, 0.0, -RING_RADIUS)) @ Matrix.Rotation(math.radians(90), 4, "X"))
    torus(mesh, hang, RING_RADIUS, RING_TUBE, DARK_IRON, segments=16, sides=6)


def hinge(mesh, axis_point, face_y, reach):
    """A knuckle on the hinge axis through `axis_point` and a plate with three bolts on the face at `face_y`, running
    `reach` metres from the axis (negative: towards -X)."""
    x, _, z = axis_point
    for start, end in ((-0.5, -0.18), (-0.15, 0.15), (0.18, 0.5)):
        mesh.cylinder((x, axis_point[1], z + KNUCKLE_LENGTH * start), (x, axis_point[1], z + KNUCKLE_LENGTH * end),
                      KNUCKLE_RADIUS, IRON, segments=10)
    towards = math.copysign(1.0, reach)
    end = x + reach
    y = face_y - 0.0025
    loft(mesh, [_section(x, y, z, 0.034), _section(x + reach * 0.45, y, z, 0.02),
                _section(end - towards * 0.018, y, z, 0.026), _section(end, y, z, 0.008)], IRON)
    for share in (0.22, 0.55, 0.86):
        bolt(mesh, (x + reach * share, face_y - 0.005, z))


def _section(x, y, z, half_height):
    return [(x, y - 0.0025, z - half_height), (x, y + 0.0025, z - half_height),
            (x, y + 0.0025, z + half_height), (x, y - 0.0025, z + half_height)]


def padlock(mesh, placement, scale):
    """An old brass padlock hanging from the top of its shackle at `placement` (local Z up), and its keyhole."""
    placement = placement @ Matrix.Diagonal((scale, 1.0, scale, 1.0))
    shackle = placement @ Matrix.Translation((0, 0, -0.035)) @ Matrix.Rotation(math.radians(90), 4, "X")
    torus(mesh, shackle, 0.032, 0.0075, IRON, segments=16, sides=8)
    start = len(mesh.bm.verts)
    outline = ((0.036, -0.047), (0.052, -0.057), (0.058, -0.085), (0.058, -0.125), (0.047, -0.152), (0.024, -0.165))
    loft(mesh, [_padlock_section(half_width, z) for half_width, z in outline], "Bronze")
    chamfer_box(mesh, (0.0, -0.0085, -0.103), (0.03, 0.004, 0.046), IRON, 0.0015)
    chamfer_box(mesh, (0.0, -0.011, -0.11), (0.007, 0.002, 0.022), DARK_IRON, 0.0008)
    for side in (-1, 1):
        chamfer_box(mesh, (side * 0.04, -0.008, -0.068), (0.009, 0.003, 0.009), DARK_IRON, 0.001)
    mesh.bm.verts.ensure_lookup_table()
    bmesh.ops.transform(mesh.bm, matrix=placement, verts=mesh.bm.verts[start:])


def _padlock_section(half_width, z):
    return [(-half_width, -0.005, z), (-half_width * 0.8, -0.0085, z), (half_width * 0.8, -0.0085, z),
            (half_width, -0.005, z), (half_width, 0.005, z), (half_width * 0.8, 0.0085, z),
            (-half_width * 0.8, 0.0085, z), (-half_width, 0.005, z)]


def splinter(mesh, base, tip, width, material):
    """A sliver of torn wood standing off a surface from `base` to `tip`."""
    base, tip = Vector(base), Vector(tip)
    side = (tip - base).orthogonal().normalized() * width / 2
    lift = (tip - base).cross(side).normalized() * width / 4
    ring = [base - side, base + lift, base + side, base - lift]
    point = [tip + (corner - base) * 0.08 for corner in ring]
    faces = [mesh.bm.faces.new([mesh.bm.verts.new(c) for c in loop]) for loop in
             ([ring[i], ring[(i + 1) % 4], point[(i + 1) % 4], point[i]] for i in range(4))]
    faces += [mesh.bm.faces.new([mesh.bm.verts.new(c) for c in end]) for end in (ring, point)]
    for face in faces:
        face.material_index = MATERIAL_INDEX[material]
    bmesh.ops.remove_doubles(mesh.bm, verts=[v for f in faces for v in f.verts], dist=1e-6)
    bmesh.ops.recalc_face_normals(mesh.bm, faces=[f for f in faces if f.is_valid])
