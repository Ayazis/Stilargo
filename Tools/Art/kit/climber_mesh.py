"""The opaque part of a climber patch: its shell (kit.ivy_mass's marching and kit.ivy's shell mesh, over any surface)
and its old stems, in the IvyStem and ClimberMass slots. Shown near and far.

A surface maps the patch's (u, v, d) to model space: u along, v up, d off the wall. The shell's edge lies RIM_OFFSET
off the surface, so it closes against it.
"""
import math

import bmesh
import bpy
import numpy as np
from mathutils import Vector

from kit import ivy
from kit.ivy_mass import RIM_OFFSET, THRESHOLD, MassShell, build_wall_shell, smooth
from kit.materials import TEXTURE_ROOT

MASS_SLOT = "ClimberMass"
MASS_TEXTURE = "climber_mass"
MASS_ROUGHNESS = 0.65

WALL_NORMAL = Vector((0.0, -1.0, 0.0))
ALONG = Vector((1.0, 0.0, 0.0))
UP = Vector((0.0, 0.0, 1.0))
CORNER_HALF_ARC = 0.15  # metres of u either side of a corner that turn round it
EAVE_HALF_ARC = 0.1  # metres of v either side of an eave that turn from its fascia onto the roof
# The shell: metres off the surface where the field is full, what a clump adds at most, the deepest it may stand, and
# how much field above THRESHOLD it takes to get there.
BASE_DEPTH = 0.06
SHELL_DEPTH = 0.25
FULL_FIELD = 0.4
NORMAL_STEP = 0.07
FIRST_CELL = 0.11  # metres; grown by CELL_GROWTH until the shell fits its triangle budget
CELL_GROWTH = 1.06
STEM_SIDES = 4
STEM_TAPER = 0.45
# Metres up the wall the old stems lie bare on the mass before they sink under it, over the last of it.
TRUNK_SHOWS_BELOW = 1.6
TRUNK_SINKS_OVER = 0.5
STEM_BURIED = 0.03
DEEPEST_STEM = 0.34  # its outer side, so the stems keep to the patch's standoff


class Wall:
    """A flat wall in the XZ plane, grown out of along -Y."""

    def point(self, u, v, d):
        return Vector((u, -d, v))

    def normal(self, u, v):
        return WALL_NORMAL


class OuterCorner:
    """Two walls meeting at the origin: u < 0 on the front wall (grown along -Y), u > 0 on the right wall (along +X),
    turning round the edge between them."""

    def point(self, u, v, d):
        normal = self.normal(u, v)
        foot = ALONG * min(u + CORNER_HALF_ARC, 0.0) + Vector((0.0, 1.0, 0.0)) * max(u - CORNER_HALF_ARC, 0.0)
        return foot + normal * d + UP * v

    def normal(self, u, v):
        turn = min(max((u + CORNER_HALF_ARC) / (2 * CORNER_HALF_ARC), 0.0), 1.0) * math.pi / 2
        return Vector((math.sin(turn), -math.cos(turn), 0.0))


class RoofFromEave:
    """A roof rising from an eave at the origin: v > 0 up the slope, v < 0 hanging down over the fascia."""

    def __init__(self, pitch_degrees):
        pitch = math.radians(pitch_degrees)
        self.slope = Vector((0.0, math.cos(pitch), math.sin(pitch)))
        self.pitch = pitch

    def point(self, u, v, d):
        foot = self.slope * v if v > 0.0 else UP * v
        return ALONG * u + foot + self.normal(u, v) * d

    def normal(self, u, v):
        turn = min(max((v + EAVE_HALF_ARC) / (2 * EAVE_HALF_ARC), 0.0), 1.0)
        rise = turn * (math.pi / 2 - self.pitch)
        return Vector((0.0, -math.cos(rise), math.sin(rise)))


class ShellField:
    """What kit.ivy_mass.build_wall_shell reads of a wall's field, for a patch: the coverage sampled on a grid of
    `cell` metres, and how far the shell stands off the surface there."""

    class Side:
        index = 0

        def __init__(self):
            self.along, self.outward = ALONG, WALL_NORMAL

    def __init__(self, surface, coverage, clumps, cell):
        rect = coverage.rect
        self.surface = surface
        self.coverage = coverage
        self.clumps = clumps
        self.side = ShellField.Side()
        self.ss = np.linspace(rect.u0, rect.u1, max(2, round((rect.u1 - rect.u0) / cell)) + 1)
        self.hs = np.linspace(rect.v0, rect.v1, max(2, round((rect.v1 - rect.v0) / cell)) + 1)
        self.values = np.array([[coverage.at(u, v) for u in self.ss] for v in self.hs])
        self.clearance = np.zeros_like(self.values)

    def over_stone(self, u, v):
        return 0.0

    def lift(self, u, v):
        """What the clumps add at (u, v): each a dome."""
        return max((height * max(0.0, 1.0 - ((u - a) ** 2 + (v - b) ** 2) / radius ** 2)
                    for a, b, radius, height in self.clumps), default=0.0)

    def offset(self, u, v):
        full = smooth((self.coverage.at(u, v) - THRESHOLD) / FULL_FIELD)
        body = min(BASE_DEPTH + self.lift(u, v), SHELL_DEPTH)
        return RIM_OFFSET + (body - RIM_OFFSET) * full

    def world(self, u, v, d):
        return self.surface.point(u, v, d)

    def normal(self, u, v):
        step = NORMAL_STEP
        point = lambda a, b: self.surface.point(a, b, self.offset(a, b))
        along = point(u + step, v) - point(u - step, v)
        up = point(u, v + step) - point(u, v - step)
        normal = along.cross(up).normalized()
        return normal if normal.dot(self.surface.normal(u, v)) > 0 else -normal


def build_shell_mesh(surface, coverage, clumps, triangle_budget):
    """A bmesh of the shell, on the finest grid that fits the budget, and its ShellField and MassShell (with rims)."""
    cell = FIRST_CELL
    while True:
        field = ShellField(surface, coverage, clumps, cell)
        shell = MassShell()
        build_wall_shell(shell, field)
        mesh = bmesh.new()
        ivy.build_shell(mesh, mesh.loops.layers.uv.new("UVMap"), shell)
        if len(mesh.faces) <= triangle_budget:
            return mesh, field, shell
        mesh.free()
        cell *= CELL_GROWTH


def stem_depth(shell_depth, v, radius):
    """Lying on the shell low down, where the old wood shows, and under it higher up."""
    bare = smooth((TRUNK_SHOWS_BELOW - v) / TRUNK_SINKS_OVER)
    return min(STEM_BURIED + (shell_depth + radius * 0.5 - STEM_BURIED) * bare, DEEPEST_STEM - radius)


def add_stems(mesh, surface, trunks, offset):
    """The old stems as tubes (trunks: ((u, v) points, base radius)); offset(u, v): how far the shell stands."""
    for points, radius in trunks:
        radii = [radius * (1.0 - (1.0 - STEM_TAPER) * k / len(points)) for k in range(len(points))]
        path = [surface.point(p.x, p.y, stem_depth(offset(p.x, p.y), p.y, r)) for p, r in zip(points, radii)]
        ivy.build_stem(mesh, (path, radii), STEM_SIDES)


def shell_object(mesh, name):
    """The shell and stems as an object with the ivy's stem material and the climbers' mass material."""
    obj = ivy.linked_object(ivy.mesh_data(mesh, name))
    for slot, make in ((ivy.IVY_STEM, ivy.stem_material), (MASS_SLOT, mass_material)):
        obj.data.materials.append(bpy.data.materials.get(slot) or make())
    return obj


def mass_material():
    material = bpy.data.materials.new(MASS_SLOT)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    albedo, normal = (nodes.new("ShaderNodeTexImage") for _ in range(2))
    folder = (TEXTURE_ROOT / MASS_TEXTURE).resolve()
    albedo.image = bpy.data.images.load(str(folder / f"{MASS_TEXTURE}_albedo.jpg"))
    normal.image = bpy.data.images.load(str(folder / f"{MASS_TEXTURE}_normal.jpg"))
    normal.image.colorspace_settings.name = "Non-Color"
    normal_map = nodes.new("ShaderNodeNormalMap")
    links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(normal.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = MASS_ROUGHNESS
    return material


def stem_triangles(surface, trunks):
    mesh = bmesh.new()
    add_stems(mesh, surface, trunks, lambda u, v: 0.0)
    count = sum(len(face.verts) - 2 for face in mesh.faces)
    mesh.free()
    return count
