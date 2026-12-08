"""Cuts the per-element crops of the quality reference board (ConceptArt/QualityReference) that the assets plan
compares our shots against (docs/aaa-assets-plan.md, Phase 0), and puts each next to the matching PhotoTour shot.

Run from the repo root with the folder of a PhotoTour run of Tools/PhotoTours/AssetsTestHouse.json:
    python Tools/Art/crop_quality_reference.py <tour folder> <output folder>
Crops and side-by-sides are written to the output folder as JPEG.
"""
import sys
from pathlib import Path

from PIL import Image

BOARD = Path("ConceptArt/QualityReference")
JPEG_QUALITY = 88
PAIR_HEIGHT = 720
GAP = 8
GAP_COLOUR = (30, 30, 30)

# name: (board image, (left, top, right, bottom) in board pixels, the PhotoTour shot it is compared with)
CROPS = {
    "facade_close": ("coh3-church-square-hud.webp", (1470, 480, 1860, 820), "a1_test_house_closest"),
    "facade_grime": ("coh3-church-square-hud.webp", (520, 140, 800, 520), "a2_test_house_front"),
    "plaster_over_stone": ("coh3-ruined-house-sherman.webp", (260, 160, 760, 540), "a2_test_house_front"),
    "row_three_quarter": ("coh3-town-overhead.webp", (1080, 560, 1720, 860), "a3_test_house_reference"),
    "street_cobbles": ("coh3-town-overhead.webp", (860, 440, 1320, 720), "a4_test_ground"),
    "roof_tiles": ("coh3-church-square-hud.webp", (420, 600, 1040, 1000), "a5_test_house_roof"),
}


def fit_height(picture, height):
    width = round(picture.width * height / picture.height)
    return picture.resize((width, height), Image.LANCZOS)


def side_by_side(ours, reference):
    left, right = fit_height(ours, PAIR_HEIGHT), fit_height(reference, PAIR_HEIGHT)
    pair = Image.new("RGB", (left.width + GAP + right.width, PAIR_HEIGHT), GAP_COLOUR)
    pair.paste(left, (0, 0))
    pair.paste(right, (left.width + GAP, 0))
    return pair


def main(tour_folder, output_folder):
    output_folder.mkdir(parents=True, exist_ok=True)
    for name, (board_image, box, shot) in CROPS.items():
        crop = Image.open(BOARD / board_image).convert("RGB").crop(box)
        crop.save(output_folder / f"ref_{name}.jpg", quality=JPEG_QUALITY)
        shot_path = tour_folder / f"{shot}.png"
        if not shot_path.exists():
            raise FileNotFoundError(f"Crop '{name}' compares with {shot_path}, which the tour did not write.")
        ours = Image.open(shot_path).convert("RGB")
        side_by_side(ours, crop).save(output_folder / f"pair_{name}.jpg", quality=JPEG_QUALITY)
        print(f"{name}: {shot} vs {board_image} {box}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(Path(sys.argv[1]), Path(sys.argv[2]))
