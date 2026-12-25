"""The full-grown self-sown ash and birch of the overgrown town (build_trees.py).

Like the plane tree they are separate bough masses with sky between them, each on its own limb, leafed with cards of
two sets (kit/foliage_cards.py): twigs for close by and whole boughs for a distance. Nobody pruned them: the stems
fork and lean, the boughs sit unevenly and dead branches stick out between them. The atlases come from
make_woods_textures.py.
"""
import math
from dataclasses import dataclass

from mathutils import Vector

import canal_kit
import card_atlas
from kit import foliage_cards
from kit.tree_wood import UP, arched_branch, build_tube, horizontal, random_direction

rng = canal_kit.rng

GOLDEN_ANGLE = math.radians(137.5)
TRUNK_SINK = 0.2
NEAR_ROWS = (0.0, 0.34, 0.7, 1.0)
FAR_ROWS = (0.0, 0.5, 1.0)
TURNED_TWIG = 3  # the twig cell with most yellowed leaves
TURNED_TWIG_SHARE = 0.15
SIZE_JITTER = 0.08


@dataclass(frozen=True)
class Stem:
    """A trunk or one leader of it, from `foot` to `top`."""
    foot: tuple
    top: tuple
    radius: float
    bow: float = 0.0  # metres it arches above the straight line


@dataclass(frozen=True)
class BoughStyle:
    """How one species grows and leafs a bough; lengths in metres."""
    flatness: float  # height of the mass against its width
    spokes: int
    spoke_lowest: float  # z of the lowest spoke's direction
    spoke_rise: float  # arch of a spoke
    twigs_per_spoke: int
    cards_per_tip: int
    card_height: tuple
    card_bend: float
    hang: float  # how strongly a card points down
    outward: float  # how strongly a card points out of the bough
    limb_radius: float
    limb_drop: float  # how far below its bough a limb leaves the stem
    limb_hub: float  # where in the bough's height the limb ends, -1 bottom, 1 top
    sky_lean: float
    normal_share: float


@dataclass(frozen=True)
class Species:
    bark: str
    twig_bark: str
    leaf_material: str
    atlas: str
    grid: object
    style: BoughStyle
    far_cards: object  # function laying a bough's few far cards
    dead_twigs: int


@dataclass(frozen=True)
class Shape:
    """One tree: its stems and its boughs, each bough (x, y, z, radius) of the mass."""
    species: Species
    stems: tuple
    boughs: tuple
    spread: float  # scales the boughs' distance from the foot, to set the crown's width


@dataclass
class Bough:
    volume: foliage_cards.BoughVolume
    radius: float
    limb: object = None


class Cells:
    def __init__(self, species):
        path = (canal_kit.TEXTURE_ROOT / species.atlas / f"{species.atlas}_albedo.png").resolve()
        alpha = foliage_cards.read_alpha(path)
        grid = species.grid
        self.near = [foliage_cards.CardCell(grid, cell, alpha, NEAR_ROWS) for cell in grid.twig_cells]
        self.far = [foliage_cards.CardCell(grid, cell, alpha, FAR_ROWS) for cell in grid.bough_cells]

    def pick_twig(self):
        if rng.random() < TURNED_TWIG_SHARE:
            return self.near[TURNED_TWIG]
        return rng.choice(self.near[:TURNED_TWIG])


# ---------------------------------------------------------------- wood

def grow_stem(mesh, stem, bark):
    foot = Vector(stem.foot) - UP * TRUNK_SINK
    branch = arched_branch(foot, Vector(stem.top), (stem.radius, stem.radius * 0.22), 0.55, stem.bow, 0.09)
    build_tube(mesh, branch, 9, bark, has_flare=True)
    return branch


def point_at_height(branch, height):
    """The share of the branch's length at which it reaches `height`."""
    for k, point in enumerate(branch.points):
        if point.z >= height:
            return branch.distances[k] / branch.length
    return 1.0


def stem_for(stems, centre):
    """The stem that passes closest to a bough, seen on plan."""
    def gap(stem):
        point = stem.at(point_at_height(stem, centre.z))[0]
        return (point.xy - centre.xy).length
    return min(stems, key=gap)


def limb_to(mesh, stems, bough, species):
    style = species.style
    centre = bough.volume.centre
    stem = stem_for(stems, centre)
    share = max(0.25, min(0.97, point_at_height(stem, centre.z - style.limb_drop * rng.uniform(0.8, 1.2))))
    start, radius, _ = stem.at(share)
    hub = centre + UP * bough.volume.radii.z * style.limb_hub
    bough.limb = arched_branch(start, hub, (min(radius * 0.75, style.limb_radius), 0.035), 0.55,
                               rng.uniform(0.1, 0.55), 0.09)
    build_tube(mesh, bough.limb, 5, species.bark)


def shell_directions(count, lowest):
    """Directions spread evenly (golden spiral) over a sphere above z = lowest."""
    turn = rng.uniform(0, math.tau)
    for k in range(count):
        z = lowest + (1 - lowest) * (k + 0.5) / count
        ring = math.sqrt(max(0.0, 1 - z * z))
        azimuth = turn + k * GOLDEN_ANGLE
        yield Vector((math.cos(azimuth) * ring, math.sin(azimuth) * ring, z))


def grow_spokes(mesh, bough, species):
    """Branches from the bough's limb to its outside, with twigs; returns those the leaves grow on."""
    style, volume = species.style, bough.volume
    outer = []
    for direction in shell_directions(style.spokes, style.spoke_lowest):
        end = volume.surface(direction, 0.72 * rng.uniform(0.85, 1.15))
        fork = bough.limb.at(rng.uniform(0.7, 1.0))[0]
        spoke = arched_branch(fork, end, (0.022, 0.009), 0.5, style.spoke_rise, 0.07)
        build_tube(mesh, spoke, 3, species.twig_bark)
        outer.append(spoke)
        for _ in range(style.twigs_per_spoke):
            start = spoke.at(0.55)[0]
            wander = direction + random_direction() * 0.8
            twig = arched_branch(start, volume.surface(wander, 0.74), (0.01, 0.004), 2.0, 0.0, 0.05)
            build_tube(mesh, twig, 3, species.twig_bark)
            outer.append(twig)
    return outer


def dead_branch(mesh, start, direction, length, radius, bark):
    """A bare crooked branch with a few broken-off side twigs."""
    end = start + direction.normalized() * length
    branch = arched_branch(start, end, (radius, 0.006), 0.35, rng.uniform(-0.15, 0.3), 0.1)
    build_tube(mesh, branch, 3, bark)
    for share in (0.4, 0.65, 0.85):
        point = branch.at(share)[0]
        side = direction.normalized() * 0.5 + random_direction()
        twig = arched_branch(point, point + side.normalized() * length * rng.uniform(0.15, 0.32),
                             (radius * 0.45, 0.004), 0.3, 0.0, 0.06)
        build_tube(mesh, twig, 3, bark)


def hang_dead_wood(mesh, stems, species):
    for k in range(species.dead_twigs):
        stem = stems[k % len(stems)]
        start = stem.at(rng.uniform(0.5, 0.95))[0]
        azimuth = k * GOLDEN_ANGLE + rng.uniform(-0.4, 0.4)
        direction = Vector((math.cos(azimuth), math.sin(azimuth), rng.uniform(0.1, 0.9)))
        dead_branch(mesh, start, direction, rng.uniform(1.0, 2.1), 0.035, species.twig_bark)


# ---------------------------------------------------------------- leaves

def leaf_bough(foliage, bough, branches, cells, style):
    """Twig cards along the outer part of every branch, pointing out of the bough and hanging."""
    for branch in branches:
        for _ in range(style.cards_per_tip):
            stem = branch.at(rng.uniform(0.5, 1.0))[0]
            outward = bough.volume(stem)
            axis = horizontal(outward) * style.outward + random_direction() * 0.6 - UP * style.hang
            facing = UP * 0.8 + outward * 0.7 + random_direction() * 0.35
            foliage.add(foliage_cards.Card(cells.pick_twig(), stem, axis, facing, rng.uniform(*style.card_height),
                                           style.card_bend, bough.volume, foliage_cards.NEAR))


class FarBough:
    """Lays the few whole-bough cards of one bough."""

    def __init__(self, foliage, bough, cells):
        self.foliage = foliage
        self.volume = bough.volume
        self.radius = bough.radius
        self.rise = bough.volume.radii.z
        self.cells = cells

    def card(self, stem, axis, facing, height):
        self.foliage.add(foliage_cards.Card(rng.choice(self.cells.far), stem, axis, facing, height, 0.26, self.volume,
                                            foliage_cards.FAR))

    def ring(self, count):
        turn = rng.uniform(0, math.tau)
        for k in range(count):
            angle = turn + math.tau * (k + rng.uniform(-0.2, 0.2)) / count
            yield Vector((math.cos(angle), math.sin(angle), 0.0))


def far_spreading(far):
    """Ash: flat layers, two cards over the top, petals round the rim and a few upright ones."""
    centre, radius, rise = far.volume.centre, far.radius, far.rise
    for k, axis in enumerate(far.ring(3)):
        far.card(centre - axis * radius + UP * rise * (0.25 + 0.15 * k), axis, UP, radius * 2.2)
    for out in far.ring(6):
        far.card(centre + UP * rise * rng.uniform(-0.2, 0.3), out - UP * rng.uniform(0.15, 0.55), UP + out * 0.6,
                 radius * 1.65)
    for side in far.ring(4):
        far.card(centre + side * radius * 0.25 - UP * rise * 0.8, UP + side * 0.6 + random_direction() * 0.3,
                 side + UP * 0.6, rise * 2.7)


def far_hanging(far):
    """Birch: a small cap and curtains hanging from it."""
    centre, radius, rise = far.volume.centre, far.radius, far.rise
    for axis in far.ring(3):
        far.card(centre - axis * radius + UP * rise * 0.45, axis - UP * 0.2, UP, radius * 2.1)
    for side in far.ring(7):
        far.card(centre + side * radius * 0.2 + UP * rise * rng.uniform(0.5, 0.9), side * 0.55 - UP,
                 side + UP * 0.7, rise * rng.uniform(2.0, 2.5))


# ---------------------------------------------------------------- tree

def place_boughs(shape):
    style = shape.species.style
    boughs = []
    for x, y, z, size in shape.boughs:
        radius = size * rng.uniform(1 - SIZE_JITTER, 1 + SIZE_JITTER)
        volume = foliage_cards.BoughVolume((x * shape.spread, y * shape.spread, z), (radius, radius, radius * style.flatness), style.sky_lean,
                                           style.normal_share)
        boughs.append(Bough(volume, radius))
    return boughs


def build_tree(shape):
    def build(parts):
        species = shape.species
        cells = Cells(species)
        foliage = foliage_cards.CardFoliage(canal_kit.Mesh(), species.leaf_material, rng)
        stems = [grow_stem(parts.roof, stem, species.bark) for stem in shape.stems]
        for bough in place_boughs(shape):
            limb_to(parts.roof, stems, bough, species)
            leaf_bough(foliage, bough, grow_spokes(parts.roof, bough, species), cells, species.style)
            species.far_cards(FarBough(foliage, bough, cells))
        hang_dead_wood(parts.roof, stems, species)
        parts.extra.append(foliage.to_object())
    return build


# ---------------------------------------------------------------- species

ASH = Species("BarkAsh", "BarkAsh", "AshLeafCard", "ash_leaf_cards", card_atlas.ASH_LEAF_GRID,
              BoughStyle(flatness=0.55, spokes=7, spoke_lowest=-0.35, spoke_rise=0.2, twigs_per_spoke=1,
                         cards_per_tip=5, card_height=(0.8, 1.05), card_bend=0.2, hang=0.3, outward=0.75,
                         limb_radius=0.12, limb_drop=1.6, limb_hub=-0.3, sky_lean=0.5, normal_share=0.7),
              far_spreading, dead_twigs=8)

BIRCH = Species("BarkBirch", "BarkDark", "BirchLeafCard", "birch_leaf_cards", card_atlas.BIRCH_LEAF_GRID,
                BoughStyle(flatness=1.25, spokes=8, spoke_lowest=-0.75, spoke_rise=0.45, twigs_per_spoke=1,
                           cards_per_tip=4, card_height=(0.6, 0.85), card_bend=0.3, hang=0.85, outward=0.65,
                           limb_radius=0.065, limb_drop=1.1, limb_hub=0.35, sky_lean=0.7, normal_share=0.7),
                far_hanging, dead_twigs=6)


# ---------------------------------------------------------------- shapes

# Forked at 3 m into two leaders with a third, weaker one between them.
ASH_A = Shape(ASH,
              stems=(Stem((0.0, 0.0, 0.0), (0.15, 0.05, 3.4), 0.27),
                     Stem((0.05, 0.0, 2.7), (1.5, 0.4, 10.9), 0.17, bow=-0.2),
                     Stem((-0.02, 0.0, 2.9), (-1.7, -0.6, 9.8), 0.15, bow=-0.3),
                     Stem((0.1, 0.02, 3.1), (0.1, 1.5, 8.4), 0.09)),
              boughs=((1.6, 0.4, 11.3, 1.15), (-1.8, -0.7, 10.3, 1.1), (3.0, 1.1, 9.1, 1.2), (0.6, 2.7, 8.8, 1.1),
                      (-2.3, 1.7, 9.0, 1.0), (-3.0, -1.4, 8.0, 1.1), (-0.3, -2.7, 9.2, 1.15), (2.3, -2.0, 7.8, 1.05),
                      (3.0, -0.3, 6.2, 0.85), (-2.6, 0.7, 6.4, 0.95), (0.1, -0.4, 10.4, 0.95), (-0.9, 2.0, 6.6, 0.8),
                      (-1.0, -2.0, 6.3, 0.8)),
              spread=0.85)

# Forked low, one leader almost upright and the other pushed out sideways towards the light.
ASH_B = Shape(ASH,
              stems=(Stem((0.0, 0.0, 0.0), (0.0, 0.1, 2.3), 0.3),
                     Stem((-0.05, 0.05, 1.8), (-0.8, 0.5, 11.7), 0.18, bow=0.2),
                     Stem((0.05, -0.02, 1.9), (2.6, -0.5, 9.0), 0.16, bow=-0.7)),
              boughs=((-0.8, 0.6, 11.9, 1.05), (-2.3, -0.4, 10.5, 1.15), (0.7, 1.4, 10.3, 1.0), (-1.9, 2.1, 9.0, 1.1),
                      (-0.3, -1.7, 9.6, 1.0), (3.0, -0.6, 9.2, 1.2), (3.4, 1.0, 7.3, 1.05), (2.0, -2.3, 7.7, 1.1),
                      (-2.8, -1.3, 8.0, 0.95), (0.7, 2.4, 7.6, 0.9), (-2.5, 0.9, 6.8, 0.9), (1.2, -0.2, 8.4, 0.8)),
              spread=0.85)

BIRCH_A = Shape(BIRCH,
                stems=(Stem((0.0, 0.0, 0.0), (0.55, 0.2, 9.7), 0.17, bow=-0.15),),
                boughs=((0.55, 0.25, 9.8, 0.7), (-0.5, 0.0, 8.9, 0.75), (1.4, -0.3, 8.6, 0.75), (0.3, 1.3, 8.2, 0.8),
                        (-0.3, -1.2, 7.8, 0.85), (1.6, 0.8, 7.1, 0.8), (-1.5, 0.6, 7.3, 0.8), (1.2, -1.2, 6.4, 0.75),
                        (-1.4, -0.7, 6.0, 0.8), (0.1, 1.5, 6.1, 0.7), (0.2, -0.1, 7.6, 0.65), (1.4, 0.2, 5.0, 0.6)),
                spread=0.95)

# Three stems from one foot, leaning away from each other.
BIRCH_B = Shape(BIRCH,
                stems=(Stem((0.12, 0.05, 0.0), (1.5, 0.3, 10.1), 0.135, bow=-0.45),
                       Stem((-0.12, 0.08, 0.0), (-1.3, 0.7, 9.0), 0.115, bow=-0.4),
                       Stem((0.0, -0.13, 0.0), (0.1, -1.4, 8.1), 0.1, bow=-0.35)),
                boughs=((1.55, 0.35, 10.1, 0.65), (1.9, -0.3, 8.7, 0.75), (0.6, 0.9, 8.4, 0.7), (1.8, 0.8, 7.0, 0.7),
                        (-1.35, 0.75, 9.1, 0.65), (-1.8, 0.0, 7.8, 0.75), (-0.7, 1.6, 7.2, 0.7), (-1.6, 0.9, 5.9, 0.65),
                        (0.1, -1.45, 8.2, 0.65), (-0.6, -1.6, 6.8, 0.7), (0.9, -1.4, 6.3, 0.7), (0.4, -0.2, 7.5, 0.6),
                        (1.2, -0.4, 5.6, 0.55)),
                spread=0.82)

MODELS = {
    "AshTreeA": build_tree(ASH_A),
    "AshTreeB": build_tree(ASH_B),
    "BirchTreeA": build_tree(BIRCH_A),
    "BirchTreeB": build_tree(BIRCH_B),
}
