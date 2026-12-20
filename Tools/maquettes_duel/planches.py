"""Planches de comparaison des maquettes du duel (une image par proposition).

    python3 Tools/maquettes_duel/planches.py

Lit les écrans de docs/maquettes/duel et écrit planche_*.jpg et variantes_*.jpg au même endroit.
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
    im.save(f"{D}/{nom}.jpg", quality=92)
    print(nom)


def planche_variantes(nom, titre, sous, variantes, w=520):
    """Planche en hauteur (lisible sur téléphone) : une ligne par variante, deux moments côte à côte."""
    h = int(w * 1920 / 1080)
    pad, top, tete, cap = 40, 200, 150, 70
    W = pad * 3 + w * 2
    H = top + len(variantes) * (tete + h + cap + pad)
    im = Image.new("RGB", (W, H), PAPER)
    d = ImageDraw.Draw(im)
    d.text((pad, 36), titre, font=font(66), fill=INK)
    d.text((pad, 122), sous, font=font(32), fill=GREY)
    y = top
    for nom_v, desc, fichiers in variantes:
        d.rounded_rectangle((pad, y, W - pad, y + 8), 4, fill=INK)
        d.text((pad, y + 26), nom_v, font=font(52), fill=INK)
        d.text((pad, y + 94), desc, font=font(30), fill=GREY)
        for i, (f, l) in enumerate(zip(fichiers, ("En pleine partie", "Elle va lâcher"))):
            x = pad + i * (w + pad)
            ecran = Image.open(f"{D}/{f}.jpg").convert("RGB").resize((w, h), Image.LANCZOS)
            masque = Image.new("L", (w, h), 0)
            ImageDraw.Draw(masque).rounded_rectangle((0, 0, w, h), 34, fill=255)
            d.rounded_rectangle((x - 6, y + tete - 6, x + w + 6, y + tete + h + 6), 40, fill=INK)
            im.paste(ecran, (x, y + tete), masque)
            tw = d.textlength(l, font=font(34))
            d.text((x + (w - tw) / 2, y + tete + h + 18), l, font=font(34), fill=INK)
        y += tete + h + cap + pad
    im.save(f"{D}/{nom}.jpg", quality=92)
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
    planche_variantes("variantes_2_cote_a_cote", "Style « Côte à côte » · 3 variantes",
                      "Léa joue dans le même décor que toi.", [
        ("2A · Voisins", "Léa est plus grande, sur la même ligne que toi. Tu es un peu décalé à gauche.", ["2a_voisins_1_partie", "2a_voisins_2_tension"]),
        ("2B · Sur un nuage", "Léa flotte dans ton ciel. Le nuage vire à l'orage quand elle va lâcher.", ["2b_nuage_1_partie", "2b_nuage_2_tension"]),
        ("2C · À égalité", "La caméra recule : vous faites la même taille, côte à côte.", ["2c_egalite_1_partie", "2c_egalite_2_tension"]),
    ])
    planche_variantes("variantes_3_ecran_partage", "Style « Écran partagé » · 3 variantes",
                      "Léa a sa propre partie de l'écran.", [
        ("3A · Bandeau fin", "Un bandeau fin, zoomé sur sa planche. Tu gardes toute ta place pour jouer.", ["3a_bandeau_1_partie", "3a_bandeau_2_tension"]),
        ("3B · Diagonale", "La coupe est en biais, et les deux scores sont écrits sur la bande.", ["3b_diagonale_1_partie", "3b_diagonale_2_tension"]),
        ("3C · La colonne", "Léa est en grand dans une colonne à droite, de la tête aux pieds.", ["3c_colonne_1_partie", "3c_colonne_2_tension"]),
    ])
