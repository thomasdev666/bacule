"""
Aperçu du cadeau du jour (GiftScreen, UI/MetaScreens.cs) : mêmes positions que le code, vrais dessins. Trois semaines
à thème côte à côte (1.7 : six semaines, objets pour Basile, XP de saison, protège-série). À garder synchronisé avec
le code (DayTile, WeekColor) et avec dailyGiftWeeks de bascule_tuning.json.

  python3 Tools/screens_preview_cadeau.py Exports/art docs/apercu
"""
import os
import sys

from PIL import Image

OUT = os.path.abspath(sys.argv[2])  # lu avant l'import : les autres aperçus relisent sys.argv
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_fin as fin  # noqa: E402  (ses images sont refaites au passage)

sp, v14, bz = fin.sp, fin.v14, fin.bz
W, H = sp.W, sp.H
child, text, tint = fin.child, fin.text, fin.tint
INK, SOFT, ACCENT, PRIMARY, PLAY, SECONDARY, PURPLE = "#F1EEFF", "#B8BEEA", "#FFC93C", "#FF5A5F", "#5BD16E", "#4A9BFF", "#A66CFF"
DONE, NOW, XP_BLUE = "#2E9E62", "#E08A1E", "#7DB8FF"
TILE, GAP = 262, 18
THEMES = {  # WeekName, WeekColor
    "style": ("Semaine style", PURPLE), "chests": ("Semaine des coffres", "#E07A1E"), "season": ("Semaine de saison", SECONDARY),
    "gold": ("Semaine en or", "#D9A100"), "plank": ("Semaine de la planche", "#2E9E62"), "surprise": ("Semaine surprise", PRIMARY),
}
RARITY = {"common": "#8D99AE", "rare": "#4A9BFF", "epic": "#A66CFF"}


def deep(img, box):
    bz.IMG[0] = img
    bz.sprite("deep", box, fin_border())


def fin_border():
    return (70, 70, 70, 70)


def panel(img, box, color):
    sp.card(img, box, tint=sp.rgb(color) + (255,))


def check(img, cx, cy):
    v14.disc(img, (cx - 32, cy - 32, cx + 32, cy + 32), sp.rgb("#5BD16E") + (255,))
    sp.icon(img, "Check", (cx - 21, cy - 21, cx + 21, cy + 21))


def visual(img, kind, d, box, big, done):
    """Le dessin d'une tuile : box est la zone du dessin."""
    l, t, r, b = box
    cx, cy = (l + r) / 2, (t + b) / 2
    if kind == "chest":
        w = r - l
        sp.mini_chest(img, cx - w / 2, cy, w)
    elif kind == "ticket":
        v14.disc(img, box, sp.rgb(PURPLE) + (255,))
        text(img, "?", (l, t - 8, r, b - 8), 96 if not big else 150, ACCENT)
    elif kind in ("item", "bigitem"):
        if done:
            img.alpha_composite(tint("ui/icon_Gift.png", ACCENT, int(r - l)), (int(l), int(t)))
        else:
            k = 270 / 180 if big else 190 / 122
            hw = (r - l) * k / 2
            v14.glow(img, (cx - hw * 0.62, cy - hw * 0.62, cx + hw * 0.62, cy + hw * 0.62), sp.rgb(RARITY[d["rarity"]]) + (140,), blur=int(hw * 0.38))
            fin.paste(img, sp.load(d["picture"]), box)
    elif kind == "xp":
        img.alpha_composite(tint("ui/icon_Star.png", XP_BLUE, int(r - l)), (int(l), int(t)))
    elif kind == "shield":
        img.alpha_composite(tint("ui/icon_Calendar.png", ACCENT, int(r - l)), (int(l), int(t)))
    elif kind == "plank":
        fin.paste(img, sp.load(d["picture"]), box)
    else:
        if big:
            fin.paste(img, sp.load("ui/coins_3.png"), box)
        else:
            img.alpha_composite(tint("ui/icon_Coin.png", ACCENT, int(r - l)), (int(l), int(t)))


def caption(kind, d, big):
    """(texte, couleur, taille, cerné) de la légende."""
    if kind == "coins":
        return (f"{d['coins']} pièces" if big else str(d["coins"])), ACCENT, 56 if big else 50, True
    if kind == "xp":
        return f"+{d['xp']} XP", XP_BLUE, 56 if big else 46, True
    name = {"chest": "Un coffre" if big else "Coffre", "ticket": "Surprise gratuite" if big else "Surprise", "shield": "Protège-série",
            "item": d.get("name") if big else "Objet", "bigitem": d.get("name") if big else "Objet", "plank": d.get("name")}[kind]
    return name, INK, 44 if big else 38, False


def screen(theme, days, today, after):
    c = sp.home_screen()
    img = c.img
    img.alpha_composite(Image.new("RGBA", (W, H), (26, 20, 51, 170)))
    cb = sp.place(0.5, 0.5, 0, 10, 960, 1430)
    deep(img, cb)
    text(img, "Cadeau du jour", child(cb, 0.5, 1, 0, -92, 880, 120), 84, ACCENT)
    name, color = THEMES[theme]
    pb = child(cb, 0.5, 1, 0, -178, 780, 64)
    sp.pill(img, pb, color=sp.rgb(color) + (255,))
    text(img, f"{name} · Jour {today}/7", (pb[0] + 28, pb[1] - 3, pb[2] - 28, pb[3] - 3), 38, "#FFFFFF")
    area = child(cb, 0.5, 1, 0, -220, 880, 840, 0.5, 1)
    for n, d in enumerate(days, start=1):
        kind = d["kind"]
        big = n == 7
        row, col = (n - 1) // 3, (n - 1) % 3
        w, h = (880, 250) if big else (TILE, TILE)
        x = 0 if big else (col - 1) * (TILE + GAP)
        y = -(2 * (TILE + GAP)) if big else -(row * (TILE + GAP))
        box = child(area, 0.5, 1, x, y, w, h, 0.5, 1)
        done, now, nxt = n < today, n == today, n == today + 1
        if now:
            v14.glow(img, (box[0] + w * 0.1, box[1] + h * 0.05, box[2] - w * 0.1, box[3] - h * 0.05), (255, 209, 77, 150), blur=50)
        if done or now:
            panel(img, box, DONE if done else NOW)
        else:
            deep(img, box)
        if (now or nxt) and not big:
            tg = child(box, 0.5, 1, 0, -40, w - 40, 54)
            sp.pill(img, tg, color=sp.rgb(PRIMARY if now else SECONDARY) + (255,))
            text(img, "Aujourd'hui" if now else "Demain", (tg[0] + 8, tg[1] - 3, tg[2] - 8, tg[3] - 3), 32, "#FFFFFF")
        elif big:
            lab = "Gros cadeau · Aujourd'hui" if now else "Gros cadeau · Demain" if nxt else "Jour 7 · Le gros cadeau"
            text(img, lab, child(box, 0, 1, 330, -46, 510, 56, 0, 0.5), 44, "#FFFFFF" if now else ACCENT if nxt else INK, align="lm", outline=now)
        else:
            text(img, f"Jour {n}", child(box, 0.5, 1, 0, -40, w - 20, 52), 40, INK, outline=False)
        cap, col_, size, outlined = caption(kind, d, big)
        if big:
            if kind == "plank":
                vb = child(box, 0, 0.5, 30, 0, 280, 100, 0, 0.5)
            else:
                vb = child(box, 0, 0.5, 170, 0, 180, 162 if kind == "chest" else 180)
            visual(img, kind, d, vb, True, done)
            text(img, cap, child(box, 0, 0.5, 330, -4, 510, 70 if outlined else 60, 0, 0.5), size, col_, align="lm", outline=outlined)
            if kind == "xp":
                text(img, "XP de saison", child(box, 0, 0.5, 330, -66, 510, 54, 0, 0.5), 40, SOFT, align="lm", outline=False)
            elif d.get("coins") and kind != "coins":
                pc = child(box, 0, 0.5, 332, -66, 56, 56, 0, 0.5)
                img.alpha_composite(tint("ui/icon_Coin.png", ACCENT, 56), (int(pc[0]), int(pc[1])))
                text(img, f"+{d['coins']}", child(box, 0, 0.5, 400, -66, 260, 66, 0, 0.5), 52, ACCENT, align="lm")
            if done:
                check(img, box[2] - 50, box[1] + 50)
        else:
            vs = 124 if kind == "chest" else 122 if kind in ("item", "bigitem") else 104 if kind == "ticket" else 100
            vb = child(box, 0.5, 0.5, 0, 14, vs, vs * 0.9 if kind == "chest" else vs)
            visual(img, kind, d, vb, False, done)
            if done:
                check(img, (box[0] + box[2]) / 2, box[3] - 44)
            else:
                text(img, cap, child(box, 0.5, 0, 0, 40, w - 24, 52), size, col_, outline=outlined)
    sp.button(img, child(cb, 0.5, 0, 0, 264, 760, 160), "Play", "Récupérer", "Gift", 60)
    today_d = days[today - 1]
    if today_d.get("coins") or today_d["kind"] == "chest":
        sp.button(img, child(cb, 0.5, 0, 0, 90, 600, 132), "Purple", "x2 en vidéo", "Film", 52)
    else:
        text(img, f"Ensuite : {THEMES[after][0]}", child(cb, 0.5, 0, 0, 96, 820, 60), 40, SOFT, outline=False)
    return img


def C(n): return dict(kind="coins", coins=n)
def K(kind, **kw): return dict(kind=kind, **kw)


CASES = [
    ("style", [C(40), K("item", picture="basile/items/acc_Beret.png", rarity="common"), C(60), K("chest"), K("ticket"), C(100),
               K("bigitem", picture="basile/items/acc_Aviators.png", rarity="rare", name="Lunettes aviateur", coins=100)], 2, "chests"),
    ("season", [K("xp", xp=40), C(50), K("xp", xp=60), K("chest"), K("xp", xp=80), K("ticket"), K("xp", xp=240)], 5, "gold"),
    ("chests", [K("chest"), C(50), K("chest"), C(80), K("chest"), K("shield"), K("chest", coins=300)], 7, "season"),
]

if __name__ == "__main__":
    shots = [screen(*c) for c in CASES]
    sheet = Image.new("RGB", (1080 * 3 + 80, 1920), (20, 16, 40))
    for i, im in enumerate(shots):
        sheet.paste(im.convert("RGB"), (i * 1120, 0))
    shots[0].convert("RGB").save(os.path.join(OUT, "cadeau_du_jour.png"))
    sheet.thumbnail((2400, 2400))
    path = os.path.join(OUT, "cadeau_du_jour_3_semaines.png")
    sheet.save(path)
    print(path, sheet.size)
    print(f"{len(sp.TIGHT)} élément(s) trop serré(s)")
    for t in sp.TIGHT:
        print("SERRÉ", t)
