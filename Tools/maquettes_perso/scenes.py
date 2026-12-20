"""
Maquettes « Mon Basile » (proposition, rien dans le jeu) : avatars en pied avec les vrais dessins.
Les têtes et les tenues composées librement sont dessinées par le vrai code (Rendu/Program.cs) ; ce script les pose
sur le squelette de Basile (Tools/scene_preview.py), planche en main, sur fond transparent.

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art
  dotnet run --project Tools/maquettes_perso/Rendu -c Release -- Exports/art
  python3 Tools/maquettes_perso/scenes.py
"""
import json
import os
import sys

from PIL import Image, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, "Exports/art")
OUT = os.path.join(ROOT, "Exports/maquettes_perso/img")
os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.join(ROOT, "Tools"))
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402

W, H = sp.W, sp.H


def avatar(head, body, expr="Happy", angle=0.0, plank=True, crop=True):
    """Un avatar en pied, planche en main (pose de la partie), recadré sur ses pixels."""
    c = sp.Canvas(Image.new("RGBA", (W, H), (0, 0, 0, 0)))
    load = sp.load
    if not plank:
        # Sans planche, pas de coussin sur la tête : bras levés de joie.
        sp.load = lambda k: Image.new("RGBA", (4, 4), (0, 0, 0, 0)) if k.endswith("/cushion.png") else load(k)
    try:
        pivot, along, hands = sp.mascot(c, 0, angle, 0.05, expr, head=head, body=body)
    finally:
        sp.load = load
    if plank:
        sp.plank(c, pivot, angle, 6.3)
    P = json.load(open(os.path.join(ART, f"{body}/pivots.json")))
    for hand, side in hands:
        c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=-angle, flipx=side < 0)
    im = c.img
    return im.crop(im.getbbox()) if crop else im


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print(name, im.size)


# Mon Basile (scène de l'éditeur) et l'essai du chapeau de magicien.
save(avatar("moi", "perso/moi"), "moi")
save(avatar("moi_magicien", "perso/moi", "Grin"), "moi_magicien")
save(avatar("moi", "perso/haut_Hoodie_Stars"), "moi_etoiles")

# Hauts : le buste de Mon Basile avec chaque haut (vignettes de la grille).
full = None
for t in ("Tank", "TShirt", "Sweater", "Hoodie", "Jersey", "Shirt", "Jacket", "Suit", "Robe", "Space", "Dress"):
    im = avatar("moi", f"perso/haut_{t}", plank=False, crop=False)
    # Du haut de la tête aux hanches : Mon Basile qui porte le haut (essai visible dans la vignette).
    g = sp.GROUND_Y
    l, t_ = sp.to_px(-1.05, g + 4.75)
    r, b = sp.to_px(1.05, g + 1.75)
    save(im.crop((int(l), int(t_), int(r), int(b))), f"buste_{t}")

# D'autres joueurs (écran « Nouvelle saison ») et Basile doré (tête 61, achat gardé).
for k, e in (("v1", "Grin"), ("v2", "Happy"), ("v3", "Wink"), ("v4", "Smirk")):
    save(avatar(k, f"perso/{k}", e), k)
    save(avatar(k, f"perso/{k}", e, plank=False), k + "_joie")
save(avatar("moi", "perso/moi", "Happy", plank=False), "moi_joie")
save(avatar(61, "mascot_h/61", "Grin"), "dore")
save(avatar(61, "mascot_h/61", "Grin", plank=False), "dore_joie")

# Jambes (onglet « Bas ») et chaussure (onglet « Chaussures ») de Mon Basile.
im = avatar("moi", "perso/moi", plank=False, crop=False)
g = sp.GROUND_Y
l, t_ = sp.to_px(-1.0, g + 2.05)
r, b = sp.to_px(1.0, g + 0.05)
save(im.crop((int(l), int(t_), int(r), int(b))), "jambes")


def skin(src, color, name, gloss=None):
    im = sp.load(src)
    if color:
        im = ImageChops.multiply(im, Image.new("RGBA", im.size, sp.rgb(sp.COL.get(color, color)) + (255,)))
    if gloss:
        im.alpha_composite(sp.load(gloss))
    save(im, name)


# Habillages pour les border-image du HTML (boutons bonbon, verre, carte crème).
for col in ("Play", "Primary", "Secondary", "Accent", "Purple", "Dark"):
    skin("ui/button.png", col, "btn_" + col, gloss="ui/gloss.png")
skin("ui/glass.png", None, "verre")
skin("ui/panel.png", None, "carte")
