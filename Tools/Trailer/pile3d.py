"""
Sketch 3D « La pile de téléphones » : 44,2 secondes verticales qui bouclent, dans le style de « Dans cette ville » (ville3d.py).

  python3 Tools/Trailer/pile3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-1325 ou 0-1325/2:1>
  python3 Tools/Trailer/pile3d.py montage <dossier> <son.wav> <sortie.mp4>
Son : pile_son.py. Accessoires et figurants : pile3d_formes.py. Poses communes : tribunal3d.py.
"""
import math

import numpy as np

import tribunal3d as R
import ville3d as V
from tribunal3d import chute, corps, sueur
from ville3d import FPS, clamp, kick, lerp, ronds, smooth, spring, wob

TOTAL = 1326
TOP = 2.15
# Voix : prise, bornes dans le fichier, instant à l'image, accélération
VOIX = [("v1", .10, 1.04, .10, 1.12), ("v1", 1.38, 2.98, 1.10, 1.12), ("v1", 3.20, 4.62, 2.66, 1.12), ("v2", .03, 1.38, 4.25, 1.10), ("v2", 1.69, 2.71, 5.72, 1.10), ("v2", 2.86, 3.27, 6.78, 1.10), ("v2", 3.61, 5.52, 7.75, 1.10), ("v2", 5.87, 6.74, 9.80, 1.08),
        ("v3", .03, .97, 11.10, 1.08), ("v3", 1.43, 1.71, 12.45, 1.0), ("v3", 2.14, 3.01, 13.75, 1.08), ("v3", 3.30, 4.90, 14.85, 1.06), ("v3", 5.07, 5.70, 16.85, 1.08), ("v3", 5.84, 7.02, 17.55, 1.08),
        ("v4", .03, .70, 20.15, 1.08), ("v4", .74, 1.51, 21.00, 1.08), ("v4", 1.66, 3.84, 21.95, 1.12), ("v4", 4.24, 6.04, 24.15, 1.12), ("v4", 6.04, 7.85, 25.85, 1.12),
        ("v5", .08, 1.55, 27.95, 1.10), ("v5", 1.89, 2.64, 29.75, 1.05), ("v5", 2.93, 3.73, 30.75, 1.05), ("v5", 3.95, 5.19, 31.80, 1.08), ("v5", 5.67, 6.52, 33.45, 1.0), ("v5", 6.79, 8.60, 34.50, 1.12),
        ("v6", .16, .86, 36.85, 1.05), ("v6", 1.26, 1.98, 37.95, 1.0), ("v6", 2.33, 4.33, 39.25, 1.08), ("v6", 4.42, 4.89, 41.20, 1.0), ("v6", 5.21, 5.58, 43.72, 1.0)]
# Mots : prise, instant dans le fichier ; « * » : en jaune
DITS = {"v1": "dans .11 cette .33 ville .56 regarder* 1.40 ton* 1.86 téléphone* 2.02 à 2.44 table 2.55 peut 3.22 ruiner* 3.42 ton* 3.80 compte* 3.94 en* 4.15 banque* 4.28",
        "v2": "pacte .05 sacré .40 entre .80 potes 1.00 tous 1.71 les 1.82 téléphones* 1.95 en* 2.33 pile* 2.48 au 2.88 milieu 2.97 le 3.63 premier* 3.80 qui* 4.12 craque* 4.26 et 4.62 retourne 4.78 l'écran 5.10 paye* 5.89 toute* 6.14 l'addition* 6.34",
        "v3": "dix .05 minutes .35 passent .60 puis 1.45 une 2.16 notification* 2.30 la 3.32 main* 3.50 de 3.68 Basile 3.80 part 4.10 toute* 4.34 seule* 4.54 mais 5.09 en 5.24 face 5.42 personne* 5.86 ne* 6.30 cligne* 6.45 des* 6.66 yeux* 6.80",
        "v4": "puis .05 deux* .27 puis .78 dix* 1.04 la 1.70 table 1.96 tremble 2.26 tellement 2.70 qu'elle 3.06 va* 3.26 décoller* 3.42 tu 4.26 veux 4.35 juste 4.50 savoir 4.75 si 5.06 c'est 5.22 urgent* 5.41 ou 6.07 un 6.20 mème* 6.36 éclaté* 6.58 envoyé 6.98 par 7.32 ton 7.46 pote 7.60",
        "v5": "l'addition* .12 fait .64 déjà .76 trois* 1.00 mètres* 1.19 il 1.91 résiste* 2.06 il 2.95 résiste* 3.08 jusqu'à 3.97 la 4.29 notif* 4.38 fatale* 4.74 sa* 5.70 mère* 5.98 par 6.81 pur 6.98 réflexe* 7.22 il 7.83 retourne* 7.94 l'écran* 8.28",
        "v6": "le .18 message .38 t'as* 1.28 pensé* 1.40 au* 1.63 pain* 1.74 en 2.35 face 2.50 ils 2.97 commandent 3.10 direct 3.50 le 3.72 dessert* 3.90 en* 4.46 double* 4.64 et 5.23"}
BZZ, DING, FLIP = 13.15, 33.05, 35.62     # première vibration, notif fatale, écran retourné
MOTS, SILENCES = [], []; V.JAUNE.clear()
for i, (f, a, b, at, k) in enumerate(VOIX):
    w = DITS[f].split()
    for m, q in zip(w[::2], w[1::2]):
        if a - .02 <= float(q) < b:
            MOTS.append((m.strip("*"), round(at + (float(q) - a) / k, 3)))
            if m.endswith("*"): V.JAUNE.add(MOTS[-1][1])
    end = at + (b - a) / k; nxt = VOIX[i + 1][3] if i + 1 < len(VOIX) else TOTAL / FPS
    if at == 12.45: MOTS.append(("bzzz", BZZ)); V.JAUNE.add(BZZ); SILENCES += [(round(end, 3), BZZ), (BZZ + .45, nxt)]
    elif nxt - end > .16: SILENCES.append((round(end, 3), nxt))
CUTS = [0, 2.60, 4.10, 5.62, 7.55, 8.55, 9.65, 10.95, 12.35, 14.70, 16.60, 18.75, 20.0, 21.88, 24.05, 25.02, 27.75, 29.62, 31.66, 33.38, 34.42, 36.66, 37.86, 39.14, 40.34, 42.0, 43.10, 44.20]
CLAC = (5.80, 6.12, 6.44, 6.98)
RAF = [20.12 + .30 * i for i in range(2)] + [20.98 + .19 * i for i in range(35)]       # rafale de vibrations
COUPES = (40.50, 40.70, 40.90, 41.24, 41.42, 41.60)
PILE = [(.03, .02, 4), (-.04, .05, -9), (.05, -.02, 7), (0, .03, -4)]      # du bas vers le haut : la dernière est celle de Basile
VER = [(-1.95, -.75), (-1.75, .85), (1.75, .85), (1.95, -.75)]


def assis(x, y, yaw=0, hip=1.30, **k):
    """Assis sur un banc, mains posées sur la table."""
    p = corps(x, y, yaw, hip, feet=((-.60, -.85), (.60, -.85)), hands=[(-.86, -1.35, TOP + .14), (.86, -1.35, TOP + .14)]); p.update(k); return p


def croises(t, x, y, yaw, i, **k):
    p = assis(x, y, yaw, hands=[(.52, -.98, 2.50), (-.50, -1.12, 2.30)], head=(5, 0, 1.5 * math.sin(t * 2 + i)), face=dict(eyes="oval", top=.36, slant=.8, brow=1.2, browUp=-3, mouth="plate")); p.update(k); return p


def duel(t, i, **k):
    """Regard de western : yeux plissés, immobile."""
    return dict(eyes="oval", top=.44, low=.14, slant=.8, brow=1.3, browUp=-4 + (2.5 if (t * 1.3 + i * .37) % 1 > .86 else 0), mouth="plate", **k)


def table_large(t, s, fb, fl, fc, fd, **k):
    """Les quatre amis autour de la table, vus de face."""
    def cote(q, f):      # bout de table : mains posées sur le plateau, corps tourné vers nous
        x, y, yaw = q * 3.75, .15, -q * 46; A = math.radians(yaw); f = dict(f)
        if "hands" not in f: f["hands"] = [(math.cos(A) * (wx - x) + math.sin(A) * (wy - y), -math.sin(A) * (wx - x) + math.cos(A) * (wy - y), TOP + .14) for wx, wy in (((q * 2.2, -.95), (q * 2.05, .45)) if q < 0 else ((q * 2.05, .45), (q * 2.2, -.95)))]
        return assis(x, y, yaw, **f)
    s["B"], s["L"] = cote(-1, fb), cote(1, fl); s["C"], s["D"] = assis(-1.90, 2.4, 6, **fc), assis(1.90, 2.4, -6, **fd)


def secousse(t, evs, d=11.0):
    """Force de vibration à l'instant t."""
    return max([math.exp(-d * (t - h)) if t >= h else 0 for h in evs] or [0])


def pile(s, t, force=0, n=4, lit=0):
    """Pile de téléphones face cachée au milieu de la table."""
    for i in range(n):
        x, y, a = PILE[i]; j = force * (.4 + .35 * i); z = TOP + .065 + .135 * i + .10 * j * abs(math.sin(t * 61 + i))
        s["obj"][f"tel{i}"] = [(x + .035 * j * wob(t, 17, i), y + .03 * j * wob(t, 19, i + 3), z, 90 + 5 * j * wob(t, 15, i), 5 * j * wob(t, 16, i + 5), a + 7 * j * wob(t, 9, i), .92)]
    s["lueur"] = lit


def verres(s, t, force=0, qui=range(4)):
    s["obj"]["verres"] = [(VER[i][0], VER[i][1], TOP + .16 * force * abs(math.sin(t * 34 + i * 2)), 8 * force * wob(t, 11, i), 8 * force * wob(t, 12, i + 4), 40 * i, .95) if i in qui else None for i in range(4)]


def traits(s, x, y, z, t, h, col, r=.75, d=.30):
    """Petits traits de vibration en éventail, qui s'écartent puis disparaissent."""
    k = (t - h) / d
    if 0 <= k < 1: s["traits"] = (x, y, z, r + .55 * k, math.sin(math.pi * min(1, .25 + .75 * k)), col)


def state(t):
    n = max(i for i, c in enumerate(CUTS[:-1]) if t >= c - 1e-6); u = (t - CUTS[n]) / (CUTS[n + 1] - CUTS[n]); a = t - CUTS[n]
    s = dict(shot=n, warm=0, dust=[], souffle=[], star=[], fstop=5, obj={}, zoom=0, file=0, B=None, L=None, C=None, D=None, S=None); sh = [0, 0, 0]; O = s["obj"]; O["table"] = O["bancs"] = [(0, 0, 0)]
    def cam(p, q, lens=34, roll=0, f=5): s["cam"] = (p, q, lens, roll); s["fstop"] = f
    raf = secousse(t, RAF) if 20.0 <= t < 27.75 else 0; Y = 2.35      # place de face, derrière la table
    if n in (0, 26):      # accroche au couchant
        reel = t; t = t - TOTAL / FPS if n else t; s["ts"] = t; k = clamp(t / 2.6, -.2, 1); z = lerp(1, .87, k); amp = lerp(.018, .010, smooth(.2, .7, t)); q = smooth(.15, 2.5, t); v = secousse(t, (.20, 1.02, 1.84), 7)
        f = dict(mouth="plate", top=.40 if t < 1.0 else .47, low=.14, slant=1.0, brow=1.35, browUp=-5 if t < 1.0 or t > 1.2 else -3, look=(0, 4))
        if n and reel < 43.36: f = dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0))
        elif n and reel < 43.50: f = dict(eyes="clos", mouth="plate", brow=.6, browUp=-3)
        s["B"] = assis(0, Y, 0, head=(9, 0, 1.2 * math.sin(t * 1.7)), face=f, drops=[(-.47 - .03 * math.sin(q * 3), -.69, lerp(.90, .22, q), .19, 0)], hands=[(-1.12, -1.18, TOP + .15), (1.12, -1.18, TOP + .15)])
        O["tel3"] = [(.02 * v * wob(t, 17), -.12, TOP + .07 + .05 * v * abs(math.sin(t * 60)), 90 + 4 * v * wob(t, 15), 4 * v * wob(t, 16, 2), -6 + 5 * v * wob(t, 9), 1.0)]
        for h in (.20, 1.02, 1.84): traits(s, 0, -.12, TOP + .12, t, h, "#ff3b28", .72, .42)
        s["lueur"] = (.35 + .65 * v) * (1 if t > -.7 else 0); s["warm"] = smooth(43.14, 43.46, reel) if n else 1; s["zoom"] = 1 - clamp((reel - 43.10) / .16) if n else 0; zz = 1 + (.45 * (1 - smooth(43.10, 43.36, reel)) if n else 0); s["motes"] = True; s["portrait"] = 1
        cam((-.22, 2.35 - 6.7 * z * zz, 3.10), (0, 1.9, 3.36), 40, 1.6 * k, 2.6); sh = [amp * wob(t, 6, 1), 0, amp * wob(t, 7, 4)]
    elif n == 1:      # plan large au couchant
        s["warm"] = 1; v = secousse(t, (2.70, 3.30), 6); f = lambda i: dict(face=duel(t, i), head=(6, 0, 0)); table_large(t, s, dict(face=dict(eyes="grand", pr=4.4, mouth="vague", brow=-.8, browUp=5, look=(round(4 * math.sin(a * 9)), 2)), head=(4, 6 * math.sin(a * 6), 0)), f(1), f(2), f(3)); pile(s, t, v, 4, .4 + .6 * v); verres(s, t, .4 * v); s["lueurcol"] = 0
        for h in (2.70, 3.30): traits(s, 0, -.1, TOP + .5, t, h, "#ff3b28", .8, .4)
        cam((lerp(-1.6, -.7, u), lerp(-16.4, -14.9, u), 3.6), (0, 0, 3.30), 34, -2)
    elif n == 2:      # terrasse en plein soleil : le pacte
        sg = lambda i: .10 * abs(math.sin(t * 7 + i)); g = lambda i, m="coin": dict(face=dict(eyes="oval", top=.20, slant=.5, brow=.8, browUp=1, browAsym=4, mouth=m), head=(2, 0, 4 * math.sin(t * 4 + i)))
        hd = lambda i: [(-.86, -1.35, TOP + .14), (.70, -1.30, TOP + 1.25 + sg(i))]; q = [g(i, m) for i, m in enumerate(("sourire", "coin", "coin", "sourire"))]; [e.update(hands=hd(i)) for i, e in enumerate(q)]; table_large(t, s, *q); verres(s, t)
        s["tenus"] = [("B", 1, 3), ("L", 1, 2), ("C", 1, 0), ("D", 1, 1)]; cam((lerp(2.4, .5, smooth(0, .9, u)), lerp(-16.6, -15.4, u), 4.2), (0, 0, 3.15), 34, 1)
    elif n == 3:      # les téléphones s'empilent
        pl = sum(t >= h for h in CLAC); arr = []
        for i, h in enumerate(CLAC):
            x, y, r = PILE[i]; ax, ay = ((-1.9, 2.0), (1.9, 2.0), (3.0, -.2), (-3.0, -.2))[i]; k = clamp((t - h + .24) / .24); z = TOP + .065 + .135 * i
            O[f"tel{i}"] = [(lerp(ax * .62, x, k), lerp(ay * .62, y, k), z + 1.5 * (1 - k ** 2.4) + .03 * kick(t - h, 14, 8), 90, 0, r + 60 * (1 - k) * (1 if ax > 0 else -1), .92)] if t > h - .30 else [(ax * .72, ay * .62, TOP + 1.55, 90, 0, r + 60 * (1 if ax > 0 else -1), .92)]
            sh[2] += .07 * kick(t - h, 10, 7); traits(s, 0, -.1, TOP + .12 + .13 * i, t, h, "#ffffff", .85, .20)
            q = clamp((t - h) / .28); arr.append((lerp(ax * .62, x, k) * (1 - q) + ax * .80 * q, lerp(ay * .62, y, k) * (1 - q) + ay * .72 * q, z + 1.5 * (1 - k ** 2.4) + .16 if t < h else TOP + .32 + .5 * math.sin(math.pi * q) * (q < 1)))
        s["monde"] = {"C": (0, arr[0]), "D": (1, arr[1]), "L": (0, arr[2]), "B": (1, arr[3])}; g = lambda i: dict(face=duel(t, i, look=(0, 4)), head=(12, 0, 0)); table_large(t, s, g(0), g(1), g(2), g(3)); verres(s, t, .5 * sum(kick(t - h, 9, 5) for h in CLAC) if pl else 0)
        z = smooth(.55, 1, u); cam((lerp(.5, .15, u), lerp(-5.2, -3.7, z), lerp(9.0, 7.6, z)), (0, lerp(-.1, -.15, z), TOP), 34, lerp(-5, 3, u), 5)
    elif n == 4:      # duel de regards : Basile
        s["B"] = assis(0, Y, 0, face=duel(t, .3), head=(3, 0, 0)); pile(s, t); cam((lerp(-.7, .7, u), -2.3, 3.95), (0, Y, 3.86), 40, -2, 2.4)
    elif n == 5:      # en face
        s["L"] = assis(0, Y, 0, face=duel(t, .55), head=(3, 0, 0)); s["C"] = assis(-2.65, Y + 1.2, 14, face=duel(t, .8), head=(3, 0, 0)); s["D"] = assis(2.65, Y + 1.2, -14, face=duel(t, .2), head=(3, 0, 0)); pile(s, t); cam((lerp(.8, -.7, u), -4.0, 3.9), (0, Y, 3.70), 34, 2, 2.8)
    elif n == 6:      # hochement synchrone
        q = kick(t - 10.42, 4.5, 1.5); g = lambda i: dict(face=duel(t, i), head=(4 + 24 * q, 0, 0)); table_large(t, s, g(0), g(0), g(0), g(0)); pile(s, t); verres(s, t); cam((0, lerp(-15.6, -14.4, u), 3.5), (0, 0, 3.2), 34)
    elif n == 7:      # dix minutes plus tard
        lk = 6 * math.sin(t * 5.2); s["B"] = assis(0, Y, 0, hands=[(-.42, -.98, 2.72), (.90, -1.35, TOP + .14 + .09 * max(0, math.sin(t * 21)))], head=(5, 7 * math.sin(t * 2.6), -7), face=dict(eyes="oval", top=.30, slant=-.2, brow=-.2, browUp=1, mouth="plate", look=(round(lk * .55, 1), 1))); pile(s, t); cam((.3, lerp(-4.4, -3.7, u), 3.9), (0, 1.6, 3.40), 36, 1.5, 3)
    elif n == 8:      # un seul bzzz
        v = secousse(t, (BZZ, BZZ + .10, BZZ + .20, BZZ + .30), 9); f = dict(eyes="oval", top=.30, brow=0, mouth="plate", look=(0, 3)) if t < BZZ + .05 else dict(eyes="grand", pr=round(lerp(5.4, 3.6, clamp((t - BZZ) * 4)), 1), mouth="oh", brow=-.8, browUp=7, look=(0, 6))
        s["B"] = assis(0, Y, 0, face=f, head=(12 - 10 * smooth(BZZ, BZZ + .1, t), 0, 0), up=.22 * math.sin(math.pi * clamp((t - BZZ) / .22))); pile(s, t, v, 4, v); verres(s, t, .35 * v); s["lueurcol"] = 1
        for h in (BZZ, BZZ + .24): traits(s, 0, -.1, TOP + .42, t, h, "#ffd23f", .85, .26)
        k = smooth(BZZ + .4, BZZ + 1.3, t); cam((lerp(1.2, .7, u), lerp(-4.9, -4.3, u), lerp(2.75, 3.05, k)), (0, .8, lerp(2.72, 3.10, k)), 34, -3, 2.8); sh[2] = .05 * v * wob(t, 12)
    elif n == 9:      # la main part toute seule
        k = smooth(14.85, 16.3, t); cr = k * 1.0 + .05 * math.sin(t * 16) * (k < 1); s["B"] = assis(0, Y, 0, lean=.12 * k, face=dict(eyes="grand", pr=4.2, mouth="vague", brow=-1, browUp=6, look=(4 if t < 15.3 else round(4 + wob(t, 8)), 7), blush=.4), head=(10, 14, 4), drops=sueur(t, .7), hands=[(-.95, -1.25, TOP + .14), (lerp(1.35, .55, cr), lerp(-1.20, -2.02, cr), TOP + .15 + .10 * abs(math.sin(t * 11)) * (k < 1) + .42 * smooth(.5, 1, k))])
        pile(s, t, 0); cam((lerp(2.7, 1.9, u), lerp(-4.7, -4.0, u), 4.3), (.15, 1.0, 3.12), 34, -4, 3.2)
    elif n == 10:     # en face, personne ne cligne des yeux
        k = clamp(a / .20); e = (1 - k) ** 2; f = lambda i: dict(eyes="grand", pr=5.6, mouth="plate", brow=1.2, browUp=-1, look=(0, 0)); s["L"] = croises(t, 0, Y, 0, 0, face=f(0)); s["C"] = croises(t, -2.65, Y + 1.2, 14, 1, face=f(1)); s["D"] = croises(t, 2.65, Y + 1.2, -14, 2, face=f(2)); pile(s, t); z = smooth(17.4, 18.7, t)
        cam((-7.0 * e, lerp(-5.4, -4.2, z), 3.9), (-9.0 * e, Y, 3.62), 34, 0, 3.2); s["file"] = 1 - k
    elif n == 11:     # sifflotement innocent
        k = clamp(a / .16); s["B"] = assis(0, Y, 0, lean=-.06, hands=[(-1.3, .1, 2.0), (lerp(.55, 1.3, k), lerp(-2.02, .1, k), lerp(2.6, 2.0, k))], face=dict(eyes="oval", mouth="ouf", brow=-.4, browUp=6, look=(3.2, -5)), head=(-13, 20, 6 * math.sin(t * 7)), squash=.12 * math.sin(t * 14)); pile(s, t)
        O["note"] = [(1.35 + .25 * math.sin(4 * (a - h)) + .4 * (a - h), 1.2, 4.35 + 1.0 * (a - h), 0, 14 * math.sin(6 * (a - h)), 0, .85 * math.sin(math.pi * clamp((a - h) / .75)) ** .5) if 0 < a - h < .75 else None for h in (.18, .52, .80)]; cam((-.6, lerp(-4.4, -4.0, u), 3.7), (.2, 1.6, 3.55), 34, 2, 3)
    elif n == 12:     # deux, puis dix : la pile sautille
        s["B"] = assis(0, Y, 0, face=dict(eyes="grand", pr=round(lerp(4.6, 3.0, u), 1), mouth="vague" if t < 21 else "fige", brow=-.9, browUp=6, look=(0, 6)), head=(8, 0, 3 * raf * wob(t, 12)), hands=[(-1.05, -1.2, TOP + .15), (1.05, -1.2, TOP + .15)]); g = raf * (1 if t < 20.95 else 1.7); pile(s, t, g, 4, raf); verres(s, t, .8 * raf); s["lueurcol"] = 1
        for h in RAF: traits(s, 0, -.1, TOP + .42, t, h, "#ffd23f", .85, .24)
        cam((lerp(-1.3, -.6, u), lerp(-4.4, -3.7, u), 3.1), (0, .7, 2.95), 34, 3, 2.8); sh = [.03 * raf * wob(t, 13), 0, .05 * raf * wob(t, 12, 3)]; s["rouge"] = raf
    elif n == 13:     # la table va décoller
        k = smooth(22.2, 23.9, t); j = .5 + .5 * k; up = k * (.10 + .16 * abs(math.sin(t * 27))); O["table"] = [(.05 * j * wob(t, 12), 0, up, 1.2 * j * wob(t, 11), 1.8 * j * wob(t, 10, 3), 0)]; g = lambda i, m: dict(face=dict(eyes="grand", pr=3.8, mouth=m, brow=-1, browUp=7, look=(round(3 * wob(t, 6, i)), 3)), head=(3 + 3 * wob(t, 10, i), 0, 5 * j * wob(t, 9, i)), up=.06 * j * abs(math.sin(t * 25 + i)), hands=[(-.95, -1.32, TOP + .2 + up), (.95, -1.32, TOP + .2 + up)])
        table_large(t, s, g(0, "fige"), g(1, "oh"), g(2, "cri"), g(3, "oh")); pile(s, t, 1.6 * j, 4, raf); verres(s, t, 1.7 * j); s["lueurcol"] = 1
        for q in [f"tel{i}" for i in range(4)] + ["verres"]: O[q] = [(e[0], e[1], e[2] + up, *e[3:]) for e in O[q]]
        for h in RAF[::2]: ronds(s, t, 0, -.4, h, .8) if h > 22.6 else None
        for h in RAF[::2]: traits(s, 0, -.4, TOP + .5, t, h, "#ffd23f", 1.0, .3)
        cam((lerp(-1.8, -1.0, u), lerp(-15.4, -13.6, u), 1.8), (0, 0, 3.25), 34, 2.5 * wob(t, 2)); sh = [.07 * j * wob(t, 9, 1), 0, .07 * j * wob(t, 10, 5)]; s["rouge"] = raf
    elif n == 14:     # sous la table : genoux qui claquent
        c = math.sin(t * 6.283 * 7); s["B"] = assis(0, Y, 0, 1.30, face=dict(eyes="serre", mouth="dents", brow=.4), feet=((-.52 + .12 * c, -.75), (.52 - .12 * c, -.75)), toe=(-7 * abs(c), -7 * abs(c)), hands=[(-1.18, -.45, 1.16 + .03 * c), (1.18, -.45, 1.16 - .03 * c)]); pile(s, t, 1.4, 4, 0); verres(s, t, 1.2); cam((.9, lerp(-3.9, -3.4, u), 1.35), (0, 2.0, 1.45), 34, -4, 3.4); sh = [.03 * wob(t, 11), 0, .03 * wob(t, 12, 2)]
    elif n == 15:     # urgent, ou un mème éclaté ?
        me = t > 26.10; k = spring(t - 25.18, 2.6, 8) * (1 - smooth(26.0, 26.10, t)); k2 = spring(t - 26.10, 2.4, 7)
        f = dict(eyes="serre" if t < 25.3 else "grand", pr=3.4, mouth="fige", brow=-1, browUp=7, look=(5, -7), blush=1.0, j=round(1.5 * wob(t, 9))) if not me else dict(eyes="oval", top=.36, slant=-.1, brow=.1, browUp=0, browAsym=6, mouth="dents", look=(3.2, -5), blush=1.0)
        s["B"] = assis(-.35, Y, 0, face=f, head=(-3, 12, 3 * wob(t, 7)), squash=.25 + .15 * wob(t, 8), drops=sueur(t, 1.1), hands=[(-1.10, -.9, TOP + .1), (1.10, -.9, TOP + .1)]); pile(s, t, 1.1 * raf + .5, 4, raf); s["lueurcol"] = 1
        O["urgent"] = [(.42, 1.2, 5.80 + .04 * math.sin(t * 6), 0, 5 + 3 * math.sin(t * 12), -6, .74 * k)] if k > .02 else []; O["meme"] = [(1.0, 1.2, 5.85 + .04 * math.sin(t * 5), 0, 3 + 2.5 * math.sin(t * 5), -8, .86 * k2)] if me else []
        cam((.25, lerp(-5.2, -4.7, u), 4.0), (.22, 1.4, 4.28), 34, -1.5, 3.4); sh = [.03 * wob(t, 9), 0, .03 * wob(t, 10, 5)]; s["rouge"] = .8 * raf
    elif n == 16:     # l'addition de trois mètres
        L_ = .8 + 9.4 * smooth(27.95, 29.5, t); s["S"] = corps(0, -2.3, 0, 1.88, face=dict(eyes="joie" if t < 28.9 else "oval", mouth="sourire", brow=.2, browUp=4, look=(0, 0)), head=(-3, 0, 4 * math.sin(t * 5)), hands=[(-.80, -1.05, 3.55), (.80, -1.05, 3.55)]); s["bill"] = (0, -3.40, 3.75, L_)
        g = lambda i: dict(face=dict(eyes="grand", pr=4.2, mouth="oh", brow=-.8, browUp=7, look=(0, 3)), head=(3, 0, 4 * math.sin(t * 5 + i))); table_large(t, s, g(0), g(1), g(2), g(3)); k = smooth(0, .8, u); cam((lerp(2.0, 2.9, u), lerp(-12.0, -15.4, k), lerp(3.6, 4.8, k)), (.1, lerp(-2.6, -4.0, k), lerp(3.3, 2.7, k)), 34, -2)
    elif n == 17:     # il résiste
        k = smooth(30.70, 30.84, t); w = wob(t, 9); s["B"] = assis(0, Y, 0, face=dict(eyes="serre" if k > .5 else "grand", pr=3.6, mouth="dents", brow=.9 if k > .5 else -.6, browUp=-1 if k > .5 else 5, look=(0, 6), blush=.5 + .5 * k, j=round(1.5 * w)), head=(4, 0, 3 * w), squash=.2 + .2 * k * abs(w), drops=sueur(t, .8 + .5 * k), lean=.02 * w, hands=[(-1.0, -1.25, TOP + .16), (1.0, -1.25, TOP + .16)]); pile(s, t, .5, 4, .4); s["lueurcol"] = 1
        cam((lerp(.5, -.3, k), lerp(-4.6, -3.1, k), lerp(3.7, 3.85, k)), (0, 1.8, lerp(3.45, 3.72, k)), 36, lerp(3, -4, k), 2.8); sh = [.02 * wob(t, 10), 0, .02 * wob(t, 11, 4)]; s["rouge"] = .4 + .3 * w
    elif n == 18:     # la notif fatale
        v = secousse(t, (DING, DING + .14), 6) if t > DING else 0; g = smooth(DING - .02, DING + .06, t); pile(s, t, .15 * (t < 32.6) + 1.2 * v, 4, 1.6 * g); s["lueurcol"] = 2; k = spring(t - DING, 2.6, 8)
        s["B"] = assis(0, Y, 0, face=dict(eyes="grand", pr=round(5.0 - 2.0 * g, 1), mouth="plate" if not g else "oh", brow=-.6, browUp=4 + round(4 * g), look=(0, 6)), head=(10, 0, 0), hands=[(-1.05, -1.0, TOP + .15), (1.05, -1.0, TOP + .15)]); O["maman"] = [(.12, .9, 5.12 + .04 * math.sin(t * 6), 0, 3 * math.sin(t * 9), 0, .80 * k)] if k > .02 else []
        for h in (DING, DING + .16): traits(s, 0, -.2, TOP + .42, t, h, "#ffc21a", .9, .4)
        if g: s["star"] = [(x, -.6, z, .6 * math.sin(math.pi * clamp((t - DING) / .33)) ** .6, 90 * (t - DING)) for x, z in ((-1.35, 3.9), (1.4, 3.7))]
        cam((lerp(.5, .1, u), lerp(-5.6, -4.3, smooth(0, .85, u)), 3.7), (0, .8, lerp(2.9, 3.55, smooth(.6, .85, u))), 34, -2, 3.2)
    elif n == 19:     # sa mère
        s["B"] = assis(0, Y, 0, face=dict(eyes="grand", pr=round(lerp(4.6, 2.2, smooth(0, .6, u)), 1), mouth="vague" if t < 33.9 else "oh", brow=-1.1, browUp=8, look=(round(.8 * wob(t, 10), 1), 3)), head=(2, 0, 0), drops=[(-.47, -.69, lerp(.85, .30, u), .19, 0)]); pile(s, t, .3, 4, 1.3); s["lueurcol"] = 2
        cam((0, lerp(-3.0, -1.9, smooth(0, 1, u)), 3.80), (0, Y, 3.90), 38, 0, 2.4)
    elif n == 20:     # le plongeon
        p0, p1 = 34.72, 35.18; k = clamp((t - p0) / (p1 - p0)); e = k * k * (3 - 2 * k); prep = smooth(34.46, 34.64, t) * (1 - k); la = kick(t - p1, 7, 3); fz = min(t, 36.12); fl = smooth(FLIP - .14, FLIP, t)
        pi = 80 * e; s["B"] = corps(lerp(-3.75, -4.85, e), lerp(.15, .1, e), lerp(46, 84, min(1, prep + k * 4)), lerp(1.30 - .12 * prep, 1.88, clamp(k * 3)), up=lerp(0, TOP + .62, e) + 1.0 * math.sin(math.pi * e) - .10 * la, pitch=pi, feet=((lerp(-.6, -.55, e), lerp(-.85, .35 * math.sin(fz * 14) * (k >= 1), e)), (lerp(.6, .55, e), lerp(-.85, -.35 * math.sin(fz * 14) * (k >= 1), e))), toe=(30 * e, 30 * e),
                               head=(-58 * e, 0, 0), face=dict(eyes="grand", pr=3.4 if t < FLIP else 2.4, mouth="cri" if t < FLIP else "oh", brow=-1, browUp=8, look=(0, 0)), hands=[(-lerp(.86, 1.15, e), lerp(-1.2, -.55, e), lerp(2.3, 4.7, e)), (.72, lerp(-1.2, -.75, e), lerp(2.3, 5.9, e))])
        g = lambda i: dict(face=dict(eyes="grand", pr=4.0, mouth="oh" if t < 35.9 else "coin", brow=-.6, browUp=6, look=(0, 2)), head=(-6 * k, 0, 0), up=.25 * math.sin(math.pi * clamp((t - p1 + .02) / .28))); r = g(0); s["L"], s["C"], s["D"] = assis(3.75, .15, -46, **r), assis(-1.90, 2.75, 6, **r), assis(1.90, 2.75, -6, **r)
        pile(s, t, .8 * secousse(t, (p1,), 4), 3 if t > p1 else 4, 1.4 if t < p1 else 0); s["lueurcol"] = 2; vv = clamp((t - p1) / .75); s["obj"]["verres"] = [(-2.3 - 1.5 * vv, -1.2 - 2.2 * vv, TOP + .3 + 5.2 * vv - 8.6 * vv * vv, 300 * vv, 420 * vv, 0, .95) if 0 < vv < .98 else (VER[0][0], VER[0][1], TOP, 0, 0, 0, .95) if vv <= 0 else None, None if k > .4 else (VER[1][0], VER[1][1], TOP, 0, 0, 0, .95), (VER[2][0], VER[2][1], TOP + .3 * abs(la), 0, 14 * la, 0, .95), (VER[3][0], VER[3][1], TOP + .3 * abs(la), 0, 14 * la, 0, .95)]
        if t > p1: O["tel3"] = [(lerp(.35, 1.10, 1), -.05, TOP + lerp(.60, 1.02, fl), lerp(90, 0, fl), 0, lerp(0, -90, fl), .92)]; s["lueur2"] = fl
        s["filets"] = (lerp(-3, 0, k), 1) if p0 < t < p1 + .06 else None; sh[2] = .22 * kick(t - p1, 8, 7)
        for i in range(3): ronds(s, t, -2.6, -.4, p1, .7) if i == 0 else None
        z = smooth(35.45, 35.75, t); cam((lerp(2.6, 4.2, z), lerp(-14.2, -6.4, z), lerp(3.2, 4.5, z)), (lerp(-.9, .15, z), 0, lerp(3.2, 3.2, z)), 34, lerp(-3, 2, z), 4)
    elif n == 21:     # le message ?
        s["B"] = assis(0, Y, 0, face=dict(eyes="grand", pr=4.0, mouth="oh", brow=-.6, browUp=6, look=(round(4 * math.sin(a * 11), 1) if a > .3 else 0, 7)), head=(10, 0, 0), hands=[(-.62, -1.35, 2.62), (.62, -1.35, 2.62)]); O["tel3"] = [(0, Y - 1.72, 2.86, -8, 0, 180, .92)]; s["lueur3"] = 1; pile(s, t, 0, 3, 0)
        f = lambda i: dict(face=dict(eyes="oval", top=.10, brow=-.2, browUp=4, mouth="coin", look=(-3 if i else 3, 4)), head=(4, 0, 0)); s["C"] = assis(-2.45, Y + 1.0, 24, **f(0)); s["D"] = assis(2.45, Y + 1.0, -24, **f(1)); cam((.5, lerp(-4.6, -4.0, u), 3.85), (0, 1.5, 3.45), 34, 2, 3)
    elif n == 22: O["telM"] = [(0, -.8, 5.0, 0, 1.2 * math.sin(t * 3), 0, 2.5 * (1 + .05 * kick(t - 37.95, 7, 4)))]; cam((.35, lerp(-7.7, -7.0, u), 5.05), (0, 0, 5.02), 34, -3, 5)
    elif n == 23:     # sourires diaboliques, mains levées
        k = spring(t - 39.42, 2.4, 7); w = math.sin(t * 15); g = lambda i, m: dict(face=dict(eyes="oval" if t < 39.45 else "joie", top=.30, slant=.9, brow=1.0, browUp=2, mouth=m), head=(-4 * k, 0, 5 * math.sin(t * 9 + i)), up=.10 * abs(math.sin(t * 10 + i)) * k)
        s["L"] = assis(0, Y, 0, **g(0, "sourire")); s["C"] = assis(-2.65, Y + 1.2, 14, **g(1, "dents")); s["D"] = assis(2.65, Y + 1.2, -14, **g(2, "sourire"))
        for i, q in enumerate(("L", "C", "D")): s[q]["hands"] = [(-.86, -1.3, TOP + .15), (lerp(.9, 1.45 + .18 * w, k), lerp(-1.3, -.35, k), lerp(TOP + .15, 5.3, k))]
        pile(s, t, 0, 3); cam((0, lerp(-5.6, -5.0, u), 3.7), (0, Y, 3.95), 34, 1.5, 3.4)
    elif n == 24:     # les desserts en double
        O["coupes"] = []
        for i, q in enumerate(COUPES):
            z, e = chute(t, q, 5.5); x, y = ((1.95, -.55), (-.85, .72), (.95, .72))[i % 3]; x, y = (x - (0 if i < 3 else .62) * (1 if i % 3 == 0 else -.0) - (.0 if i < 3 or i % 3 == 0 else .78), y - (0 if i < 3 else .0)); O["coupes"].append((x, y, TOP + z, 0, 6 * math.exp(-4 * max(0, t - q)) * (-1) ** i, 50 * i, (.62 * (1 + .2 * e), .62 * (1 + .2 * e), .62 * (1 - .2 * e))) if t > q - .34 else None); sh[2] += .07 * kick(t - q, 9, 7)
        j = lambda i: dict(face=dict(eyes="joie", mouth="sourire" if (t * 5 + i) % 2 > .7 else "cri", brow=-.3, browUp=5, blush=.5), head=(-3, 0, 6 * math.sin(t * 9 + i)), up=.14 * abs(math.sin(t * 9 + i)), hands=[(-1.35, -.5, 4.3 + .15 * math.sin(t * 16 + i)), (1.35, -.5, 4.3 + .15 * math.sin(t * 16 + i + 2))])
        table_large(t, s, dict(face=dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1), head=(3, 0, 0), hands=[(-.5, -1.1, 2.62), (.5, -1.1, 2.62)]), j(0), j(1), j(2)); O["tel3"] = [(-2.42, .52, 2.95, 0, 0, -66 + 180 - 48, .92)]; cam((lerp(-1.3, .3, u), lerp(-15.2, -14.0, u), 4.6), (0, 0, 3.25), 34, 1)
    else:     # n == 25 : regard mort
        s["B"] = assis(0, Y, 0, face=dict(eyes="oval", top=.42, mouth="plate", brow=0, browUp=-1, look=(0, 0)), head=(2, 0, 0), hands=[(-.62, -1.35, 2.42), (.62, -1.35, 2.42)]); O["tel3"] = [(0, Y - 1.72, 2.66, -8, 0, 180, .92)]
        j = lambda i: dict(face=dict(eyes="joie", mouth="sourire", brow=-.3, browUp=5, blush=.5), head=(6 * math.sin(t * 11 + i), 0, 0)); s["L"] = assis(2.55, Y + 1.2, -20, **j(0)); s["C"] = assis(-2.55, Y + 1.2, 20, **j(1)); O["coupes"] = [(1.55, .55, TOP, 0, 0, 0, .7), (-1.55, .55, TOP, 0, 0, 70, .8), (2.05, -.35, TOP, 0, 0, 120, .8), (-2.05, -.35, TOP, 0, 0, 30, .8)]; cam((0, lerp(-4.6, -3.9, u), 3.85), (0, 1.6, 3.58), 34, 0, 3)
    s["shake"] = sh; return s


def build():
    import bpy
    import pile3d_formes as P
    import tribunal3d_formes as T
    import ville3d_formes as F
    o = R.V_build(); sc = bpy.context.scene; o["C"], o["D"], o["S"] = [T.Figurant(k) for k in ("pote", "amie", "serveur")]; o["bill"] = P.Addition(); vide = T.paint_phone("")
    m = dict(table=[P.table()], bancs=[P.bancs()], urgent=[T.bubble("URGENT ?", "#e2342f")], maman=[T.bubble("MAMAN", "#f2892e")], meme=[P.panneau_meme()], telM=[T.phone("telM", T.paint_phone("T'as pensé au pain ?", False, "Maman"))], coupes=[P.coupe()], note=[P.note()], verres=[P.verre(c) for c in ("#ff9f2e", "#e2342f", "#7fd13b", "#4a9bff")])
    for i, (c, q) in enumerate((("#3b8df0", vide), ("#7a4fd0", vide), ("#f2699c", vide), ("#e2342f", vide))): m[f"tel{i}"] = [P.tel(f"tel{i}", c, q)]
    m["coupes"] += [F.copy(m["coupes"][0], 0, 0) for _ in range(5)]; m["note"] += [F.copy(m["note"][0], 0, 0) for _ in range(2)]; o["obj"] = m
    tm = bpy.data.materials.new("traits"); tm.use_nodes = True; o["traitsM"] = tm.node_tree.nodes["Principled BSDF"]; o["traits"] = [F.cube(.085, .06, .42, tm, r=.03) for _ in range(9)]
    for q in o["traits"]: q.visible_shadow = False
    for k, ty in (("lueur", "POINT"), ("rouge", "AREA"), ("ecran", "POINT")):
        l = bpy.data.lights.new(k, ty); l.color = (1, .10, .05) if ty == "AREA" else (.75, .88, 1); q = bpy.data.objects.new(k, l); sc.collection.objects.link(q); o[k] = q
        if ty == "AREA": l.size = 3
        else: l.shadow_soft_size = .25
    o["filets"] = [F.cube(1, .02, .04, F.mat("#ffffff", .9, .6), r=.008) for _ in range(12)]
    for q in o["filets"]: q.visible_shadow = False
    return o


def apply(o, t):
    from mathutils import Matrix, Vector
    import ville3d_formes as F
    s = state(t); T0 = s.get("ts", t)
    for k in ("B", "L", "C", "D", "S"):
        P, on = o[k], s[k] is not None
        for q in R.pieces(P): q.hide_render = not on
        if on:
            mo = s.get("monde", {}).get(k)
            if mo: M = Matrix.Translation((*s[k]["root"], s[k].get("up", 0))) @ Matrix.Rotation(math.radians(s[k]["yaw"]), 4, "Z"); s[k]["hands"][mo[0]] = tuple(M.inverted() @ Vector(mo[1]))
            P.pose(s[k])
        for q in P.pegs + [P.beam.o] + list(P.blocks.values()): q.hide_render = True
    for k, i, j in s.get("tenus", []):      # téléphones tenus en l'air
        p = o[k].M @ Vector(s[k]["hands"][i]); s["obj"][f"tel{j}"] = [(p.x, p.y - .28, p.z + .30, 0, 8, 14 * math.sin(j), .92)]
    for k, L in o["obj"].items():
        w = s["obj"].get(k) or []
        for i, b in enumerate(L):
            e = w[i] if i < len(w) else None; b.hide_render = e is None
            if e is not None: F.place(b, *e)
    b = s.get("bill"); o["bill"].o.hide_render = o["bill"].r.hide_render = not b
    if b: o["bill"].set(*b, t)
    q = s.get("traits")
    for i, b in enumerate(o["traits"]):
        b.hide_render = q is None
        if q: a = (60 + 15 * (i // 2)) * (1 if i % 2 else -1); x, y, z, r, l, col = q; A = math.radians(a); F.place(b, x + r * math.sin(A), y, z + r * math.cos(A), 0, a, 0, (1, 1, max(.05, l)))
    if q: c = F.lin(q[5]); o["traitsM"].inputs["Base Color"].default_value = c; o["traitsM"].inputs["Emission Color"].default_value = c; o["traitsM"].inputs["Emission Strength"].default_value = .9
    g = s.get("lueur", 0); l = o["lueur"]; l.hide_render = g < .02
    if g >= .02: l.data.color = ((1, .12, .06), (1, .80, .35), (1, .66, .12))[s.get("lueurcol", 0)]; l.data.energy = (70, 50, 85)[s.get("lueurcol", 0)] * g; l.location = (0, -.55 if s["shot"] not in (0, 26) else -.1, TOP + .75 if s["shot"] not in (0, 26) else TOP + .45)
    r = s.get("rouge", 0); l = o["rouge"]; l.hide_render = r < .02
    if r >= .02: l.data.energy = 170 * r; l.matrix_basis = Matrix.Translation((-4.5, -2, 4.6)) @ Vector((4.5, 4, -.6)).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    l = o["ecran"]; g3, g2 = s.get("lueur3", 0), s.get("lueur2", 0); l.hide_render = not (g3 or g2)
    if g3: l.data.energy = 26; l.location = (0, 1.25, 3.1)
    elif g2: l.data.energy = 30 * g2; l.location = (.75, -.05, TOP + 1.1)
    f = s.get("filets")
    for i, b in enumerate(o["filets"]):
        b.hide_render = not f
        if f: q = (i * .381 + t * 2.6) % 1; F.place(b, f[0] + 3.5 - 9 * q, -1.6 - (i % 3) * .6, 2.2 + (i * 1.7) % 4.2, 0, 0, 0, (1.4 + (i % 3) * .6, 1, 1))
    for nom in ("dust", "souffle"):
        for i, b in enumerate(o[nom]):
            v = s[nom][i] if i < len(s[nom]) else None; b.hide_render = v is None or v[-1] < .01
            if not b.hide_render: F.place(b, *v[:3], 0, 0, 0, v[3])
    for i, b in enumerate(o["motes"]):
        b.hide_render = not s.get("motes")
        if s.get("motes"): v = .7 + .9 * ((i * .37) % 1); F.place(b, ((i * 1.93 + v * T0) % 5) - 2.5, -1.4 + (i * .61) % 2.6 - .4, 2.3 + (i * 1.37) % 3.4 + .12 * math.sin(3 * T0 + i), 0, 0, 0, .009 + .012 * ((i * .73) % 1))
    for i, b in enumerate(o["star"]):
        b.hide_render = i >= len(s["star"]) or s["star"][i][3] < .01
        if not b.hide_render: x, y, z, q, a = s["star"][i]; F.place(b, x, y, z, 0, a, 0, .58 * q)
    o["mini"].hide_render = o["old"].o.hide_render = True
    for b in o["skid"]: b.hide_render = True
    V.decor(o, s, T0)


def flou(a, t):
    """Zoom flou du raccord, filé horizontal vers Léa, éclair blanc du passage au plein soleil."""
    from PIL import Image
    s = state(t); z, w = s["zoom"], int(170 * s["file"])
    if w > 4: b = np.pad(a.astype(np.float32), ((0, 0), (w + 1, w), (0, 0)), "edge").cumsum(1); a = ((b[:, 2 * w + 1:] - b[:, :-2 * w - 1]) / (2 * w + 1)).clip(0, 255).astype(np.uint8)
    if z > .03:
        im = Image.fromarray(a); H, W = a.shape[:2]; acc = np.zeros(a.shape, np.float32); n = 14
        for i in range(n): q = .11 * z * i / n; acc += np.asarray(im.resize((W, H), Image.BILINEAR, (W * q / 2, H * q / 2, W * (1 - q / 2), H * (1 - q / 2))), np.float32)
        a = (acc / n).astype(np.uint8)
    e = .85 * (1 - (t - 4.10) / .14) if 4.10 <= t < 4.24 else 0
    if e > 0: a = a.copy(); a[..., :3] = (a[..., :3] + (255 - a[..., :3]) * e).astype(np.uint8)
    return a.copy()


V.__dict__.update(TOTAL=TOTAL, MOTS=MOTS, SILENCES=SILENCES, GRAND={"bzzz": 1.7, "craque": 1.2, "dix": 1.3, "fatale": 1.25, "mère": 1.35, "pain": 1.2, "double": 1.25}, state=state, apply=apply, build=build, flou=flou)

if __name__ == "__main__":
    V.main()
