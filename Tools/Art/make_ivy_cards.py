"""Renders the Boston ivy card atlas a ruin's ivy is dressed with (Tools/Art/kit/ivy.py).

Boston ivy (Parthenocissus tricuspidata): three-lobed, toothed leaves 10-20 cm long on petioles nearly as long, a
bright yellow-green in summer with a few red leaves all year. On a wall it is a mat of leaves overlapping like roof
tiles; only a growing tip or a hanging strand shows its stem. The blades are modelled (boston_ivy.py) and carry the
scanned leaves' veins and surface. The layout, 3 x 2 cells, is kit/ivy_atlas.py:
    row 1: young_mat (small, light leaves with gaps), dense_mat (old, overlapping), edge_mat (dense, with a lighter
        rim of new growth);
    row 0: tip (a climbing finger of leaves ending in tendrils, foot at the bottom), drape (strands hanging from the
        top), litter (single fallen leaves in a grid, each a card of its own: kit.ivy_atlas.litter_leaves).
Shoots wander inside their cell and turn back before its edge, so no stem runs along a card's border. Every leaf's
shading of the ones under it and its curled margins are baked into the albedo (boston_ivy.bake_leaf_shading).
Writes Assets/_Project/Art/Textures/ivy_cards/ivy_cards_{albedo,normal,mask,thickness}.png (albedo alpha = coverage;
normal in tangent space, +Y up the cell; mask: HDRP metallic, occlusion, detail, smoothness; thickness for
translucency, 0 thin). Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/make_ivy_cards.py -- [--output <folder>]
        [--preview <folder>] [--season autumn]
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np

sys.path.append(str(Path(__file__).resolve().parent))
import boston_ivy as ivy  # noqa: E402
import card_atlas as atlas  # noqa: E402
from kit import ivy_atlas  # noqa: E402

NAME = "ivy_cards"
SIZE = 1024  # cards seen from the RTS camera need no more; a quarter of the memory of 2048
DILATE_STEPS = 24
SEED = 29
CELL_WIDTH = ivy_atlas.CELL_ASPECT * ivy_atlas.CELL_METRES
CELL_HEIGHT = ivy_atlas.CELL_METRES
ATLAS_SPAN = ivy_atlas.ROWS * CELL_HEIGHT
OCCLUSION_METRES = 0.04  # leaves shade the ones under them, down to the stem
GUTTER = 0.015  # nothing comes nearer a cell's edge, so no card shows a neighbour
BLADE_RADIUS = 0.72  # a blade stays within this share of its length round its centre
BLADE_CENTRE = 0.35
SHRINK = 0.85  # a leaf that would cross the gutter is tried this much smaller...
SHRINK_TRIES = 4  # ...this often before it is left out
LIFT_PER_METRE = 0.08  # leaves higher up lie over the ones below, like roof tiles
PETIOLE_DROP = 0.004  # a mat's petioles run just under their own blade


@dataclass(frozen=True)
class MatStyle:
    """A mat: how many leaves of what length (metres), their stalks in a ragged oval of these half sizes (share of the
    cell), how often they are young (at the middle, at the rim), and the most they turn off hanging (degrees)."""
    leaves: int
    length: tuple
    half: tuple
    young: tuple
    turn_degrees: float


# The mats are narrow strips of leaf (a curtain is made of them laid end to end along a strand): Boston ivy leaves at
# their real size on a card about 0.9 m tall (so 5-11 cm), young ones smaller, with ragged outlines and gaps.
YOUNG_STYLE = MatStyle(95, (0.05, 0.08), (0.21, 0.40), (0.35, 0.5), 55.0)
DENSE_STYLE = MatStyle(115, (0.075, 0.115), (0.26, 0.38), (0.02, 0.05), 45.0)
EDGE_STYLE = MatStyle(80, (0.06, 0.1), (0.2, 0.43), (0.0, 0.9), 50.0)
MAT_RAGGED = (0.18, 0.12)  # amplitudes of the outline's third and fifth harmonics (share of the radius)
MAT_GAPS = (2, 4)  # gaps cut into a mat: how many, and (below) how big (share of the oval's radius)
GAP_RADIUS = (0.14, 0.26)
MAT_PETIOLES_BELOW = 0.4  # only the lower leaves show a petiole: at the top of a mat they stick out like hairs
# Shoots, metres: how far a shoot grows per step, how far it wanders (radians per step), leaves per metre of shoot,
# their length at the shoot's old end and at its growing tip, and how far off the shoot a petiole turns (degrees).
SHOOT_STEP = 0.03
SHOOT_WANDER = 0.12
SHOOT_PULL = 0.15  # share of a shoot's turn off its first heading taken back each step
LEAVES_PER_METRE = 80
SHOOT_LEAF = (0.1, 0.05)
PETIOLE_TURN_DEGREES = (35.0, 75.0)
STEM_WIDTH = 0.007
TENDRIL_WIDTH = 0.003
TENDRIL_PAD = 0.005
TENDRILS = 3
TENDRIL_LENGTH = (0.04, 0.08)
STEM_MARGIN = 0.03  # metres: a shoot this near its cell's gutter turns back...
TURN_BACK = 0.6  # ...by up to this many radians per step towards the cell's middle
LITTER_LENGTH = (0.07, 0.1)
LITTER_ROLES = (("litter", 0.7), ("old", 0.22), ("dying", 0.08))


class Cell:
    """A cell being filled: its corner in the scene and its rectangle inside the gutter."""

    def __init__(self, cell, region=None):
        self.origin = np.array((cell.column * CELL_WIDTH, cell.row * CELL_HEIGHT))
        u0, v0, u1, v1 = region if region is not None else (0.0, 0.0, 1.0, 1.0)
        self.low = self.origin + np.array((u0 * CELL_WIDTH + GUTTER, v0 * CELL_HEIGHT + GUTTER))
        self.high = self.origin + np.array((u1 * CELL_WIDTH - GUTTER, v1 * CELL_HEIGHT - GUTTER))

    def at(self, u, v):
        """Scene position of a point in cell units."""
        return self.origin + np.array((u * CELL_WIDTH, v * CELL_HEIGHT))

    def holds(self, point, radius=0.0):
        return bool(np.all(np.asarray(point) - radius >= self.low) and np.all(np.asarray(point) + radius <= self.high))

    def holds_leaf(self, base, heading, length):
        centre = np.asarray(base) + BLADE_CENTRE * length * np.array((math.cos(heading), math.sin(heading)))
        return self.holds(centre, BLADE_RADIUS * length)

    def lift(self, point):
        return LIFT_PER_METRE * (point[1] - self.origin[1])

    def middle(self):
        return (self.low + self.high) / 2

    def overshoot(self, point, margin):
        """How far a point lies past the cell's rectangle shrunk by `margin` (0 inside it)."""
        point = np.asarray(point)
        return float(np.max(np.maximum(np.maximum(self.low + margin - point, point - (self.high - margin)), 0.0)))


def fitted_length(cell, base, heading, length):
    """The leaf's length, shrunk until it stays inside the cell, or None."""
    for _ in range(SHRINK_TRIES):
        if cell.holds_leaf(base, heading, length):
            return length
        length *= SHRINK
    return None


def mat(model, rng, cell, style):
    """Leaves overlapping like roof tiles round the cell's middle, tips mostly hanging, upper over lower."""
    rx, ry = style.half
    phases = rng.uniform(0.0, 2 * math.pi), rng.uniform(0.0, 2 * math.pi)
    gaps = [(rng.uniform(-0.7, 0.7), rng.uniform(-0.7, 0.7), rng.uniform(*GAP_RADIUS))
            for _ in range(rng.randint(*MAT_GAPS))]
    stalks = []
    while len(stalks) < style.leaves:
        x, y = rng.uniform(-1.0, 1.0), rng.uniform(-1.0, 1.0)
        edge = 1.0 + MAT_RAGGED[0] * math.sin(3 * math.atan2(y, x) + phases[0]) \
            + MAT_RAGGED[1] * math.sin(5 * math.atan2(y, x) + phases[1])
        if math.hypot(x, y) <= edge and all(math.hypot(x - gx, y - gy) > radius for gx, gy, radius in gaps):
            stalks.append((x, y, math.hypot(x, y) / edge))
    stalks.sort(key=lambda stalk: stalk[1])
    for x, y, out in stalks:
        base = cell.at(0.5 + x * rx, 0.55 + y * ry)
        heading = math.radians(-90.0 + rng.uniform(-style.turn_degrees, style.turn_degrees))
        young = rng.random() < style.young[0] + (style.young[1] - style.young[0]) * out ** 2
        length = fitted_length(cell, base, heading, rng.uniform(*style.length) * (1.0 - 0.3 * out * young))
        if length is None:
            continue
        leaf = ivy.Leaf(tuple(base), heading, length, cell.lift(base), ivy.pick_role(rng, "young" if young else
                                                                                       "mature"), rng.getrandbits(31))
        petiole = ivy.Leaf(leaf.base, leaf.heading, leaf.length, leaf.lift - PETIOLE_DROP, leaf.role, leaf.seed)
        if y < MAT_PETIOLES_BELOW and cell.holds(model_petiole_end(petiole)):
            model.add_petiole(petiole)
        model.add_leaf(leaf)


def model_petiole_end(leaf):
    """Roughly where a mat leaf's petiole ends: straight back from its base."""
    reach = leaf.length * ivy.PETIOLE_SHARE[1]
    return np.asarray(leaf.base) - reach * np.array((math.cos(leaf.heading), math.sin(leaf.heading)))


def shoot_path(rng, cell, start, heading, length):
    """A wandering shoot inside a cell: its points and the way it grows at each. Near the cell's edge it curves back
    towards the middle; where it still can't go on it stops."""
    points, headings, first = [np.asarray(start, dtype=float)], [heading], heading
    for _ in range(max(2, int(length / SHOOT_STEP))):
        heading += rng.uniform(-SHOOT_WANDER, SHOOT_WANDER) - SHOOT_PULL * (heading - first)
        ahead = points[-1] + SHOOT_STEP * direction(heading)
        if cell.overshoot(ahead, STEM_MARGIN) > cell.overshoot(points[-1], STEM_MARGIN):
            heading = turned_towards(heading, cell.middle() - points[-1], TURN_BACK)
            first = heading  # the pull back to its first heading would steer it out again
            ahead = points[-1] + SHOOT_STEP * direction(heading)
            if not cell.holds(ahead, STEM_WIDTH):
                break
        headings.append(heading)
        points.append(ahead)
    return points, headings


def direction(heading):
    return np.array((math.cos(heading), math.sin(heading)))


def turned_towards(heading, target, most):
    """The heading turned towards the direction `target` points, by at most `most` radians."""
    off = (math.atan2(target[1], target[0]) - heading + math.pi) % math.tau - math.pi
    return heading + max(-most, min(most, off))


def shoot(model, rng, cell, path, role):
    """A stem with leaves alternating on long petioles, smaller towards its growing end (the path's end); returns the
    path."""
    points, headings = path
    lift = min(cell.lift(p) for p in points)
    model.add_ribbon(points, STEM_WIDTH, (ivy.STEM_COLOUR, lift))
    count = max(2, int(len(points) * SHOOT_STEP * LEAVES_PER_METRE))
    for k in range(count):
        t = (k + 0.5) / count
        index = int(t * (len(points) - 1))
        node, along = points[index], headings[index]
        side = 1 if k % 2 else -1
        turn = along + side * math.radians(rng.uniform(*PETIOLE_TURN_DEGREES))
        length = (SHOOT_LEAF[0] + (SHOOT_LEAF[1] - SHOOT_LEAF[0]) * t) * rng.uniform(0.85, 1.15)
        petiole = length * rng.uniform(*ivy.PETIOLE_SHARE) * 0.6
        base = node + petiole * np.array((math.cos(turn), math.sin(turn)))
        heading = turn + rng.uniform(-0.4, 0.4)
        length = fitted_length(cell, base, heading, length)
        if length is None or not cell.holds(base):
            continue
        leaf_lift = cell.lift(node) + LIFT_PER_METRE * t * 0.2
        model.add_ribbon([node, (node + base) / 2, base], ivy.PETIOLE_WIDTH, (ivy.PETIOLE_COLOUR, leaf_lift))
        model.add_leaf(ivy.Leaf(tuple(base), heading, length, leaf_lift, ivy.pick_role(rng, role),
                                rng.getrandbits(31)))
    return points, headings


def tendrils(model, rng, cell, tip, heading):
    """Boston ivy's tendrils at a growing tip: short forks ending in sticky pads."""
    lift = cell.lift(tip) + LIFT_PER_METRE
    for _ in range(TENDRILS):
        turn = heading + rng.uniform(-0.9, 0.9)
        end = tip + rng.uniform(*TENDRIL_LENGTH) * np.array((math.cos(turn), math.sin(turn)))
        if not cell.holds(end, TENDRIL_PAD):
            continue
        model.add_ribbon([tip, (tip + end) / 2 + rng.uniform(-0.01, 0.01), end], TENDRIL_WIDTH,
                         (ivy.TENDRIL_COLOUR, lift))
        model.add_disc(end, TENDRIL_PAD, (ivy.TENDRIL_COLOUR, lift))


def tip_cell(model, rng):
    """A finger of leaves climbing from the cell's foot, side shoots low down, tendrils at its tip."""
    cell = Cell(ivy_atlas.TIP)
    foot = cell.at(*ivy_atlas.TIP.anchor)
    points, headings = shoot(model, rng, cell, shoot_path(rng, cell, foot, math.pi / 2, 0.9), "mature")
    for share, turn, length in ((0.12, 0.7, 0.5), (0.25, -0.7, 0.5), (0.45, 0.6, 0.35), (0.6, -0.6, 0.3)):
        index = int(share * len(points))
        shoot(model, rng, cell, shoot_path(rng, cell, points[index], headings[index] + turn, length), "mature")
    tendrils(model, rng, cell, points[-1], headings[-1])


def drape_cell(model, rng):
    """Strands hanging from the top of the cell, leaves hanging off them, the growing tips at the bottom."""
    cell = Cell(ivy_atlas.DRAPE)
    top = cell.at(*ivy_atlas.DRAPE.anchor)
    shoot(model, rng, cell, shoot_path(rng, cell, top, -math.pi / 2, 0.9), "mature")
    for offset, length in ((-0.17, 0.6), (-0.05, 0.85), (0.08, 0.7), (0.19, 0.5)):
        start = cell.at(ivy_atlas.DRAPE.anchor[0] + offset, ivy_atlas.DRAPE.anchor[1])
        shoot(model, rng, cell, shoot_path(rng, cell, start, -math.pi / 2 + offset, length), "mature")


def litter_cell(model, rng):
    """One fallen leaf in the middle of each part of the litter grid, turned any way."""
    roles, weights = zip(*LITTER_ROLES)
    for part in ivy_atlas.litter_leaves():
        cell = Cell(part, part.leafy)
        heading = rng.uniform(0.0, 2 * math.pi)
        length = rng.uniform(*LITTER_LENGTH)
        base = cell.middle() - BLADE_CENTRE * length * direction(heading)
        length = fitted_length(cell, base, heading, length)
        if length is None:
            continue
        model.add_leaf(ivy.Leaf(tuple(base), heading, length, 0.0, rng.choices(roles, weights)[0],
                                rng.getrandbits(31)))


def build_cells(model):
    rng = random.Random(SEED)
    mat(model, rng, Cell(ivy_atlas.YOUNG_MAT), YOUNG_STYLE)
    mat(model, rng, Cell(ivy_atlas.DENSE_MAT), DENSE_STYLE)
    mat(model, rng, Cell(ivy_atlas.EDGE_MAT), EDGE_STYLE)
    tip_cell(model, rng)
    drape_cell(model, rng)
    litter_cell(model, rng)


def cell_pixels(cell, size):
    u0, v0, u1, v1 = cell.uv_rect()
    return slice(round(v0 * size), round(v1 * size)), slice(round(u0 * size), round(u1 * size))


def measure(albedo, alpha):
    """Per cell: mean linear Y and blue of its leaf texels, opaque coverage, and the leafy part's bounds (cell units)."""
    covered = alpha > atlas.COVERED
    for cell in ivy_atlas.CELLS:
        ys, xs = cell_pixels(cell, SIZE)
        inside, colour = covered[ys, xs], albedo[ys, xs]
        rows, columns = np.nonzero(inside)
        height, width = inside.shape
        bounds = (columns.min() / width, rows.min() / height, (columns.max() + 1) / width, (rows.max() + 1) / height)
        contrast, dark = ivy.leaf_contrast(colour[inside])
        print(f"cell {cell.name:10s} Y {ivy.luminance(colour[inside]).mean():.3f} "
              f"blue {colour[inside][:, 2].mean():.3f} coverage {inside.mean():.1%} "
              f"contrast {contrast:.3f} darkest 5% Y {dark:.4f} "
              f"leafy ({', '.join(f'{b:.2f}' for b in bounds)})")


def save_previews(folder, maps):
    folder.mkdir(parents=True, exist_ok=True)
    albedo, normal, occlusion, alpha = maps
    atlas.save_png(ivy.shaded_preview(albedo, normal, occlusion, alpha), folder / f"{NAME}_shaded.png")
    flat = np.full_like(normal, 0.5)
    flat[..., 2] = 1.0
    atlas.save_png(ivy.shaded_preview(albedo, flat, np.ones_like(alpha), alpha), folder / f"{NAME}_albedo_on_grey.png")
    print(f"Previews written to {folder}")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    season = ivy.season()
    ivy.setup_scene((ATLAS_SPAN / 2, ATLAS_SPAN / 2), ATLAS_SPAN, SIZE)
    model = ivy.IvyModel(ivy.SEASONS[season], OCCLUSION_METRES)
    build_cells(model)
    model.build()

    name = NAME if season == "summer" else f"{NAME}_{season}"
    renders = ivy.render_passes(atlas.scratch_folder(name), (*ivy.PASSES, ivy.HEIGHT_PASS))
    output = atlas.output_folder(name)
    output.mkdir(parents=True, exist_ok=True)
    alpha = renders["albedo"][..., 3]
    occlusion = atlas.unpremultiply(renders["occlusion"], 1.0)[..., 0]
    height = atlas.unpremultiply(renders[ivy.HEIGHT_PASS], ivy.BLADE_BASE_HEIGHT)[..., 0]
    albedo = ivy.bake_leaf_shading(atlas.unpremultiply(renders["albedo"], 0.0), occlusion, height, alpha > atlas.COVERED)
    normal = atlas.unpremultiply(renders["normal"], np.array(atlas.FLAT_NORMAL, dtype=np.float32))
    smoothness = atlas.unpremultiply(renders["smoothness"], ivy.FLAT_SMOOTHNESS)[..., 0]
    thickness = atlas.unpremultiply(renders["thickness"], ivy.FLAT_THICKNESS)[..., 0]
    atlas.save_albedo(np.dstack([albedo * alpha[..., None], alpha]), output / f"{name}_albedo.png", DILATE_STEPS)
    atlas.save_normal(renders["normal"], output / f"{name}_normal.png")
    atlas.save_mask(occlusion, smoothness, output / f"{name}_mask.png")
    atlas.save_png(np.dstack([thickness, thickness, thickness, np.ones_like(alpha)]), output / f"{name}_thickness.png")
    print(f"Ivy cards written to {output}")
    measure(albedo, alpha)
    preview = atlas.preview_folder()
    if preview is not None:
        save_previews(preview, (albedo, normal, occlusion, alpha))


if __name__ == "__main__":
    main()
