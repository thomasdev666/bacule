"""
Décor et accessoires de « 23h14 » (nuit3d.py) : salon et couloir de Basile, fenêtre sur le village, escalier, lampadaires, lune,
balai, bol à clés, traces de boue, téléphone. Repère : on regarde vers +y ; le mur du fond est en y = 4, le village derrière.
"""
import math
import random

import skia

import courses3d_formes as C
import tribunal3d_formes as T
import ville3d_formes as F
from ville3d_formes import Matrix, ball, cube, image, join, mat, obj, pen, place, rbox, tex_mat

MUR, LARG, HAUT = 4.0, 7.6, 8.4          # mur du fond, demi-largeur, plafond
FX, FW, FZ, FH = -2.7, 3.7, 2.3, 3.9     # fenêtre : centre, largeur, bas, hauteur
PX, PW, PH = 3.35, 3.5, 6.0              # passages du couloir : escalier à -PX, porte à +PX
MARCHE, RECUL = .50, .95                 # hauteur et profondeur d'une marche
CREME, BOIS, BOIS2 = "#ecdcbc", "#8b552e", "#b98452"


def mur(ouv, nom):
    """Mur du fond percé de passages (centre, largeur, bas, haut), crème dedans, à colombages dehors."""
    M, B, L = mat(CREME, .8), mat(BOIS, .6), mat(BOIS2, .6); ps = []; A = lambda *a, **k: ps.append(cube(*a, **k)); x = -LARG
    for c, w, z0, z1 in sorted(ouv) + [(LARG + 1, 2, 0, 0)]:
        g = c - w / 2; l = g - x
        if l > .05:
            A(l, .4, HAUT, M, x + l / 2, 0, 0, r=.01); A(l, .10, 1.35, L, x + l / 2, -.22, 0, r=.02); A(l, .16, .14, B, x + l / 2, -.24, 1.35, r=.02); A(l, .16, .22, B, x + l / 2, -.24, 0, r=.02)
            for z in (.1, 4.1, HAUT - .5): A(l, .14, .32, B, x + l / 2, .25, z, r=.03)
            for q in (x + .2, g - .2): A(.32, .15, HAUT, B, q, .26, 0, r=.03)
        if z1:
            A(w, .4, HAUT - z1, M, c, 0, z1, r=.01); A(w + .5, .62, .30, B, c, 0, z1 - .04, r=.04)
            for q in (-1, 1): A(.30, .585, z1 - z0 + .1, B, c + q * (w / 2 + .05), 0, z0, r=.04)
            if z0: A(w, .4, z0, M, c, 0, 0, r=.01); A(w, .10, 1.35, L, c, -.22, 0, r=.02); A(w, .16, .14, B, c, -.24, 1.35, r=.02); A(w + .7, .95, .22, B, c, 0, z0 - .16, r=.05)
        x = c + w / 2
    o = join(ps, nom); place(o, 0, MUR + .2, 0); return o


def croisee():
    """Croisillons de la fenêtre et volets du dehors."""
    W, V = mat("#fff6e6", .5), mat("#3f9e8f", .5); ps = [cube(.12, .14, FH, W, 0, 0, FZ, r=.03), cube(FW, .11, .12, W, 0, 0, FZ + FH * .73, r=.03)]
    for q in (-1, 1): ps += [cube(.14, .18, FH, W, q * (FW / 2 - .17), 0, FZ, r=.03), cube(1.0, .14, FH + .2, V, q * (FW / 2 + .75), .48, FZ - .1, r=.05)]
    for z in (FZ + .06, FZ + FH - .2): ps.append(cube(FW - .3, .155, .14, W, 0, 0, z, r=.03))
    o = join(ps, "croisee"); place(o, FX, MUR + .2, 0); return o


def rideau():
    """Rideau plissé, accroché en 0, s'étend vers +x sur une largeur de 1 (on l'étire)."""
    n, vs = 60, []
    for z, k in ((0, 1.25), (1.2, 1.1), (3.0, .9), (FH + .9, .75)):
        for i in range(n): u = i / (n - 1); vs.append((u, .13 * k * math.sin(u * 6.283 * 4.5), z))
    o = obj("rideau", vs, [[j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i] for j in range(3) for i in range(n - 1)], mat("#c9573f", .85), weighted=False); m = o.modifiers.new("e", "SOLIDIFY"); m.thickness = .04; return o


def tringle(): o = join([cube(FW + 1.5, .09, .09, mat("#5c3c22", .4), 0, 0, 0, r=.04)] + [place(ball("b", .13, mat("#f2c14e", .3)), q * (FW / 2 + .8), 0, .05) for q in (-1, 1)], "tringle"); place(o, FX, MUR - .36, FZ + FH + .55); return o


def plafond():
    P = [mat(c, .7) for c in ("#a87646", "#b5814f", "#9c6c3e")]; ps = [cube(1.02, 14.5, .2, P[i % 3], -LARG + .5 + i, -3.0, HAUT, r=.02) for i in range(16)]
    ps += [cube(2 * LARG, .42, .42, mat(BOIS, .6), 0, y, HAUT - .40, r=.05) for y in (-6, -2.2, 1.6)]; return join(ps, "plafond")


def lustre():
    """Plafonnier suspendu, accroché en 0."""
    ab = T.lathe("abat", [(.10, -1.0), (.30, -1.05), (.72, -1.62), (.76, -1.68), (.70, -1.66), (.26, -1.10)], mat("#3f9e8f", .4)); return join([cube(.06, .06, 1.1, mat("#2a2230", .5), 0, 0, -1.05), place(T.cyl(.24, .12, mat("#5c3c22", .5)), 0, 0, -.10), ab, place(ball("amp", .24, mat("#e8dfc8", .3)), 0, 0, -1.48)], "lustre")


def cotes():
    """Murs de gauche et de droite."""
    ps = []
    for q in (-1, 1): ps += [cube(.4, 14, HAUT, mat(CREME, .8), q * (LARG + .2), -2.8, 0, r=.01), cube(.10, 14, 1.35, mat(BOIS2, .6), q * (LARG - .03), -2.8, 0, r=.02), cube(.16, 14, .14, mat(BOIS, .6), q * (LARG - .05), -2.8, 1.35, r=.02)]
    return join(ps, "cotes")


def face():
    """Quatrième mur : seulement vu du jardin, derrière Basile."""
    ps = [cube(2 * LARG, .3, HAUT, mat("#d9bf92", .8), 0, -5.6, 0, r=.01), cube(2 * LARG, .4, 1.35, mat(BOIS2, .6), 0, -5.55, 0, r=.02), cube(2.2, .2, 1.7, mat(BOIS, .6), -4.9, -5.4, 4.0, r=.05), cube(1.9, .22, 1.4, mat("#5cc4b4", .5), -4.9, -5.38, 4.15, r=.02),
          cube(1.5, .2, 2.2, mat(BOIS, .6), -.5, -5.4, 3.7, r=.05), cube(1.2, .22, 1.9, mat("#f48fb1", .5), -.5, -5.38, 3.85, r=.02)]
    return join(ps, "face")


def table():
    B, D = mat("#a9683a", .5), mat("#8a5230", .5); return join([cube(2.5, 1.6, .18, B, 0, 0, 1.75, r=.06), cube(2.2, 1.3, .22, D, 0, 0, 1.55, r=.04)] + [cube(.2, .2, 1.7, D, x, y, 0, r=.05) for x in (-1.0, 1.0) for y in (-.55, .55)], "table")


def lampe():
    """Lampe de chevet allumée : pied en 0."""
    return join([place(T.cyl(.26, .10, mat("#8a5230", .5)), 0, 0, 0), cube(.10, .10, .7, mat("#8a5230", .5), 0, 0, .05), T_z(T.lathe("abat", [(.50, .62), (.34, 1.22), (.31, 1.22), (.47, .62)], mat("#ffc77a", .6, 2.2)))], "lampe")


def T_z(o): return o


def interrupteur():
    o = join([cube(.44, .08, .66, mat("#fffaf0", .4), 0, 0, -.33, r=.06), cube(.15, .18, .26, mat("#e9dfc9", .4), 0, -.06, -.08, r=.04, rx=18)], "inter"); return o


def balai():
    """Balai en bois, milieu du manche en 0, brosse en bas."""
    P, Y = mat("#c98c4e", .5), mat("#e8bf58", .8); ps = [place(T.cyl(.085, 4.4, P, .04, 20), 0, 0, -1.9), place(rbox("t", .95, .30, .32, .10, mat("#a9683a", .5)), 0, 0, -2.12)]
    R = random.Random(2)
    for i in range(34): ps.append(cube(.075, .075, .95, Y, -.43 + .0263 * i, R.uniform(-.10, .10), -2.95 + R.uniform(-.05, .05), r=.02, ry=(i - 16.5) * .75))
    ps += [cube(.98, .33, .07, mat("#e2574c", .6), 0, 0, -2.32, r=.02)]; return join(ps, "balai")


def bol(): return T.lathe("bol", [(.001, .05), (.34, .04), (.36, 0), (.40, .03), (.74, .38), (.84, .66), (.80, .70), (.75, .66), (.62, .36), (.34, .14), (.001, .12)], mat("#9a5c31", .38))


def console():
    """Meuble d'entrée, avec trois crochets à clés vides au-dessus."""
    B, D = mat("#a9683a", .5), mat("#8a5230", .5); ps = [cube(2.7, 1.0, .18, B, 0, 0, 2.15, r=.05), cube(2.4, .85, .62, D, 0, 0, 1.55, r=.04), place(ball("p", .09, mat("#f2c14e", .3)), 0, -.47, 1.85)] + [cube(.18, .18, 1.6, D, x, y, 0, r=.05) for x in (-1.1, 1.1) for y in (-.3, .3)]
    return join(ps, "console")


def escalier():
    """Escalier sombre qui monte derrière le passage de gauche ; première marche devant le mur."""
    P, N = mat("#9a6a3e", .5), mat("#7a5130", .6); ps = [];
    for i in range(10):
        y = 2.2 + RECUL * i; ps += [cube(PW - .35, RECUL + .12, .12, P, 0, y + RECUL / 2 - .06, MARCHE * (i + 1) - .12, r=.03), cube(PW - .45, .10, MARCHE * (i + 1) - .06, N, 0, y + .03, 0, r=.01)]
    S = mat("#b9a582", .9)
    for q in (-1, 1): ps.append(cube(.3, 10, 15, S, q * (PW / 2 + .12), 9.4, 0, r=.01)); ps.append(cube(.16, .16, 2.9, mat(BOIS, .6), q * (PW / 2 - .10), 2.3, 0, r=.05)); ps.append(place(ball("b", .17, mat("#a9683a", .5)), q * (PW / 2 - .10), 2.3, 3.0))
    ps.append(cube(PW + .3, .3, 15, S, 0, 12.0, 0, r=.01)); ps.append(cube(PW + .3, 9, .3, S, 0, 8.9, 11, r=.01)); o = join(ps, "escalier"); place(o, -PX, 0, 0); return o


def trace(seed=0):
    """Empreinte de boue, pointe vers +y, à plat en 0."""
    M = mat("#4a2c17", .30, 0, .6); R = random.Random(seed); ps = [place(T.cyl(.21, .035, M, .015, 28), 0, .14, 0, 0, 0, 0, (1, 1.45, 1)), place(T.cyl(.17, .035, M, .015, 24), 0, -.32, 0, 0, 0, 0, (1, 1.05, 1))]
    for i in range(9): a = R.uniform(0, 6.283); d = R.uniform(.32, .62); ps.append(place(T.cyl(R.uniform(.025, .06), .025, M, .01, 14), d * math.cos(a) * .9, d * math.sin(a), 0))
    return join(ps, "trace")


def lampadaire():
    G = mat("#2c3346", .45); return join([cube(.5, .5, .35, G, 0, 0, 0, r=.08), cube(.17, .17, 4.6, G, 0, 0, .2, r=.06), cube(.55, .55, .10, G, 0, 0, 4.75, r=.04), place(rbox("v", .46, .46, .75, .10, mat("#ffd68a", .4, 9.0)), 0, 0, 4.85), cube(.70, .70, .16, G, 0, 0, 5.6, r=.06)], "lampadaire")


def lune(): return ball("lune", 1, mat("#f4f1de", .9, 2.6), 40)


def etoiles():
    R = random.Random(4); M = mat("#eef3ff", .9, 4.0); ps = []
    for i in range(110): ps.append(place(ball("e", R.choice((.10, .13, .20)), M, 6), R.uniform(-75, 75), 150, R.uniform(16, 95)))
    return join(ps, "etoiles")


def lucarne():
    """Petite fenêtre en haut du moulin, dans le repère du moulin : la lueur orange (indice n°1)."""
    m = bpy_mat("lueur"); return obj("lueur", [(-.50, -1.66, 6.0), (.50, -1.66, 6.0), (.50, -1.57, 7.2), (-.50, -1.57, 7.2)], [[0, 1, 2, 3]], m, smooth=False)


def bpy_mat(n):
    m = F.bpy.data.materials.get(n) or F.bpy.data.materials.new(n); m.use_nodes = True; return m


def peint_photo(photo):
    """Écran : conversation avec le numéro inconnu et la photo reçue."""
    s = skia.Surface(900, 1620); c = s.getCanvas(); c.drawPaint(pen("#101522")); f = T.fredoka
    c.drawTextBlob(skia.TextBlob("23:14", f(58)), 60, 92, pen("#ffffff")); c.drawRect(skia.Rect.MakeLTRB(0, 130, 900, 300), pen("#1c2438")); c.drawCircle(105, 215, 54, pen("#5b6785")); c.drawTextBlob(skia.TextBlob("?", f(80)), 84, 244, pen("#ffffff")); c.drawTextBlob(skia.TextBlob("Numéro inconnu", f(62)), 190, 236, pen("#ffffff"))
    r = skia.RRect.MakeRectXY(skia.Rect.MakeLTRB(45, 350, 855, 1370), 46, 46); c.save(); c.clipRRect(r, True)
    if photo: im = skia.Image.open(photo); k = max(810 / im.width(), 1020 / im.height()); w, h = im.width() * k, im.height() * k; c.drawImageRect(im, skia.Rect.MakeXYWH(450 - w / 2, 860 - h / 2, w, h), skia.SamplingOptions(skia.FilterMode.kLinear))
    c.restore(); c.drawRRect(r, pen("#3a4666", 1, 5)); c.drawTextBlob(skia.TextBlob("il y a 10 secondes", f(56)), 60, 1460, pen("#ffd54f")); return s


def peint_vide():
    s = skia.Surface(64, 108); s.getCanvas().drawPaint(pen("#cfe4ff")); return s


def eclaire(o, k):
    """Écran plus lumineux que dans les autres sketchs : il éclaire la pièce sombre."""
    for m in o.data.materials:
        if m and m.node_tree and "Image Texture" in m.node_tree.nodes: m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = k
    return o


def manche(o, a, b, k=.5):
    """Tend le manche du balai entre deux points (bas, haut)."""
    from mathutils import Vector
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); o.matrix_basis = Matrix.Translation(a.lerp(b, k)) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4(); return o


def panneau_cles():
    """Petite planche « CLÉS » avec trois crochets, tous vides."""
    S = skia.Surface(640, 220); c = S.getCanvas(); c.drawPaint(pen("#fff1d8")); f = T.fredoka(150); c.drawTextBlob(skia.TextBlob("CLÉS", f), 320 - f.measureText("CLÉS") / 2, 160, pen("#6b3f20"))
    e = obj("e", [(-.62, -.10, 0), (.62, -.10, 0), (.62, -.10, .43), (-.62, -.10, .43)], [[0, 1, 2, 3]], tex_mat("cles", image("cles", S), rough=.6), smooth=False, uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
    O = mat("#f2c14e", .3, 0, .7); return join([cube(1.7, .14, .98, mat("#a9683a", .5), 0, 0, -.42, r=.05), e] + [cube(.07, .22, .07, O, x, -.14, -.16, r=.02) for x in (-.5, 0, .5)] + [cube(.07, .06, .16, O, x, -.24, -.16, r=.02) for x in (-.5, 0, .5)], "panneau")
