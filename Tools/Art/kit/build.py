"""Turning a build's meshes into one object: bevels, joining, hidden-face removal, export and preview renders."""
import json
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

import house_bake
from kit import state
from kit.materials import INSIDE_SLOTS, ROOF_TILES
from kit.mesh import BEVEL_WIDTH, EDGE_BREAKUP_METRES, MASONRY_BEVEL_SEGMENTS, MASONRY_BEVEL_WIDTH, sides

# Option A of docs/aaa-assets-plan.md: a model is built twice, once in full detail as the bake source and once slim,
# and the detail is baked onto the slim model in two sheets named after it: the modelled roof tiles into one of their
# own (they need the pixels), everything else into the house sheet. These slots stay out of both and keep their own
# material; Unity's BakedBuildingLooks gives them (and the two sheets) their looks, so the names must match.
UNBAKED_SLOTS = ("Glass", "PlantPink", "PlantRed", "LampGlow", "RoofUnder", "PartyWall", "WeedGrass", "WeedFern", "WeedBramble", "IvyLeaf", "IvyStem",
                 "IvyMass")
HOUSE_SHEET_SUFFIX = "Baked"
ROOF_SHEET_SUFFIX = "RoofBaked"
INSIDE_SHEET_SUFFIX = "InsideBaked"

MODEL_ROOT = Path("Assets/_Project/Art/Models")

# Faces the camera never sees get no room in the baked sheet: those lying flat against a wall (within this many metres)
# and facing into it, like the backs of stones, and those at ground level facing down.
HIDDEN_FACE_TOLERANCE = 0.015
FACING_INTO = -0.9


def bake_specs(model, house_sheet, roof_sheet, inside_sheet=None):
    """The bakes for `model`, in the order to run them, with these sheet sizes (pixels): the roof, the inside (a ruin's
    rooms; only with inside_sheet) and the house."""
    parts = [house_bake.BakeSpec(model + ROOF_SHEET_SUFFIX, roof_sheet, only_materials=ROOF_TILES)]
    if inside_sheet is not None:
        parts.append(house_bake.BakeSpec(model + INSIDE_SHEET_SUFFIX, inside_sheet, only_materials=INSIDE_SLOTS))
    taken = [slot for part in parts for slot in (part.name, *part.only_materials)]
    house = house_bake.BakeSpec(model + HOUSE_SHEET_SUFFIX, house_sheet, (*UNBAKED_SLOTS, *taken))
    return (*parts, house)


def bake(detailed, slim, specs):
    """Bakes the detailed build onto the slim one, sheet by sheet, then removes the detailed build."""
    for spec in specs:
        house_bake.bake_onto(detailed, slim, spec)
    bpy.data.objects.remove(detailed)


def bevelled_parts(stone, detail, masonry):
    """Real masonry and joinery have worn edges; perfectly sharp boxes are what make a model read as a toy. The
    detailed build models the wear; the slim one has plain edges and the bake carries the wear over as a normal map.
    (Chamfers on the slim house would be slivers a pixel or two wide in the baked sheet, and bleed their neighbours'
    colour along every edge.)"""
    if not state.fidelity.is_detailed:
        return [mesh.to_object(name) for name, mesh in (("Stone", stone), ("Detail", detail), ("Masonry", masonry))]
    return [stone.to_object("Stone", bevel=BEVEL_WIDTH), detail.to_object("Detail", bevel=BEVEL_WIDTH),
            masonry.to_object("Masonry", bevel=MASONRY_BEVEL_WIDTH, segments=MASONRY_BEVEL_SEGMENTS, limit="WEIGHT",
                              breakup=EDGE_BREAKUP_METRES)]


def join(parts, active, name):
    """Applies every part's modifiers and joins the parts into `active` (one of them), renamed `name`."""
    apply_modifiers(parts)
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = active
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    return joined


def apply_modifiers(parts):
    """Joining keeps only the active object's modifiers, so bake each part's bevel first."""
    for part in parts:
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = part
        part.select_set(True)
        for modifier in list(part.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)


def remove_hidden_faces(house):
    """Deletes the slim house's faces nobody can see, so the bake spends its pixels on the visible ones."""
    walls = [(side.outward, side.origin.dot(side.outward)) for side in sides()]
    down = Vector((0, 0, -1))
    mesh = bmesh.new()
    mesh.from_mesh(house.data)

    def is_hidden(face):
        centre, normal = face.calc_center_median(), face.normal
        against_wall = any(abs(centre.dot(out) - plane) < HIDDEN_FACE_TOLERANCE and normal.dot(out) < FACING_INTO
                           for out, plane in walls)
        under = centre.z < HIDDEN_FACE_TOLERANCE and normal.dot(down) > -FACING_INTO
        return against_wall or under

    hidden = [face for face in mesh.faces if is_hidden(face)]
    bmesh.ops.delete(mesh, geom=hidden, context="FACES")
    mesh.to_mesh(house.data)
    mesh.free()
    print(f"Removed {len(hidden)} hidden faces")


def export(house, output, children=()):
    """Writes the house as an FBX; `children` are objects Unity renders on their own (a ruin's ivy), parented to it."""
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for child in children:
        child.parent = house
        child.matrix_parent_inverse = house.matrix_world.inverted()
    parts = (house, *children)
    for part in parts:
        part.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(output),
        use_selection=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="OFF",  # writes the corner normals as built (smooth, creased, hardened bevels)
        add_leaf_bones=False,
        path_mode="STRIP",
    )
    print(f"Exported {output} with " + ", ".join(f"{len(part.data.polygons)} faces in {part.name}" for part in parts))


def write_chimney_tops(model, root=MODEL_ROOT):
    """The chimney pots' rims (Blender space) beside the model's FBX, where Unity's ChimneyTopsBaker reads them for the
    smoke."""
    path = root / model / f"{model}.chimneys.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    # Flat x, y, z triples: Unity's JsonUtility cannot read nested arrays.
    path.write_text(json.dumps({"topsBlender": [value for top in state.chimney_tops for value in top]}))


def save_blend(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path.resolve()))


def render_previews(folder):
    """Front, right and three-quarter views of the build's layout, under a soft sun."""
    layout = state.layout
    setup_render_scene()
    height = layout.eaves * 0.69
    mid = (0, 0, height)
    scale = max(layout.width, layout.depth) * 2.0
    render_view(folder, "front", (0, -40, height), mid, ortho_scale=scale)
    render_view(folder, "right", (40, 0, height), mid, ortho_scale=scale)
    render_view(folder, "three_quarter", (17, -20, 9), (0, 0, height - 0.6), size=(1100, 1100))
    print(f"Previews written to {folder}")


def setup_render_scene():
    scene = bpy.context.scene
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.active_object
    sun.data.energy = 3.5
    sun.data.color = (1.0, 0.93, 0.85)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.41, 0.4, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.active_object


def render_view(folder, name, location, target, ortho_scale=None, size=(900, 1100)):
    scene = bpy.context.scene
    camera = scene.camera
    camera.location = location
    camera.rotation_euler = (Vector(target) - Vector(location)).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO" if ortho_scale else "PERSP"
    if ortho_scale:
        camera.data.ortho_scale = ortho_scale
    else:
        camera.data.lens = 35
    scene.render.resolution_x, scene.render.resolution_y = size
    # Resolved here: Blender reads a relative render path against the drive's root, not the working folder.
    scene.render.filepath = str(Path(folder).resolve() / f"{name}.png")
    bpy.ops.render.render(write_still=True)
