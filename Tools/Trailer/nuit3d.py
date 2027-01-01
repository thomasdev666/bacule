"""
Mini-série 3D « 23h14 », épisode 1 « La photo du jardin » : 52 secondes verticales, de nuit, dans le style de « Dans cette ville » (ville3d.py).

  python3 Tools/Trailer/nuit3d.py photo                 (à refaire si le décor change : photo_jardin.jpg, reçue par Basile)
  python3 Tools/Trailer/nuit3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-1559 ou 0-1559/2:1>
  python3 Tools/Trailer/nuit3d.py montage <dossier> <son.wav> <sortie.mp4>
Son : nuit_son.py. Décor : nuit3d_formes.py. Les instants sont écrits avant accélération de l'ensemble (G).
"""
import math
import os
import sys

import numpy as np

import tribunal3d as R
import ville3d as V
from tribunal3d import corps
from ville3d import FPS, clamp, kick, lerp, smooth, spring, wob

G = 1.055
TOTAL = 1560
PHOTO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "photo_jardin.jpg")
# Voix : prise, bornes dans le fichier, instant, accélération (avant G)
VOIX = [("v1", .15, 1.13, .25, 1.05), ("v1", 1.57, 4.25, 1.40, 1.08), ("v1", 4.58, 6.10, 4.05, 1.05),
        ("v2", .14, 1.23, 5.62, 1.05), ("v2", 1.44, 2.68, 6.78, 1.05), ("v2", 3.15, 3.96, 8.25, 1.05), ("v2", 4.20, 4.66, 9.20, 1.0), ("v2", 5.02, 5.48, 9.98, 1.0), ("v2", 5.75, 6.82, 10.78, 1.0),
        ("v3", .12, 2.26, 12.25, 1.08), ("v3", 2.33, 3.38, 14.28, 1.05), ("v3", 3.54, 6.11, 15.58, 1.08), ("v3", 6.13, 6.97, 18.02, 1.05), ("v3", 7.22, 8.48, 19.05, 1.05),
        ("v4", .12, 1.11, 20.75, 1.05), ("v4", 1.25, 2.14, 21.75, 1.05), ("v4", 2.40, 3.17, 22.78, 1.05), ("v4", 3.28, 4.10, 23.56, 1.05), ("v4", 4.33, 5.32, 24.46, 1.05), ("v4", 5.78, 6.62, 25.72, 1.0), ("v4", 7.00, 7.62, 26.95, 1.0),
        ("v5", .11, 1.68, 28.05, 1.08), ("v5", 1.82, 3.15, 30.25, 1.08), ("v5", 3.16, 4.15, 31.52, 1.08), ("v5", 4.58, 5.32, 32.68, 1.0), ("v5", 5.73, 7.30, 33.58, 1.08), ("v5", 7.74, 9.64, 35.28, 1.08),
        ("v6", .05, .78, 37.48, 1.08), ("v6", .98, 2.42, 38.20, 1.10), ("v6", 2.52, 4.03, 39.55, 1.10), ("v6", 4.40, 5.84, 41.08, 1.08), ("v6", 5.91, 7.34, 42.58, 1.08), ("v6", 7.70, 9.92, 44.12, 1.08),
        ("v7", .05, .88, 46.70, 1.05), ("v7", 1.22, 3.35, 47.74, 1.07), ("v7", 3.36, 5.46, 49.84, 1.07), ("v7", 5.48, 6.80, 51.96, 1.05), ("v7", 6.90, 8.28, 53.26, 1.05)]
DITS = {"v1": "t'aurais* .16 fait* .48 quoi* .64 toi* .80 il 1.60 est 1.76 23h14* 1.88 t'es 3.20 tout 3.44 seul* 3.56 chez 3.76 toi 3.92 et 4.60 tu 4.76 reçois 4.88 une 5.20 photo* 5.40 de* 5.60 toi* 5.80",
        "v2": "prise .16 il .44 y .52 a .60 dix* .68 secondes* .80 depuis 1.52 l'autre 1.72 côté 2.00 du 2.20 jardin* 2.32 tu 3.24 checkes 3.36 dehors 3.52 personne* 4.24 pas 5.04 un 5.16 chat* 5.28 juste 5.84 le 6.08 moulin* 6.19 qui 6.44 tourne 6.56",
        "v3": "cinq .13 minutes .24 avant .56 la 1.12 soirée 1.28 était 1.60 banale* 1.88 j'venais 2.40 juste 2.72 de 2.85 rentrer* 2.96 j'ai 4.32 cru 4.52 à 4.72 un 4.83 pote* 4.93 qui 5.12 faisait 5.23 le 5.40 malin* 5.52 alors 6.16 j'ai 6.35 répondu 6.48 arrête* 7.28 c'est* 7.84 pas* 8.00 drôle* 8.16",
        "v4": "deux .16 secondes* .36 plus .59 tard .68 deuxième 1.36 message* 1.84 zéro* 2.56 blague 2.80 zéro* 3.44 emoji 3.68 juste 4.48 deux 4.84 phrases 5.00 regarde* 5.84 pas* 6.20 devant* 6.32 monte* 7.04 pas* 7.36",
        "v5": "j'allais .16 bloquer .56 le .83 numéro .88 quand 1.92 un 2.16 pas* 2.32 a* 2.44 craqué* 2.52 juste 3.20 au-dessus* 3.41 de 3.63 ma 3.68 tête* 3.80 un 4.64 vrai* 4.80 pas* 5.16 de 5.76 la 5.92 poussière* 6.04 est 6.44 tombée 6.56 du 6.80 plafond* 6.92 là 7.90 t'es 8.40 plus 8.76 serein* 8.93 du 9.20 tout 9.40",
        "v6": "troisième .08 message* .40 trop 1.01 tard* 1.20 il 1.60 a 1.72 le 1.84 sac* 1.96 sors 2.56 par 2.80 l'arrière* 2.91 et 3.36 viens 3.48 au 3.64 moulin* 3.71 sauf 4.55 qu'en 4.77 baissant 4.96 les 5.20 yeux* 5.36 mes 6.03 doubles 6.12 de 6.44 clés* 6.52 ont 6.72 disparu* 6.88 et 7.84 deux 7.97 traces* 8.12 de 8.40 boue* 8.51 montent 8.72 direct 9.04 à 9.36 l'étage* 9.41",
        "v7": "t'aurais* .08 fait* .32 quoi* .48 toi* .64 A* 1.25 tu 1.60 montes 1.76 à 1.89 l'étage* 1.97 voir 2.32 ce 2.44 qu'il 2.51 y 2.58 a 2.62 vraiment 2.68 ou 3.39 B* 3.52 tu 3.92 crois 4.08 le 4.21 message 4.40 et 4.64 tu 4.80 files 4.96 au 5.08 moulin* 5.15 écris 5.76 A* 6.16 ou 6.44 B* 6.56 la 7.01 suite 7.12 part 7.44 avec 7.60 votre* 7.72 choix* 8.00"}
VOIX = [(f, a, b, round(at / G, 4), k * G) for f, a, b, at, k in VOIX]
MOTS, SILENCES = [], []; V.JAUNE.clear()
for i, (f, a, b, at, k) in enumerate(VOIX):
    w = DITS[f].split(); end = at + (b - a) / k; nxt = VOIX[i + 1][3] if i + 1 < len(VOIX) else TOTAL / FPS
    for m, q in zip(w[::2], w[1::2]):
        if a - .02 <= float(q) < b:
            MOTS.append((m.strip("*"), round(at + (float(q) - a) / k, 3)))
            if m.endswith("*"): V.JAUNE.add(MOTS[-1][1])
    if nxt - end > .16: SILENCES.append((round(end, 3), nxt))
CUTS = [0, 2.42, 4.02, 6.74, 8.98, 12.12, 15.42, 17.96, 20.42, 24.36, 27.90, 29.72, 32.52, 35.16, 37.34, 41.00, 42.50, 44.06, 46.52, TOTAL / FPS * G]
CLE, SACPOSE, VZZ2, NOIR, CRAC, BALAI, VZZ3 = 12.42, 13.86, 20.56, 23.05, 29.76, 36.06, 37.40
SMS = [(19.05, 20.42, "Arrête, c'est pas drôle.", 1, 470), (25.70, 27.90, "Regarde pas devant.", 0, 450), (26.93, 27.90, "Monte pas.", 0, 640), (38.16, 41.0, "Il a le sac.", 0, 450), (39.52, 41.0, "Viens au moulin. Vite.", 0, 640)]
VOTE = 47.70                                    # les cartes A et B


def marche(t, v, f=1.5, base=1.84):
    """Pas de marche sans glisser : renvoie pieds, levées, hauteur du bassin."""
    S = v / (2 * f); pieds, lev = [], []
    for i, q in enumerate((-.46, .46)):
        p = (f * t + .5 * i) % 1
        if p < .5: pieds.append((q, lerp(-S / 2, S / 2, p * 2))); lev.append(0)
        else: k = smooth(.5, 1, p); pieds.append((q, lerp(S / 2, -S / 2, k))); lev.append(.34 * math.sin(math.pi * (p * 2 - 1)))
    return dict(feet=tuple(pieds), lift=tuple(lev), hip=base + .05 * abs(math.sin(2 * math.pi * f * t)))


def tel(p, z=None, k=1.0):
    """Téléphone tenu à deux mains devant la poitrine : (x, y, z) local, inclinaison."""
    z = p["hip"] + 1.62 if z is None else z; p["hands"] = [(-.42, -1.42, z - .30), (.42, -1.42, z - .30)]; p["tel"] = (0, -1.50, z, -24); return p


def garde(p, a=(-1.25, -1.15, .55), b=(.95, -1.05, 1.75)):
    """Balai tenu en travers : mains locales (par rapport au bassin)."""
    h = p["hip"]; p["hands"] = [(a[0], a[1], h + a[2]), (b[0], b[1], h + b[2])]; p["arme"] = 1; return p


def state(t, photo=False):
    t = t * G; n = max(i for i, c in enumerate(CUTS[:-1]) if t >= c - 1e-6); u = (t - CUTS[n]) / (CUTS[n + 1] - CUTS[n]); a = t - CUTS[n]
    s = dict(T=t, shot=n, warm=0, dust=[], star=[], B=None, set="salon", dehors=0, rid=(.31, .31), moulin=(-12.0, 27, 0, .66), lueur=1, chaud=1.0, ecran=0, face=0, balai=(3.75, 3.55, 0), sac=(3.1, 1.3), zoom=0, moon=1.0, plaf=1); sh = [0, 0, 0]; resp = .02 * math.sin(t * 3.1)
    def cam(p, q, lens=34, roll=0, f=5): s["cam"] = (p, q, lens, roll); s["fstop"] = f
    peur = lambda **k: dict(dict(eyes="grand", pr=4.4, brow=-.9, browUp=5, mouth="plate", look=(0, 0)), **k)
    dur = lambda **k: dict(dict(eyes="oval", top=.10, brow=.8, browUp=0, mouth="plate", look=(0, 5)), **k)
    goutte = lambda h: [(-.50, -.68, lerp(.92, .30, clamp((t - h) / 2.4)), .20, 0)]
    if photo:      # vu du jardin : Basile de dos, penché sur son téléphone
        s.update(B=tel(corps(FXB, 1.5, 0, 1.86, head=(9, 0, 0), face=peur())), dehors=1, face=1, rid=(.30, .30), chaud=6, ecran=2, sac=None); cam((FXB + 1.3, 12.0, 3.5), (FXB, 3, 4.2), 60, 2, 8)
    elif n == 0:      # gros plan figé dans le salon
        s["B"] = tel(corps(.6, 0, 0, 1.86 + .3 * resp, head=(8, 0, 1.0 * math.sin(t * 1.5)), face=peur(pr=4.2 - .5 * smooth(0, 2.2, t), look=(0, 6 if t < 1.15 else 1), mouth="ouf" if t > 1.2 else "plate"), drops=goutte(.1)), 2.84); z = lerp(1, .84, u); s["ecran"] = 1.3
        cam((.35, -5.7 * z, 3.75), (.6, -.3, 4.18), 38, 2 * u, 3); sh = [.012 * wob(t, 7), 0, .012 * wob(t, 6, 3)]; s["lueur"] = 1
    elif n == 1:      # tout seul dans la maison
        s["B"] = tel(corps(.6, 0, -6, 1.86 + .3 * resp, head=(6, lerp(0, 22, smooth(2.9, 3.5, t)), 0), face=peur(look=(0, 4) if t < 2.9 else (4, 0)))); s["ecran"] = 1.0; cam((lerp(.3, .7, u), lerp(-13.4, -12.2, u), 2.7), (.2, 0, 3.9), 34, -2, 8)
    elif n == 2:      # la photo à l'écran
        s["grand"] = (0, 0, 1.5 * (1 - spring(a, 2.2, 8)) * -1); s["ecran"] = .4; s["B"] = None; cam((lerp(.10, -.06, u), lerp(-4.25, -3.55, u), 4.3), (0, 0, 4.3), 34, lerp(-3, 1.5, u), 6); sh = [.014 * wob(t, 6), 0, .014 * wob(t, 7, 2)]
    elif n == 3:      # vu du jardin : il écarte le rideau
        k = smooth(7.35, 8.15, t); s.update(dehors=1, face=1, rid=(.40, lerp(.42, .20, k)), chaud=.7); w = lerp(1.0, .30, smooth(6.74, 7.35, t))
        s["B"] = corps(FXB + .80 + .25 * w, 2.05 - .6 * w, 180, 1.84, head=(4, 16 * math.sin((t - 8.1) * 4) * (t > 8.1), 0), face=peur(look=(round(6 * math.sin((t - 8.1) * 4)) if t > 8.1 else 0, 0), mouth="plate"), hands=[(lerp(-1.1, -1.35, k), -1.15, 3.9), (1.56, -.12, 1.5)])
        cam((FXB + lerp(2.0, 1.4, u), lerp(12.4, 11.0, u), 3.7), (FXB + .55, 3, 4.25), 52, lerp(2.5, 1, u), 4); sh = [.03 * wob(t, 1.6), 0, .03 * wob(t, 1.3, 4)]
    elif n == 4:      # le village désert
        s.update(dehors=2, rid=(.24, .16), moulin=(-5.6, 27, .2, 1.05)); q = smooth(10.5, 12.1, t); cam((lerp(-2.5, -2.9, q), lerp(1.2, 2.5, q), lerp(4.0, 4.4, q)), (lerp(-3.1, -4.6, q), 20, lerp(4.6, 7.0, q)), lerp(26, 42, q), 1.5, 8); sh = [.02 * wob(t, 1.4), 0, .02 * wob(t, 1.2, 2)]
    elif n == 5:      # cinq minutes avant : la soirée banale
        s.update(chaud=4.2, jour=1, lueur=0, sac=None); x0, x1 = -4.6, 1.05; k = clamp((t - 12.12) / 1.55); x = lerp(x0, x1, k); m = marche(t, (x1 - x0) / 1.55) if k < 1 else dict(feet=((-.55, 0), (.55, .0)), hip=1.88)
        q = smooth(13.50, SACPOSE, t); r = smooth(14.05, 14.45, t); yaw = lerp(62, 8, r); souf = 14.5 < t < 15.2
        p = corps(x, .6, yaw, **m); h = p["hip"]; p["hands"] = [(-1.5, -.12 - .5 * math.sin(6.283 * 1.5 * t) * (k < 1), h - .2), (lerp(1.15, .55, q), lerp(-.7, -1.95, q), h + lerp(.35, .95, q))] if t < SACPOSE + .1 else [(-1.5, -.15, h - .2), (lerp(.55, 1.5, r), lerp(-1.95, -.15, r), h + lerp(.95, -.2, r))]
        p.update(head=(-5 if souf else 0, 0, 3 * math.sin(t * 5) * (k < 1)), squash=.35 * math.sin(math.pi * clamp((t - 14.45) / .8)), face=dict(eyes="clos" if souf else "oval", brow=-.2, browUp=3, mouth="ouf" if souf else "sourire")); s["B"] = p
        s["sac"] = "main" if t < SACPOSE else (3.1, 1.3); cam((lerp(.1, .9, u), lerp(-12.6, -11.4, u), 3.0), (lerp(-.4, 1.2, smooth(0, .6, u)), 0, 3.5), 34, 1.5, 8)
    elif n == 6:      # un pote qui fait le malin
        k = spring(t - 15.62, 1.9, 6) * (1 - smooth(16.5, 16.9, t)); p = corps(.6, 0, 4, 1.86, squash=-.5 * k, head=(0, 8, 7 * k), face=dict(eyes="oval", top=.12, brow=-.3, browUp=3, browAsym=5, mouth="coin", look=(3, 1)), drops=goutte(15.5))
        z = p["hip"]; p["hands"] = [(lerp(-1.5, -2.1, k), -.8, z + lerp(.1, 1.25, k)), (.62, -1.42, z + 1.35)]; p["tel"] = (.50, -1.50, z + 1.72, -24); s["B"] = p; s["ecran"] = .9; cam((lerp(.1, .5, u), lerp(-8.6, -7.8, u), 3.6), (.55, 0, 4.0), 34, -2, 5)
    elif n == 7:      # il répond
        p = tel(corps(.6, 0, 0, 1.86, head=(12, 0, 2), face=dict(eyes="oval", top=.2, brow=.1, browUp=1, browAsym=4, mouth="coin", look=(0, 7)), drops=goutte(17.2)), 2.95); j = math.sin(t * 26) * (18.1 < t < 19.0); p["hands"] = [(-.42, -1.42, 2.65 + .06 * j), (.42, -1.42, 2.65 - .06 * j)]; s["B"] = p; s["ecran"] = 1.3
        cam((lerp(1.3, 1.0, u), lerp(-6.4, -5.9, u), 4.7), (.6, -.5, 4.35), 34, 3, 4)
    elif n == 8:      # deuxième message, et la lueur s'éteint au moulin
        v = t > VZZ2; b = .02 * math.sin(t * 190) * (VZZ2 < t < VZZ2 + .45); q = smooth(20.85, 21.0, t); f = dict(eyes="oval", top=.12, brow=-.3, browUp=3, browAsym=5, mouth="coin", look=(0, 5)) if t < 20.9 else dur(look=(0, 6), top=.05) if t < 22.3 else peur(pr=4.0, look=(0, 5))
        p = tel(corps(1.75, -.9, -8, 1.86, head=(8 + 2 * q, 0, 0), face=f), 2.95); x, y, z, r = p["tel"]; p["tel"] = (x + b, y, z, r); s["B"] = p; s["ecran"] = 1.2 + .9 * math.exp(-3 * max(0, t - VZZ2)) * v; s["rid"] = (.22, .20); s["lueur"] = 1.6 if t < NOIR else 0; s["moulin"] = (-8.9, 26, .8, .60)
        cam((lerp(.9, .8, u), lerp(-8.6, -7.9, u), 4.0), (lerp(.60, .68, u), 0, 4.35), 34, lerp(-1, 1, u), 9)
    elif n == 9:      # « monte pas »
        p = tel(corps(.6, 0, 0, 1.86 + .3 * resp, head=(lerp(9, -2, smooth(27.15, 27.5, t)), 0, 0), face=peur(pr=lerp(4.2, 3.2, u), look=(0, 6) if t < 27.2 else (0, -7), mouth="plate" if t < 26.9 else "oh"), drops=goutte(25.0)), 2.75); s["B"] = p; s["ecran"] = 1.5
        cam((.6, lerp(-7.4, -6.3, u), 4.1), (.6, -.3, 5.0), 34, lerp(0, -3, u), 3); sh = [.015 * wob(t, 7), 0, .015 * wob(t, 6, 3)]
    elif n == 10:     # la main vers l'interrupteur
        k = smooth(28.25, 29.55, t); p = corps(3.05, 1.9, 90, 1.86, lean=0, head=(0, -34, 0), face=dur(top=.15, look=(3, 0)), hands=[(-1.45, -.3, 1.7), (.95, lerp(-.5, -1.85, k), lerp(2.2, 3.30, k))]); s["B"] = p; s["inter"] = 1; cam((lerp(3.4, 4.1, u), lerp(-7.4, -5.9, u), 3.9), (lerp(3.7, 4.2, u), 1.5, 4.0), 34, 2, 6)
    elif n == 11:     # un pas, juste au-dessus
        k = smooth(30.35, 31.5, t); im = kick(t - CRAC, 7, 5); p = corps(.6, 0, 0, 1.86 - .05 * im, squash=.6 * im, head=(lerp(2, -24, k), 0, 2 * im), face=peur(pr=lerp(4.6, 3.0, smooth(CRAC, 30.3, t)), look=(0, lerp(0, -9, smooth(30.2, 31.0, t))), mouth="oh" if t > 30.9 else "plate", browUp=7), drops=goutte(30)); p["hands"] = [(-1.5, -.35, 2.0), (1.5, -.35, 2.0)]; s["B"] = p
        cam((.5, lerp(-6.3, -5.6, u), lerp(3.9, 3.5, k)), (.6, -.3, lerp(4.35, 4.7, k)), 34, lerp(0, 4, u), 3.5); sh = [.07 * im, 0, .10 * im]
    elif n == 12:     # la poussière tombe du plafonnier
        im = kick(t - 32.72, 5, 3); s["bal"] = 5 * im + 3 * math.sin((t - 32.5) * 4.2) * math.exp(-.5 * (t - 32.5)); p = corps(.6, 1.2, 0, 1.86, head=(-26, 0, 0), face=peur(pr=3.2, look=(0, -9), mouth="oh")); p["hands"] = [(-1.5, -.35, 2.0), (1.5, -.35, 2.0)]; s["B"] = p; s["pous"] = t - 32.6
        cam((lerp(-1.0, -.4, u), lerp(-6.6, -6.0, u), 1.5), (.5, 1.0, 5.6), 30, -3, 8); sh = [0, 0, .07 * im]
    elif n == 13:     # il recule et attrape le balai
        k = smooth(35.2, 36.0, t); g = smooth(BALAI - .30, BALAI, t); h = spring(t - BALAI, 2.2, 7); x, y = lerp(.9, 2.35, k), lerp(-.2, 1.7, k); m = marche(-t, 1.6, 1.6, 1.80) if .02 < k < .98 else dict(feet=((-.62, 0), (.62, 0)), hip=1.80)
        p = corps(x, y, lerp(-6, -14, k), **m); z = p["hip"]; p.update(head=(lerp(-20, -12, h), 0, 0), squash=.5 * kick(t - BALAI, 8, 4), face=peur(pr=3.6, look=(0, -8), mouth="dents" if t > BALAI else "plate"), drops=goutte(35)); garde(p); A, B_ = p["hands"]; p["hands"] = [(lerp(-1.5, A[0], h), lerp(-.3, A[1], h), lerp(2.0, A[2], h)), (lerp(1.5, lerp(1.45, B_[0], h), g), lerp(-.3, lerp(.9, B_[1], h), g), lerp(2.0, lerp(3.4, B_[2], h), g))]
        p["arme"] = h if t > BALAI else 0; s["B"] = p; cam((lerp(.6, 1.3, u), lerp(-10.6, -9.2, u), 2.5), (lerp(.9, 2.1, k), .4, 3.8), 34, 3, 7)
    elif n == 14:     # troisième message
        b = .02 * math.sin(t * 190) * (VZZ3 < t < VZZ3 + .5); p = corps(.6, 0, 0, 1.82, head=(9, 0, 1.5 * math.sin(t * 3)), face=peur(pr=4.0, look=(0, 6) if t < 40.4 else (-7, 2), mouth="vague" if t > 39.5 else "plate"), drops=goutte(38)); z = p["hip"]; p["hands"] = [(-1.45, -1.0, z + .75), (.55, -1.42, z + .75)]; p["tel"] = (.45 + b, -1.50, z + 1.1, -24); p["arme"] = 2; s["B"] = p
        s["ecran"] = 1.5 + .8 * math.exp(-3 * max(0, t - VZZ3)); cam((.6, lerp(-7.7, -6.7, u), 4.0), (.6, -.3, 5.0), 34, lerp(2, -2, u), 3.4); sh = [.02 * wob(t, 6), 0, .02 * wob(t, 7, 3)]
    elif n == 15:     # en baissant les yeux
        k = smooth(41.15, 41.75, t); p = garde(corps(0, .2, 0, 1.82, head=(lerp(0, 15, k), lerp(0, 20, k), 0), face=peur(pr=3.8, look=(round(lerp(0, 7, k)), round(lerp(0, 8, k)))))); s["B"] = p; s["set"] = "couloir"; cam((lerp(-.9, -.5, u), lerp(-7.8, -7.0, u), 3.5), (.1, 0, 4.05), 34, -2, 6); sh = [.03 * wob(t, 3), 0, .03 * wob(t, 2.6, 3)]
    elif n == 16:     # le bol à clés est vide
        s["set"] = "couloir"; k = spring(a, 1.6, 7); cam((lerp(-2.6, .15, k), lerp(-1.6, -1.1, u), lerp(5.3, 4.9, u)), (lerp(-1.4, 0, k), 3.2, 2.75), 34, lerp(-8, 0, k), 5); sh = [.02 * wob(t, 4), 0, .02 * wob(t, 5, 3)]
    elif n == 17:     # deux traces de boue montent
        s["set"] = "couloir"; s["torche"] = 1; k = smooth(44.9, 46.4, t); cam((-3.35 + .2 * math.sin(t), lerp(-2.3, -1.9, u), lerp(3.9, 3.6, k)), (-3.35, lerp(2.6, 6.0, k), lerp(-.1, 3.0, k)), 30, lerp(-3, 2, u), 6); sh = [.025 * wob(t, 4), 0, .025 * wob(t, 5, 3)]
    else:             # à toi de jouer
        g = min(t, 47.6); im = kick(t - 46.56, 6, 3); p = garde(corps(0, .6, 0, 1.82 + .3 * resp, head=(0, 20 * math.sin((g - 46.6) * 5.2) * (g < 47.5), 0), squash=.2 * im, face=peur(pr=4.0, look=(round(7 * math.sin((g - 46.6) * 5.2)) if g < 47.5 else 0, 0), mouth="plate"))); s["B"] = p; s["set"] = "couloir"
        cam((0, lerp(-15.4, -14.2, smooth(0, .25, u)), 3.3), (0, 0, 4.60), 34, 0, 10); sh = [0, 0, .05 * im]; s["fige"] = smooth(47.3, 47.9, t)
    if n in (15, 18): s["moulin"] = (7.4, 24, .4, .46)
    if n > 8: s["lueur"] = 0
    s["shake"] = sh; return s


FXB = -2.7


def build():
    import bpy
    import courses3d_formes as C
    import nuit3d_formes as N
    import pile3d_formes as P
    import tribunal3d_formes as T
    import ville3d_formes as F
    o = R.V_build(); sc = bpy.context.scene; c = sc.cycles; c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.use_light_tree = 3, 1, 1, False; N.bpy_mat("lueur")
    o["salon"] = [N.mur([(N.FX, N.FW, N.FZ, N.FZ + N.FH)], "mur_salon"), N.croisee(), N.tringle()]; o["rid"] = [N.rideau(), N.rideau()]
    o["couloir"] = [N.mur([(-N.PX, N.PW, 0, N.PH), (N.PX, N.PW, 0, N.PH)], "mur_couloir"), N.escalier(), N.console(), N.bol()]; F.place(o["couloir"][2], 0, 3.35, 0); F.place(o["couloir"][3], 0, 3.15, 2.33)
    o["cles"] = N.panneau_cles(); F.place(o["cles"], 0, N.MUR - .02, 4.05); o["couloir"].append(o["cles"]); o["traces"] = [N.trace(1), N.trace(2)]; F.place(o["traces"][0], -N.PX - .48, 2.2 + N.RECUL * .5, N.MARCHE, 0, 0, 6, 1.2); F.place(o["traces"][1], -N.PX + .42, 2.2 + N.RECUL * 1.5, N.MARCHE * 2, 0, 0, -7, 1.2); o["couloir"] += o["traces"]
    o["battant"] = C.porte(); F.place(o["battant"], N.PX + N.PW / 2, N.MUR + .1, 0, 0, 0, 180 - 104); o["couloir"].append(o["battant"])
    o["sol"] = C.sol(); F.place(o["sol"], 0, 1.35, 0); o["plaf"], o["cotes"], o["face"], o["lustre"] = N.plafond(), N.cotes(), N.face(), N.lustre()
    o["table"], o["lampe"], o["inter"], o["balai"] = N.table(), N.lampe(), N.interrupteur(), N.balai(); F.place(o["inter"], 5.05, 3.80, 3.85)
    o["sac"] = C.sac("#d9a866", True, 0); o["tel"] = N.eclaire(P.tel("mobile", "#f2a33a", N.peint_vide()), 2.6); o["grand"] = N.eclaire(T.phone("gros", N.peint_photo(PHOTO if os.path.exists(PHOTO) else None)), 1.0); o["pouce"] = [T.thumb("#f2c49c") for _ in (0, 1)]
    o["lueur"] = N.lucarne(); o["corpsmoulin"] = next(q for q in bpy.data.objects if q.name.startswith("moulin")); o["lune"] = N.lune(); o["ciel"] = N.etoiles(); o["lamp"] = [N.lampadaire() for _ in range(3)]
    o["pous"] = [F.ball("pl", 1, F.mat("#e9dcc2", .95, .35), 8) for _ in range(70)]
    o["pre"] = [q for q in bpy.data.objects if q.name.split(".")[0] in ("fleur", "brins", "pierre", "terre")]
    for q in bpy.data.objects:      # la maison et l'arbre qui cachent le moulin
        x, y, _ = q.matrix_basis.translation
        if (q.name.startswith("maison") and x < -5 and y < 24) or (q.name.split(".")[0] in ("cerisier", "arbre", "arbre2", "buisson") and -17 < x < -3.5 and y > 11): q.hide_render = True
        if q.name.startswith("fanion") or q.name.startswith("fil"): q.hide_render = True
    m = F.mat("#9fdcf7", .12, .15).node_tree.nodes["Principled BSDF"]; m.inputs["Base Color"].default_value = F.lin("#1c2947"); m.inputs["Emission Strength"].default_value = 0
    def light(nom, typ, col, size=.3):
        l = bpy.data.lights.new(nom, typ); l.color = F.lin(col)[:3]; q = bpy.data.objects.new(nom, l); sc.collection.objects.link(q)
        if typ == "AREA": l.size = size
        else: l.shadow_soft_size = size
        return q
    o["lL"], o["lE"], o["lC"], o["lO"], o["lF"] = light("lampe", "POINT", "#ffb765", .35), light("ecran", "AREA", "#8fbaff", .55), light("contre", "AREA", "#6f97e0", 3), light("lueur", "POINT", "#ff8a2a", .4), light("fond", "AREA", "#8fb0ea", 7)
    for q, (x, y) in zip(o["lamp"], ((-10.8, 15.5), (4.6, 15.2), (-2.9, 14.6))): F.place(q, x, y, 0); l = light("rue", "POINT", "#ffc26a", .35); l.location = (x, y - .7, 5.1); l.data.energy = 260
    # Ce qui cache le moulin vu par la porte du fond
    o["voile"] = [q for q in bpy.data.objects if q.type == "MESH" and not q.hide_render and q.name.split(".")[0] in ("cerisier", "maison", "b", "c", "buisson", "lampadaire") and -2 < q.matrix_basis.translation.x < 13 and 9 < q.matrix_basis.translation.y < 25]
    return o


def apply(o, t, photo=False):
    from mathutils import Matrix, Vector
    import nuit3d_formes as N
    import ville3d_formes as F
    s = state(t, photo); T0 = s["T"]; B = o["B"]; nuit = not s.get("jour")
    for q in R.pieces(o["L"]): q.hide_render = True
    for q in R.pieces(B): q.hide_render = s["B"] is None
    if s["B"]: B.pose(s["B"])
    for P in (B, o["L"]):
        for q in P.pegs + [P.beam.o] + list(P.blocks.values()): q.hide_render = True
    salon = s["set"] == "salon"; M = B.M if s["B"] else Matrix.Identity(4)
    for q in o["salon"] + o["rid"] + [o["table"], o["lampe"], o["inter"]]: q.hide_render = not salon
    for q in o["couloir"]: q.hide_render = salon
    o["lustre"].hide_render = not salon or s["shot"] == 4; o["face"].hide_render = not s["face"]; o["plaf"].hide_render = o["cotes"].hide_render = False
    o["lustre"].matrix_basis = Matrix.Translation((.5, .9, N.HAUT - .05)) @ Matrix.Rotation(math.radians(s.get("bal", 0)), 4, "Y")
    F.place(o["table"], 3.1, 1.5, 0); F.place(o["lampe"], 3.95, 1.75, 1.93); z = N.FZ - .55
    for q, k, r in zip(o["rid"], s["rid"], (1, -1)): F.place(q, N.FX - r * (N.FW / 2 + .35), N.MUR - .34, z, 0, 0, 0 if r > 0 else 180, (k * (N.FW + .7), 1, 1))
    # Sac, téléphones, balai
    e = s["sac"] if salon else None; o["sac"].hide_render = e is None
    if e == "main": p = B.bras[1][-1]; F.place(o["sac"], p[0], p[1], p[2] - .1, 0, 5 * math.sin(T0 * 9), 60, .62)
    elif e: F.place(o["sac"], e[0] - .35, e[1], 1.93 + 1.98 * .62 - .02, 0, 0, 12, .62)
    p = s["B"] and s["B"].get("tel"); o["tel"].hide_render = not p
    if p: o["tel"].matrix_basis = M @ Matrix.Translation(p[:3]) @ Matrix.Rotation(math.radians(p[3]), 4, "X") @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Scale(.66, 4)
    g = s.get("grand"); o["grand"].hide_render = g is None
    for i, q in enumerate(o["pouce"]):
        q.hide_render = g is None
        if g: F.place(q, (1 if i else -1) * 1.02, -.18, 2.72 + g[2], 0, (-32 if i else 32), 0, .78)
    if g: F.place(o["grand"], g[0], g[1], 4.3 + g[2], 0, 0, 0, 2.0)
    arme = s["B"].get("arme", 0) if s["B"] else 0; o["balai"].hide_render = (not salon and not arme) or s["face"] or s["shot"] in (2, 4)
    pied, haut = Vector((4.35, 3.05, 3.1)), Vector((4.6, 3.62, 5.2))      # appuyé au mur
    if arme == 2: a_ = Vector(B.bras[0][-1]); N.manche(o["balai"], a_ + Vector((-.05, 0, -.4)), a_ + Vector((-.15, .05, 2.0)), .35)
    elif arme:
        a_, b_ = Vector(B.bras[0][-1]), Vector(B.bras[1][-1]); d = (b_ - a_).normalized(); c = (a_ + b_) / 2; k = clamp(arme); lo, hi = c - d, c + d; N.manche(o["balai"], pied.lerp(lo, k), haut.lerp(hi, k))
    else: N.manche(o["balai"], pied, haut)
    # Poussière du plafond
    for i, q in enumerate(o["pous"]):
        k = s.get("pous", -1) - .018 * i; q.hide_render = k <= 0 or k > 2.2
        if not q.hide_render: a_ = i * 2.4; r = (.10 + .5 * ((i * .37) % 1)) * (1 + .5 * k); F.place(q, .5 + r * math.cos(a_) + .1 * math.sin(3 * k + i), .9 + r * math.sin(a_), N.HAUT - .3 - 1.35 * k - 1.1 * k * k * (.5 + .5 * ((i * .61) % 1)), 0, 0, 0, .020 + .030 * ((i * .73) % 1))
    for nom in ("dust", "souffle", "motes", "star", "skid"):
        for q in o[nom]: q.hide_render = True
    o["mini"].hide_render = o["old"].o.hide_render = True
    for q in o["pre"]: y = q.matrix_basis.translation.y; q.hide_render = (q.name.startswith("brins") and not s["dehors"]) or (not q.name.startswith("brins") and not q.name.startswith("terre") and y < 4.6) or (q.name.startswith("terre") and True)
    for q in o["voile"]: q.hide_render = s["shot"] in (15, 18)
    V.decor(o, s, T0)
    # Moulin, lueur, lune
    x, y, z, k = s["moulin"]; W = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(14), 4, "Z") @ Matrix.Scale(1.3 * k, 4); o["corpsmoulin"].matrix_basis = W; o["lueur"].matrix_basis = W
    o["ailes"].matrix_basis = Matrix.Translation((x + .8 * k, y - 3.2 * k, z + 11.8 * k)) @ Matrix.Rotation(math.radians(14), 4, "Z") @ Matrix.Scale(1.2 * k, 4) @ Matrix.Rotation(-T0 * .55, 4, "Y")
    l = s["lueur"]; b = N.bpy_mat("lueur").node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = F.lin("#ff9a3a" if l else "#1c2947"); b.inputs["Emission Color"].default_value = F.lin("#ff8a2a"); b.inputs["Emission Strength"].default_value = 7 * l
    o["lO"].location = W @ Vector((0, -2.5, 6.6)); o["lO"].data.energy = 90 * l; F.place(o["lune"], *((16, 130, 44) if s["shot"] != 18 else (38, 130, 40)), 0, 0, 0, 5.5)
    # Lumières de nuit
    amb, sky, gr, cl, mp = o["sky"]
    for q, h in zip(gr.color_ramp.elements, ("#4a6799", "#22345e", "#111b3a")): q.color = F.lin(h)
    cl.inputs["B"].default_value = F.lin("#3a4f7d"); amb.inputs[0].default_value = F.lin("#5b7fc4") if nuit else F.lin("#ffdcae"); amb.inputs[1].default_value = .46 if nuit else .50
    S = o["sun"]; S.data.color = F.lin("#a9c4ff")[:3]; S.data.energy = 1.5 if nuit else .5; S.data.angle = math.radians(1.5); S.rotation_euler = Vector((.30, -.80, -.52)).to_track_quat("-Z", "Y").to_euler(); o["fill"].data.energy = 0
    o["lL"].location = (3.95, 1.55, 2.95) if salon else (0, 2.2, 5.2); o["lL"].data.energy = (70 * s["chaud"]) if salon else 34
    c = s["B"] and s["B"].get("tel"); e = o["lE"]; e.hide_render = not s["ecran"]
    if c: q = M @ Vector((c[0], c[1] + .12, c[2] + .1)); h = B.headM @ Vector((0, -.5, .55)); e.matrix_basis = Matrix.Translation(q) @ (h - q).to_track_quat("-Z", "Y").to_matrix().to_4x4(); e.data.energy = 26 * s["ecran"]
    elif s.get("torche"): e.hide_render = False; q = Vector((-2.3, -2.6, 4.6)); e.matrix_basis = Matrix.Translation(q) @ (Vector((-3.35, 3.2, .8)) - q).to_track_quat("-Z", "Y").to_matrix().to_4x4(); e.data.energy = 230
    elif g: e.matrix_basis = Matrix.Translation((0, -3.2, 6.6)) @ Vector((0, 3.2, -2.2)).to_track_quat("-Z", "Y").to_matrix().to_4x4(); e.data.energy = 14
    p = s["B"]["root"] if s["B"] else (0, 0); q = o["lC"]; q.hide_render = bool(s["dehors"]); q.matrix_basis = Matrix.Translation((p[0] - 4.2, p[1] + 2.0, 6.6)) @ Vector((4.2, -2.0, -2.6)).to_track_quat("-Z", "Y").to_matrix().to_4x4(); q.data.energy = 120 if nuit else 40
    q = o["lF"]; q.hide_render = bool(s["dehors"]); q.matrix_basis = Matrix.Translation((-3.5, -10, 6.5)) @ Vector((3.5, 10, -3)).to_track_quat("-Z", "Y").to_matrix().to_4x4(); q.data.energy = 340 if nuit else 300; q.data.color = F.lin("#8fb0ea" if nuit else "#ffd9a8")[:3]


def surcouche(a, t):
    """Textes nets posés au montage : heure, messages reçus, cartes de vote ; zone sûre 90-990 × 420-1320."""
    import bpy  # noqa: F401 (fournit mathutils)
    import skia
    import tribunal3d_formes as T
    import ville3d_formes as F
    a = a.copy(); r = t * G; c = skia.Surface(a).getCanvas(); P = F.pen; I = clamp
    def boite(x, y, w, h, col, k=1.0, ray=44, bord=None):
        q = skia.Rect.MakeXYWH(x, y, w, h); o = P("#000000", .45 * k); o.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, 14)); c.drawRoundRect(q.makeOffset(0, 10), ray, ray, o); c.drawRoundRect(q, ray, ray, P(col, k))
        if bord: c.drawRoundRect(q, ray, ray, P(bord, k, 7))
    def ligne(s, x, y, z, col, k=1.0, centre=True): f = T.fredoka(z); w = f.measureText(s); c.drawTextBlob(skia.TextBlob(s, f), x - w / 2 if centre else x, y, P(col, k))
    def pop(k): k = I(k); return .7 + .3 * (1 + 2.7 * (k - 1) ** 3 + 1.7 * (k - 1) ** 2)
    fig = state(t).get("fige", 0)
    if fig:      # bords assombris autour du vote
        sh = skia.GradientShader.MakeRadial((540, 900), 1150, [skia.Color(0, 0, 0, 0), skia.Color(4, 8, 22, int(190 * fig))], [.42, 1]); q = skia.Paint(Shader=sh); c.drawRect(skia.Rect.MakeWH(1080, 1920), q)
    if r < 4.02: k = I(r / .12 + .3); boite(400, 440, 280, 118, "#0f1628", .90, 36, "#ffd54f"); ligne("23h14", 540, 522, 76, "#ffd54f")
    for h, fin, txt, moi, y in SMS:
        if h <= r < fin:
            k = (r - h) / .14; z = pop(k); f = T.fredoka(62); w = f.measureText(txt) + 90; x = 990 - w if moi else 90; c.save(); c.translate(990 if moi else 90, y + 75); c.scale(z, z); c.translate(-(990 if moi else 90), -(y + 75))
            if not moi and not any(q[3] == 0 and q[0] < h and r < q[1] for q in SMS): ligne("Numéro inconnu", 104, y - 20, 42, "#c9d6f2", .95, False)
            boite(x, y, w, 138, "#2fbf5b" if moi else "#24304d", .97, 50, None if moi else "#5d76ad"); ligne(txt, x + 45, y + 90, 62, "#ffffff", 1, False); c.restore()
    if r >= 46.60: k = I((r - 46.60) / .15); ligne("ÉP. 1/3", 540, 478, 48, "#c9d6f2", k); q = P("#0f1628", k, 14); f = T.fredoka(68); s = "À TOI DE JOUER"; w = f.measureText(s); b = skia.TextBlob(s, f); c.drawTextBlob(b, 540 - w / 2, 556, q); c.drawTextBlob(b, 540 - w / 2, 556, P("#ffffff", k))
    for h, x, L, l1, l2, col in ((VOTE, 90, "A", "MONTER", "À L'ÉTAGE", "#e2453f"), (49.95, 650, "B", "FILER", "AU MOULIN", "#2f7be0")):
        if r >= h:
            z = pop((r - h) / .16) * (1 + .035 * math.sin(8 * (r - 52)) * (r > 52)); c.save(); c.translate(x + 170, 790 - 15); c.scale(z, z); c.translate(-170, -165); boite(0, 0, 340, 330, "#111a30", .93, 48, col); c.drawCircle(170, 108, 74, P(col)); ligne(L, 170, 145, 108, "#ffffff"); ligne(l1, 170, 240, 52, "#ffffff"); ligne(l2, 170, 296, 52, "#ffffff"); c.restore()
    if r >= 53.20:
        z = pop((r - 53.2) / .14); f = T.fredoka(74); s = "A ou B en commentaire !"; w = f.measureText(s); b = skia.TextBlob(s, f); c.save(); c.translate(540, 1284); c.scale(z, z); c.drawTextBlob(b, -w / 2, 26, P("#15131a", 1, 18)); c.drawTextBlob(b, -w / 2, 26, P("#ffd54f")); c.restore()
    return a


MOTS = [m for m in MOTS if m[1] * G < 53.2]; SILENCES.append((53.2 / G, TOTAL / FPS))
V.__dict__.update(TOTAL=TOTAL, MOTS=MOTS, SILENCES=SILENCES, GRAND={"23h14": 1.25, "personne": 1.2, "A": 1.5, "B": 1.5, "craqué": 1.25}, state=state, apply=apply, build=build, flou=surcouche)


def photo():
    import bpy
    from PIL import Image
    o = build(); r = bpy.context.scene.render; r.resolution_x, r.resolution_y = 810, 1020; bpy.context.scene.cycles.samples = 40; apply(o, 0, True); import ville3d_formes as F; F.cube(1.75, .05, 1.60, F.mat("#e02f33", .5), FXB, 2.02, 2.05, r=.02); r.filepath = PHOTO + ".png"; bpy.ops.render.render(write_still=True)
    Image.open(PHOTO + ".png").convert("RGB").save(PHOTO, quality=88); os.remove(PHOTO + ".png")


if __name__ == "__main__":
    photo() if sys.argv[1] == "photo" else V.main()
