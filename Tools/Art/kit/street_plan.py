"""The words a ruined street house is drawn in: its walls, what broke off them, its roof's holes, the floors that fell
and the spots where the game stands people. Metres, in plan: x along the front (the viewer in the street sees -x on
the left), y from the front (negative) to the back."""
from dataclasses import dataclass

from mathutils import Vector, noise

from kit.mesh import BACK, FRONT, LEFT, RIGHT

STOREY = 3.0  # the game stands soldiers at its multiples
SPOT_RADIUS = 0.9  # a floor under a rooftop spot is whole this far round it
FALL_RAGGEDNESS = 0.22
FALL_WAVES = 1.6  # per metre
PARTY_THICKNESS = 0.35
PARTY_OVERLAP = 0.1  # how far past the party line anything may reach


@dataclass(frozen=True)
class Dressing:
    """What a free wall is dressed in: quoins at its ends, a stone cornice (else a timber wall plate), a plinth, and
    stone surrounds round its openings (else a plain lintel and sill)."""

    quoins: bool = True
    cornice: bool = True
    plinth: bool = True
    surrounds: bool = True


GARDEN = Dressing(quoins=False, cornice=False, plinth=False, surrounds=False)


@dataclass(frozen=True)
class Facade:
    """A free wall. openings: (x or y along the wall in plan, storey, ((bottom, height to the spring, rise), width),
    kind)."""

    openings: tuple
    dressing: Dressing = Dressing()


@dataclass(frozen=True)
class Box:
    """A stretch of one floor that fell, ragged at its edges."""

    x0: float
    x1: float
    y0: float
    y1: float

    def holds(self, x, y):
        jitter_x = FALL_RAGGEDNESS * noise.noise(Vector((x * FALL_WAVES, y * FALL_WAVES, 5.1)))
        jitter_y = FALL_RAGGEDNESS * noise.noise(Vector((x * FALL_WAVES, y * FALL_WAVES, 9.7)))
        return self.x0 <= x + jitter_x <= self.x1 and self.y0 <= y + jitter_y <= self.y1


@dataclass(frozen=True)
class Roof:
    """What is left of a roof. holes: polygons of (x, y) that fell; ridge_sag: how far the ridge dropped mid-span;
    slipped: loose tiles per face."""

    holes: tuple
    ridge_sag: float = 0.0
    slipped: int = 14


@dataclass(frozen=True)
class Chimney:
    position: tuple  # (x, y)
    size: tuple  # (along x, along y)
    above_ridge: float = 0.45


@dataclass(frozen=True)
class StreetRuin:
    """One ruined house. facades: side -> Facade for the free walls; the others are party walls. breaks: side -> the
    (x or y, height) points its top broke along (no entry: it stands to the eaves). roof: a Roof, or None where it is
    gone. floor_falls: storey -> Boxes; the attic is the storey above the last. holes: kit.damage_plan.Hole rotted
    through floors. cracks: (side, (s, h), (direction along, up), length). failed_lintels: (side, opening number)."""

    layout: object
    storeys: object
    facades: dict
    breaks: dict
    gables: tuple
    roof: Roof
    floor_falls: dict
    holes: tuple
    partition: tuple  # (from y, to y)
    chimney: Chimney
    heaps: tuple  # kit.rubble.Mound inside
    fans: tuple  # kit.rubble.Fan on the street
    cracks: tuple
    failed_lintels: tuple
    render_share: float
    paint: tuple  # inside paint per storey, linear albedo
    stones_lost: int = 10
    quoins_lost: int = 5
    overgrowth: int = 1  # how many times over the open floors are sown with tufts

    @property
    def party_sides(self):
        return tuple(side for side in (FRONT, RIGHT, BACK, LEFT) if side not in self.facades)

    @property
    def attic(self):
        return len(self.storeys.floors)

    @property
    def attic_height(self):
        return self.attic * STOREY

    @property
    def spots(self):
        """(name, x, y) of the four rooftop spots, a quarter of the width and depth from the middle."""
        x, y = self.layout.width / 4, self.layout.depth / 4
        return (("front-left", -x, -y), ("front-right", x, -y), ("back-right", x, y), ("back-left", -x, y))

    def party_lines(self):
        """(min x, max x, max y) nothing may reach past (kit.party_line)."""
        half_w, half_d = self.layout.width / 2 + PARTY_OVERLAP, self.layout.depth / 2 + PARTY_OVERLAP
        far = 2 * max(self.layout.width, self.layout.depth)
        sides = self.party_sides
        return (-half_w if LEFT in sides else -far, half_w if RIGHT in sides else far,
                half_d if BACK in sides else far)

    def along(self, side_index, position):
        """A plan position (x on the front and back, y on the sides) as metres along that side from its left end."""
        half_w, half_d = self.layout.width / 2, self.layout.depth / 2
        return {FRONT: position + half_w, BACK: half_w - position,
                RIGHT: position + half_d, LEFT: half_d - position}[side_index]

    def has_fallen(self, storey, x, y):
        return any(box.holds(x, y) for box in self.floor_falls.get(storey, ()))
