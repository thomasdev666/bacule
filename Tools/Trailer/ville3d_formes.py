"""Formes, matières, personnages et village du sketch 3D « Dans cette ville » (Blender, module bpy). Voir ville3d.py."""
import math
import os
import random

import bpy
import numpy as np
import skia
from mathutils import Euler, Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LILITA = skia.Typeface.MakeFromFile(os.path.join(ROOT, "Assets/Bascule/Resources/Fonts/LilitaOne-Regular.ttf"))
V = Vector


def lin(h):
    h = h.lstrip("#"); o = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255
        o.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*o, 1.0)


def clamp(x, a=0.0, b=1.0): return max(a, min(b, x))
def lerp(a, b, k): return a + (b - a) * k


_M = {}


def mat(color, rough=0.42, emit=0.0, spec=0.35):
    key = (color, rough, emit, spec)
    if key in _M: return _M[key]
    m = bpy.data.materials.new(color); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = lin(color); b.inputs["Roughness"].default_value = rough
    b.inputs["Specular IOR Level"].default_value = spec
    if emit:
        b.inputs["Emission Color"].default_value = lin(color); b.inputs["Emission Strength"].default_value = emit
    _M[key] = m
    return m


def image(name, surface):
    """Surface skia -> image Blender."""
    a = surface.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType)
    im = bpy.data.images.get(name) or bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True)
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set((a[::-1].astype(np.float32) / 255).ravel()); im.update()
    return im


def tex_mat(name, im, under=None, rough=0.42, bump=0.0):
    """Matière peinte ; under : couleur visible là où l'image est transparente."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    t = m.node_tree; b = t.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = rough; b.inputs["Specular IOR Level"].default_value = 0.35
    n = t.nodes.new("ShaderNodeTexImage"); n.image = im; n.extension = "EXTEND"
    if under:
        x = t.nodes.new("ShaderNodeMix"); x.data_type = "RGBA"
        t.links.new(n.outputs["Alpha"], x.inputs["Factor"]); x.inputs["A"].default_value = lin(under)
        t.links.new(n.outputs["Color"], x.inputs["B"]); t.links.new(x.outputs["Result"], b.inputs["Base Color"])
    else:
        t.links.new(n.outputs["Color"], b.inputs["Base Color"])
    return m


def obj(name, verts, faces, m=None, smooth=True, uv=None, weighted=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], faces); me.validate(); me.update()
    if smooth: me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    if uv is not None:
        l = me.uv_layers.new(name="uv"); idx = np.zeros(len(me.loops), int); me.loops.foreach_get("vertex_index", idx)
        l.data.foreach_set("uv", np.asarray(uv, np.float32)[idx].ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if m: me.materials.append(m)
    if smooth and weighted:
        w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp = False; w.weight = 90
    return o


# ---------------------------------------------------------------- profils et volumes arrondis
K = 5


def rrect(w, d, r):
    """Rectangle arrondi centré, 4*(K+1) points."""
    r = max(0.004, min(r, w / 2 - 1e-4, d / 2 - 1e-4)); p = []
    for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for i in range(K + 1):
            a = math.radians(a0 + 90 * i / K); p.append((sx * (w / 2 - r) + r * math.cos(a), sy * (d / 2 - r) + r * math.sin(a)))
    return np.array(p)


def quads(rings, n, off=0):
    f = [[off + r * n + i, off + r * n + (i + 1) % n, off + (r + 1) * n + (i + 1) % n, off + (r + 1) * n + i] for r in range(rings - 1) for i in range(n)]
    return f + [[off + i for i in range(n)][::-1], [off + (rings - 1) * n + i for i in range(n)]]


def ends(length, rb, rt):
    """Stations (z, retrait) d'un volume dont les bouts sont arrondis."""
    s = [(rb * (1 - math.cos(a)), rb * (1 - math.sin(a))) for a in np.linspace(0, math.pi / 2, K)]
    return s + [(length - rt * (1 - math.sin(a)), rt * (1 - math.cos(a))) for a in np.linspace(0, math.pi / 2, K)][0:0] + \
        [(length - rt + rt * math.sin(a), rt * (1 - math.cos(a))) for a in np.linspace(0, math.pi / 2, K)]


def rbox(name, w, d, h, r, m, rb=None, rt=None, taper=1.0, shape=None, uv=None):
    """Boîte arrondie posée sur z = 0. taper : largeur du haut / largeur du bas. shape(k) -> (sx, sy, dx, dy)."""
    rb = r if rb is None else rb; rt = r if rt is None else rt
    st = ends(h, rb, rt)
    if shape: st = st[:K] + [(lerp(rb, h - rt, i / 8), 0) for i in range(1, 8)] + st[K:]
    vs = []
    for z, ins in st:
        k = z / h; sx, sy, dx, dy = shape(k) if shape else (lerp(1, taper, k), 1, 0, 0)
        q = rrect(w * sx - 2 * ins, d * sy - 2 * ins, max(0.01, r - ins * 0.8))
        vs += [(x + dx, y + dy, z) for x, y in q]
    vs = np.array(vs); n = 4 * (K + 1)
    u = None
    if uv: u = np.c_[(vs[:, 0] - uv[0]) / (uv[1] - uv[0]), (vs[:, 2] - uv[2]) / (uv[3] - uv[2])]
    return obj(name, vs, quads(len(st), n), m, uv=u)


class Tube:
    """Membre d'un seul tenant, à section carrée arrondie, balayé le long d'un chemin et recalculé à chaque image."""
    N = 26

    def __init__(self, name, a, b, w, d, r, m, axis, wood=False):
        self.a, self.b, self.w, self.d, self.r, self.axis = a, b, w, d, r, np.array(axis, float)
        n = 4 * (K + 1); rings = self.N + 2 * K
        uv = np.array([(i / (rings - 1), j / n) for i in range(rings) for j in range(n)]) if wood else None
        self.o = obj(name, np.zeros((rings * n, 3)) + np.random.rand(rings * n, 3), quads(rings, n), m, uv=uv)

    def set(self, path, scale=1.0):
        """path : points (n, 3), déjà échantillonnés finement."""
        seg = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]; L = seg[-1]
        lo, hi = self.a * L, self.b * L; r = self.r * scale
        t = np.linspace(0, math.pi / 2, K)
        s = np.r_[lo + r * (1 - np.cos(t)), np.linspace(lo + r, hi - r, self.N + 2)[1:-1], hi - r + r * np.sin(t)]
        ins = np.r_[r * (1 - np.sin(t)), np.zeros(self.N), r * (1 - np.cos(t))]
        P = np.stack([np.interp(s, seg, path[:, i]) for i in range(3)], 1)
        e = 0.03 * L
        T = np.stack([np.interp(s + e, seg, path[:, i]) - np.interp(s - e, seg, path[:, i]) for i in range(3)], 1)
        T /= np.linalg.norm(T, axis=1)[:, None] + 1e-9
        B = self.axis - (T @ self.axis)[:, None] * T; B /= np.linalg.norm(B, axis=1)[:, None]
        C = np.cross(T, B); out = []
        for p, b, c, i in zip(P, B, C, ins):
            q = rrect(self.w * scale - 2 * i, self.d * scale - 2 * i, max(0.01, r - i * 0.8)); out.append(p + q[:, :1] * b + q[:, 1:] * c)
        me = self.o.data; me.vertices.foreach_set("co", np.concatenate(out).astype(np.float32).ravel()); me.update()


def curve(pts, n=40):
    """Chemin lisse (Catmull-Rom) passant par les points."""
    p = [np.array(q, float) for q in pts]; p = [2 * p[0] - p[1]] + p + [2 * p[-1] - p[-2]]; out = []
    m = max(3, n // (len(p) - 3))
    for i in range(1, len(p) - 2):
        for t in np.linspace(0, 1, m, endpoint=i == len(p) - 3):
            a, b, c, d = p[i - 1:i + 3]
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)


def bent(a, k, b, r=0.5):
    a, k, b = (np.array(x, float) for x in (a, k, b)); p, q = a + (k - a) * r, b + (k - b) * r
    t = np.linspace(0, 1, 14)[:, None]
    return np.concatenate([a + (p - a) * np.linspace(0, 1, 10, endpoint=False)[:, None], (1 - t) ** 2 * p + 2 * t * (1 - t) * k + t * t * q, (q + (b - q) * np.linspace(0, 1, 11)[1:, None])])


def ik(a, b, l, side):
    """Articulation du milieu, os égaux l, pliée du côté `side`."""
    a, b, side = (np.array(x, float) for x in (a, b, side)); d = b - a; L = np.linalg.norm(d); u = d / L
    h = math.sqrt(max(0.0, l * l - min(L / 2, l) ** 2)); s = side - (side @ u) * u
    return (a + b) / 2 + s / (np.linalg.norm(s) + 1e-9) * h


def join(objs, name):
    """Fusionne des objets fixes (décor) en un seul."""
    dg = bpy.context.evaluated_depsgraph_get(); vs, fs, ms, sm, mi, uv = [], [], [], [], [], []
    for o in objs:
        me = o.data; off = len(vs); l = np.zeros(2 * len(me.loops), np.float32)
        if me.uv_layers: me.uv_layers[0].data.foreach_get("uv", l)
        uv.append(l); W = o.matrix_basis if o.parent is None else o.matrix_world
        vs += [W @ v.co for v in me.vertices]
        for p in me.polygons:
            fs.append([off + i for i in p.vertices]); m = me.materials[p.material_index] if me.materials else None
            if m not in ms: ms.append(m)
            mi.append(ms.index(m)); sm.append(p.use_smooth)
    for o in objs: bpy.data.objects.remove(o)
    r = obj(name, vs, fs, None, weighted=False)
    for m in ms: r.data.materials.append(m)
    uv = np.concatenate(uv)
    if uv.any() and len(uv) == 2 * len(r.data.loops): r.data.uv_layers.new(name="uv").data.foreach_set("uv", uv)
    r.data.polygons.foreach_set("material_index", mi); r.data.polygons.foreach_set("use_smooth", sm); r.data.update()
    w = r.modifiers.new("n", "WEIGHTED_NORMAL"); w.weight = 90
    return r


def place(o, x=0, y=0, z=0, rx=0, ry=0, rz=0, s=1):
    s = (s, s, s) if isinstance(s, (int, float)) else s
    o.matrix_basis = Matrix.Translation((x, y, z)) @ Euler((math.radians(rx), math.radians(ry), math.radians(rz))).to_matrix().to_4x4() @ Matrix.Diagonal((*s, 1))
    return o


def cube(w, d, h, m, x=0, y=0, z=0, r=0.03, rz=0, ry=0, rx=0):
    return place(rbox("c", w, d, h, r, m), x, y, z, rx, ry, rz)


def ball(name, r, m, seg=20):
    vs, fs = [], []
    for i in range(seg // 2 + 1):
        a = math.pi * i / (seg // 2)
        for j in range(seg): b = 2 * math.pi * j / seg; vs.append((r * math.sin(a) * math.cos(b), r * math.sin(a) * math.sin(b), -r * math.cos(a)))
    return obj(name, vs, quads(seg // 2 + 1, seg), m, weighted=False)


# ---------------------------------------------------------------- peinture des visages et des tenues
def pen(h, a=1.0, w=0.0):
    p = skia.Paint(AntiAlias=True, Color=skia.Color(*[int(h[i:i + 2], 16) for i in (1, 3, 5)], int(255 * a)))
    if w: p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(w); p.setStrokeCap(skia.Paint.kRound_Cap); p.setStrokeJoin(skia.Paint.kRound_Join)
    return p


def path(*c):
    p = skia.Path()
    for q in c: {"M": p.moveTo, "L": p.lineTo, "Q": p.quadTo, "C": p.cubicTo, "Z": p.close}[q[0]](*q[1:])
    return p


FW, FH = 1.44, 1.30      # zone du visage couverte par la peinture


def paint_face(who, f):
    s = skia.Surface(720, 650); c = s.getCanvas(); c.clear(0)
    k = 720 / FW / 100; c.translate(360, 325); c.scale(k, k)        # unité = 1/100 du monde, y vers le bas
    boy = who not in ("lea", "amie"); dark = "#17141c"; brow = f.get("browCol", "#4d2f1c" if boy else "#b97f22")
    bl = f.get("blush", 0.0)
    for x in (-1, 1):
        if bl: c.drawOval(skia.Rect.MakeLTRB(x * 41 - 12, 10, x * 41 + 12, 25), pen("#f0564e", 0.55 * bl))
        elif not boy: c.drawOval(skia.Rect.MakeLTRB(x * 41 - 9, 12, x * 41 + 9, 22), pen("#f58a8a", 0.38))
    if who == "basile":
        for x, y in ((-33, 14), (-27, 18), (-38, 19), (33, 14), (27, 18), (38, 19)): c.drawCircle(x, y, 1.0, pen("#b8764e", 0.75))
    lx, ly = f.get("look", (0, 0))
    for i, x in enumerate((-27, 27)):
        mode = f.get("eyes", "oval")
        if f.get("wink") == i: mode = "joie"
        c.save(); c.translate(x, 0); sg = 1 if x < 0 else -1
        if mode == "joie": c.drawPath(path(("M", -9, 4), ("L", 0, -7), ("L", 9, 4)), pen(dark, 1, 4.4))
        elif mode == "serre": c.drawPath(path(("M", -9 * sg, -9), ("L", 8 * sg, 0), ("L", -9 * sg, 9)), pen(dark, 1, 4.6))
        elif mode == "clos": c.drawPath(path(("M", -9, 0), ("Q", 0, 5, 9, 0)), pen(dark, 1, 4))
        else:
            c.save()
            top, low = f.get("top", 0), f.get("low", 0); sl = f.get("slant", 0) * sg
            if mode == "grand":        # panique : blanc de l'oeil visible
                c.drawOval(skia.Rect.MakeLTRB(-13.5, -16.5, 13.5, 16.5), pen(dark)); c.drawOval(skia.Rect.MakeLTRB(-11.7, -14.7, 11.7, 14.7), pen("#ffffff"))
                c.drawCircle(lx, ly, f.get("pr", 5.4), pen(dark)); c.drawCircle(lx - 1.8, ly - 2, 1.8, pen("#ffffff"))
            else:
                if top or low: c.clipPath(path(("M", -16, -13 + 26 * top - 5 * sl * -1 * -1), ("L", 16, -13 + 26 * top + 5 * sl), ("L", 16, 14 - 26 * low), ("L", -16, 14 - 26 * low), ("Z",)), skia.ClipOp.kIntersect, True)
                c.drawOval(skia.Rect.MakeLTRB(-8.2 + lx * .5, -12.6 + ly * .4, 8.2 + lx * .5, 12.6 + ly * .4), pen(dark))
                c.drawOval(skia.Rect.MakeLTRB(-4.6 + lx, -8.8 + ly, 2.4 + lx, -0.8 + ly), pen("#ffffff")); c.drawCircle(3.4 + lx, 4.6 + ly, 1.6, pen("#ffffff", .9))
            c.restore()
            if top and mode != "grand": c.drawPath(path(("M", -11, -13 + 26 * top - 3.4 * sl), ("L", 11, -13 + 26 * top + 3.4 * sl)), pen(dark, 1, 3.4))
            if not boy: c.drawPath(path(("M", -8 * sg, -7), ("L", -14 * sg, -12)), pen(dark, 1, 2.8)); c.drawPath(path(("M", -9 * sg, -2), ("L", -15 * sg, -5)), pen(dark, 1, 2.6))
        c.restore()
        a = f.get("brow", 0); up = f.get("browUp", 0) + (f.get("browAsym", 0) if i else 0)
        y = -24 - up
        c.drawPath(path(("M", x + 11 * sg, y + 6.5 * a), ("Q", x, y - 2.5, x - 12 * sg, y - 3.5 * a + 1)), pen(brow, 1, 7.4 if boy else 5))
    mo = f.get("mouth", "sourire"); j = f.get("j", 0)
    c.translate(0, 31)
    if mo == "plate": c.drawPath(path(("M", -10, 0), ("L", 10, 0)), pen(dark, 1, 3.6)); c.drawPath(path(("M", -4, 7.5), ("L", 4, 7.5)), pen("#b8764e", .7, 2.2))
    elif mo in ("coin", "coin2"):
        if mo == "coin2": c.scale(-1, 1)
        c.drawPath(path(("M", -10, 0), ("Q", 4, 7, 13, -5)), pen(dark, 1, 3.8)); c.drawPath(path(("M", 11, -8.5), ("Q", 15, -6, 15, -2)), pen(dark, 1, 2.8))
    elif mo == "sourire":
        m = path(("M", -12, -4), ("L", 12, -4), ("C", 12, 14, -12, 14, -12, -4), ("Z",)); c.drawPath(m, pen(dark, 1, 4)); c.drawPath(m, pen("#7c1420"))
        c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True); c.drawOval(skia.Rect.MakeLTRB(-9, 3, 9, 16), pen("#f0564e")); c.drawRect(skia.Rect.MakeLTRB(-14, -6, 14, -.6), pen("#ffffff")); c.restore()
    elif mo == "oh": c.drawOval(skia.Rect.MakeLTRB(-6, -5, 6, 9), pen(dark, 1, 4)); c.drawOval(skia.Rect.MakeLTRB(-6, -5, 6, 9), pen("#d8323c"))
    elif mo == "cri":
        m = path(("M", -15, -9), ("Q", 0, -14, 15, -9), ("C", 20, 26, -20, 26, -15, -9), ("Z",)); c.drawPath(m, pen(dark, 1, 4.6)); c.drawPath(m, pen("#7c1420"))
        c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True); c.drawOval(skia.Rect.MakeLTRB(-11, 6, 11, 26), pen("#f0564e")); c.drawRect(skia.Rect.MakeLTRB(-20, -14, 20, -6.5), pen("#ffffff")); c.restore()
    elif mo == "fige":
        w = 21 + j; m = path(("M", -w, -8), ("Q", 0, -3, w, -8), ("Q", w - 3, 10, 0, 11), ("Q", -w + 3, 10, -w, -8), ("Z",)); c.drawPath(m, pen(dark, 1, 4.4)); c.drawPath(m, pen("#ffffff"))
        c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True)
        for q in (-14, -7, 0, 7, 14): c.drawLine(q, -14, q, 14, pen(dark, 1, 1.5))
        c.restore()
    elif mo == "ouf": c.drawOval(skia.Rect.MakeLTRB(-4.5, -3, 4.5, 5), pen(dark, 1, 4)); c.drawOval(skia.Rect.MakeLTRB(-4.5, -3, 4.5, 5), pen("#7c1420"))
    elif mo == "vague": c.drawPath(path(("M", -13, 2), ("Q", -8, -5, -3, 0), ("Q", 2, 5, 6, 0), ("Q", 9, -4, 13, 1)), pen(dark, 1, 3.8))
    else:
        w = 19 + j; m = path(("M", -w, -7), ("Q", 0, -11, w, -7), ("Q", w + 4, 2, w, 9), ("Q", 0, 5, -w, 9), ("Q", -w - 4, 2, -w, -7), ("Z",))
        c.drawPath(m, pen(dark, 1, 4.6)); c.drawPath(m, pen("#ffffff")); c.save(); c.clipPath(m, skia.ClipOp.kIntersect, True)
        for q in (-13, -6.5, 0, 6.5, 13): c.drawLine(q, -14, q, 14, pen(dark, 1, 1.7))
        c.drawPath(path(("M", -26, 1), ("Q", 0, -3, 26, 1)), pen(dark, 1, 2)); c.restore()
    return s


def paint_torso(who):
    s = skia.Surface(1024, 1024); c = s.getCanvas(); c.scale(5.12, 5.12)        # 200 x 200, y vers le bas ; largeur = 2 unités
    if who == "basile":
        c.clear(skia.ColorWHITE); c.drawPaint(pen("#e02f33"))
        def cut(e, col):
            c.drawPath(path(("M", 100 - 30 - e, -5), ("Q", 100 - 27 - e, 38 + e, 100, 40 + e), ("Q", 100 + 27 + e, 38 + e, 130 + e, -5), ("Z",)), pen(col))
            for q in (-1, 1): c.drawPath(path(("M", 100 + q * (62 - e), -5), ("Q", 100 + q * (62 - e), 52 + e, 100 + q * 112, 74 + e), ("L", 100 + q * 112, -5), ("Z",)), pen(col))
        cut(9, "#ffffff"); cut(0, "#f2c49c")
        c.drawCircle(100, 100, 35, pen("#ffffff")); f = skia.Font(LILITA, 58); w = f.measureText("B"); c.drawTextBlob(skia.TextBlob("B", f), 100 - w / 2, 120.5, pen("#e02f33"))
    else:
        c.drawPaint(pen("#f58fb2")); h = path(("M", 0, 34), ("C", -58, -6, -34, -46, 0, -18), ("C", 34, -46, 58, -6, 0, 34), ("Z",))
        c.translate(100, 96); c.drawPath(h, pen("#ffffff")); c.scale(.64, .64); c.translate(0, -1); c.drawPath(h, pen("#ef4f86"))
    return s


def paint_block(v, w, h, body, ink):
    W = 640; H = int(W * h / w); s = skia.Surface(W, H); c = s.getCanvas()
    def mx(a, b, k): p = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; q = [int(b[i:i + 2], 16) for i in (1, 3, 5)]; return "#%02x%02x%02x" % tuple(int(x + (y - x) * k) for x, y in zip(p, q))
    c.drawPaint(pen(body)); r = skia.Rect.MakeLTRB(70, 70, W - 70, H - 70)
    c.drawRoundRect(r, 60, 60, pen(mx(body, "#ffffff", .20)))
    c.drawRoundRect(r, 60, 60, pen(mx(body, "#201030", .22), 1, 13))
    z = H * .60; f = skia.Font(LILITA, z); t = str(v); q = f.measureText(t); b = skia.TextBlob(t, f)
    if v != 2: c.drawTextBlob(b, W / 2 - q / 2, H / 2 + z * .35, pen(mx(body, "#140c20", .72), 1, z * .13))
    c.drawTextBlob(b, W / 2 - q / 2, H / 2 + z * .35, pen(ink)); return s


# ---------------------------------------------------------------- accessoires
def block(v, w, h, d, body, ink):
    """Bloc en plastique : le chiffre est peint devant et derrière."""
    im = image(f"bloc{v}", paint_block(v, w, h, body, ink)); m = tex_mat(f"bloc{v}", im, rough=.32)
    o = rbox(f"bloc{v}", w, d, h, .13 * w ** .5, mat(body, .32), uv=(-w / 2, w / 2, 0, h)); o.data.materials.append(m)
    for p in o.data.polygons:
        if abs(p.normal.y) > .97: p.material_index = 1
    return o


def shoe(name, base):
    W, L = mat("#ffffff", .5), mat(base, .45); ps = []
    ps.append(place(rbox("s", 1.02, 1.62, .27, .30, W, rb=.05, rt=.06), 0, -.22, 0))
    ps.append(place(rbox("s", 1.045, 1.645, .06, .31, L, rb=.02, rt=.02), 0, -.22, .10))
    def up(k): return (lerp(1, .90, k), lerp(1.0, .60, clamp(k * 1.25) ** .8), 0, lerp(0, .27, clamp(k * 1.25) ** .8))
    ps.append(place(rbox("s", .95, 1.50, .78, .32, L, rb=.02, rt=.10, shape=up), 0, -.22, .22))
    def toe(k): return (lerp(1, .74, k ** 1.6), lerp(1, .70, k ** 1.4), 0, lerp(0, .06, k))
    ps.append(place(rbox("s", .97, .62, .36, .30, W, rb=.02, rt=.15, shape=toe), 0, -.70, .22))
    ps.append(place(rbox("s", .92, .96, .13, .30, W, rb=.05, rt=.05), 0, .05, .93))
    for i in range(3): ps.append(place(rbox("l", .56, .10, .07, .035, W), 0, -.43 + i * .155, .60 + i * .125, 40, 0, 0))
    for q in (-1, 1): ps.append(place(rbox("l", .03, .62, .09, .012, W), q * .468, -.02, .42, -24, 0, 0))
    return join(ps, name)


HC = (0, 0, .62)


def on_head(az, el, off=0.0, a=.70, b=.66, cz=.62):
    """Point à la surface du crâne (az 0 = face, el 90 = sommet)."""
    A, E = math.radians(az), math.radians(el); d = np.array([math.cos(E) * math.sin(A), -math.cos(E) * math.cos(A), math.sin(E)]); p = 4.0
    r = (abs(d[0] / a) ** p + abs(d[1] / b) ** p + abs(d[2] / cz) ** p) ** (-1 / p); return np.array(HC) + d * (r + off)


def lock(pts, w, t, tip=.12, belly=.45):
    """Mèche : chemin lisse, section en toit, pointe effilée."""
    P = curve(pts, 16); n = len(P); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; vs = []
    for i in range(n):
        k = i / (n - 1); out = P[i] - np.array(HC); out[2] *= .8; out -= (out @ T[i]) * T[i]; out /= np.linalg.norm(out) + 1e-9
        s = np.cross(T[i], out); q = (math.sin(math.pi * min(1, k / belly) / 2) * .45 + .55) if k < belly else lerp(1, tip, ((k - belly) / (1 - belly)) ** 1.7)
        for x, z in ((-1, 0), (-.62, .72), (0, 1.0), (.62, .72), (1, 0), (0, -.45)): vs.append(P[i] + s * x * w * q / 2 + out * z * t * (q * .7 + .3 * min(1, q * 3)))
    return vs, quads(n, 6)


def hair(who):
    R = random.Random(4); ps = []; boy = who == "basile"
    cols = ["#5a3522", "#663e28", "#4f2d1c"] if boy else ["#f3c545", "#f7d15c", "#eab936"]
    def add(p, w, t, **k):
        v, f = lock(p, w, t, **k); ps.append(obj("m", v, f, mat(R.choice(cols), .5), weighted=False))
    # Calotte : le crâne, un peu plus grand, coupé au-dessus du visage
    vs, n, rows = [], 48, 12
    for r in range(rows):
        for j in range(n):
            az = -180 + 360 * j / n; f = abs(az)
            low = (34 if f < 50 else lerp(34, -6, clamp((f - 50) / 26)) if f < 76 else lerp(-6, -34, clamp((f - 76) / 40)))
            vs.append(on_head(az, lerp(low, 89, (r / (rows - 1)) ** .8), .085 if boy else .085))
    fs = [[r * n + j, r * n + (j + 1) % n, (r + 1) * n + (j + 1) % n, (r + 1) * n + j] for r in range(rows - 1) for j in range(n)] + [[(rows - 1) * n + j for j in range(n)]]
    ps.append(obj("m", vs, fs, mat(cols[2], .55), weighted=False))
    if boy:
        # Côtés et arrière, du sommet vers le bas
        for i in range(30):
            az = 62 + i * (236 / 29); e = lerp(-2, -36, clamp((min(az, 360 - az) - 62) / 50)) + R.uniform(-5, 4)
            add([on_head(az + R.uniform(-6, 6), 74, .06), on_head(az, 45, .15), on_head(az + 3, 14, .13), on_head(az + R.uniform(-3, 5), e, .05)], .34, .12)
        # Dessus balayé vers le côté, depuis une raie à droite de l'image
        for row in range(5):
            for i in range(6):
                a1 = -84 + i * 25 + R.uniform(-4, 4); e1 = 40 + row * 8 + R.uniform(-3, 3)
                add([on_head(52 + row * 12, 52 + row * 7, .05), on_head(lerp(52, a1, .45), 66 + row * 3, .20 + .03 * R.random()), on_head(lerp(52, a1, .8), lerp(66, e1, .55), .20), on_head(a1, e1, .10)], .33, .13)
        # Frange en mèches épaisses
        for a0, a1, e1, w in ((50, 26, 33, .30), (46, 8, 30, .34), (42, -10, 31, .36), (36, -27, 28, .36), (28, -44, 25, .36), (18, -60, 16, .34), (54, 44, 28, .26), (60, 60, 14, .24)):
            add([on_head(a0, 72, .08), on_head(lerp(a0, a1, .4), 62, .26), on_head(lerp(a0, a1, .8), 46, .22), on_head(a1, e1, .07)], w, .15, tip=.16, belly=.5)
    else:
        def side(az, k):    # longue mèche qui descend et s'évase
            A = math.radians(az); f = lerp(1, 1.36, k); return np.array([math.sin(A) * .80 * f, -math.cos(A) * .70 * f, lerp(.45, -.42, k)])
        for lay in range(2):
            for i in range(27):
                az = 56 + i * (248 / 26) + R.uniform(-3, 3); part = 16 if az < 180 else 8
                add([on_head(part + (az - 180) * .10, 86, .07), on_head(az, 52, .16 + .05 * lay), side(az, .1) * (1 + .04 * lay), side(az, .62), side(az + R.uniform(-3, 3), 1.0 - .12 * lay + R.uniform(-.05, .05)) * np.array([1.10, 1.10, 1])], .47, .15, tip=.42, belly=.65)
        for a0, a1, e1, w in ((10, -4, 36, .26), (10, -20, 32, .34), (8, -36, 26, .36), (6, -52, 12, .36), (4, -64, -8, .34), (16, 24, 34, .28), (18, 40, 27, .34), (20, 54, 12, .34), (22, 65, -8, .32)):
            add([on_head(a0, 84, .07), on_head(lerp(a0, a1, .45), 64, .22), on_head(lerp(a0, a1, .8), 48, .19), on_head(a1, e1, .09)], w, .14, tip=.2, belly=.55)
    return join(ps, "cheveux_" + who)


def bow():
    p, d = mat("#f2699c", .4), mat("#e04f86", .4); ps = []
    for q in (-1, 1):
        def sh(k): return (lerp(.30, 1.0, k ** .7), lerp(.5, 1.0, k), 0, 0)
        ps.append(place(rbox("n", .50, .26, .50, .10, p, shape=sh, rb=.03, rt=.10), q * .05, 0, 0, 0, q * 78, 0))
    ps.append(place(rbox("n", .22, .32, .26, .09, d), 0, 0, -.13)); return join(ps, "noeud")


def drop_mesh():
    vs, n = [], 16
    for i in range(12):
        k = i / 11; r = .5 * math.sin(math.pi * k ** .62) ** 1.0 * (1 - k * .25) if 0 < k < 1 else .001
        vs += [(r * math.cos(6.2832 * j / n), r * math.sin(6.2832 * j / n), -.5 + 1.35 * k) for j in range(n)]
    m = mat("#7fd2fb", .08, .12, .8); o = obj("goutte", vs, quads(12, n), m, weighted=False); o.visible_shadow = False; return o


# ---------------------------------------------------------------- personnage
BEAM = 3.1
BL = {2: (.72, .72, .72, "#f3c593", "#5a3517", -1.30), 4: (.92, .92, .92, "#ef6f5b", "#ffffff", -2.40), 8: (1.16, 1.16, 1.0, "#a82f49", "#ffffff", -1.30),
      16: (1.46, 1.46, 1.05, "#7f56d0", "#ffffff", 2.13), 32: (2.0, 1.62, 1.15, "#3fa2ee", "#ffffff", .34)}


class Perso:
    def __init__(self, who):
        self.who = who; boy = self.boy = who == "basile"
        skin = self.skin = "#f2c49c" if boy else "#fad3b3"; S = mat(skin, .5); self.rigid = {}
        X, Y = (1, 0, 0), (0, 1, 0); T = lambda *a: Tube(who + a[0], *a[1:])
        self.legs, self.arms = [], []
        for q in (-1, 1):
            if boy:
                b, w = mat("#2466d1", .5), mat("#ffffff", .55)
                self.legs.append([T("jambe", .30, .98, .86, .86, .16, S, X), T("short", 0, .46, .98, .98, .16, b, X), T("liseré", .425, .475, 1.005, 1.005, .03, w, X),
                                  T("chaussette", .73, .99, .90, .90, .05, w, X), T("rayure", .775, .80, .92, .92, .01, b, X), T("rayure", .82, .845, .92, .92, .01, b, X)])
                self.arms.append([T("bras", 0, 1, .88, .88, .17, S, Y), T("poignet", .70, .79, .95, .95, .05, mat("#e02f33", .5), Y)])
            else:
                j = mat("#4a65a6", .55); p, l = mat("#f58fb2", .55), mat("#fbb9cf", .55)
                self.legs.append([T("jambe", 0, .97, .99, .99, .16, j, X), T("revers", .86, .965, 1.05, 1.05, .05, mat("#6f8ac6", .55), X)])
                self.arms.append([T("main", .66, 1, .86, .86, .17, S, Y), T("manche", 0, .76, .97, .97, .16, p, Y), T("poignet", .68, .775, 1.03, 1.03, .06, l, Y)])
        R = self.rigid
        R["torse"] = rbox(who + "torse", 2.0, 1.02, 2.0, .15, tex_mat(who + "t", image(who + "t", paint_torso(who)), rough=.5), rt=.13, taper=1.0 if boy else .98, uv=(-1, 1, 0, 2))
        R["hanches"] = rbox(who + "h", 2.03, 1.05, .56, .15, mat("#2466d1" if boy else "#4a65a6", .5))
        if boy:
            R["ceinture"] = rbox("ce", 2.09, 1.11, .27, .16, mat("#6b3f20", .45), rb=.05, rt=.05)
            R["boucle"] = join([place(rbox("bo", .52, .10, .40, .07, mat("#f5bf36", .25, 0, .7)), 0, 0, 0), place(rbox("bo", .24, .08, .18, .03, mat("#6b3f20", .45)), 0, -.03, .11)], "boucle")
        else:
            R["ourlet"] = rbox("ou", 2.09, 1.11, .25, .16, mat("#fbb9cf", .55), rb=.08, rt=.08)
            R["col"] = join([place(rbox("co", .60, .14, .30, .06, mat("#ffffff", .5)), q * .25, -.47, -.17, -14, q * -24, 0) for q in (-1, 1)] + [place(rbox("co", 1.0, .9, .16, .2, mat("#ffffff", .5)), 0, 0, -.06)], "col")
        R["cou"] = rbox("cou", .62, .60, .4, .2, S)
        self.face_mat = tex_mat(who + "visage", image(who + "visage", paint_face(who, {})), under=skin, rough=.5)
        h = rbox(who + "tete", 1.40, 1.32, 1.24, .46, S, rb=.40, rt=.22, uv=(-FW / 2, FW / 2, .62 - FH / 2, .62 + FH / 2)); h.data.materials.append(self.face_mat)
        for p in h.data.polygons:
            if p.normal.y < -.18: p.material_index = 1
        R["tete"] = h; R["cheveux"] = hair(who)
        if boy: R["oreilles"] = join([place(rbox("or", .16, .28, .36, .07, S), q * .715, .05, .40) for q in (-1, 1)], "oreilles")
        else: R["noeud"] = bow()
        self.shoes = [shoe(who + "basket", "#2b6fdb" if boy else "#ef6d9d") for _ in (0, 1)]
        self.beam = Tube(who + "poutre", 0, 1, .50, .40, .09, tex_mat("bois", image("bois", wood()), rough=.55), Y, wood=True)
        self.pegs = [rbox("cl", .16, .58, .16, .05, mat("#5c3c22", .5)) for _ in (0, 1)]
        self.blocks = {v: block(v, w, h, d, b, i) for v, (w, h, d, b, i, _) in BL.items()}
        self.drops = [drop_mesh() for _ in range(4)]
        self.key = None

    def pose(self, p):
        """p : root (x, y), yaw, hip, beam (hauteur), tilt, bend, lean, face, head (pitch, yaw, roll), feet, blocks, drops, squash."""
        M = Matrix.Translation((p["root"][0], p["root"][1], p.get("up", 0))) @ Matrix.Rotation(math.radians(p.get("yaw", 0)), 4, "Z") @ Matrix.Rotation(math.radians(p.get("pitch", 0)), 4, "X"); self.M = M
        Mn = np.array(M); W = lambda q: np.asarray(q, float) @ Mn[:3, :3].T + Mn[:3, 3]
        def put(o, x, y, z, rx=0, ry=0, rz=0, s=1): place(o, x, y, z, rx, ry, rz, s); o.matrix_basis = M @ o.matrix_basis
        hip, lean = p["hip"], p.get("lean", 0); feet = p.get("feet", ((-.62, 0), (.62, 0)))
        bz = lambda x: p["beam"] - p["bend"] * abs(x / BEAM) ** 2.0 + math.tan(math.radians(p["tilt"])) * x + p.get("buzz", 0) * abs(x / BEAM) ** 3 * (1 if x > 0 else -1)
        sl = lambda x: math.degrees(math.atan2(bz(x + .05) - bz(x - .05), .1))
        for i, q in enumerate((-1, 1)):
            fx, fy = feet[i]; a, b = (q * .50 + lean * .2, 0, hip + .02), (fx, fy + .06, .80 + p.get("lift", (0, 0))[i])
            path_ = W(bent(a, ik(a, b, .60, (q * (1.7 if self.boy else .8), -1, 0)), b, .70))
            for t in self.legs[i]: t.set(path_)
            put(self.shoes[i], fx, fy, p.get("lift", (0, 0))[i], p.get("toe", (0, 0))[i], 0, q * 13)
        R = self.rigid; top = hip + 2.0
        ry = math.degrees(math.atan2(lean, 2.0)); sq = p.get("squash", 0)
        put(R["hanches"], lean * .15, 0, hip - .18); put(R["torse"], lean * .1, 0, hip, 0, ry, 0, (1 + .05 * sq, 1 + .05 * sq, 1 - .06 * sq)); top -= .12 * sq
        if self.boy: put(R["ceinture"], lean * .15, 0, hip + .13); put(R["boucle"], lean * .15, -.535, hip + .07)
        else: put(R["ourlet"], lean * .15, 0, hip + .06); put(R["col"], lean, 0, top - .02, 0, ry)
        put(R["cou"], lean, 0, top - .16)
        hp, hy, hr = p.get("head", (0, 0, 0)); H = (lean * 1.06, -.02, top + .015)
        for n in ("tete", "cheveux", "oreilles"):
            if n in R: put(R[n], *H, hp, hr, hy, (1 + .04 * sq, 1 + .04 * sq, 1 - .06 * sq))
        if "noeud" in R:
            put(R["noeud"], 0, 0, 0); HM = M @ Matrix.Translation(H) @ Euler([math.radians(v) for v in (hp, hr, hy)]).to_matrix().to_4x4()
            R["noeud"].matrix_basis = HM @ Matrix.Translation((.26, -.40, 1.52 + p.get("noeud", 0))) @ Matrix.Rotation(math.radians(14), 4, "Y") @ Matrix.Rotation(math.radians(-22), 4, "X")
        self.headM = M @ Matrix.Translation(H) @ Euler([math.radians(v) for v in (hp, hr, hy)]).to_matrix().to_4x4()
        for i, q in enumerate((-1, 1)):
            a = (q * 1.33 + lean * .95, 0, top - .42); b = (q * 1.52, 0, bz(q * 1.52) + .10); hd = p.get("hands"); b = hd[i] if hd and hd[i] else b
            L = max(1.0 if hd else 1.20, np.linalg.norm(np.subtract(b, a)) / 1.985)
            path_ = W(bent(a, ik(a, b, L, (q, .25, -.2)), b, .60))
            for t in self.arms[i]: t.set(path_)
            self.__dict__.setdefault("bras", [None, None])[i] = np.asarray(path_)
        bw = p.get("beamW")      # poutre libre : deux bouts dans le monde
        self.beam.set(np.linspace(bw[0], bw[1], 40) if bw else W([(x, 0, bz(x) + .16) for x in np.linspace(-BEAM, BEAM, 40)]))
        if bw:
            for o in self.pegs: o.hide_render = True
        for o, x in zip(self.pegs, (-BEAM + .16, BEAM - .16)): put(o, x, 0, bz(x) + .08, 0, -sl(x))
        on = p.get("blocks", {})
        for v, o in self.blocks.items():
            fr = p.get("free", {}).get(v); o.hide_render = v not in on and not fr
            if fr: free(o, BL[v][2], *fr)
            if v not in on: continue
            lift, s = on[v]; x = BL[v][5] + p.get("slide", 0); r = sl(x) if lift < .05 else 0; z = bz(x) + .345; A = math.radians(sl(BL[8][5]))
            if v == 2: x, z, r = x - 1.16 * math.sin(A), z + 1.16 * math.cos(A), sl(BL[8][5]) if lift < .05 else 0
            put(o, x, 0, z + lift, 0, -r, p.get("spin", {}).get(v, 0), (1 + .22 * s, 1 + .22 * s, 1 - .22 * s))
        d = p.get("drops", [])
        for i, o in enumerate(self.drops):
            o.hide_render = i >= len(d) or d[i][3] <= .01
            if not o.hide_render: x, y, z, s, rot = d[i]; o.matrix_basis = self.headM @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rot), 4, "Y") @ Matrix.Scale(s, 4)
        k = repr(p["face"])
        if k != self.key:      # une image neuve par expression : Cycles garde les anciennes en mémoire
            self.key = k; F_ = self.__dict__.setdefault("faces", {})
            if k not in F_: F_[k] = image(f"{self.who}visage{len(F_)}", paint_face(self.who, p["face"]))
            self.face_mat.node_tree.nodes["Image Texture"].image = F_[k]


def free(o, h, x, y, z, ry, rz):
    """Bloc en vol, tourné autour de son centre."""
    o.matrix_basis = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(ry), 4, "Y") @ Matrix.Translation((0, 0, -h / 2))


def wood():
    s = skia.Surface(2048, 256); c = s.getCanvas(); c.drawPaint(pen("#c4854a")); R = random.Random(2)
    for i in range(90):
        y = R.uniform(0, 256); a = R.uniform(-100, 1900); l = R.uniform(200, 900)
        c.drawPath(path(("M", a, y), ("C", a + l * .3, y + R.uniform(-9, 9), a + l * .7, y + R.uniform(-9, 9), a + l, y)), pen(R.choice(["#a9693a", "#d99f63", "#b67843", "#9a5c31"]), R.uniform(.35, .8), R.uniform(2, 6)))
    for i in range(7):
        x, y = R.uniform(150, 1900), R.uniform(30, 226)
        for r in (15, 9, 4): c.drawOval(skia.Rect.MakeLTRB(x - r * 2.2, y - r, x + r * 2.2, y + r), pen("#8a5029", .8, 3))
    return s


# ---------------------------------------------------------------- village
def leaves(name, blobs, n, cols, size, seed=1):
    """Feuillage en petites feuilles pliées, posées sur des boules."""
    R = np.random.default_rng(seed); vs, fs, mi = [], [], []
    area = np.array([b[3] ** 2 for b in blobs]); area = area / area.sum()
    for i in range(n):
        b = blobs[R.choice(len(blobs), p=area)]; d = R.normal(size=3); d /= np.linalg.norm(d)
        if d[2] < -.55: d[2] *= -1
        c = np.array(b[:3]) + d * b[3] * R.uniform(.86, 1.05)
        if any(np.linalg.norm(c - np.array(q[:3])) < q[3] * .80 for q in blobs): continue
        t = np.cross(d, R.normal(size=3)); t /= np.linalg.norm(t); u = np.cross(d, t); nn = d * R.uniform(.1, .55) + t * .6; s = size * R.uniform(.7, 1.25); o = len(vs)
        vs += [c - t * s, c + u * s * .62 + d * s * .10, c + nn * s * 1.3, c - u * s * .62 + d * s * .10, c + d * s * .30]
        fs += [[o, o + 1, o + 4], [o + 1, o + 2, o + 4], [o + 2, o + 3, o + 4], [o + 3, o, o + 4]]
        k = int(clamp((d[2] + .4) / 1.4 + R.uniform(-.25, .25)) * (len(cols) - .01)); mi += [k] * 4
    core = [ball("n", q[3] * .90, mat(cols[0], .7), 14) for q in blobs]
    for o, q in zip(core, blobs): place(o, *q[:3])
    l = obj(name, vs, fs, None, smooth=False)
    for h in cols: l.data.materials.append(mat(h, .6))
    l.data.polygons.foreach_set("material_index", mi)
    return join(core + [l], name)


def copy(o, x, y, z=0, rz=0, s=1):
    c = o.copy(); bpy.context.scene.collection.objects.link(c); return place(c, x, y, z, 0, 0, rz, s)


GREEN = ["#2f8f2e", "#46ab35", "#66c53f", "#8bdc52"]
PINK = ["#b85ba6", "#d077bd", "#e592d0", "#f4b3e0"]


def tree(name, cols, seed):
    R = random.Random(seed); b = [(0, 0, 5.4, 1.75), (-1.35, .1, 4.5, 1.35), (1.4, -.1, 4.6, 1.4), (.3, -.9, 4.3, 1.3), (-.4, .4, 6.4, 1.2), (.9, .2, 5.9, 1.2)]
    t = [cube(.62, .62, 3.9, mat("#8a5a36", .7), r=.18)] + [cube(.26, .26, 1.5, mat("#8a5a36", .7), q * .2, 0, 2.4, r=.08, ry=q * 42) for q in (-1, 1)]
    return join(t + [leaves("f", b, 2300, cols, .30, seed)], name)


def house(wall, roof, seed=0, shutters="#3f9e8f"):
    """Maison à colombages : murs crème, poutres brunes, toit de tuiles."""
    R = random.Random(seed); A = lambda *a, **k: ps.append(cube(*a, **k)); ps = []
    W, WOOD, WH = mat(wall, .7), mat("#8b552e", .6), mat("#ffffff", .5); w, d, h = 6.4, 5.0, 3.4; f = -d / 2
    A(w, d, h, W, r=.05); A(w + .2, d + .2, .35, mat("#b9aa98", .8), r=.06)
    for x in (-w / 2, -1.15, 1.15, w / 2): A(.28, .22, h, WOOD, x, f - .02, 0)
    for z in (.35, h - .28): A(w + .25, .22, .28, WOOD, 0, f - .03, z)
    A(.22, .2, 1.6, WOOD, -2.75, f - .02, 1.95, ry=38); A(.22, .2, 1.6, WOOD, 2.75, f - .02, 1.95, ry=-38)
    A(1.5, .24, 2.45, WH, 0, f - .04, .1, r=.05); A(1.2, .3, 2.2, mat(shutters, .45), 0, f - .08, .1, r=.06); ps.append(place(ball("p", .08, mat("#f5bf36", .25)), .42, f - .28, 1.15))
    A(1.7, .8, .18, mat("#cfc2b0", .8), 0, f - .4, 0, r=.05)
    def win(x, z, s=1.0):
        A(1.15 * s, .22, 1.25 * s, WH, x, f - .06, z, r=.05); A(.92 * s, .24, 1.02 * s, mat("#9fdcf7", .12, .15), x, f - .075, z + .11 * s, r=.02)
        A(.07, .28, 1.05 * s, WH, x, f - .08, z + .1 * s, r=.02); A(.95 * s, .28, .07, WH, x, f - .08, z + .6 * s, r=.02)
        for q in (-1, 1): A(.36 * s, .16, 1.2 * s, mat(shutters, .5), x + q * .80 * s, f - .07, z + .02, r=.04)
        A(1.25 * s, .36, .26, mat("#a0643a", .7), x, f - .22, z - .26, r=.05)
        for i in range(8): ps.append(place(ball("b", R.uniform(.10, .15), mat(R.choice(["#f2699c", "#ffd23f", "#ffffff", "#46ab35", "#46ab35"]), .6), 8), x + (i - 3.5) * .15 * s, f - .30 + R.uniform(-.06, .06), z + .06 + R.uniform(0, .10)))
    win(-2.1, 1.25); win(2.1, 1.25)
    rh, ov = 3.0, .55; run = d / 2 + ov; ang = math.degrees(math.atan2(rh, d / 2)); sl = math.hypot(run, rh * run / (d / 2))
    g = [(-w / 2, f, h), (-w / 2, -f, h), (-w / 2, 0, h + rh), (w / 2, f, h), (w / 2, -f, h), (w / 2, 0, h + rh)]
    ps.append(obj("g", g, [[0, 2, 1], [3, 4, 5], [0, 3, 5, 2], [1, 2, 5, 4]], W, smooth=False))
    cols = [mat(c, .6) for c in roof]; rows, n = 9, 17; tw = (w + 1.1) / n
    for q in (-1, 1):
        for r in range(rows):
            k = (r + .5) / rows; y = q * run * (1 - k); z = h + rh * (1 - abs(y) / (d / 2)) + .12
            for i in range(n + r % 2):
                x = -(w + 1.1) / 2 + tw * (i + .5 - (r % 2) * .5); ps.append(place(rbox("t", tw * .95, sl / rows * 1.32, .13, .06, R.choice(cols), rb=.03, rt=.03), x, y, z, -q * ang + q * 7, 0, 0))
    A(w + 1.2, .42, .30, cols[0], 0, 0, h + rh + .02, r=.12)
    A(.95, .95, 2.0, mat("#c9744f", .75), 1.9, .5, h + 1.6, r=.04); A(1.15, 1.15, .24, mat("#b9aa98", .8), 1.9, .5, h + 3.5, r=.05)
    # Lucarne
    A(1.5, 1.6, 1.25, W, -1.4, f + .9, h + .35, r=.04); A(.95, .2, .85, WH, -1.4, f + .08, h + .55, r=.04); A(.74, .22, .64, mat("#9fdcf7", .12, .15), -1.4, f + .06, h + .65, r=.02)
    for q in (-1, 1): A(1.25, 2.1, .13, cols[1], -1.4 + q * .48, f + .85, h + 1.72, r=.05, ry=q * 38)
    return join(ps, "maison")


def windmill():
    ps = [place(rbox("m", 4.4, 4.4, 8.2, 1.3, mat("#f3e4c8", .7), taper=.62, rb=.1, rt=.1), 0, 0, 0)]
    for z, s in ((0, 1.03), (2.6, .92), (5.3, .79)): ps.append(place(rbox("m", 4.4 * s, 4.4 * s, .30, 1.2 * s, mat("#8b552e", .6), rb=.08, rt=.08), 0, 0, z))
    ps.append(place(rbox("m", 3.2, 3.2, 2.1, 1.2, mat("#b8452f", .6), taper=.25, rb=.1, rt=.3), 0, 0, 8.1)); ps.append(cube(1.2, .3, 2.2, mat("#3f9e8f", .5), 0, -2.18, .1, r=.08))
    ps.append(cube(.9, .3, 1.1, mat("#ffffff", .5), 0, -1.82, 3.6, r=.08)); ps.append(cube(.66, .32, .86, mat("#9fdcf7", .12, .15), 0, -1.84, 3.72, r=.05))
    body = join(ps, "moulin"); ps = [place(ball("a", .42, mat("#5c3c22", .5)), 0, 0, 0)]
    for i in range(4):
        q = [cube(.2, .16, 5.2, mat("#8b552e", .6), 0, 0, 0), cube(1.15, .07, 3.9, mat("#fdf6e6", .7), .62, 0, 1.1)] + [cube(1.2, .13, .11, mat("#8b552e", .6), .62, -.02, 1.1 + j * .77) for j in range(6)]
        b = join(q, "pale"); b.matrix_basis = Matrix.Rotation(math.radians(90 * i), 4, "Y"); ps.append(b)
    return body, join(ps, "ailes")


def ground_image():
    n = 1024; R = np.random.default_rng(3); a = np.zeros((n, n))
    for k in (8, 16, 32, 64, 128):
        g = R.random((k, k)); g = np.concatenate([g, g[:1]]); g = np.concatenate([g, g[:, :1]], 1); x = np.linspace(0, k, n, endpoint=False); i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f)
        r = g[i] * (1 - f)[:, None] + g[i + 1] * f[:, None]; a += (r[:, i] * (1 - f) + r[:, i + 1] * f) / k ** .55
    a = (a - a.min()) / (a.max() - a.min()); lo, hi = np.array([82, 170, 52]), np.array([128, 208, 74])
    rgb = lo + (hi - lo) * a[..., None]; im = bpy.data.images.new("sol", n, n); im.pixels.foreach_set(np.concatenate([rgb / 255, np.ones((n, n, 1))], 2).astype(np.float32).ravel()); im.update(); return im


MX = -7.4      # moulin


def village():
    """Renvoie les ailes du moulin (animées)."""
    R = random.Random(11)
    n = 140; xs = np.linspace(-90, 90, n); ys = np.concatenate([np.linspace(-40, 24, 70), np.linspace(26, 160, 70)])
    vs = [(x, y, 0 if y < 24 else 9 * (1 - math.cos(clamp((y - 24) / 90) * math.pi)) / 2 + 2.0 * math.sin(x * .07 + 1) * clamp((y - 28) / 40)) for y in ys for x in xs]
    fs = [[j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i] for j in range(n - 1) for i in range(n - 1)]
    m = tex_mat("herbe", ground_image(), rough=.85); m.node_tree.nodes["Image Texture"].extension = "REPEAT"
    obj("sol", vs, fs, m, uv=[(v[0] / 26, v[1] / 26) for v in vs], weighted=False)
    # Chemin de terre claire où se joue le duel
    e = [(9.6 * math.cos(a) * (1 + .05 * math.sin(5 * a)), 4.3 * math.sin(a) * (1 + .06 * math.cos(4 * a)) + .3, .012) for a in np.linspace(0, 2 * math.pi, 90, endpoint=False)]
    obj("terre", e, [list(range(90))], mat("#e9b987", .85), smooth=False)
    e = [(x + 1.5 * math.sin(y * .22), y, .010) for y in np.linspace(3, 20, 24) for x in (-1.5, 1.5)]
    obj("allee", e, [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(23)], mat("#e9b987", .85), smooth=False)
    for i in range(46):
        a = R.uniform(0, 6.283); k = R.uniform(.97, 1.06); x, y = 9.6 * math.cos(a) * k, 4.3 * math.sin(a) * k + .3; s = R.uniform(.12, .32)
        place(rbox("pierre", 1, .8, .55, .24, mat(R.choice(["#d8cfc2", "#c4b9aa", "#e6ddd0"]), .8)), x, y, -.02, 0, 0, R.uniform(0, 360), s)
    # Maisons
    reds = (["#c0492f", "#cf5a3c", "#b03f29"], ["#a8402f", "#bc4d38", "#983828"], ["#cc6440", "#d97650", "#bd5836"])
    h = [house("#fbefd6", reds[0], 1), house("#fde4c4", reds[1], 2, "#4a86d6"), house("#fff6e6", reds[2], 3, "#e2574c")]
    for o, x, y, r in ((h[0], -8.6, 17.5, 12), (h[1], .6, 20.5, 0), (h[2], 9.8, 17.5, -13)): place(o, x, y, 0, 0, 0, r)
    copy(h[1], -18.5, 23, 0, 26); copy(h[0], 19.5, 23, 0, -26); copy(h[2], -28, 32, .4, 30); copy(h[1], 29, 33, .4, -30)
    b, w = windmill(); place(b, MX, 29, .6, 0, 0, 14, 1.3)
    # Arbres
    g, p = tree("arbre", GREEN, 1), tree("cerisier", PINK, 2); g2 = tree("arbre2", GREEN, 3); place(g, -2.0, 25, 0, 0, 0, 40, 1.1); place(p, 5.4, 22.5, 0, 0, 0, 10, 1.12); place(g2, -13.6, 19, 0, 0, 0, 0, 1.15)
    for o, x, y, s in ((p, -13.2, 12.6, 1.05), (g2, 14.4, 12.4, 1.1), (g, 5.2, 29, 1.6), (g2, -3, 31, 1.7), (g, 13, 28, 1.6), (g, -21, 30, 1.8), (p, 21, 28, 1.6), (g2, 28, 25, 1.5), (g, -27, 22, 1.4), (p, -24, 40, 2), (g, 0, 42, 2.1), (g2, 10, 42, 2.1), (g, -11, 44, 2), (g2, 20, 44, 2.2), (g, 36, 40, 2.2), (g, -36, 42, 2.2), (p, 17.5, 15.5, 1.1), (g, -18.5, 14.5, 1.15)):
        copy(o, x, y, 0 if y < 26 else .3 + (y - 26) * .10, R.uniform(0, 360), s)
    bu = leaves("buisson", [(0, 0, .45, .75), (.75, .05, .35, .6), (-.75, .05, .38, .62)], 750, GREEN, .17, 5)
    place(bu, -4.6, 13.6)
    for x, y, s in ((4.2, 13.8, 1), (-11.3, 11.4, 1.1), (11.2, 11.2, 1.1), (-7.4, 13.9, .85), (7.6, 13.6, .9), (-15.5, 9.4, 1.3), (15.8, 9.6, 1.3), (-2.8, 16.6, .8), (3.4, 16.8, .8), (-10.9, -1.2, 1.0), (11.2, -1.4, 1.0)): copy(bu, x, y, 0, R.uniform(0, 360), s)
    # Clôture blanche
    W = mat("#ffffff", .55); ps = [cube(.30, .10, 1.35, W, i * .46, 0, 0, r=.04) for i in range(9)] + [cube(.215, .11, .215, W, i * .46, 0, 1.22, r=.02, ry=45) for i in range(9)] + [cube(4.14, .10, .16, W, 1.84, .08, z, r=.03) for z in (.35, .92)]
    fe = join(ps, "cloture"); place(fe, -3.9 - 1.84, 11.6)
    for i in range(-5, 5):
        if i not in (-1, ): copy(fe, i * 4.14 + (-1.6 if i < 0 else 1.6) + (0 if i >= 0 else 0), 11.6 - .012 * (i + .5) ** 2 * 3)
    bpy.data.objects.remove(fe)
    # Fanions
    P = mat("#ffffff", .5); cols = ["#ef5b4c", "#ffc93c", "#4a9bff", "#5bc96a", "#a66cff"]
    for (x0, x1, y, z) in ((-21, -7.2, 10.4, 7.4), (-7.2, 7.2, 10.4, 7.4), (7.2, 21, 10.4, 7.4)):
        pts = [(lerp(x0, x1, k), y, z - 1.5 * math.sin(math.pi * k)) for k in np.linspace(0, 1, 25)]
        t = Tube("fil", 0, 1, .05, .05, .02, P, (0, 1, 0)); t.set(np.array(pts))
        for i in range(1, 24):
            x, _, zz = pts[i]; f = obj("fanion", [(x - .22, y, zz), (x + .22, y, zz), (x, y - .05, zz - .52)], [[0, 1, 2]], mat(cols[i % 5], .6), smooth=False); f.modifiers.new("s", "SOLIDIFY").thickness = .03
    for x in (-7.2, 7.2): cube(.22, .22, 7.5, P, x, 10.45, 0, r=.07); place(ball("b", .2, mat("#ffc93c", .3)), x, 10.45, 7.6)
    # Herbes et fleurs
    vs, fs = [], []
    for i in range(12500):
        x, y = R.uniform(-17, 17), R.uniform(-21.5, 13)
        if (x / 9.7) ** 2 + ((y - .3) / 4.4) ** 2 < 1 or (abs(x - 1.5 * math.sin(y * .22)) < 1.6 and y > 3): continue
        for j in range(3):
            a, s, q = R.uniform(0, 6.283), R.uniform(.16, .38), len(vs); c, n_ = math.cos(a), math.sin(a); X, Y = x + R.uniform(-.1, .1), y + R.uniform(-.1, .1)
            vs += [(X - c * .035, Y - n_ * .035, 0), (X + c * .035, Y + n_ * .035, 0), (X + n_ * s * .35, Y - c * s * .35, s)]; fs.append([q, q + 1, q + 2])
    gr = obj("brins", vs, fs, None, smooth=False)
    for h_ in ("#4fae33", "#6cc543", "#3f9a2c"): gr.data.materials.append(mat(h_, .7))
    gr.data.polygons.foreach_set("material_index", [R.randrange(3) for _ in fs])
    fl = []
    for h_ in ("#ffffff", "#f2699c", "#ffd23f", "#a66cff"):
        q = [cube(.05, .05, .42, mat("#3f9a2c", .7), r=.01), place(ball("c", .085, mat("#ffb52e" if h_ != "#ffd23f" else "#a0643a", .6), 8), 0, 0, .46)] + [place(ball("p", .10, mat(h_, .6), 8), .13 * math.cos(k * 1.2566), .13 * math.sin(k * 1.2566), .44, 0, 0, 0, (1, 1, .5)) for k in range(5)]
        fl.append(join(q, "fleur"))
    for i in range(210):
        x, y = R.uniform(-15, 15), R.choice([R.uniform(-15, -4.4), R.uniform(-9, -4.4), R.uniform(5, 11.2), R.uniform(10.2, 11.3)])
        if abs(x - 1.5 * math.sin(y * .22)) < 1.8 and y > 3: continue
        copy(R.choice(fl), x, y, 0, R.uniform(0, 360), R.uniform(.8, 1.35))
    for o in fl: place(o, 0, -60)
    return w
