"""
Bande-annonce de la saison 1 : un petit film dans la forêt (vidéo verticale 1080 × 1920, 40 s, 30 images/s), fait avec
les vrais dessins et les vrais sons du jeu. Montage calé sur la musique du jeu (96 battements par minute : un temps =
0,625 s).

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art            (poids, planche, coffre)
  dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile     (objets de Mon Basile)
  dotnet run --project Tools/Trailer/Export -c Release -- <travail> Tools/Trailer/tenues.txt 180
  python3 Tools/Trailer/bande_annonce.py Exports/art <travail> <sortie.mp4>
  python3 Tools/Trailer/bande_annonce.py Exports/art <travail> <planche.jpg> planche 1.0,6.5,9.0   (images de contrôle)

L'histoire (en temps de musique) : 0 la balade · 8 le coffre, vu de dos · 16 les nouveaux styles · 24 au fond des bois ·
32 le duel · 46 toute la bande · 56 l'écran final. La forêt est dessinée ici (build_decor), le reste vient du jeu.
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
DURATION = 64 * BEAT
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
# la scène « au fond des bois » commence 5 s avant.
DROPS = {
    "viking": [(-4.0, 4, -2.6), (-2.8, 16, -1.45), (-1.6, 8, 0.5), (0.6, 2, -0.4), (1.3, 4, 1.45), (6.55, 64, 2.72)],
    "ninja": [(-9, 4, 1.6), (-9, 2, -2.2), (2.5, 8, -1.2), (3.15, 16, 0.3), (5.2, 4, 2.5)],
}
FALL = 0.5          # durée de la chute d'un poids avant qu'il se pose
TIP = 7.5           # la planche du viking part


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
        if name == "viking" and t > 6.55:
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


# ---------------------------------------------------------------------------------------------------- Scènes
TRIO = [("amie", 330, 1475, 0.56, 0.3), ("depart", 560, 1545, 0.66, 0.0), ("ami", 800, 1505, 0.6, 0.55)]


def scene_walk(t):
    """La balade : trois amis marchent dans la forêt. La caméra les suit, puis ils s'arrêtent : une lueur, là-bas."""
    stop = 4.0
    camx = -420 + 165 * (min(t, stop) + 0.25 * out_cubic((t - stop) / 0.5))
    img = forest(camx)
    glow = clamp((t - 3.2) / 1.2)
    if glow > 0:
        put(img, glow_im(), 1010, 1330, 2.2 + 0.2 * math.sin(t * 7), 0, 0.8 * glow)
    dust(img, t)
    for k, (name, x, feet, sc, ph) in enumerate(sorted(TRIO, key=lambda a: a[2])):
        x += 40 * out_cubic(t / 4)
        if t < stop + k * 0.08:
            actor(img, name + "_marche", walk_frame(t, ph), x, feet, sc)
        else:
            dt = t - stop - k * 0.08
            sx, sy = squash(dt, 0.14, 0.32)
            actor(img, name, 0, x, feet - 26 * math.sin(clamp(dt / 0.28) * math.pi), sc, sx, sy)
    if t > stop + 0.1:
        put(img, text_im("!", 150, GOLD), 610, 770, 0.3 + 0.7 * out_back((t - stop - 0.1) / 0.22), 8)
    foreground(img, camx)
    pop_text(img, t, 0.5, "Quelque part dans la forêt…", 62, W / 2, 300, WHITE, until=3.6, chip=NIGHT)
    if t < 0.5:
        flash(img, 1 - t / 0.5, (10, 8, 30))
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
    S = 2
    im = Image.new("RGBA", (w * S, int(w * 0.62) * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    h = im.height
    d.rounded_rectangle((w * 0.1 * S, h * 0.22, w * 0.9 * S, h - 6), w * 0.08 * S, fill=rgb(PAL["trunk"]), outline=LINE, width=6 * S)
    d.rectangle((w * 0.62 * S, h * 0.3, w * 0.87 * S, h - 14), fill=rgb(PAL["trunk_dark"]))
    d.ellipse((w * 0.04 * S, 4, w * 0.96 * S, h * 0.5), fill=rgb("#E9C48E"), outline=LINE, width=6 * S)
    d.ellipse((w * 0.26 * S, h * 0.13, w * 0.74 * S, h * 0.37), outline=rgb("#CDA06A"), width=4 * S)
    return im.resize((w, int(w * 0.62)), Image.LANCZOS)


LOOT = ["acc_IceCrown", "acc_NeonShades", "top_41", "acc_Wizard", "acc_Viking", "top_35", "acc_DragonHood", "shoe_HighTops", "acc_Pirate", "hair_Afro"]


@functools.lru_cache(maxsize=None)
def item_im(key, size):
    path = os.path.join(ART, "basile", "items", key + ".png")
    if not os.path.exists(path):
        path = os.path.join(ART, "basile", "items", "acc_Viking.png")
    return Image.open(path).convert("RGBA").resize((size, size), Image.LANCZOS)


def scene_chest(t):
    """Le coffre : on est derrière les trois amis. Il tremble, s'ouvre, les objets jaillissent."""
    camx = 250
    open_t = 6 * BEAT
    img = forest(camx, beams=0.7)
    cx, by = 540, 1330
    grow = clamp(t / open_t)
    op = out_back((t - open_t) / 0.3, 1.2) if t > open_t else 0.0
    put(img, glow_im(), cx, by - 110, 1.6 + 1.4 * grow + 2.2 * op + 0.12 * math.sin(t * 8), 0, 0.5 + 0.5 * grow)
    rays(img, cx, by - 120, t * 30, 1700 + int(900 * op), 0.16 + 0.3 * op, "#FFF0B0")
    st = stump_im(330)
    comp(img, st, cx - st.width / 2, by - 26)
    shiver = clamp((t - 1.6) / (open_t - 1.6)) if t < open_t else 0.0
    hop = 34 * abs(math.sin(t * 15)) * shiver ** 2
    chest(img, cx, by + 6 - hop, 300, op, math.sin(t * 44) * 9 * shiver ** 1.5, 1 + 0.06 * shiver)
    if t > open_t:
        dt = t - open_t
        beam = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(beam).polygon([(cx - 110, by - 190), (cx + 110, by - 190), (cx + 330, -40), (cx - 330, -40)], fill=(255, 244, 180, int(150 * clamp(dt / 0.2))))
        img.alpha_composite(beam.filter(ImageFilter.GaussianBlur(26)))
        for k, key in enumerate(LOOT):
            d2 = dt - k * 0.05
            if d2 <= 0:
                continue
            a = math.radians(-90 + (k - 4.5) * 19)
            v = 900 + 90 * (k % 3)
            x = cx + math.cos(a) * v * d2 * 0.75
            y = by - 200 + math.sin(a) * v * d2 + 760 * d2 * d2
            put(img, glow_im(WHITE), x, y, 0.42, 0, 0.6)
            put(img, item_im(key, 150), x, y, 0.4 + 0.9 * clamp(d2 / 0.4), (k - 4.5) * 22 * d2)
    dust(img, t, 26, 9)
    # Les trois amis, de dos : ils approchent, puis sautent quand le coffre s'ouvre.
    rise = 260 * (1 - out_cubic(t / 0.9))
    bob = lambda ph: 10 * abs(math.sin(t * 6 + ph)) * clamp(1 - t / 0.9)
    jump = 46 * abs(math.sin((t - open_t) * 9)) * clamp(1 - (t - open_t) / 0.9) if t > open_t else 0
    back(img, "amie", 0, 175, 2330 + rise + bob(0) - jump * 0.7, 1.0)
    back(img, "ami", 0, 915, 2350 + rise + bob(2) - jump * 0.8, 1.0)
    back(img, "depart_bras" if t > open_t else "depart", 0, 540, 2590 + rise + bob(1) - jump, 1.16)
    pop_text(img, t, 2 * BEAT, "Un coffre ?!", 110, W / 2, 330, WHITE, rot=-3, until=open_t - 0.15)
    pop_text(img, t, open_t, "SAISON 1", 190, W / 2, 330, GOLD, rot=-4)
    pop_text(img, t, open_t + 0.3, "Nouveau : Mon Basile", 64, W / 2, 500, WHITE, chip=RED)
    img = shake(img, t, open_t, 24, 0.35)
    flash(img, clamp((t - (8 * BEAT - 0.3)) / 0.3) ** 2)
    return img


@functools.lru_cache(maxsize=None)
def blurred(camx, mood, color, a):
    img = forest(camx, mood).filter(ImageFilter.GaussianBlur(9))
    img.alpha_composite(Image.new("RGBA", (W, H), rgb(color) + (a,)))
    return img


STYLES = [("heros", "Couronne de glace", "#6C7BFF"), ("amie_style", "Lunettes 3D", "#FF8A5C"), ("ami_style", "Corne de licorne", "#FF7EC0")]
TILES = ["acc_IceCrown", "top_35", "acc_NeonShades", "acc_Wizard", "top_41", "acc_DragonHood", "acc_Viking", "shoe_HighTops"]
RARITY = {"Common": "#8D99AE", "Rare": BLUE, "Epic": PURPLE, "Legendary": GOLD}
RARITY_OF = {it["key"].replace(".", "_"): it["rarity"] for it in CATALOGUE["items"]}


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
    """Les nouveaux styles : un plan sur chacun des trois amis, puis tous ensemble avec les objets autour."""
    solo = 2 * BEAT
    if t < 3 * solo:
        i = int(t / solo)
        dt = t - i * solo
        name, label, col = STYLES[i]
        img = blurred(250 - i * 300, "", col, 70).copy()
        rays(img, W / 2, 960, t * 24 + i * 40, 2700, 0.22)
        put(img, glow_im(WHITE), W / 2, 1000, 2.4, 0, 0.55)
        sx, sy = squash(dt, 0.2, 0.32)
        actor(img, name, min(39, int(dt * 15) + 4), W / 2, 1570, 1.06, sx, sy)
        confetti(img, t, i * solo, 200 + i, 36, (W / 2, 1000), 1400, 0.9)
        pop_text(img, t, i * solo + 0.05, label, 70, W / 2, 1660, WHITE, chip=NIGHT)
        pop_text(img, t, 0.0, "CHANGE DE STYLE", 124, W / 2, 300, GOLD, rot=-3)
        flash(img, 1 - dt / 0.16 if dt < 0.16 else 0)
    else:
        dt = t - 3 * solo
        img = forest(250)
        rays(img, W / 2, 1000, t * 18, 2600, 0.14)
        dust(img, t, 26, 3)
        for k, (name, x, feet, sc) in enumerate((("amie_fete", 215, 1500, 0.6), ("ami_fete", 865, 1500, 0.6), ("heros_fete", 540, 1580, 0.72))):
            sx, sy = squash(dt - k * 0.06, 0.2, 0.32)
            actor(img, name, 0, x, feet - 30 * abs(math.sin((dt - k * 0.06) * 10)) * clamp(1 - dt / 0.8), sc, sx, sy)
        for k, key in enumerate(TILES):
            t0 = 0.08 + k * 0.07
            if dt > t0:
                side = -1 if k % 2 == 0 else 1
                put(img, tile_im(key), W / 2 + side * (150 + 250 * ((k // 2) % 2)), 640 + (k // 2) * 95 + (40 if side > 0 else 0) + 8 * math.sin(t * 3 + k),
                    0.2 + 0.8 * out_back((dt - t0) / 0.22), side * 6)
        foreground(img, 250)
        confetti(img, t, 3 * solo, 77, 90, (W / 2, 900), 1700, 1.3)
        pop_text(img, t, 3 * solo, "PLUS DE 200 OBJETS", 106, W / 2, 300, GOLD, rot=-3)
        pop_text(img, t, 3 * solo + 0.25, "Coiffures · Chapeaux · Lunettes · Tenues", 44, W / 2, 425, WHITE, chip=NIGHT)
        flash(img, 1 - dt / 0.16 if dt < 0.16 else 0)
    if t < 0.35:
        flash(img, 1 - t / 0.35)
    return img


DEEP = -330     # position de la caméra au fond des bois


def scene_deep(t):
    """Au fond des bois : au loin, dans un rayon de lumière, quelqu'un tient une planche. La caméra avance."""
    k = in_out((t - 0.5) / 4.2)
    img = forest(DEEP, "fond_", 1 + 0.9 * k, beams=0.0)
    shaft(img, 540, 0.7 + 0.3 * k, 150 + 90 * k)
    put_duel(img, duel_sprite("viking", t - 5, 0.2 + 0.42 * k), 540, 1250 + 300 * k)
    dust(img, t, 30, 12)
    foreground(img, DEEP, "fond_", 1 - k)
    for name, x, feet, s in (("amie_debout", 180, 2260, 0.92), ("ami_debout", 905, 2280, 0.92), ("heros_debout", 540, 2470, 1.05)):
        back(img, name, 0, x + (x - 540) * 0.9 * k, feet + 900 * k, s + 0.5 * k)
    img.alpha_composite(vignette_im(170))
    pop_text(img, t, BEAT, "Au fond des bois…", 84, W / 2, 300, WHITE, until=4 * BEAT, chip=NIGHT)
    pop_text(img, t, 5 * BEAT, "…quelqu'un s'entraîne.", 78, W / 2, 300, WHITE, chip=NIGHT)
    for tl, v, lx in DROPS["viking"]:
        img = shake(img, t - 5, tl, 6 + 10 * k, 0.22)
    if t < 0.4:
        flash(img, 1 - t / 0.4, (10, 8, 30))
    return img


def duel_close(t, who, other, side):
    """Champ-contrechamp : le joueur de face, la planche de l'adversaire (de dos, floue) au premier plan."""
    img = forest(DEEP + side * 210, "fond_", 1.9, beams=0.0)
    shaft(img, 540, 1.0, 250)
    put_duel(img, duel_sprite(who, t, 0.74), 540, 1600)
    dust(img, t, 26, 21 + side)
    fg = silhouette(duel_sprite(other, t, 0.9), 7)
    comp(img, fg, 540 - side * 250 - FEET[0] * 0.9, 2590 - FEET[1] * 0.9)
    img.alpha_composite(vignette_im(150))
    for tl, v, lx in DROPS[who]:
        img = shake(img, t, tl, 8 + v ** 0.5 * 3, 0.25)
    return img


def scene_duel(t):
    """Le duel : un plan sur chacun, puis les deux face à face ; le viking reçoit un 64 et sa planche part."""
    cuts = [(0, "A"), (3 * BEAT, "B"), (6 * BEAT, "W"), (10 * BEAT, "A"), (11 * BEAT, "B"), (12 * BEAT, "W")]
    start, kind = [c for c in cuts if t >= c[0] - 1e-6][-1]
    dt = t - start
    if kind == "A":
        img = duel_close(t, "viking", "ninja", 1)
        if start == 0:
            pop_text(img, t, 0.25, "Les poids tombent…", 78, W / 2, 300, WHITE, chip=NIGHT)
    elif kind == "B":
        img = duel_close(t, "ninja", "viking", -1)
        if start == 3 * BEAT:
            pop_text(img, t, start + 0.2, "…et en face, un adversaire.", 70, W / 2, 300, WHITE, chip=NIGHT)
    else:
        img = forest(DEEP, "fond_", 1.55, beams=0.0)
        shaft(img, 285, 0.9, 190)
        shaft(img, 795, 0.9, 190)
        feet, k = 1530, 0.46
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
            actor(img, "ninja_fete", 0, 795, feet - 60 * abs(math.sin(d2 * 9)) * clamp(1.2 - d2), k * 1.02, sx, sy)
            confetti(img, t, TIP + 0.1, 31, 110, (795, 1000), 1500, 1.4)
        dust(img, t, 26, 30)
        for name, x, f2, s in (("amie_debout", 150, 2290, 0.8), ("ami_debout", 935, 2300, 0.8), ("heros_debout", 540, 2420, 0.9)):
            back(img, name, 0, x, f2 - (34 * abs(math.sin(t * 9 + x)) if t > TIP else 8 * abs(math.sin(t * 5 + x))), s)
        img.alpha_composite(vignette_im(150))
        if start == 6 * BEAT:
            put(img, glow_im(WHITE), W / 2, 1000, 1.5, 0, 0.75 * clamp(1 - dt / 0.5) + 0.2)
            put(img, text_im("VS", 250, GOLD, True), W / 2, 1000, 1 + 2.2 * (1 - out_cubic(dt / 0.16)), -8 + 3 * math.sin(t * 3))
            pop_text(img, t, 7 * BEAT, "DUEL EN DIRECT", 124, W / 2, 300, WHITE, rot=-3)
            pop_text(img, t, 8 * BEAT, "Défie tes amis", 74, W / 2, 430, GOLD, rot=2)
            img = shake(img, t, start, 30, 0.4)
        else:
            pop_text(img, t, TIP + 0.15, "VICTOIRE !", 170, W / 2, 320, GOLD, rot=-4)
            img = shake(img, t, TIP + 0.35, 22, 0.3)
        for name in ("viking", "ninja"):
            for tl, v, lx in DROPS[name]:
                img = shake(img, t, tl, 5 + v ** 0.5 * 2, 0.2)
    flash(img, 0.75 * (1 - dt / 0.1) if dt < 0.1 else 0)
    return img


GANG = [("chef", 110, 1205, 0.36), ("chevalier", 292, 1200, 0.36), ("astronaute", 790, 1200, 0.36), ("magicien", 972, 1205, 0.36),
        ("roi", 92, 1345, 0.46), ("chat", 306, 1335, 0.46), ("licorne", 776, 1335, 0.46), ("dragon", 990, 1345, 0.46),
        ("cowboy", 232, 1470, 0.54), ("viking", 398, 1455, 0.52), ("ninja", 684, 1455, 0.52), ("pirate", 850, 1470, 0.54),
        ("amie", 130, 1590, 0.62), ("ami", 952, 1590, 0.62), ("heros", 540, 1610, 0.72)]
OWN = {"heros": "heros_fete", "amie": "amie_fete", "ami": "ami_fete"}


def scene_gang(t):
    """Toute la bande dans la clairière : chacun arrive d'un bond, puis tout le monde saute en rythme."""
    img = forest(250)
    rays(img, W / 2, 1000, t * 12, 2600, 0.1)
    dust(img, t, 30, 5)
    for k, (name, x, feet, sc) in enumerate(GANG):
        t0 = 0.05 + k * 0.07
        if t < t0:
            continue
        dt = t - t0
        sx, sy = squash(dt, 0.22, 0.34)
        beat = (t / BEAT + (0.5 if k % 2 else 0)) % 1
        hop = 46 * sc * 4 * beat * (1 - beat) if t > 2 * BEAT else 0
        party = t > 2 * BEAT and (int(t / (2 * BEAT)) + k) % 2 == 0
        pose = OWN.get(name, name + "_fete" if party else name)
        if dt < 0.24:
            im = fig_s(pose, 0, sc)
            g = 0.5 + 0.5 * out_back(dt / 0.24, 1.3)
            im = im.resize((int(im.width * g), int(im.height * g)), Image.BICUBIC)
            comp(img, im, x - im.width / 2, feet - im.height + FG * U * sc * g)
        else:
            actor(img, pose, 0, x, feet - hop, sc, sx, sy)
    foreground(img, 250)
    for b in (0, 2, 4, 6, 8):
        confetti(img, t, b * BEAT + 0.05, 500 + b, 80, (200 + (b * 290) % 700, 820), 1500, 1.5)
    pop_text(img, t, BEAT, "CRÉE TON BASILE", 128, W / 2, 290, GOLD, rot=-3)
    pop_text(img, t, 3 * BEAT, "Plus de 200 objets · des emotes · des duels", 42, W / 2, 420, WHITE, chip=NIGHT)
    pop_text(img, t, 6 * BEAT, "Passe de saison · 30 paliers", 60, W / 2, 1745, INK, chip=GOLD)
    flash(img, 1 - t / 0.3 if t < 0.3 else 0)
    return img


LOGO_COLORS = [RED, GOLD, GREEN, BLUE, PURPLE, RED, GOLD]


def scene_end(t):
    """L'écran final : le logo lettre par lettre, la saison, les trois amis, « Disponible maintenant »."""
    img = blurred(250, "", NIGHT, 150).copy()
    rays(img, W / 2, 820, t * 10, 2800, 0.14)
    for i, ch in enumerate("BASCULE"):
        t0 = i * BEAT / 2
        if t < t0:
            continue
        k = out_back((t - t0) / 0.28, 2.4)
        put(img, text_im(ch, 190, LOGO_COLORS[i], True), W / 2 + (i - 3) * 136, 330 + math.sin(i * 1.2) * 12 + 8 * math.sin(t * 2.2 + i),
            0.2 + 0.8 * k, math.sin(i * 0.6) * 6 + 2 + 2 * math.sin(t * 1.8 + i))
    pop_text(img, t, 4 * BEAT, "SAISON 1", 96, W / 2, 545, INK, chip=GOLD)
    for k, (name, x, sc, t0) in enumerate((("amie_fete", 235, 0.6, 4.5 * BEAT), ("ami_fete", 845, 0.6, 5 * BEAT), ("heros_fete", 540, 0.74, 5.5 * BEAT))):
        if t >= t0:
            sx, sy = squash(t - t0, 0.22, 0.34)
            actor(img, name, 0, x, 1350 + (0 if k < 2 else 40) - 60 * (1 - out_cubic((t - t0) / 0.2)), sc, sx, sy, clamp((t - t0) / 0.12))
    confetti(img, t, 5.5 * BEAT, 9, 130, (W / 2, 900), 1900, 2.2)
    pop_text(img, t, 6 * BEAT, "DISPONIBLE MAINTENANT", 82, W / 2, 1490, WHITE, rot=-2)
    pop_text(img, t, 6.5 * BEAT, "Gratuit sur l'App Store", 58, W / 2, 1610, WHITE, chip=NIGHT)
    flash(img, 1 - t / 0.25 if t < 0.25 else 0)
    return img


SCENES = [(0, scene_walk), (8, scene_chest), (16, scene_styles), (24, scene_deep), (32, scene_duel), (46, scene_gang), (56, scene_end)]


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


def soundtrack(path):
    n = int(DURATION * SR)
    mix = np.zeros(n + 2 * SR, np.float32)
    tt = np.arange(n) / SR
    S = lambda b: b * BEAT
    mix[:n] += np.resize(wav("musique_douce"), n) * (0.42 + 0.2 * np.clip((tt - S(16)) / 0.3, 0, 1))
    # La couche tendue monte au fond des bois, tient pendant le duel, et lâche à la victoire.
    env = np.clip((tt - S(24)) / 3.0, 0, 1) * np.clip((S(32) + TIP + 0.4 - tt) / 0.4, 0, 1)
    mix[:n] += np.resize(wav("musique_tendue"), n) * 0.62 * env
    amb = 0.16 * np.clip(1 - (tt - S(14)) / 2, 0, 1) + 0.2 * np.clip((tt - S(24)) / 1, 0, 1) * np.clip((S(46) - tt) / 1, 0, 1)
    mix[:n] += np.resize(wav("vent"), n) * amb

    def hit(t, name, vol=1.0):
        s = (wav(name) if isinstance(name, str) else name) * vol
        i = int(t * SR)
        if 0 <= i < len(mix):
            mix[i:i + len(s)] += s[:len(mix) - i]

    rnd = random.Random(3)
    for t0 in (0.3, 1.1, 2.0, 2.6, 3.5, 5.4, 6.3, 7.2):
        hit(t0, bird(rnd), 0.1)
    for k in range(12):                                   # les pas
        hit(0.15 + k * 0.333, "clic", 0.1)
    hit(4.1, "carillon2", 0.5)
    hit(S(8) + 0.2, "ouvre", 0.5)
    for k in range(12):
        hit(S(8) + 1.6 + k * 0.17, "clic", 0.16 + 0.05 * k)
    hit(S(14), "achat", 1.0)
    hit(S(14), "choc64", 0.8)
    for k in range(6):
        hit(S(14) + 0.1 + k * 0.09, f"carillon{1 + k}", 0.45)
    for i in range(3):
        hit(S(16) + i * 2 * BEAT, "porte", 0.9)
        hit(S(16) + i * 2 * BEAT, f"pop{(8, 16, 32)[i]}", 0.7)
    hit(S(22), "achat", 0.9)
    for k in range(8):
        hit(S(22) + 0.08 + k * 0.07, f"carillon{1 + k % 6}", 0.4)
    for name in ("viking", "ninja"):
        for tl, v, lx in DROPS[name]:
            t0 = S(32) + tl
            if t0 > S(24) and (name == "viking" or tl > 0):
                far = 0.45 if t0 < S(32) else 1.0
                hit(t0, "choc64" if v >= 16 else "choc8", (0.6 + 0.07 * v ** 0.5) * far)
                hit(t0, f"pop{v}", 0.5 * far)
    hit(S(38), "choc64", 1.0)
    hit(S(38), "leve", 0.7)
    hit(S(32) + TIP, "ouf", 0.9)
    hit(S(32) + TIP + 0.35, "choc64", 1.0)
    hit(S(32) + TIP + 0.15, "achat", 0.9)
    for k, _ in enumerate(GANG):
        hit(S(46) + 0.05 + k * 0.07, f"pop{(2, 4, 8, 16, 32, 64, 128)[k % 7]}", 0.45)
    for b in (0, 2, 4, 6, 8):
        hit(S(46 + b) + 0.05, f"carillon{1 + b // 2}", 0.6)
    for i, v in enumerate((2, 4, 8, 16, 32, 64, 128)):
        hit(S(56) + i * BEAT / 2, f"pop{v}", 0.8)
    hit(S(60), "carillon6", 0.8)
    hit(S(61.5), "achat", 1.0)
    mix = mix[:n]
    mix *= np.clip(tt / 0.4, 0, 1) * np.clip((DURATION - tt) / 1.3, 0, 1)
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
