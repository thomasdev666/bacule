"""
Sketch 3D « Les courses en un voyage » : 43,2 secondes verticales qui bouclent, dans le style de « Dans cette ville » (ville3d.py).

  python3 Tools/Trailer/courses3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-1295 ou 0-1295/2:1>
  python3 Tools/Trailer/courses3d.py montage <dossier> <son.wav> <sortie.mp4>
Son : courses_son.py. Accessoires : courses3d_formes.py. Poses communes : tribunal3d.py.
"""
import math

import numpy as np

import tribunal3d as R
import ville3d as V
from tribunal3d import corps, sueur
from ville3d import FPS, clamp, kick, lerp, ronds, smooth, spring, wob

TOTAL = 1296
# Voix : prise, bornes dans le fichier, instant à l'image, accélération
VOIX = [("v1", .03, .80, .10, 1.10), ("v1", 1.23, 3.30, .95, 1.12), ("v1", 3.74, 4.92, 3.00, 1.05),
        ("v2", .04, 2.27, 4.30, 1.10), ("v2", 2.41, 3.86, 6.42, 1.08), ("v2", 4.20, 4.62, 7.95, 1.0), ("v2", 4.92, 5.16, 8.62, 1.0), ("v2", 5.48, 7.55, 9.05, 1.08),
        ("v3", .00, .76, 11.30, 1.05), ("v3", .89, 1.67, 12.12, 1.05), ("v3", 1.76, 2.95, 12.96, 1.05), ("v3", 3.28, 4.63, 14.45, 1.08), ("v3", 4.72, 6.05, 15.80, 1.08), ("v3", 6.36, 7.20, 17.25, 1.05), ("v3", 7.34, 7.97, 18.10, 1.05),
        ("v4", .12, .90, 19.05, 1.05), ("v4", 1.14, 2.94, 19.95, 1.10), ("v4", 3.21, 4.12, 21.85, 1.08), ("v4", 4.28, 5.15, 22.85, 1.08), ("v4", 5.36, 6.25, 24.00, 1.05), ("v4", 6.40, 7.00, 25.05, 1.05), ("v4", 7.14, 7.69, 25.90, 1.05),
        ("v5", .01, 1.70, 27.00, 1.0), ("v5", 1.95, 3.03, 29.75, 1.06), ("v5", 3.11, 3.88, 30.85, 1.05), ("v5", 4.09, 4.82, 31.75, 1.05), ("v5", 4.90, 6.36, 32.50, 1.06),
        ("v6", .00, 1.68, 34.75, 1.05), ("v6", 2.06, 4.40, 37.00, 1.08), ("v6", 5.10, 5.69, 39.75, 1.05), ("v6", 6.04, 6.57, 40.60, 1.0), ("v6", 6.97, 7.30, 42.72, 1.0)]
# Mots : prise, instant dans le fichier ; « * » : en jaune
DITS = {"v1": "dans .04 cette .24 ville .46 quatre* 1.24 mots* 1.56 suffisent 1.80 à 2.18 détruire 2.32 ta 2.68 dignité* 2.84 t'inquiète* 3.76 je* 4.44 gère* 4.62",
        "v2": "à .06 la .22 base .38 c'est .90 juste 1.08 trois* 1.36 sacs* 1.58 de 1.79 courses 1.90 n'importe 2.44 qui 2.88 fait 3.05 deux* 3.21 allers-retours* 3.38 Basile 4.22 non* 4.94 il 5.50 refuse* 5.66 le 6.05 concept 6.24 d'un 6.58 deuxième* 6.80 voyage* 7.08",
        "v3": "six* .02 sacs* .30 un .90 pack* 1.03 d'eau* 1.32 une 1.80 pastèque* 2.00 géante* 2.52 il 3.29 ne 3.40 voit 3.50 plus 3.74 ses* 3.94 pieds* 4.16 il 4.74 ne 4.86 sent 5.00 plus 5.30 ses* 5.46 doigts* 5.68 mais 6.38 il 6.54 avance 6.70 au* 7.35 mental* 7.50",
        "v4": "moment .14 critique* .46 la 1.17 poignée* 1.34 passe 1.68 en 1.86 alerte* 1.99 maximale* 2.40 la 3.22 porte 3.33 est 3.53 fermée* 3.66 zéro* 4.32 main* 4.63 de 4.75 libre 4.86 il 5.39 tente 5.54 le 5.76 coude* 5.88 le 6.42 genou* 6.55 le 7.15 front* 7.32",
        "v5": "la .05 pastèque* .28 bascule* .86 il 1.97 la 2.09 rattrape* 2.22 du 2.56 front* 2.70 ouvre 3.14 du 3.42 talon* 3.60 et 4.11 sauve* 4.30 tout* 4.60 sans 4.92 que 5.24 rien* 5.44 ne 5.68 touche 5.79 le 6.02 sol* 6.12",
        "v6": "victoire* .06 totale* .84 jusqu'à 2.08 ce 2.46 que 2.56 le 2.66 dernier* 2.78 sac* 3.10 cède 3.44 sur 3.74 ses 3.92 baskets* 4.06 en 5.12 un 5.24 essai 5.40 raté* 6.08 et 6.99"}
MOTS, SILENCES = [], []; V.JAUNE.clear()
for i, (f, a, b, at, k) in enumerate(VOIX):
    w = DITS[f].split(); end = at + (b - a) / k; nxt = VOIX[i + 1][3] if i + 1 < len(VOIX) else TOTAL / FPS
    for m, q in zip(w[::2], w[1::2]):
        if a - .02 <= float(q) < b:
            MOTS.append((m.strip("*"), round(at + (float(q) - a) / k, 3)))
            if m.endswith("*"): V.JAUNE.add(MOTS[-1][1])
    if nxt - end > .16: SILENCES.append((round(end, 3), nxt))
CUTS = [0, 2.75, 4.20, 6.38, 7.85, 8.98, 11.15, 12.05, 12.90, 14.35, 15.74, 17.15, 18.92, 21.75, 23.92, 26.90, 29.70, 32.46, 34.70, 36.50, 39.65, 40.55, 42.10, 43.20]
SACS = [11.28 + .115 * i for i in range(6)]          # les six sacs s'enfilent
EAU, PAST, COUDE, GENOU, FRONT = 12.42, 13.42, 24.52, 25.30, 26.12
BOING, CLAC, POSE, CRAC, SPLATCH = 30.12, 31.16, 32.02, 36.78, 38.86
PORTE = (2.75, 1.35, -48)                            # façade dans les plans de la porte
TERRE = [(-1.45, -2.5, 12), (0, -2.9, -8), (1.45, -2.5, 20)]     # les trois sacs posés


def crabe(t, x0, v, y=0, yaw=14, f=2.5, **k):
    """Marche en crabe, genoux pliés, un pied après l'autre."""
    p = f * t; S = v / f; n = math.floor(p); q = p - n; X = x0 + v * t; a, b = smooth(0, .5, q), smooth(.5, 1, q); hip = 1.52 + .10 * abs(math.sin(math.pi * 2 * q))
    r, g = S * (n + a - p) + .95, S * (n + b - p) - .75; r += .25 * S; g += .25 * S; w = math.sin(6.283 * p)
    d = porte_tout(t, X, y, yaw, hip, feet=((g, .05), (r, -.05)), lift=(.30 * math.sin(math.pi * clamp(q * 2 - 1)), .30 * math.sin(math.pi * clamp(q * 2))), lean=.13 * w, squash=.10 * math.cos(12.566 * p)); d.update(k); return d


def porte_tout(t, x, y, yaw=0, hip=1.70, **k):
    """Basile chargé comme un mulet : bras écartés, coudes pliés."""
    z = hip + 1.52 + .03 * wob(t, 6); p = corps(x, y, yaw, hip, hands=[(-2.62, -.80, z), (2.62, -.80, z)], feet=((-.80, 0), (.80, 0)), head=(-7, 0, 0), face=dict(eyes="grand", pr=4.2, mouth="fige", brow=-.8, browUp=5, look=(0, 0), blush=.8)); p.update(k); return p


def charge(t, n=6, eau=1, past=(0, 0, 0), balance=1.0, **k):
    """Ce qu'il porte : nombre de sacs, pack d'eau, pastèque (décalage x, hauteur, roulis), ballant."""
    return dict(n=n, eau=eau, past=past, bal=balance, **k)


PIED = (1.78, -.95)


def s_hip(n): return 1.66 if n == 20 else 1.70


def assiette(t, a=1.0): return (.10 * a * wob(t, 1.6, 2), 0, 8 * a * wob(t, 1.6, 2))


def traits(s, x, y, z, t, h, col, r=.75, d=.30):
    k = (t - h) / d
    if 0 <= k < 1: s["traits"] = (x, y, z, r + .55 * k, math.sin(math.pi * min(1, .25 + .75 * k)), col)


def etoiles(s, t, h, pts, d=.6, e=.62):
    k = clamp((t - h) / d)
    if 0 < k < 1: s["star"] = [(x, y, z, e * math.sin(math.pi * k) ** .6, 90 * (t - h)) for x, y, z in pts]


def state(t):
    n = max(i for i, c in enumerate(CUTS[:-1]) if t >= c - 1e-6); u = (t - CUTS[n]) / (CUTS[n + 1] - CUTS[n]); a = t - CUTS[n]
    s = dict(shot=n, warm=0, dust=[], souffle=[], star=[], fstop=5, obj={}, zoom=0, file=0, B=None, L=None, charge=None, maison=None); sh = [0, 0, 0]; O = s["obj"]; tb = math.sin(t * 2.2)
    def cam(p, q, lens=34, roll=0, f=5): s["cam"] = (p, q, lens, roll); s["fstop"] = f
    sol = lambda: [(x, y, 1.98, 0, 0, r) for x, y, r in TERRE]
    acier = lambda **k: dict(dict(eyes="oval", top=.42, low=.14, slant=1.0, brow=1.35, browUp=-4, mouth="plate", look=(0, 4)), **k)
    if n in (0, 22):      # accroche au couchant
        reel = t; t = t - TOTAL / FPS if n else t; s["ts"] = t; k = clamp(t / 2.75, -.2, 1); z = lerp(1, .84, k); amp = lerp(.010, .018, smooth(.2, 2.6, t)); q = smooth(.1, 2.7, t); f = acier(top=.40 if t < 1.3 else .48)
        if n and reel < 42.36: f = dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0))
        elif n and reel < 42.50: f = dict(eyes="clos", mouth="plate", brow=.6, browUp=-3)
        s["B"] = corps(0, 0, 0, head=(6, 0, 1.2 * math.sin(t * 1.7)), face=f, drops=[(-.47 - .03 * math.sin(q * 3), -.69, lerp(.90, .20, q), .19, 0)], hands=[(-1.70, -.35, 1.75), (1.70, -.35, 1.75)])
        s["warm"] = smooth(42.14, 42.46, reel) if n else 1; s["zoom"] = 1 - clamp((reel - 42.10) / .16) if n else 0; zz = 1 + (.45 * (1 - smooth(42.10, 42.36, reel)) if n else 0); s["motes"] = True; s["portrait"] = 1
        cam((-.25, -5.3 * z * zz, 3.35), (0, -.3, 4.28), 40, 1.8 * k, 2.6); sh = [amp * wob(t, 6, 1), 0, amp * wob(t, 7, 4)]
    elif n == 1:      # face aux trois sacs, façon western
        s["warm"] = 1; s["B"] = corps(0, 1.2, 0, feet=((-.95, 0), (.95, 0)), hip=1.78, head=(8, 0, 0), face=acier(), hands=[(-1.95, -.35, 1.75 + .05 * math.sin(t * 9)), (1.95, -.35, 1.75 + .05 * math.sin(t * 9 + 1))]); O["sacs"] = [None] * 3 + sol(); s["motes"] = True
        cam((lerp(.9, .3, u), lerp(-10.4, -9.4, u), .85), (0, 0, 2.55), 34, -3, 4)
    elif n == 2:      # devant la maison
        s["maison"] = (0, 4.6, 0, 0); s["B"] = corps(-1.95, 0, 16, 1.88 + .02 * tb, head=(7, 4, 0), face=dict(eyes="oval", brow=.3, browUp=1, mouth="coin", look=(2, 4)), hands=[(-1.42, -.55, 2.1), (1.42, -.55, 2.1)])
        q = smooth(4.7, 4.95, t); s["L"] = corps(1.95, 0, -16, 1.88 + .02 * tb, head=(3, -8, 4 * math.sin(t * 5)), face=dict(eyes="oval", brow=-.2, browUp=3, mouth="sourire"), hands=[(lerp(-1.56, -1.0, q), lerp(-.12, -1.65, q), lerp(1.6, 2.35 + .08 * math.sin(t * 12), q)), (1.45, -.2, 1.75)]); O["sacs"] = [None] * 3 + sol()
        cam((lerp(2.0, .5, smooth(0, .9, u)), lerp(-15.8, -14.6, u), 3.9), (0, 0, 3.0), 34, 1)
    elif n == 3:      # Léa propose deux voyages
        s["maison"] = (-.4, 4.8, 0, 0); k = spring(t - 7.00, 2.6, 8); s["L"] = corps(0, 0, -6, head=(2, -5, 5 * math.sin(t * 6)), face=dict(eyes="oval" if (t * .9) % 1 < .9 else "clos", brow=-.3, browUp=4, mouth="sourire", look=(-2, 1)), hands=[(-.95, -1.55, 2.35 + .10 * math.sin(t * 13)), (lerp(1.5, 1.35, k), lerp(-.3, -.75, k), lerp(1.7, 4.15 + .06 * math.sin(t * 9), k))])
        O["bulle"] = [(.15, .2, 6.35 + .04 * math.sin(t * 6), 0, 3 * math.sin(t * 9), 0, .82 * k)] if k > .02 else []; O["sacs"] = [None] * 3 + [(-1.35, -1.9, 1.98, 0, 0, 14), None, None]; cam((lerp(-.7, -.3, u), lerp(-8.0, -7.3, u), 4.2), (0, 0, 4.55), 34, -2, 3)
    elif n == 4:      # Basile ? Non.
        nn = t >= 8.56; y = 26 * math.sin((t - 8.56) * 21) * math.exp(-2.6 * (t - 8.56)) if nn else 0; s["maison"] = (.4, 5.2, 0, 0)
        s["B"] = corps(0, 0, 0, head=(-3 if nn else 2, y, 0), squash=-.3 if nn else 0, face=acier(browAsym=0) if nn else dict(eyes="oval", top=.22, slant=.2, brow=.4, browUp=1, browAsym=7, mouth="plate", look=(4, 0)), hands=[(-1.5, -.3, 1.8), (1.5, -.3, 1.8)]); cam((lerp(.6, 0, u), -4.6 + (.7 if nn else 0), 4.25), (0, 0, 4.35), 38, 2 if nn else -2, 2.6)
    elif n == 5:      # échauffement d'haltérophile
        k = spring(t - 10.0, 2.2, 6); c = t < 9.98; w = .10 * math.sin(t * 24) * c; s["maison"] = (0, 4.8, 0, 0); hp = 1.88 - .16 * smooth(9.9, 10.2, t)
        s["B"] = corps(0, 0, 0, hp, feet=((lerp(-.62, -1.0, k), 0), (lerp(.62, 1.0, k), 0)), squash=-.5 * k, head=(-6 * k, 0, 5 * math.sin(t * 24) * c), face=acier(eyes="oval", top=.36, mouth="coin", look=(0, 0)), hands=[(lerp(-.20, -2.9, k), lerp(-1.25, -.35, k), lerp(2.5 + w, 4.5 + .05 * math.sin(t * 14), k)), (lerp(.20, 2.9, k), lerp(-1.25, -.35, k), lerp(2.5 - w, 4.5 + .05 * math.sin(t * 14 + 1), k))]); O["sacs"] = [None] * 3 + sol()
        if c: traits(s, 0, -1.7, 2.45, t, 9.22, "#ffffff", .50, .22); traits(s, 0, -1.7, 2.45, t, 9.55, "#ffffff", .50, .22)
        etoiles(s, t, 10.12, ((-2.5, -.6, 5.4), (2.5, -.6, 5.4)), .7); cam((lerp(-.8, .4, u), lerp(-12.8, -11.6, u), 1.9), (0, 0, 3.25), 34, 2)
    elif n == 6:      # six sacs, en rafale
        m = sum(t >= h - .10 for h in SACS); s["maison"] = (0, 5.4, 0, 0); im = sum(kick(t - h, 12, 6) for h in SACS); s["B"] = porte_tout(t, 0, 0, 0, 1.80 - .035 * sum(t >= h for h in SACS), squash=.5 * im, face=acier(eyes="grand", pr=5.2, mouth="dents", brow=1.1, look=(0, 0)), head=(-3, 0, 5 * im)); s["charge"] = charge(t, m, 0, None, 1.3, pop=True); cam((lerp(-1.0, .6, u), lerp(-10.4, -9.6, u), 2.7), (0, 0, 3.10), 34, -3); sh[2] = .06 * im
    elif n == 7:      # le pack d'eau sous le menton
        k = clamp((t - EAU + .26) / .26); im = kick(t - EAU, 9, 5); s["maison"] = (0, 5.6, 0, 0); s["B"] = porte_tout(t, 0, 0, 0, 1.62, squash=.6 * im, head=(-20 * (1 - smooth(EAU - .05, EAU + .08, t)) - 5, 0, 3 * im), face=dict(eyes="grand", pr=4.4, mouth="oh" if t < EAU else "fige", brow=-.4, browUp=5, look=(0, 6 if t < EAU else 0), blush=.5))
        s["charge"] = charge(t, 6, (1 - k * k) * 3.2 + 1e-3, None, 1); cam((.9, lerp(-6.2, -5.6, u), 3.7), (0, 0, 3.75), 34, 3, 3); sh[2] = .06 * im
    elif n == 8:      # la pastèque géante
        k = clamp((t - PAST + .34) / .34); im = kick(t - PAST, 7, 4); q = smooth(PAST, PAST + .2, t); s["maison"] = (0, 5.2, 0, 0); s["B"] = porte_tout(t, 0, 0, 0, 1.62 - .12 * q - .16 * im, squash=.9 * im + .3 * q, head=(-6, 0, 0), face=dict(eyes="grand" if t < PAST or t > PAST + .22 else "serre", pr=round(lerp(4.6, 3.0, q), 1), mouth="fige", brow=-.9, browUp=7, look=(0, -7 if t < PAST else 0), blush=.8), drops=sueur(t, .8 * q)); s["charge"] = charge(t, 6, 1e-3, (0, 5.5 * (1 - k * k), 14 * im), 1 + im)
        ronds(s, t, 0, -.2, PAST, .9); cam((lerp(1.5, .7, u), lerp(-13.4, -12.2, u), 2.3), (0, 0, 3.75), 34, -2); sh[2] = .14 * im
    elif n in (9, 11):     # marche en crabe vers la porte
        v = 1.25; x0 = -v * 15.05 if n == 9 else -v * 18.0 - 1.4; f = dict(eyes="grand", pr=3.8, mouth="fige", brow=-.8, browUp=6, look=(round(3 * math.sin(t * 5)), -3), blush=.8, j=round(1.4 * wob(t, 5))) if n == 9 else acier(mouth="dents", top=.34, look=(3, 0), blush=.8)
        s["B"] = crabe(t, x0, v, 0, 14, face=f, head=(-6, 8, 5 * wob(t, 1.6, 2)), drops=sueur(t, 1.0)); s["charge"] = charge(t, 6, 1e-3, assiette(t, 1.2), 1.6); X = s["B"]["root"][0]
        for i in range(int(2.5 * 2 * t) - 1, int(2.5 * 2 * t) + 1): h = i / 5; ronds(s, t, x0 + v * h + (.9 if i % 2 else -.7), -.2, h, .4) if t - h < .3 else None
        s["maison"] = (X + 3.6 - 1.1 * u, 1.9, -48, 0) if n == 11 else None
        if n == 9: cam((X - .4, -13.6, 2.7), (X, 0, 3.45), 34, 2.5 * math.sin(t * 5)); sh = [0, 0, .06 * abs(math.sin(t * 15.7))]
        else: cam((X - lerp(.6, 1.3, u), lerp(-13.4, -14.2, u), 1.5), (X + .35, 0, 3.65), 34, -4); sh = [0, 0, .07 * abs(math.sin(t * 15.7))]
        s["maison"] = (-v * 18.0 - 1.4 + v * 18.95 + 3.95, 1.35, -48, 0) if n == 11 else None
    elif n == 10:     # il ne sent plus ses doigts
        s["B"] = crabe(t, -1.25 * 16.4, 1.25, 0, 0, face=dict(eyes="serre" if (t * 1.6) % 1 < .5 else "grand", pr=3.0, mouth="fige", brow=-.6, browUp=5, look=(0, 0), blush=1.0, j=round(1.6 * wob(t, 8))), head=(-5, 0, 6 * wob(t, 1.6, 2)), drops=sueur(t, 1.3)); s["charge"] = charge(t, 6, 1e-3, assiette(t, 1.2), 1.6); X = s["B"]["root"][0]
        cam((X + .7, lerp(-7.2, -6.2, u), 3.4), (X, 0, 4.05), 34, 3, 3); sh = [0, 0, .05 * abs(math.sin(t * 15.7))]
    elif n == 12:     # l'anse va lâcher
        k = smooth(19.2, 21.6, t); v = k * (.5 + .5 * abs(math.sin(t * 5))); s["B"] = porte_tout(t, 0, 0, 0, 1.62, lean=.02 * wob(t, 8), face=dict(eyes="grand", pr=3.4, mouth="fige", brow=-1, browUp=7, look=(9, 5), blush=1.0), drops=sueur(t, 1.0), head=(0, 26, 0)); s["charge"] = charge(t, 6, 1e-3, assiette(t, .8), .4, tire=.42 * k + .05 * v * wob(t, 14), vib=v)
        for h in np.arange(19.4, 21.7, .36): traits(s, 2.66, -1.45, 3.25, t, h, "#ff3b28", .80, .26)
        z = smooth(.05, .55, u); cam((lerp(2.2, 3.0, z), lerp(-8.2, -5.4, z), 3.1), (lerp(1.35, 2.62, z), -.4, lerp(3.55, 2.95, z)), 36, lerp(-4, 5, u), 3); sh = [.035 * v * wob(t, 11), 0, .035 * v * wob(t, 12, 3)]; s["rouge"] = .35 + .65 * max(0, math.sin(t * 9)) * k
    elif n in (13, 14, 16):     # devant la porte fermée
        s["maison"] = (*PORTE, 0); x, y = -1.35, -.15; hip = 1.62; f = dict(eyes="grand", pr=4.0, mouth="fige", brow=-.8, browUp=6, look=(5, 1), blush=.8); kw = {}; pa = assiette(t, 1.0); bal = 1.2
        if n == 13:
            k = smooth(21.75, 22.05, t); x = lerp(-2.6, -1.35, k); q = t > 22.75; f = f if not q else dict(f, look=(round(7 * math.sin(t * 9)), 2), mouth="vague" if t > 23.3 else "fige"); kw = dict(head=(-4, 16 * math.sin(t * 9) if q else 24, 4 * wob(t, 1.6, 2)), drops=sueur(t, 1.0)); cam((lerp(.6, 0, u), lerp(-15.6, -13.8, u), 2.9), (.45, 0, 3.6), 34, -2)
        elif n == 14:
            A = lambda h, d=.26: math.sin(math.pi * clamp((t - h + .16) / d)) if abs(t - h + .03) < .3 else 0
            c, g, fr = A(COUDE), A(GENOU, .34), A(FRONT, .32); im = kick(t - COUDE, 10, 6) + kick(t - GENOU, 10, 6) + kick(t - FRONT, 7, 5); z = hip + 1.52
            kw = dict(lean=.30 * c + .62 * fr - .22 * g, up=.10 * g, feet=((-.80, 0), (.80 + .55 * g, .15 * g)), lift=(0, 1.55 * g), toe=(0, -20 * g), hands=[(-2.62, -.80, z), (2.62 + .45 * c, -.80 + .8 * c, z + .3 * c)], head=(-4 + 6 * fr, 24, 16 * fr + 5 * im), squash=.4 * im, drops=sueur(t, 1.2))
            f = dict(f, eyes="serre" if max(c, g, fr) > .55 else "grand", mouth="dents"); pa = (pa[0] + .30 * smooth(FRONT, 26.9, t) + .10 * im, 0, pa[2] + 16 * smooth(FRONT, 26.9, t) + 10 * im); bal = 1.4 + 2 * abs(im)
            for h in (COUDE, GENOU, FRONT): traits(s, .95, -.6, {COUDE: 3.4, GENOU: 2.3, FRONT: 5.0}[h], t, h, "#ffd23f", .5, .26)
            j = sum(smooth(h - .25, h - .05, t) for h in (GENOU, FRONT)); cam((-.3, -13.2 + .5 * j, 3.0 + .25 * j), (.2, 0, 3.45 + .3 * j), 34, (2, -3, 4)[int(j + .5)]); sh = [.10 * im, 0, .06 * im]; s["rouge"] = .5 * max(0, math.sin(t * 9))
        else:       # il la rattrape du front, ouvre du talon et file à l'intérieur
            g = math.sin(math.pi * clamp((t - CLAC + .17) / .40)); ou = 84 * clamp((t - CLAC) / .15) + 12 * kick(t - CLAC - .15, 7, 3); s["maison"] = (*PORTE, ou); e = smooth(31.55, 32.40, t); im = kick(t - BOING, 9, 4); du = smooth(29.70, 29.98, t) * (1 - smooth(BOING, BOING + .2, t))
            x, y = lerp(-1.35 + .55 * du, PORTE[0] + .5, e), lerp(-.15, PORTE[1] + .9, e); hip = 1.70 - .52 * du - .12 * im; b = clamp((t - BOING) / (POSE - BOING)); air = 4 * b * (1 - b) * 3.5
            pa = (lerp(1.55, 0, smooth(29.7, BOING, t)), lerp(-.35, 0, smooth(29.7, BOING, t)) + 1.0 * math.sin(math.pi * clamp((t - 29.7) / (BOING - 29.7))), 80 * (1 - smooth(29.7, BOING, t))) if t < BOING else (0, air, 360 * b) if t < POSE else (.12 * kick(t - POSE, 4, 2), .10 * abs(kick(t - POSE, 6, 3)), 14 * kick(t - POSE, 4, 2))
            kw = dict(lean=.35 * du - .55 * g, feet=((-.80, 0), (.80 + .75 * g, .55 * g)), lift=(0, 1.75 * g), toe=(0, 38 * g), up=.25 * math.sin(math.pi * clamp((t - 31.55) / .4)), head=(-16 if t > BOING and t < POSE else -4, 10, 0), squash=.8 * im + .7 * kick(t - POSE, 8, 4)); f = dict(f, mouth="cri" if t < 31.9 else "sourire", look=(0, -8 if BOING < t < POSE else 0)); bal = 2.4
            traits(s, x, -.4, 5.9 - .6 * du, t, BOING, "#ffffff", .9, .28); traits(s, 1.1, -.8, 2.7, t, CLAC, "#ffd23f", .7, .28) if t >= CLAC else None; ronds(s, t, .6, -.9, CLAC, .9); s["filets"] = (x, 1) if 31.6 < t < 32.36 else None; O["barre"] = []
            cam((lerp(-.6, .4, u), lerp(-15.4, -14.0, u), 2.6), (.35, 0, 4.15), 34, lerp(3, -3, u)); sh = [.10 * kick(t - CLAC, 9, 7), 0, .12 * kick(t - BOING, 9, 7) + .14 * kick(t - CLAC, 9, 7)]
        s["B"] = porte_tout(t, x, y, 14, hip, face=f, **kw); s["charge"] = charge(t, 6, 1e-3, pa, bal)
    elif n == 15:     # ralenti : elle bascule
        q = clamp((t - 27.55) / 2.15); k = q * q; r = 26 + 74 * q; s["maison"] = (3.6, 3.4, -30, 0); s["B"] = porte_tout(t * .35, 0, 0, 0, 1.62, lean=-.10 * q, head=(-4, 16 * q, -7 * q), face=dict(eyes="grand", pr=round(lerp(4.6, 2.6, q), 1), mouth="oh" if t < 27.86 else "cri", brow=-1, browUp=8, look=(round(8 * smooth(27.1, 27.7, t)), round(-8 + 10 * q)), blush=.6), drops=[(-1.1 - .5 * q, -.3, 1.0 + .5 * q, .24, 60), (-.9 - .6 * q, -.3, 1.4 + .5 * q, .18, 40), (-1.2 - .3 * q, -.3, .6 + .3 * q, .16, 80)]); s["charge"] = charge(t * .35, 6, 1e-3, (.30 + .20 * smooth(26.9, 27.5, t) + 1.05 * q, .12 * math.sin(math.pi * clamp(q * 1.6)) - 1.0 * k, r), .5)
        cam((lerp(.2, .7, u), lerp(-7.6, -6.3, u), 4.3), (lerp(.1, .45, u), 0, 4.75), 34, lerp(-1, -7, u), 3); s["rouge"] = .25 * (1 - q)
    elif n in (17, 18, 20, 21):     # à l'intérieur
        s["maison"] = (0, 3.6, 180, 84); O["sol"] = [(0, 0, 0)]; x = 0; f, kw, pa, bal = {}, {}, assiette(t, .4), .5
        if n == 17:
            k = smooth(32.46, 32.86, t); x = lerp(.4, 0, k); w = math.exp(-1.6 * a) * math.sin(a * 9); un = 1 - smooth(33.5, 33.75, t); f = dict(eyes="grand", pr=4.0, mouth="fige", brow=-.8, browUp=6, look=(0, -5)) if t < 33.78 else dict(eyes="clos", mouth="ouf", brow=-.8, browUp=4); kw = dict(lean=.42 * w, feet=((-.55, 0), (.70 + .5 * un, -.2 * un)), lift=(0, .95 * un), toe=(0, -20 * un), head=(-5, 0, 10 * w), squash=.5 * smooth(33.8, 34.3, t)); pa = (.22 * w, 0, 16 * w); bal = .5 + 2.5 * math.exp(-1.6 * a); cam((lerp(-1.0, .3, u), lerp(-13.0, -11.0, u), 2.6), (0, 0, 3.75), 34, lerp(4, 0, u))
        elif n == 18:
            k = spring(t - 34.72, 2.4, 6); f = dict(eyes="joie" if t < 35.9 else "oval", mouth="sourire", brow=-.2, browUp=5, blush=.5, look=(0, 0)); kw = dict(squash=-.5 * k, head=(-9, 0, 5 * math.sin(t * 6) * (t < 36.1))); etoiles(s, t, 34.78, ((-1.5, -.9, 5.2), (1.5, -.9, 5.0), (-1.7, -.9, 3.9), (1.75, -.9, 3.7)), 1.1, .5); cam((lerp(.5, 0, u), lerp(-7.4, -6.5, u), 3.8), (0, 0, 4.35), 34, 0, 3.4)
        elif n == 20: q = smooth(39.72, 39.92, t); f = dict(eyes="oval", top=.10 + .20 * q, brow=-.3, browUp=2, mouth="plate", look=(4, 7)); kw = dict(head=(lerp(-4, 13, q), 16 * q, 0)); s["splat"] = 1; cam((lerp(.6, .3, u), lerp(-10.6, -9.9, u), 3.4), (.2, 0, 3.0), 34, -2)
        else: f = dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0)); kw = dict(head=(-1, 0, 0)); pa = (0, 0, 0); bal = 0; s["splat"] = 1; cam((0, lerp(-6.4, -4.9, smooth(0, 1, u)), 4.1), (0, 0, 4.35), 36, 0, 3)
        if n > 17: z = s_hip(n) + 1.52; kw["hands"] = [(-2.62, -.80, z), (2.10, -1.0, z)]
        if n > 18: kw["feet"] = ((-.80, 0), PIED)
        s["B"] = porte_tout(t if n != 21 else 40.55, x, 0, 0, s_hip(n), face=f, **kw); s["charge"] = charge(t, 6, 1e-3, pa, bal, troue=n > 18); s["dernier"] = n > 18
    elif n == 19:     # le dernier sac
        s["maison"] = (0, 3.6, 180, 84); O["sol"] = [(0, 0, 0)]; k = smooth(CRAC, CRAC + .10, t) * .35 + .65 * smooth(37.3, 37.95, t); s["B"] = porte_tout(36.5, 0, 0, 0, 1.70, feet=((-.80, 0), PIED), hands=[(-2.62, -.80, 3.22), (2.10, -1.0, 3.22)], face=dict(eyes="joie", mouth="sourire")); s["charge"] = charge(t, 6, 1e-3, (0, 0, 0), .12 * (t > CRAC), troue=k); s["dernier"] = True
        q = clamp((t - 38.02) / (SPLATCH - 38.02)); s["oeuf"] = (q ** 1.7, 60 * q) if t < SPLATCH and t > 37.72 else None; s["splat"] = spring(t - SPLATCH, 3, 9) if t >= SPLATCH else 0; z = q ** 1.4; im = kick(t - SPLATCH, 9, 7)
        if t > SPLATCH:
            v = (t - SPLATCH) / .34
            if v < 1: s["souffle"] = [(1.72 + 1.1 * v * math.cos(i * .9), -1.7 - .3 * v, .75 + 1.5 * v * (1 + .3 * (i % 2)) - 1.9 * v * v, .085 * (1 - v)) for i in range(7)]
        cam((lerp(2.7, 2.3, u), lerp(-7.0, -5.6, z), lerp(1.75, 1.35, z)), (1.72, -.8, lerp(1.75, .75, z)), 36, lerp(-3, 3, u), 3.4); sh[2] = .06 * im
    s["shake"] = sh; return s


def build():
    import bpy
    import courses3d_formes as C
    import tribunal3d_formes as T
    import ville3d_formes as F
    o = R.V_build(); sc = bpy.context.scene
    S = [C.sac("#5cc4b4", seed=1), C.sac("#d9a866", True, 0), C.sac("#ffd45c", seed=2), C.sac("#f6f3ee", seed=0), C.sac("#f48fb1", seed=2), C.sac("#d9a866", True, 1)]; o["sacs"] = S       # 0-2 à gauche, 3-5 à droite ; le 5 est le dernier
    o["eau"], o["past"], o["oeuf"], o["splat"], o["trou"] = C.pack(), C.pasteque(), C.oeuf(), C.flaque(), C.dechirure()
    o["facade"], o["porte"], o["piece"] = C.facade(), C.porte(), C.piece(); o["mur"] = C.mur(); o["pre"] = [q for q in bpy.data.objects if q.name.split(".")[0] in ("fleur", "brins", "pierre", "terre")]; o["obj"] = dict(sol=[C.sol()], bulle=[T.bubble("2 VOYAGES", "#2f7fe0")])
    tm = bpy.data.materials.new("traits"); tm.use_nodes = True; o["traitsM"] = tm.node_tree.nodes["Principled BSDF"]; o["traits"] = [F.cube(.085, .06, .42, tm, r=.03) for _ in range(9)]
    l = bpy.data.lights.new("rouge", "AREA"); l.color = (1, .10, .05); l.size = 3; o["rouge"] = bpy.data.objects.new("rouge", l); sc.collection.objects.link(o["rouge"])
    o["filets"] = [F.cube(1, .02, .04, F.mat("#ffffff", .9, .6), r=.008) for _ in range(12)]
    for q in o["traits"] + o["filets"]: q.visible_shadow = False
    return o


def apply(o, t):
    from mathutils import Matrix, Vector
    import courses3d_formes as C
    import ville3d_formes as F
    s = state(t); T0 = s.get("ts", t)
    for k in ("B", "L"):
        P, on = o[k], s[k] is not None
        for q in R.pieces(P): q.hide_render = not on
        if on: P.pose(s[k])
        for q in P.pegs + [P.beam.o] + list(P.blocks.values()): q.hide_render = True
    B, c = o["B"], s["charge"]; pose = s["obj"].get("sacs") or [None] * 6; w = [None] * 6
    for i in range(6):
        b = o["sacs"][i]; e = pose[i] if i < len(pose) else None
        if c:
            ordre = (i % 3) * 2 + (i // 3); e = None
            if ordre < c["n"]:
                p = B.bras[i // 3][int((len(B.bras[i // 3]) - 1) * (.34, .68, .99)[i % 3])]; bal = c["bal"]; k = 1; dz = 0
                if c.get("pop"): k = clamp((t - SACS[ordre] + .10) / .10); dz = 1.6 * (1 - k)
                st = 1 + (c.get("tire", 0) if i == 5 else 0); q = 1 if i > 2 else -1; e = (p[0], p[1], p[2] + dz, 5 * bal * wob(t, 1.7, i), 6 * bal * wob(t, 1.5, i + 3), q * (52, 40, 26)[i % 3], (1 / st ** .5 * .96, .96, st * .96)); w[i] = p
        b.hide_render = e is None
        if e: F.place(b, *e)
    eau = c and c["eau"]; o["eau"].hide_render = not eau
    if eau: hip = s["B"]["hip"]; o["eau"].matrix_basis = B.M @ Matrix.Translation((s["B"].get("lean", 0) * .8, -1.06, hip + 1.42 + eau)) @ Matrix.Rotation(math.radians(3 * wob(t, 1.4)), 4, "Y")
    p = c and c["past"]; o["past"].hide_render = not p
    if p: o["past"].matrix_basis = B.headM @ Matrix.Translation((p[0], 0, 2.20 + p[1] - .10 * abs(p[0]))) @ Matrix.Rotation(math.radians(p[2]), 4, "Y")
    # Dernier sac : trou au fond, œuf, flaque sur la basket
    tr = float(c.get("troue", 0) or 0) if c else 0; o["trou"].hide_render = tr < .02; f1 = s["B"]["feet"][1] if s["B"] and s["B"].get("feet") else (0, 0)
    if tr >= .02: o["trou"].matrix_basis = o["sacs"][5].matrix_basis @ Matrix.Translation((0, -.385, -C.BAS + .20)) @ Matrix.Diagonal((tr, 1, tr, 1))
    e = s.get("oeuf"); o["oeuf"].hide_render = e is None
    if e: m = o["sacs"][5].matrix_basis @ Vector((0, 0, -C.BAS + .10)); F.place(o["oeuf"], lerp(m.x, f1[0] + .05, e[0]), lerp(m.y - .30, f1[1] - .62, e[0]), lerp(m.z, .80, e[0]), e[1], 20, 0, 1.05)
    k = s.get("splat", 0); o["splat"].hide_render = not k
    if k: F.place(o["splat"], f1[0] + .06, f1[1] - .55, .60, 12, 0, 13, (k, k, max(.3, k)))
    m = s["maison"]
    for q in ("facade", "porte", "piece"): o[q].hide_render = m is None
    if m:
        M = Matrix.Translation((m[0], m[1], 0)) @ Matrix.Rotation(math.radians(m[2]), 4, "Z"); o["facade"].matrix_basis = M; o["piece"].matrix_basis = M; o["piece"].hide_render = o["facade"].hide_render = abs(m[2]) > 90; o["mur"].matrix_basis = Matrix.Translation((m[0], m[1], 0))
        dedans = abs(m[2]) > 90; o["porte"].matrix_basis = M @ Matrix.Translation((-C.PW / 2 + .05, 0, 0)) @ Matrix.Rotation(math.radians(m[3] * (1 if not dedans else 1.05)), 4, "Z")
    dedans = bool(m) and abs(m[2]) > 90; o["mur"].hide_render = not dedans
    for q in o["pre"]: q.hide_render = dedans and (q.location.y < 4.5 or q.name.startswith("terre"))
    for q in o["pre"]:
        if q.name.startswith("brins"): q.hide_render = dedans
    for k, L in o["obj"].items():
        W = s["obj"].get(k) or []
        for i, b in enumerate(L):
            b.hide_render = i >= len(W)
            if i < len(W): F.place(b, *W[i])
    q = s.get("traits")
    for i, b in enumerate(o["traits"]):
        b.hide_render = q is None
        if q: a = (60 + 15 * (i // 2)) * (1 if i % 2 else -1) if q[5] == "#ff3b28" else -84 + 21 * i; x, y, z, r, l, _ = q; A = math.radians(a); F.place(b, x + r * math.sin(A), y, z + r * math.cos(A), 0, a, 0, (1, 1, max(.05, l)))
    if q: h = F.lin(q[5]); o["traitsM"].inputs["Base Color"].default_value = h; o["traitsM"].inputs["Emission Color"].default_value = h; o["traitsM"].inputs["Emission Strength"].default_value = .9
    r = s.get("rouge", 0); l = o["rouge"]; l.hide_render = r < .02
    if r >= .02: l.data.energy = 170 * r; X = s["cam"][1][0]; l.matrix_basis = Matrix.Translation((X - 4.5, -4, 5.2)) @ Vector((4.5, 4, -.8)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    f = s.get("filets")
    for i, b in enumerate(o["filets"]):
        b.hide_render = not f
        if f: q = (i * .381 + t * 2.6) % 1; F.place(b, f[0] + 2.5 - 8 * q, -1.8 - (i % 3) * .6, 1.2 + (i * 1.7) % 5.2, 0, 0, 0, (1.4 + (i % 3) * .6, 1, 1))
    for nom in ("dust", "souffle"):
        for i, b in enumerate(o[nom]):
            v = s[nom][i] if i < len(s[nom]) else None; b.hide_render = v is None or v[-1] < .01
            if not b.hide_render: F.place(b, *v[:3], 0, 0, 0, v[3])
    for i, b in enumerate(o["motes"]):
        b.hide_render = not s.get("motes")
        if s.get("motes"): v = .7 + .9 * ((i * .37) % 1); F.place(b, ((i * 1.93 + v * T0) % 5) - 2.5, -1.4 + (i * .61) % 2.6 - 1.0, 2.6 + (i * 1.37) % 3.6 + .12 * math.sin(3 * T0 + i), 0, 0, 0, .009 + .012 * ((i * .73) % 1))
    for i, b in enumerate(o["star"]):
        b.hide_render = i >= len(s["star"]) or s["star"][i][3] < .01
        if not b.hide_render: x, y, z, q, a = s["star"][i]; F.place(b, x, y, z, 0, a, 0, .58 * q)
    o["mini"].hide_render = o["old"].o.hide_render = True
    for b in o["skid"]: b.hide_render = True
    V.decor(o, s, T0)


def flou(a, t):
    """Zoom flou du raccord et éclair blanc du passage au plein soleil."""
    from PIL import Image
    z = state(t)["zoom"]
    if z > .03:
        im = Image.fromarray(a); H, W = a.shape[:2]; acc = np.zeros(a.shape, np.float32); n = 14
        for i in range(n): q = .11 * z * i / n; acc += np.asarray(im.resize((W, H), Image.BILINEAR, (W * q / 2, H * q / 2, W * (1 - q / 2), H * (1 - q / 2))), np.float32)
        a = (acc / n).astype(np.uint8)
    e = .85 * (1 - (t - 4.20) / .14) if 4.20 <= t < 4.34 else 0
    if e > 0: a = a.copy(); a[..., :3] = (a[..., :3] + (255 - a[..., :3]) * e).astype(np.uint8)
    return a.copy()


V.__dict__.update(TOTAL=TOTAL, MOTS=MOTS, SILENCES=SILENCES, GRAND={"non": 1.5, "bascule": 1.35, "pastèque": 1.15, "raté": 1.5, "tout": 1.2, "zéro": 1.2}, state=state, apply=apply, build=build, flou=flou)

if __name__ == "__main__":
    V.main()
