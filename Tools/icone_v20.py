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
    d.rounded_rectangle((th * S * 1.6, H / 2 - th * S * 0.36, W - th * S * 1.6, H / 2 - th * S * 0.12), radius=th * S * 0.12,
                        fill=tuple(int(c + (255 - c) * 0.28) for c in fill) + (255,))   # reflet opaque (un blanc transparent trouait la planche)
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
LIFT = 28                 # la tête et les mains sont exportées 0,14 unité plus haut (headLift), soit 28 pixels
PLANK_Y = 385 - LIFT      # hauteur de la planche dans l'export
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
    # Une vraie chemise, col ouvert. La tête est exportée remontée (headLift) : le bas du menton est vers y = 660.
    # Du fond vers l'avant : le cou, l'intérieur du col derrière le cou, la patte qui s'écarte, puis les deux pans
    # rabattus, fins, dont la pointe retombe sur la poitrine. Traits fins : c'est petit sur une icône.
    FINE = (86, 70, 84)
    def thin(pts, fill, o=3.2):
        d.line(P(pts + [pts[0]]), fill=FINE + (255,), width=int(o * 2 * K), joint="curve")
        for x, y in pts: d.ellipse(((x - o) * K, (y - o) * K, (x + o) * K, (y + o) * K), fill=FINE + (255,))
        d.polygon(P(pts), fill=fill + (255,))
    shirt = body.getpixel((500, 880))[:3]
    # Le haut de la chemise sous le menton (cache le petit col du dessin de base).
    from PIL import ImageFilter
    pm = Image.new("L", lay.size, 0)
    ImageDraw.Draw(pm).polygon(P([(cx - 86, 660), (cx + 86, 660), (cx + 80, 750), (cx - 80, 750)]), fill=255)
    lay.paste(shirt + (255,), (0, 0), pm.filter(ImageFilter.GaussianBlur(5 * K)))     # bords fondus : pas de rectangle visible
    d = ImageDraw.Draw(lay)
    # Le cou : colonne de peau, ombre du menton en dégradé, creux entre les clavicules.
    d.polygon(P([(cx - 40, 640), (cx + 40, 640), (cx + 36, 716), (cx + 22, 742), (cx, 772), (cx - 22, 742), (cx - 36, 716)]), fill=skin + (255,))
    for i in range(10):
        t = i / 9.0; c = tuple(int(skin_lo[j] + (skin[j] - skin_lo[j]) * t) for j in range(3))
        d.polygon(P([(cx - 40, 650 + i * 5), (cx + 40, 650 + i * 5), (cx + 39, 656 + i * 5), (cx - 39, 656 + i * 5)]), fill=c + (255,))
    for s in (-1, 1):
        # Intérieur du col, dans l'ombre, qui monte derrière le cou.
        thin([(cx + s * 34, 674), (cx + s * 52, 668), (cx + s * 44, 722), (cx + s * 24, 736)], W_LO)
        # La patte de boutonnage qui s'ouvre, avec sa surpiqûre.
        thin([(cx + s * 22, 738), (cx + s * 36, 734), (cx + s * 12, 778), (cx + s * 2, 774)], WHITE)
        stroke([(cx + s * 29, 742), (cx + s * 10, 772)], W_LINE, 1.4)
    for s in (-1, 1):
        leaf = [(cx + s * 50, 664), (cx + s * 82, 684), (cx + s * 70, 764), (cx + s * 20, 736)]
        d.polygon(P([(x + s * 1.5, y + 9) for x, y in leaf]), fill=(104, 128, 142, 105))                       # ombre portée
        thin(leaf, WHITE, o=3.6)
        d.polygon(P([(cx + s * 82, 684), (cx + s * 70, 764), (cx + s * 62, 744), (cx + s * 72, 690)]), fill=W_LO + (255,))   # revers dans l'ombre
        stroke([(cx + s * 53, 675), (cx + s * 74, 690), (cx + s * 66, 752), (cx + s * 29, 733)], W_LINE, 1.5)  # surpiqûre
        stroke([(cx + s * 49, 667), (cx + s * 21, 734)], (255, 255, 255), 3.2)                                 # roulé du pli, éclairé
        stroke([(cx + s * 46, 668), (cx + s * 19, 733)], W_LINE, 1.2)
        bx_, by_ = cx + s * 66, 750                                                                            # bouton de pointe, cousu
        d.ellipse(((bx_ - 4.4) * K, (by_ - 4.4) * K, (bx_ + 4.4) * K, (by_ + 4.4) * K), fill=W_LINE + (255,))
        d.ellipse(((bx_ - 3) * K, (by_ - 3) * K, (bx_ + 3) * K, (by_ + 3) * K), fill=(246, 248, 250, 255))
        for dx in (-1, 1): d.ellipse(((bx_ + dx - 0.6) * K, (by_ - 0.6) * K, (bx_ + dx + 0.6) * K, (by_ + 0.6) * K), fill=W_LINE + (255,))
        # Couture d'épaule, du col vers la manche.
        stroke([(cx + s * 86, 700), (cx + s * 150, 716)], W_LINE, 1.5)
    # Poignets : un revers boutonné au bout de chaque manche (la main gauche est la plus haute).
    for sx, sy, s in ((328, 474, -1), (792, 506, 1)):
        stroke([(sx - 50, sy), (sx + 50, sy)], W_LINE, 2.4)
        d.ellipse(((sx - s * 30 - 4) * K, (sy - 16 - 4) * K, (sx - s * 30 + 4) * K, (sy - 16 + 4) * K), fill=W_LINE + (255,))
        d.ellipse(((sx - s * 30 - 2.6) * K, (sy - 16 - 2.6) * K, (sx - s * 30 + 2.6) * K, (sy - 16 + 2.6) * K), fill=(246, 248, 250, 255))
    lay = lay.resize((W, H), Image.LANCZOS)
    # Rien ne dépasse du corps : on coupe à la silhouette, puis la tête repasse devant.
    lay.putalpha(Image.composite(lay.getchannel("A"), Image.new("L", (W, H), 0), body.getchannel("A").point(lambda v: 255 if v > 200 else 0)))
    out = body.copy(); out.alpha_composite(lay)
    m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).ellipse((560 - 178, 487 - 174, 560 + 178, 487 + 174), fill=255)
    out.paste(body, (0, 0), Image.composite(body.getchannel("A"), Image.new("L", (W, H), 0), m))
    return out

def icon(body, tilt=-3.8, spec=None, lift=LIFT, by=800, clear=False):
    """clear : sans le fond, pour poser le même Basile sur une bannière (Tools/fiche_v20.py)."""
    PLANK_Y = 385 - lift
    if clear: im = Image.new("RGBA", (N, N))
    else: im = radial((158, 244, 236), (18, 124, 186), cy=0.6); rays(im, (255, 255, 255), 0.30, cy=0.6)
    bx, bw = 512, 1390
    py = by + (PLANK_Y - 690) * bw / body.width
    hw, th = 405 * bw / 1500, 40 * bw / 1500
    # La planche est posée sur la tête : les cheveux ne dépassent pas au-dessus d'elle.
    body = body.copy(); k0 = bw / body.width; sl = -math.tan(math.radians(tilt))
    cut = Image.new("L", body.size, 255)
    ImageDraw.Draw(cut).polygon([(380, 0), (740, 0), (740, PLANK_Y - 16 + 180 * sl), (380, PLANK_Y - 16 - 180 * sl)], fill=0)
    body.putalpha(Image.composite(body.getchannel("A"), Image.new("L", body.size, 0), cut))
    put(im, body, bx, by, bw)
    plank(im, 512, py, hw, th, tilt)
    # Les poings repassent devant la planche : il la tient à deux mains.
    k = bw / body.width; lay = Image.new("RGBA", (N, N))
    bb = body.resize((int(body.width * k), int(body.height * k)), Image.LANCZOS); lay.alpha_composite(bb, (int(bx - bb.width / 2), int(by - bb.height / 2)))
    m = Image.new("L", (N, N), 0); d = ImageDraw.Draw(m)
    for sx, sy in ((320, 427 - lift), (800, 459 - lift)):
        cx, cy = bx + (sx - 560) * k, by + (sy - 690) * k
        d.ellipse((cx - 105 * k, cy - 78 * k, cx + 105 * k, cy + 70 * k), fill=255)
    lay.putalpha(Image.composite(lay.getchannel("A"), Image.new("L", (N, N), 0), m)); im.alpha_composite(lay)
    weights(im, 512, py, hw, th, tilt, spec)
    return im

if __name__ == "__main__":
    body = sweater(load("basile/icone_chemise_5.png"))
    im = icon(body, spec=[(-0.5, (8, 178), (2, 132)), (0.52, (32, 220))])
    save(im, "logo_chemise")
    # Version retenue par Thomas : sa tenue (couronne, lunettes 3D, moustache, robe étoilée), mains levées de 0,42 unité, tête baissée de 0,08.
    im = icon(load("basile/icone_roi.png"), spec=[(-0.5, (8, 178), (2, 132)), (0.52, (32, 220))], lift=84, by=856)
    save(im, "logo_couronne")
    roi = im
    # Le Basile de départ, en t-shirt rouge : celui que tout joueur voit en ouvrant le jeu.
    im = icon(load("basile/icone_normal.png"), spec=[(-0.5, (8, 178), (2, 132)), (0.52, (32, 220))], lift=0, by=800)
    save(im, "logo_officiel")
    def rounded(img, s):
        img = img.convert("RGB").resize((s, s), Image.LANCZOS); mm = Image.new("L", (s, s), 0)
        ImageDraw.Draw(mm).rounded_rectangle((0, 0, s - 1, s - 1), radius=int(s * 0.225), fill=255); img.putalpha(mm); return img
    sheet = Image.new("RGB", (1100, 860), (24, 26, 38))
    b = rounded(im, 760); sheet.paste(b, (40, 50), b)
    for i, s in enumerate((180, 120, 60)):
        r = rounded(im, s); sheet.paste(r, (860, 60 + i * 230), r)
    sheet.save(f"{OUT}/logo_officiel_apercu.png")
    duo = Image.new("RGB", (1720, 1000), (24, 26, 38))
    for i, v in enumerate((im, roi)):
        b = rounded(v, 640); duo.paste(b, (40 + i * 860, 40), b)
        for j, sz in enumerate((180, 120, 60)):
            r = rounded(v, sz); duo.paste(r, (40 + i * 860 + j * 220, 730), r)
    duo.save(f"{OUT}/logo_normal_ou_couronne.png")
