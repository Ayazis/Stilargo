"""Boston ivy on a ruin: a century of growth climbing its walls from roots at their foot (kit.damage_plan.ivy_roots).

The ivy is lacy curtains of leaves over a dark backing. The backing is the mass (kit.ivy_mass): a thin dark shell
clinging to the wall where its density field says the wall is grown over, with gaps where the brick shows. This module
grows what the backing hides and the cards that fringe it; the cards over its middle are kit.ivy_canopy's:
- the old trunks: from each root, arm-thick stems climb and fork, wandering little and pulled upright, steered towards
  the fuller field. They run behind the shell, which clears them; only where they show (their first TRUNK_SHOWS_BELOW
  metres, and in the gaps between fingers) are they kept as tubes.
- the leaf cards (kit.ivy_atlas's 3 x 2 atlas, leaves at true size) stand STANDOFF off the shell, so the dark depth
  shows between them. Here they fringe the shell's rims: its edges, its fingers' tips, the strands and festoons that
  hang off its lower edges and over openings, and its climbs over the eaves. Every card takes its shading normal from
  the shell next to it, and a `Keep` rank for the coarser Mesh LODs (WildPlants): the outline first.

The ivy is geometry in the game model, in slots of its own that the bake leaves out, built after the bake. Unlike the
weeds it isn't joined into the house: the model holds it as two objects Unity renders on their own, the body (BODY_NAME:
trunks and mass, slots IvyStem and IvyMass) and the leaves (LEAVES_NAME: cards and fallen leaves, slot IvyLeaf). Its
growth is drawn from its own seeded stream, so it is the same on every build.
"""
import math
import random
from dataclasses import dataclass, field, replace

import bmesh
import bpy
from mathutils import Vector

from kit import ivy_atlas
from kit.broken_wall import THROUGH
from kit.ivy_mass import (CLIMB_RIM, GROUND_RIM, THRESHOLD, TRUNK_SHOWS_BELOW, IvyMass, build_mass, cell_at,
                          clear_trunks, ivy_fields)
from kit.materials import TEXTURE_ROOT
from kit.weeds import KEEP_ATTRIBUTE, cutout_material

IVY_LEAF, IVY_STEM, IVY_MASS = "IvyLeaf", "IvyStem", "IvyMass"
BODY_SLOTS = (IVY_STEM, IVY_MASS)
BODY_NAME, LEAVES_NAME = "IvyBody", "IvyLeavesA"  # Unity finds the ivy's renderers by these names
LOOSENESS_UV = "Looseness"  # the leaves' second UV channel: u is how loose a corner is, 0 at the stem, 1 hanging free
ATLAS = "ivy_cards"
MASS_TEXTURE = "ivy_mass"
TEXTURE_EXTENSIONS = (".png", ".jpg")
IVY_SEED = 41
CARD_SEED = 43
STEM_COLOUR = (0.13, 0.1, 0.075)  # grey-brown old wood (linear albedo), for the Blender preview
STEM_ROUGHNESS = 0.85
MASS_ROUGHNESS = 0.6
UP = Vector((0.0, 0.0, 1.0))
# Growth, metres: a step, how far a shoot wanders (radians per step), how hard it is pulled back upright, how hard it
# turns towards the fuller field (radians per unit of field between its two sides, looked at this far either side and
# ahead), how many steps it may run outside the mass, how often it forks (chance per step), how far a fork turns off
# (degrees), and how long each order of shoot grows.
STEP = 0.12
WANDER = 0.12
UPRIGHT_PULL = 0.3
FIELD_PULL = 0.4
FIELD_LOOK = 0.3
STRAY_STEPS = 4
FORK_CHANCE = (0.08, 0.1, 0.0)
FORK_TURN_DEGREES = (30.0, 70.0)
ORDER_LENGTH = ((5.0, 9.5), (2.0, 4.5), (1.0, 2.0))
TRUNKS_PER_ROOT = 2
TRUNK_SPLAY = 0.35  # radians the trunks of a root lean apart
# Thickness: an old trunk's radius at its root, how much of it each fork keeps, and the thinnest shoot.
TRUNK_RADIUS = (0.05, 0.09)
FORK_THICKNESS = 0.45
THINNEST = 0.008
TAPER = 0.4  # a shoot's tip is this share of its base's thickness
# Only the old trunks are tubes (5 sides); a point of them this far inside the mass's field and above
# TRUNK_SHOWS_BELOW is under the shell, and a stretch under it at both ends is pruned.
TUBE_ORDERS = 1
TRUNK_SIDES = 5
STEM_SEGMENT = 0.4  # metres between a stem's rings
HIDDEN_FIELD = 0.0
STEM_OFF_WALL = 0.04  # the shoots run this far off the brick, further where dressed stone stands proud (its 2-3 cm)
OVER_STONE = 0.03
STEER_TRIES = (40.0, -40.0, 80.0, -80.0, 120.0, -120.0)  # degrees a shoot tries turning away from an opening
CORNER_CLEARANCE = 0.05
# A shoot in the mass passing over an opening or a break (this far above it) now and then lets a strand hang over it.
HANG_CHANCE = 0.18
HANG_ABOVE = 0.35
HANG_SWING = 0.3  # radians either side of straight down
HANG_TIP_DEGREES = (5.0, 20.0)
LOWEST_HANG = 0.8  # metres: none hang over the plinth
# Cards on the rims (kit.ivy_atlas: leaves at true size on a card CELL_METRES tall), one every this far along each
# kind of rim (metres), this tall. A mat's middle lies this share of its height out past the rim, so its leaves spill
# over the edge; it is turned off upright by up to this, tipped out by up to that (degrees).
RIM_SPACING = {CLIMB_RIM: (0.15, 0.25), GROUND_RIM: (0.28, 0.42)}
MAT_HEIGHT = (0.6, 0.95)
TIP_HEIGHT = (0.55, 0.85)
DRAPE_HEIGHT = (0.7, 1.2)
RIM_OVERHANG = 0.25
CARD_LIFT = 0.02  # a card on the ground or a climb lies this far over its surface
STANDOFF = (0.03, 0.08)  # metres a card on a flat wall stands off the shell (hanging ends stand further out)
TIP_TURN_DEGREES = 20.0
TIP_SINK = 0.3  # share of a finger tip's card below the rim, rooted in the mass
TIP_REACH_IN = 0.05  # metres off the wall a finger tip's top leans in to
# A mat on an eave climb or the ground is young this share of the time. (No card is autumn coloured: whole cards of it
# read as orange stickers; the red is in single leaves.)
YOUNG_SHARE = 0.3
# Shading: leaves turn up to the sky, so a card's normals lean this far up from the shell's, and wander by this much.
NORMAL_UP = 0.25
NORMAL_JITTER = 0.2
# How long the coarser Mesh LODs keep a card (1 longest; WildPlants): the outline first (drapes, finger tips, climbs),
# then the wall rims, the ground rims last. The shell, its clumps and the trunks are kept whole (1).
KEEP_OUTLINE = 1.0
KEEP_RIM = 0.7
KEEP_GROUND = 0.55
KEEP_SOLID = 1.0
# The shell's flat stretches are merged into larger faces (planar decimation) up to this angle between faces.
DECIMATE_DEGREES = 10.0
DRAPE = "drape"


@dataclass(frozen=True)
class IvyCard:
    """One card: its four corners, their atlas UVs and looseness, the way it faces, the shading normal at each corner,
    how long the coarser Mesh LODs keep it (KEEP_*), the wall it lies on (a side index; None off the walls) and its role (DRAPE
    for hanging strands, which leaf litter gathers under)."""

    corners: tuple
    uvs: tuple
    looseness: tuple
    facing: Vector
    normals: tuple
    keep: float
    wall: int = None
    role: str = ""


@dataclass
class IvyGrowth:
    """What the ivy grew into, in the model's space: every shoot's centreline (points), the visible stretches of the
    old trunks as tubes (points, radii), its cards (IvyCard) and its mass (kit.ivy_mass.IvyMass)."""

    shoots: list = field(default_factory=list)
    trunks: list = field(default_factory=list)
    cards: list = field(default_factory=list)
    mass: IvyMass = None


@dataclass(frozen=True)
class IvyWall:
    """A wall the ivy climbs: its grid of brick cells, the (s0, s1, h0, h1) rectangles where dressed stone stands proud
    of it, and its openings' rectangles."""

    grid: object
    masonry: tuple
    openings: tuple = ()


class Shoot:
    """A shoot on a wall, in the wall's frame: its points (s, h), its order (0 an old trunk) and base radius."""

    def __init__(self, start, heading, order, radius):
        self.points = [start]
        self.heading = heading
        self.order = order
        self.radius = radius


class IvyGrower:
    """Grows the trunks of one wall from its roots, steered by its field, into a shared IvyGrowth."""

    def __init__(self, ivy_field, growth, rng):
        self.field = ivy_field
        self.wall = ivy_field.wall
        self.side = self.wall.grid.side
        self.growth = growth
        self.rng = rng
        self.tubes = []  # (side index, [(s, h, off the wall)], radii) of every kept stretch of trunk

    def grow_from(self, s):
        low, high = TRUNK_RADIUS
        shoots = [Shoot((s, 0.05), (k - (TRUNKS_PER_ROOT - 1) / 2) * TRUNK_SPLAY, 0, self.rng.uniform(low, high))
                  for k in range(TRUNKS_PER_ROOT)]
        while shoots:
            shoot = shoots.pop()
            shoots += self.extend(shoot)
            self.keep(shoot)

    def extend(self, shoot):
        """Grows a shoot to its length, or until it has strayed out of the mass; returns the forks it put out."""
        forks = []
        low, high = ORDER_LENGTH[shoot.order]
        stray = 0
        for _ in range(int(self.rng.uniform(low, high) / STEP)):
            s, h = shoot.points[-1]
            pull = self.field.at(s + FIELD_LOOK, h + FIELD_LOOK) - self.field.at(s - FIELD_LOOK, h + FIELD_LOOK)
            shoot.heading += self.rng.gauss(0.0, WANDER) - shoot.heading * UPRIGHT_PULL + FIELD_PULL * pull
            point = self.next_point(shoot, (s, h))
            if point is None:
                break
            shoot.points.append(point)
            stray = 0 if self.field.is_covered(*point) else stray + 1
            if stray > STRAY_STEPS:
                break
            if stray == 0 and self.is_over_a_gap(point) and self.rng.random() < HANG_CHANCE:
                self.hang(point)
            if shoot.order + 1 < len(ORDER_LENGTH) and self.rng.random() < FORK_CHANCE[shoot.order]:
                turn = math.radians(self.rng.uniform(*FORK_TURN_DEGREES)) * self.rng.choice((-1, 1))
                radius = max(THINNEST, shoot.radius * FORK_THICKNESS)
                forks.append(Shoot(point, shoot.heading + turn, shoot.order + 1, radius))
        return forks

    def next_point(self, shoot, point):
        """The shoot's next point, steering round brick that isn't there; None where it can't go on."""
        for turn in (0.0, *STEER_TRIES):
            heading = shoot.heading + math.radians(turn)
            candidate = (point[0] + math.sin(heading) * STEP, point[1] + math.cos(heading) * STEP)
            if self.has_brick(candidate):
                shoot.heading = heading
                return candidate
        return None

    def has_brick(self, point):
        s, h = point
        if not CORNER_CLEARANCE < s < self.side.length - CORNER_CLEARANCE or h < 0.0:
            return False
        grid = self.wall.grid
        return h < grid.outline.top_at(s) and cell_at(grid, s, h) != THROUGH

    def is_over_a_gap(self, point):
        s, h = point
        return h - HANG_ABOVE > LOWEST_HANG and self.field.is_over_a_gap(s, h, HANG_ABOVE)

    def off_wall(self, point):
        s, h = point
        over_stone = any(s0 < s < s1 and h0 < h < h1 for s0, s1, h0, h1 in self.wall.masonry)
        return STEM_OFF_WALL + (OVER_STONE if over_stone else 0.0)

    def keep(self, shoot):
        """The shoot's centreline, and its stretches that show if it is a trunk or a first fork."""
        if len(shoot.points) < 2:
            return
        self.growth.shoots.append([self.side.point(s, h, self.off_wall((s, h))) for s, h in shoot.points])
        if shoot.order >= TUBE_ORDERS:
            return
        count = len(shoot.points)
        radii = [max(THINNEST, shoot.radius * (1.0 - (1.0 - TAPER) * k / (count - 1))) for k in range(count)]
        for run in self.visible_runs(shoot.points):
            frame = [(*shoot.points[k], self.off_wall(shoot.points[k])) for k in run]
            run_radii = [radii[k] for k in run]
            self.tubes.append((self.side.index, frame, run_radii))
            self.growth.trunks.append(([self.side.point(s, h, off) for s, h, off in frame], run_radii))

    def visible_runs(self, points):
        """The runs of point indices whose stretches are not under the shell at both ends."""
        hidden = [h > TRUNK_SHOWS_BELOW and self.field.at(s, h) >= THRESHOLD + HIDDEN_FIELD for s, h in points]
        runs, run = [], []
        for k in range(len(points) - 1):
            if hidden[k] and hidden[k + 1]:
                if len(run) > 1:
                    runs.append(run)
                run = []
                continue
            if not run:
                run.append(k)
            run.append(k + 1)
        if len(run) > 1:
            runs.append(run)
        return runs

    def hang(self, point):
        """A strand hanging down over an opening from the mass above it."""
        s, h = point
        heading = math.pi + self.rng.uniform(-HANG_SWING, HANG_SWING)
        tip = math.radians(self.rng.uniform(*HANG_TIP_DEGREES))
        look = (self.rng.uniform(*DRAPE_HEIGHT), ivy_atlas.DRAPE, KEEP_OUTLINE)
        card = wall_card(self.field, (s, h, self.field.offset(s, h) + standoff(self.rng)), (heading, tip), look,
                         self.rng)
        self.growth.cards.append(as_drape(card))


def grow_ivy(walls, plan, nature):
    """The ivy on every wall (walls: side index -> IvyWall): its field and trunks from the plan's roots and ivy field,
    and its mass over the walls, round the corners and up the eave climbs. Ground mass (kit.ivy_mass.build_ground_mass)
    and the cards (dress_ivy) come after."""
    fields = ivy_fields(walls, plan, nature)
    growth = IvyGrowth(mass=IvyMass(fields))
    rng = random.Random(IVY_SEED)
    growers = {index: IvyGrower(ivy_field, growth, rng) for index, ivy_field in fields.items()}
    for index, s in plan.ivy_roots:
        growers[index].grow_from(s)
    clear_trunks(fields, [tube for grower in growers.values() for tube in grower.tubes])
    build_mass(growth.mass, plan)
    return growth


def dress_ivy(growth):
    """Cards along the mass's rims on the eave climbs and the ground, one every RIM_SPACING. (The walls' cards follow the
    strands: kit.ivy_canopy.)"""
    rng = random.Random(CARD_SEED)
    due = {kind: rng.uniform(*spacing) for kind, spacing in RIM_SPACING.items()}
    for rim in (rim for rim in growth.mass.shell.rims if rim.kind in due):
        due[rim.kind] -= rim.length
        while due[rim.kind] <= 0.0:
            due[rim.kind] += rng.uniform(*RIM_SPACING[rim.kind])
            growth.cards.append(rim_card(growth.mass, rim, rng))
    lengths = {kind: sum(rim.length for rim in growth.mass.shell.rims if rim.kind == kind) for kind in RIM_SPACING}
    print(f"Ivy: {len(growth.cards)} cards along rims of " + ", ".join(f"{kind} {metres:.0f} m"
                                                                      for kind, metres in lengths.items()))


def rim_card(mass, rim, rng):
    if rim.kind == CLIMB_RIM:
        return surface_card(rim, (rim.normal, KEEP_OUTLINE, CARD_LIFT), rng)
    return surface_card(rim, (rim.normal, KEEP_GROUND, CARD_LIFT), rng)


def standoff(rng):
    return rng.uniform(*STANDOFF)


def tip_card(ivy_field, point, rng):
    """A finger's growing tip: rooted in the mass below the rim, climbing out of it, leaning back in to the wall."""
    s, h = point
    height = rng.uniform(*TIP_HEIGHT)
    foot = (s, h - height * TIP_SINK)
    off = ivy_field.offset(*foot) + CARD_LIFT
    lean = -math.atan2(max(0.0, off - TIP_REACH_IN), height)
    heading = math.radians(rng.uniform(-TIP_TURN_DEGREES, TIP_TURN_DEGREES))
    return wall_card(ivy_field, (*foot, off), (heading, lean), (height, ivy_atlas.TIP, KEEP_OUTLINE), rng)


def drape_card(ivy_field, point, rng):
    """A strand hanging from the mass's edge at point, down over the wall or a gap."""
    s, h = point
    heading = math.pi + rng.uniform(-HANG_SWING, HANG_SWING)
    tip = math.radians(rng.uniform(*HANG_TIP_DEGREES))
    look = (rng.uniform(*DRAPE_HEIGHT), ivy_atlas.DRAPE, KEEP_OUTLINE)
    return as_drape(wall_card(ivy_field, (s, h, ivy_field.offset(s, h) + standoff(rng)), (heading, tip), look, rng))


def as_drape(card):
    return replace(card, role=DRAPE)


def wall_card(ivy_field, anchor, angles, look, rng, normal=None):
    """A card on a wall: its cell's anchor at (s, h, off the wall); growing the way heading (radians off upright, in the
    wall's plane) points and tipped out from the wall by tip (radians); look: its height, atlas cell and keep. Its
    normals lean from the shell's (or `normal`) up to the sky."""
    s, h, off = anchor
    (heading, tip), (height, cell, keep) = angles, look
    side = ivy_field.side
    in_wall = side.along * math.sin(heading) + UP * math.cos(heading)
    axis = (in_wall * math.cos(tip) + side.outward * math.sin(tip)).normalized()
    across = in_wall.cross(side.outward).normalized()
    shape = card_corners(side.point(s, h, off), (axis, across), height, cell)
    shell_normal = normal if normal is not None else ivy_field.normal(s, h)
    shading = (shell_normal + UP * NORMAL_UP + jitter(rng)).normalized()
    return IvyCard(*shape, side.outward, (shading,) * 4, keep, side.index)


def surface_card(rim, look, rng):
    """A mat lying on the shell off the walls (an eave climb, the ground mass), spilling over its rim. look: the normal
    it lies across, its keep and how far it lies over the shell."""
    plane_normal, keep, lift = look
    height = rng.uniform(*MAT_HEIGHT)
    middle = rim.point + rim.outward * RIM_OVERHANG * height + plane_normal * lift
    hint = UP - plane_normal * UP.dot(plane_normal)
    if hint.length < 1e-3:
        hint = rim.outward - plane_normal * rim.outward.dot(plane_normal)
    yaw = math.radians(rng.uniform(0.0, 360.0))
    axis = hint.normalized()
    axis = (axis * math.cos(yaw) + plane_normal.cross(axis) * math.sin(yaw)).normalized()
    across = axis.cross(plane_normal).normalized()
    cell = ivy_atlas.YOUNG_MAT if rng.random() < YOUNG_SHARE else ivy_atlas.EDGE_MAT
    shape = card_corners(middle, (axis, across), height, cell)
    shading = (rim.normal + UP * NORMAL_UP + jitter(rng)).normalized()
    return IvyCard(*shape, plane_normal, (shading,) * 4, keep, rim.wall)


def jitter(rng):
    return Vector([rng.uniform(-NORMAL_JITTER, NORMAL_JITTER) for _ in range(3)])


def card_frame_uvs(cell):
    """A cell's leafy part as a card's four corners in cell units and their atlas UVs."""
    u0, v0, u1, v1 = cell.uv_rect()
    lu0, lv0, lu1, lv1 = cell.leafy
    grid = ((lu0, lv0), (lu1, lv0), (lu1, lv1), (lu0, lv1))
    return grid, tuple((u0 + (u1 - u0) * cu, v0 + (v1 - v0) * cv) for cu, cv in grid)


def card_corners(anchor, frame, height, cell):
    """A card's four corners, UVs and looseness: its cell's (kit.ivy_atlas.AtlasCell) anchor at `anchor`, growing along frame's
    axis, as wide across as its leafy part is for this height."""
    axis, across = frame
    anchor_u, anchor_v = cell.anchor
    lu0, lv0, lu1, lv1 = cell.leafy
    width = height * cell.leafy_aspect()
    grid, uvs = card_frame_uvs(cell)
    corners = tuple(anchor + across * (cu - anchor_u) / (lu1 - lu0) * width
                    + axis * (cv - anchor_v) / (lv1 - lv0) * height for cu, cv in grid)
    return corners, uvs, cell.corner_looseness(grid)


def build_ivy_body(growth):
    """BODY_NAME: the old trunks (IVY_STEM) and the dark mass (IVY_MASS), which the LODs always keep."""
    mesh = bmesh.new()
    uv = mesh.loops.layers.uv.new("UVMap")
    for points, radii in growth.trunks:
        build_stem(mesh, (points, radii), TRUNK_SIDES)
    if growth.mass is not None:
        build_shell(mesh, uv, growth.mass.shell)
    data = mesh_data(mesh, BODY_NAME)
    store_keep(data, [KEEP_SOLID] * len(data.polygons))
    data.materials.append(stem_material())
    data.materials.append(mass_material())
    return linked_object(data)


def build_ivy_leaves(growth):
    """LEAVES_NAME: the cards and fallen leaves (IVY_LEAF) with their bent normals; in KEEP_ATTRIBUTE how long the LODs
    keep each, and in LOOSENESS_UV how loose each corner is."""
    mesh = bmesh.new()
    layers = (mesh.loops.layers.uv.new("UVMap"), mesh.loops.layers.uv.new(LOOSENESS_UV))
    loop_normals = [normal for card in growth.cards for normal in build_card(mesh, layers, card)]
    data = mesh_data(mesh, LEAVES_NAME)
    data.normals_split_custom_set(loop_normals)
    store_keep(data, [card.keep for card in growth.cards])
    data.materials.append(cutout_material(IVY_LEAF, load_atlas("albedo"), (atlas_path("normal"), (1.0, 1.0, 1.0))))
    return linked_object(data)


def build_card(mesh, layers, card):
    """The card's face, wound to face its way; returns its corners' shading normals in the face's order. layers: the
    atlas and looseness UV layers."""
    corners, uvs, looseness, normals = card.corners, card.uvs, card.looseness, card.normals
    if (corners[1] - corners[0]).cross(corners[2] - corners[0]).dot(card.facing) < 0:
        corners, uvs, looseness, normals = corners[::-1], uvs[::-1], looseness[::-1], normals[::-1]
    face = mesh.faces.new([mesh.verts.new(corner) for corner in corners])
    atlas_uv, looseness_uv = layers
    for loop, coordinate, loose in zip(face.loops, uvs, looseness):
        loop[atlas_uv].uv = coordinate
        loop[looseness_uv].uv = (loose, 0.0)
    return normals


def mesh_data(mesh, name):
    data = bpy.data.meshes.new(name)
    mesh.to_mesh(data)
    mesh.free()
    return data


def linked_object(data):
    """An object named like its mesh data, in the scene."""
    obj = bpy.data.objects.new(data.name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def build_shell(mesh, uv, shell):
    """The mass's faces, welded, smooth, with their lumps' UVs; its flat stretches merged, then triangulated."""
    verts = {key: mesh.verts.new(position) for key, position in shell.points.items()}
    faces = []
    for keys, uvs in shell.faces:
        corners = [(verts[key], coordinate) for key, coordinate in zip(keys, uvs)]
        corners = [corner for k, corner in enumerate(corners) if corner[0] is not corners[k - 1][0]]
        face_verts = [vert for vert, _ in corners]
        if len(set(face_verts)) < 3 or mesh.faces.get(face_verts) is not None:
            continue
        face = mesh.faces.new(face_verts)
        face.material_index = BODY_SLOTS.index(IVY_MASS)
        face.smooth = True
        for loop, (_, coordinate) in zip(face.loops, corners):
            loop[uv].uv = coordinate
        faces.append(face)
    used = list({vert for face in faces for vert in face.verts})
    bmesh.ops.delete(mesh, geom=[vert for vert in verts.values() if not vert.link_faces], context="VERTS")
    edges = list({edge for face in faces for edge in face.edges})
    merged = bmesh.ops.dissolve_limit(mesh, angle_limit=math.radians(DECIMATE_DEGREES), use_dissolve_boundaries=False,
                                      verts=used, edges=edges, delimit={"UV"})
    shell_faces = [face for face in merged["region"] if face.is_valid]
    shell_faces += [face for face in faces if face.is_valid and face not in shell_faces]
    before = len(faces)
    bmesh.ops.triangulate(mesh, faces=shell_faces)
    print(f"Ivy mass: {before} faces built, {len([f for f in mesh.faces if f.material_index == BODY_SLOTS.index(IVY_MASS)])}"
          " triangles after merging its flat stretches")


def store_keep(data, face_keeps):
    """Each face's keep in KEEP_ATTRIBUTE (red) on its corners."""
    keep_attribute = data.color_attributes.new(KEEP_ATTRIBUTE, "BYTE_COLOR", "CORNER")
    for polygon, keep in zip(data.polygons, face_keeps):
        for k in polygon.loop_indices:
            keep_attribute.data[k].color_srgb = (keep, 0.0, 0.0, 1.0)


def build_stem(mesh, stem, sides):
    """A tube along the stem's points, a ring every STEM_SEGMENT, closed to a point at its tip."""
    points, radii = stem
    every = max(1, round(STEM_SEGMENT / STEP))
    kept = list(range(0, len(points), every))
    if kept[-1] != len(points) - 1:
        kept.append(len(points) - 1)
    rings = []
    for n, k in enumerate(kept):
        point = points[k]
        tangent = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized()
        normal = tangent.orthogonal().normalized()
        binormal = tangent.cross(normal)
        if n == len(kept) - 1:
            rings.append([mesh.verts.new(point)])
            continue
        rings.append([mesh.verts.new(point + (normal * math.cos(a) + binormal * math.sin(a)) * radii[k])
                      for a in (2 * math.pi * j / sides for j in range(sides))])
    for ring, following in zip(rings, rings[1:]):
        for j in range(sides):
            nxt = (j + 1) % sides
            verts = [ring[j], ring[nxt], following[0]] if len(following) == 1 else \
                [ring[j], ring[nxt], following[nxt], following[j]]
            face = mesh.faces.new(verts)
            face.material_index = BODY_SLOTS.index(IVY_STEM)
            face.smooth = True


def atlas_path(role):
    return TEXTURE_ROOT / ATLAS / f"{ATLAS}_{role}.png"


def load_atlas(role):
    return bpy.data.images.load(str(atlas_path(role).resolve()))


def mass_texture_path(role):
    """The ivy mass tile's map for a role (make_ivy_mass_texture.py), whichever image format it was written in."""
    folder = TEXTURE_ROOT / MASS_TEXTURE
    for extension in TEXTURE_EXTENSIONS:
        path = folder / f"{MASS_TEXTURE}_{role}{extension}"
        if path.exists():
            return path
    raise FileNotFoundError(f"No {role} map for {MASS_TEXTURE} in {folder}: run make_ivy_mass_texture.py")


def stem_material():
    material = bpy.data.materials.new(IVY_STEM)
    material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*STEM_COLOUR, 1.0)
    bsdf.inputs["Roughness"].default_value = STEM_ROUGHNESS
    return material


def mass_material():
    """The dark backing: the ivy_mass tile (dark leaves over the cavity) through the shell's UVs, as Unity's IvyMass look
    (HDRP/Lit)."""
    material = bpy.data.materials.new(IVY_MASS)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(mass_texture_path("albedo").resolve()))
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    normal_image = nodes.new("ShaderNodeTexImage")
    normal_image.image = bpy.data.images.load(str(mass_texture_path("normal").resolve()))
    normal_image.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(normal_image.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = MASS_ROUGHNESS
    return material
