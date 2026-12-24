"""Puts the look contest's Three.js references and a round of Unity shots side by side, with their mean brightness.

Usage: python compare.py <web folder> <round folder> [view ...]; writes <round folder>/compare_<view>.jpg
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageStat

REFERENCES = {"waterline": "bluehour_waterline", "bridge": "bluehour_bridge", "overview": "bluehour_overview",
              "house_start": "house_start"}
WIDTH = 1000
LABEL_HEIGHT = 34


def labelled(path, label):
    picture = Image.open(path).convert("RGB")
    picture = picture.resize((WIDTH, WIDTH * picture.height // picture.width), Image.LANCZOS)
    sheet = Image.new("RGB", (WIDTH, picture.height + LABEL_HEIGHT), (24, 24, 24))
    sheet.paste(picture, (0, LABEL_HEIGHT))
    ImageDraw.Draw(sheet).text((12, 6), label, fill=(235, 235, 235), font=ImageFont.truetype("segoeui.ttf", 18))
    return sheet


def main():
    web, folder, *views = sys.argv[1:]
    for view in views or REFERENCES:
        shot = Path(folder) / f"{view}.png"
        if not shot.exists():
            continue
        reference = Path(web) / f"{REFERENCES[view]}.png"
        left, right = labelled(reference, "three.js"), labelled(shot, "Unity")
        pair = Image.new("RGB", (WIDTH * 2 + 6, left.height), (0, 0, 0))
        pair.paste(left, (0, 0))
        pair.paste(right, (WIDTH + 6, 0))
        pair.save(Path(folder) / f"compare_{view}.jpg", quality=90)
        means = [[round(value) for value in ImageStat.Stat(Image.open(path).convert("RGB")).mean] for path in (reference, shot)]
        print(view, "mean rgb three.js", means[0], "unity", means[1])


main()
