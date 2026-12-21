"""Blender modules for the playable starter ruin. Local +Z is up and -Y faces the street."""
import math
import random
import sys
from pathlib import Path
from types import SimpleNamespace

import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parent))

from build_house_1_ruin import HOUSE_1_RUIN
from kit import state, ivy_atlas
from kit.ivy import card_corners
from kit.build import export, join
from kit.damage_plan import fallen_roof_outline
from kit.fidelity import DETAILED, SLIM
from kit.layout import HouseLayout
from kit.materials import make_materials
from kit.mesh import FRONT, Mesh, Side
from kit.openings import Opening
from kit.storey_trim import (build_rowlock_window, build_stone_window, build_string_course, build_wall_plinth)
from kit.ruined_masonry import build_frame_remnant, build_ruined_balcony
from kit.ruined_roof import build_ruined_chimney, build_ruined_roof
from kit.weeds import FERN, GRASS, WeedSpot, build_weeds

OUTPUT = Path("Assets/_Project/Art/Models/StartHouse")
ROOF = HouseLayout(18.0, 14.0, 0.0, roof_pitch=math.radians(27))
CHIMNEY = ((3.8, -1.6), (0.9, 0.75))
PANEL_WIDTH = 2.0
COURSE = 0.1
BRICK = 0.25
WALL_HEIGHT = 3.3  # the storey's 3.5 m less its 0.2 m floor: both floors' walls and the courses on them line up at 0.1 m
WALL_FACE = 0.1
GROUND_BASE = 0.05  # the ground-floor wall's foot sits 5 cm above the plinth's foot
UPPER_BASE = 3.55
SILL_SPAN = 0.9
GROUND_LINTEL_SPAN = 0.5
UPPER_LINTEL_SPAN = 1.0
DOOR_LINTEL_SPAN = 1.0  # door top 2.3 m to the 3.3 m wall top
WINDOW_WIDTH = 1.5
GROUND_WINDOW = (0.0, 1.7, 0.2)  # (bottom, height to the arch's spring, rise): 1.9 m tall, top at 2.8 m on the wall
UPPER_WINDOW = (0.0, 1.2, 0.2)  # 1.4 m tall, top at 2.3 m
BAND_BOTTOM = 3.30
MODULE_LENGTH = 2.0
MISSING_BRICK_SHARE = 0.03


def triangles(obj):
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = evaluated.to_mesh()
    count = sum(len(polygon.vertices) - 2 for polygon in mesh.polygons)
    evaluated.to_mesh_clear()
    return count


def save(name, mesh, bevel=0.005, children=()):
    obj = mesh.to_object(name, bevel=bevel, segments=1)
    slots = sorted({obj.data.materials[p.material_index].name for p in obj.data.polygons})
    print(f"MODEL {name}: {triangles(obj)} tris, {len(slots)} slots {slots}")
    export(obj, OUTPUT / (name + ".fbx"), children)


def roof():
    state.begin(ROOF, SLIM)
    decay = HOUSE_1_RUIN.roof
    plan = SimpleNamespace(fallen_roof=fallen_roof_outline(ROOF, CHIMNEY, decay))
    tiles, beams = Mesh(), Mesh()
    build_ruined_roof(tiles, beams, plan, decay)
    build_ruined_chimney(beams, *CHIMNEY)
    # The roof deck is already part of the kit. No intact ceiling below its missing half.
    obj = tiles.to_object("Tiles")
    combined = join([obj, beams.to_object("Rafters")], obj, "StartHouseRoof")
    print("Roof slots", sorted({combined.data.materials[p.material_index].name for p in combined.data.polygons}))
    export(combined, OUTPUT / "StartHouseRoof.fbx")


def window_frame():
    return Side(FRONT, (-WINDOW_WIDTH / 2, 0, 0), (1, 0, 0), (0, -1, 0), WINDOW_WIDTH)


def window(name, spec, dressing, key):
    side = window_frame()
    opening = Opening(WINDOW_WIDTH / 2, spec, WINDOW_WIDTH, "window")
    mesh = Mesh()
    dressing(mesh, side, opening)
    build_frame_remnant(mesh, side, opening, key)
    save(name, mesh, 0.009)


def balcony():
    mesh = Mesh()
    opening = Opening(WINDOW_WIDTH / 2, UPPER_WINDOW, WINDOW_WIDTH, "window")
    build_ruined_balcony(mesh, mesh, window_frame(), opening)
    save("Balcony", mesh)


def band(name, builder, seed):
    mesh = Mesh()
    builder(mesh, random.Random(seed), MODULE_LENGTH)
    save(name, mesh, 0.005)


def plaster(mesh, height, seed, edge):
    # Clip each patch to the chipped silhouette, leaving a continuous skin between torn edges.
    step = 0.05
    def point(i, j):
        x, z = i * step - 1, j * step
        turn = math.sin(i * 35 + j * 17 + seed)
        if 0 < i < 40:
            x += turn * 0.018
        if 0 < j < round(height / step):
            z += math.cos(53 * j + i) * 0.018
        return (x, 0.117 + turn * 0.002, z)

    for i in range(round(PANEL_WIDTH / step)):
        for j in range(round(height / step)):
            a, b = point(i, j), point(i + 1, j)
            if a[2] + 0.14 > min(edge(a[0]), edge(b[0])):
                continue
            field = noise.fractal(Vector((a[0], a[2], seed)), 1.0, 2.1, 4)
            if field > -0.11 + 0.15 * math.sin(seed):
                mesh.poly([a, b, point(i + 1, j + 1), point(i, j + 1)], "InsidePaint0", (0, 1, 0))


def wall(name, height, seed, loss, flat=False):
    """A brick panel `height` tall. A flat panel keeps an intact top and varies only in depth and missing bricks."""
    rng = random.Random(seed)
    mesh = Mesh()
    trough = rng.uniform(-0.75, 0.75)
    def edge(x):
        if flat:
            return height
        return height - loss * max(0, 1 - abs(x - trough) * 1.35) - 0.06 * math.sin(x * 13 + seed)

    for row in range(math.ceil(round(height / COURSE, 6))):
        x = -1.0
        bottom, top = row * COURSE, min((row + 1) * COURSE, height)
        while x < 1:
            width = min(1 - x, BRICK / 2 if row % 2 and x == -1 else BRICK)
            mid = x + width / 2
            crest = 0.0 if flat else rng.uniform(-0.075, 0.055)
            if top <= edge(mid) + crest:
                depth = rng.uniform(0.176, 0.215)
                if rng.random() < 0.09:
                    depth *= 0.65
                slot = rng.choice(("BrickBroken", "Brick", "Brick"))
                if not (flat and rng.random() < MISSING_BRICK_SHARE):
                    mesh.box((mid, 0, (bottom + top) / 2), (width - 0.006, depth, top - bottom - 0.006), slot)
                # Recessed mortar closes joints without bridging losses at the crest.
                mesh.box((mid, 0, (bottom + top) / 2), (width, 0.105, top - bottom - 0.002), "Mortar")
            x += width
    plaster(mesh, height, seed, edge)
    save(name, mesh, 0.004)


def ivy():
    rng = random.Random(64)
    mesh = Mesh()
    for i in range(32):
        z = 0.41 + i * 0.082
        x = 0.26 * math.sin(z * 2.4) + rng.uniform(-0.37, 0.37)
        anchor = Vector((x, rng.uniform(-0.21, -0.15), z))
        lean = rng.uniform(-0.55, 0.55)
        frame = Vector((lean, -0.04, 1)).normalized(), Vector((1, 0, -lean)).normalized()
        cell = ivy_atlas.TIP if i >= 29 else rng.choice(ivy_atlas.CELLS[:3])
        corners, uvs, _ = card_corners(anchor, frame, rng.uniform(0.52, 0.86), cell)
        mesh.poly_uv(corners, uvs, "Moss", (0, -1, 0))
    leaves = mesh.to_object("Ivy")
    leaves.data.materials.clear()
    leaves.data.materials.append(bpy.data.materials.new("IvyLeaf"))
    export(leaves, OUTPUT / "Ivy.fbx")


def debris():
    mesh = Mesh()
    rng = random.Random(17)
    spots = []
    for k in range(52):
        x, y = rng.uniform(-0.9, 0.9), rng.uniform(0.12, 0.68)
        size = rng.uniform(0.03, 0.14)
        mesh.beam((x, y, size / 3), (x + size, y + rng.uniform(-0.09, 0.09), size * rng.random()),
                  (size * 0.8, size * 0.65), rng.choice(("BrickBroken", "StoneGrime", "Mortar")))
        if k % 5 == 0:
            spots.append(WeedSpot((x, y, 0), GRASS if k % 3 else FERN, rng.uniform(0.5, 1), (k, 2)))
    mesh.beam((-0.9, 0.34, 0.06), (0.68, 0.22, 0.26), (0.12, 0.1), "RotWood")
    mesh.beam((0.7, 0.41, 0.04), (0.3, 0.16, 0.4), (0.14, 0.04), "Wood")
    save("Rubble", mesh, children=(build_weeds(spots),))


def floor(name, seed):
    mesh = Mesh()
    rng = random.Random(seed)
    for k in range(6):
        x = -1.43 + k * 0.57
        mesh.box((x, 0, -0.12), (0.115, 2.0, 0.16), "RotWood")
    damaged = rng.sample(range(12), 3)
    for row in range(12):
        y = (row - 5.5) / 6
        split = rng.uniform(-0.95, 0.95)
        for start, end in ((-1.5, split), (split, 1.5)):
            gap = rng.uniform(0.06, 0.23) if row in damaged else 0.008
            mesh.beam((start + 0.005, y, -0.024), (end - gap, y, rng.uniform(-0.036, -0.021)),
                      (0.157, 0.046), rng.choice(("RotWood", "RotWood", "Wood")))
    save(name, mesh)


def stairs():
    mesh = Mesh()
    for y in (-0.82, 0, 0.82):
        mesh.beam((-2.5, y, 0.04), (2.5, y, 3.42), (0.14, 0.21), "RotWood")
    for step in range(10):
        x, z = -2.25 + step * 0.5, (step + 1) * 0.35
        for offset in (-0.125, 0.125):
            mesh.box((x + offset, 0, z - 0.034), (0.24, 2.0, 0.068), "Wood")
        for y in (-0.82, 0, 0.82):
            mesh.box((x, y, z - 0.15), (0.29, 0.12, 0.18), "RotWood")
    save("Stairs", mesh)


def build_panels():
    wall("GroundPier", WALL_HEIGHT, 111, 0, flat=True)
    wall("GroundSpall", WALL_HEIGHT, 184, 0, flat=True)
    wall("GroundSill", SILL_SPAN, 141, 0, flat=True)
    wall("GroundLintel", GROUND_LINTEL_SPAN, 125, 0, flat=True)
    wall("GroundDoorLintel", DOOR_LINTEL_SPAN, 137, 0, flat=True)
    wall("Pier", WALL_HEIGHT, 11, 0.48)
    wall("Fracture", WALL_HEIGHT, 63, 0.79)
    wall("Spall", WALL_HEIGHT, 84, 0.36)
    wall("Breach", WALL_HEIGHT, 27, 1.85)
    wall("Lintel", UPPER_LINTEL_SPAN, 25, 0.3)
    wall("Sill", SILL_SPAN, 41, 0.12)
    wall("Cut", 0.6, 39, 0.24)


def build_trim():
    window("GroundWindow", GROUND_WINDOW, build_stone_window, (FRONT, 3))
    window("UpperWindow", UPPER_WINDOW, build_rowlock_window, (FRONT, 5))
    balcony()
    band("StringCourse", build_string_course, 301)
    band("Plinth", build_wall_plinth, 302)


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(ROOF)
    state.begin(ROOF, DETAILED)
    build_trim()
    build_panels()
    floor("Floorboards", 24)
    floor("WornBoards", 51)
    stairs()
    debris()
    ivy()
    roof()
