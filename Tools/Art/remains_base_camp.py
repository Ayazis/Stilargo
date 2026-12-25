"""The camp itself: fires, shelters, stacked crates, dead machines, a ladder and a workbench."""
import math

from mathutils import Matrix, Vector, noise

from kit.aged_scan import (GRIME, PAINTED_METAL, RUSTED_METAL, STILL_USED, Pose, aged_scan)
from kit.bent_sheet import Corrugation, Damage, bent_sheet
from kit.foot_bank import foot_bank
from kit.scan_sheets import inpaint
from kit.props import at, lathe, lump, move_since, new_mesh, rod, sheet
from kit.swept_tube import bent_tube

from remains_rooms_recipes import calmed, greyed
from remains_rooms_sheets import plain_sheet
from remains_base_parts import (bolt, bounds_since, heap, lashing, noisy_log, old_board, scan_at, seeded,
                                standing_sheet, thinned)

ASH = "OldConcrete"
CHAR = "PerishedRubber"
WIDE_RIB = Corrugation(pitch=0.11, depth=0.024)
ROOFING = Damage(dents=6, dent_depth=0.04, bend=4.0, curl=0.08, ragged=0.07, holes=0.3)
DRUM_RADIUS = 0.29
DRUM_HEIGHT = 0.88
HAND_SIZED_TRIANGLES = 7500
LARGE_TRIANGLES = 23000


def _charred(mesh, start, end, radius, seed):
    noisy_log(mesh, start, end, radius, CHAR, seed, sides=8)


def _hearth_stones(mesh, rng):
    stone = plain_sheet("HearthStone", (0.27, 0.27, 0.23), 0.1, texture_set="worn_rock_natural_01",
                        dirt=(0.11, 0.11, 0.07), dirt_share=0.5)
    for n in range(11):
        angle = math.tau * n / 11 + rng.uniform(-0.1, 0.1)
        size = rng.uniform(0.17, 0.25)
        spot = (math.cos(angle) * 0.56, math.sin(angle) * 0.56, size * 0.22)
        lump(mesh, spot, (size, size * rng.uniform(0.75, 1.0), size * 0.72), stone, rng, 0.22)


def _fire_logs(mesh, rng):
    """Burnt-through logs lying in a star: charred where the fire was, pale wood at the far ends."""
    char = plain_sheet("Charcoal", (0.035, 0.032, 0.03), 0.3, dirt=(0.42, 0.41, 0.39), dirt_share=0.3)
    wood = plain_sheet("LogEnd", (0.30, 0.21, 0.12), 0.08, texture_set="pine_bark")
    for n, turn in enumerate((0.2, 1.5, 2.6, 4.0, 5.3)):
        angle = turn + rng.uniform(-0.15, 0.15)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        tip = out * rng.uniform(0.02, 0.1) + Vector((0.0, 0.0, 0.13 + 0.02 * n))
        joint = out * 0.45 + Vector((0.0, 0.0, 0.12))
        end = out * rng.uniform(0.74, 0.86) + Vector((0.0, 0.0, 0.07))
        radius = rng.uniform(0.052, 0.068)
        noisy_log(mesh, tip, joint, radius, char, f"burnt {n}", sides=9)
        noisy_log(mesh, joint, end, radius * 1.02, wood, f"end {n}", sides=9)


def _pot_on_tripod(mesh):
    """A blackened pot still hanging over the ash: what says campfire from far off."""
    pot = plain_sheet("SootPot", (0.05, 0.045, 0.04), 0.4, metallic=0.6, dirt=(0.25, 0.13, 0.05), dirt_share=0.45)
    apex = Vector((0.02, 0.0, 1.05))
    for k in range(3):
        angle = math.tau * k / 3 + 0.55
        rod(mesh, (math.cos(angle) * 0.66, math.sin(angle) * 0.66, 0.0), apex + Vector((0, 0, 0.06)), 0.016,
            "RustedMetal", 8)
    lathe(mesh, [(0.0, 0.0), (0.09, 0.0), (0.135, 0.05), (0.14, 0.13), (0.12, 0.18), (0.132, 0.195),
                 (0.115, 0.2), (0.105, 0.17), (0.0, 0.165)], pot, at(0.02, 0.0, 0.38), 24)
    bent_tube(mesh, [(-0.1, 0.0, 0.57), (-0.06, 0.0, 0.68), (0.02, 0.0, 0.71), (0.1, 0.0, 0.68), (0.14, 0.0, 0.57)],
              0.006, "RustedMetal", bend_radius=0.05, sides=6)
    rod(mesh, (0.02, 0.0, 0.71), apex, 0.005, "RustedMetal", 5)


def campfire_ring():
    mesh = new_mesh()
    rng = seeded("campfire")
    ash = plain_sheet("WoodAsh", (0.50, 0.49, 0.46), 0.04, dirt=(0.14, 0.13, 0.11), dirt_share=0.5)
    heap(mesh, (0.0, 0.0, 0.012), (0.56, 0.54), 0.085, ash, "fire ash", 0.3)
    _fire_logs(mesh, rng)
    for n in range(34):
        spot = (rng.uniform(-0.36, 0.36), rng.uniform(-0.34, 0.34), 0.08)
        size = rng.uniform(0.02, 0.055)
        lump(mesh, spot, (size, size * 1.3, size * 0.7), "PerishedRubber" if n % 3 else ash, rng, 0.4)
    _hearth_stones(mesh, rng)
    _pot_on_tripod(mesh)
    return mesh


def _drum_holes():
    """(angle share, height share, radius in metres) of the punched air holes and the fire door."""
    rng = seeded("drum holes")
    low = [(n / 9 + 0.02, 0.17 + rng.uniform(-0.02, 0.02), 0.036) for n in range(9)]
    high = [(n / 7 + 0.07, 0.34 + rng.uniform(-0.03, 0.03), 0.028) for n in range(7)]
    return low + high + [(0.75, 0.58, 0.085), (0.42, 0.66, 0.035)]


def _drum_wall(mesh):
    holes = _drum_holes()
    girth = math.tau * DRUM_RADIUS

    def point(u, v):
        angle = math.tau * u
        z = v * DRUM_HEIGHT
        rib = sum(0.012 * math.exp(-((v - at_) / 0.018) ** 2) for at_ in (0.015, 0.34, 0.68, 0.97))
        dent = 0.022 * min(0.0, noise.noise(Vector((math.cos(angle) * 2.0, math.sin(angle) * 2.0, z * 3.0))))
        radius = DRUM_RADIUS + rib + dent
        return (math.cos(angle) * radius, math.sin(angle) * radius, z)

    def keeps(u, v):
        top = 0.985 - 0.09 * max(0.0, noise.noise(Vector((u * 17.0, 0.0, 4.0))))
        clear = all(math.hypot(min(abs(u - hu), 1.0 - abs(u - hu)) * girth, (v - hv) * DRUM_HEIGHT) > r
                    for hu, hv, r in holes)
        return v < top and clear

    sheet(mesh, (84, 42), point, keeps, 0.004, "RustedMetal", (girth, DRUM_HEIGHT), stray=0.08)


def drum_fire():
    mesh = new_mesh()
    _drum_wall(mesh)
    lathe(mesh, [(0.0, 0.0), (DRUM_RADIUS - 0.004, 0.0), (DRUM_RADIUS - 0.004, 0.02), (0.0, 0.02)], "RustedMetal")
    heap(mesh, (0.0, 0.0, 0.3), (0.26, 0.26), 0.1, ASH, "drum ash", 0.15)
    lathe(mesh, [(0.0, 0.02), (0.27, 0.02), (0.27, 0.3), (0.0, 0.3)], CHAR, sides=24)
    rng = seeded("drum wood")
    for n in range(7):
        angle = math.tau * n / 7 + rng.uniform(-0.3, 0.3)
        low = (-math.cos(angle) * 0.14, -math.sin(angle) * 0.14, 0.36)
        high = (math.cos(angle) * rng.uniform(0.1, 0.24), math.sin(angle) * rng.uniform(0.1, 0.24),
                rng.uniform(0.78, 1.12))
        if n % 2:
            _charred(mesh, low, high, rng.uniform(0.022, 0.035), f"drum stick {n}")
        else:
            old_board(mesh, low, high, rng.uniform(0.05, 0.09), 0.018, rng, "GreyWoodDark",
                      (math.cos(angle), math.sin(angle), 0.2))
    heap(mesh, (0.1, -0.33, -0.01), (0.24, 0.18), 0.06, ASH, "spilled ash")
    for n in range(14):
        size = rng.uniform(0.03, 0.08)
        spot = (rng.uniform(-0.25, 0.45), rng.uniform(-0.5, -0.3), size * 0.3)
        lump(mesh, spot, (size, size, size * 0.6), rng.choice((CHAR, ASH)), rng, 0.4)
    old_board(mesh, (-0.62, -0.3, 0.02), (-0.2, -0.52, 0.03), 0.08, 0.025, rng, front=(0.0, 0.0, 1.0))
    return mesh


def lean_to():
    mesh = new_mesh()
    front, back = -0.95, 0.85
    for n, x in enumerate((-1.18, 1.18)):
        bent_tube(mesh, [(x, front, 0.0), (x, front - 0.03, 1.55), (x, front + 0.2, 1.9),
                         (x, back, 1.32), (x, back + 0.05, 0.0)], 0.028, "RustedMetal", 0.16)
    for y, z in ((front + 0.14, 1.86), (0.05, 1.63), (back - 0.04, 1.34)):
        rod(mesh, (-1.27, y, z), (1.27, y, z + 0.01), 0.022, "RustedMetal", 8)
        for x in (-1.18, 1.18):
            lashing(mesh, (x, y, z), (1.0, 0.0, 0.0), 0.024, 3)
    slope = math.degrees(math.atan2(0.54, 1.66))
    for n, (x, yaw, lift) in enumerate(((-0.93, 1.5, 0.0), (-0.3, -2.0, 0.022), (0.33, 1.0, 0.004),
                                        (0.95, -3.0, 0.028))):
        slot = "RustedMetal" if n == 2 else "CorrugatedIron"
        bent_sheet(mesh, (0.72, 2.12), slot, f"roof {n}", WIDE_RIB, ROOFING,
                   matrix=at(x, -0.05, 1.62 + lift, rz=yaw) @ at(rx=-slope) @ Matrix.Translation((0.0, 0.0, -0.04)))
    for n, x in enumerate((-0.82, 0.0, 0.8)):
        standing_sheet(mesh, (0.88, 1.2), (x, back + 0.1 + 0.012 * n, 0.0, (n - 1) * 3.0, 2.0),
                       "RustedPaint" if n == 1 else "CorrugatedIron", f"wall {n}", ROOFING, WIDE_RIB)
    bent_sheet(mesh, (0.7, 1.1), "CorrugatedIron", "side", WIDE_RIB, ROOFING,
               matrix=at(-1.23, 0.3, 0.55, rz=-90.0) @ at(rx=90.0))
    rng = seeded("lean boards")
    old_board(mesh, (-0.85, 0.35, 0.16), (0.75, 0.42, 0.17), 0.42, 0.035, rng, front=(0.0, 0.0, 1.0))
    for x in (-0.65, 0.55):
        noisy_log(mesh, (x, 0.14, 0.07), (x, 0.66, 0.07), 0.075, "GreyWoodDark", f"bed {x}")
    for x in (-0.8, -0.2, 0.55):
        lump(mesh, (x, -0.02, 1.7), (0.16, 0.14, 0.1), "OldConcrete", rng, 0.3)
    return mesh


def _machine(name, entry, triangles, bank):
    """A scanned machine, thinned to its budget, settled into a low bank of soil and moss."""
    mesh = thinned(aged_scan(name, entry), triangles)
    if bank > 0.0:
        low, high = bounds_since(mesh, 0)
        centre = ((low.x + high.x) / 2, (low.y + high.y) / 2)
        foot_bank(mesh, ((high.x - low.x) * 0.85, (high.y - low.y) * 0.85), name, reach=bank, centre=centre)
    return mesh


def compressor_dead():
    return _machine("CompressorDead", ("old_military_compressor", calmed(PAINTED_METAL, 0.3), None, None, 0.8),
                    LARGE_TRIANGLES, 0.16)


# Where the generator's texture carries lettering and labels, in thousandths of the sheet from its top left.
GENERATOR_LETTERING = ((372, 958, 532, 998), (300, 856, 345, 880), (325, 898, 605, 960), (555, 855, 595, 880),
                       (635, 950, 712, 985), (725, 715, 822, 750), (642, 412, 698, 437), (688, 528, 764, 602),
                       (143, 703, 184, 726), (0, 415, 50, 445), (836, 705, 892, 758))


def _unlettered(sheet, damage):
    """STILL_USED on the scan with its lettering painted out."""
    clean = sheet.albedo.copy()
    texels = len(clean) / 1000
    for box in GENERATOR_LETTERING:
        inpaint(clean, tuple(round(edge * texels) for edge in box))
    sheet.colour[:] = clean.reshape(-1, 3)[sheet._texels]
    STILL_USED(sheet, damage)


def _dead_lens(sheet, damage):
    STILL_USED(sheet, damage)
    if sheet.slot.endswith("Glass"):
        sheet.paint(0.65 + 0.35 * sheet.noise(0.03, sheet.seed + 41), GRIME, smooth=0.55)


def generator_worn():
    return _machine("GeneratorWorn", ("portable_generator", greyed(calmed(_unlettered, 0.35), 0.55), None, None, 0.7), LARGE_TRIANGLES, 0.0)


def welding_cart():
    return _machine("WeldingCart", ("portable_welding_cart", greyed(calmed(PAINTED_METAL, 0.5), 0.45), None, None, 0.65), LARGE_TRIANGLES, 0.0)


def searchlight_worn():
    return _machine("SearchlightWorn", ("portable_searchlight", greyed(calmed(_dead_lens, 0.4), 0.35), None, None, 0.6),
                    HAND_SIZED_TRIANGLES, 0.0)


LADDER_LENGTH = 2.9
LADDER_LEAN = 16.0
LADDER_HALF_WIDTH = 0.21
BROKEN_RUNG, LOST_RUNG = 6, 3


def _rung(mesh, z, number):
    reach = LADDER_HALF_WIDTH + 0.035
    if number == LOST_RUNG:
        return
    if number == BROKEN_RUNG:
        noisy_log(mesh, (-reach, -0.01, z), (-0.03, -0.01, z - 0.07), 0.021, "GreyWoodDark", f"rung {number}a")
        noisy_log(mesh, (reach, -0.01, z), (0.08, -0.01, z - 0.04), 0.021, "GreyWoodDark", f"rung {number}b")
        return
    noisy_log(mesh, (-reach, -0.01, z), (reach, -0.01, z + 0.006), 0.022, "GreyWood", f"rung {number}")
    for x in (-LADDER_HALF_WIDTH, LADDER_HALF_WIDTH):
        bolt(mesh, (x, -0.035, z), (0.0, -1.0, 0.0), 0.008)


def ladder_leaning():
    """Its top against a wall at +Y."""
    mesh = new_mesh()
    rng = seeded("ladder")
    for x in (-LADDER_HALF_WIDTH, LADDER_HALF_WIDTH):
        old_board(mesh, (x, 0.0, 0.0), (x * 0.92, 0.0, LADDER_LENGTH), 0.075, 0.035, rng, wear=1.0)
    for number in range(10):
        _rung(mesh, 0.24 + number * 0.27, number)
    rise = math.radians(LADDER_LEAN)
    move_since(mesh, 0, Matrix.Translation((0.0, -LADDER_LENGTH * math.sin(rise) / 2, 0.0)) @ at(rx=-LADDER_LEAN))
    return mesh


def _tool(mesh, scan_id, name, place, pose):
    """A tool lying on the bench at `place` = (x, y, z, yaw)."""
    x, y, z, yaw = place
    scan_at(mesh, name, (scan_id, STILL_USED, pose, None, 0.6), at(x, y, z, rz=yaw))


def workbench_scrap():
    mesh = new_mesh()
    drum = ("barrel_03", RUSTED_METAL, None, None, 0.7)
    for x, yaw in ((-0.68, 10.0), (0.7, 140.0)):
        _, high = scan_at(mesh, "WorkbenchDrum", drum, at(x, 0.0, 0.0, rz=yaw) @ Matrix.Scale(0.9, 4))
    rng = seeded("bench")
    top = high.z + 0.025
    for y, width in ((-0.23, 0.2), (0.0, 0.23), (0.23, 0.19)):
        old_board(mesh, (-1.08 + rng.uniform(0.0, 0.08), y, top), (1.06 - rng.uniform(0.0, 0.1), y, top), width,
                  0.05, rng, rng.choice(("GreyWood", "GreyWoodDark")), (0.0, 0.0, 1.0))
    surface = top + 0.027
    scan_at(mesh, "WorkbenchVice", ("bench_vice_01", STILL_USED, None, None, 0.6), at(0.68, -0.18, surface))
    lying = Pose(roll=90.0)
    _tool(mesh, "cross_pein_hammer", "WorkbenchHammer", (-0.12, -0.12, surface, 62.0), Pose(tip=90.0))
    _tool(mesh, "pipe_wrench", "WorkbenchWrench", (0.2, 0.05, surface, -48.0), Pose(tip=90.0))
    _tool(mesh, "handsaw_wood", "WorkbenchSaw", (-0.6, 0.05, surface, 74.0), lying)
    standing_sheet(mesh, (0.75, 0.55), (-0.15, 0.36, 0.08, 2.0, -12.0), "CorrugatedIron", "bench back",
                   ROOFING)
    heap(mesh, (0.05, 0.0, -0.01), (0.5, 0.25), 0.03, "GardenSoil", "bench dirt")
    return mesh
