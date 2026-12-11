"""How far gone a ruined building is: a profile a layout script opts into. Ruin.NONE, the default, leaves it intact.
kit.damage_plan turns a profile into where on one building the damage is. Lengths in metres, shares 0-1."""
from dataclasses import dataclass


@dataclass(frozen=True)
class Corner:
    """A corner of the footprint by the signs of its x and y: -1 is left or front, +1 right or back."""

    x: int
    y: int


FRONT_LEFT = Corner(-1, -1)


@dataclass(frozen=True)
class RoofDecay:
    """moss: how moss grew on what is left (a kit.materials.RoofMoss), or None for the moss cover's height bands."""

    fallen: Corner
    surviving_share: float
    sag_metres: tuple
    missing_tiles: float
    broken_rafters: tuple
    moss: object = None


@dataclass(frozen=True)
class ShellDecay:
    """collapsed_corner has fallen down to the floor of storey collapse_down_to_storey (0 is the ground floor).
    paint_per_storey: the faded inside paint of each storey, linear albedo."""

    collapsed_corner: Corner
    collapse_down_to_storey: int
    corner_reach_share: tuple
    wall_top_loss_metres: tuple
    paint_per_storey: tuple


@dataclass(frozen=True)
class FloorDecay:
    sag_metres: tuple
    rot_holes: tuple
    carries_fallen_roof: bool


@dataclass(frozen=True)
class WallDecay:
    """small_holes and face_losses: how many small holes through the wall and patches of lost brick face each wall
    has (a range); scar_sprays: sprays of old shrapnel and bullet scars, the first around the shell crater."""

    mortar_erosion_metres: float
    spalled_brick_share: float
    shell_hits: int
    wide_cracks: int
    quoins_lost: int
    small_holes: tuple = (0, 0)
    face_losses: tuple = (0, 0)
    scar_sprays: int = 0


@dataclass(frozen=True)
class OpeningDecay:
    frame_fragments: int
    lintel_collapses: int
    surround_stones_lost: int
    has_door: bool


@dataclass(frozen=True)
class Overgrowth:
    """ivy_cover: the most of its standing wall any wall is grown over with ivy (the concept shows lacy curtains, not a
    blanket); ivy_mass_offset_metres: how far the ivy's mass stands off the wall where it is full (kit.ivy_mass);
    swallowed_openings and eave_climbs: how many openings it half swallowed and how often it climbed over the eaves
    onto the roof (ranges, drawn in kit.damage_plan)."""

    ivy_cover: float
    wall_top_plants: int
    soil_build_up_metres: tuple
    ivy_mass_offset_metres: tuple = (0.02, 0.12)
    swallowed_openings: tuple = (0, 0)
    eave_climbs: tuple = (0, 0)


@dataclass(frozen=True)
class Ruin:
    roof: RoofDecay = None
    shell: ShellDecay = None
    floors: FloorDecay = None
    walls: WallDecay = None
    openings: OpeningDecay = None
    nature: Overgrowth = None

    @property
    def is_intact(self):
        return self == Ruin.NONE


Ruin.NONE = Ruin()
