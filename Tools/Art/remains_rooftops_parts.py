"""Small shared moves of the Rooftops models."""
import math
from contextlib import contextmanager

from mathutils import Matrix, Vector

from canal_kit import MATERIAL_INDEX
from kit.props import at, box, lathe, move_since, tube
from kit.swept_tube import bent_tube


@contextmanager
def moved(mesh, matrix):
    """Everything built inside is moved by `matrix` afterwards."""
    start = len(mesh.bm.verts)
    yield
    move_since(mesh, start, matrix)


@contextmanager
def lying(mesh, matrix):
    """Builds, turns by `matrix`, then lets the whole lot down until its lowest point touches the ground."""
    start = len(mesh.bm.verts)
    yield
    move_since(mesh, start, matrix)
    mesh.bm.verts.ensure_lookup_table()
    verts = mesh.bm.verts[start:]
    low = min(v.co.z for v in verts)
    xs, ys = [v.co.x for v in verts], [v.co.y for v in verts]
    move_since(mesh, start, Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -low)))


def ring(mesh, centre, radius, thickness, material, axis="Z", steps=24, sides=6, arc=math.tau):
    """A hoop of round bar round `axis`; `arc` below a full turn leaves it broken."""
    centre = Vector(centre)
    first, second = {"Z": (0, 1), "Y": (0, 2), "X": (1, 2)}[axis]
    closed = arc >= math.tau
    count = steps if closed else steps + 1
    points = []
    for i in range(count):
        angle = arc * i / steps
        point = centre.copy()
        point[first] += math.cos(angle) * radius
        point[second] += math.sin(angle) * radius
        points.append(point)
    tube(mesh, points, thickness, material, sides, closed=closed)


def bar(mesh, points, radius, material, bend=0.04, sides=6):
    bent_tube(mesh, [Vector(p) for p in points], radius, material, bend, sides)


def flange(mesh, centre, radius, material, height=0.02, bolts=4):
    """A round foot plate with its bolt heads."""
    x, y, z = centre
    lathe(mesh, [(0.0, 0.0), (radius, 0.0), (radius * 0.96, height), (0.0, height)], material, at(x, y, z), 20)
    for i in range(bolts):
        angle = math.tau * i / bolts + 0.5
        box(mesh, (0.022, 0.022, 0.02), material,
            at(x + math.cos(angle) * radius * 0.76, y + math.sin(angle) * radius * 0.76, z + height + 0.008, rz=30 * i),
            0.003)


def merged_slots(mesh, moves):
    """Hands the faces of each `moves` key over to its value, to keep a model within its material slots."""
    table = {MATERIAL_INDEX[old]: MATERIAL_INDEX[new] for old, new in moves.items()}
    for face in mesh.bm.faces:
        face.material_index = table.get(face.material_index, face.material_index)
    return mesh
