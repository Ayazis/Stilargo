"""A building's main dimensions, read by the kit's builders."""
import math
from dataclasses import dataclass

WALL_FINISHES = ("brick", "plaster")


@dataclass(frozen=True)
class HouseLayout:
    """Metres. A rectangular footprint (width along the front, depth along the sides), walls up to the eaves, a stone
    plinth at their foot and a cornice under the eaves, and the roof: its pitch (radians), overhang past the walls and
    shape (kit.roof.ROOF_SHAPES: "hip", or "gable" with its ridge parallel to the front and gables left and right).
    core_inset: how far inside the wall faces the solid core of the detailed build stands.
    wall: the wall's finish, "brick" (fair-faced) or "plaster" (kit.plaster: a render over brick).
    verge_overhang: how far a gable roof reaches past the gable walls; None: as far as at the eaves. A row house sits
    between neighbours, so its verges stay nearly flush."""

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
    wall: str = "brick"
    verge_overhang: float = None

    def __post_init__(self):
        if self.wall not in WALL_FINISHES:
            raise ValueError(f"Unknown wall finish {self.wall!r}; expected one of {WALL_FINISHES}")

    @property
    def verge(self):
        return self.overhang if self.verge_overhang is None else self.verge_overhang

    @property
    def is_plastered(self):
        return self.wall == "plaster"
