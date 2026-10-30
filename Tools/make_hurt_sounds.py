"""Short dull 'thump' the local player hears when losing health (Assets/Resources/Audio/Combat/hurt_thud_1..3.wav).
It replaces the old high ringing tone for ordinary damage (spider bites, falls); the Animatör's BONK keeps its cartoon ring.
    python3 Tools/make_hurt_sounds.py
"""
import wave, os, numpy as np
SR = 44100
OUT = 'Assets/Resources/Audio/Combat/'
os.makedirs(OUT, exist_ok=True)

def lowpass_noise(n, hi, seed):
    rng = np.random.default_rng(seed); X = np.fft.rfft(rng.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR)
    X *= (f < hi) / (1 + (f / (hi * 0.5)) ** 2); return np.fft.irfft(X, n)

for i, (pitch, seed) in enumerate(((1.0, 3), (1.1, 5), (0.92, 9)), 1):
    n = int(SR * 0.3); t = np.arange(n) / SR
    f = (170 * np.exp(-t / 0.035) + 52) * pitch
    body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.075)
    air = lowpass_noise(n, 700, seed); air = air / (np.abs(air).max() + 1e-9) * np.exp(-t / 0.05)
    x = 0.9 * body + 0.45 * air
    c = int(SR * 0.004); x[:c] += lowpass_noise(c, 3000, seed + 1) * 0.15      # a hint of contact at the very start
    x[:int(SR * 0.002)] *= np.linspace(0, 1, int(SR * 0.002)); x[-int(SR * 0.04):] *= np.linspace(1, 0, int(SR * 0.04))
    x = x / (np.abs(x).max() + 1e-9) * 10 ** (-3 / 20)
    with wave.open(OUT + 'hurt_thud_%d.wav' % i, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype(np.int16).tobytes())
    print('hurt_thud_%d  %.2f s  tepe %.2f' % (i, n / SR, np.abs(x).max()))
