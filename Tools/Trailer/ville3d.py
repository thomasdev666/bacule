"""
Sketch 3D « Dans cette ville » : 10 secondes verticales façon jouets en plastique, rendues avec Blender (Cycles).

  pip install bpy skia-python
  python3 Tools/Trailer/ville3d.py rendu <dossier> <largeur> <échantillons> <images : 0,45 ou 0-299 ou 0-299/2:1>
  python3 Tools/Trailer/ville3d.py montage <dossier> <son.wav> <sortie.mp4>
Les images déjà rendues ne sont pas refaites : on peut arrêter et reprendre. Un mot à l'écran à la fois (MOTS), calé sur la voix.
"""
import math
import os
import subprocess
import sys

import numpy as np

FPS, TOTAL = 30, 300
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
# Mot affiché : début (fin = mot suivant, ou la fin donnée).
MOTS = [("dans", .08), ("cette", .24), ("ville", .36), ("un", .80), ("seul", .92), ("poids", 1.08), ("peut", 1.38), ("briser", 1.48), ("une", 1.70), ("amitié", 1.78),
        ("mêmes", 2.20), ("poids", 2.38), ("une", 2.80), ("poutre", 2.92), ("le", 3.38), ("premier", 3.48), ("qui", 3.74), ("lâche", 3.84), ("a", 4.24), ("perdu", 4.38),
        ("au", 4.82), ("début", 4.92), ("tu", 5.16), ("fais", 5.26), ("le", 5.40), ("malin", 5.48), ("puis", 6.00), ("les", 6.24), ("gros", 6.40), ("blocs", 6.64), ("arrivent", 6.90),
        ("là", 7.86), ("t'es", 8.00), ("derrière", 8.08), ("les", 8.50), ("bras", 8.56), ("brûlent", 8.66), ("un", 9.10), ("millimètre", 9.20), ("et", 9.54), ("tu", 9.58), ("craques", 9.64)]
SILENCES = [(.66, .80), (4.74, 4.82), (7.34, 7.86)]
CUTS = [0, 2.0, 3.36, 4.2, 5.0, 6.34, 6.92, 8.0, 9.16, 9.60, 10.0]
DROPS = [(4, 5.05, 5.42), (8, 5.46, 5.82), (16, 5.92, 6.28), (2, 6.40, 6.72), (32, 6.95, 7.36)]
HOP = 2.42


def clamp(x, a=0.0, b=1.0): return max(a, min(b, x))
def lerp(a, b, k): return a + (b - a) * k
def smooth(a, b, x): x = clamp((x - a) / (b - a)); return x * x * (3 - 2 * x)
def spring(x, f=3.2, d=7.5): return 0.0 if x <= 0 else 1 - math.exp(-d * x) * math.cos(6.283 * f * x)
def kick(x, d=9.0, f=4.0): return 0.0 if x <= 0 else math.exp(-d * x) * math.sin(6.283 * f * x)
def wob(t, f, s=0.0): return (math.sin(t * f * 6.283 + s * 1.7) + .6 * math.sin(t * f * 10.93 + s * 3.1 + 1.3)) / 1.6


def duel(t, j):
    """Pose d'un joueur pendant le duel (j = 0 Basile, 1 Léa)."""
    tt = t - .03 * j; full = clamp(sum(v * spring(tt - h) for v, _, h in DROPS) / 62, 0, 1.25); load = sum(v for v, _, h in DROPS if tt >= h)
    c = .08 + .62 * full ** .62 + sum(.050 * v ** .55 * kick(tt - h, 8, 2.6) for v, _, h in DROPS)
    bend = .05 + .74 * full ** .75 + sum(.055 * v ** .5 * kick(tt - h, 7, 4.2) for v, _, h in DROPS)
    late = smooth(6.4, 7.5, t); tr = late * wob(t, 9, j * 4)
    tilt = 1.0 * math.sin(t * 2.2 + j * 2.4) + sum(.09 * v ** .75 * (1 if v in (16, 32) else -1) * kick(tt - h, 5, 2.0) for v, _, h in DROPS) + .5 * tr
    up = 0
    if not j and HOP - .16 < t < HOP + .8:
        c += .22 * math.sin(clamp((t - HOP + .14) / .16) * math.pi) + .14 * kick(t - HOP - .24, 10, 3)
        up = .42 * math.sin(clamp((t - HOP) / .24) * math.pi)
    sway = (1 - late) * math.sin(t * 5.0 + j * 1.6)
    if load < 11 and t < 5.80:
        f = dict(mouth="coin" if not j else "coin2", top=.30, slant=.5, brow=.45, browUp=2, browAsym=5, look=(3.2, 0) if not j else (-3.2, 0))
        ch = max(0.0, math.sin((t - 2.6) * 7 + 2 * j)); f["browUp"] = round(2 + 4 * ch, 1)
        if (t + .5 - .9 * j) % 1.7 > 1.62: f["eyes"] = "clos"
        if j and 4.36 < t < 4.80: f.update(wink=0, mouth="sourire", top=0)
        if t > 5.02: f.update(look=(0, -4), top=0, mouth="sourire" if t < 5.42 else "oh", brow=0, browUp=5)
        head = (-3 - (14 * smooth(5.0, 5.25, t)), (16 if not j else -16) * (1 - smooth(5.0, 5.2, t)), 5 * sway)
    else:
        f = dict(mouth="dents", eyes="grand" if t > 6.4 else "oval", top=0, brow=1.1, browUp=round(1.5 * wob(t, 6, j)), look=(0, -4 if t < 7 else -1), blush=round(.3 + .6 * full, 1), j=round(wob(t, 8, j)))
        if any(0 <= t - h < (.30 if v == 32 else .12) for v, _, h in DROPS if v > 4): f["eyes"] = "serre"
        head = (-6 * (1 - late) + 5 * late, 0, 3 * tr)
    bl = {}
    for v, s, h in DROPS:
        if t < s: continue
        k = clamp((t - s) / (h - s)); bl[v] = (10.5 * (1 - k * k), -.45 * k) if t < h else (0, 1.3 * math.exp(-11 * (t - h)) * math.cos(24 * (t - h)))
    hip = 1.90 - .50 * clamp(c, 0, 1.15); drops = []
    if load >= 28:
        for i, (a, b) in enumerate(((-1, .0), (1, .37), (-1, .62), (1, .8))):
            k = (t * 1.5 + b) % 1; drops.append((a * (.80 + .75 * k), -.25, .95 + .75 * k - 1.5 * k * k, .24 * math.sin(math.pi * clamp(k * 1.1)) ** .6, a * 50))
    return dict(hip=hip, beam=hip + 3.98 - .20 * clamp(c) + .9 * up, up=up * .55, tilt=tilt, bend=bend, lean=.10 * sway + .03 * tr, squash=clamp(sum(.16 * v ** .5 * kick(tt - h, 9, 3) for v, _, h in DROPS), -1, 1),
                face=f, head=head, blocks=bl, drops=drops, buzz=.05 * tr, feet=((-.66 - .10 * c, 0), (.66 + .10 * c, 0)))


def distress(t, slip=0.0):
    w = lambda f, s: wob(t, f, s); x = t - 8
    drops = []
    for i, (a, z) in enumerate(((-165, 1.0), (-142, 1.0), (-15, 1.0), (-38, .95))):
        k = (x * 1.7 + i * .29) % 1; r = 1.14 + .75 * k; drops.append((r * math.cos(math.radians(a)), -.35, 1.0 - .75 * r * math.sin(math.radians(a)) * .62 - .8 * k * k, .36 * math.sin(math.pi * clamp(k * 1.1)) ** .6, 90 + a if a < -90 else 60))
    f = dict(eyes="serre" if .55 < x < .75 or x > 1.12 else "grand", mouth="dents", brow=1.3, browUp=round(1.5 * w(8, 1)), look=(-2, -5), blush=1.0, j=round(1.4 * w(9, 2)))
    hip = 1.46 + .03 * w(6, 3)
    return dict(hip=hip, beam=hip + 3.72 + .02 * w(8, 2), tilt=-5.5 + 1.1 * w(4, 4) - 1.6 * smooth(.4, 1.1, x), bend=.95 + .07 * w(8, 1), lean=-.12 + .05 * w(7, 3), squash=.35 + .15 * w(9, 6), face=f, head=(4 + 2 * w(8, 5), -5, -4 + 3 * w(7, 2)),
                blocks={v: (0, 0) for v in (4, 8, 16, 32, 2)}, drops=drops, buzz=.06 * w(9, 7), feet=((-.80 - slip, 0), (.80, 0)))


def state(t):
    """Tout ce qui change à l'instant t : caméra, poses, lumière, poussières (x, y, z, taille)."""
    n = max(i for i, c in enumerate(CUTS[:-1]) if t >= c - 1e-6); u = (t - CUTS[n]) / (CUTS[n + 1] - CUTS[n])
    s = dict(shot=n, warm=0, dust=[], star=None, props=True); sh = [0, 0, 0]
    B, L = duel(t, 0), duel(t, 1); B.update(root=(-2.85, 0), yaw=30); L.update(root=(2.85, .1), yaw=-30)
    def cam(p, a, lens, roll=0): s["cam"] = (p, a, lens, roll)
    for v, _, h in DROPS:
        a = .035 * v ** .5
        if t < 8: sh[2] += a * kick(t - h, 8, 7); sh[0] += .5 * a * kick(t - h, 8, 5.5)
    if n == 0:
        z = lerp(1, .88, u); amp = lerp(.022, .006, smooth(.2, .7, t))
        B = dict(root=(0, 0), hip=1.9, beam=9, tilt=0, bend=0, squash=0, lean=.02 * math.sin(t * 2.5), blocks={}, head=(-4, 0, 1.2 * math.sin(t * 1.7)),
                 face=dict(mouth="plate", top=.40 if t < 1.0 else .47, low=.16, slant=1.0, brow=1.35, browUp=-5 if t < 1.0 or t > 1.2 else -3, look=(0, 0)))
        k = smooth(.15, 2.0, t); B["drops"] = [(-.47 - .03 * math.sin(k * 3), -.69, lerp(.90, .30, k), .19, 0)]
        s.update(warm=1); L = None; cam((.1, -4.1 * z, 3.75), (0, 0, 4.52), 40, 1.5 * u); sh = [amp * wob(t, 6, 1), 0, amp * wob(t, 7, 4)]
        s["dust"] = []; s["motes"] = True
    elif n == 1: cam((lerp(-3.2, .6, smooth(0, 1, u)), lerp(-21.6, -19.8, u), 3.2), (0, 0, 2.75), 34)
    elif n == 2: cam((lerp(-1.6, -1.25, u), lerp(-8.6, -8.0, u), 3.7), (-2.80, 0, 4.0), 35, -2)
    elif n == 3:
        cam((lerp(1.6, 1.25, u), lerp(-8.6, -8.0, u), 3.7), (2.80, 0, 4.0), 35, 2)
        if 4.36 < t < 4.95: k = (t - 4.36) / .59; s["star"] = (3.85, -1.3, 4.95, math.sin(math.pi * k) ** .6, 90 * k)
    elif n == 4: cam((lerp(1.8, .9, u), -20.4, 1.9), (0, 0, 3.75), 34)
    elif n == 5: cam((-2.2, lerp(-9.6, -9.0, u), 2.9), (-2.85, 0, 4.55), 33, -2)
    elif n == 6:
        k = smooth(7.36, 7.85, t); cam((lerp(-1.2, -.5, u), lerp(-20.6, -17.6, k), lerp(1.4, 2.0, k)), (0, 0, lerp(4.2, 3.6, k)), 34); a = .05 * k; sh[0] += a * wob(t, 8, 1); sh[2] += a * wob(t, 9, 5)
    elif n == 7:
        B = distress(t); B.update(root=(0, 0), yaw=0); L = None; cam((.5, lerp(-9.0, -8.2, u), 3.2), (0, 0, 3.75), 34, 2.5 * wob(t, 2, 1)); sh = [.045 * wob(t, 9, 1), 0, .035 * wob(t, 10, 6)]
    elif n == 8:
        B = distress(t); B.update(root=(0, 0), yaw=0); L = None; cam((lerp(2.9, 2.6, u), -4.6, 3.7), (.72, 0, 5.25), 31, -5); sh = [.03 * wob(t, 10, 2), 0, .03 * wob(t, 11, 7)]
    else:
        sl = .62 * (1 - (1 - clamp(u * 1.1)) ** 2.2); B = distress(t, sl); B.update(root=(0, 0), yaw=0); B["toe"] = (-5 + 2 * wob(t, 8, 1), 0); L = None
        cam((-3.0 - sl * .6, -3.3, .80), (-.95 - sl * .75, -.15, .52), 32, 3); sh = [.018 * wob(t, 10, 2), 0, .018 * wob(t, 11, 7)]
        for i in range(24):
            a = t - 9.60 - i * .014
            if a > 0: k = a / .5; q = i * 2.4; s["dust"].append((-.42 - .60 * min(sl, i * .035) + .35 * math.cos(q) * k + .22, .25 + .45 * math.sin(q), .12 + .55 * k, .34 * (1 - k * .75) * min(1, k * 6)))
        s["skid"] = sl
    if n in (1, 2, 4, 5, 6):
        ev = [(h, v ** .42 * .60, None) for v, _, h in DROPS] + [(HOP + .24, 1.0, 0)]
        for h, z, who in ev:
            a = t - h
            if not 0 <= a < .55: continue
            k = a / .55
            for j, x0 in enumerate((-2.85, 2.85)):
                if who is not None and j != who: continue
                for i in range(24):      # huit petits nuages de trois boules
                    g_, m_ = divmod(i, 3); q = g_ * .785 + .2; r = .85 + 1.0 * (1 - (1 - k) ** 2.4) * z * .8; b_ = (.15 if n == 5 else .24) * z * (1 - k ** 1.8) * min(1, k * 9)
                    s["dust"].append((x0 + r * math.cos(q) * 1.25 + (m_ - 1) * b_ * .95, r * math.sin(q) * .8 - .3 + (m_ - 1) * b_ * .3, b_ * (.35 if m_ != 1 else .75) + .10 * k, b_ * (1 if m_ == 1 else .72)))
    s["shake"], s["B"], s["L"] = sh, B, L
    return s


def build():
    import bpy
    import ville3d_formes as F
    bpy.ops.wm.read_factory_settings(use_empty=True); np.random.seed(1)
    sc = bpy.context.scene; o = {}
    o["ailes"] = F.village(); o["B"], o["L"] = F.Perso("basile"), F.Perso("lea")
    o["dust"] = [F.ball("poussiere", 1, F.mat("#f6e0ba", .95, .28), 16) for _ in range(110)]
    o["motes"] = [F.ball("grain", 1, F.mat("#ffe2a0", .8, .8), 8) for _ in range(34)]
    for q in o["motes"]: q.visible_shadow = False
    st = [(0.0, -.10, 0.0), (0, .10, 0)] + [((1 if i % 2 == 0 else .28) * math.sin(i * math.pi / 4), 0, (1 if i % 2 == 0 else .28) * math.cos(i * math.pi / 4)) for i in range(8)]
    o["star"] = F.obj("etoile", st, [f for i in range(8) for f in ([0, 2 + i, 2 + (i + 1) % 8], [1, 2 + (i + 1) % 8, 2 + i])], F.mat("#ffc21a", .3, 1.2), smooth=False); o["star"].visible_shadow = False
    o["skid"] = [F.rbox("trace", 1, .34, .02, .009, F.mat("#b07a4c", .9)) for _ in (0, 1)]
    sun = bpy.data.lights.new("soleil", "SUN"); so = bpy.data.objects.new("soleil", sun); sc.collection.objects.link(so); o["sun"] = so
    fill = bpy.data.lights.new("appoint", "AREA"); fo = bpy.data.objects.new("appoint", fill); sc.collection.objects.link(fo); o["fill"] = fo; fill.size = 6
    cam = bpy.data.cameras.new("cam"); co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co; o["cam"] = co; cam.sensor_fit = "VERTICAL"; cam.sensor_height = 36
    w = bpy.data.worlds.new("ciel"); sc.world = w; w.use_nodes = True; T = w.node_tree; N = T.nodes; L = T.links.new
    N.clear(); out = N.new("ShaderNodeOutputWorld"); mx = N.new("ShaderNodeMixShader"); lp = N.new("ShaderNodeLightPath"); a, b = N.new("ShaderNodeBackground"), N.new("ShaderNodeBackground")
    L(lp.outputs["Is Camera Ray"], mx.inputs[0]); L(a.outputs[0], mx.inputs[1]); L(b.outputs[0], mx.inputs[2]); L(mx.outputs[0], out.inputs[0])
    tc = N.new("ShaderNodeTexCoord"); sp = N.new("ShaderNodeSeparateXYZ"); L(tc.outputs["Generated"], sp.inputs[0]); g = N.new("ShaderNodeValToRGB"); L(sp.outputs["Z"], g.inputs[0])
    mp = N.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1.6, 1.6, 5.2); L(tc.outputs["Generated"], mp.inputs[0]); nz = N.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 2.1; nz.inputs["Detail"].default_value = 7; nz.inputs["Roughness"].default_value = .56; L(mp.outputs[0], nz.inputs["Vector"])
    cr = N.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].position = .52; cr.color_ramp.elements[1].position = .74; L(nz.outputs[0], cr.inputs[0]); cr.color_ramp.elements[1].color = (.85, .85, .85, 1)
    m2 = N.new("ShaderNodeMix"); m2.data_type = "RGBA"; L(cr.outputs[0], m2.inputs["Factor"]); L(g.outputs[0], m2.inputs["A"]); L(m2.outputs["Result"], b.inputs[0]); o["sky"] = (a, b, g, m2, mp)
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 2; sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False
    sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .03; sc.render.use_persistent_data = True; sc.view_settings.view_transform = "Standard"; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGB"
    return o


def apply(o, t):
    from mathutils import Matrix, Vector
    import ville3d_formes as F
    s = state(t); W = s["warm"]
    for k in "BL":
        P = o[k]; on = s[k] is not None
        vis = [q.o for a in (P.legs + P.arms) for q in a] + list(P.rigid.values()) + P.shoes + P.pegs + [P.beam.o] + list(P.blocks.values()) + P.drops
        for q in vis: q.hide_render = not on
        if on: P.pose(s[k])
    if s["shot"] == 0: o["B"].beam.o.hide_render = True; [setattr(q, "hide_render", True) for q in o["B"].pegs + [a.o for m in o["B"].arms for a in m]]
    if s["shot"] == 0:       # bras le long du corps
        for i, q in enumerate((-1, 1)):
            for a in o["B"].arms[i]: a.o.hide_render = False; a.set(F.bent((q * 1.46, 0, 3.80), (q * 1.52, 0, 2.7), (q * 1.50, -.1, 1.5)))
    for i, b in enumerate(o["dust"]):
        b.hide_render = i >= len(s["dust"]) or s["dust"][i][3] < .01
        if not b.hide_render: x, y, z, r = s["dust"][i]; F.place(b, x, y, z, 0, 0, 0, r)
    for i, b in enumerate(o["motes"]):
        b.hide_render = not s.get("motes")
        if s.get("motes"): v = .7 + .9 * ((i * .37) % 1); F.place(b, ((i * 1.93 + v * t) % 5) - 2.5, -1.9 + (i * .61) % 2.6 - .4, 2.9 + (i * 1.37) % 3.6 + .12 * math.sin(3 * t + i), 0, 0, 0, .010 + .013 * ((i * .73) % 1))
    b = o["star"]; b.hide_render = not s["star"]
    if s["star"]: x, y, z, r, a = s["star"]; F.place(b, x, y, z, 0, a, 0, .58 * r + .001)
    for i, b in enumerate(o["skid"]):
        sl = s.get("skid", 0); b.hide_render = sl < .03
        if sl >= .03: F.place(b, -.62 - sl / 2 + .30, -.42 + i * .5, .014, 0, 0, 0, (sl + .05, 1, 1))
    o["ailes"].matrix_basis = Matrix.Translation((F.MX + .80, 25.8, 12.4)) @ Matrix.Rotation(math.radians(14), 4, "Z") @ Matrix.Scale(1.2, 4) @ Matrix.Rotation(-t * .55, 4, "Y")
    p, a, lens, roll = s["cam"]; p, a = Vector(p) + Vector(s["shake"]), Vector(a) + Vector(s["shake"]) * .6; c = o["cam"]
    c.matrix_basis = Matrix.Translation(p) @ (a - p).to_track_quat("-Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(math.radians(roll), 4, "Z")
    c.data.lens = lens; c.data.dof.use_dof = True; c.data.dof.focus_distance = (a - p).length * (.93 if s["shot"] == 0 else 1); c.data.dof.aperture_fstop = {0: 1.6, 7: 2.2, 8: 2.2, 9: 1.8, 2: 2.4, 3: 2.4, 5: 2.4}.get(s["shot"], 5)
    amb, sky, g, cl, mp = o["sky"]; e = g.color_ramp.elements
    day = ("#c9f0fb", "#3aa6d8", "#1f78b8"); dusk = ("#ffd58a", "#f59a5c", "#b5607e")
    cs = dusk if W else day
    while len(e) < 3: e.new(.5)
    for q, pos, h in zip(e, (0.0, .20, .62), cs): q.position = pos; q.color = F.lin(h)
    cl.inputs["B"].default_value = F.lin("#ffe9c4" if W else "#f4fbff"); mp.inputs["Location"].default_value = (t * .012, 0, .13)
    amb.inputs[0].default_value = F.lin("#e9bfae" if W else "#bfe3ff"); amb.inputs[1].default_value = .72 if W else .82; sky.inputs[1].default_value = 1.0
    S = o["sun"]; S.data.color = F.lin("#ffcc94" if W else "#fff1d6")[:3]; S.data.energy = 4.0 if W else 4.1; S.data.angle = math.radians(2.0)
    S.rotation_euler = (math.radians(62), 0, math.radians(-58)) if W else (math.radians(46), 0, math.radians(-34))
    f = o["fill"]; f.data.energy = 60 if W else 0; f.location = (-2.5, -6, 5); f.rotation_euler = (math.radians(75), 0, math.radians(-22)); f.data.color = (1, .82, .66)


def frames(q):
    out = []
    for p in q.split(","):
        if "-" in p:
            step, off = 1, 0
            if "/" in p: p, r = p.split("/"); step, off = [int(v) for v in r.split(":")]
            a, b = [int(v) for v in p.split("-")]; out += list(range(a + off, b + 1, step))
        else: out.append(int(p))
    return out


def caption(im, t):
    import skia
    import ville3d_formes as F
    w = None
    for i, (m, a) in enumerate(MOTS):
        end = MOTS[i + 1][1] if i + 1 < len(MOTS) else 10
        for x, y in SILENCES:
            if a <= x < end: end = x + .06
        if a - 1e-3 <= t < end: w = (m, a)
    if not w: return im
    face = skia.Typeface.MakeFromFile(os.path.join(F.ROOT, "Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf"))
    s = skia.Surface(im); c = s.getCanvas(); k = clamp((t - w[1] + 1 / 60) / .10); z = .82 + .18 * (1 + 2.7 * (k - 1) ** 3 + 1.7 * (k - 1) ** 2)
    f = skia.Font(face, 92); f.setSubpixel(True); q = f.measureText(w[0]); b = skia.TextBlob(w[0], f)
    c.translate(540, 1284); c.scale(z, z); x, y = -q / 2, 30
    sh = F.pen("#000000", .55, 16); sh.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, 7)); c.drawTextBlob(b, x + 2, y + 8, sh)
    c.drawTextBlob(b, x, y, F.pen("#15131a", 1, 17)); c.drawTextBlob(b, x, y, F.pen("#ffffff")); return s


def main():
    if sys.argv[1] == "rendu":
        import bpy
        d, w, n = sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); os.makedirs(d, exist_ok=True)
        todo = [i for i in frames(sys.argv[5]) if not os.path.exists(f"{d}/{i:04d}.png")]
        if not todo: return
        o = build(); r = bpy.context.scene.render; r.resolution_x, r.resolution_y = w, w * 16 // 9; bpy.context.scene.cycles.samples = n
        import time
        for i in todo:
            t0 = time.time(); apply(o, i / FPS + 1e-4); r.filepath = f"{d}/_{i:04d}.png"; bpy.ops.render.render(write_still=True); os.rename(r.filepath, f"{d}/{i:04d}.png")
            print(f"image {i} : {time.time() - t0:.1f} s", flush=True)
    else:
        import skia
        from PIL import Image
        d, snd, out = sys.argv[2:5]
        p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", "1080x1920", "-r", str(FPS), "-i", "-", "-i", snd, "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p",
                              "-c:v", "libx264", "-preset", "slow", "-crf", "15", "-profile:v", "high", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-c:a", "aac", "-b:a", "256k", "-t", "10", "-movflags", "+faststart", out], stdin=subprocess.PIPE)
        for i in range(TOTAL):
            im = Image.open(f"{d}/{i:04d}.png").convert("RGBA")
            if im.width != 1080: im = im.resize((1080, 1920), Image.LANCZOS)
            a = np.array(im); s = caption(a, i / FPS + 1e-4); p.stdin.write(a.tobytes())
        p.stdin.close(); p.wait()


if __name__ == "__main__":
    main()
