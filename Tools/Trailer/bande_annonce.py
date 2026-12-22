"""
Bande-annonce de la saison 1 : un petit film dans la forêt (vidéo verticale 1080 × 1920, 40 s, 30 images/s), fait avec
les vrais dessins et les vrais sons du jeu. Montage calé sur la musique du jeu (96 battements par minute : un temps =
0,625 s).

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art            (poids, planche, coffre)
  dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile     (objets de Mon Basile)
  dotnet run --project Tools/Trailer/Export -c Release -- <travail> Tools/Trailer/tenues.txt 180
  python3 Tools/Trailer/bande_annonce.py Exports/art <travail> <sortie.mp4>
  python3 Tools/Trailer/bande_annonce.py Exports/art <travail> <planche.jpg> planche 1.0,6.5,9.0   (images de contrôle)

L'histoire (en temps de musique, 52 temps = 32,5 s) : 0 la marche de profil · 6 le coffre · 10 les essayages · 18 plus
loin dans les bois · 24 le duel et la foule · 38 toute la bande · 44 l'écran final. La forêt et le corps de profil sont
dessinés ici (build_decor, profile_im) ; les têtes, les tenues, la planche, les poids et le coffre viennent du jeu.
"""
import functools
import json
import math
import os
import random
import subprocess
import sys
import wave

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART, SRC, OUT = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3])
MODE = sys.argv[4] if len(sys.argv) > 4 else "video"
TIMES = sys.argv[5] if len(sys.argv) > 5 else ""
sys.argv = [sys.argv[0], ART, SRC]  # scene_preview relit ses arguments
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import scene_preview as sp  # noqa: E402

W, H, FPS = 1080, 1920, 30
BEAT = 0.625
DURATION = 52 * BEAT
FONT_TITLE = os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/LilitaOne-Regular.ttf")
FONT_LOGO = os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf")
INK = (34, 24, 74)
LINE = (43, 33, 70)
GOLD, WHITE, RED, BLUE, PURPLE, GREEN, ORANGE = "#FFC93C", "#FFFFFF", "#FF5A5F", "#4A9BFF", "#A66CFF", "#5BD16E", "#FF8A3C"
NIGHT = "#1B1440"
U, FW, FH, FG = [float(v) for v in open(os.path.join(SRC, "fig", "taille.txt")).read().split()]
CATALOGUE = json.load(open(os.path.join(ART, "basile", "catalogue.json")))
DECOR = os.path.join(SRC, "decor")


def rgb(c):
    c = c.lstrip("#")
    return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def out_cubic(x):
    x = clamp(x)
    return 1 - (1 - x) ** 3


def in_out(x):
    x = clamp(x)
    return x * x * (3 - 2 * x)


def out_back(x, s=1.9):
    x = clamp(x)
    return 1 + (s + 1) * (x - 1) ** 3 + s * (x - 1) ** 2


def comp(img, im, x, y, alpha=1.0):
    """Pose im sur img (coin haut gauche x, y), même s'il dépasse de l'image."""
    x, y = int(round(x)), int(round(y))
    l, t = max(0, -x), max(0, -y)
    r, b = min(im.width, img.width - x), min(im.height, img.height - y)
    if r <= l or b <= t:
        return
    part = im.crop((l, t, r, b)) if (l, t, r, b) != (0, 0, im.width, im.height) else im
    if alpha < 1:
        part = part.copy()
        part.putalpha(part.getchannel("A").point(lambda v: int(v * alpha)))
    img.alpha_composite(part, (x + l, y + t))


def put(img, im, cx, cy, scale=1.0, rot=0.0, alpha=1.0):
    """Pose im centré en (cx, cy), agrandi et tourné."""
    if scale <= 0.01 or alpha <= 0.01:
        return
    if scale != 1.0:
        im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.BICUBIC)
    if rot:
        im = im.rotate(rot, resample=Image.BICUBIC, expand=True)
    comp(img, im, cx - im.width / 2, cy - im.height / 2, alpha)


def stamp(img, im, x, y, pivot, rot=0.0):
    """Pose im tourné de rot degrés (sens inverse des aiguilles) autour de son pivot, le pivot en (x, y)."""
    dx, dy = pivot[0] - im.width / 2, pivot[1] - im.height / 2
    if rot:
        r = math.radians(rot)
        im = im.rotate(rot, resample=Image.BICUBIC, expand=True)
        dx, dy = dx * math.cos(r) + dy * math.sin(r), -dx * math.sin(r) + dy * math.cos(r)
    comp(img, im, x - im.width / 2 - dx, y - im.height / 2 - dy)


# ---------------------------------------------------------------------------------------------------- Textes
@functools.lru_cache(maxsize=None)
def text_im(s, size, fill=WHITE, logo=False, stroke=INK):
    f = ImageFont.truetype(FONT_LOGO if logo else FONT_TITLE, size)
    sw = max(5, size // 8)
    drop = int(size * 0.09)
    l, t, r, b = ImageDraw.Draw(Image.new("RGBA", (8, 8))).textbbox((0, 0), s, font=f, stroke_width=sw)
    im = Image.new("RGBA", (r - l + 16, b - t + 16 + drop), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.text((8 - l, 8 - t + drop), s, font=f, fill=stroke, stroke_width=sw, stroke_fill=stroke)
    d.text((8 - l, 8 - t), s, font=f, fill=rgb(fill), stroke_width=sw, stroke_fill=stroke)
    return im


@functools.lru_cache(maxsize=None)
def chip_im(s, size=58, color=NIGHT, fill=WHITE):
    f = ImageFont.truetype(FONT_TITLE, size)
    tw = ImageDraw.Draw(Image.new("RGBA", (8, 8))).textlength(s, font=f)
    w, h = int(tw + size * 1.5), int(size * 1.75)
    im = Image.new("RGBA", (w + 12, h + 22), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((6, 14, w + 6, h + 14), h / 2, fill=(20, 12, 50, 150))
    d.rounded_rectangle((6, 4, w + 6, h + 4), h / 2, fill=rgb(color) + (255,), outline=(255, 255, 255, 230), width=5)
    d.text((6 + w / 2, 4 + h / 2 - size * 0.04), s, font=f, fill=fill if isinstance(fill, tuple) else rgb(fill), anchor="mm")
    return im


def pop_text(img, t, t0, s, size, cx, cy, fill=WHITE, rot=0.0, until=1e9, logo=False, chip=None):
    """Un texte qui arrive en rebondissant à t0 et s'efface à until."""
    if t < t0 or t > until + 0.15:
        return
    k = out_back((t - t0) / 0.26)
    a = clamp((until + 0.15 - t) / 0.15)
    im = chip_im(s, size, chip, fill) if chip else text_im(s, size, fill, logo)
    put(img, im, cx, cy, 0.3 + 0.7 * k, rot * (2 - k), a)


def flash(img, a, color=(255, 255, 255)):
    if a > 0.01:
        img.alpha_composite(Image.new("RGBA", img.size, color + (int(255 * clamp(a)),)))


def shake(img, t, t0, power=26, dur=0.35):
    dt = t - t0
    if dt < 0 or dt > dur:
        return img
    k = power * (1 - dt / dur)
    out = Image.new("RGBA", img.size, (0, 0, 0, 255))
    out.paste(img, (int(math.sin(dt * 95) * k), int(math.cos(dt * 80) * k)))
    return out


CONFETTI = [rgb(c) for c in (GOLD, RED, BLUE, PURPLE, GREEN, WHITE, ORANGE)]


def confetti(img, t, t0, seed, n=90, origin=(540, 900), power=1500, life=1.7):
    dt = t - t0
    if dt < 0 or dt > life:
        return
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    for _ in range(n):
        a, v = rnd.uniform(0, 2 * math.pi), rnd.uniform(0.25, 1.0) * power
        col, sz, spin, ph = rnd.choice(CONFETTI), rnd.uniform(12, 30), rnd.uniform(-9, 9), rnd.uniform(0, 6)
        drag = (1 - math.exp(-2.6 * dt)) / 2.6
        x = origin[0] + math.cos(a) * v * drag
        y = origin[1] + math.sin(a) * v * drag * 0.9 + 620 * dt * dt
        s = sz * clamp((life - dt) / 0.4)
        ang = spin * dt + ph
        w2, h2 = s * 0.5, s * 0.5 * abs(math.cos(ang * 1.7)) + 2
        pts = [(x + math.cos(ang) * px - math.sin(ang) * py, y + math.sin(ang) * px + math.cos(ang) * py)
               for px, py in ((-w2, -h2), (w2, -h2), (w2, h2), (-w2, h2))]
        d.polygon(pts, fill=col + (255,), outline=INK + (255,))


@functools.lru_cache(maxsize=None)
def glow_im(color=GOLD):
    g = Image.new("RGBA", (600, 600), (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse((130, 130, 470, 470), fill=rgb(color) + (255,))
    return g.filter(ImageFilter.GaussianBlur(70))


@functools.lru_cache(maxsize=None)
def rays_base(alpha, color=WHITE):
    r = sp.load("ui/rays.png").resize((760, 760), Image.BICUBIC)
    im = Image.new("RGBA", r.size, rgb(color) + (0,))
    im.putalpha(r.getchannel("A").point(lambda v: int(v * alpha)))
    return im


def rays(img, cx, cy, angle, size=2400, alpha=0.2, color=WHITE):
    r = rays_base(alpha, color).rotate(angle, resample=Image.BILINEAR).resize((size, size), Image.BILINEAR)
    comp(img, r, cx - size / 2, cy - size / 2)


# ---------------------------------------------------------------------------------------------------- La forêt
LW = 2600                      # largeur des calques du décor ; l'écran en montre 1080 à partir de OFF
OFF = (LW - W) // 2
HORIZON = 1100
LAYERS = [("lointain", 0.12, 0.15), ("milieu", 0.3, 0.35), ("proche", 0.6, 0.7), ("sol", 1.0, 1.0)]  # nom, défilement, profondeur
PAL = dict(far1="#B4E3C4", far2="#8FD0A8", leaf="#5DBB6C", leaf_dark="#429C58", leaf_light="#85D68B", trunk="#9A6A45", trunk_dark="#75492D",
           nleaf="#3FA65A", nleaf_dark="#2C864A", nleaf_light="#62C56F", grass1="#8FDD6F", grass2="#4FAE52", path="#EBD49C", path_edge="#CDAE72",
           fleaf="#2A7C48", fleaf_dark="#1D5E37", fleaf_light="#3D9A58")


def build_decor():
    """Dessine les calques de la forêt (deux fois plus grands, puis réduits : bords lisses) dans <travail>/decor."""
    if os.path.exists(os.path.join(DECOR, "fond_devant.png")):
        return
    os.makedirs(DECOR, exist_ok=True)
    S = 2
    rnd = random.Random(1)
    P = {k: rgb(v) for k, v in PAL.items()}

    def layer():
        im = Image.new("RGBA", (LW * S, H * S), (0, 0, 0, 0))
        return im, ImageDraw.Draw(im)

    def done(im, name):
        im.resize((LW, H), Image.LANCZOS).save(os.path.join(DECOR, name + ".png"))

    def blob(d, circles, fill, ow=0):
        if ow:
            for x, y, r in circles:
                d.ellipse(((x - r - ow) * S, (y - r - ow) * S, (x + r + ow) * S, (y + r + ow) * S), fill=LINE)
        for x, y, r in circles:
            d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), fill=fill)

    def poly(d, pts, fill, ow=0):
        pts = [(x * S, y * S) for x, y in pts]
        d.polygon(pts, fill=fill)
        if ow:
            d.line(pts + [pts[0], pts[1]], fill=LINE, width=int(ow * S), joint="curve")

    def trunk(d, x, base, w, h, ow):
        poly(d, [(x - w * 0.62, base), (x - w * 0.42, base - h), (x + w * 0.42, base - h), (x + w * 0.62, base)], P["trunk"], ow)
        poly(d, [(x + w * 0.14, base - ow), (x + w * 0.1, base - h + ow), (x + w * 0.42 - ow, base - h + ow), (x + w * 0.62 - ow, base - ow)], P["trunk_dark"])

    def leafy(d, x, base, h, r, ow, k=""):
        trunk(d, x, base, r * 0.3, h, ow)
        cy = base - h
        blob(d, [(x, cy, r), (x - .72 * r, cy + .28 * r, .68 * r), (x + .72 * r, cy + .24 * r, .7 * r), (x - .34 * r, cy - .55 * r, .62 * r),
                 (x + .38 * r, cy - .5 * r, .6 * r)], P[k + "leaf"], ow)
        blob(d, [(x - .55 * r, cy + .42 * r, .45 * r), (x + .55 * r, cy + .4 * r, .45 * r), (x, cy + .5 * r, .48 * r)], P[k + "leaf_dark"])
        blob(d, [(x, cy - .05 * r, .86 * r), (x - .7 * r, cy + .16 * r, .56 * r), (x + .7 * r, cy + .12 * r, .58 * r)], P[k + "leaf"])
        blob(d, [(x - .34 * r, cy - .58 * r, .44 * r), (x + .38 * r, cy - .53 * r, .38 * r), (x - .78 * r, cy + .1 * r, .34 * r)], P[k + "leaf_light"])
        blob(d, [(x - .24 * r, cy - .5 * r, .4 * r), (x + .46 * r, cy - .46 * r, .34 * r), (x - .7 * r, cy + .18 * r, .32 * r)], P[k + "leaf"])

    def pine(d, x, base, w, h, ow, k=""):
        trunk(d, x, base, w * 0.3, h * 0.25, ow)
        for i in range(4):
            y = base - h * 0.16 - i * h * 0.2
            wi, hi = w * (1 - i * 0.2), h * 0.34
            poly(d, [(x - wi, y), (x, y - hi), (x + wi, y)], P[k + "leaf_dark"], ow)
            poly(d, [(x - wi * 0.78, y - ow), (x - wi * 0.02, y - hi * 0.9), (x + wi * 0.05, y - ow)], P[k + "leaf"])

    def bush(d, x, base, r, ow, k=""):
        blob(d, [(x, base - r * 0.55, r * 0.75), (x - r * 0.75, base - r * 0.3, r * 0.55), (x + r * 0.78, base - r * 0.32, r * 0.58)], P[k + "leaf"], ow)
        blob(d, [(x - r * 0.1, base - r * 0.72, r * 0.42), (x - r * 0.8, base - r * 0.42, r * 0.3)], P[k + "leaf_light"])
        blob(d, [(x - r * 0.02, base - r * 0.64, r * 0.4), (x - r * 0.74, base - r * 0.36, r * 0.28)], P[k + "leaf"])

    # Lointain : deux rangées de silhouettes claires.
    im, d = layer()
    for x in range(-60, LW + 120, 118):
        xx, hh = x + rnd.uniform(-25, 25), rnd.uniform(380, 560)
        poly(d, [(xx - 70, HORIZON + 20), (xx, HORIZON - hh), (xx + 70, HORIZON + 20)], P["far1"])
    for x in range(-60, LW + 160, 170):
        xx, r = x + rnd.uniform(-30, 30), rnd.uniform(110, 150)
        blob(d, [(xx, HORIZON - 150 - rnd.uniform(0, 60), r), (xx - r * 0.7, HORIZON - 90, r * 0.7), (xx + r * 0.7, HORIZON - 95, r * 0.7)], P["far2"])
        d.rectangle(((xx - 16) * S, (HORIZON - 120) * S, (xx + 16) * S, (HORIZON + 30) * S), fill=P["far2"])
    done(im, "lointain")

    # Milieu : arbres ronds et sapins, trait fin.
    im, d = layer()
    x = -100
    while x < LW + 200:
        base = HORIZON + rnd.uniform(18, 46)
        if rnd.random() < 0.45:
            pine(d, x, base, rnd.uniform(105, 135), rnd.uniform(520, 640), 4)
        else:
            leafy(d, x, base, rnd.uniform(320, 420), rnd.uniform(140, 185), 4)
        x += rnd.uniform(200, 270)
    done(im, "milieu")

    # Proche : grands arbres et buissons, trait épais.
    im, d = layer()
    x = 40
    while x < LW + 200:
        base = HORIZON + rnd.uniform(78, 110)
        if rnd.random() < 0.35:
            pine(d, x, base, rnd.uniform(175, 205), rnd.uniform(860, 980), 6, "n")
        else:
            leafy(d, x, base, rnd.uniform(520, 640), rnd.uniform(235, 290), 6, "n")
        bush(d, x + rnd.uniform(190, 260), base + 18, rnd.uniform(70, 100), 6, "n")
        x += rnd.uniform(470, 600)
    done(im, "proche")

    # Sol : herbe en dégradé, chemin de terre, touffes, fleurs, champignons.
    im, d = layer()
    top = lambda x: HORIZON + 14 * math.sin(x / 210)
    xs = list(range(0, LW + 20, 20))
    mask = Image.new("L", (LW * S, H * S), 0)
    ImageDraw.Draw(mask).polygon([(x * S, top(x) * S) for x in xs] + [(LW * S, H * S), (0, H * S)], fill=255)
    yy = np.clip((np.arange(H * S)[:, None, None] - HORIZON * S) / ((H - HORIZON) * S), 0, 1) ** 0.7
    grad = (np.array(P["grass1"]) * (1 - yy) + np.array(P["grass2"]) * yy).astype("uint8")
    im.paste(Image.fromarray(np.repeat(grad, LW * S, axis=1), "RGB"), (0, 0), mask)
    d.line([(x * S, (top(x) + 14) * S) for x in xs], fill=P["nleaf_dark"], width=24 * S, joint="curve")
    d.line([(x * S, top(x) * S) for x in xs], fill=LINE, width=5 * S, joint="curve")
    pc = lambda x: 1510 + 22 * math.sin(x / 330)
    ph = lambda x: 118 + 14 * math.sin(x / 190 + 1)
    d.polygon([(x * S, (pc(x) - ph(x) - 9) * S) for x in xs] + [(x * S, (pc(x) + ph(x) + 9) * S) for x in reversed(xs)], fill=P["path_edge"])
    d.polygon([(x * S, (pc(x) - ph(x)) * S) for x in xs] + [(x * S, (pc(x) + ph(x)) * S) for x in reversed(xs)], fill=P["path"])
    for _ in range(90):                                   # petits cailloux et traces du chemin
        x, k = rnd.uniform(0, LW), rnd.uniform(-0.8, 0.8)
        y, r = pc(x) + k * ph(x), rnd.uniform(4, 10)
        d.ellipse(((x - r * 1.6) * S, (y - r * 0.6) * S, (x + r * 1.6) * S, (y + r * 0.6) * S), fill=P["path_edge"])
    free = lambda x, y: abs(y - pc(x)) > ph(x) + 26
    for _ in range(260):                                  # touffes d'herbe
        x, y = rnd.uniform(0, LW), rnd.uniform(HORIZON + 60, H - 10)
        if not free(x, y):
            continue
        s = 0.6 + (y - HORIZON) / 820
        c = P["nleaf"] if rnd.random() < 0.6 else P["leaf_light"]
        for dx, hh in ((-9, 20), (0, 30), (9, 22)):
            d.polygon([((x + dx * s - 5 * s) * S, y * S), ((x + dx * s * 1.7) * S, (y - hh * s) * S), ((x + dx * s + 5 * s) * S, y * S)], fill=c)
    for _ in range(70):                                   # fleurs
        x, y = rnd.uniform(0, LW), rnd.uniform(HORIZON + 80, H - 20)
        if not free(x, y):
            continue
        s = (0.6 + (y - HORIZON) / 820) * rnd.uniform(0.8, 1.2)
        c = rgb(rnd.choice(["#FFFFFF", "#FFD1E8", "#FFE58A", "#C9B8FF", "#FF9EA1"]))
        d.line((x * S, y * S, x * S, (y + 22 * s) * S), fill=P["nleaf_dark"], width=int(4 * s * S))
        for a in range(5):
            px, py = x + math.cos(a * 1.257) * 9 * s, y + math.sin(a * 1.257) * 9 * s
            d.ellipse(((px - 8 * s) * S, (py - 8 * s) * S, (px + 8 * s) * S, (py + 8 * s) * S), fill=c, outline=LINE, width=2 * S)
        d.ellipse(((x - 5 * s) * S, (y - 5 * s) * S, (x + 5 * s) * S, (y + 5 * s) * S), fill=rgb("#FFB627"))
    for _ in range(16):                                   # champignons
        x, y = rnd.uniform(0, LW), rnd.uniform(HORIZON + 110, H - 60)
        if not free(x, y):
            continue
        s = (0.7 + (y - HORIZON) / 700) * rnd.uniform(0.8, 1.1)
        d.rounded_rectangle(((x - 9 * s) * S, (y - 6 * s) * S, (x + 9 * s) * S, (y + 30 * s) * S), 8 * s * S, fill=rgb("#FFF4E0"), outline=LINE, width=3 * S)
        d.pieslice(((x - 30 * s) * S, (y - 30 * s) * S, (x + 30 * s) * S, (y + 26 * s) * S), 180, 360, fill=rgb("#F0524F"), outline=LINE, width=3 * S)
        d.line(((x - 30 * s) * S, (y - 2 * s) * S, (x + 30 * s) * S, (y - 2 * s) * S), fill=LINE, width=3 * S)
        for dx, dy, r in ((-12, -14, 5), (8, -18, 6), (16, -8, 4)):
            d.ellipse(((x + (dx - r) * s) * S, (y + (dy - r) * s) * S, (x + (dx + r) * s) * S, (y + (dy + r) * s) * S), fill=(255, 255, 255))
    done(im, "sol")

    # Devant : feuillages sombres qui encadrent l'image (coins de l'écran quand la caméra est au centre).
    im, d = layer()
    for x in (130, 700, 1900, 2470):
        bush(d, x, H + 40, rnd.uniform(240, 280), 7, "f")
        blob(d, [(x + 30, -40, 190), (x - 150, -70, 160), (x + 210, -80, 150)], P["fleaf_dark"], 7)
        blob(d, [(x + 20, -70, 150), (x - 160, -100, 120)], P["fleaf"])
    done(im, "devant")

    # Ciel du matin, rayons de soleil, et la version « fond des bois » (plus sombre, plus bleue) de chaque calque.
    yy = np.linspace(0, 1, H)[:, None, None]
    sky = np.array(rgb("#8FD6F5")) * (1 - yy) + np.array(rgb("#EAF8C6")) * yy
    Image.fromarray(np.repeat(sky.astype("uint8"), W, axis=1), "RGB").save(os.path.join(DECOR, "ciel.png"))
    sky = np.array(rgb("#143042")) * (1 - yy) + np.array(rgb("#3F7F6C")) * yy
    Image.fromarray(np.repeat(sky.astype("uint8"), W, axis=1), "RGB").save(os.path.join(DECOR, "fond_ciel.png"))
    beams = Image.new("RGBA", (W // 2, H // 2), (0, 0, 0, 0))
    bd = ImageDraw.Draw(beams)
    for x0, wd, a in ((500, 60, 34), (380, 90, 26), (250, 50, 30), (120, 110, 22), (0, 60, 26)):
        bd.polygon([(x0 + 150, -10), (x0 + 150 + wd, -10), (x0 - 330 + wd * 2.2, H // 2), (x0 - 330, H // 2)], fill=(255, 250, 215, a))
    beams.filter(ImageFilter.GaussianBlur(12)).resize((W, H), Image.BILINEAR).save(os.path.join(DECOR, "rayons.png"))
    for name in ("lointain", "milieu", "proche", "sol", "devant"):
        im = Image.open(os.path.join(DECOR, name + ".png")).convert("RGBA")
        dark = ImageChops.multiply(im, Image.new("RGBA", im.size, (112, 150, 190, 255)))
        dark.putalpha(im.getchannel("A"))
        dark.save(os.path.join(DECOR, "fond_" + name + ".png"))


@functools.lru_cache(maxsize=None)
def decor(name):
    return Image.open(os.path.join(DECOR, name + ".png")).convert("RGBA")


@functools.lru_cache(maxsize=None)
def dust_im():
    g = Image.new("RGBA", (40, 40), (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse((12, 12, 28, 28), fill=(255, 250, 200, 255))
    return g.filter(ImageFilter.GaussianBlur(5))


def dust(img, t, n=34, seed=4):
    """Poussières dorées qui montent doucement dans la lumière."""
    rnd = random.Random(seed)
    for _ in range(n):
        x0, y0, v, ph, sz = rnd.uniform(0, W), rnd.uniform(0, 1500), rnd.uniform(12, 40), rnd.uniform(0, 6), rnd.uniform(0.5, 1.3)
        put(img, dust_im(), x0 + 34 * math.sin(t * 0.7 + ph), (y0 - t * v) % 1500 + 150, sz, 0, 0.35 + 0.45 * abs(math.sin(t * 1.3 + ph)))


def forest(camx=0.0, mood="", z=1.0, beams=1.0):
    """La forêt vue par la caméra : camx la déplace (les calques défilent à des vitesses différentes), z l'avance
    (les calques proches grossissent plus que les lointains). Sans le calque de devant (voir foreground)."""
    img = decor(mood + "ciel").copy()
    for name, par, depth in LAYERS:
        lay = decor(mood + name)
        x0 = OFF + camx * par
        zl = 1 + (z - 1) * depth
        if zl == 1:
            comp(img, lay.crop((int(x0), 0, int(x0) + W, H)), 0, 0)
        else:
            cx = x0 + W / 2
            box = (int(cx - W / 2 / zl), int(HORIZON - HORIZON / zl), int(cx + W / 2 / zl), int(HORIZON + (H - HORIZON) / zl))
            comp(img, lay.crop(box).resize((W, H), Image.BILINEAR), 0, 0)
        if name == "milieu" and beams > 0:
            comp(img, decor("rayons"), 0, 0, beams)
    return img


def foreground(img, camx=0.0, mood="", alpha=1.0):
    x0 = int(OFF + camx * 1.5)
    comp(img, decor(mood + "devant").crop((x0, 0, x0 + W, H)), 0, 0, alpha)


@functools.lru_cache(maxsize=None)
def vignette_im(a):
    yy, xx = np.mgrid[0:H // 4, 0:W // 4]
    d = np.clip((np.hypot((xx - W / 8) / (W / 8), (yy - H / 8) / (H / 8)) - 0.55) / 0.75, 0, 1) ** 1.6
    arr = np.zeros((H // 4, W // 4, 4), "uint8")
    arr[..., 0], arr[..., 1], arr[..., 2], arr[..., 3] = 8, 10, 30, (d * a).astype("uint8")
    return Image.fromarray(arr, "RGBA").resize((W, H), Image.BILINEAR)


def shaft(img, cx, alpha=1.0, width=230):
    """Un puits de lumière qui tombe entre les arbres."""
    s = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(s)
    d.polygon([(cx - width * 0.55, -20), (cx + width * 0.55, -20), (cx + width * 1.25, 1640), (cx - width * 1.25, 1640)], fill=(255, 246, 190, int(74 * alpha)))
    d.ellipse((cx - width * 1.5, 1480, cx + width * 1.5, 1700), fill=(255, 246, 190, int(84 * alpha)))
    img.alpha_composite(s.filter(ImageFilter.GaussianBlur(34)))


# ---------------------------------------------------------------------------------------------------- Personnages
@functools.lru_cache(maxsize=260)
def fig(name, i=0):
    return Image.open(os.path.join(SRC, "fig", f"{name}_{i:03d}.png")).convert("RGBA")


@functools.lru_cache(maxsize=420)
def fig_s(name, i, scale):
    im = fig(name, i)
    return im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)


@functools.lru_cache(maxsize=60)
def shadow_im(w):
    s = Image.new("RGBA", (int(w * 1.3), int(w * 0.34)), (0, 0, 0, 0))
    ImageDraw.Draw(s).ellipse((w * 0.15, w * 0.06, w * 1.15, w * 0.28), fill=(20, 40, 40, 95))
    return s.filter(ImageFilter.GaussianBlur(max(1, w * 0.03)))


def shadow(img, cx, feet, w):
    s = shadow_im(int(w / 10) * 10 + 10)
    comp(img, s, cx - s.width / 2, feet - s.height / 2)


def actor(img, name, i, cx, feet, scale, sx=1.0, sy=1.0, alpha=1.0):
    """Pose un personnage debout, les pieds en (cx, feet) ; sx et sy l'écrasent ou l'étirent à partir du sol."""
    im = fig_s(name, i, round(scale, 3))
    shadow(img, cx, feet, 360 * scale)
    if sx != 1.0 or sy != 1.0:
        im = im.resize((max(1, int(im.width * sx)), max(1, int(im.height * sy))), Image.BICUBIC)
    comp(img, im, cx - im.width / 2, feet - im.height + FG * U * scale * sy, alpha)


def silhouette(im, blur=0):
    """Le personnage vu de dos, à contre-jour : sa forme en sombre, un liseré de lumière sur le dessus."""
    a = im.getchannel("A")
    out = Image.new("RGBA", im.size, (20, 26, 46, 255))
    out.putalpha(a)
    gold = Image.new("RGBA", im.size, (255, 222, 140, 255))
    gold.putalpha(ImageChops.subtract(a, ImageChops.offset(a, 0, 9)).point(lambda v: int(v * 0.9)))
    out.alpha_composite(gold)
    return out.filter(ImageFilter.GaussianBlur(blur)) if blur else out


@functools.lru_cache(maxsize=60)
def back_im(name, i, scale):
    return silhouette(fig_s(name, i, scale))


def back(img, name, i, cx, feet, scale):
    im = back_im(name, i, round(scale, 2))
    comp(img, im, cx - im.width / 2, feet - im.height + FG * U * scale)


def squash(dt, amount=0.16, dur=0.3):
    """Écrasement puis rebond : (sx, sy)."""
    if dt < 0 or dt > dur:
        return 1.0, 1.0
    k = math.sin(dt / dur * math.pi * 2) * math.exp(-dt / dur * 2.2) * amount
    return 1 - k * 0.7, 1 + k


def walk_frame(t, phase=0.0):
    return int((t * 1.5 + phase) * 8) % 8


# ---------------------------------------------------------------------------------------------------- Le duel
DW, DH = 1500, 1700                         # toile d'un duelliste : le personnage en bas au milieu, la planche au-dessus
FIG_X, FIG_Y = (DW - int(FW * U)) // 2, DH - int(FH * U)
PIVOT = (DW / 2, DH - (sp.RIG["PivotHeight"] - 0.1 + FG) * U)
PLANK_TH, PLANK_LEN = 0.32, 6.3
FEET = (DW / 2, DH - FG * U)


@functools.lru_cache(maxsize=None)
def plank_im():
    pl = sp.load("planches/jeu_0.png")
    k = U / sp.PART_PPU * (PLANK_LEN / 6.6)
    im = pl.resize((int(pl.width * k), int(pl.height * k)), Image.LANCZOS)
    return im, (im.width / 2, im.height - (0.3 * sp.PART_PPU + 12) / 2 * k)


@functools.lru_cache(maxsize=None)
def weight_im(v):
    """Le poids du jeu avec son chiffre gravé (comme scene_preview.weight)."""
    tex = int(sp.size_of(v) / (2 * sp.BOTTOM_HW) * U)
    im = sp.load(f"weights/{v}.png").resize((tex, tex), Image.LANCZOS)
    t = str(v)
    hgt = [0.28, 0.24, 0.17][len(t) - 1] * tex * 1.32
    d = ImageDraw.Draw(im)
    cy = tex * (1 - sp.PLATE_Y)
    d.text((tex / 2, cy + hgt * 0.05), t, font=sp.font(hgt), fill=(255, 255, 255, 200), anchor="mm")
    d.text((tex / 2, cy - hgt * 0.02), t, font=sp.font(hgt), fill=tuple(sp.INK) + (255,), anchor="mm")
    return im, (tex / 2, tex * (1 - sp.BODY_CY))


def duelist(name, angle, landed, falling=()):
    """Un joueur en pleine partie : le corps (pose du jeu), la planche penchée de angle degrés, les poids posés
    (valeur, position le long de la planche) et ceux qui tombent (valeur, position, hauteur, rotation), puis les mains."""
    ai = int(round(clamp(angle, -16, 16))) + 16
    a = ai - 16
    im = Image.new("RGBA", (DW, DH), (0, 0, 0, 0))
    im.alpha_composite(fig(name + "_jeu", ai), (FIG_X, FIG_Y))
    rad = math.radians(-a)
    al = (math.cos(rad), -math.sin(rad))
    nm = (-math.sin(rad), -math.cos(rad))
    cx, cy = PIVOT[0] + nm[0] * PLANK_TH / 2 * U, PIVOT[1] + nm[1] * PLANK_TH / 2 * U
    pl, pp = plank_im()
    stamp(im, pl, cx, cy, pp, -a)
    for v, lx, hgt, rot in [(v, lx, 0.0, -a) for v, lx in landed] + list(falling):
        w, wp = weight_im(v)
        up = (PLANK_TH / 2 + sp.body_half_height(v)) * U
        stamp(im, w, cx + al[0] * lx * U + nm[0] * up, cy + al[1] * lx * U + nm[1] * up - hgt * U, wp, rot)
    im.alpha_composite(fig(name + "_jeu_mains", ai), (FIG_X, FIG_Y))
    return im


# Les poids de chaque joueur : (instant où il se pose, valeur, position). Temps du duel : 0 = début de la scène « duel » ;
# l'approche de la caméra se passe juste avant.
DROPS = {
    "viking": [(-9, 4, -2.6), (-1.2, 16, -1.45), (-0.5, 8, 0.5), (0.35, 2, -0.4), (0.9, 4, 1.45), (5.3, 64, 2.72)],
    "ninja": [(-9, 4, 1.6), (-9, 2, -2.2), (-0.8, 8, -1.2), (1.6, 16, 0.3), (2.1, 4, 2.5)],
}
FALL = 0.42         # durée de la chute d'un poids avant qu'il se pose
TIP = 6.4           # la planche du viking part


@functools.lru_cache(maxsize=None)
def angles(name):
    """Angle de la planche, 30 fois par seconde de -5 s à 9 s : un ressort vers l'équilibre des poids, que le joueur
    rattrape plus ou moins ; chaque poids qui se pose donne un coup."""
    out, a, v = [], 0.0, 0.0
    dt = 1 / 120
    for step in range(14 * 120):
        t = -5 + step * dt
        torque = sum(val ** 0.62 * lx for tl, val, lx in DROPS[name] if tl <= t)
        target = clamp(torque * 0.42, -15, 15) * (0.55 + 0.45 * math.cos(t * 2.2)) + 2.2 * math.sin(t * 3.1 + len(name))
        for tl, val, lx in DROPS[name]:
            if abs(t - tl) < dt / 2:
                v += (1 if lx > 0 else -1) * val ** 0.5 * 9
        if name == "viking" and t > 5.3:
            target = 16
        v += ((target - a) * 34 - v * 5.5) * dt
        a += v * dt
        if step % 4 == 0:
            out.append(clamp(a, -16, 16))
    return out


def duel_state(name, t):
    a = angles(name)[int(clamp((t + 5) * 30, 0, 14 * 30 - 1))]
    landed = [(v, lx) for tl, v, lx in DROPS[name] if tl <= t]
    falling = [(v, lx, 7.0 * ((tl - t) / FALL) ** 1.6, 24 * (tl - t) / FALL) for tl, v, lx in DROPS[name] if tl - FALL < t < tl]
    return a, landed, falling


def duel_sprite(name, t, scale):
    a, landed, falling = duel_state(name, t)
    im = duelist(name, a, landed, falling)
    return im.resize((int(DW * scale), int(DH * scale)), Image.BICUBIC) if scale != 1 else im


def put_duel(img, im, cx, feet):
    k = im.width / DW
    shadow(img, cx, feet, 420 * k)
    comp(img, im, cx - FEET[0] * k, feet - FEET[1] * k)


@functools.lru_cache(maxsize=None)
def blurred(camx, mood, color, a):
    img = forest(camx, mood).filter(ImageFilter.GaussianBlur(9))
    img.alpha_composite(Image.new("RGBA", (W, H), rgb(color) + (a,)))
    return img



# ---------------------------------------------------------------------------------------------------- Le personnage de profil
# Le jeu ne dessine ses personnages que de face. Pour la marche, le corps est donc dessiné ici, de profil, avec les
# proportions du squelette du jeu et les couleurs de la tenue ; la tête est celle du jeu, tournée de trois quarts.
PROFILES = {
    "depart": dict(head="p_depart", skin="#EDC281", shirt="#E5484D", sleeve=True, long=False, legs="#23263F", sock="#FFFFFF", shoe="#417DDE"),
    "heros": dict(head="p_heros", skin="#EDC281", shirt="#EFF3EC", sleeve=True, long=True, legs="#6C757D", sock="#FFFFFF", shoe="#E8C04A"),
}
PW, PH, POX, POY = int(5.4 * U), int(6.5 * U), int(2.4 * U), int(6.5 * U) - int(0.22 * U)     # toile et position des pieds


def two_bone(a, b, l1, l2, sign):
    dx, dy = b[0] - a[0], b[1] - a[1]
    d = clamp(math.hypot(dx, dy), abs(l1 - l2) + 1e-3, l1 + l2 - 1e-3)
    ang = math.atan2(dy, dx) + sign * math.acos(clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1))
    return a[0] + l1 * math.cos(ang), a[1] + l1 * math.sin(ang)


def profile_pose(u, mode):
    """Les articulations d'un pas : u de 0 à 1 (un cycle), mode « walk », « run », « stand », « brake » ou « cheer »."""
    run = mode == "run"
    S, lift = (0.8, 0.5) if run else (0.52, 0.24)
    lean = math.radians(15 if run else 6)
    hip_y = 1.42 - (0.07 if run else 0.04) * math.cos(4 * math.pi * u) + (0.1 * abs(math.sin(2 * math.pi * u)) if run else 0)
    feet = []
    for k in (0, 1):
        v = (u + 0.5 * k) % 1
        if v < 0.5:                                           # appui : le pied recule sous le corps, le talon se lève à la fin
            heel = in_out((v - 0.36) / 0.14)
            feet.append((S * (1 - 4 * v), 0.14 + 0.1 * heel, -32 * heel))
        else:                                                 # envol : le pied passe devant
            w = (v - 0.5) / 0.5
            feet.append((-S + 2 * S * in_out(w), 0.14 + lift * math.sin(math.pi * w) + 0.1 * (1 - w), -32 + 50 * w))
    A = 52 if run else 30
    arms = [(-A * math.cos(2 * math.pi * u), 88 if run else 22 + 20 * (0.5 - 0.5 * math.cos(2 * math.pi * u))),
            (A * math.cos(2 * math.pi * u), 88 if run else 22 + 20 * (0.5 + 0.5 * math.cos(2 * math.pi * u)))]
    if mode == "stand":
        lean, hip_y, feet, arms = math.radians(2), 1.46, [(0.16, 0.14, 0), (-0.14, 0.14, 0)], [(-6, 14), (8, 14)]
    elif mode == "brake":                                     # il freine : pieds en avant, corps en arrière, bras écartés
        lean, hip_y, feet, arms = math.radians(-12), 1.3, [(0.62, 0.14, 14), (-0.12, 0.14, 0)], [(60, 40), (-70, 30)]
    elif mode == "cheer":                                     # bras tendus de joie, devant et derrière
        lean, hip_y, feet, arms = math.radians(0), 1.46, [(0.18, 0.14, 0), (-0.16, 0.14, 0)], [(104, 8), (-118, -12)]
    return lean, hip_y, feet, arms


@functools.lru_cache(maxsize=160)
def profile_im(look, step, mode, head):
    """Le personnage de profil, tourné vers la droite. step : le pas, en 24e de cycle."""
    cfg = PROFILES[look]
    lean, hip_y, feet, arms = profile_pose(step / 24, mode)
    S2 = 2
    im = Image.new("RGBA", (PW * S2, PH * S2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    px = lambda p: ((POX + p[0] * U) * S2, (POY - p[1] * U) * S2)
    ow = 0.036

    def seg(a, b, w, col):
        r = w * U * S2 / 2
        (x0, y0), (x1, y1) = px(a), px(b)
        d.line((x0, y0, x1, y1), fill=col, width=int(2 * r))
        for x, y in ((x0, y0), (x1, y1)):
            d.ellipse((x - r, y - r, x + r, y + r), fill=col)

    dark = lambda c, k: tuple(int(v * k) for v in rgb(c))
    up = (math.sin(lean), math.cos(lean))
    hip = (0.0, hip_y)
    at = lambda h: (hip[0] + up[0] * h, hip[1] + up[1] * h)

    def leg(k, shade, dx):
        fx, fy, fa = feet[k]
        h, ankle = (hip[0] + dx, hip[1]), (fx + dx, fy)
        knee = two_bone(h, ankle, 0.72, 0.7, 1)
        fr = math.radians(fa)
        rot = lambda x, y: (ankle[0] + x * math.cos(fr) - y * math.sin(fr), ankle[1] + x * math.sin(fr) + y * math.cos(fr))
        heel, toe = rot(-0.06, -0.01), rot(0.34, -0.03)
        legc = dark(cfg["legs"] if cfg["long"] else cfg["skin"], shade)
        seg(h, knee, 0.44 + 2 * ow, LINE); seg(knee, ankle, 0.34 + 2 * ow, LINE); seg(heel, toe, 0.27 + 2 * ow, LINE)
        seg(h, knee, 0.44, legc); seg(knee, ankle, 0.34, legc)
        if not cfg["long"]:
            mid = (ankle[0] + (knee[0] - ankle[0]) * 0.45, ankle[1] + (knee[1] - ankle[1]) * 0.45)
            seg(ankle, mid, 0.34, dark(cfg["sock"], shade))
            short = (h[0] + (knee[0] - h[0]) * 0.62, h[1] + (knee[1] - h[1]) * 0.62)
            seg(h, short, 0.5 + 2 * ow, LINE); seg(h, short, 0.5, dark(cfg["legs"], shade))
        seg(heel, toe, 0.27, dark(cfg["shoe"], shade))
        seg(rot(-0.14, -0.13), rot(0.4, -0.14), 0.06, dark("#FFFFFF", shade))

    def arm(k, shade, dx):
        a1, bend = arms[k]
        s = at(1.36)
        s = (s[0] + dx, s[1])
        t1, t2 = math.radians(a1) + lean, math.radians(a1 + bend) + lean
        elbow = (s[0] + 0.56 * math.sin(t1), s[1] - 0.56 * math.cos(t1))
        hand = (elbow[0] + 0.54 * math.sin(t2), elbow[1] - 0.54 * math.cos(t2))
        skin = dark(cfg["skin"], shade)
        seg(s, elbow, 0.31 + 2 * ow, LINE); seg(elbow, hand, 0.27 + 2 * ow, LINE); seg(hand, hand, 0.36 + 2 * ow, LINE)
        seg(s, elbow, 0.31, skin); seg(elbow, hand, 0.27, skin); seg(hand, hand, 0.36, skin)
        if cfg["sleeve"]:
            half = (s[0] + (elbow[0] - s[0]) * 0.6, s[1] + (elbow[1] - s[1]) * 0.6)
            seg(s, half, 0.36 + 2 * ow, LINE); seg(s, half, 0.36, dark(cfg["shirt"], shade))

    arm(1, 0.76, -0.05)
    leg(1, 0.78, -0.07)
    leg(0, 1.0, 0.05)
    seg(at(0.02), at(1.3), 0.98 + 2 * ow, LINE)
    seg(at(0.02), at(0.3), 0.98, rgb(cfg["legs"]))
    seg(at(0.5), at(1.3), 0.98, rgb(cfg["shirt"]))
    r = 0.49 * U * S2
    c = px(at(0.5))
    d.rectangle((c[0] - r, c[1], c[0] + r, c[1] + 0.12 * U * S2), fill=rgb(cfg["shirt"]))
    d.line((c[0] - r, c[1] + 0.12 * U * S2, c[0] + r, c[1] + 0.12 * U * S2), fill=LINE, width=int(ow * U * S2))
    im = im.resize((PW, PH), Image.LANCZOS)
    h = fig(head, 0)
    hc = at(2.46)
    stamp(im, h, POX + (hc[0] + 0.1) * U, POY - hc[1] * U, (h.width / 2, h.height / 2), -math.degrees(lean) * 0.5)
    front = Image.new("RGBA", (PW * S2, PH * S2), (0, 0, 0, 0))
    d = ImageDraw.Draw(front)
    arm(0, 1.0, 0.04)
    im.alpha_composite(front.resize((PW, PH), Image.LANCZOS))
    return im


@functools.lru_cache(maxsize=200)
def profile_s(look, step, mode, head, scale):
    im = profile_im(look, step, mode, head)
    return im.resize((int(PW * scale), int(PH * scale)), Image.LANCZOS)


def walker(img, look, cycles, cx, feet, scale, mode="walk", head=None, dy=0.0):
    """Pose le personnage de profil, les pieds en (cx, feet). cycles : nombre de pas faits depuis le début."""
    step = int(cycles * 24) % 24 if mode in ("walk", "run") else 0
    im = profile_s(look, step, mode, head or PROFILES[look]["head"], round(scale, 3))
    shadow(img, cx, feet, 380 * scale)
    comp(img, im, cx - POX * scale, feet - POY * scale + dy)


def stride(mode, scale):
    """Distance parcourue en un cycle, en pixels : le décor doit défiler d'autant pour que les pieds ne glissent pas."""
    return 4 * (0.8 if mode == "run" else 0.52) * U * scale


def zoom(img, z, cx=W / 2, cy=H / 2):
    if abs(z - 1) < 0.003:
        return img
    w, h = W / z, H / z
    x0, y0 = clamp(cx - w / 2, 0, W - w), clamp(cy - h / 2, 0, H - h)
    return img.crop((int(x0), int(y0), int(x0 + w), int(y0 + h))).resize((W, H), Image.BICUBIC)


def punch(img, dt, amount=0.07, dur=0.22, cx=W / 2, cy=H / 2):
    """Petit coup de zoom au début d'un plan."""
    return zoom(img, 1 + amount * (1 - out_cubic(dt / dur)), cx, cy) if dt < dur else img


def smear(img, k):
    """Filé horizontal (raccord entre deux plans) : k de 0 à 1."""
    if k <= 0.02:
        return img
    return img.resize((max(8, int(W / (1 + 40 * k))), H), Image.BILINEAR).resize((W, H), Image.BILINEAR)


def speed_lines(img, t, alpha=0.5, seed=1, n=22):
    d = ImageDraw.Draw(img)
    rnd = random.Random(seed + int(t * 30))
    for _ in range(n):
        y, x, w = rnd.uniform(100, H - 100), rnd.uniform(-200, W), rnd.uniform(160, 520)
        d.line((x, y, x + w, y), fill=(255, 255, 255, int(255 * alpha * rnd.uniform(0.3, 1))), width=rnd.choice((3, 4, 6)))


def puff(img, cx, cy, dt, n=7, seed=2, scale=1.0):
    """Petit nuage de poussière (freinage, atterrissage)."""
    if dt < 0 or dt > 0.6:
        return
    rnd = random.Random(seed)
    lay = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    for _ in range(n):
        a, v, r = rnd.uniform(-0.5, 0.9), rnd.uniform(120, 420), rnd.uniform(18, 44) * scale
        x, y = cx + math.cos(a) * v * dt * scale * (1 if rnd.random() < 0.7 else -0.5), cy - abs(math.sin(a)) * v * dt * 0.5 * scale
        rr = r * (0.5 + dt * 1.6)
        d.ellipse((x - rr, y - rr, x + rr, y + rr), fill=(246, 236, 205, int(210 * (1 - dt / 0.6))))
    img.alpha_composite(lay)


# ---------------------------------------------------------------------------------------------------- Scènes
B = BEAT


def scene_walk(t):
    """La marche : Basile avance d'un bon pas dans les bois, de profil. Plan large, plan serré, puis il freine net."""
    if t < 2 * B:                                             # plan large
        sc, x, feet, f = 0.66, 470, 1560, 2.1
        img = forest(-560 + stride("walk", sc) * f * t)
        dust(img, t)
        walker(img, "depart", f * t, x, feet, sc)
        foreground(img, -560 + stride("walk", sc) * f * t)
        pop_text(img, t, 0.2, "Un matin, dans les bois…", 64, W / 2, 300, WHITE, chip=NIGHT)
        img = smear(img, clamp((t - (2 * B - 0.1)) / 0.1))
    elif t < 4 * B:                                           # plan serré : la caméra court à côté de lui
        dt = t - 2 * B
        sc, f = 1.28, 2.1
        img = forest(-900 + stride("walk", sc) * f * t * 0.62, z=1.5)
        speed_lines(img, t, 0.28)
        walker(img, "depart", f * t, 520, 2180, sc)
        img = smear(img, clamp(1 - dt / 0.1) + clamp((t - (4 * B - 0.1)) / 0.1))
    else:                                                     # il voit la lueur et freine
        dt = t - 4 * B
        sc, x, feet, f = 0.66, 420, 1560, 2.1
        stop = 0.5
        run_t = min(dt, stop)
        camx = -80 + stride("walk", sc) * f * (4 * B * 0 + run_t) + 60 * out_cubic((dt - stop) / 0.4)
        img = forest(camx)
        put(img, glow_im(), 1010, 1330, 2.3 + 0.2 * math.sin(t * 8), 0, clamp(dt / 0.4) * 0.85)
        dust(img, t)
        if dt < stop:
            walker(img, "depart", f * t, x, feet, sc)
        else:
            d2 = dt - stop
            walker(img, "depart", 0, x + 46 * out_cubic(d2 / 0.3), feet, sc, "brake" if d2 < 0.5 else "stand", "p_depart_surpris")
            puff(img, x + 120, feet - 6, d2)
            put(img, text_im("!", 170, GOLD), x + 60, 830, 0.3 + 0.7 * out_back((d2 - 0.05) / 0.2), 8) if d2 > 0.05 else None
        foreground(img, camx)
        img = smear(img, clamp(1 - dt / 0.1))
    if t < 0.4:
        flash(img, 1 - t / 0.4, (10, 8, 30))
    return img


@functools.lru_cache(maxsize=None)
def chest_parts(w):
    return (sp.load("ui/chest_base.png").resize((w, int(w * 0.66)), Image.LANCZOS),
            sp.load("ui/chest_lid.png").resize((w, int(w * 0.42)), Image.LANCZOS))


def chest(img, cx, bottom, w, opened=0.0, rot=0.0, scale=1.0):
    """Le coffre du jeu, posé en (cx, bottom). opened de 0 à 1 : le couvercle se lève et la lumière sort."""
    base, lid = chest_parts(w)
    c = Image.new("RGBA", (int(w * 1.5), int(w * 1.7)), (0, 0, 0, 0))
    ox, oy = int(w * 0.25), int(w * 1.7 - w * 0.66 - 4)
    hinge = oy + w * 0.66 - w * 0.53
    if opened > 0:
        inner = Image.new("RGBA", c.size, (0, 0, 0, 0))
        ImageDraw.Draw(inner).rounded_rectangle((ox + w * 0.06, hinge - w * 0.3 * opened, ox + w * 0.94, hinge + w * 0.12), w * 0.05, fill=(255, 236, 150, 255))
        c.alpha_composite(inner.filter(ImageFilter.GaussianBlur(w * 0.02)))
    c.alpha_composite(base, (ox, oy))
    l2 = lid if opened <= 0 else lid.resize((w, max(1, int(lid.height * (1 - 0.3 * opened)))), Image.BICUBIC)
    stamp(c, l2, ox + w / 2, hinge + w * 0.03 - w * 0.36 * opened, (l2.width / 2, l2.height), -7 * opened)
    if scale != 1.0:
        c = c.resize((int(c.width * scale), int(c.height * scale)), Image.BICUBIC)
    stamp(img, c, cx, bottom, (c.width / 2, c.height - 4 * scale), rot)


@functools.lru_cache(maxsize=None)
def stump_im(w):
    S2 = 2
    im = Image.new("RGBA", (w * S2, int(w * 0.62) * S2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    h = im.height
    d.rounded_rectangle((w * 0.1 * S2, h * 0.22, w * 0.9 * S2, h - 6), w * 0.08 * S2, fill=rgb(PAL["trunk"]), outline=LINE, width=6 * S2)
    d.rectangle((w * 0.62 * S2, h * 0.3, w * 0.87 * S2, h - 14), fill=rgb(PAL["trunk_dark"]))
    d.ellipse((w * 0.04 * S2, 4, w * 0.96 * S2, h * 0.5), fill=rgb("#E9C48E"), outline=LINE, width=6 * S2)
    d.ellipse((w * 0.26 * S2, h * 0.13, w * 0.74 * S2, h * 0.37), outline=rgb("#CDA06A"), width=4 * S2)
    return im.resize((w, int(w * 0.62)), Image.LANCZOS)


LOOT = ["acc_IceCrown", "acc_NeonShades", "top_41", "acc_Wizard", "acc_Viking", "top_35", "acc_DragonHood", "shoe_HighTops", "acc_Pirate", "hair_Afro",
        "acc_Cowboy", "acc_Crown"]


@functools.lru_cache(maxsize=None)
def item_im(key, size):
    path = os.path.join(ART, "basile", "items", key + ".png")
    if not os.path.exists(path):
        path = os.path.join(ART, "basile", "items", "acc_Viking.png")
    return Image.open(path).convert("RGBA").resize((size, size), Image.LANCZOS)


def scene_chest(t):
    """Le coffre : Basile court jusqu'à lui, le coffre tremble de plus en plus fort, puis éclate en objets."""
    camx = 250
    open_t = 3 * B
    cx, by = 760, 1560
    img = forest(camx, beams=0.7)
    grow = clamp(t / open_t)
    op = out_back((t - open_t) / 0.25, 1.2) if t > open_t else 0.0
    put(img, glow_im(), cx, by - 130, 1.7 + 1.5 * grow + 2.4 * op + 0.12 * math.sin(t * 9), 0, 0.55 + 0.45 * grow)
    rays(img, cx, by - 140, t * 40, 1800 + int(1000 * op), 0.18 + 0.3 * op, "#FFF0B0")
    st = stump_im(380)
    comp(img, st, cx - st.width / 2, by - 30)
    shiver = clamp((t - 0.5) / (open_t - 0.5)) if t < open_t else 0.0
    chest(img, cx, by + 6 - 40 * abs(math.sin(t * 17)) * shiver ** 2, 340, op, math.sin(t * 46) * 10 * shiver ** 1.4, 1 + 0.07 * shiver)
    # Basile : il arrive en courant, s'arrête, puis saute de joie.
    arrive = 0.55
    sc = 0.74
    if t < arrive:
        walker(img, "depart", t * 3.0, -260 + 560 * (t / arrive), 1590, sc, "run")
    elif t < open_t:
        d2 = t - arrive
        walker(img, "depart", 0, 300 + 36 * out_cubic(d2 / 0.25), 1590, sc, "brake" if d2 < 0.32 else "stand", "p_depart_surpris")
        puff(img, 420, 1584, d2, seed=5)
    else:
        d2 = t - open_t
        walker(img, "depart", 0, 336, 1590, sc, "cheer", "p_depart_content", -150 * abs(math.sin(d2 * 7.5)) * clamp(1.3 - d2))
    if t > open_t:
        dt = t - open_t
        beam = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(beam).polygon([(cx - 120, by - 210), (cx + 120, by - 210), (cx + 300, -40), (cx - 420, -40)], fill=(255, 244, 180, int(150 * clamp(dt / 0.15))))
        img.alpha_composite(beam.filter(ImageFilter.GaussianBlur(26)))
        for k, key in enumerate(LOOT):
            d2 = dt - k * 0.035
            if d2 <= 0:
                continue
            a = math.radians(-96 + (k - 5.5) * 15)
            v = 1250 + 110 * (k % 3)
            x = cx + math.cos(a) * v * d2 * 0.8
            y = by - 220 + math.sin(a) * v * d2 + 900 * d2 * d2
            put(img, glow_im(WHITE), x, y, 0.5, 0, 0.6)
            put(img, item_im(key, 170), x, y, 0.4 + 0.9 * clamp(d2 / 0.3), (k - 5.5) * 30 * d2)
        confetti(img, t, open_t, 12, 90, (cx, by - 250), 1700, 1.2)
    dust(img, t, 22, 9)
    foreground(img, camx)
    img = punch(img, t, 0.06)
    if t < open_t:
        img = zoom(img, 1 + 0.32 * in_out((t - arrive) / (open_t - arrive)), 610, 1300)
    else:
        img = zoom(img, 1.32 - 0.32 * out_cubic((t - open_t) / 0.18), 610, 1300)
    pop_text(img, t, 0.9, "Un coffre ?!", 120, W / 2, 330, WHITE, rot=-3, until=open_t - 0.12)
    pop_text(img, t, open_t, "SAISON 1", 200, W / 2, 330, GOLD, rot=-4)
    pop_text(img, t, open_t + 0.25, "Nouveau : Mon Basile", 64, W / 2, 505, WHITE, chip=RED)
    img = shake(img, t, open_t, 30, 0.4)
    img = smear(img, clamp(1 - t / 0.1))
    flash(img, clamp((t - (4 * B - 0.2)) / 0.2) ** 2)
    return img


@functools.lru_cache(maxsize=None)
def gradient(c1, c2):
    a, b = np.array(rgb(c1), float), np.array(rgb(c2), float)
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.clip(np.hypot((xx - W * 0.5) / W, (yy - H * 0.5) / H) * 1.45, 0, 1)[..., None]
    return Image.fromarray(np.concatenate([a * (1 - d) + b * d, np.full((H, W, 1), 255.0)], axis=2).astype("uint8"), "RGBA")


TRIES = [("casquette", "Casquette"), ("cowboy", "Cow-boy"), ("pirate", "Pirate"), ("magicien", "Magicien"), ("astronaute", "Astronaute"),
         ("chef", "Toque"), ("viking", "Casque viking"), ("roi", "Couronne"), ("chat", "Oreilles de chat"), ("dragon", "Capuche dragon"), ("ninja", "Bandeau ninja")]
COLORS = [("#FF8E8A", "#C42B45"), ("#7CC0FF", "#2450C4"), ("#C9A4FF", "#6230CC"), ("#8DEB9A", "#1B9247"),
          ("#FFBE73", "#D45A12"), ("#FFE48A", "#D69200"), ("#74E8D9", "#0E8479"), ("#FFA6D6", "#C23486")]
TILES = ["acc_IceCrown", "top_35", "acc_NeonShades", "acc_Wizard", "top_41", "acc_DragonHood", "acc_Viking", "shoe_HighTops"]
RARITY = {"Common": "#8D99AE", "Rare": BLUE, "Epic": PURPLE, "Legendary": GOLD}
RARITY_OF = {it["key"].replace(".", "_"): it["rarity"] for it in CATALOGUE["items"]}
TRY = B / 2          # durée d'un essayage


@functools.lru_cache(maxsize=None)
def tile_im(key, size=170):
    """Une tuile d'objet : fond bleu nuit, bord de la couleur de sa rareté, vrai dessin de l'objet."""
    col = rgb(RARITY.get(RARITY_OF.get(key, "Rare"), BLUE))
    im = Image.new("RGBA", (size + 16, size + 28), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((8, 18, size + 8, size + 18), 40, fill=(20, 12, 50, 140))
    d.rounded_rectangle((8, 6, size + 8, size + 6), 40, fill=(43, 38, 122, 255), outline=col + (255,), width=8)
    ic = item_im(key, size - 40)
    im.alpha_composite(ic, (8 + (size - ic.width) // 2, 6 + (size - ic.height) // 2))
    return im


def scene_styles(t):
    """Les essayages : onze styles en rafale sur le même Basile, puis son nouveau look."""
    n = len(TRIES)
    if t < n * TRY:
        i = int(t / TRY)
        dt = t - i * TRY
        name, label = TRIES[i]
        c1, c2 = COLORS[i % len(COLORS)]
        img = gradient(c1, c2).copy()
        rays(img, W / 2, 940, t * 40 + i * 37, 2700, 0.2)
        sx, sy = squash(dt, 0.24, 0.26)
        side = -1 if i % 2 else 1
        actor(img, "m_" + name, 0, W / 2 + side * 70 * (1 - out_cubic(dt / 0.14)), 1560, 1.08, sx, sy)
        confetti(img, t, i * TRY, 100 + i, 22, (W / 2, 1000), 1500, 0.6)
        pop_text(img, t, i * TRY, label, 76, W / 2, 1670, WHITE, chip=NIGHT)
        pop_text(img, t, 0.0, "PLUS DE 200 OBJETS", 108, W / 2, 290, WHITE, rot=-3)
        flash(img, 0.7 * (1 - dt / 0.08) if dt < 0.08 else 0)
        img = punch(img, dt, 0.09, 0.16, W / 2, 900)
    else:
        dt = t - n * TRY
        img = gradient("#6C5BE6", "#1B1440").copy()
        rays(img, W / 2, 960, t * 22, 2700, 0.2)
        put(img, glow_im("#9E8BFF"), W / 2, 1000, 2.7, 0, 0.6)
        sx, sy = squash(dt, 0.22, 0.34)
        actor(img, "heros", min(39, int(dt * 15) + 3), W / 2, 1560, 1.06 + 0.05 * out_cubic(dt / 1.5), sx, sy)
        for k, key in enumerate(TILES):
            t0 = 0.06 + k * 0.06
            if dt > t0:
                side = -1 if k % 2 == 0 else 1
                put(img, tile_im(key), W / 2 + side * 400, 700 + (k // 2) * 210 + (60 if side > 0 else 0) + 9 * math.sin(t * 3 + k),
                    0.2 + 0.8 * out_back((dt - t0) / 0.2), side * (6 + 3 * math.sin(t * 2 + k)))
        confetti(img, t, n * TRY, 7, 110, (W / 2, 950), 1800, 1.4)
        pop_text(img, t, n * TRY, "TON BASILE, TON STYLE", 96, W / 2, 290, GOLD, rot=-3)
        pop_text(img, t, n * TRY + 0.2, "Coiffures · Chapeaux · Lunettes · Tenues", 44, W / 2, 410, WHITE, chip=NIGHT)
        flash(img, 1 - dt / 0.2 if dt < 0.2 else 0)
        img = punch(img, dt, 0.12, 0.25, W / 2, 900)
    if t < 0.3:
        flash(img, 1 - t / 0.3)
    return img


DEEP = -330     # position de la caméra au fond des bois
DUEL0 = 24      # temps de musique où le duel commence (les temps des poids et de la chute partent de là)
CROWD = [("chef", 60, 1345, 0.3), ("chevalier", 170, 1330, 0.3), ("astronaute", 430, 1320, 0.3), ("magicien", 540, 1310, 0.31), ("roi", 650, 1320, 0.3),
         ("chat", 910, 1330, 0.3), ("licorne", 1020, 1345, 0.3), ("dragon", 30, 1470, 0.36), ("cowboy", 540, 1420, 0.34), ("pirate", 1050, 1470, 0.36)]
FRONT = [("amie_debout", 90, 2230, 0.74), ("heros_debout", 330, 2330, 0.84), ("ami_debout", 580, 2260, 0.76), ("amie_debout", 800, 2340, 0.82), ("heros_debout", 1010, 2250, 0.74)]


@functools.lru_cache(maxsize=80)
def dim_im(name, scale):
    """Un spectateur dans l'ombre des arbres (assombri et bleui comme le décor)."""
    im = fig_s(name, 0, scale)
    out = ImageChops.multiply(im, Image.new("RGBA", im.size, (150, 170, 205, 255)))
    out.putalpha(im.getchannel("A"))
    return out


def crowd(img, t, excited=0.0, appear=1e9):
    """Les spectateurs autour du duel : ils sautillent, et sautent franchement quand excited vaut 1."""
    for k, (name, x, feet, sc) in enumerate(CROWD):
        a = clamp((appear - k * 0.03) / 0.2) if appear < 1e8 else 1.0
        if a <= 0:
            continue
        hop = (10 + 44 * excited) * sc * 3 * abs(math.sin(t * (5 + 4 * excited) + k * 1.7))
        im = dim_im(name + ("_fete" if excited > 0.5 or (int(t * 2 + k) % 3 == 0) else ""), sc)
        comp(img, im, x - im.width / 2, feet - im.height + FG * U * sc - hop + 60 * (1 - out_back(a, 1.2)), a)


def front_row(img, t, excited=0.0, rise=0.0):
    for k, (name, x, feet, sc) in enumerate(FRONT):
        back(img, name, 0, x, feet + rise - (8 + 40 * excited) * abs(math.sin(t * (5 + 4 * excited) + k * 2.1)), sc)


def scene_deep(t):
    """Plus loin : Basile, avec son nouveau look, marche dans les bois sombres. Il s'arrête : là-bas, un duel."""
    if t < 2 * B:
        sc, f = 0.66, 2.1
        camx = -700 + stride("walk", sc) * f * t
        img = forest(camx, "fond_", beams=0.0)
        shaft(img, 760 - camx * 0.1 - 60, 0.5, 140)
        dust(img, t, 26, 12)
        walker(img, "heros", f * t, 470, 1560, sc)
        foreground(img, camx, "fond_")
        img.alpha_composite(vignette_im(150))
        pop_text(img, t, 0.15, "Plus loin dans la forêt…", 64, W / 2, 300, WHITE, chip=NIGHT)
        img = smear(img, clamp(1 - t / 0.1) + clamp((t - (2 * B - 0.1)) / 0.1))
    elif t < 3 * B:                                           # gros plan : il a vu quelque chose
        dt = t - 2 * B
        img = blurred(DEEP, "fond_", "#0A1020", 60).copy()
        speed_lines(img, t, 0.0)
        walker(img, "heros", 0, 400 + 30 * out_cubic(dt / 0.2), 2740, 1.9, "brake" if dt < 0.3 else "stand", "p_heros_surpris")
        put(img, text_im("?!", 190, GOLD), 800, 620, 0.3 + 0.7 * out_back((dt - 0.08) / 0.2), -8) if dt > 0.08 else None
        img.alpha_composite(vignette_im(170))
        img = punch(img, dt, 0.14, 0.2, 540, 1000)
        img = smear(img, clamp(1 - dt / 0.08))
    else:                                                     # la caméra fonce vers les deux joueurs
        dt = t - 3 * B
        k = in_out(dt / 1.5)
        img = forest(DEEP, "fond_", 1 + 0.55 * k, beams=0.0)
        s = 0.17 + 0.29 * k
        dx = 255 * (0.45 + 0.55 * k)
        shaft(img, 540 - dx, 0.6 + 0.3 * k, 80 + 110 * k)
        shaft(img, 540 + dx, 0.6 + 0.3 * k, 80 + 110 * k)
        feet = 1260 + 270 * k
        td = (t - (DUEL0 - 20) * B)
        put_duel(img, duel_sprite("viking", td, s), 540 - dx, feet)
        put_duel(img, duel_sprite("ninja", td, s), 540 + dx, feet)
        dust(img, t, 26, 12)
        if k < 0.98:
            speed_lines(img, t, 0.35 * math.sin(math.pi * clamp(dt / 1.5)), 5)
        img.alpha_composite(vignette_im(170))
        pop_text(img, t, 3 * B + 0.9, "UN DUEL !", 190, W / 2, 330, GOLD, rot=-4)
        img = shake(img, t, 3 * B + 0.9, 22, 0.3)
        img = smear(img, clamp(1 - dt / 0.08))
    return img


@functools.lru_cache(maxsize=4)
def duel_bg(side, z):
    return forest(DEEP + side * 210, "fond_", z, beams=0.0)


def duel_close(t, who, other, side):
    """Champ-contrechamp : le joueur de face, la planche de l'adversaire (de dos, floue) au premier plan."""
    img = duel_bg(side, 1.9).copy()
    shaft(img, 540, 1.0, 250)
    put_duel(img, duel_sprite(who, t, 0.74), 540, 1600)
    dust(img, t, 22, 21 + side)
    fg = silhouette(duel_sprite(other, t, 0.9), 7)
    comp(img, fg, 540 - side * 250 - FEET[0] * 0.9, 2590 - FEET[1] * 0.9)
    img.alpha_composite(vignette_im(150))
    for tl, v, lx in DROPS[who]:
        img = shake(img, t, tl, 10 + v ** 0.5 * 3.5, 0.25)
    return img


def duel_face(t, who, side):
    """Très gros plan : le visage, les mains qui tiennent la planche, les poids juste au-dessus."""
    img = duel_bg(side, 1.9).filter(ImageFilter.GaussianBlur(6))
    shaft(img, 540, 1.0, 420)
    a, landed, falling = duel_state(who, t)
    a = clamp(a + side * 10 + 4 * math.sin(t * 9), -15, 15)
    im = duelist(who, int(round(a)), tuple(landed), tuple(falling))
    im = im.resize((int(DW * 1.55), int(DH * 1.55)), Image.BICUBIC)
    comp(img, im, 540 - FEET[0] * 1.55 + 14 * math.sin(t * 31), 2110 - FEET[1] * 1.55 + 10 * math.sin(t * 27))
    img.alpha_composite(vignette_im(190))
    return img


def scene_duel(t):
    """Le duel : des plans de plus en plus courts sur chacun, « VS » avec la foule autour, un 64 de trop, et la victoire."""
    cuts = [(0, "A"), (2 * B, "B"), (4 * B, "FA"), (5 * B, "FB"), (6 * B, "W"), (8 * B, "A"), (9 * B, "B"), (10 * B, "W")]
    start, kind = [c for c in cuts if t >= c[0] - 1e-6][-1]
    dt = t - start
    if kind == "A":
        img = duel_close(t, "viking", "ninja", 1)
        if start == 0:
            pop_text(img, t, 0.15, "Les poids tombent…", 80, W / 2, 300, WHITE, chip=NIGHT)
        img = punch(img, dt, 0.1, 0.18, 540, 1000)
    elif kind == "B":
        img = duel_close(t, "ninja", "viking", -1)
        if start == 2 * B:
            pop_text(img, t, start + 0.15, "…personne ne lâche.", 80, W / 2, 300, WHITE, chip=NIGHT)
        img = punch(img, dt, 0.1, 0.18, 540, 1000)
    elif kind in ("FA", "FB"):
        img = duel_face(t, "viking" if kind == "FA" else "ninja", 1 if kind == "FA" else -1)
        img = punch(img, dt, 0.16, 0.2, 540, 1000)
    else:
        z = 1.55
        img = forest(DEEP, "fond_", z, beams=0.0)
        shaft(img, 285, 0.9, 190)
        shaft(img, 795, 0.9, 190)
        feet, k = 1530, 0.46
        won = clamp((t - TIP) / 0.3)
        crowd(img, t, won, dt if start == 6 * B else 1e9)
        if t < TIP:
            put_duel(img, duel_sprite("viking", t, k), 285, feet)
            put_duel(img, duel_sprite("ninja", t, k), 795, feet)
        else:
            # La planche du viking part : elle tombe avec ses poids, il hausse les épaules ; le ninja a gagné.
            d2 = t - TIP
            sx, sy = squash(d2, 0.18, 0.3)
            actor(img, "viking_perdu", 0, 285, feet, k * 1.02, sx, sy)
            _, landed, _ = duel_state("viking", TIP)
            top = feet - k * (FEET[1] - PIVOT[1])
            pl, pp = plank_im()
            pim = pl.resize((int(pl.width * k), int(pl.height * k)), Image.BICUBIC)
            stamp(img, pim, 285 + 150 * min(d2, 0.6), min(top + 1500 * d2 * d2, feet - 12), (pp[0] * k, pp[1] * k), -16 - 164 * out_cubic(d2 / 0.6))
            for n, (v, lx) in enumerate(landed):
                w, wp = weight_im(v)
                wim = w.resize((max(1, int(w.width * k)), max(1, int(w.height * k))), Image.BICUBIC)
                fall = min(d2, 0.62 + 0.03 * n)
                gx = 285 + lx * U * k + (150 + 80 * (n % 3)) * fall * (1 if lx > -1 else -0.5)
                gy = min(top - 30 + 1700 * d2 * d2, feet - wim.height * 0.3 + 5 * (n % 3))
                stamp(img, wim, gx, gy, (wp[0] * k, wp[1] * k), -16 - (180 + 50 * n) * fall * (1 if lx > 0 else -1))
            sx, sy = squash(d2 - 0.1, 0.2, 0.32)
            actor(img, "ninja_fete", 0, 795, feet - 70 * abs(math.sin(d2 * 9)) * clamp(1.6 - d2), k * 1.02, sx, sy)
            confetti(img, t, TIP + 0.1, 31, 120, (795, 1000), 1600, 1.5)
            confetti(img, t, TIP + 0.7, 32, 90, (300, 900), 1500, 1.5)
        dust(img, t, 22, 30)
        front_row(img, t, won, 320 * (1 - out_cubic(dt / 0.3)) if start == 6 * B else 0)
        if start == 6 * B and dt < 0.5:
            walker(img, "heros", t * 3.0, -260 + 470 * (dt / 0.5), 2290, 0.86, "run")
        elif t < TIP:
            walker(img, "heros", 0, 210 + 24 * out_cubic((dt - 0.5) / 0.25) if start == 6 * B else 234, 2290, 0.86,
                   "brake" if start == 6 * B and dt < 0.8 else "stand", "p_heros_surpris")
        else:
            walker(img, "heros", 0, 234, 2290, 0.86, "cheer", "p_heros_content", -90 * abs(math.sin((t - TIP) * 8)))
        img.alpha_composite(vignette_im(150))
        if start == 6 * B:
            put(img, glow_im(WHITE), W / 2, 1000, 1.5, 0, 0.75 * clamp(1 - dt / 0.5) + 0.2)
            put(img, text_im("VS", 250, GOLD, True), W / 2, 1010, 1 + 2.2 * (1 - out_cubic(dt / 0.16)), -8 + 3 * math.sin(t * 3))
            pop_text(img, t, start + 0.3, "DUEL EN DIRECT", 124, W / 2, 300, WHITE, rot=-3)
            pop_text(img, t, start + 0.6, "Tout le monde regarde", 66, W / 2, 430, GOLD, rot=2)
            img = zoom(img, 1.25 - 0.25 * out_cubic(dt / 0.35), 540, 1150)
            img = shake(img, t, start, 30, 0.4)
        else:
            pop_text(img, t, TIP + 0.15, "VICTOIRE !", 180, W / 2, 320, GOLD, rot=-4)
            img = shake(img, t, TIP + 0.35, 24, 0.3)
            img = punch(img, dt, 0.1, 0.18, 540, 1100)
        for name in ("viking", "ninja"):
            for tl, v, lx in DROPS[name]:
                img = shake(img, t, tl, 5 + v ** 0.5 * 2, 0.2)
    flash(img, 0.8 * (1 - dt / 0.08) if dt < 0.08 else 0)
    return img


GANG = [("chef", 110, 1205, 0.36), ("chevalier", 292, 1200, 0.36), ("astronaute", 790, 1200, 0.36), ("magicien", 972, 1205, 0.36),
        ("roi", 92, 1345, 0.46), ("chat", 306, 1335, 0.46), ("licorne", 776, 1335, 0.46), ("dragon", 990, 1345, 0.46),
        ("cowboy", 232, 1470, 0.54), ("viking", 398, 1455, 0.52), ("ninja", 684, 1455, 0.52), ("pirate", 850, 1470, 0.54),
        ("amie", 130, 1590, 0.62), ("ami", 952, 1590, 0.62), ("heros", 540, 1610, 0.72)]
OWN = {"heros": "heros_fete", "amie": "amie_fete", "ami": "ami_fete"}


def scene_gang(t):
    """Toute la bande dans la clairière : chacun arrive d'un bond, puis tout le monde saute en rythme."""
    img = forest(250)
    rays(img, W / 2, 1000, t * 14, 2600, 0.1)
    dust(img, t, 26, 5)
    for k, (name, x, feet, sc) in enumerate(GANG):
        t0 = 0.03 + k * 0.045
        if t < t0:
            continue
        dt = t - t0
        sx, sy = squash(dt, 0.22, 0.34)
        beat = (t / B + (0.5 if k % 2 else 0)) % 1
        hop = 50 * sc * 4 * beat * (1 - beat) if t > B else 0
        party = t > B and (int(t / B) + k) % 2 == 0
        pose = OWN.get(name, name + "_fete" if party else name)
        if dt < 0.2:
            im = fig_s(pose, 0, sc)
            g = 0.5 + 0.5 * out_back(dt / 0.2, 1.3)
            im = im.resize((int(im.width * g), int(im.height * g)), Image.BICUBIC)
            comp(img, im, x - im.width / 2, feet - im.height + FG * U * sc * g)
        else:
            actor(img, pose, 0, x, feet - hop, sc, sx, sy)
    foreground(img, 250)
    for b in (0, 1.5, 3, 4.5):
        confetti(img, t, b * B + 0.05, 500 + int(b * 2), 80, (200 + (int(b * 2) * 290) % 700, 820), 1500, 1.4)
    pop_text(img, t, 0.3, "CRÉE TON BASILE", 128, W / 2, 290, GOLD, rot=-3)
    pop_text(img, t, 1.5 * B, "Défie tes amis en duel", 62, W / 2, 425, WHITE, chip=NIGHT)
    pop_text(img, t, 3 * B, "Passe de saison · 30 paliers", 60, W / 2, 1745, INK, chip=GOLD)
    flash(img, 1 - t / 0.25 if t < 0.25 else 0)
    return punch(img, t, 0.1, 0.25, 540, 1200)


LOGO_COLORS = [RED, GOLD, GREEN, BLUE, PURPLE, RED, GOLD]


def scene_end(t):
    """L'écran final : le logo lettre par lettre, la saison, les trois amis, « Disponible maintenant »."""
    img = blurred(250, "", NIGHT, 150).copy()
    rays(img, W / 2, 820, t * 10, 2800, 0.14)
    for i, ch in enumerate("BASCULE"):
        t0 = i * B / 4
        if t < t0:
            continue
        k = out_back((t - t0) / 0.24, 2.4)
        put(img, text_im(ch, 190, LOGO_COLORS[i], True), W / 2 + (i - 3) * 136, 330 + math.sin(i * 1.2) * 12 + 8 * math.sin(t * 2.2 + i),
            0.2 + 0.8 * k, math.sin(i * 0.6) * 6 + 2 + 2 * math.sin(t * 1.8 + i))
    pop_text(img, t, 2 * B, "SAISON 1", 96, W / 2, 545, INK, chip=GOLD)
    for k, (name, x, sc, t0) in enumerate((("amie_fete", 235, 0.6, 2.5 * B), ("ami_fete", 845, 0.6, 3 * B), ("heros_fete", 540, 0.74, 3.5 * B))):
        if t >= t0:
            sx, sy = squash(t - t0, 0.22, 0.34)
            actor(img, name, 0, x, 1350 + (0 if k < 2 else 40) - 60 * (1 - out_cubic((t - t0) / 0.2)), sc, sx, sy, clamp((t - t0) / 0.12))
    confetti(img, t, 3.5 * B, 9, 130, (W / 2, 900), 1900, 2.2)
    pop_text(img, t, 4 * B, "DISPONIBLE MAINTENANT", 82, W / 2, 1490, WHITE, rot=-2)
    pop_text(img, t, 4.5 * B, "Gratuit sur l'App Store", 58, W / 2, 1610, WHITE, chip=NIGHT)
    flash(img, 1 - t / 0.25 if t < 0.25 else 0)
    return img


SCENES = [(0, scene_walk), (6, scene_chest), (10, scene_styles), (18, scene_deep), (DUEL0, scene_duel), (38, scene_gang), (44, scene_end)]


def frame(t):
    start, fn = [s for s in SCENES if t >= s[0] * BEAT - 1e-6][-1]
    return fn(t - start * BEAT).convert("RGB")


# ---------------------------------------------------------------------------------------------------- Son
SR = 44100


@functools.lru_cache(maxsize=None)
def wav(name):
    with wave.open(os.path.join(SRC, "son", name + ".wav")) as w:
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768
        rate = w.getframerate()
    if rate != SR:
        n = int(len(data) * SR / rate)
        data = np.interp(np.arange(n) * rate / SR, np.arange(len(data)), data).astype(np.float32)
    return data


def bird(rnd):
    """Un petit chant d'oiseau : deux à quatre notes qui glissent."""
    out = []
    for _ in range(rnd.randint(2, 4)):
        n = int(SR * rnd.uniform(0.05, 0.1))
        f0, f1 = rnd.uniform(2600, 4200), rnd.uniform(2600, 4600)
        x = np.arange(n) / n
        out.append(np.sin(2 * np.pi * np.cumsum(f0 + (f1 - f0) * x) / SR) * np.sin(np.pi * x) ** 2)
        out.append(np.zeros(int(SR * rnd.uniform(0.03, 0.08))))
    return np.concatenate(out).astype(np.float32)


def whoosh(dur=0.28):
    """Souffle court pour les raccords : du bruit qui monte et redescend."""
    n = int(SR * dur)
    x = np.arange(n) / n
    noise = np.random.RandomState(7).randn(n).astype(np.float32)
    k = np.ones(40) / 40
    return (np.convolve(noise, k, "same") * np.sin(np.pi * x) ** 2 * 2.2).astype(np.float32)


def soundtrack(path):
    n = int(DURATION * SR)
    mix = np.zeros(n + 2 * SR, np.float32)
    tt = np.arange(n) / SR
    S = lambda b: b * BEAT
    mix[:n] += np.resize(wav("musique_douce"), n) * (0.5 + 0.16 * np.clip((tt - S(10)) / 0.3, 0, 1))
    # La couche tendue monte dans les bois sombres, tient pendant le duel, et lâche à la victoire.
    env = np.clip((tt - S(18)) / 2.0, 0, 1) * np.clip((S(DUEL0) + TIP + 0.4 - tt) / 0.4, 0, 1)
    mix[:n] += np.resize(wav("musique_tendue"), n) * 0.66 * env
    amb = 0.14 * np.clip(1 - (tt - S(9)) / 1, 0, 1) + 0.18 * np.clip((tt - S(18)) / 1, 0, 1) * np.clip((S(38) - tt) / 1, 0, 1)
    mix[:n] += np.resize(wav("vent"), n) * amb

    def hit(t, name, vol=1.0):
        s = (wav(name) if isinstance(name, str) else name) * vol
        i = int(t * SR)
        if 0 <= i < len(mix):
            mix[i:i + len(s)] += s[:len(mix) - i]

    rnd = random.Random(3)
    for t0 in (0.2, 0.9, 1.7, 2.4, 3.1, 4.4):
        hit(t0, bird(rnd), 0.09)
    for k in range(13):                                       # les pas (deux par cycle de marche)
        hit(0.1 + k * 0.238, "clic", 0.12)
    for b in (2, 4, 6, 18, 20, 21):                           # raccords filés
        hit(S(b) - 0.12, whoosh(), 0.5)
    hit(S(4) + 0.5, "choc8", 0.6)
    hit(S(4) + 0.55, "carillon2", 0.5)
    for k in range(4):
        hit(S(6) + k * 0.12, "clic", 0.2)
    hit(S(6) + 0.55, "choc8", 0.6)
    for k in range(9):
        hit(S(6) + 0.7 + k * 0.125, "clic", 0.16 + 0.06 * k)
    hit(S(9), "achat", 1.0)
    hit(S(9), "choc64", 0.9)
    for k in range(6):
        hit(S(9) + 0.06 + k * 0.07, f"carillon{1 + k}", 0.45)
    pops = (2, 4, 8, 16, 32, 64, 128)
    for i in range(len(TRIES)):
        hit(S(10) + i * TRY, "porte", 0.8)
        hit(S(10) + i * TRY, f"pop{pops[i % 7]}", 0.6)
    hit(S(10) + len(TRIES) * TRY, "achat", 1.0)
    for k in range(8):
        hit(S(10) + len(TRIES) * TRY + 0.06 + k * 0.06, f"carillon{1 + k % 6}", 0.4)
    for k in range(5):
        hit(S(18) + 0.1 + k * 0.238, "clic", 0.12)
    hit(S(20) + 0.05, "choc8", 0.7)
    hit(S(21) + 0.9, "choc64", 1.0)
    for name in ("viking", "ninja"):
        for tl, v, lx in DROPS[name]:
            t0 = S(DUEL0) + tl
            if t0 > S(21):
                far = 0.4 if t0 < S(DUEL0) else 1.0
                hit(t0, "choc64" if v >= 16 else "choc8", (0.6 + 0.07 * v ** 0.5) * far)
                hit(t0, f"pop{v}", 0.5 * far)
    for b in (2, 4, 5, 8, 9):                                 # coups secs sur les changements de plan du duel
        hit(S(DUEL0 + b), "clic", 0.5)
    hit(S(DUEL0 + 6), "choc64", 1.0)
    hit(S(DUEL0 + 6), "leve", 0.7)
    hit(S(DUEL0) + TIP, "ouf", 0.9)
    hit(S(DUEL0) + TIP + 0.35, "choc64", 1.0)
    hit(S(DUEL0) + TIP + 0.15, "achat", 0.9)
    for k in range(6):
        hit(S(DUEL0) + TIP + 0.2 + k * 0.08, f"carillon{1 + k}", 0.4)
    for k, _ in enumerate(GANG):
        hit(S(38) + 0.03 + k * 0.045, f"pop{pops[k % 7]}", 0.45)
    for i, b in enumerate((0, 1.5, 3, 4.5)):
        hit(S(38 + b) + 0.05, f"carillon{1 + i}", 0.6)
    for i, v in enumerate(pops):
        hit(S(44) + i * BEAT / 4, f"pop{v}", 0.8)
    hit(S(46), "carillon6", 0.8)
    hit(S(47.5), "achat", 1.0)
    mix = mix[:n]
    mix *= np.clip(tt / 0.3, 0, 1) * np.clip((DURATION - tt) / 1.3, 0, 1)
    mix = np.tanh(mix / max(1e-6, np.abs(mix).max()) * 1.6) / math.tanh(1.6) * 0.93
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((mix * 32767).astype("<i2").tobytes())


# ---------------------------------------------------------------------------------------------------- Rendu
def render_range(args):
    first, last, folder = args
    for i in range(first, last):
        frame(i / FPS).save(os.path.join(folder, f"f_{i:05d}.jpg"), quality=94, subsampling=0)
    return last - first


if __name__ == "__main__":
    build_decor()
    if MODE == "planche":
        times = [float(x) for x in TIMES.split(",")]
        k = 0.34
        tw, th = int(W * k), int(H * k)
        cols = min(8, len(times))
        sheet = Image.new("RGB", (cols * tw, ((len(times) + cols - 1) // cols) * th), (20, 16, 40))
        for i, t in enumerate(times):
            sheet.paste(frame(t).resize((tw, th), Image.BICUBIC), ((i % cols) * tw, (i // cols) * th))
        sheet.save(OUT, quality=88)
        print(OUT, sheet.size)
    elif MODE == "image":
        frame(float(TIMES)).save(OUT, quality=92)
    else:
        import multiprocessing
        folder = os.path.join(SRC, "images")
        os.makedirs(folder, exist_ok=True)
        total = int(DURATION * FPS)
        chunk = 30
        jobs = [(a, min(total, a + chunk), folder) for a in range(0, total, chunk)]
        done = 0
        with multiprocessing.Pool(4) as pool:
            for n in pool.imap_unordered(render_range, jobs):
                done += n
                if done % 150 < chunk:
                    print(f"{done}/{total} images", flush=True)
        audio = os.path.join(SRC, "bande_son.wav")
        soundtrack(audio)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(folder, "f_%05d.jpg"), "-i", audio,
                        "-c:v", "libx264", "-preset", "slow", "-crf", "17", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k",
                        "-movflags", "+faststart", "-shortest", OUT], check=True)
        print(OUT, f"{os.path.getsize(OUT) / 1e6:.1f} Mo")
