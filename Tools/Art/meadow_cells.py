"""The layout of the meadow_cards atlas, shared by the script that renders it (meadow_atlas.py) and the one that maps
tiles onto it (build_meadow.py).

Positions are in atlas units from the bottom left: the atlas is 2 x 2 units, one unit 1024 texels.
"""
from dataclasses import dataclass

NAME = "meadow_cards"
ATLAS_UNITS = 2.0


@dataclass(frozen=True)
class Cell:
    left: float
    bottom: float
    width: float
    height: float
    metres_wide: float  # size of the plant drawn in the cell
    metres_high: float

    def uv(self, s, t):
        """Atlas UV of the point s across (0-1, left to right) and t up (0-1) the cell."""
        return ((self.left + self.width * s) / ATLAS_UNITS, (self.bottom + self.height * t) / ATLAS_UNITS)


THIRD = 2.0 / 3.0

# Seen from the side, rooted in the middle of the cell's foot.
GREEN = Cell(0.0, 0.0, THIRD, 1.0, 0.5, 0.75)
STRAW = Cell(THIRD, 0.0, THIRD, 1.0, 0.5, 0.75)
HEADS = Cell(2 * THIRD, 0.0, THIRD, 1.0, 0.5, 0.75)
SHORT_GREEN = Cell(0.0, 1.0, 0.5, 0.5, 0.4, 0.4)
SHORT_STRAW = Cell(0.5, 1.0, 0.5, 0.5, 0.4, 0.4)
# Seen from above, centred in the cell.
TOP_GREEN = Cell(1.0, 1.0, 0.5, 0.5, 0.7, 0.7)
TOP_STRAW = Cell(1.5, 1.0, 0.5, 0.5, 0.7, 0.7)
DOCK = Cell(0.0, 1.5, 0.5, 0.5, 0.34, 0.34)  # side view: a few broad leaves from one root
NETTLE = Cell(0.5, 1.5, 0.5, 0.5, 0.3, 0.3)  # side view
FLOWERS = Cell(1.0, 1.5, 0.5, 0.5, 0.3, 0.3)  # side view
LITTER = Cell(1.5, 1.5, 0.5, 0.5, 0.7, 0.7)  # from above: trampled straw and dry leaves
