"""Paints the blue hour's sky: the gradient and sun glow of Tools/ThreePreview/look.js over the scanned clouds.

Writes an equirectangular Radiance file under Assets/_Project/Art/Skies. Usage: python make_skies.py <repo root>
"""
import sys
from pathlib import Path

import numpy as np

SIZE = (1024, 512)
CLOUDS = "overcast_soil_puresky"
# sun direction (Three.js axes), zenith, horizon, glow
SKIES = {
    "canal_bluehour": ((-40, 20, -28), 0x193864, 0x6A6779, 0.21),
}
SUN_TINT = np.array([1.0, 0.56, 0.26])


def read_hdr(path):
    data = path.read_bytes()
    header, body = data.split(b"\n\n", 1)
    size_line, body = body.split(b"\n", 1)
    _, height, _, width = size_line.split()
    height, width = int(height), int(width)
    rows = np.empty((height, 4, width), np.uint8)
    raw = np.frombuffer(body, np.uint8)
    at = 0
    for y in range(height):
        at += 4
        for channel in range(4):
            x = 0
            while x < width:
                run = int(raw[at])
                if run > 128:
                    rows[y, channel, x:x + run - 128] = raw[at + 1]
                    x += run - 128
                    at += 2
                else:
                    rows[y, channel, x:x + run] = raw[at + 1:at + 1 + run]
                    x += run
                    at += 1 + run
    pixels = rows.transpose(0, 2, 1).astype(np.float32)
    return pixels[..., :3] * np.exp2(pixels[..., 3:] - 136)


def write_hdr(path, rgb):
    peak = rgb.max(axis=2)
    fraction, exponent = np.frexp(np.maximum(peak, 1e-32))
    scale = fraction * 256 / np.maximum(peak, 1e-32)
    rgbe = np.dstack([rgb * scale[..., None], exponent + 128]).clip(0, 255).astype(np.uint8)
    height, width = peak.shape
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n" + f"-Y {height} +X {width}\n".encode() + rgbe.tobytes())


def linear(colour):
    srgb = np.array([colour >> 16 & 255, colour >> 8 & 255, colour & 255]) / 255
    return np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4)


def smoothstep(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def paint(clouds, sun, zenith, horizon, glow):
    width, height = SIZE
    # Unity's longitude: u = 0.5 - atan2(z, x) / 2 pi, with x mirrored against Three.js.
    longitude = (0.5 - (np.arange(width) + 0.5) / width) * 2 * np.pi
    latitude = (0.5 - (np.arange(height) + 0.5) / height) * np.pi
    longitude, latitude = np.meshgrid(longitude, latitude)
    ray = np.stack([-np.cos(latitude) * np.cos(longitude), np.sin(latitude), np.cos(latitude) * np.sin(longitude)], -1)
    source_h, source_w = clouds.shape[:2]
    u = np.arctan2(ray[..., 2], ray[..., 0]) / (2 * np.pi) + 0.5
    v = 0.5 - np.arcsin(ray[..., 1].clip(-1, 1)) / np.pi
    cloud = clouds[(v * source_h).astype(int).clip(0, source_h - 1), (u * source_w).astype(int) % source_w]
    up = ray[..., 1:2]
    air = linear(horizon) + (linear(zenith) - linear(horizon)) * smoothstep(-0.05, 0.7, up)
    air = air * (1 + (cloud - 1) * smoothstep(-0.04, 0.18, up))
    facing = np.maximum(ray @ (np.array(sun) / np.linalg.norm(sun)), 0)[..., None]
    # The sun's disc is left out: Unity's directional light already gives its highlight.
    return air + glow * (facing ** 9 * 0.28 + facing ** 180 * 0.87) * SUN_TINT


def main():
    skies = Path(sys.argv[1]) / "Assets/_Project/Art/Skies"
    clouds = read_hdr(skies / CLOUDS / f"{CLOUDS}.hdr")
    print("clouds", clouds.shape, "mean", clouds.mean(axis=(0, 1)))
    for name, (sun, zenith, horizon, glow) in SKIES.items():
        sky = paint(clouds, sun, zenith, horizon, glow)
        write_hdr(skies / name / f"{name}.hdr", sky.astype(np.float32))
        print(name, "upper mean", sky[: SIZE[1] // 2].mean(axis=(0, 1)))


main()
