"""Mesh building blocks: a bmesh with material slots, worn masonry edges, and a facade's own frame (Side)."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

from kit import state
from kit.materials import MATERIAL_INDEX, MATERIALS

# Joinery and fittings: rounded just enough to catch a highlight; the overlap clamp keeps thin parts whole.
BEVEL_WIDTH = 0.025
BEVEL_SEGMENTS = 3
# Masonry (quoins, surrounds, arches, plinth, cornice): worn, rounded stone edges wide enough to read from the RTS
# camera, 10 m and more away.
MASONRY_BEVEL_WIDTH = 0.045
MASONRY_BEVEL_SEGMENTS = 3
# Worn stone is irregular: each edge is rounded by its own share of the masonry bevel, each corner sits a little off
# true, and some corners are chipped in. Uniform rounding reads as soap, not stone.
EDGE_WEAR_RANGE = (0.5, 1.0)
CORNER_JITTER = 0.008
CHIP_CHANCE = 0.18
CHIP_DEPTH = (0.02, 0.04)
BEVEL_WEIGHT_LAYER = "bevel_weight_edge"
# After rounding, a fine noise pushes the masonry in and out along its normals: the bevelled edges (where the
# vertices are) break into chips and dips, the big flat faces stay flat.
EDGE_BREAKUP_METRES = 0.035
EDGE_BREAKUP_SCALE = 0.04
# The noise can only move vertices, so hard edges get one about this often along their length before rounding.
EDGE_BREAKUP_SPACING = 0.06
BEVEL_ANGLE = math.radians(50)  # bevels boxes, leaves the rounder leaves, flowers and pipes alone
# Edges sharper than this keep a hard crease; gentler ones (round tiles, pipes, arches) are shaded smooth.
SMOOTH_ANGLE = math.radians(50)
WELD_DISTANCE = 1e-5


class Mesh:
    """One bmesh with a material index per face."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def poly(self, corners, material, facing):
        """A single-sided face; it is flipped if needed so its visible side looks along `facing`.

        Unity culls back faces, so every open face must be wound towards where it is seen from.
        """
        return self._face([self.bm.verts.new(c) for c in corners], material, facing)

    def poly_uv(self, corners, uvs, material, facing):
        """Like poly, with a UV (in metres) per corner for UV-mapped materials."""
        verts = [self.bm.verts.new(c) for c in corners]
        uv_of = dict(zip(verts, uvs))
        face = self._face(verts, material, facing)
        for loop in face.loops:
            loop[self.uv].uv = uv_of[loop.vert]
        return face

    def tile(self, rows, material, facings, downhill):
        """A curved tile as one piece: its top surface between the lower and upper end's cross-sections (facings: the
        visible side of each strip) and the edge at its lower end, down to the underside's cross-section."""
        low, high, under = ([self.bm.verts.new(c) for c in row] for row in rows)
        for i, facing in enumerate(facings):
            self._face([low[i], low[i + 1], high[i + 1], high[i]], material, facing)
            self._face([low[i], under[i], under[i + 1], low[i + 1]], material, downhill)

    def _face(self, verts, material, facing):
        face = self.bm.faces.new(verts)
        face.material_index = MATERIAL_INDEX[material]
        face.normal_update()
        if face.normal.dot(Vector(facing)) < 0:
            face.normal_flip()
        return face

    def fill(self, loops, material, facing):
        """A flat surface bounded by loops[0], with the other loops (inside it, not touching) cut out as holes,
        triangulated; returns its faces."""
        edges = []
        for loop in loops:
            verts = [self.bm.verts.new(c) for c in loop]
            edges += [self.bm.edges.new((a, b)) for a, b in zip(verts, verts[1:] + verts[:1])]
        result = bmesh.ops.triangle_fill(self.bm, use_beauty=True, use_dissolve=False, edges=edges, normal=Vector(facing))
        faces = [element for element in result["geom"] if isinstance(element, bmesh.types.BMFace)]
        for face in faces:
            face.material_index = MATERIAL_INDEX[material]
            face.normal_update()
            if face.normal.dot(Vector(facing)) < 0:
                face.normal_flip()
        return faces

    def set_uvs(self, faces, uv_of):
        """Gives every corner of the faces the UV uv_of(position) returns."""
        for face in faces:
            for loop in face.loops:
                loop[self.uv].uv = uv_of(loop.vert.co)

    def weld(self, faces):
        """Joins the faces' corners that meet, so a surface built cell by cell shades as one smooth sheet."""
        verts = list({v for face in faces for v in face.verts})
        bmesh.ops.remove_doubles(self.bm, verts=verts, dist=WELD_DISTANCE)

    def hexahedron(self, front, back, material):
        """Two matching quads (counter-clockwise seen from the front) joined into a closed block."""
        v = [self.bm.verts.new(c) for c in list(front) + list(back)]
        for ids in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)):
            face = self.bm.faces.new([v[i] for i in ids])
            face.material_index = MATERIAL_INDEX[material]
            face.normal_update()
            centre = sum((v[i].co for i in ids), Vector()) / 4
            middle = sum((x.co for x in v), Vector()) / 8
            if face.normal.dot(centre - middle) < 0:
                face.normal_flip()

    def beam(self, start, end, section, material, up=(0, 0, 1)):
        """A square-cut beam from start to end (the middles of its ends), section (width, depth) across it, its depth
        turned towards `up`."""
        start, end = Vector(start), Vector(end)
        along = (end - start).normalized()
        across = along.cross(Vector(up))
        if across.length < 1e-6:
            across = along.orthogonal()
        across.normalize()
        depth = across.cross(along).normalized()
        half_w, half_d = section[0] / 2, section[1] / 2

        def end_quad(centre):
            return [centre - across * half_w - depth * half_d, centre + across * half_w - depth * half_d,
                    centre + across * half_w + depth * half_d, centre - across * half_w + depth * half_d]

        self.hexahedron(end_quad(start), end_quad(end), material)

    def box(self, centre, size, material):
        c = Vector(centre)
        h = Vector(size) / 2
        corner = lambda sx, sy, sz: c + Vector((sx * h.x, sy * h.y, sz * h.z))
        front = [corner(-1, -1, -1), corner(1, -1, -1), corner(1, -1, 1), corner(-1, -1, 1)]
        back = [corner(-1, 1, -1), corner(1, 1, -1), corner(1, 1, 1), corner(-1, 1, 1)]
        self.hexahedron(front, back, material)

    def cylinder(self, start, end, radius, material, segments=8):
        start, end = Vector(start), Vector(end)
        axis = end - start
        rotation = axis.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
        matrix = Matrix.Translation((start + end) / 2) @ rotation
        result = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=radius,
                                       depth=axis.length, matrix=matrix)
        self._paint(result["verts"], material)

    def lump(self, centre, size, material):
        """A squashed icosphere of size (x, y, z), for soil and pebbles."""
        matrix = Matrix.Translation(centre) @ Matrix.Diagonal((*size, 1.0))
        result = bmesh.ops.create_icosphere(self.bm, subdivisions=1, radius=0.5, matrix=matrix)
        self._paint(result["verts"], material)

    def sphere(self, centre, radius, material):
        result = bmesh.ops.create_icosphere(self.bm, subdivisions=1, radius=radius, matrix=Matrix.Translation(centre))
        self._paint(result["verts"], material)

    def _paint(self, verts, material):
        for face in {f for v in verts for f in v.link_faces}:
            face.material_index = MATERIAL_INDEX[material]

    def wear_blocks(self):
        """Knocks every block off true and gives each of its hard edges its own wear (read by a weighted bevel)."""
        for island in self._islands():
            if self._is_mortar(island[0].link_faces[0]):
                continue
            centre = sum((v.co for v in island), Vector()) / len(island)
            for vert in island:
                vert.co += Vector([state.block_rng.uniform(-CORNER_JITTER, CORNER_JITTER) for _ in range(3)])
            if state.block_rng.random() < CHIP_CHANCE:
                chipped = state.block_rng.choice(island)
                chipped.co += (centre - chipped.co).normalized() * state.block_rng.uniform(*CHIP_DEPTH)
        if state.fidelity.has_edge_breakup:
            self._split_hard_edges()
        weights = self.bm.edges.layers.float.get(BEVEL_WEIGHT_LAYER) or self.bm.edges.layers.float.new(BEVEL_WEIGHT_LAYER)
        for edge in self.bm.edges:
            edge[weights] = state.block_rng.uniform(*EDGE_WEAR_RANGE) if self._is_hard(edge) else 0.0

    @staticmethod
    def _is_mortar(face):
        return face.material_index == MATERIAL_INDEX["Mortar"]

    @classmethod
    def _is_hard(cls, edge):
        """A stone edge sharp enough to wear; mortar beds stay plain, as they only fill the joints."""
        angle = edge.calc_face_angle(None)
        return angle is not None and angle >= BEVEL_ANGLE and not any(cls._is_mortar(face) for face in edge.link_faces)

    def _split_hard_edges(self):
        """Vertices along every hard edge, so the edge breakup has something to push in and out."""
        by_cuts = {}
        for edge in self.bm.edges:
            cuts = int(edge.calc_length() / EDGE_BREAKUP_SPACING)
            if cuts > 0 and self._is_hard(edge):
                by_cuts.setdefault(cuts, []).append(edge)
        for cuts, edges in by_cuts.items():
            bmesh.ops.subdivide_edges(self.bm, edges=edges, cuts=cuts)

    def _islands(self):
        """The mesh's separate pieces (each block is its own), as lists of vertices."""
        seen, islands = set(), []
        for start in self.bm.verts:
            if start in seen:
                continue
            island, stack = [], [start]
            seen.add(start)
            while stack:
                vert = stack.pop()
                island.append(vert)
                for edge in vert.link_edges:
                    other = edge.other_vert(vert)
                    if other not in seen:
                        seen.add(other)
                        stack.append(other)
            islands.append(island)
        return islands

    def to_object(self, name, bevel=0.0, segments=BEVEL_SEGMENTS, limit="ANGLE", breakup=0.0):
        self._shade_smooth_with_creases()
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        add_material_slots(obj)
        if bevel > 0.0:
            modifier = obj.modifiers.new("Bevel", "BEVEL")
            modifier.width = bevel
            modifier.segments = segments
            # "ANGLE": every edge sharper than BEVEL_ANGLE alike; "WEIGHT": each edge by its own wear (wear_blocks).
            modifier.limit_method = limit
            modifier.angle_limit = BEVEL_ANGLE
            modifier.use_clamp_overlap = True
            # Rounded bevels between flat faces: the bevel shades smooth, the faces either side stay flat.
            modifier.harden_normals = breakup == 0.0
        if breakup > 0.0:
            add_edge_breakup(obj, breakup)
        return obj

    def _shade_smooth_with_creases(self):
        """Flat shading makes every part a hard-edged block; smooth shading with creases keeps boxes boxy."""
        for face in self.bm.faces:
            face.smooth = True
        for edge in self.bm.edges:
            angle = edge.calc_face_angle(None)
            edge.smooth = angle is not None and angle < SMOOTH_ANGLE


def add_material_slots(obj):
    """Every kit slot, in MATERIAL_INDEX order, so the parts join with matching indices."""
    for material in MATERIALS:
        obj.data.materials.append(bpy.data.materials[material])


def add_edge_breakup(obj, metres):
    """Noise along the normals breaks up the bevelled edges; weighted normals then keep the big faces flat."""
    texture = bpy.data.textures.new(f"{obj.name}Breakup", type="CLOUDS")
    texture.noise_scale = EDGE_BREAKUP_SCALE
    texture.noise_depth = 2
    displace = obj.modifiers.new("Breakup", "DISPLACE")
    displace.texture = texture
    displace.texture_coords = "GLOBAL"
    displace.direction = "NORMAL"
    displace.strength = metres
    displace.mid_level = 0.5
    weighted = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    weighted.mode = "FACE_AREA"
    weighted.keep_sharp = True


class Side:
    """A facade in its own frame: s runs along the wall from its left corner, h is height, d sticks outwards."""

    def __init__(self, index, origin, along, outward, length):
        self.index = index
        self.origin = Vector(origin)
        self.along = Vector(along)
        self.outward = Vector(outward)
        self.length = length

    def point(self, s, h, d):
        return self.origin + self.along * s + self.outward * d + Vector((0, 0, h))

    def box(self, mesh, s, h, d, size, material):
        """size = (along, up, out) around the local centre (s, h, d); square to this frame, so it turns with it."""
        hs, hh, hd = size[0] / 2, size[1] / 2, size[2] / 2
        front = [self.point(s - hs, h - hh, d + hd), self.point(s + hs, h - hh, d + hd),
                 self.point(s + hs, h + hh, d + hd), self.point(s - hs, h + hh, d + hd)]
        back = [self.point(s - hs, h - hh, d - hd), self.point(s + hs, h - hh, d - hd),
                self.point(s + hs, h + hh, d - hd), self.point(s - hs, h + hh, d - hd)]
        mesh.hexahedron(front, back, material)

    def swung(self, s, d, sign, angle):
        """A frame hinged at (s, d) on this facade: its s runs away from the hinge (sign -1: to the left) and it is
        turned off the wall by angle (radians), like a shutter swung not quite flat."""
        away = self.along * sign
        along = away * math.cos(angle) + self.outward * math.sin(angle)
        outward = self.outward * math.cos(angle) - away * math.sin(angle)
        return Side(self.index, self.point(s, 0.0, d), along, outward, self.length)

    def quad(self, mesh, s0, s1, h0, h1, d, material):
        return mesh.poly([self.point(s0, h0, d), self.point(s1, h0, d), self.point(s1, h1, d), self.point(s0, h1, d)], material, self.outward)

    def block(self, mesh, outline, d0, d1, material):
        """Extrude a four-point (s, h) outline from depth d0 to d1."""
        front = [self.point(s, h, d1) for s, h in outline]
        back = [self.point(s, h, d0) for s, h in outline]
        mesh.hexahedron(front, back, material)


FRONT, RIGHT, BACK, LEFT = range(4)


def sides():
    """The four facades of the build's rectangular footprint, counter-clockwise from the front (facing -Y)."""
    width, depth = state.layout.width, state.layout.depth
    w, d = width / 2, depth / 2
    return [
        Side(FRONT, (-w, -d, 0), (1, 0, 0), (0, -1, 0), width),
        Side(RIGHT, (w, -d, 0), (0, 1, 0), (1, 0, 0), depth),
        Side(BACK, (w, d, 0), (-1, 0, 0), (0, 1, 0), width),
        Side(LEFT, (-w, d, 0), (0, -1, 0), (-1, 0, 0), depth),
    ]
