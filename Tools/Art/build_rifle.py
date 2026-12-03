"""Builds the soldiers' assault rifle: a generic modern 5.56 mm carbine, about 0.9 m long.

Parts: telescoping stock with buffer tube, upper and lower receiver, pistol grip, curved magazine, ribbed handguard,
barrel with front sight block and flash hider, carry rail with a small red-dot optic.
Conventions (Blender space, metres): the barrel runs along +Y (it imports along Unity +Z with the kit's FBX axes),
Z is up, and the origin is at the top of the pistol grip, where the firing hand holds it.
The muzzle (flash hider tip) sits at MUZZLE below; Unity finds it from the mesh bounds (front-most point on +Z).
Two material slots, GunMetal and Polymer; Unity remaps them to HDRP materials in RifleAssets.
Run headless from the repo root:
    blender --background --factory-startup --python Tools/Art/build_rifle.py
"""
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

NAME = "Rifle"
MODEL_ROOT = Path("Assets/_Project/Art/Models")
BLEND_ROOT = Path("Tools/Art/Blend")

MATERIALS = {
    "GunMetal": ((0.09, 0.09, 0.09), 0.45, 0.9),
    "Polymer": ((0.12, 0.12, 0.11), 0.6, 0.0),
}
MATERIAL_INDEX = {name: index for index, name in enumerate(MATERIALS)}

BEVEL_WIDTH = 0.002
BEVEL_ANGLE = math.radians(50)

BORE_HEIGHT = 0.055  # barrel axis above the grip origin
MUZZLE = Vector((0.0, 0.62, BORE_HEIGHT))


class Mesh:
    """One bmesh with a material index per face."""

    def __init__(self):
        self.bm = bmesh.new()

    def box(self, centre, size, material):
        result = bmesh.ops.create_cube(self.bm, size=1.0, matrix=Matrix.Translation(centre) @ Matrix.Diagonal((*size, 1)))
        self._paint(result["verts"], material)

    def tilted_box(self, centre, size, tilt_degrees, material):
        """A box pitched about X, for the grip and magazine that lean back from vertical."""
        matrix = Matrix.Translation(centre) @ Matrix.Rotation(math.radians(tilt_degrees), 4, "X") @ Matrix.Diagonal((*size, 1))
        result = bmesh.ops.create_cube(self.bm, size=1.0, matrix=matrix)
        self._paint(result["verts"], material)

    def cylinder(self, start, end, radius, material, segments=12, radius_end=None):
        start, end = Vector(start), Vector(end)
        axis = end - start
        rotation = axis.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
        matrix = Matrix.Translation((start + end) / 2) @ rotation
        end_radius = radius if radius_end is None else radius_end
        result = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=end_radius,
                                       depth=axis.length, matrix=matrix)
        self._paint(result["verts"], material)

    def _paint(self, verts, material):
        for face in {f for v in verts for f in v.link_faces}:
            face.material_index = MATERIAL_INDEX[material]

    def to_object(self, name):
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        for material in MATERIALS:
            obj.data.materials.append(bpy.data.materials[material])
        modifier = obj.modifiers.new("Bevel", "BEVEL")
        modifier.width = BEVEL_WIDTH
        modifier.segments = 2
        modifier.limit_method = "ANGLE"
        modifier.angle_limit = BEVEL_ANGLE
        modifier.use_clamp_overlap = True
        return obj


def build(mesh):
    build_receiver(mesh)
    build_stock(mesh)
    build_grip_and_magazine(mesh)
    build_handguard(mesh)
    build_barrel(mesh)
    build_optic(mesh)


def build_receiver(mesh):
    mesh.box((0, 0.0, 0.035), (0.032, 0.24, 0.05), "GunMetal")  # lower receiver
    mesh.box((0, 0.04, 0.075), (0.03, 0.2, 0.04), "GunMetal")  # upper receiver
    mesh.box((0, 0.04, 0.098), (0.022, 0.2, 0.008), "GunMetal")  # top rail
    for k in range(10):
        mesh.box((0, -0.05 + k * 0.02, 0.104), (0.024, 0.008, 0.004), "GunMetal")  # rail slots
    mesh.box((0, -0.035, 0.012), (0.03, 0.05, 0.006), "GunMetal")  # trigger guard
    mesh.box((0.016, 0.06, 0.08), (0.004, 0.05, 0.012), "GunMetal")  # ejection port cover
    mesh.cylinder((0.0, -0.08, 0.085), (-0.02, -0.08, 0.085), 0.006, "GunMetal", segments=8)  # charging handle


def build_stock(mesh):
    mesh.cylinder((0, -0.12, 0.07), (0, -0.3, 0.07), 0.016, "GunMetal")  # buffer tube
    mesh.box((0, -0.28, 0.06), (0.04, 0.12, 0.06), "Polymer")  # stock body
    mesh.box((0, -0.25, 0.03), (0.03, 0.1, 0.03), "Polymer")  # cheek riser underside
    mesh.box((0, -0.345, 0.045), (0.045, 0.02, 0.13), "Polymer")  # butt plate


def build_grip_and_magazine(mesh):
    mesh.tilted_box((0, -0.03, -0.045), (0.03, 0.04, 0.11), -20, "Polymer")  # pistol grip
    mesh.box((0, -0.035, 0.0), (0.004, 0.004, 0.02), "GunMetal")  # trigger
    for k in range(6):
        # The magazine curves forward as it drops, built from stacked segments.
        depth = -0.01 - k * 0.032
        forward = 0.06 + k * k * 0.0025
        mesh.tilted_box((0, forward, depth), (0.026, 0.07, 0.034), 8 + k * 3, "Polymer")
    mesh.box((0, 0.06, 0.012), (0.036, 0.085, 0.02), "GunMetal")  # magazine well


def build_handguard(mesh):
    mesh.cylinder((0, 0.15, BORE_HEIGHT), (0, 0.42, BORE_HEIGHT), 0.024, "Polymer", segments=10)
    mesh.box((0, 0.285, BORE_HEIGHT + 0.026), (0.02, 0.27, 0.006), "GunMetal")  # top rail
    for k in range(9):
        mesh.cylinder((0, 0.17 + k * 0.03, BORE_HEIGHT), (0, 0.18 + k * 0.03, BORE_HEIGHT), 0.026, "Polymer", segments=10)
    mesh.cylinder((0, 0.14, BORE_HEIGHT), (0, 0.155, BORE_HEIGHT), 0.028, "GunMetal")  # delta ring


def build_barrel(mesh):
    mesh.cylinder((0, 0.42, BORE_HEIGHT), (0, 0.58, BORE_HEIGHT), 0.009, "GunMetal")
    mesh.box((0, 0.46, BORE_HEIGHT + 0.03), (0.016, 0.02, 0.06), "GunMetal")  # front sight block
    mesh.box((0, 0.46, BORE_HEIGHT + 0.065), (0.003, 0.003, 0.014), "GunMetal")  # front sight post
    mesh.cylinder((0, 0.58, BORE_HEIGHT), MUZZLE, 0.012, "GunMetal", segments=6)  # flash hider
    mesh.cylinder((0, 0.43, BORE_HEIGHT - 0.022), (0, 0.5, BORE_HEIGHT - 0.022), 0.005, "GunMetal", segments=6)  # gas tube


def build_optic(mesh):
    """A small red-dot sight on the receiver rail, with a lens that reads dark."""
    centre_y, height = 0.03, 0.135
    mesh.box((0, centre_y, 0.112), (0.026, 0.05, 0.012), "GunMetal")  # mount
    mesh.cylinder((0, centre_y - 0.035, height), (0, centre_y + 0.035, height), 0.019, "GunMetal", segments=12)
    mesh.cylinder((0, centre_y + 0.035, height), (0, centre_y + 0.04, height), 0.016, "Polymer", segments=12)
    mesh.box((0, -0.11, 0.115), (0.014, 0.012, 0.02), "GunMetal")  # folding rear sight


def make_materials():
    for name, (colour, roughness, metallic) in MATERIALS.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*colour, 1.0)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic


def bake_bevel(obj):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    for modifier in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=modifier.name)


def export(obj):
    """Same FBX settings as canal_kit.export, so +Y in Blender becomes +Z in Unity."""
    output = MODEL_ROOT / NAME / f"{NAME}.fbx"
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(output),
        use_selection=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="STRIP",
    )
    print(f"Exported {output} with {len(obj.data.polygons)} faces")


def run():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials()
    mesh = Mesh()
    build(mesh)
    rifle = mesh.to_object(NAME)
    bake_bevel(rifle)
    export(rifle)
    BLEND_ROOT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str((BLEND_ROOT / f"{NAME}.blend").resolve()))


run()
