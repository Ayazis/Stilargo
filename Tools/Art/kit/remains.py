"""The shared run of a remains package script (things left outside for a century).

    blender --background --factory-startup --python Tools/Art/build_remains_<package>.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]

Each model is built, finished, exported to Assets/_Project/Art/Models/Remains/<Package>/<Model>.fbx and reported; one
that fails is skipped and listed at the end. The package is saved as Tools/Art/Blend/Remains<Package>.blend (not with
--only) and previewed as one contact sheet <folder>/<Package>.png. Ground is z = 0, the pivot the origin there, the
front faces -Y, metres; what reaches below z = 0 stays, sunk into the soil."""
import sys
import time
import traceback
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

from canal_kit import BLEND_ROOT, MODEL_ROOT, UV_LAYER, make_materials
from kit.aged_scan import aged_scan, paint_sheets
from kit.build import save_blend
from kit.contact_sheet import contact_sheet
from kit.furniture import export_model, triangle_count
from kit.props import UV_DONE, to_grounded_model

FOLDER = MODEL_ROOT / "Remains"
HIDDEN_BELOW = -0.02  # faces wholly this deep that look down are never seen
BLEND_GAP = 0.5


def _arguments():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

    def value(flag):
        return arguments[arguments.index(flag) + 1] if flag in arguments else None

    only = value("--only")
    return (only.split(",") if only else None), value("--preview"), "--keep-sheets" in arguments


def _finish(mesh, name):
    """The mesh as one object: every face mapped in metres, the buried undersides gone."""
    bm = mesh.bm
    bm.normal_update()
    buried = [face for face in bm.faces
              if face.normal.z < -0.5 and max(vert.co.z for vert in face.verts) < HIDDEN_BELOW]
    bmesh.ops.delete(bm, geom=buried, context="FACES")
    _map_unmapped(bm)
    return to_grounded_model(mesh, name)


def _map_unmapped(bm):
    """Box-projected UVs in metres for faces built without any (turf, plain polys)."""
    uv = bm.loops.layers.uv.get(UV_LAYER)
    done = bm.faces.layers.int.get(UV_DONE)
    for face in bm.faces:
        if face[done] or any(loop[uv].uv.length_squared > 0.0 for loop in face.loops):
            continue
        axis = max(range(3), key=lambda a: abs(face.normal[a]))
        across, along = [a for a in range(3) if a != axis]
        for loop in face.loops:
            loop[uv].uv = (loop.vert.co[across], loop.vert.co[along])


def _report(obj):
    low = [min(v.co[a] for v in obj.data.vertices) for a in range(3)]
    high = [max(v.co[a] for v in obj.data.vertices) for a in range(3)]
    size = " x ".join(f"{h - l:.2f}" for l, h in zip(low, high))
    span = ", ".join(f"{axis} {l:.2f}..{h:.2f}" for axis, l, h in zip("xyz", low, high))
    slots = [material.name for material in obj.data.materials]
    print(f"MODEL {obj.name}: {size} m ({span}), {triangle_count(obj)} tris, slots {slots}", flush=True)


def _make(name, entry, keep_sheets):
    """`entry` is a function returning a kit.props.new_mesh(), or the tuple of a kit.aged_scan.Scanned."""
    mesh = entry() if callable(entry) else aged_scan(name, entry)
    obj = _finish(mesh, name)
    paint_sheets(obj, keep_sheets)
    return obj


def run(package, models, sheets=None):
    """Builds, exports and previews `models` ({ModelName: build function or scan entry}); `sheets` is
    {slot: (model name, age(obj))} for sheets a script paints itself."""
    only, preview, keep_sheets = _arguments()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    built, failed = {}, []
    for name, entry in models.items():
        if only and name not in only:
            continue
        started = time.time()
        before = set(bpy.data.objects)
        try:
            obj = _make(name, entry, keep_sheets)
            for slot, (model, age) in (sheets or {}).items():
                if model == name and not keep_sheets:
                    age(obj)
            export_model(obj, FOLDER / package / f"{name}.fbx")
            _report(obj)
            built[name] = obj
            print(f"BUILT {name} in {time.time() - started:.0f} s", flush=True)
        except Exception:
            traceback.print_exc()
            failed.append(name)
            for broken in set(bpy.data.objects) - before:
                bpy.data.objects.remove(broken)
    if not only:
        _save_in_a_row(package, built)
    if preview and built:
        contact_sheet(Path(preview), package, built)
    print(f"PACKAGE {package}: {len(built)} built, FAILED: {', '.join(failed) or 'none'}")


def _save_in_a_row(package, built):
    edge = 0.0
    for obj in built.values():
        width = obj.dimensions.x
        obj.location = Vector((edge + width / 2, 0.0, 0.0))
        edge += width + BLEND_GAP
    save_blend(BLEND_ROOT / f"Remains{package}.blend")
    for obj in built.values():
        obj.location = Vector()
