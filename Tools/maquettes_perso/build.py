"""
Maquettes « Mon Basile » (proposition, rien dans le jeu) : compose les écrans en HTML (1080 × 1920, la référence de
l'interface) avec les avatars dessinés par le vrai code (scenes.py), puis shot.js les photographie.

  python3 Tools/maquettes_perso/scenes.py
  python3 Tools/maquettes_perso/build.py
  node Tools/maquettes_perso/shot.js          # JPEG dans docs/maquettes/perso
"""
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
IMG = "file://" + os.path.join(ROOT, "Exports/maquettes_perso/img")
ART = "file://" + os.path.join(ROOT, "Exports/art")
UI = ART + "/ui"
POR = ART + "/perso/portraits"
FONT = "file://" + os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf")
OUT = os.path.join(ROOT, "Exports/maquettes_perso/html")
os.makedirs(OUT, exist_ok=True)

GOLD, GREEN, BLUE, PURPLE, RED, OUTL, PAPER, INK, MUTED = "#FFC93C", "#5BD16E", "#4A9BFF", "#A66CFF", "#FF5A5F", "#2A1E3D", "#FFF6E5", "#2B2D42", "#7A7F9A"
# Rareté (mêmes couleurs que les coffres) : commun, rare, épique, légendaire.
RAR = {"c": "#9DB2CF", "r": "#4A9BFF", "e": "#A66CFF", "l": "#FFC93C"}

CSS = """
@font-face{font-family:"Fredoka";src:url("FONT");font-weight:700}
*{box-sizing:border-box;margin:0;padding:0}
html,body{width:1080px;height:1920px;overflow:hidden;background:#15122b;font-family:"Fredoka";font-weight:700}
div,i,b,img,span{position:absolute}
.t{color:#fff;-webkit-text-stroke:.15em #2A1E3D;paint-order:stroke fill;text-shadow:0 .1em 0 rgba(42,30,61,.85);line-height:1;white-space:nowrap}
.p{color:#2B2D42;line-height:1.1;white-space:nowrap}
.c{text-align:center}
.r{text-align:right}
.sk{inset:0;border-style:solid;border-color:transparent}
.rond{border-radius:50%}
.tuile{border-radius:38px;background:#FFFFFF;box-shadow:0 8px 0 rgba(42,30,61,.22)}
.tuile .fond{left:40px;top:14px;width:208px;height:208px;border-radius:50%;background:radial-gradient(circle at 50% 35%,#F4F9FF,#DCEBFF)}
.barre{border-radius:30px;background:#DDE3F3;overflow:hidden;border:4px solid #2A1E3D}
.barre i{left:0;top:0;bottom:0;border-radius:30px}
.badge{border-radius:50%;border:6px solid #2A1E3D;box-shadow:0 5px 0 rgba(42,30,61,.4)}
.pil{border-radius:60px;border:5px solid #2A1E3D;box-shadow:0 6px 0 rgba(42,30,61,.4)}
.ligne{border-radius:34px;background:#FFFFFF;box-shadow:0 7px 0 rgba(42,30,61,.2)}
"""


def page(name, body, title=""):
    css = CSS.replace("FONT", FONT)
    html = f'<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>{title}</title><style>{css}</style></head><body>{body}</body></html>'
    open(os.path.join(OUT, name + ".html"), "w", encoding="utf-8").write(html)
    print(name)


# ------------------------------------------------------------------ Briques
def t(text, x, y, w, size, color="#fff", align="c", style=""):
    """Titre blanc cerné (Ui.Title). (x, y) = coin haut gauche de la zone, w = largeur."""
    return f'<div class="t {align}" style="left:{x}px;top:{y}px;width:{w}px;font-size:{size}px;color:{color};{style}">{text}</div>'


def p(text, x, y, w, size, color=INK, align="c", style=""):
    """Texte foncé sans contour (sur une carte claire)."""
    return f'<div class="p {align}" style="left:{x}px;top:{y}px;width:{w}px;font-size:{size}px;color:{color};{style}">{text}</div>'


def img(src, x, y, w, h=None, style=""):
    hh = f"height:{h}px;" if h else ""
    return f'<img src="{src}" style="left:{x}px;top:{y}px;width:{w}px;{hh}object-fit:contain;{style}">'


def icon(name, x, y, s, style=""):
    return img(f"{UI}/icon_{name}.png", x, y, s, s, style)


def btn(x, y, w, h, color, inner=""):
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px"><i class="sk" style="border-width:64px 64px 66px 64px;'
            f'border-image:url(\'{IMG}/btn_{color}.png\') 64 64 66 64 fill/64px 64px 66px 64px stretch"></i>{inner}</div>')


def verre(x, y, w, h, inner=""):
    k = min(46, h // 2)
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px"><i class="sk" style="border-width:{k}px;'
            f'border-image:url(\'{IMG}/verre.png\') 46 fill/{k}px stretch"></i>{inner}</div>')


def carte(x, y, w, h, inner=""):
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px"><i class="sk" style="border-width:50px;'
            f'border-image:url(\'{IMG}/carte.png\') 70 fill/50px stretch"></i>{inner}</div>')


def coins(x, y, amount, w=290):
    return verre(x, y, w, 96, icon("Coin", 14, 10, 76) + t(amount, 96, 24, w - 116, 50))


def rond(x, y, s, ic, label=None):
    """Petit bouton rond en verre sombre (comme la croix du duel), libellé dessous."""
    out = (f'<div class="rond" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;background:rgba(26,20,56,.72);'
           f'box-shadow:0 0 0 5px rgba(255,255,255,.9),0 9px 0 5px rgba(42,30,61,.35)">{icon(ic, s * 0.2, s * 0.2, s * 0.6)}</div>')
    if label:
        out += t(label, x - 60, y + s + 16, s + 120, 44)
    return out


def top_bar(title):
    return (rond(36, 56, 120, "Back") + t(title, 200, 82, 680, 80) + coins(764, 68, "12 450"))


def stage(avatar, extra=""):
    """Scène de l'éditeur : dégradé, rayons, podium, Mon Basile en pied."""
    return (f'<div style="left:0;top:0;width:1080px;height:1920px;background:linear-gradient(#4F7CF0 0%,#86BEFF 40%,#BFE3FF 100%)"></div>'
            + img(f"{UI}/rays.png", 90, 100, 900, 900, "opacity:.28")
            + '<div style="left:290px;top:712px;width:500px;height:88px;border-radius:50%;background:radial-gradient(#FFFFFF,#FFE7B3 70%,#F6C46A);border:7px solid #2A1E3D;box-shadow:0 12px 0 rgba(42,30,61,.35)"></div>'
            + img(f"{IMG}/{avatar}.png", 260, 270, 560, 508)
            + extra)


def collection(owned, total):
    w = 560
    return verre(260, 180, w, 74, t(f"Collection {owned} / {total}", 30, 17, 350, 40, "#fff", "l")
                 + f'<div class="barre" style="left:390px;top:22px;width:140px;height:32px;border-width:3px"><i style="width:{int(134 * owned / total)}px;background:linear-gradient(#FFE27A,#FFB52E)"></i></div>')


TABS = [("Peau", "peau"), ("Coiffure", f"{POR}/ch_Swoosh.png"), ("Accessoire", f"{POR}/acc_Sunglasses.png"),
        ("Haut", f"{IMG}/buste_Hoodie.png"), ("Bas", f"{IMG}/jambes.png"), ("Chaussures", f"{ART}/perso/moi/shoe.png"),
        ("Planche", f"{ART}/planches/apercu_3.png")]


def tabs(active):
    out = ""
    x = 30
    for name, src in TABS:
        on = name == active
        s = 136 if on else 116
        y = 822 if on else 832
        ring = f"box-shadow:0 0 0 7px {GOLD},0 0 0 13px #2A1E3D,0 12px 0 12px rgba(42,30,61,.3)" if on else "box-shadow:0 0 0 6px #2A1E3D,0 8px 0 6px rgba(42,30,61,.3)"
        if src == "peau":
            inner = "".join(f'<i class="rond" style="left:{s * fx}px;top:{s * fy}px;width:{s * 0.42}px;height:{s * 0.42}px;background:{c};box-shadow:0 0 0 4px #2A1E3D"></i>'
                            for fx, fy, c in ((0.14, 0.18, "#FFD9B3"), (0.44, 0.18, "#E0AC69"), (0.29, 0.44, "#8D5524")))
        elif "planches" in src:
            inner = img(src, -s * 0.15, s * 0.4, s * 1.3, s * 0.22, "transform:rotate(-35deg)")
        else:
            inner = img(src, s * 0.1, s * 0.1, s * 0.8, s * 0.8)
        out += f'<div class="rond" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;background:{PAPER};overflow:hidden;{ring}">{inner}</div>'
        x += s + 32 if not on else s + 28
    return out


def swatches(x, y, label, items, size=80, gap=20):
    """Ligne de pastilles de couleur. items : (fond CSS, état) avec état '' / 'on' / 'piece' / 'lock' / 'event'."""
    out = p(label, x, y + 18, 180, 44, INK, "l")
    cx = x + 190
    for bg, state in items:
        ring = f"0 0 0 6px #fff,0 0 0 12px {GREEN}" if state == "on" else "0 0 0 5px #2A1E3D"
        out += f'<div class="rond" style="left:{cx}px;top:{y}px;width:{size}px;height:{size}px;background:{bg};box-shadow:{ring},0 6px 0 5px rgba(42,30,61,.25)">'
        if state in ("piece", "lock", "event"):
            col = {"piece": GOLD, "lock": "#8D94B5", "event": PURPLE}[state]
            ic = {"piece": "Coin", "lock": "Lock", "event": "Calendar"}[state]
            out += f'<div class="badge" style="left:{size - 40}px;top:{size - 40}px;width:48px;height:48px;background:{col};border-width:4px">{icon(ic, 4, 4, 32)}</div>'
        out += "</div>"
        cx += size + gap
    return out


def tile(x, y, src, name, rarity, state, info=None, h=290):
    """Case de la grille. state : equipe / possede / pieces / defi / event / ligue."""
    col = RAR[rarity]
    glow = f";box-shadow:0 0 0 8px {GREEN},0 10px 0 8px rgba(42,30,61,.25)" if state == "equipe" else ""
    out = f'<div class="tuile" style="left:{x}px;top:{y}px;width:300px;height:{h}px;border:7px solid {col}{glow}">'
    ih = h - 104  # l'image s'arrête au-dessus du nom
    out += f'<div class="fond" style="left:{143 - ih / 2}px;top:6px;width:{ih}px;height:{ih}px"></div>' + img(src, 143 - ih / 2, 4, ih, ih)
    out += p(name, 0, h - 102, 286, 44)
    tag = lambda bg, inner, w=232: f'<div class="pil" style="left:{143 - w / 2}px;top:{h - 46}px;width:{w}px;height:62px;background:{bg}">{inner}</div>'
    if state == "equipe":
        out += f'<div class="badge" style="left:214px;top:-18px;width:78px;height:78px;background:{GREEN}">{icon("Check", 9, 9, 48)}</div>'
    elif state == "pieces":
        out += tag(GOLD, icon("Coin", 8, 4, 46) + t(info, 58, 8, 150, 42), 210)
    elif state == "defi":
        ic, done, total = info
        out += f'<div class="badge" style="left:-14px;top:-14px;width:70px;height:70px;background:#8D94B5">{icon("Lock", 9, 9, 40)}</div>'
        out += tag(f"linear-gradient(90deg,#5BD16E {int(100 * done / total)}%,#C9CFE3 0)", icon(ic, 10, 6, 44) + t(f"{done} / {total}", 60, 8, 156, 42))
    elif state == "event":
        out += tag(PURPLE, icon("Calendar", 10, 6, 44) + t(info, 60, 8, 158, 42), 244)
    elif state == "ligue":
        out += tag(BLUE, icon("Crown", 10, 6, 44) + t(info, 60, 8, 150, 42))
    return out + "</div>"


PANEL_Y, PANEL_H = 976, 924


def panel(title, count, body):
    return carte(24, PANEL_Y, 1032, PANEL_H,
                 p(title, 46, 34, 500, 64, INK, "l") + p(count, 560, 50, 420, 44, MUTED, "r") + body)


HAIR_COLORS = [("#6B3E26", ""), ("#1B1B24", ""), ("#F4C430", ""), ("#E4572E", ""), ("#12B5A6", "on"),
               ("#F25CA2", "piece"), ("#9B5DE5", "lock"), ("linear-gradient(135deg,#FF5A5F,#FFC93C,#5BD16E,#4A9BFF,#A66CFF)", "event")]
COL_X = (52, 390, 728)


# ------------------------------------------------------------------ 1. Éditeur : coiffure
def ecran_coiffure():
    b = stage("moi")
    b += top_bar("Mon Basile") + collection(46, 180)
    b += rond(46, 330, 116, "Replay", "Hasard") + rond(46, 540, 116, "Heart", "Tenues") + rond(918, 330, 116, "Share", "Montrer")
    b += tabs("Coiffure")
    g = swatches(46, 116, "Couleur", HAIR_COLORS)
    g += tile(COL_X[0] - 24, 232, f"{POR}/ch_Swoosh.png", "Mèche", "c", "equipe")
    g += tile(COL_X[1] - 24, 232, f"{POR}/ch_Curly.png", "Frisé", "r", "possede")
    g += tile(COL_X[2] - 24, 232, f"{POR}/ch_Long.png", "Longs", "c", "possede")
    g += tile(COL_X[0] - 24, 562, f"{POR}/ch_Pigtails.png", "Couettes", "r", "pieces", "800")
    g += tile(COL_X[1] - 24, 562, f"{POR}/ch_Mohawk.png", "Iroquoise", "e", "defi", ("Flame", 3, 5))
    g += tile(COL_X[2] - 24, 562, f"{POR}/ch_Afro.png", "Afro", "e", "event", "2 j 14 h")
    b += panel("Coiffure", "7 / 12 débloquées", g)
    page("1_coiffure", b, "Mon Basile : coiffure")


# ------------------------------------------------------------------ 2. Éditeur : haut, couleur et motif
def motifs(x, y):
    items = [("#FF6B6B", "", "Uni"),
             ("repeating-linear-gradient(90deg,#FF6B6B 0 14px,#fff 14px 24px)", "", "Rayures"),
             ("radial-gradient(#fff 5px,transparent 6px) 0 0/22px 22px,#FF6B6B", "", "Pois"),
             ("#FF6B6B", "on", "Étoiles"),
             ("repeating-linear-gradient(90deg,rgba(255,255,255,.55) 0 8px,transparent 8px 26px),repeating-linear-gradient(0deg,rgba(42,30,61,.25) 0 8px,transparent 8px 26px),#FF6B6B", "piece", "Carreaux"),
             ("repeating-linear-gradient(90deg,#FF6B6B 0 6px,#2A1E3D 6px 8px)", "lock", "Fines")]
    out = swatches(x, y, "Motif", [(bg, st) for bg, st, _ in items])
    # Étoiles dessinées sur la pastille « Étoiles ».
    sx = x + 190 + 3 * 100
    out += f'<div class="t c" style="left:{sx}px;top:{y + 16}px;width:80px;font-size:40px;-webkit-text-stroke:0;text-shadow:none">★★</div>'
    return out


def ecran_haut():
    b = stage("moi_etoiles")
    b += top_bar("Mon Basile") + collection(47, 180)
    b += rond(46, 330, 116, "Replay", "Hasard") + rond(46, 540, 116, "Heart", "Tenues") + rond(918, 330, 116, "Share", "Montrer")
    b += tabs("Haut")
    g = swatches(46, 112, "Couleur", [("#FF6B6B", "on"), ("#3A86FF", ""), ("#06D6A0", ""), ("#FFB703", ""), ("#2B2D42", ""),
                                       ("#FFFFFF", ""), ("#F25CA2", "piece"), ("linear-gradient(135deg,#FFD45A,#FFF1B8,#C8901E)", "lock")])
    g += motifs(46, 206)
    g += tile(COL_X[0] - 24, 318, f"{IMG}/buste_Hoodie.png", "Sweat", "c", "equipe", h=272)
    g += tile(COL_X[1] - 24, 318, f"{IMG}/buste_TShirt.png", "T-shirt", "c", "possede", h=272)
    g += tile(COL_X[2] - 24, 318, f"{IMG}/buste_Jersey.png", "Maillot", "r", "defi", ("Swords", 1, 3), h=272)
    g += tile(COL_X[0] - 24, 616, f"{IMG}/buste_Sweater.png", "Pull", "r", "pieces", "600", h=272)
    g += tile(COL_X[1] - 24, 616, f"{IMG}/buste_Suit.png", "Costume", "e", "ligue", "Élite", h=272)
    g += tile(COL_X[2] - 24, 616, f"{IMG}/buste_Space.png", "Spatiale", "l", "event", "Saison", h=272)
    b += panel("Haut", "5 / 11 débloqués", g)
    page("2_haut", b, "Mon Basile : haut")


# ------------------------------------------------------------------ 3. Essai gratuit puis achat
def ecran_essai():
    b = stage("moi_magicien")
    b += top_bar("Mon Basile")
    b += f'<div class="pil" style="left:340px;top:180px;width:400px;height:76px;background:{PURPLE}">{t("ESSAI GRATUIT", 0, 14, 390, 44)}</div>'
    b += tabs("Accessoire")
    card = ""
    card += f'<div class="rond" style="left:44px;top:46px;width:280px;height:280px;background:radial-gradient(circle at 50% 35%,#F7F0FF,#E3D3FF);box-shadow:0 0 0 9px {PURPLE},0 0 0 15px #2A1E3D,0 12px 0 15px rgba(42,30,61,.25)">'
    card += img(f"{POR}/moi_magicien.png", 20, 14, 240, 240) + "</div>"
    card += p("Chapeau", 360, 52, 600, 70, INK, "l") + p("de magicien", 360, 128, 600, 70, INK, "l")
    card += f'<div class="pil" style="left:360px;top:222px;width:220px;height:66px;background:{PURPLE}">{t("ÉPIQUE", 0, 12, 210, 42)}</div>'
    card += p("Accessoire", 600, 236, 360, 44, MUTED, "l")
    card += f'<div class="ligne" style="left:40px;top:372px;width:952px;height:120px">{icon("Calendar", 26, 22, 76)}' \
            + p("Boutique du jour", 122, 18, 600, 48, INK, "l") + p("encore 9 h, puis il repart", 122, 68, 700, 40, MUTED, "l") + "</div>"
    card += btn(150, 520, 732, 160, "Play", icon("Coin", 170, 32, 90) + t("2 500", 280, 42, 300, 72))
    card += p("Tu as 12 450 pièces", 0, 694, 1032, 44, MUTED)
    card += btn(246, 760, 540, 116, "Dark", t("Garder ma tenue", 0, 32, 540, 46))
    b += carte(24, PANEL_Y, 1032, PANEL_H, card)
    page("3_essai", b, "Mon Basile : essai puis achat")


# ------------------------------------------------------------------ 4. Saison : niveau, récompenses, quêtes, événement
def reward(x, y, w, h, inner, state, lvl):
    ring = {"pris": "#8D94B5", "prendre": GREEN, "a_venir": "#2A1E3D", "gros": GOLD}[state]
    glow = f",0 0 30px 10px rgba(91,209,110,.8)" if state == "prendre" else (f",0 0 30px 10px rgba(255,201,60,.8)" if state == "gros" else "")
    bg = "#F1F3FA" if state != "gros" else "radial-gradient(circle at 50% 35%,#FFF8DC,#FFE39A)"
    out = f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;border-radius:32px;background:{bg};box-shadow:0 0 0 7px {ring},0 10px 0 7px rgba(42,30,61,.3){glow}">{inner}'
    out += f'<div class="pil" style="left:{w / 2 - 60}px;top:-30px;width:120px;height:56px;background:{ring if state != "a_venir" else "#4A4E78"}">{t(str(lvl), 0, 9, 110, 38)}</div>'
    if state == "pris":
        out += f'<div style="inset:0;border-radius:32px;background:rgba(241,243,250,.6)"></div><div class="badge" style="left:{w / 2 - 34}px;top:{h / 2 - 34}px;width:68px;height:68px;background:{GREEN}">{icon("Check", 8, 8, 40)}</div>'
    return out + "</div>"


def quest(y, ic, col, text, done, total, reward_html, ready=False):
    out = f'<div class="ligne" style="left:40px;top:{y}px;width:1000px;height:132px">'
    out += f'<div class="badge" style="left:22px;top:20px;width:92px;height:92px;background:{col}">{icon(ic, 12, 12, 56)}</div>'
    out += p(text, 136, 16, 520, 46, INK, "l")
    out += (f'<div class="barre" style="left:136px;top:74px;width:430px;height:42px"><i style="width:{int(422 * min(1, done / total))}px;background:linear-gradient(#8CF29B,#3CC25C)"></i></div>'
            + t(f"{done} / {total}", 136, 79, 430, 34))
    if ready:
        out += btn(700, 10, 280, 112, "Play", t("Prendre", 0, 32, 280, 46))
    else:
        out += reward_html
    return out + "</div>"


def star_reward(n):
    return icon("Star", 730, 30, 70) + t(f"+{n}", 806, 44, 170, 48, GOLD, "l")


def ecran_saison():
    b = '<div style="left:0;top:0;width:1080px;height:1920px;background:linear-gradient(#3B2C8F 0%,#5B49C9 30%,#7FA8F5 100%)"></div>'
    b += img(f"{UI}/rays.png", 40, -120, 1000, 1000, "opacity:.18")
    b += top_bar("Saison 1")
    # Niveau de saison
    s = t("Le village", 40, 30, 520, 58, GOLD, "l") + p("encore 41 jours", 44, 98, 500, 44, MUTED, "l")
    s += f'<div class="badge" style="left:820px;top:20px;width:150px;height:150px;background:radial-gradient(circle at 50% 35%,#FFE58A,#FFC12E 62%,#F09A12)">{t("7", 0, 22, 138, 76)}{t("NIV.", 0, 96, 138, 32)}</div>'
    s += f'<div class="barre" style="left:66px;top:160px;width:714px;height:54px"><i style="width:{int(706 * 0.68)}px;background:linear-gradient(#FFE27A,#FFB52E)"></i></div>' + icon("Star", 26, 146, 82)
    s += t("340 / 500", 66, 168, 714, 40)
    b += carte(24, 190, 1032, 262, s)
    # Récompenses de la saison (toutes gratuites)
    b += t("Récompenses", 44, 482, 600, 56, "#fff", "l") + p("toutes gratuites", 560, 494, 476, 44, "#E7EEFF", "r")
    rx, ry = 44, 584
    items = [(img(f"{POR}/acc_Beanie.png", 14, 22, 142, 142) + p("Bonnet", 0, 172, 170, 38), "pris", 6),
             (icon("Coin", 30, 26, 110) + p("300", 0, 172, 170, 40), "prendre", 7),
             (f'<div class="rond" style="left:35px;top:38px;width:100px;height:100px;background:#06D6A0;box-shadow:0 0 0 5px #2A1E3D"></div>' + p("Menthe", 0, 172, 170, 38), "a_venir", 8),
             (img(f"{IMG}/buste_Jersey.png", 22, 26, 126, 134) + p("Maillot", 0, 172, 170, 38), "a_venir", 9)]
    for inner, st, lvl in items:
        b += reward(rx, ry, 170, 228, inner, st, lvl)
        rx += 196
    b += reward(830, ry - 16, 206, 260, img(f"{POR}/acc_Viking.png", 16, 26, 174, 174) + p("Viking", 0, 204, 206, 40), "gros", 10)
    # Quêtes
    b += t("Quêtes du jour", 44, 856, 600, 56, "#fff", "l") + p("nouvelles dans 6 h", 560, 868, 476, 44, "#E7EEFF", "r")
    b += quest(930, "Target", BLUE, "Joue 3 parties", 2, 3, star_reward(100))
    b += quest(1074, "Flame", RED, "Fais un 64", 0, 1, star_reward(150))
    b += quest(1218, "Swords", PURPLE, "Gagne un duel", 1, 1, "", ready=True)
    b += t("Quête de la semaine", 44, 1376, 700, 56, "#fff", "l")
    wk = quest(0, "Trophy", GOLD, "5 000 points d'un coup", 3120, 5000, "")
    wk = wk.replace('<div class="ligne" style="left:40px;top:0px;width:1000px;height:132px">', '<div class="ligne" style="left:40px;top:1448px;width:1000px;height:150px">', 1)
    wk = wk[:-6] + img(f"{POR}/ch_Mohawk.png", 820, 4, 140, 140) + f'<div class="pil" style="left:700px;top:46px;width:120px;height:56px;background:{PURPLE}">{t("Épique", 0, 10, 110, 34)}</div></div>'
    b += wk.replace(t("3120 / 5000", 136, 79, 430, 34), t("3 120 / 5 000", 136, 79, 430, 34))
    # Événement unique
    ev = t("ÉVÉNEMENT UNIQUE", 36, 26, 600, 50, GOLD, "l") + t("Fête du village", 36, 88, 560, 58, "#fff", "l")
    ev += verre(36, 158, 290, 66, icon("Calendar", 16, 6, 54) + t("2 j 14 h", 80, 14, 190, 40))
    ev += img(f"{POR}/acc_Flower.png", 640, 26, 170, 170) + img(f"{POR}/ch_Afro.png", 800, 20, 180, 180)
    b += f'<div style="left:24px;top:1632px;width:1032px;height:250px;border-radius:44px;background:linear-gradient(120deg,#7B3FE4,#C04BD8);box-shadow:0 0 0 7px #2A1E3D,0 12px 0 7px rgba(42,30,61,.35)">{ev}</div>'
    page("4_saison", b, "Saison 1 : récompenses et quêtes")


# ------------------------------------------------------------------ 5. Nouvelle saison (premier lancement après la mise à jour)
def ecran_nouvelle_saison():
    b = '<div style="left:0;top:0;width:1080px;height:1920px;background:linear-gradient(#2E2275 0%,#4F7CF0 55%,#8EC5FF 100%)"></div>'
    b += img(f"{UI}/rays.png", -110, -40, 1300, 1300, "opacity:.3")
    for x, y, c, r in [(120, 120, GOLD, 20), (930, 160, RED, -25), (200, 380, GREEN, 35), (880, 420, BLUE, 10), (70, 620, PURPLE, -15), (1000, 640, GOLD, 40), (520, 90, PURPLE, 15)]:
        b += f'<i style="left:{x}px;top:{y}px;width:26px;height:44px;border-radius:8px;background:{c};transform:rotate({r}deg);box-shadow:0 0 0 4px #2A1E3D"></i>'
    b += t("SAISON 1", 0, 84, 1080, 170, GOLD)
    b += t("Tout recommence !", 0, 282, 1080, 72)
    b += '<div style="left:120px;top:790px;width:840px;height:84px;border-radius:50%;background:rgba(42,30,61,.3)"></div>'
    for name, x, w, feet in [("v4", 50, 250, 806), ("v3", 780, 250, 806), ("v1", 205, 282, 830), ("v2", 593, 282, 830), ("moi", 362, 356, 858)]:
        b += img(f"{IMG}/{name}_joie.png", x, feet - w * 546 / 384, w)
    c = t("Tu gardes", 50, 44, 600, 58, GREEN, "l")
    for i, line in enumerate(["Ton record et ta place au classement", "« Sans pub », si tu l'avais pris", "Basile doré, si tu l'avais pris"]):
        y = 124 + i * 84
        c += f'<div class="badge" style="left:50px;top:{y}px;width:62px;height:62px;background:{GREEN};border-width:5px">{icon("Check", 6, 6, 40)}</div>'
        c += p(line, 136, y + 8, 760, 46, INK, "l")
    c += img(f"{ART}/heads/61.png", 836, 236, 150, 150)
    c += t("Nouveau", 50, 400, 600, 58, GOLD, "l")
    for i, (ic, line) in enumerate([("Face", "Crée ton Basile : 180 objets à gagner"), ("Calendar", "Des quêtes chaque jour, des événements"),
                                   ("Coin", "Tes anciennes têtes : +2 400 pièces")]):
        y = 480 + i * 84
        c += f'<div class="badge" style="left:50px;top:{y}px;width:62px;height:62px;background:{GOLD};border-width:5px">{icon(ic, 6, 6, 40)}</div>'
        c += p(line, 136, y + 8, 860, 46, INK, "l")
    b += carte(40, 900, 1000, 760, c)
    b += btn(170, 1700, 740, 170, "Play", t("Créer mon Basile", 0, 50, 740, 66))
    page("5_nouvelle_saison", b, "Nouvelle saison")


ecran_coiffure()
ecran_haut()
ecran_essai()
ecran_saison()
ecran_nouvelle_saison()
