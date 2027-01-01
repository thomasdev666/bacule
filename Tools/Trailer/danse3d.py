"""
Vidéo 3D « Basile danse » : 12,5 secondes verticales, coups de rein et confettis (avec EDITEUR : contour de sélection orange et flèches de
déplacement, façon vue 3D d'un logiciel), calées sur une musique à 154 battements par minute. Quatre plans de huit temps : Basile seul, avec Léa, à quatre, puis tout le village.

  python3 Tools/Trailer/danse3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-373 ou 0-373/2:1>
  python3 Tools/Trailer/danse3d.py montage <dossier> <son.wav> <sortie.mp4>
Le rendu écrit aussi, par image, le masque des personnages sélectionnés (mNNNN.png) et la position des flèches (gNNNN.txt). Pas de texte à l'écran :
le haut de l'image reste libre pour une légende ajoutée à la main.
"""
import json
import math
import os
import sys

import numpy as np

import tribunal3d as R
import ville3d as V
from tribunal3d import corps
from ville3d import FPS, clamp, kick, lerp, smooth

BEAT = 60 / 154.05
TOTAL = round(32 * BEAT * FPS)            # 374 images
EDITEUR = False                           # True : contour de sélection orange et flèches de déplacement, comme dans la vue 3D d'un logiciel
Y0 = 2.9                                  # la danse se passe au fond de la place, la caméra reste sur la terre battue
QUI = ("B", "L", "C", "D", "S", "M", "P")
# Par plan : qui danse (nom, x, y, angle, temps d'arrivée dans le plan ; 0 = déjà là)
PLANS = [[("B", 0, 0, 0, 0)],
         [("B", -1.95, 0, 6, 0), ("L", 1.95, 0, -6, 1)],
         [("B", -1.75, -.6, 4, 0), ("L", 1.75, -.6, -4, 0), ("C", -5.0, .7, 12, 1), ("D", 5.0, .7, -12, 2)],
         [("B", 0, -1.3, 0, 0), ("L", 2.7, -.3, -6, 0), ("C", -2.7, -.3, 6, 0), ("D", 5.1, 1.0, -12, 0), ("S", -5.1, 1.0, 12, 1), ("M", -1.35, 2.7, 0, 1), ("P", 1.35, 2.7, 0, 2)]]


def rein(p, h, amp=1.0):
    """Coup de rein : h = 1, le bassin part vers l'avant et les épaules restent en arrière ; h = -1, l'inverse. Les pieds ne bougent pas."""
    P = math.radians(-14 * h * amp); d = -4.4 * math.sin(P); x, y = p["root"]; a = math.radians(p["yaw"]); p["root"] = (x + d * math.sin(a), y - d * math.cos(a)); p["pitch"] = math.degrees(P)
    p["feet"] = tuple((fx, fy + d) for fx, fy in p["feet"]); p["up"] = p.get("up", 0) - d * math.sin(P); p["toe"] = tuple(v - math.degrees(P) for v in p.get("toe", (0, 0)))
    hp, hy, hr = p["head"]; p["head"] = (hp + 9 * h * amp, hy, hr); p["hip"] -= .06 * abs(h) * amp; return p


def danse(t, x, y, yaw, pas, sens=1, joie=1):
    """Un pas par temps : la pose claque puis tient. pas : « cote » (un bras tendu, l'autre poing levé), « poing » (coups vers l'avant), « haut » (sauts bras levés)."""
    k = t / BEAT; n = math.floor(k); q = k - n; e = smooth(0, .40, q); a = sens * (1 if n % 2 else -1); s = lerp(-a, a, e); u = (s + 1) / 2; dip = math.sin(math.pi * clamp(q / .55)); arc = math.sin(math.pi * e); h = 1 - 2 * smooth(.14, .46, q) + 2 * smooth(.72, .98, q)
    f = dict(eyes="joie" if joie and n % 4 != 3 else "oval", mouth="sourire" if n % 2 else "cri", brow=-.3, browUp=4, blush=.4)
    if pas == "cote":
        hip = 1.52 - .10 * dip; G = (lerp(-2.72, -1.05, u), lerp(-.35, -.80, u) - .55 * arc, hip + lerp(1.45, 2.80, u)); D = (lerp(1.05, 2.72, u), lerp(-.80, -.35, u) - .55 * arc, hip + lerp(2.80, 1.45, u))
        return rein(corps(x, y, yaw + 7 * s, hip, feet=((-1.08, 0), (1.08, 0)), lean=.24 * s, squash=.45 * dip, head=(-5, 6 * s, 9 * s), hands=[G, D], face=f), h, 1.2)
    if pas == "poing":
        hip = 1.48 - .10 * dip; G = (lerp(-2.05, -1.25, u), lerp(-1.95, -.25, u), hip + lerp(1.15, 1.05, u) + .45 * arc); D = (lerp(1.25, 2.05, u), lerp(-.25, -1.95, u), hip + lerp(1.05, 1.15, u) + .45 * arc)
        return rein(corps(x, y, yaw - 16 * s, hip, feet=((-1.05, .1 * s), (1.05, -.1 * s)), lean=.10 * s, squash=.45 * dip, head=(-4, 10 * s, 0), hands=[G, D], face=f), h)
    j = math.sin(math.pi * q); hip = 1.78 - .18 * (1 - j)
    return corps(x, y, yaw + 5 * s, hip, up=.55 * j, feet=((-.72, 0), (.72, 0)), lift=(.25 * j * (s > 0), .25 * j * (s < 0)), lean=.16 * s, squash=-.5 * j + .6 * (1 - j) * (q > .8),
                 head=(-10, 0, 8 * s), hands=[(-1.55 + .55 * s, -.40, hip + 3.75 - .30 * s), (1.55 + .55 * s, -.40, hip + 3.75 + .30 * s)], face=dict(f, mouth="cri" if n % 2 else "sourire"))


def pose_neutre(x, y, yaw, up=0, ecrase=0):
    """Pose d'objet qu'on vient de poser : bras écartés, raide."""
    return corps(x, y, yaw, 1.88, up=up, squash=ecrase, hands=[(-2.55, -.1, 3.25), (2.55, -.1, 3.25)], face=dict(eyes="oval", mouth="plate", brow=0, look=(0, 0)))


def saut(x, y, yaw, up, ecrase):
    """Arrivée en sautant dans le cadre, bras en l'air, puis réception accroupie."""
    hip = 1.80 - .30 * abs(ecrase) - .25 * (up < .05); return corps(x, y, yaw, hip, up=up, squash=ecrase, feet=((-.85, 0), (.85, 0)), lift=(.5 * (up > .3), .2 * (up > .3)), head=(-12 if up > .3 else 4, 0, 0),
                 hands=[(-1.9, -.4, hip + 3.5), (1.9, -.4, hip + 3.5)], face=dict(eyes="joie", mouth="cri", brow=-.3, browUp=5, blush=.4))


def state(t):
    b = t / BEAT; n = min(3, int(b // 8)); a = b - 8 * n; u = a / 8; tb = b - math.floor(b); puls = math.exp(-5 * tb)
    s = dict(shot=n, warm=0, dust=[], souffle=[], star=[], fstop=9, obj={}, zoom=0, file=0, sel=[], gizmo=None, axe=None); s.update({k: None for k in QUI})
    def cam(p, q, lens=24, roll=0): s["cam"] = ((p[0], p[1] + Y0, p[2]), (q[0], q[1] + Y0, q[2]), lens * (1 + .035 * puls), roll)
    pas = [["cote"] * 8, ["cote"] * 8, ["poing"] * 4 + ["cote"] * 4, ["haut"] * 8][n][min(7, int(a))]
    for i, (k, x, y, yaw, arr) in enumerate(PLANS[n]):
        y += Y0
        d = a - arr
        if EDITEUR and n == 0 and a < 1:      # Basile immobile, puis on clique dessus
            s[k] = corps(x, y, yaw, face=dict(eyes="oval", top=.25, mouth="plate", brow=0, look=(0, 0)))
            if a >= .5: s["sel"].append(k); s["gizmo"] = (x, y, 0)
            continue
        if arr and d < 0: continue
        if arr and d < 1:         # on le lâche dans la scène avec la flèche verticale
            z = 5.5 * (1 - clamp(d / .42)) ** 2; im = kick((d - .42) * BEAT, 9, 6) if d > .42 else 0; s[k] = pose_neutre(x, y, yaw, z, .9 * im) if EDITEUR else saut(x, y, yaw, z, .9 * im); s["sel"].append(k); s["gizmo"] = (x, y, z); s["axe"] = "z"
            if d > .42: V.ronds(s, t, x, y - .2, (8 * n + arr + .42) * BEAT, .8)
            continue
        s[k] = danse(t, x, y, yaw, pas, 1 if i % 2 == 0 else -1); s["sel"].append(k)
        if s["gizmo"] is None and k == "B": s["gizmo"] = (x, y, s[k].get("up", 0))
    if s["axe"] is None and s["B"]: s["gizmo"] = (*s["B"]["root"], s["B"].get("up", 0))
    e = smooth(0, 1, u)
    if n == 0: cam((lerp(2.2, -1.0, e), lerp(-7.3, -5.6, e), .80), (0, 0, lerp(2.95, 3.1, e)), 21, lerp(-5, 3, e))
    elif n == 1: cam((lerp(-2.6, .9, e), lerp(-7.6, -8.4, e), .75), (0, 0, 3.0), 21, lerp(6, -3, e))
    elif n == 2: cam((lerp(2.6, -2.4, e), lerp(-9.6, -10.4, e), lerp(1.0, 1.4, e)), (0, .2, 3.0), 21, lerp(-6, 5, e))
    else: z = smooth(0, .55, u); cam((lerp(.6, -1.0, e), lerp(-5.6, -10.4, z), lerp(.8, 3.3, z)), (0, .3, lerp(3.2, 2.9, z)), 21, lerp(4, -2, e))
    if os.environ.get('PROFIL'): s['cam'] = ((9.5, Y0, 2.6), (0, Y0, 2.6), 30, 0)
    c = kick((a % 8) * BEAT, 7, 6) * (a < 1.2 and n > 0); s["shake"] = [.10 * c, 0, .14 * c + .05 * puls]; s["eclair"] = .55 * (1 - a / .35) if n and a < .35 else 0; s["fete"] = (40, 80, 120, 170)[n]; return s


def build():
    import bpy
    import pile3d_formes            # styles « pote », « amie », « serveur »
    import tribunal3d_formes as T
    o = R.V_build(); o["C"], o["D"], o["S"], o["M"], o["P"] = [T.Figurant(k) for k in ("pote", "amie", "serveur", "mamie", "papi")]
    import ville3d_formes as F
    C = [F.mat(c, .45) for c in ("#ff3b52", "#ffd23f", "#2d8cff", "#7ed321", "#ff8a1f", "#f2699c", "#a66cff", "#ffffff")]; o["confettis"] = [F.cube(.17, .015, .11, C[i % 8], r=.004) for i in range(170)]
    for q in o["confettis"]: q.visible_shadow = False
    return o


def apply(o, t):
    import ville3d_formes as F
    s = state(t)
    for k in QUI:
        P, on = o[k], s[k] is not None
        for q in R.pieces(P): q.hide_render = not on
        if on: P.pose(s[k])
        for q in P.pegs + [P.beam.o] + list(P.blocks.values()) + P.drops: q.hide_render = True
    for L in o.get("obj", {}).values():
        for b in L: b.hide_render = True
    for nom in ("dust", "souffle"):
        for i, b in enumerate(o[nom]):
            v = s[nom][i] if i < len(s[nom]) else None; b.hide_render = v is None or v[-1] < .01
            if not b.hide_render: F.place(b, *v[:3], 0, 0, 0, v[3])
    for b in o["motes"] + o["star"] + o["skid"]: b.hide_render = True
    for i, b in enumerate(o["confettis"]):      # pluie de confettis, de plus en plus dense
        b.hide_render = i >= s["fete"]; g = lambda k: (i * k) % 1; v = 1.5 + 1.6 * g(.618)
        if not b.hide_render: F.place(b, -8.5 + 17 * g(.3819) + .5 * math.sin(2.1 * t + i), Y0 - 6.5 + 9.5 * g(.7549), 9.5 - (v * t + 9.5 * g(.5698)) % 9.5, 360 * g(.11) + 300 * t * (.5 + g(.23)), 200 * t * g(.41), 360 * g(.77) + 90 * t)
    o["mini"].hide_render = o["old"].o.hide_render = True; V.decor(o, s, t); return s


def rendu():
    """Comme ville3d.main, avec en plus le masque des personnages sélectionnés et la position des flèches à l'écran."""
    import time
    import bpy
    from bpy_extras.object_utils import world_to_camera_view as vue
    from mathutils import Vector
    d, w, n = sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); os.makedirs(d, exist_ok=True); todo = [i for i in V.frames(sys.argv[5]) if not os.path.exists(f"{d}/{i:04d}.png")]
    if not todo: return
    o = build(); sc = bpy.context.scene; r = sc.render; r.resolution_x, r.resolution_y = w, w * 16 // 9
    for i in todo:
        t0 = time.time(); s = apply(o, i / FPS + 1e-4); bpy.context.view_layer.update(); g = None
        if s["gizmo"]: p = Vector(s["gizmo"]); g = [list(vue(sc, o["cam"], p + Vector(v) * 1.0)[:2]) for v in ((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1))]
        json.dump(dict(g=g, axe=s["axe"]), open(f"{d}/g{i:04d}.txt", "w"))
        if not EDITEUR:
            r.filepath = f"{d}/_{i:04d}.png"; sc.cycles.samples = n; bpy.ops.render.render(write_still=True); os.rename(r.filepath, f"{d}/{i:04d}.png"); print(f"image {i} : {time.time() - t0:.1f} s", flush=True); continue
        garde = {q for k in s["sel"] for q in R.pieces(o[k]) if q not in o[k].drops}; avant = [(q, q.hide_render) for q in bpy.data.objects]
        for q, h in avant: q.hide_render = h or q not in garde
        r.film_transparent = True; r.image_settings.color_mode = "RGBA"; sc.cycles.samples = 1; sc.cycles.use_denoising = False; r.filepath = f"{d}/m{i:04d}.png"; bpy.ops.render.render(write_still=True)
        for q, h in avant: q.hide_render = h
        r.film_transparent = False; r.image_settings.color_mode = "RGB"; sc.cycles.samples = n; sc.cycles.use_denoising = True; r.filepath = f"{d}/_{i:04d}.png"; bpy.ops.render.render(write_still=True); os.rename(r.filepath, f"{d}/{i:04d}.png")
        print(f"image {i} : {time.time() - t0:.1f} s", flush=True)


def flou(a, t):
    """Habillage « éditeur » : contour orange des personnages sélectionnés, flèches de déplacement, éclair au changement de plan."""
    import skia
    from PIL import Image, ImageFilter
    d = sys.argv[2]; i = int(round((t - 1e-4) * FPS)); H, W = a.shape[:2]; a = a.copy(); s = state(t)
    if not EDITEUR:
        if s["eclair"] > 0: a[..., :3] = (a[..., :3] + (255 - a[..., :3]) * s["eclair"]).astype(np.uint8)
        return a
    m = Image.open(f"{d}/m{i:04d}.png").getchannel("A").resize((W, H), Image.LANCZOS).point(lambda v: 255 if v > 110 else 0)
    ext = np.asarray(m.filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.GaussianBlur(1.1)), np.float32) / 255; dedans = np.asarray(m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.8)), np.float32) / 255
    k = (ext * (1 - dedans))[..., None]; a[..., :3] = (a[..., :3] * (1 - k) + np.array([255, 150, 20], np.float32) * k).astype(np.uint8)
    g = json.load(open(f"{d}/g{i:04d}.txt"))
    if g["g"]:
        P = [(x * W, (1 - y) * H) for x, y in g["g"]]; O = P[0]; L = max(math.hypot(p[0] - O[0], p[1] - O[1]) for p in P[1:]) or 1; e = 420 / L
        su = skia.Surface.MakeRasterDirect(skia.ImageInfo.Make(W, H, skia.kRGBA_8888_ColorType, skia.kUnpremul_AlphaType), a); c = su.getCanvas()
        for j, col in sorted(enumerate((0xFFFF3B52, 0xFF7ED321, 0xFF2D8CFF)), key=lambda v: -P[v[0] + 1][1]):
            if g["axe"] == "xyz"[j]: col = 0xFFFFE100
            dx, dy = (P[j + 1][0] - O[0]) * e, (P[j + 1][1] - O[1]) * e; l = math.hypot(dx, dy)
            if l < 40: continue
            ux, uy = dx / l, dy / l; X, Y = O[0] + dx, O[1] + dy; p = skia.Paint(AntiAlias=True, Color=col, StrokeWidth=12, Style=skia.Paint.kStroke_Style, StrokeCap=skia.Paint.kRound_Cap)
            c.drawLine(O[0] + ux * 20, O[1] + uy * 20, X - ux * 34, Y - uy * 34, p); h = skia.Path(); h.moveTo(X, Y); h.lineTo(X - ux * 58 - uy * 22, Y - uy * 58 + ux * 22); h.lineTo(X - ux * 58 + uy * 22, Y - uy * 58 - ux * 22); h.close()
            c.drawPath(h, skia.Paint(AntiAlias=True, Color=col))
        c.drawCircle(*O, 17, skia.Paint(AntiAlias=True, Color=0xFFFFFFFF)); c.drawCircle(*O, 17, skia.Paint(AntiAlias=True, Color=0x55000000, Style=skia.Paint.kStroke_Style, StrokeWidth=1.5)); su.flushAndSubmit()
    if s["eclair"] > 0: a[..., :3] = (a[..., :3] + (255 - a[..., :3]) * s["eclair"]).astype(np.uint8)
    return a


V.__dict__.update(TOTAL=TOTAL, MOTS=[], SILENCES=[], GRAND={}, state=state, apply=apply, build=build, flou=flou)

if __name__ == "__main__":
    rendu() if sys.argv[1] == "rendu" else V.main()
