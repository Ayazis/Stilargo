"""Lays out the exported start-house shell models and renders them, with looks close to Unity's
(StartHouseLooks).

    blender --background --factory-startup --python Tools/Art/preview_start_house_shell.py -- --preview <folder>
        [--views rows facade_rts room_rts facade room floor close roof]

*_rts views assemble walls by the game's placement rule and print the share of paint or render left on them.
"""
import math
import random
import sys
from dataclasses import dataclass
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from kit.build import render_view, setup_render_scene
from kit.interior_slots import INTERIOR_COLOURS

MODELS = Path("Assets/_Project/Art/Models/StartHouse")
TEXTURES = Path("Assets/_Project/Art/Textures")
RENDER_SAMPLES = 24
SUN_ENERGY = 2.5
STOREY = 3.5
PLASTER, BRICK_METRES, BARE_RENDER_METRES = 3.0, 1.4, 1.5
BEDROOM_PAINT = "#85909A"  # RoomDressing.json
CELL = 0.5
STRETCH_CELLS, TARGET_CELLS = 14, range(3, 11)  # one broken module per stretch of wall, never at its ends
INNER_VARIANTS = "ABCD"
RTS_FIELD_OF_VIEW = math.radians(60)  # vertical
RTS_SIZE = (1600, 900)
GROUND_COLOUR = (0.05, 0.065, 0.03)
# Slot: (tint as in StartHouseLooks (sRGB), texture set, metres per tile, whether mapped through the UVs).
LOOKS = {
    "PlasterEdge": ((0.68, 0.69, 0.7), "plastered_wall", BARE_RENDER_METRES, False),
    "PlasterCream": ((0.77, 0.73, 0.63), "painted_plaster_wall", PLASTER, False),
    "WallCut": ((0.2, 0.18, 0.16), None, 1.0, False),
    "Brick": ((0.62, 0.64, 0.66), "red_brick", BRICK_METRES, False),
    "BrickBroken": ((0.62, 0.63, 0.63), "brick_4", 1.05, False),
    "Mortar": ((0.42, 0.4, 0.37), "white_plaster_rough_01", 2.5, False),
    "RoofTile": ((0.46, 0.3, 0.22), "weathered_grime", 2.5, False),
    "RoofTileChannel": ((0.37, 0.24, 0.17), "weathered_grime", 2.5, False),
    "Stone": ((0.6, 0.59, 0.56), "beige_wall_001", 2.0, False),
    "StoneDark": ((0.48, 0.47, 0.45), "beige_wall_001", 2.0, False),
    "StoneGrime": ((0.7, 0.65, 0.56), "beige_wall_001", 2.0, False),
    "Moss": ((0.3, 0.32, 0.17), None, 1.0, False),
    "RotWood": ((0.72, 0.7, 0.67), "grey_boards", 1.5, True),
    "GreyBoards": ((1.0, 1.0, 1.0), "grey_boards", 1.5, True),
    "GreyBoardsDark": ((0.81, 0.81, 0.8), "grey_boards", 1.5, True),
    "RustedIron": ((0.32, 0.21, 0.15), None, 1.0, False),
    "RoofUnder": ((0.12, 0.08, 0.06), None, 1.0, False),
}
PAINT_SLOTS = ("RoomPaintFront", "RoomPaintBack")


def linear(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def image_node(nodes, path, is_colour):
    node = nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(path.resolve()))
    if not is_colour:
        node.image.colorspace_settings.name = "Non-Color"
    return node


def build_look(material, paint=None):
    """Replaces a slot's imported material with a preview of the look Unity gives it."""
    slot = material.name
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.88
    if slot == "IvyLeaf":
        return leaf_look(nodes, links, bsdf)
    if slot.endswith("Baked"):
        return baked_look(nodes, links, bsdf, slot)
    if slot in PAINT_SLOTS:
        colour, texture, metres, is_uv = paint or INTERIOR_COLOURS[slot], "room_paint", PLASTER, False
    elif slot in LOOKS:
        tint, texture, metres, is_uv = LOOKS[slot]
        colour = tuple(linear(c) for c in tint)
    else:
        colour, texture, metres, is_uv = (0.2, 0.1, 0.06), None, 1.0, False
    bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
    if texture:
        textured_look(nodes, links, bsdf, (texture, metres, is_uv, colour))


def textured_look(nodes, links, bsdf, look):
    texture, metres, is_uv, colour = look
    coords = nodes.new("ShaderNodeUVMap" if is_uv else "ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / metres,) * 3
    links.new(coords.outputs["UV" if is_uv else "Object"], mapping.inputs["Vector"])
    albedo = image_node(nodes, TEXTURES / texture / f"{texture}_albedo.jpg", True)
    if not is_uv:
        albedo.projection = "BOX"
        albedo.projection_blend = 0.2
    links.new(mapping.outputs["Vector"], albedo.inputs["Vector"])
    tint = nodes.new("ShaderNodeMix")
    tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    tint.inputs["A"].default_value = (*colour, 1.0)
    links.new(albedo.outputs["Color"], tint.inputs["B"])
    links.new(tint.outputs["Result"], bsdf.inputs["Base Color"])
    bump_source = image_node(nodes, TEXTURES / texture / f"{texture}_albedo.jpg", False)
    bump_source.projection, bump_source.projection_blend = albedo.projection, 0.2
    links.new(mapping.outputs["Vector"], bump_source.inputs["Vector"])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.25
    bump.inputs["Distance"].default_value = 0.02
    links.new(bump_source.outputs["Color"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])


def leaf_look(nodes, links, bsdf):
    albedo = image_node(nodes, TEXTURES / "ivy_cards" / "ivy_cards_albedo.png", True)
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(albedo.outputs["Alpha"], bsdf.inputs["Alpha"])


def baked_look(nodes, links, bsdf, slot):
    folder = TEXTURES / slot
    links.new(image_node(nodes, folder / f"{slot}_albedo.jpg", True).outputs["Color"], bsdf.inputs["Base Color"])
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(image_node(nodes, folder / f"{slot}_normal.jpg", False).outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])


class Library:
    """The exported models, imported once and placed as linked copies."""

    def __init__(self, paint=None):
        self._parts = {}
        self._materials = {}
        self._paint = paint
        self._skin_areas = {}

    def _import(self, name):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str((MODELS / f"{name}.fbx").resolve()))
        parts = [obj for obj in bpy.data.objects if obj not in before]
        for obj in parts:
            for slot in obj.material_slots:
                slot.material = self._material(slot.material)
        originals = [(obj.data, obj.matrix_world.copy()) for obj in parts]
        for obj in parts:
            bpy.data.objects.remove(obj)
        return originals

    def _material(self, imported):
        name = imported.name.split(".")[0]
        if name not in self._materials:
            imported.name = name
            build_look(imported, self._paint)
            self._materials[name] = imported
        return self._materials[name]

    def skin_area(self, name, side):
        """Square metres of paint or render left on the model's front (-1) or back (1) face."""
        if (name, side) not in self._skin_areas:
            self._skin_areas[name, side] = sum(skin_area_of(data, matrix, side) for data, matrix in self._model(name))
        return self._skin_areas[name, side]

    def _model(self, name):
        if name not in self._parts:
            self._parts[name] = self._import(name)
        return self._parts[name]

    def place(self, name, position, turn=0.0, mirrored=False):
        """A copy of the model at position, turned by `turn` degrees about its pivot. Its mesh is moved there, so
        that object coordinates are world coordinates: Unity projects textures in world space, and one that restarted
        on each module would show joints that are not there."""
        placing = Matrix.Translation(position) @ Matrix.Rotation(math.radians(turn), 4, "Z")
        if mirrored:
            placing = placing @ Matrix.Scale(-1.0, 4, (1.0, 0.0, 0.0))
        for data, matrix in self._model(name):
            moved = data.copy()
            moved.transform(placing @ matrix)
            if mirrored:
                moved.flip_normals()
            bpy.context.collection.objects.link(bpy.data.objects.new(name, moved))


def skin_area_of(data, matrix, side):
    skins = ("PlasterCream", "StoneDark", *PAINT_SLOTS)
    shaped = data.copy()
    shaped.transform(matrix)
    area = sum(polygon.area for polygon in shaped.polygons
               if shaped.materials[polygon.material_index].name in skins
               and polygon.normal.y * side > 0.9 and abs(polygon.center.y - side * 0.1) < 0.0005)
    bpy.data.meshes.remove(shaped)
    return area


def length_of(name):
    return int(name.split("_")[1][:3]) / 100


def row(library, names, start, turn=0.0):
    """Models side by side from `start` along +X; returns the row's length."""
    x = 0.0
    for name in names:
        length = length_of(name)
        library.place(name, Vector(start) + Vector((x + length / 2, 0, 0)), turn)
        x += length
    return x


INNER_ROW = ("Inner_200A", "Inner_150A", "Inner_100A", "Inner_200B", "Inner_050A", "Inner_200C", "Inner_100B",
             "Inner_150B", "Inner_050B", "Inner_200D")
OUTER_ROW = ("GroundPier_200", "GroundPier_150", "GroundPier_100", "GroundSpall_200", "GroundPier_050", "Pier_200",
             "Fracture_200", "Pier_100", "Spall_200", "Breach_200", "Pier_150", "Pier_050")


BROKEN_ROW = ("GroundSpall_200", "GroundSpall_150", "GroundSpall_100", "Spall_200", "Spall_150", "Spall_100",
              "Breach_200", "Fracture_200")
BROKEN_INNER_ROW = ("InnerSpall_200A", "InnerSpall_150A", "InnerSpall_100A", "InnerSpall_200B", "InnerSpall_150B",
                    "InnerSpall_100B")
CORNER_ROW = ("GroundCorner_200", "GroundCorner_150", "GroundCorner_100", "GroundCorner_050", "Corner_200",
              "Corner_150", "Corner_100", "Corner_050")


def view_rows(library, folder):
    views = (("inner_front", INNER_ROW, 0.0), ("inner_back", INNER_ROW[::-1], 180.0),
             ("outer_inside", OUTER_ROW[::-1], 180.0), ("outer_facade", OUTER_ROW, 0.0),
             ("broken_facade", BROKEN_ROW, 0.0), ("broken_inner", BROKEN_INNER_ROW, 0.0),
             ("corners", CORNER_ROW, 0.0))
    for k, (view, names, turn) in enumerate(views):
        base = 100.0 + 20 * k
        length = row(library, names, (0, 0, base), turn)
        centre = (length / 2, 0, base + 1.65)
        render_view(folder, view, (length / 2, -60, base + 1.65), centre, ortho_scale=length + 0.2,
                    size=(1600, round(1600 * 3.45 / (length + 0.2))))
    render_view(folder, "joint", (1.0, -3.6, 101.9), (2.0, 0, 101.2), size=(800, 700))
    render_view(folder, "cut_top", (5.0, -2.6, 105.5), (5.3, 0, 103.1), size=(800, 600))


# (model, its centre along the facade) for each floor; windows fill the gaps at x = +-2.75.
FACADE = {
    0.0: (("GroundPier_200", -5.0), ("GroundPier_050", -3.75), ("GroundSpall_200", -1.0), ("GroundPier_150", 0.75),
          ("GroundPier_050", 1.75), ("GroundPier_050", 3.75), ("GroundPier_200", 5.0)),
    STOREY: (("Pier_200", -5.0), ("Pier_050", -3.75), ("Breach_200", -1.0), ("Pier_150", 0.75), ("Pier_050", 1.75),
             ("Pier_050", 3.75), ("Fracture_200", 5.0)),
}
WINDOWS = {0.0: ("GroundSill_150", "GroundLintel_150", 2.8, "GroundWindow"),
           STOREY: ("Sill_150", "Lintel_150", 2.3, "UpperWindow")}


def lay_facade(library):
    for x in range(-5, 6, 2):
        library.place("Plinth_200", (x, 0, 0))
        library.place("StringCourse_200", (x, 0, 3.3))
    for base, piers in FACADE.items():
        sill, lintel, lintel_at, window = WINDOWS[base]
        for name, x in piers:
            library.place(name, (x, 0, base))
        for centre in (-2.75, 2.75):
            library.place(sill, (centre, 0, base))
            library.place(lintel, (centre, 0, base + lintel_at))
            library.place(window, (centre, -0.1, base + 0.9))
    library.place("Balcony", (-2.75, -0.1, STOREY + 0.9))
    library.place("Ivy", (5.0, 0, 0))


def view_facade(library, folder):
    lay_facade(library)
    render_view(folder, "facade", (0, -60, 3.5), (0, 0, 3.5), ortho_scale=12.6, size=(1400, 850))
    render_view(folder, "facade_angle", (-11, -14, 9.0), (-0.5, 0, 3.0), size=(1100, 900))
    render_view(folder, "window_close", (1.2, -4.2, 2.6), (2.75, 0, 1.7), size=(800, 700))


def lay_floor(library, origin, strips, rows):
    """`rows` strips of floor, `strips` modules long, from the corner `origin`, variants mixed as the game does."""
    for z in range(rows):
        for x in range(strips):
            kind = "Single" if strips == 1 else "Start" if x == 0 else "Finish" if x == strips - 1 else "Middle"
            variant = "AB"[(x + z + z) % 2]
            library.place(f"Floor{kind}{variant}", Vector(origin) + Vector((1.5 + x * 3, 1.0 + z * 2, 0)))


def lay_room(library):
    """A 6 x 6 m ground-floor room like the concept: an outer wall with two windows at the back, an inner wall with
    a door on the left, cut outer walls in front and to the right."""
    lay_floor(library, (0, 0, 0), 2, 3)
    for name, x in (("GroundPier_050", 0.25), ("GroundSpall_200", 3.0), ("GroundPier_050", 5.75)):
        library.place(name, (x, 6.0, 0), 180)
    for x in (1.25, 4.75):
        library.place("GroundSill_150", (x, 6.0, 0), 180)
        library.place("GroundLintel_150", (x, 6.0, 2.8), 180)
        library.place("GroundWindow", (x, 6.1, 0.9))
    y = 0.0
    for name in ("Inner_200A", "Inner_100A", "InnerHeader_150A", "Inner_150B"):
        length = length_of(name)
        height = 2.3 if "Header" in name else 0.0
        library.place(name, (0.0, y + length / 2, height), 90)
        y += length
    for x in (1.0, 3.0, 5.0):
        library.place("Cut_200", (x, 0.0, 0))
    for name, y in (("Cut_200", 1.0), ("Cut_150", 2.75), ("Cut_100", 4.0), ("Cut_150", 5.25)):
        library.place(name, (6.0, y, 0), 90)
    library.place("Ivy", (1.25, 6.0, 0.5), 180)


def view_room(library, folder):
    lay_room(library)
    target = Vector((3.0, 3.2, 0.8))
    for view, yaw, distance, pitch in (("room", 24, 11.5, 50), ("room_far", -30, 24, 55)):
        flat = math.cos(math.radians(pitch)) * distance
        offset = Vector((math.sin(math.radians(yaw)) * flat, -math.cos(math.radians(yaw)) * flat,
                         math.sin(math.radians(pitch)) * distance))
        render_view(folder, view, target + offset, target, size=(1200, 1000))


def view_floor(library, folder):
    lay_floor(library, (-9, -7, 0), 6, 7)
    library.place("Stairs", (0, 0, -3.7))
    render_view(folder, "floor_grid", (0, -0.01, 40), (0, 0, 0), ortho_scale=18.4, size=(1600, 1260))
    render_view(folder, "floor_close", (-3.0, -5.0, 3.4), (-3.0, -2.0, 0), size=(900, 700))


def view_close(library, folder):
    library.place("Stairs", (0, 0, 0))
    for name, x in (("Inner_100A", -1.0), ("InnerHeader_150A", 3.3)):
        library.place(name, (x, 3.0, 0 if "Header" not in name else 2.3))
    render_view(folder, "stairs", (-5.5, -5.5, 6.0), (0, 0.5, 1.6), size=(900, 800))


def view_roof(library, folder):
    library.place("StartHouseRoof", (0, 0, 0))
    render_view(folder, "roof", (-20, -24, 26), (0, 0, 1.0), size=(1400, 1000))
    render_view(folder, "roof_back", (20, 24, 26), (0, 0, 1.0), size=(1400, 1000))
    render_view(folder, "roof_close", (13, 12, 9), (5, 3, 1.5), size=(1000, 800))


@dataclass(frozen=True)
class WallLine:
    """A straight wall as the game lays it: from `origin`, turned `turn` degrees, `cells` long, with windows and doors
    (first cell -> kind). kit: "ground", "upper" or "inner". corner_at: "first" or "last" where the line touches the
    south-east or north-west house corner."""

    name: str
    kit: str
    origin: tuple
    turn: float
    cells: int
    openings: dict
    corner_at: str = None


OPENING_CELLS = 3
MODULE_CELLS = (4, 3, 2, 1)
# kit: kind of opening: (sill or None, header, height of the header's foot, frame or None)
OPENINGS = {
    ("ground", "window"): ("GroundSill", "GroundLintel_150", 2.8, "GroundWindow"),
    ("ground", "door"): (None, "GroundDoorLintel_150", 2.3, None),
    ("upper", "window"): ("Sill", "Lintel_150", 2.3, "UpperWindow"),
    ("inner", "door"): (None, "InnerHeader_150", 2.3, None),
}


def modules_of(line):
    """(first cell, cells, kind) along the line: the openings, and the solid stretches filled longest module first."""
    cell = 0
    while cell < line.cells:
        if cell in line.openings:
            yield cell, OPENING_CELLS, line.openings[cell]
            cell += OPENING_CELLS
            continue
        end = min([start for start in line.openings if start > cell], default=line.cells)
        cells = next(n for n in MODULE_CELLS if n <= end - cell)
        yield cell, cells, "solid"
        cell += cells


def is_broken(line, first, cells):
    stretches = range(first // STRETCH_CELLS, (first + cells - 1) // STRETCH_CELLS + 1)
    targets = (s * STRETCH_CELLS + random.Random(f"{line.name}:{s}").choice(TARGET_CELLS) for s in stretches)
    return any(first <= target < first + cells for target in targets)


def is_corner(line, first, cells):
    return (line.corner_at == "first" and first == 0) or (line.corner_at == "last" and first + cells == line.cells)


class Assembler:
    """Places wall lines and adds up the paint or render left on the faces that look at the camera."""

    def __init__(self, library):
        self.library = library
        self.skin_area, self.wall_area = 0.0, 0.0
        self._variant = None

    def lay(self, line, side):
        for first, cells, kind in modules_of(line):
            centre = (first + cells / 2) * CELL
            rng = random.Random(f"{line.name}:{first}")
            if kind == "solid":
                self._solid(line, (first, cells), centre, side, rng)
            else:
                self._opening(line, (first, cells, kind), centre, side)

    def _position(self, line, along, height=0.0):
        turned = Matrix.Rotation(math.radians(line.turn), 4, "Z") @ Vector((along, 0.0, 0.0))
        return Vector(line.origin) + turned + Vector((0.0, 0.0, height))

    def _count(self, name, side, gross):
        self.skin_area += self.library.skin_area(name, side)
        self.wall_area += gross

    def _solid(self, line, span, along, side, rng):
        first, cells = span
        length = f"{cells * 50:03d}"
        mirrored = is_corner(line, first, cells) and line.corner_at == "last"
        if is_corner(line, first, cells):
            name = ("GroundCorner_" if line.kit == "ground" else "Corner_") + length
        else:
            name = self._plain(line.kit, length, is_broken(line, first, cells) and cells > 1, rng)
        self.library.place(name, self._position(line, along), line.turn, mirrored)
        self._count(name, side, cells * CELL * 3.3)

    def _plain(self, kit, length, broken, rng):
        if kit == "inner":
            if broken:
                return f"InnerSpall_{length}{rng.choice('AB')}"
            variants = INNER_VARIANTS if length == "200" else INNER_VARIANTS[:2]
            self._variant = rng.choice([v for v in variants if v != self._variant])
            return f"Inner_{length}{self._variant}"
        if kit == "ground":
            return f"GroundSpall_{length}" if broken else f"GroundPier_{length}"
        if not broken:
            return f"Pier_{length}"
        return rng.choice(("Spall_200", "Breach_200", "Fracture_200")) if length == "200" else f"Spall_{length}"

    def _opening(self, line, span, along, side):
        first, cells, kind = span
        sill, header, header_at, frame = OPENINGS[line.kit, kind]
        broken = is_broken(line, first, cells)
        if header.startswith("InnerHeader"):
            header += "B" if broken else "A"
        if sill:
            sill_name = f"{sill}{'Spall' if broken else ''}_150"
            self.library.place(sill_name, self._position(line, along), line.turn)
            self._count(sill_name, side, cells * CELL * 0.9)
        self.library.place(header, self._position(line, along, header_at), line.turn)
        self._count(header, side, cells * CELL * (3.3 - header_at))
        if frame:
            outwards = Matrix.Rotation(math.radians(line.turn), 4, "Z") @ Vector((0.0, -0.1, 0.0))
            self.library.place(frame, self._position(line, along, 0.9) + outwards, line.turn)

    def report(self, label):
        print(f"WALL {label}: {self.skin_area / self.wall_area:.0%} paint or render left of {self.wall_area:.0f} m2")


FRONT, BACK = -1, 1
FACADE_WINDOWS = {4: "window", 11: "window", 22: "window", 29: "window"}
FACADE_LINES = (
    (0.0, WallLine("south0", "ground", (0, 0, 0), 0, 36, {**FACADE_WINDOWS, 17: "door"}, "last")),
    (STOREY, WallLine("south1", "upper", (0, 0, STOREY), 0, 36, {**FACADE_WINDOWS, 17: "window"}, "last")),
    (0.0, WallLine("east0", "ground", (18, 0, 0), 90, 20, {6: "window", 13: "window"}, "first")),
    (STOREY, WallLine("east1", "upper", (18, 0, STOREY), 90, 20, {6: "window", 13: "window"}, "first")),
)
ROOM_OUTER = WallLine("bedroom_north", "upper", (9, 6, 0), 180, 18, {3: "window", 11: "window"})
ROOM_INNER = WallLine("bedroom_west", "inner", (0, -3, 0), 90, 18, {7: "door"})


def lay_ground():
    bpy.ops.mesh.primitive_plane_add(size=200.0, location=(0.0, 0.0, -0.25))
    material = bpy.data.materials.new("Ground")
    material.use_nodes = True
    material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*GROUND_COLOUR, 1.0)
    bpy.context.object.data.materials.append(material)


def render_rts(folder, name, target, pose):
    """A shot from the game camera: pose is (metres above the ground, pitch down, yaw) in degrees."""
    height, pitch, yaw = pose
    target = Vector(target)
    flat = (height - target.z) / math.tan(math.radians(pitch))
    offset = Vector((math.sin(math.radians(yaw)) * flat, -math.cos(math.radians(yaw)) * flat, height - target.z))
    camera = bpy.context.scene.camera
    camera.data.type, camera.data.sensor_fit = "PERSP", "VERTICAL"
    camera.data.angle_y = RTS_FIELD_OF_VIEW
    camera.location = target + offset
    camera.rotation_euler = (-offset).to_track_quat("-Z", "Y").to_euler()
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = RTS_SIZE
    scene.render.filepath = str(Path(folder).resolve() / f"{name}.png")
    bpy.ops.render.render(write_still=True)


def view_facade_rts(library, folder):
    lay_ground()
    assembler = Assembler(library)
    for _, line in FACADE_LINES:
        assembler.lay(line, FRONT)
    assembler.report("facade")
    for x in range(1, 18, 2):
        library.place("Plinth_200", (x, 0, 0))
        library.place("StringCourse_200", (x, 0, 3.3))
    for y in range(1, 10, 2):
        library.place("Plinth_200", (18, y, 0), 90)
        library.place("StringCourse_200", (18, y, 3.3), 90)
    for pitch in (60, 45):
        render_rts(folder, f"facade_rts_{pitch}", (10.5, 1.0, 3.0), (26.0, pitch, 24.0))


def view_room_rts(library, folder):
    lay_ground()
    lay_floor(library, (0, -4, 0), 3, 5)
    assembler = Assembler(library)
    assembler.lay(ROOM_OUTER, BACK)
    assembler.lay(ROOM_INNER, FRONT)
    assembler.report("room")
    render_rts(folder, "room_rts_60", (3.5, 2.0, 1.0), (26.0, 60, 30.0))
    render_rts(folder, "room_rts_55_near", (3.5, 2.5, 1.0), (9.0, 55, 30.0))


VIEWS = {"rows": view_rows, "facade_rts": view_facade_rts, "room_rts": view_room_rts, "facade": view_facade,
         "room": view_room, "floor": view_floor, "close": view_close, "roof": view_roof}


def render(folder, name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup_render_scene()
    bpy.context.scene.cycles.samples = RENDER_SAMPLES
    next(o for o in bpy.data.objects if o.type == "LIGHT").data.energy = SUN_ENERGY
    paint = tuple(linear(int(BEDROOM_PAINT[k:k + 2], 16) / 255) for k in (1, 3, 5)) if name == "room_rts" else None
    VIEWS[name](Library(paint), folder)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    names = args[args.index("--views") + 1:] if "--views" in args else list(VIEWS)
    for view_name in names:
        render(args[args.index("--preview") + 1], view_name)
