"""
Bande son du sketch 3D « Les courses en un voyage » (43,2 s, 48 kHz), calée sur courses3d.py.
  python3 Tools/Trailer/courses_son.py <dossier des voix v1.mp3 … v6.mp3> <sortie.wav>
Bruitages synthétisés avec les fonctions de sketch_ville_son.py, tribunal_son.py et pile_son.py.
"""
import numpy as np

from pile_son import clac, papier, verre
from sketch_ville_son import SR, band, boom, creak, ding, fall, gulp, heart, low, noise, norm, ressort, soupir, squeak, tt, whoosh, wood
from tribunal_son import cloche, mixe

import courses3d as T      # en dernier : c'est lui qui fixe les durées

N = int(T.TOTAL / T.FPS * SR)


def froisse(d=.22, s=0):
    """Sac plastique qu'on attrape."""
    t = tt(d); g = np.random.default_rng(s); x = band(noise(d) * (g.random(len(t)) > .96), 1800, 11000) * 5 + .35 * band(noise(d), 3000, 10000); return norm(x * np.minimum(1, t / .01) * np.exp(-t * 9))


def etire(d=1.5):
    """Plastique qui s'étire : grincement qui monte."""
    t = tt(d); f = 320 + 620 * (t / d) ** 1.6 + 26 * np.sin(2 * np.pi * 11 * t); q = 2 * np.pi * np.cumsum(f) / SR; return norm((np.tanh(3 * np.sin(q)) * .5 + .5 * band(noise(d), 900, 3800)) * (.35 + .65 * np.abs(np.sin(2 * np.pi * (6 * t + 5 * t * t)))) * np.minimum(1, t / .08) * np.minimum(1, (d - t) / .08))


def splatch():
    t = tt(.5); return norm(low(noise(.5), 1400) * np.exp(-t * 11) + .8 * band(noise(.5), 500, 3500) * np.exp(-((t - .05) / .035) ** 2) + .7 * np.sin(2 * np.pi * np.cumsum(260 * np.exp(-t * 9) + 60) / SR) * np.exp(-t * 14) + .25 * band(noise(.5), 1500, 5000) * np.exp(-((t - .22) / .03) ** 2))


def dechire(d=.42):
    t = tt(d); g = np.random.default_rng(9); return norm(band(noise(d) * (g.random(len(t)) > .80), 1200, 9000) * (.4 + .6 * np.abs(np.sin(2 * np.pi * 24 * t))) * np.minimum(1, t / .01) * np.minimum(1, (d - t) / .12))


def pas(): return norm(boom(.22, 120, 55) + .4 * band(noise(.22), 400, 2500) * np.exp(-tt(.22) * 30))


def bip(): t = tt(.09); return norm(np.sin(2 * np.pi * 1180 * t) * np.minimum(1, t / .004) * np.minimum(1, (.09 - t) / .02))


def bruitages(add):
    C = T.CUTS; add(.02, whoosh(.22), .40); add(.16, boom(.8, 105, 34), .60)
    for q in (.9, 1.7, 2.5, 3.6): add(q, heart(), .55)
    t = tt(4.1); add(0, norm(band(noise(4.1), 250, 900)) * (.45 + .55 * np.sin(1.1 * t) ** 2) * np.minimum(1, (4.1 - t) / .08), .13)
    add(C[1] - .05, whoosh(.18, 700, 6500), .28); add(C[1] + .03, boom(.6, 130, 38), .46)
    add(C[2] - .12, whoosh(.26, 600, 9000), .52); add(C[2] + .05, ding(), .09); add(C[3] - .04, whoosh(.14, 900, 6000), .16); add(7.0, ressort(.26, 500, 950, 18), .14, .2); add(7.02, ding(), .18, .2)
    add(C[4] - .04, whoosh(.15, 500, 4000), .22); add(8.56, boom(.5, 140, 44), .36)
    for i in range(4): add(8.58 + .15 * i, whoosh(.10, 900, 5000), .12, .4 * (-1) ** i)
    for q in (9.22, 9.55): add(q, wood(900, .07, .3, 1.1), .30); add(q + .04, wood(1200, .06, .3, 1.1), .24)
    add(9.96, whoosh(.24, 500, 7000), .30); add(10.12, cloche(.7, 988), .06)
    for i, q in enumerate(T.SACS): add(q - .06, froisse(.24, i), .34, .5 * (-1) ** i); add(q, wood(190 + 18 * i, .14, .7, .6), .26, .5 * (-1) ** i)
    add(T.EAU - .22, fall(.22), .06); add(T.EAU, wood(150, .24, 1, .6), .42); add(T.EAU, low(noise(.3), 900) * np.exp(-tt(.3) * 12) * .5, .30)
    add(T.PAST - .34, fall(.34), .10); add(T.PAST, boom(.5, 150, 42), .72); add(T.PAST, ressort(.42, 330, 150, 13), .26); add(T.PAST + .04, squeak(.3), .06); add(14.02, creak(.35, 40, 80, 1.1), .12)
    q = 14.4
    while q < 18.85: add(q, pas(), .44, .25 * np.sin(q * 9)); add(q + .05, froisse(.12, int(q * 10)), .10, .4 * np.sin(q * 13)); q += .20
    add(15.9, squeak(.3), .06); add(16.6, squeak(.26), .06); add(C[10] - .04, whoosh(.14, 900, 6000), .14); add(C[11] - .04, whoosh(.16, 700, 6000), .16)
    # L'anse, puis la porte
    add(C[12] - .05, whoosh(.16, 500, 5000), .24); add(19.25, etire(1.2), .13, .3); add(20.55, etire(1.15), .17, .3)
    for q in np.arange(19.4, 21.7, .36): add(q, bip(), .10, .2)
    add(C[13] - .04, whoosh(.18, 600, 6000), .24); add(22.02, wood(230, .2, .9, .5), .34, .2); add(22.75, gulp(), .20)
    for q, f, g in ((T.COUDE, 250, .50), (T.GENOU, 200, .56), (T.FRONT, 160, .66)): add(q - .12, whoosh(.12, 700, 4500), .16); add(q, wood(f, .26, 1.2, .7), g, .3); add(q + .03, clac(), .18, .4); add(q + .06, froisse(.2, int(f)), .16)
    for q in np.arange(23.95, 26.8, .48): add(q, bip(), .05)
    add(26.4, creak(.45, 40, 110, 1.1), .16)
    # Ralenti, sauvetage
    add(C[15], boom(.9, 90, 30), .40); add(27.4, fall(2.2), .11); t = tt(2.5); add(27.2, norm(band(noise(2.5), 180, 1200)) * (t / 2.5) ** 2, .16)
    for q in (28.75, 29.15, 29.5): add(q, heart(), .85)
    add(29.68, whoosh(.40, 350, 8500), .54); add(T.BOING, ressort(.5, 260, 640, 15), .44); add(T.BOING, boom(.3, 170, 60), .46); add(30.95, whoosh(.22, 500, 7500), .40, .2)
    add(T.CLAC, boom(.5, 170, 44), .80, .2); add(T.CLAC, wood(170, .36, 1.4, .9), .62, .3); add(T.CLAC, clac(), .36, .3); add(T.CLAC + .10, creak(.3, 70, 40, 1.2), .12, .3); add(31.55, whoosh(.42, 400, 8800), .46, .3); add(T.POSE, wood(180, .22, 1, .6), .40); add(T.POSE + .01, ressort(.26, 300, 200, 12), .16)
    for i in range(5): add(32.5 + .20 * i, squeak(.16), .05 * (1 - i / 6), .4 * (-1) ** i); add(32.5 + .2 * i, froisse(.14, i), .12 * (1 - i / 6), -.4 * (-1) ** i)
    add(33.62, wood(190, .16, .7, .5), .26); add(33.90, soupir(.7), .30); add(34.74, ding(), .42); add(34.74, cloche(.9, 1318), .10); add(34.86, cloche(.9, 1661), .08)
    # Le dernier sac
    add(T.CRAC, dechire(.16), .46, .3); add(37.32, dechire(.55), .40, .3); add(38.02, fall(.80), .12, .2); add(T.SPLATCH, splatch(), .95, .2); add(39.72, creak(.2, 40, 60, 1), .06)
    add(41.95, whoosh(.40, 350, 8800), .62); add(42.42, heart(), .75); t = tt(.9); add(42.3, norm(band(noise(.9), 250, 900)) * np.minimum(1, t / .4), .10)


if __name__ == "__main__":
    mixe(bruitages, T.VOIX, N, ((36.40, 36.75), (39.98, 40.58), (41.20, 41.90)))       # silences : avant le crac, regard vers la basket, regard mort
