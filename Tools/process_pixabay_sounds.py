"""Turns the Pixabay sound files (C:\\Users\\abdul\\Desktop\\sounds_pixabay) into game-ready clips under Assets/Resources/Audio/:
trims silence, cuts the slot spin loop and the reel-stop hit out of the long reels recording, normalises levels, makes the lobby music loop.
    python3 Tools/process_pixabay_sounds.py "<path to the sounds_pixabay folder>"
Needs ffmpeg and numpy. Safe to run again; it only rewrites its own outputs.
"""
import os, sys, subprocess, wave, numpy as np
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser('~/mnt/sounds_pixabay')
OUT = 'Assets/Resources/Audio/'
SR = 44100
report = []

def load(name, mono=True):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(SRC, name), '-ac', '1' if mono else '2', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True).stdout
    x = np.frombuffer(raw, np.float32).copy()
    return x if mono else x.reshape(-1, 2)

def env(x, ms=20):
    w = max(1, int(SR * ms / 1000)); return np.sqrt(np.convolve(x ** 2, np.ones(w) / w, 'same'))

def lead_trim(x, db=-48, keep_ms=3):
    idx = np.where(np.abs(x) > 10 ** (db / 20))[0]
    return x[max(0, (idx[0] if len(idx) else 0) - int(SR * keep_ms / 1000)):]

def tail_end(x, db=-50, pad_ms=60):
    idx = np.where(env(x) > 10 ** (db / 20))[0]
    return x[:min(len(x), (idx[-1] if len(idx) else len(x)) + int(SR * pad_ms / 1000))]

def fade(x, in_ms=3, out_ms=40):
    x = x.copy(); a, b = int(SR * in_ms / 1000), int(SR * out_ms / 1000)
    if a: x[:a] *= np.linspace(0, 1, a)
    if b and b < len(x): x[-b:] *= np.linspace(1, 0, b) ** 1.5
    return x

def norm(x, peak_db=-1.0):
    return x / (np.abs(x).max() + 1e-9) * 10 ** (peak_db / 20)

def pitch(x, f):
    return np.interp(np.arange(0, len(x) - 1, f), np.arange(len(x)), x).astype(np.float32)

def save(rel, x):
    path = OUT + rel + '.wav'; os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(path, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    report.append('%-34s %5.2f s  tepe %.2f' % (rel, len(x) / SR, np.abs(x).max()))

# ---------------- slot machines ----------------
reels = load('freesound_community-slot-machine-reels-sound-30276.mp3')
t0, L, xf = 6.40, 4.07, 0.15
a = int(SR * t0); n = int(SR * L); f = int(SR * xf)
seg = reels[a:a + n + f].copy(); loop = seg[:n].copy()
fi = np.sin(np.linspace(0, np.pi / 2, f)); fo = np.cos(np.linspace(0, np.pi / 2, f))
loop[:f] = seg[:f] * fi + seg[n:n + f] * fo                     # the end flows into the start: seamless loop
save('Slots/slot_spin', norm(loop - loop.mean(), -3))
stop = reels[int(SR * 26.25):]; save('Slots/slot_stop', norm(fade(stop, 2, 150), -1))
for i, nm in enumerate(('bonus-1-183918', 'bonus-2-183919'), 1):
    x = load('floraphonic-playful-casino-slot-machine-%s.mp3' % nm); save('Slots/slot_win_small_%d' % i, norm(fade(tail_end(lead_trim(x), -45, 100), 3, 150), -1))
for i, (nm, end) in enumerate((('jackpot-1-183922', 3.55), ('jackpot-2-183923', 3.30), ('jackpot-3-183921', 4.35)), 1):
    x = lead_trim(load('floraphonic-playful-casino-slot-machine-%s.mp3' % nm)); save('Slots/slot_win_big_%d' % i, norm(fade(x[:int(SR * end)], 3, 200), -1))
coin = load('floraphonic-jackpot-slot-machine-coin-loop-5-216033.mp3')
save('Slots/slot_coins', norm(fade(coin[:int(SR * 3.2)], 10, 500), -2)); save('Slots/slot_coins_short', norm(fade(coin[:int(SR * 1.3)], 10, 350), -2))

# ---------------- tool and weapon hits (Weapons/) ----------------
for rel, src, cap in (('hit_mop', 'mop_hit_sound.mp3', 1.3), ('hit_pickaxe', 'pick_axe_hti_sound.mp3', 0.7), ('hit_shovel', 'shovel_hit_sound.mp3', 0.9),
                      ('hit_vacuum', 'vacuum_hit_sound.mp3', 1.1), ('revolver_shot', 'revolver_hit_sound.mp3', 1.5), ('shotgun_shot', 'shotgun_hit_sound.mp3', 1.6)):
    x = tail_end(lead_trim(load(src)))[:int(SR * cap)]; save('Weapons/' + rel, norm(fade(x, 2, 50), -1))

# ---------------- reception bells (Hotel/) ----------------
x = tail_end(lead_trim(load('floraphonic-servant-bell-ring-1-211684.mp3')), -50, 120); save('Hotel/bell_rent', norm(fade(x, 2, 150), -2))
x = tail_end(lead_trim(load('floraphonic-copper-bell-ding-23-215438.mp3')), -50, 150); save('Hotel/bell_credit', norm(fade(x, 2, 300), -2))

# ---------------- lobby footstep: three variants of one step ----------------
st = norm(fade(lead_trim(load('step_sound_lobby.mp3'))[:int(SR * 0.28)], 1, 40), -3)
save('Footsteps/step_lobby_1', st); save('Footsteps/step_lobby_2', norm(fade(pitch(st, 1.07), 1, 40), -3))
lp = np.convolve(pitch(st, 0.93), np.ones(5) / 5, 'same'); save('Footsteps/step_lobby_3', norm(fade(lp, 1, 40), -4))

# ---------------- lobby music: quieter and looping, as OGG ----------------
m = load('alex-morgan-lobby-music-hotel-ambient-583259.mp3', mono=False)
rms = np.sqrt((m ** 2).mean()); m = m * (10 ** (-20 / 20) / rms)                # about -20 dBFS RMS
m = np.tanh(m * 1.2) / 1.2; m = m / max(1e-9, np.abs(m).max()) * 10 ** (-3 / 20)  # soft limiter, peak -3 dB
N = len(m); xfm = int(SR * 4); fi = np.sin(np.linspace(0, np.pi / 2, xfm))[:, None]; fo = np.cos(np.linspace(0, np.pi / 2, xfm))[:, None]
lm = m[:N - xfm].copy(); lm[:xfm] = m[:xfm] * fi + m[N - xfm:] * fo              # 4 s crossfade: end flows into start
os.makedirs(OUT + 'Hotel', exist_ok=True)
p = subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '4', OUT + 'Hotel/lobby_music.ogg'], input=lm.astype(np.float32).tobytes())
report.append('%-34s %5.1f s  (ogg, döngü)' % ('Hotel/lobby_music', len(lm) / SR))
print('\n'.join(report))
