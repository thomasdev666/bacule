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
            // Une icône montre l'objet sur un visage simple : sans chapeau, lunettes, barbe ni détail.
            void Bare(bool keepHair = false)
            {
                a.accessory = a.eyewear = a.beard = a.mark = 0;
                if (!keepHair) a.hair = (int)HairStyle.None;
            }
            switch (it.Tab)
            {
                case AvatarTab.Skin:
                    Bare(true); a.skin = it.Value;
                    return CloseUp(a, n, 1.3f, 0.515f, Expression.Grin);
                case AvatarTab.Hair:
                    Bare(true); a.hair = it.Value;
                    // Portrait entier : les coiffures longues ou hautes dépassent largement de la tête.
                    return HeadArtist.Portrait(AvatarCatalog.ToHead(a), n, Expression.Calm);
                case AvatarTab.Face:
                    Bare(); a.face = it.Value;
                    return CloseUp(a, n, 1.35f, 0.557f, Expression.Calm);
                case AvatarTab.Beard:
                    // La barbe se lit sur un visage : tête sans cheveux, dans la couleur de cheveux portée.
                    Bare(); a.beard = it.Value;
                    return CloseUp(a, n, 1.2f, 0.6f, Expression.Calm);
                case AvatarTab.Mark:
                    // Un détail est petit : un médaillon qui zoome là où il se trouve, assez large pour le montrer entier.
                    Bare(); a.mark = it.Value;
                    MarkFrame((Accessory)it.Value, out float mx, out float my, out float mk);
                    return Medallion(a, n, mx, my, mk, Expression.Calm);
                // Yeux, sourcils, nez, bouche : un médaillon qui zoome sur la partie du visage.
                case AvatarTab.Eyes: Bare(); a.eyes = it.Value; return Medallion(a, n, 0f, 0.2f, 0.8f, Expression.Calm);
                case AvatarTab.Brows: Bare(); a.brows = it.Value; return Medallion(a, n, 0f, 0.3f, 0.67f, Expression.Calm);
                // Le nez seul, en très gros plan : ni yeux ni paupières pour lui voler la vedette.
                case AvatarTab.Nose: return NoseMedallion(a, it.Value, n);
                case AvatarTab.Mouth: Bare(); a.mouth = it.Value; return Medallion(a, n, 0f, -0.42f, 0.53f, Expression.Grin);
                case AvatarTab.Eyewear:
                case AvatarTab.Accessory:
                    return AccessoryOnly(a, it, n);
                case AvatarTab.Top: a.top = it.Value; a.topColor = TopColorShown(it.Value); return Halo(WithUnit(() => TopOnly(a)).FitSquare(n));
                case AvatarTab.Bottom: a.bottom = it.Value; a.bottomColor = BottomShow[it.Value % BottomShow.Length]; return Halo(WithUnit(() => BottomOnly(a)).FitSquare(n));
                case AvatarTab.Shoes: a.shoe = it.Value; a.shoeColor = ShoeShow[it.Value % ShoeShow.Length]; return Halo(WithUnit(() => ShoesOnly(a)).FitSquare(n, 0.1f));
                default: return new Raster(n, n);
            }
        }

        // Couleur de présentation de chaque vêtement : la grille de Mon Basile n'est pas d'une seule couleur (le joueur
        // choisit ensuite la sienne dans la ligne de couleurs).
        static readonly int[] TopShow = { 0, 1, 2, 3, 7, 8, 9, 12, 13, 14, 15, 10, 5, 6 };
        static readonly int[] BottomShow = { 1, 10, 0, 7, 12, 6, 13 };
        static readonly int[] ShoeShow = { 0, 1, 3, 8, 2, 12, 14, 1 };
        // Hauts de la saison des passes (35 et suivants) : une couleur choisie pour chaque motif ou écusson.
        static readonly int[] TopShowNew = { 4, 14, 13, 7, 10, 0, 12, 15, 1, 2, 4, 9 };
        /// <summary>Couleur de présentation d'un haut sur sa carte.</summary>
        public static int TopColorShown(int top) => top == 13 ? AvatarCatalog.GoldColor
            : top >= 35 ? TopShowNew[(top - 35) % TopShowNew.Length] : TopShow[top % TopShow.Length];

        /// <summary>Lueur claire derrière l'objet : un vêtement sombre reste lisible sur une carte sombre.</summary>
        static Raster Halo(Raster img)
        {
            var glow = img.Silhouette(new Rgba(255, 255, 255, 110));
            glow.Blur(Math.Max(2, img.Width / 28));
            img.Underlay(glow);
            return img;
        }

        /// <summary>Un haut à plat, dans sa couleur de présentation, sans lueur (icône de l'onglet Tenue, posée sur un bouton bleu).</summary>
        public static Raster TopFlat(int top, int n)
        {
            var a = new AvatarState { top = top, topColor = TopColorShown(top) };
            return WithUnit(() => TopOnly(a)).FitSquare(n);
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
            // Le haut tel que Basile le porte depuis la saison 1 (carrure naturelle, d'un seul contour), posé à plat : bras
            // courts, un peu écartés. Peau invisible : on ne voit que le vêtement (ni cou, ni bras nus).
            const float arm = 0.69f;
            var keep = _frame; char keepOnly = _only;
            Dictionary<string, Part> g;
            var frame = GameFrame();
            frame.ArmLength = arm;
            Frame = frame; _only = 'U';
            try
            {
                g = BuildOutfit(new Rgba(224, 172, 105, 0), o);
                // Robe de fête : sa jupe (la pièce « shorts ») fait partie du vêtement, l'icône montre la robe entière.
                foreach (var key in new[] { "torso", "upperArm", "forearm", "shorts" })
                    if ((key != "shorts" || o.Top == Top.Dress) && g.TryGetValue(key, out var p) && p != null) g[key + LineSuffix] = LinePart(p, Frame.Line * U);
            }
            finally { _frame = keep; _only = keepOnly; }
            Part G(string k) => g.TryGetValue(k, out var p) ? p : null;
            var b = new Board();
            bool sleeves = o.Top != Top.Tank;
            // La robe a des manches courtes : ses bracelets, portés au poignet nu, ne flottent pas seuls sur l'icône.
            bool longSleeves = LongSleeves(o.Top) && o.Top != Top.Dress;
            void Arms(string part, string layer)
            {
                if (!sleeves || (part == "forearm" && !longSleeves)) return;
                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = side * MascotRig.ShoulderX, sy = MascotRig.ShoulderY;
                    float ex = sx + side * 0.34f, ey = sy - MascotRig.UpperArm * arm * 0.93f;
                    if (part == "upperArm") b.Put(G(part + layer), sx, sy, Angle(sx, sy, ex, ey), flipY: side < 0);
                    else b.Put(G(part + layer), ex, ey, Angle(ex, ey, ex + side * 0.1f, ey - MascotRig.Forearm * arm));
                }
            }
            // Comme dans le jeu : les traits sous les pièces de leur groupe, le contour ne coupe ni l'épaule ni le coude.
            if (o.Top == Top.Dress) { b.Put(G("shorts" + LineSuffix), 0f, MascotRig.ShortsY); b.Put(G("shorts"), 0f, MascotRig.ShortsY); }
            b.Put(G("torso" + LineSuffix), 0f, MascotRig.TorsoY);
            Arms("upperArm", LineSuffix);
            b.Put(G("torso"), 0f, MascotRig.TorsoY);
            Arms("forearm", LineSuffix);
            Arms("upperArm", "");
            Arms("forearm", "");
            return b.Img;
        }

        /// <summary>Le bas seul, tel que Basile le porte debout : le short (bassin et jambes du short), ou le pantalon jusqu'aux chevilles.</summary>
        static Raster BottomOnly(AvatarState a)
        {
            a.shoe = 0;   // l'icône montre le bas seul, jamais rentré dans des bottes
            var o = AvatarCatalog.OutfitOf(a);
            bool shorts = BareLegs(o.Bottom), skirt = Bottoms.Cut(o.Bottom) == Bottom.Skirt;
            var b = new Board();
            // Le bas du jeu : une seule pièce, jambes droites, bande continue. La peau n'est pas dessinée (transparente).
            var keep = _frame; char keepOnly = _only;
            Dictionary<string, Part> g;
            Frame = GameFrame(); _only = 'L'; _trimThigh = _trimShin = null;
            try
            {
                g = BuildOutfit(new Rgba(224, 172, 105, 0), o);
                if (shorts) g.Remove("shin");   // jambe nue : la chaussette n'est pas le short
                if (skirt) g.Remove("thigh");   // la jupe est une seule pièce : son bassin suffit
                AddTrim(g, "thigh", _trimThigh);
                AddTrim(g, "shin", _trimShin);
                foreach (var key in new[] { "shorts", "thigh", "shin" })
                    if (g.TryGetValue(key, out var p) && p != null) g[key + LineSuffix] = LinePart(p, Frame.Line * U);
            }
            finally { _frame = keep; _only = keepOnly; _trimThigh = _trimShin = null; }
            Part G(string k) => g.TryGetValue(k, out var p) ? p : null;
            float len = (MascotRig.Thigh + MascotRig.Shin) * 0.985f;
            foreach (string layer in new[] { LineSuffix, "", TrimSuffix })
            {
                // Pantalon : le bassin sous les cuisses. Short : par-dessus (comme dans le jeu), posé après les jambes.
                if (!shorts && layer != TrimSuffix) b.Put(G("shorts" + layer), 0f, MascotRig.ShortsY);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hx = side * MascotRig.HipX, hy = MascotRig.HipY, ax = side * (MascotRig.HipX + (shorts ? 0.1f : 0.15f)), ay = hy - len;
                    MascotRig.TwoBone(hx, hy, ax, ay, MascotRig.Thigh, MascotRig.Shin, side, out float kx, out float ky);
                    b.Put(G("thigh" + layer), hx, hy, Angle(hx, hy, kx, ky), flipY: side < 0);
                    b.Put(G("shin" + layer), kx, ky, Angle(kx, ky, ax, ay), flipY: side < 0);
                }
                if (shorts && layer == "") b.Put(G("shorts"), 0f, MascotRig.ShortsY);
                if (shorts && layer == LineSuffix) b.Put(G("shorts" + LineSuffix), 0f, MascotRig.ShortsY);
            }
            // Basile a les jambes courtes : sur l'icône, le pantalon est un peu étiré pour ne pas ressembler à un bermuda.
            return shorts ? b.Img : b.Img.Resized(b.Img.Width, (int)(b.Img.Height * 1.3f));
        }

        /// <summary>La paire de chaussures, côte à côte.</summary>
        static Raster ShoesOnly(AvatarState a)
        {
            var o = AvatarCatalog.OutfitOf(a);
            var skin = Rgba.FromHex(AvatarCatalog.Skins[Math.Max(0, Math.Min(AvatarCatalog.Skins.Length - 1, a.skin))]);
            // La chaussure seule se montre entière : arrière du col et intérieur compris.
            Part shoe;
            bool keepWhole = _shoeWhole;
            _shoeWhole = true;
            try { shoe = ShoePart(o.Shoe, Rgba.FromHex(o.ShoeColor), skin); }
            finally { _shoeWhole = keepWhole; }
            var b = new Board();
            // En quinconce, celle de derrière un peu plus haut : une paire bien groupée, presque carrée.
            // (claquettes : plus basses, donc plus serrées.)
            bool low = o.Shoe == Core.Shoe.Slides;
            b.Put(shoe, low ? -0.09f : -0.16f, low ? 0.84f : 0.86f, 0f, flipX: true);
            b.Put(shoe, low ? 0.09f : 0.16f, 0.6f);
            return b.Img;
        }

        /// <summary>
        /// L'accessoire sans visage : la tête est dessinée avec et sans l'accessoire (sans cheveux), et on ne garde que ce
        /// qui change. Marche pour tout ce qui se pose sur la tête (chapeau, lunettes, moustache, oreilles…).
        /// </summary>
        /// <summary>
        /// Une coiffure seule, comme une perruque pleine (icône de l'onglet Cheveux : sans visage, on ne la confond pas
        /// avec le portrait de l'onglet Visage). Sans halo, comme les autres icônes d'onglet.
        /// </summary>
        public static Raster HairOnly(HairStyle style, int hairColor, int n, bool halo = true)
        {
            var a = new AvatarState { hair = (int)style, hairColor = hairColor };
            return HeadArtist.Wig(AvatarCatalog.ToHead(a), n * 2).FitSquare(n, 0.04f);
        }

        static Raster AccessoryOnly(AvatarState a, AvatarItem it, int n)
        {
            var bare = a.Clone();
            bare.hair = (int)HairStyle.None;
            bare.accessory = bare.eyewear = bare.beard = bare.mark = 0;
            var dressed = bare.Clone();
            AvatarCatalog.Wear(dressed, it);
            var head = AvatarCatalog.ToHead(dressed);
            var plain = AvatarCatalog.ToHead(bare);
            // Une petite pièce (trèfle, fleur, nœud) est redessinée plus grand, pour arriver dans la carte à sa taille
            // finale sans jamais être agrandie (une image agrandie est floue).
            var only = AccessoryLayer(head, plain, n * 2);
            int span = InkSpan(only);
            if (span > 0 && span < n)
                only = AccessoryLayer(head, plain, Math.Min(n * 8, (int)(n * 2 * (n * 1.02f / span)) + 2));
            // Marge fine : une pièce large (lunettes, bandeau) remplit sa carte.
            // Le monocle, presque carré, garde de l'air autour.
            return only.FitSquare(n, it.Tab == AvatarTab.Eyewear && it.Value == (int)Accessory.Monocle ? 0.12f : 0.03f);
        }

        /// <summary>L'objet seul, dessiné sur une tête de côté <paramref name="big"/> puis détouré.</summary>
        static Raster AccessoryLayer(HeadDef head, HeadDef plain, int big)
        {
            HeadArtist.HatShadowOff = true;
            Raster without, with, layer;
            try
            {
                without = HeadArtist.Portrait(plain, big, Expression.Calm);
                with = HeadArtist.Portrait(head, big, Expression.Calm);
                // L'objet lui-même (calque du dessus) : ses vrais pixels, sans la peau ni les yeux vus à travers.
                layer = HeadArtist.Front(head, big, 2);
            }
            finally { HeadArtist.HatShadowOff = false; }
            var only = new Raster(big, big);
            for (int i = 0; i < with.Pixels.Length; i++)
            {
                var l = layer.Pixels[i];
                if (l.a > 0) { only.Pixels[i] = l; continue; }
                // Ce que l'objet ajoute derrière la tête (oreilles, auréole…) : la différence avec la tête nue.
                var p = with.Pixels[i];
                var q = without.Pixels[i];
                int d = Math.Abs(p.r - q.r) + Math.Abs(p.g - q.g) + Math.Abs(p.b - q.b) + Math.Abs(p.a - q.a) * 2;
                if (d > 40) only.Pixels[i] = p;
            }
            return only;
        }

        /// <summary>Plus grand côté de la zone dessinée d'une image (0 : image vide).</summary>
        static int InkSpan(Raster img)
        {
            int x0 = img.Width, x1 = -1, y0 = img.Height, y1 = -1;
            for (int y = 0; y < img.Height; y++)
                for (int x = 0; x < img.Width; x++)
                    if (img.Pixels[y * img.Width + x].a > 8)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            return x1 < 0 ? 0 : Math.Max(x1 - x0, y1 - y0) + 1;
        }

        /// <summary>
        /// Médaillon rond qui zoome sur une partie du visage : centre (ax, ay) et rayon k, en rayons de tête depuis le
        /// centre du visage. Bord sombre, comme une loupe.
        /// </summary>
        /// <summary>
        /// Portrait cadré serré : la tête remplit la carte, avec le même cadrage pour toutes les pièces d'un onglet
        /// (<paramref name="zoom"/> : grossissement ; <paramref name="centerY"/> : hauteur du centre, 0 en haut, 1 en bas).
        /// </summary>
        static Raster CloseUp(AvatarState a, int n, float zoom, float centerY, Expression e)
        {
            int big = (int)Math.Round(n * zoom);
            var head = HeadArtist.Portrait(AvatarCatalog.ToHead(a), big, e);
            var img = new Raster(n, n);
            int ox = (big - n) / 2, oy = (int)Math.Round((1f - centerY) * big - n * 0.5f);
            for (int y = 0; y < n; y++)
            {
                int sy = y + oy;
                if (sy < 0 || sy >= big) continue;
                for (int x = 0; x < n; x++)
                {
                    int sx = x + ox;
                    if (sx >= 0 && sx < big) img.Pixels[y * n + x] = head.Pixels[sy * big + sx];
                }
            }
            return img;
        }

        /// <summary>Médaillon du nez : même anneau que les autres médaillons, le nez seul sur la peau.</summary>
        static Raster NoseMedallion(AvatarState a, int nose, int n)
        {
            var skin = Rgba.FromHex(AvatarCatalog.Skins[Math.Max(0, Math.Min(AvatarCatalog.Skins.Length - 1, a.skin))]);
            var img = new Raster(n, n);
            float c = n * 0.5f, rad = n * 0.46f, ring = n * 0.035f;
            HeadArtist.NoseCloseUp(img, c, rad - ring * 0.5f, skin, (NoseShape)nose);
            var disc = Shape.Circle(c, c, rad);
            img.Fill(Shape.Subtract(disc, disc.Grow(-ring)), skin.Outline());
            return img;
        }

        /// <summary>Cadrage du médaillon d'un détail : la joue concernée en gros plan, ou tout le visage s'il a deux côtés.</summary>
        static void MarkFrame(Accessory mark, out float x, out float y, out float k)
        {
            switch (mark)
            {
                case Accessory.Bandage: x = -0.4f; y = -0.2f; k = 0.68f; break;
                case Accessory.HeartPaint: x = -0.4f; y = -0.16f; k = 0.68f; break;
                case Accessory.RainbowPaint: case Accessory.Kiss: x = -0.42f; y = -0.2f; k = 0.66f; break;
                case Accessory.FlowerPaint: x = 0.42f; y = -0.18f; k = 0.66f; break;
                case Accessory.StarPaint: x = 0.4f; y = -0.16f; k = 0.68f; break;
                case Accessory.Lightning: x = -0.42f; y = -0.22f; k = 0.66f; break;
                case Accessory.StarFreckles: x = -0.44f; y = -0.2f; k = 0.62f; break;
                case Accessory.Scar: x = 0.4f; y = -0.16f; k = 0.68f; break;
                case Accessory.Mole: x = 0.36f; y = -0.3f; k = 0.62f; break;
                case Accessory.Glitter: x = -0.42f; y = -0.14f; k = 0.66f; break;
                case Accessory.RedNose: x = 0.02f; y = -0.08f; k = 0.66f; break;
                default: x = 0f; y = -0.06f; k = 1.0f; break;
            }
        }

        static Raster Medallion(AvatarState a, int n, float ax, float ay, float k, Expression e)
        {
            // La tête est dessinée à la taille où la zone voulue fait juste la largeur de l'icône.
            float rad = n * 0.46f;
            int big = (int)Math.Ceiling(rad / (k * 0.29f));
            var head = HeadArtist.Portrait(AvatarCatalog.ToHead(a), big, e);
            HeadArtist.Geometry(big, out float cx, out float cy, out float r);
            float sx = cx + ax * r, sy = cy + ay * r, scale = k * r / rad;
            var skin = Rgba.FromHex(AvatarCatalog.Skins[Math.Max(0, Math.Min(AvatarCatalog.Skins.Length - 1, a.skin))]);
            var img = new Raster(n, n);
            float c = n * 0.5f, ring = n * 0.035f;
            Rgba bg = skin.Shadow(0.82f), line = skin.Outline();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > rad + 1f) continue;
                    // Lecture lissée (entre quatre pixels) ; hors du visage, la peau assombrie (jamais de trou).
                    float fx = sx + dx * scale - 0.5f, fy = sy + dy * scale - 0.5f;
                    int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                    float tx = fx - x0, ty = fy - y0, pr = 0, pg = 0, pb = 0;
                    for (int j = 0; j < 2; j++)
                        for (int i = 0; i < 2; i++)
                        {
                            int qx = x0 + i, qy = y0 + j;
                            var q = qx >= 0 && qy >= 0 && qx < big && qy < big ? head.Pixels[qy * big + qx] : default;
                            float w = (i == 0 ? 1f - tx : tx) * (j == 0 ? 1f - ty : ty), qa = q.a / 255f;
                            pr += w * (q.r * qa + bg.r * (1f - qa)); pg += w * (q.g * qa + bg.g * (1f - qa)); pb += w * (q.b * qa + bg.b * (1f - qa));
                        }
                    // Anneau au bord intérieur fondu sur un pixel.
                    float t = Math.Max(0f, Math.Min(1f, d - (rad - ring) + 0.5f));
                    var p = new Rgba((byte)(pr + (line.r - pr) * t + 0.5f), (byte)(pg + (line.g - pg) * t + 0.5f), (byte)(pb + (line.b - pb) * t + 0.5f));
                    float edge = Math.Max(0f, Math.Min(1f, rad + 0.5f - d));
                    img.Pixels[y * n + x] = new Rgba(p.r, p.g, p.b, (byte)(255 * edge));
                }
            return img;
        }
    }
}
