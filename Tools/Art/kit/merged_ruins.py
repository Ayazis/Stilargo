"""stone_ruin.run_pieces for restyled props that stand in the town by the hundred: each ruin's slots are merged down to
its limit before it is exported and previewed."""
import sys

import canal_kit
from kit import ground_piece, slot_merge
from kit import stone_ruin as ruin


def run_pieces(ruins, others, seed):
    """ruins: {name: (build, slot limit)}; others: canal_kit.Piece by name. -- --piece <name> picks one, --ruins all
    of the ruins."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--piece" in args:
        names = [args[args.index("--piece") + 1]]
    else:
        names = list(ruins) if "--ruins" in args else [*ruins, *others]
    for name in names:
        if name in ruins:
            ruin.preview_if_asked(_export_merged(name, ruins[name], seed), name)
        else:
            canal_kit.run(name, others[name].build, seed, staging=others[name].staging)


def _export_merged(name, merged_ruin, seed):
    build, slot_limit = merged_ruin
    ground_piece.new_scene()
    piece = ruin.build_piece(name, build, seed)
    slot_merge.merge_slots(piece, slot_limit)
    canal_kit.export(piece, name)
    ruin.save_blend(name)
    return piece
