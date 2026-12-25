"""Package "Rooftops": birds, things on roofs and street furniture.

    blender --background --factory-startup --python Tools/Art/build_remains_rooftops.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from kit import remains
from remains_rooftops_built import BUILT
from remains_rooftops_flock import BIRDS
from remains_rooftops_leftover import LEFTOVERS
from remains_rooftops_scans import SCANS

remains.run("Rooftops", {**BIRDS, **BUILT, **LEFTOVERS, **SCANS})
