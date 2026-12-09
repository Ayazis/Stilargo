"""Named colours for buildings' own slots (make_materials' colours).

Render colours are multipliers over the plaster scan (already beige, mean linear 0.49, 0.44, 0.34; the wear map darkens
it ~14%); the comment gives the linear colour each lands on. Mediterranean render is bright: darker creams read
khaki-olive in the town's afternoon light.
"""
SAND = (1.6, 1.36, 0.98)  # ~(0.67, 0.52, 0.29)
CREAM = (1.76, 1.78, 1.9)  # ~(0.74, 0.68, 0.56)
ROSE = (1.67, 1.31, 1.46)  # ~(0.7, 0.5, 0.43)
TERRACOTTA = (1.48, 0.94, 0.78)  # ~(0.62, 0.36, 0.23)
OCHRE = (1.67, 1.31, 0.75)  # ~(0.7, 0.5, 0.22)
# The corner house's render: a deeper, weathered ochre, as in ConceptArt/CanalTown/stilargo-finished-gameplay.png.
WEATHERED_OCHRE = (1.55, 1.12, 0.6)  # ~(0.65, 0.43, 0.18)

SHOP_GREEN = (0.35, 0.52, 0.42)
SHOP_OXBLOOD = (0.62, 0.2, 0.16)
SHOP_BLUE = (0.3, 0.42, 0.62)
SHOP_CREAM = (1.3, 1.25, 1.1)  # light enough for dark lettering to read on a fascia in shade
CANVAS_RED = (1.1, 0.35, 0.28)
CANVAS_GREEN = (0.45, 0.75, 0.5)
