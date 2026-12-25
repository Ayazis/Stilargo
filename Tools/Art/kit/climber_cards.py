"""A climber patch's leaf cards, shown near only: Boston ivy from the climber_cards atlas (laid out as kit.ivy_atlas), trimmed to their
leaves (kit.foliage_cards.CardCell), round the shell's edges, shingled over its clumps and at the shoots' tips. About
BRONZE_SHARE of them, in drifts, are in a slot of their own with the red-bronze albedo (make_climber_textures.py).

Vertex colours as kit.foliage_cards: red flutter weight (0 where the card holds, times its looseness), green a phase per
card, blue NEAR.
"""
import math
from dataclasses import dataclass

import bpy
from mathutils import Vector, noise

from kit import ivy_atlas
from kit.foliage_cards import NEAR, CardCell, read_alpha, write_flutter
from kit.ivy_mass import THRESHOLD
from kit.materials import TEXTURE_ROOT
from kit.weeds import cutout_material

SLOT_GREEN, SLOT_BRONZE = "ClimberLeaf", "ClimberLeafBronze"
ATLAS, BRONZE_ATLAS = "climber_cards", "climber_cards_bronze"
BRONZE_SHARE = 0.15
DRIFT_WAVES = 0.9  # red leaves come in drifts this many waves per metre, not as confetti
DRIFT_SCATTER = 0.25
ROW_HEIGHTS = (0.0, 0.5, 1.0)
DEPTH_LIMITS = (0.012, 0.345)  # metres off the surface: every card closes against it and none stands further out
CARD_GAP = 0.02  # how far a card's foot lies over the shell
# Looks: length range (m), how far the free end lifts off the surface per metre, how far it turns off hanging (radians).
RIM_SPACING = 0.25
RIM_LENGTH = (0.3, 0.48)
RIM_LIFT = (0.08, 0.3)
RIM_TURN = 0.9
RIM_PUSH = -0.04
FILL_SPACING = 0.36
FILL_LENGTH = (0.42, 0.62)
FILL_LIFT = (0.18, 0.42)
FILL_TURN = 0.55
FILL_LEVEL = 0.2  # field above THRESHOLD a filling card needs
CREST_LENGTH = (0.36, 0.52)
CREST_LIFT = (0.35, 0.55)
TIP_LENGTH = (0.34, 0.6)
TIP_LIFT = (0.05, 0.2)
TRUNK_BARE_BELOW = 1.2  # metres up the wall the filling cards leave the old stems showing
TRUNK_BARE_HALF = 0.13
ROLL = 0.22  # depth per metre across a card: no two lie in one plane
SHADE_FACE = 0.55  # a card's shading normal: its own face, the surface's normal and the sky
SHADE_SKY = 0.25


@dataclass(frozen=True)
class AtlasGrid:
    columns: int = ivy_atlas.COLUMNS
    rows: int = ivy_atlas.ROWS


class HangingCell(CardCell):
    """A cell grown from its top, where its stem is: the card's foot (t = 0) is the cell's top."""

    def __init__(self, cell, alpha):
        super().__init__(AtlasGrid(), (cell.column, ivy_atlas.ROWS - 1 - cell.row), alpha[::-1], ROW_HEIGHTS)

    def uv(self, s, t):
        u, v = super().uv(s, t)
        return u, 1.0 - v


@dataclass(frozen=True)
class Leaf:
    """One card on the patch: `cell` from `anchor` (u, v) along `heading` (a unit (du, dv)), `length` metres, its foot
    `depth` off the surface and its free end lifting `lift` per metre."""

    cell: CardCell
    anchor: Vector
    heading: Vector
    length: float
    depth: float
    lift: float
    roll: float
    looseness: float

    def rows(self):
        """Its corners as (u, v, d), atlas UV and flutter weight, a (left, right) pair per outline row."""
        foot, tip = self.cell.outline[0][0], self.cell.outline[-1][0]
        height = self.length / (tip - foot)
        width = height * self.cell.aspect
        across = Vector((self.heading.y, -self.heading.x))
        rows = []
        for t, left, right in self.cell.outline:
            along = (t - foot) * height
            pair = []
            for share in (left, right):
                offset = (share - 0.5) * width
                point = self.anchor + self.heading * along + across * offset
                depth = self.depth + along * self.lift + offset * self.roll
                pair.append(((point.x, point.y, depth), self.cell.uv(share, t), (t - foot) / (tip - foot)))
            rows.append(pair)
        return rows


def down(turn):
    """The heading hanging down, turned `turn` radians."""
    return Vector((math.sin(turn), -math.cos(turn)))


class LeafPlanner:
    """Chooses a patch's cards from its growth, its field (kit.climber_mesh.ShellField) and its shell's rims."""

    def __init__(self, growth, field, rng):
        self.growth = growth
        self.field = field
        self.rng = rng
        alpha = read_alpha(texture(ATLAS, "albedo").resolve())
        self.mats = [HangingCell(cell, alpha) for cell in ivy_atlas.MAT_CELLS]
        self.drape = HangingCell(ivy_atlas.DRAPE, alpha)
        self.tip = CardCell(AtlasGrid(), (ivy_atlas.TIP.column, ivy_atlas.TIP.row), alpha, ROW_HEIGHTS)
        self.leaves = []

    def add(self, cell, anchor, heading, length, lift, looseness):
        depth = self.field.offset(anchor.x, anchor.y) + CARD_GAP
        roll = self.rng.uniform(-ROLL, ROLL)
        self.leaves.append(Leaf(cell, anchor, heading, length, depth, lift, roll, looseness))

    def centred(self, cell, centre, heading, length_range, lift_range, looseness=ivy_atlas.CLINGS):
        length = self.rng.uniform(*length_range)
        self.add(cell, centre - heading * length * 0.5, heading, length, self.rng.uniform(*lift_range), looseness)

    def fringe(self, rims):
        """Cards over the shell's edge, apart from each other, hanging but leaning out of the mass."""
        taken = []
        order = list(rims)
        self.rng.shuffle(order)
        for rim in order:
            spot = Vector(rim.frame)
            if any((spot - other).length < RIM_SPACING for other in taken):
                continue
            taken.append(spot)
            out = self.field.coverage.outward(*spot)
            heading = down(self.rng.uniform(-0.3, 0.3) + out.x * RIM_TURN)
            self.centred(self.rng.choice(self.mats), spot + out * RIM_PUSH, heading, RIM_LENGTH, RIM_LIFT)

    def shingle(self):
        """Cards over the mass: a jittered grid, and one crest standing out of every clump's top."""
        rect = self.field.coverage.rect
        v = rect.v0 + FILL_SPACING / 2
        row = 0
        while v < rect.v1:
            u = rect.u0 + FILL_SPACING * (0.25 if row % 2 else 0.75)
            while u < rect.u1:
                spot = Vector((u + self.rng.uniform(-0.1, 0.1), v + self.rng.uniform(-0.1, 0.1)))
                if self.field.coverage.at(*spot) >= THRESHOLD + FILL_LEVEL and not self.hides_a_trunk(spot):
                    heading = down(self.rng.uniform(-FILL_TURN, FILL_TURN))
                    self.centred(self.rng.choice(self.mats), spot, heading, FILL_LENGTH, FILL_LIFT)
                u += FILL_SPACING
            v += FILL_SPACING
            row += 1
        for u, v, radius, _ in self.growth.clumps:
            if self.field.coverage.at(u, v + radius * 0.3) >= THRESHOLD:
                heading = down(self.rng.uniform(-FILL_TURN, FILL_TURN))
                self.centred(self.rng.choice(self.mats), Vector((u, v + radius * 0.15)), heading, CREST_LENGTH,
                             CREST_LIFT)

    def hides_a_trunk(self, spot):
        """Whether a card at `spot` would cover an old stem where it shows at the foot."""
        return spot.y < TRUNK_BARE_BELOW and any(
            (spot - point).length < TRUNK_BARE_HALF for points, _ in self.growth.trunks for point in points)

    def shoot_tips(self, share):
        """Climbing tips beyond the mass, on this share of the shoots that grow upwards or sideways."""
        for u, v, du, dv in self.growth.tips:
            if dv < 0.0 or self.rng.random() > share:
                continue
            length = self.rng.uniform(*TIP_LENGTH)
            heading = Vector((du, dv)).normalized()
            self.add(self.tip, Vector((u, v)) - heading * length * 0.35, heading, length, self.rng.uniform(*TIP_LIFT),
                     ivy_atlas.HANGS_FREE)

    def strands(self, spots, length_range):
        """Loose strands hanging from `spots`."""
        for spot in spots:
            heading = down(self.rng.uniform(-0.18, 0.18))
            self.add(self.drape, Vector(spot), heading, self.rng.uniform(*length_range), self.rng.uniform(0.02, 0.16),
                     ivy_atlas.HANGS_FREE)


def fit_inside(rows, rect):
    """The card shifted back inside the patch's rectangle."""
    us = [corner[0][0] for row in rows for corner in row]
    vs = [corner[0][1] for row in rows for corner in row]
    du = max(0.0, rect.u0 - min(us)) - max(0.0, max(us) - rect.u1)
    dv = max(0.0, rect.v0 - min(vs)) - max(0.0, max(vs) - rect.v1)
    low, high = DEPTH_LIMITS
    return [[((u + du, v + dv, min(max(d, low), high)), uv, weight) for (u, v, d), uv, weight in row] for row in rows]


def bronze_cards(leaves, rng):
    """The indices of the cards that turn: BRONZE_SHARE of them, in drifts."""
    drift = [noise.noise(Vector((*(leaf.anchor * DRIFT_WAVES), 3.7))) + rng.uniform(0.0, DRIFT_SCATTER)
             for leaf in leaves]
    ranked = sorted(range(len(leaves)), key=lambda k: drift[k], reverse=True)
    return set(ranked[:round(len(leaves) * BRONZE_SHARE)])


def cards_object(name, surface, rect, leaves, rng):
    """The cards as one object with their custom normals, flutter colours and two slots."""
    turned = bronze_cards(leaves, rng)
    points, faces, uvs, normals, colours, slots = [], [], [], [], [], []
    for index, leaf in enumerate(leaves):
        rows = fit_inside(leaf.rows(), rect)
        first = len(points)
        phase = rng.random()
        for row in rows:
            for (u, v, d), _, weight in row:
                points.append(surface.point(u, v, d))
                colours.append((weight * leaf.looseness, phase, NEAR))
        out = surface.normal(*leaf.anchor)
        face = (points[first + 1] - points[first]).cross(points[-2] - points[first]).normalized()
        flip = face.dot(out) < 0
        face = -face if flip else face
        shade = (face * SHADE_FACE + out * (1.0 - SHADE_FACE) + Vector((0, 0, SHADE_SKY))).normalized()
        normals += [shade] * (len(points) - first)
        for k in range(len(rows) - 1):
            a = first + 2 * k
            corners = [(a, rows[k][0]), (a + 1, rows[k][1]), (a + 3, rows[k + 1][1]), (a + 2, rows[k + 1][0])]
            if flip:
                corners.reverse()
            faces.append([vertex for vertex, _ in corners])
            uvs += [corner[1] for _, corner in corners]
            slots.append(int(index in turned))
    return mesh_object(name, (points, faces, uvs, slots), normals, colours)


def mesh_object(name, geometry, normals, colours):
    points, faces, uvs, slots = geometry
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], faces)
    layer = data.uv_layers.new(name="UVMap")
    for loop, uv in zip(layer.data, uvs):
        loop.uv = uv
    for material in leaf_materials():
        data.materials.append(material)
    data.polygons.foreach_set("material_index", slots)
    data.shade_smooth()
    data.normals_split_custom_set_from_vertices(normals)
    write_flutter(data, colours)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def texture(name, role):
    return TEXTURE_ROOT / name / f"{name}_{role}.png"


def leaf_materials():
    """The green and the red-bronze card materials, made once; both share the green atlas's normal map."""
    normal_path = texture(ATLAS, "normal")
    albedos = {SLOT_GREEN: texture(ATLAS, "albedo"), SLOT_BRONZE: texture(BRONZE_ATLAS, "albedo")}
    materials = []
    for slot, path in albedos.items():
        material = bpy.data.materials.get(slot)
        if material is None:
            image = bpy.data.images.load(str(path.resolve()))
            material = cutout_material(slot, image, (normal_path, (1.0, 1.0, 1.0)))
        materials.append(material)
    return materials
