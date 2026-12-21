"""
Image d'en-tête de la fiche App Store (App Store Connect → version → « En-tête ») : 5244 × 2950 et 3840 × 1646 px.

Même mise en page que l'en-tête d'origine (logo BASCULE à gauche, Basile au centre avec sa planche et ses poids, chalets
du village sur les côtés), mais tout est dessiné en haute définition (Tools/ArtPreview → Exports/art/hd, mascotte trois
fois plus grande) puis RÉDUIT : l'image reste nette en plein écran sur iPad.

  dotnet run --project Tools/ArtPreview -- Exports/art
  python3 Tools/store_header.py Exports/art docs/store/entete
PNG sans transparence (Apple refuse le canal alpha).
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

ART, OUT = sys.argv[1], sys.argv[2]
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402

HD = os.path.join(ART, "hd")
os.makedirs(OUT, exist_ok=True)


def setup(w, h, ppu, ground_frac):
    """Règle le monde de scene_preview sur l'image d'en-tête : taille, échelle, sol, dessins en haute définition."""
    sp.W, sp.H, sp.PPU = w, h, ppu
    sp.ART = HD
    sp.PART_PPU = 160.0 * 3  # pièces de la mascotte exportées trois fois plus grandes
    sp.GROUND_Y = -(ground_frac - 0.5) * h / ppu


def hd(path):
    return Image.open(os.path.join(HD, path)).convert("RGBA")


def backdrop(c, w, h, ground_px):
    """Ciel, soleil, nuages, collines lointaines, collines proches avec les chalets, prairie."""
    img = c.img
    sun = hd("scene/sun0.png")
    s = int(h * 0.36)
    img.alpha_composite(sun.resize((s, s), Image.LANCZOS), (int(w * 0.93 - s / 2), int(h * 0.15 - s / 2)))
    for i, (fx, fy, fw) in enumerate([(0.10, 0.10, 0.13), (0.47, 0.07, 0.10), (0.80, 0.12, 0.09)]):
        cl = hd(f"scene/cloud0_{i}.png")
        cw = int(w * fw)
        img.alpha_composite(cl.resize((cw, cw // 2), Image.LANCZOS), (int(w * fx - cw / 2), int(h * fy)))
    # Collines : l'image fait 5600 de large ; on la pose à la largeur de l'en-tête, sa ligne de crête au-dessus du sol.
    for name, lift, scale in (("far0", 0.05, 1.0), ("near0", 0.02, 1.0)):
        im = hd(f"scene/{name}.png")
        nw = int(w * 1.04 * scale)
        nh = int(im.height * nw / im.width)
        img.alpha_composite(im.resize((nw, nh), Image.LANCZOS), ((w - nw) // 2, int(ground_px - nh + h * lift)))
    gr = hd("scene/ground0.png")
    gw = int(w * 1.02)
    gh = int(gr.height * gw / gr.width)
    img.alpha_composite(gr.resize((gw, gh), Image.LANCZOS), ((w - gw) // 2, int(ground_px - gh * 0.18)))


def basile(c, x0, angle=-6.0, expression="Happy"):
    """Basile, sa planche et ses poids (comme scene_preview.mascot_scene, mais décalé de x0 unités)."""
    pivot, along, hands = sp.mascot(c, x0, angle, 0.06, expression)
    center, al, nm = sp.plank(c, pivot, angle, 6.3)
    th = 0.32
    for v, lx in [(4, -2.45), (2, -1.55), (8, -0.55), (16, 1.05), (1, 2.55)]:
        x, y = sp.on_plank(center, al, nm, lx, th / 2 + sp.body_half_height(v))
        sp.weight(c, v, x, y, rot=-angle)
    x, y = sp.on_plank(center, al, nm, 1.05, th / 2 + 2 * sp.body_half_height(16) + sp.body_half_height(2))
    sp.weight(c, 2, x, y, rot=-angle)
    import json
    P = json.load(open(os.path.join(HD, "mascot/pivots.json")))
    for hand, side in hands:
        c.sprite(hd("mascot/hand.png"), *hand, pivot=P["hand"][:2], scale=sp.PPU / sp.PART_PPU, rot=-angle, flipx=side < 0)


def logo(img, cx, cy, size):
    """BASCULE en lettres de couleur qui se balancent (comme l'accueil du jeu), puis le slogan dans une pastille sombre."""
    colors = ["Primary", "Accent", "Play", "Secondary", "Purple", "Primary", "Accent"]
    step = size * 0.70
    for i, ch in enumerate("BASCULE"):
        lw, lh = int(size * 1.3), int(size * 1.5)
        layer = Image.new("RGBA", (lw, lh), (0, 0, 0, 0))
        sp.title(layer, ch, (0, 0, lw, lh), size, color=sp.rgb(sp.COL[colors[i]]), titre=False)
        layer = layer.rotate(math.sin(i * 0.6) * 6 + 2, resample=Image.BICUBIC)
        x = cx + (i - 3) * step
        y = cy + math.sin(i * 1.2) * size * 0.05
        img.alpha_composite(layer, (int(x - lw / 2), int(y - lh / 2)))
    text = "Garde l'équilibre !"
    fs = int(size * 0.30)
    tw = ImageDraw.Draw(img).textlength(text, font=sp.font(fs))
    pw, ph = tw + fs * 1.4, fs * 1.75
    px, py = cx - pw / 2, cy + size * 0.78
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((px, py + ph * 0.12, px + pw, py + ph * 1.12), ph / 2, fill=(20, 14, 50, 110))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(ph * 0.15)))
    ImageDraw.Draw(img).rounded_rectangle((px, py, px + pw, py + ph), ph / 2, fill=(43, 45, 66, 255))
    sp.title(img, text, (px, py, px + pw, py + ph), fs, color=(255, 255, 255), outline=False)


def header(w, h, name):
    ground_frac = 0.85
    ppu = h * 0.62 / 7.6  # Basile, sa planche et ses poids occupent ~62 % de la hauteur
    setup(w, h, ppu, ground_frac)
    sky = hd("scene/sky0.png").resize((w, h), Image.BICUBIC)
    c = sp.Canvas(sky)
    ground_px = h * ground_frac
    backdrop(c, w, h, ground_px)
    # Basile un peu à droite du centre ; le logo à gauche, sur le ciel.
    basile(c, (w * 0.64 - w / 2) / ppu)
    logo(c.img, w * 0.25, h * 0.36, h * 0.15)
    # Montgolfière du 128 dans le ciel, à droite.
    b = hd("balloon.png")
    bs = int(h * 0.20)
    c.img.alpha_composite(b.resize((bs, bs), Image.LANCZOS).rotate(-8, resample=Image.BICUBIC), (int(w * 0.83), int(h * 0.26)))
    c.img.convert("RGB").save(os.path.join(OUT, name))
    print(name, (w, h))


header(5244, 2950, "entete_5244x2950.png")
header(3840, 1646, "entete_3840x1646.png")
