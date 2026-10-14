#!/usr/bin/env python3
"""Generate tileable normal maps from painted seamless albedo textures (GDD 9.1).

Method: luminance -> normalise -> two-scale gaussian blur (FFT, wraps so the result stays seamless)
-> central-difference slope -> tangent-space normal (OpenGL / Unity: +Y up).

Usage (from the project root):
    python Tools/Textures/make_normal_maps.py                       # the default cave set below
    python Tools/Textures/make_normal_maps.py a.jpg b.png --strength 1.6
Output: <name>_n.png next to each input. In Unity import the result as Texture Type = Normal map
(Repeat, Trilinear, aniso 8, max 2048, CompressedHQ). Needs numpy + Pillow (no scipy).
"""
import argparse
import os
import numpy as np
from PIL import Image

TEX_DIR = os.path.join("Assets", "Textures", "CaveRock")
# (file, strength): floor / wall / ceiling set + rock decor textures
DEFAULTS = [
    ("zemin_1.jpg", 2.0), ("zemin_2.jpg", 2.0),
    ("duvar_1.jpg", 1.6), ("duvar_2.jpg", 1.6),
    ("tavan_1.jpg", 2.5), ("tavan_2.jpg", 2.5),
    ("rock_main.png", 1.6), ("rock_main_alt_2k.jpg", 1.6),
]


def gblur(a, sigma):
    """Gaussian blur with wrap-around via FFT (keeps tileability)."""
    fy = np.fft.fftfreq(a.shape[0])[:, None]
    fx = np.fft.fftfreq(a.shape[1])[None, :]
    k = np.exp(-2 * np.pi ** 2 * sigma * sigma * (fx * fx + fy * fy))
    return np.real(np.fft.ifft2(np.fft.fft2(a) * k)).astype(np.float32)


def normal_from(src, out, strength, fine=1.2, coarse=6.0, coarse_weight=0.5):
    a = np.asarray(Image.open(src).convert("RGB")).astype(np.float32) / 255.0
    lum = a @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    lum = (lum - lum.mean()) / (lum.std() + 1e-5)
    scale = a.shape[0] / 2048.0  # blur radii are specified for 2048 px
    h = (1 - coarse_weight) * gblur(lum, fine * scale) + coarse_weight * gblur(lum, coarse * scale) * 2.0
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
    nx, ny, nz = -dx * strength, dy * strength, np.ones_like(h)  # image rows go down, tangent +Y goes up
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([nx / ln, ny / ln, nz / ln], -1) * 0.5 + 0.5
    Image.fromarray((rgb * 255 + 0.5).astype(np.uint8)).save(out)
    print(f"{src} -> {out} (strength {strength})")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("files", nargs="*", help="albedo images (default: the cave set in Assets/Textures/CaveRock)")
    ap.add_argument("--strength", type=float, default=None, help="slope multiplier (default 1.6-2.5 per file)")
    ap.add_argument("--fine", type=float, default=1.2, help="fine blur sigma at 2048 px")
    ap.add_argument("--coarse", type=float, default=6.0, help="coarse blur sigma at 2048 px")
    args = ap.parse_args()
    jobs = [(f, args.strength or 1.6) for f in args.files] if args.files else [
        (os.path.join(TEX_DIR, f), args.strength or s) for f, s in DEFAULTS]
    for src, st in jobs:
        if not os.path.exists(src):
            print("skip (missing):", src)
            continue
        base = os.path.splitext(src)[0]
        normal_from(src, base + "_n.png", st, args.fine, args.coarse)


if __name__ == "__main__":
    main()
