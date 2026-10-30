"""Synthesises the casino slot machine sounds (cheerful and clean) into Assets/Resources/Audio/Slots/.
Replace any of these WAV files with a real recording of the same name and nothing else has to change.
    python3 Tools/make_slot_sounds.py
"""
import wave, os, numpy as np
SR = 44100
OUT = 'Assets/Resources/Audio/Slots/'
rng = np.random.default_rng(11)

def t_(n): return np.arange(n) / SR
def exp_env(n, tau): return np.exp(-t_(n) / tau)
def bandpass_noise(n, lo, hi):
    X = np.fft.rfft(rng.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    X *= ((f > lo) & (f < hi)).astype(float); return np.fft.irfft(X, n)
def click(ms=4, lo=1500, hi=6000, amp=1.0):
    n = int(SR * ms / 1000) + 8; x = bandpass_noise(n, lo, hi); x /= np.abs(x).max() + 1e-9
    return amp * x * exp_env(n, ms / 1000 / 3)
def bell(freq, dur, amp=1.0, tau=0.35, partials=((1, 1.0, 1.0), (2.0, 0.45, 0.6), (3.0, 0.25, 0.4), (4.2, 0.18, 0.3), (5.4, 0.10, 0.25))):
    n = int(SR * dur); t = t_(n); x = np.zeros(n)
    for ratio, a, d in partials: x += a * np.sin(2 * np.pi * freq * ratio * t) * np.exp(-t / (tau * d))
    return amp * x * np.minimum(1, t / 0.002)
def add(dst, src, at=0.0, gain=1.0):
    i = int(at * SR); j = min(len(dst), i + len(src))
    if i < len(dst): dst[i:j] += gain * src[:j - i]
RECORDED = {'slot_spin', 'slot_stop'}   # these two now come from real recordings (Tools/process_pixabay_sounds.py); regenerate them with --all

def finish(x, name, loop=False, peak=0.85):
    if name in RECORDED and '--all' not in __import__('sys').argv: return len(x) / SR, 0.0
    x = x - x.mean() if loop else x
    x = x / (np.abs(x).max() + 1e-9) * peak
    if not loop:                                   # no clicks at the ends
        f = int(SR * 0.003); x[:f] *= np.linspace(0, 1, f); x[-f * 4:] *= np.linspace(1, 0, f * 4)
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(OUT + name + '.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    return len(x) / SR, float(np.abs(x).max())

res = {}
# --- lever pull: thud + metal click + spring + ratchet ---
n = int(SR * 0.5); x = np.zeros(n); t = t_(n)
f = 140 * np.exp(-t / 0.05) + 55; ph = 2 * np.pi * np.cumsum(f) / SR
add(x, 0.9 * np.sin(ph) * exp_env(n, 0.07), 0)
add(x, click(8, 1200, 7000, 0.8), 0)
add(x, 0.25 * (np.sin(2 * np.pi * 1800 * t) + 0.7 * np.sin(2 * np.pi * 2650 * t)) * exp_env(n, 0.09), 0.02)
for k, at in enumerate((0.13, 0.19, 0.25)): add(x, click(3, 2000, 5500, 0.55), at)
res['slot_lever'] = finish(x, 'slot_lever')

# --- reel spin loop (1 s, seamless): ratchet at 30 Hz over a periodic whirr ---
n = SR; x = np.zeros(n)
X = np.zeros(n // 2 + 1, complex)
for k in range(220, 1800):                       # integer Hz bins -> exactly periodic over 1 s
    X[k] = (1.0 / np.sqrt(k)) * np.exp(1j * rng.uniform(0, 2 * np.pi))
x += 0.55 * np.fft.irfft(X, n) / (np.abs(np.fft.irfft(X, n)).max() + 1e-9)
t = t_(n)
x += 0.22 * np.sin(2 * np.pi * 110 * t) + 0.12 * np.sin(2 * np.pi * 220 * t)
x *= 1 + 0.18 * np.sin(2 * np.pi * 4 * t)
c = click(2.5, 1500, 5000, 0.9)
for k in range(30):
    i = int(k * SR / 30)
    idx = (np.arange(len(c)) + i) % n; x[idx] += c * (0.9 if k % 2 == 0 else 0.7)
res['slot_spin'] = finish(x, 'slot_spin', loop=True)

# --- reel stop: soft "tok" ---
n = int(SR * 0.2); x = np.zeros(n); t = t_(n)
f = 260 * np.exp(-t / 0.04) + 120; ph = 2 * np.pi * np.cumsum(f) / SR
add(x, np.sin(ph) * exp_env(n, 0.05), 0); add(x, click(5, 1800, 6000, 0.5), 0)
add(x, bell(1560, 0.15, 0.12, 0.05), 0.003)
res['slot_stop'] = finish(x, 'slot_stop')

# --- small win: bell arpeggio ---
n = int(SR * 1.6); x = np.zeros(n)
for k, fr in enumerate((523.25, 659.25, 783.99, 1046.5)): add(x, bell(fr, 1.0, 1.0, 0.32), 0.11 * k)
for fr in (1046.5, 1318.5, 1568.0): add(x, bell(fr, 1.0, 0.35, 0.5), 0.5)
res['slot_win_small'] = finish(x, 'slot_win_small')

# --- big win: fast rising run, held chord, coin shower, sparkle ---
n = int(SR * 3.0); x = np.zeros(n)
notes = (523.25, 659.25, 783.99, 1046.5, 1318.5, 1568.0, 2093.0)
for k, fr in enumerate(notes): add(x, bell(fr, 1.2, 0.9, 0.3), 0.085 * k)
for fr in (1046.5, 1318.5, 1568.0, 2093.0): add(x, bell(fr, 2.0, 0.55, 0.9), 0.72)
for k in range(46):                               # coin pings
    at = 0.7 + rng.uniform(0, 1.9); fr = rng.uniform(3000, 5200)
    add(x, bell(fr, 0.25, rng.uniform(0.12, 0.3), 0.05, ((1, 1, 1), (1.47, 0.6, 0.8), (2.1, 0.3, 0.5))), at)
for k in range(10): add(x, bell(rng.uniform(5000, 7500), 0.2, 0.08, 0.04, ((1, 1, 1),)), 0.8 + 0.2 * k)
res['slot_win_big'] = finish(x, 'slot_win_big')

# --- lose: friendly descending "aww" ---
n = int(SR * 0.7); x = np.zeros(n)
def tri(fr, dur):
    nn = int(SR * dur); tt = t_(nn)
    return (np.sin(2 * np.pi * fr * tt) + 0.3 * np.sin(2 * np.pi * 2 * fr * tt) + 0.12 * np.sin(2 * np.pi * 3 * fr * tt)) * np.exp(-tt / 0.22) * np.minimum(1, tt / 0.01)
add(x, tri(392.0, 0.3), 0.0); add(x, tri(329.63, 0.3), 0.17); add(x, tri(261.63, 0.5), 0.36, 0.9)
res['slot_lose'] = finish(x, 'slot_lose', peak=0.7)

# --- video machine: electronic spin loop (1 s) and column stop chirp ---
n = SR; x = np.zeros(n); pent = (523.25, 587.33, 659.25, 783.99, 880.0, 987.77, 783.99, 659.25)
for k in range(16):
    fr = pent[k % len(pent)]; m = int(SR * 0.05); tt = t_(m); b = np.sin(2 * np.pi * fr * tt) * np.exp(-tt / 0.02) * np.minimum(1, tt / 0.002)
    idx = (np.arange(m) + int(k * SR / 16)) % n; x[idx] += 0.8 * b
x += 0.06 * np.sin(2 * np.pi * 1760 * t_(n)) * (1 + np.sin(2 * np.pi * 8 * t_(n)))
res['slot_vspin'] = finish(x, 'slot_vspin', loop=True, peak=0.75)
n = int(SR * 0.25); x = np.zeros(n); t = t_(n)
f = 880 * np.exp(t / 0.08 * np.log(1.5)); f = np.minimum(f, 1320)
add(x, np.sin(2 * np.pi * np.cumsum(f) / SR) * exp_env(n, 0.07), 0); add(x, bell(1760, 0.2, 0.3, 0.07), 0.07)
res['slot_vstop'] = finish(x, 'slot_vstop')
for k, (d, p) in res.items(): print('%-16s %.2f s  tepe %.2f' % (k, d, p))
