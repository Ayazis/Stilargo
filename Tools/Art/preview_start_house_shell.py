"""Builds the start house shell's wall modules, then lays out a facade of them and renders it.

    blender --background --factory-startup --python Tools/Art/preview_start_house_shell.py -- --preview <folder>
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))

import build_start_house_shell as shell
from kit import state
from kit.build import render_view, setup_render_scene
from kit.fidelity import DETAILED
from kit.materials import make_materials

FACADE_HALF = 6
WINDOW_CENTRES = (-3.5, 3.5)
PLINTH_FOOT = 0.0
RENDER_SAMPLES = 24


class Storey:
    """The models one floor of the facade is laid with, and the window's height."""

    def __init__(self, base, piers, window, sills, lintel):
        self.base = base
        self.piers = piers
        self.window, self.window_height = window
        self.sill, self.lintel = sills, lintel


def place(name, position, x_scale=1.0):
    copy = bpy.data.objects[name].copy()
    copy.location = position
    copy.scale = (x_scale, 1.0, 1.0)
    bpy.context.collection.objects.link(copy)


def lay_storey(storey):
    """Panels between the windows, a sill and a lintel panel above and below each window."""
    edges = [-FACADE_HALF]
    for centre in WINDOW_CENTRES:
        edges += [centre - shell.WINDOW_WIDTH / 2, centre + shell.WINDOW_WIDTH / 2]
    edges.append(FACADE_HALF)
    for k, (start, end) in enumerate(zip(edges[::2], edges[1::2])):
        count = max(1, round((end - start) / shell.MODULE_LENGTH))
        width = (end - start) / count
        for i in range(count):
            place(storey.piers[(k + i) % len(storey.piers)], (start + width * (i + 0.5), 0, storey.base),
                  width / shell.MODULE_LENGTH)
    fit = shell.WINDOW_WIDTH / shell.MODULE_LENGTH
    for centre in WINDOW_CENTRES:
        place(storey.sill, (centre, 0, storey.base), fit)
        place(storey.lintel, (centre, 0, storey.base + shell.SILL_SPAN + storey.window_height), fit)
        place(storey.window, (centre, -shell.WALL_FACE, storey.base + shell.SILL_SPAN))


def lay_facade():
    for x in range(1 - FACADE_HALF, FACADE_HALF, 2):
        place("Plinth", (x, 0, PLINTH_FOOT))
        place("StringCourse", (x, 0, shell.BAND_BOTTOM))
    lay_storey(Storey(shell.GROUND_BASE, ("GroundPier", "GroundSpall"), ("GroundWindow", 1.9), "GroundSill", "GroundLintel"))
    lay_storey(Storey(shell.UPPER_BASE, ("Pier", "Spall"), ("UpperWindow", 1.4), "Sill", "Lintel"))


def render_all(folder):
    for obj in [o for o in bpy.data.objects if o.type == "MESH" and o.users_collection and "." not in o.name]:
        obj.hide_render = True
    setup_render_scene()
    bpy.context.scene.cycles.samples = RENDER_SAMPLES
    render_view(folder, "facade", (0, -40, 3.8), (0, 0, 3.8), ortho_scale=14, size=(1500, 760))
    render_view(folder, "facade_angle", (-9, -11, 3.0), (-1.5, 0, 3.6), size=(1100, 900))
    render_view(folder, "ground_window", (3.5, -5, 1.9), (3.5, 0, 1.9), size=(700, 700))
    render_view(folder, "upper_window", (3.5, -5, 5.4), (3.5, 0, 5.4), size=(700, 700))
    render_view(folder, "joint_band", (0, -1.2, 3.46), (0, 0, 3.46), size=(600, 400))
    render_view(folder, "joint_plinth", (0, -1.2, 0.5), (0, 0, 0.5), size=(600, 400))
    render_view(folder, "band_plinth", (-1, -4, 1.9), (-1, 0, 1.9), size=(700, 700))


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make_materials(shell.ROOF)
    state.begin(shell.ROOF, DETAILED)
    shell.build_trim()
    shell.build_panels()
    lay_facade()
    args = sys.argv[sys.argv.index("--") + 1:]
    render_all(args[args.index("--preview") + 1])
