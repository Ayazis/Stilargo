"""Shopping trolleys from the canal: one tipped on the quay, one sunk in the silt."""
from mathutils import Matrix, Vector, noise

from kit import stone_ruin
from kit.foot_bank import foot_bank
from kit.props import at, new_mesh, tube
from remains_waterside_forms import DARK, RUST, disc, jittered, strip, tufts

# The basket's corners (x half width, y, z): wider and higher towards the handle at +Y.
FOOT = ((0.16, -0.42, 0.45), (0.2, 0.34, 0.37))
RIM = ((0.22, -0.5, 0.88), (0.27, 0.42, 0.97))
WIRE = 0.0055


def _corner(table, end, side):
    half, y, z = table[end]
    return Vector((half * side, y, z))


def _panel(mesh, quad, upright, level, rng, seed):
    """Wires between the four corners of one wall: foot a, foot b, rim b, rim a."""
    a, b, c, d = quad

    def point(u, v):
        p = a.lerp(b, u).lerp(d.lerp(c, u), v)
        return p + noise.noise_vector(p * 4.0 + Vector((seed, 0, 0))) * 0.022

    for k in range(1, upright):
        if rng.random() > 0.08:
            top = 1.0 if rng.random() > 0.07 else rng.uniform(0.4, 0.8)
            tube(mesh, [point(k / upright, top * i / 5) for i in range(6)], WIRE, RUST, sides=4)
    for k in range(1, level):
        tube(mesh, [point(i / 8, k / level) for i in range(9)], WIRE, RUST, sides=4)


def _basket(mesh, rng):
    foot = [_corner(FOOT, 0, -1), _corner(FOOT, 0, 1), _corner(FOOT, 1, 1), _corner(FOOT, 1, -1)]
    rim = [_corner(RIM, 0, -1), _corner(RIM, 0, 1), _corner(RIM, 1, 1), _corner(RIM, 1, -1)]
    for i, (upright, level) in enumerate(((7, 4), (12, 4), (7, 4), (12, 4))):
        j = (i + 1) % 4
        _panel(mesh, (foot[i], foot[j], rim[j], rim[i]), upright, level, rng, i)
    _panel(mesh, (foot[0], foot[1], foot[2], foot[3]), 7, 10, rng, 7)
    tube(mesh, rim, 0.017, RUST, sides=8, closed=True)
    tube(mesh, foot, 0.009, RUST, sides=6, closed=True)
    for low, high in zip(foot, rim):
        tube(mesh, [low, high], 0.01, RUST, sides=6)


def _chassis(mesh):
    for side in (-1, 1):
        rail = [(side * 0.25, -0.46, 0.15), (side * 0.24, 0.36, 0.17), (side * 0.22, 0.44, 0.4),
                (side * 0.27, 0.45, 0.96), (side * 0.28, 0.53, 1.02)]
        tube(mesh, rail, 0.016, RUST, sides=8)
        tube(mesh, [(side * 0.24, 0.2, 0.17), (side * 0.17, -0.1, 0.4)], 0.013, RUST, sides=6)
        tube(mesh, [(side * 0.25, -0.46, 0.15), (side * 0.17, -0.38, 0.43)], 0.012, RUST, sides=6)
        for y in (-0.45, 0.35):
            x = side * 0.25
            strip(mesh, [(x, y, 0.17), (x, y, 0.1), (x, y + 0.025, 0.065)], 0.035, 0.012, DARK, normal=(1, 0, 0))
            disc(mesh, (x + 0.022, y + 0.025, 0.063), 0.062, 0.028, DARK, sides=12, axis="X")
    for y, z in ((-0.46, 0.15), (0.36, 0.17)):
        tube(mesh, [(-0.25, y, z), (0.25, y, z)], 0.012, RUST, sides=6)
    tube(mesh, [(-0.3, 0.53, 1.02), (0.3, 0.53, 1.02)], 0.022, DARK, sides=10)


def _trolley(seed):
    mesh = new_mesh()
    rng = jittered(seed)
    _basket(mesh, rng)
    _chassis(mesh)
    return mesh


def _lowest(mesh):
    return min(vert.co.z for vert in mesh.bm.verts)


def shopping_trolley_tipped():
    mesh = _trolley("tipped")
    mesh.bm.transform(at(rz=-6.0) @ at(ry=93.0) @ at(z=-0.55))
    mesh.bm.transform(Matrix.Translation((0.0, 0.0, -_lowest(mesh) - 0.015)))
    stone_ruin.rng.seed(81)
    rng = jittered("tipped grass")
    tufts(mesh, [(rng.uniform(-0.45, 0.45), rng.uniform(-0.55, 0.55)) for _ in range(12)], (0.08, 0.24))
    return mesh


def shopping_trolley_sunk():
    mesh = _trolley("sunk")
    mesh.bm.transform(at(rz=14.0) @ at(rx=19.0, ry=-24.0) @ at(z=-0.55))
    mesh.bm.transform(Matrix.Translation((0.0, 0.0, -_lowest(mesh) - 0.52)))
    foot_bank(mesh, (0.5, 0.85), "trolley sunk", reach=0.17, height=0.09, tufts=26)
    stone_ruin.rng.seed(82)
    stone_ruin.moss(mesh, [(0.12, 0.1, 0.13), (-0.16, -0.25, 0.1)])
    return mesh
