"""Sheets the remains packages paint themselves beside the scans: tiling ones for things whose UVs are in metres,
and one-sheet unwraps where the colour has to depend on the place on the model (a damp foot, a pattern)."""
import numpy as np

from canal_kit import TEXTURE_ROOT
from kit.aged_scan import show_sheet
from kit.scan_sheets import read, write
from remains_loot_painted import ZONE_LAYER, slot_for, unwrap

SIZE = 1024
LUMINANCE = np.array((0.3, 0.59, 0.11), dtype=np.float32)


def tiling_noise(cells, seed, size=SIZE):
    """Smooth 0..1 noise with `cells` features across the sheet that joins up with itself."""
    rng = np.random.default_rng(seed)
    grid = rng.random((cells, cells), dtype=np.float32)
    at = np.arange(size, dtype=np.float32) * cells / size
    low = at.astype(int)
    blend = at - low
    blend = blend * blend * (3.0 - 2.0 * blend)
    high = (low + 1) % cells
    rows = grid[low] * (1.0 - blend)[:, None] + grid[high] * blend[:, None]
    return rows[:, low] * (1.0 - blend) + rows[:, high] * blend


def texture(texture_set, size=SIZE):
    """The albedo of a tiling scan, shrunk to `size` texels."""
    image = read(TEXTURE_ROOT / texture_set / f"{texture_set}_albedo.jpg")[..., :3]
    height, width = image.shape[:2]
    rows = (np.arange(size) * height / size).astype(int)
    columns = (np.arange(size) * width / size).astype(int)
    return image[rows[:, None], columns].astype(np.float32)


def levelled(image, brightness, grey=0.0):
    """`image` pulled `grey` of the way to colourless and scaled to the wanted mean brightness."""
    light = (image @ LUMINANCE)[..., None]
    image = image + (light - image) * grey
    return image * (brightness / max(float(light.mean()), 0.02))


def blend(image, weight, colour):
    return image + (np.asarray(colour, dtype=np.float32) - image) * np.clip(weight, 0.0, 1.0)[..., None]


def save_sheet(slot, albedo, smoothness=0.15, metallic=0.0, normal_from=None):
    """Writes the three maps of a `Scan<Name>` slot and shows them on its material."""
    folder = TEXTURE_ROOT / slot
    folder.mkdir(parents=True, exist_ok=True)
    size = albedo.shape[0]
    flat = np.zeros((size, size, 3), dtype=np.float32) + np.array((0.5, 0.5, 1.0), dtype=np.float32)
    if normal_from:
        image = read(TEXTURE_ROOT / normal_from / f"{normal_from}_normal.jpg")[..., :3]
        rows = (np.arange(size) * image.shape[0] / size).astype(int)
        flat = image[rows[:, None], rows].astype(np.float32)
    smooth = np.zeros((size, size), dtype=np.float32) + np.asarray(smoothness, dtype=np.float32)
    metal = np.zeros((size, size), dtype=np.float32) + np.asarray(metallic, dtype=np.float32)
    ones = np.ones_like(smooth)
    write(folder / f"{slot}_albedo.jpg", np.clip(albedo, 0.0, 1.0).astype(np.float32))
    write(folder / f"{slot}_normal.jpg", flat)
    write(folder / f"{slot}_mask.png", np.stack((metal, ones, ones), axis=2), smooth)
    show_sheet(slot)


def onto_one_sheet(mesh, name, zones):
    """Gives the whole mesh its own unwrapped `Scan<name>` sheet. `zones` maps the slots it was built with to zone
    numbers; faces of other slots keep theirs and take no texels."""
    import canal_kit

    slot = slot_for(name)
    target = canal_kit.MATERIAL_INDEX[slot]
    numbers = {canal_kit.MATERIAL_INDEX[material]: number for material, number in zones.items()}
    if ZONE_LAYER not in mesh.bm.faces.layers.int:
        mesh.bm.faces.layers.int.new(ZONE_LAYER)
    layer = mesh.bm.faces.layers.int[ZONE_LAYER]
    for face in mesh.bm.faces:
        if face.material_index in numbers:
            face[layer] = numbers[face.material_index]
            face.material_index = target
    unwrap(mesh)
    return slot


def plain_sheet(name, colour, smoothness=0.15, metallic=0.0, texture_set=None, dirt=(0.12, 0.10, 0.07),
                dirt_share=0.45, chips=None, seed=0):
    """A tiling `Scan<name>` sheet: `colour` (or a scan tinted to its brightness), uneven and grimed. `chips` is
    (colour, share): what shows where the surface has broken away."""
    slot = slot_for(name)
    base = np.zeros((SIZE, SIZE, 3), dtype=np.float32) + np.asarray(colour, dtype=np.float32)
    if texture_set:
        scan = texture(texture_set)
        light = (scan @ LUMINANCE)[..., None]
        base *= np.clip(light / max(float(light.mean()), 0.02), 0.45, 1.6)
    seed += sum(map(ord, name))
    base *= (0.8 + 0.4 * tiling_noise(7, seed))[..., None]
    grime = np.clip((tiling_noise(5, seed + 1) + 0.4 * tiling_noise(37, seed + 2) - 0.6) * 3.0, 0.0, 1.0)
    base = blend(base, grime * dirt_share * 1.6, dirt)
    shine = smoothness * (1.0 - 0.6 * grime)
    if chips:
        ragged = tiling_noise(9, seed + 3) + 0.5 * tiling_noise(43, seed + 4) + 0.3 * tiling_noise(131, seed + 6)
        broken = np.clip((ragged - 1.15 + chips[1]) * 7.0, 0.0, 1.0)
        base = blend(base, broken, chips[0]) * (0.9 + 0.2 * tiling_noise(120, seed + 5))[..., None]
        shine = shine * (1.0 - 0.7 * broken)
    save_sheet(slot, base, shine, metallic)
    return slot
