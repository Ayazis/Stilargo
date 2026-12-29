"""What a century leaves of the render on a ruin's brick: large torn sheets, standing proud of the brick face with a
real broken edge. The same geometry in both builds, so the edge reads from the game camera too. It comes away in broad
patches, most at the damp foot and along a broken wall top, and never bridges a hole or a lost brick.

The share of the walls it still covers is set exactly: the threshold on its noise is taken from the walls themselves."""
import bisect
from dataclasses import dataclass

from mathutils import Vector, noise

from kit import state
from kit.broken_wall import FACE
from kit.shell import Surface, bare_runs, breakpoints, cell_ring

CELL = 0.11
# Broad sheets, a ragged outline on them and a flaking edge on that: (noise per metre, weight).
COVER_LAYERS = ((0.45, 1.0), (1.3, 0.45), (4.2, 0.16), (11.0, 0.07))
NOISE_OFFSET = Vector((11.3, 4.1, 7.9))
DAMP_HEIGHT = 1.1  # metres above the plinth the rising damp loosened it
DAMP_LOSS = 0.35
TOP_HEIGHT = 0.45  # metres below a broken top it crumbled with the brick
TOP_LOSS = 0.45
NEIGHBOUR = (0.045, 0.03)  # how far round a corner the brick under it must be whole (along, up)
GONE = -1.0  # the cover where there is no whole brick to hold it


@dataclass(frozen=True)
class RenderCoat:
    """share: of the standing brick face between plinth and cornice it still covers; depth: how proud it stands."""

    share: float = 0.45
    depth: float = 0.03
    material: str = "OldRender"


class RuinedRender:
    """The render over some walls. grids: side index -> the wall's kit.broken_wall.WallGrid, already carved."""

    def __init__(self, grids, coat):
        self.grids = grids
        self.coat = coat
        self.walls = {index: self._measure(grid) for index, grid in grids.items()}
        covers = sorted(value for _, _, values in self.walls.values() for value in values.values() if value > GONE)
        self.threshold = covers[min(int(len(covers) * (1.0 - coat.share)), len(covers) - 1)]

    def _measure(self, grid):
        """The cell lines along and up one wall, and the cover at every crossing."""
        layout = state.layout
        ss = breakpoints(0.0, grid.side.length, [], CELL)
        hs = breakpoints(layout.plinth, layout.eaves - layout.cornice, [], CELL)
        return ss, hs, {(s, h): self._cover(grid, s, h) for s in ss for h in hs}

    def _cover(self, grid, s, h):
        if not all(is_whole(grid, s + ds, h + dh) for ds in (-NEIGHBOUR[0], NEIGHBOUR[0])
                   for dh in (-NEIGHBOUR[1], NEIGHBOUR[1])):
            return GONE
        point = grid.side.point(s, h, 0.0) + NOISE_OFFSET
        cover = sum(weight * noise.noise(point * frequency) for frequency, weight in COVER_LAYERS)
        cover -= DAMP_LOSS * max(0.0, 1.0 - (h - state.layout.plinth) / DAMP_HEIGHT)
        top = grid.outline.top_at(s)
        if top < state.layout.eaves:
            cover -= TOP_LOSS * max(0.0, 1.0 - (top - h) / TOP_HEIGHT)
        return cover

    def build(self, mesh, index):
        """The sheets on one wall, with their broken edges; returns the faces."""
        side = self.grids[index].side
        ss, hs, covers = self.walls[index]
        surface = Surface(lambda s, h: side.point(s, h, 0.0), tuple(side.outward), (ss[0], ss[-1]), (hs[0], hs[-1]))
        faces = []
        for h0, h1 in zip(hs, hs[1:]):
            run_start = None
            for s0, s1 in zip(ss, ss[1:]):
                corners = ((s0, h0), (s1, h0), (s1, h1), (s0, h1))
                values = [covers[corner] - self.threshold for corner in corners]
                if all(value >= 0.0 for value in values):
                    run_start = s0 if run_start is None else run_start
                    continue
                if run_start is not None:
                    faces.append(self._sheet(mesh, surface, ((run_start, h0), (s0, h0), (s0, h1), (run_start, h1))))
                    run_start = None
                if any(value >= 0.0 for value in values):
                    faces += self._torn_cell(mesh, surface, cell_ring(corners, values))
            if run_start is not None:
                faces.append(self._sheet(mesh, surface, ((run_start, h0), (ss[-1], h0), (ss[-1], h1), (run_start, h1))))
        return faces

    def _lifted(self, surface, s, h):
        return surface.at(s, h) + Vector(surface.facing) * self.coat.depth

    def _sheet(self, mesh, surface, corners):
        return mesh.poly([self._lifted(surface, s, h) for s, h in corners], self.coat.material, surface.facing)

    def _torn_cell(self, mesh, surface, ring):
        """A cell the sheet's edge crosses: its covered part, and the broken edge facing the bare brick."""
        covered = [point for point, is_covered in ring if is_covered is not False]
        if len(covered) < 3:
            return []
        faces = [self._sheet(mesh, surface, covered)]
        for run in bare_runs(ring):
            (s0, h0), (s1, h1) = run[-1], run[0]
            middle = Vector((sum(s for s, _ in run) / len(run), sum(h for _, h in run) / len(run)))
            towards_bare = surface.at(*middle) - surface.at((s0 + s1) / 2, (h0 + h1) / 2)
            faces.append(mesh.poly([surface.at(s0, h0), surface.at(s1, h1), self._lifted(surface, s1, h1),
                                    self._lifted(surface, s0, h0)], self.coat.material,
                                   towards_bare + Vector(surface.facing) * self.coat.depth))
        return faces

    def covered_share(self):
        """The share of the standing brick's crossings the render holds on to."""
        values = [value for _, _, covers in self.walls.values() for value in covers.values() if value > GONE]
        return sum(value >= self.threshold for value in values) / len(values)


def is_whole(grid, s, h):
    """Whether the wall's face still stands unbroken at (s, h)."""
    s = min(max(s, 1e-4), grid.side.length - 1e-4)
    if h >= grid.outline.top_at(s):
        return False
    i = min(max(bisect.bisect_right(grid.ss, s) - 1, 0), len(grid.cs) - 1)
    j = min(max(bisect.bisect_right(grid.hs, h) - 1, 0), len(grid.ch) - 1)
    return grid.cells[i][j] == FACE
