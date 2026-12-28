"""Maquette (28/12/2026) : bilan des duels gagnés / perdus, façon échecs. Rien n'est encore dans le jeu.
  python3 Tools/maquettes_da/bilan_duels.py Exports/art <sortie.png>"""
import os, sys
sortie = sys.argv[2]
sys.argv[2] = "docs/apercu"
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import screens_preview_v15 as v15
from PIL import Image, ImageDraw
sp, at, child, W, H = v15.sp, v15.at, v15.child, v15.W, v15.H
VERT, GRIS, ROUGE = "#5BE07A", "#B9C3DA", "#FF7A7F"
VERT_F, GRIS_F, ROUGE_F = "#1F9A45", "#7A8399", "#D93B45"

def suite(img, parts, cx, cy, size, outline=True, align="m"):
    """Morceaux de couleurs différentes sur une même ligne ; cx = centre (m) ou bord gauche (l)."""
    f = lambda t: sp.ImageFont.truetype(POLICE, size).getlength(t) if POLICE else len(t) * size * .56
    ws = [f(t) for t, _ in parts]
    x = cx - sum(ws) / 2 if align == "m" else cx
    for (t, col), w in zip(parts, ws):
        sp.title(img, t, (x, cy - size, x + w + size, cy + size), size, color=sp.rgb(col), align="lm", outline=outline)
        x += w

def bilan(v, d, clair=False, n=None):
    a, g, b = (VERT_F, GRIS_F, ROUGE_F) if clair else (VERT, GRIS, ROUGE)
    p = [(f"{v} V", a), ("  ·  ", g)]
    if n is not None: p += [(f"{n} N", g), ("  ·  ", g)]
    return p + [(f"{d} D", b)]

import glob
POLICE = None
for cand in glob.glob("Assets/Bascule/**/*.ttf", recursive=True):
    if "Fredoka" not in cand: POLICE = cand
POLICE = POLICE or (glob.glob("Assets/Bascule/**/*.ttf", recursive=True) or [None])[0]
if POLICE:
    from PIL import ImageFont; sp.ImageFont = ImageFont

def profil():
    vrai = v15.at
    v15.at = lambda ax, ay, x, y, w, h, *r: vrai(ax, ay, x, y, w, h + (290 if w == 940 else 0), *r)
    s = v15.player_profile(); v15.at = vrai
    img = s.img; cb = at(.5, .52, 0, 0, 940, 852 + 190 + 160 + 290)
    pb = child(cb, .5, 1, 0, -965, 864, 270)
    sp.card(img, pb, tint=sp.hexc("#3B2A73") if hasattr(sp, "hexc") else v15.hexc("#3B2A73"))
    sp.title(img, "Duels", child(pb, 0, 1, 40, -44, 300, 60, 0, .5), 42, align="lm")
    sp.title(img, "57 % de victoires", child(pb, 1, 1, -40, -44, 460, 60, 1, .5), 34, color=sp.rgb("#FFE9A8"), align="rm")
    for x, nb, mot, col in ((-270, "24", "Gagnés", VERT), (0, "3", "Nuls", GRIS), (270, "15", "Perdus", ROUGE)):
        sp.title(img, nb, child(pb, .5, 1, x, -112, 240, 84), 74, color=sp.rgb(col))
        sp.title(img, mot, child(pb, .5, 1, x, -170, 240, 40), 30, color=sp.rgb("#D8E9FF"), outline=False)
    l, t, r, b = child(pb, .5, 0, 0, 54, 784, 26)
    m = Image.new("L", img.size, 0); ImageDraw.Draw(m).rounded_rectangle((l, t, r, b), 13, fill=255)
    bar = Image.new("RGBA", img.size); d = ImageDraw.Draw(bar)
    x1, x2 = l + (r - l) * 24 / 42, l + (r - l) * 27 / 42
    d.rectangle((l, t, x1 - 2, b), fill=VERT); d.rectangle((x1 + 2, t, x2 - 2, b), fill=GRIS); d.rectangle((x2 + 2, t, r, b), fill=ROUGE)
    img.paste(bar, (0, 0), Image.composite(m, Image.new("L", img.size, 0), bar.getchannel("A")))
    return img

def ligue():
    B = {"MegaPanda42": (61, 18), "Léa": (18, 21), "TurboBasile": (40, 33), "SuperBasile": (25, 15), "Pingouin": (24, 15)}
    vraie, titre = v15.league_row, sp.title
    def rangee(img, box, d, rank, name, pts, head, me=False):
        def t(im, text, b, size, **k):
            if text == name: b = (b[0], b[1] - 26, b[2], b[3] - 26)
            titre(im, text, b, size, **k)
        sp.title = t; vraie(img, box, d, rank, name, pts, head, me); sp.title = titre
        suite(img, bilan(*B[name], clair=True), box[0] + 300, (box[1] + box[3]) / 2 + 30, 34, outline=False, align="l")
    v15.league_row = rangee; s = v15.league_screen(); v15.league_row = vraie
    return s.img

def resultat():
    titre = sp.title; res = {"6 420": (25, 15), "5 980": (18, 22)}
    def t(im, text, b, size, **k):
        if text in res: suite(im, bilan(*res[text]), (b[0] + b[2]) / 2, (b[1] + b[3]) / 2 + 2, 54); return
        if text.startswith("Tenu"): text = {"Tenu 2:14": "6 420 pts · 2:14", "Tenu 2:11": "5 980 pts · 2:11"}[text]
        titre(im, text, b, size, **k)
    sp.title = t; s = v15.duel_result_ranked(); sp.title = titre
    img = s.img; cb = at(.5, 1, 0, -430, 1000, 560, .5, 1)
    p = child(cb, .5, 1, 0, -302, 190, 92); sp.pill(img, p, color=(26, 20, 51, 235))
    sp.title(img, "3 - 1", p, 54, color=sp.rgb("#FFC93C"))
    sp.title(img, "Entre vous", child(cb, .5, 1, 0, -238, 220, 40), 28, color=sp.rgb("#FFE9A8"))
    return img

def depart():
    img = Image.open("docs/apercu/duel_direct_depart_1_7.png").convert("RGBA"); d = ImageDraw.Draw(img)
    fond = img.getpixel((20, 424))
    for x0, x1, nom, col, (v, p) in ((0, 424, "LÉA", "#FF7A7F", (18, 21)), (656, W, "TOI", "#8CC8FF", (24, 15))):
        d.rectangle((x0, 388, x1, 456), fill=fond)
        suite(img, [(nom + "  ", col)] + bilan(v, p), (x0 + x1) / 2 + (-8 if x0 == 0 else 8), 422, 38)
    return img

ims = [("Avant le duel", depart()), ("Fin du duel", resultat()), ("Profil d'un joueur", profil()), ("Classement de la ligue", ligue())]
o = Image.new("RGBA", (4 * W + 5 * 40, H + 200), (24, 22, 40, 255))
for i, (n, im) in enumerate(ims):
    x = 40 + i * (W + 40); o.paste(im.convert("RGB"), (x, 150)); sp.title(o, n, (x, 20, x + W, 140), 72)
o.convert("RGB").resize((o.width // 2, o.height // 2), Image.LANCZOS).save(sortie)
print("police", POLICE)
