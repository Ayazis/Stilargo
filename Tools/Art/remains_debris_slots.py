"""Keeps the debris models' material slots (draw calls) few: kit.slot_merge at the end of every model, then the small
odd ones the kit's families do not cover, until the model is within its limit."""
import canal_kit
from kit import ground_piece, remains, stone_ruin as ruin
from kit.slot_merge import merge_slots

# Where a slot may go when a model is over its limit, the least visible change first. Soil goes last: a bed folded into
# moss reads as a green mat.
FOLDS = {
    "OldBrickDark": "OldBrick", "OldBrickPale": "OldBrick", "Timber": "GreyWood",
    "Foliage": "Reed", "Reed": "Moss", "Shade": "GreyWoodDark", "StoneDark": "Stone", "RuinStone": "Stone",
    "Glass": "CastIron", "RustedMetal": "CastIron", "Zinc": "CastIron", "PlasterCream": "Stone", "PlasterSand": "Stone",
    "GreyWoodDark": "GreyWood", "Soil": "Moss",
}


def with_merged_slots(limits):
    """Makes this run's kit.remains merge each finished model's slots down to limits[name]."""
    finish = remains._finish

    def finished(mesh, name):
        obj = finish(mesh, name)
        limit_slots(obj, limits[name])
        return obj

    remains._finish = finished


def with_merged_exports(limits):
    """The same for this run's stone_ruin.export_piece: the pieces named in `limits` are merged before export."""
    def export_piece(name, build, seed):
        ground_piece.new_scene()
        piece = ruin.build_piece(name, build, seed)
        limit_slots(piece, limits[name])
        canal_kit.export(piece, name)
        ruin.save_blend(name)
        return piece

    ruin.export_piece = export_piece


def limit_slots(obj, limit):
    merge_slots(obj)
    _fold(obj.data, limit)


def _fold(data, limit):
    while len(data.materials) > limit:
        names = [material.name for material in data.materials]
        slot = next((slot for slot, target in FOLDS.items() if slot in names and target in names), None)
        if slot is None:
            raise ValueError(f"{data.name}: cannot fold to {limit} slots; left: {', '.join(sorted(names))}")
        _move(data, slot, FOLDS[slot])


def _move(data, slot, target):
    names = [material.name for material in data.materials]
    gone, kept = names.index(slot), names.index(target)
    indices = [kept if p.material_index == gone else p.material_index for p in data.polygons]
    indices = [index - (index > gone) for index in indices]
    data.materials.pop(index=gone)
    data.polygons.foreach_set("material_index", indices)
    data.update()
