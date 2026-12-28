"""
Aperçus des écrans de la 1.5 (sans Unity), avec les mêmes positions que le code de l'interface
(UI/DuelScreens.cs, UI/LeagueScreens.cs, UI/Screens.cs) :
- duel : entrée avec la carte de ligue et « Duel classé », recherche d'un adversaire, fantôme proposé ;
- ligue : classement par division, fin de semaine, résultat d'un duel classé ;
- amis : profil d'un joueur du classement, demande d'ami ;
- coffre à rareté (UI/MetaScreens.cs ChestScreen) : la rareté monte tape après tape, puis il s'ouvre.

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art
  python3 Tools/screens_preview_v15.py Exports/art docs/apercu
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ART, OUT = sys.argv[1], sys.argv[2]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_v14 as v14  # noqa: E402  (relit sys.argv : mêmes arguments)

sp = v14.sp
W, H = sp.W, sp.H
at, child, c, hexc, disc, portrait, glow, rays, masked = v14.at, v14.child, v14.c, v14.hexc, v14.disc, v14.portrait, v14.glow, v14.rays, v14.masked
INK, MUTED = v14.INK, v14.MUTED
SOFT, SKY, CREAM = sp.rgb("#D8E9FF"), sp.rgb("#BFE0FF"), sp.rgb("#FFE9A8")
NIGHT = "#2B1B54"
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bascule", "Resources", "Fonts")
FONT = os.path.join(FONTS, "LilitaOne-Regular.ttf")
FONT_LABEL = next(os.path.join(FONTS, f) for f in sorted(os.listdir(FONTS)) if f.endswith(".ttf") and "Lilita" not in f)

# Divisions (LeagueUi) : couleur, couleur foncée, symbole, nom.
DIV = [
    ("#FFC93C", "#B8720A", "Crown", "Légende"),
    ("#B07BFF", "#5B2DB5", "Star", "Élite"),
    ("#4AA8FF", "#1B5FB8", "Swords", "Challenger"),
    ("#8FA3BF", "#4A5A75", "Flame", "Espoir"),
]
# Bilan des duels (DuelUi.Record) : couleurs sur fond sombre, puis sur carte claire.
REC, REC_DARK = ("#5BE07A", "#B9C3DA", "#FF7A7F"), ("#1F9A45", "#7A8399", "#D93B45")


def record(img, box, v, d, size, n=None, dark=False, align="mm", outline=True, before=()):
    """Texte à balises : « 24 V · 3 N · 15 D » en couleurs sur une ligne ; signale « SERRÉ » s'il dépasse sa zone."""
    a, g, b = REC_DARK if dark else REC
    parts = list(before) + [(f"{v} V", a), ("  ·  ", g)] + ([(f"{n} N", g), ("  ·  ", g)] if n is not None else []) + [(f"{d} D", b)]
    font = ImageFont.truetype(FONT if outline else FONT_LABEL, size)
    ws = [font.getlength(t) for t, _ in parts]
    if sum(ws) > box[2] - box[0]:
        sp.TIGHT.append(f"bilan {v}-{d} ({sum(ws):.0f} px pour {box[2] - box[0]:.0f})")
    x = box[0] if align == "lm" else (box[0] + box[2] - sum(ws)) / 2
    for (t, col), w in zip(parts, ws):
        sp.title(img, t, (x, box[1], x + w + size, box[3]), size, color=sp.rgb(col), align="lm", outline=outline)
        x += w


MEDALS = ("#FFC93C", "#C9D3E3", "#E08A4F")


def badge(img, box, d, halo=True):
    """LeagueUi.MakeBadge : le blason de la division (UiArtist.LeagueCrest) sur un halo de sa couleur."""
    tint = DIV[d][0]
    l, t, r, b = box
    size = r - l
    if halo:
        g = size * 0.175
        glow(img, (l - g, t - g, r + g, b + g), sp.rgb(tint) + (128,), blur=int(size * 0.3))
    k = size * 0.08
    crest = sp.load(f"ui/crest_{d}.png").resize((int(size + 2 * k), int(size + 2 * k)), Image.LANCZOS)
    img.alpha_composite(crest, (int(l - k), int(t - k)))


def league_card(img, box, d, line, reset):
    """Carte « ma ligue » de l'entrée du duel (DuelLobbyScreen.BuildChoice)."""
    sp.card(img, box, tint=hexc(NIGHT))
    badge(img, child(box, 0, 0.5, 106, 0, 140, 140), d)
    sp.title(img, "Division " + DIV[d][3], child(box, 0, 0.5, 200, 56, 440, 60, 0, 0.5), 50, color=sp.rgb(DIV[d][0]), align="lm")
    # Ligne sur deux lignes au plus (Text en Wrap), 32 px : coupée comme Unity, au dernier mot qui tient dans 440 px.
    lb = child(box, 0, 0.5, 200, -4, 440, 74, 0, 0.5)
    words, lines, cur = line.split(), [], ""
    for w in words:
        t = (cur + " " + w).strip()
        if ImageDraw.Draw(img).textlength(t, font=sp.font(32)) <= lb[2] - lb[0] or not cur:
            cur = t
        else:
            lines.append(cur); cur = w
    lines.append(cur)
    if len(lines) > 2:
        sp.TIGHT.append(f"ligne de la carte de ligue : {len(lines)} lignes")
    for k, ln in enumerate(lines[:2]):
        y = (lb[1] + lb[3]) / 2 + (k - (len(lines[:2]) - 1) / 2) * 33
        sp.title(img, ln, (lb[0], y - 18, lb[2], y + 18), 32, color=CREAM, align="lm")
    sp.title(img, reset, child(box, 0, 0.5, 200, -64, 440, 40, 0, 0.5), 28, color=SKY, align="lm")
    sp.button(img, child(box, 1, 0.5, -24, 0, 330, 124, 1, 0.5), "Accent", "Classement", "Trophy", 36)


def duel_choice():
    s = v14.backdrop(200)
    img = s.img
    v14.back_and_header(img, "Duel en direct")
    v14.vs_banner(img, 12)
    league_card(img, at(0.5, 1, 0, -722, 1000, 190, 0.5, 1), 1, "4e · 135 points", "Fin de la semaine dans 2 j 5 h")
    sp.button(img, at(0.5, 1, 0, -936, 1000, 180, 0.5, 1), "Play", "DUEL CLASSÉ", "Swords", 70)
    sp.title(img, "Un adversaire trouvé tout seul · +30 points la victoire", at(0.5, 1, 0, -1150, 980, 50), 34, color=SOFT)
    sp.title(img, "Défie un ami", at(0, 1, 50, -1236, 700, 70, 0, 0.5), 52, color=c("Accent"), align="lm")
    sp.button(img, at(1, 1, -40, -1236, 104, 104, 1, 0.5), "Play", None, "Plus", 44)
    top = 1296
    for i, (n, h) in enumerate([("Léa", 14)]):
        v14.friend_row(img, (40, top + i * 146, W - 40, top + i * 146 + 132), n, h, "Défier")
    sp.title(img, "Ou avec un code", at(0.5, 0, 0, 342, 900, 60), 42, color=SKY)
    sp.button(img, at(0.5, 0, -245, 200, 470, 150), "Purple", "Créer un code", "Plus", 50)
    sp.button(img, at(0.5, 0, 245, 200, 470, 150), "Secondary", "J'ai un code", "Play", 50)
    return s


def duel_search(progress=0.45):
    s = v14.backdrop(200)
    img = s.img
    v14.back_and_header(img, "Duel en direct")
    v14.vs_banner(img, 12, None, "Adversaire", ring=True)
    sp.title(img, "Recherche d'un adversaire…", at(0.5, 1, 0, -830, 960, 100), 64)
    sp.title(img, "Duel classé · les points comptent pour ta ligue", at(0.5, 1, 0, -920, 900, 70), 40, color=SOFT)
    sp.bar(img, at(0.5, 1, 0, -1010, 760, 34), progress, "Accent")
    sp.button(img, at(0.5, 0, 0, 90, 520, 130, 0.5, 0), "Muted", "Annuler", "Close", 46)
    return s


def confirm(img, title, body, yes, no, head, picture=None, coins=None):
    """ConfirmScreen (UI/MetaScreens.cs, méthode Arrange), mêmes positions : la fenêtre prend la hauteur de son contenu.
    Titre, médaillon (rayons, halo, cercle nuit cerclé d'or, image), jauge de pièces (have, price), texte, boutons."""
    img.alpha_composite(Image.new("RGBA", (W, H), (26, 20, 51, 150)))
    has_image = head is not None or picture is not None
    lines = v14.wrap(img, body, 790, 46) if body else []
    body_h = min(560, max(80, len(lines) * 56 + 24)) if lines else 0
    if lines and len(lines) * 56 + 24 > 560:
        sp.TIGHT.append(f"texte de la fenêtre « {title} » : {len(lines)} lignes pour 560 px")
    y = 190 + (370 if has_image else 0)
    bar_y = y
    if coins:
        y += 124
    text_y = y
    if lines:
        y += body_h + 30
    height = y + (372 if no else 250)
    cb = at(0.5, 0.5, 0, 40, 920, height)
    sp.card(img, cb, tint=hexc("#3336A8"))  # panneau bleu nuit du jeu (Ui.Card)
    sp.title(img, title, child(cb, 0.5, 1, 0, -104, 820, 130), 70, color=c("Accent"))
    if has_image:
        st = child(cb, 0.5, 1, 0, -350, 400, 400)
        cx, cy = (st[0] + st[2]) / 2, (st[1] + st[3]) / 2

        def stage(layer):
            rays(layer, (cx - 380, cy - 380, cx + 380, cy + 380), (255, 217, 115, 77))
        masked(img, cb, stage)
        glow(img, (cx - 235, cy - 235, cx + 235, cy + 235), (255, 230, 140, 128), blur=50)
        disc(img, (cx - 165, cy - 165, cx + 165, cy + 165), c("Accent") + (255,))
        disc(img, (cx - 158, cy - 158, cx + 158, cy + 158), sp.rgb("#241854") + (255,))
        pic = sp.load(picture) if picture else sp.load(f"heads/{head:02d}.png")
        k = 236 / max(pic.size)
        pic = pic.resize((max(1, int(pic.width * k)), max(1, int(pic.height * k))), Image.LANCZOS)
        img.alpha_composite(pic, (int(cx - pic.width / 2), int(cy - pic.height / 2)))
    if coins:
        have, price = coins
        bb = child(cb, 0.5, 1, 20, -(bar_y + 50), 620, 84)
        sp.bar(img, bb, min(1.0, have / max(1, price)), "Accent")
        coin = sp.load("ui/icon_Coin.png").resize((104, 104), Image.LANCZOS)
        coin = v14.ImageChops.multiply(coin, Image.new("RGBA", coin.size, c("Accent") + (255,)))
        img.alpha_composite(coin, (int(bb[0] - 6 - 52), int((bb[1] + bb[3]) / 2 - 52)))
        sp.title(img, f"{have:,} / {price:,}".replace(",", " "), (bb[0] + 70, bb[1], bb[2] - 20, bb[3] - 4), 42)
    ty = cb[1] + text_y + 10
    for ln in lines:
        sp.title(img, ln, (cb[0] + 65, ty, cb[2] - 65, ty + 52), 46, color=(255, 255, 255), outline=False)
        ty += 56
    if no:
        sp.button(img, child(cb, 0.5, 0, 0, 262, 760, 160), "Play", yes, None, 56)
        sp.button(img, child(cb, 0.5, 0, 0, 104, 560, 120), "Muted", no, None, 48)
    else:
        sp.button(img, child(cb, 0.5, 0, 0, 140, 640, 160), "Play", yes, None, 56)


def duel_ghost_offer():
    s = duel_search(1.0)
    confirm(s.img, "Personne pour l'instant",
            "Affronte le fantôme de Léa : sa vraie partie, rejouée avec les mêmes poids et les mêmes rafales. Moins de points, mais ça compte !",
            "Affronter le fantôme", "Plus tard", 14)
    return s


# ============================================================================ Ligue

def section(img, box, d, first, last):
    tint, deep, _, name = DIV[d]
    sp.pill(img, box, color=sp.rgb(deep) + (255,))
    badge(img, child(box, 0, 0.5, 56, 0, 72, 72), d, halo=False)
    sp.title(img, name, child(box, 0, 0.5, 110, 0, 340, 64, 0, 0.5), 46, color=sp.rgb(tint), align="lm")
    coins = (500, 250, 100, 0)[d]
    right = f"Places {first} à {last} · {coins} pièces lundi" if last else f"À partir de la {first}e place"
    sp.title(img, right, child(box, 1, 0.5, -30, 0, 520, 60, 1, 0.5), 30, color=(245, 245, 250), align="rm", outline=False)


def league_row(img, box, d, rank, name, pts, head, me=False, rec=(24, 15)):
    legend = d == 0
    sp.card(img, box, tint=hexc("#FFE9A8") if me else None)
    if rank <= 3:
        mb = child(box, 0, 0.5, 44, 0, 92, 92, 0, 0.5)
        disc(img, mb, sp.rgb(MEDALS[rank - 1]))
        sp.title(img, str(rank), (mb[0], mb[1], mb[2], mb[3] - 4), 50)
    else:
        sp.title(img, str(rank), child(box, 0, 0.5, 34, 0, 112, 100, 0, 0.5), 50, color=c("Primary") if me else sp.rgb("#AEB6C8"))
    face = 128 if legend else 112
    fb = child(box, 0, 0.5, 154, 0, face, face, 0, 0.5)
    img.alpha_composite(sp.load(f"heads/{head:02d}.png").resize((face, face), Image.LANCZOS), (int(fb[0]), int(fb[1])))
    if rank == 1:
        cx, cy = fb[0] + face - 34, fb[1] + 6
        crown = Image.new("RGBA", (68, 56), (0, 0, 0, 0))
        sp.tinted_icon(crown, "Crown", (0, 0, 68, 56), "#FFC93C")
        crown = crown.rotate(-12, expand=True, resample=Image.BICUBIC)
        img.alpha_composite(crown, (int(cx - crown.width / 2 + 34), int(cy - crown.height / 2)))
    record(img, child(box, 0, 0.5, 300, -30, 400, 46, 0, 0.5), *rec, 34, dark=True, align="lm", outline=False)
    sp.title(img, name, child(box, 0, 0.5, 300, 24, 400, 64, 0, 0.5), 46, color=INK, align="lm", outline=False)
    sp.title(img, f"{pts} pts", child(box, 1, 0.5, -34, 0, 250, 90, 1, 0.5), 48, color=INK, align="rm", outline=False)


def free_place(img, box, d, rank):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).rounded_rectangle(box, 40, fill=(255, 255, 255, 40))
    img.alpha_composite(layer)
    sp.title(img, str(rank), child(box, 0, 0.5, 34, 0, 112, 80, 0, 0.5), 46, color=sp.rgb(DIV[d][0]))
    sp.title(img, "Place libre : à toi de la prendre !", child(box, 0, 0.5, 160, 0, 800, 70, 0, 0.5), 38, align="lm")


def league_screen():
    s = v14.backdrop(235)
    img = s.img
    v14.back_and_header(img, "Ligue")
    # Ma division.
    mb = at(0.5, 1, 0, -250, 1000, 250, 0.5, 1)
    sp.card(img, mb, tint=hexc(NIGHT))
    masked(img, mb, lambda layer: rays(layer, child(mb, 0, 0.5, 150, 0, 520, 520), (255, 217, 102, 46)))
    badge(img, child(mb, 0, 0.5, 150, 0, 180, 180), 1)
    sp.title(img, "Division Élite", child(mb, 0, 0.5, 280, 62, 690, 80, 0, 0.5), 64, color=sp.rgb(DIV[1][0]), align="lm")
    sp.title(img, "4e · 135 points", child(mb, 0, 0.5, 280, -4, 690, 60, 0, 0.5), 44, color=CREAM, align="lm")
    sp.title(img, "Fin de la semaine dans 2 j 5 h", child(mb, 0, 0.5, 280, -66, 690, 48, 0, 0.5), 34, color=SKY, align="lm")
    # Récompenses.
    for i, (d, places, coins) in enumerate(((0, "Places 1 à 3", "500"), (1, "Places 4 à 10", "250"), (2, "Places 11 à 30", "100"))):
        cb = at(0.5, 1, (i - 1) * 336, -522, 322, 176, 0.5, 1)
        sp.card(img, cb, tint=hexc(DIV[d][1]))
        tb = child(cb, 0.5, 1, 0, -12, 290, 52, 0.5, 1)
        sp.pill(img, tb, color=sp.rgb(DIV[d][0]) + (255,))
        sp.title(img, DIV[d][3], tb, 34, color=INK, outline=False)
        sp.title(img, places, child(cb, 0.5, 1, 0, -72, 300, 36, 0.5, 1), 28, color=(240, 240, 248), outline=False)
        sp.tinted_icon(img, "Coin", child(cb, 0.5, 0, -66, 36, 46, 46), "#FFD23F")
        sp.title(img, coins, child(cb, 0.5, 0, 44, 36, 150, 52), 44, color=c("Accent"), align="lm")
    # Liste par division.
    y = 720
    left, right = 36, W - 36

    def put(h):
        nonlocal y
        box = (left, y, right, y + h)
        y += h + 12
        return box

    section(img, put(92), 0, 1, 3)
    league_row(img, put(156), 0, 1, "MegaPanda42", 320, 31, rec=(61, 18))
    league_row(img, put(156), 0, 2, "Léa", 262, 14, rec=(18, 21))
    league_row(img, put(156), 0, 3, "TurboBasile", 205, 5, rec=(40, 33))
    section(img, put(92), 1, 4, 10)
    league_row(img, put(136), 1, 4, "SuperBasile", 135, 12, me=True)
    league_row(img, put(136), 1, 5, "Pingouin", 98, 40)
    free_place(img, put(104), 1, 6)
    # Bas de l'écran : le barème (au-dessus de la liste qui défile).
    foot = Image.new("RGBA", (W, 150), (26, 20, 51, 245))
    img.alpha_composite(foot, (0, H - 150))
    sp.title(img, "Victoire +30 · Égalité +15 · Défaite +8 · Fantôme : +10 / +5 / +2", at(0.5, 0, 0, 84, 1000, 90), 30, color=SOFT, outline=False)
    return s


def league_reward():
    s = v14.backdrop(230)
    img = s.img
    cb = at(0.5, 0.52, 0, 0, 960, 1200)
    sp.card(img, cb, tint=hexc(NIGHT))
    masked(img, cb, lambda layer: rays(layer, child(cb, 0.5, 1, 0, -420, 1300, 1300), (255, 217, 102, 76)))
    sp.title(img, "Semaine terminée !", child(cb, 0.5, 1, 0, -110, 880, 110), 78, color=c("Accent"))
    badge(img, child(cb, 0.5, 1, 0, -420, 300, 300), 0)
    sp.title(img, "Division Légende", child(cb, 0.5, 1, 0, -660, 880, 90), 66, color=sp.rgb(DIV[0][0]))
    sp.title(img, "Tu finis 2e", child(cb, 0.5, 1, 0, -750, 880, 110), 46, color=SOFT)
    pile = sp.load("ui/coins_3.png") if os.path.exists(os.path.join(ART, "ui/coins_3.png")) else None
    pb = child(cb, 0.5, 1, -250, -880, 130, 130)
    if pile is not None:
        img.alpha_composite(pile.resize((130, 130), Image.LANCZOS), (int(pb[0]), int(pb[1])))
    else:
        sp.tinted_icon(img, "Coin", pb, "#FFD23F")
    sp.title(img, "+500 pièces", child(cb, 0.5, 1, 70, -880, 480, 110), 76, color=c("Accent"))
    sp.title(img, "Nouvelle semaine : tout le monde repart de zéro.", child(cb, 0.5, 0, 0, 250, 860, 60), 36, color=SKY, outline=False)
    sp.button(img, child(cb, 0.5, 0, 0, 110, 700, 160), "Play", "Super !", "Check", 58)
    return s


def duel_result_ranked():
    """Résultat d'un duel classé : la bande de ligue remplace celle de la tête Challenger."""
    s = v14.duel_result("win", record=lambda im, col, mine: record(im, child(col, 0.5, 1, 0, -392, 420, 80), 25 if mine else 18, 15 if mine else 22, 54))
    img = s.img
    vb = at(0.5, 1, 0, -430, 1000, 560, 0.5, 1)
    eb = child(vb, 0.5, 1, 0, -280, 220, 136)
    sp.title(img, "Entre vous", child(eb, 0.5, 1, 0, -20, 220, 40), 28, color=CREAM)
    pb = child(eb, 0.5, 0, 0, 46, 190, 92)
    sp.pill(img, pb, color=(26, 20, 51, 235))
    sp.title(img, "3 - 1", pb, 54, color=c("Accent"))
    card_top, card_h = -430, 560
    lb = at(0.5, 1, 0, card_top - card_h - 184, 1000, 150, 0.5, 1)
    # On recouvre l'ancienne bande (même emplacement) par la bande de ligue.
    sp.card(img, lb, tint=hexc(NIGHT))
    badge(img, child(lb, 0, 0.5, 88, 0, 116, 116), 1)
    sp.title(img, "+30 points de ligue", child(lb, 0, 0.5, 172, 30, 470, 64, 0, 0.5), 50, color=c("Accent"), align="lm")
    sp.title(img, "165 points cette semaine  ·  4e", child(lb, 0, 0.5, 172, -32, 470, 46, 0, 0.5), 32, color=SOFT, align="lm")
    sp.button(img, child(lb, 1, 0.5, -20, 0, 330, 116, 1, 0.5), "Accent", "Classement", "Trophy", 36)
    sp.button(img, at(0.5, 0, 0, 300, 860, 180, 0.5, 0), "Play", "Nouveau duel classé", "Replay", 60)
    return s


# ============================================================================ Amis

def night_card(img, cb, ray_center, ray_size, ray_color):
    sp.card(img, cb, tint=hexc(NIGHT))
    masked(img, cb, lambda layer: rays(layer, child(cb, 0.5, 1, 0, ray_center, ray_size, ray_size), ray_color))


def tile(img, cb, x, label, value, icon, color, y=-640):
    tb = child(cb, 0.5, 1, x, y, 420, 150)
    sp.card(img, tb)
    db = child(tb, 0, 0.5, 70, 0, 92, 92)
    disc(img, db, c(color))
    sp.tinted_icon(img, icon, (db[0] + 18, db[1] + 18, db[2] - 18, db[3] - 18), "#FFFFFF")
    sp.title(img, label, child(tb, 0, 0.5, 136, 36, 270, 44, 0, 0.5), 32, color=MUTED, align="lm", outline=False)
    sp.title(img, value, child(tb, 0, 0.5, 136, -20, 270, 70, 0, 0.5), 54, color=INK, align="lm", outline=False)


def duel_record(img, pb, v, n, d):
    """PlayerMenuScreen.BuildRecord : gagnés, nuls, perdus, part de victoires, barre de couleurs."""
    def bar(box, r, color):
        layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(layer).rounded_rectangle(box, r, fill=color)
        img.alpha_composite(layer)
    bar(pb, 44, sp.rgb("#3B2A73") + (255,))
    sp.title(img, "Duels", child(pb, 0, 1, 40, -44, 300, 60, 0, 0.5), 42, align="lm")
    sp.title(img, f"{round(100 * v / (v + n + d))} % de victoires", child(pb, 1, 1, -40, -44, 460, 60, 1, 0.5), 34, color=CREAM, align="rm")
    for x, nb, mot, col in ((-270, v, "Gagnés", REC[0]), (0, n, "Nuls", REC[1]), (270, d, "Perdus", REC[2])):
        sp.title(img, str(nb), child(pb, 0.5, 1, x, -112, 240, 84), 74, color=sp.rgb(col))
        sp.title(img, mot, child(pb, 0.5, 1, x, -170, 240, 40), 30, color=SOFT, outline=False)
    l, t, r, b = child(pb, 0.5, 0, 0, 54, 784, 26)
    parts = Image.new("RGBA", img.size, (0, 0, 0, 0))
    dr, total, x = ImageDraw.Draw(parts), v + n + d, l
    for i, (k, col) in enumerate(zip((v, n, d), REC)):
        w = (r - l) * k / total
        dr.rectangle((x + (2 if i else 0), t, x + w - (2 if i < 2 else 0), b), fill=col)
        x += w
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((l, t, r, b), 13, fill=255)
    img.paste(parts, (0, 0), Image.composite(mask, Image.new("L", img.size, 0), parts.getchannel("A")))


def player_profile(friend=False, level=12):
    """Profil d'un joueur (PlayerMenuScreen, 2.0) : son Basile en entier dans sa pose, son niveau, sa place et son record."""
    s = v14.leaderboard()
    img = s.img
    img.alpha_composite(Image.new("RGBA", (W, H), (26, 20, 51, 170)))
    rows = 2 if friend else 1
    cb = at(0.5, 0.52, 0, 0, 940, 1142 + 190 + rows * 160)
    night_card(img, cb, -250, 1100, (255, 217, 102, 66))
    glow(img, child(cb, 0.5, 1, 0, -250, 480, 480), (255, 204, 77, 128))
    fl = child(cb, 0.5, 1, 0, -432, 330, 50)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).ellipse(fl, fill=(15, 13, 51, 102))
    img.alpha_composite(layer)
    # Son Basile : FigureUnit 58 (environ 336 px de haut sans chapeau), les pieds posés à -430.
    fig = Image.open(os.path.join(ART, "basile", "emote_Peace.png" if friend else "debout_passe1.png")).convert("RGBA")
    fig = fig.crop(fig.getbbox())
    k = (336 * (1.08 if not friend else 1.0)) / fig.height
    fig = fig.resize((max(1, int(fig.width * k)), max(1, int(fig.height * k))), Image.LANCZOS)
    feet = child(cb, 0.5, 1, 0, -430, 10, 10)
    img.alpha_composite(fig, (int((feet[0] + feet[2]) / 2 - fig.width / 2), int((feet[1] + feet[3]) / 2 - fig.height + 8)))
    sp.title(img, "Léa" if friend else "Pingouin", child(cb, 0.5, 1, 0, -508, 860, 96), 70)
    lb = child(cb, 0.5, 1, -228 if friend else 0, -592, 300, 62)
    sp.pill(img, lb, color=(255, 201, 60, 255))
    sp.title(img, f"Niveau {level}", (lb[0] + 20, lb[1], lb[2] - 20, lb[3] - 2), 36, color=(58, 36, 64), outline=False)
    if friend:
        pb = child(cb, 0.5, 1, 158, -592, 440, 62)
        sp.pill(img, pb, color=c("Secondary") + (255,))
        sp.title(img, "Ton ami", pb, 34)
    tile(img, cb, -222, "Place mondiale", "2e" if friend else "4e", "Trophy", "Accent", -732)
    tile(img, cb, 222, "Record", "15 200" if friend else "11 420", "Star", "Secondary", -732)
    duel_record(img, child(cb, 0.5, 1, 0, -965, 864, 270), 24, 3, 15)
    sp.button(img, child(cb, 1, 1, -22, -22, 104, 104, 1, 1), "Dark", None, "Close", 40)
    if friend:
        sp.button(img, child(cb, 0.5, 0, 0, 190 + 74, 800, 146), "Muted", "Retirer des amis", None, 46)
        sp.button(img, child(cb, 0.5, 0, 0, 190 + 74 + 160, 800, 146), "Play", "Défier", "Swords", 56)
    else:
        sp.button(img, child(cb, 0.5, 0, 0, 190 + 74, 800, 146), "Play", "Ajouter en ami", "Plus", 56)
    sp.button(img, child(cb, 0.5, 0, -200, 100, 380, 110), "Dark", "Signaler", "Flag", 38)
    sp.button(img, child(cb, 0.5, 0, 200, 100, 380, 110), "Dark", "Bloquer", "Close", 38)
    return s


def friend_request():
    s = v14.backdrop(215)
    img = s.img
    cb = at(0.5, 0.52, 0, 0, 960, 1160)
    night_card(img, cb, -300, 1300, (255, 140, 178, 76))
    portrait(img, child(cb, 0.5, 1, -205, -300, 270, 270), c("Primary"), 14)
    portrait(img, child(cb, 0.5, 1, 225, -320, 230, 230), c("Secondary"), 12)
    glow(img, child(cb, 0.5, 1, 20, -330, 240, 240), (255, 115, 153, 178))
    db = child(cb, 0.5, 1, 20, -330, 132, 132)
    disc(img, db, (255, 255, 255))
    sp.tinted_icon(img, "Heart", (db[0] + 22, db[1] + 24, db[2] - 22, db[3] - 20), sp.COL["Primary"])
    sp.title(img, "Léa veut t'ajouter en ami", child(cb, 0.5, 1, 0, -545, 880, 150), 62)
    y = cb[1] + 630
    for ln in v14.wrap(img, "Accepte pour voir ses scores et vous défier en duel.", 800, 40):
        sp.title(img, ln, (cb[0] + 50, y, cb[2] - 50, y + 52), 40, color=SOFT, outline=False)
        y += 54
    sp.button(img, child(cb, 0.5, 0, 0, 290, 820, 176), "Play", "Accepter", "Check", 62)
    sp.button(img, child(cb, 0.5, 0, -208, 110, 400, 124), "Muted", "Refuser", "Close", 44)
    sp.button(img, child(cb, 0.5, 0, 208, 110, 400, 124), "Dark", "Plus tard", None, 44)
    return s


# Coffre à rareté (ChestScreen, 1.5) : couleurs de CollectionScreen.RarityColor, éclaircies comme TierColor.
HEAD_PIRATE = 45  # tête « Pirate » (Exports/art/heads.tsv)
TIERS = [("#8D99AE", 0.35, "COMMUN", "Commun"), ("#4A9BFF", 0.12, "RARE !", "Rare"), ("#A66CFF", 0.12, "ÉPIQUE !", "Épique"),
         ("#FFB627", 0.12, "LÉGENDAIRE !", "Légendaire")]
ODDS = (60, 25, 9, 6)


def tier_color(t):
    r, g, b = sp.rgb(TIERS[t][0])
    k = TIERS[t][1]
    return (int(r + (255 - r) * k), int(g + (255 - g) * k), int(b + (255 - b) * k))


def chest_rarity(shown, opened=False, head=None, coins=125):
    """ChestScreen : coffre fermé avec sa rareté montrée (étiquette, lumière, rayons de sa couleur), ou ouvert."""
    s = sp.gameover_screen()
    img = s.img
    img.alpha_composite(Image.new("RGBA", (W, H), (20, 13, 46, 247)))
    col = tier_color(shown)
    charge = min(1.0, (1 + shown) / 4)
    glow(img, at(0.5, 0.5, 0, 330, 640, 640), col + (int(95 + 120 * charge) if not opened else 200,), 110)
    rays(img, at(0.5, 0.5, 0, 330, 1500, 1500), tuple(int(v + (255 - v) * 0.3) for v in col) + (int(255 * (0.16 + 0.18 * charge) * 2.2) if not opened else 230,))
    d = ImageDraw.Draw(img)
    for k, (sx, sy) in enumerate([(-390, 420), (380, 470), (-300, 80), (330, 120), (0, 640), (-420, 260), (430, 300)]):
        sz = [40, 60, 34, 52, 46, 30, 56][k]
        q = at(0.5, 0.5, sx, sy, sz, sz); cx, cy = (q[0] + q[2]) / 2, (q[1] + q[3]) / 2
        d.polygon([(cx, cy - sz / 2), (cx + sz * 0.12, cy - sz * 0.12), (cx + sz / 2, cy), (cx + sz * 0.12, cy + sz * 0.12), (cx, cy + sz / 2),
                   (cx - sz * 0.12, cy + sz * 0.12), (cx - sz / 2, cy), (cx - sz * 0.12, cy - sz * 0.12)], fill=(255, 242, 178, 230))
    sp.title(img, "Coffre gagné !", sp.place(0.5, 1, 0, -150, 980, 130), 84, color=sp.rgb(sp.COL["Accent"]))
    cw = 700
    grow = 1.0 if opened else 1 + 0.05 * min(4, 1 + shown)
    w2, h2 = int(cw * grow), int(cw * 0.66 * grow)
    cb = at(0.5, 0.5, 0, 180, w2, h2)
    img.alpha_composite(sp.load("ui/chest_base.png").resize((w2, h2), Image.LANCZOS), (int(cb[0]), int(cb[1])))
    if not opened:
        lid = sp.load("ui/chest_lid.png").resize((w2, int(cw * 0.42 * grow)), Image.LANCZOS)
        hinge = cb[3] - cw * 0.53 * grow
        img.alpha_composite(lid, (int(cb[0]), int(hinge - cw * 0.42 * grow + cw * 0.03 * grow) - (14 if shown else 0)))
        sp.title(img, TIERS[shown][2], at(0.5, 0.5, 0, -195, 980, 130), int(84 * (1.12 if shown else 1)), color=col)
        sp.title(img, "Touche pour l'ouvrir !" if shown == 3 else "Encore ! Il bouge…", at(0.5, 0.5, 0, -320, 900, 80), 52)
        # Chances (ChestScreen) : bandeau de verre 1000 × 196 posé à 96 px du bas, titre « Chances », une pastille
        # 220 × 106 par rareté ; celle de la rareté atteinte est allumée (plus claire, +6 %, nom en blanc).
        panel = sp.place(0.5, 0, 0, 96 + 98, 1000, 196)
        sp.pill(img, panel)
        sp.title(img, "Chances", (panel[0] + 200, panel[1] + 8, panel[2] - 200, panel[1] + 52), 34, color=(255, 255, 255), outline=False)
        for i in range(4):
            tc = tier_color(i)
            on = i == shown
            k = 1.06 if on else 1.0
            cx = panel[0] + 33 + i * 238 + 110
            cy = panel[3] - 20 - 53
            cell = (cx - 110 * k, cy - 53 * k, cx + 110 * k, cy + 53 * k)
            f = 0.8 if on else 0.4
            sp.pill(img, cell, (int(tc[0] * f), int(tc[1] * f), int(tc[2] * f), 255))
            ImageDraw.Draw(img).rounded_rectangle(cell, radius=(cell[3] - cell[1]) / 2, outline=tc, width=3)
            sp.title(img, TIERS[i][3], (cx - 100, cell[1] + 8, cx + 100, cell[1] + 48), 30,
                     color=(255, 255, 255) if on else tc, outline=False)
            sp.title(img, f"{ODDS[i]} %", (cx - 100, cell[3] - 56, cx + 100, cell[3] - 4), 42, outline=False)
        return s
    # Ouvert : la tête (légendaire) puis les pièces, comme Reset() quand il y a une tête.
    loot = at(0.5, 0.5, 0, 560, 900, 330)
    if head is not None:
        portrait(img, child(loot, 0.5, 0.5, -170, 30, 250, 250), sp.rgb(TIERS[3][0]), head)
        sp.title(img, "Pirate", child(loot, 0.5, 0.5, -170, -125, 420, 60), 44)
    shift = 150 if head is not None else 0
    sp.tinted_icon(img, "Coin", child(loot, 0.5, 0.5, -95 + shift, 30, 130, 130), "Accent")
    sp.title(img, f"+{coins}", child(loot, 0.5, 0.5, 90 + shift, 30, 360, 140), 110, color=sp.rgb(sp.COL["Accent"]))
    sp.button(img, sp.place(0.5, 0, -232, 170, 410, 160), "Play", "Super !", None, 64)
    sp.button(img, sp.place(0.5, 0, 232, 170, 410, 160), "Purple", "Doubler", "Film", 58)
    return s


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    sp.TIGHT.clear()
    shots = {
        "duel_classe_entree": duel_choice(), "duel_classe_recherche": duel_search(), "duel_classe_fantome": duel_ghost_offer(),
        "duel_classe_resultat": duel_result_ranked(), "ligue_classement": league_screen(), "ligue_fin_semaine": league_reward(),
        "profil_joueur": player_profile(), "profil_ami": player_profile(True), "demande_ami": friend_request(),
        "coffre_rarete_1_commun": chest_rarity(0), "coffre_rarete_2_rare": chest_rarity(1), "coffre_rarete_3_epique": chest_rarity(2),
        "coffre_rarete_4_legendaire": chest_rarity(3), "coffre_rarete_5_ouvert": chest_rarity(3, opened=True, head=HEAD_PIRATE),
    }
    for name, s in shots.items():
        s.img.convert("RGB").save(os.path.join(OUT, f"ecran_{name}.png"))
    # Contrôle : aucun bouton ni texte de ces écrans ne doit être rétréci pour tenir (sinon : agrandir la zone).
    tight = sorted(set(sp.TIGHT))
    for t in tight:
        print("  SERRÉ : " + t)
    print(f"{len(tight)} élément(s) trop serré(s)")
    keys = list(shots)
    for part, names in (("ecrans_duel_classe_1_5", keys[:4]), ("ecrans_ligue_1_5", keys[4:6]), ("ecrans_amis_1_5", keys[6:9]),
                        ("ecrans_coffre_rarete_1_5", keys[9:])):
        strip = Image.new("RGB", (W * len(names) + 20 * (len(names) + 1), H + 40), (24, 22, 40))
        for i, k in enumerate(names):
            strip.paste(shots[k].img.convert("RGB"), (20 + i * (W + 20), 20))
        strip.resize((strip.width // 2, strip.height // 2), Image.LANCZOS).save(os.path.join(OUT, part + ".png"))
    print("ok")
