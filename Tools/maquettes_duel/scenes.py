"""
Maquettes du duel (propositions d'interface, rien dans le jeu) : rend les scènes de jeu en PNG avec les vrais
dessins (Tools/ArtPreview -> Exports/art) et la géométrie de Tools/scene_preview.py. Les écrans sont ensuite
composés en HTML (build.py) et photographiés (shot.js).

  dotnet run --project Tools/ArtPreview -- Exports/art
  python3 Tools/maquettes_duel/scenes.py
"""
import json
import os
import sys

from PIL import Image, ImageChops, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, "Exports/art")
OUT = os.path.join(ROOT, "Exports/maquettes_duel/img")
os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.join(ROOT, "Tools"))
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402

W, H = sp.W, sp.H
ME, ME_BODY = 0, "mascot"            # Basile
OPP, OPP_BODY = 14, "mascot_h/14"    # « Léa » (tête Nœud et sa tenue)


def blank():
    return sp.Canvas(Image.new("RGBA", (W, H), (0, 0, 0, 0)))


def save(c, name):
    c.img.save(os.path.join(OUT, name + ".png"))
    print(name)


def player(head, body, angle, expr, columns, squash=0.1, sliding=None):
    """Un joueur, sa planche et ses poids, sur fond transparent. columns : [(position le long de la planche, [poids du bas vers le haut])]."""
    c = blank()
    pivot, along, hands = sp.mascot(c, 0, angle, squash, expr, head=head, body=body)
    center, al, nm = sp.plank(c, pivot, angle, 6.3)
    th = 0.32
    for lx, stack in columns:
        base = th / 2
        for v in stack:
            hh = sp.body_half_height(v)
            x, y = sp.on_plank(center, al, nm, lx, base + hh)
            sp.weight(c, v, x, y, rot=-angle)
            base += 2 * hh
    for v, x, y, rot in sliding or []:   # un poids qui glisse ou tombe (coordonnées du monde)
        sp.weight(c, v, x, y, rot=rot)
    P = json.load(open(os.path.join(ART, f"{body}/pivots.json")))
    for hand, side in hands:
        c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=-angle, flipx=side < 0)
    return c


def fallen(head, body):
    """Le joueur a tout lâché : planche et poids par terre, bras baissés."""
    c = blank()
    g = sp.GROUND_Y
    sp.plank(c, (0.5, g + 0.05), 3.0, 6.3)
    for v, x, rot in [(16, -2.35, -14), (8, -1.2, 22), (4, 2.0, -28), (2, 2.8, 38), (4, -3.0, 12), (1, 1.2, -50)]:
        sp.weight(c, v, x, g + sp.body_half_height(v) + 0.03, rot=rot)
    pivot, along, hands = sp.mascot(c, 0, -18, 0.25, "Sad", head=head, defeated=True, body=body)
    P = json.load(open(os.path.join(ART, f"{body}/pivots.json")))
    for hand, side in hands:
        c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=side * -70, flipx=side < 0)
    return c


def held(value, x_world, y_px, plank_y_px=1150):
    """Le poids tenu en haut et sa ligne de visée en pointillés."""
    c = blank()
    wy = (H / 2 - y_px) / sp.PPU
    sp.weight(c, value, x_world, wy)
    d = ImageDraw.Draw(c.img)
    x, _ = sp.to_px(x_world, 0)
    for yy in range(int(y_px + 62), int(plank_y_px), 34):
        d.line([x, yy, x, min(yy + 18, plank_y_px)], fill=(255, 255, 255, 170), width=6)
    return c


def portrait(head, expr, name):
    hk = f"{head:02}"
    im = Image.new("RGBA", (384, 384), (0, 0, 0, 0))
    for layer in (f"layers/{hk}_back.png", f"faces/{expr}.png", f"layers/{hk}_front.png"):
        im.alpha_composite(sp.load(layer).resize((384, 384), Image.LANCZOS))
    im.save(os.path.join(OUT, name + ".png"))
    print(name)


def skin(src, color, name, gloss=None):
    im = sp.load(src)
    if color:
        im = ImageChops.multiply(im, Image.new("RGBA", im.size, sp.rgb(sp.COL.get(color, color)) + (255,)))
    if gloss:
        im.alpha_composite(sp.load(gloss))
    im.save(os.path.join(OUT, name + ".png"))


# ---- Décor seul
save(sp.world(0), "monde")

# ---- Moi (Basile) : départ, partie, tension, victoire
MID = [(-2.4, [4]), (-1.45, [2]), (-0.45, [8]), (0.95, [16, 2]), (2.5, [1])]
BIG = [(-2.3, [8, 4]), (-1.05, [16]), (0.25, [32]), (1.65, [8, 2]), (2.65, [4])]
save(player(ME, ME_BODY, 0, "Happy", []), "moi_depart")
save(player(ME, ME_BODY, 6, "Tense", MID), "moi_partie")
save(player(ME, ME_BODY, -5, "Effort", BIG), "moi_tension")
save(player(ME, ME_BODY, 3, "Grin", BIG), "moi_victoire")

# ---- Adversaire (Léa) : départ, partie, danger, K.O.
O_MID = [(-2.2, [2]), (-1.2, [8]), (0.15, [4, 2]), (1.5, [16]), (2.55, [4])]
O_BIG = [(-2.0, [4]), (-0.9, [8, 2]), (0.6, [16]), (1.75, [32]), (2.7, [8])]
save(player(OPP, OPP_BODY, 0, "Happy", []), "adv_depart")
save(player(OPP, OPP_BODY, 9, "Tense", O_MID), "adv_partie")
g = sp.GROUND_Y
save(player(OPP, OPP_BODY, 21, "Grimace", O_BIG[:-1], squash=0.2, sliding=[(8, 3.55, g + 3.35, -48)]), "adv_danger")
save(fallen(OPP, OPP_BODY), "adv_ko")

# ---- Poids tenu (plusieurs hauteurs selon la place prise par l'interface)
for name, v, x, y in [("tenu_haut_4", 4, -1.4, 640), ("tenu_haut_8", 8, 1.2, 640), ("tenu_bas_4", 4, -1.4, 800), ("tenu_bas_8", 8, 1.2, 800),
                      ("tenu_haut_2", 2, 0.0, 640), ("tenu_bas_2", 2, 0.0, 800)]:
    save(held(v, x, y), name)

# ---- Poids avec leur chiffre (carte « Suivant », décors)
from PIL import ImageDraw as _D
for v in (1, 2, 4, 8, 16, 32, 64):
    im = sp.load(f"weights/{v}.png").copy()
    t = str(v)
    size = [0.28, 0.24, 0.17][len(t) - 1] * im.width * 1.32
    x, y = im.width / 2, im.height * (1 - sp.PLATE_Y)
    d = _D.Draw(im)
    d.text((x, y + size * 0.05), t, font=sp.font(size), fill=(255, 255, 255, 200), anchor="mm")
    d.text((x, y - size * 0.02), t, font=sp.font(size), fill=sp.INK + (255,), anchor="mm")
    im.save(os.path.join(OUT, f"poids_{v}.png"))

# ---- Portraits avec expression
for who, head in (("moi", ME), ("adv", OPP)):
    for e in ("Happy", "Tense", "Effort", "Grin", "Grimace", "Sad", "Calm", "Smirk", "Tongue", "Surprised"):
        portrait(head, e, f"p_{who}_{e}")

# ---- Habillages (boutons bonbon, verre, carte crème, pastilles) pour les border-image du HTML
for col in ("Play", "Primary", "Secondary", "Accent", "Purple", "Dark", "Success"):
    skin("ui/button.png", col, "btn_" + col, gloss="ui/gloss.png")
    skin("ui/pill.png", col, "pill_" + col)
skin("ui/pill.png", "#2A1E3D", "pill_Outline")
skin("ui/pill.png", "#FFFFFF", "pill_White")
skin("ui/glass.png", None, "verre")
skin("ui/panel.png", None, "carte")
for ic, col in (("Swords", "Accent"), ("Crown", "Accent"), ("Flame", "Primary"), ("Star", "Accent"), ("Close", "#FFFFFF"), ("Trophy", "Accent"), ("Heart", "Primary"), ("Flag", "#FFFFFF")):
    skin(f"ui/icon_{ic}.png", col, "ic_" + ic)
print("ok")
