"""The plants that have taken the streets back (package Growth): grass, weeds, brambles, leaf drifts, reeds and
self-sown trees, all cut from one shared sheet (slot PlantGrowth).

    blender --background --factory-startup --python Tools/Art/build_remains_growth.py --
        [--only A,B] [--sheet <file.png>] [--keep-sheets]

--sheet renders the 55 degree game view of each model beside a 1.8 m stick."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from card_atlas import script_argument
from kit import remains
from remains_growth_cracks import MODELS as CRACKS
from remains_growth_grass import MODELS as GRASS
from remains_growth_ground import MODELS as GROUND
from remains_growth_preview import growth_sheet
from remains_growth_shrubs import MODELS as SHRUBS
from remains_growth_trees import MODELS as TREES
from remains_growth_wall_foot import MODELS as WALL_FOOT

MODELS = {**GRASS, **WALL_FOOT, **CRACKS, **SHRUBS, **GROUND, **TREES}

remains.run("Growth", MODELS)
if script_argument("--sheet"):
    only = script_argument("--only")
    growth_sheet(script_argument("--sheet"), only.split(",") if only else list(MODELS))
