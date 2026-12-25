"""Aperçu du passe de saison à deux voies (SeasonScreen.cs) : mêmes positions que le code, vrais dessins.

python3 Tools/screens_preview_saison.py Exports/art docs/apercu
(après `dotnet run --project Tools/ArtPreview -c Release -- Exports/art basile`, qui exporte les icônes et le catalogue)

Les lots viennent du catalogue exporté (pièces « Season » = voie gratuite, « Pass » = voie Premium) ; les pièces de
monnaie des paliers sans objet recopient SeasonPath.BuildRewards : garder les deux synchronisés.
"""
import os
import sys

from PIL import Image, ImageChops, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import screens_preview_basile as bz  # noqa: E402

sp = bz.sp
W, H = bz.W, bz.H
at, rgba = bz.at, bz.rgba
OUT = bz.OUT

# --- SeasonScreen.cs
ROW_H, ROW_CLAIM_H, CARD_W, CARD_H, CARD_X = 286.0, 386.0, 424.0, 250.0, 292.0
RAIL_DARK, ORB_BLUE, COIN_CARD = "#17134A", "#3B3FC4", "#4F7BFF"
GOLD, GOLD_DEEP, PREMIUM_CARD, GOLD_INK = "#FFC93C", "#E08A00", "#7A3FE0", "#4A2A00"
PLAY, ACCENT = "#2DC653", "#FFC93C"
TIERS = 30
# Même dosage que SeasonPath (Core/Avatar.cs) : le palier t coûte 150 + 45 × (t − 1) XP.
TIER_BASE, TIER_STEP = 150, 45


def xp_to_reach(t):
    t = max(0, min(TIERS, t))
    return TIER_BASE * t + TIER_STEP * t * (t - 1) // 2


def tier_of(xp):
    t = 0
    while t < TIERS and xp >= xp_to_reach(t + 1):
        t += 1
    return t


def xp_in_tier(xp):
    return xp - xp_to_reach(tier_of(xp))


def xp_needed(xp):
    return TIER_BASE + TIER_STEP * min(TIERS - 1, tier_of(xp))
BAR_W = 540.0
RARITY = dict(Common="#8D99AE", Rare="#4A9BFF", Epic="#B16CFF", Legendary="#FFB020")


def rewards(track):
    """SeasonPath.BuildRewards : (palier, objet ou None, pièces)."""
    premium = track == "Pass"
    out = []
    for t in range(1, TIERS + 1):
        item = None
        for it in bz.ITEMS:
            if it["unlock"] == track and it["unlockValue"] == t:
                item = it
        coins = (1000 if t % 10 == 0 else 600 if t % 5 == 0 else 250) if premium else (250 if t % 5 == 0 else 100 if t % 2 == 0 else 60)
        out.append((t, item, 0 if item else coins))
    return out


def mix(a, b, k):
    a, b = sp.rgb(a), sp.rgb(b)
    return tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3)) + (255,)


def orb(img, box, color, ring_color, ring_w):
    d = ImageDraw.Draw(img)
    d.ellipse(box, fill=rgba(color) if isinstance(color, str) else color)
    # Reflet du haut (Art.Orb).
    l, t, r, b = box
    bz.soft_disc(img, (l + (r - l) * 0.12, t - (b - t) * 0.1, r - (r - l) * 0.12, t + (b - t) * 0.55), (255, 255, 255, 70))
    d.ellipse((l - ring_w, t - ring_w, r + ring_w, b + ring_w), outline=ring_color, width=int(ring_w))


def rays_at(img, cx, cy, size, color):
    """Art.Rays teinté, centré."""
    r = sp.load("ui/rays.png").resize((int(size), int(size)))
    r = ImageChops.multiply(r, Image.new("RGBA", r.size, color))
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    layer.paste(r, (int(cx - size / 2), int(cy - size / 2)))
    img.alpha_composite(layer)


def next_big(free, paid, tier):
    """SeasonScreen.NextBig : le premier légendaire après le palier atteint (Premium d'abord), sinon le premier objet."""
    first = None
    for i in range(tier, TIERS):
        for r in (paid[i], free[i]):
            if not r[1]:
                continue
            if r[1]["rarity"] == "Legendary":
                return r
            first = first or r
    return first


def reward_card(img, row, r, side, cy, claimed, claim, premium_track, pass_locked):
    tier, item, coins = r
    cx = (row[0] + row[2]) / 2 + side * CARD_X
    my = (row[1] + row[3]) / 2 - cy
    card = (cx - CARD_W / 2, my - CARD_H / 2, cx + CARD_W / 2, my + CARD_H / 2)
    if claim:
        bz.soft_disc(img, (cx - CARD_W / 2 - 75, my - CARD_H / 2 - 75, cx + CARD_W / 2 + 75, my + CARD_H / 2 + 75), (255, 219, 89, 153))
    tint = RARITY[item["rarity"]] if item else PREMIUM_CARD if premium_track else COIN_CARD
    tint = mix(tint, "#2A2C6E", 0.72) if claimed else rgba(tint)
    bz.sprite("panel", card, (70, 70, 70, 70), tint=tint)
    if premium_track:
        bz.ring(img, card, rgba(GOLD, 115 if claimed else 255), 5)
    shine = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(shine).rounded_rectangle((card[0] + 14, card[1] + 10, card[2] - 14, card[1] + 10 + CARD_H * 0.42), 46,
                                            fill=(255, 255, 255, 13 if claimed else 41))
    img.alpha_composite(shine)
    glow = (255, 230, 140, 15 if claimed else 92) if premium_track else (255, 255, 255, 15 if claimed else 71)
    bz.soft_disc(img, (cx - 125, card[1] - 6, cx + 125, card[1] - 6 + 190), glow)
    icon_box = (cx - 105, card[1] + 14, cx + 105, card[1] + 14 + 156)
    if item and item["rarity"] == "Legendary" and not claimed:
        rays_at(img, cx, card[1] + 92, 196, (255, 247, 178, 140))
    if item:
        # Emote : la pose de Basile (comme la carte d'emote de Mon Basile) ; sinon l'icône de la pièce.
        pic = (Image.open(os.path.join(bz.ART, "basile", "emote_" + item["key"].split(".")[1] + ".png")).convert("RGBA")
               if item["key"].startswith("emote.") else bz.item_icon(item["key"]))
        bz.paste_fit(img, pic, icon_box, 0.45 if claimed else 1.0)
    else:
        pile = sp.load("ui/coins_%d.png" % (6 if coins >= 400 else 3 if coins >= 150 else 2))
        bz.paste_fit(img, pile, icon_box, 0.45 if claimed else 1.0)
    name = item["name"] if item else "+" + f"{coins:,}".replace(",", " ")
    sp.title(img, name, (card[0] + 18, card[3] - 16 - 56, card[2] - 18, card[3] - 16), 44,
             color=(200, 204, 230) if claimed else (255, 255, 255))
    if premium_track and not claimed:
        c = (card[2] + 12 - 62, card[1] - 12, card[2] + 12, card[1] - 12 + 62)
        orb(img, c, GOLD, (255, 255, 255, 255), 3)
        bz.tinted_icon(img, "Crown", (c[0] + 12, c[1] + 13, c[2] - 12, c[3] - 11), GOLD_INK)
    if claimed:
        bz.tinted_icon(img, "Check", (cx - 48, card[1] + 48, cx + 48, card[1] + 144), "#FFFFFF")
    elif claim:
        b = (cx - 150, my + CARD_H / 2 + 54 - 48, cx + 150, my + CARD_H / 2 + 54 + 48)
        sp.button(img, b, PLAY, "Récupérer", None, 44)
    else:
        c = (card[0] - 12, card[1] - 12, card[0] - 12 + 62, card[1] - 12 + 62)
        orb(img, c, GOLD_DEEP if pass_locked else ORB_BLUE, (255, 255, 255, 255), 3)
        bz.tinted_icon(img, "Lock", (c[0] + 14, c[1] + 14, c[2] - 14, c[3] - 14), "#FFFFFF")


def screen(name, xp, premium, claimed_free, claimed_paid, first_row=None):
    free, paid = rewards("Season"), rewards("Pass")
    tier = tier_of(xp)
    img = Image.new("RGBA", (W, H), rgba("#2A2C9C"))
    bz.IMG[0] = img
    bz.soft_disc(img, at(0.5, 1, 0, -700, 1500, 1300), (128, 143, 255, 128))
    rays = sp.load("ui/rays.png").resize((1900, 1900))
    rays = ImageChops.multiply(rays, Image.new("RGBA", rays.size, (255, 255, 255, 18)))
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    l, t, _, _ = at(0.5, 1, 0, -700, 1900, 1900)
    layer.paste(rays, (int(l), int(t)))
    img.alpha_composite(layer)

    # Liste des paliers (dessinée d'abord : l'en-tête passe par-dessus).
    waiting_free = [t for t in range(1, tier + 1) if t not in claimed_free]
    waiting_paid = [t for t in range(1, tier + 1) if t not in claimed_paid]
    top = 452 + (84 if premium else 168) + 14
    list_top = top + 78
    if first_row is None:
        first_row = max(1, tier - 1)
    y = list_top + 24
    for i in range(first_row - 1, TIERS):
        f, p = free[i], paid[i]
        reached = f[0] <= tier
        f_claimed, p_claimed = f[0] in claimed_free, p[0] in claimed_paid
        f_claim, p_claim = reached and not f_claimed, reached and premium and not p_claimed
        claim = f_claim or p_claim
        h = ROW_CLAIM_H if claim else ROW_H
        if y > H:
            break
        row = (0, y, W, y + h)
        cy = h * 0.5 - ROW_H * 0.5
        my = y + h / 2 - cy
        milestone, is_next = f[0] % 5 == 0, f[0] == tier + 1
        if milestone:
            bz.soft_disc(img, (W / 2 - 620, my - (CARD_H + 150) / 2, W / 2 + 620, my + (CARD_H + 150) / 2), (255, 209, 77, 51 if reached else 33))
        ImageDraw.Draw(img).rectangle((W / 2 - 11, y - 1, W / 2 + 11, y + h + 1), fill=rgba(ACCENT if reached else RAIL_DARK))
        if is_next:
            ln = (h * 0.5 - cy) * (xp_in_tier(xp) / xp_needed(xp))
            ImageDraw.Draw(img).rectangle((W / 2 - 11, y - 1, W / 2 + 11, y + ln), fill=rgba(ACCENT))
            bz.soft_disc(img, (W / 2 - 32, y + ln - 32, W / 2 + 32, y + ln + 32), (255, 242, 153, 242))
        done = f_claimed and (p_claimed or not premium)
        s = 124 if milestone else 112 if claim else 100
        orb(img, (W / 2 - s / 2, my - s / 2, W / 2 + s / 2, my + s / 2), PLAY if done and reached else ACCENT if reached else ORB_BLUE,
            (255, 255, 255, 255) if reached else rgba(GOLD) if milestone else rgba(RAIL_DARK), 7 if milestone else 5)
        sp.title(img, str(f[0]), (W / 2 - s / 2, my - s / 2, W / 2 + s / 2, my + s / 2 - 4), 60 if milestone else 56 if claim else 50,
                 color=(255, 255, 255))
        reward_card(img, row, f, -1, cy, f_claimed, f_claim, False, False)
        reward_card(img, row, p, 1, cy, p_claimed, p_claim, True, not premium)
        y += h

    # En-tête opaque au-dessus de la liste (le défilement passe dessous).
    head = Image.new("RGBA", (W, int(list_top)), rgba("#2A2C9C"))
    hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hl.paste(head, (0, 0))
    bz.soft_disc(hl, at(0.5, 1, 0, -700, 1500, 1300), (128, 143, 255, 128))
    hl = hl.crop((0, 0, W, int(list_top)))
    img.alpha_composite(hl, (0, 0))

    sp.button(img, at(0, 1, 36, -44, 136, 136, 0, 1), "#3A3F8F", None, "Back", 60)
    sp.title(img, "Saison 1", at(0, 1, 170, -112, 600, 120, 0, 0.5), 84, align="lm")

    hero = at(0.5, 1, 0, -200, 1008, 236, 0.5, 1)
    bz.deep(hero)
    o = bz.child(hero, 0, 0.5, 28, 0, 168, 168, 0, 0.5)
    orb(img, o, "#4F7BFF", (255, 255, 255, 255), 5)
    sp.title(img, "NIV.", bz.child(o, 0.5, 1, 0, -22, 140, 40, 0.5, 1), 30)
    sp.title(img, str(tier), bz.child(o, 0.5, 0.5, 0, -16, 150, 100), 86)
    done_all = tier >= TIERS
    nb = next_big(free, paid, tier)
    sp.title(img, "Tous les paliers atteints !" if done_all else f"{xp_in_tier(xp)} / {xp_needed(xp)} XP",
             bz.child(hero, 0, 1, 226, -22, BAR_W if nb else 740, 72, 0, 1), 58, align="lm")
    bar = bz.child(hero, 0, 0.5, 226, 4, BAR_W, 46, 0, 0.5)
    sp.pill(img, bar, color=(255, 255, 255, 46))
    k = 1.0 if done_all else xp_in_tier(xp) / xp_needed(xp)
    sp.pill(img, (bar[0], bar[1], bar[0] + max(52, BAR_W * k), bar[3]), color=rgba(ACCENT))
    many = len(waiting_free) + (len(waiting_paid) if premium else 0) >= 2
    if many:
        sp.button(img, bz.child(hero, 0, 0, 226, 10, 520, 84, 0, 0), PLAY, "Tout récupérer", None, 44)
    else:
        hint = f"Palier {nb[0]} : {nb[1]['name']}" if nb else "Tes parties font gagner de l'XP et des lots."
        bz.label(img, hint, bz.child(hero, 0, 0, 226, 22, BAR_W, 48, 0, 0), 32, bz.SOFT, align="lm")
    if nb:
        box = bz.child(hero, 1, 0.5, -22, 0, 196, 204, 1, 0.5)
        bx, by = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
        rays_at(img, bx, by, 230, (255, 219, 89, 128))
        bz.soft_disc(img, (bx - 100, by - 100, bx + 100, by + 100), (255, 237, 153, 140))
        key = nb[1]["key"]
        pic = (Image.open(os.path.join(bz.ART, "basile", "emote_" + key.split(".")[1] + ".png")).convert("RGBA")
               if key.startswith("emote.") else bz.item_icon(key))
        bz.paste_fit(img, pic, (bx - 78, by - 14 - 78, bx + 78, by - 14 + 78), 1.0)
        tag = bz.child(box, 0.5, 0, 0, -6, 184, 50, 0.5, 0)
        sp.pill(img, tag, color=rgba(GOLD_DEEP))
        bz.ring(img, tag, (255, 255, 255, 255), 3)
        sp.title(img, f"Palier {nb[0]}", (tag[0] + 10, tag[1], tag[2] - 10, tag[3] - 2), 32)

    if premium:
        act = at(0.5, 1, 0, -452, 1008, 84, 0.5, 1)
        sp.pill(img, act, color=rgba(GOLD_DEEP))
        bz.tinted_icon(img, "Crown", bz.child(act, 0.5, 0.5, -190, 0, 56, 56), "#FFFFFF")
        sp.title(img, "Premium actif", bz.child(act, 0.5, 0.5, 30, 0, 380, 60), 44)
    else:
        off = at(0.5, 1, 0, -452, 1008, 168, 0.5, 1)
        bz.sprite("panel", off, (70, 70, 70, 70), tint=rgba(GOLD_DEEP))
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle(bz.child(off, 0.5, 1, 0, -10, 980, 66, 0.5, 1), 33, fill=(255, 255, 255, 56))
        img.alpha_composite(sh)
        c = bz.child(off, 0, 0.5, 24, 0, 124, 124, 0, 0.5)
        orb(img, c, GOLD, (255, 255, 255, 255), 4)
        bz.tinted_icon(img, "Crown", (c[0] + 23, c[1] + 21, c[2] - 23, c[3] - 25), GOLD_INK)
        sp.title(img, "Passe Premium", bz.child(off, 0, 1, 170, -20, 470, 68, 0, 1), 56, align="lm")
        sub = f"{len(waiting_paid)} lots déjà prêts !" if waiting_paid else "30 lots exclusifs"
        bz.label(img, sub, bz.child(off, 0, 0, 170, 22, 480, 52, 0, 0), 34, "#FFF7DB", align="lm")
        sp.button(img, bz.child(off, 1, 0.5, -24, 0, 316, 132, 1, 0.5), PLAY, "2,99 €", None, 54)

    hd = at(0.5, 1, 0, -top, 1008, 68, 0.5, 1)
    fr = bz.child(hd, 0.5, 0.5, -CARD_X, 0, CARD_W, 68)
    sp.pill(img, fr, color=rgba(ORB_BLUE))
    sp.title(img, "GRATUIT", (fr[0] + 24, fr[1], fr[2] - 150, fr[3] - 2), 40)
    sp.title(img, f"{len(claimed_free)}/{TIERS}", bz.child(fr, 1, 0.5, -22, 2, 130, 52, 1, 0.5), 36, align="rm")
    pr = bz.child(hd, 0.5, 0.5, CARD_X, 0, CARD_W, 68)
    sp.pill(img, pr, color=rgba(GOLD))
    sp.title(img, "PREMIUM", (pr[0] + 76, pr[1], pr[2] - 150, pr[3] - 2), 40, color=sp.rgb(GOLD_INK), outline=False)
    bz.tinted_icon(img, "Crown", bz.child(pr, 0, 0.5, 22, 0, 44, 44, 0, 0.5), GOLD_INK)
    if not premium:
        bz.tinted_icon(img, "Lock", bz.child(pr, 1, 0.5, -22, 0, 38, 38, 1, 0.5), GOLD_INK)
    else:
        sp.title(img, f"{len(claimed_paid)}/{TIERS}", bz.child(pr, 1, 0.5, -22, 2, 130, 52, 1, 0.5), 36, color=sp.rgb(GOLD_INK), outline=False, align="rm")

    path = os.path.join(OUT, name + ".png")
    img.convert("RGB").save(path)
    return path


# --- SeasonIntroScreen.cs : annonce de la saison (mêmes positions que le code)
PACK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bascule", "Resources", "ArtPack")
HERO_X, HERO_Y, HERO_S = (-305, 0, 305), (-755, -720, -755), (470, 580, 470)
NIGHT = "#241854"


def confetti(img, cx, cy, n, spread, seed):
    """Éclats de confettis (Juice.Burst) : figés à mi-course, pour donner l'idée."""
    import random
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    for i in range(n):
        ang, dist = rnd.uniform(0, 6.283), rnd.uniform(1.0, 1.25) * spread
        import math
        x, y = cx + math.cos(ang) * dist, cy - math.sin(ang) * dist * 0.9
        r = rnd.uniform(7, 15)
        col = sp.rgb(rnd.choice([GOLD, "#FF5D8F", "#3CC9C0", "#8E6BFF", "#FFFFFF"])) + (rnd.randint(170, 255),)
        d.ellipse((x - r, y - r, x + r, y + r), fill=col)


def season_intro(name, pieces, kept=0):
    img = Image.new("RGBA", (W, H), rgba("#120A2B"))
    bz.IMG[0] = img
    l, t, r, b = at(0.5, 1, 0, -700, 2100, 2100)
    rays_at(img, (l + r) / 2, (t + b) / 2, 2100, (255, 204, 89, 66))
    bz.soft_disc(img, at(0.5, 1, 0, -700, 980, 980), (255, 209, 102, 107))

    rb = at(0.5, 1, 0, -128, 560, 80)
    sp.pill(img, rb, color=rgba(GOLD))
    sp.title(img, "NOUVELLE SAISON", (rb[0] + 20, rb[1], rb[2] - 20, rb[3] - 2), 44, color=sp.rgb(GOLD_INK), outline=False)
    sp.title(img, "SAISON 1", at(0.5, 1, 0, -262, 1000, 200), 176, color=sp.rgb(GOLD))
    sp.title(img, "Mon Basile arrive !", at(0.5, 1, 0, -386, 980, 80), 60)

    fl = at(0.5, 1, 0, -1000, 900, 130)
    ImageDraw.Draw(img).ellipse(fl, fill=(64, 43, 153, 235))
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(layer).ellipse(bz.child(fl, 0.5, 0.5, 0, 8, 700, 82), fill=(255, 217, 115, 56))
    img.alpha_composite(layer)
    for i in (0, 2, 1):
        hero = Image.open(os.path.join(PACK, f"season_hero{i}.png")).convert("RGBA")
        box = at(0.5, 1, HERO_X[i], HERO_Y[i], HERO_S[i], HERO_S[i])
        bz.paste_fit(img, hero, box)
        confetti(img, (box[0] + box[2]) / 2, (box[1] + box[3]) / 2, 9, HERO_S[i] * 0.56, 7 + i)
    confetti(img, W / 2, at(0.5, 1, 0, -262, 10, 10)[1], 18, 560, 3)

    rows = [("tab_outfit", "Crée ton Basile", f"Plus de {pieces} pièces à combiner"),
            ("Star", "Passe de saison", f"{TIERS} paliers de cadeaux à gagner"),
            ("Replay", "Nouveau départ pour tous", f"Tes {kept:,} pièces achetées restent.".replace(",", " ") if kept else "Tout repart de zéro, records divisés par 4.")]
    for k, (ic, ti, li) in enumerate(rows):
        row = at(0.5, 1, 0, -1146 - k * 138, 960, 124)
        bz.panel(row, NIGHT)
        bz.ring(img, row, sp.rgb(GOLD) + (140,), 3)
        disc = bz.child(row, 0, 0.5, 74, 0, 92, 92)
        ImageDraw.Draw(img).ellipse(disc, fill=rgba(GOLD))
        inner = (disc[0] + 14, disc[1] + 14, disc[2] - 14, disc[3] - 14)
        if ic == "tab_outfit":
            bz.paste_fit(img, Image.open(os.path.join(PACK, "tab_outfit.png")).convert("RGBA"), inner)
        else:
            bz.tinted_icon(img, ic, inner, "#FFFFFF")
        sp.title(img, ti, bz.child(row, 0, 0.5, 144, 24, 790, 58, 0, 0.5), 46, color=sp.rgb(GOLD), align="lm")
        bz.label(img, li, bz.child(row, 0, 0.5, 144, -28, 790, 46, 0, 0.5), 34, "#FFFFFF", align="lm")

    sp.button(img, at(0.5, 0, 0, 236, 840, 176), PLAY, "Créer mon Basile", None, 66)
    sp.button(img, at(0.5, 0, 0, 84, 400, 96), "#8D99AE", "Plus tard", None, 42)
    path = os.path.join(OUT, name + ".png")
    img.convert("RGB").save(path)
    return path


def update_gate(name, version, skip=False):
    """Mise à jour obligatoire (UI/UpdateGateScreen.cs) : mêmes positions que le code."""
    img = Image.new("RGBA", (W, H), rgba("#120A2B"))
    bz.IMG[0] = img
    l, t, r, b = at(0.5, 0.5, 0, 300, 1900, 1900)
    rays_at(img, (l + r) / 2, (t + b) / 2, 1900, (255, 204, 89, 61))
    bz.soft_disc(img, at(0.5, 0.5, 0, 300, 900, 900), (255, 209, 102, 102))
    hero = Image.open(os.path.join(PACK, "season_hero1.png")).convert("RGBA")
    bz.paste_fit(img, hero, at(0.5, 0.5, 0, 300, 640, 640))
    rb = at(0.5, 0.5, 0, -90, 560, 80)
    sp.pill(img, rb, color=rgba(GOLD))
    sp.title(img, "NOUVELLE VERSION", (rb[0] + 20, rb[1], rb[2] - 20, rb[3] - 2), 44, color=sp.rgb(GOLD_INK), outline=False)
    sp.title(img, "Mise à jour disponible", at(0.5, 0.5, 0, -210, 980, 120), 84)
    # Texte sur deux lignes (Ui.Label revient à la ligne dans sa zone de 900 × 170).
    body = at(0.5, 0.5, 0, -370, 900, 170)
    mid = (body[1] + body[3]) / 2
    for k, line in enumerate((f"Bascule {version} est sorti ! Mets le jeu", "à jour pour continuer à jouer.")):
        bz.label(img, line, (body[0], mid - 58 + k * 58, body[2], mid + k * 58), 46, "#FFFFFF", align="mm")
    bz.label(img, "Ta progression est gardée.", at(0.5, 0.5, 0, -490, 900, 60), 36, "#C8CCE0", align="mm")
    sp.button(img, at(0.5, 0, 0, 268, 840, 176), PLAY, "Mettre à jour", None, 66)
    if skip:
        sp.button(img, at(0.5, 0, 0, 116, 700, 92), "#8D99AE", "Continuer sans mettre à jour", None, 36)
    path = os.path.join(OUT, name + ".png")
    img.convert("RGB").save(path)
    return path


if __name__ == "__main__":
    a = screen("saison_passe", xp_to_reach(6) + 70, False, {1, 2, 3, 4}, set(), first_row=4)
    b = screen("saison_passe_premium", xp_to_reach(9) + 30, True, {1, 2, 3, 4, 5, 6, 7}, {1, 2, 3, 4, 5, 6, 7, 8}, first_row=7)
    c = screen("saison_passe_fin", xp_to_reach(30), True, set(range(1, 28)), set(range(1, 28)), first_row=27)
    ims = [Image.open(p) for p in (a, b, c)]
    sheet = Image.new("RGB", (W * 3 + 80, H), (20, 18, 50))
    for i, im in enumerate(ims):
        sheet.paste(im, (i * (W + 40), 0))
    sheet.thumbnail((2400, 2400))
    sheet.save(os.path.join(OUT, "saison_passe_planche.jpg"), quality=90)
    n_pieces = sum(1 for it in bz.ITEMS if it.get("color") is None) // 10 * 10
    season_intro("saison_annonce", n_pieces)
    season_intro("saison_annonce_pieces_gardees", n_pieces, kept=18000)
    update_gate("maj_obligatoire", "2.1")
    update_gate("maj_obligatoire_continuer", "2.1", skip=True)
    print(f"{len(sp.TIGHT)} élément(s) trop serré(s)")
    for t in sp.TIGHT:
        print("SERRÉ", t)
