"""Accessoires et figurants du sketch 3D « Le tribunal du retard ». Voir tribunal3d.py ; formes de base dans ville3d_formes.py."""
import math
import random

import numpy as np
import skia
from mathutils import Matrix

import ville3d_formes as F
from ville3d_formes import LILITA, ball, cube, image, join, lerp, mat, obj, path, pen, place, quads, rbox, tex_mat


def lathe(name, prof, m, n=40, weighted=True):
    """Volume de révolution autour de z ; prof : points (rayon, z) de bas en haut."""
    vs = [(max(r, .001) * math.cos(6.28319 * j / n), max(r, .001) * math.sin(6.28319 * j / n), z) for r, z in prof for j in range(n)]
    return obj(name, vs, quads(len(prof), n), m, weighted=weighted)


def cyl(r, h, m, b=.05, n=40):
    q = [(r - b * (1 - math.sin(a)), b * (1 - math.cos(a))) for a in np.linspace(0, math.pi / 2, 5)]
    return lathe("cyl", [(0.001, 0)] + q + [(x, h - z) for x, z in q[::-1]] + [(0.001, h)], m, n)


def bake(o):
    """Fige le placement d'une pièce avant assemblage."""
    return join([o], o.name)


# ---------------------------------------------------------------- objets
def paint_clock():
    s = skia.Surface(700, 700); c = s.getCanvas(); c.translate(350, 350); c.drawPaint(pen("#fff4da")); d = "#2a2230"
    c.drawCircle(0, 0, 338, pen("#e9d5ad", 1, 16))
    for i in range(60):
        big = i % 5 == 0; c.save(); c.rotate(i * 6); c.drawLine(0, -306, 0, -250 if big else -286, pen(d, 1, 22 if i % 15 == 0 else 13 if big else 5)); c.restore()
    for a, l, w in ((8.2 / 12 * 360, 150, 26), (12 * 6, 226, 18)):
        c.save(); c.rotate(a); c.drawLine(0, 34, 0, -l, pen(d, 1, w)); c.restore()
    c.drawCircle(0, 0, 25, pen("#e02f33")); return s


def clock():
    """Gros réveil rouge à deux cloches, tourné vers -y, rayon 1, centré en 0."""
    R, G, D = mat("#e2342f", .25), mat("#f5bf36", .22, 0, .7), mat("#3a3340", .4); ps = []
    prof = [(.001, -.36), (.80, -.36), (.92, -.31), (.99, -.20), (1.0, 0), (.99, .20), (.94, .32), (.90, .36), (.82, .36), (.80, .30), (.001, .30)]
    ps.append(place(lathe("r", prof, R, 56), 0, 0, 0, 90, 0, 0))
    ring = [(.80, .30), (.80, .39), (.84, .42), (.90, .39), (.92, .34), (.86, .30)]; ps.append(place(lathe("r", ring, G, 56), 0, 0, 0, 90, 0, 0))
    v = [(.82 * math.cos(a), -.315, .82 * math.sin(a)) for a in np.linspace(0, 6.28319, 56, endpoint=False)]
    f = obj("cadran", v, [list(range(56))[::-1]], tex_mat("cadran", image("cadran", paint_clock()), rough=.3), smooth=False, uv=[(.5 + x / 1.68, .5 + z / 1.68) for x, _, z in v]); ps.append(f)
    bell = [(.001, .42), (.16, .41), (.30, .35), (.40, .24), (.45, .10), (.47, 0), (.42, -.02), (.001, -.02)]
    for q in (-1, 1):
        a = math.radians(q * 33); ps.append(place(lathe("c", bell[::-1], G, 32), 1.06 * math.sin(a), 0, 1.06 * math.cos(a), 0, q * 33, 0)); ps.append(place(ball("b", .08, D, 12), 1.50 * math.sin(a), 0, 1.50 * math.cos(a)))
        ps.append(place(cyl(.09, .42, D, .03, 16), q * .56, 0, -.80, 0, 180 - q * 34, 0)); ps.append(place(ball("p", .15, G, 14), q * .80, 0, -1.13))
    ps.append(cube(.07, .07, .42, D, 0, 0, .98, r=.02)); ps.append(cube(.30, .16, .16, D, 0, 0, 1.36, r=.05))
    return join(ps, "reveil")


def link():
    """Maillon de chaîne allongé selon z."""
    m = mat("#aeb6c4", .22, 0, .8); vs, n, k = [], 24, 10
    for i in range(n):
        a = 6.28319 * i / n; c = np.array((.085 * math.cos(a), 0, .085 * math.sin(a) + (.065 if math.sin(a) > 0 else -.065))); u = np.array((math.cos(a), 0, math.sin(a)))
        for j in range(k): b = 6.28319 * j / k; vs.append(c + .034 * (math.cos(b) * u + math.sin(b) * np.array((0, 1, 0))))
    fs = [[i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k] for i in range(n) for j in range(k)]
    return obj("maillon", vs, fs, m, weighted=False)


def toothbrush():
    """Brosse à dents : la tête en 0, le manche vers +x."""
    B, W = mat("#22b8c9", .3), mat("#ffffff", .5)
    ps = [cube(1.25, .15, .13, B, .72, 0, -.065, r=.05), cube(.42, .19, .11, W, .02, 0, -.055, r=.04), cube(.30, .17, .10, mat("#ffffff", .35), 1.02, 0, -.05, r=.03)]
    ps += [cube(.055, .15, .17, mat("#dff6ff" if i % 2 else "#8fd9ff", .7), -.13 + i * .075, 0, .04, r=.015) for i in range(5)]
    return join(ps, "brosse")


def wrap(text, f, w):
    out, cur = [], ""
    for m in text.split(" "):
        if cur and f.measureText(cur + " " + m) > w: out.append(cur); cur = m
        else: cur = (cur + " " + m).strip()
    return out + [cur]


def fredoka(z): return skia.Font(skia.Typeface.MakeFromFile(F.os.path.join(F.ROOT, "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf")), z)


def paint_phone(msg, mine=True, nom="Les potes"):
    s = skia.Surface(600, 1080); c = s.getCanvas(); c.drawPaint(pen("#cfe0ee"))
    c.drawRect(skia.Rect.MakeLTRB(0, 0, 600, 170), pen("#3b8df0")); c.drawCircle(92, 100, 44, pen("#ffffff")); f = fredoka(58); c.drawTextBlob(skia.TextBlob(nom, f), 158, 120, pen("#ffffff"))
    for y, w, me in ((215, 300, 0), (305, 220, 0)): c.drawRoundRect(skia.Rect.MakeXYWH(30, y, w, 66), 30, 30, pen("#b4c8d8"))
    if msg:
        f = fredoka(72); L = wrap(msg, f, 460); w = max(f.measureText(x) for x in L) + 70; h = 84 * len(L) + 50; x = 570 - w if mine else 30; y = 410
        c.drawRoundRect(skia.Rect.MakeXYWH(x, y, w, h), 46, 46, pen("#2fbf5b" if mine else "#ffd54f"))
        for i, q in enumerate(L): c.drawTextBlob(skia.TextBlob(q, f), x + 35, y + 86 + 84 * i, pen("#ffffff" if mine else "#1d1a24"))
    return s


def phone(name, surf):
    """Téléphone debout, écran vers -y, centré en 0 (0,80 x 1,44)."""
    a = rbox("t", .86, .13, 1.50, .11, mat("#2b2734", .3), rb=.05, rt=.05); place(a, 0, 0, -.75)
    m = tex_mat(name, image(name, surf), rough=.25); b = m.node_tree.nodes["Principled BSDF"]; m.node_tree.links.new(m.node_tree.nodes["Image Texture"].outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = .22
    e = [(-.385, -.069, -.67), (.385, -.069, -.67), (.385, -.069, .67), (-.385, -.069, .67)]
    return join([a, obj("e", e, [[0, 1, 2, 3]], m, smooth=False, uv=[(0, 0), (1, 0), (1, 1), (0, 1)])], name)


def bubble(text, col="#2fbf5b"):
    """Bulle de message en relief, tournée vers -y, centrée en 0."""
    f = fredoka(150); w = f.measureText(text); W, H = int(w + 190), 300; s = skia.Surface(W, H); c = s.getCanvas(); c.drawPaint(pen(col)); c.drawTextBlob(skia.TextBlob(text, f), 95, 202, pen("#ffffff"))
    k = 1.02 / H; q = F.rrect(W * k, 1.02, .42); n = len(q); vs = [(x, y, z) for y in (-.13, .13) for x, z in q]
    m = tex_mat("bulle" + text, image("bulle" + text, s), rough=.4); o = obj("bulle", vs, [list(range(n))] + [[(i + 1) % n, i, n + i, n + (i + 1) % n] for i in range(n)] + [list(range(n, 2 * n))[::-1]], mat(col, .4), smooth=False, uv=[(.5 + x / (W * k), .5 + z / 1.02) for x, _, z in vs])
    o.data.materials.append(m); o.data.polygons[0].material_index = 1
    t = obj("q", [(-.30, -.12, -.40), (.12, -.12, -.44), (-.52, -.12, -.84), (-.30, .12, -.40), (.12, .12, -.44), (-.52, .12, -.84)], [[0, 2, 1], [3, 4, 5], [0, 1, 4, 3], [1, 2, 5, 4], [2, 0, 3, 5]], mat(col, .4), smooth=False); t.location.x = -W * k * .22
    place(t, -W * k * .22, 0, 0); return join([o, t], "bulle")


def gavel():
    """Marteau de juge : manche vers -x depuis la tête, tête d'axe z centrée en 0."""
    W, D, G = mat("#8d5228", .35), mat("#6b3c1c", .4), mat("#f5bf36", .22, 0, .7); ps = []
    ps.append(place(lathe("m", [(.001, -.62), (.40, -.62), (.45, -.57), (.45, -.40), (.38, -.34), (.38, .34), (.45, .40), (.45, .57), (.40, .62), (.001, .62)], W, 32), 0, 0, 0))
    for z in (-.30, .22): ps.append(place(cyl(.415, .09, G, .02, 32), 0, 0, z))
    ps.append(place(cyl(.12, 1.9, D, .05, 18), 0, 0, 0, 0, -90, 0)); ps.append(place(ball("p", .17, D, 14), -1.9, 0, 0)); return join(ps, "marteau")


def paint_board(n):
    s = skia.Surface(1100, 700); c = s.getCanvas(); c.drawPaint(pen("#fbeed2")); c.drawRoundRect(skia.Rect.MakeLTRB(26, 26, 1074, 674), 30, 30, pen("#c9a56b", 1, 12)); R = random.Random(3)
    for i in range(26): y = R.uniform(40, 660); c.drawLine(R.uniform(40, 500), y, R.uniform(600, 1060), y + R.uniform(-5, 5), pen("#e8d2a4", .7, 3))
    for i, (h, t) in enumerate((("20h12", "« J'ARRIVE »"), ("20h29", "« AU FEU ROUGE »"))[:n]):
        y = 60 + i * 300; f = skia.Font(LILITA, 116); c.drawTextBlob(skia.TextBlob(h, f), 550 - f.measureText(h) / 2, y + 122, pen("#2a2230")); f = skia.Font(LILITA, 122); c.drawTextBlob(skia.TextBlob(t, f), 550 - f.measureText(t) / 2, y + 252, pen("#e02f33"))
    return s


def board(n):
    """Pancarte tenue par un manche, tournée vers -y ; le bas du manche en 0."""
    w, h = 3.5, 2.23; o = rbox("p", w, .16, h, .06, mat("#e2c189", .6), uv=(-w / 2, w / 2, 0, h)); o.data.materials.append(tex_mat(f"pancarte{n}", image(f"pancarte{n}", paint_board(n)), rough=.6))
    for p in o.data.polygons:
        if p.normal.y < -.97: p.material_index = 1
    place(o, 0, 0, .75); return join([o, cube(.20, .14, 1.4, mat("#8d5228", .5), 0, .12, 0, r=.05)], f"pancarte{n}")


def bench():
    """Pupitre de la juge, 5,4 de large, dessus à 3,3 ; face avant en y = 0."""
    W, D, L = mat("#a9693a", .45), mat("#7d4622", .45), mat("#c4854a", .45); G = mat("#f5bf36", .22, 0, .7); ps = [cube(5.4, 1.6, 3.0, W, 0, .8, 0, r=.08), cube(5.9, 2.0, .34, D, 0, .75, 2.98, r=.10), cube(5.7, 1.8, .30, D, 0, .78, 0, r=.08)]
    for x in (-1.82, 0, 1.82): ps += [cube(1.55, .12, 2.1, L, x, 0, .55, r=.05), cube(1.22, .14, 1.76, W, x, -.02, .72, r=.05)]
    ps.append(place(cyl(.62, .12, G, .04), 0, -.06, 1.60, 90, 0, 0)); ps.append(place(cyl(.52, .05, mat("#fff4da", .4), .02), 0, -.17, 1.60, 90, 0, 0))
    for a, l in ((246, .22), (72, .34)): b = math.radians(a); ps.append(cube(.08, .05, l, mat("#2a2230", .4), 0, -.24, 1.60, r=.02, ry=a))
    ps.append(place(cyl(.62, .16, D, .05), -1.7, .35, 3.32)); ps.append(place(cyl(.50, .08, L, .03), -1.7, .35, 3.48)); return join(ps, "pupitre")


def dock():
    """Box de l'accusé : barrière de 3,4 de large, haute de 2, face en y = 0."""
    W, D = mat("#a9693a", .45), mat("#7d4622", .45); ps = [cube(3.7, .34, .26, D, 0, 0, 1.86, r=.09), cube(3.5, .24, .22, D, 0, 0, .12, r=.06)]
    ps += [cube(.20, .16, 1.7, W, -1.45 + i * .58, 0, .2, r=.05) for i in range(6)]
    for q in (-1, 1): ps += [cube(.34, .34, 2.3, D, q * 1.75, 0, 0, r=.07), place(ball("b", .22, mat("#f5bf36", .22, 0, .7), 16), q * 1.75, 0, 2.42), cube(.24, 2.2, .24, D, q * 1.75, 1.1, 1.86, r=.07), cube(.16, 2.0, 1.3, W, q * 1.75, 1.1, .3, r=.05)]
    return join(ps, "box")


def kebab():
    """Kebab debout dans son papier, posé en 0, haut de 1,9."""
    R = random.Random(8); ps = [lathe("p", [(.001, 0), (.26, 0), (.31, .05), (.50, .95), (.53, 1.0), (.50, 1.0), (.001, .96)], mat("#ffffff", .55), 28), lathe("p", [(.345, .22), (.365, .23), (.415, .47), (.395, .48)], mat("#e2342f", .5), 28), lathe("p", [(.42, .60), (.44, .61), (.48, .80), (.46, .81)], mat("#e2342f", .5), 28)]
    ps.append(place(lathe("b", [(.001, 0), (.44, .1), (.55, .6), (.56, .75), (.50, .82), (.001, .8)], mat("#e3ab62", .6), 28), 0, 0, .78))
    for i in range(34):
        a, r = R.uniform(0, 6.28), .46 * math.sqrt(R.random()); k = R.random()
        q = place(ball("g", R.uniform(.10, .17), mat("#6fc545" if k < .34 else "#8a4a26" if k < .74 else "#e8443a" if k < .9 else "#fff6e6", .55), 10), r * math.cos(a), r * math.sin(a), 1.60 + .16 * (1 - r) + R.uniform(-.04, .10), 0, 0, 0, (1, 1, .7)); ps.append(q)
    return join(ps, "kebab")


def sock():
    W, L = mat("#ffffff", .75), mat("#dfe6ee", .8)
    def up(k): return (lerp(1, .86, k), lerp(1.0, .62, F.clamp(k * 1.2) ** .8), 0, lerp(0, .25, F.clamp(k * 1.2) ** .8))
    def toe(k): return (lerp(1, .86, k), lerp(1, .72, k), 0, lerp(0, .08, k))
    ps = [place(rbox("s", .92, 1.42, .86, .32, W, rb=.14, rt=.10, shape=up), 0, -.16, 0), place(rbox("s", .925, .50, .52, .24, L, rb=.13, rt=.18, shape=toe), 0, -.66, .01)]
    return join(ps, "chaussette_nue")


def thumb(skin): return rbox("pouce", .36, .40, .66, .16, mat(skin, .5))


def wig():
    """Perruque de juge à rouleaux, dans le repère de la tête."""
    W, S = mat("#fbfaf6", .75), mat("#e7e4dc", .8); R = random.Random(5); ps = []
    for el, n in ((86, 1), (68, 9), (48, 14), (28, 17), (8, 19), (-12, 20)):
        for i in range(n):
            az = -180 + 360 * (i + .5 * (el // 20 % 2)) / n; f = abs(az)
            if el < 40 and f < 62: continue
            p = F.on_head(az, el, .30); r = R.uniform(.25, .29) * (1.5 if el > 80 else 1); ps.append(place(ball("b", r, W if R.random() < .8 else S, 14), *p, 0, 0, 0, (1, 1, .92)))
    for q in (-1, 1):       # rouleaux qui tombent sur les épaules
        for j, y in enumerate((-.42, .02, .44)):
            for i in range(6 if j else 5): ps.append(place(cyl(.235, .44, W if (i + j) % 2 else S, .11, 20), q * (1.03 + .03 * i), y - .22, .62 - i * .24, -90, 0, 0))
    return join(ps, "perruque")


def siren():
    """Gyrophare sanglé sur la tête : sangle et socle ; la coupole est à part (elle clignote)."""
    D = mat("#26222d", .5); ps = [place(cyl(.52, .20, D, .05), 0, 0, 1.46)]
    for q in (-1, 1): ps.append(cube(.12, .34, 1.50, D, q * .93, -.10, -.02, r=.04)); ps.append(cube(1.0, .34, .12, D, q * .48, -.10, 1.44, r=.04, ry=q * 9))
    m = mat("#ff2418", .15, 1.0); dome = place(lathe("coupole", [(.001, 0), (.44, 0), (.44, .30), (.40, .50), (.29, .66), (.13, .74), (.001, .75)], m, 28), 0, 0, 1.64)
    return join(ps, "sangle"), bake(dome), m


# ---------------------------------------------------------------- figurants
def paint_shirt(kind):
    s = skia.Surface(1024, 1024); c = s.getCanvas(); c.scale(5.12, 5.12)
    if kind == "agent":
        c.drawPaint(pen("#2f3f73")); c.drawPath(path(("M", 62, -5), ("L", 100, 44), ("L", 138, -5), ("Z",)), pen("#dfe8f7")); c.drawPath(path(("M", 92, 14), ("L", 108, 14), ("L", 112, 74), ("L", 100, 88), ("L", 88, 74), ("Z",)), pen("#e2342f"))
        c.drawCircle(150, 72, 22, pen("#f5bf36")); c.drawCircle(150, 72, 15, pen("#fff4da")); c.drawLine(150, 72, 150, 62, pen("#2a2230", 1, 3.4)); c.drawLine(150, 72, 157, 76, pen("#2a2230", 1, 3.4))
        for y in (112, 140, 168): c.drawCircle(100, y, 4.5, pen("#f5bf36"))
    elif kind == "mamie":
        c.drawPaint(pen("#8a63c9")); R = random.Random(2)
        for i in range(8):
            for j in range(8): c.drawCircle(14 + 25 * i + 12 * (j % 2), 12 + 25 * j, 4.6, pen("#ffffff", .85))
        c.drawPath(path(("M", 30, -5), ("L", 100, 92), ("L", 170, -5), ("Z",)), pen("#f3e6ff"))
    else:
        c.drawPaint(pen("#f2a13a"))
        for y in range(0, 200, 40): c.drawRect(skia.Rect.MakeXYWH(0, y, 200, 18), pen("#fff1d8"))
    return s


STYLE = {     # peau, haut, bas, chaussures, cheveux, sourcils, matière du torse
    "agent1": ("#8d5a3a", "#2f3f73", "#26315a", "#3a3340", ["#241a18", "#2e2220", "#1b1413"], "#1b1413", "agent"), "agent2": ("#fad3b3", "#2f3f73", "#26315a", "#3a3340", ["#d9682c", "#e67a3a", "#c4571f"], "#b04c18", "agent"),
    "mamie": ("#f7cfae", "#8a63c9", "#5b4b8a", "#b85ba6", ["#e4e4ea", "#f2f2f6", "#d2d2dc"], "#b9b9c6", "mamie"), "papi": ("#e0a57c", "#f2a13a", "#6d7f4a", "#8b552e", ["#6b4a32", "#7b563b", "#5a3d29"], "#4a3222", "papi")}

HAUTS, COIFFE = {}, {}      # dessins de haut et coiffes ajoutés par les autres sketchs


class Figurant(F.Perso):
    """Villageois : mêmes articulations que Basile, sans poutre ni blocs."""

    def __init__(self, who):
        skin, top, low, shoes, hairs, self.brow, kind = STYLE[who]; self.who, self.boy, self.skin, self.key = who, True, skin, None; S = mat(skin, .5)
        X, Y = (1, 0, 0), (0, 1, 0); T = lambda *a: F.Tube(who + a[0], *a[1:]); j, t = mat(low, .55), mat(top, .55); self.legs, self.arms = [], []
        for _ in (0, 1): self.legs.append([T("jambe", 0, .97, .97, .97, .16, j, X)]); self.arms.append([T("main", .70, 1, .86, .86, .17, S, Y), T("manche", 0, .79, .97, .97, .16, t, Y)])
        R = self.rigid = {}; R["torse"] = rbox(who + "torse", 2.0, 1.02, 2.0, .15, tex_mat(who + "t", image(who + "t", (HAUTS.get(kind) or (lambda: paint_shirt(kind)))()), rough=.5), rt=.13, uv=(-1, 1, 0, 2)); R["hanches"] = rbox(who + "h", 2.03, 1.05, .56, .15, j)
        R["ceinture"] = rbox("ce", 2.09, 1.11, .27, .16, mat("#26222d", .45), rb=.05, rt=.05); R["boucle"] = rbox("bo", .46, .10, .36, .07, mat("#f5bf36", .25, 0, .7)); R["cou"] = rbox("cou", .62, .60, .4, .2, S)
        self.face_mat = tex_mat(who + "visage", image(who + "visage", F.paint_face(who, {})), under=skin, rough=.5); h = rbox(who + "tete", 1.40, 1.32, 1.24, .46, S, rb=.40, rt=.22, uv=(-F.FW / 2, F.FW / 2, .62 - F.FH / 2, .62 + F.FH / 2)); h.data.materials.append(self.face_mat)
        for p in h.data.polygons:
            if p.normal.y < -.18: p.material_index = 1
        R["tete"] = h; hr = F.hair("lea" if who == "amie" else "basile"); base = {}
        for i, m in enumerate(hr.data.materials): hr.data.materials[i] = base.setdefault(m.name, mat(hairs[i % 3], .5))
        ps = [hr]
        if who == "mamie": ps += [place(ball("chignon", .46, mat(hairs[1], .5), 18), 0, .15, 1.62), place(ball("chignon", .20, mat("#f2699c", .4), 12), 0, .1, 1.32, 0, 0, 0, (1.9, 1.9, .5))]
        if who == "papi": st = mat("#ecc774", .7); ps += [place(cyl(1.32, .12, st, .05), 0, 0, 1.12, -6, 0, 0), place(lathe("ch", [(.001, 0), (.88, 0), (.84, .5), (.70, .66), (.001, .70)], st, 32), 0, .02, 1.18, -6, 0, 0), place(cyl(.90, .16, mat("#e2342f", .5), .03), 0, .02, 1.22, -6, 0, 0)]
        if who in ("agent2", "papi", "serveur"): ps += [place(rbox("mo", .44, .16, .17, .07, mat(hairs[0], .5)), q * .19, -.70, .335, 0, q * 14, 0) for q in (-1, 1)]
        ps += COIFFE.get(who, list)()
        R["cheveux"] = join(ps, "cheveux_" + who); R["oreilles"] = join([place(rbox("or", .16, .28, .36, .07, S), q * .715, .05, .40) for q in (-1, 1)], "oreilles"); self.shoes = [F.shoe(who + "basket", shoes) for _ in (0, 1)]
        self.beam = F.Tube(who + "poutre", 0, 1, .1, .1, .02, j, Y); self.pegs, self.blocks, self.drops = [], {}, []

    def pose(self, p): p["face"].setdefault("browCol", self.brow); super().pose(p)
