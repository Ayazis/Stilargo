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
from kit.floor_hole import HOLES as FLOOR_HOLES, HoledFloor, holed_floor_model
from kit.ivy import card_corners
from kit.layout import HouseLayout
from kit.materials import ROOF_TILES, make_materials
from kit.mesh import BEVEL_WIDTH, FRONT, Mesh, Side
from kit.mesh_audit import clean_for_export
from kit.openings import Opening
from kit.old_brickwork import COURSE, Bulge, SteppedCrack, fallen_top
from kit.old_floor import DARK_BOARD_SHARE, PLANK_METRES, Wear, floor_model
from kit.old_ridge import OldRidge
from kit.patches import Patch
from kit.room_wall import FACADE, WallSpec, build_wall, room_face
from kit.ruined_masonry import build_frame_remnant, build_ruined_balcony
from kit.ruined_roof import build_ruined_chimney, build_ruined_roof
from kit.storey_trim import StoneCourse, build_rowlock_window, build_stone_window, lay_course, ledge_moss, module_side
from kit.torn_plaster import BITE_STYLES, scraps, torn_sheet
from kit.wall_break import Bite, HoleOutline
from kit.wall_decay import BAD, QUIET, WORN, decay
from kit.wall_hole import HoleShape, WallHole

OUTPUT = Path("Assets/_Project/Art/Models/StartHouse")
ROOF = HouseLayout(18.0, 14.0, 0.0, roof_pitch=math.radians(27))
CHIMNEY = ((3.8, -1.6), (0.9, 0.75))
ROOF_SHEET = "StartHouseRoofBaked"
ROOF_SHEET_PIXELS = 4096
RIDGE_BEDDING = "Mortar"  # the ridge tiles' bed is baked with the tiles

WALL_HEIGHT = 3.3  # the storey's 3.5 m less its 0.2 m floor
CUT_HEIGHT = 0.6
SILL_HEIGHT = 0.9
GROUND_LINTEL_HEIGHT = 0.5
TALL_LINTEL_HEIGHT = 1.0
TRIM_LENGTHS = (2.0, 1.5, 1.0, 0.5)
DRIP_EMBED = 0.04

WINDOW_WIDTH = 1.5
GROUND_WINDOW = (0.0, 1.7, 0.2)  # (bottom, height to the arch's spring, rise): 1.9 m tall
UPPER_WINDOW = (0.0, 1.2, 0.2)  # 1.4 m tall


# The share of the top that moss grows on: cushions on it cover about a third of a fallen or cut wall's.
OPEN_TOP_MOSS, ROOFED_TOP_MOSS = 0.5, 0.16

# Each length comes in these variants.
VARIANTS = ((2.0, "ABC"), (1.5, "AB"), (1.0, "AB"), (0.5, "A"))
# Which ends of a wall its plaster sheet runs across, (-X, +X); a bare wall has no sheet.
WEARS = {"Held": (True, True), "Edge": (False, True), "Island": (False, False), "Bare": None}
BITE_OF_LETTER = {letter: BITE_STYLES[k % len(BITE_STYLES)] for k, letter in enumerate("ABCDE")}
FAMILY_SEEDS = {"Ground": 1000, "Upper": 2000, "Inner": 3000, "UpperRuin": 4000, "InnerRuin": 5000,
                "GroundHoled": 6000, "UpperHoled": 7000, "InnerHoled": 8000, "InnerHeldHoled": 9000,
                "InnerEdgeHoled": 10000}
CRACK_RISE = 0.95  # how far a crack runs on above a hole
SEEDS_PER_WEAR = 20

# Damage of the facade by variant, laid out on a 2 m wall and uneven: some badly hurt, some nearly quiet. Bulges are
# (x, height, half width, half height, metres out); losses of the outer brick layer and gaps where bricks have dropped
# out are (x, height, half width, half height).
BULGES = {"200A": ((-0.3, 1.55, 0.75, 0.95, 0.047),),
          "200B": ((0.3, 1.1, 0.85, 0.95, -0.066),),
          "200C": ((0.3, 2.15, 0.7, 0.8, 0.047), (-0.35, 0.95, 0.65, 0.75, -0.062)),
          "150A": ((0.0, 2.0, 0.6, 0.8, 0.035),),
          "150B": ((-0.1, 1.2, 0.65, 0.9, -0.06),),
          "100A": ((0.0, 1.6, 0.45, 0.9, 0.04),)}
LAYER_LOSSES = {"200A": ((0.35, 2.35, 0.38, 0.3),),
                "200B": ((-0.3, 1.9, 0.6, 0.5), (0.2, 1.35, 0.42, 0.42), (-0.45, 0.45, 0.32, 0.34)),
                "200C": ((-0.35, 2.55, 0.5, 0.38), (0.3, 0.55, 0.42, 0.34)),
                "150B": ((0.1, 0.8, 0.6, 0.52), (-0.25, 2.5, 0.3, 0.26)),
                "100A": ((0.0, 2.2, 0.36, 0.55),)}
GAPS = {"200A": ((0.45, 0.85, 0.32, 0.25), (-0.5, 2.5, 0.2, 0.16)),
        "200B": ((0.45, 0.65, 0.4, 0.32), (0.5, 2.5, 0.3, 0.24)),
        "200C": ((0.38, 1.5, 0.4, 0.48), (-0.45, 0.4, 0.34, 0.24)),
        "150B": ((-0.2, 2.1, 0.42, 0.34), (0.3, 1.5, 0.26, 0.24)),
        "100A": ((0.05, 0.85, 0.28, 0.3),),
        "050A": ((0.0, 1.9, 0.12, 0.34),)}
# The variants a stepped crack runs through; where it runs differs from model to model.
CRACKED_VARIANTS = ("200A", "200C", "150B")
CRACK_REACH = 0.5  # how far from the middle of a 2 m wall one starts
CRACK_LEAN = (0.25, 0.5)
CRACK_FROM_FOOT, CRACK_FROM_TOP = (1.3, 2.3), (1.1, 2.0)

# The holes through the holed walls, by variant: (x, height, half width, half height).
HOLES = {"200A": HoleShape(-0.15, 1.45, 0.45, 0.62), "200B": HoleShape(0.22, 1.2, 0.41, 0.48),
         "200C": HoleShape(-0.02, 1.68, 0.5, 0.68), "150A": HoleShape(0.06, 1.45, 0.37, 0.56),
         "150B": HoleShape(-0.08, 1.25, 0.43, 0.5), "100A": HoleShape(0.0, 1.5, 0.27, 0.46)}

# The inner walls with a hole: which ends their plaster is held at, and each variant's own break: a hole right through,
# or a bite out of the top. (x, height above the floor) corners and (share of the width, depth below the top) profiles.
TALL = HoleOutline(((-0.24, 0.72), (0.18, 0.76), (0.29, 1.15), (0.21, 1.7), (0.32, 1.95), (0.06, 2.14), (-0.17, 2.0),
                    (-0.3, 1.5), (-0.18, 1.2)))
WIDE = HoleOutline(((-0.5, 0.98), (-0.14, 0.86), (0.53, 0.9), (0.55, 1.14), (0.33, 1.44), (-0.04, 1.36),
                    (-0.24, 1.52), (-0.53, 1.32)))
SLANT = HoleOutline(((-0.53, 0.72), (-0.17, 0.74), (0.07, 1.25), (0.34, 1.6), (0.51, 2.05), (0.2, 2.1), (-0.07, 1.72),
                     (-0.32, 1.36)), cracks=((-0.68, 0.1, 0.78, 0.45), (0.39, 2.1, 3.0, 0.5)))
TENT = HoleOutline(((-0.5, 0.66), (0.46, 0.66), (0.38, 0.95), (0.13, 1.35), (0.11, 1.9), (-0.08, 1.84), (-0.15, 1.34),
                    (-0.46, 0.94)), cracks=((0.0, 1.95, 2.7, -0.3),))
ELL = HoleOutline(((-0.46, 0.92), (0.44, 0.88), (0.48, 1.3), (0.4, 2.1), (0.1, 2.16), (0.04, 1.46), (-0.46, 1.38)),
                  cracks=((-0.45, 0.2, 0.9, 0.2),))
NOTCH = Bite(0.1, 0.95, ((0.0, 0.35), (0.3, 0.9), (0.58, 1.55), (0.75, 1.05), (1.0, 0.35)))
SLOPE = Bite(-0.05, 1.4, ((0.0, 0.8), (0.45, 0.85), (1.0, 1.55)))
STEP = Bite(0.15, 1.2, ((0.0, 1.45), (0.45, 1.35), (0.55, 0.8), (1.0, 0.85)))
TEETH = Bite(0.0, 1.35, ((0.0, 0.8), (0.2, 1.45), (0.45, 0.4), (0.72, 1.15), (1.0, 0.45)))
DEEP = Bite(-0.25, 0.75, ((0.0, 1.3), (0.5, 1.6), (1.0, 1.4)))
INNER_BREAKS = {
    "InnerHoled": ("Island", {"200A": TALL, "200B": NOTCH, "200C": WIDE, "200D": SLOPE, "200E": SLANT,
                              "150A": TENT, "150B": STEP, "100A": TALL}),
    "InnerHeldHoled": ("Held", {"200A": WIDE, "200B": STEP, "200C": SLANT, "200D": TEETH,
                                "150A": replace(TALL, mirrored=True), "150B": replace(NOTCH, mirrored=True),
                                "100A": ELL}),
    "InnerEdgeHoled": ("Edge", {"200A": replace(SLANT, mirrored=True), "200B": replace(SLOPE, mirrored=True),
                                "200C": TENT, "200D": DEEP, "150A": ELL, "150B": replace(TEETH, mirrored=True),
                                "100A": replace(TENT, mirrored=True)}),
}
BITE_CRACK_LENGTH, BITE_CRACK_LEAN = 0.75, 0.35
# How badly each variant of a whole inner wall is hurt, in the order of variants(); each wear starts one further on.
BADNESS = (BAD, QUIET, WORN, WORN, BAD, QUIET, WORN, QUIET)

# The fallen walls' tops by variant: (share of the length, courses standing).
RUIN_PROFILES = {"200A": ((0, 30), (0.22, 32), (0.42, 26), (0.6, 25), (0.8, 29), (1, 30)),
                 "200B": ((0, 30), (0.25, 28), (0.5, 31), (0.68, 26), (0.85, 27), (1, 30)),
                 "200C": ((0, 30), (0.2, 31), (0.33, 22), (0.43, 15), (0.63, 15), (0.74, 22), (0.85, 30), (1, 30)),
                 "150A": ((0, 30), (0.22, 27), (0.36, 15), (0.64, 15), (0.76, 24), (1, 30)),
                 "150B": ((0, 30), (0.35, 31), (0.62, 27), (1, 30)),
                 "100A": ((0, 30), (0.5, 26), (1, 30)),
                 "100B": ((0, 30), (0.5, 32), (1, 30)),
                 "050A": ((0, 30), (1, 30))}
RUIN_END_COURSES, RUIN_COURSE_LIMITS = 30, (24, 32)
NOTCHED_RUINS, NOTCH_COURSE_LIMITS = ("200C", "150A"), (15, 32)  # a deep notch, down to about 1.6 m
NOTCH_PLASTER_CEILING = 1.4
RUINS_WITH_PLASTER = ("200B", "150B")
RUIN_PLASTER_CEILING = 2.25
# The fallen lintels and headers, in courses above their foot: they stand at 3.0 m at both ends, as the ruins do.
RUIN_LINTEL_PROFILE = ((0, 7), (0.3, 9), (0.55, 6), (0.75, 6), (1, 7))
RUIN_LINTEL_END_COURSES, RUIN_LINTEL_LIMITS = 7, (6, 9)


def scaled(length):
    """How much damage laid out on a 2 m wall is drawn in for a shorter one."""
    return min(length / 2.0, 1.0)


def stepped_cracks(length, variant, rng):
    """One crack for the cracked variants, up from the foot or down from the top."""
    if variant not in CRACKED_VARIANTS:
        return ()
    low, high = 0.0, rng.uniform(*CRACK_FROM_FOOT)
    if rng.random() < 0.6:
        low, high = rng.uniform(*CRACK_FROM_TOP), WALL_HEIGHT
    lean = rng.choice((-1.0, 1.0)) * rng.uniform(*CRACK_LEAN)
    return (SteppedCrack(rng.uniform(-CRACK_REACH, CRACK_REACH) * scaled(length), low, high, lean),)


def variant_of(length, letter):
    return f"{round(length * 100):03d}{letter}"


def facade_damage(length, letter, seed):
    rng = random.Random(seed)
    share, mirror = scaled(length), rng.choice((-1.0, 1.0))
    variant = variant_of(length, letter)

    def patches(table):
        return tuple(Patch(mirror * x * share, z, rx * share, rz) for x, z, rx, rz in table.get(variant, ()))

    return {"bulges": tuple(Bulge(mirror * x * share, z, rx * share, rz, depth)
                            for x, z, rx, rz, depth in BULGES.get(variant, ())),
            "losses": patches(LAYER_LOSSES), "gaps": patches(GAPS),
            "cracks": stepped_cracks(length, variant, rng)}


def name_of(model, length):
    return f"{model}_{round(length * 100):03d}"


def variants():
    for length, letters in VARIANTS:
        for letter in letters:
            yield length, letter


def sheet_for(wear, length, letter, seed):
    """What a face of this wear keeps of its plaster."""
    rng = random.Random(seed)
    if WEARS[wear] is None:
        return scraps(length, rng)
    return torn_sheet(length, WEARS[wear], BITE_OF_LETTER[letter], rng)


def storey_faces(family, wear, length, letter, seed):
    """The (front, back) of a whole-height wall."""
    back = room_face("RoomPaintBack", sheet_for(wear, length, letter, seed * 2 + 1))
    if family != "Inner":
        return FACADE, back
    return room_face("RoomPaintFront", sheet_for(wear, length, letter, seed * 2)), back


def inner_decay(length, badness, seed, cracks):
    """The WallSpec features of an inner wall's two faces after a century: what kit.wall_decay gives, and its cracks."""
    damage = decay(length, WALL_HEIGHT, badness, seed)
    if badness == BAD and not cracks:
        cracks = stepped_cracks(length, CRACKED_VARIANTS[0], random.Random(seed * 3))
    front = damage.front
    return {"bulges": front.bulges, "losses": front.losses, "gaps": front.gaps, "back_damage": damage.back,
            "breaks": damage.breaks, "top": damage.top, "closed_above": damage.closed_above, "cracks": cracks}


def storey_walls(families=("Ground", "Upper", "Inner")):
    for family in families:
        for wear_index, wear in enumerate(WEARS):
            for index, (length, letter) in enumerate(variants()):
                seed = FAMILY_SEEDS[family] + wear_index * SEEDS_PER_WEAR + index
                damage = facade_damage(length, letter, seed)
                if family == "Inner":
                    damage = inner_decay(length, BADNESS[(index + wear_index) % len(BADNESS)], seed, damage["cracks"])
                front, back = storey_faces(family, wear, length, letter, seed)
                yield (name_of(family + wear, length) + letter,
                       WallSpec(length, WALL_HEIGHT, front, back, seed, moss=ROOFED_TOP_MOSS, **damage))


def ruin_face(paint, length, variant, seed):
    """Bare brick, but for the two variants that still hold a sheet between their open ends."""
    rng = random.Random(seed)
    if variant not in RUINS_WITH_PLASTER:
        ceiling = NOTCH_PLASTER_CEILING if variant in NOTCHED_RUINS else RUIN_PLASTER_CEILING
        return room_face(paint, scraps(length, rng, ceiling))
    return room_face(paint, torn_sheet(length, (False, False), BITE_STYLES[0], rng, RUIN_PLASTER_CEILING))


def ruin_walls():
    for family in ("UpperRuin", "InnerRuin"):
        for index, (length, letter) in enumerate(variants()):
            seed = FAMILY_SEEDS[family] + index
            variant = variant_of(length, letter)
            limits = NOTCH_COURSE_LIMITS if variant in NOTCHED_RUINS else RUIN_COURSE_LIMITS
            top = fallen_top(RUIN_PROFILES[variant], length, seed, RUIN_END_COURSES, limits)
            back = ruin_face("RoomPaintBack", length, variant, seed * 2 + 1)
            damage = facade_damage(length, letter, seed)
            front = FACADE
            if family == "InnerRuin":
                front = ruin_face("RoomPaintFront", length, variant, seed * 2)
                damage = {"cracks": damage["cracks"]}
            yield (name_of(family, length) + letter,
                   WallSpec(length, WALL_HEIGHT, front, back, seed, top=top, moss=OPEN_TOP_MOSS, **damage))


def holed_walls():
    """Outer walls with a hole right through them, both ends open, the plaster torn back round it."""
    for family in ("GroundHoled", "UpperHoled"):
        holed = [(length, letter) for length, letter in variants() if variant_of(length, letter) in HOLES]
        for index, (length, letter) in enumerate(holed):
            seed = FAMILY_SEEDS[family] + index
            shape = HOLES[variant_of(length, letter)]
            back = room_face("RoomPaintBack", torn_sheet(length, (False, False), BITE_OF_LETTER[letter],
                                                         random.Random(seed * 2 + 1)))
            yield (name_of(family, length) + letter,
                   WallSpec(length, WALL_HEIGHT, FACADE, back, seed, moss=ROOFED_TOP_MOSS, hole=shape,
                            cracks=(running_off(shape, length, seed),)))


def break_features(shape, length, seed):
    """The WallSpec features of an inner wall broken by a hole outline or a bite."""
    if isinstance(shape, Bite):
        top, bare = shape.cut(length, WALL_HEIGHT, seed)
        floor = min(top.front) * COURSE
        lean = random.Random(seed).choice((-BITE_CRACK_LEAN, BITE_CRACK_LEAN))
        crack = SteppedCrack(shape.x * scaled(length), floor - BITE_CRACK_LENGTH, floor - COURSE, lean)
        return {"top": top, "breaks": bare, "closed_above": min(*top.front, *top.back) - 1, "cracks": (crack,)}
    return {"hole": shape, "cracks": shape.stepped_cracks(length)}


def inner_holed_walls():
    """Inner walls broken open, each variant its own way."""
    for family, (wear, breaks) in INNER_BREAKS.items():
        for index, (variant, shape) in enumerate(breaks.items()):
            length, letter = int(variant[:-1]) / 100, variant[-1]
            seed = FAMILY_SEEDS[family] + index
            sheets = [torn_sheet(length, WEARS[wear], BITE_OF_LETTER[letter], random.Random(seed * 2 + k))
                      for k in (0, 1)]
            front, back = room_face("RoomPaintFront", sheets[0]), room_face("RoomPaintBack", sheets[1])
            yield (name_of(family, length) + letter,
                   WallSpec(length, WALL_HEIGHT, front, back, seed, moss=ROOFED_TOP_MOSS,
                            **break_features(shape, length, seed)))


def running_off(shape, length, seed):
    """A crack from the hole's upper corner on up the wall."""
    x, z, lean = WallHole(shape, length, seed).crack_start()
    return SteppedCrack(x, z, min(z + CRACK_RISE, WALL_HEIGHT), lean)


def opening_walls():
    """The walls under windows and over windows and doors: bare on both sides."""
    outside, inside = (FACADE, room_face("RoomPaintBack")), (room_face("RoomPaintFront"), room_face("RoomPaintBack"))

    def over(height, faces, seed, **features):
        return WallSpec(1.5, height, *faces, seed, base=WALL_HEIGHT - height, has_timber=True,
                        **{"moss": ROOFED_TOP_MOSS, **features})

    def fallen_over(faces, seed):
        return over(TALL_LINTEL_HEIGHT, faces, seed, top=fallen(seed), moss=OPEN_TOP_MOSS)

    def fallen(seed):
        return fallen_top(RUIN_LINTEL_PROFILE, 1.5, seed, RUIN_LINTEL_END_COURSES, RUIN_LINTEL_LIMITS)

    yield "GroundSill_150", WallSpec(1.5, SILL_HEIGHT, *outside, 61)
    yield "Sill_150", WallSpec(1.5, SILL_HEIGHT, *outside, 62)
    yield "GroundLintel_150", over(GROUND_LINTEL_HEIGHT, outside, 63)
    yield "GroundDoorLintel_150", over(TALL_LINTEL_HEIGHT, outside, 64)
    yield "Lintel_150", over(TALL_LINTEL_HEIGHT, outside, 65)
    yield "RuinLintel_150", fallen_over(outside, 66)
    yield "InnerHeader_150", over(TALL_LINTEL_HEIGHT, inside, 67)
    yield "InnerRuinHeader_150", fallen_over(inside, 68)


def cut_walls():
    for length, seed in ((2.0, 71), (1.5, 72), (1.0, 73), (0.5, 74)):
        yield name_of("Cut", length), WallSpec(length, CUT_HEIGHT, FACADE, room_face("RoomPaintBack"), seed,
                                               moss=OPEN_TOP_MOSS)


def wall_models():
    for models in (storey_walls(), holed_walls(), inner_holed_walls(), ruin_walls(), opening_walls(), cut_walls()):
        yield from models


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
    clean_for_export(obj)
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


def build_walls(models=None):
    for name, spec in models or wall_models():
        mesh, shares = build_wall(spec)
        obj = mesh.to_object(name)
        box_uvs(obj, spec.base)
        print(f"SKIN {name}: front {shares[0]:.0%}, back {shares[1]:.0%}")
        finish_object(obj, name)


# Floor ---------------------------------------------------------------------------------------------------------

# (kind, which ends are staggered, the B variant's lost pieces and broken ends). The middle models repeat across every
# floor, so their losses stay small; the holes are at the walls.
FLOOR_KINDS = (("Start", (False, True), (1, 0)), ("Middle", (True, True), (0, 1)), ("Finish", (True, False), (1, 1)),
               ("Single", (False, False), (1, 1)))
# C has nicks out of its boards' edges, D is nearly undamaged.
NICKED = ((0, 1), Wear(lifted=1, split=2, butted=2, nicks=3))
SOUND = ((0, 0), Wear(lifted=0, split=1, butted=3))


def floor_variants(k, losses):
    """{letter: (seed, lost pieces and broken ends, wear)} of one kind of floor."""
    return {"A": (200 + k * 2, (0, 0), Wear()), "B": (201 + k * 2, losses, Wear()),
            "C": (220 + k, *NICKED), "D": (230 + k, *SOUND)}


def build_floor(letters="ABCD"):
    for k, (kind, staggered, losses) in enumerate(FLOOR_KINDS):
        for letter, (seed, lost, wear) in floor_variants(k, losses).items():
            if letter in letters:
                name = f"Floor{kind}{letter}"
                obj = floor_model(staggered, seed, lost, wear).to_object(name)
                finish_object(obj, name)


def build_floor_holes():
    """The floors with a hole right through them."""
    for k, (kind, staggered, _) in enumerate(FLOOR_KINDS):
        for hole in FLOOR_HOLES:
            name = f"Floor{kind}Hole{hole}"
            obj = holed_floor_model(HoledFloor(staggered, hole, 300 + k * 10 + hole)).to_object(name)
            keep_board_uvs(obj)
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
    stonework, joinery = Mesh(), Mesh()
    rng = random.Random(key[1])
    dressing(stonework, side, opening, random.Random(key[1] * 31))
    build_frame_remnant(joinery, side, opening, key)
    inner_sill(joinery, rng)
    window_leftovers(joinery, spec[1], rng)
    # The stones carry their own rounding; only the old woodwork is bevelled.
    parts = [stonework.to_object(name), joinery.to_object(name + "Joinery", bevel=0.008, segments=1)]
    obj = join(parts, parts[0], name)
    box_uvs(obj)
    finish_object(obj, name)


def build_windows():
    state.begin(ROOF, DETAILED)
    window("GroundWindow", GROUND_WINDOW, build_stone_window, (FRONT, 3))
    window("UpperWindow", UPPER_WINDOW, build_rowlock_window, (FRONT, 5))


def build_balcony():
    state.begin(ROOF, DETAILED)
    mesh = Mesh()
    build_ruined_balcony(mesh, mesh, window_frame_side(), Opening(WINDOW_WIDTH / 2, UPPER_WINDOW, WINDOW_WIDTH, "window"))
    save("Balcony", mesh, 0.005)


def string_course(length, rng):
    mesh = Mesh()
    side = module_side(length)
    side.box(mesh, length / 2, 0.022, (0.04 - DRIP_EMBED) / 2, (length, 0.044, 0.04 + DRIP_EMBED), "StoneDark")
    lay_course(mesh, length, StoneCourse((0.04, 0.32), 0.07, 0.2), rng)
    ledge_moss(mesh, length, (0.31, 0.07), rng)
    return mesh


def plinth(length, rng):
    mesh = Mesh()
    lay_course(mesh, length, StoneCourse((0.0, 0.3), 0.09, 0.17, "StoneDark"), rng)
    lay_course(mesh, length, StoneCourse((0.3, 0.6), 0.08, 0.23), rng)
    ledge_moss(mesh, length, (0.586, 0.08), rng)
    return mesh


def build_trim():
    state.begin(ROOF, DETAILED)
    for seed, (name, builder) in enumerate((("StringCourse", string_course), ("Plinth", plinth))):
        for length in TRIM_LENGTHS:
            model = f"{name}_{round(length * 100):03d}"
            save(model, builder(length, random.Random(300 + seed * 10 + round(length * 2))))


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
    roof_decay = HOUSE_1_RUIN.roof
    plan = SimpleNamespace(fallen_roof=fallen_roof_outline(ROOF, CHIMNEY, roof_decay))
    tiles, timber = Mesh(), Mesh()
    build_ruined_roof(tiles, timber, plan, roof_decay, OldRidge().lay)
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
    baked = (*ROOF_TILES, RIDGE_BEDDING)
    bake(detailed, roof, (house_bake.BakeSpec(ROOF_SHEET, ROOF_SHEET_PIXELS, only_materials=baked),))
    finish_object(roof, "StartHouseRoof")


def fresh_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(ROOF)
    state.begin(ROOF, DETAILED)


BUILDS = {"walls": build_walls, "floor": build_floor, "floor_holes": build_floor_holes, "stairs": build_stairs,
          "windows": build_windows,
          "balcony": build_balcony,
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
