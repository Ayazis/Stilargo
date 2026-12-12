"""Downloads CC0 texture sets into Assets/_Project/Art/Textures/<id>/ in the layout SurfaceTextures expects.

Ids are Poly Haven ids, or ambientCG ids prefixed with `ambientcg:` (e.g. ambientcg:Grass004).
For each id: <id>_albedo.jpg, <id>_normal.jpg (OpenGL), <id>_mask.png (HDRP mask: occlusion from the AO map when there
is one, smoothness from roughness) and, with --height, <id>_height.jpg for parallax. Sets already present are skipped.
Usage: python -I Tools/Art/fetch_cc0_textures.py [--resolution 2k] [--height] <id> [<id> ...]
Sets fetched for the ruins: dry_decay_leaves (the leaf-strewn soil round a ruin's walls, kit.wall_foot).

With --leaf-scans it instead fetches the raw ambientCG leaf scans the Boston ivy textures are modelled on
(boston_ivy.py: LeafSet029 healthy, LeafSet017 old and damaged), every map as shipped, into Builds/Assets/ivy_boston/:
    python -I Tools/Art/fetch_cc0_textures.py --leaf-scans
"""
import json
import sys
import urllib.request
import zipfile
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageChops

TEXTURE_ROOT = Path("Assets/_Project/Art/Textures")
API = "https://api.polyhaven.com/files/{}"
USER_AGENT = "stilargo-asset-fetch"
NON_METAL = 0
FULL_DETAIL = 255
NO_OCCLUSION = 255


def fetch(url):
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(request) as response:
        return response.read()


def map_url(files, key, resolution):
    """The jpg of a map at the resolution, falling back to png (Poly Haven ships some maps only as png)."""
    entry = files.get(key, {}).get(resolution)
    if entry is None:
        return None
    for fmt in ("jpg", "png"):
        if fmt in entry:
            return entry[fmt]["url"]
    return None


AMBIENTCG_PREFIX = "ambientcg:"
AMBIENTCG_URL = "https://ambientcg.com/get?file={}_{}-JPG.zip"
AMBIENTCG_MAPS = {"albedo": "Color", "normal": "NormalGL", "roughness": "Roughness", "ao": "AmbientOcclusion",
                  "height": "Displacement"}


LEAF_SCAN_ROOT = Path("Builds/Assets/ivy_boston")
LEAF_SCANS = {"LeafSet029": "4K", "LeafSet017": "4K"}  # ambientCG id: resolution


def download_leaf_scans():
    """The leaf scans, unpacked whole (opacity and scattering included): they are sources, not game textures."""
    for asset, resolution in LEAF_SCANS.items():
        folder = LEAF_SCAN_ROOT / asset
        if (folder / f"{asset}_{resolution}-JPG_Color.jpg").exists():
            print(f"{asset}: already present")
            continue
        folder.mkdir(parents=True, exist_ok=True)
        zipfile.ZipFile(BytesIO(fetch(AMBIENTCG_URL.format(asset, resolution)))).extractall(folder)
        print(f"{asset}: done")


def download_ambientcg_set(asset, resolution, with_height):
    folder = TEXTURE_ROOT / asset
    if (folder / f"{asset}_mask.png").exists():
        print(f"{asset}: already present")
        return
    folder.mkdir(parents=True, exist_ok=True)
    archive = zipfile.ZipFile(BytesIO(fetch(AMBIENTCG_URL.format(asset, resolution.upper()))))
    images = {}
    for role, suffix in AMBIENTCG_MAPS.items():
        name = next((n for n in archive.namelist() if n.endswith(f"_{suffix}.jpg")), None)
        if name is None:
            if role in ("ao", "height"):
                continue
            raise SystemExit(f"{asset}: the archive has no {suffix} map")
        images[role] = Image.open(BytesIO(archive.read(name)))
    save_set(folder, asset, images, with_height)


def save_set(folder, asset, images, with_height):
    images["albedo"].convert("RGB").save(folder / f"{asset}_albedo.jpg", quality=92)
    images["normal"].convert("RGB").save(folder / f"{asset}_normal.jpg", quality=95)
    if with_height:
        images["height"].convert("L").save(folder / f"{asset}_height.jpg", quality=95)
    save_mask(folder / f"{asset}_mask.png", images["roughness"].convert("L"), images.get("ao"))
    print(f"{asset}: done")


def download_set(asset, resolution, with_height):
    if asset.startswith(AMBIENTCG_PREFIX):
        download_ambientcg_set(asset[len(AMBIENTCG_PREFIX):], resolution, with_height)
        return
    folder = TEXTURE_ROOT / asset
    if (folder / f"{asset}_mask.png").exists():
        print(f"{asset}: already present")
        return
    folder.mkdir(parents=True, exist_ok=True)
    files = json.loads(fetch(API.format(asset)))
    wanted = {"albedo": "Diffuse", "normal": "nor_gl", "roughness": "Rough", "ao": "AO"}
    if with_height:
        wanted["height"] = "Displacement"
    images = {}
    for role, key in wanted.items():
        url = map_url(files, key, resolution)
        if url is None:
            if role in ("ao",):
                continue
            raise SystemExit(f"{asset}: no {key} map at {resolution}")
        images[role] = Image.open(BytesIO(fetch(url)))
    save_set(folder, asset, images, with_height)


def save_mask(path, roughness, ambient_occlusion):
    size = roughness.size
    occlusion = ambient_occlusion.convert("L").resize(size) if ambient_occlusion is not None else Image.new("L", size, NO_OCCLUSION)
    Image.merge("RGBA", (Image.new("L", size, NON_METAL), occlusion, Image.new("L", size, FULL_DETAIL),
                         ImageChops.invert(roughness))).save(path)


def main(args):
    if "--leaf-scans" in args:
        download_leaf_scans()
        return
    resolution = "2k"
    with_height = "--height" in args
    if "--resolution" in args:
        resolution = args[args.index("--resolution") + 1]
    assets = [a for i, a in enumerate(args) if not a.startswith("--") and (i == 0 or args[i - 1] != "--resolution")]
    if not assets:
        raise SystemExit(__doc__)
    for asset in assets:
        download_set(asset, resolution, with_height)


if __name__ == "__main__":
    main(sys.argv[1:])
