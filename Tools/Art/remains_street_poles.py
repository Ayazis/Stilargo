"""Street lamps and power poles: leaning, snapped and fallen."""
import math
import random

from mathutils import Matrix, Vector, noise

from canal_kit import MATERIAL_INDEX
from kit.aged_scan import PAINTED_METAL, RUSTED_METAL, WOOD, Scanned
from kit.foot_bank import foot_bank
from kit.props import at, lathe, new_mesh
from kit.swept_tube import bent_tube
from remains_street_moves import bounds, copied, cut, decimated, merge, rested, scan_in_place, scan_mesh

LAMP_SNAP = 0.42
LAMP_TRIANGLES = 15000
POLE_SNAP = 0.55
POLE_STUMP = 1.9
POLE_RADIUS = 0.07
PRESET_AXIS = (-4.5, 0.0, 0.0)  # where the scan set stands the pole of its second preset
CABLE_RADIUS = 0.017
SHORT_POST = 0.9


def _glassless_lamp(name):
    """street_lamp_01 without glass and bulb; its base is already at the origin."""
    mesh = scan_mesh(name, Scanned("street_lamp_01", PAINTED_METAL, damage=0.75))
    gone = {index for slot, index in MATERIAL_INDEX.items()
            if slot.startswith(f"Scan{name}") and slot.endswith(("Glass", "Bulb"))}
    for face in [face for face in mesh.bm.faces if face.material_index in gone]:
        mesh.bm.faces.remove(face)
    loose = [vert for vert in mesh.bm.verts if not vert.link_faces]
    for vert in loose:
        mesh.bm.verts.remove(vert)
    return decimated(mesh, LAMP_TRIANGLES)


def leaning_lamp():
    mesh = new_mesh()
    merge(mesh, _glassless_lamp("StreetLampLeaning"), at(z=-0.08, rx=7, ry=9))
    foot_bank(mesh, (0.45, 0.4), "lamp", reach=0.22, height=0.09)
    return mesh


def _snapped(whole, height, seed):
    stub = cut(copied(whole), (0, 0, height), (0, 0, 1), "RustedMetal", ragged=0.07, seed=f"{seed} stub")
    top = cut(whole, (0, 0, height), (0, 0, -1), "RustedMetal", ragged=0.07, seed=f"{seed} top")
    return stub, top


def fallen_lamp():
    """Broken off above the foot: the stub stands, the rest lies along the gutter."""
    stub, top = _snapped(_glassless_lamp("StreetLampFallen"), LAMP_SNAP, "lamp")
    top.bm.transform(at(ry=90, rz=-7) @ Matrix.Translation((0, 0, -LAMP_SNAP)))
    rested(top, 0.05)
    mesh = new_mesh()
    merge(mesh, stub, at(x=-1.75, rx=3, ry=-6))
    merge(mesh, top, at(x=-1.45, y=-0.05))
    foot_bank(mesh, (0.4, 0.35), "stub", reach=0.2, height=0.07, centre=(-1.75, 0.0))
    foot_bank(mesh, (0.5, 0.25), "lantern", reach=0.18, height=0.05, centre=(1.6, -0.42))
    return mesh


def short_lamp():
    """The bracket lantern on the stump of its own iron post."""
    head = scan_in_place("StreetLampShort", Scanned("street_lamp_02", PAINTED_METAL, damage=0.75))
    gone = {index for slot, index in MATERIAL_INDEX.items()
            if slot.startswith("ScanStreetLampShort") and slot.endswith(("Glass", "Bulb"))}
    for face in [face for face in head.bm.faces if face.material_index in gone]:
        head.bm.faces.remove(face)
    lamp = new_mesh()
    merge(lamp, decimated(head, LAMP_TRIANGLES), at(z=SHORT_POST))
    bent_tube(lamp, [(0, 0.04, -0.2), (0, 0.04, SHORT_POST + 0.5)], 0.045, "RustedMetal", sides=12)
    for z in (0.02, 0.16, SHORT_POST + 0.5):
        lathe(lamp, [(0.0, 0.0), (0.075, 0.0), (0.085, 0.04), (0.05, 0.09), (0.0, 0.09)], "RustedMetal",
              at(y=0.04, z=z), sides=14)
    mesh = new_mesh()
    merge(mesh, lamp, at(y=0.3, z=-0.04, rx=4, ry=-6))
    foot_bank(mesh, (0.14, 0.14), "short lamp", reach=0.24, height=0.08, centre=(0.0, 0.32))
    return mesh


# ---------------------------------------------------------------- power poles

def _pole(name):
    """The set's second preset: a pole with both its crossarms, insulators and rings, standing at the origin."""
    entry = Scanned("modular_electricity_poles", RUSTED_METAL, damage=0.55,
                    parts=lambda part: part.startswith("preset_02_") and "pole" not in part)
    fittings = scan_in_place(f"{name}Iron", entry, PRESET_AXIS)
    post = scan_in_place(name, Scanned("modular_electricity_poles", WOOD, damage=0.6, parts=("preset_02_pole",)),
                         PRESET_AXIS)
    merge(post, decimated(fittings, 14000))
    return post


def _splinters(mesh, height, seed, slot):
    """Long torn fibres standing on the broken end."""
    rng = random.Random(seed)
    for _ in range(11):
        angle = rng.uniform(0.0, math.tau)
        root = Vector((math.cos(angle), math.sin(angle), 0.0)) * rng.uniform(0.25, 0.8) * POLE_RADIUS
        root.z = height - 0.1
        tip = root + Vector((root.x * 0.4, root.y * 0.4, rng.uniform(0.14, 0.34)))
        mesh.poly([root + Vector((-0.018, 0, 0)), root + Vector((0.018, 0, 0)), tip], slot, (root.x, root.y, 0))
        mesh.poly([root + Vector((0.018, 0, 0)), root + Vector((0, 0.022, 0)), tip], slot, (1, 1, 0))
        mesh.poly([root + Vector((0, 0.022, 0)), root + Vector((-0.018, 0, 0)), tip], slot, (-1, 1, 0))


def _coil(mesh, start, seed, turns=2.3, spread=0.42):
    """A cable that dropped from `start` and lies curled on the ground."""
    rng = random.Random(seed)
    start = Vector(start)
    heart = Vector((start.x + spread * 0.6, start.y - spread, 0.0))
    points = [start, start + Vector((0.14, -0.06, -0.18)), Vector((start.x + 0.28, start.y - 0.16, start.z * 0.55)),
              Vector((start.x + 0.12, start.y - 0.24, start.z * 0.2)),
              Vector((start.x + 0.22, start.y - 0.36, CABLE_RADIUS))]
    steps = int(turns * 16)
    for step in range(steps):
        angle = math.pi * 0.6 + step / 16 * math.tau
        reach = spread * (1.0 - 0.45 * step / steps) * rng.uniform(0.55, 1.35)
        lift = CABLE_RADIUS + abs(noise.noise(Vector((step * 0.6, 0.0, 0.0)))) * 0.05
        points.append(heart + Vector((math.cos(angle) * reach, math.sin(angle) * reach * 0.7, lift)))
    bent_tube(mesh, points, CABLE_RADIUS, "PerishedRubber", bend_radius=0.1, sides=6)


def fallen_pole():
    stub, top = _snapped(_pole("PowerPoleFallen"), POLE_SNAP, "pole")
    top.bm.transform(at(rz=62) @ Matrix.Translation((0, 0, -POLE_SNAP)))
    top.bm.transform(at(ry=90))
    rested(top, 0.06)
    low, high = bounds(top)
    shift = -(low.x + high.x) / 2
    mesh = new_mesh()
    merge(mesh, stub, at(x=low.x + shift - 0.35))
    merge(mesh, top, at(x=shift + 0.1, rz=2))
    _splinters(mesh, POLE_SNAP, "pole stub", "GreyWood")
    foot_bank(mesh, (0.2, 0.2), "pole foot", reach=0.25, height=0.1, centre=(low.x + shift - 0.35, 0.0))
    _coil(mesh, (shift + high.x - 0.5, -0.3, 0.18), "coil far")
    _coil(mesh, (shift + high.x - 1.6, 0.2, 0.12), "coil near", turns=1.7, spread=0.3)
    foot_bank(mesh, (0.6, 0.7), "arm end", reach=0.2, height=0.06, centre=(shift + high.x - 0.7, 0.0))
    return mesh


def pole_stump():
    stump = cut(_pole("PowerPoleStump"), (0, 0, POLE_STUMP), (0.25, 0.1, 1), "GreyWoodDark", 0.08, "stump")
    mesh = new_mesh()
    merge(mesh, stump, at(rx=2, ry=-4))
    _splinters(mesh, POLE_STUMP, "stump", "GreyWood")
    _coil(mesh, (0.08, -0.05, POLE_STUMP - 0.35), "stump cable", turns=2.1, spread=0.36)
    foot_bank(mesh, (0.2, 0.2), "stump foot", reach=0.3, height=0.11)
    return mesh
