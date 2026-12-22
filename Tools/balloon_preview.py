"""Film de la montgolfière du 128 : reproduit l'animation de Effects.BalloonFlight (mêmes formules) image par image.

Usage : python3 Tools/balloon_preview.py <dossier des pièces (env.png, basket.png, flame.png)> <dossier art> <sortie.png>
Garder synchronisé avec Runtime/Game/Effects.cs (BalloonFlight).
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

PIECES, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
sys.argv = [sys.argv[0], ART, "/tmp", "rien"]
import scene_preview as sp  # noqa: E402

H = 3.6                      # ArtCache.BalloonHeight
THROAT, BURNER = 0.335, 0.252  # BalloonArtist.ThroatY / BurnerY
INFLATE, HOVER = 0.5, 0.65
PPU = 78                     # pixels par unité du monde
FW, FH = 400, 720
ENV, BASKET, FLAME = (Image.open(f"{PIECES}/{n}.png").convert("RGBA") for n in ("env", "basket", "flame"))
N = ENV.width


def back(k):
    k -= 1
    return 1 + k * k * (2.7 * k + 1.7)


def clamp01(v):
    return max(0.0, min(1.0, v))


def lerp(a, b, k):
    return a + (b - a) * k


def piece(img, scale_x, scale_y, rot, pivot):
    """Met une pièce à l'échelle puis la tourne autour de `pivot` (dans le cadre normalisé, y vers le haut)."""
    w, h = max(1, int(N * scale_x)), max(1, int(N * scale_y))
    im = img.resize((w, h), Image.LANCZOS)
    px, py = pivot[0] * w, (1 - pivot[1]) * h
    big = Image.new("RGBA", (w * 3, h * 3), (0, 0, 0, 0))
    big.alpha_composite(im, (w, h))
    big = big.rotate(rot, resample=Image.BICUBIC, center=(w + px, h + py))
    return big, (w + px, h + py)


def frame(t, seed):
    rnd = random.Random(seed)
    img = sp.load("scene/sky0.png").resize((FW, FH), Image.BICUBIC)
    for i, (cx, cy, w) in enumerate(((90, 520, 150), (330, 380, 120), (120, 200, 110))):
        c = sp.load(f"scene/cloud0_{i}.png")
        c = c.resize((w, int(c.height * w / c.width)), Image.LANCZOS)
        img.alpha_composite(c, (cx - w // 2, cy))
    u = max(0.0, t - INFLATE - HOVER)
    g = clamp01(t / INFLATE)
    sx = lerp(0.2, 1, back(clamp01(g * 1.25)))
    sy = lerp(0.1, 1, back(g))
    far = lerp(1, 0.78, clamp01(u / 3.2))
    sx, sy = sx * far, sy * far
    bob = math.sin((t - INFLATE) * 7) * 0.06 * clamp01(1 - u) if t > INFLATE else 0
    sway = clamp01(u * 0.9)
    y = clamp01((t - INFLATE) / HOVER) * 0.25 + bob + u * u * 1.25 + u * 0.5
    x = math.sin(u * 1.9) * 0.5 * sway
    tilt = -math.cos(u * 1.9) * 6 * sway
    swing = math.sin(u * 1.9 - 1.1) * 11 * sway + math.sin(t * 9) * 2 * clamp01(1 - u)
    roar = t > INFLATE * 0.6 and (u < 0.5 or (u % 1.3) < 0.5)
    flame = 1.0 if roar else 0.25

    k = PPU * H / N                         # pixels écran par pixel d'image
    ox, oy = FW / 2 + x * PPU, FH - 90 - y * PPU   # le fond de la nacelle
    # Centre du cadre : H * 0.44 au-dessus de l'origine, le long de l'axe incliné.
    a = math.radians(tilt)
    cxs, cys = ox - math.sin(a) * H * 0.44 * PPU * sy, oy - math.cos(a) * H * 0.44 * PPU * sy

    if flame > 0.5 and g > 0.5:
        glow = Image.new("RGBA", (FW, FH), (0, 0, 0, 0))
        r = 2.6 * PPU * sx
        ImageDraw.Draw(glow).ellipse((cxs - r, cys - H * 0.14 * PPU - r, cxs + r, cys - H * 0.14 * PPU + r), fill=(255, 230, 150, 60))
        img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(40)))

    def put(src, rot, pivot, fx=1.0, fy=1.0):
        im, (px, py) = piece(src, k * sx * fx, k * sy * fy, rot, pivot)
        # Position du pivot à l'écran : décalage depuis le centre du cadre, tourné de l'inclinaison.
        dx, dy = (pivot[0] - 0.5) * H * PPU * sx, (pivot[1] - 0.5) * H * PPU * sy
        sxp = cxs + dx * math.cos(a) - dy * math.sin(a) * -1 * 0 + dy * math.sin(-a)
        syp = cys - dy * math.cos(a) + dx * math.sin(-a) * -1
        img.alpha_composite(im, (int(sxp - px), int(syp - py)))

    put(BASKET, tilt + swing, (0.5, THROAT))
    put(FLAME, tilt + swing, (0.5, BURNER), lerp(0.7, 1.35, flame), lerp(0.5, 1.9, flame))
    put(ENV, tilt, (0.5, 0.5))
    if g >= 1:
        lab = Image.new("RGBA", (FW, FH), (0, 0, 0, 0))
        ly = cys - H * 0.27 * PPU * sy
        sp.title(lab, "128", (int(cxs - 90), int(ly - 34), int(cxs + 90), int(ly + 34)), int(50 * far))
        img.alpha_composite(lab.rotate(tilt, resample=Image.BICUBIC, center=(cxs, cys)))
    over = Image.new("RGBA", (FW, FH), (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    if t < 0.9:
        for i in range(9):
            ang = i / 9 * math.tau
            r = 20 + t * 260
            px, py = FW / 2 + math.cos(ang) * r * 0.5, FH - 100 - abs(math.sin(ang)) * t * 60
            s = 18 * (1 + t)
            d.ellipse((px - s, py - s, px + s, py + s), fill=(255, 255, 255, int(150 * (1 - t / 0.9))))
    if u > 0:
        for i in range(int(min(u, 1.0) / 0.07) + 6):
            age = i * 0.07
            if age > min(u, 0.9):
                break
            uu = u - age
            px = FW / 2 + math.sin(uu * 1.9) * 0.5 * clamp01(uu * 0.9) * PPU + rnd.uniform(-22, 22)
            py = FH - 90 - (uu * uu * 1.25 + uu * 0.5 + 0.25) * PPU + age * 60 + age * age * 110
            s = 9 * (1 - age / 0.95)
            col = (255, 217, 90, 255) if i % 2 else (255, 255, 255, 255)
            d.polygon((px, py - s, px + s * 0.3, py, px, py + s, px - s * 0.3, py), fill=col)
            d.polygon((px - s, py, px, py - s * 0.3, px + s, py, px, py + s * 0.3), fill=col)
    img.alpha_composite(over.filter(ImageFilter.GaussianBlur(1.2)))
    return img


TIMES = (0.12, 0.34, 0.8, 1.55, 2.35, 3.2)
sheet = Image.new("RGB", (FW * len(TIMES) + 10 * (len(TIMES) - 1), FH), "white")
for i, t in enumerate(TIMES):
    sheet.paste(frame(t, i).convert("RGB"), (i * (FW + 10), 0))
sheet.save(OUT)
print(OUT, sheet.size)
