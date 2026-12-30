"""
Sketch 3D « Le tribunal du retard » : 37,6 secondes verticales qui bouclent, dans le style de « Dans cette ville » (ville3d.py).

  python3 Tools/Trailer/tribunal3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-1127 ou 0-1127/2:1>
  python3 Tools/Trailer/tribunal3d.py montage <dossier> <son.wav> <sortie.mp4>
Son : tribunal_son.py. Accessoires et figurants : tribunal3d_formes.py.
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ville3d as V
from ville3d import FPS, clamp, kick, lerp, ronds, smooth, spring, wob

TOTAL = 1128
# Voix : prise, bornes dans le fichier, instant à l'image, accélération
VOIX = [("v1", .10, 1.05, .10, 1.12), ("v1", 1.39, 2.69, 1.15, 1.12), ("v1", 2.96, 4.32, 2.45, 1.12), ("v2", .02, 1.00, 3.92, 1.12), ("v2", 1.08, 5.21, 4.95, 1.12), ("v2", 5.37, 6.58, 8.80, 1.05),
        ("v3", .00, .73, 10.30, 1.08), ("v3", .82, 3.52, 11.05, 1.14), ("v3", 3.71, 5.30, 13.52, 1.12), ("v3", 5.48, 7.15, 15.05, 1.12), ("v4", .08, 2.89, 17.00, 1.12), ("v4", 3.02, 4.12, 19.62, 1.12), ("v4", 4.25, 6.61, 20.72, 1.12), ("v4", 6.80, 7.60, 23.20, 1.0),
        ("v5", .07, 1.29, 24.35, 1.08), ("v5", 1.57, 2.56, 25.62, 1.08), ("v5", 2.63, 4.48, 26.75, 1.12), ("v5", 4.84, 6.40, 28.60, 1.10), ("v6", .04, 1.70, 30.75, 1.12), ("v6", 1.83, 3.75, 32.55, 1.14), ("v6", 4.13, 6.15, 34.45, 1.10), ("v6", 6.66, 7.04, 37.15, 1.0)]
# Mots : prise, instant dans le fichier ; « * » : en jaune
DITS = {"v1": "dans .11 cette .33 ville .55 mentir 1.40 sur 1.80 ton 1.97 retard* 2.11 t'envoie 2.97 direct 3.30 au 3.62 tribunal* 3.80",
        "v2": "20h12* .04 Basile 1.10 n'a 1.54 qu'une 1.74 chaussure 1.98 il 2.57 a 2.72 même 2.84 pas 3.06 fini 3.28 ses 3.52 dents 3.74 et 4.22 il 4.32 ose 4.50 envoyer 4.72 t'inquiète* 5.39 j'suis* 5.98 en* 6.14 bas* 6.28",
        "v3": "grosse .02 erreur* .34 en .90 trois 1.08 secondes 1.30 la 1.83 brigade* 1.98 du* 2.24 retard* 2.38 encercle 2.72 la 3.20 rue 3.34 gyrophare 3.78 sur 4.26 la 4.40 tête 4.52 menottes* 4.92 direction 5.50 le 6.00 tribunal* 6.16 du 6.60 village 6.74",
        "v4": "la .10 juge* .30 sort .56 les .72 preuves .84 à 1.46 20h12* 1.58 j'arrive* 2.44 à 3.12 20h29* 3.28 toujours 4.27 au* 4.58 feu* 4.70 rouge* 4.84 il 5.48 tente 5.62 une 5.82 excuse 6.00 zéro* 6.82 pitié* 7.18",
        "v5": "verdict* .10 immédiat* .66 trois* 1.60 kebabs* 1.84 d'amende* 2.12 et 2.68 sprint 2.84 obligatoire 3.24 jusqu'au 3.80 rendez-vous 4.08 tout 4.86 le 5.02 quartier 5.14 le 5.50 juge 5.64 du 5.86 regard 5.98",
        "v6": "il .06 arrive .20 enfin .44 en 1.06 nage 1.28 pour 2.12 lire 2.24 un 2.52 seul 2.64 message 2.84 de 3.14 ses 3.30 potes 3.44 pardon* 4.15 on* 4.72 sort* 4.86 juste* 5.02 de* 5.18 la* 5.28 douche* 5.42 j'suis* 5.74 en* 5.90 bas* 6.00 et 6.68"}
MOTS, SILENCES = [], []
for i, (f, a, b, at, k) in enumerate(VOIX):
    w = DITS[f].split()
    for m, q in zip(w[::2], w[1::2]):
        if a - .02 <= float(q) < b:
            MOTS.append((m.strip("*"), round(at + (float(q) - a) / k, 3)))
            if m.endswith("*"): V.JAUNE.add(MOTS[-1][1])
    end = at + (b - a) / k; nxt = VOIX[i + 1][3] if i + 1 < len(VOIX) else TOTAL / FPS
    if nxt - end > .16: SILENCES.append((round(end, 3), nxt))
CUTS = [0, 2.42, 3.80, 4.93, 6.27, 7.62, 10.20, 11.02, 13.45, 14.32, 15.02, 16.70, 18.28, 19.58, 20.68, 21.78, 23.10, 24.08, 25.56, 26.68, 27.42, 28.52, 30.30, 32.30, 34.38, 35.70, 36.66, 37.60]
G1, G2, CLONG, BUZZ, SKID = 16.86, 24.24, 27.00, 32.36, 30.62       # marteau, verdict, réveil-boulet, vibreur, arrêt
KEB = (25.68, 25.94, 26.20)


def corps(x=0, y=0, yaw=0, hip=1.88, **k):
    """Pose debout ; mains le long du corps si rien n'est dit."""
    p = dict(root=(x, y), yaw=yaw, hip=hip, beam=9, tilt=0, bend=0, blocks={}, head=(0, 0, 0), face={}, hands=[(-1.56, -.12, hip - .28), (1.56, -.12, hip - .28)]); p.update(k); return p


def course(t, x, y, yaw, f=3.4, amp=.85, **k):
    """Course de dessin animé."""
    ph = 6.283 * f * t; s, c = math.sin(ph), math.cos(ph); hip = 1.78 + .16 * abs(c)
    p = corps(x, y, yaw, hip, feet=((-.52, amp * s), (.52, -amp * s)), lift=(.55 * max(0, c), .55 * max(0, -c)), toe=(26 * max(0, c) - 14 * max(0, -s), 26 * max(0, -c) - 14 * max(0, s)), lean=.05 * s, squash=.12 * math.cos(2 * ph),
              hands=[(-1.35, -.35 + 1.15 * s, hip + .9 + .5 * s), (1.35, -.35 - 1.15 * s, hip + .9 - .5 * s)], head=(-4 + 3 * c, 0, 4 * s)); p.update(k); return p


def bras_croises(t, x, y, yaw, i=0, **k):
    hip = 1.88 + .015 * math.sin(t * 3 + i); p = corps(x, y, yaw, hip, hands=[(.52, -.98, hip + 1.18), (-.50, -1.12, hip + .98)], head=(4, 13 * math.sin(t * 7.5 + i), 0), face=dict(eyes="oval", top=.36, slant=.5, brow=1.0, browUp=-3, mouth="plate")); p.update(k); return p


def agent(t, i, x, y, yaw, **k):
    p = corps(x, y, yaw, 1.88, face=dict(eyes="oval", top=.30, slant=.9, brow=1.2, browUp=-3, mouth="plate" if i else "dents")); p.update(k); return p


def juge(t, **k):
    """Léa derrière son pupitre (le sol est relevé de 1,35)."""
    p = corps(0, 1.75, 0, 1.88, up=1.35, noeud=.36, face=dict(eyes="oval", top=.30, slant=.8, brow=1.2, browUp=-2, mouth="coin"), hands=[(-1.35, -1.1, 2.35), (1.35, -1.1, 2.35)]); p.update(k); return p


def coup(t, h, haut=2.1):
    """Hauteur du marteau autour du choc h : 1 = levé, 0 = posé."""
    if t < h: return 1 - clamp((t - h + .13) / .13) ** 2.2
    return .34 * math.sin(math.pi * clamp((t - h) / .20)) * (t - h < .20)


def chute(t, h, z, d=.34, reb=.32):
    """Chute libre qui touche le sol à l'instant h, avec un petit rebond : (hauteur, écrasement)."""
    if t < h: k = clamp((h - t) / d); return z * k * k * (1 if t > h - d else 1), 0
    q = t - h; return reb * max(0, math.sin(math.pi * clamp(q / .26))) + .10 * max(0, math.sin(math.pi * clamp((q - .26) / .16))), math.exp(-11 * q) * math.cos(24 * q)


def sueur(t, e=1.0, n=4): return V.gouttes(t, e)[:n]


X0, X1 = -10.5, 6.5     # sprint


def sprint(t): return lerp(X0, X1, clamp((t - 27.30) / (30.30 - 27.30)))


def state(t):
    n = max(i for i, c in enumerate(CUTS[:-1]) if t >= c - 1e-6); u = (t - CUTS[n]) / (CUTS[n + 1] - CUTS[n]); a = t - CUTS[n]
    s = dict(shot=n, warm=0, dust=[], souffle=[], star=[], mini=None, old=None, fstop=5, B=None, L=None, A1=None, A2=None, M=None, P=None, sockless=False, obj={}, menottes=False, gyro=0, zoom=0); sh = [0, 0, 0]; O = s["obj"]
    def cam(p, q, lens=34, roll=0, f=5): s["cam"] = (p, q, lens, roll); s["fstop"] = f
    nue = n >= 2 and n != 26        # une basket, une chaussette
    if n == 0 or n == 26:
        back = t - 37.42; reel = t; t0 = t - TOTAL / FPS if n else t; s["ts"] = t0; t = t0; k = clamp(t / 3.8, -.2, 1); z = lerp(1, .86, k); amp = lerp(.018, .008, smooth(.2, .7, t))
        f = dict(mouth="plate", top=.40 if t < 1.0 else .47, low=.16, slant=1.0, brow=1.35, browUp=-5 if t < 1.0 or t > 1.2 else -3, look=(0, 0))
        if n and back < -.30: f = dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0))
        elif n and back < -.18: f = dict(eyes="clos", mouth="plate", brow=.6, browUp=-3)
        q = smooth(.15, 3.4, t); hip = 1.9
        s["B"] = corps(-.42, 0, 0, hip, head=(-4, 0, 1.2 * math.sin(t * 1.7)), face=f, drops=[(-.47 - .03 * math.sin(q * 3), -.69, lerp(.90, .22, q), .19, 0)], hands=[(-1.52, -.1, 1.6), (.95, -1.20, 2.62 + .02 * math.sin(t * 2.5))])
        s["menottes"] = True; ti = 6.283 * .71; O["reveil"] = [(.86, -.42, 4.52 + .012 * abs(math.sin(t * ti)), 0, 5 + 1.8 * math.sin(t * ti * 2), -12, .54)]; s["chaine"] = [("B", 1, .86), (1.10, -.72, 4.05)]
        s["warm"] = smooth(36.70, 37.10, reel) if n else 1; zz = 1 + (.55 * (1 - smooth(36.66, 36.92, reel)) if n else 0); s["zoom"] = 1 - clamp((reel - 36.66) / .16) if n else 0; s["motes"] = True
        cam((-.20, -5.65 * z * zz, 3.45), (0, 0, 4.28 - .10 * (zz - 1)), 40, 1.6 * k, 2.2); sh = [amp * wob(t, 6, 1), 0, amp * wob(t, 7, 4)]
        s["portrait"] = 1
    elif n == 1:      # plan large au couchant : le tribunal derrière lui
        s["warm"] = 1; s["B"] = corps(-1.75, -4.6, 12, 1.86, face=dict(mouth="vague", eyes="grand", pr=4.6, look=(round(4 * math.sin(a * 9)), 0), brow=-.6, browUp=4), head=(-2, 10 * math.sin(a * 5), 0), hands=[(-.62, -1.0, 2.5), (.62, -1.0, 2.5)]); s["menottes"] = True; s["chaine"] = [("B", 0, .86), ("B", 1, .86)]
        s["L"] = juge(t, face=dict(eyes="oval", top=.34, slant=1.0, brow=1.4, browUp=-3, mouth="coin")); s["L"]["root"] = (2.0, 2.4); O["pupitre"] = [(2.0, .65, 0)]; s["perruque"] = True; h = 3.0; g = coup(t, h); s["maillet"] = g; s["L"]["hands"][0] = (-1.75, -1.35, 2.50 + 2.0 * g)
        s["A1"] = agent(t, 0, -4.4, .8, 16); s["A2"] = agent(t, 1, 4.1, -2.6, -20); s["gyro"] = 1; sh[2] = .06 * kick(t - h, 8, 7)
        cam((lerp(-1.0, -.4, u), lerp(-16.2, -14.8, u), 2.2), (.25, 0, 4.75), 34, -2)
    elif n in (2, 3, 4, 5):      # devant sa porte, 20 h 12
        O["maison"] = [(0, 0, 0)]; tel = n == 5; br = math.sin(t * 6.283 * 4.2) * (0 if t > 9.0 else 1)
        f = dict(eyes="oval", mouth="fige", brow=.3, browUp=2, top=.10)
        if n == 2: f = dict(eyes="oval" if a > .25 else "clos", mouth="fige", brow=0, browUp=4)
        if n == 4: f = dict(eyes="joie" if (t * 2.1) % 1 < .5 else "clos", mouth="fige", brow=-.2, browUp=3, blush=.3)
        if tel: f = dict(eyes="oval", mouth="fige", top=.32, slant=.5, brow=.5, browUp=2, browAsym=5, look=(-3.4, 3))
        if tel and t > 9.28: f = dict(eyes="oval", mouth="fige", top=.26, slant=.4, brow=.4, browUp=3, browAsym=6, look=(0, 0), wink=0 if 9.42 < t < 9.95 else None)
        tap = .10 * abs(math.sin(t * 17)) if tel and 7.75 < t < 8.70 else 0; hip = 1.86 + .02 * math.sin(t * 6)
        s["B"] = corps(0, -.2, 0, hip, face=f, head=(6 if tel and t < 9.25 else -3, -14 * (tel and t < 9.25) + 6 * (tel and t >= 9.25), 3 * br if n != 5 else 4), lean=.05 * math.sin(t * 5), hands=[(-1.02, -1.35, hip + 1.42 + tap) if tel else (-.98, -1.62, hip + 2.02 + .03 * br), (1.24, -.42, hip + .55)],
                       lift=(.12 * abs(math.sin(t * 9)) if n == 3 else 0, 0), toe=(-16 * abs(math.sin(t * 9)) if n == 3 else 0, 0))
        O["brosse"] = [("tete", -.02 + .05 * br, -.60, .29, 0, 9, -128 if not tel else -48)]; O["basket"] = [(1.34, -.50, hip + .62, 8, 84, 72, .92)]
        s["souffle"] = [("tete", .12 * x + .02 * br, -.70, .30 + .05 * z_, r) for x, z_, r in ((-1.0, .4, .055), (-.2, -1.6, .07), (1.0, -.9, .06), (1.8, .3, .045))] if n in (4, 5) else []
        if tel:
            O["telA" if t < 8.78 else "telB"] = [(-1.10, -1.86, hip + 1.86 + tap, 14, 0, -12, .92)]; k = spring(t - 8.80, 2.6, 8)
            if t > 8.80: O["bulleB"] = [(-.10, -2.0, 6.95 + .04 * math.sin(t * 5), 0, -4 + 1.5 * math.sin(t * 4), 0, .86 * k)]
            if 9.42 < t < 9.95: q = (t - 9.42) / .53; s["star"] = [(-.62, -1.2, 5.0, .55 * math.sin(math.pi * q) ** .6, 90 * q)]
        if n == 2: cam((lerp(3.2, .6, smooth(0, .75, u)), lerp(-10.6, -9.6, u), 3.0), (0, 0, 3.35), 34, 0, 4)
        elif n == 3: cam((lerp(-1.7, -1.2, u), -4.3, .95), (-.15, 0, .86), 34, -3, 2.4); sh = [0, 0, .01 * wob(t, 6)]
        elif n == 4: cam((.45, lerp(-5.6, -5.0, u), 4.4), (.05, 0, 4.42), 34, 3, 2.6)
        else: k = smooth(8.75, 9.1, t); cam((lerp(-.9, -.35, k), lerp(-8.6, -9.4, k), 3.9), (-.15, 0, lerp(4.0, 4.62, k)), 34, lerp(2, -1.5, k), 3.2)
    elif n == 6:      # grosse erreur
        O["maison"] = [(0, 0, 0)]; k = clamp((a - .16) / .75); s["gyro"] = 1; s["rouge"] = 1; f = dict(eyes="oval", mouth="fige", top=.26, slant=.4, brow=.4, browUp=3) if a < .10 else dict(eyes="grand", pr=round(lerp(5.5, 3.0, clamp((a - .1) * 4)), 1), mouth="cri" if a > .42 else "oh", brow=-1, browUp=round(4 + 4 * clamp((a - .1) * 5)), look=(round(5 * math.sin(a * 16)), 0))
        s["B"] = corps(0, -.2, 0, 1.86, face=f, head=(-7 * smooth(.1, .25, a), 9 * math.sin(a * 11) * (a > .2), 0), squash=.8 * kick(a - .1, 8, 3), hands=[(-1.45, -1.0, 3.3), (1.45, -1.0, 3.3)])
        O["brosse"] = [("tete", -.02, -.60, .29, 0, 9, -48)] if a < .16 else [(.15 + .35 * k, -1.7, 4.15 + 4.6 * k - 3.2 * k * k, 20, 620 * k, -20)]
        cam((.2, lerp(-6.4, -5.0, smooth(0, .3, u)), 4.0), (0, 0, 4.5), 34, 4 * math.sin(a * 5), 3); sh = [.05 * wob(t, 9, 1), 0, .05 * wob(t, 10, 5) + .10 * kick(a - .02, 9, 7)]
    elif n == 7:      # la brigade encercle
        s["gyro"] = 1; s["B"] = corps(0, 0, 0, 1.80, face=dict(eyes="grand", pr=3.4, mouth="vague" if t > 11.9 else "oh", brow=-1, browUp=7, look=(round(5 * math.sin(t * 8)), 0), blush=.4), head=(0, 26 * math.sin(t * 8), 0), lean=.05 * wob(t, 6), drops=sueur(t, .8), hands=[(-1.35, -.9, 3.5 + .05 * wob(t, 8)), (1.35, -.9, 3.5 + .05 * wob(t, 8, 2))])
        for i, (key, q, h) in enumerate((("A1", -1, 11.42), ("A2", 1, 11.62))):
            k = clamp((t - h + .42) / .42); x = q * lerp(9.5, 2.95, k); up = 2.3 * math.sin(math.pi * k) if k < 1 else 0; b_ = kick(t - h, 7, 2.6); arm = smooth(h + .1, h + .3, t)
            s[key] = agent(t, i, x, -.5, -q * 34, up=up, hip=1.86 - .42 * b_ if k >= 1 else 1.95, squash=.5 * b_, lift=(.4 * (k < 1), .7 * (k < 1)), head=(2, 0, -q * 5 * math.sin(t * 6)))
            hp = s[key]["hip"]; ha = [(-1.5, -.3, hp - .1), (1.5, -.3, hp - .1)]; j = 1 if q < 0 else 0; ha[j] = (lerp(1.5, 1.1, arm) * (1 if j else -1), lerp(-.3, -1.75, arm), lerp(hp - .1, hp + 1.35, arm)); s[key]["hands"] = ha if k >= 1 else [(-1.7, -.2, hp + 2.4), (1.7, -.2, hp + 2.4)]
            ronds(s, t, x, -.4, h, 1.1); sh[2] += .10 * kick(t - h, 8, 7)
        k = smooth(11.6, 13.4, t); an = lerp(-.32, .34, k); cam((14.4 * math.sin(an), -14.4 * math.cos(an), 2.6), (0, 0, 3.3), 34, 3 * math.sin(an * 3))
    elif n == 8:
        s["gyro"] = 1; s["A1"] = agent(t, 0, 0, 0, 0, face=dict(eyes="oval", top=.36, slant=1.0, brow=1.4, browUp=-4 + round(3 * abs(math.sin(a * 8))), mouth="plate", look=(0, 0)), head=(3, 0, 4 * math.sin(a * 9)), hands=[(-1.5, -.3, 1.7), (1.5, -.3, 1.7)]); s["A2"] = agent(t, 1, 3.6, 2.4, -12)
        cam((lerp(-.9, -.4, u), lerp(-6.4, -5.6, u), 4.1), (.1, 0, 5.05), 34, -4, 2.6)
    elif n == 9:      # clac
        h = 14.62; k = clamp((h - t) / .16); s["menottes"] = t > h - .02; s["gyro"] = 1; j = .10 * kick(t - h, 9, 6)
        s["B"] = corps(0, 0, 0, 1.86, face=dict(eyes="grand", pr=3, mouth="oh", brow=-1, browUp=7, look=(0, 7)), head=(16, 0, 0), hands=[(-.62, -1.5, 2.9 - j), (.62, -1.5, 2.9 - j)])
        if t > h - .02: s["chaine"] = [("B", 0, .86), ("B", 1, .86)]; O["maillonG"] = []
        else: O["anneaux"] = [(q * (.95 + 1.9 * clamp((h - t) / .26)), -1.5, 3.0 + 1.3 * clamp((h - t) / .26), 62, q * 20, 0, .92) for q in (-1, 1)]
        if t > h: q = (t - h) / .3; s["star"] = [(x, -2.2, z, .5 * math.sin(math.pi * clamp(q)) ** .6, 80 * q) for x, z in ((-1.15, 3.5), (1.2, 3.35), (0, 2.3))]
        cam((.5, lerp(-5.7, -5.2, u), 4.6), (0, -.9, 3.05), 34, 4, 2.6); sh = [0, 0, .16 * kick(t - h, 9, 7)]
    elif n == 10:     # embarqué au pas de course
        s["gyro"] = 1; x = lerp(-7.5, 7.0, u); f = 3.1; ph = 6.283 * f * t
        s["A1"] = course(t, x + 2.55, -.6, 62, f, face=dict(eyes="oval", top=.28, slant=1, brow=1.3, browUp=-3, mouth="dents")); s["A2"] = course(t + .13, x - 2.55, .5, 62, f, face=dict(eyes="oval", top=.28, slant=1, brow=1.3, browUp=-3, mouth="plate"))
        s["A1"]["hands"][0] = (-1.7, .9, 3.3); s["A2"]["hands"][1] = (1.0, -1.7, 3.3); hip = 2.0 + .10 * math.sin(ph * 2)
        s["B"] = corps(x, 0, 48, hip + .12, up=.30 + .08 * math.sin(2 * ph), feet=((-.5, .3 + .5 * math.sin(ph * 1.6)), (.5, .3 - .5 * math.sin(ph * 1.6))), lift=(.15 + .3 * max(0, math.cos(ph * 1.6)), .15 + .3 * max(0, -math.cos(ph * 1.6))), toe=(25, 25), head=(-4, -34 + 5 * math.sin(ph), 5 * math.sin(ph)),
                       face=dict(eyes="grand", pr=3.4, mouth="cri", brow=-1, browUp=7, look=(-3, 0), blush=.5), drops=sueur(t), hands=[(-.62, -1.35, hip + .9), (.62, -1.35, hip + .9)]); s["menottes"] = True; s["chaine"] = [("B", 0, .86), ("B", 1, .86)]
        for i in range(12): h = CUTS[10] - .3 + i / (2 * f); ronds(s, t, lerp(-7.5, 7.0, (h - CUTS[10]) / 1.68) + (2.2 if i % 2 else -2.4), -.3, h, .6)
        cam((x + .9, -13.6, 2.3), (x + .45, 0, 3.5), 34, 2 * math.sin(ph / 2)); sh = [.05 * wob(t, 5, 1), 0, .07 * math.sin(2 * ph)]
    elif n in (11, 12, 14, 16, 17, 18):      # la juge
        O["pupitre"] = [(0, 0, 0)]; s["perruque"] = True; h = G1 if n < 17 else G2; g = coup(t, h); L = s["L"] = juge(t); hp = 1.88
        L["face"] = dict(eyes="oval", top=.26, slant=.8, brow=1.2, browUp=-2, mouth="dents" if n in (11, 17) and t < h + .3 else "coin")
        if n in (11, 17): s["maillet"] = g; L["hands"][0] = (-1.72, -1.25, 2.52 + 2.1 * g); L["squash"] = .5 * kick(t - h, 7, 3); L["head"] = (-8 * g + 7 * math.exp(-7 * max(0, t - h)) * (t > h), 0, 3 * kick(t - h, 5, 3)); sh[2] = .22 * kick(t - h, 8, 7); sh[0] = .08 * kick(t - h, 8, 5)
        if n in (11, 17) and t > h: ronds(s, t, -1.7, .3, h, .5); s["dust"] = [(x, y, z + 3.4, r * .8) for x, y, z, r in s["dust"]]
        if n in (12, 14):
            up = clamp((t - 18.30) / .13) ** 2 if n == 12 else 1; L["hands"][1] = (1.55, -1.45, 2.3 + .5 * up); O["pancarte1" if n == 12 else "pancarte2"] = [(1.28, -.35, 3.35 + 4.5 * max(0, 1 - up), -5, 2 + 1.5 * math.sin(t * 5), -4, .80 + (.07 * math.exp(-8 * a) if n == 14 else 0))]
            L["root"] = (-1.45, 1.55); L["face"] = dict(eyes="oval", top=.24, slant=.6, brow=.9, browUp=0, browAsym=5, mouth="sourire", look=(3, 2)); L["head"] = (0, 12, 5)
        if n == 11: cam((lerp(-1.6, -.9, u), lerp(-11.4, -9.8, smooth(0, 1, u)), 3.7), (0, 0, 4.85), 34, -2, 3.4)
        elif n == 12: cam((lerp(.5, .3, u), lerp(-10.6, -9.7, u), 4.6), (.1, 0, 5.05), 34, 1.5, 3.6)
        elif n == 14: cam((.75, lerp(-9.2, -8.5, u), 4.9), (.42, 0, 4.95), 34, -3, 3.6); sh[2] = .10 * kick(a, 8, 7)
        elif n == 16:
            L["root"] = (0, 1.2); L["face"] = dict(eyes="oval", top=.42, low=.10, slant=.1, brow=.6, browUp=-3, mouth="plate", look=(0, 0)); L["head"] = (3, 0, 0); O.pop("pupitre"); O["pupitre"] = [(0, -.4, 0)]; z = smooth(0, 1, u); cam((0, lerp(-5.6, -3.7, z), 5.75), (0, 0, 5.72), 36, 0, 2.6)
        elif n == 17: k = smooth(G2 - .02, G2 + .10, t); cam((lerp(-2.3, -1.2, k), lerp(-5.4, -10.2, k), lerp(3.9, 3.9, k)), (lerp(-1.65, -.1, k), .3, lerp(4.1, 4.8, k)), 34, -4 * k, 3.2)
        else:
            L["face"] = dict(eyes="joie" if t > 26.25 else "oval", top=0, brow=.5, browUp=3, mouth="sourire", look=(0, 5)); L["head"] = (7, 0, 5 * math.sin(t * 6)); L["hands"] = [(-2.0, -.5, 2.2), (2.0, -.5, 2.2)]; O["kebab"] = []
            for i, q in enumerate(KEB):
                z, e = chute(t, q, 5.5); O["kebab"].append(((i - 1) * 1.55, -.05, 3.32 + z, 0, (i - 1) * 7 * math.exp(-4 * max(0, t - q)), 20 * i, (.86 * (1 + .22 * e), .86 * (1 + .22 * e), .86 * (1 - .22 * e)))) if t > q - .34 else None; sh[2] += .07 * kick(t - q, 9, 7)
            cam((lerp(.6, .2, u), lerp(-9.4, -8.6, u), 6.3), (0, 0, 4.95), 34, 2, 4)
    elif n in (13, 15):      # l'accusé
        O["box"] = [(0, -.9, 0)]; s["menottes"] = True; s["chaine"] = [("B", 0, .86), ("B", 1, .86)]; s["A2"] = agent(t, 1, 3.5, 2.6, -10, head=(3, 12 * math.sin(t * 5), 0)); s["A1"] = agent(t, 0, -3.5, 2.6, 10, head=(3, -12 * math.sin(t * 5), 0)); s["gyro"] = 1; hip = 1.86 + .02 * wob(t, 6)
        s["B"] = corps(0, .1, 0, hip, drops=sueur(t), lean=.03 * wob(t, 5), hands=[(-.62, -1.05, hip + .92), (.62, -1.05, hip + .92)])
        if n == 13: s["B"].update(face=dict(eyes="grand", pr=3.6, mouth="vague", brow=-1.1, browUp=round(6 + wob(t, 7)), look=(5 if a < .5 else -5, -2), blush=.6), head=(-3, 12 if a < .5 else -12, 3 * wob(t, 4)))
        else:
            k = spring(a - .10, 2.2, 6) * (1 - smooth(22.75, 22.95, t)); s["B"].update(face=dict(eyes="oval" if t < 22.85 else "grand", pr=3.2, mouth="fige", brow=-1.1, browUp=6, look=(0, 0), blush=.8, j=round(1.5 * wob(t, 9)) if t < 22.85 else 0), head=(-2, 0, 9 * k), hip=hip + .10 * k, hands=[(-.66 - .25 * k, -1.15, hip + .92 + .75 * k), (.66 + .25 * k, -1.15, hip + .92 + .75 * k)])
        cam((lerp(-.6, -.3, u), lerp(-8.4, -7.5, u), 3.4), (0, 0, 3.95), 34, 2 if n == 13 else -2, 3.2)
    elif n == 19:     # le réveil-boulet tombe du ciel
        z, e = chute(t, CLONG, 9.0, .32, .55); s["B"] = corps(-.6, 0, 14, 1.86 - .20 * kick(t - CLONG, 7, 2.6), up=.55 * math.sin(math.pi * clamp((t - CLONG) / .30)), face=dict(eyes="grand", pr=5 if t < CLONG else 3, mouth="oh" if t < CLONG else "cri", brow=-.8, browUp=6, look=(3, 7 if t > CLONG else -8)), head=(-14 if t < CLONG else 14, 14, 0), hands=[(-1.6, -.3, 3.0 + .9 * (t > CLONG)), (1.6, -.3, 3.0 + .9 * (t > CLONG))])
        O["reveil"] = [(2.35, -.6, 1.28 + z, 0, 14 * kick(t - CLONG, 4, 3), -14, (1.05 + .16 * e, 1.05 + .16 * e, 1.05 - .16 * e))]; s["chaine"] = [("cheville", ), (2.35 - .9, -.7, .75 + .7 * z)] if t > CLONG - .04 else None; ronds(s, t, 2.35, -.6, CLONG, .8); sh[2] = .20 * kick(t - CLONG, 7, 7)
        cam((.8, lerp(-11.8, -11.0, u), 1.7), (.75, 0, 3.0), 34, -3)
    elif n in (20, 21, 22):   # sprint puis dérapage
        x = sprint(t); f = 3.7; ph = 6.283 * f * t; arret = n == 22
        if not arret:
            w = 9.5 * t; s["B"] = course(t, x, 0, 66, f, 1.0, face=dict(eyes="grand" if n == 21 else "serre", pr=3.6, mouth="cri", brow=-.6, browUp=5, look=(3, 0), blush=1.0), drops=sueur(t)); hp = s["B"]["hip"]
            s["B"]["hands"] = [(-1.7, -.2 + .9 * math.cos(w * 2), hp + 1.9 + .8 * math.sin(w * 2)), (1.7, -.2 - .9 * math.cos(w * 2), hp + 1.9 - .8 * math.sin(w * 2))]; b = abs(math.sin(t * 6.283 * 1.9)); O["reveil"] = [(x - 4.1, .1, 1.12 + .75 * b, 0, -(x * 40) % 360, -12, .98)]; s["chaine"] = [("cheville", ), (x - 3.2, 0, 1.0 + .7 * b)]
            for i in range(24): h = 27.36 + i / (2 * f); ronds(s, t, sprint(h) - .3, 0, h, .62)
            for i in range(12): h = 27.37 + (i + .0) / 3.8; ronds(s, t, sprint(h) - 4.1, 0, h, .8)
        if n == 20: cam((x + 1.6, -12.8, 1.7), (x - .9, 0, 3.0), 34, -3); sh = [.06 * wob(t, 5, 1), 0, .07 * math.sin(ph)]; s["filets"] = x
        elif n == 21:
            for i, (key, vx) in enumerate((("M", -1.6), ("P", 2.2))): s[key] = bras_croises(t, vx, 3.3, 0, i)
            s["L"] = bras_croises(t, 5.9, 3.4, -8, 2, face=dict(eyes="oval", top=.34, slant=.4, brow=.9, browUp=-2, mouth="plate")); cam((lerp(-1.4, 3.2, u), -15.6, 3.0), (lerp(-1.6, 3.0, u), 0, 3.3), 34, 1)
        if arret:
            q = clamp((t - 30.30) / .52); e = 1 - (1 - q) ** 2.2; x = lerp(-5.5, 0, e); d = 1 - e; r = smooth(30.85, 31.15, t); puff = math.sin(t * 6.283 * 2.1); th = spring(t - 31.55, 2.6, 7)
            s["B"] = corps(x, 0, lerp(58, 12, e), lerp(1.58, 1.62 + .05 * puff, e), lean=-.35 * d, toe=(-16 * d, -16 * d), feet=((-.72, -.55 * d), (.72, -.25 * d)), squash=.35 * r + .12 * puff * r, drops=sueur(t, 1.15), head=(17 * r * (1 - th * .8), 0, 4 * wob(t, 2)), face=dict(eyes="serre" if t < 31.0 else "clos" if t < 31.55 else "joie", mouth="dents" if t < 30.9 else "cri" if t < 31.55 else "sourire", brow=-.5, browUp=4, blush=1.0))
            hp = s["B"]["hip"]; g = lambda k0: lerp(k0, 1, smooth(30.7, 31.0, t)); s["B"]["hands"] = [(lerp(-1.8, -.78, smooth(30.7, 31.0, t)), lerp(-.3, -.85, smooth(30.7, 31.0, t)), lerp(hp + 2, hp - .25, smooth(30.7, 31.0, t))), (lerp(1.8, .78, smooth(30.7, 31.0, t)) + .45 * th, lerp(-.3, -.85, smooth(30.7, 31.0, t)) - .55 * th, lerp(hp + 2, hp - .25, smooth(30.7, 31.0, t)) + 1.75 * th + .05 * wob(t, 9) * th)]
            if th > .1: s["pouce"] = min(1, th)
            b = max(0, .5 * math.sin((t - 30.3) * 9) * (1 - q)); O["reveil"] = [(x - lerp(3.6, 2.55, e), .3, 1.10 + b, 0, 40 * d, -16, .98)]; s["chaine"] = [("cheville", ), (x - lerp(2.9, 1.75, e), .1, .75 + b)]
            for i in range(9): ronds(s, t, lerp(-5.5, 0, 1 - (1 - clamp(i * .055 / .52)) ** 2.2) + .7, -.3, 30.31 + i * .055, .8)
            cam((lerp(.4, 0, u), lerp(-10.4, -9.4, u), 2.4), (-.25, 0, 3.05), 34, 2 * d); sh[2] = .10 * kick(t - 30.8, 8, 6)
    elif n in (23, 24, 25):   # le message
        vib = math.exp(-2.2 * (t - BUZZ)) * wob(t, 22) if t > BUZZ else 0; lit = smooth(32.75, 33.05, t); hip = 1.70 + .04 * math.sin(t * 9) * (n == 23)
        if n == 25: f = dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0))
        elif t < 32.75: f = dict(eyes="joie", mouth="sourire", brow=-.4, browUp=4, blush=.9)
        elif t < 33.75: f = dict(eyes="oval", mouth="sourire", brow=-.2, browUp=4, look=(-3.2, 4), blush=.7)
        else: f = dict(eyes="grand", pr=round(lerp(5.4, 3.4, clamp((t - 33.75) * 3)), 1), mouth="vague" if t > 34.0 else "oh", brow=-.4, browUp=5, look=(-4, 5), blush=.4)
        s["B"] = corps(0, 0, 0, hip, face=f, head=(9 * lit if n != 25 else 0, -15 * lit if n != 25 else 0, 0), drops=sueur(t, .9 if n == 23 else 0), hands=[(-.95, -1.35 + .02 * vib, lerp(hip - .2, hip + 1.25, lit) + .03 * vib), (1.5, -.3, hip - .25)])
        O["telV" if t < 32.75 or n == 23 and t < 33.0 else "telC"] = [(-1.02 + .05 * vib, -1.86, lerp(hip + .2, hip + 1.68, lit) + .03 * vib, 12, 5 * vib, -10, .92)] if n != 24 else [(0, -2, 5.0, 0, 1.2 * math.sin(t * 3), 0, 2.5)]
        O["reveil"] = [(-2.55, .5, 1.10, 0, 0, -16, .98)]; s["chaine"] = [("cheville", ), (-1.75, .2, .75)]
        if n == 24: s["B"] = None; O.pop("reveil"); s["chaine"] = None; cam((.35, lerp(-8.9, -8.2, u), 5.05), (0, 0, 5.02), 34, -3, 5)
        elif n == 25: k = smooth(35.75, 36.6, t); cam((0, lerp(-5.9, -5.0, k), 4.15), (0, 0, 4.18), 34, 0, 2.6)
        else: cam((lerp(-.7, -.5, u), lerp(-8.0, -7.2, u), 3.7), (-.2, 0, 3.75), 34, 2, 3.2)
    if not nue: s["sockless"] = True
    s["shake"] = sh; return s


OBJ = {}


def build():
    import bpy
    import tribunal3d_formes as T
    import ville3d_formes as F
    o = V_build(); sc = bpy.context.scene
    o["A1"], o["A2"], o["M"], o["P"] = [T.Figurant(k) for k in ("agent1", "agent2", "mamie", "papi")]; B = o["B"]
    o["pied"] = T.sock(); o["pouce"] = T.thumb(B.skin); o["perruque"] = T.wig(); o["maillet"] = T.gavel(); metal = F.mat("#aeb6c4", .22, 0, .8)
    o["menottes"] = [F.Tube("menotte", .80, .895, 1.02, 1.02, .06, metal, (0, 1, 0)) for _ in (0, 1)]; o["maillons"] = [T.link() for _ in range(26)]
    m = dict(reveil=T.clock(), brosse=T.toothbrush(), basket=F.shoe("basket_main", "#2b6fdb"), pupitre=T.bench(), box=T.dock(), pancarte1=T.board(1), pancarte2=T.board(2), bulleB=T.bubble("J'suis en bas"), telA=T.phone("telA", T.paint_phone("")), telB=T.phone("telB", T.paint_phone("T'inquiète, j'suis en bas")), telV=T.phone("telV", T.paint_phone("")),
             telC=T.phone("telC", T.paint_phone("Pardon, on sort juste de la douche. J'suis en bas", False)), kebab=T.kebab(), anneaux=T.place(T.lathe("anneau", [(.46, -.10), (.60, -.10), (.63, 0), (.60, .10), (.46, .10), (.43, 0), (.46, -.10)], metal, 32)))
    h = F.house("#fbefd6", ["#c0492f", "#cf5a3c", "#b03f29"], 1); h.matrix_basis = F.Matrix.Translation((0, 8.3, 0)) @ F.Matrix.Scale(2.72, 4); m["maison"] = T.bake(h); o["obj"] = {k: [v] for k, v in m.items()}
    for k, n in (("kebab", 3), ("anneaux", 2)): o["obj"][k] += [F.copy(o["obj"][k][0], 0, 0) for _ in range(n - 1)]
    o["sirenes"] = []
    for k in ("A1", "A2"):
        a, b, _ = T.siren(); mm = bpy.data.materials.new("lampe" + k); mm.use_nodes = True; q = mm.node_tree.nodes["Principled BSDF"]; q.inputs["Base Color"].default_value = F.lin("#ff2418"); q.inputs["Emission Color"].default_value = F.lin("#ff1206"); q.inputs["Roughness"].default_value = .15; b.data.materials[0] = mm
        l = bpy.data.lights.new("lampe", "POINT"); l.color = (1, .10, .04); l.shadow_soft_size = .3; lo = bpy.data.objects.new("lampe", l); sc.collection.objects.link(lo); o["sirenes"].append((a, b, q, lo))
    l = bpy.data.lights.new("rouge", "AREA"); l.color = (1, .10, .05); l.size = 3; o["rouge"] = bpy.data.objects.new("rouge", l); sc.collection.objects.link(o["rouge"])
    o["filets"] = [F.cube(1, .02, .035, F.mat("#ffffff", .9, .5), r=.008) for _ in range(9)]
    for q in o["filets"]: q.visible_shadow = False
    return o


def pieces(P): return [q.o for a in (P.legs + P.arms) for q in a] + list(P.rigid.values()) + P.shoes + P.drops


def apply(o, t):
    from mathutils import Matrix, Vector
    import ville3d_formes as F
    s = state(t); T0 = s.get("ts", t); B = o["B"]
    for k in ("B", "L", "A1", "A2", "M", "P"):
        P, on = o[k], s[k] is not None
        for q in pieces(P) + P.pegs + [P.beam.o] + list(P.blocks.values()): q.hide_render = not on
        if on: P.pose(s[k])
        for q in P.pegs + [P.beam.o] + list(P.blocks.values()): q.hide_render = True
    tete = lambda k: o[k].headM
    # Pied droit en chaussette
    nu = s["B"] is not None and not s["sockless"]; o["pied"].hide_render = not nu
    if nu: B.shoes[0].hide_render = True; o["pied"].matrix_basis = B.shoes[0].matrix_basis
    o["perruque"].hide_render = not s.get("perruque")
    if s.get("perruque"): o["perruque"].matrix_basis = tete("L") @ Matrix.Translation((0, .02, 0))
    b = o["maillet"]; b.hide_render = "maillet" not in s
    if "maillet" in s:
        g = s["maillet"]; p = o["L"].M @ Vector(s["L"]["hands"][0]); b.matrix_basis = Matrix.Translation(p + Vector((0, -.30, .06))) @ Matrix.Rotation(math.radians(-24 * g), 4, "X") @ Matrix.Rotation(math.radians(-58 * g), 4, "Y") @ Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Translation((1.25, 0, 0))
    b = o["pouce"]; b.hide_render = "pouce" not in s
    if "pouce" in s: p = B.M @ Vector(s["B"]["hands"][1]); b.matrix_basis = Matrix.Translation(p + Vector((0, -.05, .28))) @ Matrix.Rotation(math.radians(8), 4, "Y") @ Matrix.Scale(s["pouce"], 4)
    for i, m in enumerate(o["menottes"]):
        m.o.hide_render = not (s["menottes"] and s["B"])
        if not m.o.hide_render: m.set(B.bras[i])
    for l in o["maillons"]: l.hide_render = True
    if s.get("chaine"):
        def bout(e):
            if e[0] == "cheville": return np.array(B.M @ Vector((s["B"]["feet"][0][0] if "feet" in s["B"] else -.62, .12 + (s["B"]["feet"][0][1] if "feet" in s["B"] else 0), .72 + s["B"].get("lift", (0, 0))[0])))
            if e[0] == "B": q = B.bras[e[1]]; return q[int(e[2] * (len(q) - 1))] + np.array((0, -.50, -.05))
            return np.array(e, float)
        a, b = (bout(e) for e in s["chaine"]); d = np.linalg.norm(b - a); n = min(26, max(4, int(d / .19) + 2)); k = np.linspace(0, 1, n + 1)[:, None]; P = a + (b - a) * k; P[:, 2] -= (.16 + .10 * d) * 4 * (k * (1 - k))[:, 0]; P[:, 2] = np.maximum(P[:, 2], .06)
        for i in range(n):
            u = Vector(P[i + 1] - P[i]); L = u.length; q = u.to_track_quat("Z", "Y").to_matrix().to_4x4(); l = o["maillons"][i]; l.hide_render = False; l.matrix_basis = Matrix.Translation((P[i] + P[i + 1]) / 2) @ q @ Matrix.Rotation(math.radians(90 * (i % 2)), 4, "Z") @ Matrix.Diagonal((1.05, 1.05, L / .19 * 1.0, 1))
    for k, L in o["obj"].items():
        w = s["obj"].get(k) or []
        for i, b in enumerate(L):
            b.hide_render = i >= len(w)
            if b.hide_render or k == "maison": continue
            e = w[i]
            if e[0] == "tete": F.place(b, *e[1:]); b.matrix_basis = tete("B") @ b.matrix_basis
            else: F.place(b, *e)
    for (a, b, q, l), k in zip(o["sirenes"], ("A1", "A2")):
        on = s[k] is not None and s["gyro"]; a.hide_render = b.hide_render = l.hide_render = not on
        if on: f = .5 + .5 * math.sin(t * 6.283 * 3.0 + (0 if k == "A1" else math.pi)); a.matrix_basis = b.matrix_basis = tete(k); q.inputs["Emission Strength"].default_value = .15 + 1.5 * f ** 2; l.data.energy = 260 * f ** 2; l.matrix_basis = tete(k) @ Matrix.Translation((0, -.9, 2.1))
    r = o["rouge"]; r.hide_render = not s.get("rouge")
    if s.get("rouge"): r.data.energy = 420 * (.5 + .5 * math.sin(t * 6.283 * 3)) ** 2; r.matrix_basis = Matrix.Translation((-4, -4, 4.6)) @ Vector((4, 4, -.3)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    for i, b in enumerate(o["filets"]):
        b.hide_render = "filets" not in s
        if "filets" in s: q = (i * .381 + t * 2.3) % 1; F.place(b, s["filets"] + 5.5 - 13 * q, -1.4 - (i % 3) * .5, .7 + (i * 1.7) % 5.2, 0, 0, 0, (1.4 + (i % 3) * .5, 1, 1))
    for nom in ("dust", "souffle"):
        for i, b in enumerate(o[nom]):
            v = s[nom][i] if i < len(s[nom]) else None; b.hide_render = v is None or v[-1] < .01
            if b.hide_render: continue
            if v[0] == "tete": b.matrix_basis = tete("B") @ Matrix.Translation(v[1:4]) @ Matrix.Scale(v[4], 4)
            else: F.place(b, *v[:3], 0, 0, 0, v[3])
    for i, b in enumerate(o["motes"]):
        b.hide_render = not s.get("motes")
        if s.get("motes"): v = .7 + .9 * ((i * .37) % 1); F.place(b, ((i * 1.93 + v * T0) % 5) - 2.5, -1.9 + (i * .61) % 2.6 - .4, 2.6 + (i * 1.37) % 3.9 + .12 * math.sin(3 * T0 + i), 0, 0, 0, .010 + .013 * ((i * .73) % 1))
    for i, b in enumerate(o["star"]):
        b.hide_render = i >= len(s["star"]) or s["star"][i][3] < .01
        if not b.hide_render: x, y, z, q, a = s["star"][i]; F.place(b, x, y, z, 0, a, 0, .58 * q)
    o["mini"].hide_render = o["old"].o.hide_render = True
    for b in o["skid"]: b.hide_render = True
    V.decor(o, s, T0)


def flou(a, t):
    """Zoom flou du raccord final et éclair blanc à 3,8 s."""
    s = state(t); z = s.get("zoom", 0)
    if z > .03:
        from PIL import Image
        im = Image.fromarray(a); H, W = a.shape[:2]; acc = np.zeros(a.shape, np.float32); n = 14
        for i in range(n): q = .11 * z * i / n; acc += np.asarray(im.resize((W, H), Image.BILINEAR, (W * q / 2, H * q / 2, W * (1 - q / 2), H * (1 - q / 2))), np.float32)
        a = (acc / n).astype(np.uint8)
    e = .85 * (1 - (t - 3.80) / .14) if 3.80 <= t < 3.94 else 0
    if e > 0: a = a.copy(); a[..., :3] = (a[..., :3] + (255 - a[..., :3]) * e).astype(np.uint8)
    return a.copy()


V_build = V.build
V.__dict__.update(TOTAL=TOTAL, MOTS=MOTS, SILENCES=SILENCES, GRAND={"tribunal": 1.15, "zéro": 1.3, "pitié": 1.3, "verdict": 1.35, "kebabs": 1.35}, state=state, apply=apply, build=build, flou=flou)

if __name__ == "__main__":
    V.main()
