"""Builds the canal-town trees (docs/CanalTownArtList.md #20, #24 and #30), concept: park-and-courtyards.png.

- `PlaneTree`: an 11 m London plane of separate bough masses with big lobed leaves, for parks and streets. Its cards
  (slot PlaneLeafCard, atlas plane_leaf_cards) hold a near and a far set and wind data; see kit/foliage_cards.py.
- `UmbrellaPine`: a stone pine, a tall leaning bare trunk under a flat, layered canopy.
- `Willow`: a weeping willow for pond sides, arching limbs hung with curtains of leaves.
- `FruitTreeA`, `FruitTreeB`, `FruitTreeC`: 3.5 m orchard and garden trees (apple, orange, pear).
- `Shrub`: a dense 1.1 m bush for gardens and planters.

Each tree is a branching skeleton of smooth tubes (slots Bark and BarkDark; Unity maps scanned bark on triplanar, so the
wood has no UVs) dressed with leaf cards: single quads UV-mapped onto a cell of the atlas make_leaf_cards.py renders
(slots LeafCard, LeafCardLight and PineCard; the material is double-sided and alpha-tested). The card normals are bent
outward from the crown so it shades as one volume instead of as many flat planes; the FBX carries them, so Unity must
import normals rather than recalculate them.
Origin at the foot of the trunk, on the ground, Z up, metres. Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_trees.py -- [--preview <folder>] [--piece Willow]
"""
import math
import sys
from dataclasses import dataclass
from pathlib import Path

import bmesh
from mathutils import Matrix, Vector

sys.path.append(str(Path(__file__).resolve().parent))
import canal_kit as kit  # noqa: E402
import card_atlas  # noqa: E402
from kit import foliage_cards  # noqa: E402

rng = kit.rng

UP = Vector((0.0, 0.0, 1.0))
# Successive side branches turn this far round their parent, so they spiral out instead of stacking (phyllotaxis).
GOLDEN_ANGLE = math.radians(137.5)
AZIMUTH_JITTER = 0.35
TRUNK_SINK = 0.2  # the trunk starts below the origin so it stays planted on uneven ground
ROOT_SWELL = 0.55  # how much wider than the trunk the foot is
ROOT_SWELL_HEIGHT = 0.4  # metres over which the root flare fades into the trunk
ROOT_LOBES = 5  # buttress roots round the foot
LOBE_SHARPNESS = 3.0  # higher makes the crown's bulges narrower
CROWN_ROUNDING = 0.7  # share of a card's normal that points out of the foliage volume rather than off the card
CLUMP_SHARE = 0.4  # of that volume normal, the part that bulges out of the card's own leaf clump
CLUMP_FLATNESS = 0.6  # leaf clumps are wider than they are tall
LEAF_MIN_HEIGHT = 0.12  # no card reaches lower, so none cuts into the ground
FRUIT_DROP = 0.06  # fruit hangs this far below the twig it grows on
FRUIT_REACH = 0.15  # and this far out of the crown, so the leaves don't hide it all
NEGLIGIBLE = 1e-4  # lengths below this count as zero (parallel vectors, a point on a centre)

# The leaf-card atlas (make_leaf_cards.py) is 2 x 2 cells. A card shows only the leafy part of its cell, so little of
# it is empty (overdraw), and keeps a few texels off the cell edge so the neighbouring cell never bleeds in.
ATLAS_TEXELS = 2048
CELL = 0.5
UV_INSET = 2 / ATLAS_TEXELS


def random_direction():
    return Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()


def horizontal(vector):
    flat = Vector((vector.x, vector.y, 0.0))
    return flat.normalized() if flat.length > NEGLIGIBLE else Vector((1.0, 0.0, 0.0))


def splay(axis, azimuth, angle):
    """`axis` tilted by `angle`, the tilt turned `azimuth` round the axis."""
    side = Matrix.Rotation(azimuth, 3, axis) @ axis.orthogonal().normalized()
    return axis * math.cos(angle) + side * math.sin(angle)


# ---------------------------------------------------------------- atlas

class AtlasCell:
    """The leafy part of one atlas cell, rect (u0, v0, u1, v1) in cell units, and where its stem is (cell units)."""

    def __init__(self, column, row, rect, stem):
        self.origin = Vector((column * CELL, row * CELL))
        self.rect = rect
        self.stem = Vector(((stem[0] - rect[0]) / (rect[2] - rect[0]), (stem[1] - rect[1]) / (rect[3] - rect[1])))

    @property
    def aspect(self):
        """Width over height; the cells are square, so this keeps the leaves undistorted."""
        return (self.rect[2] - self.rect[0]) / (self.rect[3] - self.rect[1])

    def uv(self, s, t):
        """Atlas UV of the card point (s, t), both 0..1 across and up the card."""
        u = self.rect[0] + (self.rect[2] - self.rect[0]) * s
        v = self.rect[1] + (self.rect[3] - self.rect[1]) * t
        inset = lambda x: min(max(x * CELL, UV_INSET), CELL - UV_INSET)
        return (self.origin.x + inset(u), self.origin.y + inset(v))


SPRIG_A = AtlasCell(0, 0, (0.23, 0.02, 0.77, 1.0), (0.5, 0.04))
SPRIG_B = AtlasCell(1, 0, (0.23, 0.02, 0.77, 1.0), (0.5, 0.04))
CLUSTER = AtlasCell(0, 1, (0.12, 0.11, 0.88, 0.91), (0.5, 0.51))
PINE_TUFT = AtlasCell(1, 1, (0.31, 0.18, 0.69, 0.86), (0.5, 0.195))
SPRIGS = (SPRIG_A, SPRIG_B)


# ---------------------------------------------------------------- crown volume

class Crown:
    """The space a crown fills: an ellipsoid with random bulges and dents.

    Branches stop where they leave it, so its shape becomes the tree's silhouette; it also gives the leaf cards their
    outward normals.
    """

    def __init__(self, centre, radii, lobes, lumpiness, lobe_rise=1.0):
        """`lobe_rise` below 1 keeps the bulges to the sides, for a flat-topped canopy."""
        self.centre = Vector(centre)
        self.radii = Vector(radii)
        self.lobes = []
        for _ in range(lobes):
            axis = random_direction()
            axis.z *= lobe_rise
            self.lobes.append((axis.normalized(), rng.uniform(-0.4, 1.0) * lumpiness))

    @property
    def bottom(self):
        return self.centre.z - self.radii.z

    def reach(self, direction):
        """Size of the crown along a unit direction, in ellipsoid units: 1 without bulges."""
        return 1 + sum(amount * max(0.0, direction.dot(axis)) ** LOBE_SHARPNESS for axis, amount in self.lobes)

    def depth(self, point):
        """0 at the centre, 1 on the surface, more outside."""
        q = Vector(point) - self.centre
        q = Vector((q.x / self.radii.x, q.y / self.radii.y, q.z / self.radii.z))
        return q.length / self.reach(q.normalized()) if q.length > NEGLIGIBLE else 0.0

    def contains(self, point):
        return self.depth(point) <= 1.0

    def outward(self, point):
        """The ellipsoid's normal through `point`: the way a leaf there faces out of the crown."""
        q = Vector(point) - self.centre
        gradient = Vector((q.x / self.radii.x ** 2, q.y / self.radii.y ** 2, q.z / self.radii.z ** 2))
        return gradient.normalized() if gradient.length > NEGLIGIBLE else UP.copy()

    def height_share(self, point):
        """0 at the bottom of the crown, 1 at its top."""
        return min(1.0, max(0.0, (point.z - self.bottom) / (2 * self.radii.z)))


# ---------------------------------------------------------------- skeleton

@dataclass
class Level:
    """How the branches of one order grow off their parents; lengths are fractions of the parent's length."""
    sides: int  # tube sides: round near the trunk, cheap on twigs
    count: int = 1  # branches of this order on each parent
    span: tuple = (0.3, 1.0)  # stretch of the parent they grow from, 0 = its base
    spread: tuple = (35.0, 55.0)  # degrees off the parent's axis
    length: tuple = (0.5, 0.7)
    thickness: float = 0.6  # base radius against the parent's radius at the fork
    tip: float = 0.35  # tip radius against the base radius
    segment: float = 0.5  # metres between rings
    gravity: float = 0.0  # downward bend per metre
    light: float = 0.0  # upward bend per metre (phototropism)
    wobble: float = 0.2  # random bend per metre
    upturn: float = 0.0  # lifts the starting direction, so side branches don't start out pointing at the ground
    shorten: float = 0.4  # branches near the parent's tip are up to this much shorter, as in a real crown
    clipped: bool = True  # stops where it leaves the crown


class Branch:
    """A polyline with a radius per point."""

    def __init__(self, points, radii, level):
        self.points = points
        self.radii = radii
        self.level = level
        self.distances = [0.0]
        for a, b in zip(points, points[1:]):
            self.distances.append(self.distances[-1] + (b - a).length)

    @property
    def length(self):
        return self.distances[-1]

    @property
    def tip(self):
        return self.points[-1]

    @property
    def heading(self):
        return (self.points[-1] - self.points[-2]).normalized()

    def at(self, t):
        """Point, radius and heading at fraction t of the branch's length."""
        target = t * self.length
        k = next((k for k in range(1, len(self.points)) if self.distances[k] >= target), len(self.points) - 1)
        span = self.distances[k] - self.distances[k - 1]
        f = min(1.0, max(0.0, (target - self.distances[k - 1]) / span)) if span > 0 else 0.0
        a, b = self.points[k - 1], self.points[k]
        return a.lerp(b, f), self.radii[k - 1] + (self.radii[k] - self.radii[k - 1]) * f, (b - a).normalized()


class Skeleton:
    """Grows a tree's branches order by order inside its crown."""

    def __init__(self, levels, crown):
        self.levels = levels
        self.crown = crown
        self.branches = []

    def grow(self, start, direction, length, radius, level=0):
        spec = self.levels[level]
        points = self._walk(Vector(start), Vector(direction).normalized(), length, spec)
        last = len(points) - 1
        radii = [radius * (1 - (1 - spec.tip) * k / last) for k in range(len(points))]
        branch = Branch(points, radii, level)
        self.branches.append(branch)
        if level + 1 < len(self.levels):
            self._fork(branch, level + 1)
        return branch

    def of_level(self, level):
        return [b for b in self.branches if b.level == level]

    @property
    def twig_level(self):
        return len(self.levels) - 1

    def _walk(self, start, heading, length, spec):
        steps = max(2, math.ceil(length / spec.segment))
        step = length / steps
        points = [start]
        has_entered = self.crown.contains(start)
        for _ in range(steps):
            bend = random_direction() * spec.wobble + UP * (spec.light - spec.gravity)
            heading = (heading + bend * step).normalized()
            points.append(points[-1] + heading * step)
            is_inside = self.crown.contains(points[-1])
            if spec.clipped and has_entered and not is_inside and len(points) > 2:
                break
            has_entered = has_entered or is_inside
        return points

    def _fork(self, parent, level):
        spec = self.levels[level]
        azimuth = rng.uniform(0, 2 * math.pi)
        low, high = spec.span
        for k in range(spec.count):
            t = low + (high - low) * (k + rng.uniform(0.15, 0.85)) / spec.count
            point, radius, heading = parent.at(t)
            azimuth += GOLDEN_ANGLE + rng.uniform(-AZIMUTH_JITTER, AZIMUTH_JITTER)
            direction = splay(heading, azimuth, math.radians(rng.uniform(*spec.spread))) + UP * spec.upturn
            length = parent.length * rng.uniform(*spec.length) * (1 - spec.shorten * t)
            self.grow(point, direction, length, radius * spec.thickness, level)


# ---------------------------------------------------------------- wood

def root_flare(height, angle):
    """Wider at the foot, with buttresses where the big roots go into the ground."""
    swell = ROOT_SWELL * math.exp(-max(0.0, height) / ROOT_SWELL_HEIGHT)
    return 1 + swell * (0.6 + 0.4 * math.cos(ROOT_LOBES * angle))


def transport_frames(points):
    """(tangent, normal, binormal) per point, the normal carried along without twisting the tube."""
    last = len(points) - 1
    tangents = [(points[min(k + 1, last)] - points[max(k - 1, 0)]).normalized() for k in range(len(points))]
    normal = tangents[0].orthogonal().normalized()
    frames = []
    for k, tangent in enumerate(tangents):
        if k > 0:
            normal = tangents[k - 1].rotation_difference(tangent) @ normal
            normal = (normal - tangent * normal.dot(tangent)).normalized()
        frames.append((tangent, normal, tangent.cross(normal)))
    return frames


def build_tube(mesh, branch, sides, material, has_flare=False):
    """A smooth tube along the branch that closes to a point at its tip; its open base sits inside the parent."""
    rings = []
    last = len(branch.points) - 1
    for k, (point, radius, (_, normal, binormal)) in enumerate(zip(branch.points, branch.radii, transport_frames(branch.points))):
        if k == last:
            rings.append([mesh.bm.verts.new(point)])
            continue
        ring = []
        for j in range(sides):
            angle = 2 * math.pi * j / sides
            scale = root_flare(point.z, angle) if has_flare else 1.0
            ring.append(mesh.bm.verts.new(point + (normal * math.cos(angle) + binormal * math.sin(angle)) * radius * scale))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for j in range(sides):
            n = (j + 1) % sides
            # Wound so the face normal points out of the tube (Unity culls back faces).
            verts = [a[j], a[n], b[0]] if len(b) == 1 else [a[j], a[n], b[n], b[j]]
            face = mesh.bm.faces.new(verts)
            face.material_index = kit.MATERIAL_INDEX[material]
            face.smooth = True


def build_wood(mesh, skeleton, material):
    for branch in skeleton.branches:
        build_tube(mesh, branch, skeleton.levels[branch.level].sides, material, has_flare=branch.level == 0)


def build_fruit(mesh, centre, radius, material):
    result = bmesh.ops.create_icosphere(mesh.bm, subdivisions=1, radius=radius, matrix=Matrix.Translation(centre))
    for face in {f for v in result["verts"] for f in v.link_faces}:
        face.material_index = kit.MATERIAL_INDEX[material]
        face.smooth = True


def hang_fruit(mesh, skeleton, count, radius, material):
    """Fruit at the outside of the twig-tip leaf clumps, hanging a little, so it shows between the leaves."""
    twigs = skeleton.of_level(skeleton.twig_level)
    for _ in range(count):
        tip = rng.choice(twigs).tip
        point = tip + skeleton.crown.outward(tip) * FRUIT_REACH - UP * FRUIT_DROP
        build_fruit(mesh, point, radius * rng.uniform(0.85, 1.15), material)


# ---------------------------------------------------------------- leaf cards

class Foliage:
    """Leaf cards with volume-rounded normals, kept as their own object until the tree is joined."""

    def __init__(self, crown):
        self.mesh = kit.Mesh()
        self.crown = crown
        self.normals = []
        self.cards = 0

    def card(self, stem, axis, facing, height, cell, material, clump=None):
        """A card from `stem` with its leaf tip along `axis`, turned to face `facing` as far as the axis allows.

        Cards always face out of the crown; with a double-sided material only the lighting notices. `clump` is the
        centre of the leaf clump the card belongs to: its normals then bulge out of the clump as well as the crown.
        """
        axis = axis.normalized()
        across = axis.cross(facing)
        if across.length < NEGLIGIBLE:
            across = axis.orthogonal()
        across.normalize()
        normal = across.cross(axis)
        if normal.dot(self.crown.outward(stem)) < 0:
            across, normal = -across, -normal
        width = height * cell.aspect
        grid = ((0, 0), (1, 0), (1, 1), (0, 1))
        corners = [stem + across * (s - cell.stem.x) * width + axis * (t - cell.stem.y) * height for s, t in grid]
        lift = max(0.0, LEAF_MIN_HEIGHT - min(c.z for c in corners))
        corners = [c + UP * lift for c in corners]
        self.mesh.poly_uv(corners, [cell.uv(s, t) for s, t in grid], material, normal)
        for corner in corners:
            rounded = self._volume_normal(corner, clump) * CROWN_ROUNDING + normal * (1 - CROWN_ROUNDING)
            self.normals.append(rounded.normalized())
        self.cards += 1

    def crossed(self, stem, axis, facing, height, cell, material, clump=None):
        """Two cards through the same stem at right angles, so the sprig has body from every side."""
        self.card(stem, axis, facing, height, cell, material, clump)
        self.card(stem, axis, axis.cross(facing), height, cell, material, clump)

    def _volume_normal(self, point, clump):
        outward = self.crown.outward(point)
        if clump is None or (point - clump).length < NEGLIGIBLE:
            return outward
        return (outward * (1 - CLUMP_SHARE) + (point - clump).normalized() * CLUMP_SHARE).normalized()

    def to_object(self):
        obj = self.mesh.to_object("Leaves")
        mesh = obj.data
        if len(mesh.vertices) != len(self.normals):
            raise RuntimeError(f"Leaf cards have {len(mesh.vertices)} vertices but {len(self.normals)} normals")
        mesh.shade_smooth()
        mesh.normals_split_custom_set_from_vertices(self.normals)
        print(f"{self.cards} leaf cards")
        return obj


@dataclass
class Leafing:
    """How a crown is dressed with clumps of leaf cards."""
    size: tuple  # card height range, metres
    clump_cards: int  # cards in the clump at each twig tip
    clump_radius: float  # metres
    sprig_share: float  # cards that are sprigs poking out of the clump edge rather than rosettes on its surface
    crossed_share: float  # sprigs that get a partner at right angles
    light_share: float  # clumps in the lighter, yellower slot; more of them high in the crown
    fill_cards: int = 0  # rosettes on each branch one order below the twigs, so the crown is not hollow inside
    material: str = "LeafCard"
    light_material: str = "LeafCardLight"


def pick_leaf_material(crown, point, leafing):
    """Patches of lighter leaves, more of them up top where the sun bleaches the crown."""
    chance = leafing.light_share * (0.5 + crown.height_share(point))
    return leafing.light_material if rng.random() < chance else leafing.material


def place_sprig(foliage, stem, axis, facing, leafing, material, clump=None):
    height = rng.uniform(*leafing.size)
    cell = rng.choice(SPRIGS)
    if rng.random() < leafing.crossed_share:
        foliage.crossed(stem, axis, facing, height, cell, material, clump)
    else:
        foliage.card(stem, axis, facing, height, cell, material, clump)


def leaf_facing(crown, point):
    """Leaves turn to the sky and out of the crown, each a little differently."""
    return UP * 0.8 + crown.outward(point) * 0.5 + random_direction() * 0.55


def dress_clump(foliage, centre, leafing):
    """A clump of leaves round a shoot tip: rosettes on its surface turned to the sky, sprigs poking out of its edge.

    Crowns are built of such lumps; they catch the light on top and shade underneath, which is what makes a crown
    read as a mass of foliage rather than as separate fronds.
    """
    crown = foliage.crown
    material = pick_leaf_material(crown, centre, leafing)
    radius = leafing.clump_radius * rng.uniform(0.8, 1.2)
    for _ in range(leafing.clump_cards):
        offset = random_direction() * radius * rng.uniform(0.3, 1.0)
        offset.z *= CLUMP_FLATNESS
        stem = centre + offset
        out = (offset.normalized() + crown.outward(stem) * 0.5).normalized()
        if rng.random() < leafing.sprig_share:
            place_sprig(foliage, stem, out + random_direction() * 0.4, leaf_facing(crown, stem), leafing, material, centre)
        else:
            facing = UP * 0.9 + out * 0.6 + random_direction() * 0.35
            foliage.card(stem, random_direction(), facing, rng.uniform(*leafing.size), CLUSTER, material, centre)


def fill_branch(foliage, branch, leafing):
    """Leaf rosettes along the outer part of a bigger branch, so the crown is not hollow where twigs are sparse."""
    for _ in range(leafing.fill_cards):
        point = branch.at(rng.uniform(0.45, 1.0))[0]
        material = pick_leaf_material(foliage.crown, point, leafing)
        foliage.card(point, random_direction(), leaf_facing(foliage.crown, point), rng.uniform(*leafing.size), CLUSTER,
                     material)


def dress_broadleaf(foliage, skeleton, leafing):
    for branch in skeleton.of_level(skeleton.twig_level):
        dress_clump(foliage, branch.tip, leafing)
    for branch in skeleton.of_level(skeleton.twig_level - 1):
        fill_branch(foliage, branch, leafing)


def finish_tree(parts, skeleton, bark, foliage):
    # The wood goes in the unbevelled mesh: a bevel would chew up thin tubes and leaf cards.
    build_wood(parts.roof, skeleton, bark)
    parts.extra.append(foliage.to_object())


# ---------------------------------------------------------------- plane tree

# A London plane reads as separate masses of big leaves with sky and limbs between them, so it is not grown into one
# crown volume like the other trees: each bough mass is placed, gets its own limb and is leafed only on its outside.

@dataclass(frozen=True)
class BoughRing:
    count: int
    reach: float  # metres from the trunk's axis
    height: float
    radius: float  # of a bough in the ring
    turn: float  # degrees round the trunk


PLANE_SCAFFOLD_RING = BoughRing(count=5, reach=3.9, height=6.6, radius=1.65, turn=0.0)
PLANE_UPPER_RING = BoughRing(count=5, reach=2.6, height=8.6, radius=1.55, turn=36.0)
PLANE_LOWER_RING = BoughRing(count=3, reach=3.0, height=4.9, radius=1.3, turn=40.0)
PLANE_CREST = BoughRing(count=1, reach=0.3, height=9.7, radius=1.55, turn=0.0)
PLANE_PLACE_JITTER = 0.3  # metres
PLANE_SIZE_JITTER = 0.12
BOUGH_FLATNESS = 0.6  # height of a bough against its width
BOUGH_SKY_LEAN = 0.5  # tips the bough's normals up, so its underside is not lit as if it faced the ground
BOUGH_NORMAL_SHARE = 0.72

PLANE_TRUNK_TOP = (0.15, 0.1, 5.8)
PLANE_TRUNK_RADIUS = 0.36
SCAFFOLD_FORKS = (0.56, 0.62, 0.68, 0.74, 0.8)  # where on the trunk the scaffold limbs leave it
UPPER_FORK = 0.42  # where on a scaffold limb the upper bough's limb leaves it
LOWER_FORK = 0.28
LIMB_RADIUS = 0.17
LIMB_TIP_RADIUS = 0.055
LIMB_SEGMENT = 0.65
LIMB_RISE = 0.9  # metres a limb arches above the straight line to its bough
LIMB_CROOK = 0.07  # metres of random bend; more shows as sharp kinks up close
TWIG_CROOK = 0.05

BOUGH_SPOKES = 9  # branches from a bough's limb to its outside
SPOKE_REACH = 0.72  # depth in the bough where they end; the cards reach the rest of the way
SPOKE_LOWEST = -0.3  # z of the lowest spoke's direction; none hang straight down
SPOKE_RADIUS = 0.035
SPOKE_FORKS = (0.7, 1.0)  # stretch of the limb they leave it from, so they don't all meet in one hub
TWIGS_PER_SPOKE = 2
TWIG_FORK = 0.55
TWIG_SPREAD = 0.75  # how far a twig's end wanders from its spoke's direction
TWIG_RADIUS = 0.016
CARDS_PER_TIP = 4
CARD_STEM_SPAN = (0.6, 1.0)  # stretch of the outer branch the cards grow from
NEAR_CARD_HEIGHT = (0.98, 1.2)  # metres; the atlas's leaf blades come out about a fifth of this
NEAR_CARD_BEND = 0.16
NEAR_ROWS = (0.0, 0.34, 0.7, 1.0)
FAR_ROWS = (0.0, 0.5, 1.0)
TURNED_TWIG = 3  # the twig cell with most yellowed leaves
TURNED_TWIG_SHARE = 0.18
FAR_CROWN_CARDS = 2
FAR_RIM_CARDS = 6
FAR_SIDE_CARDS = 4
FAR_BEND = 0.28
PLANE_ATLAS = "plane_leaf_cards"
PLANE_CARD_MATERIAL = "PlaneLeafCard"


@dataclass
class Bough:
    volume: foliage_cards.BoughVolume
    radius: float
    limb: Branch = None


def place_boughs(ring):
    boughs = []
    for k in range(ring.count):
        azimuth = math.radians(ring.turn) + 2 * math.pi * k / ring.count
        centre = Vector((math.cos(azimuth) * ring.reach, math.sin(azimuth) * ring.reach, ring.height))
        centre += random_direction() * PLANE_PLACE_JITTER
        radius = ring.radius * rng.uniform(1 - PLANE_SIZE_JITTER, 1 + PLANE_SIZE_JITTER)
        radii = (radius, radius, radius * BOUGH_FLATNESS)
        boughs.append(Bough(foliage_cards.BoughVolume(centre, radii, BOUGH_SKY_LEAN, BOUGH_NORMAL_SHARE), radius))
    return boughs


def arched_branch(start, end, radii, segment, rise, crook=LIMB_CROOK):
    """A branch from start to end along an arch bent at random by `crook`, tapering from radii[0] to radii[1]."""
    control = start.lerp(end, 0.5) + UP * rise
    steps = max(1, math.ceil((end - start).length / segment))
    points = []
    for k in range(steps + 1):
        t = k / steps
        point = start.lerp(control, t).lerp(control.lerp(end, t), t)
        if 0 < k < steps:
            point += random_direction() * crook
        points.append(point)
    return Branch(points, [radii[0] + (radii[1] - radii[0]) * k / steps for k in range(steps + 1)], 0)


def limb_to(mesh, parent, t, bough, sides):
    start, radius, _ = parent.at(t)
    hub = bough.volume.centre - UP * bough.volume.radii.z * 0.35
    bough.limb = arched_branch(start, hub, (min(radius * 0.8, LIMB_RADIUS), LIMB_TIP_RADIUS), LIMB_SEGMENT, LIMB_RISE)
    build_tube(mesh, bough.limb, sides, "Bark")
    return bough.limb


def grow_limbs(mesh):
    """The trunk and one limb into every bough; returns the boughs."""
    trunk = arched_branch(Vector((0.0, 0.0, -TRUNK_SINK)), Vector(PLANE_TRUNK_TOP),
                          (PLANE_TRUNK_RADIUS, PLANE_TRUNK_RADIUS * 0.5), 0.3, 0.0,
                          crook=TWIG_CROOK)
    build_tube(mesh, trunk, 10, "Bark", has_flare=True)
    scaffold_boughs = place_boughs(PLANE_SCAFFOLD_RING)
    upper_boughs = place_boughs(PLANE_UPPER_RING)
    lower_boughs = place_boughs(PLANE_LOWER_RING)
    crest = place_boughs(PLANE_CREST)
    limbs = [limb_to(mesh, trunk, t, bough, 7) for t, bough in zip(SCAFFOLD_FORKS, scaffold_boughs)]
    for boughs, fork in ((upper_boughs, UPPER_FORK), (lower_boughs, LOWER_FORK)):
        for bough in boughs:
            nearest = min(limbs, key=lambda limb: (limb.tip.xy - bough.volume.centre.xy).length)
            limb_to(mesh, nearest, fork, bough, 6)
    limb_to(mesh, trunk, 1.0, crest[0], 7)
    return scaffold_boughs + upper_boughs + lower_boughs + crest


def shell_directions(count, lowest):
    """Directions spread evenly (golden spiral) over a sphere above z = lowest."""
    turn = rng.uniform(0, 2 * math.pi)
    for k in range(count):
        z = lowest + (1 - lowest) * (k + 0.5) / count
        ring = math.sqrt(max(0.0, 1 - z * z))
        azimuth = turn + k * GOLDEN_ANGLE
        yield Vector((math.cos(azimuth) * ring, math.sin(azimuth) * ring, z))


def grow_bough(mesh, bough):
    """Spokes and twigs inside one bough; returns the branches leaves grow on."""
    volume = bough.volume
    outer = []
    for direction in shell_directions(BOUGH_SPOKES, SPOKE_LOWEST):
        end = volume.surface(direction, SPOKE_REACH * rng.uniform(0.88, 1.08))
        fork, _, _ = bough.limb.at(rng.uniform(*SPOKE_FORKS))
        spoke = arched_branch(fork, end, (SPOKE_RADIUS, TWIG_RADIUS), 0.6, 0.25)
        build_tube(mesh, spoke, 3, "Bark")
        outer.append(spoke)
        for _ in range(TWIGS_PER_SPOKE):
            start, _, _ = spoke.at(TWIG_FORK)
            wander = direction + random_direction() * TWIG_SPREAD
            twig = arched_branch(start, volume.surface(wander, SPOKE_REACH), (TWIG_RADIUS, TWIG_RADIUS * 0.5), 2.0, 0.0,
                                 crook=TWIG_CROOK)
            build_tube(mesh, twig, 3, "Bark")
            outer.append(twig)
    return outer


def pick_twig(cells):
    if rng.random() < TURNED_TWIG_SHARE:
        return cells[TURNED_TWIG]
    return rng.choice(cells[:TURNED_TWIG])


def leaf_bough(foliage, bough, branches, cells):
    """Twig cards round the end of every outer branch, pointing out of the bough and drooping a little."""
    for branch in branches:
        for _ in range(CARDS_PER_TIP):
            stem = branch.at(rng.uniform(*CARD_STEM_SPAN))[0]
            outward = bough.volume(stem)
            axis = horizontal(outward) * 0.6 + random_direction() * 0.8 - UP * 0.2
            facing = UP * 0.8 + outward * 0.6 + random_direction() * 0.3
            foliage.add(foliage_cards.Card(pick_twig(cells), stem, axis, facing, rng.uniform(*NEAR_CARD_HEIGHT),
                                           NEAR_CARD_BEND, bough.volume, foliage_cards.NEAR))


def leaf_bough_far(foliage, bough, cells):
    """The same mass in a few bough cards: two domed over the top, petals round the rim and upright ones at its sides."""
    volume, radius, rise = bough.volume, bough.radius, bough.volume.radii.z
    turn = rng.uniform(0, 2 * math.pi)
    spoke = lambda angle: Vector((math.cos(angle), math.sin(angle), 0.0))
    add = lambda stem, axis, facing, height: foliage.add(foliage_cards.Card(
        rng.choice(cells), stem, axis, facing, height, FAR_BEND, volume, foliage_cards.FAR))
    for k in range(FAR_CROWN_CARDS):
        axis = spoke(turn + math.pi * k / FAR_CROWN_CARDS)
        add(volume.centre - axis * radius + UP * rise * (0.55 + 0.1 * k), axis, UP, radius * 2.05)
    for k in range(FAR_RIM_CARDS):
        out = spoke(turn + 2 * math.pi * (k + rng.uniform(-0.2, 0.2)) / FAR_RIM_CARDS)
        add(volume.centre + UP * rise * rng.uniform(-0.1, 0.45), out - UP * rng.uniform(0.2, 0.6), UP + out * 0.6,
            radius * 1.45)
    for k in range(FAR_SIDE_CARDS):
        side = spoke(turn + 2 * math.pi * (k + 0.5) / FAR_SIDE_CARDS)
        lean = random_direction() * 0.35 + side * 0.55
        add(volume.centre + side * radius * 0.3 - UP * rise * 0.8, UP + lean, side + UP * 0.6, rise * 2.3)


def plane_card_cells():
    grid = card_atlas.PLANE_LEAF_GRID
    alpha = foliage_cards.read_alpha((kit.TEXTURE_ROOT / PLANE_ATLAS / f"{PLANE_ATLAS}_albedo.png").resolve())
    near = [foliage_cards.CardCell(grid, cell, alpha, NEAR_ROWS) for cell in grid.twig_cells]
    far = [foliage_cards.CardCell(grid, cell, alpha, FAR_ROWS) for cell in grid.bough_cells]
    return near, far


def build_plane_tree(parts):
    near_cells, far_cells = plane_card_cells()
    foliage = foliage_cards.CardFoliage(kit.Mesh(), PLANE_CARD_MATERIAL, rng)
    for bough in grow_limbs(parts.roof):
        leaf_bough(foliage, bough, grow_bough(parts.roof, bough), near_cells)
        leaf_bough_far(foliage, bough, far_cells)
    parts.extra.append(foliage.to_object())


# ---------------------------------------------------------------- umbrella pine

PINE_CARD_SIZE = (1.1, 1.6)
PINE_CLUMP_CARDS = 6
PINE_CLUMP_RADIUS = 0.65
PINE_CROSSED_SHARE = 0.3
PINE_INNER_PAD_LEVEL = 2  # the limbs' first side branches
PINE_INNER_PAD_AT = 0.3


def place_tuft(foliage, stem, heading, clump):
    """A needle tuft turned up towards the light and out along its twig, seen mostly from above."""
    axis = horizontal(heading) * 0.8 + UP * 0.7 + random_direction() * 0.35
    facing = UP + random_direction() * 0.45
    height = rng.uniform(*PINE_CARD_SIZE)
    if rng.random() < PINE_CROSSED_SHARE:
        foliage.crossed(stem, axis, facing, height, PINE_TUFT, "PineCard", clump)
    else:
        foliage.card(stem, axis, facing, height, PINE_TUFT, "PineCard", clump)


def dress_pine(foliage, skeleton):
    """A flat pad of upturned tufts round every twig tip; the pads overlap into the umbrella."""
    pads = [(branch.tip, branch.heading) for branch in skeleton.of_level(skeleton.twig_level)]
    # The limbs splay away from the trunk, which would leave a hole in the middle of the umbrella; real pines fill it
    # with shoots off the inner limbs.
    for branch in skeleton.of_level(PINE_INNER_PAD_LEVEL):
        point, _, heading = branch.at(PINE_INNER_PAD_AT)
        pads.append((point, heading))
    for centre, heading in pads:
        for _ in range(PINE_CLUMP_CARDS):
            offset = random_direction() * PINE_CLUMP_RADIUS * rng.uniform(0.2, 1.0)
            offset.z *= CLUMP_FLATNESS
            place_tuft(foliage, centre + offset, heading + offset, centre)


def build_umbrella_pine(parts):
    lean_azimuth = rng.uniform(0, 2 * math.pi)
    lean = math.radians(rng.uniform(7, 11))
    lean_direction = Vector((math.cos(lean_azimuth) * math.sin(lean), math.sin(lean_azimuth) * math.sin(lean), math.cos(lean)))
    above_top = lean_direction * 10.5
    crown = Crown(centre=(above_top.x, above_top.y, 11.4), radii=(6.2, 6.2, 1.4), lobes=10, lumpiness=0.25,
                  lobe_rise=0.2)
    skeleton = Skeleton([
        Level(sides=10, segment=0.3, tip=0.55, wobble=0.04),
        Level(sides=8, count=6, span=(0.75, 0.97), spread=(45, 65), length=(0.6, 0.7), thickness=0.62, tip=0.4,
              segment=0.45, light=0.06, wobble=0.12, shorten=0.0),
        Level(sides=6, count=4, span=(0.4, 1.0), spread=(30, 55), length=(0.45, 0.6), thickness=0.62, tip=0.4,
              segment=0.4, light=0.05, wobble=0.2, upturn=0.1),
        Level(sides=4, count=4, span=(0.35, 1.0), spread=(25, 55), length=(0.4, 0.55), thickness=0.6, tip=0.4,
              segment=0.35, light=0.15, wobble=0.3, upturn=0.2),
        Level(sides=3, count=4, span=(0.3, 1.0), spread=(35, 75), length=(0.3, 0.45), thickness=0.6, tip=0.4,
              segment=0.3, light=0.3, wobble=0.4, upturn=0.4),
    ], crown)
    skeleton.grow((0.0, 0.0, -TRUNK_SINK), lean_direction, 9.0, 0.36)
    foliage = Foliage(crown)
    dress_pine(foliage, skeleton)
    finish_tree(parts, skeleton, "BarkDark", foliage)


# ---------------------------------------------------------------- willow

WILLOW_LEAVES = Leafing(size=(0.6, 0.85), clump_cards=5, clump_radius=0.5, sprig_share=0.5, crossed_share=0.3,
                        light_share=0.7)
WILLOW_CLUMPS_PER_BRANCH = 3  # leaf clumps along each arching branch, the dome seen from above
WILLOW_STRAND_CARD = (0.7, 0.95)  # card height, metres; the sprig is half as wide, a narrow hanging twig
WILLOW_STRAND_STEP = 0.65  # each card overlaps the one above by the rest of its height
WILLOW_STRAND_FOOT = (0.4, 1.2)  # how high above the ground the outermost curtains end
WILLOW_INNER_FOOT_RISE = 2.8  # inner curtains end this much higher, so the curtains outline a dome
WILLOW_STRAND_SPRAY = 0.4  # metres a hanging twig springs outward before it falls straight
WILLOW_STRANDS_PER_TWIG = 2
WILLOW_STRANDS_PER_BRANCH = 2


def hang_strand(foliage, start, outward, foot, leafing):
    """A curtain of hanging sprigs: cards end to end down a falling twig, leaf tips down, faces outward."""
    material = pick_leaf_material(foliage.crown, start, leafing)
    fall = 0.0
    while True:
        height = rng.uniform(*WILLOW_STRAND_CARD)
        stem = start + outward * WILLOW_STRAND_SPRAY * (1 - math.exp(-fall)) - UP * fall
        if stem.z - height < foot:
            return
        axis = -UP + outward * 0.15 + random_direction() * 0.15
        facing = Matrix.Rotation(rng.uniform(-0.6, 0.6), 3, "Z") @ outward + UP * rng.uniform(-0.1, 0.3)
        if rng.random() < leafing.crossed_share:
            foliage.crossed(stem, axis, facing, height, rng.choice(SPRIGS), material, start)
        else:
            foliage.card(stem, axis, facing, height, rng.choice(SPRIGS), material, start)
        fall += height * WILLOW_STRAND_STEP


def dress_willow(foliage, skeleton, trunk_top):
    hangers = [(b, WILLOW_STRANDS_PER_TWIG) for b in skeleton.of_level(skeleton.twig_level)]
    hangers += [(b, WILLOW_STRANDS_PER_BRANCH) for b in skeleton.of_level(skeleton.twig_level - 1)]
    for branch, count in hangers:
        for _ in range(count):
            start = branch.at(rng.uniform(0.4, 1.0))[0]
            outward = horizontal(start - trunk_top)
            reach = min(1.0, (start - trunk_top).to_2d().length / foliage.crown.radii.x)
            foot = rng.uniform(*WILLOW_STRAND_FOOT) + (1 - reach) * WILLOW_INNER_FOOT_RISE
            hang_strand(foliage, start, outward, foot, WILLOW_LEAVES)
    for branch in skeleton.of_level(skeleton.twig_level - 1):
        for _ in range(WILLOW_CLUMPS_PER_BRANCH):
            dress_clump(foliage, branch.at(rng.uniform(0.3, 1.0))[0], WILLOW_LEAVES)


def build_willow(parts):
    crown = Crown(centre=(0.0, 0.0, 4.8), radii=(5.5, 5.5, 4.4), lobes=10, lumpiness=0.3)
    skeleton = Skeleton([
        Level(sides=10, segment=0.25, tip=0.6, wobble=0.08),
        Level(sides=8, count=5, span=(0.75, 1.0), spread=(25, 45), length=(1.9, 2.3), thickness=0.62, tip=0.3,
              segment=0.4, gravity=0.12, wobble=0.15, shorten=0.0),
        Level(sides=5, count=7, span=(0.3, 1.0), spread=(35, 65), length=(0.4, 0.55), thickness=0.5, tip=0.3,
              segment=0.35, gravity=0.35, wobble=0.3, upturn=0.2),
        Level(sides=3, count=4, span=(0.3, 1.0), spread=(30, 60), length=(0.4, 0.55), thickness=0.6, tip=0.3,
              segment=0.3, gravity=0.8, wobble=0.3, clipped=False),
    ], crown)
    trunk = skeleton.grow((0.0, 0.0, -TRUNK_SINK), (0.08, -0.05, 1.0), 2.6, 0.42)
    foliage = Foliage(crown)
    dress_willow(foliage, skeleton, trunk.tip)
    finish_tree(parts, skeleton, "BarkDark", foliage)


# ---------------------------------------------------------------- fruit trees and shrub

FRUIT_LEAVES = Leafing(size=(0.28, 0.4), clump_cards=5, clump_radius=0.28, sprig_share=0.4, crossed_share=0.2,
                       light_share=0.25, fill_cards=2)
FRUIT_LEAVES_PALE = Leafing(size=(0.28, 0.4), clump_cards=5, clump_radius=0.28, sprig_share=0.4, crossed_share=0.2,
                            light_share=0.6, fill_cards=2)
FRUIT_COUNT = 22
FRUIT_RADIUS = 0.045


def fruit_tree(fruit, leafing, seed):
    def build(parts):
        rng.seed(seed)  # each fruit tree grows its own shape
        crown = Crown(centre=(0.0, 0.0, 2.35), radii=(1.75, 1.75, 1.25), lobes=7, lumpiness=0.3)
        skeleton = Skeleton([
            Level(sides=8, segment=0.2, tip=0.6, wobble=0.1),
            Level(sides=6, count=5, span=(0.8, 1.0), spread=(10, 50), length=(1.1, 1.4), thickness=0.72, tip=0.35,
                  segment=0.3, light=0.05, wobble=0.3, shorten=0.0),
            Level(sides=5, count=5, span=(0.3, 1.0), spread=(30, 60), length=(0.45, 0.6), thickness=0.6, tip=0.35,
                  segment=0.25, gravity=0.1, wobble=0.4, upturn=0.3),
            Level(sides=3, count=4, span=(0.3, 1.0), spread=(30, 60), length=(0.4, 0.6), thickness=0.6, tip=0.35,
                  segment=0.2, gravity=0.15, wobble=0.5, upturn=0.3),
        ], crown)
        lean = Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), 1.0))
        skeleton.grow((0.0, 0.0, -TRUNK_SINK), lean, 1.25, 0.1)
        foliage = Foliage(crown)
        dress_broadleaf(foliage, skeleton, leafing)
        hang_fruit(parts.roof, skeleton, FRUIT_COUNT, FRUIT_RADIUS, fruit)
        finish_tree(parts, skeleton, "BarkDark", foliage)
    return build


SHRUB_LEAVES = Leafing(size=(0.28, 0.4), clump_cards=3, clump_radius=0.15, sprig_share=0.4, crossed_share=0.3,
                       light_share=0.3)
SHRUB_STEMS = 8
SHRUB_FILL_CARDS = 70


def build_shrub(parts):
    crown = Crown(centre=(0.0, 0.0, 0.52), radii=(0.72, 0.68, 0.45), lobes=6, lumpiness=0.25)
    skeleton = Skeleton([
        Level(sides=4, segment=0.15, tip=0.4, wobble=0.6, light=0.2),
        Level(sides=3, count=4, span=(0.4, 1.0), spread=(30, 55), length=(0.4, 0.6), thickness=0.7, tip=0.4,
              segment=0.15, wobble=0.6, upturn=0.2),
    ], crown)
    for k in range(SHRUB_STEMS):
        direction = splay(UP, k * GOLDEN_ANGLE, math.radians(rng.uniform(15, 45)))
        skeleton.grow((rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), -0.05), direction, rng.uniform(0.6, 0.85), 0.025)
    foliage = Foliage(crown)
    dress_broadleaf(foliage, skeleton, SHRUB_LEAVES)
    for _ in range(SHRUB_FILL_CARDS):
        point = crown.centre + random_direction() * rng.uniform(0.5, 0.95) * crown.radii.x
        point.z = crown.centre.z + (point.z - crown.centre.z) * crown.radii.z / crown.radii.x
        material = pick_leaf_material(crown, point, SHRUB_LEAVES)
        foliage.card(point, random_direction(), leaf_facing(crown, point), rng.uniform(*SHRUB_LEAVES.size), CLUSTER, material)
    finish_tree(parts, skeleton, "Bark", foliage)


TREE_STAGING = kit.PreviewStaging(ground_material="Grass", gameplay_view=True)
NEAR_CARD_STAGING = kit.PreviewStaging(ground_material="Grass", gameplay_view=True,
                                       prepare=lambda tree: foliage_cards.keep_only(tree, PLANE_CARD_MATERIAL,
                                                                                    foliage_cards.NEAR))
PIECES = {
    "PlaneTree": kit.Piece(build_plane_tree, staging=NEAR_CARD_STAGING),
    "UmbrellaPine": kit.Piece(build_umbrella_pine, staging=TREE_STAGING),
    "Willow": kit.Piece(build_willow, staging=TREE_STAGING),
    "FruitTreeA": kit.Piece(fruit_tree("Apple", FRUIT_LEAVES, 31), staging=TREE_STAGING),
    "FruitTreeB": kit.Piece(fruit_tree("Orange", FRUIT_LEAVES, 32), staging=TREE_STAGING),
    "FruitTreeC": kit.Piece(fruit_tree("Greens", FRUIT_LEAVES_PALE, 33), staging=TREE_STAGING),
    "Shrub": kit.Piece(build_shrub, staging=TREE_STAGING),
}
kit.run_pieces(PIECES, seed=20)
