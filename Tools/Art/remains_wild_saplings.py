"""Self-sown young trees: crooked, unevenly forked stems with a thin crown of leaf cards (kit.foliage_cards)."""
import math
import random

from mathutils import Vector

import canal_kit
from card_atlas import CardGrid
from kit import foliage_cards
from kit.props import new_mesh, tube
from kit.scan_sheets import read
from remains_wild_plants import Tint, darken_bark_preview, paint_plant, register_plant_slot

UP = Vector((0.0, 0.0, 1.0))
GRID = CardGrid(columns=2, rows=2, twig_cells=((0, 0), (1, 0)), bough_cells=((0, 1), (1, 1)))
ATLAS = "leaf_cards"
ROWS = (0.0, 0.35, 0.7, 1.0)


def _leaf_cells():
    """The slot and twig cells of the sapling leaves: the town's leaf atlas, drier."""
    slot = register_plant_slot("Sapling")
    folder = (canal_kit.TEXTURE_ROOT / ATLAS).resolve()
    albedo = read(folder / f"{ATLAS}_albedo.png")[::2, ::2]
    normal = read(folder / f"{ATLAS}_normal.png")[::2, ::2]
    mask = read(folder / f"{ATLAS}_mask.png")[::2, ::2]
    paint_plant(slot, (albedo, normal, mask[..., 3], mask[..., 0]), Tint((1.05, 0.98, 0.72), 0.2, 0.28))
    alpha = foliage_cards.read_alpha(folder / f"{ATLAS}_albedo.png")
    return slot, [foliage_cards.CardCell(GRID, cell, alpha, ROWS) for cell in GRID.twig_cells]


def _crooked(start, heading, length, steps, rng, wander=0.32, rise=0.25):
    """A stem that keeps changing its mind: a random walk drawn back towards the sky."""
    points, direction = [Vector(start)], Vector(heading).normalized()
    for _ in range(steps):
        jolt = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.5, 0.5)))
        direction = (direction + jolt * wander + UP * rise).normalized()
        points.append(points[-1] + direction * length / steps)
    return points


class _Sapling:
    def __init__(self, seed):
        self.rng = random.Random(seed)
        self.mesh = new_mesh()
        darken_bark_preview()
        slot, self.cells = _leaf_cells()
        self.foliage = foliage_cards.CardFoliage(self.mesh, slot, self.rng)

    def stem(self, points, radius, tip=0.006):
        tube(self.mesh, points, lambda share: radius + (tip - radius) * share, "BarkDark", sides=7)

    def clump(self, centre, radius, cards):
        """Leaf sprays round the end of a twig."""
        rng = self.rng
        volume = foliage_cards.BoughVolume(centre, (radius, radius, radius * 0.8), 0.3, 0.6)
        for _ in range(cards):
            out = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 0.7))).normalized()
            height = radius * rng.uniform(1.0, 1.5)
            foot = Vector(centre) + out * radius * rng.uniform(0.0, 0.55)
            axis = out + UP * rng.uniform(-0.5, 0.6)
            facing = UP + out * rng.uniform(0.2, 1.0)
            self.foliage.add(foliage_cards.Card(rng.choice(self.cells), foot, axis, facing, height,
                                                rng.uniform(0.0, 0.25), volume, foliage_cards.NEAR))

    def boughs(self, trunk, shares, length, radius):
        """Side branches at `shares` of the way up the trunk, turning by uneven steps."""
        rng = self.rng
        heading = rng.uniform(0, math.tau)
        for share in shares:
            heading += rng.uniform(1.6, 3.4)
            at_index = min(int(share * (len(trunk) - 1)), len(trunk) - 2)
            start = trunk[at_index].lerp(trunk[at_index + 1], share * (len(trunk) - 1) - at_index)
            out = Vector((math.cos(heading), math.sin(heading), rng.uniform(0.2, 0.9)))
            branch = _crooked(start, out, length * rng.uniform(0.55, 1.25) * (1.15 - share * 0.5), 5, rng,
                              wander=0.4, rise=0.18)
            self.stem(branch, radius * (1.15 - share), 0.004)
            self.clump(branch[-1], 0.2, 13)
            self.clump(branch[3], 0.16, 7)


def sapling_a():
    """One leaning stem that forks halfway."""
    tree = _Sapling("sapling a")
    trunk = _crooked((0, 0, -0.05), (0.25, 0.05, 1.0), 3.1, 11, tree.rng, wander=0.2, rise=0.22)
    tree.stem(trunk, 0.055)
    fork = _crooked(trunk[4], (-0.9, 0.3, 0.7), 1.7, 7, tree.rng, wander=0.25)
    tree.stem(fork, 0.03)
    tree.boughs(trunk, (0.42, 0.55, 0.68, 0.74, 0.86), 0.75, 0.05)
    tree.boughs(fork, (0.55, 0.78), 0.45, 0.028)
    for end in (trunk[-1], fork[-1]):
        tree.clump(end, 0.24, 16)
    return tree.mesh


def sapling_b():
    """A thicket of three thin stems from one root."""
    tree = _Sapling("sapling b")
    for heading, lean, length, radius in ((0.3, 0.3, 2.3, 0.034), (2.6, 0.55, 1.7, 0.026), (4.4, 0.42, 2.0, 0.028)):
        out = (math.cos(heading) * lean, math.sin(heading) * lean, 1.0)
        start = (math.cos(heading) * 0.07, math.sin(heading) * 0.07, -0.05)
        trunk = _crooked(start, out, length, 9, tree.rng, wander=0.24, rise=0.2)
        tree.stem(trunk, radius)
        tree.boughs(trunk, (0.5, 0.72, 0.85), 0.42, radius * 0.9)
        tree.clump(trunk[-1], 0.2, 13)
    return tree.mesh


MODELS = {
    "SaplingA": sapling_a,
    "SaplingB": sapling_b,
}
