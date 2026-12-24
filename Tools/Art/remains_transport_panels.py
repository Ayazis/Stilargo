"""Painted sheet metal built panel by panel and unrolled side by side onto one sheet, for the bodies the car loft
cannot make (lorry, bus, caravan, trailer, pump)."""
import math

from mathutils import Vector, noise

from canal_kit import MATERIAL_INDEX
from kit.props import new_mesh
from kit.remains_slots import register_scan_slot
from remains_street_moves import decimated, merge, triangles
from remains_vehicles_paint import Layout, paint_skin
from remains_vehicles_skin import Skin, emit, smooth

SPACING = 0.11
ATLAS_GAP = 0.03
RAGGED = 0.022
LINING_KEPT = 0.35
# Slots that fold into another, so a vehicle stays within six draw calls.
FOLD = {"CastIron": "RustedMetal", "Olive": "Moss", "Grass": "Moss", "Reed": "Moss", "Straw": "Moss",
        "BarkDark": "GardenSoil", "Soil": "GardenSoil", "RottenCanvas": "PerishedRubber"}

_atlas_metres = {}


def paint_slot(model):
    return register_scan_slot(model + "Body")


def sheet_job(model, finish, texels=1024, damp_height=0.45, car_metres=None):
    """One entry for kit.remains.run's sheets."""
    slot = paint_slot(model)

    def age(obj):
        metres = car_metres or _atlas_metres[slot]
        paint_skin(obj, slot, finish, Layout(metres, texels, damp_height))
    return slot, (model, age)


def atlas_metres(slot):
    """What the sheet emitted for `slot` spans."""
    return _atlas_metres[slot]


def fold_slots(mesh, table=FOLD):
    names = {index: name for name, index in MATERIAL_INDEX.items()}
    for face in mesh.bm.faces:
        name = names[face.material_index]
        if name in table:
            face.material_index = MATERIAL_INDEX[table[name]]
    return mesh


def rusting(seed, amount=1.0, foot=0.5):
    """holed(point): where the sheet has rusted through, mostly along its foot."""
    def holed(point):
        probe = point + Vector((seed, 0.0, 0.0))
        coarse = noise.noise(probe * 2.7) * 0.7 + noise.noise(probe * 9.0) * 0.3
        low = 1.0 - smooth(point.z, foot, foot + 0.55)
        return coarse > 0.70 - 0.16 * amount - low * 0.24 * amount
    return holed


def weathered(seed, dents=(), ripple=0.009):
    """The warp of a century and its blows."""
    def warp(v):
        v = v.copy()
        for centre, radius, push in dents:
            distance = (v - Vector(centre)).length / radius
            if distance < 1.0:
                v += Vector(push) * (1.0 - distance * distance) ** 2
        probe = v * 2.6 + Vector((seed, 0.0, 0.0))
        return v + noise.noise_vector(probe) * ripple + noise.noise_vector(probe * 3.7) * ripple * 0.35
    return warp


def flat(matrix, width, height):
    """point(u, v) of a flat panel standing on the local origin, centred across, its face towards local -Y."""
    return lambda u, v: matrix @ Vector(((u - 0.5) * width, 0.0, v * height))


def _lines(length, breaks, spacing):
    wanted = sorted({0.0, length, *[b for b in breaks if 0.01 < b < length - 0.01]})
    lines = []
    for low, high in zip(wanted, wanted[1:]):
        count = max(1, math.ceil((high - low) / spacing - 0.01))
        lines += [low + (high - low) * k / count for k in range(count)]
    return lines + [length]


class Shell:
    """All painted panels of one model; `u` runs to the right and `v` up as seen from outside."""

    def __init__(self, slot):
        self.slot = slot
        self.panels = []  # (skin with uvs in metres, (width, height))

    def panel(self, point, size, opening=None, holed=None, breaks=((), ()), spacing=SPACING, snap=None):
        """`opening(p)` cuts a clean hole, `holed(p)` a ragged one; `breaks` are metres along the panel that must be
        grid lines."""
        width, height = size
        us = _lines(width, breaks[0], spacing)
        vs = _lines(height, breaks[1], spacing)
        grid = [[point(u / width, v / height) for v in vs] for u in us]
        cells, torn = [], set()
        for i in range(len(us) - 1):
            for j in range(len(vs) - 1):
                centre = point((us[i] + us[i + 1]) / 2 / width, (vs[j] + vs[j + 1]) / 2 / height)
                if opening and opening(centre):
                    continue
                keys = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
                if holed and holed(centre):
                    torn.update(keys)
                    continue
                cells.append(keys)
        skin = Skin()
        for keys in cells:
            positions = []
            for key in keys:
                position = grid[key[0]][key[1]]
                if snap:
                    position = snap(position)
                if key in torn:
                    position = position + noise.noise_vector(position * 23.0) * RAGGED
                positions.append(position)
            skin.face(keys, positions, [(us[a], vs[b]) for a, b in keys])
        if skin.faces:
            self.panels.append((skin, size))

    def _offsets(self):
        """Shelf packing, tallest first: (offset per panel, metres of the square sheet)."""
        order = sorted(range(len(self.panels)), key=lambda k: -self.panels[k][1][1])
        area = sum((w + ATLAS_GAP) * (h + ATLAS_GAP) for _, (w, h) in self.panels)
        shelf = max(math.sqrt(area) * 1.08, max(w for _, (w, _) in self.panels) + ATLAS_GAP)
        offsets, x, y, row, used = {}, 0.0, 0.0, 0.0, 0.0
        for k in order:
            width, height = self.panels[k][1]
            if x + width > shelf:
                x, y, row = 0.0, y + row + ATLAS_GAP, 0.0
            offsets[k] = (x + ATLAS_GAP / 2, y + ATLAS_GAP / 2)
            x += width + ATLAS_GAP
            row, used = max(row, height), max(used, x)
        return offsets, max(used, y + row) + ATLAS_GAP

    def emit(self, mesh, warp=None, thickness=0.012):
        offsets, metres = self._offsets()
        backing = new_mesh()
        for k, (skin, _) in enumerate(self.panels):
            ox, oy = offsets[k]
            placed = Skin()
            placed.verts = [warp(v) for v in skin.verts] if warp else skin.verts
            placed.faces = [(indices, [((ox + u) / metres, (oy + v) / metres) for u, v in uvs])
                            for indices, uvs in skin.faces]
            emit(mesh, placed, self.slot, thickness, backing=backing)
        merge(mesh, decimated(backing, int(triangles(backing) * LINING_KEPT)))
        _atlas_metres[self.slot] = metres
