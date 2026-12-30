"""
Bande son du sketch 3D « Le tribunal du retard » (37,6 s, 48 kHz), calée sur tribunal3d.py.
  python3 Tools/Trailer/tribunal_son.py <dossier des voix v1.mp3 … v6.mp3> <sortie.wav>
Bruitages synthétisés avec les fonctions de sketch_ville_son.py ; voix découpées selon VOIX.
"""
import subprocess
import sys
import wave

import numpy as np

import tribunal3d as T
from sketch_ville_son import SR, band, beep, boom, creak, ding, fall, gulp, heart, low, morceau, noise, norm, pas, ressort, soupir, squeak, tt, whoosh, wood

N = int(T.TOTAL / T.FPS * SR)


def tic(f=2600): return norm(np.sin(2 * np.pi * f * tt(.05)) * np.exp(-tt(.05) * 140) + .5 * band(noise(.05), 2500, 9000) * np.exp(-tt(.05) * 260))


def brosse(d=.11): t = tt(d); return norm(band(noise(d), 2200, 7500) * np.sin(np.pi * t / d) ** .8)


def clic(f=3300):
    """Claquement métallique des menottes."""
    t = tt(.22); return norm(sum(g * np.sin(2 * np.pi * f * r * t) * np.exp(-t * q) for r, g, q in ((1, 1, 38), (1.51, .7, 48), (2.32, .5, 60), (.42, .5, 45))) + 1.2 * band(noise(.22), 2000, 9000) * np.exp(-t * 130))


def cloche(d=1.2, f=1180):
    """Sonnerie d'un réveil à marteau, qui s'éteint."""
    t = tt(d); x = sum(g * np.sin(2 * np.pi * f * r * t) for r, g in ((1, 1), (2.41, .6), (3.9, .4), (5.2, .2))); return norm(x * (.35 + .65 * np.abs(np.sin(2 * np.pi * 13 * t))) * np.exp(-t * 3.2))


def sirene(d):
    """Deux tons de dessin animé."""
    t = tt(d); f = np.where((t * 2.6) % 1 < .5, 740, 988); f = np.convolve(f, np.ones(900) / 900, "same"); f[:900] = 740; f[-900:] = f[-901]
    x = np.sin(2 * np.pi * np.cumsum(f) / SR); return norm(low(np.tanh(2.2 * x), 3400) * np.minimum(1, t / .04) * np.minimum(1, (d - t) / .15))


def chaine(d=.35):
    x = np.zeros(int(d * SR)); rng = np.random.default_rng(int(d * 1000))
    for _ in range(int(d * 26)):
        i = int(rng.uniform(0, d - .06) * SR); t = tt(.05); f = rng.uniform(2600, 6200); x[i:i + len(t)] += rng.uniform(.3, 1) * np.sin(2 * np.pi * f * t) * np.exp(-t * 95)
    return norm(x)


def vibreur(d=.42): t = tt(d); return norm(np.tanh(2.5 * np.sin(2 * np.pi * 155 * t)) * (.75 + .25 * np.sin(2 * np.pi * 27 * t)) * np.minimum(1, t / .01) * np.minimum(1, (d - t) / .04) + .25 * band(noise(d), 300, 2500))


def souffle(d=.24): t = tt(d); return norm(band(noise(d), 700, 3600) * np.sin(np.pi * t / d) ** 1.2)


def bruitages(add):
    add(.02, whoosh(.22), .40); add(.12, heart(), .80); add(1.02, heart(), .80); add(1.90, heart(), .70)
    for i in range(6): add(.05 + i * .40, tic(2600 if i % 2 else 2050), .16, .45)
    t = tt(3.75); add(0, norm(band(noise(3.75), 250, 900)) * (.6 + .4 * np.sin(4 * t)) * np.minimum(1, (3.75 - t) / .08), .09)
    add(2.36, whoosh(.18, 700, 6500), .28); add(T.CUTS[1] + .03, sirene(1.25), .05, -.3); add(3.0, boom(.5, 150, 42), .50, .3); add(3.0, wood(260, .3, 1.2, .8), .55, .3)
    add(3.68, whoosh(.26, 600, 9000), .52); add(3.84, ding(), .10)
    t = 4.05
    while t < 7.55: add(t, brosse(), .15 if t > 6.2 else .09, .15); t += .119
    for q in (5.05, 5.35, 5.72, 6.02): add(q, pas(170), .12, -.2)
    for q in (4.90, 6.22, 7.56): add(q, whoosh(.16, 900, 6000), .12)
    for i in range(8): add(7.76 + i * .115, tic(1500 + 90 * (i % 3)), .10, -.3)
    add(8.78, whoosh(.14, 800, 7000), .22); add(8.84, ressort(.30, 420, 900, 20), .14); add(9.48, ding(), .24, -.2)
    # Alerte, brigade, menottes
    add(10.20, boom(.45, 170, 55), .50); add(10.22, whoosh(.30, 400, 7500), .42); add(10.36, ressort(.5, 300, 900, 16), .20, .2); add(10.45, sirene(4.45), .095)
    for h, p in ((11.42, -.6), (11.62, .6)): add(h - .34, whoosh(.32, 350, 5000), .34, p); add(h, boom(.4, 150, 48), .48, p); add(h, wood(230, .25, 1, .6), .34, p)
    add(12.2, creak(.6, 40, 70, 1.3), .10); add(13.40, whoosh(.16, 900, 6000), .20); add(14.26, whoosh(.16, 900, 6000), .16)
    add(14.62, clic(), .62, -.35); add(14.665, clic(2900), .58, .35); add(14.68, chaine(.32), .22)
    add(14.96, whoosh(.26, 400, 6500), .40)
    for i in range(10): add(15.08 + i / 6.2, pas(130 + 18 * (i % 2)), .30, -.4 + .09 * i); add(15.12 + i / 6.2, chaine(.12), .06)
    add(15.02, sirene(1.55), .10)
    # Procès
    add(T.G1 - .16, whoosh(.16, 500, 4000), .26); add(T.G1, wood(330, .4, 1.4, .9), .85, -.2); add(T.G1, boom(.6, 140, 40), .62)
    add(18.24, whoosh(.18, 800, 6000), .20); add(18.34, wood(620, .2, .8, .6), .34, .3); add(18.42, ressort(.25, 380, 620, 18), .10, .3); add(19.52, whoosh(.16, 900, 6000), .16); add(19.70, creak(.5, 40, 90, 1.3), .10); add(19.90, gulp(), .30)
    add(20.62, whoosh(.16, 900, 6000), .18); add(20.70, wood(520, .25, 1, .8), .52, .25); add(21.74, whoosh(.16, 900, 6000), .14); add(21.90, squeak(.30), .13); add(22.0, chaine(.4), .16); add(22.30, chaine(.3), .10)
    # Verdict, kebabs, boulet
    add(24.06, whoosh(.18, 500, 4500), .34); add(T.G2, wood(300, .45, 1.5, .9), .95, -.1); add(T.G2, boom(.8, 160, 36), .95)
    add(25.50, whoosh(.16, 900, 6000), .14)
    for i, q in enumerate(T.KEB): add(q - .30, fall(.30), .05, i * .5 - .5); add(q, wood(300 - 30 * i, .25, .9, .4), .50, i * .5 - .5); add(q, norm(low(noise(.18), 1400) * np.exp(-tt(.18) * 26)), .34, i * .5 - .5)
    add(T.CLONG - .34, fall(.34), .10, .4); add(T.CLONG, boom(.8, 170, 38), 1.0, .3); add(T.CLONG, clic(900), .50, .3); add(T.CLONG + .01, cloche(1.1), .20, .3); add(T.CLONG + .04, chaine(.35), .24)
    # Sprint
    t, i = 27.40, 0
    while t < 30.30: add(t, pas(140 + 20 * (i % 2)), .34, -.5 + (t - 27.4) / 2.9); t += 1 / 7.4; i += 1
    for q in np.arange(27.55, 30.2, .263): add(q, cloche(.28, 1250), .07, -.4 + (q - 27.5) / 3); add(q, wood(210, .18, .8, .7), .22); add(q + .05, chaine(.18), .13)
    for q in np.arange(27.62, 30.2, .30): add(q, souffle(.17), .10)
    add(27.38, whoosh(.34, 350, 6500), .42, -.3); add(28.48, whoosh(.20, 600, 6000), .18)
    # Arrivée, vibreur, regard mort
    add(30.32, squeak(.46), .26); add(30.32, norm(band(noise(.6), 500, 4200) * np.exp(-tt(.6) * 5)), .24); add(T.SKID + .12, boom(.35, 130, 50), .40); add(30.72, chaine(.4), .18); add(30.75, cloche(.5), .08, -.4)
    for i, q in enumerate(np.arange(31.0, 32.3, .238)): add(q, souffle(.20), .17 if i % 2 else .11)
    add(31.56, ding(), .16, .4); add(32.24, whoosh(.14, 900, 6000), .10); add(T.BUZZ, vibreur(), .34, -.3); add(T.BUZZ + .02, ding(), .10, -.3); add(33.78, ressort(.4, 700, 260, 14), .13); add(34.32, whoosh(.18, 900, 7000), .20)
    add(35.76, soupir(.35), .14); add(36.42, whoosh(.44, 350, 8800), .62); add(36.94, heart(), .75); t = tt(.9); add(36.7, norm(band(noise(.9), 250, 900)) * np.minimum(1, t / .4), .09)
    for i in range(2): add(36.95 + .40 * i, tic(2050 if i % 2 else 2600), .15, .45)


def mixe(bruitages, voix, N, muets):
    """Mélange bruitages et voix ; muets : intervalles sans aucun bruitage."""
    fx, vo = np.zeros((N, 2)), np.zeros(N)

    def add(t, x, g, pan=0.0):
        i = int(round(t * SR)); m = min(len(x), N - i)
        if m > 0: fx[i:i + m, 0] += x[:m] * g * np.sqrt((1 - pan) / 2) * 1.41; fx[i:i + m, 1] += x[:m] * g * np.sqrt((1 + pan) / 2) * 1.41

    bruitages(add); fin = 0
    for f, a, b, at, k in voix:
        y = morceau(f"{sys.argv[1]}/{f}.mp3", a, b, k); i = int(at * SR); m = min(len(y), N - i); vo[i:i + m] += y[:m]
        if at < fin - .005: print(f"voix {f} à {at} : chevauche de {fin - at:.2f} s")
        fin = at + len(y) / SR
    g = int(.03 * SR); gate = np.ones(N)
    for a, b in muets: a, b = int(a * SR), int(b * SR); gate[a:b] = 0; gate[a - g:a] = np.linspace(1, 0, g)
    fx *= gate[:, None]
    env = np.convolve(np.abs(vo), np.ones(3600) / 3600, "same"); duck = 1 - .50 * np.clip(env / .07, 0, 1); mix = fx * duck[:, None] * .80 + vo[:, None] * 1.25; mix[-240:] *= np.linspace(1, 0, 240)[:, None]
    r = subprocess.run(["ffmpeg", "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-af", "volume=0.80,alimiter=limit=0.84:attack=2:release=60:level=false", "-f", "s16le", "-ar", str(SR), "-"],
                       input=np.clip(mix, -4, 4).astype(np.float32).tobytes(), capture_output=True, check=True).stdout
    r = (r + bytes(N * 4))[:N * 4]
    with wave.open(sys.argv[2], "wb") as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(r)


if __name__ == "__main__":
    mixe(bruitages, T.VOIX, N, ((22.92, 23.20), (35.72 + .42, 36.40)))       # silences : avant « zéro pitié », regard mort
