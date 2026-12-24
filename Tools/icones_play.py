"""
Icônes des achats pour Google Play (1024 × 1024, PNG 32 bits) : Google refuse le texte, les promotions et les logos dans
ces images. Mêmes fonds et mêmes dessins que docs/store/achats, sans bandeau ni pastille.
Usage : python3 Tools/icones_play.py Exports/art docs/store/achats/google
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter
ART, OUT = sys.argv[1], sys.argv[2]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.argv = [sys.argv[0], ART, os.environ.get("TEMP", "."), "rien"]
import scene_preview as sp  # noqa: E402
os.makedirs(OUT, exist_ok=True)
W = 1024


def bg(top, bot, ray=(255, 255, 255), ray_a=0.22, seed=1, glow=(255, 255, 255)):
    img = Image.new("RGBA", (W, W)); d = ImageDraw.Draw(img)
    for y in range(W):
        t = y / (W - 1); d.line((0, y, W, y), fill=tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    side = int(W * 1.7); r = sp.load("ui/rays.png").resize((side, side), Image.LANCZOS)
    lay = Image.new("RGBA", (side, side), ray + (0,)); lay.putalpha(r.getchannel("A").point(lambda v: int(v * ray_a)))
    img.alpha_composite(lay, ((W - side) // 2, int(W * 0.5 - side / 2)))
    g = Image.new("RGBA", (W, W)); ImageDraw.Draw(g).ellipse((162, 162, 862, 862), fill=glow + (110,))
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(120)))
    rnd = random.Random(seed); star = sp.load("ui/icon_Star.png")
    for _ in range(14):
        s = rnd.randint(26, 64); x, y = rnd.randint(20, W - 80), rnd.randint(20, 960)
        if 230 < x < 740 and 200 < y < 800: continue
        st = star.resize((s, s), Image.LANCZOS).rotate(rnd.randint(-25, 25), Image.BICUBIC, expand=True)
        st.putalpha(st.getchannel("A").point(lambda v: int(v * rnd.uniform(0.35, 0.8)))); img.alpha_composite(st, (x, y))
    return img

def put(img, s, cx, cy, w, rot=0, shadow=22):
    k = w / s.width; im = s.resize((int(s.width * k), int(s.height * k)), Image.LANCZOS)
    if rot: im = im.rotate(rot, Image.BICUBIC, expand=True)
    x, y = int(cx - im.width / 2), int(cy - im.height / 2)
    sh = Image.new("RGBA", im.size, (24, 12, 48, 0)); sh.putalpha(im.getchannel("A").point(lambda v: int(v * 0.42)))
    big = Image.new("RGBA", (im.width + 100, im.height + 100)); big.paste(sh, (50, 50))
    img.alpha_composite(big.filter(ImageFilter.GaussianBlur(shadow * 0.6)), (x - 50, y - 50 + shadow)); img.alpha_composite(im, (x, y))

def head(i): return sp.load(f"heads/{i:02d}.png")
def save(img, name): img.save(os.path.join(OUT, name + ".png")); print(name)


def no_ads_sign(img, cx, cy, s):
    put(img, sp.load("ui/icon_Film.png"), cx, cy, s * 0.82, rot=10, shadow=10)
    d = ImageDraw.Draw(img); r = s * 0.56; w = int(s * 0.11); red = (240, 62, 86, 255)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=red, width=w)
    k = r * 0.68; d.line((cx - k, cy - k, cx + k, cy + k), fill=red, width=w)


a = bg((255, 196, 70), (226, 76, 122), ray=(255, 244, 200), ray_a=0.30, seed=3, glow=(255, 240, 170))
put(a, sp.load("ui/coins_6.png"), 750, 700, 440, rot=-8); put(a, head(61), 420, 500, 640)
no_ads_sign(a, 840, 300, 200); save(a, "bascule.starter")

b = bg((112, 226, 196), (26, 140, 150), seed=5, glow=(220, 255, 240))
put(b, head(0), 490, 540, 720); no_ads_sign(b, 820, 270, 290); save(b, "bascule.removeads")

c = bg((126, 206, 255), (58, 120, 230), seed=7); put(c, sp.load("ui/coins_2.png"), 512, 512, 640); save(c, "bascule.coins.small")
m = bg((108, 150, 255), (110, 62, 204), seed=9, glow=(255, 236, 170)); put(m, sp.load("ui/coins_3.png"), 512, 512, 720)
save(m, "bascule.coins.medium")
l = bg((150, 84, 232), (62, 30, 132), ray=(255, 214, 120), ray_a=0.32, seed=11, glow=(255, 220, 130))
put(l, sp.load("ui/chest_base.png"), 512, 680, 640); put(l, sp.load("ui/coins_6.png"), 512, 470, 680); save(l, "bascule.coins.large")

g = bg((40, 52, 128), (20, 16, 64), ray=(150, 190, 255), ray_a=0.26, seed=13, glow=(150, 170, 255))
for i, (x, y, w, r) in zip((56, 60, 57, 59, 58), ((205, 330, 340, 8), (819, 330, 340, -8), (225, 730, 340, -6), (799, 730, 340, 6), (512, 512, 500, 0))):
    put(g, head(i), x, y, w, rot=r)
save(g, "bascule.legends")

p = bg((58, 32, 120), (136, 54, 196), ray=(255, 205, 80), ray_a=0.5, seed=15, glow=(255, 226, 140))
for n, cx, foot, h in ((2, 225, 850, 580), (3, 800, 860, 520), (1, 512, 930, 780)):
    s = Image.open(os.path.join(ART, "basile", f"debout_passe{n}.png")).convert("RGBA"); s = s.crop(s.getbbox())
    if n == 3: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    put(p, s, cx, foot - h / 2, s.width * h / s.height)
save(p, "bascule.pass.s1")
