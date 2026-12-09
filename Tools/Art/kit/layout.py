"""A building's main dimensions, read by the kit's builders."""
import math
from dataclasses import dataclass


@dataclass(frozen=True)
class HouseLayout:
    """Metres. A rectangular footprint (width along the front, depth along the sides), walls up to the eaves, a stone
    plinth at their foot and a cornice under the eaves, and the roof: its pitch (radians), overhang past the walls and
    shape (kit.roof.ROOF_SHAPES: "hip", or "gable" with its ridge parallel to the front and gables left and right).
    core_inset: how far inside the wall faces the solid core of the detailed build stands."""

    width: float
    depth: float
    eaves: float
    plinth: float = 0.7
    plinth_proud: float = 0.09
    cornice: float = 0.3
    core_inset: float = 0.26
    roof_pitch: float = math.radians(34)
    overhang: float = 0.4
    roof: str = "hip"
