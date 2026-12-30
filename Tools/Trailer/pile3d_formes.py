"""Accessoires et figurants du sketch 3D « La pile de téléphones ». Voir pile3d.py ; formes communes dans ville3d_formes.py et tribunal3d_formes.py."""
import math
import random

import numpy as np
import skia

import tribunal3d_formes as T
import ville3d_formes as F
from ville3d_formes import LILITA, ball, cube, image, join, mat, obj, path, pen, place, rbox, tex_mat

TOP = 2.15      # dessus de la table


def table():
    """Table de pique-nique, 5 x 2,7, dessus à TOP."""
    W = [mat(c, .55) for c in ("#d59a5c", "#c98c4e", "#dda667")]; D = mat("#a9693a", .55); ps = [cube(5.0, .51, .20, W[i % 3], 0, -1.08 + i * .54, TOP - .20, r=.05) for i in range(5)]
    for x in (-1.75, 1.75): ps += [cube(.26, 2.5, .20, D, x, 0, TOP - .40, r=.05), cube(.26, .26, TOP - .3, D, x, -.75, 0, r=.05, rx=-6), cube(.26, .26, TOP - .3, D, x, .75, 0, r=.05, rx=6)]
    ps.append(cube(3.6, .2, .2, D, 0, 0, .75, r=.05)); return join(ps, "table")


def bancs():
    W, D = mat("#cf9355", .55), mat("#a9693a", .55); ps = [cube(5.8, .95, .20, W, 0, 2.45, .90, r=.06)] + [cube(.26, .7, .92, D, x, 2.45, 0, r=.05) for x in (-2.2, 2.2)]
    for q in (-1, 1): ps += [cube(1.25, 1.7, .20, W, q * 4.0, -.2, .90, r=.06), cube(.7, .24, .92, D, q * 4.0, -.75, 0, r=.05), cube(.7, .24, .92, D, q * 4.0, .35, 0, r=.05)]
    return join(ps, "bancs")


def tel(name, col, surf):
    """Téléphone de couleur avec son bloc photo au dos (côté +y)."""
    o = T.phone(name, surf); o.data.materials[0] = mat(col, .32); K = mat("#1d1a24", .2)
    return join([o, cube(.40, .06, .40, mat(col, .25), -.17, .085, .22, r=.03)] + [place(ball("l", .078, K, 14), -.26 + .18 * (i % 2), .115, .33 + .18 * (i // 2), 0, 0, 0, (1, .4, 1)) for i in range(4)], name)


def verre(col):
    ps = [T.lathe("v", [(.001, 0), (.24, 0), (.27, .04), (.34, .72), (.31, .72), (.30, .66), (.001, .66)], mat("#d7f1fb", .12), 28), T.lathe("v", [(.265, .10), (.283, .10), (.333, .60), (.315, .60)], mat(col, .2), 28), place(T.cyl(.30, .03, mat(col, .2), .01, 24), 0, 0, .65)]
    ps.append(place(T.cyl(.035, .95, mat("#e2342f", .4), .01, 10), .05, 0, .28, 0, 14, 0)); return join(ps, "verre")


def coupe():
    """Coupe glacée, posée en 0, haute d'environ 2."""
    G = mat("#cdeefb", .12); ps = [T.lathe("c", [(.001, 0), (.36, 0), (.36, .06), (.08, .14), (.07, .38), (.20, .48), (.46, .80), (.56, 1.05), (.52, 1.05), (.001, .98)], G, 32)]
    for x, y, z, c in ((-.23, -.12, 1.18, "#f58fb2"), (.24, -.12, 1.18, "#fff1cf"), (.0, .22, 1.20, "#7ed6b2"), (0, -.02, 1.52, "#8a4a26")): ps.append(place(ball("g", .32, mat(c, .6), 20), x, y, z))
    ps.append(place(T.lathe("ch", [(.001, .20), (.17, .16), (.27, .04), (.30, -.10), (.22, -.04), (.001, .02)][::-1], mat("#ffffff", .5), 20), 0, -.02, 1.66)); ps.append(place(ball("ce", .13, mat("#e2202f", .15), 16), 0, -.02, 1.95)); ps.append(cube(.03, .03, .26, mat("#46ab35", .5), .03, -.02, 2.02, r=.01, ry=18))
    ps.append(place(T.cyl(.06, .95, mat("#e3ab62", .6), .02, 12), .22, .12, 1.32, -8, 24, 0)); return join(ps, "coupe")


def paint_addition():
    s = skia.Surface(512, 2048); c = s.getCanvas(); c.drawPaint(pen("#fffdf6")); f, g = skia.Font(LILITA, 84), skia.Font(LILITA, 54)
    def t(x, y, q, f, col="#2a2230"): c.drawTextBlob(skia.TextBlob(q, f), x, y, pen(col))
    for j in range(2):
        y = j * 1024; t(256 - f.measureText("ADDITION") / 2, y + 110, "ADDITION", f, "#e02f33"); c.drawLine(40, y + 145, 472, y + 145, pen("#2a2230", 1, 7))
        for i, (a, b) in enumerate((("Burger", "x 4"), ("Frites", "x 6"), ("Pizza", "x 3"), ("Nuggets", "x 9"), ("Limonade", "x 8"), ("Fromage", "x 5"), ("Frites", "x 7"), ("Tacos", "x 4"), ("Gaufres", "x 6"))): t(44, y + 225 + i * 88, a, g); t(468 - g.measureText(b), y + 225 + i * 88, b, g)
    return s


class Addition:
    """Rouleau de papier : largeur 1,5, suit un chemin (y, z) à x donné."""
    N = 90

    def __init__(self):
        m = tex_mat("addition", image("addition", paint_addition()), rough=.7); m.node_tree.nodes["Image Texture"].extension = "REPEAT"; n = self.N
        self.o = obj("addition", [(x, 0, -i * .1) for i in range(n) for x in (-.75, .75)], [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(n - 1)], m, uv=[(u, -i / n * 1.5) for i in range(n) for u in (0, 1)], weighted=False); self.o.modifiers.new("e", "SOLIDIFY").thickness = .025
        self.r = place(T.cyl(.34, 1.5, mat("#fbf6e8", .7), .04, 28), 0, 0, 0)

    def set(self, x, y, z, long, t):
        """Part de (y, z), tombe au sol puis court vers -y sur la longueur donnée."""
        n = self.N; s = np.linspace(0, long, n); h = z - .55; P = np.zeros((n, 2)); r = .5
        for i, a in enumerate(s):
            if a < h: P[i] = (y - .10 * math.sin(a * 2.6 + t * 7) * min(1, a), z - a)
            else:
                b = (a - h) / r
                if b < math.pi / 2: P[i] = (y - r * (1 - math.cos(b)), .55 - r * math.sin(b))
                else: q = a - h - r * math.pi / 2; P[i] = (y - r - q, .05 + .07 * (1 + math.sin(q * 2.1 - 1.5)) * min(1, q) + .42 * F.clamp(-(y - r - q) - 3.9))
        V = np.zeros((2 * n, 3)); V[0::2, 0], V[1::2, 0] = x - .75, x + .75; V[:, 1:] = np.repeat(P, 2, 0); self.o.data.vertices.foreach_set("co", V.astype(np.float32).ravel()); self.o.data.update()
        e = P[-1]; k = max(.45, 1.15 - .08 * long); at_sol = long > h; place(self.r, x - .75, e[0] - (.30 * k if at_sol else 0), e[1] + .34 * k if at_sol else e[1], -s[-1] * 90, 90, 0, (k, k, 1))


def panneau_meme():
    """Bulle de pensée carrée : un mème raté (patate qui louche)."""
    s = skia.Surface(900, 760); c = s.getCanvas(); c.drawPaint(pen("#ffd54f")); d = "#2a2230"
    for i in range(12): c.save(); c.translate(450, 420); c.rotate(i * 30); c.drawPath(path(("M", 0, 0), ("L", -70, -900), ("L", 70, -900), ("Z",)), pen("#ffe48a")); c.restore()
    p = path(("M", 250, 430), ("C", 220, 210, 400, 130, 520, 190), ("C", 700, 230, 720, 420, 650, 560), ("C", 560, 700, 300, 690, 250, 430), ("Z",)); c.drawPath(p, pen("#c98c4e")); c.drawPath(p, pen(d, 1, 14))
    for x, y in ((330, 520), (600, 300), (610, 560), (420, 230)): c.drawOval(skia.Rect.MakeXYWH(x, y, 26, 18), pen("#a0672f"))
    for x, r, q in ((375, 66, 30), (530, 48, -20)): c.drawCircle(x, 350, r, pen("#ffffff")); c.drawCircle(x, 350, r, pen(d, 1, 12)); c.drawCircle(x + q, 362, 17, pen(d))
    m = path(("M", 340, 480), ("Q", 460, 560, 590, 460), ("Q", 560, 600, 450, 590), ("Q", 360, 580, 340, 480), ("Z",)); c.drawPath(m, pen("#7c1420")); c.drawPath(m, pen(d, 1, 12)); c.drawOval(skia.Rect.MakeXYWH(470, 535, 84, 100), pen("#f0564e")); c.drawOval(skia.Rect.MakeXYWH(470, 535, 84, 100), pen(d, 1, 10))
    w, h = 2.3, 1.94; o = rbox("meme", w, .22, h, .12, mat("#ffffff", .45), uv=(-w / 2 + .12, w / 2 - .12, .12, h - .12)); o.data.materials.append(tex_mat("meme", image("meme", s), rough=.45)); place(o, 0, 0, -h / 2)
    e = [(-w / 2 + .13, -.125, -h / 2 + .13), (w / 2 - .13, -.125, -h / 2 + .13), (w / 2 - .13, -.125, h / 2 - .13), (-w / 2 + .13, -.125, h / 2 - .13)]
    f = obj("mi", e, [[0, 1, 2, 3]], bpy_mat("meme"), smooth=False, uv=[(0, 0), (1, 0), (1, 1), (0, 1)]); return join([o, f, place(ball("b", .17, mat("#ffffff", .45), 16), -.75, 0, -h / 2 - .28), place(ball("b", .10, mat("#ffffff", .45), 14), -1.0, 0, -h / 2 - .55)], "meme")


def bpy_mat(n): return F.bpy.data.materials[n]


def note():
    m = mat("#2a2230", .3); return join([place(ball("n", .17, m, 14), 0, 0, 0, 0, 0, 0, (1.2, .7, .9)), cube(.07, .08, .75, m, .16, 0, 0, r=.02), cube(.34, .08, .12, m, .30, 0, .64, r=.03, ry=28)], "note")


# ---------------------------------------------------------------- amis et serveur
def haut_pote():
    s = skia.Surface(1024, 1024); c = s.getCanvas(); c.scale(5.12, 5.12); c.drawPaint(pen("#2fa56a")); c.drawRect(skia.Rect.MakeXYWH(-5, 88, 210, 34), pen("#ffffff")); c.drawRect(skia.Rect.MakeXYWH(-5, 96, 210, 18), pen("#ffc93c")); c.drawPath(path(("M", 64, -5), ("Q", 100, 40, 136, -5), ("Z",)), pen("#1f7d4e")); return s


def haut_amie():
    s = skia.Surface(1024, 1024); c = s.getCanvas(); c.scale(5.12, 5.12); c.drawPaint(pen("#ffb92e")); c.drawPath(path(("M", 62, -5), ("Q", 100, 44, 138, -5), ("Z",)), pen("#ffffff"))
    c.save(); c.translate(100, 112); st = path(*[("M" if i == 0 else "L", (34 if i % 2 == 0 else 15) * math.sin(i * math.pi / 5), -(34 if i % 2 == 0 else 15) * math.cos(i * math.pi / 5)) for i in range(10)], ("Z",)); c.drawPath(st, pen("#ffffff", 1, 10)); c.drawPath(st, pen("#7a4fd0")); c.restore(); return s


def haut_serveur():
    s = skia.Surface(1024, 1024); c = s.getCanvas(); c.scale(5.12, 5.12); c.drawPaint(pen("#ffffff")); d = "#26222d"
    for q in (-1, 1): c.drawPath(path(("M", 100 + q * 110, -5), ("L", 100 + q * 52, -5), ("L", 100 + q * 12, 120), ("L", 100 + q * 30, 210), ("L", 100 + q * 110, 210), ("Z",)), pen(d)); c.drawPath(path(("M", 100, 20), ("L", 100 + q * 32, 4), ("L", 100 + q * 32, 38), ("Z",)), pen("#e2342f"))
    c.drawCircle(100, 21, 8, pen("#b81f28"))
    for y in (62, 90, 118): c.drawCircle(100, y, 4, pen(d))
    return s


def casquette():
    m, w = mat("#e2342f", .5), mat("#ffffff", .5)
    return [place(T.lathe("cq", [(1.0, 0), (1.02, .10), (.98, .36), (.80, .62), (.45, .78), (.001, .82)], m, 36), 0, .02, .98, -7, 0, 0), place(rbox("vi", 1.35, 1.0, .11, .32, m, rb=.04, rt=.04), 0, -1.18, .98, 6, 0, 0), place(ball("bt", .10, w, 12), 0, -.08, 1.82), place(rbox("ec", .62, .10, .40, .10, w), 0, -1.02, 1.12, 14, 0, 0)]


T.STYLE.update(pote=("#a86c45", "#2fa56a", "#3b4a6b", "#ffffff", ["#241a18", "#2e2220", "#1b1413"], "#1b1413", "pote"), amie=("#e8b48c", "#ffb92e", "#7a4fd0", "#7a4fd0", ["#3a2433", "#4a2f41", "#2e1b28"], "#2e1b28", "amie"),
               serveur=("#fad3b3", "#ffffff", "#26222d", "#26222d", ["#3b2a20", "#4a3528", "#2f2119"], "#2f2119", "serveur"))
T.HAUTS.update(pote=haut_pote, amie=haut_amie, serveur=haut_serveur); T.COIFFE.update(pote=casquette)
