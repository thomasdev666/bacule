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
STAGE_FEET_Y = -818.0
TABS_Y, TAB_W, TAB_H, TAB_STEP = -866.0, 158.0, 112.0, 170.0
CHIPS_Y, CHIP_H, CHIPS_WIDTH = -990.0, 68.0, 988.0
COLORS_Y, COLORS_H, COLORS_WIDTH, COLOR_STEP, COLOR_SIZE, COLOR_EDGE, COLORS_SOFT = -1072.0, 80.0, 1080.0, 86.0, 70.0, 84.0, 44
SORT_W, SORT_GAP = 216.0, 12.0  # bouton de tri, au bout de la ligne des sous-onglets
GRID_TOP, GRID_TOP_NO_COLORS, GRID_TOP_ALONE = 1146.0, 1054.0, 974.0
GRID_PAD, GRID_FOOT, SCROLL_FADE = 32, 90, 30
COLUMNS, CARD_W, CARD_H, CARD_GAP = 4, 240.0, 284.0, 16.0
EMOTE_CARD_H, EMOTE_UNIT = 336.0, 38.0
FOOT_W, FOOT_H, FOOT_Y, NAME_W, NAME_H, NAME_Y = 200.0, 52.0, 20.0, 208.0, 38.0, 76.0
FOOT_FONT, NAME_FONT = 32, 28
ICON_Y, ICON_BOX = -92.0, 150.0
FRAME_OUT, FRAME_CORNER = 5.0, 58.0   # cadre « portée » / « essayée » : Stretch(-5) et coins de 58 px
TRIED_FRAME = "#9C84FF"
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


def text_width(text, size):
    """Text.preferredWidth : largeur du texte sur une ligne, à cette taille."""
    return ImageDraw.Draw(IMG[0] or Image.new("RGBA", (4, 4))).textlength(text, font=sp.font(size))


def label(img, text, box, size, color, align="mm", exact=False, strict=False):
    """
    Ui.Label + FitText : taille d'au moins Ui.MinFont, puis le texte rétrécit (jusqu'à la moitié) pour tenir dans sa zone.
    exact : taille fixée par le code après la création (noms et bandeaux des cartes). Le texte n'a jamais de faux gras : la
    police est déjà grasse. strict : nom de carte, qui doit garder sa taille à 10 % près (au-delà : « SERRÉ »).
    Sur une ligne, FitText garde 3 % de marge dans la zone.
    """
    l, t, r, b = box
    base = size if exact else max(MIN_FONT, size)
    d = ImageDraw.Draw(img)
    fit_h = min(base, int((b - t) / 1.18))
    s = fit_h
    room = (r - l) * 0.97
    while s > max(18, base // 2) and d.textlength(text, font=sp.font(s)) > room:
        s -= 1
    if s < fit_h * (0.9 if strict else 0.78) or d.textlength(text, font=sp.font(s)) > (r - l) + 2:
        TIGHT.append(f"texte « {text} » : zone de {int(r - l)} × {int(b - t)} px, taille {fit_h} -> {s}")
    x = {"l": l, "m": (l + r) / 2, "r": r}[align[0]]
    d.text((x, (t + b) / 2), text, font=sp.font(s), fill=sp.rgb(color), anchor=align[0] + "m")


def round_box(img, box, color, corner):
    """Image « pilule » découpée en neuf avec des coins de la taille voulue (pixelsPerUnitMultiplier = 46 / corner)."""
    p = sp.load("ui/pill@2x.png")
    f = corner / 92.0
    p = p.resize((max(4, int(p.width * f)), max(4, int(p.height * f))), Image.LANCZOS)
    p = ImageChops.multiply(p, Image.new("RGBA", p.size, color))
    k = int(min(corner, p.width // 2 - 1, p.height // 2 - 1))
    sp.nine(img, p, box, (k, k, k, k))


def soft_mask(box, soft_x=0, soft_y=0):
    """RectMask2D avec fondu (softness) : opaque au milieu, transparent en ligne droite sur les bords."""
    l, t, r, b = [int(round(v)) for v in box]
    m = Image.new("L", (W, H), 0)
    px = m.load()
    for y in range(max(0, t), min(H, b)):
        ay = 1.0 if soft_y <= 0 else max(0.0, min(1.0, (y - t + 0.5) / soft_y, (b - y - 0.5) / soft_y))
        if soft_x <= 0:
            ImageDraw.Draw(m).line((l, y, r - 1, y), fill=int(255 * ay))
            continue
        for x in range(max(0, l), min(W, r)):
            ax = max(0.0, min(1.0, (x - l + 0.5) / soft_x, (r - x - 0.5) / soft_x))
            px[x, y] = int(255 * ax * ay)
    return m


def masked(img, layer, mask):
    img.alpha_composite(Image.composite(layer, Image.new("RGBA", (W, H), (0, 0, 0, 0)), mask))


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


def by_key(key):
    return next(i for i in ITEMS if i["key"] == key)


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


def footer(img, card, text, icon, color, fill=None):
    """AvatarScreen.Footer : bandeau d'une ligne, icône et texte groupés au milieu (toujours le même écart)."""
    bar = child(card, 0.5, 0, 0, FOOT_Y, FOOT_W, FOOT_H, 0.5, 0)
    sp.pill(img, bar, color=rgba(fill) if fill else (13, 8, 38, 140))
    icon_size, gap, side = 34.0, 8.0, 12.0
    lead = icon_size + gap if icon else 0.0
    text_w = min(text_width(text, FOOT_FONT) * 1.04 + 2, FOOT_W - 2 * side - lead)
    x = -(lead + text_w) * 0.5
    if icon:
        box = child(bar, 0.5, 0.5, x, 0, icon_size, icon_size, 0, 0.5)
        if icon == "Coin":
            tinted_icon(img, icon, box, ACCENT)
        else:
            sp.icon(img, icon, box)
    label(img, text, child(bar, 0.5, 0.5, x + lead, 0, text_w, FOOT_H - 4, 0, 0.5), FOOT_FONT, color, exact=True)


def is_none(it):
    """AvatarScreen.IsNone : la carte à croix, qui retire la pièce portée."""
    return it["key"].endswith(".None") and it["tab"] != "Hair"


def item_footer(img, card, it, is_worn, own, tried):
    """AvatarScreen.ItemFooter."""
    none = is_none(it)
    if is_worn:
        footer(img, card, "Sans" if none else "Porté", "Check", PLAY)
    elif own:
        footer(img, card, "Retirer" if none else "Porter", None, INK)
    elif it["unlock"] == "Coins":
        footer(img, card, f"{it['unlockValue']:,}".replace(",", " "), "Coin", "#2B2440" if tried else ACCENT, ACCENT if tried else None)
    else:
        footer(img, card, condition(it), "Lock", INK, HIGHLIGHT if tried else None)


def color_row(img, cols, shown, tab, preview_key):
    """AvatarScreen.BuildColors : pastilles de taille fixe ; trop nombreuses, la rangée glisse sous les bords en fondu."""
    span = (len(cols) - 1) * COLOR_STEP
    width = max(COLORS_WIDTH, span + 2 * COLOR_EDGE)
    slides = width > COLORS_WIDTH
    x0 = COLOR_EDGE if slides else (COLORS_WIDTH - span) * 0.5
    chosen = x0
    for n, it in enumerate(cols):
        if worn(shown, it, tab):
            chosen = x0 + n * COLOR_STEP
    scroll = max(0.0, min(chosen - COLORS_WIDTH * 0.5, width - COLORS_WIDTH))
    cl, ct, cr, cb = at(0.5, 1, 0, COLORS_Y, COLORS_WIDTH, COLORS_H, 0.5, 1)
    cy = (ct + cb) / 2
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    big = 4  # dessiné quatre fois plus grand puis réduit : bords lisses
    for n, it in enumerate(cols):
        cx = cl + x0 + n * COLOR_STEP - scroll
        if cx < -60 or cx > W + 60:
            continue
        on = worn(shown, it, tab)
        outer = COLOR_SIZE + 6
        dot = Image.new("RGBA", (int(outer * big), int(outer * big)), (0, 0, 0, 0))
        d = ImageDraw.Draw(dot)

        def disc(size, color):
            m = (outer - size) / 2 * big
            d.ellipse((m, m, outer * big - m, outer * big - m), fill=color)

        disc(outer, (255, 255, 255, 255) if on else (255, 255, 255, 61))
        if on:
            disc(COLOR_SIZE - 6, rgba("#1A1440"))
        size = COLOR_SIZE - 16 if on else COLOR_SIZE
        disc(size, rgba(it["color"]))
        dot = dot.resize((int(outer), int(outer)), Image.LANCZOS)
        layer.alpha_composite(dot, (int(round(cx - outer / 2)), int(round(cy - outer / 2))))
        if it["key"] == "col.hat.0":
            tinted_icon(layer, "Close", (cx - 18, cy - 18, cx + 18, cy + 18), "#2B2E42", 180)
        if not owns(shown, it, tab, preview_key, n + 1 if it["unlock"] == "Coins" else 0):
            lb = (cx + 14 - 15, cy + 14 - 15, cx + 14 + 15, cy + 14 + 15)
            if it["unlock"] == "Coins":
                tinted_icon(layer, "Coin", lb, ACCENT)
            else:
                sp.icon(layer, "Lock", lb)
    masked(img, layer, soft_mask((cl, ct, cr, cb), soft_x=COLORS_SOFT))


def chips(img, subs, tab, sort_label="Style"):
    """AvatarScreen.BuildChips : largeur de chaque pastille = largeur de son nom + la même marge pour toutes."""
    gap, min_pad, max_pad = 10.0, 17.0, 34.0
    ws = [text_width(TAB_NAMES[s], MIN_FONT) for s in subs]
    sort = "Skin" not in subs  # AvatarScreen.SortShown
    width = CHIPS_WIDTH - (SORT_W + SORT_GAP if sort else 0)
    room = width - gap * (len(subs) - 1)
    pad = max(min_pad, min(max_pad, (room - sum(ws)) / (2 * len(subs))))
    total = sum(ws) + 2 * pad * len(subs) + gap * (len(subs) - 1)
    kk = min(1.0, width / total)
    cl, ct, cr, cb = at(0.5, 1, 0, CHIPS_Y, CHIPS_WIDTH, CHIP_H, 0.5, 1)
    x = cl if sort else (cl + cr) / 2 - total * kk / 2
    if sort:
        # Bouton de tri : pastille discrète, trois barres et le nom du tri. Dessinée à part pour garder la transparence.
        lay = Image.new("RGBA", img.size, (0, 0, 0, 0))
        sb = (cr - SORT_W, ct, cr, cb)
        d = ImageDraw.Draw(lay)
        d.rounded_rectangle(sb, radius=CHIP_H / 2, fill=(13, 8, 38, 89), outline=(255, 255, 255, 56), width=3)
        for n in range(3):
            y = (ct + cb) / 2 - 11 + 11 * n
            d.rectangle((sb[0] + 24, y - 2.5, sb[0] + 24 + 28 - 9 * n, y + 2.5), fill=rgba(SOFT))
        img.alpha_composite(lay)
        label(img, sort_label, (sb[0] + 58, sb[1] + 4, sb[2] - 16, sb[3] - 6), 44, SOFT)
    for s, w in zip(subs, ws):
        cw = (w + 2 * pad) * kk
        box = (x, ct, x + cw, cb)
        on = s == tab
        sp.pill(img, box, color=rgba(HIGHLIGHT) if on else (13, 8, 38, 153))
        label(img, TAB_NAMES[s], (box[0] + 8, box[1] + 4, box[2] - 8, box[3] - 6), 44, "#FFFFFF" if on else SOFT)
        x += cw + gap * kk


def reveal(scroll, row, cell, rows, view):
    """AvatarScreen.Reveal : la liste glisse, s'il le faut, pour montrer en entier la carte de la pièce essayée."""
    top = GRID_PAD + row * (cell + CARD_GAP)
    content = GRID_PAD + rows * cell + (rows - 1) * CARD_GAP + GRID_FOOT
    most = max(0.0, content - view)
    return max(min(top + cell + GRID_FOOT - view, most), min(scroll, max(0.0, top - GRID_PAD)))


def screen(name, look_name, tab, preview_key=None, coins="2 450", really_worn=None, sort_label="Style"):
    """
    look_name : le Basile montré sur le podium. preview_key : pièce essayée (pas encore au joueur), que ce Basile porte ;
    really_worn : la pièce du même onglet que le joueur porte vraiment pendant cet essai.
    """
    shown = LOOKS[look_name]
    mine = dict(shown)
    if really_worn:
        mine[FIELD[tab]] = by_key(really_worn)["value"]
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
    coin = at(1, 1, -36, -60, 300, 96, 1, 1)
    sprite("chip", coin, (46, 46, 46, 46))
    tinted_icon(img, "Coin", (coin[0] + 18, coin[1] + 19, coin[0] + 18 + 58, coin[3] - 19), ACCENT)
    sp.title(img, coins, (coin[0] + 82, coin[1], coin[2] - 26, coin[3]), 42, align="lm")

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

    # Saison (gauche) : le nom du bouton, puis le palier et sa barre. Boutique (droite).
    sp.button(img, at(0, 1, 40, -330, 150, 150, 0, 1), "#4F5FE0", None, "Star", 60)
    label(img, "Saison", at(0, 1, 40, -488, 150, 44, 0, 1), 30, SOFT)
    sp.title(img, "Palier 4", at(0, 1, 40, -536, 150, 52, 0, 1), 38, color=sp.rgb(ACCENT))
    bar = at(0, 1, 46, -594, 138, 20, 0, 1)
    sp.pill(img, bar, color=(255, 255, 255, 61))
    sp.pill(img, (bar[0], bar[1], bar[0] + 138 * 0.55, bar[3]), color=rgba(ACCENT))
    sp.button(img, at(1, 1, -40, -330, 150, 150, 1, 1), "#E0503A", None, "Bag", 60)
    label(img, "Boutique", at(1, 1, -40, -488, 150, 44, 1, 1), 30, SOFT)

    # Grands onglets : l'icône reste au-dessus de la lèvre sombre du bouton.
    open_g = group_of(tab)
    x0 = -(len(GROUPS) - 1) * TAB_STEP * 0.5
    for g in range(len(GROUPS)):
        box = at(0.5, 1, x0 + g * TAB_STEP, TABS_Y, TAB_W, TAB_H, 0.5, 1)
        if g == open_g:
            panel(box, HIGHLIGHT)
        else:
            deep(box)
        ib = (box[0] + 12, box[1] + 11, box[2] - 12, box[3] - 22)
        if g == 0:
            paste_fit(img, Image.open(os.path.join(ART, "basile", f"portrait_{look_name}.png")).convert("RGBA"), ib)
        elif g == 4:
            paste_fit(img, sp.load("planches/apercu_0.png"), ib)
        elif g == 3:
            paste_fit(img, item_icon("acc.Cap"), ib)
        else:
            paste_fit(img, Image.open(os.path.join(ART, "basile", ["", "onglet_cheveux", "onglet_tenue", "", "", "onglet_emotes"][g] + ".png")).convert("RGBA"), ib)
    sp.title(img, GROUP_NAMES[open_g], at(0, 1, 44, STAGE_FEET_Y + 96, 260, 64, 0, 1), 50, color=sp.rgb(INK), align="lm")

    subs = GROUPS[open_g]
    cols = colors(tab, shown) if tab in FIELD else None
    grid_top = GRID_TOP if cols else GRID_TOP_NO_COLORS if len(subs) > 1 else GRID_TOP_ALONE

    # Cartes (la liste défile : on ne voit que ce qui tient à l'écran).
    area = (24, grid_top, W - 24, H)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    IMG[0] = layer
    owned = total_n = 0
    grid_w = COLUMNS * CARD_W + (COLUMNS - 1) * CARD_GAP
    gx = (area[0] + area[2]) / 2 - grid_w / 2
    if tab == "Plank":
        cards = [dict(key=f"plank.{n}", name=nm, card=nm, unlock="Free" if n == 0 else "Coins", unlockValue=pr, rarity=ra, color=None, tab="Plank", value=n)
                 for n, (nm, pr, ra) in enumerate([("Bois", 0, "Common"), ("Bonbon", 300, "Common"), ("Néon", 600, "Rare"), ("Glace", 900, "Rare"),
                                                   ("Arc-en-ciel", 1500, "Rare"), ("Lave", 2000, "Epic"), ("Galaxie", 3000, "Epic"), ("Or", 5000, "Epic")])]
    else:
        cards = pieces(tab)
    ch = EMOTE_CARD_H if tab == "Emote" else CARD_H
    scroll = 0.0
    if preview_key:
        n = next(n for n, it in enumerate(cards) if it["key"] == preview_key)
        scroll = reveal(0.0, n // COLUMNS, ch, (len(cards) + COLUMNS - 1) // COLUMNS, area[3] - area[1])
    for n, it in enumerate(cards):
        total_n += 1
        tried = it["key"] == preview_key
        is_worn = (worn(mine, it, tab) if tab != "Plank" else n == 0) and not tried
        own = is_worn or (owns(mine, it, tab, preview_key, n) if tab != "Plank" else n in (0, 1))
        owned += 1 if own else 0
        col, row = n % COLUMNS, n // COLUMNS
        l = gx + col * (CARD_W + CARD_GAP)
        t = area[1] + GRID_PAD + row * (ch + CARD_GAP) - scroll
        if t > H or t + ch < area[1]:
            continue
        card = (l, t, l + CARD_W, t + ch)
        if is_worn or tried:
            # Cadre derrière la carte : blanc = portée, violet = essayée sur le podium.
            round_box(layer, (card[0] - FRAME_OUT, card[1] - FRAME_OUT, card[2] + FRAME_OUT, card[3] + FRAME_OUT),
                      rgba(TRIED_FRAME) if tried else (255, 255, 255, 255), FRAME_CORNER)
        panel(card, RARITY[it["rarity"]])
        soft_disc(layer, child(card, 0.5, 1, 0, -40, 220, 120), (255, 255, 255, 36))
        if tab == "Emote":
            em = Image.open(os.path.join(ART, "basile", f"emote_{it['key'].split('.')[1]}.png")).convert("RGBA")
            kk = EMOTE_UNIT / 120.0
            em = em.resize((int(em.width * kk), int(em.height * kk)), Image.LANCZOS)
            hx, hy = (card[0] + card[2]) / 2, card[3] - 120
            layer.alpha_composite(em, (int(hx - em.width / 2), max(0, int(hy + CAT["standing"][2] * EMOTE_UNIT - em.height))))
        elif tab == "Plank":
            pk = sp.load(f"planches/apercu_{n}.png")
            paste_fit(layer, pk.rotate(6, expand=True, resample=Image.BICUBIC), child(card, 0.5, 1, 0, ICON_Y, 196, 140))
        elif is_none(it):
            tinted_icon(layer, "Close", child(card, 0.5, 1, 0, ICON_Y, 96, 96), "#FFFFFF", 153)
        else:
            # Les lunettes, larges et basses, prennent toute la largeur ; pas le monocle, aussi haut que large.
            box = 176 if tab == "Eyewear" and it["key"] != "acc.Monocle" else ICON_BOX
            paste_fit(layer, item_icon(it["key"]), child(card, 0.5, 1, 0, ICON_Y, box, box), 1.0 if own else 0.92)
        label(layer, it["card"], child(card, 0.5, 0, 0, NAME_Y, NAME_W, NAME_H, 0.5, 0), NAME_FONT, INK, exact=True, strict=True)
        if tab == "Plank":
            if is_worn:
                footer(layer, card, "Porté", "Check", PLAY)
            elif own:
                footer(layer, card, "Porter", None, INK)
            else:
                footer(layer, card, f"{it['unlockValue']:,}".replace(",", " "), "Coin", ACCENT)
        else:
            item_footer(layer, card, it, is_worn, own, tried)
    # Ui.Scroll : bords de la liste en fondu (RectMask2D), puis le voile du bas, qui la fond dans la nuit.
    masked(img, layer, soft_mask(area, soft_y=SCROLL_FADE))
    IMG[0] = img
    veil = sp.load("ui/fade.png").transpose(Image.FLIP_TOP_BOTTOM).resize((W, GRID_FOOT), Image.BILINEAR)
    veil = ImageChops.multiply(veil, Image.new("RGBA", veil.size, rgba("#1A1440")))
    img.alpha_composite(veil, (0, H - GRID_FOOT))

    if len(subs) > 1:
        chips(img, subs, tab, sort_label)
    if cols:
        color_row(img, cols, shown, tab, preview_key)
    label(img, f"{owned} / {total_n}", at(1, 1, -44, STAGE_FEET_Y + 96, 260, 64, 1, 1), 44, SOFT, align="rm")

    path = os.path.join(OUT, f"basile_{name}.png")
    img.convert("RGB").save(path)
    return img


def check_all():
    """Tous les noms de carte et tous les bandeaux du catalogue (pas seulement ceux des écrans dessinés) doivent tenir."""
    IMG[0] = scratch = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    card = (0, 0, CARD_W, CARD_H)
    for it in ITEMS:
        if it["color"] or it["tab"] == "Plank":
            continue
        label(scratch, it["card"], child(card, 0.5, 0, 0, NAME_Y, NAME_W, NAME_H, 0.5, 0), NAME_FONT, INK, exact=True, strict=True)
        item_footer(scratch, card, it, False, False, False)
    for text, icon in (("Porté", "Check"), ("Porter", None), ("Retirer", None), ("Sans", "Check"), ("Vidéos", "Film")):
        footer(scratch, card, text, icon, INK)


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
         # Le joueur porte les Solaires et essaie les Aviateur (pas encore à lui) : le podium les montre, la liste glisse
         # jusqu'à leur carte, cadre violet ; la carte des Solaires reste « Porté ».
         screen("accessoires_lunettes", "barbe", "Eyewear", preview_key="acc.Aviators", really_worn="acc.Sunglasses"),
         screen("emotes", "yeux", "Emote")]
    sheet("planche_visage_cheveux", a)
    sheet("planche_tenue_accessoires", b)
    # Écrans de contrôle en plus : les autres sous-onglets et la planche.
    c = [screen("tenue_bas", "tenue", "Bottom"),
         screen("tenue_chaussures", "tenue", "Shoes"),
         screen("accessoires_details", "chapeau", "Mark"),
         screen("planche", "yeux", "Plank")]
    sheet("planche_autres", c)
    check_all()
    print(f"{len(TIGHT)} élément(s) trop serré(s)")
    for t in TIGHT:
        print("  SERRÉ :", t)
