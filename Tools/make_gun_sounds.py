"""Gun handling sounds (Assets/Resources/Audio/Weapons): dry_click.wav (empty gun), reload_revolver.wav (2.2 s: cylinder open, six rounds, snap shut),
reload_shotgun.wav (1.4 s: break open, two shells, snap shut). The shots themselves are the Pixabay recordings (revolver_shot / shotgun_shot).
    python3 Tools/make_gun_sounds.py
"""
import wave, os, numpy as np
SR = 44100
OUT = 'Assets/Resources/Audio/Weapons/'
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(11)

def noise_burst(n, lo, hi):
    X = np.fft.rfft(rng.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR); X *= ((f > lo) & (f < hi)); x = np.fft.irfft(X, n)
    return x / (np.abs(x).max() + 1e-9)

def click(length=0.05, freq=2200, loud=1.0, ring=900):
    """A short metallic tick: a filtered noise transient plus a decaying ring."""
    n = int(SR * length); t = np.arange(n) / SR
    tr = noise_burst(n, 1500, 9000) * np.exp(-t / 0.004)
    rg = np.sin(2 * np.pi * freq * t) * np.exp(-t / (0.0015 + ring / 1e6 * 4)) * 0.5
    x = (tr + rg) * loud
    return x

def thunk(length=0.09, freq=140, loud=1.0):
    """A dull mechanical knock (cylinder or barrel closing)."""
    n = int(SR * length); t = np.arange(n) / SR
    body = np.sin(2 * np.pi * (freq * np.exp(-t / 0.03) + 70) * t) * np.exp(-t / 0.03)
    return (body * 0.9 + noise_burst(n, 300, 3500) * np.exp(-t / 0.008) * 0.5) * loud

def place(buf, x, at):
    i = int(at * SR); buf[i:i + len(x)] += x[:len(buf) - i]

def save(name, x):
    x = x / (np.abs(x).max() + 1e-9) * 10 ** (-3 / 20)
    x[:int(SR * 0.002)] *= np.linspace(0, 1, int(SR * 0.002)); x[-int(SR * 0.03):] *= np.linspace(1, 0, int(SR * 0.03))
    with wave.open(OUT + name, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype(np.int16).tobytes())
    print('%s  %.2f s' % (name, len(x) / SR))

# empty gun: hammer falls on nothing
b = np.zeros(int(SR * 0.16)); place(b, click(0.04, 1800, 0.9), 0.0); place(b, thunk(0.05, 220, 0.35), 0.0); save('dry_click.wav', b)

# revolver: cylinder swings out, six rounds drop in one by one, cylinder snaps back
b = np.zeros(int(SR * 2.2))
place(b, click(0.06, 1500, 0.8), 0.05); place(b, thunk(0.09, 160, 0.7), 0.08)
for i in range(6):
    at = 0.55 + i * 0.22 + rng.uniform(-0.015, 0.015)
    place(b, click(0.05, 2600 + rng.uniform(-300, 300), 0.55), at); place(b, thunk(0.05, 260, 0.25), at)
place(b, thunk(0.12, 120, 1.0), 2.0); place(b, click(0.05, 2000, 0.9), 2.0); save('reload_revolver.wav', b)

# sawn-off: barrels break open, two shells go in, snap shut
b = np.zeros(int(SR * 1.4))
place(b, thunk(0.14, 100, 0.9), 0.05); place(b, click(0.06, 1400, 0.9), 0.05)
for i in range(2):
    at = 0.55 + i * 0.28
    place(b, thunk(0.08, 190, 0.7), at); place(b, click(0.04, 2400, 0.5), at + 0.02)
place(b, thunk(0.16, 90, 1.0), 1.22); place(b, click(0.06, 1800, 0.9), 1.22); save('reload_shotgun.wav', b)
