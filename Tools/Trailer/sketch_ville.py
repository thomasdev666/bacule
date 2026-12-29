"""
Sketch « Dans cette ville » : les 10 premières secondes d'une vidéo verticale (1080 × 1920, 60 images/s), dessinées en
vectoriel d'après un script de 10 secondes. Aucune interface du jeu, aucune musique : voix et bruitages (sketch_ville_son.py).

  pip install skia-python
  python3 Tools/Trailer/sketch_ville.py image <dossier> 0.5,2.6,7.4     (images de contrôle)
  python3 Tools/Trailer/sketch_ville.py video <sortie.mp4> <son.wav>

Repère d'un personnage : origine entre les pieds, y vers le haut négatif, 1 unité = 1 pixel dans le plan large.
"""
import math
import os
import subprocess
import sys
from multiprocessing import Process

import skia

W, H, FPS, DUR = 1080, 1920, 60, 10.0
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FACE = skia.Typeface.MakeFromFile(os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/LilitaOne-Regular.ttf"))
INK = "#16161b"
# Chute des blocs : valeur, début, impact, décalage sur la poutre.
DROPS = [(4, 5.05, 5.42, -185), (8, 5.46, 5.82, -95), (16, 5.92, 6.28, 165), (2, 6.40, 6.72, -95), (32, 6.95, 7.36, 35)]
BLOCK = {2: (56, 56, "#f1c79a", "#523117"), 4: (72, 72, "#ef7663", "#ffffff"), 8: (94, 94, "#a6334a", "#ffffff"),
         16: (120, 120, "#7f5cc9", "#ffffff"), 32: (162, 132, "#4ca6e8", "#ffffff")}
HALF = 238          # demi-longueur de la poutre
HAND = 104          # écart des mains
CAPTION_BOTTOM = 1304


# ---------------------------------------------------------------- outils
def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def lerp(a, b, k):
    return a + (b - a) * k


def smooth(a, b, x):
    x = clamp((x - a) / (b - a))
    return x * x * (3 - 2 * x)


def rgb(h):
    h = h.lstrip("#")
    return [int(h[i:i + 2], 16) for i in (0, 2, 4)]


def mix(a, b, k):
    p, q = rgb(a), rgb(b)
    return "#%02x%02x%02x" % tuple(int(round(lerp(u, v, clamp(k)))) for u, v in zip(p, q))


def col(h, a=1.0):
    r, g, b = rgb(h)
    return skia.Color(r, g, b, int(255 * clamp(a)))


def fill(h, a=1.0):
    return skia.Paint(AntiAlias=True, Dither=True, Color=col(h, a))


def line(h, w, a=1.0):
    return skia.Paint(AntiAlias=True, Color=col(h, a), Style=skia.Paint.kStroke_Style, StrokeWidth=w,
                      StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join)


def P(*cmds):
    """Chemin : ('M',x,y) ('L',x,y) ('Q',…) ('C',…) ('Z',)."""
    b = skia.Path()
    for c in cmds:
        k, v = c[0], c[1:]
        if k == "M": b.moveTo(*v)
        elif k == "L": b.lineTo(*v)
        elif k == "Q": b.quadTo(*v)
        elif k == "C": b.cubicTo(*v)
        else: b.close()
    return b


def rr(x, y, w, h, r):
    p = skia.Path()
    p.addRoundRect(skia.Rect.MakeXYWH(x, y, w, h), r, r)
    return p


def oval(cx, cy, rx, ry):
    p = skia.Path()
    p.addOval(skia.Rect.MakeLTRB(cx - rx, cy - ry, cx + rx, cy + ry))
    return p


def poly(pts, closed=False):
    p = skia.Path()
    p.moveTo(*pts[0])
    for q in pts[1:]:
        p.lineTo(*q)
    if closed:
        p.close()
    return p


def thick(path, w):
    out = skia.Path()
    line("#000000", w).getFillPath(path, out)
    return skia.Simplify(out) or out


def union(*ps):
    out = ps[0]
    for p in ps[1:]:
        out = skia.Op(out, p, skia.kUnion_PathOp) or out
    return out


def moved(p, dx, dy):
    q = skia.Path(p)
    q.offset(dx, dy)
    return q


def toon(c, path, color, ow, shade=(7, 6), light=None, dark=0.22, outline=True):
    """Aplat + ombre franche en bas à droite + liseré clair en haut à gauche + contour noir."""
    if outline:
        c.drawPath(path, line(INK, ow * 2))
    c.save()
    c.clipPath(path, skia.ClipOp.kIntersect, True)
    c.drawPaint(fill(color))
    if shade:
        s = skia.Op(path, moved(path, -shade[0], -shade[1]), skia.kDifference_PathOp)
        if s:
            c.drawPath(s, fill(mix(color, "#2a1240", dark)))
    if light:
        s = skia.Op(path, moved(path, light[0], light[1]), skia.kDifference_PathOp)
        if s:
            c.drawPath(s, fill(mix(color, "#ffffff", 0.42)))
    c.restore()


def wob(t, f, seed=0.0):
    """Tremblement lisse et déterministe, entre -1 et 1 environ."""
    return (math.sin(t * f * 6.283 + seed * 1.7) + 0.6 * math.sin(t * f * 10.93 + seed * 3.1 + 1.3)) / 1.6


def spring(x, f=3.6, d=7.5):
    return 0.0 if x <= 0 else 1 - math.exp(-d * x) * math.cos(6.283 * f * x)


def kick(x, d=9.0, f=4.0):
    return 0.0 if x <= 0 else math.exp(-d * x) * math.sin(6.283 * f * x)


def text(c, s, cx, cy, size, color, ow=0.0, outline="#0c0c10"):
    f = skia.Font(FACE, size)
    f.setSubpixel(True)
    w = f.measureText(s)
    cap = size * 0.70
    x, y = cx - w / 2, cy + cap / 2
    blob = skia.TextBlob(s, f)
    if ow:
        c.drawTextBlob(blob, x, y, line(outline, ow * 2))
    c.drawTextBlob(blob, x, y, fill(color))
    return w


# ---------------------------------------------------------------- décor
def cloud(c, x, y, s, tint):
    c.save(); c.translate(x, y); c.scale(s, s)
    p = union(oval(-70, 6, 58, 40), oval(-8, -22, 70, 58), oval(66, 0, 60, 46), rr(-126, 6, 252, 42, 21))
    toon(c, p, tint, 5, shade=(0, 16), dark=0.10)
    c.restore()


def house(c, x, y, s, roof, flip=1, smoke=0.0):
    c.save(); c.translate(x, y); c.scale(s * flip, s)
    for i in range(3):
        k = (smoke * 0.35 + i / 3) % 1
        c.drawCircle(62 + 14 * math.sin(k * 5 + i), -190 - 95 * k, 9 + 15 * k, fill("#ffffff", 0.65 * (1 - k)))
    toon(c, rr(48, -196, 28, 60, 3), "#9a6a55", 4.5)
    toon(c, rr(-82, -104, 164, 106, 5), "#f5ecd8", 4.5, shade=(14, 0), dark=0.14)
    b = line("#7a4d2c", 9)
    for q in ([(-74, -98), (-74, -4)], [(74, -98), (74, -4)], [(-74, -58), (-26, -58)], [(-74, -98), (-28, -60)], [(28, -58), (74, -58)]):
        c.drawPath(poly(q), b)
    toon(c, rr(-22, -66, 40, 68, 5), "#7b4a2b", 4)
    c.drawCircle(10, -30, 3.4, fill("#f2c14e"))
    toon(c, rr(34, -48, 30, 30, 4), "#bfe9ff", 3.5, shade=None)
    c.drawPath(poly([(49, -48), (49, -18)]), line(INK, 3)); c.drawPath(poly([(34, -33), (64, -33)]), line(INK, 3))
    r = P(("M", -106, -92), ("L", -62, -168), ("Q", -58, -174, -50, -174), ("L", 50, -174), ("Q", 58, -174, 62, -168), ("L", 106, -92), ("Q", 108, -84, 98, -84), ("L", -98, -84), ("Q", -108, -84, -106, -92), ("Z",))
    toon(c, r, roof, 5, shade=(0, 12), light=(0, 7))
    c.save(); c.clipPath(r, skia.ClipOp.kIntersect, True)
    t = line(mix(roof, "#2a1240", 0.35), 4)
    for j, yy in enumerate((-150, -128, -106)):
        for k in range(-6, 7):
            c.drawArc(skia.Rect.MakeXYWH(k * 24 + (j % 2) * 12 - 12, yy - 10, 24, 18), 0, 180, False, t)
    c.restore()
    c.restore()


def windmill(c, x, y, s, t):
    c.save(); c.translate(x, y); c.scale(s, s)
    body = P(("M", -46, 0), ("L", -30, -176), ("L", 30, -176), ("L", 46, 0), ("Z",))
    toon(c, body, "#c08a55", 5, shade=(16, 0))
    c.save(); c.clipPath(body, skia.ClipOp.kIntersect, True)
    for yy in range(-150, 0, 30):
        c.drawLine(-60, yy, 60, yy, line("#7a4d2c", 4))
    c.restore()
    toon(c, rr(-15, -48, 30, 50, 12), "#5c3c22", 4)
    toon(c, P(("M", -42, -172), ("Q", -34, -222, 0, -226), ("Q", 34, -222, 42, -172), ("Z",)), "#a6433a", 5, shade=(10, 0))
    c.translate(0, -178); c.rotate(t * 26)
    for i in range(4):
        c.save(); c.rotate(90 * i)
        toon(c, rr(-5, -128, 10, 128, 3), "#7a4d2c", 3.5, shade=None)
        toon(c, rr(5, -124, 32, 88, 3), "#f7efdd", 3.5, shade=None)
        for yy in (-102, -80, -58):
            c.drawLine(5, yy, 37, yy, line("#b99b72", 3.4))
        c.restore()
    toon(c, oval(0, 0, 11, 11), "#5c3c22", 3.5, shade=None)
    c.restore()


def bush(c, x, y, s, k=0):
    c.save(); c.translate(x, y); c.scale(s, s)
    p = union(oval(-46, -22, 44, 36), oval(0, -46, 50, 46), oval(48, -24, 44, 38), rr(-88, -26, 178, 30, 14))
    toon(c, p, "#43a854" if k else "#2d8a3f", 5, shade=(0, 15), light=(0, 8))
    c.restore()


def tuft(c, x, y, s, t, color="#3f9130"):
    a = 7 * wob(t, 0.55, x * 0.013) + 3
    for i, (dx, h) in enumerate(((-13, 26), (0, 38), (13, 24))):
        p = P(("M", x + (dx - 6) * s, y), ("Q", x + dx * s, y - h * 0.5 * s, x + (dx * 1.7 + a) * s, y - h * s), ("Q", x + (dx + 5) * s, y - h * 0.4 * s, x + (dx + 6) * s, y), ("Z",))
        c.drawPath(p, fill(color))


def flower(c, x, y, s, t, color):
    a = 5 * wob(t, 0.5, x * 0.02)
    c.drawPath(P(("M", x, y), ("Q", x, y - 18 * s, x + a * s, y - 32 * s)), line("#3f9130", 5 * s))
    c.save(); c.translate(x + a * s, y - 32 * s); c.scale(s, s)
    p = union(*[oval(9 * math.cos(k * 1.2566), 9 * math.sin(k * 1.2566), 8, 8) for k in range(5)])
    toon(c, p, color, 3, shade=None)
    c.drawCircle(0, 0, 5, fill("#ffd54f"))
    c.restore()


HORIZON = 832


def scenery(c, t, warm=0.0, pan=0.0, sun=False, heat=0.0):
    """Le village. warm : 0 = plein jour, 1 = coucher de soleil western. pan : décalage latéral (parallaxe)."""
    top, midc, low = mix("#3697f0", "#4c5987", warm), mix("#86c9fb", "#e09a6c", warm), mix("#d3f4ff", "#ffd68a", warm)
    top, midc, low = mix(top, "#4f86e6", heat), mix(midc, "#ffc7a6", heat), mix(low, "#ffe0a0", heat)
    sky = skia.Paint(Dither=True, Shader=skia.GradientShader.MakeLinear([skia.Point(0, -200), skia.Point(0, HORIZON)],
                     [col(top), col(midc), col(low)], [0.0, 0.58, 1.0]))
    c.drawRect(skia.Rect.MakeLTRB(-600, -700, W + 600, HORIZON + 60), sky)
    if sun:
        c.save(); c.translate(560, 640)
        for i in range(14):
            c.save(); c.rotate(i * 360 / 14 + t * 5)
            c.drawPath(poly([(-46, -1500), (46, -1500), (0, 0)], True), fill("#fff0b8", 0.16))
            c.restore()
        c.drawCircle(0, 0, 330, fill("#fff0b8", 0.45)); c.drawCircle(0, 0, 250, fill("#fff6d2", 0.8))
        c.restore()
    tint = mix("#ffffff", "#ffe0c4", max(warm, heat))
    for i, (x, y, s, v) in enumerate(((150, 250, 1.15, 9), (820, 160, 1.35, 7), (520, 420, 0.8, 12), (1120, 430, 0.95, 10), (-180, 480, 0.8, 8))):
        cloud(c, x + v * t - pan * 0.15, y, s, tint)
    g = lambda h: mix(h, "#8a5a3a", warm * 0.55)
    far = P(("M", -500, 900), ("L", -500, 770), ("Q", -250, 660, 40, 742), ("Q", 260, 800, 470, 730), ("Q", 720, 650, 960, 738), ("Q", 1240, 800, 1600, 700), ("L", 1600, 900), ("Z",))
    c.save(); c.translate(-pan * 0.3, 0)
    toon(c, far, g("#93d264"), 5, shade=None, light=(0, 9))
    windmill(c, 118, 768, 0.98, t)
    c.restore()
    c.save(); c.translate(-pan * 0.5, 0)
    near = P(("M", -500, 960), ("L", -500, 820), ("Q", -200, 760, 120, 812), ("Q", 420, 850, 640, 800), ("Q", 900, 750, 1200, 816), ("L", 1600, 790), ("L", 1600, 960), ("Z",))
    toon(c, near, g("#75c452"), 5, shade=None, light=(0, 9))
    house(c, 300, 838, 0.84, g("#be523e"), 1, t)
    house(c, 545, 846, 0.96, g("#c86043"), -1, t + 1.3)
    house(c, 800, 832, 0.88, g("#a6433a"), 1, t + 0.6)
    house(c, 1035, 846, 0.98, g("#be523e"), -1, t + 2.1)
    house(c, 20, 850, 0.9, g("#c86043"), 1, t + 0.2)
    for x, s, k in ((420, 0.62, 0), (680, 0.7, 1), (915, 0.6, 0), (165, 0.66, 1), (1150, 0.8, 1), (-70, 0.8, 0)):
        bush(c, x, 862, s, k)
    c.restore()
    field = P(("M", -600, 2700), ("L", -600, 862), ("Q", 540, 836, W + 600, 862), ("L", W + 600, 2700), ("Z",))
    c.save(); c.translate(-pan * 0.8, 0)
    toon(c, field, g("#5eb642"), 5, shade=None, light=(0, 8))
    c.save(); c.clipPath(field, skia.ClipOp.kIntersect, True)
    for i in range(-5, 14):
        x = i * 210
        c.drawPath(poly([(x, 2100), (x + 105, 2100), (x + 105 + 470, 800), (x + 470 + 52, 800)], True), fill(g("#72c653"), 0.75))
    c.restore()
    for x, y, s in ((60, 930, .8), (470, 915, .7), (640, 940, .8), (1010, 925, .8), (540, 1070, 1.), (30, 1150, 1.1), (1040, 1160, 1.1), (110, 1400, 1.4), (420, 1470, 1.4), (760, 1430, 1.4), (980, 1530, 1.6), (240, 1620, 1.7), (620, 1680, 1.8), (900, 1780, 2.), (90, 1830, 2.1), (430, 1880, 2.1)):
        tuft(c, x, y, s, t, g("#3f9130"))
    for x, y, s, h in ((180, 1500, 1.5, "#ffffff"), (880, 1360, 1.2, "#f48fb1"), (540, 1560, 1.5, "#ffffff"), (330, 1760, 1.9, "#f48fb1"), (1000, 1690, 1.8, "#ffffff"), (720, 1860, 2., "#ffb74d"), (985, 1030, .8, "#ffffff"), (90, 1040, .8, "#f48fb1")):
        flower(c, x, y, s, t, h)
    c.restore()


# ---------------------------------------------------------------- poutre et blocs
class Beam:
    """Forme de la poutre : y(x) dans le repère du personnage."""
    def __init__(self, height, bend, tilt, shake=0.0):
        self.h, self.b, self.k, self.s = height, bend, math.tan(math.radians(tilt)), shake

    def y(self, x):
        u = x / HALF
        return -self.h + self.b * (abs(u) ** 2.1) + self.k * x + self.s * abs(u) ** 3

    def slope(self, x):
        return math.degrees(math.atan2(self.y(x + 3) - self.y(x - 3), 6))


def draw_beam(c, b, ow):
    n = 40
    xs = [-HALF + 2 * HALF * i / n for i in range(n + 1)]
    th = 15
    body = thick(poly([(x, b.y(x)) for x in xs]), th * 2 - 4)
    toon(c, body, "#b97b42", ow, shade=(0, 9), dark=0.26)
    c.save(); c.clipPath(body, skia.ClipOp.kIntersect, True)
    c.drawPath(poly([(x, b.y(x) - 9.5) for x in xs]), line("#dda369", 7))
    vein = line("#8d5a2e", 2.6)
    for a, z, o in ((-215, -120, 1), (-70, 40, 3), (-20, 90, -1), (130, 214, 2), (-160, -60, 6), (70, 170, 7)):
        c.drawPath(poly([(a + (z - a) * i / 12, b.y(a + (z - a) * i / 12) + o + 1.4 * math.sin(i)) for i in range(13)]), vein)
    c.restore()
    for x in (-HALF + 16, HALF - 16):
        y = b.y(x)
        c.drawCircle(x, y, 6.2, fill(INK)); c.drawCircle(x, y, 4.4, fill("#5c3c22")); c.drawCircle(x - 1.3, y - 1.5, 1.5, fill("#dda369"))


def draw_block(c, v, x, y, rot, ow, sq=0.0):
    """Bloc posé : (x, y) = milieu de sa base ; sq : écrasement (+) ou étirement (-)."""
    w, h, body, ink = BLOCK[v]
    c.save(); c.translate(x, y); c.rotate(rot); c.scale(1 + 0.30 * sq, 1 - 0.30 * sq)
    r = 9 + w * 0.06
    p = rr(-w / 2, -h, w, h, r)
    e = w * 0.085
    toon(c, p, body, ow, shade=(e, e * 1.1), light=(e * 0.8, e * 0.8), dark=0.30)
    inner = rr(-w / 2 + e * 1.5, -h + e * 1.5, w - e * 3, h - e * 3, r * 0.6)
    c.drawPath(inner, line(mix(body, "#2a1240", 0.28), max(2, w * 0.022)))
    for sx in (-1, 1):
        for yy in (-h + e * 1.0, -e * 1.0):
            pass
    size = h * (0.66 if v < 10 else 0.60)
    text(c, str(v), 0, -h / 2, size, ink, 0 if v == 2 else size * 0.07, mix(body, "#16161b", 0.72))
    c.drawPath(P(("M", -w / 2 + e * 1.3, -h * 0.62), ("L", -w / 2 + e * 1.3, -h + e * 2.4), ("Q", -w / 2 + e * 1.3, -h + e * 1.3, -w / 2 + e * 2.4, -h + e * 1.3), ("L", -w * 0.2, -h + e * 1.3)), line("#ffffff", max(2.5, w * 0.035), 0.75))
    c.restore()


# ---------------------------------------------------------------- personnages
def ik(a, b, l1, l2, side):
    dx, dy = b[0] - a[0], b[1] - a[1]
    d = min(math.hypot(dx, dy), (l1 + l2) * 0.999)
    k = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0, l1 * l1 - k * k))
    ux, uy = dx / math.hypot(dx, dy), dy / math.hypot(dx, dy)
    p, q = (a[0] + ux * k - uy * h, a[1] + uy * k + ux * h), (a[0] + ux * k + uy * h, a[1] + uy * k - ux * h)
    return p if (p[0] - q[0]) * side > 0 else q


def bent(a, k, b, r=0.55):
    """Membre à deux os avec un coude arrondi."""
    p1 = (lerp(a[0], k[0], r), lerp(a[1], k[1], r)); p2 = (lerp(b[0], k[0], r), lerp(b[1], k[1], r))
    return P(("M", *a), ("L", *p1), ("Q", k[0], k[1], *p2), ("L", *b))


def shoe(c, x, y, d, base, ow, tilt=0.0):
    """Basket de profil, pointe vers d (+1 droite). (x, y) = sol sous la cheville."""
    c.save(); c.translate(x, y); c.scale(d, 1); c.rotate(tilt)
    pale = mix(base, "#ffffff", 0.30)
    up = P(("M", -23, -10), ("L", -24, -37), ("Q", -24, -44, -16, -44), ("L", 10, -44), ("Q", 15, -44, 18, -38), ("Q", 25, -30, 37, -28), ("Q", 50, -25, 50, -10), ("Z",))
    toon(c, up, base, ow, shade=(4, 5), light=(0, 4))
    c.save(); c.clipPath(up, skia.ClipOp.kIntersect, True)
    c.drawPath(P(("M", 32, -34), ("Q", 28, -18, 36, -6), ("L", 60, -6), ("L", 60, -40), ("Z",)), fill("#ffffff"))
    c.drawPath(P(("M", 32, -34), ("Q", 28, -18, 36, -6)), line(INK, 2.2))
    c.drawPath(P(("M", -26, -26), ("L", -12, -26), ("Q", -8, -14, -12, -6), ("L", -26, -6), ("Z",)), fill(pale))
    c.drawPath(P(("M", -10, -14), ("Q", 6, -13, 20, -28)), line("#ffffff", 6))
    c.restore()
    toon(c, rr(-27, -13, 80, 14, 6), "#ffffff", ow, shade=(0, 5), dark=0.20)
    c.drawPath(poly([(-20, -4.5), (44, -4.5)]), line(base, 2.4))
    for i in range(3):
        xx, yy = 8 + i * 7, -39 + i * 4.6
        c.drawPath(poly([(xx - 5, yy + 6), (xx + 5, yy - 1)]), line("#ffffff", 3.6))
    toon(c, rr(-21, -49, 34, 9, 4), "#ffffff", ow, shade=None)
    c.restore()


def fist(c, x, y, rot, skin, ow, side, tense=0.0):
    """Main qui serre la poutre, doigts devant."""
    c.save(); c.translate(x, y); c.rotate(rot); c.scale(side, 1)
    palm = rr(-24, -7, 48, 34, 13)
    toon(c, palm, skin, ow, shade=(4, 6))
    fingers = [rr(-25 + i * 12.4, -23 + (1.5 if i in (0, 3) else 0), 13.2, 32, 6.4) for i in range(4)]
    toon(c, union(*fingers), skin, ow, shade=(0, 6), light=(0, 4))
    c.save(); c.clipPath(union(*fingers), skia.ClipOp.kIntersect, True)
    for i in range(1, 4):
        c.drawLine(-25.4 + i * 12.4, -26, -25.4 + i * 12.4, 12, line(INK, ow * 0.9))
    c.restore()
    toon(c, thick(P(("M", -14, 16), ("Q", 0, 20, 13, 12)), 13), skin, ow * 0.9, shade=(0, 4))
    if tense > 0:
        w = line(mix(skin, "#8a2f2a", 0.55), 2.0, tense)
        for i in range(4):
            xx = -19 + i * 12.4
            c.drawLine(xx - 2.4, -12, xx + 2.4, -12, w); c.drawLine(xx - 2.4, -8, xx + 2.4, -8, w)
        c.drawPath(P(("M", -15, 27), ("Q", -11, 21, -13, 15)), w); c.drawPath(P(("M", 6, 28), ("Q", 9, 23, 6, 19)), w)
    c.restore()


def drop(c, x, y, s, rot=0.0, ow=3.0):
    c.save(); c.translate(x, y); c.rotate(rot); c.scale(s, s)
    p = P(("M", 0, -17), ("Q", 11, 0, 10, 6), ("C", 9, 17, -9, 17, -10, 6), ("Q", -11, 0, 0, -17), ("Z",))
    toon(c, p, "#7fd4ff", ow / s, shade=(3, 3), dark=0.25)
    c.drawPath(P(("M", -5, 5), ("Q", -5, 0, -2, -5)), line("#ffffff", 3))
    c.restore()


def eye(c, x, y, f, iris, ow, side):
    """f : top (paupière haute 0-1), low (paupière basse), slant, look (dx, dy), pupil, shut."""
    if f.get("shut", 0) > 0.5:
        s = -side
        c.drawPath(poly([(x - 14 * s, y - 11), (x + 11 * s, y + 1), (x - 14 * s, y + 12)]), line(INK, 7.2))
        return
    e = oval(x, y, 18.5, 21.5)
    skin, sl = f["skin"], f.get("slant", 0) * side      # slant > 0 : froncé (bord intérieur plus bas)
    top, low = f.get("top", 0), f.get("low", 0)
    yt, yb = y - 22 + 43 * top, y + 22 - 43 * low
    a, b = (x - 26, yt + sl * 6), (x + 26, yt - sl * 6)
    open_ = e
    if top > 0:
        open_ = skia.Op(open_, poly([a, b, (x + 26, y + 60), (x - 26, y + 60)], True), skia.kIntersect_PathOp)
    if low > 0:
        open_ = skia.Op(open_, P(("M", x - 26, yb + 4), ("Q", x, yb - 5, x + 26, yb + 4), ("L", x + 26, y - 60), ("L", x - 26, y - 60), ("Z",)), skia.kIntersect_PathOp)
    if top > 0.15:       # pli de la paupière et légère ombre au-dessus de l'oeil
        lid = skia.Op(e, open_, skia.kDifference_PathOp)
        c.drawPath(lid, fill(mix(skin, "#a0522d", 0.20)))
    if low > 0.2:
        c.drawPath(P(("M", x - 13, yb + 10), ("Q", x, yb + 13, x + 13, yb + 9)), line(mix(skin, "#8a3f28", 0.45), 2.8))
    c.drawPath(open_, line(INK, ow * 2)); c.drawPath(open_, fill("#ffffff"))
    c.save(); c.clipPath(open_, skia.ClipOp.kIntersect, True)
    lx, ly = f.get("look", (0, 0)); r = f.get("pupil", 1.0)
    px, py = x + lx, y + ly
    c.drawCircle(px, py, 12.6 * r + 1.6, fill(INK)); c.drawCircle(px, py, 12.6 * r, fill(iris))
    c.drawPath(skia.Op(oval(px, py, 11 * r, 11 * r), oval(px, py - 5 * r, 12 * r, 11 * r), skia.kDifference_PathOp), fill(mix(iris, "#ffffff", 0.35)))
    c.drawCircle(px, py, 7.2 * r, fill(INK))
    c.drawPath(skia.Op(open_, moved(open_, 0, 6), skia.kDifference_PathOp), fill("#1c2340", 0.30))
    c.drawCircle(px - 4.6 * r, py - 4.6 * r, 3.8 * r, fill("#ffffff")); c.drawCircle(px + 4.4 * r, py + 4.6 * r, 1.8 * r, fill("#ffffff"))
    c.restore()
    if top > 0:          # cil : trait du haut plus épais
        c.save(); c.clipPath(thick(e, ow * 2), skia.ClipOp.kIntersect, True)
        c.drawPath(poly([a, b]), line(INK, ow * 2.9)); c.restore()


def mouth(c, kind, ow, t=0.0, skin="#f9c7a4"):
    if kind == "droite":                      # duel western : bouche droite, tendue
        c.drawPath(P(("M", -23, 40), ("Q", 0, 37.5, 23, 40.5)), line(INK, 6))
        c.drawPath(P(("M", -28, 36), ("Q", -25, 40, -27, 45)), line(INK, 3.6)); c.drawPath(P(("M", 28, 36), ("Q", 25, 40, 27, 45)), line(INK, 3.6))
        c.drawPath(P(("M", -11, 52), ("Q", 0, 49, 11, 52)), line(mix(skin, "#7a2f20", 0.45), 3.4))
    elif kind in ("sourire", "sourire2"):     # demi-sourire trop sûr de lui
        c.save()
        if kind == "sourire2": c.scale(-1, 1)
        m = P(("M", -21, 38), ("Q", 6, 45, 29, 27), ("Q", 25, 53, 2, 52), ("Q", -14, 51, -21, 38), ("Z",))
        c.drawPath(m, line(INK, ow * 2)); c.drawPath(m, fill("#6b1f2a"))
        c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True)
        c.drawPath(P(("M", -24, 34), ("Q", 6, 41, 32, 22), ("L", 30, 36), ("Q", 6, 51, -20, 45), ("Z",)), fill("#ffffff"))
        c.restore()
        c.drawPath(P(("M", 27, 21), ("Q", 34, 24, 33, 32)), line(INK, 3.8))
        c.restore()
    else:                                     # dents serrées
        j = 0.8 * wob(t, 11, 2)
        m = P(("M", -31, 34 + j), ("Q", 0, 25, 31, 34 - j), ("Q", 37, 45, 32, 55), ("Q", 0, 48, -32, 55), ("Q", -37, 45, -31, 34 + j), ("Z",))
        c.drawPath(m, line(INK, ow * 2.3)); c.drawPath(m, fill("#ffffff"))
        c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True)
        c.drawPath(skia.Op(m, moved(m, 0, -5), skia.kDifference_PathOp), fill("#c9d2e2"))
        g = line(INK, 2.6)
        for x in (-22, -11, 0, 11, 22):
            c.drawPath(P(("M", x, 24), ("Q", x * 1.04, 42, x, 60)), g)
        c.drawPath(P(("M", -40, 44), ("Q", 0, 37, 40, 44)), line(INK, 3.2))
        c.restore()
        c.drawPath(P(("M", -39, 30), ("Q", -43, 40, -38, 50)), line(INK, 3.4)); c.drawPath(P(("M", 39, 30), ("Q", 43, 40, 38, 50)), line(INK, 3.4))


FACE_PATH = P(("M", -73, -46), ("L", -74, 14), ("C", -74, 50, -54, 70, -24, 71), ("L", 24, 71), ("C", 54, 70, 74, 50, 74, 14), ("L", 73, -46), ("Q", 60, -76, 0, -78), ("Q", -60, -76, -73, -46), ("Z",))


def head(c, who, f, ow, t):
    """Tête, centre du visage en (0, 0). f : top, low, slant, look, pupil, shut, brow, mouth, blush, puff, hair."""
    boy = who == "basile"
    skin = "#f9c7a4" if boy else "#fbd0b0"
    f = dict(f, skin=skin)
    sway = f.get("hair", 0.0)
    H1, H2 = ("#5a3824", "#7d5136") if boy else ("#f2ca52", "#fbe394")
    if not boy:
        back = P(("M", -70, -60), ("C", -104, -30, -98, 40, -112 + sway, 82), ("Q", -96 + sway, 96, -76 + sway, 88), ("Q", -60, 98, -46, 86), ("L", 46, 86), ("Q", 60, 98, 76 + sway, 88), ("Q", 96 + sway, 96, 112 + sway, 82), ("C", 98, 40, 104, -30, 70, -60), ("Z",))
        toon(c, back, mix(H1, "#a8681c", 0.28), ow, shade=(0, 10))
    for s in (-1, 1):
        if boy:
            toon(c, oval(s * 77, 6, 14, 19), skin, ow, shade=(3, 4))
            c.drawPath(P(("M", s * 80, -3), ("Q", s * 87, 6, s * 78, 15)), line(mix(skin, "#8a3f28", 0.6), 3.4))
    pf = f.get("puff", 0)
    face = FACE_PATH if not pf else P(("M", -73, -46), ("L", -74, 6), ("C", -76 - 12 * pf, 22, -76 - 12 * pf, 70, -24, 71), ("L", 24, 71), ("C", 76 + 12 * pf, 70, 76 + 12 * pf, 22, 74, 6), ("L", 73, -46), ("Q", 60, -76, 0, -78), ("Q", -60, -76, -73, -46), ("Z",))
    toon(c, face, skin, ow, shade=(11, 9), dark=0.17)
    c.save(); c.clipPath(face, skia.ClipOp.kIntersect, True)
    c.drawPath(P(("M", -80, -80), ("L", 80, -80), ("L", 80, -34), ("Q", 30, -20, -10, -22), ("Q", -50, -20, -80, -32), ("Z",)), fill(mix(skin, "#8a3f28", 0.30)))
    bl = f.get("blush", 0.35 if not boy else 0.15)
    if bl > 0:
        for s in (-1, 1):
            c.drawPath(oval(s * 50, 29, 17, 11), fill("#ee5a52", 0.62 * bl))
            if bl > 0.6:
                for i in range(3):
                    c.drawLine(s * 50 - 10 + i * 8, 33, s * 50 - 5 + i * 8, 24, line("#c22f34", 2.6, bl))
    c.restore()
    iris = "#8a5228" if boy else "#3f86d8"
    for s in (-1, 1):
        g = dict(f)
        if "wink" in f and s == f["wink"]: g["top"] = 0.80
        eye(c, s * 31, 1, g, iris, ow * 0.85, -s)
        if not boy and not f.get("shut"):
            for k in range(2):
                c.drawPath(P(("M", s * (45 + k * 3), -10 + k * 8), ("Q", s * (52 + k * 2), -13 + k * 8, s * (55 + k * 2), -19 + k * 9)), line(INK, 3.6))
    nose = mix(skin, "#8a3f28", 0.62)
    c.drawPath(P(("M", -7, 24), ("Q", 0, 30, 8, 24), ("Q", 9, 19, 5, 15)), line(nose, 4))
    mouth(c, f.get("mouth", "sourire"), ow, t, skin)
    # Cheveux du dessus
    if boy:
        hair = P(("M", -78, 6), ("Q", -92, -22, -88, -54), ("Q", -84, -84, -56, -92), ("Q", -44, -108, -14, -104), ("Q", 6, -118, 32, -106), ("Q", 62, -108, 76, -84), ("Q", 94, -66, 88, -36), ("Q", 88, -14, 78, 6),
                 ("Q", 70, 2, 69, -16), ("Q", 68, -34, 56, -46), ("Q", 44, -26, 14, -25), ("Q", 24, -34, 22, -42), ("Q", 0, -20, -34, -22), ("Q", -24, -32, -26, -40), ("Q", -46, -28, -62, -26), ("Q", -69, -14, -70, 2), ("Z",))
        toon(c, hair, H1, ow, shade=(9, 9), dark=0.34)
        c.save(); c.clipPath(hair, skia.ClipOp.kIntersect, True)
        g = line(H2, 6.5)
        c.drawPath(P(("M", -72, -56), ("Q", -58, -82, -26, -88)), g); c.drawPath(P(("M", -14, -92), ("Q", 6, -98, 24, -93)), g)
        d = line(mix(H1, "#16161b", 0.55), 3.4)
        c.drawPath(P(("M", 56, -46), ("Q", 40, -72, 4, -80)), d); c.drawPath(P(("M", 22, -42), ("Q", 4, -62, -26, -66)), d); c.drawPath(P(("M", -26, -40), ("Q", -42, -52, -62, -50)), d)
        c.drawPath(P(("M", 70, -36), ("Q", 72, -58, 58, -76)), d)
        c.restore()
    else:
        hair = P(("M", -70, 24), ("Q", -92, 0, -88, -46), ("Q", -84, -94, -20, -102), ("Q", 60, -108, 84, -60), ("Q", 94, -20, 72, 24), ("Q", 60, 0, 60, -20), ("Q", 40, -30, 24, -54), ("Q", 8, -26, -34, -22), ("Q", -58, -18, -62, 4), ("Q", -64, 16, -70, 24), ("Z",))
        toon(c, hair, H1, ow, shade=(9, 9), dark=0.22)
        c.save(); c.clipPath(hair, skia.ClipOp.kIntersect, True)
        g = line(H2, 7.5)
        c.drawPath(P(("M", -74, -40), ("Q", -66, -78, -26, -88)), g); c.drawPath(P(("M", 44, -88), ("Q", 66, -78, 74, -52)), g)
        d = line(mix(H1, "#7a4a10", 0.6), 3.4)
        c.drawPath(P(("M", 24, -54), ("Q", 14, -78, 16, -98)), d); c.drawPath(P(("M", 6, -44), ("Q", -10, -70, -40, -74)), d); c.drawPath(P(("M", 38, -44), ("Q", 48, -66, 40, -86)), d)
        c.restore()
        for s in (-1, 1):
            lock = P(("M", s * 66, -10), ("Q", s * 90, 0, s * 88, 40), ("Q", s * 90 + sway, 72, s * 106 + sway, 84), ("Q", s * 82 + sway, 94, s * 72 + sway, 74), ("Q", s * 62, 40, s * 66, -10), ("Z",))
            toon(c, lock, "#f6d464", ow, shade=(5, 7), dark=0.2)
            c.drawPath(P(("M", s * 78, 12), ("Q", s * 80, 44, s * 86 + sway, 68)), line(mix(H1, "#7a4a10", 0.45), 3))
        c.save(); c.translate(20, -104); c.rotate(8 + sway)
        for s in (-1, 1):
            w = P(("M", 0, -2), ("Q", s * 20, -34, s * 44, -26), ("Q", s * 52, 0, s * 42, 22), ("Q", s * 20, 24, 0, 4), ("Z",))
            toon(c, w, "#f48fb1", ow, shade=(4, 6), light=(0, 5))
            c.drawPath(P(("M", s * 10, 0), ("Q", s * 22, -6, s * 32, -8)), line("#c2557f", 3.6))
        toon(c, rr(-12, -13, 24, 27, 9), "#f48fb1", ow, shade=(4, 4))
        c.restore()
    # Sourcils (par-dessus la frange, pour rester lisibles)
    a, up, asym = f.get("brow", 0.0), f.get("browUp", 0.0), f.get("browAsym", 0.0)
    bc = "#4a2c1a" if boy else "#b8822a"
    for s in (-1, 1):
        lift = up + (asym if s > 0 else 0)
        y0 = -27 - lift
        inner, outer = (s * 11, y0 + 11 * a), (s * 51, y0 - 6 * a)
        m = (s * 32, y0 - 7 + 1 * a)
        path = P(("M", *inner), ("Q", *m, *outer))
        w = 13.5 if boy else 8.5
        c.drawPath(path, line(INK, w + ow * 1.5)); c.drawPath(path, line(bc, w))
        c.drawPath(moved(path, 0, -2.6), line(mix(bc, "#ffffff", 0.18), w * 0.28))
    if a > 0.75:
        k = line(mix(skin, "#8a3f28", 0.75), 3.6)
        c.drawPath(P(("M", -4, -30), ("Q", -2, -24, -4, -18)), k); c.drawPath(P(("M", 5, -30), ("Q", 3, -24, 5, -18)), k)


def torso_path(w1, w2, y0, y1):
    return P(("M", -w1, y0 + 16), ("Q", -w1, y0, -w1 + 18, y0), ("L", w1 - 18, y0), ("Q", w1, y0, w1, y0 + 16), ("L", w2, y1), ("L", -w2, y1), ("Z",))


def draw_character(c, who, beam, crouch, f, ow, t, blocks=(), tense=0.0, lean=0.0, headdy=0.0, slip=0.0):
    boy = who == "basile"
    skin = "#f9c7a4" if boy else "#fbd0b0"
    base = "#2b70d6" if boy else "#f07da3"
    hip = -146 + 42 * crouch
    sh = hip - 122 + 6 * crouch
    spread = 42 + 22 * crouch
    # Ombre au sol
    c.drawPath(oval(0, 2, 108 + 26 * crouch, 15), fill("#1d4a20", 0.42))
    # Jambes
    feet = [(-spread - slip, 0), (spread, 0)]
    hips = [(-27 + lean * 0.4, hip), (27 + lean * 0.4, hip)]
    legs = []
    for i, s in enumerate((-1, 1)):
        ankle = (feet[i][0], -44)
        k = ik(hips[i], ankle, 58, 58, s)
        legs.append((hips[i], k, ankle))
    for h, k, a in legs:
        if boy:
            leg = thick(bent(h, k, a, 0.6), 34)
            toon(c, leg, skin, ow, shade=(6, 3))
            sock = thick(poly([(lerp(a[0], k[0], 0.34), lerp(a[1], k[1], 0.34)), a]), 35)
            toon(c, sock, "#ffffff", ow, shade=(6, 0), dark=0.14)
            q = (lerp(a[0], k[0], 0.36), lerp(a[1], k[1], 0.36))
            nx, ny = -(k[1] - a[1]), k[0] - a[0]
            n = math.hypot(nx, ny); nx, ny = nx / n * 14, ny / n * 14
            c.drawLine(q[0] - nx, q[1] - ny, q[0] + nx, q[1] + ny, line("#266cd6", 4.6))
    if boy:
        parts = [thick(poly([h, (lerp(h[0], k[0], 0.80), lerp(h[1], k[1], 0.80))]), 47) for h, k, a in legs]
        shorts = union(rr(-52 + lean * 0.4, hip - 22, 104, 36, 12), *parts)
        for h, k, a in legs:      # liseré blanc du bas du short
            e = (lerp(h[0], k[0], 0.86), lerp(h[1], k[1], 0.86))
            toon(c, thick(poly([h, e]), 49), "#ffffff", ow, shade=None)
        toon(c, shorts, "#266cd6", ow * 0.0 + 0.01, shade=(8, 6), outline=False)
        c.save(); c.clipPath(shorts, skia.ClipOp.kIntersect, True)
        c.drawPath(P(("M", lean * 0.4, hip - 8), ("L", lean * 0.4, hip + 26)), line(mix("#266cd6", "#16161b", 0.6), 4))
        c.restore()
        c.drawPath(rr(-52 + lean * 0.4, hip - 22, 104, 26, 10), line(INK, ow * 0.1))
    else:
        parts = [thick(bent(h, k, (a[0], a[1] + 4), 0.6), 42) for h, k, a in legs]
        tr = union(rr(-49 + lean * 0.4, hip - 24, 98, 36, 12), *parts)
        toon(c, tr, "#4a65a6", ow, shade=(8, 4), light=(5, 3))
        c.drawPath(P(("M", lean * 0.4, hip - 4), ("L", lean * 0.4, hip + 18)), line(mix("#4a65a6", "#16161b", 0.6), 4))
    for i, s in enumerate((-1, 1)):
        shoe(c, feet[i][0], 0, s, base, ow)
    # Bras (derrière le buste)
    hands = [(s * HAND, beam.y(s * HAND)) for s in (-1, 1)]
    shoulders = [(s * 56 + lean, sh + 20) for s in (-1, 1)]
    arms = []
    for i, s in enumerate((-1, 1)):
        a, b = shoulders[i], (hands[i][0], hands[i][1] + 22)
        d = math.hypot(b[0] - a[0], b[1] - a[1])
        seg = max(118, d / 1.985)
        arms.append((a, ik(a, b, seg, seg, s), b))
    if boy:
        for a, k, b in arms:
            toon(c, thick(bent(a, k, b, 0.62), 35), skin, ow, shade=(6, 5))
    body = torso_path(66, 52, sh, hip - 2)
    c.save(); c.translate(lean, 0) if not lean else None
    if boy:
        # Cou
        toon(c, rr(-21 + lean, sh - 22, 42, 50, 10), skin, ow, shade=(6, 0))
        toon(c, moved(body, lean, 0), "#ffffff", ow, shade=(8, 0), dark=0.15)
        shirt = P(("M", -45, sh - 4), ("L", -24, sh - 4), ("Q", -22, sh + 26, 0, sh + 27), ("Q", 22, sh + 26, 24, sh - 4), ("L", 45, sh - 4), ("Q", 44, sh + 32, 62, sh + 46), ("L", 53, hip), ("L", -53, hip), ("L", -62, sh + 46), ("Q", -44, sh + 32, -45, sh - 4), ("Z",))
        full = skia.Op(moved(body, lean, 0), moved(shirt, lean, 0), skia.kIntersect_PathOp)
        toon(c, full, "#e13a3a", 0, shade=(9, 0), outline=False)
        # Épaules nues autour des bretelles
        for s in (-1, 1):
            arm_hole = P(("M", s * 50 + lean, sh - 6), ("Q", s * 49 + lean, sh + 30, s * 70 + lean, sh + 40), ("L", s * 80 + lean, sh - 6), ("Z",))
            z = skia.Op(moved(body, lean, 0), arm_hole, skia.kIntersect_PathOp)
            c.drawPath(z, fill(skin))
            c.drawPath(P(("M", s * 50 + lean, sh + 1), ("Q", s * 49 + lean, sh + 30, s * 64 + lean, sh + 38)), line(INK, ow * 0.8))
        neck = P(("M", -18, sh - 4), ("Q", -16, sh + 19, 0, sh + 20), ("Q", 16, sh + 19, 18, sh - 4), ("Z",))
        c.save(); c.translate(lean, 0); c.drawPath(neck, fill(mix(skin, "#8a3f28", 0.25))); c.drawPath(P(("M", -18, sh), ("Q", -16, sh + 19, 0, sh + 20), ("Q", 16, sh + 19, 18, sh)), line(INK, ow * 0.8)); c.restore()
        cy = (sh + hip) / 2 + 5
        c.drawCircle(lean, cy, 25 + ow * 0.7, fill(INK)); c.drawCircle(lean, cy, 25, fill("#ffffff"))
        text(c, "B", lean, cy, 37, "#e13a3a")
        belt = rr(-56 + lean * 0.6, hip - 21, 112, 20, 6)
        toon(c, belt, "#6f4525", ow, shade=(0, 6), light=(0, 4))
        toon(c, rr(-17 + lean * 0.6, hip - 25, 34, 28, 6), "#f2c14e", ow, shade=(4, 4), light=(3, 3))
        toon(c, rr(-8 + lean * 0.6, hip - 17, 16, 12, 3), "#6f4525", ow * 0.7, shade=None)
    else:
        toon(c, rr(-19 + lean, sh - 22, 38, 44, 10), skin, ow, shade=(6, 0))
        sweater = union(moved(torso_path(64, 58, sh, hip + 4), lean, 0), *[thick(bent(a, k, b, 0.62), 42) for a, k, b in arms])
        toon(c, sweater, "#f69fbc", ow, shade=(8, 7), light=(4, 4), dark=0.18)
        for a, k, b in arms:
            q = (lerp(b[0], k[0], 0.16), lerp(b[1], k[1], 0.16))
            toon(c, thick(poly([q, b]), 45), "#fbc3d5", ow, shade=(5, 0))
        toon(c, rr(-60 + lean, hip - 8, 120, 17, 7), "#fbc3d5", ow, shade=(0, 5))
        for s in (-1, 1):
            col_ = P(("M", 0, sh + 20), ("L", s * 8, sh - 4), ("Q", s * 28, sh - 12, s * 33, sh - 2), ("L", s * 25, sh + 22), ("Z",))
            toon(c, moved(col_, lean, 0), "#ffffff", ow, shade=(0, 5), dark=0.14)
        for k, h in ((1.36, "#ffffff"), (0.92, "#f0608f")):
            c.save(); c.translate(lean, (sh + hip) / 2 + 9); c.scale(k, k)
            heart = P(("M", 0, 19), ("C", -32, -3, -19, -25, 0, -10), ("C", 19, -25, 32, -3, 0, 19), ("Z",))
            if k > 1: c.drawPath(heart, line(INK, ow * 1.3))
            c.drawPath(heart, fill(h)); c.restore()
    c.restore()
    c.save(); c.translate(lean * 1.35, sh - 72 + headdy)
    c.rotate(lean * 0.25)
    head(c, who, f, ow, t)
    c.restore()
    draw_beam(c, beam, ow)
    for i, s in enumerate((-1, 1)):
        fist(c, hands[i][0], hands[i][1] + 2, beam.slope(hands[i][0]), skin, ow, s, tense)
    for v, x, lift, sq in blocks:
        if v == 2 and any(b[0] == 8 for b in blocks):
            a = math.radians(beam.slope(-95))
            bx, by = -95 + 94 * math.sin(a), beam.y(-95) - 13 - 94 * math.cos(a)
        else:
            bx, by = x, beam.y(x) - 13
        draw_block(c, v, bx, by - lift, beam.slope(x) * (1 if lift < 4 else 0), ow, sq)


# ---------------------------------------------------------------- état du duel
def duel(t, who):
    """Poutre, genoux, visage et blocs à l'instant t."""
    j = 0.0 if who == "basile" else 1.0
    tt = t - 0.012 * j
    load = sum(v * spring(tt - hit) for v, _, hit, _ in DROPS)
    full = load / 62
    bend = 5 + 62 * clamp(full, 0, 1.3) ** 0.72
    crouch = 0.06 + 0.72 * max(0, full) ** 0.62
    for v, _, hit, _ in DROPS:
        crouch += 0.055 * (v ** 0.55) * kick(tt - hit, 8, 2.6)
        bend += 4.4 * (v ** 0.5) * kick(tt - hit, 7, 4.5)
    crouch += 0.012 * math.sin(tt * 4.2 + j)
    late = smooth(6.3, 7.5, t)
    tremble = late * wob(t, 13, j * 4)
    tilt = 1.3 * math.sin(t * 2.1 + j * 2.4) * (1 - 0.4 * late)
    for v, _, hit, x in DROPS:
        tilt += 0.10 * math.copysign(v ** 0.75, x) * kick(tt - hit, 5, 2.0)
    hop = 0.0
    if who == "basile" and 2.2 < t < 2.75:
        hop = 38 * math.sin(clamp((t - 2.28) / 0.20) * math.pi)
        crouch += 0.18 * math.sin(clamp((t - 2.18) / 0.12) * math.pi) + 0.10 * kick(t - 2.48, 10, 3)
        bend += -13 * math.sin(clamp((t - 2.28) / 0.2) * math.pi) + 9 * kick(t - 2.48, 8, 5)
    crouch = clamp(crouch, 0, 1.12)
    beam = Beam(508 - 66 * crouch + hop, bend, tilt + 0.5 * tremble, 6 * late * wob(t, 17, j + 2))
    blocks = []
    for v, start, hit, x in DROPS:
        if t < start: continue
        k = clamp((t - start) / (hit - start))
        lift = 980 * (1 - k * k) if t < hit else 10 * abs(kick(t - hit, 9, 3.4)) * (1 if v < 32 else 0.4)
        sq = -0.32 * k if t < hit else 1.0 * math.exp(-11 * (t - hit)) * math.cos(26 * (t - hit))
        blocks.append((v, x, lift, sq))
    # Visages
    blink = 1.0 if (0 < (t + 0.35 - 0.75 * j) % 1.9 - 1.75 < 0.09) else 0.0
    if load < 11 and t < 5.8:
        face = dict(mouth="sourire" if who == "basile" else "sourire2", top=0.30 + 0.6 * blink, low=0.16, slant=0.35, brow=0.45, browUp=3,
                    browAsym=9 if who == "basile" else 7, look=(6, 0) if who == "basile" else (-6, 0))
        # Ils se chambrent : sourcils qui dansent, regards en coin, clin d'oeil de Léa sur l'étincelle.
        chamb = max(0.0, math.sin((t - 2.6) * 7.4 + 2.2 * j)) * smooth(2.7, 3.0, t) * (1 - smooth(4.7, 4.95, t))
        face["browUp"] += 6 * chamb; face["browAsym"] += 4 * chamb
        if j and 3.62 < t < 3.92: face.update(wink=1, top=0.42)
        if t > 4.90: face.update(look=(2, -7), top=0.12, low=0.05)
        if 3.55 < t < 4.45 and who == "basile": face.update(look=(8, 1))
    else:
        k = smooth(5.8, 7.4, t)
        face = dict(mouth="dents", top=0.10, low=0.14, slant=0.9, brow=0.85 + 0.25 * k, browUp=1 + 1.3 * wob(t, 9, j) * k, look=(0, -5 + 2 * k), pupil=1 - 0.28 * k, blush=0.4 + 0.5 * k, puff=0.4 * k)
        if any(0 <= t - hit < (0.24 if v == 32 else 0.10) for v, _, hit, _ in DROPS if v > 4): face["shut"] = 1
    face["hair"] = 3 * wob(t, 0.5, j) + 10 * sum(kick(t - hit, 7, 3) * (v / 32) ** 0.5 for v, _, hit, _ in DROPS)
    dip = 5 * sum(kick(tt - hit, 8, 3) * (v / 32) ** 0.4 for v, _, hit, _ in DROPS)
    return beam, crouch, face, blocks, late, tremble, dip


def dust(c, x, y, age, s=1.0, seed=0, life=0.5, tint="#efe2c0"):
    if age < 0 or age > life: return
    k = age / life
    puffs = []
    for i in range(6):
        a = -math.pi * (0.03 + 0.94 * i / 5)
        r = 62 * (0.35 + 0.65 * (1 - (1 - k) ** 2.4)) * s * (1 + 0.16 * math.sin(seed + i * 2.1))
        z = (25 + 7 * math.sin(seed * 2 + i * 1.7)) * s * (0.62 + 0.5 * k) * (1 - k ** 2.2)
        if z > 0.5:
            puffs.append(oval(x + math.cos(a) * r * 1.25, y + math.sin(a) * r * 0.80 - 5 * s, z * 1.12, z))
    if not puffs: return
    body = union(*puffs)
    c.saveLayerAlpha(None, int(255 * clamp((1 - k) * 2.6)))
    toon(c, body, tint, 3.6 * min(1.6, max(1, s)), shade=(0, 8 * s), light=(0, 6 * s), dark=0.16)
    c.restore()


def vignette(c, color, a, inner=0.45):
    p = skia.Paint(Dither=True, Shader=skia.GradientShader.MakeRadial(skia.Point(0, 0), 1.0, [col(color, 0), col(color, 0), col(color, a)], [0, inner, 1.0]))
    c.save(); c.translate(W / 2, H * 0.47); c.scale(W * 0.86, H * 0.66)
    c.drawRect(skia.Rect.MakeLTRB(-2, -2, 2, 2), p); c.restore()


def speed_lines(c, cx, cy, age, life):
    k = age / life
    for i in range(46):
        a = i * 6.2832 / 46 + 0.05 * math.sin(i * 7.7 + int(age * 30))
        r0 = 560 + 150 * (0.5 + 0.5 * math.sin(i * 4.3 + int(age * 30) * 2.1)) + 330 * k
        w = (0.020 + 0.016 * math.sin(i * 2.9) ** 2) * (1 - k)
        c.drawPath(poly([(cx + r0 * math.cos(a), cy + r0 * math.sin(a)), (cx + 1700 * math.cos(a - w), cy + 1700 * math.sin(a - w)), (cx + 1700 * math.cos(a + w), cy + 1700 * math.sin(a + w))], True), fill("#ffffff", 0.92))


def ends_buzz(c, beam, t, a):
    """Petits traits blancs de vibration aux bouts de la poutre."""
    for s in (-1, 1):
        x = s * (HALF + 14); y = beam.y(s * HALF)
        for i, d in enumerate((-20, 0, 20)):
            l = 16 + 6 * wob(t, 12, i + s)
            c.drawLine(x, y + d, x + s * l, y + d * 1.35, line(INK, 8.5, a)); c.drawLine(x, y + d, x + s * l, y + d * 1.35, line("#ffffff", 4.6, a))


def caption(c, lines, t0, t, bottom=CAPTION_BOTTOM, size=78):
    """Sous-titre : rebond de 0,16 s, puis fixe. bottom : bas de la dernière ligne (dans la zone sûre)."""
    x = t - t0
    if x < 0: return
    k = clamp(x / 0.16)
    s = 0.55 + 0.45 * (1 + 2.7 * (k - 1) ** 3 + 1.7 * (k - 1) ** 2)
    f = skia.Font(FACE, size)
    big = max(f.measureText(l) for l, _ in lines)
    size = min(size, size * 850 / big)
    step = size * 1.02
    h = step * len(lines)
    cy = bottom - h / 2
    c.save(); c.translate(W / 2, cy); c.scale(s, s); c.rotate(-1.4 * (1 - k))
    for ph in ("ombre", "texte"):
        for i, (l, color) in enumerate(lines):
            y = -h / 2 + step * (i + 0.5)
            if ph == "ombre": text(c, l, 0, y + 9, size, "#0c0c10", 12)
            else: text(c, l, 0, y, size, color, 9.5)
    c.restore()


WHITE, YEL = "#ffffff", "#ffd54f"


# ---------------------------------------------------------------- plans
def shot_1a(c, t):
    k = t / 2.0
    z = lerp(1.0, 1.14, k)
    amp = lerp(8, 2.4, smooth(0.25, 0.7, t))
    dx, dy = amp * wob(t, 7.5, 1), amp * wob(t, 8.7, 5)
    c.save(); c.translate(W / 2 + dx, 760 + dy); c.scale(z, z); c.rotate(0.35 * wob(t, 1.1, 2)); c.translate(-W / 2, -760)
    c.save(); c.translate(W / 2, 900); c.scale(1.7, 1.7); c.translate(-W / 2 - 40 + 12 * t, -690)
    scenery(c, t, 1.0, sun=True); c.restore()
    c.drawPaint(fill("#ff9d4d", 0.10))
    # Contre-plongée : le bas du visage est plus proche que le haut.
    s = 5.25
    m = skia.Matrix(); m.setAll(1, 0, 0, 0, 1, 0, 0, -0.00016, 1)
    c.translate(W / 2, 735); c.concat(m)
    c.scale(s, s)
    ow = 2.7
    breathe = 0.7 * math.sin(t * 5)
    for sgn in (-1, 1):
        toon(c, P(("M", sgn * 40, 84), ("Q", sgn * 98, 82, sgn * 118, 122), ("L", sgn * 128, 260), ("L", sgn * 40, 260), ("Z",)), "#f9c7a4", ow, shade=(8, 0))
    toon(c, P(("M", -30, 50), ("L", -34, 104), ("L", 34, 104), ("L", 30, 50), ("Z",)), "#f9c7a4", ow, shade=(8, 0))
    c.drawPath(P(("M", -31, 60), ("L", 31, 60), ("L", 30, 82), ("Q", 0, 96, -31, 80), ("Z",)), fill(mix("#f9c7a4", "#8a3f28", 0.42)))
    c.drawPath(P(("M", -60, 84), ("L", 60, 84), ("L", 60, 150), ("L", -60, 150), ("Z",)), fill(mix("#f9c7a4", "#8a3f28", 0.12)))
    c.drawPath(P(("M", -20, 106), ("Q", -10, 112, -4, 108)), line(mix("#f9c7a4", "#8a3f28", 0.55), 3)); c.drawPath(P(("M", 20, 106), ("Q", 10, 112, 4, 108)), line(mix("#f9c7a4", "#8a3f28", 0.55), 3))
    c.drawPath(P(("M", -31, 60), ("L", 31, 60), ("L", 31, 82), ("Q", 0, 98, -31, 82), ("Z",)), fill(mix("#f9c7a4", "#8a3f28", 0.42)))
    for w, h in ((0, "#ffffff"), (8, "#e13a3a")):
        tank = P(("M", -76 + w, 92 + breathe), ("L", -40 - w, 88 + breathe), ("Q", -36 - w * 0.4, 118 + w, 0, 120 + w), ("Q", 36 + w * 0.4, 118 + w, 40 + w, 88 + breathe), ("L", 76 - w, 92 + breathe), ("Q", 72 - w, 140, 96 - w, 156), ("L", 96 - w, 280), ("L", -96 + w, 280), ("L", -96 + w, 156), ("Q", -72 + w, 140, -76 + w, 92 + breathe), ("Z",))
        toon(c, tank, h, ow, shade=(8, 0) if w else None, outline=not w)
    c.drawCircle(0, 172, 34, fill(INK)); c.drawCircle(0, 172, 31.4, fill("#ffffff")); text(c, "B", 0, 172, 46, "#e13a3a")
    sq = 0.02 * wob(t, 6, 3)
    twitch = 0.9 * wob(t, 5, 7)
    head(c, "basile", dict(mouth="droite", top=0.36 + sq + 0.07 * smooth(0.9, 1.1, t), low=0.27 + sq, slant=1.0, brow=1.15, browUp=-3.5 + twitch, look=(0.6 * wob(t, .7, 1), -1), blush=0.0, hair=0), ow, t)
    # Goutte de sueur sur sa tempe droite (à gauche pour nous)
    y = lerp(-26, 30, smooth(0.15, 2.0, t))
    x = -64 - 3.0 * math.sin(clamp((y + 26) / 56) * math.pi)
    c.drawPath(P(("M", x + 1, -30), ("Q", x - 3, (y - 30) / 2, x, y - 10)), line("#d9f3ff", 3.2, 0.75))
    drop(c, x, y, 1.02, 4, 2.4)
    # Lumière chaude
    c.restore()
    c.drawRect(skia.Rect.MakeWH(W, H), skia.Paint(Color=col("#ffc07a", 0.26), BlendMode=skia.BlendMode.kMultiply))
    c.drawRect(skia.Rect.MakeWH(W, H), skia.Paint(Dither=True, Shader=skia.GradientShader.MakeLinear([skia.Point(0, 0), skia.Point(W, 0)], [col("#ffd98a", 0.26), col("#ffcf7a", 0.0), col("#5a1f4a", 0.30)], [0, 0.45, 1])))
    for i in range(26):
        v = 240 + 260 * ((i * 0.37) % 1)
        x = ((i * 197 + v * t) % (W + 200)) - 100
        yy = 260 + (i * 331) % 1300 + 46 * math.sin(t * 2.4 + i * 1.9)
        r = 3 + 6 * ((i * 0.61) % 1)
        c.drawPath(oval(x, yy, r * 1.7, r), fill("#ffdf8c", 0.85))
    vignette(c, "#240c14", 0.86, 0.60)
    caption(c, [("DANS CETTE VILLE,", WHITE), ("UN SEUL POIDS", WHITE), ("BRISE UNE AMITIÉ.", YEL)], 0.04, t)


GROUND = 1062


def shot_1bc(c, t):
    z = lerp(1.0, 1.09, smooth(3.5, 5.0, t)) if t < 5 else lerp(1.02, 1.0201, 0)
    if t >= 5: z = 1.02 + 0.18 * smooth(7.36, 7.86, t) if t >= 7.36 else 1.02
    pan = lerp(-46, 46, smooth(2.0, 3.6, t)) if t < 5 else 46 * (1 - smooth(5.0, 5.0001, t))
    dx = dy = 0.0
    for v, _, hit, _ in DROPS:
        a = 5.5 * (v ** 0.42) * (1.35 if v == 32 else 1)
        dy += a * kick(t - hit, 8.5, 8); dx += 0.45 * a * kick(t - hit, 8.5, 6.4)
    if 2.48 < t < 3: dy += 6 * kick(t - 2.48, 12, 8)
    late = smooth(7.36, 7.5, t)
    dx += late * 4 * wob(t, 11, 1); dy += late * 3.4 * wob(t, 12, 4)
    warm = 0.75 * smooth(5.4, 7.6, t)
    c.save(); c.translate(W / 2 + dx, 780 + dy); c.scale(z, z); c.translate(-W / 2, -780)
    scenery(c, t, 0.0, pan, heat=warm)
    c.translate(-pan * 0.35, 0)
    for who, x in (("basile", 285), ("lea", 795)):
        beam, crouch, face, blocks, l, tr, dip = duel(t, who)
        c.save(); c.translate(x, GROUND)
        if l > 0.5:
            g = skia.Paint(Dither=True, Shader=skia.GradientShader.MakeRadial(skia.Point(0, -440), 330, [col("#ff2d2d", 0.42 * late * (0.75 + 0.25 * math.sin(t * 24))), col("#ff2d2d", 0)]))
            c.drawCircle(0, -440, 330, g)
        draw_character(c, who, beam, crouch, face, 4.3, t, blocks, tense=l, headdy=dip + 2.2 * abs(math.sin(t * 5.2 + (0 if who == 'basile' else 1.3))) * (1 - l),
                       lean=1.6 * tr + (1 - l) * (7 * math.sin(t * 2.6 + (0 if who == 'basile' else 2.0)) + (5 if who == 'basile' else -5)))
        if l > 0.15: ends_buzz(c, beam, t, l)
        for v, _, hit, _ in DROPS:
            for s in (-1, 1):
                dust(c, s * (62 + 24 * crouch), 0, t - hit, 0.42 + 0.17 * v ** 0.40, v + s, 0.42 + 0.004 * v)
            if v >= 8 and 0 <= t - hit < 0.55:
                a = t - hit
                for s in (-1, 1):
                    drop(c, s * (92 + 170 * a), -296 - 230 * a + 620 * a * a, 0.95 * (1 - a), s * 40, 3)
        if who == "basile" and 0 < t - 2.48 < 0.4: 
            for s in (-1, 1): dust(c, s * 60, 0, t - 2.48, 0.5, s, 0.36)
        c.restore()
    if 3.55 <= t <= 4.45:
        k = (t - 3.55) / 0.9
        s = math.sin(k * math.pi) ** 0.6
        c.save(); c.translate(795 + 92, GROUND - 318); c.rotate(70 * k); c.scale(s, s)
        for r, h in ((1.0, YEL),):
            st = P(("M", 0, -44), ("Q", 6, -6, 44, 0), ("Q", 6, 6, 0, 44), ("Q", -6, 6, -44, 0), ("Q", -6, -6, 0, -44), ("Z",))
            c.drawPath(st, line(INK, 9)); c.drawPath(st, fill(h)); c.drawCircle(0, 0, 8, fill("#ffffff"))
        c.restore()
        c.save(); c.translate(795 + 136, GROUND - 366); c.rotate(-50 * k); c.scale(s * 0.42, s * 0.42); c.drawPath(st, line(INK, 14)); c.drawPath(st, fill(YEL)); c.restore()
    c.restore()
    if t > 7.36:
        vignette(c, "#d3121c", 0.62 * smooth(7.4, 7.95, t) * (0.8 + 0.2 * math.sin(t * 22)), 0.55)
    if 7.36 <= t < 7.78:
        speed_lines(c, W / 2, 760, t - 7.36, 0.42)
    if 7.36 <= t < 7.40:
        c.drawPaint(fill("#ffffff", 0.5 * (1 - (t - 7.36) / 0.04)))
    if t < 5: caption(c, [("MÊMES POIDS.", WHITE), ("LE 1ER QUI LÂCHE", YEL), ("A PERDU.", WHITE)], 2.02, t)
    else: caption(c, [("PLUS PERSONNE", WHITE), ("NE RIGOLE.", YEL)], 5.02, t, size=88)
    if t < 2.14:
        c.drawPaint(fill("#ffffff", 1 - (t - 2.0) / 0.14))


DISTRESS = [(4, -185, 0, 0), (8, -95, 0, 0), (2, -95, 0, 0), (32, 35, 0, 0), (16, 165, 0, 0)]


def shot_2a(c, t):
    x = t - 8.0
    dx, dy = 9 * wob(t, 12.5, 1), 7 * wob(t, 14.2, 6)
    z = 2.02 * (1 + 0.10 * math.exp(-14 * x) + 0.05 * x)
    c.save(); c.translate(dx, dy)
    c.save(); c.translate(W / 2, 900); c.scale(1.75, 1.75); c.translate(-W / 2 + 20, -905); scenery(c, t, heat=1.0); c.restore()
    c.translate(W / 2 + 6, 1404); c.scale(z, z); c.rotate(0.6 * wob(t, 3, 2))
    crouch = 1.0 + 0.05 * wob(t, 6, 3)
    beam = Beam(430, 84 + 6 * wob(t, 9, 1), -6.5 + 0.9 * wob(t, 5, 4) - 1.2 * smooth(0.5, 1.1, x), 5 * wob(t, 16, 2))
    g = skia.Paint(Dither=True, Shader=skia.GradientShader.MakeRadial(skia.Point(0, -330), 330, [col("#ff2d2d", 0.45), col("#ff2d2d", 0)]))
    c.drawCircle(0, -330, 330, g)
    shut = 1 if 0.0 <= x < 0.10 or 0.62 < x < 0.74 else 0
    face = dict(mouth="dents", top=0.05, low=0.12, slant=0.9, brow=1.2, browUp=0.5 + 1.6 * wob(t, 10, 1), look=(-3 + 1.2 * wob(t, 8, 2), -4), pupil=0.62, blush=1.0, puff=0.85 + 0.15 * wob(t, 7, 5), shut=shut)
    draw_character(c, "basile", beam, crouch, face, 3.6, t, DISTRESS, tense=1, lean=-7 + 2 * wob(t, 9, 3), headdy=3 * wob(t, 11, 2) + 4)
    ends_buzz(c, beam, t, 1)
    # Trois gouttes en éventail, en boucle
    for i, a in enumerate((-150, -118, -32)):
        k = (x * 2.1 + i * 0.27) % 1
        r = 92 + 74 * k
        px, py = -9 + r * 1.12 * math.cos(math.radians(a)), -262 + r * 0.8 * math.sin(math.radians(a)) + 34 * k * k
        drop(c, px, py, 1.25 * math.sin(clamp(k * 1.15 + 0.12) * math.pi) ** 0.5 if k < 0.8 else 1.25 * (1 - k) * 4, a + 90, 3)
    c.restore()
    vignette(c, "#e01420", 0.80 + 0.20 * math.sin(t * 26), 0.60)
    if x < 0.05: c.drawPaint(fill("#ffffff", 0.45 * (1 - x / 0.05)))
    caption(c, [("T'ES DERRIÈRE.", WHITE), ("LES BRAS TREMBLENT.", YEL)], 8.02, t, size=88)


def macro_shoe(c, t, x):
    """Bas de l'écran scindé : la basket dérape de 48 px."""
    slide = 48 * (1 - (1 - clamp(x / 0.62)) ** 2.2)
    top, base = 882, 1662
    c.drawPaint(fill("#5eb642"))
    c.drawRect(skia.Rect.MakeLTRB(-60, top, W + 60, 1180), skia.Paint(Dither=True, Shader=skia.GradientShader.MakeLinear([skia.Point(0, top), skia.Point(0, 1180)], [col("#8fd0f5"), col("#d9f5ff")])))
    bush(c, 120, 1190, 2.0, 1); bush(c, 930, 1196, 2.3, 0)
    c.save(); g = P(("M", -80, 2100), ("L", -80, 1168), ("Q", 540, 1130, W + 80, 1172), ("L", W + 80, 2100), ("Z",))
    toon(c, g, "#5eb642", 7, shade=None, light=(0, 12)); c.clipPath(g, skia.ClipOp.kIntersect, True)
    for i in range(-3, 9):
        a = i * 230
        c.drawPath(poly([(a, 2000), (a + 120, 2000), (a + 460, 1100), (a + 400, 1100)], True), fill("#72c653", 0.75))
    c.restore()
    for i in range(16):
        tuft(c, 30 + i * 71, 1270 + (i * 137) % 260, 1.7, t * 1.6, "#4aa038")
    # Deux traces de glissade derrière le talon
    foot = 566 + slide
    for yy, w in ((base - 8, 30), (base + 34, 34)):
        p = P(("M", -60, yy + 5), ("Q", 160, yy - 9, foot - 96, yy - 3), ("L", foot - 96, yy + w - 6), ("Q", 160, yy + w + 3, -60, yy + w), ("Z",))
        c.drawPath(p, fill("#2f6e27")); c.drawPath(moved(p, 0, 6), line("#4d3a22", 6, 0.55))
    c.drawPath(oval(foot + 70, base + 6, 330, 34), fill("#1d4a20", 0.45))
    for i in range(4):
        dust(c, foot - 196 - 70 * i, base - 4, x - 0.02 - i * 0.14, 2.0 - 0.25 * i, i * 1.7, 0.60)
    c.save(); c.translate(foot, base); c.rotate(-4.5 + 1.2 * wob(t, 12, 3))
    s = 6.3
    leg = thick(P(("M", -10, -240), ("L", -44, -1000)), 200)
    toon(c, leg, "#f9c7a4", 9, shade=(34, 0))
    sock = thick(P(("M", -9, -230), ("L", -19, -420)), 206)
    toon(c, sock, "#ffffff", 9, shade=(34, 0), dark=0.14)
    c.drawPath(P(("M", -118, -398), ("L", 88, -409)), line("#266cd6", 24))
    c.scale(s, s)
    shoe(c, 0, 0, 1, "#2b70d6", 1.7)
    c.restore()
    # Terre, herbe arrachée et poussière au talon
    for i in range(12):
        a = (x * 1.9 + i / 12) % 1
        ang = math.radians(-168 + 62 * ((i * 0.618) % 1))
        px, py = foot - 150 + 430 * a * math.cos(ang), base - 14 + 430 * a * math.sin(ang) + 380 * a * a
        c.save(); c.translate(px, py); c.rotate(500 * a + i * 40); q = 1 - a * 0.6
        c.drawPath(rr(-15 * q, -6 * q, 30 * q, 12 * q, 5), line(INK, 6)); c.drawPath(rr(-15 * q, -6 * q, 30 * q, 12 * q, 5), fill("#43a854" if i % 3 else "#7a5230")); c.restore()
    for i in range(3):
        yy = base - 70 - i * 74
        c.drawLine(foot - 210 - 30 * i, yy, foot - 350 - 50 * i - 40 * wob(t, 6, i), yy, line("#ffffff", 13, 0.95))


def shot_split(c, t):
    x = t - 9.15
    dx, dy = 8 * wob(t, 13.5, 2), 6.5 * wob(t, 15.1, 7)
    c.save(); c.translate(dx, dy)
    c.save(); c.clipRect(skia.Rect.MakeLTRB(-40, -40, W + 40, 866))
    c.save(); c.translate(W / 2, 600); c.scale(3.0, 3.0); c.translate(-560, -560); scenery(c, t, heat=1.0); c.restore()
    s = 3.75 * (1 + 0.05 * x)
    beam = Beam(430, 92 + 5 * wob(t, 9, 1), -7.0 - 2.4 * x + 0.9 * wob(t, 6, 4), 4 * wob(t, 16, 2))
    c.translate(W / 2 - 24, 560); c.scale(s, s); c.translate(0, 430)
    face = dict(mouth="dents", shut=1, brow=1.2, blush=1, puff=1)
    draw_character(c, "basile", beam, 1.0, face, 2.3, t, DISTRESS, tense=1, lean=-7, headdy=10)
    for sg in (-1, 1):
        hx, hy = sg * HAND, beam.y(sg * HAND)
        for i in range(3):
            a = math.radians((-90 + sg * (58 + i * 27)))
            r0, r1 = 40, 54 + 5 * wob(t, 14, i + sg)
            q = (hx + r0 * math.cos(a), hy + r0 * math.sin(a), hx + r1 * math.cos(a), hy + r1 * math.sin(a))
            c.drawLine(*q, line(INK, 7.5)); c.drawLine(*q, line("#ffffff", 4))
    c.restore()
    c.save(); c.clipRect(skia.Rect.MakeLTRB(-40, 876, W + 40, H + 40)); macro_shoe(c, t, x); c.restore()
    c.drawRect(skia.Rect.MakeLTRB(-60, 860, W + 60, 882), fill("#0c0c10"))
    c.restore()
    vignette(c, "#e01420", 0.76 + 0.24 * math.sin(t * 28), 0.62)
    if x < 0.06: c.drawPaint(fill("#ffffff", 0.55 * (1 - x / 0.06)))
    caption(c, [("T'ES DERRIÈRE.", WHITE), ("LES BRAS TREMBLENT.", YEL)], 8.02, t, size=88)


def frame(t):
    s = skia.Surface(W, H)
    c = s.getCanvas()
    c.clear(col("#000000"))
    if t < 2.0: shot_1a(c, t)
    elif t < 8.0: shot_1bc(c, t)
    elif t < 9.15: shot_2a(c, t)
    else: shot_split(c, t)
    return s.makeImageSnapshot()


# ---------------------------------------------------------------- sorties
def part(a, b, path):
    p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                          "-c:v", "libx264rgb", "-qp", "0", "-preset", "ultrafast", path], stdin=subprocess.PIPE)
    for i in range(a, b):
        p.stdin.write(frame((i + 0.0001) / FPS).toarray(colorType=skia.kRGBA_8888_ColorType).tobytes())
    p.stdin.close(); p.wait()


def main():
    if sys.argv[1] == "image":
        os.makedirs(sys.argv[2], exist_ok=True)
        for q in sys.argv[3].split(","):
            frame(float(q)).save(os.path.join(sys.argv[2], "t_%05.2f.png" % float(q)), skia.kPNG)
        return
    out, snd = sys.argv[2], sys.argv[3]
    n, k = int(DUR * FPS), 8
    cut = [round(n * i / k) for i in range(k + 1)]
    parts = [f"{out}.{i}.mkv" for i in range(k)]
    for z in range(0, k, 4):
        ps = [Process(target=part, args=(cut[i], cut[i + 1], parts[i])) for i in range(z, min(k, z + 4))]
        [p.start() for p in ps]; [p.join() for p in ps]
    lst = out + ".txt"
    open(lst, "w").write("".join(f"file '{os.path.abspath(p)}'\n" for p in parts))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-i", snd, "-map", "0:v", "-map", "1:a",
                    "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p", "-c:v", "libx264", "-preset", "slow", "-crf", "16", "-profile:v", "high", "-r", str(FPS),
                    "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-c:a", "aac", "-b:a", "256k", "-ar", "48000",
                    "-t", "10", "-movflags", "+faststart", "-map_metadata", "-1", out], check=True)
    for p in parts + [lst]: os.remove(p)


if __name__ == "__main__":
    main()
