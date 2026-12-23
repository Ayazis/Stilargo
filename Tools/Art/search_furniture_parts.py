"""What the chests and cupboards of build_search_furniture.py share: the built piece, sizes and frame-and-plank
panels."""
import math
from dataclasses import dataclass

from mathutils import Matrix

from canal_kit import Mesh
from kit.furniture import add_part
from kit.weathered_board import aged, board, project_missing_uvs, split_board

WIDTHS = {"W2": 1.0, "W3": 1.5, "W4": 2.0}
HALF_DEPTH = 0.25
STAND_DISTANCE = 0.75
FRAME_WOOD = "GreyWoodDark"
PANEL_WOOD = "GreyWood"
PLANK_WIDTH = 0.13  # infill planks are about this wide
PLANK_GAP = 0.006
DARK_PLANK_SHARE = 0.45  # of infill planks: damp has darkened some more than others
LOOSE_PLANK_DEGREES = (1.0, 1.8)
X, Y, Z = 0, 1, 2


@dataclass
class Piece:
    """A built piece: its root and the parts a preview (or a check) poses."""

    root: object
    drawer: object = None
    doors: tuple = ()
    lock_closed: object = None
    lock_broken: object = None
    loot_socket: object = None
    rifle_socket: object = None


@dataclass(frozen=True)
class Face:
    """The front surface of a panel: the axis it faces along (X or Y), which way, and where it lies on that axis."""

    axis: int
    sign: int
    at: float

    def point(self, across, depth, z):
        """The piece-space point `depth` metres behind the front."""
        position = [0.0, 0.0, z]
        position[self.axis] = self.at - self.sign * depth
        position[1 - self.axis] = across
        return tuple(position)

    def size(self, across, depth, height):
        result = [0.0, 0.0, height]
        result[self.axis], result[1 - self.axis] = depth, across
        return tuple(result)


@dataclass(frozen=True)
class PanelStyle:
    stile: float = 0.065
    thickness: float = 0.028
    recess: float = 0.012  # how far the planks sit behind the frame
    plank_thickness: float = 0.014


def place_board(mesh, face, rect, depth, thickness, grain, material, rng, wear=None, turn=None):
    """A board lying in a panel's plane: `rect` = (across0, across1, z0, z1), its front `depth` behind the face."""
    across0, across1, z0, z1 = rect
    centre = face.point((across0 + across1) / 2, depth + thickness / 2, (z0 + z1) / 2)
    size = face.size(across1 - across0, thickness, z1 - z0)
    grain_axis = Z if grain == "up" else 1 - face.axis
    length = size[grain_axis]
    board(mesh, centre, size, grain_axis, (face.axis, face.sign), material, rng,
          wear if wear is not None else aged(rng, length=length), turn)


def plank_run(mesh, face, rect, style, rng, depth=None):
    """Upright planks filling `rect`, uneven in width, colour and seating; one has split and one hangs askew."""
    across0, across1, z0, z1 = rect
    count = max(1, round((across1 - across0) / PLANK_WIDTH))
    weights = [rng.uniform(0.82, 1.18) for _ in range(count)]
    usable = across1 - across0 - PLANK_GAP * (count - 1)
    split_one, loose_one = rng.randrange(count), rng.randrange(count)
    start = across0
    for index, weight in enumerate(weights):
        width = usable * weight / sum(weights)
        wear = aged(rng, length=z1 - z0)
        if index == split_one:
            wear = split_board(wear, (z1 - z0) * rng.uniform(0.25, 0.45))
        drop, turn = rng.uniform(0.0, 0.008), None
        if index == loose_one:
            drop, turn = 0.018, tilt(rng.choice((-1, 1)) * rng.uniform(*LOOSE_PLANK_DEGREES), face.axis)
        wood = FRAME_WOOD if rng.random() < DARK_PLANK_SHARE else PANEL_WOOD
        place_board(mesh, face, (start, start + width, z0 + drop, z1 - rng.uniform(0.0, 0.004)),
                    (style.recess if depth is None else depth) + rng.uniform(0.0, 0.0025), style.plank_thickness,
                    "up", wood, rng, wear, turn)
        start += width + PLANK_GAP


def framed_panel(mesh, face, rect, rails, style, rng):
    """Two stiles, the rails given as (z0, z1) between them and planks set back behind the frame."""
    across0, across1, z0, z1 = rect
    for start, end in ((across0, across0 + style.stile), (across1 - style.stile, across1)):
        place_board(mesh, face, (start, end, z0, z1), rng.uniform(-0.001, 0.0015), style.thickness, "up", FRAME_WOOD,
                    rng, aged(rng, 0.45, 0.1, z1 - z0))
    for rail_z0, rail_z1 in rails:
        place_board(mesh, face, (across0 + style.stile + 0.002, across1 - style.stile - 0.002, rail_z0, rail_z1),
                    rng.uniform(-0.001, 0.001), style.thickness, "across", FRAME_WOOD, rng,
                    aged(rng, 0.45, 0.12, across1 - across0))
    plank_run(mesh, face, (across0 + style.stile - 0.012, across1 - style.stile + 0.012, z0 + 0.012, z1 - 0.012),
              style, rng)


def tilt(degrees, axis=Y):
    """A small roll in the plane of a face looking along `axis`."""
    return Matrix.Rotation(math.radians(degrees), 3, "XY"[axis])


def new_mesh():
    return Mesh()


def finish_part(name, mesh, parent, rng, origin=(0.0, 0.0, 0.0)):
    project_missing_uvs(mesh, rng)
    return add_part(name, mesh, parent, origin)
