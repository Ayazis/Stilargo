"""A worn 1970s rifle of wood and steel, lying on its side, and its curved magazines."""
import math

from mathutils import Matrix, Vector

from kit.props import at, box, lathe, move_since, new_mesh, rod, tube
from kit.swept_tube import bent_tube
from remains_civic_parts import prism, sweep

STEEL, WORN, WOOD = "Iron", "CastIron", "Wood"


def _mark(mesh):
    mesh.bm.verts.ensure_lookup_table()
    return len(mesh.bm.verts)


def _rounded(half_across, half_thick):
    a, b = half_across, half_thick
    return ((-a, -b * 0.5), (-a * 0.7, -b), (a * 0.7, -b), (a, -b * 0.5), (a, b * 0.5), (a * 0.7, b),
            (-a * 0.7, b), (-a, b * 0.5))


def _magazine_path(start):
    """The centre line of a curved magazine hanging from `start` (x, z), sweeping forward."""
    x, z = start
    return [Vector((x + 0.105 * t * t, 0.0, z - 0.19 * t + 0.015 * t * t)) for t in (i / 10 for i in range(11))]


def _magazine(mesh, start):
    path = _magazine_path(start)
    sweep(mesh, path, _rounded(0.031, 0.013), STEEL, up=(0.0, 1.0, 0.0))
    # Pressed ribs on both cheeks and the floor plate.
    for side in (-0.0135, 0.0135):
        for offset in (-0.012, 0.012):
            tube(mesh, [p + Vector((offset, side, 0.0)) for p in path[1:-1]], 0.0028, STEEL, 5)
    end, before = path[-1], path[-2]
    way = (end - before).normalized()
    sweep(mesh, [end - way * 0.004, end + way * 0.012], _rounded(0.037, 0.016), WORN, up=(0.0, 1.0, 0.0))


def _stock(mesh):
    outline = [(0.0, -0.118), (0.034, -0.122), (0.20, -0.055), (0.262, -0.048), (0.262, 0.012), (0.20, 0.012),
               (0.03, -0.004), (0.0, -0.014)]
    prism(mesh, outline, 0.042, WOOD, bevel=0.011)
    prism(mesh, [(-0.012, -0.12), (0.004, -0.121), (0.004, -0.012), (-0.012, -0.012)], 0.043, WORN,
          bevel=0.004)
    rod(mesh, (0.075, -0.022, -0.06), (0.075, 0.022, -0.06), 0.008, STEEL, 8)


def _receiver(mesh):
    prism(mesh, [(0.252, -0.05), (0.365, -0.052), (0.49, -0.044), (0.49, 0.016), (0.252, 0.016)], 0.036, STEEL,
          bevel=0.0035)
    cover = [(0.02 * math.cos(a), 0.018 * math.sin(a)) for a in (math.radians(20 * i) for i in range(10))]
    sweep(mesh, [(0.262, 0.0, 0.015), (0.43, 0.0, 0.015)], cover, STEEL)
    prism(mesh, [(0.438, 0.016), (0.50, 0.016), (0.50, 0.044), (0.478, 0.05), (0.444, 0.036)], 0.03, STEEL,
          bevel=0.003)
    box(mesh, (0.075, 0.004, 0.009), WORN, at(0.39, -0.021, 0.004), chamfer=0.001)
    rod(mesh, (0.415, -0.018, 0.012), (0.415, -0.046, 0.012), 0.0055, STEEL, 8)
    for x in (0.27, 0.31, 0.465):
        rod(mesh, (x, -0.02, -0.03), (x, 0.02, -0.03), 0.0045, WORN, 7)


def _grip_and_trigger(mesh):
    prism(mesh, [(0.262, -0.146), (0.304, -0.156), (0.332, -0.048), (0.282, -0.048)], 0.03, WOOD, bevel=0.01)
    bent_tube(mesh, ((0.322, 0.0, -0.05), (0.335, 0.0, -0.093), (0.405, 0.0, -0.09), (0.425, 0.0, -0.047)), 0.0042,
              STEEL, bend_radius=0.02, sides=7)
    bent_tube(mesh, ((0.355, 0.0, -0.05), (0.353, 0.0, -0.068), (0.366, 0.0, -0.08)), 0.0038, STEEL,
              bend_radius=0.012, sides=6)


def _fore_end(mesh):
    lower = [(0.49, -0.042), (0.56, -0.038), (0.645, -0.026), (0.675, -0.02), (0.675, 0.006), (0.49, 0.008)]
    prism(mesh, lower, 0.05, WOOD, bevel=0.014)
    sweep(mesh, [(0.505, 0.0, 0.03), (0.655, 0.0, 0.028)], _rounded(0.019, 0.016), WOOD)
    for x in (0.50, 0.668):
        box(mesh, (0.016, 0.054, 0.07), WORN, at(x, 0.0, 0.01), chamfer=0.012)
    rod(mesh, (0.655, 0.0, 0.03), (0.725, 0.0, 0.028), 0.0095, STEEL, 12)
    prism(mesh, [(0.70, -0.012), (0.742, -0.012), (0.73, 0.04), (0.708, 0.04)], 0.022, STEEL, bevel=0.004)


def _barrel(mesh):
    rod(mesh, (0.48, 0.0, 0.0), (0.865, 0.0, 0.0), 0.0095, STEEL, 14)
    rod(mesh, (0.862, 0.0, 0.0), (0.892, 0.0, 0.0), 0.0122, WORN, 14)
    rod(mesh, (0.53, 0.0, -0.016), (0.85, 0.0, -0.013), 0.0032, STEEL, 7)  # cleaning rod
    prism(mesh, [(0.805, -0.012), (0.845, -0.012), (0.838, 0.022), (0.815, 0.022)], 0.022, STEEL, bevel=0.004)
    tube(mesh, [(0.826, 0.014 * math.cos(a), 0.052 + 0.016 * math.sin(a))
                for a in (math.radians(-55 + 29 * i) for i in range(11))], 0.0035, STEEL, 6)
    rod(mesh, (0.826, 0.0, 0.02), (0.826, 0.0, 0.058), 0.0026, WORN, 6)


def _sling(mesh):
    """The rotten webbing strap, torn off its front swivel and lying beside the rifle (already laid flat)."""
    path = [(0.075, -0.06, 0.02), (0.09, -0.13, 0.006), (0.19, -0.20, 0.004), (0.33, -0.19, 0.004),
            (0.44, -0.23, 0.004), (0.55, -0.215, 0.004), (0.60, -0.17, 0.004)]
    sweep(mesh, path, ((-0.015, -0.0025), (0.015, -0.0025), (0.015, 0.0025), (-0.015, 0.0025)), "Burlap")
    box(mesh, (0.03, 0.036, 0.008), WORN, at(0.245, -0.197, 0.008, rz=4.0), chamfer=0.002)


def rifle():
    mesh = new_mesh()
    mark = _mark(mesh)
    _stock(mesh)
    _receiver(mesh)
    _grip_and_trigger(mesh)
    _fore_end(mesh)
    _barrel(mesh)
    _magazine(mesh, (0.428, -0.045))
    # Laid on its side: the profile's height becomes depth, its thickness stands up from the floor.
    move_since(mesh, mark, at(0.0, 0.0, 0.028, rx=90.0))
    _sling(mesh)
    mesh.bm.transform(Matrix.Translation((-0.43, 0.02, 0.0)))
    return mesh


def _loose_magazine(mesh, x, y, turn, lift=0.0, tip=0.0):
    mark = _mark(mesh)
    _magazine(mesh, (-0.05, 0.095))
    box(mesh, (0.046, 0.02, 0.008), STEEL, at(-0.05, 0.0, 0.098), chamfer=0.002)
    move_since(mesh, mark, at(x, y, 0.017 + lift, rz=turn) @ at(ry=tip) @ at(rx=90.0))


def _cartridge(mesh, x, y, turn):
    lathe(mesh, [(0.0, 0.0), (0.0058, 0.0), (0.0058, 0.036), (0.0042, 0.043), (0.0042, 0.047), (0.0, 0.047)],
          "Bronze", at(x, y, 0.0058, rz=turn, ry=90.0), sides=10)
    lathe(mesh, [(0.0, 0.047), (0.004, 0.047), (0.0032, 0.058), (0.0, 0.064)], WORN,
          at(x, y, 0.0058, rz=turn, ry=90.0), sides=10)


def magazines():
    mesh = new_mesh()
    _loose_magazine(mesh, -0.11, 0.04, 14.0)
    _loose_magazine(mesh, 0.06, 0.02, -33.0)
    _loose_magazine(mesh, 0.01, -0.015, 72.0, lift=0.03, tip=4.0)
    _loose_magazine(mesh, 0.15, -0.09, 160.0)
    for x, y, turn in ((-0.17, -0.11, 25.0), (-0.12, -0.13, -50.0), (-0.07, -0.10, 8.0), (0.02, -0.14, 95.0),
                       (0.17, 0.09, -20.0), (-0.2, 0.12, 130.0)):
        _cartridge(mesh, x, y, turn)
    return mesh


RIFLE_MODELS = {"RifleAssaultOld": rifle, "RifleMagazines": magazines}
