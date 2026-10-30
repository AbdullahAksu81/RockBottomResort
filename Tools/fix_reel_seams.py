"""Hides the seams between the 6 symbol cells of the slot reel strips (Assets/Hotel/Textures/reel_*.jpg).

Each strip is 6 stacked "cards". Wrapped around the reel drum, the thin dark/bright card frames at every cell boundary and the tone jump
from one card to the next show up as lines. At each boundary this
  1. finds the rows whose side margins (where no symbol ever reaches) differ from the normal parchment tone and fills only those thin rows
     (symbols start at least ~10 px away from a boundary, so they are not touched),
  2. continues the dark side outline across the boundary, and
  3. evens out the remaining parchment tone around the boundary.
It always starts from the ORIGINAL texture (git HEAD, or the .orig copy next to it), so it can be run any number of times.
Run it again after the textures are re-exported from Blender (Tools/export_hotel.py overwrites them):  python3 Tools/fix_reel_seams.py
"""
import sys, subprocess, numpy as np, cv2

STRIPS = ['reel_medkit.jpg', 'reel_gold_w.jpg', 'reel_miner.jpg']
DIR = 'Assets/Hotel/Textures/'
EDGE = 8           # width of the side outline (left alone, continued across boundaries)
REACH = 24         # how far from a boundary rows are examined
MAXBAND = 18       # at most this many rows around one boundary are repainted
STRONG = 25        # only rows this far from the parchment tone are repainted (lines, dark bands); mild shading is only tone-matched

def original(name):
    data = subprocess.check_output(['git', 'show', 'HEAD:' + DIR + name])
    return cv2.imdecode(np.frombuffer(data, np.uint8), cv2.IMREAD_COLOR)

def fix(name):
    bgr = original(name); H, W = bgr.shape[:2]; ch = H / 6.0
    roll = 100
    bgr = np.roll(bgr, roll, axis=0)
    gray = cv2.cvtColor(bgr, cv2.COLOR_BGR2GRAY).astype(np.float32)
    margin = np.concatenate([gray[:, 10:22], gray[:, W - 22:W - 10]], axis=1)
    prof = np.median(margin, axis=1); tone = float(np.median(prof))
    bad = np.abs(prof - tone) > STRONG
    seams = [int(round(k * ch)) + roll for k in range(6)]
    mask = np.zeros((H, W), np.uint8); repainted = 0
    for y in seams:
        rows = [r for r in range(max(1, y - REACH), min(H - 2, y + REACH + 1)) if bad[r]]
        if not rows: continue
        rows = sorted(rows, key=lambda r: abs(r - y))[:MAXBAND]
        lo, hi = min(rows) - 1, max(rows) + 1
        mask[lo:hi + 1, EDGE:W - EDGE] = 1; repainted += hi - lo + 1
    out = cv2.inpaint(bgr, mask, 3, cv2.INPAINT_TELEA)
    # side outline: continue it across every boundary from a clean row inside the card
    for y in seams:
        for d in range(y - REACH, y + REACH + 1):
            out[d % H, :EDGE] = bgr[(y + 26) % H, :EDGE]; out[d % H, W - EDGE:] = bgr[(y + 26) % H, W - EDGE:]
    # tone: even out what is left of the shading around each boundary (parchment-like pixels only)
    f = out.astype(np.float32); lum = f.mean(2)
    p2 = np.median(np.concatenate([lum[:, 10:22], lum[:, W - 22:W - 10]], axis=1), axis=1)
    for y in seams:
        a, b = y - REACH, y + REACH
        ta, tb = p2[a], p2[b]
        for r in range(a + 1, b):
            target = ta + (tb - ta) * (r - a) / float(b - a)
            g = float(np.clip(target / max(p2[r], 1.0), 0.85, 1.30))
            px = f[r]; l = px.mean(1); mx, mn = px.max(1), px.min(1); sat = (mx - mn) / np.maximum(mx, 1.0)
            ok = (l > 150) & (sat < 0.32)
            px[ok] = np.clip(px[ok] * g, 0, 255)
    res = np.roll(f.astype(np.uint8), -roll, axis=0)
    cv2.imwrite(DIR + name, res, [cv2.IMWRITE_JPEG_QUALITY, 95])
    return repainted

if __name__ == '__main__':
    for nme in (sys.argv[1:] or STRIPS):
        print(nme, 'boyanan satır:', fix(nme))
