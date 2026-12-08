"""Before/after close-ups of the test house, one image per element, cut from two runs of the test-house PhotoTour
(Tools/PhotoTours/AssetsTestHouse.json) so each step of docs/aaa-assets-plan.md can be reviewed element by element.

Run from the repo root:
    python Tools/Art/compare_closeups.py <before folder> <after folder> <output folder>
The folders hold the tour's shots as .png or .jpg. Each close-up is cut from the same pixels of both shots, enlarged
without smoothing (so no detail is invented), labelled, and written as <element>.jpg plus an all-in-one sheet.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ENLARGE = 2
JPEG_QUALITY = 92
GAP = 8
LABEL_HEIGHT = 36
LABEL_SIZE = 24
BACKGROUND = (30, 30, 30)
TEXT = (235, 235, 235)
SHOT_EXTENSIONS = (".png", ".jpg")

# element: (tour shot, (left, top, right, bottom) in pixels of a 1920 x 1080 shot)
CLOSEUPS = {
    "01_quoins_corner": ("a1_test_house_closest", (400, 60, 660, 400)),
    "02_window_head_keystones": ("a1_test_house_closest", (670, 220, 890, 420)),
    "03_shutters": ("a1_test_house_closest", (860, 260, 1060, 460)),
    "04_flower_box": ("a1_test_house_closest", (680, 380, 900, 540)),
    "05_door_lantern": ("a1_test_house_closest", (990, 490, 1270, 720)),
    "06_plinth_step": ("a1_test_house_closest", (620, 600, 1300, 730)),
    "07_corner_side": ("a1b_test_house_closest_angle", (860, 60, 1240, 560)),
    "08_eaves_cornice": ("a2_test_house_front", (640, 120, 1280, 360)),
    "09_roof_hip_chimney": ("a5_test_house_roof", (820, 300, 1220, 700)),
    "10_roof_eave_corner": ("a5_test_house_roof", (500, 600, 900, 820)),
}


def find_shot(folder, shot):
    for extension in SHOT_EXTENSIONS:
        path = folder / f"{shot}{extension}"
        if path.exists():
            return path
    raise FileNotFoundError(f"No {shot} (.png or .jpg) in {folder}.")


def enlarged(folder, shot, box):
    picture = Image.open(find_shot(folder, shot)).convert("RGB").crop(box)
    return picture.resize((picture.width * ENLARGE, picture.height * ENLARGE), Image.NEAREST)


def labelled_pair(name, before, after):
    font = ImageFont.load_default(LABEL_SIZE)
    width = before.width + GAP + after.width
    pair = Image.new("RGB", (width, LABEL_HEIGHT + before.height), BACKGROUND)
    pair.paste(before, (0, LABEL_HEIGHT))
    pair.paste(after, (before.width + GAP, LABEL_HEIGHT))
    draw = ImageDraw.Draw(pair)
    draw.text((8, 4), f"BEFORE  {name}", fill=TEXT, font=font)
    draw.text((before.width + GAP + 8, 4), "AFTER", fill=TEXT, font=font)
    return pair


def sheet_of(pairs):
    width = max(pair.width for pair in pairs)
    sheet = Image.new("RGB", (width, sum(pair.height + GAP for pair in pairs)), BACKGROUND)
    top = 0
    for pair in pairs:
        sheet.paste(pair, (0, top))
        top += pair.height + GAP
    return sheet


def main(before_folder, after_folder, output_folder):
    output_folder.mkdir(parents=True, exist_ok=True)
    pairs = []
    for name, (shot, box) in CLOSEUPS.items():
        pair = labelled_pair(name, enlarged(before_folder, shot, box), enlarged(after_folder, shot, box))
        pair.save(output_folder / f"{name}.jpg", quality=JPEG_QUALITY)
        pairs.append(pair)
    sheet_of(pairs).save(output_folder / "all_closeups.jpg", quality=JPEG_QUALITY)
    print(f"{len(pairs)} close-ups written to {output_folder}")


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    main(Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]))
