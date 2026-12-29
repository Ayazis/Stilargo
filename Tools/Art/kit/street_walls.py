"""The walls of a ruined street house: their broken tops, what a century carved out of them, the dressed stone of the
free walls, the torn render and the gables."""
from dataclasses import dataclass, replace

from mathutils import Vector

from kit import state
from kit.broken_wall import (CORNERS, THROUGH, TopLine, WallGrid, WallOutline, WallWear, carve_crack,
                             carve_face_losses, carve_lintel_drop, carve_missing_bricks, carve_small_holes,
                             interpolate, merged, notch_top, pier_columns, rag_break, strew_hole_grit)
from kit.damage_plan import trace_crack
from kit.masonry import ARCH_THICK, build_plinth
from kit.mesh import sides
from kit.ruin_grime import ruin_atlas
from kit.ruin_parts import (CORNICE_BELOW, QUOIN_REACH, SURROUND_ABOVE, SURROUND_BELOW, opening_rect)
from kit.ruined_gable import build_gable
from kit.ruined_masonry import (BROKEN, LINTEL_FAILED, SURROUND_REACH, StoneFates, build_frame_remnant,
                                build_ruined_cornice, build_ruined_opening, build_ruined_quoins, quoin_keys,
                                ruined_openings, surround_keys)
from kit.ruined_render import RenderCoat, RuinedRender
from kit.shell import WALL_THICKNESS
from kit.street_plan import PARTY_THICKNESS
from kit.wall_foot import build_debris, build_moss_cushions
from kit.openings import Opening

SPALLED_SHARE = 0.08
SMALL_HOLES = (0, 2)
FACE_LOSSES = (1, 2)
PARTY_RENDER_SHARE = 0.28
FRAME_FRAGMENTS = 2
WALL_PLATE = (0.1, 0.07)  # height, how proud
PLAIN_LINTEL = (0.16, 0.03, 0.16)  # height, how proud, bearing past the opening
PLAIN_SILL = (0.09, 0.09, 0.08)
GABLE_GRIME_BELOW_TOP = 0.05  # a gable reaches past the grime image: its upper brick takes the image's top row
CRACK_SEED = 41


@dataclass(frozen=True)
class Wall:
    side: object
    grid: WallGrid
    ruined: list


class ProfileLine(TopLine):
    """A wall's top drawn by hand as (s, height) points, made ragged like any broken top (kit.broken_wall)."""

    def __init__(self, side, points, eaves):
        super().__init__(side, _NO_PLAN, eaves)
        self.points = points

    def planned_at(self, s):
        if not self.points:
            return self.eaves
        return min(self.eaves, interpolate(self.points, s, self.points[-1][1]))


class _NoPlan:
    corner_breaks, wall_tops = {}, {}


_NO_PLAN = _NoPlan()


def thickness_of(site, side_index):
    """thickness_at(h) for one wall: party walls are thin all the way down."""
    if side_index in site.party_sides:
        return lambda h: PARTY_THICKNESS
    return lambda h: WALL_THICKNESS[site.storeys.of_height(h)]


def outlines_of(site, notches):
    """Every wall's broken top; notches: per side, the openings whose wall fell down to their sills."""
    eaves, pier = site.layout.eaves, max(WALL_THICKNESS)
    columns = {side.index: pier_columns(side.length, pier) for side in sides()}
    tops = {}
    for side in sides():
        points = tuple(sorted((site.along(side.index, position), height)
                              for position, height in site.breaks.get(side.index, ())))
        line = ProfileLine(side, points, eaves)
        tops[side.index] = [line.stepped_at((s0 + s1) / 2) for s0, s1 in columns[side.index]]
        for opening in notches.get(side.index, ()):
            tops[side.index] = [min(top, notch_top(side, opening, (s0 + s1) / 2))
                                for (s0, s1), top in zip(columns[side.index], tops[side.index])]
    for owner, owner_end, other, other_end in CORNERS:
        tops[other][0 if other_end == 0 else -1] = tops[owner][0 if owner_end == 0 else -1]
    return {index: WallOutline(merged(columns[index], tops[index]), eaves) for index in columns}


def openings_of(site, side):
    facade = site.facades.get(side.index)
    if facade is None:
        return []
    holes = []
    for position, storey, ((bottom, height, rise), width), kind in facade.openings:
        opening = Opening(site.along(side.index, position), (site.storeys.floors[storey] + bottom, height, rise),
                          width, kind)
        opening.reveal_depth = thickness_of(site, side.index)(opening.bottom)
        holes.append(opening)
    return holes


def broken_walls(site):
    """Each wall's outline and how its openings fared. An opening the break cut through took the wall above its sill
    with it, so the outlines are notched there and the openings looked at again."""
    holes = {side.index: openings_of(site, side) for side in sides()}

    def fared(side, outlines):
        failed = tuple((index, holes[index][number].s, holes[index][number].bottom)
                       for index, number in site.failed_lintels)
        return ruined_openings(side, holes[side.index], outlines[side.index], failed)

    outlines = outlines_of(site, {})
    notches = {side.index: [r.opening for r in fared(side, outlines) if r.fate == BROKEN] for side in sides()}
    outlines = outlines_of(site, notches)
    return outlines, {side.index: fared(side, outlines) for side in sides()}


def free_walls(site):
    return [side for side in sides() if side.index in site.facades]


def stone_fates(site, outlines, openings):
    """Which surround and corner stones fell. The front door keeps its jambs, so nothing lies in front of it."""
    surrounds = [key for side in free_walls(site) if site.facades[side.index].dressing.surrounds
                 for ruined in openings[side.index] if ruined.fate != BROKEN and ruined.opening.kind != "door"
                 for key in surround_keys(side, ruined)]
    quoins = [key for side in free_walls(site) if site.facades[side.index].dressing.quoins
              for key in quoin_keys(side, outlines[side.index])]
    rng = state.ruin_rng
    lost = rng.sample(surrounds, min(site.stones_lost, len(surrounds)))
    lost += rng.sample(quoins, min(site.quoins_lost, len(quoins)))
    return StoneFates(lost)


def frame_remnants(site, openings):
    """Which windows kept a piece of their frame: (side, index) pairs."""
    candidates = [(index, r.index) for index in site.facades for r in openings[index]
                  if r.fate != BROKEN and r.opening.kind == "window"]
    return set(state.ruin_rng.sample(candidates, min(FRAME_FRAGMENTS, len(candidates))))


def build_walls(site, detail, stone, masonry):
    """Every wall: its brick, broken and carved, and the free walls' stone; returns side index -> Wall."""
    outlines, openings = broken_walls(site)
    fates = (stone_fates(site, outlines, openings), frame_remnants(site, openings))
    walls = {}
    for side in sides():
        ruined = openings[side.index]
        grid = carved_grid(site, side, outlines[side.index], ruined)
        detail.set_uvs(rag_break(detail, grid, grid.build(detail)), ruin_atlas().uv_of(side))
        strew_hole_grit(detail, grid)
        walls[side.index] = Wall(side, grid, ruined)
        if side.index in site.facades:
            dress_wall((detail, stone, masonry), walls[side.index], site.facades[side.index].dressing, fates)
    return walls


def carved_grid(site, side, outline, ruined):
    holes = [r.opening for r in ruined]
    cuts = ([edge for o in holes for edge in (o.left, o.right)],
            [edge for o in holes for edge in (o.bottom, o.top)] + list(site.storeys.floors[1:]))
    grid = WallGrid(side, outline, cuts, thickness_of(site, side.index))
    for r in ruined:
        grid.carve(opening_rect(r.opening), THROUGH)
        if r.fate == LINTEL_FAILED:
            carve_lintel_drop(grid, r.opening)
    if side.index in site.facades:
        wear_free_wall(site, grid, ruined)
    return grid


def covered_by_stone(site, side, ruined):
    """Where dressed stone hides the wall's face, so no brick missing there would show."""
    dressing = site.facades[side.index].dressing
    layout, length, eaves = site.layout, side.length, site.layout.eaves
    areas = []
    if dressing.quoins:
        areas += [(-QUOIN_REACH, QUOIN_REACH, 0.0, eaves), (length - QUOIN_REACH, length + QUOIN_REACH, 0.0, eaves)]
    if dressing.cornice:
        areas.append((0.0, length, eaves - layout.cornice - CORNICE_BELOW, eaves))
    areas += [(r.opening.left - SURROUND_REACH, r.opening.right + SURROUND_REACH, r.opening.bottom - SURROUND_BELOW,
               r.opening.top + ARCH_THICK + SURROUND_ABOVE) for r in ruined if r.fate != BROKEN]
    return tuple(areas)


def wear_free_wall(site, grid, ruined):
    """The cracks, small holes, lost brick faces and missing bricks a century left."""
    index = grid.side.index
    for number, (side_index, start, direction, length) in enumerate(site.cracks):
        if side_index == index:
            state.ruin_rng.seed(CRACK_SEED + number)
            carve_crack(grid, trace_crack(index, start, direction, length, state.ruin_rng))
    sills = tuple((r.opening.left, r.opening.right, r.opening.bottom - SURROUND_BELOW) for r in ruined
                  if r.fate != BROKEN and r.opening.kind == "window")
    wear = WallWear(covered_by_stone(site, grid.side, ruined), sills, site.layout.plinth, SPALLED_SHARE, SMALL_HOLES,
                    FACE_LOSSES)
    carve_small_holes(grid, wear)
    carve_face_losses(grid, wear)
    carve_missing_bricks(grid, wear)


def dress_wall(meshes, wall, dressing, fates):
    """A free wall's stone and timber, with the grit at its foot. fates: the stone fates and the windows that kept a
    piece of their frame."""
    detail, stone, masonry = meshes
    fates, frames = fates
    side, outline = wall.side, wall.grid.outline
    holes = [r.opening for r in wall.ruined]
    build_debris(detail, side, holes)
    if dressing.plinth:
        build_plinth(masonry, side, holes)
        build_moss_cushions(detail, side, holes)
    if dressing.quoins:
        build_ruined_quoins(masonry, side, outline, fates)
    if dressing.cornice:
        build_ruined_cornice(masonry, side, outline)
    else:
        build_wall_plate(detail, side, outline)
    for r in wall.ruined:
        if dressing.surrounds:
            build_ruined_opening(stone if r.opening.kind == "door" else detail, masonry, side, r, outline, fates)
        else:
            build_plain_opening(masonry, side, r)
        if (side.index, r.index) in frames:
            build_frame_remnant(detail, side, r.opening, (side.index, r.index))


def build_wall_plate(mesh, side, outline):
    """The timber under the eaves, where the wall still stands to them."""
    height, proud = WALL_PLATE
    eaves = state.layout.eaves
    for s0, s1, top in outline.stretches:
        if top >= eaves:
            side.box(mesh, (s0 + s1) / 2, eaves - height / 2 + 0.03, proud / 2, (s1 - s0, height, proud), "RotWood")


def build_plain_opening(mesh, side, ruined):
    """A lintel and a sill of one stone each, as a house shows its garden."""
    if ruined.fate == BROKEN:
        return
    opening = ruined.opening
    height, proud, bearing = PLAIN_LINTEL
    if ruined.fate != LINTEL_FAILED:
        side.box(mesh, opening.s, opening.top + height / 2, proud / 2, (opening.width + 2 * bearing, height, proud),
                 "StoneGrime")
    if opening.kind == "window":
        height, proud, bearing = PLAIN_SILL
        side.box(mesh, opening.s, opening.bottom - height / 2, proud / 2,
                 (opening.width + 2 * bearing, height, proud), "StoneGrime")


def build_render_sheets(site, mesh, walls):
    """Render on the free walls, and patches of it on the party walls, which show above a lower neighbour."""
    for indices, share in ((tuple(site.facades), site.render_share), (site.party_sides, PARTY_RENDER_SHARE)):
        render = RuinedRender({index: walls[index].grid for index in indices}, RenderCoat(share=share))
        for index in indices:
            mesh.set_uvs(render.build(mesh, index), ruin_atlas().uv_of(walls[index].side))


def build_gables(site, mesh, walls):
    limit = site.layout.eaves + GABLE_GRIME_BELOW_TOP
    for gable in site.gables:
        wall = walls[gable.side_index]
        profile = tuple(sorted((site.along(gable.side_index, position), height) for position, height in gable.profile))
        faces = build_gable(mesh, wall.side, replace(gable, profile=profile), wall.grid.outline)
        uv_of = ruin_atlas().uv_of(wall.side)
        mesh.set_uvs(faces, lambda p, uv_of=uv_of: uv_of(Vector((p.x, p.y, min(p.z, limit)))))
