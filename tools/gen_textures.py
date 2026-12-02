#!/usr/bin/env python3
"""Zone Zero BR - procedural PBR texture generator.

Generates tileable albedo / normal / roughness maps and RGBA sprites
into the Unity project. Pure numpy + Pillow, no external assets.

Usage:  python3 tools/gen_textures.py
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_ZoneZero", "Art", "Textures")
rng = np.random.default_rng(20240501)


# ---------------------------------------------------------------- noise utils
def _smooth_grid(size, cells, seed):
    """Tileable smooth value-noise grid of `size` px from `cells` lattice."""
    r = np.random.default_rng(seed)
    lat = r.random((cells, cells)).astype(np.float32)
    big = Image.fromarray((lat * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
    return np.asarray(big, dtype=np.float32) / 255.0


def fbm(size, octaves=(4, 8, 16, 32), weights=None, seed=0):
    weights = weights or [1.0 / (i + 1) for i in range(len(octaves))]
    acc = np.zeros((size, size), dtype=np.float32)
    wsum = sum(weights)
    for i, cells in enumerate(octaves):
        acc += _smooth_grid(size, cells, seed + i * 977) * weights[i]
    return acc / wsum


def tileable_normal(height, strength=2.0):
    """Normal map from height field (Sobel, wraps at edges)."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    nz = np.ones_like(height)
    length = np.sqrt(gx * gx + gy * gy + 1.0)
    n = np.stack((-gx / length, -gy / length, nz / length), axis=-1)
    img = ((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8)
    return img[:, :, ::-1]  # RGB -> Unity expects X+ left? keep OpenGL/Y-: fine for URP default


def save_rgb(name, arr):
    Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGB").save(os.path.join(OUT, name + ".png"))
    print("  +", name + ".png")


def save_pbr(name, albedo, height, rough, strength=2.0, metal=None):
    save_rgb(name + "_albedo", albedo)
    Image.fromarray(tileable_normal(height, strength), "RGB").save(os.path.join(OUT, name + "_normal.png"))
    if metal is None:
        save_rgb(name + "_mask", np.dstack([rough * 255, rough * 255, rough * 255]))
    else:
        save_rgb(name + "_mask", np.dstack([metal * 255, rough * 255, np.zeros_like(rough)]))
    print("  =", name, "PBR set done")


# ---------------------------------------------------------------- surfaces
def grass(size=1024):
    n = fbm(size, (6, 12, 24, 64), seed=11)
    blades = fbm(size, (48, 96, 192), seed=12)
    base = np.zeros((size, size, 3), dtype=np.float32)
    base[..., 0] = 46 + n * 40
    base[..., 1] = 78 + n * 70 + blades * 45
    base[..., 2] = 34 + n * 30
    dirt = fbm(size, (4, 8), seed=13)
    mask = np.clip((dirt - 0.62) * 4, 0, 1)[..., None]
    dirt_col = np.dstack([96 + n * 30, 78 + n * 24, 52 + n * 16])
    albedo = base * (1 - mask) + dirt_col * mask
    save_pbr("ground_grass", albedo, n, 0.85 + blades * 0.1, strength=1.4)


def dirt(size=1024):
    n = fbm(size, (5, 10, 20, 40), seed=21)
    pebbles = (fbm(size, (64, 128), seed=22) > 0.74).astype(np.float32)
    albedo = np.dstack([118 + n * 46, 96 + n * 36, 66 + n * 26]) * (1 - pebbles * 0.25)[..., None]
    save_pbr("ground_dirt", albedo, n, 0.8 + pebbles * 0.15, strength=1.2)


def concrete(size=1024):
    n = fbm(size, (4, 8, 16, 32, 64), seed=31)
    stains = np.clip((fbm(size, (3, 6), seed=32) - 0.55) * 3, 0, 1)
    v = 150 + n * 55 - stains * 45
    albedo = np.dstack([v, v * 0.99, v * 0.96])
    save_pbr("wall_concrete", albedo, n, 0.75 + stains * 0.15, strength=1.6)


def wood(size=1024):
    y = np.linspace(0, np.pi * 22, size, dtype=np.float32)[:, None] * np.ones((1, size), np.float32)
    warp = fbm(size, (4, 8), seed=41) * 2.2
    grain = np.sin(y + warp) * 0.5 + 0.5
    knots = fbm(size, (6, 12), seed=42)
    v = (0.45 + grain * 0.35) * (1 - knots * 0.15)
    albedo = np.dstack([170 * v, 118 * v, 70 * v])
    save_pbr("wood_crate", albedo, grain * 0.6 + knots * 0.4, 0.7 + grain * 0.1, strength=1.0)


def gunmetal(size=1024):
    n = fbm(size, (8, 16, 32, 64), seed=51)
    scratches = (fbm(size, (96, 192), seed=52) > 0.78).astype(np.float32)
    v = 62 + n * 26 + scratches * 34
    albedo = np.dstack([v, v * 1.02, v * 1.06])
    metal = np.ones_like(n) * 0.9
    rough = 0.42 + n * 0.2 - scratches * 0.18
    save_pbr("gunmetal", albedo, n, rough, strength=1.8, metal=metal)


def rust_metal(size=512):
    n = fbm(size, (5, 10, 20, 40), seed=61)
    rust = np.clip((fbm(size, (6, 12, 24), seed=62) - 0.45) * 2.5, 0, 1)
    steel = np.dstack([130 + n * 30] * 3)
    rust_col = np.dstack([138 + n * 40, 66 + n * 24, 30 + n * 14])
    albedo = steel * (1 - rust[..., None]) + rust_col * rust[..., None]
    save_pbr("metal_rust", albedo, n, 0.35 + rust * 0.5, strength=1.5, metal=(1 - rust) * 0.9)


def camo(size=512):
    n = fbm(size, (3, 6, 12, 24), seed=71)
    cols = np.array([[62, 70, 44], [96, 96, 70], [44, 48, 34], [120, 112, 82]], dtype=np.float32)
    q = np.digitize(n, [0.35, 0.55, 0.72])
    albedo = cols[q]
    save_pbr("fabric_camo", albedo, n, np.full_like(n, 0.92), strength=1.1)


def hands(size=512):
    n = fbm(size, (4, 8, 16), seed=81)
    albedo = np.dstack([196 + n * 24, 150 + n * 20, 122 + n * 18])
    save_pbr("skin_hands", albedo, n, np.full_like(n, 0.65), strength=0.6)


# ---------------------------------------------------------------- sprites (RGBA)
def save_rgba(name, img):
    img.save(os.path.join(OUT, "sprites", name + ".png"))
    print("  + sprites/" + name + ".png")


def sprites(size=256):
    os.makedirs(os.path.join(OUT, "sprites"), exist_ok=True)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    cx = cy = size / 2
    r = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / (size / 2)

    # muzzle flash: hot core + star spikes
    core = np.clip(1 - r, 0, 1) ** 2
    ang = np.arctan2(yy - cy, xx - cx)
    spikes = (np.abs(np.cos(ang * 4)) ** 22) * np.clip(1.25 - r, 0, 1)
    a = np.clip(core * 0.8 + spikes * 0.9, 0, 1)
    col = np.dstack([255 * np.ones_like(a), (170 + 85 * core) * np.ones_like(a), 90 + 165 * core])
    img = np.dstack([col, a * 255]).astype(np.uint8)
    save_rgba("muzzle_flash", Image.fromarray(img, "RGBA").filter(ImageFilter.GaussianBlur(1.2)))

    # soft smoke puff
    smoke = np.clip(1 - r, 0, 1) ** 1.6 * (0.65 + 0.35 * fbm(size, (8, 16), seed=91))
    img = np.dstack([np.full_like(smoke, 185), np.full_like(smoke, 185), np.full_like(smoke, 190), smoke * 235]).astype(np.uint8)
    save_rgba("smoke_puff", Image.fromarray(img, "RGBA"))

    # tracer: horizontal fading line
    line = np.clip(1 - np.abs(yy - cy) / 6, 0, 1) * np.clip(1 - xx / size, 0, 1) ** 0.4
    img = np.dstack([255 * line, 230 * line, 150 * line, 255 * line]).astype(np.uint8)
    save_rgba("tracer", Image.fromarray(img, "RGBA"))

    # grass billboard cluster (alpha cutout)
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for i in range(26):
        x0 = rng.integers(8, size - 8)
        h = rng.integers(size // 3, size - 6)
        sway = rng.integers(-18, 18)
        w = rng.integers(3, 7)
        g = int(rng.integers(70, 130))
        d.polygon([(x0, size), (x0 + w, size), (x0 + w + sway, size - h), (x0 + sway, size - h)], fill=(g, g + int(g * 0.6), int(g * 0.45), 255))
    save_rgba("grass_billboard", img)

    # hit spark
    spark = np.clip(1 - r, 0, 1) ** 3
    img = np.dstack([255 * spark, 220 * spark, 120 * spark, 255 * spark]).astype(np.uint8)
    save_rgba("hit_spark", Image.fromarray(img, "RGBA"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    print("Generating PBR textures ->", os.path.abspath(OUT))
    grass(); dirt(); concrete(); wood(); gunmetal(); rust_metal(); camo(); hands()
    sprites()
    print("Done.")
