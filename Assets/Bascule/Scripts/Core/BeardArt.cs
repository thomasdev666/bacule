using System;

namespace Bascule.Core
{
    /// <summary>
    /// Barbes et moustaches de Mon Basile. Une barbe n'est pas un aplat : c'est un volume au bord en mèches pointues, avec
    /// des creux entre les mèches, l'ombre qu'elle porte sur la peau et des poils courbes, clairs et sombres, qui suivent
    /// le sens du poil. Elle épouse la forme du visage choisie.
    /// La moustache tient entre le nez et la bouche : quand on en porte une, la bouche de chaque expression descend juste
    /// assez (<see cref="MouthDrop"/>) pour que la lèvre et les dents restent entières dessous.
    /// Repère : centre (cx, cy), rayon r, y vers le haut ; bas du nez vers −0,25 r, haut de la bouche −0,36 r, menton −0,98 r.
    /// </summary>
    public static partial class HeadArtist
    {
        // ================================================================== Le visage sous la barbe

        /// <summary>Haut de la bouche sous une moustache pleine, et sous une moustache fine (en rayons, depuis cy).</summary>
        const float LipUnderMustache = -0.47f, LipUnderThin = -0.415f;

        /// <summary>
        /// Ce que la barbe change au visage (nom des images en cache) : 0 rien, 1 barbe complète (rose des joues coupé,
        /// bouche baissée), 2 moustache pleine (bouche baissée), 3 moustache fine, 4 favoris (rose des joues coupé), 5 mouche.
        /// </summary>
        public static int FaceGroup(Accessory beard)
        {
            switch (beard)
            {
                case Accessory.FullBeard: case Accessory.LongBeard: return 1;
                case Accessory.Mustache: case Accessory.Handlebar: case Accessory.Goatee: return 2;
                case Accessory.ThinMustache: return 3;
                case Accessory.Sideburns: return 4;
                case Accessory.SoulPatch: return 5;
                default: return 0;
            }
        }

        /// <summary>
        /// De combien descend la bouche d'une expression (en rayons) pour laisser sa place à la moustache : son bord haut
        /// passe sous la moustache, sans que le bas de la bouche touche le menton.
        /// </summary>
        static float MouthDrop(Expression e, FaceLook look)
        {
            int g = look == null ? 0 : FaceGroup(look.Beard);
            // Mouche : la bouche monte d'un rien, la touffe tient entre la lèvre et le menton.
            if (g == 5) return e == Expression.Grin || e == Expression.Happy ? -0.035f : 0f;
            if (g != 1 && g != 2 && g != 3) return 0f;
            float ms = look.Mouth == MouthShape.Small ? 0.8f : look.Mouth == MouthShape.Big ? 1.17f : 1f;
            float top, bottom;
            switch (e)
            {
                case Expression.Calm: top = -0.39f + 0.048f * ms; bottom = -0.39f - 0.17f * ms; break;
                case Expression.Grin: top = -0.43f + 0.076f * ms; bottom = -0.43f - 0.27f * ms; break;
                case Expression.Happy: top = -0.43f + 0.078f * ms; bottom = -0.43f - 0.28f * ms; break;
                case Expression.Wink: top = -0.4f + 0.053f * ms; bottom = -0.4f - 0.19f * ms; break;
                case Expression.Surprised: top = -0.45f + 0.17f * ms; bottom = -0.45f - 0.17f * ms; break;
                case Expression.Grimace: top = -0.41f + 0.17f * ms; bottom = -0.41f - 0.17f * ms; break;
                case Expression.Effort: top = -0.41f + 0.14f * ms; bottom = -0.41f - 0.14f * ms; break;
                // Bouches en trait : le trait entier passe sous la moustache.
                case Expression.Tense: top = -0.3f; bottom = -0.44f; break;
                case Expression.Sleepy: top = -0.3f; bottom = -0.44f; break;
                case Expression.Tongue: top = -0.33f; bottom = -0.66f; break;
                case Expression.Smirk: top = -0.3f; bottom = -0.5f; break;
                default: top = -0.35f; bottom = -0.54f; break; // Sad
            }
            if (look.Mouth == MouthShape.Fangs && (e == Expression.Grimace || e == Expression.Effort)) bottom -= 0.07f;
            float drop = top - (g == 3 ? LipUnderThin : LipUnderMustache) + (look.LipColor != null ? 0.025f : 0f);
            return Math.Max(0f, Math.Min(drop, bottom + 0.855f));
        }

        /// <summary>Les joues qu'une barbe complète laisse nues : elles s'élargissent vers les tempes, la barbe s'y affine en pattes.</summary>
        static Shape BeardCheeks(float cx, float cy, float r) =>
            Shape.Smooth(Shape.Box(cx, cy + 0.25f * r, 0.77f * r, 0.68f * r, 0.52f * r), Shape.Oval(cx, cy + 0.62f * r, 1.0f * r, 0.85f * r), 0.12f * r);

        /// <summary>La peau des joues à l'intérieur des favoris.</summary>
        static Shape SideburnCheeks(float cx, float cy, float r) => Shape.Oval(cx, cy + 0.32f * r, 0.865f * r, 1.1f * r);

        /// <summary>Peau où peut se poser le rose des joues avec cette barbe (null : partout).</summary>
        static Shape BlushArea(FaceLook look, float cx, float cy, float r)
        {
            int g = look == null ? 0 : FaceGroup(look.Beard);
            if (g == 1) return BeardCheeks(cx, cy, r).Grow(-0.05f * r);
            if (g != 4) return null;
            // Favoris : le rose s'éteint en douceur avant les poils (bord fondu, pas de coupe nette).
            var o = SideburnCheeks(cx, cy, r);
            float soft = 0.13f * r;
            return new Shape((x, y) => (o.D(x, y) + 0.03f * r) / soft + 1f, o.X0, o.Y0, o.X1, o.Y1);
        }

        // ================================================================== Poils

        /// <summary>Sens du poil en un point (vecteur, pas forcément unitaire).</summary>
        delegate void Flow(float x, float y, out float ux, out float uy);

        /// <summary>Un poil courbe : il part de (x, y) et suit le sens du poil sur la longueur len, en s'affinant.</summary>
        static Shape Hair(float x, float y, float len, float w, Flow flow, float turn = 0f, int steps = 3)
        {
            Shape s = null;
            float co = (float)Math.Cos(turn), si = (float)Math.Sin(turn);
            for (int i = 0; i < steps; i++)
            {
                flow(x, y, out float ux, out float uy);
                float l = (float)Math.Sqrt(ux * ux + uy * uy) + 1e-4f, dx = (ux * co - uy * si) / l, dy = (ux * si + uy * co) / l;
                float nx = x + dx * len / steps, ny = y + dy * len / steps;
                // Fin aux deux bouts, plein au milieu.
                float wa = w * (i == 0 ? 0.45f : 1f), wb = w * (i == steps - 1 ? 0.2f : 1f);
                var seg = Shape.Tapered(x, y, wa, nx, ny, wb);
                s = s == null ? seg : Shape.Union(s, seg);
                x = nx; y = ny;
            }
            return s;
        }

        /// <summary>Poils fins dans une barbe : un sur trois sombre, les autres clairs, avec un peu de désordre.</summary>
        static void Strands(Raster img, Shape s, Rgba c, float r, uint seed, Flow flow, int n, float len, float w, float mess = 0.35f)
        {
            var rng = new GameRng(seed);
            float bx0 = Math.Max(s.X0, 0f), by0 = Math.Max(s.Y0, 0f), bx1 = Math.Min(s.X1, img.Width), by1 = Math.Min(s.Y1, img.Height);
            if (bx1 <= bx0 || by1 <= by0) return;
            var light = c.Light(1.28f).WithAlpha(0.3f);
            var dark = c.Shadow(0.6f).WithAlpha(0.3f);
            for (int i = 0, tries = 0; i < n && tries < n * 14; tries++)
            {
                float px = bx0 + rng.NextFloat() * (bx1 - bx0), py = by0 + rng.NextFloat() * (by1 - by0);
                float turn = (rng.NextFloat() - 0.5f) * mess, grow = 0.6f + 0.8f * rng.NextFloat();
                if (s.D(px, py) > -w) continue;
                Detail(img, s, Hair(px, py, len * grow, w, flow, turn), i % 3 == 0 ? dark : light);
                i++;
            }
        }

        /// <summary>Mèche en feuille : pointe en (x, y), dirigée selon (ux, uy) unitaire, longueur len, demi-largeur w, bords bombés.</summary>
        static Shape Leaf(float x, float y, float ux, float uy, float len, float w)
        {
            float a = len * 0.5f, big = (a * a + w * w) / (2f * w), o = big - w, mx = x - ux * a, my = y - uy * a;
            var s = Shape.Intersect(Shape.Circle(mx - uy * o, my + ux * o, big), Shape.Circle(mx + uy * o, my - ux * o, big));
            return new Shape(s.D, mx - a - w, my - a - w, mx + a + w, my + a + w);
        }

        /// <summary>
        /// Bord en mèches, le même des deux côtés du visage : n mèches pointues par côté le long du bord extérieur, vues du
        /// point (0, fy), de l'angle a0 (près de l'oreille) à −90° (sous le menton, une mèche au milieu). Entre deux mèches,
        /// un creux sombre remonte dans la barbe : gx, gy reçoivent leur départ (coordonnées relatives, côté droit).
        /// </summary>
        static Shape Tufted(Shape s, float cx, float cy, float r, float fy, float a0, int n, float len, float w, Flow flow, uint seed, float[] gx, float[] gy)
        {
            var rng = new GameRng(seed);
            void Edge(double deg, out float ex, out float ey)
            {
                double a = deg * Math.PI / 180;
                float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a), t = 2f * r;
                while (t > 0f && s.D(cx + ux * t, cy + fy * r + uy * t) > 0f) t -= 0.01f * r;
                ex = ux * t; ey = fy * r + uy * t;
            }
            Shape res = s;
            float step = (-90f - a0) / n;
            for (int i = 0; i <= n; i++)
            {
                // Une grande mèche, une petite : le bord vit sans avoir l'air d'une scie.
                float grow = (i == n ? 1.15f : i % 2 == 0 ? 0.72f : 1f) * (0.92f + 0.16f * rng.NextFloat()), jit = i == n ? 0f : (rng.NextFloat() - 0.5f) * 0.3f;
                Edge(a0 + step * (i + jit), out float ex, out float ey);
                flow(cx + ex, cy + ey, out float ux, out float uy);
                float l = (float)Math.Sqrt(ux * ux + uy * uy) + 1e-4f; ux /= l; uy /= l;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (i == n && sd > 0) continue;
                    res = Shape.Smooth(res, Leaf(cx + sd * (ex + ux * len * grow), cy + ey + uy * len * grow, sd * ux, uy, len * grow + 2.2f * w, w), 0.02f * r);
                }
                if (i < n && gx != null) { Edge(a0 + step * (i + 0.5f), out gx[i], out gy[i]); }
            }
            return res;
        }

        /// <summary>Creux entre les mèches : des traits sombres qui remontent du bord dans la barbe, un filet clair à côté.</summary>
        static void Grooves(Raster img, Shape s, Rgba c, float cx, float cy, float r, Flow flow, float[] gx, float[] gy, float len, float w)
        {
            void Up(float x, float y, out float ux, out float uy) { flow(x, y, out ux, out uy); ux = -ux; uy = -uy; }
            for (int i = 0; i < gx.Length; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float x = cx + sd * gx[i], y = cy + gy[i], l = len * (i % 2 == 0 ? 1f : 0.7f);
                    Detail(img, s, Hair(x + 0.022f * r, y, l * 0.85f, w * 1.1f, Up, 0f, 5), c.Light(1.3f).WithAlpha(0.32f), 1.5f);
                    Detail(img, s, Hair(x, y, l, w, Up, 0f, 5), c.Shadow(0.5f).WithAlpha(0.6f));
                }
        }

        /// <summary>Peint le volume d'une pièce de barbe : ombre portée, contour, lumière en haut, ombre en bas.</summary>
        static void Fur(Raster img, Shape s, Shape skin, Rgba c, float r)
        {
            // Ombre portée sur la peau, juste sous la pièce.
            if (skin != null)
                img.FillClipped(Shape.Intersect(skin, s.Grow(0.12f * r)), s.Move(0.012f * r, -0.035f * r), Rgba.FromHex("#3A2A50").WithAlpha(0.22f), 0.05f * r);
            Toon.Part(img, s, c, r * 2f, new Toon.Style { Outline = 0.021f, Shade = 0.045f, Soft = 0.07f, ShadeStrength = 0.68f, Rim = 0.022f, RimOpacity = 0.45f, Specular = false });
            float top = Math.Min(s.Y1, img.Height), bottom = Math.Max(s.Y0, 0f);
            img.FillClipped(s, s, Paint.Linear(Rgba.White.WithAlpha(0.1f), 0, top, c.Shadow(0.5f).WithAlpha(0.3f), 0, bottom), 1f);
        }

        /// <summary>Couleur d'une barbe : un peu plus sombre que les cheveux ; une barbe blanche ou blonde reste claire.</summary>
        static Rgba BeardColor(Rgba hair)
        {
            float l = (0.3f * hair.r + 0.59f * hair.g + 0.11f * hair.b) / 255f;
            return hair.Shade(0.86f + 0.15f * Math.Max(0f, Math.Min(1f, (l - 0.4f) / 0.35f)));
        }

        // ================================================================== Moustaches

        /// <summary>La place du nez choisi : la moustache se creuse autour, le nez reste entier.</summary>
        static Shape NoseSpace(float cx, float cy, float r, NoseShape kind)
        {
            switch (kind)
            {
                case NoseShape.Small: return Shape.Oval(cx + 0.02f * r, cy - 0.13f * r, 0.1f * r, 0.085f * r);
                case NoseShape.Button: return Shape.Circle(cx + 0.02f * r, cy - 0.12f * r, 0.115f * r);
                case NoseShape.Wide: return Shape.Oval(cx + 0.02f * r, cy - 0.13f * r, 0.21f * r, 0.12f * r);
                case NoseShape.Pointed: return Shape.Poly(cx - 0.035f * r, cy, cx + 0.115f * r, cy - 0.17f * r, cx - 0.05f * r, cy - 0.165f * r).Grow(0.04f * r);
                case NoseShape.Long: return Shape.Oval(cx + 0.03f * r, cy - 0.1f * r, 0.105f * r, 0.19f * r);
                case NoseShape.Line: return Shape.Circle(cx + 0.02f * r, cy - 0.13f * r, 0.1f * r);
                default: return Shape.Oval(cx + 0.03f * r, cy - 0.13f * r, 0.15f * r, 0.12f * r);
            }
        }

        /// <summary>
        /// Moustache décrite par la ligne d'une moitié, du milieu vers la pointe : x, y (en rayons) et demi-épaisseur.
        /// Les poils et les creux suivent cette ligne.
        /// </summary>
        static void DrawMustache(Raster img, HeadDef h, Shape skin, Rgba c, float cx, float cy, float r, uint seed, int strands, params float[] line)
        {
            int n = line.Length / 3;
            var p = (float[])line.Clone();
            // Une ancienne tête garde les visages communs à toutes (la bouche ne descend pas) : moustache aplatie.
            if (h.Look == null)
                for (int i = 0; i < n; i++) { p[3 * i + 1] = -0.225f + (p[3 * i + 1] + 0.225f) * 0.66f; p[3 * i + 2] *= 0.62f; }
            Shape Half(int sd)
            {
                Shape s = null;
                for (int i = 0; i + 1 < n; i++)
                {
                    var seg = Shape.Tapered(cx + sd * p[3 * i] * r, cy + p[3 * i + 1] * r, p[3 * i + 2] * r, cx + sd * p[3 * i + 3] * r, cy + p[3 * i + 4] * r, p[3 * i + 5] * r);
                    s = s == null ? seg : Shape.Smooth(s, seg, 0.05f * r);
                }
                return s;
            }
            var m = Shape.Subtract(Shape.Smooth(Half(-1), Half(1), 0.03f * r), NoseSpace(cx, cy, r, h.Nose).Grow(0.028f * r));
            Fur(img, m, skin, c, r);

            // Une courbe qui suit la moitié sd, décalée de t demi-épaisseurs, du point u0 au point u1 de la ligne.
            Shape Along(int sd, float t, float u0, float u1, float w)
            {
                Shape s = null; float ox = 0, oy = 0; const int steps = 7;
                for (int k = 0; k <= steps; k++)
                {
                    float u = (u0 + (u1 - u0) * k / steps) * (n - 1);
                    int i = Math.Min(n - 2, (int)u); float f = u - i;
                    float dx = p[3 * i + 3] - p[3 * i], dy = p[3 * i + 4] - p[3 * i + 1], dl = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-4f;
                    float half = (p[3 * i + 2] + (p[3 * i + 5] - p[3 * i + 2]) * f) * t;
                    float x = cx + sd * (p[3 * i] + dx * f - dy / dl * half) * r, y = cy + (p[3 * i + 1] + dy * f + dx / dl * half) * r;
                    if (k > 0)
                    {
                        var seg = Shape.Tapered(ox, oy, w * (k == 1 ? 0.4f : 1f), x, y, w * (k == steps ? 0.2f : 1f));
                        s = s == null ? seg : Shape.Union(s, seg);
                    }
                    ox = x; oy = y;
                }
                return s;
            }
            var rng = new GameRng(seed);
            var light = c.Light(1.3f); var dark = c.Shadow(0.52f);
            for (int i = 0; i < strands; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float t = rng.NextFloat() * 1.7f - 0.85f, u0 = 0.02f + rng.NextFloat() * 0.6f;
                    Detail(img, m, Along(sd, t, u0, Math.Min(1f, u0 + 0.22f + 0.2f * rng.NextFloat()), 0.008f * r), i % 3 == 0 ? dark.WithAlpha(0.32f) : light.WithAlpha(0.32f));
                }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // Lumière sur le dessus, creux entre les mèches.
                Detail(img, m, Along(sd, 0.5f, 0.12f, 0.6f, 0.022f * r), light.WithAlpha(0.35f), 0.03f * r);
                Detail(img, m, Along(sd, -0.35f, 0.1f, 0.8f, 0.01f * r), dark.WithAlpha(0.6f));
                Detail(img, m, Along(sd, 0.2f, 0.3f, 0.92f, 0.009f * r), dark.WithAlpha(0.5f));
            }
            // Raie au milieu.
            Detail(img, m, Shape.Tapered(cx, cy - 0.2f * r, 0.012f * r, cx, cy - 0.44f * r, 0.006f * r), dark.WithAlpha(0.6f));
        }

        /// <summary>Largeur de la bouche choisie (1 = normale) : la barbe s'écarte d'autant.</summary>
        static float MouthScale(HeadDef h) =>
            h.Look == null ? 1f : h.Look.Mouth == MouthShape.Small ? 0.8f : h.Look.Mouth == MouthShape.Big ? 1.17f : 1f;

        // ================================================================== Barbes

        /// <summary>
        /// Dessine une barbe ou une moustache. Renvoie faux si l'accessoire n'en est pas une.
        /// Elle se dessine en deux fois : la barbe des joues et du menton sous la bouche (back, calque du fond, pour que
        /// la bouche de chaque expression passe par-dessus), la moustache par-dessus la bouche (calque de devant).
        /// </summary>
        static bool DrawBeard(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba hair, bool back)
        {
            if (Accessories.SlotOf(which) != AccessorySlot.Beard || which == Accessory.None) return false;
            var c = BeardColor(hair);
            var face = FaceOutline(cx, cy, r, h.Shape);
            // Une grande bouche écarte un peu les pointes de la moustache et les bras du bouc.
            float mw = Math.Max(1f, 1f + (MouthScale(h) - 1f) * 0.8f);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            float R(float a) => a * r;

            if (!back)
            {
                switch (which)
                {
                    case Accessory.Mustache:
                        DrawMustache(img, h, face, c, cx, cy, r, 21, 16, 0.03f, -0.3f, 0.078f, 0.2f, -0.335f, 0.09f, 0.4f * mw, -0.385f, 0.058f, 0.55f * mw, -0.45f, 0.014f);
                        break;
                    case Accessory.ThinMustache:
                        // Moustache fine, taillée au cordeau, qui suit la lèvre.
                        DrawMustache(img, h, face, c, cx, cy, r, 22, 7, 0.03f, -0.315f, 0.036f, 0.18f, -0.325f, 0.042f, 0.34f * mw, -0.355f, 0.03f, 0.47f * mw, -0.4f, 0.01f);
                        break;
                    case Accessory.Handlebar:
                        // Moustache en guidon : pleine au milieu, les pointes relevées en crochet.
                        DrawMustache(img, h, face, c, cx, cy, r, 23, 16, 0.03f, -0.3f, 0.078f, 0.19f, -0.34f, 0.09f, 0.38f, -0.385f, 0.06f, 0.53f, -0.385f, 0.044f, 0.635f, -0.325f, 0.032f, 0.66f, -0.225f, 0.022f, 0.61f, -0.165f, 0.012f);
                        break;
                    case Accessory.Goatee:
                        DrawMustache(img, h, null, c, cx, cy, r, 26, 16, 0.03f, -0.3f, 0.078f, 0.2f, -0.335f, 0.088f, 0.42f * mw, -0.395f, 0.066f, 0.545f * mw, -0.52f, 0.03f);
                        break;
                    case Accessory.FullBeard:
                    case Accessory.LongBeard:
                        DrawMustache(img, h, null, c, cx, cy, r, 30, 20, 0.03f, -0.3f, 0.08f, 0.21f, -0.335f, 0.094f, 0.44f * mw, -0.395f, 0.066f, 0.62f * mw, -0.5f, 0.014f);
                        break;
                }
                return true;
            }

            // Sens du poil : vers le bas, en s'ouvrant un peu vers les côtés.
            void Down(float x, float y, out float ux, out float uy) { ux = (x - cx) / r * 0.5f; uy = -0.8f; }

            switch (which)
            {
                case Accessory.SoulPatch:
                {
                    // Mouche : une petite touffe en pointe, entre la lèvre et le menton.
                    var p = Shape.Tapered(cx, Y(-0.765f), R(0.075f), cx, Y(-0.92f), R(0.012f));
                    for (int sd = -1; sd <= 1; sd += 2)
                        p = Shape.Smooth(p, Shape.Tapered(X(sd * 0.065f), Y(-0.76f), R(0.055f), X(sd * 0.065f), Y(-0.865f), R(0.01f)), R(0.02f));
                    Fur(img, p, face, c, r);
                    Strands(img, p, c, r, 24, Down, 12, R(0.07f), R(0.008f));
                    break;
                }
                case Accessory.Goatee:
                {
                    // Bouc : la barbe du menton entoure la bouche ; ses deux bras montent en s'affinant sous les pointes de la
                    // moustache (aucun bord ne dépasse au-dessus d'elle).
                    void Point(float x, float y, out float ux, out float uy) { float d = (x - cx) / r; ux = y > Y(-0.8f) ? d * 0.1f : -d * 0.45f; uy = -0.8f; }
                    var s = Shape.Smooth(Shape.Oval(cx, Y(-0.72f), R(0.5f * mw), R(0.32f)), Shape.Oval(cx, Y(-0.9f), R(0.42f), R(0.24f)), R(0.1f));
                    for (int sd = -1; sd <= 1; sd += 2)
                        s = Shape.Smooth(s, Shape.Tapered(X(sd * 0.525f * mw), Y(-0.47f), R(0.03f), X(sd * 0.5f * mw), Y(-0.74f), R(0.11f)), R(0.08f));
                    s = Shape.Smooth(s, Shape.Tapered(cx, Y(-1.0f), R(0.24f), cx, Y(-1.2f), R(0.05f)), R(0.08f));
                    var gx = new float[4]; var gy = new float[4];
                    s = Tufted(s, cx, cy, r, -0.6f, -28f, 4, R(0.11f), R(0.085f), Point, 31, gx, gy);
                    Fur(img, s, face, c, r);
                    Strands(img, s, c, r, 25, Point, 70, R(0.16f), R(0.0085f));
                    Grooves(img, s, c, cx, cy, r, Point, gx, gy, R(0.26f), R(0.012f));
                    break;
                }
                case Accessory.ChinStrap:
                {
                    // Collier : une bande nette qui suit la mâchoire d'une oreille à l'autre, plus large au menton.
                    void Along(float x, float y, out float ux, out float uy) { ux = (x - cx) / r * 0.2f - (x - cx) / r * Math.Max(0f, (cy - y) / r) * 0.9f; uy = -0.6f; }
                    var inner = Shape.Smooth(face.Grow(R(-0.14f)).Move(0, R(0.06f)), Shape.Oval(cx, Y(0.62f), R(1.0f), R(0.85f)), R(0.08f));
                    var s = Shape.Subtract(Shape.Intersect(face.Grow(R(0.045f)), Shape.HalfPlane(0, 1, Y(0.34f))), inner);
                    Fur(img, s, face, c, r);
                    Strands(img, s, c, r, 27, Along, 110, R(0.12f), R(0.0085f));
                    break;
                }
                case Accessory.Sideburns:
                {
                    // Favoris : une patte de largeur régulière qui prolonge la mèche de tempe, longe la joue et finit en mèches.
                    void Side(float x, float y, out float ux, out float uy) { ux = -(x - cx) / r * 0.22f; uy = -0.8f; }
                    // Bord intérieur : la joue, jamais plus loin que 0,2 r du contour (patte régulière sur un visage large).
                    var skinIn = Shape.Union(SideburnCheeks(cx, cy, r), face.Grow(R(-0.2f)));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var side = Shape.Intersect(Shape.Subtract(face.Grow(R(0.045f)), skinIn), Shape.HalfPlane(-sd, 0, -sd * cx));
                        // Du haut de la tempe à la hauteur de la bouche, bout arrondi.
                        var s = Shape.Intersect(side, Shape.Box(X(sd * 0.9f), Y(0.1f), R(0.4f), R(0.47f), R(0.2f)));
                        // Trois petites mèches au bout, vers le bas et un peu vers la bouche.
                        for (int i = 0; i < 3; i++)
                            s = Shape.Smooth(s, Leaf(X(sd * (0.9f - 0.07f * i)), Y(-0.44f + 0.035f * i - (i == 1 ? 0.03f : 0f)), -sd * 0.26f, -0.966f, R(0.2f), R(0.05f)), R(0.03f));
                        Fur(img, s, face, c, r);
                        Strands(img, s, c, r, (uint)(28 + sd), Side, 34, R(0.13f), R(0.0085f));
                    }
                    break;
                }
                case Accessory.Stubble:
                {
                    // Barbe de trois jours : une ombre douce et des poils très courts, sans contour.
                    var jaw = Shape.Subtract(Shape.Intersect(face, Shape.HalfPlane(0, 1, Y(0.3f))), BeardCheeks(cx, cy, r));
                    var lipHair = Shape.Union(Shape.Tapered(cx, Y(-0.31f), R(0.07f), X(0.5f), Y(-0.42f), R(0.06f)), Shape.Tapered(cx, Y(-0.31f), R(0.07f), X(-0.5f), Y(-0.42f), R(0.06f)));
                    var all = Shape.Union(jaw, lipHair);
                    var tone = hair.Shade(0.5f);
                    img.FillClipped(face, all, tone.WithAlpha(0.32f), R(0.1f));
                    var rng = new GameRng(7);
                    for (int i = 0, tries = 0; i < 430 && tries < 8000; tries++)
                    {
                        float px = cx + (rng.NextFloat() * 2f - 1f) * 1.05f * r, py = cy + (0.25f - rng.NextFloat() * 1.35f) * r, tilt = (rng.NextFloat() - 0.5f) * 0.4f;
                        if (all.D(px, py) > -R(0.01f) || face.D(px, py) > -R(0.035f)) continue;
                        Detail(img, face, Hair(px, py, R(0.04f), R(0.0085f), Down, tilt, 1), tone.WithAlpha(0.42f));
                        i++;
                    }
                    break;
                }
                case Accessory.FullBeard:
                case Accessory.LongBeard:
                {
                    // Barbe complète : des pattes au menton ; la bouche et la moustache passent par-dessus.
                    bool longB = which == Accessory.LongBeard;
                    var skinIn = BeardCheeks(cx, cy, r);
                    // Barbe longue : les poils se rejoignent vers la pointe.
                    void Fall(float x, float y, out float ux, out float uy)
                    {
                        float d = (x - cx) / r, k = longB ? (y > Y(-0.6f) ? 0.4f : 0.4f - (Y(-0.6f) - y) / r * 1.5f) : 0.55f;
                        ux = d * Math.Max(-0.45f, k); uy = -0.8f;
                    }
                    var s = Shape.Subtract(Shape.Intersect(face.Grow(R(0.06f)), Shape.HalfPlane(0, 1, Y(0.34f))), skinIn);
                    s = longB
                        ? Shape.Smooth(s, Shape.Smooth(Shape.Oval(cx, Y(-0.88f), R(0.7f), R(0.36f)), Shape.Tapered(cx, Y(-0.98f), R(0.4f), cx, Y(-1.1f), R(0.16f)), R(0.15f)), R(0.1f))
                        : Shape.Smooth(s, Shape.Oval(cx, Y(-0.86f), R(0.66f), R(0.28f)), R(0.1f));
                    int n = longB ? 6 : 5;
                    var gx = new float[n]; var gy = new float[n];
                    s = Tufted(s, cx, cy, r, -0.2f, longB ? -14f : -12f, n, R(longB ? 0.13f : 0.12f), R(longB ? 0.13f : 0.15f), Fall, 34, gx, gy);
                    Fur(img, s, face, c, r);
                    // Creux d'ombre autour de la bouche et sous la moustache.
                    Detail(img, s, Shape.Oval(cx, Y(-0.6f), R(0.5f * mw), R(0.3f)), c.Shadow(0.55f).WithAlpha(0.35f), R(0.2f));
                    Strands(img, s, c, r, 29, Fall, longB ? 200 : 150, R(longB ? 0.2f : 0.16f), R(0.009f));
                    Grooves(img, s, c, cx, cy, r, Fall, gx, gy, R(longB ? 0.42f : 0.32f), R(0.014f));
                    break;
                }
            }
            return true;
        }
    }
}
