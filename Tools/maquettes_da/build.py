"""
Direction graphique « premium » (proposition, rien dans le jeu) : écrans composés en HTML (1080 × 1920, la référence
de l'interface), photographiés par shot.js. Tout est fait de dégradés, de reliefs et d'ombres simples : chaque élément
peut devenir une image 9-slice de l'ArtPack.

  python3 Tools/maquettes_da/scenes.py
  python3 Tools/maquettes_da/build.py
  node Tools/maquettes_da/shot.js            # JPEG dans docs/maquettes/da
"""
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
IMG = "file://" + os.path.join(ROOT, "Exports/maquettes_da/img")
ART = "file://" + os.path.join(ROOT, "Exports/art")
UI = ART + "/ui"
POR = ART + "/perso/portraits"
FONTS = "file://" + os.path.join(ROOT, "Tools/maquettes_da/fonts")
OUT = os.path.join(ROOT, "Exports/maquettes_da/html")
os.makedirs(OUT, exist_ok=True)

NAVY = "#14104A"      # contours et ombres : un bleu nuit, jamais du noir
SOFT = "#B9C4FF"      # texte secondaire sur fond bleu
# Boutons : (haut, milieu, bas, tranche, contour)
BTN = {
    "vert": ("#A6FF74", "#43D653", "#22B43C", "#128A2C", "#0B4A1E"),
    "or": ("#FFEC7A", "#FFC421", "#FF9F0A", "#C66A00", "#6B3200"),
    "bleu": ("#7CCBFF", "#2F8CFF", "#1F6BEA", "#1447B5", "#0B2A75"),
    "violet": ("#D2A8FF", "#9455F5", "#7438DE", "#4F1FAE", "#2D0F6E"),
    "rouge": ("#FF9A8A", "#F4453F", "#D92B34", "#A0151F", "#5C0810"),
    "nuit": ("#6570E6", "#3F47C2", "#3037A4", "#1E2278", NAVY),
}
# Rareté : (haut, bas, contour, nom)
RAR = {
    "c": ("#9FB2F2", "#5E70C6", "#27307C", "Commun"),
    "r": ("#62D2FF", "#2B78F0", "#0F3A9A", "Rare"),
    "e": ("#D598FF", "#8842EA", "#3D1891", "Épique"),
    "l": ("#FFE982", "#FF9D1A", "#8A4300", "Légendaire"),
}

CSS = """
@font-face{font-family:"Titre";src:url("FONTS/LilitaOne-Regular.ttf")}
@font-face{font-family:"Texte";src:url("FONTS/Fredoka.ttf");font-weight:300 700}
*{box-sizing:border-box;margin:0;padding:0}
html,body{width:1080px;height:1920px;overflow:hidden;background:#15122b}
div,i,b,img,span,svg{position:absolute}
.t{font-family:"Titre";color:#fff;line-height:1;white-space:nowrap;letter-spacing:.01em;-webkit-text-stroke:.16em var(--s,#14104A);paint-order:stroke fill;
   text-shadow:0 .075em 0 var(--s,#14104A),0 .16em .12em rgba(8,6,50,.35)}
.f{font-family:"Titre";line-height:1;white-space:nowrap;letter-spacing:.01em;color:transparent;-webkit-background-clip:text;background-clip:text}
.p{font-family:"Texte";font-weight:600;line-height:1.12;white-space:nowrap}
.c{text-align:center}.r{text-align:right}
.pan{border-radius:48px;background:linear-gradient(180deg,#3D44C0 0%,#2C3098 100%);
  box-shadow:inset 0 4px 0 rgba(255,255,255,.26),inset 0 -8px 0 rgba(10,8,60,.3),0 0 0 4px #14104A,0 14px 0 4px rgba(13,10,60,.5),0 34px 44px rgba(8,6,50,.45)}
.well{border-radius:34px;background:linear-gradient(180deg,#1F2279,#262A8C);box-shadow:inset 0 6px 0 rgba(8,6,50,.42),inset 0 0 0 3px rgba(8,6,50,.22),0 3px 0 rgba(255,255,255,.16)}
.chip{border-radius:60px;background:linear-gradient(180deg,#15115A,#1D1970);box-shadow:inset 0 5px 0 rgba(4,3,30,.5),0 3px 0 rgba(255,255,255,.2),0 0 0 3px #0D0A3C}
.gl{left:5%;right:5%;top:6px;height:44%;border-radius:999px 999px 60% 60%/100% 100% 40% 40%;background:linear-gradient(180deg,rgba(255,255,255,.5),rgba(255,255,255,.04))}
.om{filter:drop-shadow(0 10px 8px rgba(8,6,50,.38))}
"""


def page(name, body, title=""):
    css = CSS.replace("FONTS", FONTS)
    html = f'<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>{title}</title><style>{css}</style></head><body>{body}</body></html>'
    open(os.path.join(OUT, name + ".html"), "w", encoding="utf-8").write(html)
    print(name)


# ------------------------------------------------------------------ Textes
def t(text, x, y, w, size, color="#fff", align="c", stroke=NAVY, style=""):
    """Titre : blanc (ou couleur) cerné d'un bleu nuit, petite ombre portée."""
    return f'<div class="t {align}" style="left:{x}px;top:{y}px;width:{w}px;font-size:{size}px;color:{color};--s:{stroke};{style}">{text}</div>'


def tg(text, x, y, w, size, grad="linear-gradient(180deg,#FFF9C4 10%,#FFD23A 52%,#FF9A12 90%)", align="c", stroke="#6B3200"):
    """Titre en dégradé (or par défaut) : une couche cernée derrière, une couche dégradée devant."""
    base = f'left:{x}px;top:{y}px;width:{w}px;font-size:{size}px'
    return (f'<div class="t {align}" style="{base};color:{stroke};--s:{stroke}">{text}</div>'
            f'<div class="f {align}" style="{base};background-image:{grad}">{text}</div>')


def p(text, x, y, w, size, color=SOFT, align="c", weight=600, style=""):
    return f'<div class="p {align}" style="left:{x}px;top:{y}px;width:{w}px;font-size:{size}px;color:{color};font-weight:{weight};{style}">{text}</div>'


def img(src, x, y, w, h=None, style="", cls=""):
    hh = f"height:{h}px;" if h else ""
    return f'<img class="{cls}" src="{src}" style="left:{x}px;top:{y}px;width:{w}px;{hh}object-fit:contain;{style}">'


def icon(name, x, y, s, style=""):
    return img(f"{UI}/icon_{name}.png", x, y, s, s, style)


def box(x, y, w, h, style, inner="", cls=""):
    return f'<div class="{cls}" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;{style}">{inner}</div>'


# ------------------------------------------------------------------ Briques
def btn(x, y, w, h, kind, inner="", radius=None, lip=12):
    """Bouton en relief : face en dégradé, reflet en haut, tranche plus foncée dessous, ombre douce."""
    a, b_, c_, lp, out = BTN[kind]
    r = radius if radius is not None else min(h // 2, 44)
    st = (f"border-radius:{r}px;background:linear-gradient(180deg,{a} 0%,{b_} 48%,{c_} 100%);"
          f"box-shadow:inset 0 5px 0 rgba(255,255,255,.5),inset 0 -9px 0 rgba(0,0,0,.13),0 0 0 4px {out},0 {lip}px 0 4px {lp},0 {lip + 4}px 0 4px {out},0 {lip + 16}px 18px rgba(8,6,50,.4)")
    gl = f'<i class="gl" style="border-radius:{max(r - 8, 8)}px {max(r - 8, 8)}px 50% 50%/{max(r - 8, 8)}px {max(r - 8, 8)}px 30% 30%"></i>'
    return box(x, y, w, h, st, gl + inner)


def pan(x, y, w, h, inner="", style=""):
    return box(x, y, w, h, style, inner, "pan")


def well(x, y, w, h, inner="", style=""):
    return box(x, y, w, h, style, inner, "well")


def chip(x, y, w, h, inner="", style=""):
    return box(x, y, w, h, style, inner, "chip")


def coin(x, y, s):
    return img(f"{UI}/coins_1.png", x, y, s, s, "filter:drop-shadow(0 5px 4px rgba(8,6,50,.4))")


def coins(x, y, amount, w=310):
    """Compteur de pièces : la pièce déborde à gauche, le « + » vert à droite."""
    return (chip(x, y, w, 80, t(amount, 70, 17, w - 150, 50))
            + coin(x - 26, y - 14, 108)
            + btn(x + w - 68, y + 4, 68, 68, "vert", icon("Plus", 10, 10, 48), radius=34, lip=6))


def badge(x, y, s, kind, ic):
    a, b_, c_, lp, out = BTN[kind]
    return box(x, y, s, s, f"border-radius:50%;background:linear-gradient(180deg,{a},{c_});box-shadow:inset 0 3px 0 rgba(255,255,255,.55),0 0 0 4px {out},0 6px 0 4px rgba(8,6,50,.35)",
               icon(ic, s * 0.16, s * 0.16, s * 0.68))


def dot(x, y, text="!"):
    """Pastille rouge de notification."""
    return box(x, y, 54, 54, "border-radius:50%;background:linear-gradient(180deg,#FF8A7A,#E8303A);box-shadow:inset 0 3px 0 rgba(255,255,255,.5),0 0 0 4px #5C0810,0 5px 0 4px rgba(8,6,50,.3)",
               t(text, 0, 8, 54, 38, stroke="#5C0810"))


def sparkle(x, y, s, o=1.0, color="#fff"):
    return (f'<svg style="left:{x - s / 2}px;top:{y - s / 2}px;width:{s}px;height:{s}px;opacity:{o}" viewBox="-10 -10 20 20">'
            f'<path d="M0-10Q1.4-1.4 10 0Q1.4 1.4 0 10Q-1.4 1.4-10 0Q-1.4-1.4 0-10Z" fill="{color}"/></svg>')


def trophy(x, y, s):
    """Coupe dorée (icône de la barre du bas)."""
    return (f'<svg style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;filter:drop-shadow(0 5px 4px rgba(8,6,50,.4))" viewBox="0 0 100 100">'
            '<defs><linearGradient id="or" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF3A0"/><stop offset=".5" stop-color="#FFC629"/><stop offset="1" stop-color="#F08A00"/></linearGradient></defs>'
            '<g stroke="#6B3200" stroke-width="5" stroke-linejoin="round" stroke-linecap="round">'
            '<path d="M27 22H12c0 18 6 28 20 30M73 22h15c0 18-6 28-20 30" fill="none" stroke-width="7"/>'
            '<path d="M27 22H12c0 18 6 28 20 30M73 22h15c0 18-6 28-20 30" fill="none" stroke="#FFC629" stroke-width="3"/>'
            '<path d="M44 58h12v16H44z" fill="url(#or)"/><path d="M30 74h40a4 4 0 0 1 4 4v10H26V78a4 4 0 0 1 4-4z" fill="url(#or)"/>'
            '<path d="M24 12h52v22c0 18-11 30-26 30S24 52 24 34z" fill="url(#or)"/></g>'
            '<path d="M34 18v16c0 8 3 14 7 18" fill="none" stroke="#fff" stroke-opacity=".75" stroke-width="5" stroke-linecap="round"/>'
            '<path d="M50 24l4.2 8.6 9.4 1.3-6.8 6.6 1.6 9.3L50 45.4l-8.4 4.4 1.6-9.3-6.8-6.6 9.4-1.3z" fill="#fff" fill-opacity=".9"/></svg>')


# ------------------------------------------------------------------ Barre du bas (la même sur tous les écrans)
NAV = [("Boutique", "coffre"), ("Mon Basile", "moi"), ("Accueil", "accueil"), ("Duel", "duel"), ("Classement", "coupe")]


def nav_icon(kind, cx, cy, s):
    x, y = cx - s / 2, cy - s / 2
    if kind == "coffre":
        return img(f"{IMG}/coffre.png", x, y, s, s, cls="om")
    if kind == "moi":
        return img(f"{POR}/moi.png", x, y, s, s, cls="om")
    if kind == "duel":
        return img(f"{UI}/crest_2.png", x, y, s, s, cls="om")
    if kind == "coupe":
        return trophy(x, y, s)
    return btn(x + s * 0.06, y + s * 0.04, s * 0.88, s * 0.84, "vert", icon("Home", s * 0.17, s * 0.13, s * 0.54), radius=int(s * 0.42), lip=8)


def nav(active, dots=()):
    y0 = 1736
    out = box(0, y0, 1080, 184, "background:linear-gradient(180deg,#3A41BC 0%,#262A8E 55%,#1C1F72 100%);"
              f"box-shadow:inset 0 5px 0 rgba(255,255,255,.22),0 -4px 0 {NAVY},0 -20px 34px rgba(8,6,50,.42)")
    for i, (label, kind) in enumerate(NAV):
        x = i * 216
        on = label == active
        if on:
            out += box(x + 6, y0 - 30, 204, 214, "border-radius:36px 36px 0 0;background:linear-gradient(180deg,#6FA2FF 0%,#4069EA 46%,#2E45C4 100%);"
                       f"box-shadow:inset 0 5px 0 rgba(255,255,255,.45),0 0 0 4px {NAVY},0 -10px 30px rgba(110,160,255,.45)")
            out += nav_icon(kind, x + 108, y0 + 44, 148)
            out += t(label, x, y0 + 122, 216, 40)
        else:
            if i and NAV[i - 1][0] != active:
                out += box(x - 2, y0 + 34, 4, 116, "border-radius:2px;background:rgba(8,6,50,.35);box-shadow:2px 0 0 rgba(255,255,255,.08)")
            out += nav_icon(kind, x + 108, y0 + 70, 104)
            out += p(label, x, y0 + 130, 216, 34, SOFT, weight=700)
        if label in dots:
            out += dot(x + 138, y0 - (20 if on else 0) + 6, dots[label] if isinstance(dots, dict) else "!")
    return out


# ------------------------------------------------------------------ Fonds
def fond_scene(spot_y=38):
    """Fond de scène : bleu profond, halo de projecteur, trame discrète, rayons, vignette."""
    out = box(0, 0, 1080, 1920, f"background:radial-gradient(ellipse 78% 46% at 50% {spot_y}%,#86A8FF 0%,#4B5BEA 34%,#2A2399 68%,#1A1468 100%)")
    out += box(0, 0, 1080, 1920, "background-image:repeating-linear-gradient(45deg,rgba(255,255,255,.035) 0 3px,transparent 3px 54px),"
               "repeating-linear-gradient(-45deg,rgba(255,255,255,.035) 0 3px,transparent 3px 54px)")
    out += img(f"{UI}/rays.png", -110, -190, 1300, 1300, "opacity:.16;mix-blend-mode:screen")
    out += box(0, 0, 1080, 1920, "background:radial-gradient(ellipse 90% 70% at 50% 40%,transparent 55%,rgba(10,8,60,.55) 100%)")
    return out


def podium(cy, w=540):
    """Podium en volume : halo au sol, tranche foncée, plateau clair avec un anneau."""
    x = 540 - w / 2
    h = w * 0.2
    out = box(x - 90, cy - h * 0.2, w + 180, h * 1.9, "border-radius:50%;background:radial-gradient(rgba(150,190,255,.6),transparent 68%)")
    side = "background:linear-gradient(180deg,#3A41BC,#1B1E70)"
    out += box(x, cy + 34, w, h, f"border-radius:50%;{side};box-shadow:0 0 0 4px {NAVY},0 16px 22px rgba(8,6,50,.5)")
    out += box(x, cy + h / 2, w, 34, f"{side};box-shadow:-4px 0 0 {NAVY},4px 0 0 {NAVY}")
    out += box(x, cy, w, h, f"border-radius:50%;background:radial-gradient(ellipse 70% 80% at 50% 25%,#F2F6FF 0%,#B9CCFF 45%,#7C98F4 100%);box-shadow:inset 0 -7px 0 rgba(40,50,160,.35),0 0 0 4px {NAVY}")
    out += box(x + w * 0.14, cy + h * 0.17, w * 0.72, h * 0.62, "border-radius:50%;border:5px solid rgba(255,255,255,.7)")
    return out


# ------------------------------------------------------------------ Cartes d'objet
def etiquette(kind, info, cx, y):
    """Étiquette posée sur le bas d'une carte : prix, défi, événement, ligue, équipé."""
    if kind == "pieces":
        w = 196
        return chip(cx - w / 2, y, w, 58, t(info, 58, 11, w - 70, 40)) + coin(cx - w / 2 - 12, y - 10, 78)
    if kind == "equipe":
        w = 204
        a, b_, c_, lp, out = BTN["vert"]
        return box(cx - w / 2, y, w, 58, f"border-radius:30px;background:linear-gradient(180deg,{a},{c_});box-shadow:inset 0 4px 0 rgba(255,255,255,.5),0 0 0 4px {out},0 6px 0 4px rgba(8,6,50,.35)",
                   icon("Check", 12, 8, 42) + t("Équipé", 54, 11, w - 66, 38, stroke=out))
    if kind == "defi":
        ic, done, total = info
        w = 204
        return (chip(cx - w / 2, y, w, 58, box(5, 5, max(48, (w - 10) * done / total), 48, "border-radius:26px;background:linear-gradient(180deg,#A6FF74,#2FC046);box-shadow:inset 0 3px 0 rgba(255,255,255,.45)")
                     + t(f"{done} / {total}", 56, 11, w - 66, 38)) + badge(cx - w / 2 - 12, y - 5, 68, "nuit", ic))
    col = {"event": "violet", "ligue": "bleu"}[kind]
    a, b_, c_, lp, out = BTN[col]
    w = 216
    ic = img(f"{UI}/crest_1.png", 2, -6, 66, 66) if kind == "ligue" else icon("Calendar", 12, 8, 42)
    return box(cx - w / 2, y, w, 58, f"border-radius:30px;background:linear-gradient(180deg,{a},{c_});box-shadow:inset 0 4px 0 rgba(255,255,255,.45),0 0 0 4px {out},0 6px 0 4px rgba(8,6,50,.35)",
               ic + t(info, 60, 11, w - 70, 38, stroke=out))


def carte(x, y, w, h, src, name, rar, state="possede", info=None, zoom=1.0, lock=True):
    """Carte d'objet : couleur de la rareté, halo derrière l'objet, reflet, nom, étiquette d'état."""
    a, b_, out, _ = RAR[rar]
    ring = f"0 0 0 4px {out}" if state != "equipe" else f"0 0 0 5px #fff,0 0 0 11px #2FC046,0 0 0 15px #0B4A1E"
    st = (f"border-radius:36px;background:linear-gradient(180deg,{a} 0%,{b_} 100%);overflow:hidden;"
          f"box-shadow:inset 0 5px 0 rgba(255,255,255,.5),inset 0 -9px 0 rgba(8,6,50,.2)")
    ih = (h - 74) * zoom
    inner = box(w / 2 - h * 0.46, -h * 0.12, h * 0.92, h * 0.92, "border-radius:50%;background:radial-gradient(rgba(255,255,255,.6),rgba(255,255,255,0) 68%)")
    inner += box(-40, -30, 150, h + 60, "background:linear-gradient(90deg,rgba(255,255,255,0),rgba(255,255,255,.22),rgba(255,255,255,0));transform:rotate(18deg)")
    inner += img(src, w / 2 - ih / 2, (h - 70 - ih) / 2 + 8, ih, ih, cls="om")
    inner += box(0, h - 70, w, 70, "background:linear-gradient(180deg,rgba(8,6,50,0),rgba(8,6,50,.34))")
    inner += t(name, 0, h - 68, w, 40, stroke=out)
    res = box(x, y, w, h, f"border-radius:36px;box-shadow:{ring},0 12px 0 4px rgba(10,8,60,.42),0 22px 22px rgba(8,6,50,.35)", box(0, 0, w, h, st, inner))
    if state != "possede":
        res += etiquette(state, info, x + w / 2, y + h - 16)
    if lock and state in ("pieces", "event", "ligue"):
        res += badge(x - 10, y - 12, 62, "nuit", "Lock")
    return res


def pastille(x, y, s, color, state=""):
    """Pastille de couleur : une bille brillante."""
    ring = f"0 0 0 5px #fff,0 0 0 10px #2FC046,0 0 0 13px #0B4A1E" if state == "on" else "0 0 0 4px rgba(8,6,50,.55)"
    out = box(x, y, s, s, f"border-radius:50%;background:{color};box-shadow:inset 0 -7px 0 rgba(0,0,0,.2),inset 0 5px 0 rgba(255,255,255,.35),{ring},0 7px 0 4px rgba(8,6,50,.3)",
              box(s * 0.18, s * 0.1, s * 0.4, s * 0.24, "border-radius:50%;background:rgba(255,255,255,.55);transform:rotate(-24deg)"))
    if state == "piece":
        out += coin(x + s - 44, y + s - 44, 56)
    elif state in ("lock", "event"):
        out += badge(x + s - 40, y + s - 40, 48, "violet" if state == "event" else "nuit", "Calendar" if state == "event" else "Lock")
    return out


# ------------------------------------------------------------------ Écran : Mon Basile
# Ordre : la peau, la tête, puis le corps de haut en bas, et ce qu'on ajoute par-dessus (accessoire, planche).
# Chaque onglet montre l'objet seul : le haut sans tête, le pantalon sans chaussures, l'accessoire sans visage.
TABS = [("Peau", "peau"), ("Coiffure", f"{POR}/ch_Swoosh.png"), ("Haut", f"{IMG}/haut_Hoodie.png"), ("Bas", f"{IMG}/pantalon.png"),
        ("Chaussures", f"{ART}/perso/moi/shoe.png"), ("Accessoire", f"{IMG}/accessoire_Cap.png"), ("Planche", f"{ART}/planches/apercu_3.png"),
        ("Emotes", f"{IMG}/vignette_muscles.png")]


def perso_img(nom, cx, pieds, k=1.0):
    """Un personnage de scenes.py (cadre 680 × 595, pieds à y = 570, centré) : cx et pieds en pixels de l'écran."""
    return img(f"{IMG}/{nom}.png", cx - 340 * k, pieds - 570 * k, 680 * k, None, cls="om")


def onglets(active, py):
    """Onglets accrochés au panneau (haut du panneau en py). Renvoie (derrière le panneau, devant le panneau) :
    l'onglet choisi est de la couleur du panneau, monte plus haut et se fond dedans."""
    back, front, x = "", "", 30
    for name, src in TABS:
        on = name == active
        w = 118
        top, h = (py - 128, 140) if on else (py - 100, 130)
        bg = "linear-gradient(180deg,#5C66E2 0%,#3D44C0 78%)" if on else "linear-gradient(180deg,#2B2F98,#1E2176)"
        sh = f"inset 0 5px 0 rgba(255,255,255,{.42 if on else .16}),0 0 0 4px {NAVY}"
        s = 88 if on else 68
        if src == "peau":
            th = "".join(box(s * fx, s * fy, s * 0.46, s * 0.46, f"border-radius:50%;background:{c};box-shadow:inset 0 -4px 0 rgba(0,0,0,.18),0 0 0 3px {NAVY}")
                         for fx, fy, c in ((0.06, 0.1, "#FFD9B3"), (0.48, 0.1, "#E0AC69"), (0.27, 0.46, "#8D5524")))
        elif "planches" in src:
            th = img(src, -s * 0.1, s * 0.36, s * 1.2, s * 0.24, "transform:rotate(-30deg)")
        else:
            th = img(src, 0, 0, s, s)
        inner = box((w - s) / 2, 14 if on else 12, s, s, "filter:drop-shadow(0 5px 3px rgba(8,6,50,.4))", th)
        if on:
            inner += box(32, 0, w - 64, 8, "border-radius:0 0 8px 8px;background:linear-gradient(180deg,#FFF3A0,#FFC421);box-shadow:0 0 16px rgba(255,210,60,.95)")
        tab = box(x, top, w, h, f"border-radius:30px 30px 0 0;background:{bg};box-shadow:{sh};clip-path:inset(-12px -12px 0 -12px)", inner)
        if on:
            front += tab
        else:
            back += tab
        x += w + 9
    return back, front


def actions_perso():
    out = ""
    for x, y, ic, lab in ((40, 300, "Replay", "Hasard"), (40, 500, "Heart", "Tenues"), (920, 300, "Share", "Montrer")):
        out += btn(x, y, 120, 112, "nuit", icon(ic, 26, 20, 68), radius=36, lip=10) + t(lab, x - 50, y + 140, 220, 40)
    return out


def entete(title, amount="12 450"):
    return t(title, 44, 58, 640, 84, align="l") + coins(726, 62, amount)


def collection(owned, total):
    w = 190
    return (p("Collection", 50, 162, 200, 38, "#fff", "l", 700)
            + chip(238, 164, w, 40, box(5, 5, (w - 10) * owned / total, 30, "border-radius:16px;background:linear-gradient(180deg,#FFF3A0,#FFB51F);box-shadow:inset 0 3px 0 rgba(255,255,255,.5)"))
            + t(f"{owned} / {total}", 446, 164, 220, 38, align="l"))


HAIR = [("#7A4A2E", ""), ("#2A2A38", ""), ("#F4C430", ""), ("#E4572E", ""), ("#12B5A6", "on"), ("#F25CA2", "piece"), ("#9B5DE5", "lock"),
        ("conic-gradient(#FF5A5F,#FFC93C,#5BD16E,#4A9BFF,#A66CFF,#FF5A5F)", "event")]


def etincelles(pts):
    return "".join(sparkle(x, y, s, o) for x, y, s, o in pts)


def ecran_perso(onglet="Coiffure"):
    b = fond_scene(25)
    b += etincelles(((190, 262, 34, .9), (880, 232, 26, .7), (250, 640, 22, .6), (850, 590, 36, .85), (930, 470, 20, .6)))
    b += podium(616, 520)
    # Sur le podium : l'emote de base (Victoire) ; dans l'onglet Emotes, l'emote qu'on essaie.
    b += perso_img("emote_muscles" if onglet == "Emotes" else "emote_victoire", 540, 640, 0.86)
    if onglet == "Emotes":
        b += chip(400, 676, 280, 56, icon("Play", 14, 8, 40) + t("Aperçu", 56, 9, 210, 38))
    b += entete("Mon Basile") + collection(46, 180) + actions_perso()
    py, ph = 890, 820
    cw, ch_ = 312, 236
    if onglet == "Coiffure":
        g = t("Coiffure", 44, 32, 400, 58, align="l") + p("7 / 12 débloquées", 520, 44, 470, 40, SOFT, "r")
        rows = [[(f"{POR}/ch_Swoosh.png", "Mèche", "c", "equipe", None), (f"{POR}/ch_Curly.png", "Frisé", "r", "possede", None), (f"{POR}/ch_Long.png", "Longs", "c", "possede", None)],
                [(f"{POR}/ch_Pigtails.png", "Couettes", "r", "pieces", "800"), (f"{POR}/ch_Mohawk.png", "Iroquoise", "e", "defi", ("Flame", 3, 5)), (f"{POR}/ch_Afro.png", "Afro", "l", "event", "2 j 14 h")]]
        zoom = 1.06
    elif onglet == "Emotes":   # une par défaut (Victoire), les autres à gagner ou à acheter avec des pièces
        g = t("Emotes", 44, 32, 400, 58, align="l") + p("1 / 16 débloquée", 520, 44, 470, 40, SOFT, "r")
        V = lambda n: f"{IMG}/vignette_{n}.png"
        rows = [[(V("victoire"), "Victoire", "c", "equipe", None), (V("droit"), "Debout", "c", "pieces", "300"), (V("hanche"), "À l'aise", "c", "pieces", "300")],
                [(V("coucou"), "Coucou", "r", "pieces", "500"), (V("muscles"), "Costaud", "e", "defi", ("Flame", 3, 5)), (V("croises"), "Bras croisés", "l", "event", "2 j 14 h")]]
        zoom = 1.12
    else:   # un haut est montré seul, sans la tête
        g = t("Haut", 44, 32, 400, 58, align="l") + p("5 / 14 débloqués", 520, 44, 470, 40, SOFT, "r")
        rows = [[(f"{IMG}/haut_Hoodie.png", "Capuche", "r", "equipe", None), (f"{IMG}/haut_TShirt.png", "T-shirt", "c", "possede", None), (f"{IMG}/haut_Tank.png", "Débardeur", "c", "possede", None)],
                [(f"{IMG}/haut_Jersey.png", "Maillot", "r", "pieces", "600"), (f"{IMG}/haut_Jacket.png", "Veste", "e", "defi", ("Flame", 3, 5)), (f"{IMG}/haut_Space.png", "Espace", "l", "event", "2 j 14 h")]]
        zoom = 0.92
    if onglet == "Emotes":
        sw = p("Ton Basile la fait sur l'accueil, à la fin des parties et en duel.", 30, 14, 924, 34, "#fff", "c", 700)
        sw += p("Touche une emote pour l'essayer.", 30, 54, 924, 30, SOFT, "c", 600)
    else:
        sw = p("Couleur", 28, 26, 170, 40, "#fff", "l", 700)
        for i, (col, st) in enumerate(HAIR):
            sw += pastille(196 + i * 96, 14, 70, col, st)
    g += well(24, 108, 984, 100, sw)
    for r, row in enumerate(rows):
        for c, (src, n, ra, stt, inf) in enumerate(row):
            g += carte(24 + c * (cw + 24), 240 + r * (ch_ + 66), cw, ch_, src, n, ra, stt, inf, zoom=zoom)
    back, front = onglets(onglet, py)
    b += back + pan(24, py, 1032, ph, g) + front
    b += nav("Mon Basile", {"Boutique": "!"})
    page({"Coiffure": "2_mon_basile", "Haut": "2b_mon_basile_haut", "Emotes": "2c_mon_basile_emotes"}[onglet], b, "Mon Basile")


# ------------------------------------------------------------------ Écran : accueil
def logo(cx, y, w=860):
    """BASCULE : le logo du jeu actuel (7 lettres de couleur qui flottent), tel quel."""
    return img(f"{IMG}/logo.png", cx - w / 2, y, w, None, cls="om")


TUILE = (150, 136)


def tuile(x, y, src, label, s=104, extra="", kind="nuit"):
    """Raccourci de l'accueil : une tuile en relief, un vrai dessin qui tient dedans, le nom dessous."""
    w, h = TUILE
    return (btn(x, y, w, h, kind, radius=40, lip=10) + img(src, x + w / 2 - s / 2, y + h / 2 - 6 - s / 2, s, s, cls="om")
            + t(label, x + w / 2 - 110, y + h + 24, 220, 38) + extra)


def minuteur(cx, y, text, kind="nuit"):
    w = 150
    return chip(cx - w / 2, y, w, 46, t(text, 0, 8, w, 32))


def profil(x, y):
    out = chip(x + 60, y + 14, 380, 92, t("Max", 84, 10, 280, 44, align="l")
               + img(f"{UI}/crest_1.png", 78, 46, 50, 50) + p("Élite · 1 240 pts", 132, 53, 240, 32, SOFT, "l", 700))
    out += box(x, y, 124, 124, "border-radius:50%;background:linear-gradient(180deg,#FFF3A0,#FFB51F 60%,#E88A00);box-shadow:inset 0 4px 0 rgba(255,255,255,.6),0 0 0 4px #6B3200,0 8px 0 4px rgba(8,6,50,.4)",
               box(10, 10, 104, 104, f"border-radius:50%;overflow:hidden;background:radial-gradient(circle at 50% 30%,#9FC0FF,#3E53D6);box-shadow:inset 0 5px 0 rgba(8,6,50,.35),0 0 0 3px #6B3200",
                   img(f"{POR}/moi.png", -4, 2, 112, 112)))
    out += box(x + 76, y + 78, 60, 60, "border-radius:50%;background:linear-gradient(180deg,#7CCBFF,#1F6BEA);box-shadow:inset 0 3px 0 rgba(255,255,255,.55),0 0 0 4px #0B2A75,0 5px 0 4px rgba(8,6,50,.35)",
               t("7", 0, 9, 60, 42, stroke="#0B2A75"))
    return out


def ecran_accueil():
    dy = -400  # le monde remonte : Basile au milieu, le bouton JOUER sous le pouce
    b = box(0, 0, 1080, 1920, "background:#6FCB5C")
    b += img(f"{IMG}/monde.png", 0, dy, 1080, 1920)
    b += box(0, 1920 + dy - 4, 1080, 340, "background:linear-gradient(180deg,#63C255 0%,#3E9E4E 100%)")
    b += box(0, 0, 1080, 520, "background:linear-gradient(180deg,rgba(30,24,120,.78) 0%,rgba(40,50,170,.35) 55%,rgba(40,50,170,0) 100%)")
    b += box(0, 1320, 1080, 600, "background:linear-gradient(180deg,rgba(20,16,74,0) 0%,rgba(20,16,74,.55) 70%)")
    b += img(f"{UI}/rays.png", -60, 330, 1200, 1200, "opacity:.22;mix-blend-mode:soft-light")
    # Basile, ombre au sol
    b += box(350, 1282, 380, 56, "border-radius:50%;background:radial-gradient(rgba(8,40,20,.42),transparent 70%)")
    b += perso_img("moi_planche", 540, 1312, 0.94)
    # En-tête
    b += profil(36, 52) + coins(726, 62, "12 450")
    b += logo(540, 196)
    b += etincelles(((150, 250, 30, .95), (940, 240, 38, .95), (870, 420, 22, .8), (214, 430, 20, .7)))
    # Raccourcis
    gx, dx = 36, 1080 - 36 - TUILE[0]
    b += tuile(gx, 500, f"{UI}/week.png", "Cadeau", extra=dot(gx + 112, 484))
    b += tuile(gx, 790, f"{UI}/quest.png", "Quêtes", extra=dot(gx + 112, 774, "2"))
    b += tuile(dx, 500, f"{IMG}/coffre.png", "Coffre", s=98, extra=minuteur(dx + TUILE[0] / 2, 500 + TUILE[1] + 76, "2 h 10"))
    b += tuile(dx, 790, f"{IMG}/roue.png", "Roue", s=108)
    # Saison : bandeau au-dessus du bouton
    sx, sy, sw_ = 150, 1352, 780
    frac = 0.68
    b += chip(sx, sy, sw_, 76, box(6, 6, (sw_ - 12) * frac, 64, "border-radius:34px;background:linear-gradient(180deg,#FFF3A0,#FFB51F);box-shadow:inset 0 4px 0 rgba(255,255,255,.55)")
              + t("Saison 1 · niveau 7", 90, 18, 420, 42, align="l") + t("340 / 500", sw_ - 300, 20, 210, 38, align="r"))
    b += img(f"{UI}/crest_0.png", sx - 44, sy - 30, 132, 132, cls="om")
    # Prochaine récompense de la saison : l'objet seul (le casque, sans tête), aux couleurs de sa rareté (légendaire).
    b += box(sx + sw_ - 78, sy - 16, 108, 108, "border-radius:30px;background:linear-gradient(180deg,#FFE982,#FF9D1A);box-shadow:inset 0 4px 0 rgba(255,255,255,.5),0 0 0 4px #8A4300,0 8px 0 4px rgba(8,6,50,.4)",
             img(f"{IMG}/accessoire_Viking.png", 10, 10, 88, 88, cls="om"))
    # JOUER
    # JOUER : sous le pouce, bien au-dessus de la barre du bas (l'onglet ouvert monte jusqu'à y = 1706)
    b += btn(190, 1482, 700, 160, "vert", icon("Play", 150, 28, 104) + t("JOUER", 240, 26, 360, 112, stroke="#0B4A1E"), radius=56, lip=16)
    b += nav("Accueil", {"Boutique": "!"})
    page("1_accueil", b, "Accueil")


# ------------------------------------------------------------------ Écran : boutique
def ruban(cx, y, w, h, text, kind="rouge", size=None):
    a, b_, c_, lp, out = BTN[kind]
    res = ""
    for side in (-1, 1):
        clip = "polygon(0 0,100% 0,100% 100%,0 100%,32% 50%)" if side < 0 else "polygon(0 0,100% 0,68% 50%,100% 100%,0 100%)"
        res += box(cx + side * (w / 2 + 14) - 36, y + 14, 72, h, f"background:{lp};clip-path:{clip}")
    res += box(cx - w / 2, y, w, h, f"border-radius:14px;background:linear-gradient(180deg,{a},{b_} 50%,{c_});box-shadow:inset 0 4px 0 rgba(255,255,255,.5),inset 0 -6px 0 rgba(0,0,0,.14),0 0 0 4px {out},0 8px 0 4px rgba(8,6,50,.35)",
               t(text, 0, (h - (size or h * 0.6)) / 2 - 2, w, size or h * 0.6, stroke=out))
    return res


def section(y, title, right=""):
    return (box(44, y + 22, 10, 42, "border-radius:5px;background:linear-gradient(180deg,#FFF3A0,#FFB51F);box-shadow:0 0 12px rgba(255,200,60,.8)")
            + t(title, 70, y + 14, 600, 56, align="l") + right)


def avantage(x, y, w, ic_html, text):
    return box(x, y, w, 66, "border-radius:33px;background:rgba(90,40,0,.32);box-shadow:inset 0 4px 0 rgba(60,20,0,.3),0 2px 0 rgba(255,255,255,.35)", ic_html + t(text, 74, 14, w - 84, 38, align="l", stroke="#6B3200"))


def prix(x, y, w, h, text, kind="vert", size=None):
    return btn(x, y, w, h, kind, t(text, 0, (h - (size or h * 0.52)) / 2 - 2, w, size or h * 0.52, stroke=BTN[kind][4]), lip=10)


def pack(x, y, w, h, src, amount, price, bonus=None, s=150):
    inner = box(w / 2 - 140, -50, 280, 280, "border-radius:50%;background:radial-gradient(rgba(255,255,255,.6),rgba(255,255,255,0) 66%)")
    inner += img(src, w / 2 - s / 2, 8, s, s, cls="om")
    inner += tg(amount, 0, 150, w, 60)
    res = box(x, y, w, h, f"border-radius:40px;background:linear-gradient(180deg,#6570E6,#3037A4);box-shadow:inset 0 5px 0 rgba(255,255,255,.4),inset 0 -9px 0 rgba(8,6,50,.25),0 0 0 4px {NAVY},0 12px 0 4px rgba(10,8,60,.45),0 24px 22px rgba(8,6,50,.35)", inner)
    res += prix(x + 24, y + h - 100, w - 48, 80, price)
    if bonus:
        res += ruban(x + w - 110, y - 22, 150, 54, bonus, "rouge", 36)
    return res


def ecran_boutique():
    b = fond_scene(16)
    b += entete("Boutique")
    # Offre vedette : un vrai visuel, pas une icône agrandie
    hx, hy, hw, hh = 24, 204, 1032, 384
    hero = img(f"{UI}/rays.png", -180, -330, 1000, 1000, "opacity:.5;mix-blend-mode:soft-light")
    hero += box(-60, 140, 520, 300, "border-radius:50%;background:radial-gradient(rgba(255,255,255,.75),rgba(255,255,255,0) 68%)")
    hero += box(0, hh - 120, hw, 120, "background:linear-gradient(180deg,rgba(120,50,0,0),rgba(120,50,0,.35))")
    b += box(hx, hy, hw, hh, f"border-radius:48px;box-shadow:0 0 0 4px #6B3200,0 0 0 9px #FFE982,0 0 0 13px #6B3200,0 16px 0 13px rgba(10,8,60,.45),0 34px 40px rgba(8,6,50,.45)",
             box(0, 0, hw, hh, "border-radius:48px;overflow:hidden;background:linear-gradient(160deg,#FFE982 0%,#FFB52A 46%,#FF7F1F 100%);box-shadow:inset 0 6px 0 rgba(255,255,255,.55),inset 0 -10px 0 rgba(120,50,0,.25)", hero))
    b += perso_img("dore_fier", 214, 574, 0.8)
    b += etincelles(((70, 290, 30, .95), (372, 262, 24, .9), (384, 470, 20, .8), (60, 520, 18, .8)))
    b += tg("Offre de départ", 400, 254, 560, 66, "linear-gradient(180deg,#fff 20%,#FFF6C8 80%)", "l")
    b += avantage(404, 332, 400, icon("Film", 14, 8, 50), "Sans pubs imposées")
    b += avantage(404, 406, 300, coin(4, -4, 72), "2 000 pièces")
    b += avantage(718, 406, 300, img(f"{ART}/heads/61.png", 6, 0, 66, 66), "Basile doré")
    b += chip(404, 496, 290, 62, icon("Calendar", 14, 9, 44) + t("47 h 12", 64, 13, 216, 40, align="l"))
    b += prix(716, 482, 304, 84, "3,99 €")
    b += ruban(900, 178, 190, 64, "-60 %", "rouge", 44)
    # Boutique du jour
    y = 618
    b += section(y, "Boutique du jour", chip(726, y + 14, 310, 58, icon("Calendar", 14, 7, 44) + t("encore 9 h", 62, 11, 240, 38, align="l")))
    cw, ch_ = 328, 244
    for i, (src, name, ra, price_) in enumerate(((f"{IMG}/accessoire_Wizard.png", "Magicien", "e", "2 500"), (f"{IMG}/haut_Jersey.png", "Maillot", "r", "600"), (f"{IMG}/accessoire_Viking.png", "Viking", "l", "4 000"))):
        b += carte(24 + i * (cw + 24), y + 92, cw, ch_, src, name, ra, "pieces", price_, zoom=0.9, lock=False)   # l'objet seul
    # Sans pub et pièces gratuites
    y = 1028
    for i, (kind, ic_html, title, sub, action) in enumerate((
            ("violet", icon("Film", 22, 40, 96), "Sans publicité", "Plus aucune pub", prix(292, 110, 188, 62, "2,99 €", size=38)),
            ("bleu", coin(14, 30, 116), "60 pièces", "Encore 5 aujourd'hui", btn(292, 110, 188, 62, "vert", icon("Film", 68, 6, 50), lip=10)))):
        a, b_, c_, lp, out = BTN[kind]
        x = 24 + i * 528
        b += box(x, y, 504, 190, f"border-radius:40px;background:linear-gradient(180deg,{a} 0%,{b_} 40%,{c_} 100%);box-shadow:inset 0 5px 0 rgba(255,255,255,.45),inset 0 -9px 0 rgba(8,6,50,.2),0 0 0 4px {out},0 12px 0 4px rgba(10,8,60,.45),0 24px 22px rgba(8,6,50,.35)",
                 box(-30, -40, 220, 260, "border-radius:50%;background:radial-gradient(rgba(255,255,255,.5),rgba(255,255,255,0) 68%)") + ic_html
                 + t(title, 144, 20, 350, 48, align="l", stroke=out) + p(sub, 146, 72, 350, 30, "#fff", "l", 700) + action)
    # Pièces
    y = 1240
    b += section(y, "Pièces")
    for i, (src, amount, price_, bonus) in enumerate(((f"{UI}/coins_2.png", "600", "0,99 €", None), (f"{UI}/coins_3.png", "2 200", "2,99 €", "+20 %"), (f"{UI}/coins_6.png", "6 000", "6,99 €", "+40 %"))):
        b += pack(24 + i * 352, y + 88, 328, 316, src, amount, price_, bonus)
    b += nav("Boutique")
    page("3_boutique", b, "Boutique")


# ------------------------------------------------------------------ Écran : nouvel objet
def ecran_recompense():
    b = fond_scene(40)
    b += box(0, 0, 1080, 1920, "background:rgba(14,10,60,.62)")
    b += box(-460, -210, 2000, 2000, "border-radius:50%;background:repeating-conic-gradient(from 4deg,rgba(255,214,90,.34) 0 6deg,rgba(255,214,90,0) 6deg 15deg);"
             "-webkit-mask-image:radial-gradient(circle,#000 12%,transparent 62%);mask-image:radial-gradient(circle,#000 12%,transparent 62%)")
    b += box(140, 390, 800, 800, "border-radius:50%;background:radial-gradient(rgba(255,226,120,.75),rgba(255,180,40,.25) 45%,transparent 68%)")
    for x, y, c, r in ((120, 300, "#FFC421", 20), (950, 340, "#F4453F", -25), (200, 1180, "#43D653", 35), (900, 1160, "#2F8CFF", 10), (70, 760, "#9455F5", -15), (1010, 800, "#FFC421", 40),
                       (210, 130, "#2F8CFF", 50), (880, 120, "#43D653", -40)):
        b += box(x, y, 26, 44, f"border-radius:8px;background:{c};transform:rotate({r}deg);box-shadow:inset 0 4px 0 rgba(255,255,255,.45),0 0 0 3px {NAVY}")
    b += etincelles(((200, 520, 46, 1), (884, 470, 56, 1), (150, 960, 30, .9), (930, 1010, 38, .95), (540, 330, 26, .9), (300, 1130, 22, .8), (800, 1150, 26, .85)))
    b += t("Nouvel objet !", 0, 150, 1080, 104)
    # Carte légendaire, Basile la porte déjà
    cx, cy, cw, ch_ = 240, 420, 600, 700
    a, b_, out, _ = RAR["l"]
    inner = img(f"{UI}/rays.png", -200, -180, 1000, 1000, "opacity:.55;mix-blend-mode:soft-light")
    inner += box(20, 60, 560, 560, "border-radius:50%;background:radial-gradient(rgba(255,255,255,.85),rgba(255,255,255,0) 66%)")
    inner += box(-80, -40, 230, 800, "background:linear-gradient(90deg,rgba(255,255,255,0),rgba(255,255,255,.28),rgba(255,255,255,0));transform:rotate(18deg)")
    inner += box(0, ch_ - 190, cw, 190, "background:linear-gradient(180deg,rgba(120,50,0,0),rgba(120,50,0,.4))")
    b += box(cx, cy, cw, ch_, f"border-radius:56px;transform:rotate(-2deg);box-shadow:0 0 0 5px {out},0 0 0 12px #FFF3A0,0 0 0 17px {out},0 20px 0 17px rgba(10,8,60,.5),0 0 90px 30px rgba(255,200,60,.55)",
             box(0, 0, cw, ch_, f"border-radius:56px;overflow:hidden;background:linear-gradient(180deg,{a} 0%,{b_} 100%);box-shadow:inset 0 7px 0 rgba(255,255,255,.55),inset 0 -12px 0 rgba(120,50,0,.25)", inner))
    b += perso_img("victoire_viking", 540, 1046, 1.0)
    b += ruban(540, 1060, 470, 92, "LÉGENDAIRE", "or", 58)
    b += t("Casque de viking", 0, 1226, 1080, 84)
    b += p("Récompense de saison · niveau 10", 0, 1326, 1080, 44, "#DCE4FF")
    b += btn(210, 1450, 660, 164, "vert", t("Équiper", 0, 32, 660, 100, stroke="#0B4A1E"), radius=56, lip=16)
    b += btn(350, 1690, 380, 104, "nuit", t("Plus tard", 0, 26, 380, 52), lip=10)
    page("4_nouvel_objet", b, "Nouvel objet")



# ------------------------------------------------------------------ Briques des écrans de jeu et des listes
SOL = 1710            # le sol du monde (monde.png), en pixels de l'écran
PARTIE = (720, 690)   # partie_*.png : largeur, et hauteur des pieds dans l'image (Basile en partie, échelle du jeu)


def monde(dy=0, flou=0):
    st = f"filter:blur({flou}px) saturate(.9)" if flou else ""
    return (box(0, 0, 1080, 1920, "background:#6FCB5C") + img(f"{IMG}/monde.png", 0, dy, 1080, 1920, st)
            + box(0, 1920 + dy - 4, 1080, 420, "background:linear-gradient(180deg,#63C255 0%,#3E9E4E 100%)"))


def en_partie(nom, cx, sol, k=1.0):
    """Basile et sa planche chargée, à l'échelle du jeu (k = 1) : pieds au sol."""
    w, pieds = PARTIE
    return img(f"{IMG}/{nom}.png", cx - w / 2 * k, sol - pieds * k, w * k, None, cls="om")


def rond(x, y, s, kind, ic, ic_k=.56):
    """Bouton rond (pause, retour, fermer)."""
    return btn(x, y, s, s, kind, icon(ic, s * (1 - ic_k) / 2, s * (1 - ic_k) / 2 - 3, s * ic_k), radius=int(s / 2), lip=8)


def retour(title, amount=None):
    out = rond(36, 52, 104, "nuit", "Back") + t(title, 160, 64, 600, 80, align="l")
    return out + (coins(726, 62, amount) if amount else "")


def jauge(x, y, w, pos, h=56):
    """Jauge d'équilibre : vert au centre, orange puis rouge aux bords ; le curseur blanc montre la pente."""
    fond = ("background:linear-gradient(90deg,#F4453F 0%,#FF9F0A 18%,#FFD23A 30%,#43D653 42%,#43D653 58%,#FFD23A 70%,#FF9F0A 82%,#F4453F 100%);"
            "box-shadow:inset 0 5px 0 rgba(255,255,255,.4),inset 0 -6px 0 rgba(0,0,0,.18)")
    curs = box((w - 24) * pos - 12, -14, 48, h + 28, "border-radius:24px;background:linear-gradient(180deg,#fff,#DCE4FF);"
               f"box-shadow:inset 0 -5px 0 rgba(40,50,160,.25),0 0 0 4px {NAVY},0 6px 8px rgba(8,6,50,.4)")
    return chip(x, y, w, h + 16, box(8, 8, w - 16, h, f"border-radius:{h / 2}px;{fond}", curs))


def barre(x, y, w, h, frac, grad="linear-gradient(180deg,#FFF3A0,#FFB51F)"):
    return chip(x, y, w, h, box(6, 6, max(h - 12, (w - 12) * frac), h - 12, f"border-radius:{h}px;background:{grad};box-shadow:inset 0 4px 0 rgba(255,255,255,.55)"))


def suivant(x, y, v):
    """Carte « Suivant » : le prochain poids."""
    return (pan(x, y, 170, 196, t("Suivant", 0, 16, 170, 38) + box(20, 64, 130, 116, "", img(f"{IMG}/poids_{v}.png", 0, 0, 130, 116, cls="om")), "border-radius:40px"))


def portrait(x, y, s, src, ring="#FFC629", out="#6B3200"):
    return box(x, y, s, s, f"border-radius:50%;background:linear-gradient(180deg,#FFF3A0,{ring} 60%);box-shadow:inset 0 4px 0 rgba(255,255,255,.6),0 0 0 4px {out},0 6px 0 4px rgba(8,6,50,.35)",
               box(s * .08, s * .08, s * .84, s * .84, f"border-radius:50%;overflow:hidden;background:radial-gradient(circle at 50% 30%,#9FC0FF,#3E53D6);box-shadow:inset 0 4px 0 rgba(8,6,50,.35),0 0 0 3px {out}",
                   img(src, -s * .04, s * .02, s * .92, s * .92)))


def interrupteur(x, y, on):
    a, b_, c_, lp, out = BTN["vert" if on else "nuit"]
    fond = f"background:linear-gradient(180deg,{a},{c_})" if on else "background:linear-gradient(180deg,#1A1765,#24208A)"
    return box(x, y, 124, 66, f"border-radius:33px;{fond};box-shadow:inset 0 5px 0 rgba({'255,255,255,.45' if on else '4,3,30,.5'}),0 0 0 4px {out if on else '#0D0A3C'}",
               box(68 if on else 6, 6, 54, 54, f"border-radius:50%;background:linear-gradient(180deg,#fff,#DCE4FF);box-shadow:inset 0 -4px 0 rgba(40,50,160,.25),0 4px 4px rgba(8,6,50,.35)"))


def ligne(y, ic, kind, texte, droite="", sous=None, h=104):
    """Une ligne de réglage : pastille colorée, texte, contrôle à droite."""
    out = badge(24, (h - 72) / 2, 72, kind, ic)
    if sous:
        out += t(texte, 118, h / 2 - 38, 560, 44, align="l") + p(sous, 120, h / 2 + 10, 560, 30, SOFT, "l", 600)
    else:
        out += t(texte, 118, h / 2 - 22, 560, 44, align="l")
    return box(0, y, 1000, h, "", out + droite)


def separateur(y):
    return box(24, y - 2, 952, 4, "border-radius:2px;background:rgba(8,6,50,.32);box-shadow:0 2px 0 rgba(255,255,255,.1)")


# ------------------------------------------------------------------ Écran : partie en cours
def ecran_partie():
    b = monde(0)
    b += en_partie("partie_moi", 540, SOL)
    # Le poids tenu au-dessus de la planche, et sa ligne de visée
    b += box(318, 600, 6, 400, "background:repeating-linear-gradient(180deg,rgba(255,255,255,.85) 0 22px,transparent 22px 40px);border-radius:3px")
    b += img(f"{IMG}/poids_8.png", 254, 486, 134, None, cls="om")
    # Combo
    b += tg("COMBO ×1,5", 560, 520, 470, 70) + t("+48", 560, 600, 470, 84)
    b += etincelles(((620, 520, 30, .95), (980, 560, 24, .9)))
    # En-tête : pause, score et record, suivant
    b += rond(36, 52, 112, "nuit", "Pause")
    b += t("1 284", 240, 40, 600, 128)
    b += chip(380, 176, 320, 62, img(f"{UI}/icon_Crown.png", 16, 6, 50, 50) + t("Record 2 310", 70, 12, 236, 38))
    b += suivant(874, 44, 2)
    # Jauge d'équilibre, et la progression vers le monde suivant
    b += jauge(150, 270, 780, 0.68)
    b += barre(240, 372, 600, 40, 0.55) + img(f"{UI}/crest_0.png", 196, 352, 80, 80, cls="om") + p("Village → Forêt", 240, 418, 600, 30, "#fff", weight=700, style="text-shadow:0 2px 0 rgba(8,6,50,.6)")
    page("6_partie", b, "Partie")


# ------------------------------------------------------------------ Écran : fin de partie
def ecran_fin():
    b = monde(0, 10) + box(0, 0, 1080, 1920, "background:linear-gradient(180deg,rgba(20,16,90,.82) 0%,rgba(20,16,90,.62) 50%,rgba(12,10,60,.9) 100%)")
    b += box(-300, -120, 1680, 1400, "border-radius:50%;background:repeating-conic-gradient(from 4deg,rgba(255,214,90,.16) 0 6deg,rgba(255,214,90,0) 6deg 15deg);"
             "-webkit-mask-image:radial-gradient(circle,#000 10%,transparent 60%);mask-image:radial-gradient(circle,#000 10%,transparent 60%)")
    b += p("Basile a lâché !", 0, 66, 1080, 46, "#DCE4FF", weight=700)
    b += tg("« Funambule de l'extrême »", 0, 124, 1080, 64)
    # Le score
    px_, py_, pw, ph = 60, 236, 960, 560
    g = p("SCORE", 0, 34, pw, 40, SOFT, weight=700)
    g += tg("2 486", 0, 78, pw, 190)
    g += p("Sauvetage de justesse · 97 %", 0, 400, pw, 40, "#fff", weight=700)
    g += barre(150, 470, 660, 56, 0.72, "linear-gradient(180deg,#A6FF74,#2FC046)") + t("+258 XP", 470, 480, 330, 38, align="r")
    g += box(96, 456, 84, 84, "border-radius:50%;background:linear-gradient(180deg,#7CCBFF,#1F6BEA);box-shadow:inset 0 3px 0 rgba(255,255,255,.55),0 0 0 4px #0B2A75,0 5px 0 4px rgba(8,6,50,.35)",
             t("7", 0, 14, 84, 54, stroke="#0B2A75"))
    b += pan(px_, py_, pw, ph, g)
    b += ruban(540, 534, 520, 80, "NOUVEAU RECORD !", "rouge", 50)
    b += etincelles(((120, 300, 40, 1), (960, 290, 34, .95), (930, 560, 26, .9), (150, 600, 22, .8)))
    # Basile, content, qui dépasse du panneau
    b += img(f"{IMG}/fin_moi.png", 700, 818, 360, None, cls="om")
    # Les gains
    b += chip(60, 852, 300, 96, coin(-14, -12, 120) + t("+99", 110, 22, 170, 56, align="l"))
    b += btn(390, 852, 290, 96, "violet", icon("Film", 36, 18, 60) + t("× 2", 110, 18, 160, 60, stroke="#2D0F6E"), lip=10)
    b += btn(60, 1000, 620, 150, "or", img(f"{IMG}/coffre.png", 26, 14, 120, 120) + t("Ouvrir le coffre !", 150, 44, 450, 60, stroke="#6B3200"), lip=14)
    # Une seule grande action : rejouer. Revivre en second, puis partager et accueil.
    b += btn(60, 1214, 960, 128, "violet", icon("Film", 220, 28, 72) + t("Revivre", 310, 26, 420, 74, align="l", stroke="#2D0F6E"), lip=12)
    b += btn(60, 1408, 960, 176, "vert", icon("Replay", 210, 32, 112) + t("REJOUER", 340, 34, 500, 106, align="l", stroke="#0B4A1E"), radius=60, lip=16)
    b += btn(60, 1660, 460, 112, "bleu", icon("Share", 70, 24, 64) + t("Partager", 150, 26, 300, 58, align="l", stroke="#0B2A75"), lip=10)
    b += btn(560, 1660, 460, 112, "nuit", icon("Home", 80, 24, 64) + t("Accueil", 160, 26, 280, 58, align="l"), lip=10)
    page("7_fin_de_partie", b, "Fin de partie")


# ------------------------------------------------------------------ Écran : duel en direct
def ecran_duel():
    # En haut, la caméra de l'adversaire ; en bas, la tienne. Une barre au milieu dit qui mène.
    haut, milieu = 760, 120
    adv = box(0, 0, 1080, haut, "overflow:hidden", img(f"{IMG}/monde.png", 0, -900, 1080, 1920) + en_partie("partie_lea", 540, SOL - 900 - 40, 0.92)
              + box(0, 0, 1080, haut, "background:linear-gradient(180deg,rgba(20,16,74,.35),rgba(20,16,74,0) 30%)"))
    b = box(0, 0, 1080, 1920, "background:#2A2399") + adv
    b += box(0, haut - 6, 1080, 12, f"background:{NAVY}")
    # L'adversaire : carte, score, sa jauge
    b += chip(150, 46, 430, 104, t("Sami", 118, 10, 300, 46, align="l") + t("248", 118, 52, 300, 46, align="l", stroke="#6B3200", style="color:#FFE16B"))
    b += portrait(56, 34, 128, f"{POR}/v2.png", "#FF9A8A", "#5C0810")
    b += box(800, 40, 240, 70, "border-radius:35px;background:linear-gradient(180deg,#FF9A8A,#D92B34);box-shadow:inset 0 4px 0 rgba(255,255,255,.45),0 0 0 4px #5C0810",
             box(26, 23, 24, 24, "border-radius:50%;background:#fff;box-shadow:0 0 12px #fff") + t("EN DIRECT", 60, 15, 170, 38, stroke="#5C0810"))
    b += jauge(680, 140, 360, 0.42, 40)
    # La barre du duel
    y = haut + 6
    b += box(0, y, 1080, milieu, "background:linear-gradient(180deg,#3D44C0,#262A8E);box-shadow:inset 0 5px 0 rgba(255,255,255,.2),inset 0 -6px 0 rgba(8,6,50,.4)",
             t("TU MÈNES", 40, 30, 330, 58, align="l", stroke="#0B4A1E", style="color:#B4FF86") + t("+64", 710, 30, 330, 58, align="r", stroke="#0B4A1E", style="color:#B4FF86"))
    b += box(540 - 100, y - 40, 200, 200, "border-radius:50%;background:linear-gradient(180deg,#FFF3A0,#FFC421 55%,#F08A00);box-shadow:inset 0 6px 0 rgba(255,255,255,.6),inset 0 -8px 0 rgba(120,50,0,.25),0 0 0 5px #6B3200,0 10px 0 5px rgba(8,6,50,.4),0 0 40px rgba(255,200,60,.7)",
             t("1:42", 0, 62, 200, 76, stroke="#6B3200"))
    # Toi : ta partie en bas
    y0 = haut + milieu
    moi = box(0, 0, 1080, 1920 - y0, "overflow:hidden", img(f"{IMG}/monde.png", 0, -y0 + 180, 1080, 1920) + en_partie("partie_moi", 540, SOL - y0 + 180, 0.9))
    b += box(0, y0, 1080, 1920 - y0, "", moi)
    b += box(0, y0, 1080, 10, "background:linear-gradient(180deg,rgba(8,6,50,.5),transparent)")
    b += portrait(36, y0 + 34, 120, f"{POR}/moi.png", "#7CCBFF", "#0B2A75")
    b += chip(130, y0 + 46, 300, 96, t("Toi", 50, 8, 230, 44, align="l") + t("312", 50, 48, 230, 44, align="l", stroke="#6B3200", style="color:#FFE16B"))
    b += suivant(874, y0 + 30, 8)
    b += jauge(220, y0 + 180, 640, 0.6)
    b += box(306, y0 + 400, 6, 220, "background:repeating-linear-gradient(180deg,rgba(255,255,255,.85) 0 22px,transparent 22px 40px);border-radius:3px")
    b += img(f"{IMG}/poids_16.png", 240, y0 + 286, 136, None, cls="om")
    b += box(36, 1800, 96, 96, "border-radius:50%;background:rgba(20,16,74,.55);box-shadow:0 0 0 4px rgba(255,255,255,.9)", icon("Close", 22, 22, 52))
    page("8_duel", b, "Duel en direct")


# ------------------------------------------------------------------ Écran : classement (ligue)
def ecran_classement():
    b = fond_scene(20)
    b += retour("Classement", "12 450")
    # Choix du classement
    b += chip(40, 188, 1000, 92, "".join(
        (btn(8 + i * 328, 8, 320, 76, "bleu", t(n, 0, 16, 320, 44, stroke="#0B2A75"), lip=6) if i == 0 else t(n, 8 + i * 328, 24, 320, 44, style="color:#B9C4FF"))
        for i, n in enumerate(("Ligue", "Monde", "Amis"))))
    # Ta division
    g = img(f"{UI}/rays.png", -300, -380, 900, 900, "opacity:.4;mix-blend-mode:soft-light")
    g += img(f"{UI}/crest_1.png", 24, 10, 230, 230, cls="om")
    g += tg("Division Élite", 270, 34, 660, 74, "linear-gradient(180deg,#fff 20%,#F1E2FF 80%)", "l", "#2D0F6E")
    g += t("4e · 135 points", 272, 118, 600, 50, align="l", stroke="#2D0F6E")
    g += chip(272, 178, 420, 56, icon("Calendar", 12, 6, 44) + t("fin dans 2 j 5 h", 62, 10, 340, 38, align="l"))
    b += box(40, 320, 1000, 260, "border-radius:46px;box-shadow:0 0 0 4px #2D0F6E,0 14px 0 4px rgba(10,8,60,.45),0 30px 34px rgba(8,6,50,.4)",
             box(0, 0, 1000, 260, "border-radius:46px;overflow:hidden;background:linear-gradient(160deg,#D598FF 0%,#9455F5 50%,#6A2FD1 100%);box-shadow:inset 0 6px 0 rgba(255,255,255,.45)", g))
    # Les récompenses de la semaine
    for i, (nom, places, gain, kind) in enumerate((("Légende", "1 à 3", "500", "or"), ("Élite", "4 à 10", "250", "violet"), ("Challenger", "11 à 30", "100", "bleu"))):
        a, b_, c_, lp, out = BTN[kind]
        x = 40 + i * 340
        b += box(x, 620, 320, 150, f"border-radius:34px;background:linear-gradient(180deg,{a},{c_});box-shadow:inset 0 5px 0 rgba(255,255,255,.45),0 0 0 4px {out},0 10px 0 4px rgba(8,6,50,.4)",
                 t(nom, 0, 14, 320, 44, stroke=out) + p(f"Places {places}", 0, 62, 320, 30, "#fff", weight=700)
                 + chip(70, 96, 180, 44, t(gain, 50, 6, 120, 34)) + coin(56, 88, 60))
    # La liste
    rows = (("1", "v3", "MegaPanda42", "320", "or"), ("2", "v1", "Léa", "262", "c"), ("3", "v4", "TurboBasile", "205", "bronze"),
            ("4", "moi", "Max (toi)", "135", "moi"), ("5", "v2", "Sami", "98", None), ("6", "moi_afro", "Pingouin", "71", None))
    y = 820
    for i, (rang, por, nom, pts, kind) in enumerate(rows):
        if i == 3:
            b += box(60, y - 8, 960, 52, "", box(0, 22, 960, 6, "border-radius:3px;background:repeating-linear-gradient(90deg,#43D653 0 26px,transparent 26px 44px)")
                     + chip(310, 0, 340, 52, icon("Flag", 14, 6, 40) + t("Zone de montée", 60, 8, 270, 36, align="l")))
            y += 64
        moi = kind == "moi"
        fond = "linear-gradient(180deg,#7CCBFF,#2F8CFF 50%,#1F6BEA)" if moi else "linear-gradient(180deg,#5C66E2,#3D44C0)"
        ring = "0 0 0 5px #fff,0 0 0 9px #0B2A75" if moi else f"0 0 0 4px {NAVY}"
        med = {"or": ("#FFF3A0", "#FFB51F", "#6B3200"), "c": ("#F2F6FF", "#B9C4E6", "#3A4370"), "bronze": ("#FFD3A8", "#D9822B", "#5A2A00")}.get(kind)
        rk = (box(24, 22, 76, 76, f"border-radius:50%;background:linear-gradient(180deg,{med[0]},{med[1]});box-shadow:inset 0 4px 0 rgba(255,255,255,.6),0 0 0 4px {med[2]}",
                  t(rang, 0, 14, 76, 48, stroke=med[2])) if med else t(rang, 24, 30, 76, 54))
        b += box(40, y, 1000, 120, f"border-radius:34px;background:{fond};box-shadow:inset 0 5px 0 rgba(255,255,255,.35),{ring},0 8px 0 4px rgba(8,6,50,.35)",
                 rk + portrait(120, 14, 92, f"{POR}/{por}.png") + t(nom, 236, 34, 480, 52, align="l") + t(f"{pts} pts", 640, 34, 330, 52, align="r"))
        if rang == "1":
            b += img(f"{UI}/icon_Crown.png", 190, y - 30, 60, 60, "transform:rotate(18deg)", cls="om")
        y += 140
    b += nav("Classement")
    page("9_classement", b, "Classement")


# ------------------------------------------------------------------ Écran : parcours de saison
def ecran_saison():
    b = fond_scene(30)
    b += retour("Saison 1")
    b += chip(726, 70, 314, 64, icon("Calendar", 14, 8, 48) + t("encore 34 j", 70, 12, 230, 40, align="l"))
    # Ton niveau
    g = box(30, 22, 150, 150, "border-radius:50%;background:linear-gradient(180deg,#7CCBFF,#1F6BEA);box-shadow:inset 0 5px 0 rgba(255,255,255,.55),0 0 0 5px #0B2A75,0 8px 0 5px rgba(8,6,50,.35)",
             p("NIV.", 0, 22, 150, 30, "#fff", weight=700) + t("7", 0, 46, 150, 90, stroke="#0B2A75"))
    g += t("340 / 500 XP", 210, 30, 600, 50, align="l")
    g += barre(206, 96, 730, 58, 0.68)
    g += p("Parties, missions et duels font gagner de l'XP", 210, 166, 740, 32, SOFT, "l", 700)
    b += pan(40, 190, 1000, 230, g)
    # Le parcours : un chemin, un palier par niveau, la récompense à côté
    paliers = ((6, f"{UI}/coins_2.png", "200 pièces", "c", "fait"), (7, f"{IMG}/accessoire_Cap.png", "Casquette", "r", "ici"),
               (8, f"{UI}/coins_3.png", "300 pièces", "c", "bloque"), (9, f"{IMG}/haut_Jacket.png", "Veste", "e", "bloque"),
               (10, f"{IMG}/accessoire_Viking.png", "Casque viking", "l", "bloque"))
    x0, y0, pas = 540, 520, 240
    b += box(x0 - 14, y0, 28, pas * 4 + 40, "border-radius:14px;background:#15115A;box-shadow:inset 0 5px 0 rgba(4,3,30,.5),0 0 0 3px #0D0A3C")
    b += box(x0 - 8, y0, 16, pas * 1 + 20, "border-radius:8px;background:linear-gradient(180deg,#FFF3A0,#FFB51F);box-shadow:0 0 14px rgba(255,200,60,.8)")
    for i, (niv, src, nom, rar, etat) in enumerate(paliers):
        y = y0 + i * pas
        gauche = i % 2 == 0
        kind = {"fait": "vert", "ici": "or", "bloque": "nuit"}[etat]
        a, b_, c_, lp, out = BTN[kind]
        b += box(x0 - 56, y - 6, 112, 112, f"border-radius:50%;background:linear-gradient(180deg,{a},{c_});box-shadow:inset 0 5px 0 rgba(255,255,255,.5),0 0 0 4px {out},0 7px 0 4px rgba(8,6,50,.35)" + (";transform:scale(1.12)" if etat == "ici" else ""),
                 icon("Check", 22, 20, 68) if etat == "fait" else t(str(niv), 0, 26, 112, 58, stroke=out))
        cx = 70 if gauche else 600
        b += carte(cx, y - 70, 400, 250, src, nom, rar, "possede", zoom=.8)
        if etat == "ici":
            b += btn(cx + 70, y + 196, 260, 76, "vert", t("Récupérer", 0, 16, 260, 44, stroke="#0B4A1E"), lip=8)
            b += dot(cx + 360, y - 86)
        elif etat == "fait":
            b += box(cx, y - 70, 400, 250, "border-radius:36px;background:rgba(14,10,60,.45)", icon("Check", 150, 66, 100))
        else:
            b += badge(cx - 10, y - 82, 62, "nuit", "Lock")
    b += box(0, 1600, 1080, 136, "background:linear-gradient(180deg,rgba(26,20,104,0),#1A1468 70%)")
    b += nav("Accueil")
    page("10_saison", b, "Saison")


# ------------------------------------------------------------------ Écran : réglages
def ecran_reglages():
    b = fond_scene(16)
    b += retour("Réglages")
    y = 196
    def bloc(y, titre, lignes, h=104):
        out = section(y, titre)
        body = ""
        for i, l in enumerate(lignes):
            if i:
                body += separateur(16 + i * h)
            body += ligne(16 + i * h, *l, h=h)
        out += pan(40, y + 84, 1000, 32 + len(lignes) * h, body, "border-radius:40px")
        return out, y + 84 + 32 + len(lignes) * h + 36
    a, y = bloc(y, "Son et vibrations", (("Sound", "bleu", "Son", interrupteur(850, 19, True)), ("Star", "violet", "Musique", interrupteur(850, 19, True)),
                                         ("Vibrate", "vert", "Vibrations", interrupteur(850, 19, False))))
    b += a
    tailles = chip(700, 18, 274, 68, "".join(
        (btn(6 + i * 88, 4, 84, 60, "bleu", t("A", 0, 10 - i * 3, 84, 34 + i * 6, stroke="#0B2A75"), lip=4) if i == 0 else t("A", 6 + i * 88, 14 - i * 3, 84, 34 + i * 6, style="color:#B9C4FF"))
        for i in range(3)))
    a, y = bloc(y, "Affichage", (("Target", "or", "Taille du texte", tailles), ("Play", "or", "Animations réduites", interrupteur(850, 19, False)),
                                 ("Film", "rouge", "Mode vidéo", interrupteur(850, 19, True))))
    b += a
    fl = icon("Play", 880, 26, 52, "opacity:.75")
    a, y = bloc(y, "Compte", (("Face", "bleu", "Mon profil", fl), ("Star", "vert", "Statistiques anonymes", interrupteur(850, 19, True)),
                              ("Gift", "violet", "Code promo", fl), ("Bag", "or", "Restaurer mes achats", fl), ("Close", "rouge", "Supprimer mes données en ligne", fl)))
    b += a
    b += p("Bascule 1.7 · Orphée X · Confidentialité", 0, 1830, 1080, 34, SOFT, weight=700)
    page("11_reglages", b, "Réglages")


# ------------------------------------------------------------------ Le corps : aujourd'hui / proposition
def ecran_corps():
    b = fond_scene(30)
    b += t("Le corps de Basile", 0, 56, 1080, 84)
    b += p("Une seule forme qui plie : plus de pièces séparées", 0, 152, 1080, 40, "#DCE4FF")
    k = 0.7
    for col, (titre, coul) in enumerate((("Aujourd'hui", "nuit"), ("Proposition", "vert"))):
        b += btn(60 + col * 520 + 110, 216, 220, 64, coul, t(titre, 0, 13, 220, 40), lip=8)
    rangs = (("En partie", "corps_basile_planche_avant", "corps_basile_planche_apres"),
             ("Sans la planche", "corps_moi_repos_avant", "corps_moi_fier_apres"),
             ("Dans la boutique", "corps_dore_repos_avant", "corps_dore_hanche_apres"))
    for r, (nom, avant, apres) in enumerate(rangs):
        y = 312 + r * 520
        for col, src in enumerate((avant, apres)):
            x = 30 + col * 520
            b += well(x, y, 500, 480, box(60, 60, 380, 380, "border-radius:50%;background:radial-gradient(rgba(140,170,255,.5),rgba(140,170,255,0) 68%)"))
            b += perso_img(src, x + 250, y + 440, k)
        b += chip(540 - 170, y - 28, 340, 58, t(nom, 0, 11, 340, 38))
    page("5_corps", b, "Le corps de Basile")


if __name__ == "__main__":
    ecran_accueil()
    ecran_perso()
    ecran_perso("Haut")
    ecran_perso("Emotes")
    ecran_corps()
    ecran_partie()
    ecran_fin()
    ecran_duel()
    ecran_classement()
    ecran_saison()
    ecran_reglages()
    ecran_boutique()
    ecran_recompense()
