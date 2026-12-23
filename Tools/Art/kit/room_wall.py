"""One wall module of a long-abandoned house: two layers of weathered brick (kit.old_brickwork), and on its room faces
what is left of the plaster (kit.torn_plaster).

A module runs along x, centred; its front face looks along -Y, its back along +Y and its foot is at z = 0. Every
module of a house tiles with every other: courses are laid from the floor up, the bricks that straddle a joint are the
same in every module, and a sheet of plaster that is held at a joint reaches the same heights on both sides of it."""
from dataclasses import dataclass, replace

from kit.mesh import Mesh
from kit.old_brickwork import BACK_SIDE, COURSE, FRONT_SIDE, Brickwork, FaceDamage, Masonry, WallTop, whole_top
from kit.torn_plaster import PlasterBuilder, Sheet, SheetField
from kit.wall_hole import break_edges

FACADE_DEPTH = 0.1  # how far a face's bricks stand from the wall's centre line: bare brick is the facade
ROOM_DEPTH = 0.069  # a room face's bricks stand back by the plaster's thickness
TIMBER_HEIGHT = 0.1
TIMBER_BACK = 0.072
TIMBER_SLOT = "RotWood"


@dataclass(frozen=True)
class Face:
    """One side of a wall. paint: the room face's slot (none: a bare facade). sheet: the plaster left on it."""

    depth: float
    paint: str = None
    sheet: Sheet = None


FACADE = Face(FACADE_DEPTH)


def room_face(paint, sheet=None):
    return Face(ROOM_DEPTH, paint, sheet)


@dataclass(frozen=True)
class WallSpec:
    """One module. base: the height of its foot above the floor (a lintel hangs high). top: how its courses stand
    (none: whole to its height). has_timber: a lintel beam shows along the foot of its room faces. bulges, losses:
    on the facade. cracks: stepped, through the whole wall. moss: the share of the top it grows on. gaps: patches of the
    facade where bricks have dropped out. hole: the shape broken right through (kit.wall_hole.HoleShape or
    kit.wall_break.HoleOutline). back_damage: what the back has lost. breaks: (front, back) regions where bricks are
    gone and the plaster with them. closed_above: the course from which the top has broken down."""

    length: float
    height: float
    front: Face
    back: Face
    seed: int
    base: float = 0.0
    top: WallTop = None
    has_timber: bool = False
    bulges: tuple = ()
    losses: tuple = ()
    cracks: tuple = ()
    moss: float = 0.0
    gaps: tuple = ()
    hole: object = None
    back_damage: FaceDamage = FaceDamage()
    breaks: tuple = ((), ())
    closed_above: int = None


class WallBuilder:
    def __init__(self, spec):
        self.spec, self.mesh = spec, Mesh()
        self.faces = {FRONT_SIDE: spec.front, BACK_SIDE: spec.back}
        self.hole = None if spec.hole is None else spec.hole.open_in(spec.length, spec.seed)
        self.fields = {side: SheetField(self._torn_back(side, face.sheet), spec.length,
                                        spec.seed * 1.31 + (side + 2) * 17.7)
                       for side, face in self.faces.items() if face.sheet is not None}

    def build(self):
        """The module's mesh and the share of each face still under plaster, front first."""
        brickwork = Brickwork(self.mesh, self._masonry(), self._is_hidden)
        brickwork.build()
        if self.hole is not None:
            break_edges(self.mesh, self.hole, brickwork.tones)
        shares = tuple(self._plaster(side, brickwork.crack_paths) for side in (FRONT_SIDE, BACK_SIDE))
        if self.spec.has_timber:
            self._timber()
        return self.mesh, shares

    def _masonry(self):
        spec = self.spec
        top = spec.top or whole_top(spec.length, spec.height)
        return Masonry(spec.length, spec.height, spec.base, spec.seed,
                       {side: face.depth for side, face in self.faces.items()}, top, spec.bulges, spec.losses,
                       spec.cracks, spec.moss, spec.gaps, self.hole, spec.back_damage, spec.closed_above)

    def _torn_back(self, side, sheet):
        if self.hole is not None:
            sheet = self.hole.torn_back(sheet, side)
        broken = self.spec.breaks[0 if side == FRONT_SIDE else 1]
        return replace(sheet, breaks=sheet.breaks + broken)

    def _is_hidden(self, side, span, z_span):
        if self.spec.has_timber and z_span[0] < TIMBER_HEIGHT - 0.01 and self.faces[side].paint is not None:
            return True
        field = self.fields.get(side)
        return field is not None and field.covers(span, (z_span[0] + self.spec.base, z_span[1] + self.spec.base))

    def _plaster(self, side, crack_paths):
        if side not in self.fields:
            return 0.0
        builder = PlasterBuilder(self.mesh, self.fields[side], self.faces[side].paint, side)
        share = builder.build(self.spec.base, self.spec.height)
        for path in crack_paths:
            builder.crack([(x, self.spec.base + (row + 0.5) * COURSE) for row, (x, _) in sorted(path.items())])
        return share

    def _timber(self):
        """The beam over an opening, shown on the room faces where the plaster has gone from it."""
        front = -TIMBER_BACK if self.spec.front.paint is not None else 0.004
        self.mesh.box((0.0, (front + TIMBER_BACK) / 2, TIMBER_HEIGHT / 2),
                      (self.spec.length, TIMBER_BACK - front, TIMBER_HEIGHT - 0.004), TIMBER_SLOT)


def build_wall(spec):
    return WallBuilder(spec).build()
