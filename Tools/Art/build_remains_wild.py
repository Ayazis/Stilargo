"""Package "Wild" of the post-apocalyptic remains: what nature and the canal left.

    blender --background --factory-startup --python Tools/Art/build_remains_wild.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import remains  # noqa: E402
import remains_wild_canal  # noqa: E402
import remains_wild_plants  # noqa: E402
import remains_wild_saplings  # noqa: E402
import remains_wild_scans  # noqa: E402
import remains_wild_stumps  # noqa: E402

PARTS = (remains_wild_scans, remains_wild_stumps, remains_wild_plants, remains_wild_canal, remains_wild_saplings)

remains.run("Wild", {name: build for part in PARTS for name, build in part.MODELS.items()})
