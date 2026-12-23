"""The cupboard's two lock states, both children of the right door: a hasp bar and padlock across the meeting edge, or
the bar torn down, the wood splintered pale and the padlock hanging crooked."""
import math

from mathutils import Matrix, Vector

from kit.aged_hardware import bolt, padlock, splinter
from kit.furniture import loft
from search_furniture_parts import finish_part, new_mesh

LOCK_HEIGHT = 1.08
LOCK_X = 0.085  # the staple, on the right door
LOCK_PLANE = -0.222  # the lock objects' origin
SURFACE = -0.2305  # front face of the doors' lock rails
BAR_HEIGHT = 0.052
BAR_THICKNESS = 0.006
PADLOCK_SCALE = 1.35  # oversized a little, so the lock still reads from the game camera
FRESH_WOOD = "CanvasA"  # pale raw wood against the weathered grey, so a forced lock catches the eye
# The raw wood under the torn-off plate, gouged along the grain: (x from, x to, z from the lock, height).
GOUGES = ((0.004, 0.074, 0.013, 0.014), (0.012, 0.096, -0.006, 0.012), (0.006, 0.056, -0.023, 0.01))
# Slivers still hanging on by one end: (x, z from the lock) of the root, then (x, z) from the root to the tip.
SPLINTERS = ((0.03, 0.016, -0.026, 0.02), (0.036, -0.022, -0.028, -0.016))
SCREW_HOLES = ((0.024, 0.012), (0.052, -0.006))
DANGLE = (0.04, -0.17)  # where the torn bar's end hangs, from the lock


def add_locks(door, rng):
    """(closed, broken) lock objects on the right door."""
    locks = []
    for name, build in (("Lock_Closed", build_closed_lock), ("Lock_Broken", build_broken_lock)):
        mesh = new_mesh()
        build(mesh)
        locks.append(finish_part(name, mesh, door, rng, (LOCK_X, LOCK_PLANE, LOCK_HEIGHT)))
    return tuple(locks)


def strip(mesh, points, height, material="RustedMetal"):
    """A flat iron bar through (x, y, z) points, its face towards the front."""
    loft(mesh, [[(x, y, z - height / 2), (x, y + BAR_THICKNESS, z - height / 2),
                 (x, y + BAR_THICKNESS, z + height / 2), (x, y, z + height / 2)] for x, y, z in points], material)


def hasp_plate(mesh, x, width):
    strip(mesh, ((x - width / 2, SURFACE - 0.005, LOCK_HEIGHT), (x + width / 2, SURFACE - 0.005, LOCK_HEIGHT)), 0.078)
    for dx in (-0.34, 0.34):
        for dz in (-0.022, 0.022):
            bolt(mesh, (x + dx * width, SURFACE - 0.005, LOCK_HEIGHT + dz))


def staple(mesh):
    for dz in (-0.02, 0.02):
        mesh.box((LOCK_X, SURFACE - 0.01, LOCK_HEIGHT + dz), (0.016, 0.02, 0.01), "CastIron")
    mesh.box((LOCK_X, SURFACE - 0.016, LOCK_HEIGHT), (0.016, 0.007, 0.05), "CastIron")


def build_closed_lock(mesh):
    """The hasp bar off the left door, over the staple on the right one, with the padlock through it."""
    hasp_plate(mesh, -0.095, 0.105)
    strip(mesh, ((-0.05, SURFACE - 0.01, LOCK_HEIGHT), (0.135, SURFACE - 0.01, LOCK_HEIGHT)), BAR_HEIGHT)
    for x in (-0.02, 0.038):
        bolt(mesh, (x, SURFACE - 0.01, LOCK_HEIGHT), radius=0.008)
    staple(mesh)
    padlock(mesh, Matrix.Translation((LOCK_X, SURFACE - 0.0055, LOCK_HEIGHT + 0.012)), PADLOCK_SCALE)


def build_broken_lock(mesh):
    """The bar torn off and hanging straight down with the padlock on its end, pale splintered wood where it was."""
    hasp_plate(mesh, 0.128, 0.055)
    staple(mesh)
    raw_gouges(mesh)
    pivot = Vector((LOCK_X, SURFACE - 0.01, LOCK_HEIGHT - 0.012))
    end = Vector((DANGLE[0], SURFACE - 0.01, LOCK_HEIGHT + DANGLE[1]))
    elbow = pivot.lerp(end, 0.4) + Vector((0.014, -0.004, 0.0))
    upright_strip(mesh, (pivot, elbow, end), 0.042)
    bolt(mesh, pivot + Vector((0.0, -0.001, -0.01)), radius=0.009)
    for x, z, dx, dz in SPLINTERS:
        base = Vector((x, SURFACE, LOCK_HEIGHT + z))
        splinter(mesh, base, base + Vector((dx, -0.013, dz)), 0.011, FRESH_WOOD)
    hanging = Matrix.Translation((end.x, SURFACE - 0.0055, end.z + 0.008)) @ Matrix.Rotation(math.radians(30), 4, "Y")
    padlock(mesh, hanging, PADLOCK_SCALE)


def raw_gouges(mesh):
    """Ragged pale streaks where the screws ripped out, and the holes they left."""
    for x0, x1, z, height in GOUGES:
        length = x1 - x0
        outline = ((0.0, 0.0), (0.18, 0.5), (0.34, 0.2), (0.7, 0.42), (1.0, 0.05), (0.62, -0.12), (0.55, -0.5),
                   (0.2, -0.26))
        loft(mesh, [[(x0 + along * length, y, LOCK_HEIGHT + z + across * height) for along, across in outline]
                    for y in (SURFACE + 0.002, SURFACE - 0.003)], FRESH_WOOD)
    for x, z in SCREW_HOLES:
        bolt(mesh, (x, SURFACE - 0.002, LOCK_HEIGHT + z), radius=0.0045)


def upright_strip(mesh, points, width):
    """A flat iron bar hanging through `points`, its face towards the front."""
    loft(mesh, [[(p.x - width / 2, p.y, p.z), (p.x - width / 2, p.y + BAR_THICKNESS, p.z),
                 (p.x + width / 2, p.y + BAR_THICKNESS, p.z), (p.x + width / 2, p.y, p.z)] for p in points],
         "RustedMetal")
