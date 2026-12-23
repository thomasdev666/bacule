"""
Icône officielle de la 2.0 (1024 × 1024, sans transparence), composée avec les dessins du jeu.

Basile de départ, souriant, en chemise blanche à beau col, tient à deux mains la planche
qui penche, chargée de poids numérotés, sur un fond turquoise qui rayonne.

  dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile     (exporte basile/icone_chemise_5.png)
  python3 Tools/icone_v20.py Exports/art docs/store/propositions
"""
import sys, math
from PIL import Image, ImageDraw, ImageFilter
ART, OUT = sys.argv[1], sys.argv[2]
N = 1024
PLATE_Y, INK = 0.395, (43, 45, 66)

def load(p): return Image.open(f"{ART}/{p}").convert("RGBA")

def radial(inner, outer, cx=0.5, cy=0.52, r0=0.0, r1=0.78):
    img = Image.new("RGBA", (N, N)); px = img.load()
    for y in range(N):
        for x in range(N):
            d = math.hypot(x / N - cx, y / N - cy); t = min(1, max(0, (d - r0) / (r1 - r0)))
            px[x, y] = tuple(int(inner[i] + (outer[i] - inner[i]) * t) for i in range(3)) + (255,)
    return img

def rays(img, color, alpha, cy=0.5):
    side = int(N * 1.7); r = load("ui/rays.png").resize((side, side), Image.LANCZOS)
    a = r.getchannel("A").point(lambda v: int(v * alpha))
    lay = Image.new("RGBA", (side, side), color + (0,)); lay.putalpha(a)
    img.alpha_composite(lay, ((N - side) // 2, int(N * cy - side / 2)))

def put(img, s, cx, cy, w, rot=0, shadow=18):
    k = w / s.width; im = s.resize((int(s.width * k), int(s.height * k)), Image.LANCZOS)
    if rot: im = im.rotate(rot, Image.BICUBIC, expand=True)
    x, y = int(cx - im.width / 2), int(cy - im.height / 2)
    if shadow:
        sh = Image.new("RGBA", im.size, (20, 10, 40, 0)); sh.putalpha(im.getchannel("A").point(lambda v: int(v * 0.38)))
        big = Image.new("RGBA", (im.width + 80, im.height + 80)); big.paste(sh, (40, 40)); big = big.filter(ImageFilter.GaussianBlur(shadow * 0.6))
        img.alpha_composite(big, (x - 40, y - 40 + shadow))
    img.alpha_composite(im, (x, y))

def plank(img, cx, cy, half, th, tilt, fill=(196, 131, 79), edge=(62, 40, 40)):
    S = 3; W = int((half * 2 + th * 2) * S); H = int(th * 3 * S)
    lay = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(lay)
    o = th * 0.42 * S
    d.rounded_rectangle((th * S - o, H / 2 - th * S / 2 - o, W - th * S + o, H / 2 + th * S / 2 + o), radius=(th * S / 2 + o), fill=edge + (255,))
    d.rounded_rectangle((th * S, H / 2 - th * S / 2, W - th * S, H / 2 + th * S / 2), radius=th * S / 2, fill=fill + (255,))
    d.rounded_rectangle((th * S * 1.6, H / 2 - th * S * 0.36, W - th * S * 1.6, H / 2 - th * S * 0.12), radius=th * S * 0.12, fill=(255, 255, 255, 70))
    lay = lay.resize((W // S, H // S), Image.LANCZOS)
    put(img, lay, cx, cy, lay.width, rot=tilt, shadow=14)

def weights(img, cx, py, half, th, tilt, spec):
    slope = -math.tan(math.radians(tilt))
    for stack in spec:
        fx = stack[0]; x = cx + half * fx; y = py - th * 0.55 + (x - cx) * slope
        for v, w in stack[1:]:
            s = numbered(v)
            put(img, s, x, y - w * 0.36, w, rot=tilt * 0.9, shadow=10)
            y -= w * 0.60

def numbered(v):
    """Poids avec son chiffre gravé, placé comme dans le jeu (store_listing_assets.hd_weight)."""
    from PIL import ImageFont
    im = load(f"hd/weights/{v}.png").copy(); t = str(v)
    size = [0.28, 0.24, 0.17][len(t) - 1] * im.width * 1.32
    f = ImageFont.truetype("Assets/Bascule/Resources/Fonts/Fredoka-Bold.ttf", int(size))
    x, y = im.width / 2, im.height * (1 - PLATE_Y); d = ImageDraw.Draw(im)
    d.text((x, y + size * 0.05), t, font=f, fill=(255, 255, 255, 200), anchor="mm")
    d.text((x, y - size * 0.02), t, font=f, fill=INK + (255,), anchor="mm")
    return im

def save(img, name):
    img.convert("RGB").save(f"{OUT}/{name}.png"); print(name)


OUTL = (58, 40, 52)
NAVY, NAVY_HI, NAVY_LO = (36, 58, 104), (64, 92, 150), (24, 40, 78)

def sweater(body, pull=False):
    """Chemise à beau col + pull noué sur les épaules, dessinés sur le Basile exporté (1120 × 1380).
    Ordre : pull posé sur les épaules, manches qui descendent, bouts qui pendent, nœud, puis le col par-dessus ;
    la tête repasse devant. Coordonnées en pixels de l'export (cou au centre, x = 560, bas du menton vers y = 690)."""
    K = 4; W, H = body.size
    lay = Image.new("RGBA", (W * K, H * K))
    extra = Image.new("RGBA", (W * K, H * K)); d = ImageDraw.Draw(extra)   # le pull (facultatif, abandonné pour l'icône officielle)
    cx = 560
    skin = body.getpixel((560, 500))[:3]; skin_lo = tuple(int(c * 0.84) for c in skin)
    WHITE, W_LO, W_LINE = (250, 252, 248), (214, 224, 226), (150, 160, 172)
    def P(pts): return [(x * K, y * K) for x, y in pts]
    def poly(pts, fill, o=6):
        if o:
            d.polygon(P(pts), fill=OUTL + (255,)); d.line(P(pts + [pts[0]]), fill=OUTL + (255,), width=int(o * 2 * K), joint="curve")
            for x, y in pts: d.ellipse(((x - o) * K, (y - o) * K, (x + o) * K, (y + o) * K), fill=OUTL + (255,))
        d.polygon(P(pts), fill=fill + (255,))
    def stroke(pts, fill, w): d.line(P(pts), fill=fill + (255,), width=int(w * K), joint="curve")
    def band(pts, w, fill, o=6):
        stroke(pts, OUTL, w + o * 2)
        for x, y in (pts[0], pts[-1]): d.ellipse(((x - w / 2 - o) * K, (y - w / 2 - o) * K, (x + w / 2 + o) * K, (y + w / 2 + o) * K), fill=OUTL + (255,))
        stroke(pts, fill, w)
        for x, y in (pts[0], pts[-1]): d.ellipse(((x - w / 2) * K, (y - w / 2) * K, (x + w / 2) * K, (y + w / 2) * K), fill=fill + (255,))
    KY = 818                                             # hauteur du nœud
    for s in (-1, 1):
        # Le pull posé à plat sur l'épaule (il passe derrière le cou).
        cape = [(cx + s * 52, 690), (cx + s * 150, 676), (cx + s * 186, 700), (cx + s * 176, 748), (cx + s * 118, 786), (cx + s * 62, 770)]
        poly(cape, NAVY)
        stroke([(cx + s * 78, 694), (cx + s * 146, 686), (cx + s * 170, 704)], NAVY_HI, 7)          # reflet du haut de l'épaule
        stroke([(cx + s * 172, 742), (cx + s * 120, 778), (cx + s * 70, 766)], NAVY_LO, 6)          # ombre du bord
        for t in (0.25, 0.5, 0.75):                                                                  # mailles du bord côtelé
            x0 = cx + s * (176 - (176 - 118) * t); y0 = 748 + (786 - 748) * t
            stroke([(x0, y0), (x0 - s * 9, y0 - 15)], NAVY_LO, 4)
    for s in (-1, 1):
        # La manche descend de l'épaule vers le nœud.
        pts = [(cx + s * 96, 752), (cx + s * 62, 786), (cx + s * 18, KY - 2)]
        band(pts, 44, NAVY)
        stroke([(cx + s * 100 - 4, 742), (cx + s * 60, 774), (cx + s * 24, 802)], NAVY_HI, 6)
        stroke([(cx + s * 86, 774), (cx + s * 52, 802), (cx + s * 20, KY + 14)], NAVY_LO, 5)
    for s in (-1, 1):
        # Bouts de manche qui pendent sous le nœud, poignet côtelé.
        a, b = (cx + s * 12, KY + 8), (cx + s * 50, KY + 82)
        band([a, b], 40, NAVY)
        stroke([(a[0] - s * 9, a[1] + 10), (b[0] - s * 11, b[1] - 22)], NAVY_HI, 5)
        L = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5; ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L; nx, ny = -uy, ux
        q = (a[0] + ux * L * 0.66, a[1] + uy * L * 0.66)
        stroke([(q[0] - nx * 20, q[1] - ny * 20), (q[0] + nx * 20, q[1] + ny * 20)], NAVY_LO, 4)   # départ du poignet
        for t in (-12, -4, 4, 12):                                                                   # côtes
            stroke([(q[0] + nx * t + ux * 6, q[1] + ny * t + uy * 6), (b[0] + nx * t + ux * 12, b[1] + ny * t + uy * 12)], NAVY_LO, 3)
    # Le nœud : une boucle serrée, avec un pli.
    def ell(x, y, rx, ry, fill): d.ellipse(((x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K), fill=fill + (255,))
    ell(cx, KY, 44, 31, OUTL); ell(cx, KY, 38, 25, NAVY); ell(cx - 12, KY - 9, 16, 7, NAVY_HI)
    d.arc(((cx - 24) * K, (KY - 12) * K, (cx + 24) * K, (KY + 22) * K), 25, 155, fill=NAVY_LO + (255,), width=int(5 * K))

    if pull: lay.alpha_composite(extra)
    d = ImageDraw.Draw(lay)
    # Le col de chemise, rabattu comme un vrai col porté ouvert : le cou dans le V, l'intérieur du col autour du cou,
    # puis de chaque côté un pan plié qui part de derrière le cou et dont la pointe retombe sur la poitrine.
    d.polygon(P([(cx - 46, 680), (cx + 46, 680), (cx + 26, 748), (cx + 5, 806), (cx - 5, 806), (cx - 26, 748)]), fill=skin + (255,))   # le cou
    d.polygon(P([(cx - 46, 680), (cx + 46, 680), (cx + 36, 716), (cx - 36, 716)]), fill=skin_lo + (255,))                             # ombre du menton
    for s in (-1, 1):
        # Bord de la chemise le long de l'ouverture (la patte de boutonnage qui s'écarte).
        poly([(cx + s * 24, 744), (cx + s * 44, 742), (cx + s * 12, 812), (cx + s * 3, 808)], WHITE, o=4)
        # Intérieur du col, dans l'ombre, contre le cou.
        poly([(cx + s * 36, 682), (cx + s * 68, 674), (cx + s * 50, 742), (cx + s * 24, 748)], W_LO, o=4)
    for s in (-1, 1):
        leaf = [(cx + s * 58, 668), (cx + s * 106, 692), (cx + s * 96, 806), (cx + s * 22, 752)]
        d.polygon(P([(x + s * 2, y + 13) for x, y in leaf]), fill=(110, 132, 146, 120))                                                 # ombre portée sur la chemise
        poly(leaf, WHITE, o=6)
        d.polygon(P([(cx + s * 106, 692), (cx + s * 96, 806), (cx + s * 80, 776), (cx + s * 90, 700)]), fill=W_LO + (255,))           # bord extérieur dans l'ombre
        stroke([(cx + s * 62, 682), (cx + s * 94, 700), (cx + s * 86, 786), (cx + s * 34, 750)], W_LINE, 2.2)                           # surpiqûre
        stroke([(cx + s * 58, 668), (cx + s * 22, 752)], (255, 255, 255), 5)                                                             # arête du pli, éclairée
        stroke([(cx + s * 58, 668), (cx + s * 22, 752)], OUTL, 2.5)
        bx_, by_ = cx + s * 84, 782                                                                                                      # petit bouton de la pointe
        d.ellipse(((bx_ - 6) * K, (by_ - 6) * K, (bx_ + 6) * K, (by_ + 6) * K), fill=W_LINE + (255,))
        d.ellipse(((bx_ - 4) * K, (by_ - 4) * K, (bx_ + 4) * K, (by_ + 4) * K), fill=(244, 246, 248, 255))
    lay = lay.resize((W, H), Image.LANCZOS)
    # Rien ne dépasse du corps : on coupe à la silhouette, puis la tête repasse devant.
    lay.putalpha(Image.composite(lay.getchannel("A"), Image.new("L", (W, H), 0), body.getchannel("A").point(lambda v: 255 if v > 200 else 0)))
    out = body.copy(); out.alpha_composite(lay)
    m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).ellipse((560 - 176, 515 - 178, 560 + 176, 515 + 178), fill=255)
    out.paste(body, (0, 0), Image.composite(body.getchannel("A"), Image.new("L", (W, H), 0), m))
    return out

def icon(body, tilt=-3.8, spec=None):
    im = radial((158, 244, 236), (18, 124, 186), cy=0.6); rays(im, (255, 255, 255), 0.30, cy=0.6)
    bx, by, bw = 512, 800, 1390
    py = by + (385 - 690) * bw / body.width
    hw, th = 405 * bw / 1500, 40 * bw / 1500
    # La planche est posée sur la tête : les cheveux ne dépassent pas au-dessus d'elle.
    body = body.copy(); k0 = bw / body.width; sl = -math.tan(math.radians(tilt))
    cut = Image.new("L", body.size, 255)
    ImageDraw.Draw(cut).polygon([(380, 0), (740, 0), (740, 385 - 16 + 180 * sl), (380, 385 - 16 - 180 * sl)], fill=0)
    body.putalpha(Image.composite(body.getchannel("A"), Image.new("L", body.size, 0), cut))
    put(im, body, bx, by, bw)
    plank(im, 512, py, hw, th, tilt)
    # Les poings repassent devant la planche : il la tient à deux mains.
    k = bw / body.width; lay = Image.new("RGBA", (N, N))
    bb = body.resize((int(body.width * k), int(body.height * k)), Image.LANCZOS); lay.alpha_composite(bb, (int(bx - bb.width / 2), int(by - bb.height / 2)))
    m = Image.new("L", (N, N), 0); d = ImageDraw.Draw(m)
    for sx, sy in ((320, 427), (800, 459)):
        cx, cy = bx + (sx - 560) * k, by + (sy - 690) * k
        d.ellipse((cx - 105 * k, cy - 78 * k, cx + 105 * k, cy + 70 * k), fill=255)
    lay.putalpha(Image.composite(lay.getchannel("A"), Image.new("L", (N, N), 0), m)); im.alpha_composite(lay)
    weights(im, 512, py, hw, th, tilt, spec)
    return im

if __name__ == "__main__":
    body = sweater(load("basile/icone_chemise_5.png"))
    im = icon(body, spec=[(-0.5, (8, 178), (2, 132)), (0.52, (32, 220))])
    save(im, "logo_officiel")
    def rounded(img, s):
        img = img.convert("RGB").resize((s, s), Image.LANCZOS); mm = Image.new("L", (s, s), 0)
        ImageDraw.Draw(mm).rounded_rectangle((0, 0, s - 1, s - 1), radius=int(s * 0.225), fill=255); img.putalpha(mm); return img
    sheet = Image.new("RGB", (1100, 860), (24, 26, 38))
    b = rounded(im, 760); sheet.paste(b, (40, 50), b)
    for i, s in enumerate((180, 120, 60)):
        r = rounded(im, s); sheet.paste(r, (860, 60 + i * 230), r)
    sheet.save(f"{OUT}/logo_officiel_apercu.png")
