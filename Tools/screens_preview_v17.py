"""
Aperçu de l'écran de duel en direct de la 1.7 (écran partagé), sans Unity. Mêmes positions que le code :
UI/DuelScreens.cs (DuelHudScreen), UI/Screens.cs (HudScreen.SetDuelLayout, PlaceNext) et Duel/OpponentView.cs (Frame :
sa caméra filme du sol + 1 à sa planche + 3,6, dans sa bande en haut de l'écran).

Six moments :
- depart  : 3, 2, 1 (« VS » au chrono, le bilan de chacun « LÉA 18 V · 21 D », la règle) ;
- partie  : en direct, qui mène et de combien ;
- danger  : sa jauge rouge, « DANGER ! », le ruban « LÉA VA LÂCHER ! » et le voile rouge ;
- ko      : elle a lâché : K.O. sur sa bande, barre dorée et anneau du dernier poids ;
- focus   : j'ai lâché, elle tient encore : sa bande grandit (58 % de l'écran) ;
- fantome : contre un fantôme, 8 secondes avant la fin (chrono rouge), rafale annoncée.

Comme screens_preview_v15.py, le script note chaque texte qui doit rétrécir pour tenir (« SERRÉ ») :
il doit finir par « 0 élément(s) trop serré(s) ».

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art
  python3 Tools/screens_preview_v17.py Exports/art docs/apercu
"""
import json
import os
import sys

from PIL import Image, ImageChops, ImageDraw

ART, OUT = sys.argv[1], sys.argv[2]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_v14 as v14  # noqa: E402  (relit sys.argv : mêmes arguments)

sp = v14.sp
W, H = sp.W, sp.H
hexc, portrait = v14.hexc, v14.portrait

# ---- Constantes de DuelHudScreen
BAND, SEP, ROW_TOP, ROW_H = 380, 84, 472, 120
HUD_BOTTOM = ROW_TOP + ROW_H + 8
PAD, CHRONO_W, CHRONO_H, FOCUS = 16, 216, 118, 0.58
SEP_COLOR = (28, 20, 51, 240)
LEAD, BEHIND, HURRY = hexc("#7CF29A"), hexc("#FF8A8E"), hexc("#FF4D57")
WHITE = (255, 255, 255, 255)
ACCENT, PLAY, PRIMARY, SECONDARY = hexc("#FFC93C"), hexc("#5BD16E"), hexc("#FF5A5F"), hexc("#4A9BFF")
OUTLINE = sp.OUTLINE + (255,)
MIN_FONT = 44  # Ui.MinFont : Ui.Label ne descend jamais en dessous

# ---- Monde de l'adversaire (OpponentView)
GY = sp.GROUND_Y
VIEW_BOTTOM, VIEW_TOP = GY + 1.0, GY + 4.96 + 3.6
HELD_Y = VIEW_TOP - 0.8
ME, ME_BODY = 0, "mascot"
OPP, OPP_BODY, OPP_NAME = 14, "mascot_h/14", "Léa"


def blank():
    return sp.Canvas(Image.new("RGBA", (W, H), (0, 0, 0, 0)))


def player(head, body, angle, expr, columns, squash=0.1, sliding=None):
    """Un joueur, sa planche et ses poids, sur fond transparent (comme Tools/maquettes_duel/scenes.py)."""
    c = blank()
    pivot, along, hands = sp.mascot(c, 0, angle, squash, expr, head=head, body=body)
    center, al, nm = sp.plank(c, pivot, angle, 6.3)
    for lx, stack in columns:
        base = 0.16
        for v in stack:
            hh = sp.body_half_height(v)
            x, y = sp.on_plank(center, al, nm, lx, base + hh)
            sp.weight(c, v, x, y, rot=-angle)
            base += 2 * hh
    for v, x, y, rot in sliding or []:
        sp.weight(c, v, x, y, rot=rot)
    P = json.load(open(os.path.join(ART, f"{body}/pivots.json")))
    for hand, side in hands:
        c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=-angle, flipx=side < 0)
    return c.img


def fallen(head, body):
    c = blank()
    sp.plank(c, (0.5, GY + 0.05), 3.0, 6.3)
    for v, x, rot in [(16, -2.35, -14), (8, -1.2, 22), (4, 2.0, -28), (2, 2.8, 38), (4, -3.0, 12), (1, 1.2, -50)]:
        sp.weight(c, v, x, GY + sp.body_half_height(v) + 0.03, rot=rot)
    pivot, along, hands = sp.mascot(c, 0, -18, 0.25, "Sad", head=head, defeated=True, body=body)
    P = json.load(open(os.path.join(ART, f"{body}/pivots.json")))
    for hand, side in hands:
        c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=side * -70, flipx=side < 0)
    return c.img


def held(v, x, wy, aim=True, plank_px=1214):
    """Poids tenu (et sa ligne de visée en pointillés jusqu'à la planche)."""
    c = blank()
    sp.weight(c, v, x, wy)
    if aim:
        d = ImageDraw.Draw(c.img)
        px, py = sp.to_px(x, wy)
        for yy in range(int(py + 62), plank_px, 34):
            d.line([px, yy, px, min(yy + 18, plank_px)], fill=(255, 255, 255, 170), width=6)
    return c.img


MONDE = sp.world(0).img
MONDE_WIDE = Image.new("RGBA", (3 * W, H))
for k, im in enumerate((MONDE.transpose(Image.FLIP_LEFT_RIGHT), MONDE, MONDE.transpose(Image.FLIP_LEFT_RIGHT))):
    MONDE_WIDE.paste(im, (k * W, 0))  # Backdrop.Wide = 3 : collines et prairie recopiées en miroir de chaque côté


def band_view(layer, visible, held_weight=None):
    """Ce que filme sa caméra (OpponentView.Frame) : du sol + 1 à la planche + 3,6, dans une bande de <visible> px."""
    wide = MONDE_WIDE.copy()
    wide.alpha_composite(layer, (W, 0))
    if held_weight:
        v, x = held_weight
        wide.alpha_composite(held(v, x, HELD_Y, aim=False), (W, 0))
    top = H / 2 - VIEW_TOP * sp.PPU
    bottom = H / 2 - VIEW_BOTTOM * sp.PPU
    width = (bottom - top) * W / visible
    return wide.crop((int(1.5 * W - width / 2), int(top), int(1.5 * W + width / 2), int(bottom))).resize((W, visible), Image.LANCZOS)


# ---- Dessin de l'interface
def place(parent, ax, ay, x, y, w, h, px=0.5, py=0.5):
    return v14.child(parent, ax, ay, x, y, w, h, px, py)


def stretch(parent, l, t, r, b):
    """Ui.Stretch(rt, gauche, haut, droite, bas)."""
    return (parent[0] + l, parent[1] + t, parent[2] - r, parent[3] - b)


def glass(img, box):
    sp.pill(img, box)


def pill(img, box, color):
    sp.pill(img, box, color=color)


def label(img, text, box, size, color, outline=True):
    sp.title(img, text, box, max(MIN_FONT, size), color=color[:3] if len(color) == 4 and color[3] == 255 else color, outline=outline)


def tinted(path, size, color):
    im = sp.load(path).resize(size, Image.LANCZOS)
    return ImageChops.multiply(im, Image.new("RGBA", im.size, color))


def panel(img, box):
    """Ui.Card (panneau crème) : les coins rétrécissent quand la carte est plus basse que ses bords (comme Unity)."""
    p = sp.load("ui/panel.png")
    l, t, r, b = box
    k = int(min(70, (b - t) / 2, (r - l) / 2))
    if k < 70:
        f = k / 70
        p = p.resize((max(2 * k + 2, int(p.width * f)), max(2 * k + 2, int(p.height * f))), Image.LANCZOS)
    sp.nine(img, p, box, (k, k, k, k))


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(4))


def screen(s):
    """Un écran de duel. s : dictionnaire du moment (voir MOMENTS)."""
    safe = (0, 0, W, H)
    visible = s.get("band", BAND)
    img = MONDE.copy()
    img.alpha_composite(s["me"])
    if s.get("held"):
        img.alpha_composite(s["held"])

    # ---- Sa bande : sa caméra dessine par-dessus mon monde, puis le voile rouge (danger) ou sombre (K.O.).
    band = (0, 0, W, visible)
    img.paste(band_view(s["them"], visible, s.get("their_held")), (0, 0))
    danger = max(0.0, min(1.0, (s.get("raw", 0.0) - 0.55) / 0.45))
    if danger > 0.01:
        v = tinted("ui/vignette.png", (W, visible), (255, 56, 56, 255))
        v.putalpha(v.split()[3].point(lambda a: int(a * danger * 0.85)))
        img.alpha_composite(v)
    ko = s.get("ko", False)
    if ko:
        img.alpha_composite(Image.new("RGBA", (W, visible), (20, 13, 46, 128)))

    ui = (0, 0, W, visible)  # _bandUi (zone sûre = plein écran ici)
    # Sa carte : portrait, nom, score.
    card = place(ui, 0, 1, PAD, -PAD, 400, 130, 0, 1)
    glass(img, card)
    portrait(img, place(card, 0, 0.5, 65, 0, 104, 104), PRIMARY, head=OPP)
    label(img, OPP_NAME.upper(), place(card, 0, 1, 124, -6, 264, 56, 0, 1), 44, BEHIND)
    label(img, s["theirs"], place(card, 0, 0, 124, 4, 264, 76, 0, 0), 60, WHITE)
    # Sa jauge d'équilibre.
    raw = s.get("raw", 0.0)
    gauge = place(ui, 1, 1, -PAD, -PAD, 320, 130, 1, 1)
    glass(img, gauge)
    is_danger = round(raw * 100) >= 70
    label(img, "DANGER !" if is_danger else "ÉQUILIBRE", place(gauge, 0.5, 1, 0, -8, 280, 58, 0.5, 1), 44, hexc("#FF6B73") if is_danger else WHITE)
    rail = place(gauge, 0.5, 0, 0, 22, 260, 40, 0.5, 0)
    pill(img, rail, (15, 10, 36, 191))
    fw = max(30, (260 - 10) * raw)
    fill_color = lerp(PLAY, ACCENT, raw / 0.5) if raw < 0.5 else lerp(ACCENT, HURRY, (raw - 0.5) / 0.5)
    pill(img, (rail[0] + 5, rail[1] + 5, rail[0] + 5 + fw, rail[3] - 5), fill_color)
    # Pastille d'état ou ruban « … VA LÂCHER ! ».
    ribbon = s.get("phase") == "partie" and not ko and raw >= 0.8
    if ribbon:
        rb = place(ui, 0.5, 0, 0, 22, 900, 88, 0.5, 0)
        pill(img, (rb[0] - 5, rb[1] - 5, rb[2] + 5, rb[3] + 5), OUTLINE)
        pill(img, rb, hexc("#E8323C"))
        label(img, f"{OPP_NAME.upper()} VA LÂCHER !", stretch(rb, 30, 0, 30, 4), 52, WHITE)
    elif not ko:
        st = place(ui, 0, 0, PAD, PAD, 370, 66, 0, 0)
        ghost = s.get("ghost", False)
        pill(img, st, (102, 61, 179, 217) if ghost else (26, 20, 56, 199))
        dot = place(st, 0, 0.5, 34, 0, 24, 24)
        ImageDraw.Draw(img).ellipse(dot, fill=WHITE if ghost else (255, 77, 77, 255))
        label(img, "FANTÔME" if ghost else "EN DIRECT", stretch(st, 52, 0, 16, 0), 44, WHITE)
    if ko:
        stamp = place(ui, 0.5, 0, 0, 140, 1000, 220)
        label(img, "K.O. !", place(stamp, 0.5, 1, 0, 0, 1000, 140, 0.5, 1), 130, ACCENT)
        label(img, f"{OPP_NAME} a lâché !", place(stamp, 0.5, 0, 0, 0, 1000, 72, 0.5, 0), 52, WHITE)

    # ---- Barre du duel
    sep = (0, visible, W, visible + SEP)
    last = s.get("last") is not None
    ImageDraw.Draw(img).rectangle(sep, fill=ACCENT if last else SEP_COLOR)
    ImageDraw.Draw(img).rectangle((0, sep[1], W, sep[1] + 5), fill=ACCENT)
    ImageDraw.Draw(img).rectangle((0, sep[3] - 5, W, sep[3]), fill=ACCENT)
    inner = CHRONO_W * 0.5 + 16
    (lt, lc), (rt, rc) = s["sides"]
    boxes = (20, sep[1] + 4, W / 2 - inner, sep[3] - 4), (W / 2 + inner, sep[1] + 4, W - 20, sep[3] - 4)
    for text, color, box in ((lt, lc, boxes[0]), (rt, rc, boxes[1])):
        if isinstance(text, tuple):   # bilan avant le départ : (gagnés, perdus), précédé du nom
            import screens_preview_v15 as v15
            name, wins, losses = text
            v15.record(img, box, wins, losses, 48, before=((name + "  ", color),))
        else:
            label(img, text, box, 48, color)
    cx, cy = W / 2, (sep[1] + sep[3]) / 2
    if last:
        ring = (cx - 75, cy - 75, cx + 75, cy + 75)
        d = ImageDraw.Draw(img)
        d.ellipse((ring[0] + 12, ring[1] + 12, ring[2] - 12, ring[3] - 12), fill=OUTLINE)
        left, total = s["last"]
        d.arc((ring[0] + 4, ring[1] + 4, ring[2] - 4, ring[3] - 4), -90, -90 + 360 * left / total, fill=ACCENT, width=14)
        label(img, str(int(-(-left // 1))), stretch(ring, 20, 20, 20, 26), 80, WHITE)
    else:
        chrono = (cx - CHRONO_W / 2, cy - CHRONO_H / 2, cx + CHRONO_W / 2, cy + CHRONO_H / 2)
        sp.button(img, chrono, "Accent")
        label(img, s["clock"], stretch(chrono, 10, 6, 10, 14), 60, s.get("clock_color", WHITE))

    # ---- Voile sur ma moitié quand sa bande grandit (j'ai lâché)
    if visible > BAND:
        img.alpha_composite(Image.new("RGBA", (W, H - visible - SEP), (20, 13, 46, 115)), (0, visible + SEP))

    # ---- Ma ligne (sauf quand sa bande grandit)
    if visible == BAND:
        mine = place(safe, 0, 1, PAD, -ROW_TOP, 320, ROW_H, 0, 1)
        glass(img, mine)
        portrait(img, place(mine, 0, 0.5, 60, 0, 96, 96), SECONDARY, head=ME)
        label(img, "TOI", place(mine, 0, 1, 116, -4, 192, 56, 0, 1), 44, hexc("#7CC4FF"))
        label(img, s["mine"], place(mine, 0, 0, 116, 2, 192, 76, 0, 0), 60, WHITE)
        # Niveau à bulle (600 × 90 réduit à 60 %) au milieu de la ligne.
        mid = ROW_TOP + ROW_H / 2
        tw, th = 600 * 0.6, 90 * 0.6
        img.alpha_composite(sp.load("ui/level.png").resize((int(tw), int(th)), Image.LANCZOS), (int(W / 2 - tw / 2), int(mid - th / 2)))
        bx = max(-1.12, min(1.12, -s.get("angle", 0.0) / 30)) * 255 / 1.12 * 0.6
        bs = int(74 * 0.6)
        img.alpha_composite(sp.load("ui/bubble.png").resize((bs, bs), Image.LANCZOS), (int(W / 2 + bx - bs / 2), int(mid - bs / 2)))
        # « Suivant » couché : le mot à gauche, le poids à droite.
        nxt = place(safe, 1, 1, -16, -ROW_TOP, 320, ROW_H, 1, 1)
        panel(img, nxt)
        label(img, "Suivant", place(nxt, 0, 0.5, 18, 0, 170, 60, 0, 0.5), 40, v14.INK + (255,), outline=False)
        wbox = place(nxt, 1, 0.5, -70, 0, 100, 100)
        n = s.get("next", 2)
        img.alpha_composite(sp.load(f"weights/{n}.png").resize((100, 100), Image.LANCZOS), (int(wbox[0]), int(wbox[1])))
        plate = (0.395 - 0.5) * 100
        hgt = [0.28, 0.24, 0.17][len(str(n)) - 1] * 100 * 1.45
        ImageDraw.Draw(img).text(((wbox[0] + wbox[2]) / 2, (wbox[1] + wbox[3]) / 2 - plate), str(n), font=sp.font(hgt), fill=v14.INK, anchor="mm")

    # ---- Départ : la règle et le compte
    if s.get("count"):
        rules = place(safe, 0.5, 0.5, 0, RULES_Y, 740, 90)
        pill(img, rules, (26, 20, 56, 199))
        label(img, "Le premier qui lâche a perdu", stretch(rules, 30, 0, 30, 4), 48, WHITE)
        cnt = place(safe, 0.5, 0.5, 0, -40, 900, 360)
        sp.title(img, s["count"], cnt, 300, color=ACCENT[:3])

    # ---- Bandeau (j'ai lâché, temps écoulé) sous la barre du duel
    if s.get("banner"):
        below = visible + SEP
        rest = H - below
        cyb = below + rest * 0.42
        bn = (W / 2 - 500, cyb - 140, W / 2 + 500, cyb + 140)
        t, sub, col = s["banner"]
        label(img, t, place(bn, 0.5, 1, 0, 0, 1000, 160, 0.5, 1), 120, col)
        label(img, sub, place(bn, 0.5, 0, 0, 20, 1000, 80, 0.5, 0), 52, WHITE)

    # ---- Rafale commune bientôt
    if s.get("gust"):
        g = place(safe, 0.5, 0, 0, GUST_Y, GUST_W, 96, 0.5, 0)
        pill(img, g, hexc("#2F7BEA"))
        label(img, f"Rafale dans {s['gust']} · pour vous deux", stretch(g, 30, 0, 30, 4), 44, WHITE)

    # ---- Abandonner : rond sombre translucide cerclé de blanc, croix blanche au centre
    q = place(safe, 0, 0, 24, 24, 112, 112, 0, 0)
    ring = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(ring).ellipse((q[0] - 4, q[1] - 4, q[2] + 4, q[3] + 4), fill=(255, 255, 255, 230))
    ImageDraw.Draw(ring).ellipse(q, fill=(0, 0, 0, 0))
    img.alpha_composite(ring)
    disc = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(disc).ellipse(q, fill=(26, 20, 56, 199))
    img.alpha_composite(disc)
    sp.icon(img, "Close", place(q, 0.5, 0.5, 0, 0, 64, 64))
    return img


# Positions de la règle (départ) et de la pastille « Rafale » (DuelHudScreen.Build).
RULES_Y = 165
GUST_Y, GUST_W = 110, 760


def held_px(v, x, y_px):
    return held(v, x, (H / 2 - y_px) / sp.PPU)


# Le poids tenu : 0,9 unité sous le bas de l'interface du duel (WorldLayout.SpawnY).
HELD_PX = HUD_BOTTOM + 0.9 * sp.PPU

MID = [(-2.4, [4]), (-1.45, [2]), (-0.45, [8]), (0.95, [16, 2]), (2.5, [1])]
BIG = [(-2.3, [8, 4]), (-1.05, [16]), (0.25, [32]), (1.65, [8, 2]), (2.65, [4])]
O_MID = [(-2.2, [2]), (-1.2, [8]), (0.15, [4, 2]), (1.5, [16]), (2.55, [4])]
O_BIG = [(-2.0, [4]), (-0.9, [8, 2]), (0.6, [16]), (1.75, [32]), (2.7, [8])]


def moments():
    w = WHITE
    return {
        "depart": dict(me=player(ME, ME_BODY, 0, "Happy", []), held=held_px(2, 0.0, HELD_PX),
                       them=player(OPP, OPP_BODY, 0, "Happy", []), their_held=(2, 0.0),
                       theirs="0", mine="0", clock="VS", count="3",
                       sides=((("LÉA", 18, 21), "#FF7A7F"), (("TOI", 24, 15), "#8CC8FF")), next=2),
        "partie": dict(me=player(ME, ME_BODY, 6, "Tense", MID), held=held_px(4, -1.4, HELD_PX), angle=6,
                       them=player(OPP, OPP_BODY, 9, "Tense", O_MID), their_held=(8, 1.3), raw=0.42, phase="partie",
                       theirs="248", mine="312", clock="1:42",
                       sides=(("TU MÈNES", LEAD), ("+64", LEAD)), next=8),
        "danger": dict(me=player(ME, ME_BODY, -5, "Effort", BIG), held=held_px(8, 1.2, HELD_PX), angle=-5,
                       them=player(OPP, OPP_BODY, 21, "Grimace", O_BIG[:-1], squash=0.2, sliding=[(8, 3.55, GY + 3.35, -48)]),
                       their_held=(4, -0.8), raw=0.93, phase="partie",
                       theirs="1 318", mine="1 284", clock="0:47",
                       sides=(("TU ES DERRIÈRE", BEHIND), ("-34", BEHIND)), next=4),
        "ko": dict(me=player(ME, ME_BODY, 3, "Grin", BIG), held=held_px(8, 1.2, HELD_PX), angle=3,
                   them=fallen(OPP, OPP_BODY), ko=True, last=(2.4, 3.0),
                   theirs="1 318", mine="1 284", clock="",
                   sides=(("DERNIER POIDS", w), ("POSE-LE !", w)), next=4),
        "focus": dict(me=fallen(ME, ME_BODY), band=int(max(BAND, H * FOCUS)),
                      them=player(OPP, OPP_BODY, 12, "Effort", O_MID), their_held=(16, 0.6), raw=0.6, phase="partie",
                      theirs="402", mine="388", clock="1:05",
                      sides=(("TU AS LÂCHÉ", BEHIND), ("388", w)),
                      banner=("Tu as lâché…", f"{OPP_NAME} tient encore…", WHITE)),
        "fantome": dict(me=player(ME, ME_BODY, 6, "Tense", MID), held=held_px(2, 0.4, HELD_PX), angle=6,
                        them=player(OPP, OPP_BODY, -7, "Tense", O_MID), their_held=(2, -1.0), raw=0.3, phase="partie", ghost=True,
                        theirs="2 052", mine="2 052", clock="0:08", clock_color=HURRY,
                        sides=(("ÉGALITÉ", w), ("0", w)), next=1, gust="0:06"),
    }


def main():
    os.makedirs(OUT, exist_ok=True)
    shots = []
    for name, s in moments().items():
        im = screen(s)
        im.convert("RGB").save(os.path.join(OUT, f"duel_direct_{name}_1_7.png"))
        shots.append(im)
        print(name)
    # Planche : les six moments côte à côte (deux rangées), à la moitié de la taille.
    k = 0.5
    sw, sh = int(W * k), int(H * k)
    gap = 24
    sheet = Image.new("RGB", (3 * sw + 4 * gap, 2 * sh + 3 * gap), (30, 22, 52))
    for i, im in enumerate(shots):
        x, y = gap + (i % 3) * (sw + gap), gap + (i // 3) * (sh + gap)
        sheet.paste(im.convert("RGB").resize((sw, sh), Image.LANCZOS), (x, y))
    sheet.save(os.path.join(OUT, "duel_direct_1_7.png"))
    for t in sp.TIGHT:
        print("SERRÉ :", t)
    print(f"{len(sp.TIGHT)} élément(s) trop serré(s)")


main()
