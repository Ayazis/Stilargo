"""The hand-held versions of four finds soldiers carry: the Loot package's geometry and texture sheets, stood in a hand
instead of lying on the ground. No sheet is painted here.

Conventions, as build_rifle.py has them (Blender space, metres): the barrel or blade runs along +Y, Z is up, the sights
are up and the origin is where the hand holds the thing.

    blender --background --factory-startup --python Tools/Art/build_held_items.py -- [--preview <folder>]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

import held_items_preview
import remains_loot_built as built
from canal_kit import BLEND_ROOT, MATERIALS, MODEL_ROOT, TEXTURE_ROOT, make_materials
from kit.aged_scan import UPRIGHT, show_sheet
from kit.build import save_blend
from kit.furniture import export_model, triangle_count
from kit.props import at, to_grounded_model
from remains_loot_painted import slot_for, unwrap
from remains_loot_pieces import Find, merge, shared_piece

FOLDER = MODEL_ROOT / "Held"
BLEND_GAP = 0.3

# Where each muzzle tip lies from the firing hand.
RIFLE_MUZZLE = Vector((0.0, 0.941, 0.055))  # origin on the wrist of the stock, 6 cm behind the trigger
PISTOL_MUZZLE = Vector((0.0, 0.179, 0.071))  # origin in the middle of the palm
MUZZLE_RING = 0.003  # depth of the front-most slice whose middle is the bore
SCAN_TO_FORWARD = at(rz=90.0)  # the gun scans point along +X

# The same scans, parts, turns and budgets as build_remains_loot, so the triangles and UVs match its sheets.
RIFLE = Find("bolt_action_rifle_7_62", None, lambda name: "bullet" not in name, turn=-8, budget=14000)
PISTOL = Find("service_pistol", None,
              tuple(f"service_pistol_{part}_a" for part in ("pistol", "slide", "hammer", "trigger")), turn=14)
MAGAZINE = Find("service_pistol", None, ("service_pistol_magazine_loaded",), turn=-25, budget=3000)
FLOOR_SLICE = 0.004  # the bottom of grip and magazine, matched to seat one in the other
FLOORPLATE_PROUD = 0.001
FLOORPLATE_SHOWING = 0.006  # magazine above this height is hidden inside the grip

# The resting poses remains_loot_built gives its knife and bandage, undone here.
KNIFE_RESTING = at(ry=4.4, rz=8.0)
BANDAGE_RESTING = at(rz=-20.0)
KNIFE_GRIP_MIDDLE = Vector((-0.064, 0.0, 0.0))  # middle of the leather wrap, in the builder's frame
# Blade (+X) to +Y, spine (+Y) up, flat of the blade across.
KNIFE_TO_HAND = Matrix(((0.0, 0.0, 1.0), (1.0, 0.0, 0.0), (0.0, 1.0, 0.0))).to_4x4()
# Loose end (+X) down, roll axis (+Y) to +X, so the cloth leaves the far side of the roll.
BANDAGE_TO_HAND = Matrix(((0.0, 1.0, 0.0), (0.0, 0.0, -1.0), (-1.0, 0.0, 0.0))).to_4x4()


def bounds(verts):
    points = [vert.co for vert in verts]
    low = Vector([min(point[axis] for point in points) for axis in range(3)])
    high = Vector([max(point[axis] for point in points) for axis in range(3)])
    return low, high


def transform(mesh, matrix):
    bmesh.ops.transform(mesh.bm, matrix=matrix, verts=mesh.bm.verts)


def rigid_fit(source, target):
    """The rotation and move that carry the source points onto the target points, given in the same order."""
    source, target = (np.array([vert.co for vert in verts]) for verts in (source, target))
    source_middle, target_middle = source.mean(axis=0), target.mean(axis=0)
    left, _, right = np.linalg.svd((source - source_middle).T @ (target - target_middle))
    mirrored = np.sign(np.linalg.det(left @ right))
    rotation = Matrix((right.T @ np.diag((1.0, 1.0, mirrored)) @ left.T).tolist()).to_4x4()
    return Matrix.Translation(Vector(target_middle)) @ rotation @ Matrix.Translation(-Vector(source_middle))


def loot_piece(name, find):
    """The find with exactly the Loot model's triangles and UVs, back in the scan's own axes. It has to be thinned lying
    as the Loot model lies, because the thinning depends on the pose."""
    whole = find._replace(budget=sys.maxsize)
    lying = shared_piece(name, whole)
    standing = shared_piece(name, whole._replace(pose=UPRIGHT, turn=0.0))
    mesh = shared_piece(name, find)
    transform(mesh, rigid_fit(lying.bm.verts, standing.bm.verts))
    return mesh


def aim_forward(mesh, muzzle):
    """Turns a gun scan to point along +Y and slides it until the middle of its front-most slice is at `muzzle`."""
    transform(mesh, SCAN_TO_FORWARD)
    front = bounds(mesh.bm.verts)[1].y
    low, high = bounds([vert for vert in mesh.bm.verts if vert.co.y > front - MUZZLE_RING])
    bore = Vector(((low.x + high.x) / 2, front, (low.z + high.z) / 2))
    transform(mesh, Matrix.Translation(muzzle - bore))


def rifle():
    mesh = loot_piece("RifleBoltAction", RIFLE)
    aim_forward(mesh, RIFLE_MUZZLE)
    return mesh


def _floor_middle(mesh):
    floor = bounds(mesh.bm.verts)[0].z
    low, high = bounds([vert for vert in mesh.bm.verts if vert.co.z < floor + FLOOR_SLICE])
    return Vector(((low.x + high.x) / 2, (low.y + high.y) / 2, floor))


def seated_floorplate(gun):
    """The loaded magazine pushed home into the grip, cut down to what shows below it."""
    magazine = loot_piece("PistolMagazine", MAGAZINE)
    seat = _floor_middle(gun) - _floor_middle(magazine) - Vector((0.0, 0.0, FLOORPLATE_PROUD))
    transform(magazine, Matrix.Translation(seat))
    top = bounds(magazine.bm.verts)[0].z + FLOORPLATE_SHOWING
    hidden = [face for face in magazine.bm.faces if min(vert.co.z for vert in face.verts) > top]
    bmesh.ops.delete(magazine.bm, geom=hidden, context="FACES")
    return magazine


def pistol():
    mesh = loot_piece("PistolService", PISTOL)
    merge(mesh, seated_floorplate(mesh))
    aim_forward(mesh, PISTOL_MUZZLE)
    return mesh


def built_piece(name, builder):
    """A built find exactly as the Loot package unwraps it, with its painted sheet shown."""
    slot = slot_for(name)
    mesh = builder(slot)
    unwrap(mesh)
    show_sheet(slot)
    return mesh


def knife():
    mesh = built_piece("KnifeOld", built.knife)
    transform(mesh, KNIFE_RESTING.inverted())
    low, high = bounds(mesh.bm.verts)
    to_builder_frame = Vector((built.BLADE_LENGTH - high.x, -(low.y + high.y) / 2, -(low.z + high.z) / 2))
    transform(mesh, KNIFE_TO_HAND @ Matrix.Translation(to_builder_frame - KNIFE_GRIP_MIDDLE))
    return mesh


def bandage():
    mesh = built_piece("BandageRoll", built.bandage)
    transform(mesh, BANDAGE_RESTING.inverted())
    low, high = bounds(mesh.bm.verts)
    radius = (high.z - low.z) / 2
    roll_middle = Vector((low.x + radius, (low.y + high.y) / 2, high.z - radius))
    transform(mesh, BANDAGE_TO_HAND @ Matrix.Translation(-roll_middle))
    return mesh


MODELS = {"HeldRifle": rifle, "HeldPistol": pistol, "HeldKnife": knife, "HeldBandage": bandage}


def require_sheets(obj):
    for material in obj.data.materials:
        if not (TEXTURE_ROOT / material.name / f"{material.name}_mask.png").exists():
            raise FileNotFoundError(f"{obj.name}: no sheet for {material.name}; run build_remains_loot.py first")


def report(obj):
    low, high = bounds(obj.data.vertices)
    size = " x ".join(f"{h - l:.3f}" for l, h in zip(low, high))
    span = ", ".join(f"{axis} {l:.3f}..{h:.3f}" for axis, l, h in zip("xyz", low, high))
    slots = [material.name for material in obj.data.materials]
    print(f"MODEL {obj.name}: {size} m ({span}), {triangle_count(obj)} tris, slots {slots}", flush=True)
    low, high = bounds([vert for vert in obj.data.vertices if vert.co.y > high.y - MUZZLE_RING])
    print(f"TIP {obj.name}: y {high.y:.3f}, middle of the front slice x {(low.x + high.x) / 2:.4f} "
          f"z {(low.z + high.z) / 2:.4f}")


def _preview_folder():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return Path(arguments[arguments.index("--preview") + 1]) if "--preview" in arguments else None


def _save_in_a_row(objects):
    edge = 0.0
    for obj in objects:
        obj.location.x = edge - bounds(obj.data.vertices)[0].x
        edge += obj.dimensions.x + BLEND_GAP
    save_blend(BLEND_ROOT / "HeldItems.blend")


def run():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    objects = []
    for name, build in MODELS.items():
        obj = to_grounded_model(build(), name)
        require_sheets(obj)
        export_model(obj, FOLDER / f"{name}.fbx")
        report(obj)
        objects.append(obj)
    _save_in_a_row(objects)
    if _preview_folder():
        held_items_preview.render(_preview_folder(), objects)


run()
