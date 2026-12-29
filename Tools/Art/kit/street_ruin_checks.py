"""Measures a built street ruin against what the game and its plot ask of it: its triangles per slot, how far it
reaches, what its rubble stands, and what the game finds at the four rooftop spots."""
from collections import Counter

from mathutils import Vector

from kit.street_plan import SPOT_RADIUS, STOREY

ROOF_SPOT_SIZE = 1.4
PROBE_STEP = 0.07
PROBE_HEIGHT = 30.0
STREET_FROM_WALL = 0.3  # past the plinth's face
STREET_BELOW = 2.0  # the cornice projects too, high up
NEAR_WALL = 0.6


def report(name, site, house):
    mesh = house.data
    triangles = Counter()
    for polygon in mesh.polygons:
        triangles[mesh.materials[polygon.material_index].name] += len(polygon.vertices) - 2
    print(f"MEASURE {name} triangles {sum(triangles.values())} by slot {dict(sorted(triangles.items()))}")
    xs, ys, zs = zip(*(v.co for v in mesh.vertices))
    print(f"MEASURE {name} bounds x {min(xs):.2f} {max(xs):.2f} y {min(ys):.2f} {max(ys):.2f} z {max(zs):.2f}")
    report_rubble(name, site, mesh)
    for spot, x, y in site.spots:
        print(f"MEASURE {name} spot {spot}: {spot_finding(site, house, (x, y))}")


def report_rubble(name, site, mesh):
    used = {index for polygon in mesh.polygons
            if not mesh.materials[polygon.material_index].name.startswith("Weed") for index in polygon.vertices}
    half = site.layout.depth / 2
    street = [(abs(co.y) - half, co.z) for co in (mesh.vertices[index].co for index in used)
              if abs(co.y) > half + STREET_FROM_WALL and co.z < STREET_BELOW]
    if not street:
        print(f"MEASURE {name} rubble: none")
        return
    near = max((z for out, z in street if out <= NEAR_WALL), default=0.0)
    far = max((z for out, z in street if out > NEAR_WALL), default=0.0)
    print(f"MEASURE {name} rubble: {near:.2f} high near the wall, {far:.2f} beyond {NEAR_WALL} m,"
          f" out to {max(out for out, _ in street):.2f}")


def spot_finding(site, house, centre):
    """"roof" where nearly the whole 1.4 m square lies on roof above the eaves, else the floor found within the
    spot's radius: its highest and lowest surface (board gaps show the floor below)."""
    square = probe(house, centre, ROOF_SPOT_SIZE / 2, lambda x, y: True)
    covered = sum(h > site.attic_height + 0.35 for h in square) / len(square)
    if covered > 0.9:
        return f"roof ({covered:.0%} of the square, {min(square):.2f}-{max(square):.2f})"
    circle = probe(house, centre, SPOT_RADIUS,
                   lambda x, y: (x - centre[0]) ** 2 + (y - centre[1]) ** 2 <= SPOT_RADIUS ** 2)
    high = max(circle)
    level = round(sorted(circle)[len(circle) // 2] / STOREY) * STOREY
    whole = sum(level - 0.3 < h <= level + 0.18 for h in circle) / len(circle)
    return f"floor {level:.0f} m, highest {high:.2f}, whole {whole:.0%}, roof over {covered:.0%} of the square"


def probe(house, centre, reach, is_inside):
    """The height of the first surface seen from above, at points of a grid round centre."""
    count = round(2 * reach / PROBE_STEP)
    offsets = [-reach + 2 * reach * k / count for k in range(count + 1)]
    heights = []
    for x in (centre[0] + dx for dx in offsets):
        for y in (centre[1] + dy for dy in offsets):
            if not is_inside(x, y):
                continue
            hit, location, _, _ = house.ray_cast(Vector((x, y, PROBE_HEIGHT)), Vector((0.0, 0.0, -1.0)))
            heights.append(location.z if hit else 0.0)
    return heights
