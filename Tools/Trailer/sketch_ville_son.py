"""
Bande son du sketch « Dans cette ville » (10 s, 48 kHz) : bruitages synthétisés ici et voix enregistrées à part.
  python3 Tools/Trailer/sketch_ville_son.py <dossier des voix v1.mp3 … v4.mp3> <sortie.wav> [3d]     (3d : calé sur ville3d.py)
Chaque voix est débarrassée de ses blancs puis ramenée à sa fenêtre sans changer de hauteur (rubberband).
"""
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import butter, sosfilt

SR, N = 48000, 480000
R = np.random.default_rng(7)
# prise, début, durée visée, pause gardée entre deux morceaux de phrase
VOICES = [("v1.mp3", 0.10, 2.02, 0.16), ("v2.mp3", 2.20, 2.50, 0.13), ("v3.mp3", 4.84, 2.46, 0.10), ("v4.mp3", 7.86, 2.12, 0.04)]
# Prises dont les respirations empêchent un découpage automatique : bornes des morceaux, en secondes.
CUTS = {"v4.mp3": [(0.06, 0.84), (1.13, 1.88), (2.14, 3.34)]}


def tt(d): return np.arange(int(d * SR)) / SR
def band(x, a, b, o=2): return sosfilt(butter(o, [a, b], "band", fs=SR, output="sos"), x)
def low(x, f, o=2): return sosfilt(butter(o, f, "low", fs=SR, output="sos"), x)
def noise(d): return R.standard_normal(int(d * SR))
def norm(x, g=1.0): return x / (np.abs(x).max() + 1e-9) * g


def whoosh(d=0.28, f0=500, f1=5200):
    t = tt(d); x = noise(d); out = np.zeros_like(x); k = 12
    for i in range(k):
        c = f0 * (f1 / f0) ** (i / (k - 1)); m = (i + 0.5) / k
        out += band(x, c * 0.75, min(c * 1.35, 20000)) * np.exp(-((t / d - m) / 0.13) ** 2)
    return norm(out * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 0.6)


def heart():
    t = tt(0.5); out = np.zeros_like(t)
    for a, g in ((0.0, 1.0), (0.17, 0.62)):
        u = np.clip(t - a, 0, None)
        out += (t >= a) * g * np.sin(2 * np.pi * (52 * u + 1.9 * (1 - np.exp(-u * 26)))) * np.exp(-u * 15) * (1 - np.exp(-u * 500))
    return norm(np.tanh(out * 2.2) + 0.10 * low(noise(0.5), 240) * np.exp(-t * 30))


def wood(f, d=0.30, body=1.0, click=0.5):
    """Impact de bois : modes d'une lame, plus le claquement du contact."""
    t = tt(d); out = np.zeros_like(t)
    for r, g, q in ((1, 1, 17), (2.76, .55, 27), (5.4, .30, 42), (8.9, .14, 60)):
        out += g * np.sin(2 * np.pi * f * r * t + r) * np.exp(-t * q / body)
    out += click * band(noise(d), 1200, 7500) * np.exp(-t * 170) * 1.6
    return norm(np.tanh(out * 1.5))


def boom(d=0.75, f0=135, f1=38):
    t = tt(d); ph = 2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * 17)) / SR
    return norm(np.tanh(2.6 * np.sin(ph) * np.exp(-t * 5.6)) + 0.35 * low(noise(d), 700) * np.exp(-t * 20))


def creak(d, f0=26, f1=64, tone=1.0):
    """Bois qui ploie : chapelet d'à-coups de plus en plus serrés dans une caisse résonante."""
    n = int(d * SR); x = np.zeros(n); p = 0.0
    while p < d:
        k = p / d; x[int(p * SR)] = (0.6 + 0.4 * R.random()) * (0.4 + 0.6 * np.sin(np.pi * min(1, k * 1.15 + 0.08)))
        p += 1 / (f0 + (f1 - f0) * k ** 1.4) * (0.75 + 0.5 * R.random())
    out = sum(g * band(x, f * tone * 0.93, f * tone * 1.07) for f, g in ((410, 1), (760, .9), (1240, .7), (2150, .45)))
    t = tt(d)[:n]
    return norm(np.tanh(norm(out[:n]) * 2.4) * np.minimum(1, t / 0.03) * np.minimum(1, (d - t) / 0.10))


def ding():
    t = tt(0.8); return norm(sum(g * np.sin(2 * np.pi * f * t) * np.exp(-t * q) for f, g, q in ((2637, 1, 6), (5274, .4, 10), (7902, .22, 15), (3951, .3, 8))))


def beep(f=1760, d=0.10):
    t = tt(d); e = np.minimum(1, t / 0.004) * np.minimum(1, (d - t) / 0.02)
    return norm((np.sin(2 * np.pi * f * t) + 0.28 * np.sin(6 * np.pi * f * t)) * e)


def squeak(d=0.42):
    t = tt(d); f = 1150 + 900 * (t / d) + 120 * np.sin(2 * np.pi * 31 * t)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.55 * np.sin(2 * ph) + 0.35 * np.sin(3 * ph)
    e = np.minimum(1, t / 0.02) * np.exp(-t * 4.2) * (0.72 + 0.28 * np.sin(2 * np.pi * 44 * t))
    return norm(x * e + 0.5 * band(noise(d), 700, 3800) * np.exp(-t * 5.5))


def fall(d):
    t = tt(d); ph = 2 * np.pi * np.cumsum(1500 - 1000 * (t / d) ** 1.3) / SR
    return norm(np.sin(ph) * np.sin(np.pi * np.minimum(1, t / d * 1.02)) ** 0.8)


def decode(path, extra=()):
    r = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", path, *extra, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(r.stdout, np.float32).astype(float)


def voice(path, length, pause):
    x = decode(path); h = int(0.010 * SR)
    e = np.sqrt(np.convolve(x ** 2, np.ones(h) / h, "same"))
    on = e > 0.030 * e.max()
    idx = np.flatnonzero(np.diff(np.r_[0, on.astype(int), 0])); seg = [list(p) for p in zip(idx[::2], idx[1::2])]
    out = [seg[0]]
    for a, b in seg[1:]:
        if a - out[-1][1] < 0.09 * SR: out[-1][1] = b
        else: out.append([a, b])
    out = [p for p in out if p[1] - p[0] > 0.05 * SR]
    if path[-6:] in CUTS:
        out = [(int(a * SR), int(b * SR)) for a, b in CUTS[path[-6:]]]
    pad, chunks = int(0.018 * SR), []
    for i, (a, b) in enumerate(out):
        c = x[max(0, a - pad):b + pad].copy(); f = int(0.008 * SR)
        c[:f] *= np.linspace(0, 1, f); c[-f:] *= np.linspace(1, 0, f)
        if i: chunks.append(np.zeros(int(min(pause * SR, a - out[i - 1][1]))))
        chunks.append(c)
    y = np.concatenate(chunks); k = len(y) / SR / length
    print(f"{path[-6:]} parole {len(y)/SR:.2f} s -> {length:.2f} s (x{k:.2f}), {len(out)} morceaux")
    p = subprocess.run(["ffmpeg", "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-af",
                        f"rubberband=tempo={k:.4f}:formant=preserved,highpass=f=85,equalizer=f=3200:t=q:w=1:g=2.5,acompressor=threshold=0.09:ratio=3.5:attack=4:release=70:makeup=2",
                        "-f", "f32le", "-"], input=y.astype(np.float32).tobytes(), capture_output=True, check=True)
    y = np.frombuffer(p.stdout, np.float32).astype(float)
    return y / np.sqrt(np.mean(y[np.abs(y) > 0.02] ** 2)) * 0.17


def main():
    fx, vo = np.zeros((N, 2)), np.zeros(N)

    def add(t, x, g, pan=0.0):
        i = int(round(t * SR)); m = min(len(x), N - i)
        fx[i:i + m, 0] += x[:m] * g * np.sqrt((1 - pan) / 2) * 1.41; fx[i:i + m, 1] += x[:m] * g * np.sqrt((1 + pan) / 2) * 1.41

    add(0.02, whoosh(0.22), 0.42); add(0.14, heart(), 0.85); add(0.96, heart(), 0.85)
    t = tt(2.0); add(0, norm(band(noise(2.0), 250, 900)) * (0.6 + 0.4 * np.sin(5 * t)) * np.minimum(1, (2 - t) / 0.05), 0.10)      # vent
    d3 = "3d" in sys.argv; hop, sparkle, slip = (2.42, 4.36, 9.60) if d3 else (2.28, 3.65, 9.15)
    add(1.90, whoosh(0.26, 700, 7000), 0.50); add(hop, wood(620, 0.22), 0.42, -0.4); add(hop + 0.22, wood(430, 0.2, 0.8), 0.26, -0.4); add(sparkle, ding(), 0.20, 0.45)
    if d3:
        for cut in (3.30, 4.14, 6.28, 6.88): add(cut, whoosh(0.16, 900, 6000), 0.14)
    for v, start, hit, f, g in ((4, 5.05, 5.42, 430, .42), (8, 5.46, 5.82, 300, .50), (16, 5.92, 6.28, 205, .60), (2, 6.40, 6.72, 720, .38), (32, 6.95, 7.36, 118, .70)):
        add(start, fall(hit - start), 0.045 + 0.0012 * v)
        add(hit, wood(f, 0.34, 1 + v / 40, 0.55), g); add(hit + 0.004, wood(f * 1.03, 0.34, 1 + v / 40, 0.4), g * 0.5, 0.6)
        if v >= 16: add(hit, boom(0.45 + v / 90, 120 + v), 0.30 + v / 62)
    add(7.36, norm(band(noise(0.35), 300, 5000) * np.exp(-tt(0.35) * 16)), 0.30)
    add(7.46, creak(0.65), 0.34)
    add(8.02, boom(0.55, 150, 42), 0.70); add(8.02, creak(1.05, 30, 82, 1.12), 0.34)
    add(8.55, beep(), 0.15); add(8.85, beep(), 0.15)
    add(9.10, whoosh(0.20, 900, 8000), 0.45); add(slip, squeak(0.38), 0.24); add(slip, norm(band(noise(0.6), 900, 5000) * np.exp(-tt(0.6) * 5)), 0.10)
    add(9.66, beep(1976, 0.08), 0.16); add(9.81, beep(1976, 0.08), 0.18); add(9.2, creak(0.8, 40, 95, 1.25), 0.20)
    for f, at, d, p in VOICES:
        y = voice(f"{sys.argv[1]}/{f}", d, p); i = int(at * SR); m = min(len(y), N - i); vo[i:i + m] += y[:m]
    env = np.convolve(np.abs(vo), np.ones(3600) / 3600, "same"); duck = 1 - 0.50 * np.clip(env / 0.07, 0, 1)
    mix = fx * duck[:, None] * 0.80 + vo[:, None] * 1.25
    mix[-240:] *= np.linspace(1, 0, 240)[:, None]          # coupe nette à 10,00 s, sans clic
    raw = np.clip(mix, -4, 4).astype(np.float32).tobytes()
    r = subprocess.run(["ffmpeg", "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-af",
                        "volume=0.80,alimiter=limit=0.84:attack=2:release=60:level=false", "-f", "s16le", "-ar", str(SR), "-"], input=raw, capture_output=True, check=True).stdout
    r = (r + bytes(N * 4))[:N * 4]
    with wave.open(sys.argv[2], "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(r)


main()
