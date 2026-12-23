"""The start house's searchable furniture and its loot (docs/start-house-search-assets.md): a low chest of drawers
(search_chest.py) and a tall cupboard (search_cupboard.py) in three widths, a canvas pack, a brass key and a cash tray.

Conventions (Blender space, metres): root at the floor centre of the footprint, Z up, the front faces -Y (Unity +Z).
"Left" and "right" are as seen by someone facing the front. One FBX per piece; the moving drawer and doors are
separate objects whose origins are their closed position and hinge axes. Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_search_furniture.py -- [--preview <folder>]
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from canal_kit import BLEND_ROOT, MODEL_ROOT, Mesh, make_materials
from kit import furniture
from kit.furniture import add_part, chamfer_box, loft, new_root, torus
from kit.weathered_board import Wear, board
from search_chest import build_chest
from search_cupboard import OPEN_DEGREES, build_cupboard
from search_furniture_parts import WIDTHS, X, Y, Z, Piece, finish_part

FOLDER = MODEL_ROOT / "SearchFurniture"
SEED = 7


# The flap's path (y, z) from the back over the top and down the front.
FLAP_PATH = ((0.1, 0.19), (0.09, 0.262), (0.05, 0.278), (-0.065, 0.278), (-0.11, 0.262), (-0.13, 0.22),
             (-0.14, 0.135))


def append(mesh, other, placement):
    """Adds `other`'s faces to `mesh`, moved by `placement`."""
    other.bm.transform(placement)
    data = bpy.data.meshes.new("Appended")
    other.bm.to_mesh(data)
    other.bm.free()
    mesh.bm.from_mesh(data)
    bpy.data.meshes.remove(data)


def ribbon(mesh, path, centre_x, width, lift, thickness, material):
    """A band following `path` in the Y-Z plane, `lift` metres outside it."""
    middle = Vector((0.0, 0.0, 0.12))
    rings = []
    for y, z in path:
        outward = (Vector((0.0, y, z)) - middle).normalized()
        inner = Vector((0.0, y, z)) + outward * lift
        outer = inner + outward * thickness
        rings.append([(centre_x - width / 2, inner.y, inner.z), (centre_x + width / 2, inner.y, inner.z),
                      (centre_x + width / 2, outer.y, outer.z), (centre_x - width / 2, outer.y, outer.z)])
    loft(mesh, rings, material)


def build_pack():
    root = new_root("SearchPack")
    mesh = Mesh()
    build_pack_body(mesh)
    build_pack_flap(mesh)
    build_pack_straps(mesh)
    add_part("Pack", mesh, root)
    return Piece(root)


def pack_ring(half_width, half_depth, z):
    """A rounded-rectangle cross-section of the pack at height z."""
    corner = ((1.0, 0.55), (0.75, 0.9), (0.3, 1.0), (-0.3, 1.0), (-0.75, 0.9), (-1.0, 0.55),
              (-1.0, -0.55), (-0.75, -0.9), (-0.3, -1.0), (0.3, -1.0), (0.75, -0.9), (1.0, -0.55))
    return [(x * half_width, y * half_depth, z) for x, y in corner]


def build_pack_body(mesh):
    loft(mesh, [pack_ring(*ring) for ring in
                ((0.17, 0.095, 0.0), (0.19, 0.12, 0.025), (0.188, 0.125, 0.13), (0.18, 0.11, 0.235),
                 (0.165, 0.09, 0.262))], "Rope")
    for side in (-1, 1):
        chamfer_box(mesh, (side * 0.198, 0.0, 0.08), (0.055, 0.16, 0.135), "Rope", 0.014)
        chamfer_box(mesh, (side * 0.201, 0.0, 0.156), (0.056, 0.17, 0.028), "CanvasA", 0.008)
    chamfer_box(mesh, (0.0, -0.126, 0.065), (0.27, 0.035, 0.1), "Rope", 0.012)


# The flap's path (y, z) from the back over the top and down the front.
FLAP_PATH = ((0.1, 0.19), (0.09, 0.262), (0.05, 0.278), (-0.065, 0.278), (-0.11, 0.262), (-0.13, 0.22),
             (-0.14, 0.135))


def ribbon(mesh, path, centre_x, width, lift, thickness, material):
    """A band following `path` in the Y-Z plane, `lift` metres outside it."""
    middle = Vector((0.0, 0.0, 0.12))
    rings = []
    for y, z in path:
        outward = (Vector((0.0, y, z)) - middle).normalized()
        inner = Vector((0.0, y, z)) + outward * lift
        outer = inner + outward * thickness
        rings.append([(centre_x - width / 2, inner.y, inner.z), (centre_x + width / 2, inner.y, inner.z),
                      (centre_x + width / 2, outer.y, outer.z), (centre_x - width / 2, outer.y, outer.z)])
    loft(mesh, rings, material)


def build_pack_flap(mesh):
    ribbon(mesh, FLAP_PATH, 0.0, 0.35, 0.0, 0.016, "Rope")
    chamfer_box(mesh, (0.0, -0.148, 0.108), (0.28, 0.014, 0.022), "CanvasA", 0.004)


def build_pack_straps(mesh):
    path = FLAP_PATH + ((-0.145, 0.06),)
    for side in (-1, 1):
        x = side * 0.09
        ribbon(mesh, path, x, 0.038, 0.017, 0.007, "Wood")
        for dx, dz, w, h in ((0, 0.022, 0.05, 0.008), (0, -0.022, 0.05, 0.008), (-0.022, 0, 0.008, 0.036),
                             (0.022, 0, 0.008, 0.036)):
            mesh.box((x + dx, -0.165, 0.11 + dz), (w, 0.01, h), "Iron")
    handle = Matrix.Translation((0.0, 0.06, 0.282)) @ Matrix.Rotation(math.radians(90), 4, "X")
    torus(mesh, handle, 0.045, 0.01, "Wood", segments=10, sides=5)


def build_key():
    """Lies flat: the split ring, the bow, the shank and two teeth along X."""
    root = new_root("SearchKey")
    mesh = Mesh()
    lie = 0.0035
    torus(mesh, Matrix.Translation((-0.0215, 0.002, lie - 0.001)), 0.012, 0.0018, "Bronze", segments=9)
    torus(mesh, Matrix.Translation((-0.006, 0.0, lie)), 0.0095, 0.0033, "Bronze", segments=9)
    mesh.cylinder((0.003, 0, lie), (0.035, 0, lie), 0.0033, "Bronze", segments=6)
    mesh.box((0.021, -0.008, lie), (0.006, 0.012, 0.005), "Bronze")
    mesh.box((0.031, -0.009, lie), (0.008, 0.014, 0.005), "Bronze")
    add_part("Key", mesh, root)
    return Piece(root)


def build_cash_tray():
    rng = random.Random(f"{SEED}CashTray")
    root = new_root("CashTray")
    mesh = Mesh()
    width, depth, height, wall = 0.24, 0.16, 0.042, 0.012
    board(mesh, (0, 0, 0.006), (width - wall, depth - wall, 0.01), X, (Z, 1), "GreyWoodDark", rng, Wear(chips=0))
    for side in (-1, 1):
        board(mesh, (side * (width - wall) / 2, 0, height / 2), (wall, depth, height), Y, (X, side), "GreyWood", rng,
              Wear(chips=1, grain=0.0006))
        board(mesh, (0, side * (depth - wall) / 2, height / 2), (width - wall * 2, wall, height), X, (Y, side),
              "GreyWood", rng, Wear(chips=1, grain=0.0006))
    for x, y, turn, layers in ((-0.052, 0.004, 6, 4), (0.05, -0.008, -9, 3)):
        build_note_stack(mesh, (x, y, 0.01), math.radians(turn), layers)
    finish_part("Tray", mesh, root, rng)
    return Piece(root)


def build_note_stack(mesh, base, turn, layers):
    """Folded plain notes, each a little askew on the one below."""
    thickness = 0.006
    for layer in range(layers):
        note = Mesh()
        note.box((0, 0, 0), (0.082, 0.118, thickness - 0.0015), "CanvasA")
        append(mesh, note, Matrix.Translation(Vector(base) + Vector((0, 0, thickness * (layer + 0.5))))
               @ Matrix.Rotation(turn * (-1) ** layer, 4, "Z"))


PIECES = {
    **{f"LowChest_{size}": (build_chest, size) for size in WIDTHS},
    **{f"TallCupboard_{size}": (build_cupboard, size) for size in WIDTHS},
    "SearchPack": (build_pack, None),
    "SearchKey": (build_key, None),
    "CashTray": (build_cash_tray, None),
}


def build_piece(name):
    build, size = PIECES[name]
    return build(size) if size else build()


def build_and_export(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0  # no .blend1 backups beside the generated files
    make_materials()
    piece = build_piece(name)
    furniture.report(piece.root)
    furniture.export_model(piece.root, FOLDER / f"{name}.fbx")
    BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((BLEND_ROOT / f"{name}.blend").resolve()))


def run():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in PIECES:
        build_and_export(name)
    if "--preview" in args:
        from search_furniture_preview import render_previews
        render_previews(args[args.index("--preview") + 1], build_piece, OPEN_DEGREES)


run()
