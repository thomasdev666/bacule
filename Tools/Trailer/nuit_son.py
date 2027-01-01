"""
Bande son de « 23h14 », épisode 1 (52 s, 48 kHz), calée sur nuit3d.py. Aucune musique : vent, maison, téléphone, parquet.
  python3 Tools/Trailer/nuit_son.py <dossier des voix v1.mp3 … v7.mp3> <sortie.wav>
"""
import numpy as np

from sketch_ville_son import SR, band, boom, creak, gulp, heart, low, noise, norm, soupir, tt, whoosh, wood
from tribunal_son import clic, mixe, souffle, tic, vibreur

import nuit3d as T      # en dernier : c'est lui qui fixe les durées

N = int(T.TOTAL / T.FPS * SR)


def vent(d, s=0):
    """Vent lointain qui respire."""
    t = tt(d); return norm(band(noise(d), 160, 620) * (.55 + .45 * np.sin(.7 * t + s) * np.sin(.31 * t + 2 * s)) * np.minimum(1, t / .5) * np.minimum(1, (d - t) / .5))


def nappe(d, f=48):
    """Note grave tendue, sans mélodie."""
    t = tt(d); return norm((np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 1.06 * t) + .25 * np.sin(2 * np.pi * f * 2.02 * t)) * np.minimum(1, t / (.45 * d)) * np.minimum(1, (d - t) / .25))


def vibre(): return np.concatenate([vibreur(.26), np.zeros(int(.07 * SR)), vibreur(.22)])


def craque():
    """Le pas à l'étage : choc sourd, lame de parquet qui claque et plaint."""
    d = .9; x = np.zeros(int(d * SR))
    for at, y, g in ((0, boom(.5, 120, 40), 1.0), (.01, wood(150, .4, 1.4, 1.1), .9), (.07, creak(.55, 36, 74, 1.3), .5), (.05, wood(340, .12, .5, 1.2), .5)): i = int(at * SR); m = min(len(y), len(x) - i); x[i:i + m] += y[:m] * g
    return norm(x)


def pas_mou(): return norm(low(noise(.14), 500) * np.exp(-tt(.14) * 30) + .6 * np.sin(2 * np.pi * 95 * tt(.14)) * np.exp(-tt(.14) * 34))


def rideau(d=.7): t = tt(d); return norm(band(noise(d), 1400, 6500) * np.sin(np.pi * t / d) * (.6 + .4 * np.sin(2 * np.pi * 9 * t)))


def gouttelettes(): x = np.zeros(int(1.6 * SR)); g = np.random.default_rng(3); [x.__setitem__(slice(i, i + len(q)), x[i:i + len(q)] + q * g.uniform(.2, 1)) for i, q in ((int(v * SR), tic(g.uniform(3200, 6500))) for v in g.uniform(0, 1.5, 34))]; return norm(x)


def serrure(): x = np.zeros(int(.5 * SR)); [x.__setitem__(slice(int(a * SR), int(a * SR) + len(q)), x[int(a * SR):int(a * SR) + len(q)] + q * g) for a, q, g in ((0, clic(2600), .7), (.13, clic(1900), .9), (.27, wood(420, .15, .7, 1), 1))]; return norm(x)


def bruitages(add_):
    add = lambda t, x, g, pan=0.0: add_(t / T.G, x, g, pan); C = T.CUTS
    add(0, vent(12.2 / T.G + .3), .10); add(15.3, vent(14.4 / T.G), .09); add(30.3, vent(24.5 / T.G), .09)
    add(.02, whoosh(.22), .40); add(.20, vibre(), .30); add(1.80, boom(.9, 90, 32), .62)
    for q in (2.5, 3.3): add(q, heart(), .55)
    add(C[2] - .05, whoosh(.18, 700, 6500), .30); add(4.06, vibre(), .24); add(5.45, boom(1.0, 84, 30), .66); add(5.5, nappe(1.3), .20)
    add(C[3] - .04, whoosh(.16, 500, 4000), .20); add(7.35, rideau(), .26, .2); add(7.42, creak(.5, 40, 90, 1), .09, .2)
    add(C[4], vent(3.1, 2), .26); q = 9.3
    while q < 12: add(q, creak(.45, 20, 34, .8), .06, -.4); q += .92
    for q in (8.5, 9.75, 10.6): add(q, heart(), .48)
    # Cinq minutes avant
    add(C[5] - .03, whoosh(.24, 600, 8000), .36); add(T.CLE - .2, serrure(), .34, -.4)
    for i in range(5): add(12.5 + .33 * i, pas_mou(), .30, -.3 + .1 * i)
    add(T.SACPOSE, wood(210, .18, .9, .5), .36, .3); add(T.SACPOSE + .02, rideau(.25), .16, .3); add(14.55, soupir(.6), .28)
    add(C[6] - .05, whoosh(.22, 400, 5000), .28); add(C[7] - .04, whoosh(.14, 900, 6000), .15)
    for i in range(11): add(18.12 + .082 * i + .02 * (i % 3), tic(2300 + 180 * (i % 4)), .13, .15 * (-1) ** i)
    add(19.05, whoosh(.16, 900, 5200), .24)
    # Deuxième message, la lueur
    add(T.VZZ2, vibre(), .46); add(T.NOIR, clic(900), .22, -.5); add(T.NOIR, boom(1.1, 70, 28), .58, -.3); add(23.1, nappe(1.3, 44), .20)
    add(C[9] - .04, whoosh(.14, 500, 3600), .18); add(25.70, vibre(), .30); add(26.93, vibre(), .30); add(26.95, nappe(1.1, 41), .28)
    # Le pas
    add(C[10] - .04, whoosh(.15, 600, 5000), .16); add(T.CRAC, craque(), 1.05, .1)
    for q in (30.9, 31.9): add(q, heart(), .7)
    add(32.66, gouttelettes(), .13); add(32.72, creak(.4, 30, 46, 1), .09); add(C[13] - .03, whoosh(.14, 500, 4000), .18)
    for i in range(3): add(35.25 + .28 * i, pas_mou(), .24)
    add(T.BALAI - .16, norm(band(noise(.3), 600, 3200) * np.sin(np.pi * tt(.3) / .3)), .22, .3); add(T.BALAI, wood(300, .18, .9, .9), .44, .2)
    # Troisième message, les indices
    add(T.VZZ3, vibre(), .46); add(38.16, whoosh(.12, 900, 5000), .12); add(39.52, vibre(), .26); q = 38.6
    while q < 46.2: add(q, heart(), .62); q += max(.50, .82 - .04 * (q - 38.6))
    add(C[15] - .04, whoosh(.18, 600, 6000), .24); add(41.3, souffle(.3), .18); add(C[16] - .10, whoosh(.24, 500, 8500), .42, -.2); add(42.72, boom(.8, 96, 34), .44); add(C[17] - .06, whoosh(.20, 400, 5200), .32); add(44.2, souffle(.34), .20); add(45.1, souffle(.3), .18); add(44.9, nappe(1.6, 46), .24)
    # Le vote
    add(46.56, boom(1.2, 110, 30), .95); add(T.VOTE, wood(520, .12, .5, 1), .34, -.4); add(49.95, wood(620, .12, .5, 1), .34, .4); add(53.2, whoosh(.14, 900, 6000), .16); add(51.0, heart(), .5); add(52.4, heart(), .5); add(50.5, nappe(4.1, 43), .17)


if __name__ == "__main__":
    M = [(T.CRAC + .78, T.CRAC + 1.1), (20.16, 20.50), (29.52, 29.74), (46.30, 46.54)]      # silences : avant les messages, avant le pas, avant le vote
    mixe(bruitages, T.VOIX, N, [(a / T.G, b / T.G) for a, b in M])
