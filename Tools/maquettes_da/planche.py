"""
Planches d'ensemble des maquettes « premium » (après Tools/maquettes_da/shot.js) :
  docs/maquettes/da/planche.jpg      accueil, Mon Basile, boutique, nouvel objet, le corps
  docs/maquettes/da/planche_2.jpg    partie, fin de partie, duel, classement, saison, réglages
  docs/maquettes/da/avant_apres.jpg  l'accueil et la boutique : le jeu d'aujourd'hui (docs/apercu) puis la proposition

  python3 Tools/maquettes_da/planche.py
"""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DA = os.path.join(ROOT, "docs/maquettes/da")
FONT = os.path.join(ROOT, "Tools/maquettes_da/fonts/LilitaOne-Regular.ttf")
FOND, W, H, M = (21, 18, 43), 540, 960, 30


def ecran(path):
    return Image.open(path).convert("RGB").resize((W, H), Image.LANCZOS)


def planche(items, sortie, titres=None):
    haut = 90 if titres else 60
    out = Image.new("RGB", (len(items) * W + (len(items) + 1) * M, H + haut + 60), FOND)
    d = ImageDraw.Draw(out)
    for i, path in enumerate(items):
        x = M + i * (W + M)
        out.paste(ecran(path), (x, haut))
        if titres:
            d.text((x + W / 2, haut / 2), titres[i], font=ImageFont.truetype(FONT, 44), fill=(255, 255, 255), anchor="mm")
    out.save(os.path.join(DA, sortie), quality=88)
    print(sortie, out.size)


if __name__ == "__main__":
    planche([os.path.join(DA, n + ".jpg") for n in ("1_accueil", "2_mon_basile", "2b_mon_basile_haut", "3_boutique", "4_nouvel_objet", "5_corps")], "planche.jpg")
    planche([os.path.join(DA, n + ".jpg") for n in ("6_partie", "7_fin_de_partie", "8_duel", "9_classement", "10_saison", "11_reglages")], "planche_2.jpg")
    ap = os.path.join(ROOT, "docs/apercu")
    planche([os.path.join(ap, "ecran_accueil.png"), os.path.join(DA, "1_accueil.jpg"), os.path.join(ap, "ecran_boutique.png"), os.path.join(DA, "3_boutique.jpg")],
            "avant_apres.jpg", ["Aujourd'hui", "Proposition", "Aujourd'hui", "Proposition"])
