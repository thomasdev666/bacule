"""
Direction graphique « premium » (proposition, rien dans le jeu) : prépare les images des maquettes.
Les personnages sont ceux du jeu (têtes et tenues composées par Tools/maquettes_perso/Rendu).

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art
  dotnet run --project Tools/maquettes_perso/Rendu -c Release -- Exports/art
  python3 Tools/maquettes_da/scenes.py
"""
import json
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ART = os.path.join(ROOT, "Exports/art")
OUT = os.path.join(ROOT, "Exports/maquettes_da/img")
os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.join(ROOT, "Tools"))
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402

W, H = sp.W, sp.H


def avatar(head, body, expr="Happy", angle=0.0, plank=True, crop=True):
    """Un avatar en pied (pose de la partie), recadré sur ses pixels. Sans planche : bras levés, sans coussin."""
    c = sp.Canvas(Image.new("RGBA", (W, H), (0, 0, 0, 0)))
    load = sp.load
    if not plank:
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


def bust(head, body, expr="Happy"):
    """Du haut de la tête aux hanches, bras levés."""
    im = avatar(head, body, expr, plank=False, crop=False)
    g = sp.GROUND_Y
    l, t = sp.to_px(-1.05, g + 4.75)
    r, b = sp.to_px(1.05, g + 1.75)
    return im.crop((int(l), int(t), int(r), int(b)))


# Le monde du jeu (fond de l'accueil).
save(sp.world(0).img.convert("RGB"), "monde")

# Mon Basile : avec la planche (accueil, éditeur) et bras levés (récompense, boutique).
save(avatar("moi", "perso/moi", angle=-3.0), "moi_planche")
save(avatar("moi", "perso/moi"), "moi")
for key in ("acc_Viking", "acc_Crown", "acc_Astronaut", "moi_magicien"):
    save(avatar(key, "perso/moi", "Grin", plank=False), "joie_" + key)
for t in ("Tank", "TShirt", "Sweater", "Hoodie", "Jersey", "Suit", "Space", "Jacket"):
    save(bust("moi", f"perso/haut_{t}"), "buste_" + t)

# Coffre fermé (couvercle posé sur la caisse).
base, lid = sp.load("ui/chest_base.png"), sp.load("ui/chest_lid.png")
ch = Image.new("RGBA", (512, 470), (0, 0, 0, 0))
ch.alpha_composite(base, (0, 133))
ch.alpha_composite(lid, (0, 0))
save(ch.crop(ch.getbbox()), "coffre")
