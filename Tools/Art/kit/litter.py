"""Loose debris as real geometry: broken bricks, slabs of fallen plaster, crumbs and curled dead leaves, gathered in
one mesh per model with named material slots, and a height map that lets pieces rest on each other instead of floating.
"""
import math

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector, noise

SMOOTH_ANGLE = math.radians(45)
CARD_CELLS = 2  # a leaf card is a grid of this many quads each way, so it can curl
CHUNK_CUTS = 3
CHUNK_ROUGHNESS = 0.14  # share of a chunk's smallest side its surface is pushed in and out by
CORNER_WEAR = 0.12  # share of the way a chunk's corners are drawn in towards its middle
BREAK_DEPTH = 0.22  # share of a brick's length its broken end wanders by
CARD_KEEP = (0.6, 0.5, 0.5)  # kit.weeds' KEEP_ATTRIBUTE for cards that are not weeds
KEEP_ATTRIBUTE = "Keep"


def pose(position, yaw=0.0, pitch=0.0, roll=0.0):
    return Matrix.Translation(position) @ Euler((pitch, roll, yaw), "XYZ").to_matrix().to_4x4()


class SlotMesh:
    """One bmesh whose faces name their material slot; faces without UVs of their own get box-projected UVs in
    metres when the mesh is turned into an object."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.slots = []
        self.mapped = set()
        self.cards = set()

    def face(self, verts, slot, uvs=None):
        face = self.bm.faces.new(verts)
        if slot not in self.slots:
            self.slots.append(slot)
        face.material_index = self.slots.index(slot)
        if uvs is not None:
            for loop, uv in zip(face.loops, uvs):
                loop[self.uv].uv = uv
            self.mapped.add(face)
        return face

    def poly(self, points, slot, uvs=None):
        return self.face([self.bm.verts.new(p) for p in points], slot, uvs)

    def clamp(self, inside):
        """Moves every vertex by inside(position) -> position, to keep pieces out of walls and floors."""
        for vert in self.bm.verts:
            vert.co = inside(vert.co)

    def to_object(self, name):
        self.bm.normal_update()
        for face in self.bm.faces:
            face.smooth = True
            if face not in self.mapped:
                box_uvs(face, self.uv)
        for edge in self.bm.edges:
            angle = edge.calc_face_angle(None)
            edge.smooth = angle is not None and angle < SMOOTH_ANGLE
        cards = [face in self.cards for face in self.bm.faces]
        data = bpy.data.meshes.new(name)
        self.bm.to_mesh(data)
        self.bm.free()
        write_card_keep(data, cards)
        for slot in self.slots:
            data.materials.append(bpy.data.materials[slot])
        obj = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(obj)
        return obj


def box_uvs(face, layer):
    normal = face.normal
    axis = max(range(3), key=lambda k: abs(normal[k]))
    u, v = [k for k in range(3) if k != axis]
    for loop in face.loops:
        loop[layer].uv = (loop.vert.co[u], loop.vert.co[v])


def write_card_keep(data, cards):
    attribute = data.color_attributes.new(KEEP_ATTRIBUTE, "BYTE_COLOR", "CORNER")
    for polygon, is_card in zip(data.polygons, cards):
        if is_card:
            for k in range(polygon.loop_start, polygon.loop_start + polygon.loop_total):
                attribute.data[k].color_srgb = (*CARD_KEEP, 1.0)


def chunk(mesh, matrix, size, slot, rng, broken_ends=0):
    """A worn block of size (x, y, z) round the matrix's origin; broken_ends: how many of its x ends snapped off."""
    temp = bmesh.new()
    bmesh.ops.create_cube(temp, size=1.0)
    bmesh.ops.subdivide_edges(temp, edges=temp.edges[:], cuts=CHUNK_CUTS, use_grid_fill=True)
    offset = Vector((rng.uniform(-50, 50), rng.uniform(-50, 50), rng.uniform(-50, 50)))
    rough = CHUNK_ROUGHNESS * min(size)
    verts = {}
    for vert in temp.verts:
        unit = vert.co.copy()
        extremes = sum(abs(c) > 0.49 for c in unit)
        point = Vector((unit.x * size[0], unit.y * size[1], unit.z * size[2]))
        if extremes > 1:
            point *= 1.0 - CORNER_WEAR * (extremes - 1) * 0.5
        point.x += break_offset(unit, offset, broken_ends) * size[0]
        jitter = noise.noise_vector(point * 38.0 + offset) * rough + noise.noise_vector(point * 95.0 + offset) * rough * 0.6
        verts[vert.index] = mesh.bm.verts.new(matrix @ (point + jitter))
    for face in temp.faces:
        mesh.face([verts[v.index] for v in face.verts], slot)
    temp.free()


def break_offset(unit, offset, broken_ends):
    is_broken = (broken_ends > 0 and unit.x > 0.49) or (broken_ends > 1 and unit.x < -0.49)
    if not is_broken:
        return 0.0
    wander = noise.noise(Vector((unit.y * 2.7, unit.z * 2.7, unit.x)) + offset)
    return -math.copysign(BREAK_DEPTH * abs(wander) * 1.6, unit.x)


def plaster_slab(mesh, matrix, radius, thickness, rng, slots=("LitterPlaster", "PlasterEdge")):
    """A flake of fallen plaster: a ragged outline, a slightly warped face (slots[0]) and a pale broken edge."""
    face_slot, edge_slot = slots
    corners = rng.randint(5, 8)
    stretch = rng.uniform(0.55, 1.0)
    outline = []
    for k in range(corners):
        angle = math.tau * (k + rng.uniform(-0.3, 0.3)) / corners
        reach = radius * rng.uniform(0.6, 1.25)
        outline.append((math.cos(angle) * reach, math.sin(angle) * reach * stretch))
    ragged = []
    for (ax, ay), (bx, by) in zip(outline, outline[1:] + outline[:1]):
        push = rng.uniform(0.86, 1.14)
        ragged += [(ax, ay), ((ax + bx) / 2 * push, (ay + by) / 2 * push)]
    warp = radius * 0.1
    top = [mesh.bm.verts.new(matrix @ Vector((x, y, thickness / 2 + rng.uniform(-warp, warp) * 0.4))) for x, y in ragged]
    low = [mesh.bm.verts.new(matrix @ Vector((x * 0.9, y * 0.9, -thickness / 2))) for x, y in ragged]
    centre = mesh.bm.verts.new(matrix @ Vector((0.0, 0.0, thickness / 2 + warp * 0.3)))
    for k in range(len(ragged)):
        n = (k + 1) % len(ragged)
        mesh.face([top[k], top[n], centre], face_slot)
        mesh.face([low[k], low[n], top[n], top[k]], edge_slot)
    mesh.face(low[::-1], edge_slot)


def crumb(mesh, centre, size, slot, rng):
    """A tiny angular bit: a jittered, squashed octahedron."""
    axes = ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
    turn = Euler((0.0, 0.0, rng.uniform(0, math.tau))).to_matrix()
    height = rng.uniform(0.45, 0.8)
    points = []
    for axis in axes:
        direction = Vector(axis) * size / 2 * rng.uniform(0.6, 1.4)
        direction.z *= height
        points.append(mesh.bm.verts.new(Vector(centre) + turn @ direction))
    for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
        mesh.face([points[a], points[b], points[4]], slot)
        mesh.face([points[b], points[a], points[5]], slot)


def card(mesh, matrix, size, uv_rect, slot, curl=(0.0, 0.0, 0.0)):
    """A leaf card of size (width, length) lying in the matrix's XY plane and showing uv_rect. curl: (cup across,
    bend along, twist), each as a share of its size."""
    width, length = size
    cup, bend, twist = curl
    u0, v0, u1, v1 = uv_rect
    rows = []
    for j in range(CARD_CELLS + 1):
        row = []
        for i in range(CARD_CELLS + 1):
            s, t = i / CARD_CELLS - 0.5, j / CARD_CELLS - 0.5
            z = cup * width * 4 * s * s + bend * length * 4 * t * t + twist * width * 4 * s * t
            vert = mesh.bm.verts.new(matrix @ Vector((s * width, t * length, z)))
            row.append((vert, (u0 + (u1 - u0) * (s + 0.5), v0 + (v1 - v0) * (t + 0.5))))
        rows.append(row)
    for low, high in zip(rows, rows[1:]):
        for i in range(CARD_CELLS):
            corners = (low[i], low[i + 1], high[i + 1], high[i])
            face = mesh.face([c[0] for c in corners], slot, [c[1] for c in corners])
            mesh.cards.add(face)


class HeightStack:
    """The top of what lies on the ground, on a grid, so a new piece rests on the ones under it."""

    CELL = 0.02

    def __init__(self, ground):
        self.ground = ground
        self.tops = {}

    def top_at(self, x, y):
        key = (round(x / self.CELL), round(y / self.CELL))
        return self.tops.get(key, self.ground(x, y))

    def rest(self, x, y, radius, thickness):
        """The height the underside of a piece lands at (its footprint a disc), recording its top."""
        steps = max(1, round(radius / self.CELL))
        keys = [(round(x / self.CELL) + i, round(y / self.CELL) + j)
                for i in range(-steps, steps + 1) for j in range(-steps, steps + 1) if i * i + j * j <= steps * steps]
        heights = sorted(self.tops.get(k, self.ground(k[0] * self.CELL, k[1] * self.CELL)) for k in keys)
        base = heights[int(len(heights) * 0.6)]
        for key, k in ((key, key) for key in keys):
            self.tops[key] = max(self.tops.get(k, 0.0), base + thickness * 0.8)
        return base
