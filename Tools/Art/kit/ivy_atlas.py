"""The layout of the Boston ivy card atlas: rendered by make_ivy_cards.py, cut into cards by kit/ivy.py.

The atlas is 3 x 2 cells on a square texture, so a cell is a portrait 2:3 (texels stay square). Row 1 (the top half)
holds the three mats, row 0 the shoots and the litter cell. Every cell is modelled true to size for a card
CELL_METRES tall, so a card 0.9 m tall shows Boston ivy's leaves at their real 5-11 cm (kit.ivy_curtains lays its cards that size).

Each cell gives:
    leafy: the part of the cell the leaves fill (u0, v0, u1, v1), in cell units (0..1 across the cell);
    anchor: the point a card is placed by, in cell units: a mat by its middle, a climbing tip by its foot at the bottom,
        a hanging strand by its top.
The leafy parts are the bounds make_ivy_cards.py measures and prints (rounded outwards); update them when the
cells change. The litter cell holds single fallen leaves in a LITTER_GRID, each its own small card
(litter_leaves()), so litter lies flat as single leaves instead of clumps; no wall card uses it.
"""
from dataclasses import dataclass

COLUMNS, ROWS = 3, 2
CELL_ASPECT = (1.0 / COLUMNS) / (1.0 / ROWS)  # a cell's width per height, in texels and in metres
CELL_METRES = 1.0
# The opaque mass's tile (make_ivy_mass_texture.py) covers this many metres of wall; kit.ivy_mass lays it out by it.
MASS_TILE_METRES = 2.4
# The dark between and behind the leaves (linear albedo): the shell's gaps (make_ivy_mass_texture.py), and what the painted
# ivy of the far LODs mixes with its leaves (kit.ivy_paint). The one place this colour is set.
CAVITY_ALBEDO = (0.012, 0.016, 0.008)


# How freely a card's far end moves: the ivy's leaf cards store it for the wind (kit.ivy.LOOSENESS_UV).
HANGS_FREE = 1.0  # a hanging strand or a growing tip
CLINGS = 0.35  # a mat held against its wall or lying on what it covers
LIES_STILL = 0.0  # a fallen leaf


@dataclass(frozen=True)
class AtlasCell:
    name: str
    column: int
    row: int
    leafy: tuple
    anchor: tuple
    looseness: float

    def corner_looseness(self, grid):
        """How loose each corner (cell u, v) of a card is: not at all at the leafy part's stem end, the cell's own
        looseness at its far end."""
        _, low, _, high = self.leafy
        far = low if self.anchor[1] > 0.5 else high
        return tuple(self.looseness if v == far else 0.0 for _, v in grid)

    def uv_rect(self):
        """The whole cell in atlas UVs (u0, v0, u1, v1)."""
        return (self.column / COLUMNS, self.row / ROWS, (self.column + 1) / COLUMNS, (self.row + 1) / ROWS)

    def leafy_uv_rect(self):
        """The cell's leafy part in atlas UVs."""
        u0, v0, u1, v1 = self.uv_rect()
        lu0, lv0, lu1, lv1 = self.leafy
        return (u0 + (u1 - u0) * lu0, v0 + (v1 - v0) * lv0, u0 + (u1 - u0) * lu1, v0 + (v1 - v0) * lv1)

    def leafy_aspect(self):
        """A card's width per height when it shows the leafy part undistorted."""
        lu0, lv0, lu1, lv1 = self.leafy
        return CELL_ASPECT * (lu1 - lu0) / (lv1 - lv0)


YOUNG_MAT = AtlasCell("young_mat", 0, 1, (0.22, 0.12, 0.74, 0.96), (0.5, 0.5), CLINGS)
DENSE_MAT = AtlasCell("dense_mat", 1, 1, (0.13, 0.12, 0.81, 0.95), (0.5, 0.5), CLINGS)
EDGE_MAT = AtlasCell("edge_mat", 2, 1, (0.23, 0.12, 0.76, 0.97), (0.5, 0.5), CLINGS)
TIP = AtlasCell("tip", 0, 0, (0.06, 0.02, 0.98, 0.99), (0.5, 0.03), HANGS_FREE)
DRAPE = AtlasCell("drape", 1, 0, (0.12, 0.03, 0.97, 0.98), (0.5, 0.97), HANGS_FREE)
LITTER = AtlasCell("litter", 2, 0, (0.0, 0.0, 1.0, 1.0), (0.5, 0.5), LIES_STILL)
LITTER_GRID = (3, 5)  # columns, rows of single leaves in the litter cell

CELLS = (YOUNG_MAT, DENSE_MAT, EDGE_MAT, TIP, DRAPE, LITTER)
MAT_CELLS = (YOUNG_MAT, DENSE_MAT, EDGE_MAT)


def litter_leaves():
    """One AtlasCell per single leaf of the litter cell: its part of the grid, anchored at its middle."""
    columns, rows = LITTER_GRID
    leaves = []
    for row in range(rows):
        for column in range(columns):
            u0, v0, u1, v1 = column / columns, row / rows, (column + 1) / columns, (row + 1) / rows
            leaves.append(AtlasCell(f"litter_{column}_{row}", LITTER.column, LITTER.row, (u0, v0, u1, v1),
                                    ((u0 + u1) / 2, (v0 + v1) / 2), LIES_STILL))
    return tuple(leaves)
