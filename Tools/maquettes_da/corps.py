"""
Assemble un personnage pour les maquettes (proposition, rien dans le jeu), avec les pièces dessinées par
Tools/maquettes_perso/Rendu.

- perso()      : pièce par pièce, comme le jeu (Exports/art/perso), ou la carrure proposée avec son trait
                 (Exports/art/perso_nat, qui sert aux vêtements montrés seuls).
- perso_uni()  : le corps proposé, d'un seul tenant (Exports/art/perso_uni) : un seul contour et une seule lumière
                 pour tout le personnage, aucune articulation visible. Demande numpy et scipy.

Même squelette que le jeu (MascotRig), sauf les valeurs de NAT ci-dessous.
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from scipy import ndimage

import scene_preview as sp

# Ce que la proposition change dans le squelette (MascotRig) : à reporter dans Core si elle est retenue.
# ShoulderX = 0,8 × 0,74 (MascotArtist.Frame.Shoulders) ; ShoulderY baisse de la pente des épaules.
NAT = dict(ShoulderX=0.58, ShoulderY=3.12, AnkleX=0.42, HipX=0.31)
# Longueur des bras quand il n'y a pas de planche à tenir (dans le jeu : l'échelle du sprite dans sa longueur).
BRAS_REPOS = 0.72
# Jambes au repos : presque tendues (en partie, Basile reste fléchi sous la planche).
JAMBES_REPOS = 0.905
CHEVILLE_REPOS = 0.36
# Pantalon d'une seule forme : demi-largeur de la jambe à la hanche, au genou et à la cheville (unités), par modèle.
PANTALON = {"Joggers": (0.325, 0.29, 0.24), "Jeans": (0.32, 0.28, 0.24), "Trousers": (0.325, 0.29, 0.255)}
COUTURE = np.array([233, 162, 59], np.float32) / 255   # fil orange du jean (Stitch dans OutfitArt)
OURLET = 0.055         # hauteur de l'ourlet du pantalon au-dessus de la cheville (unités)       # écart des chevilles hors partie (en partie : AnkleX, plus large pour l'équilibre)
_cache = {}
# Épaisseur du trait du corps proposé, en pixels d'écran (MascotArtist.Frame.Line = 0,05 unité).
TRAIT = 0.05


def etire(im, k):
    """La pièce raccourcie dans sa longueur (un membre est dessiné à l'horizontale)."""
    if k == 1:
        return im
    key = ("etire", id(im), k)
    if key not in _cache:
        _cache[key] = (im, im.resize((max(1, round(im.width * k)), im.height), Image.LANCZOS))
    return _cache[key][1]


def perso(c, head, corps, expr="Happy", angle=0.0, squash=0.05, pose="planche", nat=False, montre=None, mains=True, x0=0.0, ombre=True, coussin=True):
    """Dessine le personnage sur le Canvas c. pose : planche | bas | fier | joie | coucou.
    montre : ensemble des groupes à dessiner (jambes, chaussures, bas, haut, tete, bras) ; None = tout.
    Hors de la partie (pas de planche à tenir au-dessus de la tête), les bras sont raccourcis : BRAS_REPOS."""
    racine = "perso_nat" if nat else "perso"
    body = f"{racine}/{corps}"
    P = json.load(open(os.path.join(sp.ART, f"{body}/pivots.json")))
    part = lambda k: sp.load(f"{body}/{k}.png")
    R = dict(sp.RIG, **(NAT if nat else {}))
    s = sp.PPU / sp.PART_PPU
    g = sp.GROUND_Y
    vu = lambda k: montre is None or k in montre
    hk = f"{head:02}" if isinstance(head, int) else head
    kb = 1.0 if pose == "planche" or not nat else BRAS_REPOS
    kj = 1.0 if pose == "planche" or not nat else JAMBES_REPOS
    if ombre:
        sh = Image.new("RGBA", (400, 120), (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([20, 20, 380, 100], fill=(30, 20, 60, 90))
        c.sprite(sh.filter(ImageFilter.GaussianBlur(14)), x0, g + 0.05, scale=sp.PPU * 2.4 / 400)

    pivot = (x0, g + R["PivotHeight"] - squash)
    rad = math.radians(-angle)
    along = (math.cos(rad), math.sin(rad))
    below = (math.sin(rad) * R["HandBelow"], -math.cos(rad) * R["HandBelow"])

    def pose_piece(dst, k, at, rot=0.0, flip=False, long=1.0, plein=True):
        im = part(k if plein else k + "_fond")
        dst.sprite(etire(im, long), *at, pivot=(P[k][0] * long, P[k][1]), scale=s, rot=rot, flipy=flip)

    def fondre(at, rayon, dessous, dessus, pente=None):
        """Articulation fondue (corps proposé). « dessus » est posée devant « dessous » : là où elle recouvre l'intérieur de
        « dessous », dans un rond autour de l'articulation, on la repose sans son trait. Le contour extérieur ne change pas.
        pente = (y haut, y bas) en unités monde : le trait reste entier sous « y bas » et s'efface peu à peu jusqu'à « y haut »
        (l'épaule : un pli sous le bras, plus rien sur le dessus)."""
        if not nat:
            return
        size = c.img.size
        sous = sp.Canvas(Image.new("RGBA", size, (0, 0, 0, 0)))
        pose_piece(sous, *dessous)
        k = int(round(TRAIT * sp.PPU)) + 1
        masque = sous.img.split()[3].filter(ImageFilter.MinFilter(2 * k + 1))
        px, py = sp.to_px(*at)
        r = rayon * sp.PPU
        rond = Image.new("L", size, 0)
        ImageDraw.Draw(rond).ellipse((px - r, py - r, px + r, py + r), fill=255)
        masque = ImageChops.multiply(masque, rond.filter(ImageFilter.GaussianBlur(2)))
        if pente:
            y0, y1 = sp.to_px(0, pente[0])[1], sp.to_px(0, pente[1])[1]
            col = Image.new("L", (1, size[1]))
            col.putdata([int(255 * max(0.0, min(1.0, (y1 - y) / max(1e-3, y1 - y0)))) for y in range(size[1])])
            masque = ImageChops.multiply(masque, col.resize(size))
        calque = sp.Canvas(Image.new("RGBA", size, (0, 0, 0, 0)))
        pose_piece(calque, *dessus, plein=False)
        calque.img.putalpha(ImageChops.multiply(calque.img.split()[3], masque))
        c.img.alpha_composite(calque.img)

    # Jambes
    for side in (-1, 1):
        hip = (x0 + side * R["HipX"], g + R["HipY"] - squash)
        ankle = (x0 + side * R["AnkleX"], g + R["AnkleY"])
        knee = sp.two_bone(*hip, *ankle, R["Thigh"] * kj, R["Shin"] * kj, 1 if side > 0 else -1)
        if vu("jambes"):
            ra, rb = sp.angle_deg(*hip, *knee), sp.angle_deg(*knee, *ankle)
            pose_piece(c, "thigh", hip, ra, False, kj)
            pose_piece(c, "shin", knee, rb, False, kj)
            fondre(knee, 0.34, ("thigh", hip, ra, False, kj), ("shin", knee, rb, False, kj))
        if vu("chaussures"):
            c.sprite(part("shoe"), *ankle, pivot=P["shoe"][:2], scale=s, flipx=side < 0)
    torse = (x0, g + R["TorsoY"] - squash)
    if vu("bas"):
        c.sprite(part("shorts"), x0, g + R["ShortsY"] - squash, pivot=P["shorts"][:2], scale=s)
    if vu("haut"):
        pose_piece(c, "torso", torse)

    # Bras : où va chaque main selon la pose. Le coude plie toujours vers l'extérieur.
    bras = []
    for side in (-1, 1):
        sh_ = (x0 + side * R["ShoulderX"], g + R["ShoulderY"] - squash)
        if pose == "planche":
            hand = (pivot[0] + side * along[0] * R["HandReach"] + below[0], pivot[1] + side * along[1] * R["HandReach"] + below[1])
        elif pose == "bas":
            hand = (sh_[0] + side * 0.2, sh_[1] - 1.5)
        elif pose == "vetement":                                # un vêtement présenté seul : manches un peu écartées
            hand = (sh_[0] + side * 0.52, sh_[1] - 1.42)
        elif pose == "fier" or (pose == "joie" and side < 0):   # les poings sur les hanches
            hand = (x0 + side * 0.6, g + 1.98)
        elif pose == "joie":                                    # un poing levé
            hand = (sh_[0] + 0.6, sh_[1] + 1.42)
        elif side > 0:                                          # coucou : une main qui salue
            hand = (sh_[0] + 0.98, sh_[1] + 0.98)
        else:
            hand = (sh_[0] - 0.2, sh_[1] - 1.5)
        l1, l2 = R["UpperArm"] * kb, R["Forearm"] * kb
        e1, e2 = (sp.two_bone(*sh_, *hand, l1, l2, b) for b in (-1, 1))
        elbow = e1 if side * e1[0] >= side * e2[0] else e2
        bras.append((side, sh_, elbow, hand, sp.angle_deg(*sh_, *elbow), sp.angle_deg(*elbow, *hand)))

    # Corps proposé : le haut du bras passe sous la tête et se fond dans l'épaule ; l'avant-bras reste devant.
    def haut_du_bras():
        for side, sh_, elbow, hand, ra, rb in bras:
            pose_piece(c, "upperArm", sh_, ra, side < 0, kb)
            if nat and vu("haut"):
                # Le dessus de l'épaule se fond dans le buste ; il reste un pli sous le bras.
                fondre(sh_, 0.36, ("torso", torse), ("upperArm", sh_, ra, side < 0, kb), pente=(sh_[1] + 0.02, sh_[1] - 0.27))

    if nat and vu("bras"):
        haut_du_bras()
    if vu("tete"):
        hs = sp.PPU * R["HeadSize"] / sp.load(f"layers/{hk}_back.png").width
        tilt = max(-6, min(6, angle * 0.15))
        for layer in (f"layers/{hk}_back.png", f"faces/{expr}.png", f"layers/{hk}_front.png"):
            c.sprite(sp.load(layer), x0, g + R["HeadY"] - squash, scale=hs, rot=tilt)
        if pose == "planche" and coussin:
            c.sprite(part("cushion"), *pivot, pivot=(P["cushion"][0], P["cushion"][1] - 0.08 * sp.PART_PPU), scale=s, rot=-angle)
    if vu("bras"):
        if not nat:
            haut_du_bras()
        for side, sh_, elbow, hand, ra, rb in bras:
            pose_piece(c, "forearm", elbow, rb, False, kb)
            fondre(elbow, 0.3, ("upperArm", sh_, ra, side < 0, kb), ("forearm", elbow, rb, False, kb))
    hands = [(hand, side, rb) for side, sh_, elbow, hand, ra, rb in bras]
    if mains and vu("bras"):
        for hand, side, fa in hands:
            rot = -angle if pose == "planche" else fa - 90
            c.sprite(part("hand"), *hand, pivot=P["hand"][:2], scale=s, rot=rot, flipx=side < 0)
    return pivot, along, hands


# ---------------------------------------------------------------------------------------------------------------------
# Corps « d'un seul tenant » : les pièces sont posées en aplats (Exports/art/perso_uni, membres sans trait), puis le
# contour et l'ombre sont calculés sur l'ensemble. Une articulation ne laisse donc ni trait ni changement de teinte :
# le bras sort de l'épaule, le coude et le genou plient sans coupure, la main prolonge le poignet.
# Dans le jeu : même principe avec deux images par pièce (trait dessous, aplat dessus) et l'ombre calculée par un shader.
LUMIERE = (0.07, 0.10)      # l'ombre tombe en bas à droite (unités monde) : lumière en haut à gauche, la même partout
EPAULE = (0.24, 0.54)       # autour de l'épaule : fondu complet jusqu'à 0,24 unité, trait du bras revenu à 0,54


def _dedans(alpha):
    """Distance (en pixels) de chaque point au bord de la forme, mesurée au double de la taille pour un bord net."""
    h, w = alpha.shape
    gros = np.asarray(Image.fromarray((alpha * 255).astype("uint8")).resize((w * 3, h * 3), Image.BICUBIC), np.float32)
    gros = ndimage.gaussian_filter(gros, 1.2) > 127
    return ndimage.distance_transform_edt(gros).reshape(h, 3, w, 3).mean((1, 3)) / 3


def _sur(dessous, dessus):
    """Pose un calque RGBA (0 à 1, non prémultiplié) sur un autre."""
    a = dessus[..., 3:4]
    out = dessous.copy()
    na = a + dessous[..., 3:4] * (1 - a)
    out[..., :3] = np.where(na > 1e-6, (dessus[..., :3] * a + dessous[..., :3] * dessous[..., 3:4] * (1 - a)) / np.maximum(na, 1e-6), 0)
    out[..., 3:4] = na
    return out


def _ombre(d):
    """Ombre (bas, droite) et liseré de lumière (haut, gauche) d'une forme, d'après la distance à son bord."""
    k = TRAIT * sp.PPU
    plein = np.clip(d - k, 0, 1)
    dx, dy = LUMIERE[0] * sp.PPU, LUMIERE[1] * sp.PPU
    flou = ndimage.gaussian_filter(plein, 0.06 * sp.PPU)
    ombre = plein * np.clip(1 - ndimage.shift(flou, (-dy, -dx), order=1), 0, 1) ** 1.3
    fin = ndimage.gaussian_filter(plein, 0.025 * sp.PPU)
    clair = plein * np.clip(1 - ndimage.shift(fin, (dy * 0.45, dx * 0.45), order=1), 0, 1)
    return ombre, clair


def _teinte(rgb, ombre, clair):
    """Applique l'ombre et la lumière du jeu (Rgba.Shadow, Rgba.Light) sur des aplats."""
    sombre = (rgb * 0.8) * 0.88 + np.array([70, 60, 130], np.float32) / 255 * 0.12
    lum = (rgb + (1 - rgb) * 0.35) * 0.9 + np.array([255, 245, 220], np.float32) / 255 * 0.1
    out = rgb + (sombre - rgb) * (ombre[..., None] * 0.9)
    return out + (lum - out) * (clair[..., None] * 0.4)


def _trait(calque, d, masque):
    """Trace le contour : la couleur du trait vient de l'aplat juste à l'intérieur (Rgba.Outline)."""
    k = TRAIT * sp.PPU
    gy, gx = np.gradient(ndimage.gaussian_filter(d, 1.2))
    n = np.maximum(np.hypot(gx, gy), 1e-3)
    yy, xx = np.mgrid[0:d.shape[0], 0:d.shape[1]].astype(np.float32)
    pos = [yy + gy / n * (k + 3), xx + gx / n * (k + 3)]
    fond = np.stack([ndimage.map_coordinates(calque[..., i], pos, order=1, mode="nearest") for i in range(3)], -1)
    encre = fond * 0.42 * 0.65 + np.array([40, 25, 60], np.float32) / 255 * 0.35
    out = calque.copy()
    out[..., :3] += (encre - out[..., :3]) * masque[..., None]
    return out


def _ligne(d):
    """Masque du trait : la bande de TRAIT unité le long du bord."""
    return np.clip(TRAIT * sp.PPU + 0.5 - d, 0, 1)


def _meme_couleur(a, b, seuil=40):
    """Deux pièces de la même couleur moyenne (le haut d'un pantalon et la jambe) ?"""
    def moy(im):
        x = np.asarray(im.convert("RGBA"), dtype=np.float32)
        m = x[..., 3] > 250
        return x[..., :3][m].mean(0) if m.any() else np.zeros(3)
    return float(np.abs(moy(a) - moy(b)).sum()) < seuil


def perso_uni(c, head, corps, expr="Happy", angle=0.0, squash=0.05, pose="planche", x0=0.0, ombre=True, coussin=True, avant_mains=None):
    """Le personnage d'un seul tenant, dessiné sur le Canvas c. Mêmes poses que perso().
    avant_mains(c) : ce qui passe entre les bras et les mains (la planche)."""
    body = f"perso_uni/{corps}"
    P = json.load(open(os.path.join(sp.ART, f"{body}/pivots.json")))
    part = lambda k: sp.load(f"{body}/{k}.png")
    R = dict(sp.RIG, **NAT)
    s = sp.PPU / sp.PART_PPU
    g = sp.GROUND_Y
    hk = f"{head:02}" if isinstance(head, int) else head
    kb = 1.0 if pose == "planche" else BRAS_REPOS
    kj = 1.0 if pose == "planche" else JAMBES_REPOS
    repos = pose != "planche"
    if ombre:
        sh = Image.new("RGBA", (400, 120), (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([20, 20, 380, 100], fill=(30, 20, 60, 90))
        c.sprite(sh.filter(ImageFilter.GaussianBlur(14)), x0, g + 0.05, scale=sp.PPU * 2.4 / 400)
    pivot = (x0, g + R["PivotHeight"] - squash)
    rad = math.radians(-angle)
    along = (math.cos(rad), math.sin(rad))
    below = (math.sin(rad) * R["HandBelow"], -math.cos(rad) * R["HandBelow"])

    # Zone de travail autour du personnage.
    l, t = sp.to_px(x0 - 3.7, g + 6.9)
    r, b = sp.to_px(x0 + 3.7, g - 0.5)
    zone = (max(0, int(l)), max(0, int(t)), min(c.img.width, int(r)), min(c.img.height, int(b)))

    def calque(dessine, bord=None):
        cv = sp.Canvas(Image.new("RGBA", c.img.size, (0, 0, 0, 0)))
        dessine(cv)
        arr = np.asarray(cv.img.crop(zone), np.float32) / 255
        # Les pixels du bord prennent la couleur du pixel plein le plus proche : aucune frange là où deux pièces se
        # recouvrent. bord : pour une pièce sans trait, on repart de quelques pixels à l'intérieur (le redimensionnement
        # laisse un fin liseré plus clair le long du bord).
        if bord is None:        # une pièce qui a son trait (main, short, chaussure) reste telle quelle
            return arr
        plein = ndimage.binary_erosion(arr[..., 3] > 0.97, iterations=bord)
        if plein.any():
            iy, ix = ndimage.distance_transform_edt(~plein, return_distances=False, return_indices=True)
            arr[..., :3] = arr[iy, ix, :3]
        return arr

    def piece(k, at, rot=0.0, flip=False, repos=False):
        im = part(k + "_repos" if repos else k)     # hors partie : la pièce dessinée à sa longueur de repos
        return calque(lambda cv: cv.sprite(im, *at, pivot=P[k][:2], scale=s, rot=rot, flipy=flip), 3)

    def image_(k, at, rot=0.0, flipx=False, bord=None):
        return calque(lambda cv: cv.sprite(part(k), *at, pivot=P[k][:2], scale=s, rot=rot, flipx=flipx), bord)

    def pose_(arr, masque=None):
        a = arr if masque is None else np.concatenate([arr[..., :3], arr[..., 3:4] * masque[..., None]], -1)
        c.img.alpha_composite(Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype("uint8"), "RGBA"), (zone[0], zone[1]))

    def bloc(arr):
        """Une pièce qui a déjà son trait (buste, short, chaussure) : elle ne reçoit que l'ombre commune."""
        out = arr.copy()
        out[..., :3] = _teinte(arr[..., :3], *_ombre(_dedans(arr[..., 3])))
        return out

    def rond(at, r0, r1):
        px, py = sp.to_px(*at)
        yy, xx = np.mgrid[zone[1]:zone[3], zone[0]:zone[2]].astype(np.float32)
        tt = np.clip((r1 * sp.PPU - np.hypot(xx - px, yy - py)) / ((r1 - r0) * sp.PPU), 0, 1)
        return tt * tt * (3 - 2 * tt)

    def pantalon_uni(modele, couleur, jambes):
        """Le pantalon d'une seule forme, de la taille aux chevilles : un seul contour, une seule ombre, aucune
        couture à la hanche ni au genou. jambes : [(côté, hanche, genou, cheville)] en unités monde.
        Les détails de chaque modèle (bande du jogging, coutures du jean, pli du pantalon) suivent la forme."""
        hh, ww = zone[3] - zone[1], zone[2] - zone[0]
        yy, xx = np.mgrid[0:hh, 0:ww].astype(np.float32)
        u = sp.PPU
        px = lambda pt: (sp.to_px(*pt)[0] - zone[0], sp.to_px(*pt)[1] - zone[1])

        def segment(a_, b_, ra, rb):
            (ax, ay), (bx, by) = px(a_), px(b_)
            ex, ey = bx - ax, by - ay
            t = np.clip(((xx - ax) * ex + (yy - ay) * ey) / max(ex * ex + ey * ey, 1e-6), 0, 1)
            nx, ny = ax + t * ex, ay + t * ey
            return np.hypot(xx - nx, yy - ny) - (ra + (rb - ra) * t) * u, t, nx

        def fondu(d1, d2, k):
            h = np.clip(0.5 + 0.5 * (d2 - d1) / k, 0, 1)
            return d2 + (d1 - d2) * h - k * h * (1 - h)

        r_h, r_g, r_c = PANTALON[modele]
        taille = g + R["ShortsY"] - squash + 0.42
        d, infos = None, []
        for side, hip, knee, ankle in jambes:
            dc, _, nxc = segment(hip, knee, r_h, r_g)
            dt, tt, nxt = segment(knee, ankle, r_g, r_c)
            dj = fondu(dc, dt, 0.1 * u)
            infos.append((side, dj, tt, np.where(dc < dt, nxc, nxt), dt < dc))
            d = dj if d is None else np.minimum(d, dj)
        # Le bassin : de la taille aux hanches, fondu dans les cuisses.
        hy = px((x0, jambes[0][1][1]))[1]
        ty = px((x0, taille))[1]
        cxp = px((x0, 0))[0]
        qx = np.abs(xx - cxp) - (R["HipX"] + r_h - 0.03) * u
        qy = np.abs(yy - (ty + hy) / 2) - (hy - ty) / 2 - 0.02 * u
        bassin = np.minimum(np.maximum(qx, qy), 0) + np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) - 0.03 * u
        d = fondu(d, bassin, 0.09 * u)
        # Sous le haut, le pantalon ne dépasse jamais du vêtement : la hanche s'évase seulement en dessous.
        d = np.maximum(d, np.abs(xx - cxp) - (0.5 * u + np.maximum(0, yy - (hy - 0.2 * u)) * 0.9))
        alpha = np.clip(0.5 - d, 0, 1)
        # Ourlet droit au-dessus de chaque cheville (le pantalon tombe sur la chaussure).
        for (side, hip, knee, ankle), (_, dj, tt, _, _) in zip(jambes, infos):
            oy = px((ankle[0], ankle[1] + OURLET))[1]
            alpha *= np.where(dj < 0.04 * u, np.clip(oy - yy + 0.5, 0, 1), 1)
        base = np.array([int(couleur[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255
        rgb = np.broadcast_to(base, (hh, ww, 3)).copy()
        clair = float(base @ np.array([0.299, 0.587, 0.114], np.float32)) > 0.6
        bande_c = base * 0.6 if clair else np.ones(3, np.float32)
        encre = base * 0.42 * 0.65 + np.array([40, 25, 60], np.float32) / 255 * 0.35

        def peint(masque, coul, force=1.0):
            rgb[...] = rgb + (np.asarray(coul, np.float32) - rgb) * (np.clip(masque, 0, 1) * force)[..., None]

        bord = _dedans(alpha)                       # distance au bord, vers l'intérieur
        sous_taille = np.clip((yy - ty) / (0.18 * u) - 1, 0, 1)
        ceinture = np.clip((ty + 0.16 * u - yy) + 0.5, 0, 1)
        for (side, hip, knee, ankle), (_, dj, tt, nx, tibia) in zip(jambes, infos):
            ici = np.clip(0.5 - dj, 0, 1)
            dehors = (side * (xx - nx) > 0)
            bas = tibia & (tt > 0.5)
            oy = px((ankle[0], ankle[1] + OURLET))[1]
            if modele == "Joggers":
                # Bande latérale : elle suit le bord extérieur, d'un seul trait de la hanche à la cheville.
                peint(ici * dehors * sous_taille * np.clip(1 - np.abs(bord - 0.085 * u) / (0.02 * u), 0, 1) * 2, bande_c)
                # Bas resserré : bord-côte.
                cote = ici * np.clip((yy - (oy - 0.13 * u)) + 0.5, 0, 1)
                peint(cote, base * 0.86)
                peint(cote * (np.abs(((xx - nx) / u + 5) % 0.055 - 0.0275) < 0.006), encre, 0.4)
                peint(ici * np.clip(1 - np.abs(yy - (oy - 0.13 * u)) / (0.008 * u), 0, 1), encre, 0.5)
            elif modele == "Jeans":
                # Couture le long du bord extérieur, revers plus clair en bas.
                peint(ici * dehors * sous_taille * np.clip(1 - np.abs(bord - 0.075 * u) / (0.007 * u), 0, 1), COUTURE, 0.9)
                revers = ici * np.clip((yy - (oy - 0.1 * u)) + 0.5, 0, 1)
                peint(revers, base + (1 - base) * 0.22)
                peint(ici * np.clip(1 - np.abs(yy - (oy - 0.1 * u)) / (0.009 * u), 0, 1), encre, 0.6)
                peint(revers * np.clip(1 - np.abs(yy - (oy - 0.05 * u)) / (0.005 * u), 0, 1), COUTURE, 0.8)
            else:
                # Pli du pantalon, au milieu de chaque jambe.
                peint(ici * sous_taille * np.clip(1 - np.abs(xx - nx) / (0.006 * u), 0, 1), encre, 0.38)
        # Braguette, puis ceinture selon le modèle.
        peint(np.clip(1 - np.abs(xx - cxp) / (0.008 * u), 0, 1) * ((yy > ty + 0.17 * u) & (yy < hy + 0.04 * u)), encre, 0.45)
        if modele == "Joggers":
            peint(ceinture, base * 0.86)
            peint(ceinture * (np.abs(((xx - cxp) / u + 5) % 0.06 - 0.03) < 0.006), encre, 0.3)
            for sg in (-1, 1):
                sx = cxp + sg * 0.07 * u
                peint((np.abs(xx - sx - sg * (yy - ty) * 0.12) < 0.016 * u) & (yy > ty + 0.1 * u) & (yy < ty + 0.36 * u), np.ones(3))
        elif modele == "Jeans":
            peint(np.clip(1 - np.abs(yy - (ty + 0.13 * u)) / (0.006 * u), 0, 1), COUTURE, 0.9)
            for sg in (-1, 1):   # poches arrondies
                rr = np.hypot(xx - (cxp + sg * (R["HipX"] + r_h) * u), yy - ty)
                peint(np.clip(1 - np.abs(rr - 0.27 * u) / (0.007 * u), 0, 1) * (yy > ty + 0.13 * u), COUTURE, 0.9)
            peint(np.clip(0.04 * u - np.hypot(xx - cxp, yy - (ty + 0.07 * u)) + 0.5, 0, 1), np.array([201, 162, 39], np.float32) / 255)
        else:
            peint(np.clip(0.5 - np.abs(yy - (ty + 0.07 * u)) + 0.05 * u, 0, 1), np.array([58, 42, 32], np.float32) / 255)
            boucle = (np.abs(xx - cxp) < 0.07 * u) & (np.abs(yy - (ty + 0.07 * u)) < 0.06 * u)
            trou = (np.abs(xx - cxp) < 0.035 * u) & (np.abs(yy - (ty + 0.07 * u)) < 0.025 * u)
            peint(boucle & ~trou, np.array([173, 181, 189], np.float32) / 255)
        j = np.concatenate([rgb, alpha[..., None]], -1)
        j[..., :3] = _teinte(j[..., :3], *_ombre(bord))
        return _trait(j, bord, _ligne(bord))

    # Bas du corps. Pantalon (le short a la couleur des jambes) : le short d'abord, puis les jambes qui le prolongent,
    # sans couture à la hanche ; short sur jambes nues : les jambes d'abord, le short par-dessus (son ourlet reste).
    chemin = os.path.join(sp.ART, f"{body}/tenue.json")
    tenue = json.load(open(chemin)) if os.path.exists(chemin) else {}
    uni = tenue.get("bas") in PANTALON and tenue.get("haut") not in ("Robe", "Dress", "Suit")
    if uni:
        jambes = []
        for side in (-1, 1):
            hip = (x0 + side * R["HipX"], g + R["HipY"] - squash)
            ankle = (x0 + side * (R["AnkleX"] if pose == "planche" else CHEVILLE_REPOS), g + R["AnkleY"])
            knee = sp.two_bone(*hip, *ankle, R["Thigh"] * kj, R["Shin"] * kj, 1 if side > 0 else -1)
            jambes.append((side, hip, knee, ankle))
            pose_(bloc(image_("shoe", ankle, flipx=side < 0)))
        pose_(pantalon_uni(tenue["bas"], tenue["couleur"], jambes))
    short_ = bloc(image_("shorts", (x0, g + R["ShortsY"] - squash)))
    pantalon = _meme_couleur(part("thigh_repos" if repos else "thigh"), part("shorts"))
    if pantalon and not uni:
        pose_(short_)
        d_short = _dedans(short_[..., 3])
    for side in (() if uni else (-1, 1)):
        hip = (x0 + side * R["HipX"], g + R["HipY"] - squash)
        # Hors partie, debout : jambes presque droites, pieds sous les hanches (un léger écart, pas de jambes arquées).
        ankle = (x0 + side * (R["AnkleX"] if pose == "planche" else CHEVILLE_REPOS), g + R["AnkleY"])
        knee = sp.two_bone(*hip, *ankle, R["Thigh"] * kj, R["Shin"] * kj, 1 if side > 0 else -1)
        j = _sur(piece("thigh", hip, sp.angle_deg(*hip, *knee), False, repos), piece("shin", knee, sp.angle_deg(*knee, *ankle), False, repos))
        if pantalon:   # dans le short, la jambe s'efface (on voit le short) ; près de son bord, elle cache l'ourlet
            j[..., 3] *= 1 - np.clip((d_short - 9) / 3, 0, 1)
            # Le pantalon tombe par-dessus la chaussure : ourlet droit juste au-dessus de la cheville.
            ourlet = sp.to_px(ankle[0], ankle[1] + OURLET)[1] - zone[1]
            rangs = np.arange(j.shape[0], dtype=np.float32)[:, None]
            j[..., 3] *= np.clip(ourlet - rangs + 0.5, 0, 1)
        d = _dedans(j[..., 3])
        j[..., :3] = _teinte(j[..., :3], *_ombre(d))
        ligne = _ligne(d)
        if pantalon:   # pas de trait sur le haut de la cuisse, à l'intérieur du short
            ligne = ligne * (1 - np.clip(d_short - 3, 0, 1))
        if pantalon:
            # Pantalon : la chaussure entière d'abord, la jambe du pantalon par-dessus (elle couvre le haut de la tige).
            pose_(bloc(image_("shoe", ankle, flipx=side < 0)))
            pose_(_trait(j, d, ligne))
        else:
            # Jambe nue ou chaussette : elle entre dans la chaussure (arrière du col dessous, avant par-dessus).
            if "shoe_back" in P:
                pose_(bloc(image_("shoe_back", ankle, flipx=side < 0)))
            pose_(_trait(j, d, ligne))
            pose_(bloc(image_("shoe_front" if "shoe_front" in P else "shoe", ankle, flipx=side < 0)))
    if not pantalon and not uni:
        pose_(short_)

    # Bras : où va chaque main selon la pose. Le coude plie toujours vers l'extérieur.
    torse_at = (x0, g + R["TorsoY"] - squash)
    torse = image_("torso", torse_at, bord=3)
    bras = []
    for side in (-1, 1):
        sh_ = (x0 + side * R["ShoulderX"], g + R["ShoulderY"] - squash)
        if pose == "planche":
            hand = (pivot[0] + side * along[0] * R["HandReach"] + below[0], pivot[1] + side * along[1] * R["HandReach"] + below[1])
        elif pose == "bas":
            hand = (sh_[0] + side * 0.2, sh_[1] - 1.5)
        elif pose == "fier" or (pose in ("joie", "hanche") and side < 0):   # les poings sur les hanches
            hand = (x0 + side * 0.6, g + 1.98)
        elif pose == "joie":                                    # un poing levé
            hand = (sh_[0] + 0.6, sh_[1] + 1.42)
        elif pose == "droit":                                   # debout, droit, les bras le long du corps (pose de base)
            hand = (sh_[0] + side * 0.08, sh_[1] - 1.57)
        elif pose == "victoire":                                # les deux poings levés en V
            hand = (sh_[0] + side * 0.62, sh_[1] + 1.36)
        elif pose == "muscles":                                 # il montre ses biceps
            hand = (sh_[0] + side * 0.74, sh_[1] + 0.74)
        elif pose == "bof":                                     # il hausse les épaules, les mains ouvertes
            hand = (sh_[0] + side * 0.74, sh_[1] - 0.3)
        elif pose == "reflexion":                               # une main au menton, l'autre bras le long du corps
            hand = (x0 + 0.2, g + 3.42) if side > 0 else (sh_[0] - 0.08, sh_[1] - 1.57)
        elif pose == "hanche":                                  # une main à la hanche, l'autre bras détendu
            hand = (sh_[0] + 0.3, sh_[1] - 1.44)
        elif pose == "detendu":                                 # les bras détendus, un peu écartés du corps
            hand = (sh_[0] + side * (0.3 if side > 0 else 0.24), sh_[1] - (1.44 if side > 0 else 1.49))
        elif pose == "croises":                                 # les bras croisés sur la poitrine
            hand = (x0 - side * 0.34, g + 2.6 + (0.06 if side > 0 else 0.0))
        elif side > 0:                                          # coucou : une main qui salue
            hand = (sh_[0] + 0.98, sh_[1] + 0.98)
        else:
            hand = (sh_[0] - 0.2, sh_[1] - 1.5)
        l1, l2 = R["UpperArm"] * kb, R["Forearm"] * kb
        e1, e2 = (sp.two_bone(*sh_, *hand, l1, l2, bb) for bb in (-1, 1))
        coude_bas = pose in ("croises", "bof") or (pose == "reflexion" and side > 0)
        if coude_bas:                                           # le coude tombe vers le bas, pas vers l'extérieur
            elbow = e1 if e1[1] <= e2[1] else e2
        if not coude_bas:
            elbow = e1 if side * e1[0] >= side * e2[0] else e2
        ra, rb = sp.angle_deg(*sh_, *elbow), sp.angle_deg(*elbow, *hand)
        haut = piece("upperArm", sh_, ra, side < 0, repos)
        avant = piece("forearm", elbow, rb, False, repos)
        main = image_("hand", hand, -angle if pose == "planche" else rb - 90, flipx=side < 0)
        # Le poignet : le trait de la main s'efface là où elle recouvre l'intérieur de l'avant-bras.
        px, py = sp.to_px(*hand)
        ex, ey = sp.to_px(*elbow)
        n = max(1e-3, math.hypot(ex - px, ey - py))
        yy, xx = np.mgrid[zone[1]:zone[3], zone[0]:zone[2]].astype(np.float32)
        vers_coude = ((xx - px) * (ex - px) + (yy - py) * (ey - py)) / n
        poignet = np.clip(_dedans(avant[..., 3]) - 1.5, 0, 1) * np.clip((vers_coude - 0.105 * sp.PPU) / 1.5, 0, 1)
        main_ = main.copy()
        main_[..., 3] *= 1 - poignet
        m = _sur(_sur(haut, avant), main_)
        # Le bras seul, puis le bras et le buste ensemble : près de l'épaule c'est l'ensemble qui compte.
        d1 = _dedans(np.maximum(m[..., 3], main[..., 3]))
        d2 = _dedans(np.maximum(np.maximum(m[..., 3], main[..., 3]), torse[..., 3]))
        w = rond(sh_, *EPAULE)
        o1, c1 = _ombre(d1)
        o2, c2 = _ombre(d2)
        m[..., :3] = _teinte(m[..., :3], o1 + (o2 - o1) * w, c1 + (c2 - c1) * w)
        l1_, l2_ = _ligne(d1), _ligne(d2)
        # La main garde son propre trait (plus fin, avec les doigts).
        m = _trait(m, d1, (l2_ + (l1_ - l2_) * (1 - w)) * (1 - main_[..., 3]))
        bras.append((m, avant[..., 3], main[..., 3], sh_, w))

    # Buste : son ombre tient compte des bras qui en sortent.
    ens = torse[..., 3]
    for m, _, _, _, w in bras:
        ens = np.maximum(ens, m[..., 3] * w)
    t_ = torse.copy()
    t_[..., :3] = _teinte(torse[..., :3], *_ombre(_dedans(ens)))
    dt = _dedans(torse[..., 3])
    pose_(_trait(t_, dt, _ligne(dt)))
    for m, *_ in bras:
        pose_(m)
    # Tête, devant les épaules ; les avant-bras et les mains repassent devant elle.
    hs = sp.PPU * R["HeadSize"] / sp.load(f"layers/{hk}_back.png").width
    tilt = max(-6, min(6, angle * 0.15))
    for layer in (f"layers/{hk}_back.png", f"faces/{expr}.png", f"layers/{hk}_front.png"):
        c.sprite(sp.load(layer), x0, g + R["HeadY"] - squash, scale=hs, rot=tilt)
    if pose == "planche" and coussin:
        pose_(bloc(calque(lambda cv: cv.sprite(part("cushion"), *pivot, pivot=(P["cushion"][0], P["cushion"][1] - 0.08 * sp.PART_PPU), scale=s, rot=-angle))))
    # Bras croisés : la main gauche reste cachée sous le bras droit, seul le bras droit repasse devant.
    for m, av, ma, *_ in (bras[1:] if pose == "croises" else bras):
        pose_(m, av if avant_mains else np.maximum(av, ma))
    if avant_mains:
        avant_mains(c, pivot)
        for m, av, ma, *_ in bras:
            pose_(m, ma)
    return pivot, along


def planche_et_poids(c, pivot, angle, poids=None):
    """La planche du jeu, et ses poids : liste de (valeur, position le long de la planche, étage)."""
    center, al, nm = sp.plank(c, pivot, angle, 6.3)
    th = 0.32
    for v, lx, sur in poids or ():
        y = th / 2 + sp.body_half_height(v) + sum(2 * sp.body_half_height(u) for u in sur)
        x, yy = sp.on_plank(center, al, nm, lx, y)
        sp.weight(c, v, x, yy, rot=-angle)


def image(head, corps, crop=True, planche=False, angle=0.0, uni=False, **kw):
    """Un personnage sur fond transparent, recadré sur ses pixels."""
    c = sp.Canvas(Image.new("RGBA", (sp.W, sp.H), (0, 0, 0, 0)))
    if uni:
        kw.pop("nat", None)
        if planche:
            kw["pose"] = "planche"
        poids = kw.pop("poids", None)
        perso_uni(c, head, corps, angle=angle, avant_mains=(lambda cv, pivot: planche_et_poids(cv, pivot, angle, poids)) if planche else None, **kw)
    elif planche:
        kw.pop("pose", None)
        # La planche passe derrière les mains : le personnage d'abord sans mains, la planche, puis les mains.
        pivot, along, hands = perso(c, head, corps, angle=angle, pose="planche", mains=False, **kw)
        sp.plank(c, pivot, angle, 6.3)
        nat = kw.get("nat", False)
        body = f"{'perso_nat' if nat else 'perso'}/{corps}"
        P = json.load(open(os.path.join(sp.ART, f"{body}/pivots.json")))
        for hand, side, _ in hands:
            c.sprite(sp.load(f"{body}/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=-angle, flipx=side < 0)
    else:
        perso(c, head, corps, angle=angle, **kw)
    return c.img.crop(c.img.getbbox()) if crop else c.img
