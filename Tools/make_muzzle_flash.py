"""Procedural muzzle-flash textures (no downloaded assets): Assets/Resources/Fx/MuzzleFlash/{flash_atlas,spark,puff}.png
flash_atlas.png (256x256, 2x2 cells, top-left origin): A (0,0) 7-point starburst | B (1,0) flame tongue (base left, tip right) |
C (0,1) 5-point starburst | D (1,1) soft halo.   Run:  python Tools/make_muzzle_flash.py   (needs numpy + Pillow)"""
import os, numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Fx", "MuzzleFlash")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def ramp(i):
    """flame colour by intensity: orange edge -> yellow -> hot white core"""
    i = np.clip(i, 0, 1)[..., None]
    orange, yellow, white = np.array([1.0, 0.42, 0.08]), np.array([1.0, 0.82, 0.30]), np.array([1.0, 0.98, 0.86])
    return np.where(i < 0.5, orange + (yellow - orange) * (i / 0.5), yellow + (white - yellow) * ((i - 0.5) / 0.5))

def rgba(inten, alpha=None, color=None):
    inten = np.clip(inten, 0, 1)
    rgb = ramp(inten) if color is None else np.broadcast_to(np.array(color), inten.shape + (3,))
    a = np.clip(inten * 1.25, 0, 1) if alpha is None else np.clip(alpha, 0, 1)
    return np.dstack([rgb, a])

def grid(n):
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    c = (n - 1) / 2.0
    return (x - c) / (n / 2.0), (y - c) / (n / 2.0)

def starburst(n_spikes, phase, sharp, size=128):
    dx, dy = grid(size); r = np.hypot(dx, dy); th = np.arctan2(dy, dx)
    rays = np.abs(np.cos(n_spikes * th / 2 + phase)) ** sharp
    rays *= 0.72 + 0.28 * np.cos(th * 3 + 1.3 + phase)               # uneven spike lengths
    inten = np.exp(-(r / 0.16) ** 2) + 0.95 * rays * np.exp(-(r / (0.10 + 0.55 * rays)) ** 1.6)
    inten *= np.clip((1 - r) / 0.2, 0, 1)
    return rgba(np.clip(inten, 0, 1))

def tongue(size=128):
    s = (np.arange(size) + 0.5) / size
    u, v = np.meshgrid(s, (s - 0.5) * 2.0)                          # u: base -> tip, v: -1..1 across
    width = 0.10 + 0.55 * np.sqrt(u) * (1 - u) ** 0.9
    width *= 1 + 0.18 * np.sin(u * 14 + v * 3)
    inten = np.exp(-(v / width) ** 2 * 1.6) * (1 - u) ** 0.75
    inten *= np.clip((1 - np.abs(v)) / 0.15, 0, 1) * np.clip((0.98 - u) / 0.06, 0, 1)
    return rgba(np.clip(inten * 1.15, 0, 1))

def halo(size=128):
    dx, dy = grid(size); r = np.hypot(dx, dy)
    g = np.exp(-(r / 0.42) ** 2) * np.clip((1 - r) / 0.25, 0, 1)
    return rgba(g * 0.6, alpha=g * 0.9, color=ramp(np.array(0.42)))

def dot(size=32):
    dx, dy = grid(size); r = np.hypot(dx, dy)
    g = np.exp(-(r / 0.45) ** 2) * np.clip((1 - r) / 0.25, 0, 1)
    return rgba(0.55 + 0.45 * g, alpha=g)

def puff(size=128):
    n = np.zeros((size, size))
    for cells, amp in ((4, 0.55), (8, 0.3), (16, 0.15)):
        g = rng.random((cells, cells)); img = Image.fromarray((g * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
        n += np.asarray(img, dtype=np.float64) / 255.0 * amp
    dx, dy = grid(size); r = np.hypot(dx, dy)
    env = np.clip(1 - r / 0.95, 0, 1) ** 1.4
    a = np.clip((n * 0.95 + 0.15) * env, 0, 1)
    return rgba(np.full((size, size), 0.5), alpha=a, color=(0.80, 0.79, 0.77))

def save(arr, name):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name))

atlas = np.zeros((256, 256, 4))
atlas[0:128, 0:128] = starburst(7, 0.4, 3.0)
atlas[0:128, 128:256] = tongue()
atlas[128:256, 0:128] = starburst(5, 1.1, 5.0)
atlas[128:256, 128:256] = halo()
save(atlas, "flash_atlas.png"); save(dot(), "spark.png"); save(puff(), "puff.png")
print("muzzle flash textures written to", os.path.normpath(OUT))
