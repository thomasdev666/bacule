"""
Aperçu de l'écran de fin de partie (GameOverScreen, UI/Screens.cs) : mêmes positions que le code (Build et Arrange),
vrais dessins. Trois cas : partie ordinaire avec un lot de saison à récupérer, nouveau record avec coffre gagné,
objet gagné pendant la partie. À garder synchronisé avec le code (constantes CardW, RowW, ShareY…).

  python3 Tools/screens_preview_fin.py Exports/art docs/apercu
"""
import os
import sys

from PIL import Image, ImageChops

OUT = os.path.abspath(sys.argv[2])  # lu avant l'import : les autres aperçus relisent sys.argv
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_v15 as v15  # noqa: E402
import screens_preview_basile as bz  # noqa: E402

sp, v14 = v15.sp, v15.v14
W, H = sp.W, sp.H
child = v14.child
INK, SOFT, ACCENT, PRIMARY, PLAY, SECONDARY = "#F1EEFF", "#B8BEEA", "#FFC93C", "#FF5A5F", "#5BD16E", "#4A9BFF"
CARD_W, ROW_W, TITLE_BOTTOM = 960, 884, 205
SHARE_Y, REPLAY_Y, REVIVE_Y, COINS_Y = 246, 418, 590, 730
TRACK = (18, 13, 61, 153)  # Palette.Track
CHIP_H, CHIP_WEIGHT = 136, 112  # ChipH, ChipWeight
PLATE_CENTER_Y = 0.395          # WeightArtist.PlateCenterY


def digit_height(n):
    """WeightArtist.DigitHeight."""
    return 0.17 if n >= 3 else 0.24 if n == 2 else 0.28


def well(img, box):
    bz.IMG[0] = img
    bz.sprite("well", box, (42, 42, 42, 42))


def text(img, s, box, size, color, align="mm", title=True, outline=True):
    sp.title(img, s, box, size, color=sp.rgb(color), align=align, outline=outline and title, titre=title)


def tint(path, color, size):
    im = sp.load(path).resize((size, size), Image.LANCZOS)
    return ImageChops.multiply(im, Image.new("RGBA", im.size, sp.rgb(color) + (255,)))


def paste(img, im, box):
    bz.paste_fit(img, im, box)


def gauge(img, box, frac, color):
    sp.pill(img, box, color=TRACK)
    l, t, r, b = box
    sp.pill(img, (l, t, l + max(b - t, (r - l) * frac), b), color=sp.rgb(color) + (255,))


def screen(d):
    c = sp.world(3)
    sp.mascot_scene(c, angle=-28.0, expression="Sad", weights=False, defeated=True, squash=0.25)
    img = c.img
    img.alpha_composite(Image.new("RGBA", (W, H), (26, 20, 51, 158)))
    # Voile de nuit derrière les boutons (VeilHeight, VeilBelow, VeilAlpha) : fondu retourné, opaque en bas.
    fade = sp.load("ui/fade.png").transpose(Image.FLIP_TOP_BOTTOM).resize((W, 1150), Image.BICUBIC)
    veil = Image.new("RGBA", fade.size, (18, 14, 46, 255))
    veil.putalpha(fade.split()[3].point(lambda a: int(a * 0.8)))
    img.alpha_composite(veil, (0, H + 220 - 1150))
    if d.get("rays"):
        rb = sp.place(0.5, 1, 0, -560, 1500, 1500)
        v14.rays(img, rb, (255, 235, 153, 89))
    text(img, "Basile a lâché !", sp.place(0.5, 1, 0, -70, 1000, 60), 44, "#BFE0FF")
    text(img, d["title"], sp.place(0.5, 1, 0, -150, 1000, 100), 66, ACCENT if d.get("record") else "#FFFFFF")

    # --- Arrange() : la carte prend la hauteur de son contenu
    items, chest_btn, revive = d.get("items"), d.get("chest_btn"), d.get("revive", True)
    y = 252
    best_y = chips_y = next_y = items_y = None
    if d.get("best"):
        best_y = y + 30; y += 66
    if not items:
        y += 8; chips_y = y + CHIP_H / 2; y += CHIP_H
    y += 14; level_y = y + 48; y += 96
    y += 12
    if chest_btn:
        chest_y = y + 68; y += 136
    else:
        chest_y = y + 52; y += 104
    if items:
        y += 24; items_y = y + 115; y += 230
    elif d.get("next"):
        y += 12; next_y = y + 70; y += 140
    y += 30
    coins_y = COINS_Y if revive else REVIVE_Y + 6
    twice = d.get("double")
    floor = coins_y + 58 + 16 if d.get("coins") or twice else REVIVE_Y + 70 + 20 if revive else REPLAY_Y + 85 + 24
    free = max(0, H - floor - TITLE_BOTTOM - y)
    cb = sp.place(0.5, 1, 0, -(TITLE_BOTTOM + free * 0.45), CARD_W, y, 0.5, 1)
    bz.IMG[0] = img
    bz.deep(cb)

    # --- En-tête : SCORE (ou la pastille du classement), le gros chiffre, le fait marquant
    if d.get("rank"):
        rb = child(cb, 0.5, 1, 0, -52, 560, 70)
        sp.pill(img, rb, color=sp.rgb(PLAY) + (255,))
        img.alpha_composite(tint("ui/icon_Trophy.png", "#FFFFFF", 50), (int(rb[0] + 16), int(rb[1] + 10)))
        text(img, d["rank"], (rb[0] + 74, rb[1], rb[2] - 22, rb[3]), 36, "#FFFFFF")
    else:
        text(img, "SCORE", child(cb, 0.5, 1, 0, -56, 600, 56), 46, SOFT, title=False)
    text(img, d["score"], child(cb, 0.5, 1, 0, -164, 900, 180), 164, ACCENT)
    if d.get("best"):
        text(img, d["best"], child(cb, 0.5, 1, 0, -best_y, 880, 60), 50, d.get("best_color", ACCENT))

    # --- Trois chiffres
    if chips_y:
        row = child(cb, 0.5, 1, 0, -chips_y, ROW_W, CHIP_H)
        pics = [tint("ui/icon_Trophy.png", ACCENT, 68), tint("ui/icon_Flame.png", "#FF8A3C", 68)]
        for i, (cap, val) in enumerate([("RECORD", d["record_value"]), ("COMBO", d["combo"])]):
            chip = child(row, 0.5, 0.5, (i - 1) * 300, 0, 284, CHIP_H)
            well(img, chip)
            pb = child(chip, 0, 0.5, 18, 0, 68, 68, 0, 0.5)
            img.alpha_composite(pics[i], (int(pb[0]), int(pb[1])))
            text(img, cap, child(chip, 0, 0.5, 94, 32, 176, 40, 0, 0.5), 30, SOFT, outline=False)
            text(img, val, child(chip, 0, 0.5, 94, -20, 176, 64, 0, 0.5), 52, ACCENT if i == 0 and d.get("record") else INK)
        # Le plus gros poids : le vrai poids, son chiffre sur sa plaque (ShowChipWeight), intitulé sur deux lignes.
        chip = child(row, 0.5, 0.5, 300, 0, 284, CHIP_H)
        well(img, chip)
        wb = child(chip, 0, 0.5, 12, 2, CHIP_WEIGHT, CHIP_WEIGHT, 0, 0.5)
        img.alpha_composite(sp.load(f"weights/{d['weight']}.png").resize((CHIP_WEIGHT, CHIP_WEIGHT), Image.LANCZOS), (int(wb[0]), int(wb[1])))
        num = str(d["weight"])
        h = digit_height(len(num)) * CHIP_WEIGHT * 1.7
        nb = child(wb, 0.5, 0.5, 0, (PLATE_CENTER_Y - 0.5) * CHIP_WEIGHT, CHIP_WEIGHT * 2 / 3, h)
        text(img, num, nb, round(h), "#2B2D42", title=False)
        cb2 = child(chip, 0, 0.5, 130, 0, 140, 84, 0, 0.5)
        mid = (cb2[1] + cb2[3]) / 2
        text(img, "POIDS", (cb2[0], mid - 36, cb2[2], mid), 30, SOFT, outline=False)
        text(img, "MAX", (cb2[0], mid - 2, cb2[2], mid + 34), 30, SOFT, outline=False)

    # --- Niveau
    row = child(cb, 0.5, 1, 0, -level_y, ROW_W, 96)
    well(img, row)
    text(img, d["level"], child(row, 0, 0.5, 28, 0, 180, 60, 0, 0.5), 46, SECONDARY, "lm")
    gauge(img, child(row, 0, 0.5, 214, 0, 440, 38, 0, 0.5), d["xp_fill"], PLAY)
    text(img, d["xp"], child(row, 1, 0.5, -26, 0, 196, 60, 1, 0.5), 44, SOFT, "rm", title=False)

    # --- Coffre
    if chest_btn:
        bb = child(cb, 0.5, 1, 0, -chest_y, ROW_W, 136)
        sp.button(img, bb, "Accent")
        sp.mini_chest(img, bb[0] + 40, (bb[1] + bb[3]) / 2 - 8, 92)
        text(img, "Ouvrir le coffre !", (bb[0] + 150, bb[1] + 6, bb[2] - 18, bb[3] - 20), 52, "#FFFFFF")
    else:
        row = child(cb, 0.5, 1, 0, -chest_y, ROW_W, 104)
        well(img, row)
        sp.mini_chest(img, row[0] + 18, (row[1] + row[3]) / 2 - 2, 76)
        text(img, d["chest"], child(row, 0, 0.5, 104, 0, 596, 60, 0, 0.5), 44, INK, "lm", title=False)
        for i in range(3):
            sb = child(row, 1, 0.5, -44 - (2 - i) * 56, 0, 52, 52)
            star = tint("ui/icon_Star.png", ACCENT if i < d["stars"] else "#737F99", 52)
            if i >= d["stars"]:
                star.putalpha(star.split()[3].point(lambda a: int(a * 0.45)))
            img.alpha_composite(star, (int(sb[0]), int(sb[1])))

    # --- Prochain lot de la saison, ou objets gagnés
    if items_y:
        zone = child(cb, 0.5, 1, 0, -items_y, 880, 230)
        n = len(items)
        for i, (path, name) in enumerate(items):
            cx = (zone[0] + zone[2]) / 2 + (i - (n - 1) / 2) * 270
            cell = (cx - 125, zone[1], cx + 125, zone[3])
            v14.glow(img, (cx - 125, cell[1] - 30, cx + 125, cell[1] + 220), (255, 209, 77, 191), blur=30)
            paste(img, sp.load(path), (cx - 88, cell[1], cx + 88, cell[1] + 176))
            tb = (cell[2] - 162, cell[1] - 10, cell[2] + 6, cell[1] + 40)
            sp.pill(img, tb, color=sp.rgb(PRIMARY) + (255,))
            text(img, "NOUVEAU", tb, 30, "#FFFFFF")
            text(img, name, (cell[0], cell[3] - 52, cell[2], cell[3] - 2), 36, "#FFFFFF")
    elif next_y:
        nx = d["next"]
        row = child(cb, 0.5, 1, 0, -next_y, ROW_W, 140)
        well(img, row)
        hb = child(row, 0, 0.5, 6, 0, 140, 140, 0, 0.5)
        v14.glow(img, hb, (255, 209, 77, 89), blur=18)
        pb = child(row, 0, 0.5, 22, 0, 108, 108, 0, 0.5)
        claim = nx.get("claim")
        paste(img, tint("ui/icon_Gift.png", ACCENT, 108) if claim else sp.load(nx["picture"]), pb)
        if claim:
            tb = child(row, 0, 0.5, 152, 0, 610, 116, 0, 0.5)
            lines = v14.wrap(img, nx["text"], 610, 44)
            ty = (tb[1] + tb[3]) / 2 - len(lines) * 26
            for ln in lines:
                text(img, ln, (tb[0], ty, tb[2], ty + 52), 44, ACCENT, "lm", title=False)
                ty += 52
        else:
            text(img, nx["text"], child(row, 0, 0.5, 152, 28, 610, 64, 0, 0.5), 44, INK, "lm", title=False)
            gauge(img, child(row, 0, 0.5, 152, -34, 610, 32, 0, 0.5), nx["fill"], ACCENT)
        ab = child(row, 1, 0.5, -22, 0, 76, 76, 1, 0.5)
        v14.disc(img, ab, sp.rgb(PLAY if claim else SECONDARY) + (255,))
        img.alpha_composite(tint("ui/icon_Play.png", "#FFFFFF", 38), (int((ab[0] + ab[2]) / 2 - 16), int((ab[1] + ab[3]) / 2 - 19)))

    # --- Pièces, x2, boutons
    if d.get("coins"):
        sp.coin_pill(img, sp.place(0.5, 0, -200 if twice else 0, coins_y, 340, 116), d["coins"], size=56)
    if twice:
        sp.button(img, sp.place(0.5, 0, 200, coins_y, 340, 132), "Purple", "x2", "Film", 54)
    if revive:
        sp.button(img, sp.place(0.5, 0, 0, REVIVE_Y, 780, 140), "Purple", "Revivre (pub)", "Film", 54)
    sp.button(img, sp.place(0.5, 0, 0, REPLAY_Y, 780, 170), "Play", "Rejouer", "Replay", 66)
    sp.button(img, sp.place(0.5, 0, -200, SHARE_Y, 380, 136), "Secondary", "Partager", "Share", 50)
    sp.button(img, sp.place(0.5, 0, 200, SHARE_Y, 380, 136), "Dark", "Accueil", "Home", 50)
    if y > H - floor - TITLE_BOTTOM:
        sp.TIGHT.append(f"carte de fin de partie « {d['title']} » : {y} px de contenu")
    return img


CASES = [
    dict(title="« Chute express »", score="48", record_value="9 205", combo="×2", weight=8, level="Niv. 19", xp_fill=0.82, xp="+28 XP",
         chest="Coffre à la prochaine partie !", stars=2, next=dict(claim=True, text="Récompense de saison à récupérer !")),
    dict(title="« Funambule de l'extrême »", record=True, rays=True, rank="+12 places · 34e mondial", score="12 480", best="NOUVEAU RECORD !",
         best_color=PRIMARY, record_value="12 480", combo="×6", weight=128, level="Niv. 21", xp_fill=0.4, xp="+412 XP", chest_btn=True,
         next=dict(text="Palier 12 : Lunettes aviateur", picture="basile/items/acc_Aviators.png", fill=0.65), coins="+186", double=True, revive=False),
    dict(title="« Équilibriste »", rays=True, score="3 240", best="À 120 points du record !", level="Niv. 8", xp_fill=0.55, xp="+140 XP",
         chest="Prochain coffre dans 2 parties", stars=1, items=[("basile/items/acc_Chef.png", "Toque")], coins="+64", double=True),
]

shots = [screen(d) for d in CASES]
sheet = Image.new("RGB", (1080 * 3 + 80, 1920), (20, 16, 40))
for i, im in enumerate(shots):
    sheet.paste(im.convert("RGB"), (i * 1120, 0))
shots[0].convert("RGB").save(os.path.join(OUT, "fin_de_partie.png"))
sheet.thumbnail((2400, 2400))
path = os.path.join(OUT, "fin_de_partie_3_cas.png")
sheet.save(path)
print(path, sheet.size)
print(f"{len(sp.TIGHT)} élément(s) trop serré(s)")
for t in sp.TIGHT:
    print("SERRÉ", t)
