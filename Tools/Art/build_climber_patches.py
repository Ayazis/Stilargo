"""Builds the climber patches code places on the walls of ordinary town houses: Boston ivy from the ivy kit, with its
own brighter textures (make_climber_textures.py).

Each patch is Assets/_Project/Art/Models/Climbers/<Name>/<Name>.fbx: the object <Name> (opaque shell and old stems,
slots IvyStem and ClimberMass), which is the far version on its own, with the child <Name>Cards (leaf cards, slots
ClimberLeaf and ClimberLeafBronze, drawn near only). Origin: on the wall at the foot, mid width (eave: at the eave line;
roof curl: at the eave, lying up a ROOF_PITCH slope; corner: on the corner edge). Patches grow out of their wall along
Blender -Y (Unity +Z); the corner also along +X (Unity -X). Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_climber_patches.py -- [--preview <folder>]
"""
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.append(str(Path(__file__).resolve().parent))
from kit import climber_cards, climber_mesh, climber_preview  # noqa: E402
from kit.build import MODEL_ROOT, export, save_blend  # noqa: E402
from kit.climber_growth import Coverage, Growth, Rect, Shoot  # noqa: E402

BLEND = Path(__file__).resolve().parent / "Blend" / "ClimberPatches.blend"
MODEL_FOLDER = "Climbers"
ROOF_PITCH = 30.0
SEED = 71
BLEND_SPACING = 6.0
EAVE_DROP = 1.4
ACROSS = 1.5708  # radians: a shoot heading along the wall
HANGING = 3.1416


def grow_column(growth, lean):
    """Two or three stems straight up between two windows, short side shoots off them."""
    rng = growth.rng
    for start, length, turn in ((0.0, 6.4, lean), (-0.18, 4.4, -0.12), (0.2, 2.8, 0.2)):
        main = growth.shoot((start, 0.05), turn, Shoot(length, (0.3, 0.1), wander=0.24))
        growth.branch(main, 0.55, Shoot(rng.uniform(0.35, 0.65), (0.19, 0.08)), (0.7, 1.4))
        growth.trunk(main, 0.45, 0.065)
    grow_root_mass(growth, 3, 0.9)


def grow_root_mass(growth, shoots, spread, reach=1.6):
    """The thick old growth round the root: short shoots fanning up to `spread` radians off upright."""
    rng = growth.rng
    for k in range(shoots):
        heading = spread * (2.0 * (k + 0.5) / shoots - 1.0) + rng.uniform(-0.15, 0.15)
        growth.shoot((0.0, 0.05), heading, Shoot(rng.uniform(reach * 0.5, reach), (0.34, 0.16), wander=0.25))


def grow_spread(growth, headings):
    """A ragged fan from one root: long stems apart from each other, so the wall shows between them."""
    rng = growth.rng
    for heading, length in headings:
        main = growth.shoot((heading * 0.15, 0.05), heading, Shoot(length, (0.3, 0.09), wander=0.2, pull=0.12))
        growth.shoot(main[len(main) // 2], heading * 0.2, Shoot(length * 0.4, (0.22, 0.08)))
        growth.branch(main, 0.7, Shoot(rng.uniform(0.35, 0.8), (0.18, 0.08)), (0.6, 1.2))
        growth.trunk(main, 0.5, 0.065)
    grow_root_mass(growth, 8, 1.3, 2.6)


def grow_corner(growth):
    rng = growth.rng
    for start, heading, length in ((0.05, 0.0, 6.9), (-0.25, -0.3, 4.8), (0.3, 0.32, 4.2), (-0.4, -0.85, 2.0),
                                   (0.4, 0.9, 2.2)):
        main = growth.shoot((start, 0.05), heading, Shoot(length, (0.3, 0.1), wander=0.2, pull=0.14))
        growth.branch(main, 0.65, Shoot(rng.uniform(0.45, 1.0), (0.2, 0.08)), (0.8, 1.5))
        growth.trunk(main, 0.4, 0.075)
    grow_root_mass(growth, 4, 1.1)


def grow_eave(growth):
    """A thick run along the eave with strands of uneven length hanging from it."""
    rng = growth.rng
    growth.shoot((-1.85, -0.14), ACROSS, Shoot(3.7, (0.2, 0.2), wander=0.18, pull=0.3))
    u = -1.75
    while u < 1.8:
        length = 0.45 + rng.random() ** 1.4 * 0.8
        growth.shoot((u, -0.15), HANGING + rng.uniform(-0.3, 0.3), Shoot(length, (0.22, 0.07), wander=0.2, pull=0.2))
        u += rng.uniform(0.25, 0.65)


def grow_roof_curl(growth):
    """Creeping up from the eave in ragged tongues."""
    rng = growth.rng
    growth.shoot((-1.3, 0.05), ACROSS, Shoot(2.6, (0.24, 0.24), wander=0.25, pull=0.3))
    for u, length in ((-1.15, 1.2), (-0.65, 2.3), (-0.15, 1.5), (0.35, 2.5), (0.85, 1.0), (1.2, 1.7)):
        main = growth.shoot((u, -0.1), rng.uniform(-0.35, 0.35), Shoot(length, (0.27, 0.07), wander=0.35))
        growth.branch(main, 0.55, Shoot(rng.uniform(0.25, 0.55), (0.14, 0.06)), (0.7, 1.4))


def grow_foot(growth):
    """A skirt along the wall's foot with a lumpy top."""
    rng = growth.rng
    growth.shoot((-1.05, 0.12), ACROSS, Shoot(2.1, (0.3, 0.3), wander=0.15, pull=0.35))
    u = -1.05
    while u < 1.1:
        growth.shoot((u, 0.05), rng.uniform(-0.6, 0.6), Shoot(rng.uniform(0.2, 0.6), (0.24, 0.1), wander=0.3))
        u += rng.uniform(0.25, 0.4)


def dress_wall(planner):
    planner.shoot_tips(0.6)


def dress_eave(planner):
    hanging = [(u, v + 0.12) for u, v, _, dv in planner.growth.tips if dv < -0.5]
    planner.strands(hanging, (0.3, 0.6))


@dataclass(frozen=True)
class Patch:
    name: str
    rect: Rect
    surface: object
    grow: object
    dress: object
    cover: float  # share of the rectangle the shell covers; the cards add to it
    far_triangles: int
    stage: object


def wall_patch(name, width, height, grow, cover, far_triangles):
    rect = Rect(-width / 2, width / 2, 0.0, height)
    return Patch(name, rect, climber_mesh.Wall(), grow, dress_wall, cover, far_triangles,
                 lambda: climber_preview.wall_stage(rect))


def patches():
    corner = Rect(-1.5 - climber_mesh.CORNER_HALF_ARC, 1.5 + climber_mesh.CORNER_HALF_ARC, 0.0, 7.0)
    eave = Rect(-2.0, 2.0, -EAVE_DROP, 0.0)
    curl = Rect(-1.5, 1.5, -0.2, 2.5)
    return (
        wall_patch("ClimberColumnA", 1.5, 6.0, lambda g: grow_column(g, 0.04), 0.43, 790),
        wall_patch("ClimberColumnB", 1.75, 6.0, lambda g: grow_column(g, -0.14), 0.41, 790),
        wall_patch("ClimberSpreadA", 4.0, 5.0,
                   lambda g: grow_spread(g, ((-0.95, 2.7), (-0.42, 4.4), (0.05, 4.9), (0.55, 3.8), (1.15, 2.4))),
                   0.39, 795),
        wall_patch("ClimberSpreadB", 4.0, 5.0,
                   lambda g: grow_spread(g, ((-1.15, 2.4), (-0.55, 3.6), (-0.1, 4.6), (0.28, 5.0), (0.85, 3.0))),
                   0.38, 795),
        Patch("ClimberCorner", corner, climber_mesh.OuterCorner(), grow_corner, dress_wall, 0.46, 800,
              climber_preview.corner_stage),
        Patch("ClimberEave", eave, climber_mesh.Wall(), grow_eave, dress_eave, 0.42, 750,
              climber_preview.eave_stage),
        Patch("ClimberRoofCurl", curl, climber_mesh.RoofFromEave(ROOF_PITCH), grow_roof_curl, dress_wall, 0.41, 750,
              climber_preview.roof_stage),
        wall_patch("ClimberFoot", 2.5, 0.8, grow_foot, 0.55, 300),
    )


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def build(patch, seed):
    """The patch's shell and card objects, and its coverage and cards for the report."""
    rng = random.Random(seed)
    growth = Growth(patch.rect, rng)
    patch.grow(growth)
    growth.clump_up()
    coverage = Coverage(growth, patch.cover, seed * 0.37)
    budget = patch.far_triangles - climber_mesh.stem_triangles(patch.surface, growth.trunks)
    mesh, field, shell = climber_mesh.build_shell_mesh(patch.surface, coverage, growth.clumps, budget)
    climber_mesh.add_stems(mesh, patch.surface, growth.trunks, field.offset)
    body = climber_mesh.shell_object(mesh, patch.name)
    planner = climber_cards.LeafPlanner(growth, field, rng)
    planner.fringe(shell.rims)
    planner.shingle()
    patch.dress(planner)
    cards = climber_cards.cards_object(f"{patch.name}Cards", patch.surface, patch.rect, planner.leaves, rng)
    return body, cards, coverage, planner.leaves


def report(patch, body, cards, coverage, leaves):
    points = [vertex.co for obj in (body, cards) for vertex in obj.data.vertices]
    low = [min(p[a] for p in points) for a in range(3)]
    high = [max(p[a] for p in points) for a in range(3)]
    shell, total = climber_preview.covered_share(coverage, leaves)
    area = sum(face.area for face in cards.data.polygons)
    print(f"REPORT {patch.name}: far {triangles(body)} tris, near {triangles(body) + triangles(cards)} tris, "
          f"{len(leaves)} cards {area:.1f} m2, covered shell {shell:.0%} near {total:.0%}, "
          f"x {low[0]:.2f}..{high[0]:.2f} y {low[1]:.2f}..{high[1]:.2f} z {low[2]:.2f}..{high[2]:.2f}")


def argument(name):
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return Path(arguments[arguments.index(name) + 1]) if name in arguments else None


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    preview = argument("--preview")
    if preview is not None:
        climber_preview.start_rendering()
    entries = []
    built = {}
    for index, patch in enumerate(patches()):
        body, cards, coverage, leaves = build(patch, SEED + index)
        report(patch, body, cards, coverage, leaves)
        export(body, MODEL_ROOT / MODEL_FOLDER / patch.name / f"{patch.name}.fbx", children=(cards,))
        if preview is not None:
            entries.append((patch.name, climber_preview.render_patch(preview, patch.name, patch.stage(), body, cards)))
        body.location = Vector((index * BLEND_SPACING, 0.0, 0.0))
        built[patch.name] = (body, cards)
    if preview is not None:
        render_overgrown_house(preview, built)
        climber_preview.sheet(preview.resolve() / "sheet.png", entries)
    for obj in bpy.data.objects:
        obj.hide_render = False
    save_blend(BLEND)


def render_overgrown_house(folder, built):
    """The patches together on one house front, as the planner might place them."""
    eaves = climber_preview.HOUSE_EAVES
    right = climber_preview.HOUSE_RIGHT
    placements = (("ClimberCorner", (right, 0.0, 0.0)), ("ClimberColumnA", (2.1, 0.0, 0.0)),
                  ("ClimberSpreadA", (-2.45, 0.0, 0.0)), ("ClimberEave", (-3.6, 0.0, eaves)),
                  ("ClimberEave", (0.8, 0.0, eaves)), ("ClimberFoot", (0.7, 0.0, 0.0)),
                  ("ClimberRoofCurl", (3.6, 0.0, eaves + 0.02)))
    climber_preview.render_house(folder, [(built[name], Vector(spot)) for name, spot in placements])


if __name__ == "__main__":
    main()
