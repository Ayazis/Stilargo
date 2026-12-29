"""Builds a ruined house on a street plot from its plan (kit.street_plan): walls, render, gables, rooms, what is left
of the roof, the chimney and the weeds. A building script gives only the plan; the damage is drawn by hand there, not
rolled, so that each silhouette is designed."""
import math

from kit import state
from kit.build import bevelled_parts, join
from kit.mesh import BEVEL_WIDTH, Mesh
from kit.roof import eave_height, roof_height_at, roof_shape
from kit.roof_holes import RoofHoles
from kit.ruin_grime import paint_ruin_grime
from kit.ruin_parts import sill_spots
from kit.ruined_roof import ChimneyStack, build_ruined_chimney, build_ruined_roof
from kit.shell import BREAST_ABOVE_EAVES
from kit.street_rooms import Rooms, build_rooms
from kit.street_walls import build_gables, build_render_sheets, build_walls
from kit.weeds import floor_spots, foot_spots, ledge_spots

FOOT_SHADE = 0.5
FOOT_DOOR_CLEARANCE = 0.4
FOOT_FAN_CLEARANCE = 0.2
ROOF_SAG = (0.04, 0.12)
DEEP_UNDER_HOLE = 1.5  # metres
PLANT_REACH = 0.7  # how far a fern's fronds spread from its root


class _NoSag:
    """The roof's decay, as kit.ruined_roof reads it."""

    def __init__(self, moss):
        self.sag_metres = ROOF_SAG
        self.moss = moss


class _NoIvy:
    shoots = ()


def build_street_ruin(site, fidelity, roof_moss):
    """The house at a fidelity, joined into one object, and where its weeds grow."""
    state.begin(site.layout, fidelity)
    state.ruin_rng.seed(0)
    detail, stone, masonry, roof, timber, render = (Mesh() for _ in range(6))
    storeys = tuple(Mesh() for _ in site.storeys.floors)
    walls = build_walls(site, detail, stone, masonry)
    build_render_sheets(site, render, walls)
    build_gables(site, detail, walls)
    holes = roof_holes(site)
    rooms = Rooms(site, holes)
    build_rooms(site, (detail, masonry, storeys), walls, rooms)
    masonry.wear_blocks()
    spots = []
    if site.roof is not None:
        spots += build_ruined_roof(roof, timber, None, _NoSag(roof_moss), fallen=holes, slipped=site.roof.slipped)
        sag_ridge(site, (roof, timber))
    if site.chimney is not None:
        spots += build_chimney(site, detail)
    spots += weed_spots(site, walls, rooms)
    if fidelity.is_detailed:
        paint_ruin_grime({index: (wall.grid, wall.ruined) for index, wall in walls.items()}, _NoIvy())
    objects = [*bevelled_parts(stone, detail, masonry),
               timber.to_object("Timber", bevel=BEVEL_WIDTH if fidelity.is_detailed else 0.0),
               roof.to_object("Roof"), render.to_object("Render")]
    objects += [mesh.to_object(f"Storey{k}") for k, mesh in enumerate(storeys)]
    house = join(objects, objects[1], "StreetRuin")
    return house, [spot for spot in spots
                   if not (spot.root[2] > 1.0 and rooms.is_spot(*spot.root[:2], margin=PLANT_REACH))]


def roof_holes(site):
    """What fell of the roof, pushed back from every spot where people stand under the sky; None without a roof."""
    if site.roof is None:
        return None
    drawn = RoofHoles(site.roof.holes)
    # A spot deep under a generous hole needs nothing more; one near the hole's edge gets the roof cut back round it.
    open_spots = tuple((x, y) for _, x, y in site.spots if 0.0 < drawn.depth((x, y)) < DEEP_UNDER_HOLE)
    return RoofHoles(site.roof.holes, open_spots)


def sag_ridge(site, meshes):
    """Lets the ridge down mid-span, the slopes following it, the eaves and verges staying put."""
    sag = site.roof.ridge_sag
    if sag <= 0.0:
        return
    half = site.layout.width / 2
    low = eave_height()
    rise = roof_shape().ridge_run() * math.tan(site.layout.roof_pitch)
    for mesh in meshes:
        for vert in mesh.bm.verts:
            across = max(0.0, 1.0 - (vert.co.x / half) ** 2)
            up = min(max((vert.co.z - low) / rise, 0.0), 1.0)
            vert.co.z -= sag * across * up


def build_chimney(site, mesh):
    """The ruined stack, and the brickwork between the breast below it and its foot. Returns its weed tuft."""
    chimney = site.chimney
    spots = build_ruined_chimney(mesh, chimney.position, chimney.size, chimney.above_ridge)
    breast_top = site.storeys.eaves + BREAST_ABOVE_EAVES
    stack = ChimneyStack(chimney.position, chimney.size, chimney.above_ridge)
    foot = min(stack.base, max(breast_top, roof_height_at(*chimney.position)))
    if foot > breast_top:
        width, depth = chimney.size
        mesh.box((*chimney.position, (breast_top + foot) / 2), (width - 0.02, depth - 0.02, foot - breast_top), "Brick")
    return spots


def weed_spots(site, walls, rooms):
    """Grass and ferns on the broken tops, on the free walls' sills and foot, and on the floors under the sky."""
    spots = []
    for index, wall in walls.items():
        spots += ledge_spots(wall.grid, (index, 601))
        if index not in site.facades:
            continue
        spots += sill_spots(wall.side, wall.ruined)
        spots += foot_spots(wall.side, site.layout.plinth_proud,
                            lambda s, wall=wall: is_bare_foot(site, wall, s), FOOT_SHADE)
    half_w, half_d = rooms.half
    area = (-half_w, half_w, -half_d, half_d)
    for storey in range(1, site.attic + 1):
        for round_ in range(site.overgrowth):
            spots += floor_spots(lambda x, y, storey=storey: rooms.floor_at(storey, x, y), area,
                                 lambda x, y, storey=storey: rooms.is_under_sky(storey, x, y), (603, storey, round_))
    return spots


def is_bare_foot(site, wall, s):
    """Whether nothing grows at the wall's foot at s: a doorway, or where the rubble fans out."""
    point = wall.side.point(s, 0.0, 0.0)
    for fan in site.fans:
        along = (point.x - fan.start[0]) * fan.along[0] + (point.y - fan.start[1]) * fan.along[1]
        out = (point.x - fan.start[0]) * fan.outward[0] + (point.y - fan.start[1]) * fan.outward[1]
        if 0.0 <= along <= fan.length and abs(out) < FOOT_FAN_CLEARANCE:
            return True
    return any(r.opening.left - FOOT_DOOR_CLEARANCE < s < r.opening.right + FOOT_DOOR_CLEARANCE
               for r in wall.ruined if r.opening.kind == "door")


def chimney_top(site, house):
    """The highest point of the standing stack on the built house, or None without a chimney."""
    if site.chimney is None:
        return None
    (x, y), (size_x, size_y) = site.chimney.position, site.chimney.size
    stack = (v.co for v in house.data.vertices
             if abs(v.co.x - x) < size_x / 2 and abs(v.co.y - y) < size_y / 2)
    return tuple(max(stack, key=lambda co: co.z))
