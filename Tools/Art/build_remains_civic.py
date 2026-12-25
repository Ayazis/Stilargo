"""Remains of the church, the school, the pharmacy and the rooms of the town."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import remains
from remains_civic_church import CHURCH_MODELS
from remains_civic_rifle import RIFLE_MODELS
from remains_civic_scan_models import SCAN_MODELS
from remains_civic_things import THING_MODELS
from remains_civic_yard import YARD_MODELS

remains.run("Civic", {**SCAN_MODELS, **YARD_MODELS, **CHURCH_MODELS, **THING_MODELS, **RIFLE_MODELS})
