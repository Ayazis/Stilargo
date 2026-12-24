"""What is left on the canvases: a faded landscape, a portrait lost to a blur, a river view. Three pictures side by
side on one sheet."""
import numpy as np

from canal_kit import MATERIAL_INDEX, UV_LAYER
from remains_rooms_sheets import SIZE, blend, levelled, save_sheet, slot_for, texture, tiling_noise

PICTURES = 3


def _soft(value, width=0.03):
    return np.clip(value / width + 0.5, 0.0, 1.0)


def _landscape(u, v, wobble, horizon):
    canvas = np.zeros(u.shape + (3,), dtype=np.float32) + np.array((0.50, 0.49, 0.40), dtype=np.float32)
    canvas = blend(canvas, _soft(v - 0.72 + 0.18 * wobble, 0.2) * 0.8, (0.36, 0.41, 0.42))
    far = horizon + 0.14 * np.sin(u * 5.0 + 1.0) + 0.1 * wobble
    canvas = blend(canvas, _soft(far - v, 0.05), (0.25, 0.28, 0.24))
    near = horizon - 0.2 + 0.08 * np.sin(u * 8.0) + 0.14 * wobble
    canvas = blend(canvas, _soft(near - v, 0.05), (0.27, 0.21, 0.11))
    tree = 1.0 - np.sqrt(((u - 0.24) / 0.13) ** 2 + ((v - horizon - 0.08) / 0.19) ** 2) + wobble * 0.9
    return blend(canvas, _soft(tree, 0.25), (0.12, 0.14, 0.08))


def _portrait(u, v, wobble):
    """A head and shoulders, no more than light and shade: nobody to recognise."""
    canvas = np.zeros(u.shape + (3,), dtype=np.float32) + np.array((0.13, 0.11, 0.08), dtype=np.float32)
    shoulders = 1.0 - np.sqrt(((u - 0.5) / 0.4) ** 2 + ((v - 0.05) / 0.4) ** 2) + wobble * 0.5
    canvas = blend(canvas, _soft(shoulders, 0.3), (0.22, 0.14, 0.11))
    head = 1.0 - np.sqrt(((u - 0.52) / 0.17) ** 2 + ((v - 0.58) / 0.22) ** 2) + wobble * 0.8
    canvas = blend(canvas, _soft(head, 0.6) * 0.9, (0.52, 0.40, 0.28))
    collar = 1.0 - np.sqrt(((u - 0.5) / 0.12) ** 2 + ((v - 0.34) / 0.07) ** 2)
    return blend(canvas, _soft(collar, 0.5) * 0.7, (0.52, 0.49, 0.40))


def paint_canvases():
    slot = slot_for("PictureCanvas")
    row, column = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    u, v = (column * PICTURES) % 1.0, row
    wobble = tiling_noise(9, 61) + 0.5 * tiling_noise(30, 62) - 0.75
    painted = [_landscape(u, v, wobble, 0.46), _portrait(u, v, wobble), _landscape(u, v, -wobble, 0.56)]
    which = np.minimum((column * PICTURES).astype(int), PICTURES - 1)[..., None]
    canvas = np.where(which == 0, painted[0], np.where(which == 1, painted[1], painted[2]))
    canvas *= np.clip(levelled(texture("hessian_230"), 1.0, 1.0), 0.75, 1.25)
    faded = np.clip((tiling_noise(4, 63) + 0.5 * tiling_noise(22, 64) - 0.7) * 2.0, 0.0, 1.0)
    canvas = blend(canvas, faded * 0.6, (0.44, 0.39, 0.28))
    mould = np.clip((tiling_noise(12, 65) + 0.5 * tiling_noise(80, 66) - 1.0) * 6.0, 0.0, 1.0)
    canvas = blend(canvas, mould * 0.8, (0.10, 0.09, 0.06))
    save_sheet(slot, canvas, 0.1, normal_from="hessian_230")


def hang_canvas(piece, faces, subject):
    """Moves a frame's canvas faces onto picture `subject` of the sheet, mapped as seen from the front."""
    if not faces:
        return
    verts = [v for face in faces for v in face.verts]
    low_x, high_x = min(v.co.x for v in verts), max(v.co.x for v in verts)
    low_z, high_z = min(v.co.z for v in verts), max(v.co.z for v in verts)
    layer = piece.bm.loops.layers.uv.get(UV_LAYER)
    slot = MATERIAL_INDEX[slot_for("PictureCanvas")]
    for face in faces:
        face.material_index = slot
        for loop in face.loops:
            across = (loop.vert.co.x - low_x) / max(high_x - low_x, 1e-4)
            up = (loop.vert.co.z - low_z) / max(high_z - low_z, 1e-4)
            loop[layer].uv = ((subject + 0.02 + 0.96 * across) / PICTURES, up)
