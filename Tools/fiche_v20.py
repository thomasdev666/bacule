"""
Images de la fiche des stores pour la 2.0 (docs/STORE.md), faites avec de vrais écrans du jeu
(docs/store/ecrans, pris dans Unity par le pilote d'essais, action « grand ») et les dessins du jeu :
- captures App Store : 1290 × 2796 (docs/store/captures) ;
- captures Google Play : 1080 × 1920, car Google refuse plus de deux fois plus haut que large (docs/store/play/captures) ;
- bannière Google Play 1024 × 500, icône 512, en-têtes et image de recherche App Store, événement « Duel ».
PNG sans transparence.

  python3 Tools/fiche_v20.py Exports/art docs/store [captures|bannieres]
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ART, OUT = sys.argv[1], sys.argv[2]
WHAT = sys.argv[3] if len(sys.argv) > 3 else ""
sys.argv = [sys.argv[0], ART, OUT, "rien"]
sys.path.insert(0, HERE)
import icone_v20 as ic  # noqa: E402
import scene_preview as sp  # noqa: E402

SCREENS = os.path.join(OUT, "ecrans")
PACK = os.path.join(HERE, "..", "Assets/Bascule/Resources/ArtPack")
SKY, SEA = (120, 226, 226), (18, 124, 186)          # le turquoise de l'icône
LETTERS = ["Primary", "Accent", "Play", "Secondary", "Purple", "Primary", "Accent"]


def save(img, *path):
    f = os.path.join(OUT, *path)
    os.makedirs(os.path.dirname(f), exist_ok=True)
    img.convert("RGB").save(f)
    print("/".join(path), img.size)


def backdrop(w, h, top, bottom, cx, cy, rays=0.22):
    """Dégradé vertical et rayons qui partent de (cx, cy)."""
    g = Image.new("RGBA", (1, h))
    g.putdata([tuple(int(top[k] + (bottom[k] - top[k]) * y / h) for k in range(3)) + (255,) for y in range(h)])
    img = g.resize((w, h))
    side = int(max(w, h) * 2.2)
    r = sp.load("ui/rays.png").resize((side, side), Image.LANCZOS)
    lay = Image.new("RGBA", (side, side), (255, 255, 255, 0))
    lay.putalpha(r.getchannel("A").point(lambda a: int(a * rays)))
    img.alpha_composite(lay.crop((side // 2 - cx, side // 2 - cy, side // 2 - cx + w, side // 2 - cy + h)))
    return img


def logo(img, cx, cy, step):
    """BASCULE en lettres de couleur qui se balancent, comme à l'accueil."""
    size = step * 1.42
    bw, bh = int(size * 1.35), int(size * 1.5)
    for i, ch in enumerate("BASCULE"):
        lay = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
        sp.title(lay, ch, (0, 0, bw, bh), size, color=sp.rgb(sp.COL[LETTERS[i]]), titre=False)
        lay = lay.rotate(math.sin(i * 0.6) * 6 + 2, resample=Image.BICUBIC)
        img.alpha_composite(lay, (int(cx + (i - 3) * step - bw / 2), int(cy - bh / 2 + math.sin(i * 1.2) * step * 0.09)))


def fit(text, width, size):
    """Taille de titre qui tient dans la largeur (contour compris)."""
    while sp.font(size).getlength(text) > width and size > 20:
        size -= 2
    return size


def phone(img, name, cx, y, sw, tilt=0.0):
    """L'écran du jeu dans un cadre blanc à coins ronds ; ce qui dépasse en bas de l'image est coupé."""
    s = Image.open(os.path.join(SCREENS, name + ".png")).convert("RGBA")
    s = s.resize((sw, int(s.height * sw / s.width)), Image.LANCZOS)
    pad, rad, m = int(sw * 0.018), int(sw * 0.075), int(sw * 0.12)
    card = Image.new("RGBA", (s.width + 2 * (pad + m), s.height + 2 * (pad + m)), (0, 0, 0, 0))
    box = (m, m, card.width - m, card.height - m)
    ImageDraw.Draw(card).rounded_rectangle((box[0], box[1] + m // 4, box[2], box[3] + m // 4), rad + pad, fill=(16, 20, 60, 150))
    card = card.filter(ImageFilter.GaussianBlur(m * 0.28))
    ImageDraw.Draw(card).rounded_rectangle(box, rad + pad, fill=(255, 255, 255, 255))
    mask = Image.new("L", s.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, s.width - 1, s.height - 1), rad, fill=255)
    card.paste(s, (m + pad, m + pad), mask)
    if tilt:
        card = card.rotate(tilt, resample=Image.BICUBIC)
    x0, y0 = int(cx - card.width / 2), int(y - m)
    vis = card.crop((max(0, -x0), 0, min(card.width, img.width - x0), min(card.height, img.height - y0)))
    img.alpha_composite(vis, (max(0, x0), y0))


def sticker(img, sprite, cx, cy, w, rot=0):
    k = w / sprite.width
    im = sprite.resize((int(w), int(sprite.height * k)), Image.LANCZOS)
    if rot:
        im = im.rotate(rot, Image.BICUBIC, expand=True)
    big = Image.new("RGBA", (im.width + 80, im.height + 80), (0, 0, 0, 0))
    sh = Image.new("RGBA", im.size, (16, 20, 60, 0))
    sh.putalpha(im.getchannel("A").point(lambda a: int(a * 0.4)))
    big.alpha_composite(sh, (40, 52))
    big = big.filter(ImageFilter.GaussianBlur(12))
    big.alpha_composite(im, (40, 40))
    x, y = int(cx - big.width / 2), int(cy - big.height / 2)
    c = big.crop((max(0, -x), max(0, -y), min(big.width, img.width - x), min(big.height, img.height - y)))
    img.alpha_composite(c, (max(0, x), max(0, y)))


def hero_sprite(i):
    return Image.open(os.path.join(PACK, f"season_hero{i}.png")).convert("RGBA")


# (fichier, écran, titre, sous-titre, couleur du haut, couleur du bas)
SLIDES = [
    ("2_mon_basile", "basile", "CRÉE TON BASILE", "Plus de 290 pièces à combiner", (140, 92, 246), (70, 40, 160)),
    ("3_duel", "duel", "DUEL EN DIRECT", "Mêmes poids, en 1 contre 1", (255, 104, 104), (190, 40, 84)),
    ("4_fusion", "montgolfiere", "FUSIONNE LES POIDS", "1 + 1 = 2… jusqu'au 128 !", (62, 214, 178), (16, 130, 130)),
    ("5_saison", "saison", "PASSE DE SAISON", "30 paliers de cadeaux à gagner", (92, 130, 255), (44, 52, 170)),
    ("6_cadeau", "cadeau", "UN CADEAU PAR JOUR", "Pièces, coffres et tenues", (255, 190, 64), (232, 110, 30)),
    ("7_roue", "roue", "LA ROUE DE LA CHANCE", "Un tour gratuit chaque jour", (106, 212, 96), (28, 138, 76)),
]


def first(w, h, apple):
    """La première image, celle qu'on voit dans la recherche : logo, vraie partie, personnages de la saison."""
    u = w / 1290
    img = backdrop(w, h, SKY, SEA, w // 2, int(h * 0.45), 0.35)
    ly = int((230 if apple else 175) * u)
    logo(img, w / 2, ly, 168 * u)
    py = ly + int(185 * u)
    sp.pill(img, (w / 2 - 520 * u, py, w / 2 + 520 * u, py + 122 * u), color=(255, 255, 255, 255))
    sp.title(img, "Pose les poids, tiens bon !", (w / 2 - 500 * u, py, w / 2 + 500 * u, py + 114 * u), 72 * u, color=sp.rgb(sp.COL["Ink"]), outline=False)
    phone(img, "partie", w / 2, py + int(190 * u), int((960 if apple else 850) * u), tilt=-2.5)
    foot = h - int(150 * u)
    size = (560 if apple else 480) * u
    sticker(img, hero_sprite(0), 215 * u, foot - size * 0.42, size, 4)
    sticker(img, hero_sprite(2), w - 215 * u, foot - size * 0.42, size, -4)
    sticker(img, ic.numbered(64), 115 * u, h * 0.42, 220 * u, 12)
    sticker(img, ic.numbered(16), w - 115 * u, h * 0.52, 190 * u, -10)
    sp.pill(img, (w / 2 - 590 * u, foot, w / 2 + 590 * u, foot + 118 * u), color=sp.rgb(sp.COL["Accent"]) + (255,))
    sp.title(img, "NOUVEAU : LA SAISON 1", (w / 2 - 570 * u, foot, w / 2 + 570 * u, foot + 112 * u), 68 * u)
    return img


def slide(w, h, apple, shot, t1, t2, top, bottom):
    u = w / 1290
    img = backdrop(w, h, top, bottom, w // 2, int(300 * u))
    y1, y2 = ((150, 350) if apple else (70, 250))
    sp.title(img, t1, (0, y1 * u, w, (y1 + 180) * u), fit(t1, w * 0.86, int(128 * u)))
    sp.title(img, t2, (0, y2 * u, w, (y2 + 120) * u), fit(t2, w * 0.86, int(70 * u)), color=(255, 250, 235))
    sw = int((1040 if apple else 900) * u)
    phone(img, shot, w / 2, int((520 if apple else 395) * u), sw)
    return img


def captures():
    for w, h, apple, folder in ((1290, 2796, True, ("captures",)), (1080, 1920, False, ("play", "captures"))):
        save(first(w, h, apple), *folder, "1_partie.png")
        for f, shot, t1, t2, a, b in SLIDES:
            save(slide(w, h, apple, shot, t1, t2, a, b), *folder, f + ".png")


def official():
    """Le Basile de l'icône, planche et poids compris, sans son fond."""
    return ic.icon(ic.load("basile/icone_normal.png"), spec=[(-0.5, (8, 178), (2, 132)), (0.52, (32, 220))], lift=0, by=800, clear=True)


def rounded(img, box, color):
    ImageDraw.Draw(img).rounded_rectangle(box, (box[3] - box[1]) / 2, fill=color)


def banner(w, h, name, basile, reach=0.5):
    """Logo à gauche, le Basile de l'icône à droite, posé sur le bord du bas ; reach : place prise par le logo."""
    img = backdrop(w, h, SKY, SEA, int(w * 0.74), int(h * 0.6), 0.35)
    s = int(h * 1.06)
    b = basile.resize((s, s), Image.LANCZOS)
    img.alpha_composite(b.crop((0, 0, s, min(s, h))), (int(w * 0.74 - s / 2), h - s) if h >= s else (int(w * 0.74 - s / 2), 0))
    step = w * reach / 7.4
    lx = w * 0.045 + step * 3.6
    logo(img, lx, h * 0.40, step)
    hh = step * 0.86
    rounded(img, (lx - step * 3.1, h * 0.62, lx + step * 3.1, h * 0.62 + hh), (255, 255, 255, 255))
    sp.title(img, "Garde l'équilibre !", (lx - step * 3, h * 0.62, lx + step * 3, h * 0.62 + hh * 0.94), step * 0.52, color=sp.rgb(sp.COL["Ink"]), outline=False)
    save(img, *name)


def season_banner(w, h, name, cx, hero, step, lx, ly, scale=1.0):
    """Tout au milieu : sur iPhone, Apple coupe les côtés de l'en-tête (il reste environ 2480 px sur 3840) et le haut passe sous l'encoche.
    Saison 1 : le Basile de l'icône entre deux personnages de la saison, logo et bandeau « Saison 1 ».
    cx : milieu du groupe ; hero : taille des personnages ; (lx, ly) : milieu du logo ; step : taille d'une lettre."""
    img = backdrop(w, h, SKY, SEA, int(cx), int(h * 0.6), 0.35)
    for i, side in ((0, -1), (2, 1)):
        sticker(img, hero_sprite(i), cx + side * hero * 0.62, h - hero * 0.44, hero, -4 * side)
    b = official()
    s = int(hero * 1.28 * scale)
    b = b.resize((s, s), Image.LANCZOS)
    img.alpha_composite(b, (int(cx - s / 2), h - s))
    logo(img, lx, ly, step)
    y, hh = ly + step * 1.0, step * 0.86
    rounded(img, (lx - step * 3.1, y, lx + step * 3.1, y + hh), sp.rgb(sp.COL["Accent"]) + (255,))
    sp.title(img, "NOUVEAU : LA SAISON 1", (lx - step * 3, y, lx + step * 3, y + hh * 0.94), step * 0.46)
    save(img, *name)


def duel_event(w, h):
    """Deux Basile face à face, rouge contre bleu. Sans texte : Apple écrit le sien par-dessus, en bas."""
    red, blue = sp.rgb(sp.COL["Primary"]), sp.rgb(sp.COL["Secondary"])
    img = Image.new("RGBA", (w, h), red + (255,))
    lean = int(h * 0.12)
    ImageDraw.Draw(img).polygon([(w // 2 + lean, 0), (w, 0), (w, h), (w // 2 - lean, h)], fill=blue + (255,))
    side = int(max(w, h) * 1.6)
    r = sp.load("ui/rays.png").resize((side, side), Image.LANCZOS)
    r.putalpha(r.getchannel("A").point(lambda a: int(a * 0.25)))
    img.alpha_composite(r.crop(((side - w) // 2, (side - h) // 2, (side - w) // 2 + w, (side - h) // 2 + h)))
    tall = h > w  # en hauteur : l'un en haut à gauche, l'autre plus bas à droite, en plus grand
    cy, size = int(h * (0.40 if tall else 0.42)), int(w * 0.72 if tall else min(w * 0.50, h * 0.74))
    off = int(h * 0.15) if tall else 0
    sticker(img, hero_sprite(1), w * (0.31 if tall else 0.25), cy - off, size, 4)
    sticker(img, hero_sprite(0), w * (0.69 if tall else 0.75), cy + off, size, -4)
    rr = int(size * (0.13 if tall else 0.17))
    ImageDraw.Draw(img).ellipse((w // 2 - rr, cy - rr, w // 2 + rr, cy + rr), fill=sp.rgb(sp.COL["Ink"]) + (255,), outline=(255, 255, 255, 255), width=max(6, rr // 9))
    sp.title(img, "VS", (w // 2 - rr, cy - rr, w // 2 + rr, cy + rr), rr * 0.9, color=sp.rgb(sp.COL["Accent"]))
    return img


def banners():
    b = official()
    banner(1024, 500, ("play", "image_presentation_1024x500.png"), b)
    season_banner(3840, 1646, ("entete", "entete_3840x1646.png"), 1920, 860, 172, 1920, 420)
    season_banner(5244, 2950, ("entete", "entete_5244x2950.png"), 2622, 1540, 300, 2622, 760)
    season_banner(3840, 2560, ("entete", "recherche_3840x2560.png"), 1920, 1347, 333, 1920, 313)
    icon = Image.open(os.path.join(HERE, "..", "Assets/Bascule/Icone/icone_1024.png"))
    save(icon.resize((512, 512), Image.LANCZOS), "play", "icone_512.png")
    save(duel_event(1920, 1080), "evenements", "duel_carte_1920x1080.png")
    save(duel_event(1080, 1920), "evenements", "duel_detail_1080x1920.png")


if WHAT != "bannieres":
    captures()
if WHAT != "captures":
    banners()
