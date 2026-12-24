"""Finishing and export for small pieces lying on the ground (pivot on the ground, sunk a little below it)."""
import bpy
from mathutils import Vector

import canal_kit

HIDDEN_BELOW = -0.02  # faces wholly this deep that look down can never be seen
RUIN_STONE = "RuinStone"  # Unity gives this slot a grey weathered rock scan
RUIN_STONE_COLOUR = (0.16, 0.135, 0.1)  # a grey-brown stand-in for that scan in Blender


def finish(mesh, name):
    """The mesh as one object without its buried faces and with only the slots it uses."""
    remove_buried_faces(mesh)
    piece = mesh.to_object(name)
    keep_used_slots(piece.data)
    report(piece)
    return piece


def remove_buried_faces(mesh):
    mesh.bm.normal_update()
    buried = [face for face in mesh.bm.faces
              if face.normal.z < -0.5 and max(vert.co.z for vert in face.verts) < HIDDEN_BELOW]
    for face in buried:
        mesh.bm.faces.remove(face)


def keep_used_slots(data):
    used = sorted({polygon.material_index for polygon in data.polygons})
    materials = [data.materials[index] for index in used]
    indices = [used.index(polygon.material_index) for polygon in data.polygons]
    data.materials.clear()
    for material in materials:
        data.materials.append(material)
    data.polygons.foreach_set("material_index", indices)


def report(piece):
    low, high = (Vector(corner) for corner in (piece.bound_box[0], piece.bound_box[6]))
    size = high - low
    triangles = sum(len(polygon.vertices) - 2 for polygon in piece.data.polygons)
    slots = ", ".join(material.name for material in piece.data.materials)
    print(f"PIECE {piece.name}: {size.x:.3f} x {size.y:.2f} m, {high.z:.3f} above ground, {-low.z:.3f} below, "
          f"{triangles} triangles, slots {slots}")


def register_ruin_stone():
    """Adds the slot to canal_kit's table for this run only: the town's buildings have no use for it."""
    canal_kit.MATERIALS[RUIN_STONE] = RUIN_STONE_COLOUR
    canal_kit.MATERIAL_INDEX.setdefault(RUIN_STONE, len(canal_kit.MATERIAL_INDEX))


def new_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    register_ruin_stone()
    canal_kit.make_materials()


def export(name, build):
    """Builds one piece in an empty scene and writes its FBX and .blend."""
    new_scene()
    canal_kit.export(build(name), name)
    canal_kit.BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((canal_kit.BLEND_ROOT / f"{name}.blend").resolve()))
