"""Builds the HUD plate and icons in Assets/StreamingAssets/Hud from the Frontline concept in design/hud.

Run from the repo root: python Tools/Art/hud/build_hud_art.py   (needs Pillow and Microsoft Edge)
The game tints both, so the plate is neutral grey and the icons are white on transparent.
"""
import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageStat

REPO = Path(__file__).resolve().parents[3]
CONCEPT = REPO / "design" / "hud"
OUTPUT = REPO / "Assets" / "StreamingAssets" / "Hud"
EDGE = Path("C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe")
ICON_PIXELS = 96
PLATE_SIZE = (512, 384)
PLATE_MEAN = 205
PLATE_CONTRAST = 1.6

CONCEPT_ICONS = ["stand", "crouch", "prone", "distract", "aggressive", "defensive", "hold", "eye", "sound"]
OWN_ICONS = {
    "fists": "M6 12V9a1.5 1.5 0 0 1 3 0V7.500a1.500 1.500 0 0 1 3 0 1.500 1.500 0 0 1 3 0V9a1.500 1.500 0 0 1 3 0v6a6 6 0 0 1-12 0z M9 9v3M12 7.500V12M15 9v3M6 14h5",
    "knife": "M20 3 9 14l2.500 2.500C16 13 19 9 20 3Z M10 15.500 4.500 21M6.500 13l5 5",
    "pistol": "M3 7h18v4H11.500L10.500 14H8.500L7 20H3.500L5 11H3z",
    "rifle": "M2 17l2-5h7l1-1.500h10V12h-8l-1.500 1.500H11L10 18H8l.500-4H7l-2 3z M11 10V8h5",
    "strike": "m12 2 2 6 6-3-3 6 5 2-6 2 2 6-6-4-4 5-1-6-6 1 4-4-4-4 6 0z",
    "reload": "M19 12a7 7 0 1 1-2-5l2 2M19 4v5h-5",
    "bandage": "M8.500 3h7v5.500H21v7h-5.500V21h-7v-5.500H3v-7h5.500z",
    "bottle": "M10 2h4v5l2.500 3v11.500h-9V10L10 7z M7.500 14h9",
    "planks": "M3 5h18v4H3z M3 10h18v4H3z M3 15h18v4H3z",
    "ammo": "M5.500 21V10q0-4 2.250-6 2.250 2 2.250 6v11z M14 21V10q0-4 2.250-6 2.250 2 2.250 6v11z M5.500 17H10M14 17h4.500",
    "knockout": "M5 12a7 7 0 1 0 14 0 7 7 0 0 0-14 0Z M8.500 9.500l2 2m0-2-2 2M13.500 9.500l2 2m0-2-2 2M9.500 16h5",
    "notice": "M4 12a8 8 0 1 0 16 0 8 8 0 0 0-16 0Z M12 11v5M12 7.500v.500",
}


def concept_paths():
    script = (CONCEPT / "hud.js").read_text(encoding="utf-8")
    block = script[script.index("const icons = {"):script.index("const scenarios")]
    paths = dict(re.findall(r'(\w+): "([^"]+)"', block))
    return {name: paths[name] for name in CONCEPT_ICONS}


def build_icons():
    icons = {**concept_paths(), **OWN_ICONS}
    svgs = "".join(
        f'<svg viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="1.9" stroke-linecap="round" '
        f'stroke-linejoin="round" style="position:absolute;top:0;left:{index * ICON_PIXELS}px" '
        f'width="{ICON_PIXELS}" height="{ICON_PIXELS}"><path d="{path}"/></svg>'
        for index, path in enumerate(icons.values()))
    folder = OUTPUT / "Icons"
    folder.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as temporary:
        page = Path(temporary) / "icons.html"
        sheet = Path(temporary) / "icons.png"
        page.write_text(f'<body style="margin:0">{svgs}</body>', encoding="utf-8")
        subprocess.run(
            [str(EDGE), "--headless=new", "--disable-gpu", f"--user-data-dir={temporary}/profile",
             "--default-background-color=00000000", f"--window-size={len(icons) * ICON_PIXELS},400",
             f"--screenshot={sheet}", page.as_uri()],
            check=True, capture_output=True, timeout=60)
        with Image.open(sheet) as image:
            for index, name in enumerate(icons):
                left = index * ICON_PIXELS
                image.crop((left, 0, left + ICON_PIXELS, ICON_PIXELS)).save(folder / f"{name}.png", optimize=True)


def build_plate():
    with Image.open(CONCEPT / "assets" / "frontline" / "steel.png") as steel:
        grey = steel.convert("L").resize(PLATE_SIZE, Image.LANCZOS)
    mean = ImageStat.Stat(grey).mean[0]
    plate = grey.point(lambda value: max(0, min(255, round(PLATE_MEAN * (1 + PLATE_CONTRAST * (value / mean - 1))))))
    plate.convert("RGB").save(OUTPUT / "plate.png", optimize=True)


if __name__ == "__main__":
    build_plate()
    build_icons()
