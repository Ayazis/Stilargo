"""Review pictures of the woods trees beside the PlaneTree, from the side and from above at the camera's pitch; builds
in memory only, exports nothing. Prints each model's size and triangles with its near and with its far card set.

    blender --background --factory-startup --python Tools/Art/woods_preview.py -- --preview <folder> [--only A,B]
        [--yaw <degrees>] [--far 1]
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.append(str(Path(__file__).resolve().parent))
import build_trees  # noqa: E402
import canal_kit as kit  # noqa: E402
import card_atlas  # noqa: E402
from kit import foliage_cards  # noqa: E402

NAMES = ("PlaneTree", "AshTreeA", "AshTreeB", "BirchTreeA", "BirchTreeB", "PlaneFallen")
CARD_SLOTS = ("PlaneLeafCard", "AshLeafCard", "BirchLeafCard")
SPACING = {"PlaneTree": 10.0, "AshTreeA": 9.0, "AshTreeB": 9.0, "BirchTreeA": 6.5, "BirchTreeB": 6.5,
           "PlaneFallen": 13.0}
ABOVE_PITCH = math.radians(55)
FALLEN_MIDDLE = 4.0  # the fallen tree's origin is at its foot, so it is shifted to sit in its slot
PLANE_CARDS_AS_IN_GAME = (0.6, 0.64, 0.45, 1.0)  # the slot's sRGB tint in CanalTownModelAssets, in linear light
MOSS_AS_IN_GAME = (0.075, 0.085, 0.024, 1.0)  # Unity reads the slot's colour as sRGB
WIDTH = 1600


def triangles(obj, hidden_lod):
    """Triangles of the model when the card set `hidden_lod` is not drawn."""
    layer = obj.data.color_attributes.get(foliage_cards.FLUTTER_ATTRIBUTE)
    cards = {i for i, m in enumerate(obj.data.materials) if m.name in CARD_SLOTS}
    total = 0
    for face in obj.data.polygons:
        if face.material_index in cards and round(layer.data[face.loop_start].color_srgb[2]) == hidden_lod:
            continue
        total += face.loop_total - 2
    return total


def report(name, obj):
    points = [v.co for v in obj.data.vertices]
    size = [max(p[i] for p in points) - min(p[i] for p in points) for i in range(3)]
    slots = sorted({obj.data.materials[f.material_index].name for f in obj.data.polygons})
    reach = max(Vector((p.x, p.y)).length for p in points)
    print(f"REPORT {name}: radius from foot {reach:.1f} "
          f"near {triangles(obj, foliage_cards.FAR)} far {triangles(obj, foliage_cards.NEAR)} "
          f"height {max(p.z for p in points):.1f} width {size[0]:.1f} x {size[1]:.1f} slots {slots}")


def build(name, shown_lod):
    kit.rng.seed(build_trees.SEED)
    parts = kit.Parts()
    build_trees.PIECES[name].build(parts)
    obj = parts.finish(name)
    report(name, obj)
    for slot in CARD_SLOTS:
        if slot in {m.name for m in obj.data.materials}:
            foliage_cards.keep_only(obj, slot, shown_lod)
    return obj


def show_as_in_game():
    """Gives the slots Unity textures or tints differently their game look, for these pictures only."""
    for slot, texture_set, tint in (("Bark", "bark_platanus", (0.8, 0.76, 0.65)),
                                    ("BarkDark", "pine_bark", (0.7, 0.6, 0.5)),
                                    ("Soil", "farm_soil", (0.8, 0.7, 0.6))):
        material = bpy.data.materials[slot]
        material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (*tint, 1.0)
        kit.add_box_projected_texture(material, texture_set, 1.2)
    tint_cards(bpy.data.materials["PlaneLeafCard"], PLANE_CARDS_AS_IN_GAME)
    moss = bpy.data.materials["Moss"].node_tree.nodes.get("Principled BSDF")
    moss.inputs["Base Color"].default_value = MOSS_AS_IN_GAME


def tint_cards(material, tint):
    """Changes the colour kit.add_card_texture multiplies the atlas with."""
    for node in material.node_tree.nodes:
        if node.type == "MIX" and node.blend_type == "MULTIPLY":
            node.inputs["A"].default_value = tint


def stage():
    scene = bpy.context.scene
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(-30)))
    bpy.context.active_object.data.energy = 3.5
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.41, 0.4, 1)
    scene.world = world
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.cycles.transparent_max_bounces = kit.TRANSPARENT_BOUNCES
    scene.view_settings.view_transform = "AgX"
    bpy.ops.mesh.primitive_plane_add(size=300)
    bpy.context.active_object.data.materials.append(bpy.data.materials["Grass"])
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.type = "ORTHO"
    scene.collection.objects.link(camera)
    scene.camera = camera
    return camera


def shoot(camera, pitch, span, path):
    """An orthographic picture `span` = (width, height, height of the middle) metres, looking down at `pitch`."""
    width, height, middle = span
    direction = Vector((0.0, -math.cos(pitch), math.sin(pitch)))
    target = Vector((0.0, 0.0, middle))
    camera.location = target + direction * 80.0
    camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = width
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = WIDTH, round(WIDTH * height / width)
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    folder = card_atlas.preview_folder()
    folder.mkdir(parents=True, exist_ok=True)
    only = card_atlas.script_argument("--only")
    names = only.split(",") if only else NAMES
    bpy.ops.wm.read_factory_settings(use_empty=True)
    kit.make_materials()
    show_as_in_game()
    shown_lod = foliage_cards.FAR if card_atlas.script_argument("--far") else foliage_cards.NEAR
    yaw = math.radians(float(card_atlas.script_argument("--yaw") or 0.0))
    total = sum(SPACING[name] for name in names)
    left = -total / 2
    for name in names:
        obj = build(name, shown_lod)
        centre = Vector((left + SPACING[name] / 2, 0.0, 0.0))
        turn = Matrix.Rotation(yaw, 3, "Z")
        obj.rotation_euler.z = yaw
        obj.location = centre - (turn @ Vector((FALLEN_MIDDLE, 0.0, 0.0)) if name == "PlaneFallen" else Vector())
        left += SPACING[name]
    camera = stage()
    shoot(camera, 0.0, (total + 2, 15.0, 6.3), folder / "side.png")
    shoot(camera, ABOVE_PITCH, (total + 2, 17.0, 3.0), folder / "above55.png")


main()
