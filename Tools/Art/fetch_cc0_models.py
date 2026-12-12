"""Downloads single-material Poly Haven CC0 models into Assets/_Project/Art/Models/Scanned/<id>/.

Writes <id>.fbx plus <id>_albedo.png, <id>_normal.png (OpenGL) and <id>_mask.png (HDRP mask: R metallic, G occlusion,
B detail mask, A smoothness) packed from Poly Haven's ARM map. A cutout model (leaves, grass) keeps its coverage in the
albedo's alpha. Sets already present are skipped.
Usage: python -I Tools/Art/fetch_cc0_models.py [--resolution 1k] <id> [<id> ...]
"""
import json
import sys
import urllib.request
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageChops

MODEL_ROOT = Path("Assets/_Project/Art/Models/Scanned")
API = "https://api.polyhaven.com/files/{}"
USER_AGENT = "stilargo-asset-fetch"
FULL_DETAIL = 255


def fetch(url):
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(request) as response:
        return response.read()


def image(files, key, resolution):
    entry = files[key][resolution]
    fmt = "png" if "png" in entry else "jpg"
    return Image.open(BytesIO(fetch(entry[fmt]["url"])))


def albedo(files, resolution):
    colour = image(files, "Diffuse", resolution).convert("RGB")
    if "Alpha" in files:
        colour.putalpha(image(files, "Alpha", resolution).convert("L"))
    return colour


def mask_from_arm(arm):
    """Poly Haven ARM is R occlusion, G roughness, B metallic."""
    occlusion, roughness, metallic = arm.convert("RGB").split()
    return Image.merge("RGBA", (metallic, occlusion, Image.new("L", arm.size, FULL_DETAIL), ImageChops.invert(roughness)))


def download(asset, resolution):
    folder = MODEL_ROOT / asset
    if (folder / f"{asset}_mask.png").exists():
        print(f"{asset}: already present")
        return
    folder.mkdir(parents=True, exist_ok=True)
    files = json.loads(fetch(API.format(asset)))
    (folder / f"{asset}.fbx").write_bytes(fetch(files["fbx"][resolution]["fbx"]["url"]))
    albedo(files, resolution).save(folder / f"{asset}_albedo.png")
    image(files, "nor_gl", resolution).convert("RGB").save(folder / f"{asset}_normal.png")
    mask_from_arm(image(files, "arm", resolution)).save(folder / f"{asset}_mask.png")
    print(f"{asset}: done")


def main(args):
    resolution = "1k"
    if "--resolution" in args:
        index = args.index("--resolution")
        resolution = args[index + 1]
        del args[index:index + 2]
    for asset in args:
        download(asset, resolution)


if __name__ == "__main__":
    main(sys.argv[1:])
