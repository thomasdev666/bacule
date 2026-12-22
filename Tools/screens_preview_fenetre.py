"""
Aperçu de la fenêtre de question (ConfirmScreen, UI/MetaScreens.cs) : mêmes positions que le code (Arrange),
vrais dessins. Trois cas : pièces manquantes, achat possible, question sans image.

  python3 Tools/screens_preview_fenetre.py Exports/art docs/apercu
"""
import os
import sys

from PIL import Image

OUT = os.path.abspath(sys.argv[2])  # lu avant l'import : les autres aperçus relisent sys.argv
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_v15 as v15  # noqa: E402

sp = v15.sp


def back():
    return Image.open(os.path.join(OUT, "basile_accessoires_chapeau.png")).convert("RGBA")


cases = []
a = back()
v15.confirm(a, "Il te manque 799 pièces", "Joue, ouvre des coffres et termine tes missions pour en gagner !",
            "Voir les pièces", "Annuler", None, picture="basile/items/acc_Chef.png", coins=(101, 900))
cases.append(a)
b = back()
v15.confirm(b, "Acheter Haut-de-forme ?", "400 pièces\n\nSeulement pour le style : ça ne change pas le score.".replace("\n\n", " · "),
            "Acheter", "Annuler", None, picture="basile/items/acc_TopHat.png")
cases.append(b)
d = back()
v15.confirm(d, "Nouvelle version", "La version 1.7 est disponible : nouveaux objets et passe de saison.", "Mettre à jour", "Plus tard", None,
            picture="ui/icon_Gift.png")
cases.append(d)
sheet = Image.new("RGB", (1080 * 3 + 80, 1920), (20, 16, 40))
for i, im in enumerate(cases):
    sheet.paste(im.convert("RGB"), (i * 1120, 0))
sheet.thumbnail((2400, 2400))
path = os.path.join(OUT, "fenetre_question.png")
sheet.save(path)
print(path, sheet.size)
print(f"{len(sp.TIGHT)} élément(s) trop serré(s)")
for t in sp.TIGHT:
    print("SERRÉ", t)
