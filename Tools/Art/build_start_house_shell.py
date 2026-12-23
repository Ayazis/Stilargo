"""Blender models of the playable starter ruin's shell. Local +Z is up and -Y faces the street.

    blender --background --factory-startup --python Tools/Art/build_start_house_shell.py -- [--only walls floor ...]

Names, sizes and material slots: docs/start-house-model-contract.md."""
import math
import random
import sys
from dataclasses import replace
from pathlib import Path
from types import SimpleNamespace

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

import house_bake
from build_house_1_ruin import HOUSE_1_RUIN, slot_colours, weathering
from kit import state, ivy_atlas
from kit.build import bake, export, join
from kit.damage_plan import fallen_roof_outline
from kit.fidelity import DETAILED, SLIM
from kit.ivy import card_corners
from kit.layout import HouseLayout
from kit.materials import ROOF_TILES, make_materials
from kit.mesh import BEVEL_WIDTH, FRONT, Mesh, Side
from kit.openings import Opening
from kit.room_wall import (Crack, Crater, Damage, EdgeLoss, Finish, Notch, Patch, Streak, WallSpec, build_wall,
                           chips_beside)
from kit.ruined_masonry import build_frame_remnant, build_ruined_balcony
from kit.ruined_roof import build_ruined_chimney, build_ruined_roof
from kit.storey_trim import build_rowlock_window, build_stone_window, module_side

OUTPUT = Path("Assets/_Project/Art/Models/StartHouse")
ROOF = HouseLayout(18.0, 14.0, 0.0, roof_pitch=math.radians(27))
CHIMNEY = ((3.8, -1.6), (0.9, 0.75))
ROOF_SHEET = "StartHouseRoofBaked"
ROOF_SHEET_PIXELS = 4096

WALL_HEIGHT = 3.3  # the storey's 3.5 m less its 0.2 m floor
CUT_HEIGHT = 0.6
SILL_HEIGHT = 0.9
GROUND_LINTEL_HEIGHT = 0.5
TALL_LINTEL_HEIGHT = 1.0
BRICK_BEVEL = 0.004
TRIM_LENGTHS = (2.0, 1.5, 1.0, 0.5)

WINDOW_WIDTH = 1.5
GROUND_WINDOW = (0.0, 1.7, 0.2)  # (bottom, height to the arch's spring, rise): 1.9 m tall
UPPER_WINDOW = (0.0, 1.2, 0.2)  # 1.4 m tall


def patches(*values):
    return tuple(Patch(*value) for value in values)


def cracks(*paths):
    return tuple(Crack(tuple(path)) for path in paths)


def calm(crack_paths=(), chips=(), streaks=()):
    """A face that is all but whole: hairline cracks, at most a chip, and on a facade a water streak or two."""
    return Damage(chips=patches(*chips), cracks=cracks(*crack_paths), streaks=tuple(Streak(*s) for s in streaks))


def broken(loss, seed, crack_paths=(), chip_count=4):
    """A face with one big loss, a few chips beside it and cracks running on from it."""
    return Damage(losses=(loss,), chips=chips_beside(loss, chip_count, seed), cracks=cracks(*crack_paths))


def narrowed(points, length):
    """(x, ...) points drawn in for a module narrower than the 2 m one they are laid out on."""
    return tuple((x * WIDTH_SCALE[length], z) for x, z in points)


def narrowed_paths(paths, length):
    return tuple(narrowed(path, length) for path in paths)


# Calm room faces of the 2 m inner modules, then those of the narrower ones.
ROOM_CALM_200 = (
    calm([[(-0.35, 3.25), (-0.2, 2.75), (-0.32, 2.3), (-0.15, 1.95)]]),
    calm(chips=[(0.45, 0.35, 0.08, 0.06)]),
    calm([[(0.5, 0.1), (0.34, 0.55), (0.46, 1.05)]]),
    calm(),
    calm([[(0.25, 3.25), (0.4, 2.8), (0.62, 2.55)], [(-0.6, 0.1), (-0.4, 0.5), (-0.46, 0.85)]]),
    calm(chips=[(-0.5, 1.15, 0.05, 0.08)]),
    calm([[(-0.1, 2.15), (0.15, 1.7), (0.08, 1.35)]]),
    calm(),
)
ROOM_CALM = {
    1.5: (calm([[(0.3, 3.25), (0.12, 2.8), (0.22, 2.4)]]), calm(chips=[(-0.3, 0.3, 0.07, 0.05)])),
    1.0: (calm(), calm([[(-0.2, 0.1), (0.02, 0.5), (-0.06, 0.9)]])),
    0.5: (calm([[(0.05, 3.25), (-0.06, 2.85), (0.03, 2.5)]]), calm()),
}
# Lintels and headers: one diagonal crack up from a corner of the opening.
TALL_CRACK = [(0.7, 2.31), (0.52, 2.55), (0.44, 2.9)]
TALL_CRACK_OTHER = [(-0.7, 2.31), (-0.55, 2.62), (-0.34, 2.88)]
SHORT_CRACK = [(0.68, 2.81), (0.48, 3.0), (0.24, 3.26)]

FACADE_CALM_GROUND = {
    2.0: calm([[(0.3, 3.25), (0.18, 2.7), (0.4, 2.2)]], streaks=[(-0.55, 0.6, 0.032), (0.12, 0.38, 0.028)]),
    1.5: calm([[(-0.35, 0.9), (-0.18, 1.45), (-0.28, 1.95)]], streaks=[(0.3, 0.5, 0.03)]),
    1.0: calm(streaks=[(-0.12, 0.45, 0.028)]),
    0.5: calm([[(0.08, 3.25), (-0.04, 2.8), (0.06, 2.45)]], streaks=[(-0.05, 0.35, 0.022)]),
}
FACADE_CALM_UPPER = {
    2.0: calm([[(-0.45, 1.3), (-0.26, 1.85), (-0.36, 2.35)]]),
    1.5: calm(chips=[(0.3, 2.5, 0.07, 0.05)]),
    1.0: calm([[(-0.15, 3.2), (0.05, 2.75), (-0.04, 2.4)]]),
    0.5: calm(),
}

# Losses are laid out on a 2 m module as (x, reach) and drawn in for the narrower ones.
WIDTH_SCALE = {2.0: 1.0, 1.5: 0.74, 1.0: 0.44}
GROUND_FACADE_FOOT = ((-0.68, 0.2), (-0.68, 1.02), (-0.5, 1.12), (-0.42, 0.9), (-0.22, 0.98), (-0.12, 1.44),
                      (0.1, 1.74), (0.28, 1.62), (0.3, 1.14), (0.6, 1.02), (0.46, 0.62), (0.7, 0.46), (0.7, 0.1))
GROUND_FACADE_CRACKS = ([(-0.34, 1.35), (-0.55, 1.85), (-0.48, 2.4)], [(0.2, 1.65), (0.36, 2.15), (0.6, 2.45)],
                        [(0.55, 0.9), (0.72, 1.45), (0.68, 1.9)])
GROUND_ROOM_FOOT = ((-0.64, 0.15), (-0.62, 0.66), (-0.3, 0.66), (-0.22, 1.08), (0.1, 1.0), (0.14, 0.64),
                    (0.56, 0.62), (0.64, 0.15))
GROUND_ROOM_CRACKS = ([(-0.18, 0.85), (-0.34, 1.35), (-0.25, 1.75)], [(0.4, 0.45), (0.62, 0.9), (0.6, 1.3)])
INNER_FOOT = {
    "A": (((-0.68, 0.2), (-0.64, 0.86), (-0.34, 0.9), (-0.26, 1.4), (0.06, 1.34), (0.1, 0.94), (0.52, 0.98),
           (0.44, 0.52), (0.68, 0.36), (0.68, 0.1)),
          ([(-0.18, 1.3), (-0.36, 1.8), (-0.3, 2.3)], [(0.42, 0.9), (0.62, 1.3), (0.56, 1.65)])),
    "B": (((-0.66, 0.1), (-0.48, 0.34), (-0.56, 0.66), (-0.24, 0.7), (-0.18, 1.1), (0.08, 1.14), (0.16, 1.42),
           (0.5, 1.36), (0.46, 0.78), (0.68, 0.7), (0.68, 0.1)),
          ([(0.3, 1.35), (0.18, 1.85), (0.32, 2.3)], [(-0.45, 0.62), (-0.6, 1.05), (-0.52, 1.45)])),
}
# Hanging from the top: (x, metres down from it).
SPALL_TOP = ((-0.72, 0.2), (-0.7, 0.8), (-0.44, 0.84), (-0.36, 1.24), (-0.02, 1.36), (0.06, 0.92),
             (0.46, 1.06), (0.44, 0.6), (0.7, 0.52), (0.72, 0.15))
SPALL_CRACKS = ([(-0.18, 2.0), (-0.35, 1.55), (-0.25, 1.1)], [(0.52, 2.35), (0.66, 1.9), (0.58, 1.55)])
BREACH_TOP = ((-0.58, 0.45), (-0.58, 1.05), (-0.36, 1.12), (-0.34, 1.6), (-0.2, 1.98), (0.08, 1.9),
              (0.14, 1.34), (0.5, 1.26), (0.46, 0.7), (0.64, 0.5), (0.62, 0.15))
BREACH_CRACKS = ([(-0.22, 1.32), (-0.08, 0.95), (-0.18, 0.6)], [(0.5, 2.05), (0.66, 1.6), (0.56, 1.2)],
                 [(-0.6, 2.1), (-0.72, 1.75), (-0.66, 1.4)])
FRACTURE_TOP = ((-0.62, 0.15), (-0.46, 0.55), (-0.24, 0.72), (-0.14, 1.35), (0.0, 2.15), (0.12, 2.3), (0.18, 1.55),
                (0.34, 0.92), (0.56, 0.62), (0.68, 0.15))
FRACTURE_CRACKS = ([(0.06, 1.05), (-0.06, 0.65), (0.04, 0.2)], [(0.36, 2.35), (0.56, 1.9), (0.5, 1.5)])
UPPER_ROOM_TOP = ((-0.62, 0.15), (-0.6, 0.72), (-0.22, 0.8), (-0.1, 1.3), (0.18, 1.18), (0.24, 0.72),
                  (0.56, 0.76), (0.62, 0.12))
UPPER_ROOM_CRACKS = ([(0.0, 2.15), (-0.12, 1.7), (0.0, 1.3)], [(-0.45, 2.6), (-0.66, 2.2), (-0.6, 1.85)])
# One loss from a sill down to the foot: (x, height above the floor).
SILL_LOSS = ((-0.08, 0.15), (-0.15, 0.42), (-0.05, 0.6), (-0.1, 1.05), (0.09, 1.05), (0.03, 0.66),
             (0.12, 0.4), (0.15, 0.1))
SILL_CRACKS = ([(-0.06, 0.6), (-0.34, 0.5), (-0.55, 0.62)],)
# At a header's opening corner: (x, height above the header's foot).
HEADER_LOSS = ((-0.5, 0.45), (-0.4, 0.62), (-0.22, 0.56), (-0.14, 0.32), (0.06, 0.26), (0.14, 0.08))
HEADER_CRACKS = ([(-0.26, 2.85), (-0.02, 3.02), (0.22, 3.24)],)

# The losses at a house corner run to the -X end: (height above the floor, share of the model's reach along the wall).
CORNER_REACH = {2.0: 1.2, 1.5: 1.05, 1.0: 0.68, 0.5: 0.35}
GROUND_CORNER = ((-0.3, 1.0), (0.35, 1.0), (0.7, 0.82), (1.05, 0.76), (1.3, 0.46), (1.75, 0.52), (2.05, 0.26),
                 (2.4, 0.16))
UPPER_CORNER = ((2.1, 0.12), (2.4, 0.44), (2.65, 0.5), (2.9, 0.84), (3.15, 0.95), (3.6, 1.0))
# Cracks on from a corner loss: (share of the reach from the -X end, height above the floor).
GROUND_CORNER_CRACKS = ([(0.45, 1.3), (0.7, 1.75), (0.62, 2.2)], [(0.85, 0.7), (1.15, 1.0), (1.1, 1.4)])
UPPER_CORNER_CRACKS = ([(0.45, 2.45), (0.65, 2.0), (0.52, 1.6)], [(0.9, 2.95), (1.15, 2.6), (1.1, 2.25)])


def foot_loss(points, crack_paths, length, seed):
    return broken(EdgeLoss.from_foot(narrowed(points, length)), seed, narrowed_paths(crack_paths, length))


def top_loss(points, crack_paths, length, seed):
    return broken(EdgeLoss.from_top(narrowed(points, length), WALL_HEIGHT), seed, narrowed_paths(crack_paths, length))


def corner_loss(profile, crack_paths, length, seed):
    reach, end = CORNER_REACH[length], -length / 2
    loss = EdgeLoss.from_end(tuple((z, share * reach) for z, share in profile), end)
    paths = tuple([(end + share * reach, z) for share, z in path] for path in crack_paths)
    return replace(broken(loss, seed, paths, chip_count=3), to_end=True)


def room(slot, damage):
    return Finish(slot, damage)


# The render's slot, "PlasterCream", is not in the kit's material table: faces are built under a slot no wall uses.
RENDER_STAND_IN, RENDER_SLOT = "Plaster", "PlasterCream"


def render(damage, drip_from=None):
    """A pale lime render over bare undercoat. It has a slot of its own, so the stone trim stands out against it."""
    return Finish(RENDER_STAND_IN, damage, under="PlasterEdge", drip_from=drip_from, stain="StoneDark", flakes=False)


def inner(length, height, damages, seed, **features):
    front, back = damages
    return WallSpec(length, height, room("RoomPaintFront", front), room("RoomPaintBack", back), seed, **features)


def outer(length, height, damages, seed, **features):
    facade, inside = damages
    drip_from = features.pop("drip_from", None)
    return WallSpec(length, height, render(facade, drip_from), room("RoomPaintBack", inside), seed, **features)


def name_of(model, length):
    return f"{model}_{round(length * 100):03d}"


def room_calm(length, pick):
    if length == 2.0:
        return ROOM_CALM_200[pick % len(ROOM_CALM_200)]
    return ROOM_CALM[length][pick % 2]


def inner_walls():
    for k, letter in enumerate("ABCD"):
        yield f"Inner_200{letter}", inner(2.0, WALL_HEIGHT, (ROOM_CALM_200[k], ROOM_CALM_200[k + 4]), 11 + k)
    for length, first_seed in ((1.5, 21), (1.0, 31), (0.5, 41)):
        for k, letter in enumerate("AB"):
            yield (name_of("Inner", length) + letter,
                   inner(length, WALL_HEIGHT, (room_calm(length, k), room_calm(length, 1 - k)), first_seed + k))
    yield from broken_inner_walls()
    yield from inner_headers()


def broken_inner_walls():
    """A has its loss on the front face, B on the back; the other face is calm."""
    for row, length in enumerate((2.0, 1.5, 1.0)):
        for k, letter in enumerate("AB"):
            seed = 90 + row * 2 + k
            faces = [foot_loss(*INNER_FOOT[letter], length, seed), room_calm(length, k)]
            if letter == "B":
                faces.reverse()
            yield name_of("InnerSpall", length) + letter, inner(length, WALL_HEIGHT, tuple(faces), seed)


def inner_headers():
    base = WALL_HEIGHT - TALL_LINTEL_HEIGHT
    corner = EdgeLoss.from_foot(HEADER_LOSS, foot=base)
    damages = {
        "A": (calm([TALL_CRACK]), calm([TALL_CRACK_OTHER])),
        "B": (broken(corner, 52, HEADER_CRACKS, chip_count=2), broken(corner, 53, HEADER_CRACKS, chip_count=2)),
    }
    for k, (letter, faces) in enumerate(damages.items()):
        yield (f"InnerHeader_150{letter}",
               inner(1.5, TALL_LINTEL_HEIGHT, faces, 51 + k, base=base, has_timber=True, has_soffit=True))


def ground_walls():
    for length, seed in ((2.0, 61), (1.5, 63), (1.0, 64), (0.5, 65)):
        yield name_of("GroundPier", length), ground_pier(length, WALL_HEIGHT, seed)
    for length, seed in ((2.0, 62), (1.5, 80), (1.0, 81)):
        damages = (foot_loss(GROUND_FACADE_FOOT, GROUND_FACADE_CRACKS, length, seed),
                   foot_loss(GROUND_ROOM_FOOT, GROUND_ROOM_CRACKS, length, seed + 1))
        yield name_of("GroundSpall", length), outer(length, WALL_HEIGHT, damages, seed, drip_from=WALL_HEIGHT)
    yield from sills("GroundSill", calm(), 67, 96)
    for name, height, seed, crack in (("GroundLintel_150", GROUND_LINTEL_HEIGHT, 68, SHORT_CRACK),
                                      ("GroundDoorLintel_150", TALL_LINTEL_HEIGHT, 69, TALL_CRACK)):
        yield name, lintel(height, seed, crack)
    yield from corner_walls("GroundCorner", (GROUND_CORNER, GROUND_CORNER_CRACKS), 100, WALL_HEIGHT)


def ground_pier(length, height, seed):
    damages = (FACADE_CALM_GROUND[length], room_calm(length, seed))
    return outer(length, height, damages, seed, drip_from=WALL_HEIGHT)


def sills(name, facade_calm, calm_seed, broken_seed):
    """The wall under a window, whole and with one loss from the sill to the foot."""
    features = {"drip_from": SILL_HEIGHT, "top_slot": "Mortar"}
    yield f"{name}_150", outer(1.5, SILL_HEIGHT, (facade_calm, calm()), calm_seed, **features)
    loss = EdgeLoss.from_foot(SILL_LOSS)
    damages = (broken(loss, broken_seed, SILL_CRACKS, chip_count=2),
               broken(loss, broken_seed + 1, SILL_CRACKS, chip_count=2))
    yield f"{name}Spall_150", outer(1.5, SILL_HEIGHT, damages, broken_seed, **features)


def lintel(height, seed, crack):
    return outer(1.5, height, (calm([crack]), calm([crack])), seed, base=WALL_HEIGHT - height, has_timber=True,
                 has_soffit=True)


def corner_walls(name, shape, first_seed, drip_from):
    """The wall at a house corner: the facade's loss runs to the -X end, the room face is calm. The game mirrors the
    model for the other wall of the corner."""
    profile, crack_paths = shape
    for k, length in enumerate((2.0, 1.5, 1.0, 0.5)):
        seed = first_seed + k
        damages = (corner_loss(profile, crack_paths, length, seed), room_calm(length, k))
        yield name_of(name, length), outer(length, WALL_HEIGHT, damages, seed, drip_from=drip_from)


def upper_walls():
    for length, seed in ((2.0, 71), (1.5, 75), (1.0, 76), (0.5, 77)):
        damages = (FACADE_CALM_UPPER[length], room_calm(length, seed))
        yield name_of("Pier", length), outer(length, WALL_HEIGHT, damages, seed)
    yield from broken_upper_walls()
    yield from sills("Sill", calm(), 78, 98)
    yield "Lintel_150", lintel(TALL_LINTEL_HEIGHT, 79, TALL_CRACK_OTHER)
    yield from corner_walls("Corner", (UPPER_CORNER, UPPER_CORNER_CRACKS), 104, None)


def broken_upper_walls():
    """Losses hanging from the ruined top, with a smaller one on the room face behind."""
    crater = Crater(patches((-0.12, 2.25, 0.4, 0.5), (-0.24, 1.8, 0.28, 0.36), (0.14, 2.7, 0.32, 0.38)), 0.11)
    shapes = (("Fracture", 2.0, 72, (FRACTURE_TOP, FRACTURE_CRACKS), {"notch": Notch(0.06, 0.6, 0.7)}),
              ("Spall", 2.0, 73, (SPALL_TOP, SPALL_CRACKS), {"notch": Notch(-0.25, 0.45, 0.3)}),
              ("Breach", 2.0, 74, (BREACH_TOP, BREACH_CRACKS),
               {"notch": Notch(-0.08, 0.55, 0.45), "crater": crater}),
              ("Spall", 1.5, 82, (SPALL_TOP, SPALL_CRACKS), {"notch": Notch(-0.15, 0.4, 0.3)}),
              ("Spall", 1.0, 83, (SPALL_TOP, SPALL_CRACKS), {"notch": Notch(0.0, 0.3, 0.25)}))
    for name, length, seed, (points, crack_paths), features in shapes:
        damages = (top_loss(points, crack_paths, length, seed),
                   top_loss(UPPER_ROOM_TOP, UPPER_ROOM_CRACKS, length, seed + 1))
        yield name_of(name, length), outer(length, WALL_HEIGHT, damages, seed, **features)


def cut_walls():
    """Each stub is the foot of the pier of its length, so cutting a wall down leaves what stood there."""
    for length, seed in ((2.0, 61), (1.5, 63), (1.0, 64), (0.5, 65)):
        yield name_of("Cut", length), ground_pier(length, CUT_HEIGHT, seed)


def box_uvs(obj, height_offset=0.0, grain_slots=("RotWood",)):
    """Gives every face UVs in metres by the axis it looks along; along wood, V follows the grain (x)."""
    layer = obj.data.uv_layers.get("UVMap") or obj.data.uv_layers.new(name="UVMap")
    names = [material.name for material in obj.data.materials]
    for polygon in obj.data.polygons:
        axis = max(range(3), key=lambda k: abs(polygon.normal[k]))
        is_grained = names[polygon.material_index] in grain_slots
        for index in polygon.loop_indices:
            x, y, z = obj.data.vertices[obj.data.loops[index].vertex_index].co
            u, v = ((y, z + height_offset), (x, z + height_offset), (x, y))[axis]
            layer.data[index].uv = (v, u) if is_grained and axis != 0 else (u, v)


def finish_object(obj, name, children=()):
    """Drops the slots nothing uses, reports the model and writes it."""
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.material_slot_remove_unused()
    slots = sorted(material.name for material in obj.data.materials)
    triangles = sum(len(polygon.vertices) - 2 for polygon in obj.data.polygons)
    low, high = bounds(obj)
    size = " x ".join(f"{b - a:.2f}" for a, b in zip(low, high))
    print(f"MODEL {name}: {size} m, {triangles} tris, slots {slots}")
    export(obj, OUTPUT / (name + ".fbx"), children)


def bounds(obj):
    coordinates = [vertex.co for vertex in obj.data.vertices]
    return tuple(tuple(pick(c[k] for c in coordinates) for k in range(3)) for pick in (min, max))


def save(name, mesh, bevel=0.0):
    obj = mesh.to_object(name, bevel=bevel, segments=1)
    if bevel:
        join([obj], obj, name)
    box_uvs(obj)
    finish_object(obj, name)


def build_walls():
    for models in (inner_walls(), ground_walls(), upper_walls(), cut_walls()):
        for name, spec in models:
            meshes, shares = build_wall(spec)
            skin = meshes.skin.to_object(name)
            loose = meshes.loose.to_object(name + "Loose", bevel=BRICK_BEVEL, segments=1)
            obj = join([skin, loose], skin, name)
            box_uvs(obj, spec.base)
            give_slot(obj, RENDER_STAND_IN, RENDER_SLOT)
            print(f"SKIN {name}: front {shares[0]:.0%}, back {shares[1]:.0%}")
            finish_object(obj, name)


# Floor ---------------------------------------------------------------------------------------------------------

BOARD_WIDTHS = (0.17, 0.145, 0.165, 0.135, 0.18, 0.15, 0.155, 0.14, 0.175, 0.15, 0.135, 0.16, 0.14)
# How far past (or short of) a module's end each row's board reaches where the end is staggered.
STAGGER = (0.31, -0.22, 0.05, -0.41, 0.22, -0.09, 0.43, -0.3, 0.12, -0.17, 0.37, -0.36, -0.02)
FLOOR_HALF_RUN, FLOOR_HALF_SPAN = 1.5, 1.0
BOARD_THICKNESS = 0.032
BOARD_GAPS = (0.007, 0.018)
BOARD_END_GAP = 0.004
BOARD_STATION = 0.18
BOARD_CUP = (0.0, 0.004)
BOARD_HEIGHT_JITTER = 0.006
BOARD_LIFT = (0.012, 0.024)
BOARD_WARP = 0.0035
SPLIT_LENGTH = (0.25, 0.7)
SPLIT_WIDTH = (0.009, 0.022)
BREAK_JAG = 0.11
BOARD_PIECE_SHORTEST = 0.35
PLANK_METRES = 0.3  # the grey-board scan's planks lie this far apart across it: a modelled board stays inside one
SUBFLOOR_DEPTH = 0.06
JOIST_XS = (-1.25, -0.75, -0.25, 0.25, 0.75, 1.25)
JOIST_TOP, JOIST_BOTTOM = -0.037, -0.2
DARK_BOARD_SHARE = 0.34
# (kind, which ends are staggered, the B variant's lost pieces and broken ends). The middle models repeat across every
# floor, so their losses stay small; the holes are at the walls.
FLOOR_KINDS = (("Start", (False, True), (1, 0)), ("Middle", (True, True), (0, 1)), ("Finish", (True, False), (1, 1)),
               ("Single", (False, False), (1, 1)))
ACROSS = (0.0, 0.25, 0.5, 0.5, 0.75, 1.0)  # stations across a board; the two middle ones part where it split
SPLIT_SEAM = 2


class Board:
    """One floor board: its stretch along x and across y, how it lies, and its damage. An end is (x, whether it
    broke off)."""

    def __init__(self, ends, span, rng):
        (self.start, self.is_broken_start), (self.end, self.is_broken_end) = ends
        self.low, self.high = span
        self.base = rng.uniform(-BOARD_HEIGHT_JITTER, BOARD_HEIGHT_JITTER * 0.5)
        self.cup = rng.uniform(*BOARD_CUP)
        self.tilt = rng.uniform(-BOARD_WARP, BOARD_WARP)
        self.slot = "GreyBoardsDark" if rng.random() < DARK_BOARD_SHARE else "GreyBoards"
        width = self.high - self.low
        self.u = PLANK_METRES * rng.randrange(5) + rng.uniform(0.012, max(0.013, PLANK_METRES - width - 0.012))
        self.v = rng.uniform(0.0, 1.5)
        self.lift, self.lifted_end = 0.0, 1
        self.split, self.split_end = None, 1
        self.jag = [[rng.uniform(0.0, BREAK_JAG) for _ in ACROSS] for _ in range(2)]
        for jags in self.jag:
            jags[SPLIT_SEAM + 1] = jags[SPLIT_SEAM]

    def stations(self):
        count = max(2, math.ceil((self.end - self.start) / BOARD_STATION))
        return [k / count for k in range(count + 1)]

    def gap(self, x):
        """How wide the board's split gapes at x."""
        if self.split is None:
            return 0.0
        length, width = self.split
        from_end = (self.end - x) if self.split_end else (x - self.start)
        return width * max(0.0, 1.0 - from_end / length)

    def point(self, along, k):
        """The top surface at the share `along` of its length and station k across."""
        start = self.start + (self.jag[0][k] if self.is_broken_start else 0.0)
        end = self.end - (self.jag[1][k] if self.is_broken_end else 0.0)
        x = start + (end - start) * along
        t = ACROSS[k]
        side = -1 if k == SPLIT_SEAM else 1 if k == SPLIT_SEAM + 1 else 0
        y = self.low + (self.high - self.low) * t + side * self.gap(x) / 2
        towards_lifted = along if self.lifted_end else 1.0 - along
        z = self.base + self.cup * (2 * t - 1) ** 2 + self.tilt * (t - 0.5) * 2 + self.lift * towards_lifted ** 2
        return Vector((x, y, z))

    def uv(self, point, across=None):
        return (self.u + (point.y - self.low if across is None else across), self.v + point.x)


def board_face(mesh, board, corners, facing):
    uvs = [board.uv(c) if abs(facing[2]) > 0.5 else board.uv(c, c.z) if abs(facing[1]) > 0.5
           else (board.u + c.y - board.low, board.v + c.z) for c in corners]
    return mesh.poly_uv(corners, uvs, board.slot, facing)


def lay_board(mesh, board):
    down = Vector((0, 0, -BOARD_THICKNESS))
    stations = board.stations()
    faces = []
    for a, b in zip(stations, stations[1:]):
        for k in range(len(ACROSS) - 1):
            if k != SPLIT_SEAM:
                quad = [board.point(a, k), board.point(b, k), board.point(b, k + 1), board.point(a, k + 1)]
                faces.append(board_face(mesh, board, quad, (0, 0, 1)))
        for k, outward in ((0, -1), (len(ACROSS) - 1, 1), (SPLIT_SEAM, 1), (SPLIT_SEAM + 1, -1)):
            p, q = board.point(a, k), board.point(b, k)
            is_shut = k in (SPLIT_SEAM, SPLIT_SEAM + 1) and board.gap(p.x) + board.gap(q.x) <= 0.0
            if not is_shut:
                board_face(mesh, board, [p, q, q + down, p + down], (0, outward, 0))
    for along, outward in ((0.0, -1), (1.0, 1)):
        for k in range(len(ACROSS) - 1):
            if k != SPLIT_SEAM:
                p, q = board.point(along, k), board.point(along, k + 1)
                board_face(mesh, board, [p, q, q + down, p + down], (outward, 0, 0))
    mesh.weld(faces)


class FloorDamage:
    """What time did to one floor model: the chances of its boards splitting, lifting and losing pieces."""

    def __init__(self, seed, losses):
        """losses: how many boards have lost a piece, and how many have a broken end."""
        rng = random.Random(seed)
        rows = list(range(len(BOARD_WIDTHS)))
        rng.shuffle(rows)
        missing, broken = losses
        self.missing = set(rows[:missing])
        self.broken = set(rows[missing:missing + broken])
        self.lifted = set(rows[3:5])
        self.split = set(rows[5:9])
        self.butted = self.missing | self.broken | set(rows[9:12]) | set(rows[5:7])


def board_row(mesh, row, ends, damage, rng):
    """The boards of one row, from ends[0] to ends[1], butted, split, broken or short of a piece."""
    low = -FLOOR_HALF_SPAN + sum(BOARD_WIDTHS[:row])
    gap = rng.uniform(*BOARD_GAPS)
    span = (low + gap / 2, low + BOARD_WIDTHS[row] - gap / 2)
    start, end = ends[0] + BOARD_END_GAP / 2, ends[1] - BOARD_END_GAP / 2
    pieces = [((start, False), (end, False))]
    if row in damage.butted:
        butt = rng.uniform(start + BOARD_PIECE_SHORTEST + 0.4, end - BOARD_PIECE_SHORTEST - 0.4)
        hole = rng.uniform(0.2, 0.42) if row in damage.missing else BOARD_END_GAP
        broken = row in damage.broken or row in damage.missing
        if row in damage.broken:
            hole = rng.uniform(0.035, 0.1)
        pieces = [((start, False), (butt, broken)), ((butt + hole, broken), (end, False))]
    for k, piece in enumerate(pieces):
        board = Board(piece, span, rng)
        length = board.end - board.start
        if row in damage.lifted and k == 0:
            board.lift, board.lifted_end = rng.uniform(*BOARD_LIFT), len(pieces) > 1
        if row in damage.split and k == len(pieces) - 1:
            board.split = (min(rng.uniform(*SPLIT_LENGTH), length), rng.uniform(*SPLIT_WIDTH))
            board.split_end = rng.randrange(2)
        lay_board(mesh, board)


def under_floor(mesh):
    """Joists and the dark under the boards, so gaps and holes show depth."""
    corners = [(-FLOOR_HALF_RUN, -FLOOR_HALF_SPAN), (FLOOR_HALF_RUN, -FLOOR_HALF_SPAN),
               (FLOOR_HALF_RUN, FLOOR_HALF_SPAN), (-FLOOR_HALF_RUN, FLOOR_HALF_SPAN)]
    mesh.poly([(x, y, -SUBFLOOR_DEPTH) for x, y in corners], "WallCut", (0, 0, 1))
    for x in JOIST_XS:
        mesh.box((x, 0, (JOIST_TOP + JOIST_BOTTOM) / 2), (0.1, 2 * FLOOR_HALF_SPAN, JOIST_TOP - JOIST_BOTTOM), "RotWood")


def floor_model(staggered, seed, losses):
    """staggered: whether the -X and the +X end interlock with a neighbour."""
    mesh = Mesh()
    rng = random.Random(seed)
    damage = FloorDamage(seed, losses)
    under_floor(mesh)
    for row, offset in enumerate(STAGGER):
        ends = tuple(side * FLOOR_HALF_RUN + (offset if is_staggered else 0.0)
                     for side, is_staggered in zip((-1, 1), staggered))
        board_row(mesh, row, ends, damage, rng)
    return mesh


def build_floor():
    for k, (kind, staggered, losses) in enumerate(FLOOR_KINDS):
        for variant, letter in enumerate("AB"):
            name = f"Floor{kind}{letter}"
            obj = floor_model(staggered, 200 + k * 2 + variant, losses if letter == "B" else (0, 0)).to_object(name)
            finish_object(obj, name)


# Stairs --------------------------------------------------------------------------------------------------------

STEPS = 10
STEP_RUN, STEP_RISE = 0.5, 0.35
FIRST_STEP_X = -2.25
STRINGERS = (-0.9, 0.0, 0.9)
TREAD_BOARD = (0.238, 0.05)  # (width, thickness)
BROKEN_TREADS = {(6, 1): (-0.15, 1.0), (2, 0): (0.55, 1.0)}  # (step, board): the stretch of y that is gone


def tread_board(mesh, centre, stretch, rng):
    """A tread board along y, its grain along it."""
    x, z = centre
    width, thickness = TREAD_BOARD
    low, high = stretch
    u = PLANK_METRES * rng.randrange(5) + rng.uniform(0.012, PLANK_METRES - width - 0.012)
    v = rng.uniform(0.0, 1.5)
    slot = "GreyBoardsDark" if rng.random() < DARK_BOARD_SHARE else "GreyBoards"
    tilt = rng.uniform(-0.007, 0.007)

    def point(sx, y, dz):
        return Vector((x + sx * width / 2, y, z + dz + tilt * y))

    ends = [rng.uniform(-0.05, 0.05) if abs(y) < 0.99 else 0.0 for y in (low, high)]
    for sx in (-1, 1):
        quad = [point(sx, low + ends[0], 0), point(sx, high - ends[1], 0), point(sx, high - ends[1], -thickness),
                point(sx, low + ends[0], -thickness)]
        mesh.poly_uv(quad, [(u + c.z, v + c.y) for c in quad], slot, (sx, 0, 0))
    top = [point(-1, low + ends[0], 0), point(1, low, 0), point(1, high, 0), point(-1, high - ends[1], 0)]
    mesh.poly_uv(top, [(u + c.x - x, v + c.y) for c in top], slot, (0, 0, 1))
    for y, outward in ((low + ends[0], -1), (high - ends[1], 1)):
        cap = [point(-1, y, 0), point(1, y, 0), point(1, y, -thickness), point(-1, y, -thickness)]
        mesh.poly_uv(cap, [(u + c.x - x, v + c.z) for c in cap], slot, (0, outward, 0))


def build_stairs():
    mesh = Mesh()
    rng = random.Random(9)
    for y in STRINGERS:
        mesh.beam((-2.5, y, 0.05), (2.38, y, 3.3), (0.11, 0.24), "RotWood")
    for step in range(STEPS):
        x, z = FIRST_STEP_X + step * STEP_RUN, (step + 1) * STEP_RISE
        for k, offset in enumerate((-0.123, 0.123)):
            stretch = (-1.0, 1.0)
            if (step, k) in BROKEN_TREADS:
                gone = BROKEN_TREADS[step, k]
                stretch = (-1.0, gone[0])
            tread_board(mesh, (x + offset, z + rng.uniform(-0.006, 0.0)), stretch, rng)
        for y in STRINGERS:
            mesh.box((x, y, z - 0.14), (0.3, 0.085, 0.18), "RotWood")
        if rng.random() < 0.45:
            mesh.box((x - 0.235, rng.uniform(-0.05, 0.05), z - 0.19), (0.028, rng.uniform(1.3, 1.95), 0.27), "RotWood")
    obj = mesh.to_object("Stairs", bevel=0.006, segments=1)
    join([obj], obj, "Stairs")
    keep_board_uvs(obj)
    finish_object(obj, "Stairs")


def keep_board_uvs(obj):
    """Box UVs for everything but the boards, whose own follow their grain."""
    layer = obj.data.uv_layers["UVMap"]
    boards = {index for index, material in enumerate(obj.data.materials) if material.name.startswith("GreyBoards")}
    own = {index: tuple(layer.data[index].uv) for polygon in obj.data.polygons if polygon.material_index in boards
           for index in polygon.loop_indices}
    box_uvs(obj)
    layer = obj.data.uv_layers["UVMap"]
    for index, uv in own.items():
        layer.data[index].uv = uv


# Windows and trim ----------------------------------------------------------------------------------------------

FRAME_Y = 0.05  # how far into the 0.2 m reveal the frame remnants and sill board sit
SILL_BOARD = (0.19, 0.035)  # (depth, thickness)


def window_frame_side():
    return Side(FRONT, (-WINDOW_WIDTH / 2, 0, 0), (1, 0, 0), (0, -1, 0), WINDOW_WIDTH)


def inner_sill(mesh, rng):
    """The room side of the sill: a split board, part of it gone."""
    depth, thickness = SILL_BOARD
    half = WINDOW_WIDTH / 2 - 0.01
    split = rng.uniform(-0.2, 0.3)
    for start, end, sag in ((-half, split, 0.0), (split + 0.015, half - rng.uniform(0.0, 0.2), -0.012)):
        mesh.beam((start, FRAME_Y + depth / 2, 0.0), (end, FRAME_Y + depth / 2, sag), (depth, thickness), "RotWood")


def window_leftovers(mesh, height, rng):
    """What still hangs in the opening: the head of the old frame and part of one jamb."""
    half = WINDOW_WIDTH / 2
    side = 1 if rng.random() < 0.5 else -1
    jamb = side * (half - 0.045)
    mesh.beam((jamb, FRAME_Y, 0.02), (jamb, FRAME_Y, height * 0.93), (0.07, 0.06), "RotWood", up=(0, -1, 0))
    mesh.beam((jamb, FRAME_Y, height * 0.91), (-side * 0.2, FRAME_Y, height * 0.89), (0.06, 0.06), "RotWood")
    mesh.beam((jamb, FRAME_Y, height * 0.5), (jamb - side * 0.35, FRAME_Y - 0.02, height * 0.46), (0.04, 0.035),
              "RotWood")


def window(name, spec, dressing, key):
    side = window_frame_side()
    opening = Opening(WINDOW_WIDTH / 2, spec, WINDOW_WIDTH, "window")
    mesh = Mesh()
    rng = random.Random(key[1])
    dressing(mesh, side, opening)
    build_frame_remnant(mesh, side, opening, key)
    inner_sill(mesh, rng)
    window_leftovers(mesh, spec[1], rng)
    save(name, mesh, 0.008)


def build_windows():
    state.begin(ROOF, DETAILED)
    window("GroundWindow", GROUND_WINDOW, build_stone_window, (FRONT, 3))
    window("UpperWindow", UPPER_WINDOW, build_rowlock_window, (FRONT, 5))
    mesh = Mesh()
    build_ruined_balcony(mesh, mesh, window_frame_side(), Opening(WINDOW_WIDTH / 2, UPPER_WINDOW, WINDOW_WIDTH, "window"))
    save("Balcony", mesh, 0.005)


STONE_BED_SHARE = 0.4  # how far the mortar stands proud, as a share of the blocks
STONE_EMBED = 0.04
STONE_JOINT = 0.012
STONE_JITTER = 0.009
STONE_LENGTHS = (0.32, 0.62)
STONE_DARK_SHARE = 0.3
MOSS_SHARE = 0.3
STUB_INSET = 0.004


class StoneCourse:
    """One row of weathered blocks. end_length: of the half blocks at both ends, which are the same in every module
    and reach `proud` past it, so neighbours share one stone across the joint and a house corner closes."""

    def __init__(self, z, proud, end_length, end_slot="Stone"):
        self.bottom, self.top = z
        self.proud, self.end_length, self.end_slot = proud, end_length, end_slot


def stone_block(mesh, side, stretch, course, rng, jitter, slot):
    """A block between stretch[0] and stretch[1] along the wall, its corners knocked about by up to `jitter`."""
    start, end = stretch
    proud = course.proud + (rng.uniform(-jitter, jitter) if jitter else 0.0)

    def corner(s, h, d):
        return side.point(s + rng.uniform(-jitter, jitter), h + rng.uniform(-jitter, jitter) * 0.6, d)

    low, high = course.bottom + STONE_JOINT / 2, course.top - STONE_JOINT / 2
    outline = ((start, low), (end, low), (end, high), (start, high))
    mesh.hexahedron([corner(s, h, proud) for s, h in outline], [corner(s, h, -STONE_EMBED) for s, h in outline], slot)


def lay_stones(mesh, length, course, rng):
    side = module_side(length)
    end = course.end_length
    for stretch in ((0.0, end - STONE_JOINT), (length - end + STONE_JOINT, length)):
        stone_block(mesh, side, stretch, course, rng, 0.0, course.end_slot)
    # The stubs that close a house corner sit just inside the neighbour's end block, so no two faces coincide.
    inner = StoneCourse((course.bottom + STUB_INSET, course.top - STUB_INSET), course.proud - STUB_INSET, end)
    for stretch in ((-inner.proud, 0.0), (length, length + inner.proud)):
        stone_block(mesh, side, stretch, inner, rng, 0.0, course.end_slot)
    position = end
    while position < length - end - 0.02:
        size = rng.uniform(*STONE_LENGTHS)
        if length - end - (position + size) < STONE_LENGTHS[0]:
            size = length - end - position
        slot = "StoneDark" if rng.random() < STONE_DARK_SHARE else "Stone"
        stone_block(mesh, side, (position, position + size - STONE_JOINT), course, rng, STONE_JITTER, slot)
        position += size
    bed = course.proud * STONE_BED_SHARE
    side.box(mesh, length / 2, (course.bottom + course.top) / 2, (bed - STONE_EMBED) / 2,
             (length, course.top - course.bottom, bed + STONE_EMBED), "Mortar")


def moss_tufts(mesh, length, ledge, rng):
    """Cushions of moss on a stone ledge: ledge = (height, depth it sticks out)."""
    height, proud = ledge
    side = module_side(length)
    for _ in range(round(length * 7)):
        if rng.random() < MOSS_SHARE:
            s = rng.uniform(0.1, length - 0.1)
            mesh.lump(side.point(s, height, proud - 0.035), (rng.uniform(0.08, 0.19), 0.06, 0.028), "Moss")


def string_course(length, rng):
    mesh = Mesh()
    side = module_side(length)
    side.box(mesh, length / 2, 0.022, (0.04 - STONE_EMBED) / 2, (length, 0.044, 0.04 + STONE_EMBED), "StoneDark")
    lay_stones(mesh, length, StoneCourse((0.04, 0.32), 0.07, 0.2), rng)
    moss_tufts(mesh, length, (0.318, 0.07), rng)
    return mesh


def plinth(length, rng):
    mesh = Mesh()
    lay_stones(mesh, length, StoneCourse((0.0, 0.3), 0.09, 0.17, "StoneDark"), rng)
    lay_stones(mesh, length, StoneCourse((0.3, 0.6), 0.08, 0.23, "Stone"), rng)
    moss_tufts(mesh, length, (0.596, 0.08), rng)
    return mesh


def build_trim():
    state.begin(ROOF, DETAILED)
    for seed, (name, builder) in enumerate((("StringCourse", string_course), ("Plinth", plinth))):
        for length in TRIM_LENGTHS:
            model = f"{name}_{round(length * 100):03d}"
            save(model, builder(length, random.Random(300 + seed * 10 + round(length * 2))), 0.012)


# Ivy -----------------------------------------------------------------------------------------------------------

IVY_CARD_STAND_IN = "Moss"


def ivy_stem(mesh, start_x, rng):
    """A woody stem wandering up the wall under the leaves."""
    point = Vector((start_x, -0.135, 0.02))
    while point.z < 2.75:
        following = point + Vector((rng.uniform(-0.09, 0.09), rng.uniform(-0.012, 0.012), rng.uniform(0.14, 0.24)))
        following.y = min(max(following.y, -0.16), -0.12)
        thickness = 0.022 * (1.0 - point.z / 3.6)
        mesh.beam(point, following, (thickness, thickness), "RotWood", up=(0, -1, 0))
        point = following


def build_ivy():
    rng = random.Random(64)
    mesh = Mesh()
    for start in (-0.18, 0.16):
        ivy_stem(mesh, start, rng)
    for i in range(46):
        z = 0.3 + i * 0.058
        x = 0.26 * math.sin(z * 2.4) + rng.uniform(-0.37, 0.37)
        anchor = Vector((x, rng.uniform(-0.21, -0.14), z))
        lean = rng.uniform(-0.75, 0.75)
        frame = Vector((lean, -0.04, 1)).normalized(), Vector((1, 0, -lean)).normalized()
        cell = ivy_atlas.TIP if i >= 42 else rng.choice(ivy_atlas.CELLS[:3])
        size = rng.uniform(0.4, 0.68) * (1.0 - 0.25 * z / 3.0)
        corners, uvs, _ = card_corners(anchor, frame, size, cell)
        mesh.poly_uv(corners, uvs, IVY_CARD_STAND_IN, (0, -1, 0))
    obj = mesh.to_object("Ivy")
    give_slot(obj, IVY_CARD_STAND_IN, "IvyLeaf")
    finish_object(obj, "Ivy")


def give_slot(obj, stand_in, slot):
    """Renames a slot to one the kit's material table lacks: its faces are built under `stand_in` first."""
    material = bpy.data.materials.get(slot) or bpy.data.materials.new(slot)
    obj.data.materials[obj.data.materials.find(stand_in)] = material


# Roof ----------------------------------------------------------------------------------------------------------

def roof_at(fidelity):
    """The half-fallen roof at a fidelity: its tiles (which get baked), rafters and chimney in one object."""
    state.begin(ROOF, fidelity)
    state.ruin_rng.seed(0)
    decay = HOUSE_1_RUIN.roof
    plan = SimpleNamespace(fallen_roof=fallen_roof_outline(ROOF, CHIMNEY, decay))
    tiles, timber = Mesh(), Mesh()
    build_ruined_roof(tiles, timber, plan, decay)
    build_ruined_chimney(timber, *CHIMNEY)
    bevel = BEVEL_WIDTH if fidelity.is_detailed else 0.0
    parts = [tiles.to_object("Tiles"), timber.to_object("Rafters", bevel=bevel)]
    name = "StartHouseRoof" + ("Detailed" if fidelity.is_detailed else "")
    return join(parts, parts[0], name)


def build_roof():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(ROOF, slot_colours(), weathering())
    detailed = roof_at(DETAILED)
    roof = roof_at(SLIM)
    bake(detailed, roof, (house_bake.BakeSpec(ROOF_SHEET, ROOF_SHEET_PIXELS, only_materials=ROOF_TILES),))
    finish_object(roof, "StartHouseRoof")


def fresh_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(ROOF)
    state.begin(ROOF, DETAILED)


BUILDS = {"walls": build_walls, "floor": build_floor, "stairs": build_stairs, "windows": build_windows,
          "trim": build_trim, "ivy": build_ivy, "roof": build_roof}


def chosen_builds():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--only" not in args:
        return list(BUILDS)
    names = args[args.index("--only") + 1:]
    unknown = [name for name in names if name not in BUILDS]
    if unknown:
        raise ValueError(f"Unknown build {unknown}; expected some of {list(BUILDS)}")
    return names


if __name__ == "__main__":
    for build_name in chosen_builds():
        fresh_scene()
        BUILDS[build_name]()
