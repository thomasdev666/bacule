"""
Aperçus de l'écran « Mon Basile » détaillé (sans Unity), avec les mêmes positions que UI/AvatarScreen.cs :
six grands onglets (visage, cheveux, tenue, accessoires, planche, emotes), leurs sous-onglets, la ligne de couleurs
et les cartes par rareté. Les images sont les vrais dessins du jeu (icônes des pièces, Basile debout).

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art          (ou « Exports/art basile » : seulement Mon Basile)
  python3 Tools/screens_preview_basile.py Exports/art docs/apercu

Comme les autres aperçus, il finit par le nombre d'éléments trop serrés (texte qui doit trop rétrécir pour tenir).
Garder les constantes ci-dessous synchronisées avec AvatarScreen.cs.
"""
import json
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ART, OUT = sys.argv[1], sys.argv[2]
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scene_preview as sp  # noqa: E402

os.makedirs(OUT, exist_ok=True)
W, H = sp.W, sp.H
at = sp.place
TIGHT = sp.TIGHT

# --- AvatarScreen.cs
UNIT = 100.0
STAGE_FEET_Y = -836.0
TABS_Y, TAB_W, TAB_H, TAB_STEP = -866.0, 158.0, 112.0, 170.0
CHIPS_Y, CHIP_H, CHIPS_WIDTH = -990.0, 68.0, 1032.0
COLORS_Y, GRID_TOP, GRID_TOP_NO_COLORS, GRID_TOP_ALONE = -1070.0, 1154.0, 1070.0, 990.0
COLUMNS, CARD_W, CARD_H, CARD_GAP = 4, 240.0, 284.0, 16.0
EMOTE_CARD_H, EMOTE_UNIT = 330.0, 38.0
GROUPS = [["Skin", "Face", "Eyes", "Brows", "Nose", "Mouth"], ["Hair", "Beard"], ["Top", "Bottom", "Shoes"],
          ["Accessory", "Eyewear", "Mark"], ["Plank"], ["Emote"]]
GROUP_NAMES = ["Visage", "Cheveux", "Tenue", "Accessoires", "Planche", "Emotes"]
TAB_NAMES = dict(Skin="Peau", Face="Forme", Eyes="Yeux", Brows="Sourcils", Nose="Nez", Mouth="Bouche", Hair="Coiffure", Beard="Barbe",
                 Top="Haut", Bottom="Bas", Shoes="Chaussures", Accessory="Chapeau", Eyewear="Lunettes", Mark="Détails",
                 Plank="Planche", Emote="Emotes")
# Champ de l'avatar que porte chaque onglet, et champ de sa couleur.
FIELD = dict(Skin="skin", Face="face", Eyes="eyes", Brows="brows", Nose="nose", Mouth="mouth", Hair="hair", Beard="beard", Top="top",
             Bottom="bottom", Shoes="shoe", Accessory="accessory", Eyewear="eyewear", Mark="mark", Emote="emote")
COLOR_FIELD = dict(Hair="hairColor", Top="topColor", Bottom="bottomColor", Shoes="shoeColor", Accessory="hatColor", Eyes="eyeColor",
                   Brows="browColor", Mouth="lipColor")
RARITY = dict(Common="#566089", Rare="#3A7BE0", Epic="#8A4BE8", Legendary="#E0A21E")
# Palette (Ui.cs)
INK, SOFT, HIGHLIGHT, PRIMARY, PLAY, ACCENT = "#F1EEFF", "#B8BEEA", "#7B5CFF", "#FF5A5F", "#5BD16E", "#FFC93C"
MIN_FONT = 44

CAT = json.load(open(os.path.join(ART, "basile", "catalogue.json"), encoding="utf-8"))
ITEMS = CAT["items"]
LOOKS = CAT["looks"]


def rgba(h, a=255):
    return sp.rgb(h) + (a,)


def sprite(name, box, border, tint=None):
    """Image découpée en neuf (sprites « @2x » ramenés à la taille de référence) ; les coins rétrécissent si la zone est petite."""
    im = sp.load(f"ui/{name}@2x.png")
    im = im.resize((im.width // 2, im.height // 2), Image.LANCZOS)
    l, t, r, b = box
    bl, bt, br, bb = border
    f = min(1.0, (r - l) / (bl + br), (b - t) / (bt + bb))
    if f < 1:
        im = im.resize((max(4, int(im.width * f)), max(4, int(im.height * f))), Image.LANCZOS)
        bl, bt, br, bb = [max(1, int(v * f)) for v in border]
    sp.nine(None if False else IMG[0], im, box, (bl, bt, br, bb), tint=tint)


IMG = [None]


def deep(box):
    sprite("deep", box, (62, 62, 62, 74))


def panel(box, tint):
    sprite("panel", box, (70, 70, 70, 70), tint=rgba(tint))


def soft_disc(img, box, color):
    """Art.SoftDisc : disque aux bords fondus."""
    l, t, r, b = [int(v) for v in box]
    w, h = r - l, b - t
    g = Image.new("L", (128, 128), 0)
    ImageDraw.Draw(g).ellipse((24, 24, 104, 104), fill=255)
    g = g.filter(ImageFilter.GaussianBlur(14)).resize((w, h), Image.LANCZOS)
    layer = Image.new("RGBA", (w, h), color[:3] + (0,))
    layer.putalpha(g.point(lambda v: int(v * color[3] / 255)))
    img.alpha_composite(layer, (l, t))


def ring(img, box, color, width):
    """Ui.Ring (RoundOutline) : contour autour d'un rond ou d'une carte."""
    l, t, r, b = box
    d = ImageDraw.Draw(img)
    if abs((r - l) - (b - t)) < 2 or (b - t) < 120 and (r - l) < 500 and (r - l) / (b - t) < 1.2:
        d.ellipse((l - width, t - width, r + width, b + width), outline=color, width=int(round(width)))
    else:
        d.rounded_rectangle((l - width / 2, t - width / 2, r + width / 2, b + width / 2), 46, outline=color, width=int(round(width)))


def label(img, text, box, size, color, align="mm", bold=False, wrap=False):
    """Ui.Label + FitText : taille d'au moins Ui.MinFont, puis le texte rétrécit (jusqu'à la moitié) pour tenir dans sa zone."""
    l, t, r, b = box
    base = max(MIN_FONT, size)
    d = ImageDraw.Draw(img)
    fit_h = min(base, int((b - t) / 1.18))
    s = fit_h
    while s > base // 2 and d.textlength(text, font=sp.font(s)) > (r - l):
        s -= 1
    if s < fit_h * 0.78 or d.textlength(text, font=sp.font(s)) > (r - l) + 2:
        TIGHT.append(f"texte « {text} » : zone de {int(r - l)} × {int(b - t)} px, taille {fit_h} -> {s}")
    x = {"l": l, "m": (l + r) / 2, "r": r}[align[0]]
    f = sp.font(s)
    d.text((x, (t + b) / 2), text, font=f, fill=sp.rgb(color), anchor=align[0] + "m",
           stroke_width=1 if bold else 0, stroke_fill=sp.rgb(color))


def tinted_icon(img, name, box, color, alpha=255):
    im = sp.load(f"ui/icon_{name}.png")
    im = ImageChops.multiply(im, Image.new("RGBA", im.size, sp.rgb(color) + (alpha,)))
    l, t, r, b = box
    s = int(min(r - l, b - t))
    img.alpha_composite(im.resize((s, s), Image.LANCZOS), (int((l + r) / 2 - s / 2), int((t + b) / 2 - s / 2)))


def paste_fit(img, im, box, alpha=1.0):
    """Image dans une zone, proportions gardées (preserveAspect)."""
    l, t, r, b = box
    k = min((r - l) / im.width, (b - t) / im.height)
    im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)
    if alpha < 1:
        im.putalpha(im.split()[3].point(lambda v: int(v * alpha)))
    img.alpha_composite(im, (int((l + r) / 2 - im.width / 2), int((t + b) / 2 - im.height / 2)))


def item_icon(key):
    return Image.open(os.path.join(ART, "basile", "items", key.replace(".", "_") + ".png")).convert("RGBA")


def child(parent, ax, ay, x, y, w, h, px=0.5, py=0.5):
    l, t, r, b = parent
    pw, ph = r - l, b - t
    cx = l + ax * pw + x - (px - 0.5) * w
    cy = t + (1 - ay) * ph - y + (py - 0.5) * h
    return (cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2)


def group_of(tab):
    for g, subs in enumerate(GROUPS):
        if tab in subs:
            return g
    return 0


def pieces(tab):
    return [i for i in ITEMS if i["tab"] == tab and not i["color"]]


def colors(tab, look):
    """AvatarScreen.TabColors : la barbe prend les couleurs des cheveux, le chapeau n'a des couleurs que s'il se teint."""
    if tab == "Beard":
        return [i for i in ITEMS if i["tab"] == "Hair" and i["color"]] if look["beard"] != 0 else None
    if tab == "Accessory" and not look["hatTintable"]:
        return None
    l = [i for i in ITEMS if i["tab"] == tab and i["color"]]
    return l or None


def worn(look, it, tab):
    if it["color"]:
        field = COLOR_FIELD["Hair" if tab == "Beard" else it["tab"]]
        return look[field] == it["value"]
    return look.get(FIELD.get(it["tab"], ""), -1) == it["value"]


def owns(look, it, tab, preview_key, n):
    """Profil d'exemple : tout ce qui est gratuit ou porté, et une pièce payante sur trois."""
    if it["key"] == preview_key:
        return False
    if it["unlock"] == "Free" or worn(look, it, tab):
        return True
    return it["unlock"] == "Coins" and n % 3 == 1


def condition(it):
    v = it["unlockValue"]
    return {"Level": f"Niv. {v}", "Score": f"{v:,}".replace(",", " ") + " pts", "DuelWins": f"{v} duels", "Season": f"Palier {v}",
            "Golden": "Basile doré", "Legends": "Légendes", "Chest": "Coffres"}.get(it["unlock"], "")


def footer(img, card, text, icon, color):
    bar = child(card, 0.5, 0, 0, 12, 216, 58, 0.5, 0)
    sp.pill(img, bar, color=(13, 8, 38, 140))
    left = 14
    if icon:
        box = child(bar, 0, 0.5, 14, 0, 36, 36, 0, 0.5)
        if icon == "Coin":
            tinted_icon(img, icon, box, ACCENT)
        else:
            sp.icon(img, icon, box)
        left = 54
    l, t, r, b = bar
    label(img, text, (l + left, t + 4, r - 12, b - 4), 32, color, bold=True)


def screen(name, look_name, tab, preview_key=None, coins="2 450"):
    look = LOOKS[look_name]
    img = Image.new("RGBA", (W, H), rgba("#1A1440"))
    IMG[0] = img
    # Fond : halo violet et rayons derrière le podium.
    soft_disc(img, at(0.5, 1, 0, -560, 1300, 1000), (122, 92, 255, 107))
    rays = sp.load("ui/rays.png").resize((1700, 1700))
    rays = ImageChops.multiply(rays, Image.new("RGBA", rays.size, (255, 255, 255, 15)))
    l, t, _, _ = at(0.5, 1, 0, -560, 1700, 1700)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    layer.paste(rays, (int(l), int(t)))
    img.alpha_composite(layer)

    sp.button(img, at(0, 1, 36, -36, 150, 156, 0, 1), "Dark", None, "Back", 60)
    sp.title(img, "Mon Basile", at(0.5, 1, 0, -112, 560, 120), 76)
    coin = at(1, 1, -36, -60, 250, 96, 1, 1)
    sprite("chip", coin, (46, 46, 46, 46))
    tinted_icon(img, "Coin", (coin[0] + 18, coin[1] + 19, coin[0] + 18 + 58, coin[3] - 19), ACCENT)
    sp.title(img, coins, (coin[0] + 86, coin[1], coin[2] - 26, coin[3]), 46, align="lm")

    # Podium et Basile.
    sx, sy = W / 2, -STAGE_FEET_Y
    soft_disc(img, (sx - 260, sy + 6 - 60, sx + 260, sy + 6 + 60), (10, 5, 31, 178))
    disc = (sx - 215, sy - 14 - 40, sx + 215, sy - 14 + 40)
    ImageDraw.Draw(img).ellipse(disc, fill=rgba("#3B2E8F"))
    ImageDraw.Draw(img).ellipse((disc[0] - 4, disc[1] - 4, disc[2] + 4, disc[3] + 4), outline=rgba(ACCENT), width=4)
    fig = Image.open(os.path.join(ART, "basile", f"debout_{look_name}.png")).convert("RGBA")
    k = UNIT / 200.0
    fig = fig.resize((int(fig.width * k), int(fig.height * k)), Image.LANCZOS)
    ground = CAT["standing"][2] * UNIT
    img.alpha_composite(fig, (int(sx - fig.width / 2), int(sy - 20 + ground - fig.height)))
    if preview_key:
        pv = at(0.5, 1, 0, -226, 300, 76)
        sp.pill(img, pv, color=rgba(HIGHLIGHT))
        sp.title(img, "Aperçu", (pv[0] + 16, pv[1] + 2, pv[2] - 16, pv[3] - 4), 40)

    # Saison (gauche) et boutique (droite).
    sp.button(img, at(0, 1, 40, -330, 150, 150, 0, 1), "#4F5FE0", None, "Star", 60)
    sp.title(img, "Palier 4", at(0, 1, 40, -488, 150, 52, 0, 1), 38, color=sp.rgb(ACCENT))
    bar = at(0, 1, 46, -544, 138, 20, 0, 1)
    sp.pill(img, bar, color=(43, 46, 66, 56))
    sp.pill(img, (bar[0], bar[1], bar[0] + 138 * 0.55, bar[3]), color=rgba(ACCENT))
    label(img, "Saison", at(0, 1, 40, -570, 150, 44, 0, 1), 30, SOFT)
    sp.button(img, at(1, 1, -40, -330, 150, 150, 1, 1), "#E0503A", None, "Bag", 60)
    label(img, "Boutique", at(1, 1, -40, -488, 150, 44, 1, 1), 30, SOFT)

    # Grands onglets.
    open_g = group_of(tab)
    x0 = -(len(GROUPS) - 1) * TAB_STEP * 0.5
    for g in range(len(GROUPS)):
        box = at(0.5, 1, x0 + g * TAB_STEP, TABS_Y, TAB_W, TAB_H, 0.5, 1)
        if g == open_g:
            panel(box, HIGHLIGHT)
        else:
            deep(box)
        ib = (box[0] + 12, box[1] + 10, box[2] - 12, box[3] - 10)
        if g == 0:
            paste_fit(img, Image.open(os.path.join(ART, "basile", f"portrait_{look_name}.png")).convert("RGBA"), ib)
        elif g == 4:
            paste_fit(img, sp.load("planches/apercu_0.png"), ib)
        elif g == 5:
            paste_fit(img, Image.open(os.path.join(ART, "basile", "onglet_emotes.png")).convert("RGBA"), ib)
        elif g == 1:
            paste_fit(img, Image.open(os.path.join(ART, "basile", "onglet_cheveux.png")).convert("RGBA"), ib)
        else:
            paste_fit(img, item_icon(["", "", "top.1", "acc.Cap"][g]), ib)
    sp.title(img, GROUP_NAMES[open_g], at(0, 1, 44, STAGE_FEET_Y + 96, 260, 64, 0, 1), 50, color=sp.rgb(INK), align="lm")

    # Sous-onglets.
    subs = GROUPS[open_g]
    if len(subs) > 1:
        gap, pad, per_char = 10.0, 44.0, 25.0
        ws = [pad + per_char * len(TAB_NAMES[s]) for s in subs]
        total = gap * (len(subs) - 1) + sum(ws)
        kk = min(1.0, CHIPS_WIDTH / total)
        cl, ct, cr, cb = at(0.5, 1, 0, CHIPS_Y, CHIPS_WIDTH, CHIP_H, 0.5, 1)
        x = (cl + cr) / 2 - total * kk / 2
        for s, w in zip(subs, ws):
            cw = w * kk
            box = (x, ct, x + cw, cb)
            on = s == tab
            sp.pill(img, box, color=rgba(HIGHLIGHT) if on else (13, 8, 38, 153))
            label(img, TAB_NAMES[s], (box[0] + 14, box[1] + 6, box[2] - 14, box[3] - 4), 44, "#FFFFFF" if on else SOFT, bold=True)
            x += (w + gap) * kk

    # Couleurs.
    cols = colors(tab, look) if tab in FIELD else None
    grid_top = GRID_TOP if cols else GRID_TOP_NO_COLORS if len(subs) > 1 else GRID_TOP_ALONE
    if cols:
        cl, ct, cr, cb = at(0.5, 1, 0, COLORS_Y, 1032, 72, 0.5, 1)
        step = min(86.0, 1032.0 / len(cols))
        size = min(70.0, step - 10.0)
        cx0 = (cl + cr) / 2 - (len(cols) - 1) * step * 0.5
        cy = (ct + cb) / 2
        d = ImageDraw.Draw(img)
        for n, it in enumerate(cols):
            on = worn(look, it, tab)
            s = size + 8 if on else size
            cx = cx0 + n * step
            box = (cx - s / 2, cy - s / 2, cx + s / 2, cy + s / 2)
            rw = 6 if on else 2.5
            d.ellipse((box[0] - rw, box[1] - rw, box[2] + rw, box[3] + rw), fill=(255, 255, 255, 255) if on else (0, 0, 0, 90))
            d.ellipse(box, fill=rgba(it["color"]))
            if it["key"] == "col.hat.0":
                tinted_icon(img, "Close", (box[0] + 16, box[1] + 16, box[2] - 16, box[3] - 16), "#2B2E42", 180)
            if not owns(look, it, tab, preview_key, n + 1 if it["unlock"] == "Coins" else 0):
                lb = (box[2] + 6 - 34, box[3] + 6 - 34, box[2] + 6, box[3] + 6)
                if it["unlock"] == "Coins":
                    tinted_icon(img, "Coin", lb, ACCENT)
                else:
                    sp.icon(img, "Lock", lb)

    # Cartes (la liste défile : on ne voit que ce qui tient à l'écran).
    area = (24, grid_top, W - 24, H - 20)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    IMG[0] = layer
    owned = total_n = 0
    grid_w = COLUMNS * CARD_W + (COLUMNS - 1) * CARD_GAP
    gx = (area[0] + area[2]) / 2 - grid_w / 2
    if tab == "Plank":
        cards = [dict(key=f"plank.{n}", name=nm, unlock="Free" if n == 0 else "Coins", unlockValue=pr, rarity=ra, color=None, tab="Plank", value=n)
                 for n, (nm, pr, ra) in enumerate([("Bois", 0, "Common"), ("Bonbon", 300, "Common"), ("Néon", 600, "Rare"), ("Glace", 900, "Rare"),
                                                   ("Arc-en-ciel", 1500, "Rare"), ("Lave", 2000, "Epic"), ("Galaxie", 3000, "Epic"), ("Or", 5000, "Epic")])]
    else:
        cards = pieces(tab)
    for n, it in enumerate(cards):
        total_n += 1
        is_worn = worn(look, it, tab) if tab != "Plank" else n == 0
        own = is_worn or (owns(look, it, tab, preview_key, n) if tab != "Plank" else n in (0, 1))
        if it["key"] == preview_key:
            is_worn = False
        owned += 1 if own else 0
        col, row = n % COLUMNS, n // COLUMNS
        l = gx + col * (CARD_W + CARD_GAP)
        ch = EMOTE_CARD_H if tab == "Emote" else CARD_H
        t = area[1] + 4 + row * (ch + CARD_GAP)
        if t > H:
            continue
        card = (l, t, l + CARD_W, t + ch)
        panel(card, RARITY[it["rarity"]])
        soft_disc(layer, child(card, 0.5, 1, 0, -40, 220, 120), (255, 255, 255, 36))
        if is_worn:
            ImageDraw.Draw(layer).rounded_rectangle((card[0] - 5, card[1] - 5, card[2] + 5, card[3] + 5), 40, outline=(255, 255, 255, 255), width=6)
        if tab == "Emote":
            em = Image.open(os.path.join(ART, "basile", f"emote_{it['key'].split('.')[1]}.png")).convert("RGBA")
            kk = EMOTE_UNIT / 120.0
            em = em.resize((int(em.width * kk), int(em.height * kk)), Image.LANCZOS)
            hx, hy = (card[0] + card[2]) / 2, card[3] - 114
            layer.alpha_composite(em, (int(hx - em.width / 2), max(0, int(hy + CAT["standing"][2] * EMOTE_UNIT - em.height))))
        elif tab == "Plank":
            pk = sp.load(f"planches/apercu_{n}.png")
            paste_fit(layer, pk.rotate(6, expand=True, resample=Image.BICUBIC), child(card, 0.5, 1, 0, -90, 210, 140))
        elif it["key"].endswith(".None") and tab != "Hair":
            tinted_icon(layer, "Close", child(card, 0.5, 1, 0, -88, 96, 96), "#FFFFFF", 153)
        else:
            paste_fit(layer, item_icon(it["key"]), child(card, 0.5, 1, 0, -88, 176 if tab == "Eyewear" else 156, 176 if tab == "Eyewear" else 156), 1.0 if own else 0.92)
        label(layer, it["name"], child(card, 0.5, 0, 0, 74, 228, 38, 0.5, 0), 30, INK)
        if is_worn:
            footer(layer, card, "Porté", "Check", PLAY)
        elif own:
            footer(layer, card, "Porter", None, INK)
        elif it["unlock"] == "Coins":
            footer(layer, card, f"{it['unlockValue']:,}".replace(",", " "), "Coin", ACCENT)
        else:
            footer(layer, card, condition(it), "Lock", SOFT)
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rectangle((0, area[1], W, area[3]), fill=255)
    img.alpha_composite(Image.composite(layer, Image.new("RGBA", (W, H), (0, 0, 0, 0)), mask))
    IMG[0] = img
    label(img, f"{owned} / {total_n}", at(1, 1, -44, STAGE_FEET_Y + 96, 260, 64, 1, 1), 44, SOFT, align="rm")

    path = os.path.join(OUT, f"basile_{name}.png")
    img.convert("RGB").save(path)
    return img


def sheet(name, shots):
    """Planche de plusieurs écrans côte à côte (pour les regarder d'un coup d'œil)."""
    k = 0.5
    w, h = int(W * k), int(H * k)
    out = Image.new("RGB", (len(shots) * (w + 20) + 20, h + 40), (16, 12, 40))
    for n, im in enumerate(shots):
        out.paste(im.convert("RGB").resize((w, h), Image.LANCZOS), (20 + n * (w + 20), 20))
    out.save(os.path.join(OUT, f"basile_{name}.png"))


if __name__ == "__main__":
    a = [screen("visage_yeux", "yeux", "Eyes"),
         screen("visage_bouche", "yeux", "Mouth"),
         screen("cheveux_coiffure", "tenue", "Hair"),
         screen("cheveux_barbe", "barbe", "Beard")]
    b = [screen("tenue_haut", "tenue", "Top"),
         screen("accessoires_chapeau", "chapeau", "Accessory"),
         screen("accessoires_lunettes", "barbe", "Eyewear", preview_key="acc.Aviators"),
         screen("emotes", "yeux", "Emote")]
    sheet("planche_visage_cheveux", a)
    sheet("planche_tenue_accessoires", b)
    print(f"{len(TIGHT)} élément(s) trop serré(s)")
    for t in TIGHT:
        print("  SERRÉ :", t)
