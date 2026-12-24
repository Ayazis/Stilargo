"""Fewer material slots on worn stone props: every slot is a draw call, and these stand in the town by the hundred.
Near-duplicate slots join one family. Unity box-projects these slots, so UVs are left as they are."""
from collections import Counter

import bpy

from kit.ground_piece import RUIN_STONE, keep_used_slots

FAMILIES = {
    "Stone": ("StoneGrime", "Mortar"),
    "TileDark": ("RoofTileA", "RoofTileB", "RoofTileC", "TileLichen", "Terracotta"),
    "Moss": ("Grass",),
    "Reed": ("Straw",),
    "Foliage": ("Leaf", "Olive", "FoliageLight"),
    "Soil": ("BarkDark",),
}
NEIGHBOURS = {"Foliage": "Reed", "StoneDark": "Stone", RUIN_STONE: "Stone", "Soil": "Moss"}
MAIN_TERRACOTTA_SHARE = 0.5  # above this the model is its terracotta (broken pots), not tiles lying about
SLIGHT_BARK_SHARE = 0.05  # below this the bark is too little to tell from the soil it lies on


def merge_slots(obj, limit=None):
    """Moves every face of obj to its family's slot and drops the empty slots. With a limit, the smallest family that
    has a neighbour on the object keeps folding into it until at most that many slots are left."""
    triangles = _triangles_per_slot(obj.data)
    targets = {slot: _family_of(slot, triangles) for slot in triangles}
    if limit is not None:
        targets = _folded(targets, triangles, limit)
    _reassign(obj.data, targets)


def _triangles_per_slot(data):
    triangles = Counter()
    for polygon in data.polygons:
        triangles[data.materials[polygon.material_index].name] += polygon.loop_total - 2
    return triangles


def _family_of(slot, triangles):
    share = triangles[slot] / triangles.total()
    if slot == "Terracotta" and share > MAIN_TERRACOTTA_SHARE:
        return slot
    if slot == "BarkDark" and share >= SLIGHT_BARK_SHARE:
        return slot
    return next((family for family, members in FAMILIES.items() if slot in members), slot)


def _folded(targets, triangles, limit):
    while len(set(targets.values())) > limit:
        sizes = Counter()
        for slot, family in targets.items():
            sizes[family] += triangles[slot]
        foldable = [family for family in sizes if NEIGHBOURS.get(family) in sizes]
        if not foldable:
            raise ValueError(f"Cannot merge down to {limit} slots; left: {', '.join(sorted(sizes))}")
        smallest = min(foldable, key=sizes.__getitem__)
        targets = {slot: NEIGHBOURS[smallest] if family == smallest else family for slot, family in targets.items()}
    return targets


def _reassign(data, targets):
    slots = [material.name for material in data.materials]
    face_slots = [slots[polygon.material_index] for polygon in data.polygons]
    for family in sorted(set(targets.values()) - set(slots)):
        data.materials.append(bpy.data.materials[family])
        slots.append(family)
    data.polygons.foreach_set("material_index", [slots.index(targets[slot]) for slot in face_slots])
    keep_used_slots(data)
    data.update()
