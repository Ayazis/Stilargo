"""Judging climber patches: each on a plain house with two windows for scale, and how much of its rectangle it covers."""
import math
from dataclasses import dataclass
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

from kit import climber_cards
from kit.build import render_view, setup_render_scene
from kit.foliage_cards import ALPHA_CLIP, read_alpha
from kit.ivy_mass import THRESHOLD

PLASTER = (0.36, 0.3, 0.22)
GLASS = (0.015, 0.02, 0.028)
FRAME = (0.55, 0.53, 0.48)
GROUND = (0.09, 0.085, 0.08)
TILE = (0.26, 0.085, 0.045)
WINDOW = (1.0, 1.4)
GLASS_CLEARANCE = 0.4
ABOVE_PITCH = 55.0
STREET_EYE = 1.7
STREET_YAW = 28.0
CELL = (300, 380)
HOUSE_SIZE = (800, 800)
GAME_SIZE = (800, 500)
GAME_DISTANCE = 45.0
HOUSE_LEFT, HOUSE_RIGHT, HOUSE_EAVES = -6.2, 6.6, 6.6
HOUSE_WINDOWS = (-5.35, 0.45, 3.8)
SAMPLES = 24
ENTRIES_PER_ROW = 2
VIEWS = ("near", "far", "street")
DIVIDER = 4
COVER_METRES = 0.025


def surface_colour(name, colour):
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.85
    return material


def slab(corners, material):
    data = bpy.data.meshes.new("set")
    data.from_pydata([Vector(c) for c in corners], [], [list(range(len(corners)))])
    data.materials.append(material)
    obj = bpy.data.objects.new("set", data)
    bpy.context.collection.objects.link(obj)
    return obj


def front(along, up, out):
    return Vector((along, -out, up))


def side(along, up, out):
    return Vector((out, along, up))


def wall(place, start, end, height):
    return slab([place(along, up, 0.0) for along, up in ((start, 0), (end, 0), (end, height), (start, height))],
                surface_colour("Plaster", PLASTER))


def window(centre, sill, place):
    """A window on a wall; place maps (along, up, out) to the model."""
    width, height = WINDOW
    pane = lambda grow, out, material: slab(
        [place(centre + s * (width / 2 + grow), sill + h, out)
         for s, h in ((-1, -grow), (1, -grow), (1, height + grow), (-1, height + grow))], material)
    return [pane(0.09, 0.004, surface_colour("Frame", FRAME)), pane(0.0, 0.008, surface_colour("Glass", GLASS))]


def ground():
    return slab(((-30, -30, -0.005), (30, -30, -0.005), (30, 30, -0.005), (-30, 30, -0.005)),
                surface_colour("Ground", GROUND))


def roof(x0, x1, eave, pitch_degrees, run):
    pitch = math.radians(pitch_degrees)
    up = Vector((0.0, math.cos(pitch), math.sin(pitch)))
    foot = Vector((0.0, 0.0, eave - 0.02))
    strip = lambda start, length, material: slab(
        (start + Vector((x0, 0, 0)), start + Vector((x1, 0, 0)), start + up * length + Vector((x1, 0, 0)),
         start + up * length + Vector((x0, 0, 0))), material)
    parts = [strip(foot, run, surface_colour("Tile", TILE))]
    course = 0.33
    shade = surface_colour("TileShade", tuple(c * 0.4 for c in TILE))
    parts += [strip(foot + up * (k * course) + Vector((0, -0.006, 0.01)), 0.05, shade) for k in range(int(run / course))]
    return parts


@dataclass
class Stage:
    """The house a patch is shown on: the set's objects, where the patch's origin goes, and what the cameras look at."""

    parts: list
    origin: Vector
    target: Vector
    distance: float
    yaw: float = 0.0


def wall_stage(rect):
    """A flat wall with a window either side, clear of the patch."""
    half = max(rect.u1, -rect.u0)
    height = rect.v1 - rect.v0
    beside = half + GLASS_CLEARANCE + WINDOW[0] / 2
    edge = beside + 1.2
    parts = [ground(), wall(front, -edge, edge, max(height + 0.8, 4.0))]
    for x in (-beside, beside):
        parts += window(x, 1.0, front)
    return Stage(parts, Vector((0, 0, 0)), Vector((0, 0, height * 0.45)), max(height * 1.75, edge * 2.3))


def eave_stage():
    eave = 5.5
    parts = [ground(), wall(front, -3.2, 3.2, eave)] + roof(-3.2, 3.2, eave + 0.02, 30.0, 2.0)
    for x in (-1.1, 1.1):
        parts += window(x, 1.9, front)
    return Stage(parts, Vector((0, 0, eave)), Vector((0, 0, eave - 1.4)), 10.0)


def roof_stage():
    eave = 3.6
    parts = [ground(), wall(front, -2.6, 2.6, eave)] + roof(-2.6, 2.6, eave, 30.0, 3.6)
    for x in (-1.3, 1.3):
        parts += window(x, 1.2, front)
    return Stage(parts, Vector((0, 0, eave)), Vector((0, 0.7, eave + 0.2)), 9.0)


def corner_stage():
    height = 8.0
    parts = [ground(), wall(front, -4.0, 0.0, height), wall(side, 0.0, 4.0, height)]
    parts += window(-2.6, 1.0, front) + window(2.6, 3.9, side)
    return Stage(parts, Vector((0, 0, 0)), Vector((0, 0, 3.2)), 13.0, yaw=45.0)


def house_stage():
    """A two-storey house front with its windows where the demo's patches leave them clear, and its right side wall."""
    height = HOUSE_EAVES
    parts = [ground(), wall(front, HOUSE_LEFT, HOUSE_RIGHT, height),
             wall(lambda along, up, out: side(along, up, out + HOUSE_RIGHT), 0.0, 4.0, height)]
    parts += roof(HOUSE_LEFT, HOUSE_RIGHT, height, 30.0, 3.4)
    for x in HOUSE_WINDOWS:
        parts += window(x, 0.9, front) + window(x, 3.3, front)
    return Stage(parts, Vector((0, 0, 0)), Vector((0.3, 0.3, 3.3)), 17.0)


def render_house(folder, placed):
    """One image from above and one from the street of patch copies placed on a house front (placed: ((shell, cards),
    origin) pairs); returns nothing, the images are house_above and house_street."""
    stage = house_stage()
    copies = []
    for (shell, cards), origin in placed:
        shell_copy, cards_copy = shell.copy(), cards.copy()
        for obj in (shell_copy, cards_copy):
            bpy.context.collection.objects.link(obj)
            obj.hide_render = False
        cards_copy.parent = shell_copy
        cards_copy.matrix_parent_inverse.identity()
        shell_copy.location = origin
        copies.append((shell_copy, cards_copy))
    above = camera_spot(stage.target, stage.distance * 1.1, ABOVE_PITCH, 18.0)
    render_view(folder, "house_above", above, stage.target, size=HOUSE_SIZE)
    eye = Vector((stage.target.x, stage.target.y, STREET_EYE))
    street = camera_spot(eye, stage.distance, 0.0, 24.0)
    render_view(folder, "house_street", street, stage.target, size=HOUSE_SIZE)
    render_checks(folder, stage, copies)


def render_checks(folder, stage, copies):
    """The house as the game camera sees it from GAME_DISTANCE with and without the cards, and a close look at the foot."""
    game = camera_spot(stage.target, GAME_DISTANCE, ABOVE_PITCH, 18.0)
    render_view(folder, "game_near", game, stage.target, size=GAME_SIZE)
    for _, cards in copies:
        cards.hide_render = True
    render_view(folder, "game_far", game, stage.target, size=GAME_SIZE)
    for _, cards in copies:
        cards.hide_render = False
    foot = Vector((-2.45, 0.0, 0.9))
    render_view(folder, "close", camera_spot(foot, 4.2, 8.0, 32.0), foot, size=HOUSE_SIZE)
    folder = Path(folder).resolve()
    above, street, close = (load_pixels(folder / f"{name}.png") for name in ("house_above", "house_street", "close"))
    save_pixels(folder / "house.png", np.concatenate([above, street, close], axis=1))
    near, far = (load_pixels(folder / f"{name}.png") for name in ("game_near", "game_far"))
    save_pixels(folder / "game.png", np.concatenate([near, far], axis=1))


def covered_share(coverage, leaves):
    """The share of the patch's rectangle hidden seen square on: by the shell alone, and with the cards' leaves."""
    rect = coverage.rect
    us = np.arange(rect.u0, rect.u1, COVER_METRES) + COVER_METRES / 2
    vs = np.arange(rect.v0, rect.v1, COVER_METRES) + COVER_METRES / 2
    grid = np.meshgrid(us, vs)
    covered = np.array([[coverage.at(u, v) >= THRESHOLD for u in us] for v in vs])
    shell = covered.mean()
    alpha = read_alpha(climber_cards.texture(climber_cards.ATLAS, "albedo").resolve())
    for leaf in leaves:
        rows = climber_cards.fit_inside(leaf.rows(), rect)
        for low, high in zip(rows, rows[1:]):
            for triangle in ((low[0], low[1], high[1]), (low[0], high[1], high[0])):
                stamp(covered, grid, triangle, alpha)
    return shell, covered.mean()


def stamp(covered, grid, triangle, alpha):
    """Marks the grid points a card triangle's leaves hide."""
    grid_u, grid_v = grid
    (a, uva, _), (b, uvb, _), (c, uvc, _) = triangle
    area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(area) < 1e-9:
        return
    wb = ((grid_u - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (grid_v - a[1])) / area
    wc = ((b[0] - a[0]) * (grid_v - a[1]) - (grid_u - a[0]) * (b[1] - a[1])) / area
    inside = (wb >= 0) & (wc >= 0) & (wb + wc <= 1)
    if not inside.any():
        return
    wb, wc = wb[inside], wc[inside]
    s = uva[0] + wb * (uvb[0] - uva[0]) + wc * (uvc[0] - uva[0])
    t = uva[1] + wb * (uvb[1] - uva[1]) + wc * (uvc[1] - uva[1])
    height, width = alpha.shape
    texels = alpha[np.clip((t * height).astype(int), 0, height - 1), np.clip((s * width).astype(int), 0, width - 1)]
    covered[inside] |= texels > ALPHA_CLIP


def start_rendering():
    setup_render_scene()
    bpy.context.scene.cycles.samples = SAMPLES


def camera_spot(target, distance, pitch_degrees, yaw_degrees):
    pitch, yaw = math.radians(pitch_degrees), math.radians(yaw_degrees)
    out = Vector((math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
    return target + out * distance


def render_patch(folder, name, stage, shell, cards):
    """From above (near), from above without the cards (far) and from the street; returns the three images' paths."""
    shell.location = stage.origin  # the cards are its child and follow
    shell.hide_render = cards.hide_render = False
    above = camera_spot(stage.target, stage.distance * 0.92, ABOVE_PITCH, stage.yaw * 0.8)
    render_view(folder, f"{name}_near", above, stage.target, size=CELL)
    cards.hide_render = True
    render_view(folder, f"{name}_far", above, stage.target, size=CELL)
    cards.hide_render = False
    eye = Vector((stage.target.x, stage.target.y, STREET_EYE))
    street = camera_spot(eye, stage.distance, 0.0, stage.yaw + STREET_YAW)
    render_view(folder, f"{name}_street", street, stage.target, size=CELL)
    for obj in (*stage.parts, shell, cards):
        obj.hide_render = True
    return [Path(folder).resolve() / f"{name}_{view}.png" for view in VIEWS]


def sheet(path, entries):
    """A contact sheet of (name, image paths) entries, ENTRIES_PER_ROW a row, in the order given."""
    width, height = CELL
    rows = math.ceil(len(entries) / ENTRIES_PER_ROW)
    canvas = np.ones((rows * height, width * len(VIEWS) * ENTRIES_PER_ROW, 4), dtype=np.float32)
    for index, (_, paths) in enumerate(entries):
        row, column = divmod(index, ENTRIES_PER_ROW)
        top = (rows - 1 - row) * height
        start = column * len(VIEWS) * width
        for view, image_path in enumerate(paths):
            canvas[top:top + height, start + view * width:start + (view + 1) * width] = load_pixels(image_path)
        canvas[top:top + height, start:start + DIVIDER] = 1.0
        canvas[top:top + DIVIDER, start:start + len(VIEWS) * width] = 1.0
    save_pixels(path, canvas)


def load_pixels(path):
    image = bpy.data.images.load(str(path), check_existing=False)
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)


def save_pixels(path, pixels):
    height, width = pixels.shape[:2]
    image = bpy.data.images.new("sheet", width, height, alpha=True)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    print(f"CONTACT SHEET {path}")
