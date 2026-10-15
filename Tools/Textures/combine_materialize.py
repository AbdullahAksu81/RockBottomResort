#!/usr/bin/env python3
"""Merge Materialize output into our maps (GDD 9.1). Run from the project root:
    python Tools/Textures/combine_materialize.py zemin_1 zemin_2

Needs, in Assets/Textures/CaveRock: <name>.jpg (albedo), <name>_n.png (ours, make_normal_maps.py),
and Materialize's <name>NormalMap.png / <name>AmbientOcclusionMap.png.
Writes <name>_n.png (ours + 0.7 x Materialize grain; Materialize's X is mirrored vs Unity, so it is flipped)
and <name>_ao.png (albedo x contrast-stretched AO, so AO costs nothing at runtime).
"""
import sys
import numpy as np
from PIL import Image

D = "Assets/Textures/CaveRock/"


def load(f):
    return np.asarray(Image.open(D + f).convert("RGB")).astype(np.float32) / 255.0


def run(name, grain=0.7, ao_min=0.7):
    base = load(name + ".jpg")
    ours = load(name + "_n.png") * 2 - 1
    mat = load(name + "NormalMap.png") * 2 - 1
    mat[..., 0] *= -1  # Materialize X is mirrored relative to Unity's tangent space
    xy = ours[..., :2] + grain * mat[..., :2]
    z = np.ones(xy.shape[:2], dtype=np.float32)
    ln = np.sqrt((xy ** 2).sum(-1) + z * z)
    n = np.dstack([xy[..., 0] / ln, xy[..., 1] / ln, z / ln]) * 0.5 + 0.5
    Image.fromarray((n * 255 + 0.5).astype(np.uint8)).save(D + name + "_n.png")
    ao = load(name + "AmbientOcclusionMap.png")[..., 0]
    lo, hi = np.percentile(ao, 1), np.percentile(ao, 99.5)
    ao = np.clip((ao - lo) / max(hi - lo, 1e-4), 0, 1)
    out = base * (ao_min + (1 - ao_min) * ao)[..., None]
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(D + name + "_ao.png")
    print(name, "ok")


if __name__ == "__main__":
    for nm in sys.argv[1:]:
        run(nm)
