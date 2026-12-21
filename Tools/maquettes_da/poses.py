"""Planches des poses hors partie : corps_gros_plan.jpg (le corps d'aujourd'hui et le corps proposé)
et poses_repos.jpg (les poses au repos, à comparer). Lancer après scenes.py."""
import os
from PIL import Image, ImageDraw, ImageFont

ICI = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.join(ICI, "../../Exports/maquettes_da/img")
OUT = os.path.join(ICI, "../../docs/maquettes/da")
POLICE = ImageFont.truetype(os.path.join(ICI, "fonts/LilitaOne-Regular.ttf"), 46)
PETITE = ImageFont.truetype(os.path.join(ICI, "fonts/LilitaOne-Regular.ttf"), 32)
NUIT, CIEL, ROSE, OR = (20, 18, 42), (122, 168, 220), (255, 150, 140), (255, 210, 90)


def planche(colonnes, lignes, nom, k=1.35):
    """colonnes : [(titre, couleur, sous-titre)] ; lignes : [[image par colonne]]."""
    cw, ch, gap, head = int(680 * k * 0.62), int(595 * k), 14, 110
    out = Image.new("RGB", (len(colonnes) * cw + (len(colonnes) - 1) * gap, head + len(lignes) * ch + (len(lignes) - 1) * gap), NUIT)
    d = ImageDraw.Draw(out)
    for j, (titre, coul, sous) in enumerate(colonnes):
        x = j * (cw + gap) + cw // 2
        d.text((x, 40), titre, font=POLICE, fill=coul, anchor="mm")
        d.text((x, 86), sous, font=PETITE, fill=(190, 196, 220), anchor="mm")
    for i, ligne in enumerate(lignes):
        for j, nom_img in enumerate(ligne):
            x0, y0 = j * (cw + gap), head + i * (ch + gap)
            d.rectangle((x0, y0, x0 + cw - 1, y0 + ch - 1), fill=CIEL)
            im = Image.open(os.path.join(IMG, nom_img + ".png")).convert("RGBA")
            im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
            out.paste(im, (x0 + (cw - im.width) // 2, y0 + ch - im.height - 20), im)
    out.save(os.path.join(OUT, nom), quality=88)
    print(nom, out.size)


def grille(cases, nom, k=1.0, par_ligne=4):
    """Les emotes : une case par pose, le nom et comment on l'obtient au-dessus."""
    cw, ch, gap, head = int(680 * k * 0.66), int(595 * k), 14, 96
    n = (len(cases) + par_ligne - 1) // par_ligne
    out = Image.new("RGB", (par_ligne * cw + (par_ligne - 1) * gap, n * (head + ch) + (n - 1) * gap), NUIT)
    d = ImageDraw.Draw(out)
    for i, (pose, titre, sous, coul) in enumerate(cases):
        x0, y0 = (i % par_ligne) * (cw + gap), (i // par_ligne) * (head + ch + gap)
        d.text((x0 + cw // 2, y0 + 34), titre, font=POLICE, fill=coul, anchor="mm")
        d.text((x0 + cw // 2, y0 + 76), sous, font=PETITE, fill=(190, 196, 220), anchor="mm")
        d.rectangle((x0, y0 + head, x0 + cw - 1, y0 + head + ch - 1), fill=CIEL)
        im = Image.open(os.path.join(IMG, f"emote_{pose}.png")).convert("RGBA")
        im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
        out.paste(im, (x0 + (cw - im.width) // 2, y0 + head + ch - im.height - 10), im)
    out.save(os.path.join(OUT, nom), quality=88)
    print(nom, out.size)


if __name__ == "__main__":
    planche([("Aujourd'hui", ROSE, "bras levés"), ("Proposition", "white", "Basile doré"),
             ("Proposition", "white", "sweat"), ("Proposition", "white", "débardeur")],
            [["corps_dore_repos_avant", "corps_dore_hanche_apres", "corps_moi_hanche_apres", "corps_basile_hanche_apres"]],
            "corps_gros_plan.jpg")
    grille([("victoire", "Victoire", "par défaut", OR), ("droit", "Debout", "gratuite", "white"), ("hanche", "À l'aise", "gratuite", "white"),
            ("coucou", "Coucou", "500 pièces", "white"), ("muscles", "Costaud", "défi", "white"), ("reflexion", "Hmm…", "événement", "white"),
            ("croises", "Bras croisés", "boutique", "white"), ("bof", "Bof", "boutique", "white")], "emotes.jpg")
