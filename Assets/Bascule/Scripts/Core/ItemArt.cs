using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Images des objets seuls pour l'écran « Mon Basile » et la boutique : le haut sans la tête, le bas sans les
    /// chaussures, la paire de chaussures, l'accessoire sans visage. Même dessin que le personnage (mêmes pièces), posé
    /// à plat et recadré dans un carré.
    /// </summary>
    public static partial class MascotArtist
    {
        /// <summary>Résolution des pièces dessinées pour une icône (plus petite que celle du personnage : plus rapide).</summary>
        const float IconUnit = 104f;
        /// <summary>Squelette d'avant la saison 1 : les icônes « objet seul » sont dessinées avec les pièces de la carrure d'origine.</summary>
        const float OldShoulderX = 0.8f, OldShoulderY = 3.2f, OldHipX = 0.34f;

        /// <summary>
        /// Icône de l'objet <paramref name="it"/>, aux couleurs portées par <paramref name="wearing"/> (un haut s'affiche dans
        /// la couleur de haut choisie, etc.). Carré de <paramref name="n"/> pixels, fond transparent.
        /// </summary>
        public static Raster ItemIcon(AvatarItem it, AvatarState wearing, int n)
        {
            var a = wearing.Clone();
            if (it.IsColor)
            {
                // Une pastille de couleur : rond plein, contour plus sombre, reflet.
                var c = Rgba.FromHex(AvatarCatalog.ColorHex(it));
                var img = new Raster(n, n);
                float r = n * 0.42f;
                img.Circle(n * 0.5f, n * 0.5f, r, c.Outline());
                img.Circle(n * 0.5f, n * 0.5f, r - n * 0.035f, c);
                img.Circle(n * 0.43f, n * 0.58f, r * 0.42f, c.Light().WithAlpha(0.55f));
                return img;
            }
            switch (it.Tab)
            {
                case AvatarTab.Skin:
                    a.skin = it.Value; a.accessory = (int)Accessory.None;
                    return HeadArtist.Portrait(AvatarCatalog.ToHead(a), n, Expression.Grin);
                case AvatarTab.Hair:
                    a.hair = it.Value; a.accessory = (int)Accessory.None;
                    return HeadArtist.Portrait(AvatarCatalog.ToHead(a), n, Expression.Calm);
                case AvatarTab.Accessory:
                    // Les taches de rousseur n'existent que sur un visage.
                    if (it.Value == (int)Accessory.Freckles) { a.hair = (int)HairStyle.None; a.accessory = it.Value; return HeadArtist.Portrait(AvatarCatalog.ToHead(a), n, Expression.Grin); }
                    return AccessoryOnly(a, it.Value, n);
                case AvatarTab.Top: a.top = it.Value; return Halo(WithUnit(() => TopOnly(a)).FitSquare(n));
                case AvatarTab.Bottom: a.bottom = it.Value; return Halo(WithUnit(() => BottomOnly(a)).FitSquare(n));
                case AvatarTab.Shoes: a.shoe = it.Value; return Halo(WithUnit(() => ShoesOnly(a)).FitSquare(n, 0.1f));
                default: return new Raster(n, n);
            }
        }

        /// <summary>Lueur claire derrière l'objet : un vêtement sombre reste lisible sur une carte sombre.</summary>
        static Raster Halo(Raster img)
        {
            var glow = img.Silhouette(new Rgba(255, 255, 255, 110));
            glow.Blur(Math.Max(2, img.Width / 28));
            img.Underlay(glow);
            return img;
        }

        static Raster WithUnit(Func<Raster> draw)
        {
            float old = U;
            U = IconUnit;
            try { return draw(); }
            finally { U = old; }
        }

        /// <summary>Planche de dessin en unités du squelette (x de -2,6 à 2,6 ; y de 0 à 5,6).</summary>
        sealed class Board
        {
            public readonly Raster Img;
            readonly float _u;
            public Board() { _u = U; Img = new Raster((int)(5.2f * _u), (int)(5.6f * _u)); }

            public void Put(Part p, float wx, float wy, float angle = 0f, bool flipY = false, bool flipX = false)
            {
                if (p == null || p.Image == null) return;
                var src = p.Image;
                float px = p.PivotX, py = p.PivotY;
                if (flipY) { src = src.FlippedY(); py = src.Height - py; }
                if (flipX) { src = src.FlippedX(); px = src.Width - px; }
                Img.CompositeTransformed(src, px, py, (wx + 2.6f) * _u, wy * _u, angle, _u / p.PixelsPerUnit);
            }
        }

        static float Angle(float ax, float ay, float bx, float by) => (float)(Math.Atan2(by - ay, bx - ax) * 180.0 / Math.PI);

        /// <summary>Le haut à plat : buste et manches tombantes, sans tête ni mains.</summary>
        static Raster TopOnly(AvatarState a)
        {
            var o = AvatarCatalog.OutfitOf(a);
            // Peau invisible : on ne voit que le vêtement (pas de cou ni de bras nus sous les manches courtes).
            var parts = BuildOutfit(new Rgba(224, 172, 105, 0), o);
            var b = new Board();
            bool sleeves = o.Top != Top.Tank;
            bool longSleeves = LongSleeves(o.Top);
            for (int side = -1; side <= 1; side += 2)
            {
                if (!sleeves) break;
                float sx = side * OldShoulderX, sy = OldShoulderY;
                // Bras un peu écartés du buste, comme un vêtement posé à plat.
                float ex = sx + side * 0.42f, ey = sy - MascotRig.UpperArm * 0.92f;
                b.Put(parts["upperArm"], sx, sy, Angle(sx, sy, ex, ey), flipY: side < 0);
                if (longSleeves)
                {
                    float hx = ex + side * 0.12f, hy = ey - MascotRig.Forearm * 0.95f;
                    b.Put(parts["forearm"], ex, ey, Angle(ex, ey, hx, hy));
                }
            }
            b.Put(parts["torso"], 0f, MascotRig.TorsoY);
            return b.Img;
        }

        /// <summary>Le bas seul : le short, ou le pantalon jusqu'aux chevilles (jambes droites).</summary>
        static Raster BottomOnly(AvatarState a)
        {
            var o = AvatarCatalog.OutfitOf(a);
            var color = Rgba.FromHex(o.BottomColor);
            var accent = Rgba.FromHex(o.Accent);
            var pin = new Rgba(0, 0, 0, 0);
            var b = new Board();
            if (o.Bottom != Bottom.Shorts)
            {
                // Le pantalon du jeu, tel que Basile le porte debout : une seule pièce, jambes droites, bande continue.
                var keep = _frame; char keepOnly = _only;
                Dictionary<string, Part> g;
                Frame = GameFrame(); _only = 'L'; _trimThigh = _trimShin = null;
                try
                {
                    g = BuildOutfit(new Rgba(224, 172, 105, 0), o);
                    AddTrim(g, "thigh", _trimThigh);
                    AddTrim(g, "shin", _trimShin);
                    foreach (var key in new[] { "shorts", "thigh", "shin" })
                        if (g.TryGetValue(key, out var p) && p != null) g[key + LineSuffix] = LinePart(p, Frame.Line * U);
                }
                finally { _frame = keep; _only = keepOnly; _trimThigh = _trimShin = null; }
                Part G(string k) => g.TryGetValue(k, out var p) ? p : null;
                float len = (MascotRig.Thigh + MascotRig.Shin) * 0.995f;
                foreach (string layer in new[] { LineSuffix, "", TrimSuffix })
                {
                    if (layer != TrimSuffix) b.Put(G("shorts" + layer), 0f, MascotRig.ShortsY);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float hx = side * MascotRig.HipX, hy = MascotRig.HipY, ax = side * (MascotRig.HipX + 0.04f), ay = hy - len;
                        MascotRig.TwoBone(hx, hy, ax, ay, MascotRig.Thigh, MascotRig.Shin, side, out float kx, out float ky);
                        b.Put(G("thigh" + layer), hx, hy, Angle(hx, hy, kx, ky), flipY: side < 0);
                        b.Put(G("shin" + layer), kx, ky, Angle(kx, ky, ax, ay), flipY: side < 0);
                    }
                }
                // Basile a les jambes courtes : sur l'icône, le pantalon est un peu étiré pour ne pas ressembler à un bermuda.
                return b.Img.Resized(b.Img.Width, (int)(b.Img.Height * 1.3f));
            }
            if (o.Bottom != Bottom.Shorts)
            {
                var thigh = LegPart(MascotRig.Thigh, 0.3f, 0.25f, o.Bottom, color, pin, false);
                var shin = LegPart(MascotRig.Shin, 0.25f, 0.21f, o.Bottom, color, pin, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hx = side * OldHipX, hy = MascotRig.HipY;
                    float ax = side * 0.42f, ay = MascotRig.AnkleY + 0.04f;
                    MascotRig.TwoBone(hx, hy, ax, ay, MascotRig.Thigh, MascotRig.Shin, side, out float kx, out float ky);
                    b.Put(thigh, hx, hy, Angle(hx, hy, kx, ky));
                    b.Put(shin, kx, ky, Angle(kx, ky, ax, ay));
                }
            }
            b.Put(Hips(o.Bottom, color, accent, pin), 0f, MascotRig.ShortsY);
            return b.Img;
        }

        /// <summary>La paire de chaussures, côte à côte.</summary>
        static Raster ShoesOnly(AvatarState a)
        {
            var o = AvatarCatalog.OutfitOf(a);
            var skin = Rgba.FromHex(AvatarCatalog.Skins[Math.Max(0, Math.Min(AvatarCatalog.Skins.Length - 1, a.skin))]);
            var shoe = ShoePart(o.Shoe, Rgba.FromHex(o.ShoeColor), skin);
            var b = new Board();
            // En quinconce, celle de derrière un peu plus haut : une paire bien groupée, presque carrée.
            b.Put(shoe, -0.16f, 0.86f, 0f, flipX: true);
            b.Put(shoe, 0.16f, 0.6f);
            return b.Img;
        }

        /// <summary>
        /// L'accessoire sans visage : la tête est dessinée avec et sans l'accessoire (sans cheveux), et on ne garde que ce
        /// qui change. Marche pour tout ce qui se pose sur la tête (chapeau, lunettes, moustache, oreilles…).
        /// </summary>
        static Raster AccessoryOnly(AvatarState a, int accessory, int n)
        {
            var bare = a.Clone();
            bare.hair = (int)HairStyle.None;
            bare.accessory = (int)Accessory.None;
            var dressed = bare.Clone();
            dressed.accessory = accessory;
            int big = n * 2;
            var without = HeadArtist.Portrait(AvatarCatalog.ToHead(bare), big, Expression.Calm);
            var with = HeadArtist.Portrait(AvatarCatalog.ToHead(dressed), big, Expression.Calm);
            var only = new Raster(big, big);
            for (int i = 0; i < with.Pixels.Length; i++)
            {
                var p = with.Pixels[i];
                var q = without.Pixels[i];
                int d = Math.Abs(p.r - q.r) + Math.Abs(p.g - q.g) + Math.Abs(p.b - q.b) + Math.Abs(p.a - q.a) * 2;
                if (d > 40) only.Pixels[i] = p;
            }
            return only.FitSquare(n);
        }
    }
}
