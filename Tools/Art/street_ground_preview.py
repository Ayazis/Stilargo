"""One contact sheet of the kerbs (build_street_ground.py), laid end to end with a lawn behind them: the four variants
in order, close from the street and from the lawn, then a random row of eight from the RTS camera at 12, 30 and 45 m as
the game's 1080p screen shows it (the 30 m picture enlarged twice, the 45 m one three times)."""
import random
from pathlib import Path

import bpy
import numpy

import cover_pieces_preview as studio

ROW_LENGTH = 8
CLOSE_VIEWS = 2  # the first views show the variants in order
PIECE_LENGTH = 2.0
ROW_SEED = 5
LOOKED_AT_X = 0.55  # where studio.shoot aims the camera
LAWN_FROM = 0.2
LAWN_DEPTH = 6.0
# name, distance, yaw, pitch, the part of the frame kept (width, height in pixels), enlargement
VIEWS = (("close from street", 8.0, 0.0, 40.0, (1500, 420), 1),
         ("close from lawn", 8.0, 180.0, 40.0, (1500, 420), 1),
         ("game 12 m", 12.0, 20.0, 50.0, (1500, 500), 1),
         ("game 30 m", 30.0, 20.0, 50.0, (750, 230), 2),
         ("game 45 m", 45.0, 20.0, 50.0, (500, 150), 3))


def render(pieces, folder):
    folder = Path(folder).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    for name, look in studio.UNITY_LOOKS.items():
        studio.use_unity_look(name, *look)
    variants = lay_row(pieces)
    random_row = lay_row(shuffled(pieces))
    for piece in pieces:
        bpy.data.objects.remove(piece)
    camera = studio.set_up_scene()
    lay_lawn()
    shots = []
    for index, view in enumerate(VIEWS):
        is_close = index < CLOSE_VIEWS
        show(variants, is_close)
        show(random_row, not is_close)
        shots.append(studio.shoot(camera, folder, view))
    save_stack(shots, folder / "kerb_sheet.png")


def shuffled(pieces):
    chooser = random.Random(ROW_SEED)
    chosen = list(pieces) + [chooser.choice(pieces) for _ in range(ROW_LENGTH - len(pieces))]
    chooser.shuffle(chosen)
    print("ROW: " + ", ".join(piece.name for piece in chosen))
    return chosen


def lay_row(pieces):
    """Copies of the pieces end to end, centred where the camera looks."""
    copies = []
    for index, piece in enumerate(pieces):
        copy = piece.copy()
        bpy.context.collection.objects.link(copy)
        copy.location = (LOOKED_AT_X + (index - (len(pieces) - 1) / 2) * PIECE_LENGTH, 0.0, 0.0)
        copies.append(copy)
    return copies


def show(row, is_shown):
    for piece in row:
        piece.hide_render = not is_shown


def lay_lawn():
    bpy.ops.mesh.primitive_plane_add(size=1, location=(LOOKED_AT_X, LAWN_FROM + LAWN_DEPTH / 2, 0.002))
    lawn = bpy.context.active_object
    lawn.scale = (ROW_LENGTH * PIECE_LENGTH, LAWN_DEPTH, 1.0)
    lawn.data.materials.append(bpy.data.materials["Grass"])


def save_stack(shots, path):
    width = max(shot.shape[1] for shot in shots)
    gap = 6
    height = sum(shot.shape[0] + gap for shot in shots)
    sheet = numpy.full((height, width, 4), studio.SHEET_BACKGROUND, dtype=numpy.float32)
    sheet[..., 3] = 1.0
    top = height
    for shot in shots:
        sheet[top - shot.shape[0]:top, :shot.shape[1]] = shot
        top -= shot.shape[0] + gap
    image = bpy.data.images.new("Sheet", width, height, alpha=True)
    image.pixels.foreach_set(sheet.ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    print(f"Sheet written to {path}")
