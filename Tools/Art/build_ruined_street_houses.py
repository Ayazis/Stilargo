"""Builds the ruined houses that stand on the town's street plots (ruined_street_designs.py), in the House 1 ruin's
style, on the shared kit (kit.street_ruin). Each piece is baked once and exported twice: itself and its mirror image,
which shares its sheets.

Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_ruined_street_houses.py -- [--piece <name>]
        [--shape] [--preview <folder>]
    blender ... -- --publish

A build saves the .blend and stages the FBX and chimney tops under Builds/RuinedBlockStaging; --publish copies what is
staged into the Unity project, all at once, so Unity never imports half a set. The baked textures are written straight
into the project. --shape builds only the slim model, for judging the silhouette (no bake; its .blend is staged for
preview_ruined_block.py).

Conventions as in build_house_1.py: metres, origin at the bottom centre of the plot, Z up, the front faces -Y.
"""
import shutil
import sys
from pathlib import Path

import bpy

sys.path.append(str(Path(__file__).resolve().parent))
from kit import state  # noqa: E402
from kit.build import (bake, bake_specs, export, join, remove_hidden_faces, save_blend,  # noqa: E402
                       write_chimney_tops)
from kit.fidelity import DETAILED, SLIM  # noqa: E402
from kit.materials import RoofMoss, Weathering, make_materials  # noqa: E402
from kit.mirrored_twin import check_twin, mirrored_twin  # noqa: E402
from kit.party_line import keep_within_party_lines  # noqa: E402
from kit.ruin_parts import ERODED, FADED, LICHEN  # noqa: E402
from kit.ruin_preview import render_ruin_views  # noqa: E402
from kit.street_ruin import build_street_ruin, chimney_top  # noqa: E402
from kit.street_ruin_checks import report  # noqa: E402
from kit.weeds import build_weeds  # noqa: E402
from ruined_street_designs import PIECES  # noqa: E402

MODEL_ROOT = Path("Assets/_Project/Art/Models")
BLEND_ROOT = Path("Tools/Art/Blend")
STAGING = Path("Builds/RuinedBlockStaging")
STAGED_MODELS = STAGING / "models"
STAGED_SHAPES = STAGING / "shapes"
HOUSE_SHEET, ROOF_SHEET, INSIDE_SHEET = 4096, 2048, 2048

# The inside paint is a colour over a pale scan of about this linear albedo.
PAINT_SCAN_ALBEDO = 0.45
GRIMED_STONE = (0.8, 0.78, 0.73)  # as House 1's: darkened by a century of grime
# Warm, dark brick against the pale render, so the two show apart from the game's camera at the same average.
WARM_BRICK = {"Brick": (0.95, 0.7, 0.56), "BrickBroken": (0.86, 0.65, 0.53)}
# The tiles keep more of their clay colour than House 1's and grow less moss: beside the intact neighbours' red roofs
# a greyer one stood out.
WARM_TILES = {"RoofTile": 0.9, "RoofTileChannel": 0.9, "RoofTileC": 0.82, "Terracotta": 0.82}
BRICK_SATURATION = {"Brick": 0.8, "BrickBroken": 0.72}
ROOF_MOSS = RoofMoss(shaded_towards=(1.0, 1.0), share=0.5)


def slot_colours(site, render_colour):
    colours = {f"InsidePaint{storey}": tuple(channel / PAINT_SCAN_ALBEDO for channel in paint)
               for storey, paint in enumerate(site.paint)}
    colours["Stone"] = GRIMED_STONE
    colours["OldRender"] = render_colour
    colours.update(WARM_BRICK)
    return colours


def weathering(site):
    """A century of weather. Moss comes in noise patches over the whole height, so it lies in no band; the render
    takes neither moss nor the walls' painted grime, so it stays flat and pale against the brick."""
    eaves = site.layout.eaves
    moss = {"Brick": (0.2, 0.0, eaves * 2), "Stone": (0.4, 0.0, eaves * 3), "StoneDark": (0.4, 0.0, eaves * 3),
            "StoneGrime": (0.55, 0.0, eaves * 3), "RoofTileC": (0.35, eaves, eaves + 4.0)}
    faded = {**FADED, **WARM_TILES, **BRICK_SATURATION}
    return Weathering(moss, faded, {**LICHEN, "OldRender": 0.05}, ("Brick", "BrickBroken"), ERODED, (), ROOF_MOSS)


def model_paths(model):
    return STAGED_MODELS / model / f"{model}.fbx", BLEND_ROOT / f"{model}.blend"


def build(site, fidelity, name):
    house, spots = build_street_ruin(site, fidelity, ROOF_MOSS)
    house.name = name
    keep_within_party_lines(house, site.party_lines())
    return house, spots


def with_weeds(site, house, spots):
    """The weeds joined in after the bake, so they cast no baked shadow."""
    house = join([house, build_weeds(spots)], house, house.name)
    keep_within_party_lines(house, site.party_lines())
    bpy.context.view_layer.objects.active = house
    bpy.ops.object.material_slot_remove_unused()
    return house


def build_shape(site, name, preview):
    """The slim build with its plants, for judging the silhouette."""
    house, spots = build(site, SLIM, name)
    remove_hidden_faces(house)
    house = with_weeds(site, house, spots)
    report(name, site, house)
    save_blend(STAGED_SHAPES / f"{name}.blend")
    if preview:
        render_ruin_views(preview, name)


def sheets_for(house, name):
    """The bakes this model needs: a roofless shell has no tiles, so no roof sheet."""
    used = {house.data.materials[polygon.material_index].name for polygon in house.data.polygons}
    return tuple(spec for spec in bake_specs(name, HOUSE_SHEET, ROOF_SHEET, INSIDE_SHEET)
                 if not spec.only_materials or used.intersection(spec.only_materials))


def build_model(site, name):
    """Bakes, stages and saves the model; returns it."""
    detailed, _ = build(site, DETAILED, name + "Detailed")
    house, spots = build(site, SLIM, name)
    remove_hidden_faces(house)
    bake(detailed, house, sheets_for(house, name))
    house = with_weeds(site, house, spots)
    report(name, site, house)
    export_with_chimney(house, name, chimney_top(site, house))
    return house


def export_with_chimney(house, name, top):
    output, blend = model_paths(name)
    export(house, output)
    if top is not None:
        state.chimney_tops[:] = [top]
        write_chimney_tops(name, STAGED_MODELS)
        print(f"MEASURE {name} chimney top ({top[0]:.2f}, {top[1]:.2f}, {top[2]:.2f})")
    save_blend(blend)


def build_twin(site, house, name):
    """The mirror image, on the same sheets and material slots."""
    normal, astray, flipped = check_twin(house)
    print(f"MEASURE {name} twin: normals off {normal:.3f} deg at most, tangents astray on {astray:.3%} of corners,"
          f" bitangent sign flipped on {flipped:.0%}")
    top = chimney_top(site, house)
    twin = mirrored_twin(house, name)
    bpy.data.objects.remove(house)
    export_with_chimney(twin, name, top and (-top[0], top[1], top[2]))


def build_piece(name, preview, is_shape_only):
    site, render_colour, twin_name = PIECES[name]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(site.layout, slot_colours(site, render_colour), weathering(site))
    if is_shape_only:
        build_shape(site, name, preview)
        return
    house = build_model(site, name)
    build_twin(site, house, twin_name)
    if preview:
        bpy.ops.wm.open_mainfile(filepath=str(model_paths(name)[1].resolve()))
        render_ruin_views(preview, name)


def publish():
    """Copies every staged model into the project."""
    for folder in sorted(STAGED_MODELS.iterdir()):
        target = MODEL_ROOT / folder.name
        target.mkdir(parents=True, exist_ok=True)
        for file in folder.iterdir():
            shutil.copyfile(file, target / file.name)
        # A rebuild without a chimney must not leave the old one's smoke behind.
        stale = target / f"{folder.name}.chimneys.json"
        if stale.exists() and not (folder / stale.name).exists():
            stale.unlink()
        print(f"Published {folder.name}")


def argument(args, flag):
    return args[args.index(flag) + 1] if flag in args else None


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--publish" in args:
        publish()
        return
    names = argument(args, "--piece").split(",") if "--piece" in args else list(PIECES)
    for name in names:
        build_piece(name, argument(args, "--preview"), "--shape" in args)


if __name__ == "__main__":
    main()
