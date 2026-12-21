"""
Direction graphique « premium » (proposition, rien dans le jeu) : prépare les images des maquettes.
Les personnages sont ceux du jeu (têtes et tenues composées par Tools/maquettes_perso/Rendu), assemblés par corps.py
avec le corps proposé : plus naturel et d'un seul tenant (aucune articulation visible). Les objets sont montrés seuls : un haut sans tête, un pantalon sans chaussures,
un accessoire sans visage.

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art
  dotnet run --project Tools/maquettes_perso/Rendu -c Release -- Exports/art
  python3 Tools/maquettes_da/scenes.py          (demande numpy et scipy : pip install numpy scipy)
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, "Exports/art")
OUT = os.path.join(ROOT, "Exports/maquettes_da/img")
os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.join(ROOT, "Tools"))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402
import corps  # noqa: E402

# Cadre commun des personnages : 3,4 unités de chaque côté, du sol - 0,25 à sol + 5,7 (680 × 595 px, pieds à y = 570).
DEMI, HAUT, BAS = 3.4, 5.7, -0.25


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print(name, im.size)


def cadre(im, demi=DEMI, haut=HAUT, bas=BAS):
    l, t = sp.to_px(-demi, sp.GROUND_Y + haut)
    r, b = sp.to_px(demi, sp.GROUND_Y + bas)
    return im.crop((int(l), int(t), int(r), int(b)))


def perso(head, body, nat=True, **kw):
    """nat : le corps proposé, d'un seul tenant (corps.perso_uni) ; sinon le corps du jeu, pièce par pièce."""
    if nat:
        return cadre(corps.image(head, body, uni=True, crop=False, **kw))
    return cadre(corps.image(head, body, nat=False, crop=False, **kw))


def rogne(im, marge=6):
    l, t, r, b = im.getbbox()
    return im.crop((max(0, l - marge), max(0, t - marge), min(im.width, r + marge), min(im.height, b + marge)))


def vetement(top):
    """Le haut seul : buste et manches sans tête ni mains. La peau est retirée en comparant deux dessins du même haut
    sur deux peaux différentes : ce qui change est de la peau, ce qui ne change pas est du tissu."""
    a, b = (corps.image("nu", f"haut_{top}{suf}", nat=True, crop=False, pose="vetement", montre={"haut", "bras"}, mains=False, ombre=False)
            for suf in ("", "_cle"))
    d = ImageChops.difference(a.convert("RGB"), b.convert("RGB")).convert("L").point(lambda v: 255 if v > 5 else 0)
    peau = d.filter(ImageFilter.MaxFilter(3))
    alpha = ImageChops.multiply(a.split()[3], ImageChops.invert(peau))
    # Petites miettes de contour laissées autour de la peau : on ne garde que ce qui touche du tissu.
    tissu = alpha.point(lambda v: 255 if v > 200 else 0).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(9))
    alpha = ImageChops.multiply(alpha, tissu)
    # Un haut à manches courtes laisse des miettes aux poignets (bracelets) : on ne garde que le plus gros morceau.
    lab, n = ndimage.label(np.asarray(alpha) > 40)
    if n > 1:
        tailles = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
        garde = Image.fromarray(((lab == 1 + int(np.argmax(tailles))) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(5))
        alpha = ImageChops.multiply(alpha, garde)
    out = a.copy()
    out.putalpha(alpha)
    return rogne(out)


def pantalon(body="moi"):
    """Le bas seul : hanches et jambes, sans chaussures."""
    return rogne(corps.image("nu", body, nat=True, crop=False, pose="bas", montre={"jambes", "bas"}, ombre=False))


def accessoire(nom):
    """L'accessoire seul : différence entre la tête chauve avec et sans lui."""
    out = Image.new("RGBA", (384, 384), (0, 0, 0, 0))
    for calque in ("back", "front"):
        a, b = sp.load(f"layers/nu_{nom}_{calque}.png"), sp.load(f"layers/nu_{calque}.png")
        d = ImageChops.difference(a, b).convert("RGB").convert("L").point(lambda v: 255 if v > 8 else 0)
        da = ImageChops.difference(a.split()[3], b.split()[3]).point(lambda v: 255 if v > 8 else 0)
        m = ImageChops.lighter(d, da).filter(ImageFilter.MaxFilter(3))
        piece = a.copy()
        piece.putalpha(ImageChops.multiply(a.split()[3], m))
        out.alpha_composite(piece)
    return rogne(out)


def logo():
    """Le logo du jeu actuel (Screens.cs, recopié de scene_preview.home_screen) : 7 lettres de couleur qui flottent."""
    k = 2
    out = Image.new("RGBA", (920 * k, 300 * k), (0, 0, 0, 0))
    for i, (ch, col) in enumerate(zip("BASCULE", ["Primary", "Accent", "Play", "Secondary", "Purple", "Primary", "Accent"])):
        layer = Image.new("RGBA", (200 * k, 240 * k), (0, 0, 0, 0))
        sp.title(layer, ch, (0, 0, 200 * k, 240 * k), 156 * k, color=sp.rgb(sp.COL[col]))
        layer = layer.rotate(math.sin(i * 0.6) * 5 + 2, resample=Image.BICUBIC)
        out.alpha_composite(layer, (int((460 + (i - 3) * 118 - 100) * k), int((30 - math.sin(i * 1.2) * 10) * k)))
    return rogne(out)


def roue():
    """La roue de la chance en icône : la roue du jeu, avec son moyeu doré, ses ampoules, ses lots et sa flèche."""
    k = 720
    im = Image.new("RGBA", (k, k + 40), (0, 0, 0, 0))
    im.alpha_composite(sp.load("ui/wheel.png"), (0, 40))
    cx, cy = k / 2, 40 + k / 2
    d = ImageDraw.Draw(im)
    for i in range(8):           # un lot par part : pièce, étoile, cadeau, couronne
        a = math.radians(i * 45 + 22.5)
        ic = sp.load(f"ui/icon_{('Coin', 'Star', 'Gift', 'Crown')[i % 4]}.png").resize((118, 118), Image.LANCZOS)
        ic = ic.rotate(-math.degrees(a) - 90 + 180, resample=Image.BICUBIC)
        ombre = Image.new("RGBA", ic.size, (20, 16, 74, 0)); ombre.putalpha(ic.split()[3].point(lambda v: int(v * 0.45)))
        x, y = cx + math.cos(a) * 205, cy + math.sin(a) * 205
        im.alpha_composite(ombre, (int(x - 59), int(y - 53)))
        im.alpha_composite(ic, (int(x - 59), int(y - 59)))
    for i in range(16):          # ampoules sur la jante
        a = math.radians(i * 22.5 + 11.25)
        x, y = cx + math.cos(a) * 332, cy + math.sin(a) * 332
        d.ellipse((x - 17, y - 17, x + 17, y + 17), fill=(20, 16, 74))
        d.ellipse((x - 12, y - 12, x + 12, y + 12), fill=(255, 250, 214) if i % 2 == 0 else (255, 214, 84))
        d.ellipse((x - 7, y - 9, x - 1, y - 3), fill=(255, 255, 255))
    for r, col in ((96, (20, 16, 74)), (86, (255, 181, 31)), (70, (255, 233, 130)), (52, (255, 196, 33))):   # moyeu
        d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=col)
    st = sp.load("ui/icon_Star.png").resize((84, 84), Image.LANCZOS)
    im.alpha_composite(st, (int(cx - 42), int(cy - 44)))
    # flèche rouge, en haut
    d.polygon([(cx - 78, 6), (cx + 78, 6), (cx, 150)], fill=(20, 16, 74))
    d.polygon([(cx - 56, 18), (cx + 56, 18), (cx, 122)], fill=(244, 69, 63))
    d.polygon([(cx - 56, 18), (cx + 56, 18), (cx + 36, 44), (cx - 36, 44)], fill=(255, 154, 138))
    return im


EMOTES = (("victoire", "Grin"), ("droit", "Happy"), ("hanche", "Grin"), ("coucou", "Grin"), ("muscles", "Effort"),
          ("reflexion", "Calm"), ("croises", "Smirk"), ("bof", "Tongue"))


def emotes():
    """Les emotes de Basile : le cadre 680 × 595 (pour l'écran), et une vignette carrée au même cadrage pour toutes."""
    ims = {}
    for pose, expr in EMOTES:
        ims[pose] = perso("moi", "moi", pose=pose, expr=expr)
        save(ims[pose], "emote_" + pose)
    x0, y0, x1, y1 = ims["droit"].getbbox()
    for im in ims.values():
        a, b, c, d = im.getbbox()
        x0, y0, x1, y1 = min(x0, a), min(y0, b), max(x1, c), max(y1, d)
    cote = max(x1 - x0, y1 - y0) + 16
    cx = (x0 + x1) // 2
    for pose, im in ims.items():
        v = Image.new("RGBA", (cote, cote), (0, 0, 0, 0))
        v.alpha_composite(im.crop((cx - cote // 2, y1 + 8 - cote, cx - cote // 2 + cote, y1 + 8)))
        save(v, "vignette_" + pose)


if __name__ == "__main__":
    # Le monde du jeu (fond de l'accueil).
    save(sp.world(0).img.convert("RGB"), "monde")
    # Mon Basile : avec la planche (accueil), fier (boutique), et son emote de base « Victoire » (récompense, éditeur, fin de partie).
    save(perso("moi", "moi", planche=True, angle=-3.0), "moi_planche")
    save(perso("acc_Viking", "moi", pose="victoire", expr="Grin"), "victoire_viking")
    save(perso(61, "dore", pose="fier", expr="Grin"), "dore_fier")
    # En partie : la planche chargée (mêmes poids que l'aperçu du jeu), Basile tendu ; et l'adversaire du duel.
    PILE = [(4, -2.45, ()), (2, -1.55, ()), (8, -0.55, ()), (16, 1.05, ()), (2, 1.05, (16,)), (1, 2.55, ())]
    save(cadre(corps.image("moi", "moi", uni=True, crop=False, planche=True, angle=-12.0, expr="Tense", poids=PILE), 3.6, 6.9), "partie_moi")
    save(cadre(corps.image("v2", "basile", uni=True, crop=False, planche=True, angle=8.0, expr="Effort",
                           poids=[(2, -2.2, ()), (8, -0.9, ()), (4, 0.6, ()), (16, 2.0, ())]), 3.6, 6.9), "partie_lea")
    save(perso("moi", "moi", pose="victoire", expr="Grin"), "fin_moi")
    emotes()
    for v in (2, 8, 16, 64):
        w = sp.Canvas(Image.new("RGBA", (sp.W, sp.H), (0, 0, 0, 0)))
        sp.weight(w, v, 0, sp.GROUND_Y + 2)
        save(rogne(w.img), f"poids_{v}")
    # Les objets seuls.
    for t in ("Tank", "TShirt", "Sweater", "Hoodie", "Jersey", "Shirt", "Space", "Jacket"):
        save(vetement(t), "haut_" + t)
    save(pantalon(), "pantalon")
    for a in ("Sunglasses", "Viking", "Wizard", "Crown", "Cap", "Beanie", "Headphones", "TopHat", "PartyHat", "Flower"):
        save(accessoire(a), "accessoire_" + a)
    save(logo(), "logo")
    save(roue(), "roue")
    # Coffre fermé (couvercle posé sur la caisse).
    base, lid = sp.load("ui/chest_base.png"), sp.load("ui/chest_lid.png")
    ch = Image.new("RGBA", (512, 470), (0, 0, 0, 0))
    ch.alpha_composite(base, (0, 133))
    ch.alpha_composite(lid, (0, 0))
    save(ch.crop(ch.getbbox()), "coffre")
    # Le corps : aujourd'hui et proposé, dans les mêmes poses (en partie, sans planche, dans la boutique).
    for nom, head, body in (("moi", "moi", "moi"), ("basile", 0, "basile"), ("dore", 61, "dore")):
        save(perso(head, body, nat=False, planche=True, angle=-3.0), f"corps_{nom}_planche_avant")
        save(perso(head, body, nat=True, planche=True, angle=-3.0), f"corps_{nom}_planche_apres")
        save(perso(head, body, nat=False, pose="planche", expr="Grin", coussin=False), f"corps_{nom}_repos_avant")
        for pose in ("fier", "bas", "joie", "coucou", "hanche", "detendu", "croises", "droit"):
            save(perso(head, body, nat=True, pose=pose, expr="Grin"), f"corps_{nom}_{pose}_apres")
