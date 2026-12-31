"""Accessoires du sketch 3D « Les courses en un voyage » : sacs, pack d'eau, pastèque, œuf, façade avec porte. Voir courses3d.py."""
import math
import random

import numpy as np

import tribunal3d_formes as T
import ville3d_formes as F
from ville3d_formes import ball, cube, join, lerp, mat, obj, place, rbox

BAS = 1.98      # du creux de l'anse au fond du sac


def anse(m, y):
    """Boucle qui passe par-dessus le bras (creux de l'anse à l'origine)."""
    pts = [(-.40, y, -.92), (-.50, y, -.45), (-.52, y, 0)] + [(.52 * math.cos(a), y, .52 * math.sin(a)) for a in np.linspace(math.pi, 0, 12)[1:-1]] + [(.52, y, 0), (.50, y, -.45), (.40, y, -.92)]
    t = F.Tube("anse", 0, 1, .13, .07, .03, m, (0, 1, 0)); t.set(F.curve(pts, 40)); return t.o


def sac(col, papier=False, seed=0):
    """Sac de courses rempli, sans marque."""
    R = random.Random(seed); m = mat(col, .75 if papier else .32); d = mat("#8a5a2c" if papier else "#ffffff", .5); w, e, h = 1.12, .74, 1.12
    ps = [place(rbox("sac", w, e, h, .07 if papier else .20, m, rb=.05 if papier else .22, rt=.04, taper=1.0 if papier else .90), 0, 0, -BAS), cube(w * (1.01 if papier else .93), e * (1.01 if papier else .93), .09, d, 0, 0, -BAS + h - .10, r=.03)]
    for y in (-.22, .22): ps.append(anse(d if papier else m, y))
    top = -BAS + h - .05; V, O = mat("#4fae33", .6), mat("#ff9f2e", .5)
    k = seed % 3
    if k == 0:      # baguette et pommes
        ps.append(place(rbox("bag", .20, .20, 1.15, .09, mat("#dc9a4e", .6), rb=.09, rt=.09), -.26, .02, top - .45, 0, -16, 0))
        for i, (x, c) in enumerate(((.05, "#e2342f"), (.30, "#7fc93b"))): ps.append(place(ball("p", .19, mat(c, .3), 16), x, -.06 + .1 * i, top + .10))
    elif k == 1:    # poireau et boîte de lait
        ps += [place(T.cyl(.09, .9, mat("#f3f6e6", .5), .03, 12), .28, 0, top - .35, 0, 12, 0)] + [place(rbox("f", .16, .05, .62, .02, V), .42 + .05 * i, 0, top + .40, 0, -14 + 22 * i, 0) for i in range(3)]
        ps += [place(rbox("lait", .40, .40, .62, .04, mat("#ffffff", .4)), -.20, 0, top - .22), cube(.41, .41, .16, mat("#4a9bff", .4), -.20, 0, top + .12, r=.02), cube(.36, .10, .16, mat("#ffffff", .4), -.20, 0, top + .38, r=.02)]
    else:           # carottes et paquet
        for i in range(3): ps += [place(T.lathe("c", [(.001, -.5), (.05, -.42), (.10, 0), (.08, .06), (.001, .08)], O, 12), -.30 + .15 * i, .04 * i, top + .14, 0, -10 + 9 * i, 0), place(ball("fa", .13, V, 10), -.33 + .17 * i, .04 * i, top + .32, 0, 0, 0, (.8, .8, 1.3))]
        ps.append(place(rbox("cer", .42, .24, .70, .04, mat("#a66cff", .4)), .26, 0, top - .30, 0, 6, 0))
    return join(ps, "sac")


def pack():
    """Pack de six bouteilles d'eau couchées, longueur 1,55 ; posé en 0."""
    B, L, C, E = mat("#8fd3f7", .08), mat("#d8f2ff", .10), mat("#2f7fe0", .3), mat("#ffffff", .5); ps = []
    for j in range(3):
        for i in range(2):
            y, z = (j - 1) * .33, .17 + .33 * i
            b = T.lathe("b", [(.001, 0), (.14, .01), (.165, .06), (.165, .34), (.15, .40), (.165, .46), (.165, .95), (.13, 1.12), (.06, 1.24), (.06, 1.32), (.001, 1.32)], B if (i + j) % 2 else L, 20)
            ps += [place(b, -.72, y, z, 0, 90, 0), place(T.cyl(.075, .12, C, .02, 14), .60, y, z, 0, 90, 0), place(T.cyl(.170, .24, E, .01, 20), -.42, y, z, 0, 90, 0)]
    ps += [cube(.10, 1.04, .72, mat("#2f7fe0", .4), x, 0, -.02, r=.04) for x in (.26,)]; return join(ps, "pack")


def pasteque():
    """Pastèque rayée, grand axe selon x, centrée."""
    n, k = 72, 28; vs, fs, mi = [], [], []
    for j in range(k + 1):
        a = math.pi * j / k
        for i in range(n): b = 2 * math.pi * i / n; r = math.sin(a); vs.append((-.92 * math.cos(a), .72 * r * math.cos(b), .70 * r * math.sin(b)))
    for j in range(k):
        for i in range(n):
            q = (i + .9 * math.sin(j * 1.35) + .5 * math.sin(j * 2.9 + i * .3)) % 9; fs.append([j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i]); mi.append(1 if q < 3.2 else 0)
    o = obj("pasteque", vs, fs, None, weighted=False)
    for h in ("#58b83a", "#1e6b2c"): o.data.materials.append(mat(h, .28))
    o.data.polygons.foreach_set("material_index", mi); return join([o, place(T.cyl(.05, .22, mat("#8a6a3a", .7), .02, 10), .90, 0, 0, 0, 70, 0)], "pasteque")


def oeuf(): return T.lathe("oeuf", [(.001, -.24), (.11, -.22), (.19, -.12), (.215, 0), (.19, .12), (.12, .24), (.05, .30), (.001, .31)], mat("#fff6ea", .35), 28)


def flaque():
    """Œuf écrasé : blanc qui s'étale en flaque irrégulière, jaune crevé, une demi-coquille."""
    W, Y, S = mat("#fbfdf4", .08), mat("#ffae12", .08), mat("#f3d3ae", .5); ps = [place(ball("b", 1, W, 24), 0, 0, 0, 0, 0, 0, (.52, .44, .13))]
    for x, y, a, b, z in ((-.38, -.12, .30, .22, -.05), (.34, -.22, .27, .24, -.06), (.40, .16, .22, .20, -.03), (-.12, -.40, .30, .20, -.10), (-.36, .24, .20, .18, -.03)): ps.append(place(ball("b", 1, W, 16), x, y, z, 0, 0, 0, (a, b, .10)))
    for x, y, h in ((-.30, -.50, .30), (.16, -.56, .42)): ps.append(place(rbox("coule", .17, .13, h, .06, W, rb=.06, rt=.06), x, y, -h - .04))
    ps += [place(ball("j", .27, Y, 24), .02, -.10, .10, 0, 0, 0, (1.05, 1, .62)), place(ball("j", .15, Y, 14), .20, -.36, .02, 0, 0, 0, (1.0, 1.3, .5)), place(rbox("jc", .13, .11, .26, .05, Y, rb=.05, rt=.05), .22, -.55, -.24)]
    ps.append(place(T.lathe("coq", [(.001, 0), (.11, .03), (.19, .11), (.215, .22), (.195, .21), (.10, .06), (.001, .04)], S, 18), -.32, .18, .12, 18, -30, 0)); return join(ps, "flaque")


def dechirure():
    """Fond du sac qui s'ouvre : trou sombre dentelé et lambeaux."""
    R = random.Random(3); n = 22; p = [((.40 + .07 * (i % 2)) * math.cos(2 * math.pi * i / n), 0, (.17 + .06 * (i % 2)) * math.sin(2 * math.pi * i / n)) for i in range(n)]
    ps = [obj("trou", p, [list(range(n))[::-1]], mat("#3a2310", .9), smooth=False)]
    for i in range(7): x = -.33 + .11 * i; ps.append(obj("lam", [(x - .07, -.01, -.13), (x + .07, -.01, -.13), (x + R.uniform(-.05, .05), -.16, -.30 - R.uniform(0, .12))], [[0, 1, 2]], mat("#e9c48b", .8), smooth=False))
    return join(ps, "trou")


W, H, PW, PH = 8.6, 7.0, 3.5, 6.0        # façade et passage de porte


def facade():
    """Façade de maison à la taille des personnages, face vers -y, porte centrée en 0."""
    R = random.Random(8); M, B, WH, G = mat("#fbeccd", .7), mat("#8b552e", .6), mat("#ffffff", .5), mat("#b9aa98", .8); ps = []; A = lambda *a, **k: ps.append(cube(*a, **k)); s = (W - PW) / 2
    for q in (-1, 1):
        x = q * (PW + s) / 2; A(s, .5, H, M, x, 0, 0, r=.04); A(s + .1, .62, .5, G, x, 0, 0, r=.06)
        for y in (-.30, .30): A(.34, .16, H, B, q * (W / 2 - .12), y, 0, r=.04); A(.36, .18, PH + .1, B, q * (PW / 2 + .12), y, 0, r=.04); A(s, .14, .30, B, x, y, 2.05, r=.04); A(.22, .12, 2.2, B, x, y, .1, r=.03, ry=q * 40) if y > 0 else None
        A(1.35, .16, 1.7, WH, x, -.30, 2.75, r=.05); A(1.08, .18, 1.42, mat("#9fdcf7", .12, .15), x, -.32, 2.89, r=.03); A(.09, .24, 1.45, WH, x, -.33, 2.88, r=.02); A(1.1, .24, .09, WH, x, -.33, 3.55, r=.02)
        for k in (-1, 1): A(.36, .12, 1.66, mat("#e2574c", .5), x + k * .88, -.31, 2.77, r=.04)
        A(1.6, .46, .36, mat("#a0643a", .7), x, -.52, 2.36, r=.06)
        for i in range(12): ps.append(place(ball("f", R.uniform(.13, .19), mat(R.choice(["#f2699c", "#ffd23f", "#ffffff", "#46ab35", "#46ab35"]), .6), 9), x - .68 + i * .124, -.56 + R.uniform(-.08, .08), 2.76 + R.uniform(0, .12)))
    A(PW, .5, H - PH, M, 0, 0, PH, r=.04)
    for y in (-.30, .30): A(W + .1, .18, .36, B, 0, y, H - .36, r=.04); A(PW + .6, .18, .34, B, 0, y, PH - .02, r=.04)
    A(PW + .5, 1.3, .16, mat("#cfc2b0", .8), 0, -.55, 0, r=.05); A(PW - .3, .10, .05, mat("#c9803c", .7), 0, -.2, .15, r=.01)
    cols = [mat(c, .6) for c in ("#c0492f", "#cf5a3c", "#b03f29")]; n, rows = 15, 7; tw = (W + 1.0) / n
    for r in range(rows):
        for i in range(n + r % 2): ps.append(place(rbox("t", tw * .95, .78, .16, .07, R.choice(cols), rb=.03, rt=.03), -(W + 1.0) / 2 + tw * (i + .5 - (r % 2) * .5), -.95 + r * .42, H - .15 + r * .42, 45 - 7, 0, 0))
    A(W + .9, .2, .2, B, 0, -.85, H - .32, r=.05); return join(ps, "facade")


def porte():
    """Battant : gonds à l'origine, s'étend vers +x."""
    D = [mat(c, .55) for c in ("#a9683a", "#9a5c31", "#b57442")]; I, O = mat("#4b4550", .4), mat("#f5bf36", .25, 0, .7); w = (PW - .1) / 5; ps = [cube(w * .97, .24, PH - .15, D[i % 3], w * (i + .5), 0, .10, r=.05) for i in range(5)]
    for z in (1.1, 4.6): ps.append(cube(PW - .7, .34, .24, I, PW / 2 - .15, 0, z, r=.05))
    for y in (-.24, .24): ps += [place(ball("po", .19, O, 18), PW - .48, y * 1.35, 2.75), cube(.34, .08, .62, O, PW - .48, y * .62, 2.45, r=.04)]
    ps.append(cube(1.25, .29, 1.25, I, PW / 2 - .1, 0, 3.20, r=.06)); ps.append(place(rbox("vitre", .95, .32, .95, .12, mat("#9fdcf7", .12, .15)), PW / 2 - .1, 0, 3.35)); return join(ps, "porte")


def piece():
    """Intérieur vu derrière la porte : sol, mur du fond, petit meuble."""
    P = [mat(c, .6) for c in ("#c98c4e", "#d59a5c", "#bd8145")]; ps = [cube(W, .62, .10, P[i % 3], 0, .55 + i * .62, .02, r=.02) for i in range(8)]
    ps += [cube(W, .2, H, mat("#f4c98f", .8), 0, 5.4, 0), cube(2.2, .8, 1.9, mat("#8a5a34", .6), .5, 4.8, .1, r=.06), place(ball("lampe", .42, mat("#ffd98a", .5, .8), 16), .5, 4.7, 2.6), cube(.16, .16, .5, mat("#8a5a34", .6), .5, 4.7, 1.95)]
    return join(ps, "piece")


def sol():
    """Parquet et tapis des plans à l'intérieur (la caméra est dans la maison)."""
    P = [mat(c, .55) for c in ("#c98c4e", "#d59a5c", "#bd8145")]; ps = [cube(1.0, 17, .10, P[(i * 2) % 3], -6.5 + i * 1.0, -5.4, -.02, r=.02) for i in range(14)]
    ps += [place(T.cyl(2.7, .05, mat("#4a86d6", .9), .02, 48), 0, -.3, .085), place(T.cyl(2.3, .05, mat("#fff1d8", .9), .02, 48), 0, -.3, .095), place(T.cyl(1.9, .05, mat("#e2574c", .9), .02, 48), 0, -.3, .105)]; return join(ps, "sol_int")


def mur():
    """Mur intérieur avec le passage de la porte au milieu, vu de dedans (face vers -y)."""
    M, L, B = mat("#f7d9a6", .8), mat("#efc88c", .8), mat("#8b552e", .6); ps = []; A = lambda *a, **k: ps.append(cube(*a, **k)); s = 6.0
    for q in (-1, 1):
        x = q * (PW + s) / 2; A(s, .4, 18, M, x, 0, 0, r=.02); A(s, .5, 1.5, mat("#fff4e0", .6), x, -.02, 0, r=.03); A(s, .56, .18, B, x, -.03, 1.5, r=.03); A(s, .56, .22, B, x, -.03, .05, r=.03); A(.34, .56, PH + .2, B, q * (PW / 2 + .15), -.02, 0, r=.04)
        for i in range(6): A(.34, .42, 16, L, q * (PW / 2 + .85 + i * .92), -.01, 1.7, r=.01)
    A(PW, .4, 18 - PH, M, 0, 0, PH, r=.02); A(PW + .9, .60, .36, B, 0, -.02, PH, r=.04); A(PW + 2 * s, .9, .5, B, 0, -.2, 8.6, r=.05)
    for x, w, h, z, c in ((-3.35, 1.25, 1.55, 4.3, "#5cc4b4"), (3.45, 1.45, 1.2, 4.6, "#f48fb1")):
        A(w, .18, h, B, x, -.26, z, r=.05); A(w - .28, .20, h - .28, mat(c, .5), x, -.28, z + .14, r=.02); ps.append(place(ball("m", .28, mat("#ffe48a", .5), 16), x, -.36, z + h / 2, 0, 0, 0, (1, .2, 1)))
    return join(ps, "mur")
