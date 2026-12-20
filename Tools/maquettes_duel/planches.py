"""Planches de comparaison des maquettes du duel (une image par proposition).

    python3 Tools/maquettes_duel/planches.py

Lit les écrans de docs/maquettes/duel et écrit planche_*.png au même endroit.
"""
from PIL import Image, ImageDraw, ImageFont

D = "docs/maquettes/duel"
FONT = "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf"
INK, PAPER, GREY = (42, 30, 61), (255, 246, 229), (110, 100, 130)


def font(n):
    return ImageFont.truetype(FONT, n)


def planche(nom, titre, sous, fichiers, legendes, w=540):
    h = int(w * 1920 / 1080)
    pad, top, cap = 36, 190, 84
    im = Image.new("RGB", (pad + len(fichiers) * (w + pad), top + h + cap + pad), PAPER)
    d = ImageDraw.Draw(im)
    d.text((pad, 34), titre, font=font(70), fill=INK)
    d.text((pad, 122), sous, font=font(36), fill=GREY)
    for i, (f, l) in enumerate(zip(fichiers, legendes)):
        x = pad + i * (w + pad)
        ecran = Image.open(f"{D}/{f}.jpg").convert("RGB").resize((w, h), Image.LANCZOS)
        masque = Image.new("L", (w, h), 0)
        ImageDraw.Draw(masque).rounded_rectangle((0, 0, w, h), 36, fill=255)
        d.rounded_rectangle((x - 6, top - 6, x + w + 6, top + h + 6), 42, fill=INK)
        im.paste(ecran, (x, top), masque)
        tw = d.textlength(l, font=font(42))
        d.text((x + (w - tw) / 2, top + h + 22), l, font=font(42), fill=INK)
    im.save(f"{D}/{nom}.png")
    print(nom)


if __name__ == "__main__":
    M = ["1. Le départ", "2. En pleine partie", "3. Elle va lâcher", "4. K.O. !"]
    K = ("1_depart", "2_partie", "3_tension", "4_ko")
    planche("planche_0_comparaison", "Avant / après · le même moment de la partie",
            "L'écran de duel d'aujourd'hui, puis les 3 propositions.",
            ["0_actuel", "1_combat_2_partie", "2_cote_2_partie", "3_partage_2_partie"],
            ["Aujourd'hui", "1 · Combat", "2 · Côte à côte", "3 · Écran partagé"])
    planche("planche_1_combat", "Proposition 1 · « Combat »",
            "Deux jauges d'équilibre face à face, comme dans un jeu de combat. La vue de Léa reste dans un cadre.",
            [f"1_combat_{k}" for k in K], M)
    planche("planche_2_cote_a_cote", "Proposition 2 · « Côte à côte »",
            "Léa joue dans le même décor que toi, juste à côté. Une barre bleu / rouge montre qui mène.",
            [f"2_cote_{k}" for k in K], M)
    planche("planche_3_ecran_partage", "Proposition 3 · « Écran partagé »",
            "L'écran est coupé en deux : Léa en grand en haut, toi en bas. Parfait à filmer pour TikTok.",
            [f"3_partage_{k}" for k in K], M)
