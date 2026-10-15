#!/usr/bin/env python3
"""Pack a luminance-derived height into the ALPHA of a wall albedo (GDD 9.1, height-based blending).
    python Tools/Textures/pack_height.py duvar_1 duvar_2
Reads Assets/Textures/CaveRock/<name>.jpg, writes <name>_h.png (RGB = albedo, A = height 0..1; high = ridge).
The shader (_HeightBlend) uses the wall alpha so ridges keep the wall texture while hollows fill with floor dust / ceiling.
Import the result as Default, sRGB, Alpha Source = Input Texture Alpha, 'Alpha Is Transparency' OFF.
"""
import sys
import numpy as np
from PIL import Image

D = "Assets/Textures/CaveRock/"


def gblur(a, s):
    fy = np.fft.fftfreq(a.shape[0])[:, None]; fx = np.fft.fftfreq(a.shape[1])[None, :]
    return np.real(np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * np.pi ** 2 * s * s * (fx * fx + fy * fy)))).astype(np.float32)


def run(name, sigma=4.0):
    rgb = np.asarray(Image.open(D + name + ".jpg").convert("RGB"))
    lum = (rgb.astype(np.float32) / 255) @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
    h = gblur(lum, sigma * rgb.shape[0] / 2048.0)
    lo, hi = np.percentile(h, 2), np.percentile(h, 98)
    h = np.clip((h - lo) / max(hi - lo, 1e-4), 0, 1)
    out = np.dstack([rgb, (h * 255 + 0.5).astype(np.uint8)])
    Image.fromarray(out, "RGBA").save(D + name + "_h.png")
    print(name, "ok")


if __name__ == "__main__":
    for n in sys.argv[1:]:
        run(n)
