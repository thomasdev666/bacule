"""
Bande son du sketch 3D « La pile de téléphones » (44,2 s, 48 kHz), calée sur pile3d.py.
  python3 Tools/Trailer/pile_son.py <dossier des voix v1.mp3 … v6.mp3> <sortie.wav>
Bruitages synthétisés avec les fonctions de sketch_ville_son.py et tribunal_son.py.
"""
import numpy as np

import pile3d as T
from sketch_ville_son import SR, band, boom, creak, ding, fall, gulp, heart, low, noise, norm, ressort, soupir, squeak, tt, whoosh, wood
from tribunal_son import cloche, mixe, vibreur

N = int(T.TOTAL / T.FPS * SR)


def bzz(d=.30):
    """Vibreur posé sur du bois : le moteur et la table qui résonne."""
    t = tt(d); x = vibreur(d); return norm(x + .7 * band(np.sign(np.sin(2 * np.pi * 155 * t)) * (np.sin(2 * np.pi * 155 * t) > .6), 240, 900) * np.minimum(1, (d - t) / .04))


def clac(): t = tt(.16); return norm(wood(520, .16, .5, 1.2) + .8 * band(noise(.16), 1800, 8000) * np.exp(-t * 90))


def verre(f=2400):
    t = tt(.35); return norm(sum(g * np.sin(2 * np.pi * f * r * t) * np.exp(-t * q) for r, g, q in ((1, 1, 14), (2.32, .5, 22), (4.1, .25, 34))))


def papier(d=1.5):
    """Rouleau de papier qui se dévide."""
    t = tt(d); g = np.random.default_rng(4); x = band(noise(d), 1800, 9000) * (.5 + .5 * np.abs(np.sin(2 * np.pi * (9 * t + 5 * t * t)))) + .5 * band(noise(d) * (g.random(len(t)) > .985), 900, 7000) * 6
    return norm(x * np.minimum(1, t / .06) * np.minimum(1, (d - t) / .25))


def siffle():
    """Petit air sifflé, l'air de rien."""
    out = np.zeros(int(1.15 * SR))
    for a, d, f0, f1 in ((0, .20, 1560, 1760), (.24, .14, 1760, 1760), (.42, .16, 1970, 1970), (.64, .44, 1480, 1310)):
        t = tt(d); f = f0 + (f1 - f0) * t / d + 16 * np.sin(2 * np.pi * 6 * t); i = int(a * SR); x = (np.sin(2 * np.pi * np.cumsum(f) / SR) + .06 * band(noise(d), 1200, 3500)) * np.minimum(1, t / .03) * np.minimum(1, (d - t) / .05); out[i:i + len(x)] += x
    return norm(out)


def trombone():
    """« Wah wah » triste, en deux notes."""
    out = np.zeros(int(1.0 * SR))
    for a, d, f in ((0, .30, 233), (.32, .66, 185)):
        t = tt(d); q = 2 * np.pi * np.cumsum(f * (1 - .05 * t / d) + (5 * np.sin(2 * np.pi * 6 * t) if d > .4 else 0)) / SR; x = sum(np.sin(k * q) / k ** .8 for k in range(1, 9)); w = .5 - .5 * np.cos(2 * np.pi * t / d); y = low(x, 500) * (1 - w) + low(x, 1700) * w
        i = int(a * SR); out[i:i + len(y)] += y * np.minimum(1, t / .03) * np.minimum(1, (d - t) / .09)
    return norm(np.tanh(1.4 * out / np.abs(out).max()))


def caisse():
    """Tiroir-caisse : cliquetis puis « ding »."""
    x = np.zeros(int(1.0 * SR))
    for a, y, g in ((0, clac(), .5), (.07, clac(), .4), (.13, verre(2093), .9), (.13, verre(2637), .7)): i = int(a * SR); x[i:i + len(y)] += y[:len(x) - i] * g
    return norm(x)


def bruitages(add):
    C = T.CUTS; add(.02, whoosh(.22), .40)
    for q in (.20, 1.02, 1.84): add(q, bzz(.34), .30)
    for q in (.12, 1.0, 1.86, 3.5): add(q, heart(), .72)
    t = tt(4.05); add(0, norm(band(noise(4.05), 250, 900)) * (.6 + .4 * np.sin(4 * t)) * np.minimum(1, (4.05 - t) / .08), .09)
    add(C[1] - .05, whoosh(.18, 700, 6500), .30); add(C[1] + .03, boom(.5, 150, 42), .42)
    for q in (2.70, 3.30): add(q, bzz(.32), .20)
    # Le pacte
    add(3.98, whoosh(.26, 600, 9000), .52); add(4.14, ding(), .10); add(C[3] - .06, whoosh(.16, 900, 6000), .16)
    for i, q in enumerate(T.CLAC): add(q - .14, whoosh(.14, 800, 5000), .16, (-.3, .3, .5, -.5)[i]); add(q, clac(), .62, (-.2, .2, .3, -.3)[i]); add(q, wood(210 + 30 * i, .22, .9, .4), .40); add(q + .02, verre(2300 + 200 * i), .04)
    add(C[4] - .04, whoosh(.16, 500, 4000), .22); add(C[4] + .02, boom(.5, 130, 42), .34); add(C[5] - .04, whoosh(.16, 500, 4000), .22); add(C[5] + .02, boom(.5, 130, 42), .34); add(10.44, wood(300, .3, 1, .6), .30); add(10.62, ding(), .22); add(10.62, cloche(.9, 880), .05)
    # Dix minutes, un seul bzzz
    for i in range(6): add(11.0 + i * .25, wood(700, .08, .4, .8), .10, .3)
    add(T.BZZ, bzz(.44), .62); add(T.BZZ + .01, clac(), .30); add(T.BZZ + .05, ressort(.3, 420, 900, 20), .10); add(T.BZZ + .02, verre(), .05, .4)
    add(C[9] - .04, whoosh(.16, 900, 6000), .16); add(14.95, creak(1.5, 24, 60, 1.2), .13)
    for i in range(6): add(15.0 + i * .22, wood(620 + 25 * i, .07, .4, .9), .13, .2)
    add(16.0, heart(), .5); add(C[10] - .08, whoosh(.34, 400, 8500), .60); add(C[10] + .20, boom(.4, 130, 45), .30)
    add(C[11] - .02, whoosh(.18, 900, 7000), .30); add(18.84, siffle(), .20, .15)
    # Rafale
    for i, q in enumerate(T.RAF): k = min(1, i / 22); add(q, bzz(.17 if i > 1 else .26), .24 + .20 * k, .25 * (-1) ** i); add(q + .03, verre(2100 + 170 * (i * 7 % 6)), .025 + .05 * k, .5 * (-1) ** i)
    for i, q in enumerate(T.RAF[6::2]): add(q + .02, wood(150 + 12 * (i % 3), .16, .8, .5), .16 + .02 * i)
    q = 21.9
    while q < 27.6: add(q, heart(), .42); q += .46
    for q in np.arange(C[14], C[15], .071): add(q, wood(480, .06, .35, .9), .20, .3 * np.sin(q * 90))
    add(22.2, creak(1.6, 40, 100, 1.1), .16); add(25.16, ressort(.28, 480, 980, 18), .16, .3); add(25.18, ding(), .12, .3); add(26.08, whoosh(.14, 900, 6000), .12); add(26.12, ressort(.42, 900, 320, 12), .17, .3); add(27.45, squeak(.25), .06)
    # Addition, résistance, notif fatale, plongeon
    add(C[16] - .05, whoosh(.18, 700, 6500), .28); add(27.95, papier(1.6), .30); add(29.42, wood(260, .2, .8, .5), .22)
    add(C[17], creak(1.0, 30, 70, 1.2), .15); add(29.85, heart(), .7); add(30.35, heart(), .7); add(30.70, whoosh(.14, 500, 5000), .28); add(30.80, boom(.4, 140, 45), .36); add(30.82, squeak(.4), .08); add(31.2, heart(), .8); t = tt(1.3); add(31.7, norm(band(noise(1.3), 300, 2600)) * (t / 1.3) ** 2, .16)
    add(T.DING, ding(), .55); add(T.DING, cloche(.7, 1568), .12); add(T.DING, bzz(.4), .28); add(T.DING + .16, ding(), .26); add(33.42, boom(.7, 120, 36), .44); add(34.0, gulp(), .26)
    add(34.44, creak(.25, 60, 120, 1.3), .10); add(34.66, whoosh(.50, 350, 8500), .66, -.3); add(35.18, boom(.6, 170, 40), .85); add(35.18, wood(170, .4, 1.4, .9), .60); add(35.22, verre(1900), .16, -.4); add(35.30, verre(2700), .10, .4); add(T.FLIP - .10, whoosh(.14, 900, 7000), .26); add(T.FLIP, clac(), .30)
    # Le message, les desserts
    add(36.70, trombone(), .26); add(C[22] - .05, whoosh(.18, 700, 6500), .26); add(37.95, ding(), .16); add(38.72, soupir(.32), .10)
    add(C[23] - .04, whoosh(.18, 700, 6500), .24); add(39.40, ressort(.3, 400, 900, 20), .14)
    for i in range(3): add(39.40 + .03 * i, whoosh(.18, 900, 6000), .14, (-.5, 0, .5)[i])
    for i, q in enumerate(T.COUPES): add(q - .30, fall(.30), .05, .4 * (-1) ** i); add(q, wood(330 + 20 * i, .2, .8, .5), .42, .4 * (-1) ** i); add(q, verre(1700 + 160 * i), .15, .4 * (-1) ** i)
    add(40.52, caisse(), .30); add(41.62, caisse(), .24); add(42.55, heart(), .4); add(42.92, whoosh(.40, 350, 8800), .62); add(43.42, heart(), .75); t = tt(.9); add(43.3, norm(band(noise(.9), 250, 900)) * np.minimum(1, t / .4), .09)


if __name__ == "__main__":
    mixe(bruitages, T.VOIX, N, ((12.74, 13.14), (36.18, 36.62), (42.12, 42.50)))       # silences : avant le bzzz, écran retourné, regard mort
