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
from kit.masonry import build_surround
from kit.materials import make_materials
from kit.mesh import FRONT, Mesh, Side
from kit.openings import Opening
from kit.ruined_masonry import build_frame_remnant, build_ruined_balcony
from kit.ruined_roof import build_ruined_chimney, build_ruined_roof
from kit.weeds import FERN, GRASS, WeedSpot, build_weeds

OUTPUT = Path("Assets/_Project/Art/Models/StartHouse")
ROOF = HouseLayout(18.0, 14.0, 0.0, roof_pitch=math.radians(27))
CHIMNEY = ((3.8, -1.6), (0.9, 0.75))
PANEL_WIDTH = 2.0
COURSE = 0.1
BRICK = 0.25


def save(name, mesh, bevel=0.005, children=()):
    obj = mesh.to_object(name, bevel=bevel, segments=1)
    print(name, sorted({obj.data.materials[p.material_index].name for p in obj.data.polygons}))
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


def window():
    side = Side(FRONT, (-0.75, 0, 0), (1, 0, 0), (0, -1, 0), 1.5)
    opening = Opening(0.75, (0.0, 1.1, 0.2), 1.5, "window")
    stone = Mesh()
    build_surround(stone, side, opening)
    build_frame_remnant(stone, side, opening, (FRONT, 3))
    arc = opening.arc(opening.radius, 8)
    for (a, low, _), (b, high, _) in zip(arc, arc[1:]):
        side.block(stone, [(a, low), (b, high), (b, 1.31), (a, 1.31)], -0.19, 0.0, "Brick")
    save("StartHouseWindow", stone, 0.009)
    balcony = Mesh()
    build_ruined_balcony(balcony, balcony, side, opening)
    save("Balcony", balcony)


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


def wall(name, height, seed, loss):
    rng = random.Random(seed)
    mesh = Mesh()
    trough = rng.uniform(-0.75, 0.75)
    def edge(x):
        return height - loss * max(0, 1 - abs(x - trough) * 1.35) - 0.06 * math.sin(x * 13 + seed)

    for row in range(round(height / COURSE)):
        x = -1.0
        while x < 1:
            width = min(1 - x, BRICK / 2 if row % 2 and x == -1 else BRICK)
            mid = x + width / 2
            top = (row + 1) * COURSE
            if top <= edge(mid) + rng.uniform(-0.075, 0.055):
                depth = rng.uniform(0.176, 0.215)
                if rng.random() < 0.09:
                    depth *= 0.65
                slot = rng.choice(("BrickBroken", "Brick", "Brick"))
                mesh.box((mid, 0, top - COURSE / 2), (width - 0.006, depth, COURSE - 0.006), slot)
                # Recessed mortar closes joints without bridging losses at the crest.
                mesh.box((mid, 0, top - COURSE / 2), (width, 0.105, COURSE - 0.002), "Mortar")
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


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(ROOF)
    state.begin(ROOF, DETAILED)
    window()
    wall("Pier", 3.5, 11, 0.48)
    wall("Fracture", 3.5, 63, 0.79)
    wall("Spall", 3.5, 84, 0.36)
    wall("Lintel", 1.0, 25, 0.3)
    wall("Breach", 3.5, 27, 1.85)
    wall("Sill", 1.0, 41, 0.12)
    wall("Cut", 0.6, 39, 0.24)
    floor("Floorboards", 24)
    floor("WornBoards", 51)
    stairs()
    debris()
    ivy()
    roof()
