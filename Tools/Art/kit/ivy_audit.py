"""What the ivy's leaf cards cost to draw: their alpha-cut overdraw, measured over the facades.

Every alpha-tested pixel behind another costs the GPU a full shading of the leaf, so the number to keep low is how many
cards' leaves stack over the same spot of wall. The cards are projected onto the facade they stand nearest (the sides of
the ivy's bounding box) and their leaves (atlas alpha above the cutout) are counted per RASTER_METRES cell.
"""
import numpy as np

RASTER_METRES = 0.05
SAMPLES = (9, 14)  # points per card across and along
CUTOUT = 0.5
HEAVY_LAYERS = 3  # a spot with this many leaf layers or more is called heavy


def audit_cards(cards, alpha):
    """Report for cards (each: four corners and four atlas UVs; alpha: the atlas's alpha as an array rows x columns).

    Returns a dict: cards, quad_m2 (the cards' area), leaf_m2 (their opaque area), covered_m2 (the facade area with a
    leaf over it), mean_layers (leaf layers over a covered spot), heavy_share (covered spots with HEAVY_LAYERS or more)
    and max_layers."""
    if not cards:
        return {"cards": 0, "quad_m2": 0.0, "leaf_m2": 0.0, "covered_m2": 0.0, "mean_layers": 0.0, "heavy_share": 0.0,
                "max_layers": 0}
    centres = np.array([np.mean(np.array([tuple(c) for c in corners]), axis=0) for corners, _ in cards])
    low, high = centres.min(axis=0), centres.max(axis=0)
    rasters, quad_area, leaf_area = {}, 0.0, 0.0
    for (corners, uvs), centre in zip(cards, centres):
        points, texels = card_samples(corners, uvs, alpha)
        wall = facade_of(centre, low, high)
        quad_area += card_area(corners)
        leaf_area += card_area(corners) * float(np.mean(texels >= CUTOUT))
        counts = rasters.setdefault(wall, {})
        along = points[:, 1] if wall[0] == "x" else points[:, 0]
        keys = set(zip((along[texels >= CUTOUT] // RASTER_METRES).astype(int),
                       (points[texels >= CUTOUT, 2] // RASTER_METRES).astype(int)))
        for key in keys:
            counts[key] = counts.get(key, 0) + 1
    layers = np.array([count for counts in rasters.values() for count in counts.values()])
    cell_area = RASTER_METRES * RASTER_METRES
    return {"cards": len(cards), "quad_m2": quad_area, "leaf_m2": leaf_area, "covered_m2": len(layers) * cell_area,
            "mean_layers": float(layers.mean()), "heavy_share": float(np.mean(layers >= HEAVY_LAYERS)),
            "max_layers": int(layers.max())}


def card_samples(corners, uvs, alpha):
    """A grid of points over the card (world, N x 3) and the atlas alpha under each."""
    c = np.array([tuple(p) for p in corners])
    uv = np.array([tuple(p) for p in uvs])
    across, along = SAMPLES
    a, b = np.meshgrid((np.arange(across) + 0.5) / across, (np.arange(along) + 0.5) / along)
    a, b = a.ravel()[:, None], b.ravel()[:, None]
    weights = ((1 - a) * (1 - b), a * (1 - b), a * b, (1 - a) * b)
    points = sum(w * p for w, p in zip(weights, c))
    texel = sum(w * p for w, p in zip(weights, uv))
    rows, columns = alpha.shape
    x = np.clip((texel[:, 0] * columns).astype(int), 0, columns - 1)
    y = np.clip((texel[:, 1] * rows).astype(int), 0, rows - 1)
    return points, alpha[y, x]


def card_area(corners):
    c = [np.array(tuple(p)) for p in corners]
    return 0.5 * (np.linalg.norm(np.cross(c[1] - c[0], c[2] - c[0])) + np.linalg.norm(np.cross(c[2] - c[0], c[3] - c[0])))


def facade_of(centre, low, high):
    """The side of the bounding box a card centre is nearest: ('x', 0/1) or ('y', 0/1)."""
    distances = {("x", 0): centre[0] - low[0], ("x", 1): high[0] - centre[0], ("y", 0): centre[1] - low[1],
                 ("y", 1): high[1] - centre[1]}
    return min(distances, key=distances.get)


def describe(label, report):
    return (f"{label}: {report['cards']} cards, quad {report['quad_m2']:.1f} m2, leaf {report['leaf_m2']:.1f} m2, "
            f"covered {report['covered_m2']:.1f} m2, layers over covered {report['mean_layers']:.2f} "
            f"(>= {HEAVY_LAYERS} layers on {report['heavy_share']:.0%}, max {report['max_layers']})")


def audit_growth(growth):
    """Prints the overdraw of an ivy growth's wall cards (kit.ivy.IvyGrowth), read against the atlas on disk."""
    from kit.ivy import load_atlas

    image = load_atlas("albedo")
    columns, rows = image.size
    alpha = np.array(image.pixels[:], dtype=np.float32).reshape(rows, columns, 4)[..., 3]
    print(describe("Ivy overdraw", audit_cards([(card.corners, card.uvs) for card in growth.cards], alpha)))
