"""
Maquettes du duel : compose les écrans en HTML (1080 × 1920, la référence de l'interface du jeu) à partir des scènes
rendues par scenes.py. Ce sont des PROPOSITIONS visuelles : rien n'est dans le jeu.

  python3 Tools/maquettes_duel/scenes.py
  python3 Tools/maquettes_duel/build.py
  node Tools/maquettes_duel/shot.js          # PNG dans docs/maquettes/duel
"""
import os
import random

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
IMG = "file://" + os.path.join(ROOT, "Exports/maquettes_duel/img")
UI = "file://" + os.path.join(ROOT, "Exports/art/ui")
FONT = "file://" + os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf")
OUT = os.path.join(ROOT, "Exports/maquettes_duel/html")
os.makedirs(OUT, exist_ok=True)

BLUE, RED, GOLD, GREEN, OUTL, PAPER, INK, PURPLE = "#4A9BFF", "#FF5A5F", "#FFC93C", "#5BD16E", "#2A1E3D", "#FFF6E5", "#2B2D42", "#A66CFF"

CSS = """
@font-face{font-family:"Fredoka";src:url("FONT");font-weight:700}
*{box-sizing:border-box;margin:0;padding:0}
html,body{width:1080px;height:1920px;overflow:hidden;background:#15122b;font-family:"Fredoka";font-weight:700}
div,i,b,img{position:absolute}
.scene{left:0;top:0;width:1080px;height:1920px}
.scene img{left:0;top:0;width:1080px;height:1920px}
.t{color:#fff;-webkit-text-stroke:.15em #2A1E3D;paint-order:stroke fill;text-shadow:0 .1em 0 rgba(42,30,61,.85);line-height:1;white-space:nowrap}
.p{color:#2B2D42;line-height:1.1;white-space:nowrap}
.c{text-align:center}
.r{text-align:right}
.sk{inset:0;border-style:solid;border-color:transparent}
.verre{border-width:46px;border-image:url("IMG/verre.png") 46 fill/46px stretch}
.carte{border-width:50px;border-image:url("IMG/carte.png") 70 fill/50px stretch}
.por{border-radius:50%;background:var(--c);border:6px solid #2A1E3D;box-shadow:0 7px 0 rgba(42,30,61,.55)}
.por::before{content:"";position:absolute;inset:7px;border-radius:50%;background:#FFF6E5}
.por img{left:7%;top:3%;width:86%;height:86%}
.jauge{border:6px solid #2A1E3D;border-radius:40px;background:#3A3560;overflow:hidden;box-shadow:0 7px 0 rgba(42,30,61,.55)}
.jauge i{top:0;bottom:0;left:0}
.jauge.d i{left:auto;right:0}
.jauge b{left:14px;right:14px;top:6px;height:30%;border-radius:20px;background:rgba(255,255,255,.38)}
.ok{background:linear-gradient(#8CF29B,#3CC25C)}
.moy{background:linear-gradient(#FFE27A,#FFB52E)}
.bas{background:linear-gradient(#FF8D8F,#F03B44)}
.bleu{background:linear-gradient(#7FBAFF,#3B86F2)}
.rouge{background:linear-gradient(#FF8D8F,#F0444C)}
.chrono{border-radius:50%;border:7px solid #2A1E3D;background:radial-gradient(circle at 50% 28%,#FFE58A,#FFC12E 62%,#F09A12);box-shadow:0 8px 0 rgba(42,30,61,.55),inset 0 -10px 0 rgba(180,90,0,.25)}
.chrono::before{content:"";position:absolute;left:18%;right:18%;top:8%;height:26%;border-radius:50%;background:rgba(255,255,255,.45)}
.pil{border-radius:60px;border:5px solid #2A1E3D;box-shadow:0 6px 0 rgba(42,30,61,.5)}
.cadre{border:9px solid var(--c,#2A1E3D);border-radius:46px;overflow:hidden;background:#9fd3ff;box-shadow:0 0 0 6px #2A1E3D,0 12px 0 4px rgba(42,30,61,.45)}
.bandeau{background:#2A1E3D}
.vent i{height:8px;border-radius:8px;background:linear-gradient(90deg,transparent,rgba(255,255,255,.85),transparent)}
"""


def page(name, body, title=""):
    css = CSS.replace("FONT", FONT).replace("IMG", IMG)
    html = f'<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>{title}</title><style>{css}</style></head><body>{body}</body></html>'
    open(os.path.join(OUT, name + ".html"), "w", encoding="utf-8").write(html)
    print(name)


# ------------------------------------------------------------------ Briques

def scene(layers, style="", cls=""):
    out = f'<div class="scene {cls}" style="{style}">'
    for layer in layers:
        name, st = layer if isinstance(layer, tuple) else (layer, "")
        out += f'<img src="{IMG}/{name}.png" style="{st}">'
    return out + "</div>"


def T(text, x, y, size, color="#fff", w=None, cls="", style=""):
    ws = f"width:{w}px;" if w else ""
    return f'<div class="t {cls}" style="left:{x}px;top:{y}px;font-size:{size}px;color:{color};{ws}{style}">{text}</div>'


def P(text, x, y, size, color=INK, w=None, cls="", style=""):
    ws = f"width:{w}px;" if w else ""
    return f'<div class="p {cls}" style="left:{x}px;top:{y}px;font-size:{size}px;color:{color};{ws}{style}">{text}</div>'


def box(x, y, w, h, skin, inner="", style=""):
    return f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;{style}"><i class="sk {skin}"></i>{inner}</div>'


def btn(x, y, w, h, color, inner="", style=""):
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;{style}"><i class="sk" style="border-width:64px 64px 66px 64px;'
            f'border-image:url(\'{IMG}/btn_{color}.png\') 64 64 66 64 fill/64px 64px 66px 64px stretch"></i>{inner}</div>')


def por(x, y, s, who, expr, color, style=""):
    return f'<div class="por" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;--c:{color};{style}"><img src="{IMG}/p_{who}_{expr}.png"></div>'


def jauge(x, y, w, h, frac, cls, right=False, style=""):
    return (f'<div class="jauge {"d" if right else ""}" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;{style}">'
            f'<i class="{cls}" style="width:{frac * 100:.0f}%"></i><b></b></div>')


def chrono(x, y, s, text, size=None, color="#fff", style=""):
    size = size or int(s * 0.38)
    return (f'<div class="chrono" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;{style}">'
            f'<div class="t c" style="left:0;width:100%;top:{(s - 14) / 2 - size * 0.52:.0f}px;font-size:{size}px;color:{color}">{text}</div></div>')


def icon(name, x, y, s, style=""):
    return f'<img src="{UI}/icon_{name}.png" style="left:{x}px;top:{y}px;width:{s}px;height:{s}px;{style}">'


def img(name, x, y, w, h=None, style=""):
    hs = f"height:{h}px;" if h else ""
    return f'<img src="{IMG}/{name}.png" style="left:{x}px;top:{y}px;width:{w}px;{hs}{style}">'


def suivant(x, y, value, scale=0.9):
    inner = (P("Suivant", 0, 16, 40, INK, 210, "c") + img(f"poids_{value}", 30, 67, 150))
    return box(x, y, 210, 250, "carte", inner, f"transform:scale({scale});transform-origin:100% 0")


def tube(x, y, w, angle):
    """Niveau à bulle du jeu (la bulle part du côté qui monte)."""
    h = w * 96 / 640
    bx = max(-1.0, min(1.0, -angle / 30)) * w * 0.42
    b = h * 0.8
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px"><img src="{UI}/level.png" style="left:0;top:0;width:100%;height:100%">'
            f'<img src="{UI}/bubble.png" style="left:{w / 2 + bx - b / 2:.0f}px;top:{(h - b) / 2:.0f}px;width:{b:.0f}px;height:{b:.0f}px"></div>')


def abandon():
    return btn(24, 1780, 112, 116, "Dark", icon("Close", 26, 22, 60), "transform:scale(.95)")


def camera(x, y, w, h, layers, sx, sy, s, color=RED, extra="", style="", radius=46):
    """Vue de l'adversaire : fenêtre découpée sur sa scène. (sx, sy) : coin de la scène montré en haut à gauche, s : zoom."""
    inner = scene(layers, f"transform-origin:0 0;transform:translate({-sx * s:.0f}px,{-sy * s:.0f}px) scale({s})")
    return f'<div class="cadre" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;--c:{color};border-radius:{radius}px;{style}">{inner}{extra}</div>'


def vent(seed=3, n=16, y0=420, y1=1500):
    rnd = random.Random(seed)
    out = '<div class="vent" style="left:0;top:0;width:1080px;height:1920px">'
    for _ in range(n):
        w = rnd.randint(220, 520)
        out += f'<i style="left:{rnd.randint(-80, 900)}px;top:{rnd.randint(y0, y1)}px;width:{w}px;opacity:{rnd.uniform(.35, .9):.2f}"></i>'
    return out + "</div>"


def confettis(seed=5, n=70, y0=0, y1=900):
    rnd = random.Random(seed)
    cols = [BLUE, RED, GOLD, GREEN, PURPLE, "#fff"]
    out = ""
    for _ in range(n):
        w = rnd.randint(14, 26)
        out += (f'<i style="left:{rnd.randint(0, 1060)}px;top:{rnd.randint(y0, y1)}px;width:{w}px;height:{int(w * rnd.uniform(.4, .7))}px;'
                f'background:{rnd.choice(cols)};border-radius:4px;transform:rotate({rnd.randint(0, 180)}deg)"></i>')
    return out


def rayons(cx, cy, s, opacity=0.5, color=None):
    f = f"opacity:{opacity};"
    return f'<img src="{UI}/rays.png" style="left:{cx - s / 2}px;top:{cy - s / 2}px;width:{s}px;height:{s}px;{f}">'


def rafale(text="Rafale dans 0:03", y=1700, x=150, w=780):
    size = 46 if w > 600 else 40
    return (f'<div class="pil" style="left:{x}px;top:{y}px;width:{w}px;height:96px;background:linear-gradient(#5AA6FF,#2F7BEA)">'
            + T(text, 0, (86 - size) // 2 + 2, size, "#fff", w - 10, "c") + "</div>")


def anneau(cx, cy, s, n, frac=0.7):
    """Dernier poids : anneau qui se vide autour du chiffre."""
    return (f'<div style="left:{cx - s / 2}px;top:{cy - s / 2}px;width:{s}px;height:{s}px;border-radius:50%;'
            f'background:conic-gradient({GOLD} {frac * 360:.0f}deg,rgba(26,20,56,.55) 0);box-shadow:0 0 0 6px {OUTL}">'
            f'<div style="inset:20px;border-radius:50%;background:rgba(26,20,56,.92)"></div>'
            + T(str(n), 0, s / 2 - s * 0.29, int(s * 0.5), "#fff", s, "c") + "</div>")


# ------------------------------------------------------------------ Aujourd'hui (référence)

def actuel():
    b = scene(["monde", "moi_partie", "tenu_haut_4"])
    left = por(13, 16, 118, "moi", "Tense", BLUE) + T("TOI", 142, 16, 38, "#7CC4FF") + T("6 420", 142, 62, 70)
    b += box(24, 24, 380, 150, "verre", left)
    right = por(249, 16, 118, "adv", "Tense", RED) + T("LÉA", 0, 16, 38, "#FF8A8E", 238, "r") + T("5 980", 0, 62, 70, "#fff", 238, "r")
    b += box(676, 24, 380, 150, "verre", right)
    b += btn(442, 20, 196, 158, "Accent", T("VS", 0, 22, 40, "#fff", 196, "c") + T("2:14", 0, 66, 66, "#fff", 196, "c"))
    cam = camera(34, 206, 310, 320, ["monde", "adv_partie"], 170, 960, 0.43, OUTL, radius=38, style="box-shadow:none;border:none")
    b += (f'<div style="left:24px;top:196px;width:330px;height:392px;border-radius:48px;background:{OUTL}"></div>' + cam
          + f'<i style="left:64px;top:545px;width:24px;height:24px;border-radius:50%;background:{RED}"></i>' + T("LÉA EN DIRECT", 98, 540, 34))
    b += T("Léa penche : 31 %", 24, 600, 38, "#FF8A8E")
    b += tube(408, 230, 420, 6) + T("Ta planche", 408, 186, 34, "#BFE0FF", 420, "c")
    b += suivant(844, 196, 2)
    b += T("Mêmes poids que Léa", 520, 446, 36, "#BFE0FF", 534, "r")
    b += abandon()
    page("0_actuel", b, "Aujourd'hui")


# ------------------------------------------------------------------ 1. COMBAT : jauges d'équilibre face à face

def entete_combat(moi, adv, temps, f_moi, f_adv, e_moi="Tense", e_adv="Tense", ko=False, urgent=False):
    c1 = "ok" if f_moi > 0.6 else "moy" if f_moi > 0.3 else "bas"
    c2 = "ok" if f_adv > 0.6 else "moy" if f_adv > 0.3 else "bas"
    b = jauge(96, 38, 372, 62, f_moi, c1) + jauge(612, 38, 372, 62, f_adv, c2, right=True,
                                                 style=("box-shadow:0 0 0 6px #FF5A5F,0 0 34px 16px rgba(255,60,70,.85);" if f_adv < 0.3 and not ko else ""))
    b += T("ÉQUILIBRE", 176, 50, 30, "#fff", style="opacity:.95")
    if ko:
        b += T("K.O.", 612, 44, 42, "#FF9EA1", 300, "c")
    elif f_adv >= 0.3:
        b += T("ÉQUILIBRE", 612, 50, 30, "#fff", 292, "r", "opacity:.95")
    b += por(12, 10, 152, "moi", e_moi, BLUE)
    b += por(916, 10, 152, "adv", e_adv, RED, "filter:grayscale(1) brightness(.75);" if ko else "")
    b += T("TOI", 176, 118, 34, "#9CCBFF") + T(moi, 254, 106, 60)
    b += T("LÉA", 0, 118, 34, "#FF9EA1", 904, "r") + T(adv, 0, 106, 60, "#fff", 826, "r")
    b += chrono(456, 8, 168, temps, 60, "#FFF" if not urgent else "#FF4A52")
    return b


def combat_depart():
    b = scene(["monde", "moi_depart", "tenu_haut_2"]) + '<div style="inset:0;background:rgba(21,14,48,.45)"></div>'
    b += entete_combat("0", "0", "3:00", 1, 1, "Happy", "Happy")
    # Carte face-à-face : moitié bleue, moitié rouge, coupée en biais
    b += (f'<div style="left:40px;top:244px;width:1000px;height:430px;border-radius:56px;border:8px solid {OUTL};overflow:hidden;box-shadow:0 12px 0 rgba(42,30,61,.5);'
          f'background:linear-gradient(105deg,#3B86F2 0 49.2%,{OUTL} 49.2% 50.8%,#F0444C 50.8%)">'
          + rayons(500, 215, 900, 0.22)
          + por(60, 40, 250, "moi", "Smirk", BLUE) + por(674, 40, 250, "adv", "Smirk", RED)
          + T("TOI", 60, 304, 64, "#fff", 250, "c") + T("LÉA", 674, 304, 64, "#fff", 250, "c")
          + f'<img src="{UI}/crest_1.png" style="left:316px;top:238px;width:96px;height:96px">'
          + f'<img src="{UI}/crest_1.png" style="left:572px;top:238px;width:96px;height:96px">'
          + T("4e · 135 pts", 60, 372, 34, "#DCEBFF", 250, "c") + T("3e · 147 pts", 674, 372, 34, "#FFE0E1", 250, "c")
          + "</div>")
    b += (f'<div style="left:420px;top:339px;width:240px;height:240px;border-radius:50%;background:{GOLD};border:9px solid {OUTL};box-shadow:0 10px 0 rgba(42,30,61,.5)"></div>'
          + T("VS", 420, 396, 124, "#fff", 240, "c"))
    b += box(110, 704, 860, 92, "verre", T("Mêmes poids · 3 minutes · Le premier qui lâche a perdu", 0, 26, 36, "#fff", 860, "c"))
    b += T("3", 0, 790, 300, GOLD, 1080, "c")
    b += abandon()
    page("1_combat_1_depart", b)


def combat_partie():
    b = scene(["monde", "moi_partie", "tenu_haut_4"])
    b += entete_combat("6 420", "5 980", "2:14", 0.78, 0.52)
    b += img("ic_Crown", 418, 108, 52) + f'<div class="pil" style="left:176px;top:176px;width:170px;height:50px;background:{GREEN}">' + T("+440", 0, 6, 34, "#fff", 160, "c") + "</div>"
    extra = (f'<div class="bandeau" style="left:0;right:0;bottom:0;height:58px"></div><i style="left:20px;bottom:17px;width:24px;height:24px;border-radius:50%;background:{RED}"></i>'
             + T("LÉA · EN DIRECT", 54, 303, 27))
    b += camera(28, 246, 300, 350, ["monde", "adv_partie"], 170, 960, 0.417, RED, extra)
    b += tube(380, 226, 400, 6)
    b += box(374, 306, 452, 84, "verre", por(8, 8, 62, "adv", "Grin", RED, "border-width:4px;box-shadow:none") + T("Léa fusionne un 16 !", 84, 24, 34, "#FFD9DA"))
    b += suivant(844, 216, 2)
    b += abandon()
    page("1_combat_2_partie", b)


def combat_tension():
    b = scene(["monde", "moi_tension", "tenu_haut_8"]) + vent(4)
    b += entete_combat("14 860", "14 210", "0:42", 0.55, 0.16, "Effort", "Grimace", urgent=True)
    b += T("DANGER !", 612, 48, 36, "#fff", 300, "c")
    extra = (f'<div style="inset:0;box-shadow:inset 0 0 60px 26px rgba(255,40,50,.75)"></div>'
             f'<div style="left:0;right:0;bottom:0;height:62px;background:{RED}"></div>' + T("LÉA VACILLE !", 0, 322, 36, "#fff", 328, "c"))
    b += camera(28, 236, 346, 384, ["monde", "adv_danger"], 190, 930, 0.44, RED, extra, "box-shadow:0 0 0 6px #2A1E3D,0 0 44px 18px rgba(255,60,70,.9);transform:rotate(-2.5deg)")
    b += tube(416, 226, 370, -5)
    b += box(404, 300, 426, 84, "verre", T("Elle penche à 84 %", 0, 24, 36, "#FFB3B5", 426, "c"))
    b += suivant(844, 216, 4)
    b += rafale("Rafale dans 0:03")
    b += abandon()
    page("1_combat_3_tension", b)


def combat_ko():
    b = scene(["monde", "moi_victoire", "tenu_haut_8"])
    b += rayons(540, 860, 2000, 0.3)
    b += entete_combat("15 240", "14 210", "0:31", 0.6, 0.0, "Grin", "Sad", ko=True)
    extra = '<div style="inset:0;background:rgba(30,24,60,.35)"></div>'
    b += camera(28, 236, 300, 330, ["monde", "adv_ko"], 150, 1120, 0.4, "#8D99AE", extra, "filter:grayscale(.85)")
    b += suivant(844, 216, 4)
    b += confettis(7, 70, 230, 1000)
    # Bandeau en biais, entre le poids tenu et la planche
    b += (f'<div style="left:-80px;top:724px;width:1240px;height:270px;transform:rotate(-4deg);background:linear-gradient(#FF6B70,#E8323C);border-top:10px solid {OUTL};border-bottom:10px solid {OUTL};'
          f'box-shadow:0 14px 0 rgba(42,30,61,.4)"></div>')
    b += T("K.O. !", 0, 706, 210, GOLD, 1080, "c", "transform:rotate(-4deg)")
    b += T("Léa a tout lâché !", 0, 912, 56, "#fff", 1080, "c", "transform:rotate(-4deg)")
    # Dernier poids : l'anneau à côté du poids à poser
    b += anneau(872, 584, 170, 3, 0.72) + T("DERNIER POIDS", 722, 446, 40, GOLD, 300, "c")
    b += abandon()
    page("1_combat_4_ko", b)


# ------------------------------------------------------------------ 2. CÔTE À CÔTE : l'adversaire joue dans le même décor

ADV_XF = "transform-origin:540px 1710px;transform:translate(350px,-55px) scale(.44);filter:saturate(.92) brightness(1.04) drop-shadow(0 0 7px rgba(255,70,80,.95))"


def barre_duel(moi, adv, temps, part, e_moi="Tense", e_adv="Tense", urgent=False, ko=False):
    """Barre « tir à la corde » : la frontière bleu / rouge suit la part de chaque score."""
    x = 96 + 888 * part
    b = (f'<div class="jauge" style="left:96px;top:30px;width:888px;height:84px;background:linear-gradient(#FF8D8F,#F0444C);border-radius:50px">'
         f'<i class="bleu" style="width:{part * 100:.1f}%"></i><b style="height:26%"></b></div>')
    b += f'<div style="left:{x - 9:.0f}px;top:18px;width:18px;height:108px;border-radius:9px;background:#fff;border:5px solid {OUTL}"></div>'
    b += por(6, 2, 140, "moi", e_moi, BLUE) + por(934, 2, 140, "adv", e_adv, RED, "filter:grayscale(1) brightness(.75);" if ko else "")
    b += T(moi, 164, 44, 56) + T(adv, 0, 44, 56, "#fff", 916, "r")
    b += T("TOI", 164, 126, 34, "#9CCBFF") + T("LÉA", 0, 126, 34, "#FF9EA1", 916, "r")
    b += (f'<div class="pil" style="left:440px;top:124px;width:200px;height:84px;background:radial-gradient(circle at 50% 20%,#FFE58A,#FFC12E 70%,#F09A12)">'
          + T(temps, 0, 14, 54, "#FF4A52" if urgent else "#fff", 190, "c") + "</div>")
    return b


def etiquette(x, y, nom, frac, cls, w=210, alerte=None):
    """Nom et jauge d'équilibre au-dessus de la tête de l'adversaire."""
    b = T(nom, x, y, 34, "#FFD3D4", w, "c")
    b += jauge(x, y + 42, w, 34, frac, cls, style="border-width:5px;box-shadow:0 5px 0 rgba(42,30,61,.5)")
    if alerte:
        b = (f'<div class="pil" style="left:{x - 40}px;top:{y - 74}px;width:{w + 80}px;height:66px;background:{RED};box-shadow:0 0 30px 12px rgba(255,60,70,.8)">'
             + T(alerte, 0, 12, 36, "#fff", w + 70, "c") + "</div>") + b
    return b


def reaction_bouton():
    return (f'<div style="left:946px;top:1782px;width:112px;height:112px;border-radius:50%;background:linear-gradient(#C29BFF,#8B4DF0);border:6px solid {OUTL};box-shadow:0 7px 0 rgba(42,30,61,.55)">'
            + icon("Face", 22, 20, 60) + "</div>")


def bulle(x, y, expr):
    return (f'<div style="left:{x}px;top:{y}px;width:112px;height:104px;border-radius:44px;background:#fff;border:6px solid {OUTL};box-shadow:0 6px 0 rgba(42,30,61,.45)">'
            f'<img src="{IMG}/p_adv_{expr}.png" style="left:8px;top:2px;width:86px;height:86px"></div>'
            f'<div style="left:{x + 22}px;top:{y + 86}px;width:30px;height:30px;background:#fff;border-right:6px solid {OUTL};border-bottom:6px solid {OUTL};transform:rotate(45deg)"></div>')


def cote_depart():
    b = scene(["monde", ("adv_depart", ADV_XF), "moi_depart", "tenu_haut_2"]) + '<div style="inset:0;background:rgba(21,14,48,.32)"></div>'
    b += barre_duel("0", "0", "3:00", 0.5, "Happy", "Happy")
    b += T("3", 0, 500, 330, GOLD, 1080, "c")
    b += box(110, 880, 860, 92, "verre", T("Mêmes poids · 3 minutes · Le premier qui lâche a perdu", 0, 26, 36, "#fff", 860, "c"))
    # Plaques de présentation au-dessus de chacun
    b += T("4e · 135 pts", 250, 128, 32, "#DCEBFF") + T("3e · 147 pts", 0, 128, 32, "#FFE0E1", 830, "r")
    b += etiquette(785, 1330, "LÉA", 1.0, "ok")
    b += abandon() + reaction_bouton()
    page("2_cote_1_depart", b)


def cote_partie():
    b = scene(["monde", ("adv_partie", ADV_XF), "moi_partie", "tenu_haut_4"])
    b += barre_duel("6 420", "5 980", "2:14", 0.518)
    b += f'<div class="pil" style="left:246px;top:124px;width:178px;height:52px;background:{GREEN}">' + T("+440", 0, 7, 34, "#fff", 168, "c") + "</div>"
    b += tube(30, 226, 400, 6) + suivant(844, 216, 2)
    b += etiquette(785, 1262, "LÉA", 0.52, "moy")
    b += bulle(912, 1128, "Tongue")
    b += abandon() + reaction_bouton()
    page("2_cote_2_partie", b)


def cote_tension():
    b = scene(["monde", ("adv_danger", ADV_XF), "moi_tension", "tenu_haut_8"]) + vent(4, 20)
    b += barre_duel("14 860", "14 210", "0:42", 0.511, "Effort", "Grimace", urgent=True)
    b += tube(30, 226, 400, -5) + suivant(844, 216, 4)
    # Halo rouge au sol sous l'adversaire
    b += '<div style="left:750px;top:1622px;width:280px;height:70px;border-radius:50%;box-shadow:0 0 0 8px rgba(255,70,80,.9),0 0 0 26px rgba(255,70,80,.4),0 0 0 48px rgba(255,70,80,.16)"></div>'
    b += etiquette(785, 1232, "LÉA", 0.16, "bas")
    b += (f'<div class="pil" style="left:656px;top:126px;width:408px;height:74px;background:{RED};box-shadow:0 0 30px 12px rgba(255,60,70,.8)">'
          + T("LÉA VA LÂCHER !", 0, 13, 40, "#fff", 398, "c") + "</div>")
    b += rafale("Rafale dans 0:03")
    b += abandon() + reaction_bouton()
    page("2_cote_3_tension", b)


def cote_ko():
    b = scene(["monde", ("adv_ko", ADV_XF + " grayscale(.7)"), "moi_victoire", "tenu_haut_8"])
    b += rayons(540, 520, 1700, 0.38)
    b += barre_duel("15 240", "14 210", "0:31", 0.518, "Grin", "Sad", ko=True)
    b += tube(30, 226, 400, 3) + suivant(844, 216, 4)
    b += confettis(9, 80, 220, 1000)
    b += T("K.O. !", 0, 262, 216, GOLD, 1080, "c", "transform:rotate(-4deg)")
    b += T("Léa a tout lâché !", 0, 478, 56, "#fff", 1080, "c", "transform:rotate(-4deg)")
    b += f'<div style="left:796px;top:1376px;width:190px;height:80px;border:7px solid #fff;border-radius:18px;background:{RED};transform:rotate(-10deg);box-shadow:0 6px 0 rgba(42,30,61,.5)">' + T("K.O.", 0, 9, 54, "#fff", 176, "c") + "</div>"
    b += anneau(872, 700, 170, 3, 0.72) + T("DERNIER POIDS", 722, 808, 40, GOLD, 300, "c")
    b += abandon() + reaction_bouton()
    page("2_cote_4_ko", b)


# ------------------------------------------------------------------ 3. ÉCRAN PARTAGÉ : elle en haut, toi en bas

BH = 480          # hauteur de la vue de l'adversaire
ZS = 0.56         # zoom de sa scène


def vue_haut(sprite, extra="", style="", inner_style=""):
    tx, ty = 540 - 540 * ZS, (BH - 36) - 1710 * ZS
    inner = (f'<div style="left:0;top:0;width:1080px;height:1920px;transform-origin:0 0;transform:translate({tx:.0f}px,{ty:.0f}px) scale({ZS});{inner_style}">'
             f'<img src="{IMG}/monde.png" style="left:-1080px;top:0;width:1080px;height:1920px;transform:scaleX(-1)">'
             f'<img src="{IMG}/monde.png" style="left:1080px;top:0;width:1080px;height:1920px;transform:scaleX(-1)">'
             f'<img src="{IMG}/monde.png" style="left:0;top:0;width:1080px;height:1920px">'
             f'<img src="{IMG}/{sprite}.png" style="left:0;top:0;width:1080px;height:1920px"></div>')
    return f'<div style="left:0;top:0;width:1080px;height:{BH}px;overflow:hidden;{style}">{inner}{extra}</div>'


def fiche(x, y, who, nom, score, expr, color, ncol, direct=False, gris=False):
    inner = por(8, 8, 104, who, expr, color, "border-width:5px;" + ("filter:grayscale(1) brightness(.75);" if gris else ""))
    inner += T(nom, 124, 12, 36, ncol) + T(score, 124, 54, 58)
    if direct:
        inner += f'<i style="left:{124 + len(nom) * 26 + 10}px;top:24px;width:20px;height:20px;border-radius:50%;background:{RED}"></i>' + T("en direct", 124 + len(nom) * 26 + 38, 16, 28, "#FFD3D4")
    return box(x, y, 360, 120, "verre", inner)


def separation(gauche, droite, temps, cg="#fff", cd="#fff", fond=OUTL, urgent=False, centre=None):
    b = f'<div style="left:0;top:{BH}px;width:1080px;height:80px;background:{fond};box-shadow:0 -6px 0 rgba(255,255,255,.18) inset,0 8px 0 rgba(42,30,61,.35)"></div>'
    b += T(gauche, 30, BH + 18, 44, cg) + T(droite, 0, BH + 18, 44, cd, 1050, "r")
    b += centre if centre else chrono(455, BH - 46, 170, temps, 60, "#FF4A52" if urgent else "#fff")
    return b


def partage_depart():
    b = scene(["monde", "moi_depart", "tenu_bas_2"]) + vue_haut("adv_depart")
    b += f'<div style="left:0;top:0;width:1080px;height:1920px;background:rgba(21,14,48,.3)"></div>'
    b += fiche(16, 16, "adv", "LÉA", "3e · 147 pts", "Happy", RED, "#FF9EA1").replace("font-size:58px", "font-size:36px")
    b += fiche(16, BH + 96, "moi", "TOI", "4e · 135 pts", "Happy", BLUE, "#9CCBFF").replace("font-size:58px", "font-size:36px")
    b += separation("", "", "3:00", centre=(f'<div style="left:430px;top:{BH - 70}px;width:220px;height:220px;border-radius:50%;background:{GOLD};border:9px solid {OUTL};box-shadow:0 10px 0 rgba(42,30,61,.5)"></div>'
                                             + T("VS", 430, BH - 18, 116, "#fff", 220, "c")))
    b += T("MÊMES POIDS", 30, BH + 20, 40, "#fff") + T("3 MINUTES", 0, BH + 20, 40, "#fff", 1050, "r")
    b += T("3", 0, 690, 310, GOLD, 1080, "c")
    b += box(200, 1030, 680, 92, "verre", T("Le premier qui lâche a perdu", 0, 24, 40, "#fff", 680, "c"))
    b += abandon()
    page("3_partage_1_depart", b)


def partage_partie():
    b = scene(["monde", "moi_partie", "tenu_bas_4"]) + vue_haut("adv_partie", style=f"box-shadow:inset 0 0 0 0 {RED}")
    b += fiche(16, 16, "adv", "LÉA", "5 980", "Tense", RED, "#FF9EA1", direct=True)
    b += jauge(700, 30, 360, 56, 0.52, "moy", right=True) + T("ÉQUILIBRE", 700, 40, 28, "#fff", 290, "r")
    b += separation("TU MÈNES", "+440", "2:14", GREEN, GREEN)
    b += fiche(16, BH + 96, "moi", "TOI", "6 420", "Tense", BLUE, "#9CCBFF")
    b += tube(396, BH + 124, 380, 6) + suivant(844, BH + 96, 2, 0.82)
    b += abandon()
    page("3_partage_2_partie", b)


def partage_tension():
    b = scene(["monde", "moi_tension", "tenu_bas_8"]) + vent(4, 14, 760, 1500)
    extra = (f'<div style="inset:0;box-shadow:inset 0 0 90px 40px rgba(255,40,50,.8)"></div>'
             f'<div style="left:-20px;top:{BH - 118}px;width:1120px;height:92px;background:{RED};border-top:8px solid {OUTL};border-bottom:8px solid {OUTL};transform:rotate(-2deg)"></div>'
             + T("LÉA VA LÂCHER !", 0, BH - 104, 62, "#fff", 1080, "c", "transform:rotate(-2deg)"))
    b += vue_haut("adv_danger", extra, inner_style="rotate:2.5deg")
    b += fiche(16, 16, "adv", "LÉA", "14 210", "Grimace", RED, "#FF9EA1", direct=True)
    b += jauge(700, 30, 360, 56, 0.16, "bas", right=True, style="box-shadow:0 0 0 6px #FF5A5F,0 0 34px 16px rgba(255,60,70,.85)") + T("DANGER !", 700, 40, 32, "#fff", 290, "c")
    b += separation("ELLE PENCHE", "84 %", "0:42", "#FF9EA1", "#FF9EA1", urgent=True)
    b += fiche(16, BH + 96, "moi", "TOI", "14 860", "Effort", BLUE, "#9CCBFF")
    b += tube(396, BH + 124, 380, -5) + suivant(844, BH + 96, 4, 0.82)
    b += rafale("Rafale dans 0:03")
    b += abandon()
    page("3_partage_3_tension", b)


def partage_ko():
    b = scene(["monde", "moi_victoire", "tenu_bas_8"]) + rayons(540, 1150, 2000, 0.3)
    extra = ('<div style="inset:0;background:rgba(30,24,60,.45)"></div>'
             f'<div style="left:300px;top:150px;width:480px;height:190px;border:10px solid #fff;border-radius:30px;background:{RED};transform:rotate(-8deg);box-shadow:0 10px 0 rgba(42,30,61,.5)"></div>'
             + T("K.O. !", 300, 172, 150, "#fff", 480, "c", "transform:rotate(-8deg)"))
    b += vue_haut("adv_ko", extra, inner_style="filter:grayscale(.9)")
    b += fiche(16, 16, "adv", "LÉA", "14 210", "Sad", RED, "#C9C9D6", gris=True)
    b += jauge(700, 30, 360, 56, 0.0, "bas", right=True)
    b += separation("LÉA A LÂCHÉ !", "DERNIER POIDS", "0:31", "#fff", "#fff", fond="linear-gradient(#FFD85A,#F2A818)", centre=anneau(540, BH + 40, 176, 3, 0.72))
    b += fiche(16, BH + 96, "moi", "TOI", "15 240", "Grin", BLUE, "#9CCBFF")
    b += suivant(844, BH + 96, 4, 0.82)
    b += confettis(11, 70, BH + 240, 1100)
    b += T("Pose ton dernier poids pour gagner !", 0, 930, 50, GOLD, 1080, "c")
    b += abandon()
    page("3_partage_4_ko", b)


# ================================================================== 2e tour : variantes des styles 2 et 3
# Deux moments par variante : en pleine partie, puis quand l'adversaire va lâcher.

def _ciel():
    from PIL import Image
    r, g, b = Image.open(os.path.join(ROOT, "Exports/maquettes_duel/img/monde.png")).convert("RGB").getpixel((540, 2))
    return f"#{r:02x}{g:02x}{b:02x}"


SKY = _ciel()


def vue(x, y, w, h, sprites, zs, px, py, ax, ay, extra="", style="", inner_style=""):
    """Fenêtre sur la scène de l'adversaire : le point (px, py) de sa scène arrive en (ax, ay) dans la fenêtre."""
    tx, ty = ax - px * zs, ay - py * zs
    imgs = "".join(f'<img src="{IMG}/monde.png" style="left:{dx}px;top:0;width:1080px;height:1920px;{"transform:scaleX(-1)" if dx % 2160 else ""}">' for dx in (-2160, -1080, 1080, 2160, 0))
    for sp in sprites:
        name, st = sp if isinstance(sp, tuple) else (sp, "")
        imgs += f'<img src="{IMG}/{name}.png" style="left:0;top:0;width:1080px;height:1920px;{st}">'
    return (f'<div style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;overflow:hidden;background:{SKY};{style}">'
            f'<div style="left:0;top:0;width:1080px;height:1920px;transform-origin:0 0;transform:translate({tx:.0f}px,{ty:.0f}px) scale({zs});{inner_style}">{imgs}</div>{extra}</div>')


def alerte(x, y, w, text, size=40, h=74):
    return (f'<div class="pil" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;background:{RED};box-shadow:0 0 30px 12px rgba(255,60,70,.8)">'
            + T(text, 0, (h - 10 - size) // 2, size, "#fff", w - 10, "c") + "</div>")


def ecart(x=246, y=124, text="+440"):
    return f'<div class="pil" style="left:{x}px;top:{y}px;width:178px;height:52px;background:{GREEN}">' + T(text, 0, 7, 34, "#fff", 168, "c") + "</div>"


def halo(cx, gy, w=300):
    return (f'<div style="left:{cx - w / 2:.0f}px;top:{gy - w * 0.12:.0f}px;width:{w}px;height:{w * 0.25:.0f}px;border-radius:50%;'
            'box-shadow:0 0 0 8px rgba(255,70,80,.9),0 0 0 26px rgba(255,70,80,.4),0 0 0 48px rgba(255,70,80,.16)"></div>')


def sep(by, gauche, droite, temps, cg="#fff", cd="#fff", fond=OUTL, urgent=False):
    b = f'<div style="left:0;top:{by}px;width:1080px;height:80px;background:{fond};box-shadow:0 -6px 0 rgba(255,255,255,.18) inset,0 8px 0 rgba(42,30,61,.35)"></div>'
    b += T(gauche, 30, by + 18, 44, cg) + T(droite, 0, by + 18, 44, cd, 1050, "r")
    return b + chrono(455, by - 46, 170, temps, 60, "#FF4A52" if urgent else "#fff")


# ------------------------------------------------------------------ 2A. VOISINS : sur la même ligne, elle en plus grand

MOI_G = "transform:translate(-150px,0)"
ADV_V = "transform-origin:540px 1710px;transform:translate(348px,-26px) scale(.5);filter:drop-shadow(0 0 7px rgba(255,70,80,.95))"


def voisins_partie():
    b = scene(["monde", ("adv_partie", ADV_V), ("moi_partie", MOI_G), ("tenu_haut_4", MOI_G)])
    b += barre_duel("6 420", "5 980", "2:14", 0.518) + ecart()
    b += tube(30, 226, 400, 6) + suivant(844, 216, 2)
    b += etiquette(783, 1262, "LÉA", 0.52, "moy") + bulle(916, 1126, "Tongue")
    b += abandon() + reaction_bouton()
    page("2a_voisins_1_partie", b)


def voisins_tension():
    b = scene(["monde", ("adv_danger", ADV_V), ("moi_tension", MOI_G), ("tenu_haut_8", MOI_G)]) + vent(4, 20)
    b += barre_duel("14 860", "14 210", "0:42", 0.511, "Effort", "Grimace", urgent=True)
    b += tube(30, 226, 400, -5) + suivant(844, 216, 4)
    b += halo(888, 1684, 310) + etiquette(783, 1226, "LÉA", 0.16, "bas")
    b += alerte(656, 126, 408, "LÉA VA LÂCHER !")
    b += rafale(x=150, w=560)
    b += abandon() + reaction_bouton()
    page("2a_voisins_2_tension", b)


# ------------------------------------------------------------------ 2B. SUR UN NUAGE : elle flotte dans ton ciel

ADV_N = "transform-origin:540px 1710px;transform:translate(-335px,-1195px) scale(.4)"


def nuage(x, y, w, sombre=False):
    """Petit nuage sur lequel se tient l'adversaire (gris et rouge quand elle va lâcher)."""
    h = w * 0.3
    fill = "linear-gradient(#8E8AB5,#5E5A86)" if sombre else "linear-gradient(#fff,#E4F1FF)"
    formes = [(0, h * .36, w, h * .64, h * .32), (w * .10, h * .05, w * .30, h * .8, 999), (w * .36, -h * .16, w * .34, h, 999), (w * .64, h * .12, w * .28, h * .7, 999)]
    out = ""
    for grossit, col in ((7, OUTL), (0, fill)):
        for fx, fy, fw, fh, r in formes:
            out += (f'<i style="left:{x + fx - grossit:.0f}px;top:{y + fy - grossit:.0f}px;width:{fw + 2 * grossit:.0f}px;height:{fh + 2 * grossit:.0f}px;'
                    f'border-radius:{r + grossit:.0f}px;background:{col}"></i>')
    return out


def nuage_partie():
    b = scene(["monde", ("adv_partie", ADV_N), "moi_partie", "tenu_haut_4"])
    b += nuage(40, 500, 330) + P("LÉA", 40, 546, 42, INK, 330, "c")
    b += barre_duel("6 420", "5 980", "2:14", 0.518) + ecart()
    b += tube(430, 236, 380, 6) + suivant(844, 216, 2)
    b += bulle(350, 296, "Tongue")
    b += abandon() + reaction_bouton()
    page("2b_nuage_1_partie", b)


def nuage_tension():
    b = scene(["monde", ("adv_danger", ADV_N + ";filter:drop-shadow(0 0 10px rgba(255,60,70,.95))"), "moi_tension", "tenu_haut_8"]) + vent(4, 20)
    b += '<div style="left:-30px;top:430px;width:470px;height:230px;border-radius:50%;background:radial-gradient(closest-side,rgba(255,50,60,.75),rgba(255,50,60,0))"></div>'
    b += nuage(40, 500, 330, sombre=True) + T("LÉA", 40, 546, 42, "#fff", 330, "c")
    b += barre_duel("14 860", "14 210", "0:42", 0.511, "Effort", "Grimace", urgent=True)
    b += tube(430, 236, 380, -5) + suivant(844, 216, 4)
    b += alerte(384, 330, 430, "LÉA VA LÂCHER !")
    b += rafale()
    b += abandon() + reaction_bouton()
    page("2b_nuage_2_tension", b)


# ------------------------------------------------------------------ 2C. À ÉGALITÉ : la caméra recule, vous faites la même taille

ZE = 0.78


def _xf(cx):
    return f"transform-origin:0 0;transform:translate({cx - 540 * ZE:.0f}px,{1920 - 1920 * ZE:.0f}px) scale({ZE})"


def egalite(moi, adv, tenu):
    fond = vue(0, 0, 1080, 1920, [], ZE, 540, 1920, 540, 1920)
    couches = ((adv, _xf(814) + ";filter:drop-shadow(0 0 8px rgba(255,70,80,.9))"), (tenu, _xf(814)), (moi, _xf(266)), (tenu, _xf(266)))
    return fond + "".join(f'<img src="{IMG}/{n}.png" style="left:0;top:0;width:1080px;height:1920px;{st}">' for n, st in couches)


def noms_egalite():
    return (f'<div class="pil" style="left:176px;top:1824px;width:180px;height:62px;background:{BLUE}">' + T("TOI", 0, 9, 36, "#fff", 170, "c") + "</div>"
            + f'<div class="pil" style="left:724px;top:1824px;width:180px;height:62px;background:{RED}">' + T("LÉA", 0, 9, 36, "#fff", 170, "c") + "</div>")


def egalite_partie():
    b = egalite("moi_partie", "adv_partie", "tenu_haut_4")
    b += barre_duel("6 420", "5 980", "2:14", 0.518) + ecart()
    b += tube(30, 240, 330, 6) + tube(720, 240, 330, -9) + suivant(425, 226, 2)
    b += T("Le même poids pour vous deux", 0, 462, 30, "#DCEBFF", 1080, "c")
    b += noms_egalite() + abandon() + reaction_bouton()
    page("2c_egalite_1_partie", b)


def egalite_tension():
    b = egalite("moi_tension", "adv_danger", "tenu_haut_8")
    b += '<div style="left:540px;top:0;width:540px;height:1920px;background:linear-gradient(90deg,rgba(255,60,70,0),rgba(255,60,70,.32))"></div>'
    b += vent(4, 20)
    b += barre_duel("14 860", "14 210", "0:42", 0.511, "Effort", "Grimace", urgent=True)
    b += tube(30, 240, 330, -5) + tube(720, 240, 330, -24) + suivant(425, 226, 4)
    b += halo(814, 1756, 360) + alerte(624, 1034, 380, "ELLE VA LÂCHER !", 36, 70)
    b += rafale()
    b += noms_egalite() + abandon() + reaction_bouton()
    page("2c_egalite_2_tension", b)


# ------------------------------------------------------------------ 3A. BANDEAU FIN : zoom sur sa planche, toute la place pour jouer

BF = 300


def bandeau_partie():
    b = scene(["monde", "moi_partie", "tenu_haut_4"])
    b += vue(0, 0, 1080, BF, ["adv_partie"], 0.46, 540, 1214, 770, 150)
    b += fiche(16, 12, "adv", "LÉA", "5 980", "Tense", RED, "#FF9EA1", direct=True)
    b += jauge(392, 26, 230, 50, 0.52, "moy") + T("ÉQUILIBRE", 392, 36, 26, "#fff", 230, "c")
    b += sep(BF, "TU MÈNES", "+440", "2:14", GREEN, GREEN)
    b += fiche(16, BF + 96, "moi", "TOI", "6 420", "Tense", BLUE, "#9CCBFF")
    b += tube(396, BF + 124, 380, 6) + suivant(844, BF + 96, 2, 0.74)
    b += abandon()
    page("3a_bandeau_1_partie", b)


def bandeau_tension():
    b = scene(["monde", "moi_tension", "tenu_haut_8"]) + vent(4, 14, 700, 1500)
    extra = '<div style="inset:0;box-shadow:inset 0 0 70px 30px rgba(255,40,50,.85)"></div>'
    b += vue(0, 0, 1080, BF, ["adv_danger"], 0.5, 540, 1214, 770, 142, extra)
    b += fiche(16, 12, "adv", "LÉA", "14 210", "Grimace", RED, "#FF9EA1", direct=True)
    b += jauge(392, 26, 230, 50, 0.16, "bas", style="box-shadow:0 0 0 6px #FF5A5F,0 0 34px 16px rgba(255,60,70,.85)") + T("DANGER !", 392, 36, 28, "#fff", 230, "c")
    b += sep(BF, "LÉA VA LÂCHER !", "84 %", "0:42", fond="linear-gradient(#FF6B70,#E8323C)", urgent=True)
    b += fiche(16, BF + 96, "moi", "TOI", "14 860", "Effort", BLUE, "#9CCBFF")
    b += tube(396, BF + 124, 380, -5) + suivant(844, BF + 96, 4, 0.74)
    b += rafale() + abandon()
    page("3a_bandeau_2_tension", b)


# ------------------------------------------------------------------ 3B. DIAGONALE : la coupe en biais, les scores sur la bande

ANG = 11.5


def diagonale(sprite, moi, adv, ec, temps, frac, cls, e_adv, tension=False):
    lueur = '<div style="inset:0;box-shadow:inset 0 0 110px 50px rgba(255,40,50,.8)"></div>' if tension else ""
    b = vue(0, 0, 1080, 640, [sprite], 0.56, 540, 1710, 330, 560, lueur, "clip-path:polygon(0 0,100% 0,100% 400px,0 620px);")
    if tension:
        b += (f'<div style="left:540px;top:186px;width:640px;height:92px;transform:rotate(-{ANG}deg);background:{RED};border-top:8px solid {OUTL};border-bottom:8px solid {OUTL}">'
              + T("LÉA VA LÂCHER !", 0, 10, 54, "#fff", 530, "c") + "</div>")
    rouge = "#F0444C" if tension else "#C9363F"
    b += (f'<div style="left:-40px;top:472px;width:1160px;height:76px;transform:rotate(-{ANG}deg);border-top:8px solid {OUTL};border-bottom:8px solid {OUTL};'
          f'background:linear-gradient(90deg,#2F6FD6 0 44%,{OUTL} 44% 56%,{rouge} 56%);box-shadow:0 10px 0 rgba(42,30,61,.35)">'
          + T("TOI", 64, 12, 38, "#CFE4FF") + T(moi, 150, 2, 56) + T(ec, 150 + len(moi) * 34 + 22, 12, 38, "#8CF29B")
          + T(adv, 0, 2, 56, "#fff", 1000, "r") + T("LÉA", 0, 12, 38, "#FFD3D4", 1096, "r") + "</div>")
    b += chrono(455, 425, 170, temps, 60, "#FF4A52" if tension else "#fff")
    # Sa plaque en haut à droite, sa jauge en haut à gauche
    b += box(704, 16, 360, 104, "verre", por(8, 6, 92, "adv", e_adv, RED, "border-width:5px")
             + T("LÉA", 112, 10, 38, "#FF9EA1") + f'<i style="left:114px;top:62px;width:20px;height:20px;border-radius:50%;background:{RED}"></i>' + T("en direct", 142, 54, 30, "#FFD3D4"))
    glow = "box-shadow:0 0 0 6px #FF5A5F,0 0 34px 16px rgba(255,60,70,.85)" if tension else ""
    b += jauge(20, 26, 360, 56, frac, cls, style=glow)
    b += T("DANGER !", 20, 36, 32, "#fff", 360, "c") if tension else T("ÉQUILIBRE", 100, 36, 28)
    return b


def diagonale_partie():
    b = scene(["monde", "moi_partie", "tenu_bas_4"])
    b += diagonale("adv_partie", "6 420", "5 980", "+440", "2:14", 0.52, "moy", "Tense")
    b += tube(430, 612, 380, 6) + suivant(844, 524, 2, 0.82)
    b += abandon()
    page("3b_diagonale_1_partie", b)


def diagonale_tension():
    b = scene(["monde", "moi_tension", "tenu_bas_8"]) + vent(4, 14, 760, 1500)
    b += diagonale("adv_danger", "14 860", "14 210", "+650", "0:42", 0.16, "bas", "Grimace", tension=True)
    b += tube(430, 612, 380, -5) + suivant(844, 524, 4, 0.82)
    b += rafale() + abandon()
    page("3b_diagonale_2_tension", b)


# ------------------------------------------------------------------ 3C. LA COLONNE : elle à droite, de la tête aux pieds

MOI_C = "transform:translate(-190px,0)"
CX, CY, CW = 700, 760, 380


def colonne(adv, tenu, frac, cls, tension=False):
    extra = '<div style="left:0;top:0;width:380px;height:260px;background:linear-gradient(rgba(42,30,61,.6),rgba(42,30,61,0))"></div>'
    if tension:
        extra += '<div style="inset:0;box-shadow:inset 0 0 90px 36px rgba(255,40,50,.85)"></div>'
        extra += (f'<div style="left:-30px;top:214px;width:440px;height:88px;transform:rotate(-4deg);background:{RED};border-top:8px solid {OUTL};border-bottom:8px solid {OUTL}">'
                  + T("ELLE VA LÂCHER !", 30, 16, 40, "#fff", 380, "c") + "</div>")
    b = vue(CX, CY, CW, 1920 - CY, [adv, tenu], 0.6, 540, 1710, 190, 1040, extra,
            f"border-left:10px solid {OUTL};border-top:10px solid {OUTL};border-top-left-radius:60px;box-shadow:-8px -6px 0 rgba(42,30,61,.3)")
    b += T("LÉA", CX + 34, CY + 26, 42, "#FF9EA1") + f'<i style="left:{CX + 138}px;top:{CY + 38}px;width:20px;height:20px;border-radius:50%;background:{RED}"></i>' + T("en direct", CX + 166, CY + 32, 30, "#FFD3D4")
    glow = "box-shadow:0 0 0 6px #FF5A5F,0 0 34px 16px rgba(255,60,70,.85)" if tension else ""
    b += jauge(CX + 30, CY + 86, 326, 48, frac, cls, style=glow) + T("DANGER !" if tension else "ÉQUILIBRE", CX + 30, CY + 96, 26, "#fff", 326, "c")
    return b


def colonne_partie():
    b = scene(["monde", ("moi_partie", MOI_C), ("tenu_haut_4", MOI_C)])
    b += colonne("adv_partie", "tenu_haut_4", 0.52, "moy")
    b += barre_duel("6 420", "5 980", "2:14", 0.518) + ecart()
    b += tube(30, 226, 400, 6) + suivant(844, 216, 2)
    b += abandon()
    page("3c_colonne_1_partie", b)


def colonne_tension():
    b = scene(["monde", ("moi_tension", MOI_C), ("tenu_haut_8", MOI_C)]) + vent(4, 14, 700, 1500)
    b += colonne("adv_danger", "tenu_haut_8", 0.16, "bas", tension=True)
    b += barre_duel("14 860", "14 210", "0:42", 0.511, "Effort", "Grimace", urgent=True)
    b += tube(30, 226, 400, -5) + suivant(844, 216, 4)
    b += rafale(x=150, w=520) + abandon()
    page("3c_colonne_2_tension", b)


if __name__ == "__main__":
    for f in (actuel, combat_depart, combat_partie, combat_tension, combat_ko,
              cote_depart, cote_partie, cote_tension, cote_ko,
              partage_depart, partage_partie, partage_tension, partage_ko,
              voisins_partie, voisins_tension, nuage_partie, nuage_tension, egalite_partie, egalite_tension,
              bandeau_partie, bandeau_tension, diagonale_partie, diagonale_tension, colonne_partie, colonne_tension):
        f()
