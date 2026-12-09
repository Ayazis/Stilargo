"""The two builds of a model: the detailed one is the bake source, the slim one is the game model."""

TILE_ARC_SEGMENTS = 6
# The slim build's tiles: few enough facets to keep the roof light (about 12 triangles a tile), and their chords stay
# within a centimetre of the detailed arcs, well inside the bake's reach.
SLIM_TILE_ARC_SEGMENTS = 3


class Fidelity:
    """Which small detail a build carries as geometry: the detailed build everything, the slim one only the shapes."""

    def __init__(self, is_detailed):
        self.is_detailed = is_detailed

    @property
    def has_edge_breakup(self):
        """Ragged, chipped masonry edges (most of the detailed house's triangles)."""
        return self.is_detailed

    @property
    def has_louvres(self):
        return self.is_detailed

    @property
    def has_core(self):
        """The solid block inside the walls: never seen, so the slim house leaves it out and the bake wastes no space on it."""
        return self.is_detailed

    @property
    def has_plants(self):
        """The scans stay geometry in the exported house; the detailed copy only feeds the bake, so it needs none."""
        return not self.is_detailed

    @property
    def tile_arc_segments(self):
        """Facets across each roof tile's curve: smooth for the bake source, coarse in the game."""
        return TILE_ARC_SEGMENTS if self.is_detailed else SLIM_TILE_ARC_SEGMENTS

    @property
    def has_plaster_damage(self):
        """Fallen plaster patches with the brick behind them: a 2.5 cm step the bake carries onto the slim build's
        flat render."""
        return self.is_detailed

    @property
    def has_lettering(self):
        """Lettering (a house number) is baked into its plaque, so only the detailed copy builds it."""
        return self.is_detailed


DETAILED = Fidelity(True)
SLIM = Fidelity(False)
