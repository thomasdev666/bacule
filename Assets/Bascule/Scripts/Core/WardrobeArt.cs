using System;
using System.Collections.Generic;

namespace Bascule.Core
{
    /// <summary>
    /// Vêtements ajoutés avec les passes de saison : jupe plissée, bermuda cargo, pantalon large ; claquettes, bottes de
    /// pluie, baskets de course ; motifs chevrons, camouflage et flammes ; écussons flamme, diamant et planète. Mêmes règles
    /// que le reste de la garde-robe (OutfitArt.cs) : tissu uni au genou, un seul contour, mêmes pivots.
    /// </summary>
    public static partial class MascotArtist
    {
        // ================================================================== Outils

        /// <summary>Tout ce qui est déjà dessiné sur l'image (copie de son opacité) : pour assombrir une pièce sans en déborder.</summary>
        static Shape Drawn(Raster img)
        {
            int w = img.Width, h = img.Height;
            var a = new byte[w * h];
            for (int i = 0; i < a.Length; i++) a[i] = img.Pixels[i].a;
            return new Shape((x, y) =>
            {
                int px = (int)x, py = (int)y;
                return px < 0 || py < 0 || px >= w || py >= h ? 1f : 0.5f - a[py * w + px] / 255f;
            }, 0, 0, w, h);
        }

        /// <summary>
        /// Ellipse très aplatie à la distance exacte (polygone) : le contour garde la même épaisseur partout, là où
        /// <see cref="Shape.Ellipse"/>, approchée, le ferait gonfler en « ailes » aux deux pointes.
        /// </summary>
        static Shape Ring(float x, float y, float rx, float ry)
        {
            var p = new float[96];
            for (int i = 0; i < 48; i++)
            {
                double a = i * Math.PI / 24;
                p[i * 2] = x + rx * (float)Math.Cos(a); p[i * 2 + 1] = y + ry * (float)Math.Sin(a);
            }
            return Shape.Poly(p);
        }

        static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
        static float Ease(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        static float Mix(float a, float b, float t) => a + (b - a) * t;

        // ================================================================== Jupe

        /// <summary>Longueur du pan de jupe porté par la cuisse (unités) : caché sous la jupe debout, il suit le genou qui s'écarte.</summary>
        const float SkirtOnThigh = 0.61f;

        /// <summary>
        /// Jupe plissée : une seule pièce autour des deux jambes, de la taille à la mi-cuisse, posée par-dessus. Les plis
        /// partent en éventail de la ceinture ; l'ourlet est bombé (plus bas au milieu), le tissu fait le tour des jambes.
        /// Sous une robe de magicien, elle tombe droit pour ne pas dépasser de la robe.
        /// </summary>
        static Part SkirtPart(Rgba color, Rgba pin, bool underRobe)
        {
            var part = Canvas(2.3f, 1.6f, out var img, out float cx, out float cy);
            float u = U, line = Frame.Natural && Frame.NoLine ? Frame.Line : 0f;
            const float yTop = 0.44f, yHem = -0.57f, belt = 0.31f;
            float wTop = Frame.Waist - 0.02f + line, wHem = (underRobe ? 0.6f : 0.77f) + line;
            const int pleats = 11;
            // Demi-largeur à la hauteur y (unités) : droite à la ceinture, puis évasée, un peu en cloche.
            float Half(float y)
            {
                float t = Clamp01((belt - y) / (belt - yHem));
                return wTop + (wHem - wTop) * (0.75f * t + 0.25f * t * t);
            }
            float Phase(float x, float y, out float t)
            {
                t = x / Half(y);
                float p = (t + 1f) * 0.5f * pleats;
                return p - (float)Math.Floor(p);
            }
            // Bas de la jupe : bombé, et chaque pli descend un rien plus bas que le précédent.
            float Bottom(float x, float y)
            {
                float p = Phase(x, y, out float t);
                return yHem - 0.1f * (1f - Math.Min(1f, t * t)) - 0.022f * p - line;
            }
            float Dist(float px, float py)
            {
                float x = (px - cx) / u, y = (py - cy) / u;
                float side = (Math.Abs(x) - Half(y)) * 0.93f;
                return Math.Max(side, Math.Max(Bottom(x, y) - y, y - yTop - line)) * u;
            }
            var cloth = new Shape(Dist, cx - (wHem + 0.05f) * u, cy + (yHem - 0.2f) * u, cx + (wHem + 0.05f) * u, cy + (yTop + 0.1f) * u);
            var stripe = Contrast(Rgba.White, color);
            img.Fill(cloth, Paint.Custom((px, py) =>
            {
                float x = (px - cx) / u, y = (py - cy) / u;
                float p = Phase(x, y, out float t), up = y - Bottom(x, y);
                // Liseré du bas : une bande de couleur qui suit les plis.
                float edge = 0.5f / u;
                float band = Clamp01((up - 0.085f) / (2 * edge) + 0.5f) * Clamp01((0.145f - up) / (2 * edge) + 0.5f);
                var c = Rgba.Lerp(color, stripe, band);
                // Chaque pli plat : clair à son bord gauche, il s'enfonce vers la droite sous le pli suivant.
                float open = Ease((belt - 0.02f - y) / 0.3f), wide = 2f * Half(y) / pleats * u;
                float fold = Mix(1.07f, 0.84f, Ease((p - 0.35f) / 0.65f));
                float crease = Math.Max(0f, 1f - Math.Min(p, 1f - p) * wide / (0.014f * u));
                float k = Mix(1f, fold, open) * (1f - 0.34f * crease * open);
                // Volume : plus sombre sur les côtés, une ombre sous le vêtement du haut.
                k *= 1f - 0.2f * Ease((Math.Abs(t) - 0.72f) / 0.28f) - (t > 0 ? 0.05f * t : 0f);
                k *= 1f - 0.16f * Ease((y + 0.12f) / 0.14f) * Ease((belt - y) / 0.05f);
                return k > 1f ? Rgba.Lerp(c, Rgba.White, (k - 1f) * 1.4f) : Rgba.Lerp(c, c.Shadow(0.5f), (1f - k) * 1.6f);
            }));
            BottomMotif(img, cloth, color, false, float.NaN);
            // Ceinture montée, sa surpiqûre et son bouton.
            img.FillClipped(cloth, Shape.Box(cx, cy + (belt + 0.12f) * u, u, 0.12f * u), color.Shade(0.88f), 1f);
            img.FillClipped(cloth, Shape.Box(cx, cy + belt * u, u, 0.01f * u), color.Shade(0.55f), 1f, 0.8f);
            img.FillClipped(cloth, Shape.Box(cx, cy + (yTop + line - 0.02f) * u, u, 0.022f * u), color.Light(1.2f), 0.03f * u, 0.5f);
            Toon.Part(img, Shape.Circle(cx, cy + (belt + yTop + line) * 0.5f * u, 0.036f * u), stripe, 0.12f * u, Limb);
            if (pin.a > 0) Stripes(img, cloth, false, pin);
            // Bord net de l'ourlet, dessiné dans la pièce : il se lit sur les jambes nues.
            img.FillClipped(cloth, cloth.Move(0, 0.028f * u).Not(), color.Outline(), 1f);
            // et le long des côtés, vers le bas : un genou écarté passe derrière la jupe.
            img.FillClipped(cloth, Shape.Intersect(cloth.Grow(-0.024f * u).Not(), Shape.HalfPlane(0, 1, cy - 0.2f * u)),
                Paint.Linear(color.Outline(), 0, cy - 0.5f * u, color.Outline().WithAlpha((byte)0), 0, cy - 0.22f * u), 1f);
            part.PivotY = cy;
            return part;
        }

        /// <summary>
        /// Cuisse nue sous la jupe : ombre portée de la jupe, et un pan de tissu en haut de la cuisse. En partie, quand les
        /// genoux s'écartent, ce pan pousse le côté de la jupe : aucune peau n'apparaît au-dessus de l'ourlet.
        /// </summary>
        static Part SkirtThigh(Rgba skin, Rgba color, bool underRobe) =>
            Segment(MascotRig.Thigh, 0.29f, 0.22f, skin, (img, limb, ax, bx) =>
            {
                if (!(Frame.Natural && Frame.NoLine)) return;
                float u = U, mid = img.Height * 0.5f, line = Frame.Line * u, cut = ax + SkirtOnThigh * u;
                var leg = limb.Grow(line);
                if (skin.a > 0) img.FillClipped(leg, Shape.HalfPlane(1, 0, cut + 0.13f * u), skin.Shadow(0.68f), 0.09f * u, 0.55f);
                if (underRobe) return;
                // Le pan suit les plis et le liseré de la jupe : quand il dépasse, il en est la suite.
                Shape Cut(float up) => RoundCut(cut - (0.05f + up) * u, mid, 0.36f * u, 0.05f * u);
                var tube = Shape.Subtract(leg, Cut(0f));
                img.Fill(tube, color);
                BottomMotif(img, tube, color, true, float.NaN);
                for (int i = -2; i <= 3; i++)
                {
                    float y = mid + (i * 0.085f + 0.03f) * u;
                    img.FillClipped(tube, Shape.Poly(ax, y, cut, y + i * 0.006f * u, cut, y + (i * 0.006f - 0.05f) * u, ax, y - 0.045f * u), color.Shade(0.86f), 0.05f * u, 0.8f);
                    img.FillClipped(tube, Shape.Capsule(ax, y, cut, y + i * 0.006f * u, 0.008f * u), color.Shade(0.68f), 1f, 0.8f);
                }
                img.FillClipped(tube, Shape.Subtract(Cut(0.145f), Cut(0.085f)), Contrast(Rgba.White, color), 1f);
                img.FillClipped(tube, NatBand.Grow(-0.05f * u).Not(), color.Shadow(0.7f), 0.12f * u, 0.45f);
                img.FillClipped(tube, Cut(0.028f), color.Outline(), 1f);
            }, 0);

        /// <summary>
        /// Mollet sous une jupe : le rond du genou est laissé à la cuisse (même peau, même rayon), pour que le tibia, posé
        /// par-dessus, ne morde jamais sur le pan de la jupe.
        /// </summary>
        static Part SkirtShin(Part shin)
        {
            shin.Image.Erase(Shape.HalfPlane(1, 0, shin.PivotX - 0.03f * U), 0.12f * U);   // fondu : aucun trait en travers du genou
            return shin;
        }

        // ================================================================== Bermuda cargo

        /// <summary>
        /// Garniture d'une jambe de bermuda cargo : couture du côté, ourlet surpiqué et grande poche à soufflet avec son
        /// rabat et son bouton-pression. Dessinée sur l'image posée au-dessus du bassin et du genou.
        /// </summary>
        static void CargoLeg(Raster trim, Shape area, float ax, float cut, float mid, float round, Rgba color)
        {
            float u = U;
            var seam = color.Shade(0.6f);
            // Couture du côté, d'un trait de la hanche à l'ourlet.
            float x0 = ax - 0.3f * u;
            trim.FillClipped(area, Shape.Capsule(x0, mid + 0.3f * u, cut, mid + 0.262f * u, 0.009f * u), seam, 1f, 0.8f);
            // Surpiqûre juste au-dessus de l'ourlet.
            float hx = cut - round - 0.115f * u;
            trim.FillClipped(area, Shape.Subtract(RoundCut(hx, mid, 0.36f * u, round), RoundCut(hx + 0.014f * u, mid, 0.36f * u, round)), seam, 1f, 0.7f);
            // Poche : ombre portée, corps en relief avec son pli creux, puis le rabat par-dessus.
            float px = ax + 0.4f * u, py = mid + 0.085f * u, hw = 0.135f * u, hh = 0.15f * u;
            var body = Shape.Box(px, py, hw, hh, 0.035f * u);
            var relief = new Toon.Style { Outline = 0.045f, OutlineColor = color.Shade(0.45f), Shade = 0.07f, Soft = 0.12f, ShadeStrength = 0.82f, Rim = 0.05f, RimOpacity = 0.4f, Specular = false };
            trim.FillClipped(area, body.Move(0.02f * u, -0.03f * u).Grow(0.015f * u), color.Shadow(0.6f), 0.06f * u, 0.5f);
            Toon.Part(trim, body, color.Shade(0.95f), 0.4f * u, relief);
            trim.FillClipped(body, Shape.Box(px + 0.04f * u, py, hw, 0.013f * u), color.Shade(0.6f), 1f, 0.8f);
            var flap = Shape.Union(Shape.Box(px - hw + 0.045f * u, py, 0.06f * u, hh + 0.018f * u, 0.022f * u),
                Shape.Poly(px - hw + 0.08f * u, py - hh - 0.002f * u, px - hw + 0.08f * u, py + hh + 0.002f * u, px - hw + 0.13f * u, py + 0.05f * u, px - hw + 0.13f * u, py - 0.05f * u).Grow(0.01f * u));
            trim.FillClipped(body, flap.Move(0.022f * u, -0.008f * u), color.Shadow(0.55f), 0.03f * u, 0.6f);
            Toon.Part(trim, flap, color.Light(1.06f), 0.4f * u, relief);
            Toon.Part(trim, Shape.Circle(px - hw + 0.09f * u, py, 0.026f * u), Metal, 0.12f * u, new Toon.Style { Outline = 0.08f, Shade = 0.2f, Soft = 0.2f, Rim = 0.1f, RimOpacity = 0.6f, Specular = false });
        }

        // ================================================================== Pantalon large

        /// <summary>Rayons du pantalon large (unités) : hanche, genou ; côté intérieur au genou ; bord serré à la cheville.</summary>
        const float BagHip = 0.34f, BagKnee = 0.36f, BagInKnee = 0.265f, BagCuff = 0.215f, BagInCuff = 0.235f;

        /// <summary>Largeur du pantalon large d'un côté de l'os, à la part t du chemin entre les deux articulations.</summary>
        static float BagSide(float t, bool shin, bool outer)
        {
            if (!shin) return outer ? Mix(BagHip, BagKnee, Clamp01(t)) : Mix(BagInKnee + 0.01f, BagInKnee, Clamp01(t));
            float knee = outer ? BagKnee : BagInKnee, belly = BagInKnee + 0.045f, cuff = outer ? BagCuff : BagInCuff;
            // Dehors, le tissu s'affine dès le mollet (jambe pliée, il ne doit pas cacher la chaussure), puis blouse un peu sur
            // le bord serré ; dedans, il garde son ampleur jusqu'au bord.
            if (outer) return t < 0.7f ? Mix(knee, 0.272f, Ease((t - 0.08f) / 0.62f)) : Mix(0.272f, cuff, Ease((t - 0.7f) / 0.1f));
            return t < 0.5f ? Mix(knee, belly, Ease(t / 0.5f)) : Mix(belly, cuff, Ease((t - 0.56f) / 0.24f));
        }

        /// <summary>
        /// Jambe du pantalon large : même principe que <see cref="GameLeg"/> (tissu uni au genou, bord sombre le long des
        /// côtés seulement), avec beaucoup d'ampleur, qui retombe en blousant sur un bord-côte serré à la cheville.
        /// </summary>
        static void BaggyLeg(Raster img, float ax, float bx, Rgba color, Rgba pin, bool shin)
        {
            float u = U, mid = img.Height * 0.5f, line = Frame.Line * u, len = bx - ax;
            // Distance au bord des deux côtés de la jambe, prolongée au-delà des articulations.
            float Sides(float x, float y)
            {
                float t = (x - ax) / len;
                return Math.Max(y - mid - BagSide(t, shin, true) * u, mid - y - BagSide(t, shin, false) * u);
            }
            // Bout arrondi au genou (et à la hanche pour la cuisse) : la jambe plie autour de l'articulation.
            float Leg(float x, float y)
            {
                float d = Sides(x, y);
                if (x < ax) d = Math.Max(d, (float)Math.Sqrt((x - ax) * (x - ax) + (y - mid) * (y - mid)) - (shin ? BagKnee : BagHip) * u);
                if (x > bx) d = shin ? Math.Max(d, x - bx) : Math.Max(d, (float)Math.Sqrt((x - bx) * (x - bx) + (y - mid) * (y - mid)) - BagKnee * u);
                return d;
            }
            var leg = new Shape(Leg, 0, 0, img.Width, img.Height);
            // Cuisse : le rond entier de la hanche couvre le bassin, puis l'entrejambe se creuse.
            if (!shin) leg = Shape.Smooth(leg, Shape.Circle(ax, mid, BagHip * u), 0.14f * u);
            var cloth = leg.Grow(line);
            for (int i = 0; i < img.Pixels.Length; i++) img.Pixels[i] = default;
            img.Fill(cloth, color);
            var rim = new Shape((x, y) => -0.075f * u - Sides(x, y), 0, 0, img.Width, img.Height);
            if (!shin) rim = Shape.Intersect(rim, Shape.HalfPlane(-1, 0, -(ax + 0.22f * u)));
            img.FillClipped(cloth, rim, color.Shade(0.8f), 0.18f * u, 0.75f);
            Stripes(img, cloth, true, pin);
            var fold = color.Shade(0.64f);
            // Couture du côté, d'un trait de la hanche au bord-côte : sur la garniture, elle passe au-dessus du genou.
            float over = BagKnee * 0.8f * 0.5f * u, half = 0.011f * u;
            float s0 = shin ? ax - over : ax - 0.3f * u, s1 = shin ? ax + len * 0.8f : bx + over;
            var seam = new Shape((x, y) => Math.Max(Math.Abs(y - mid - BagSide((x - ax) / len, shin, true) * 0.8f * u) - half, Math.Max(s0 - x, x - s1)), s0 - 2, 0, s1 + 2, img.Height);
            var trim = shin ? (_trimShin ??= new Raster(img.Width, img.Height)) : (_trimThigh ??= new Raster(img.Width, img.Height));
            trim.FillClipped(cloth, seam, fold, 1f);
            if (!shin) return;

            // Ampleur du tissu : ombre sous le blousant et fronces qui montent du bord-côte.
            float cx = ax + len * 0.8f;
            img.FillClipped(cloth, Shape.Box(cx + 0.02f * u, mid, 0.05f * u, u), color.Shade(0.6f), 0.11f * u, 0.7f);
            foreach (var (y, l, dy) in new[] { (0.2f, 0.12f, 0.055f), (0.105f, 0.2f, 0.03f), (0.005f, 0.13f, 0.0f), (-0.095f, 0.19f, -0.025f), (-0.19f, 0.11f, -0.045f) })
                img.FillClipped(cloth, Shape.Tapered(cx + 0.01f * u, mid + y * u, 0.014f * u, cx - l * u, mid + (y + dy) * u, 0.005f * u), fold, 1.5f, 0.85f);
            // Grand pli mou du mollet, du côté extérieur.
            img.FillClipped(cloth, Shape.Tapered(ax + len * 0.52f, mid + 0.42f * u, 0.012f * u, ax + len * 0.6f, mid + 0.12f * u, 0.005f * u), fold, 1.5f, 0.6f);
            // Bord-côte serré sur la cheville.
            var cuff = Shape.Intersect(cloth, Shape.HalfPlane(-1, 0, -cx));
            img.FillClipped(cloth, cuff, color.Shade(0.84f), 1f);
            for (int i = -4; i <= 4; i++)
                img.FillClipped(cuff, Shape.Box(img.Width * 0.5f, mid + i * 0.058f * u, img.Width, 0.011f * u), color.Shade(0.58f), 1f, 0.55f);
            img.FillClipped(cuff, rim, color.Shade(0.66f), 0.14f * u, 0.6f);
            img.FillClipped(cloth, Shape.Box(cx, mid, 0.012f * u, u), color.Shade(0.5f), 1f, 0.9f);
            img.Erase(HemCut(bx, mid, 0f), 1f);
        }

        // ================================================================== Claquettes

        /// <summary>Forme du pied nu vu de trois quarts : talon sous la cheville, cou-de-pied qui descend vers les orteils.</summary>
        static Shape FootBody(float cx, float cy, float u) =>
            Shape.Smooth(
                Shape.Smooth(Shape.Box(cx - 0.08f * u, cy, 0.165f * u, 0.17f * u, 0.12f * u), Shape.Ellipse(cx + 0.12f * u, cy - 0.085f * u, 0.2f * u, 0.105f * u), 0.12f * u),
                Shape.Tapered(cx - 0.04f * u, cy + 0.04f * u, 0.1f * u, cx + 0.16f * u, cy - 0.06f * u, 0.08f * u), 0.08f * u);

        /// <summary>
        /// Claquettes : semelle épaisse et moelleuse, large bride rembourrée sur le cou-de-pied, orteils à l'air. Portées, le
        /// pied continue la jambe nue sans trait à la cheville ; seules (icône), on voit la semelle intérieure vide.
        /// </summary>
        static Part Slides(Rgba color, Rgba skin)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, ankle = cy + 0.1f * u;
            var sole = SoleShape(cx, cy, u, 1.16f, -0.192f, 0.058f);
            var strapStyle = new Toon.Style { Outline = 0.05f, Shade = 0.12f, Soft = 0.16f, Rim = 0.07f, RimOpacity = 0.55f, Specular = false };
            var stripe = Contrast(Rgba.White, color);
            // Semelle : tranche en deux couches, la mousse claire dessus, la gomme foncée dessous.
            void Sole()
            {
                Toon.Part(img, sole, color.Shade(0.7f), 0.8f * u, SoleStyle);
                img.FillClipped(sole, Shape.HalfPlane(0, -1, -(cy - 0.19f * u)), color.Light(1.1f), 1f);
                img.FillClipped(sole, Shape.Box(cx, cy - 0.19f * u, u, 0.008f * u), color.Shade(0.5f), 1f, 0.8f);
            }
            // Bride : une large bande inclinée comme le cou-de-pied, du ras de la semelle au dessus du pied.
            Shape Slanted(float x, float side) => new Shape((px, py) =>
            {
                float y = (py - cy) / u;
                return side * ((px - cx) / u - (x + 0.16f * (y + 0.17f))) * 0.98f * u;
            }, 0, 0, img.Width, img.Height);
            void Strap(Shape strap, float x0, float x1)
            {
                Toon.Part(img, strap, color, 0.8f * u, strapStyle);
                // Surpiqûre près des deux bords et bande imprimée au milieu.
                float m = (x0 + x1) * 0.5f;
                img.FillClipped(strap, Shape.Intersect(Slanted(m - 0.045f, -1f), Slanted(m + 0.045f, 1f)), stripe, 1f);
                img.FillClipped(strap, Shape.Intersect(Slanted(x0 + 0.02f, -1f), Slanted(x0 + 0.031f, 1f)), color.Shade(0.7f), 1f, 0.8f);
                img.FillClipped(strap, Shape.Intersect(Slanted(x1 - 0.031f, -1f), Slanted(x1 - 0.02f, 1f)), color.Shade(0.7f), 1f, 0.8f);
            }
            if (_shoeWhole)
            {
                Sole();
                // Semelle intérieure, vue d'un peu au-dessus, puis la bride creuse avec son ouverture vers les orteils.
                var bed = Shape.Ellipse(cx + 0.115f * u, cy - 0.125f * u, 0.335f * u, 0.07f * u, 1.5f);
                Toon.Part(img, bed, color.Light(1.16f), 0.8f * u, new Toon.Style { Outline = 0.03f, OutlineColor = color.Outline(), Shade = 0.03f, Soft = 0.06f, Rim = 0f, Specular = false });
                img.FillClipped(bed, Shape.Ellipse(cx - 0.12f * u, cy - 0.122f * u, 0.06f * u, 0.022f * u), color.Shade(0.86f), 0.03f * u, 0.8f);
                var hull = Shape.Smooth(Shape.Ellipse(cx + 0.13f * u, cy - 0.06f * u, 0.22f * u, 0.15f * u, -14f), Shape.Box(cx + 0.09f * u, cy - 0.14f * u, 0.2f * u, 0.04f * u, 0.02f * u), 0.05f * u);
                hull = Shape.Intersect(hull, Shape.HalfPlane(0, -1, -(cy - 0.165f * u)));
                // L'ouverture sombre, un peu plus loin que la bride.
                Toon.Part(img, Shape.Intersect(hull.Grow(-0.012f * u), Shape.Intersect(Slanted(0.1f, -1f), Slanted(0.265f, 1f))), ShoeInside, 0.8f * u, new Toon.Style { Outline = 0.045f, OutlineColor = color.Outline(), Shade = 0f, Soft = 0.1f, Rim = 0f, Specular = false });
                Strap(Shape.Intersect(hull, Shape.Intersect(Slanted(-0.03f, -1f), Slanted(0.205f, 1f))), -0.03f, 0.205f);
            }
            else
            {
                var foot = FootBody(cx, cy, u);
                var skinStyle = new Toon.Style { Outline = 0.05f, Shade = 0.07f, Soft = 0.12f, ShadeStrength = 0.84f, Rim = 0f, Specular = false };
                // La cheville, sous la jambe : elle remonte dans le bas du pantalon.
                _shoeUnder = new Raster(img.Width, img.Height);
                var shin = Shape.Capsule(cx - 0.08f * u, ankle - 0.05f * u, cx - 0.08f * u, ankle + 0.055f * u, 0.165f * u);
                Toon.Part(_shoeUnder, shin, skin, 0.8f * u, skinStyle);
                _shoeUnder.FillClipped(shin, Shape.HalfPlane(1, 0, cx - 0.037f * u), skin.Shadow(0.8f), 0.158f * u);
                Sole();
                Toon.Part(img, foot, skin, 0.8f * u, skinStyle);
                // Le pied continue la jambe : rien au-dessus de la cheville, pas de trait en travers.
                // Même ombre du côté intérieur que la jambe, qui se perd vers le talon.
                var shade = skin.Shadow(0.8f);
                img.FillClipped(foot, Shape.HalfPlane(1, 0, cx - 0.037f * u), Paint.Linear(shade, 0, ankle, shade.WithAlpha((byte)0), 0, ankle - 0.2f * u), 0.158f * u);
                img.Erase(Shape.HalfPlane(0, -1, -ankle), 1f);
                // Orteils, du plus petit (derrière) au gros orteil (devant), chacun avec son ongle.
                var toe = new Toon.Style { Outline = 0.045f, Shade = 0.1f, Soft = 0.14f, ShadeStrength = 0.88f, Rim = 0f, Specular = false };
                foreach (var (x, y, r) in new[] { (0.236f, -0.03f, 0.05f), (0.287f, -0.052f, 0.053f), (0.33f, -0.08f, 0.056f), (0.346f, -0.118f, 0.068f) })
                {
                    Toon.Part(img, Shape.Ellipse(cx + x * u, cy + y * u, r * 1.3f * u, r * u, -14f), skin, 0.4f * u, toe);
                    img.Fill(Shape.Ellipse(cx + (x + r * 0.68f) * u, cy + (y + r * 0.12f) * u, r * 0.42f * u, r * 0.5f * u, -14f), Rgba.Lerp(skin, Rgba.White, 0.6f));
                }
                const float x0 = -0.035f, x1 = 0.19f;
                // Bride basse et arrondie : ses coins sont adoucis, elle épouse le dessus du pied.
                var hug = Shape.Intersect(foot.Grow(0.032f * u), Shape.HalfPlane(0, 1, ankle - 0.04f * u));
                var wrap = Shape.Smooth(hug.Not(), Shape.Intersect(Slanted(x0, -1f), Slanted(x1, 1f)).Not(), 0.06f * u).Not();
                img.FillClipped(foot, wrap.Grow(0.05f * u), skin.Shadow(0.62f), 0.05f * u, 0.6f);
                Strap(wrap, x0, x1);
                // La semelle passe devant le bas du pied et de la bride.
                var front = Shape.Intersect(sole, Shape.HalfPlane(0, 1, cy - 0.15f * u));
                img.FillClipped(front, front, color.Light(1.1f), 1f);
                img.FillClipped(sole, Shape.HalfPlane(0, 1, cy - 0.19f * u), color.Shade(0.7f), 1f);
                img.FillClipped(sole, Shape.Box(cx, cy - 0.19f * u, u, 0.008f * u), color.Shade(0.5f), 1f, 0.8f);
                img.FillClipped(sole, Shape.Box(cx, cy - 0.151f * u, u, 0.009f * u), color.Outline(), 1f, 0.85f);
            }
            part.PivotX = cx - 0.08f * u; part.PivotY = ankle;
            return part;
        }

        // ================================================================== Vestiaire 2.0 : chaussures

        static Part ShoeDone(Part part, float cx, float cy)
        {
            part.PivotX = cx - 0.08f * U; part.PivotY = cy + 0.1f * U;
            return part;
        }

        /// <summary>Baskets de skate : semelle plate et épaisse en gomme, bout blanc, col rembourré, large bande sur le côté.</summary>
        static Part SkateShoes(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.105f;
            var body = ShoeBody(cx, cy, u, col, 1.04f, 1.04f);
            var gum = Rgba.FromHex("#D9A566");
            var band = Contrast(Rgba.White, color);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b =>
                {
                    var sole = SoleShape(cx, cy, u, 1.04f, -0.195f, 0.062f);
                    Toon.Part(img, sole, Rgba.White, 0.8f * u, new Toon.Style { Outline = 0.05f, Shade = 0.08f, Soft = 0.1f, Rim = 0f, Specular = false, OutlineColor = color.Outline() });
                    img.FillClipped(sole, Shape.HalfPlane(0, 1, cy - 0.215f * u), gum, 1f);
                    img.FillClipped(sole, Shape.Box(cx, cy - 0.213f * u, u, 0.007f * u), gum.Shade(0.6f), 1f, 0.8f);
                },
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.36f * u, cy - 0.12f * u, 0.14f * u, 0.12f * u), Rgba.White, 1f);
                    img.FillClipped(front, Shape.Arc(cx + 0.36f * u, cy - 0.12f * u, 0.14f * u, 80f, 260f, 0.011f * u), Rgba.FromHex("#C9CCD6"), 1f);
                    // Bande du côté : large au talon, elle s'affine vers le bout.
                    img.FillClipped(front, Shape.Tapered(cx - 0.26f * u, cy - 0.06f * u, 0.045f * u, cx + 0.12f * u, cy - 0.125f * u, 0.014f * u), band, 1f);
                    Laces(img, front, cx, cy, u, -0.03f, 0.05f, 0.12f, -0.025f, 4, Rgba.White, color.Shade(0.7f));
                    // Col rembourré : un bourrelet le long du devant du col.
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.088f * u, 0.11f * u, 0.04f * u, 0.036f * u, -5f), color.Light(1.1f), 0.3f * u, ShoeStyle);
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Baskets à scratch : deux larges pattes auto-agrippantes à la place des lacets.</summary>
        static Part VelcroShoes(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.115f;
            var body = ShoeBody(cx, cy, u, col);
            var strap = Contrast(Rgba.White, color);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b => SneakerSole(img, cx, cy, u, b, Rgba.White, color.Shade(0.9f)),
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.34f * u, cy - 0.13f * u, 0.17f * u, 0.1f * u), color.Shade(0.86f), 1f);
                    var st = new Toon.Style { Outline = 0.05f, OutlineColor = color.Outline(), Shade = 0.1f, Soft = 0.14f, Rim = 0f, Specular = false };
                    for (int i = 0; i < 2; i++)
                    {
                        float x = cx + (0.0f + i * 0.115f) * u, y = cy + (0.03f - i * 0.055f) * u;
                        var s2 = Shape.Intersect(front.Grow(0.004f * u), Shape.Box(x, y, 0.045f * u, 0.12f * u, 0.03f * u, -24f));
                        Toon.Part(img, s2, strap, 0.3f * u, st);
                        img.FillClipped(s2, Shape.Box(x - 0.01f * u, y - 0.075f * u, 0.03f * u, 0.022f * u, 0.01f * u, -24f), strap.Shade(0.78f), 1f);
                    }
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.09f * u, 0.095f * u, 0.034f * u, 0.03f * u, -5f), color.Light(1.06f), 0.3f * u, ShoeStyle);
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Baskets flammes : des flammes peintes partent du bout et lèchent le côté vers le talon ; semelle noire.</summary>
        static Part FlameKicks(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.115f;
            var body = ShoeBody(cx, cy, u, col);
            FlameColors(color, out var outer, out var mid, out var core);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b => SneakerSole(img, cx, cy, u, b, Rgba.FromHex("#2B2D42"), outer),
                front =>
                {
                    // Trois langues de feu, de la plus grande (en bas) à la plus petite, pointe vers le talon.
                    void Tongues(Rgba c, float k)
                    {
                        img.FillClipped(front, Shape.Ellipse(cx + 0.36f * u, cy - 0.12f * u, 0.16f * k * u, 0.115f * k * u), c, 1f);
                        img.FillClipped(front, Shape.Tapered(cx + 0.3f * u, cy - 0.15f * u, 0.07f * k * u, cx - 0.2f * u, cy - 0.11f * u, 0.004f * u), c, 1f);
                        img.FillClipped(front, Shape.Tapered(cx + 0.3f * u, cy - 0.09f * u, 0.065f * k * u, cx - 0.1f * u, cy - 0.01f * u, 0.004f * u), c, 1f);
                        img.FillClipped(front, Shape.Tapered(cx + 0.3f * u, cy - 0.06f * u, 0.05f * k * u, cx + 0.06f * u, cy + 0.06f * u, 0.004f * u), c, 1f);
                    }
                    Tongues(outer, 1f); Tongues(mid, 0.72f); Tongues(core, 0.4f);
                    Laces(img, front, cx, cy, u, -0.03f, 0.055f, 0.1f, -0.02f, 3, Rgba.White, color.Shade(0.72f));
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.09f * u, 0.095f * u, 0.034f * u, 0.03f * u, -5f), color.Light(1.06f), 0.3f * u, ShoeStyle);
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Mocassins : cuir lisse sans lacets, plateau cousu sur le dessus, bride avec sa barrette dorée, petit talon.</summary>
        static Part Loafers(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.07f;
            var body = ShoeBody(cx, cy, u, col, 1.1f, 0.85f);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, new Toon.Style { Outline = 0.05f, Shade = 0.2f, Soft = 0.18f, Rim = 0.08f, RimOpacity = 0.6f, Specular = true, SpecSize = 0.07f },
                b =>
                {
                    var sole = Shape.Union(SoleShape(cx, cy, u, 1.1f, -0.2f, 0.028f), Shape.Box(cx - 0.12f * u, cy - 0.215f * u, 0.08f * u, 0.032f * u, 0.012f * u));
                    Toon.Part(img, sole, color.Shade(0.45f), 0.8f * u, SoleStyle);
                },
                front =>
                {
                    // Plateau : une couture en U sur le dessus du pied.
                    img.FillClipped(front, Shape.Arc(cx + 0.2f * u, cy - 0.05f * u, 0.17f * u, 215f, 400f, 0.009f * u), color.Shade(0.6f), 1f, 0.9f);
                    // Bride en travers du cou-de-pied et sa barrette.
                    var strap = Shape.Intersect(front, Shape.Box(cx + 0.05f * u, cy - 0.02f * u, 0.05f * u, 0.2f * u, 0.02f * u, -24f));
                    img.FillClipped(front, strap, color.Shade(0.8f), 1f);
                    img.FillClipped(front, Shape.Subtract(strap.Grow(0.008f * u), strap), color.Shade(0.55f), 1f, 0.8f);
                    Toon.Part(img, Shape.Box(cx + 0.06f * u, cy - 0.005f * u, 0.022f * u, 0.05f * u, 0.012f * u, -24f), Brass, 0.15f * u, Limb);
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Santiags : bout pointu, tige haute aux surpiqûres en arabesque, tirant, talon biseauté.</summary>
        static Part CowboyBoots(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.255f;
            var body = ShoeBody(cx, cy, u, col, 1.22f, 0.8f);
            var stitch = Contrast(Rgba.FromHex("#F4E3B5"), color);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, new Toon.Style { Outline = 0.05f, Shade = 0.22f, Soft = 0.18f, Rim = 0.07f, RimOpacity = 0.5f, Specular = true, SpecSize = 0.06f },
                b =>
                {
                    var sole = Shape.Union(SoleShape(cx, cy, u, 1.22f, -0.205f, 0.03f),
                        Shape.Poly(Pts(cx, cy, u, -0.235f, -0.17f, -0.03f, -0.17f, -0.06f, -0.262f, -0.215f, -0.262f)));
                    Toon.Part(img, sole, Rgba.FromHex("#2B1D14"), 0.8f * u, SoleStyle);
                },
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.42f * u, cy - 0.14f * u, 0.13f * u, 0.09f * u), color.Shade(0.78f), 1f);                // bout rapporté
                    img.FillClipped(front, Shape.Arc(cx + 0.42f * u, cy - 0.14f * u, 0.13f * u, 95f, 250f, 0.008f * u), stitch, 1f, 0.9f);
                    // Arabesques de la tige : deux volutes et une couture le long du cou-de-pied.
                    img.FillClipped(front, Shape.Arc(cx - 0.13f * u, cy + 0.12f * u, 0.07f * u, 180f, 380f, 0.008f * u), stitch, 1f, 0.9f);
                    img.FillClipped(front, Shape.Arc(cx - 0.01f * u, cy + 0.11f * u, 0.07f * u, 160f, 360f, 0.008f * u), stitch, 1f, 0.9f);
                    img.FillClipped(front, Shape.Arc(cx - 0.07f * u, cy + 0.01f * u, 0.09f * u, 20f, 160f, 0.008f * u), stitch, 1f, 0.9f);
                    img.FillClipped(front, Shape.Arc(cx - 0.05f * u, cy - 0.21f * u, 0.27f * u, 50f, 108f, 0.008f * u), stitch, 1f, 0.9f);
                    img.FillClipped(front, Shape.Box(cx - 0.08f * u, cy + 0.225f * u, 0.3f * u, 0.022f * u), color.Shade(0.7f), 1f);                    // liseré du haut
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Bottes fourrées : daim épais, gros revers de fourrure blanche, lacets à pompons, semelle crantée.</summary>
        static Part FurBoots(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.255f;
            var body = ShoeBody(cx, cy, u, col, 1.02f, 1.08f);
            var fur = Rgba.FromHex("#FBF7EE");
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, fur.Shade(0.8f), new Toon.Style { Outline = 0.05f, Shade = 0.2f, Soft = 0.22f, Rim = 0f, Specular = false },
                b =>
                {
                    var sole = SoleShape(cx, cy, u, 1.02f, -0.2f, 0.05f);
                    Toon.Part(img, sole, Rgba.FromHex("#3A2A20"), 0.8f * u, SoleStyle);
                    for (int i = 0; i < 7; i++)
                        img.FillClipped(sole, Shape.Box(cx + (-0.2f + i * 0.09f) * u, cy - 0.24f * u, 0.02f * u, 0.018f * u), Rgba.FromHex("#57402F"), 1f);
                },
                front =>
                {
                    img.FillClipped(front, Shape.Arc(cx + 0.12f * u, cy - 0.03f * u, 0.17f * u, 225f, 330f, 0.009f * u), color.Shade(0.62f), 1f, 0.85f);   // couture du bout
                    // Revers de fourrure : des touffes rondes le long du col, puis deux pompons qui pendent.
                    var tufts = new List<Shape>();
                    for (int i = 0; i < 7; i++)
                        tufts.Add(Shape.Circle(cx + (-0.27f + i * 0.063f) * u, cy + (0.2f + ((i & 1) == 0 ? 0.008f : -0.008f)) * u, 0.052f * u));
                    Toon.Part(img, Shape.Intersect(Shape.Union(tufts.ToArray()), Shape.HalfPlane(0, 1, cy + 0.262f * u)), fur, 0.5f * u, new Toon.Style { Outline = 0.045f, OutlineColor = color.Outline(), Shade = 0.12f, Soft = 0.16f, ShadeStrength = 0.9f, Rim = 0f, Specular = false });
                    for (int i = 0; i < 2; i++)
                    {
                        float x = cx + (0.07f + i * 0.055f) * u, y = cy + (0.085f - i * 0.03f) * u;
                        img.Fill(Shape.Capsule(x - 0.02f * u, y + 0.07f * u, x, y, 0.007f * u), fur.Shade(0.75f));
                        Toon.Part(img, Shape.Circle(x, y, 0.03f * u), fur, 0.1f * u, new Toon.Style { Outline = 0.045f, OutlineColor = color.Outline(), Shade = 0.12f, Soft = 0.16f, Rim = 0f, Specular = false });
                    }
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Chaussons lapin : gros chausson tout doux, deux oreilles dressées sur le bout, des yeux et un museau rose.</summary>
        static Part BunnySlippers(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.1f;
            var body = ShoeBody(cx, cy, u, col, 1.0f, 1.16f);
            var soft = new Toon.Style { Outline = 0.05f, Shade = 0.16f, Soft = 0.24f, ShadeStrength = 0.9f, Rim = 0f, Specular = false };
            var pink = Rgba.FromHex("#FF9EC4");
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, soft,
                b => Toon.Part(img, SoleShape(cx, cy, u, 1.0f, -0.205f, 0.03f), color.Shade(0.62f), 0.8f * u, SoleStyle),
                front =>
                {
                    // Oreilles : plantées sur le dessus du bout, l'une un peu derrière l'autre.
                    foreach (var (x, rot) in new[] { (0.2f, 14f), (0.3f, -16f) })
                    {
                        var ear = Shape.Ellipse(cx + x * u, cy + 0.1f * u, 0.042f * u, 0.12f * u, rot);
                        Toon.Part(img, ear, color, 0.3f * u, soft);
                        img.FillClipped(ear, Shape.Ellipse(cx + x * u, cy + 0.1f * u, 0.02f * u, 0.085f * u, rot), pink, 1f);
                    }
                    // La tête, devant les oreilles.
                    var head = Shape.Ellipse(cx + 0.31f * u, cy - 0.09f * u, 0.15f * u, 0.125f * u);
                    Toon.Part(img, head, color.Light(1.05f), 0.4f * u, soft);
                    img.Fill(Shape.Circle(cx + 0.3f * u, cy - 0.05f * u, 0.02f * u), Rgba.FromHex("#2B2D42"));
                    img.Fill(Shape.Circle(cx + 0.4f * u, cy - 0.06f * u, 0.018f * u), Rgba.FromHex("#2B2D42"));
                    img.Fill(Shape.Circle(cx + 0.306f * u, cy - 0.044f * u, 0.007f * u), Rgba.White);
                    img.Fill(Shape.Circle(cx + 0.405f * u, cy - 0.055f * u, 0.006f * u), Rgba.White);
                    img.Fill(Shape.Ellipse(cx + 0.375f * u, cy - 0.105f * u, 0.022f * u, 0.015f * u), pink);
                    img.Fill(Shape.Arc(cx + 0.375f * u, cy - 0.1f * u, 0.04f * u, 215f, 325f, 0.006f * u), color.Shade(0.5f));
                });
            return ShoeDone(part, cx, cy);
        }

        /// <summary>Baskets ailées : une petite aile blanche déployée sur le côté du talon.</summary>
        static Part WingedShoes(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.115f;
            var body = ShoeBody(cx, cy, u, col);
            var wing = Rgba.FromHex("#FDFBF4");
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b => SneakerSole(img, cx, cy, u, b, Rgba.White, Gold),
                front =>
                {
                    img.FillClipped(front, Shape.Ellipse(cx + 0.34f * u, cy - 0.13f * u, 0.17f * u, 0.1f * u), color.Shade(0.86f), 1f);
                    Laces(img, front, cx, cy, u, -0.03f, 0.055f, 0.1f, -0.02f, 3, Rgba.White, color.Shade(0.72f));
                    Toon.Part(img, Shape.Box(cx - 0.07f * u, cy + 0.09f * u, 0.095f * u, 0.034f * u, 0.03f * u, -5f), color.Light(1.06f), 0.3f * u, ShoeStyle);
                    // Aile : trois plumes en éventail vers l'arrière, de la plus longue (en haut) à la plus courte.
                    var st = new Toon.Style { Outline = 0.05f, OutlineColor = color.Outline(), Shade = 0.1f, Soft = 0.14f, ShadeStrength = 0.9f, Rim = 0f, Specular = false };
                    float wx = cx - 0.12f * u, wy = cy - 0.06f * u;
                    var feathers = Shape.Union(
                        Shape.Tapered(wx, wy + 0.02f * u, 0.05f * u, wx - 0.2f * u, wy + 0.17f * u, 0.018f * u),
                        Shape.Tapered(wx, wy, 0.05f * u, wx - 0.2f * u, wy + 0.08f * u, 0.018f * u),
                        Shape.Tapered(wx, wy - 0.02f * u, 0.045f * u, wx - 0.16f * u, wy - 0.01f * u, 0.016f * u));
                    Toon.Part(img, feathers, wing, 0.4f * u, st);
                    img.Fill(Shape.Capsule(wx - 0.05f * u, wy + 0.05f * u, wx - 0.15f * u, wy + 0.125f * u, 0.005f * u), wing.Shade(0.75f));
                    img.Fill(Shape.Capsule(wx - 0.05f * u, wy + 0.01f * u, wx - 0.15f * u, wy + 0.05f * u, 0.005f * u), wing.Shade(0.75f));
                    Toon.Part(img, Shape.Circle(wx + 0.01f * u, wy, 0.03f * u), Gold, 0.1f * u, Limb);
                });
            return ShoeDone(part, cx, cy);
        }

        // ================================================================== Bottes de pluie

        /// <summary>Hauteur de la tige des bottes au-dessus de la cheville (unités), rayon en haut et à la cheville.</summary>
        const float BootHeight = 0.4f, BootTop = 0.268f, BootAnkle = 0.172f;

        /// <summary>Reflets et liseré du haut d'une tige de botte (forme déjà remplie). Tige à l'horizontale, x0 : son bord.</summary>
        static void BootShaft(Part shin, Rgba color)
        {
            var img = shin.Image;
            float u = U, ax = shin.PivotX, mid = shin.PivotY, bx = ax + MascotRig.Shin * (Frame.Natural ? Frame.LegLength : 1f) * u;
            float x0 = bx - BootHeight * u, sag = 0.045f * u, half = BootTop * u;
            var below = RoundCut(x0 - sag, mid, half, sag);
            // Le vêtement (ou la jambe) entre dans la botte : rien ne dépasse à côté de la tige.
            var drawn = Drawn(img);
            img.FillClipped(drawn, Shape.Box(x0, mid, 0.07f * u, u), Rgba.FromHex("#20183A"), 0.09f * u, 0.4f);
            // Un pantalon rentré dans la botte blouse au-dessus du bord : ses côtés s'arrondissent vers la tige.
            float puff = 0.15f * u;
            var gather = new Shape((x, y) => x < x0 - puff ? 9f : (half + 0.05f * u + 0.13f * u * (float)Math.Sqrt(Math.Max(0f, 1f - (x - x0 + puff) * (x - x0 + puff) / (puff * puff)))) - Math.Abs(y - mid), 0, 0, img.Width, img.Height);
            foreach (var layer in new[] { img, _trimShin })
            {
                if (layer == null) continue;
                layer.Erase(below, 1f);
                layer.Erase(gather, 1f);
            }
            _lineShin = null;
            float Half(float x) => Mix(BootTop, BootAnkle, Ease((x - x0) / (bx - x0) * 0.75f) * 1.185f) * u;
            float Side(float x, float y) => Math.Abs(y - mid) - Math.Max(BootAnkle * u, Half(x));
            var tube = new Shape((x, y) => x > bx ? (float)Math.Sqrt((x - bx) * (x - bx) + (y - mid) * (y - mid)) - BootAnkle * u : Side(x, y),
                x0 - u, mid - half - 2, bx + BootAnkle * u + 2, mid + half + 2);
            var shaft = Shape.Intersect(tube, below);
            // Vers la cheville, la teinte devient celle du haut du pied (RainBoots) : les deux pièces se fondent.
            img.Fill(shaft, Paint.Linear(color, bx - 0.24f * u, 0, Rgba.Lerp(color.Shade(0.97f), color.Light(1.07f), 0.71f), bx, 0));
            // Ombre du côté intérieur, reflet net et brillant du côté de la lumière.
            // (elle s'efface vers la cheville : le pied, une autre pièce, prend la suite sans marque).
            var shade = color.Shadow(0.78f);
            img.FillClipped(shaft, tube.Move(0, 0.13f * u).Not(), Paint.Linear(shade, x0 + 0.2f * u, 0, shade.WithAlpha((byte)0), bx - 0.03f * u, 0), 0.12f * u);
            img.FillClipped(shaft, Shape.Intersect(tube.Move(0, -0.03f * u).Not(), Shape.HalfPlane(1, 0, bx - 0.08f * u)), color.Light(1.3f), 0.05f * u, 0.5f);
            float gy = mid + 0.095f * u;
            img.FillClipped(shaft, Shape.Tapered(x0 + 0.13f * u, gy + 0.035f * u, 0.028f * u, bx - 0.1f * u, gy - 0.02f * u, 0.017f * u), Rgba.White, 1.5f, 0.75f);
            img.FillClipped(shaft, Shape.Circle(bx - 0.035f * u, gy - 0.028f * u, 0.015f * u), Rgba.White, 1.5f, 0.75f);
            // Bourrelet du haut, plus clair, et sa ligne d'ombre.
            float r1 = x0 - sag + 0.075f * u;
            var rim = Shape.Subtract(shaft, RoundCut(r1, mid, half, sag));
            img.FillClipped(shaft, rim, color.Light(1.14f), 1f);
            img.FillClipped(rim, tube.Move(0, 0.13f * u).Not(), color.Shadow(0.86f), 0.12f * u);
            img.FillClipped(shaft, Shape.Subtract(RoundCut(r1, mid, half, sag), RoundCut(r1 + 0.02f * u, mid, half, sag)), color.Shade(0.5f), 1f, 0.8f);
            img.FillClipped(shaft, Shape.Subtract(RoundCut(r1 + 0.02f * u, mid, half, sag), RoundCut(r1 + 0.05f * u, mid, half, sag)), color.Shade(0.66f), 0.03f * u, 0.5f);
            // Bord net sur la jambe.
            img.FillClipped(tube, Shape.Subtract(RoundCut(x0 - sag - 0.03f * u, mid, half, sag), RoundCut(x0 - sag, mid, half, sag)), color.Outline(), 1f);
        }

        /// <summary>
        /// Bottes de pluie : caoutchouc brillant, bout rond, semelle crantée claire. Portée, cette pièce n'est que le pied : la
        /// tige est dessinée sur la jambe (<see cref="BootShaft"/>) et plie avec elle. Seule (icône), la botte est entière.
        /// </summary>
        static Part RainBoots(Rgba color)
        {
            float up = _shoeWhole ? 0.56f : 0f;
            var part = Canvas(1.0f, 0.7f + up, out var img, out float cx, out _);
            float u = U, cy = 0.35f * u, ankle = cy + 0.1f * u, lx = cx - 0.08f * u;
            var toe = Shape.Smooth(Shape.Ellipse(cx + 0.17f * u, cy - 0.085f * u, 0.245f * u, 0.135f * u), Shape.Box(cx - 0.07f * u, cy - 0.06f * u, 0.175f * u, 0.16f * u, 0.09f * u), 0.12f * u);
            var body = Shape.Smooth(toe, Shape.Box(lx, cy + 0.09f * u, BootAnkle * u, 0.18f * u, 0.06f * u), 0.09f * u);
            var rubber = new Toon.Style { Outline = 0.05f, Shade = 0.13f, Soft = 0.16f, Rim = 0.05f, RimOpacity = 0.55f, Specular = false };
            if (_shoeWhole)
            {
                float top = ankle + (BootHeight + 0.02f) * u;
                var tube = Shape.Smooth(body, Shape.Tapered(lx, ankle, BootAnkle * u, lx, top, (BootTop - 0.045f) * u), 0.05f * u);
                var mouth = Ring(lx, top, (BootTop - 0.04f) * u, 0.062f * u);
                tube = Shape.Smooth(Shape.Intersect(tube, Shape.HalfPlane(0, 1, top)), mouth, 0.02f * u);
                Toon.Part(img, tube, color, 0.8f * u, rubber);
                // Bourrelet : l'anneau du haut, son intérieur sombre, sa ligne d'ombre dessous.
                img.FillClipped(tube, Shape.Subtract(mouth.Move(0, -0.075f * u).Grow(0.03f * u), mouth.Move(0, -0.045f * u).Grow(0.03f * u)), color.Shade(0.55f), 1f, 0.8f);
                Toon.Part(img, mouth, color.Light(1.14f), 0.4f * u, new Toon.Style { Outline = 0f, Shade = 0f, Soft = 0.1f, Rim = 0f, Specular = false });
                Toon.Part(img, Ring(lx, top + 0.004f * u, (BootTop - 0.085f) * u, 0.034f * u), ShoeInside, 0.3f * u, new Toon.Style { Outline = 0.05f, OutlineColor = color.Shade(0.5f), Shade = 0.2f, Soft = 0.3f, Rim = 0f, Specular = false });
                img.FillClipped(tube, Shape.Tapered(lx - 0.115f * u, top - 0.15f * u, 0.028f * u, lx - 0.085f * u, ankle + 0.06f * u, 0.018f * u), Rgba.White, 1.5f, 0.75f);
                img.FillClipped(tube, Shape.Circle(lx - 0.082f * u, ankle - 0.005f * u, 0.016f * u), Rgba.White, 1.5f, 0.75f);
            }
            else
            {
                Toon.Part(img, body, color, 0.8f * u, rubber);
                img.Erase(Shape.HalfPlane(0, -1, -ankle), 1f);
            }
            // Bout renforcé, couture du talon, reflets nets sur le caoutchouc.
            img.FillClipped(body, Shape.Subtract(Shape.Circle(cx + 0.43f * u, cy - 0.16f * u, 0.225f * u), Shape.Circle(cx + 0.43f * u, cy - 0.16f * u, 0.208f * u)), color.Shade(0.6f), 1f, 0.75f);
            img.FillClipped(body, Shape.Ellipse(cx + 0.13f * u, cy + 0.0f * u, 0.075f * u, 0.025f * u, -24f), Rgba.White, 1.5f, 0.8f);
            img.FillClipped(body, Shape.Ellipse(cx + 0.31f * u, cy - 0.045f * u, 0.04f * u, 0.02f * u, -30f), Rgba.White, 1.5f, 0.8f);
            // Semelle épaisse et crantée.
            var pale = Rgba.Lerp(color, Rgba.FromHex("#FFF6E0"), 0.82f);
            var sole = SoleShape(cx, cy, u, 1.02f, -0.197f, 0.053f);
            Toon.Part(img, sole, pale, 0.8f * u, new Toon.Style { Outline = 0.05f, OutlineColor = color.Outline(), Shade = 0.05f, Soft = 0.06f, Rim = 0f, Specular = false });
            for (int i = 0; i < 8; i++)
                img.FillClipped(sole, Shape.Box(cx + (-0.205f + i * 0.085f) * u, cy - 0.243f * u, 0.017f * u, 0.022f * u, 0.006f * u), color.Outline(), 1f, 0.75f);
            img.FillClipped(sole, Shape.Box(cx + 0.1f * u, cy - 0.176f * u, 0.5f * u, 0.009f * u), color.Shade(0.7f), 1f, 0.7f);
            part.PivotX = lx; part.PivotY = ankle;
            return part;
        }

        // ================================================================== Baskets de course

        /// <summary>Couleur vive des baskets de course : celle des trois qui tranche le plus avec la chaussure.</summary>
        static Rgba RunnerAccent(Rgba color)
        {
            Rgba best = default; float far = -1f;
            foreach (var hex in new[] { "#FF7A1A", "#19D3C5", "#FFD23F" })
            {
                var c = Rgba.FromHex(hex);
                float d = ColorDistance(c, color);
                if (d > far) { far = d; best = c; }
            }
            return best;
        }

        /// <summary>
        /// Baskets de course : tige basse en maille, contrefort et large bande de couleur vive, très grosse semelle de mousse
        /// en vague avec son bandeau assorti et sa gomme sombre.
        /// </summary>
        static Part Runners(Rgba color)
        {
            var part = Canvas(1.0f, 0.7f, out var img, out float cx, out float cy);
            float u = U, col = 0.115f;
            var pop = RunnerAccent(color);
            var body = ShoeBody(cx, cy, u, col, 1f, 1.05f);
            LayeredShoe(img, u, body, Opening(cx, cy, u, col), color, ShoeInside, ShoeStyle,
                b =>
                {
                    // Semelle de mousse : haute au talon, qui remonte vers le bout, avec un creux sous la voûte.
                    var foam = Shape.Smooth(Shape.Tapered(cx - 0.17f * u, cy - 0.158f * u, 0.092f * u, cx + 0.12f * u, cy - 0.175f * u, 0.074f * u),
                        Shape.Tapered(cx + 0.1f * u, cy - 0.176f * u, 0.074f * u, cx + 0.375f * u, cy - 0.155f * u, 0.072f * u), 0.03f * u);
                    foam = Shape.Smooth(foam, Shape.Ellipse(cx - 0.235f * u, cy - 0.115f * u, 0.05f * u, 0.055f * u), 0.04f * u);
                    Toon.Part(img, foam, Rgba.White, 0.8f * u, new Toon.Style { Outline = 0.05f, OutlineColor = color.Outline(), Shade = 0.06f, Soft = 0.08f, ShadeStrength = 0.86f, Rim = 0f, Specular = false });
                    // Bandeau de couleur en vague dans l'épaisseur de la mousse.
                    var wave = new Shape((x, y) =>
                    {
                        float t = (x - cx) / u;
                        return Math.Abs(y - (cy - 0.158f * u + 0.02f * u * (float)Math.Sin(t * 13f + 0.6f))) - (0.021f + 0.012f * Clamp01(0.3f - t)) * u;
                    }, foam.X0, foam.Y0, foam.X1, foam.Y1);
                    img.FillClipped(foam.Grow(-0.012f * u), wave, pop, 1f);
                    // Semelle d'usure : une tranche nette de gomme sombre.
                    img.FillClipped(foam.Grow(1.5f), foam.Move(0, 0.032f * u).Not(), color.Shade(0.42f), 1f);
                },
                front =>
                {
                    // Maille : petits trous clairs sur l'avant du pied.
                    for (int r = 0; r < 3; r++)
                        for (int i = 0; i < 4; i++)
                            img.FillClipped(front, Shape.Circle(cx + (0.2f + i * 0.044f + r * 0.012f) * u, cy + (-0.005f - r * 0.03f - i * 0.02f) * u, 0.0085f * u), color.Shade(0.6f), 1f, 0.8f);
                    // Contrefort du talon, puis la bande vive qui part des lacets et file sous le pied.
                    img.FillClipped(front, Shape.Ellipse(cx - 0.27f * u, cy - 0.02f * u, 0.13f * u, 0.15f * u), pop, 1f);
                    var dash = Shape.Poly(cx - 0.02f * u, cy + 0.02f * u, cx + 0.055f * u, cy - 0.01f * u, cx + 0.0f * u, cy - 0.16f * u, cx - 0.115f * u, cy - 0.16f * u).Grow(0.006f * u);
                    img.FillClipped(front, dash.Grow(0.014f * u), color.Shade(0.62f), 1f);
                    img.FillClipped(front, dash, Rgba.White, 1f);
                    Laces(img, front, cx, cy, u, -0.02f, 0.055f, 0.115f, -0.015f, 3, pop, color.Shade(0.66f));
                    Toon.Part(img, Shape.Box(cx - 0.065f * u, cy + 0.093f * u, 0.095f * u, 0.038f * u, 0.032f * u, -5f), pop, 0.3f * u, new Toon.Style { Outline = 0.05f, Shade = 0.06f, Soft = 0.1f, Rim = 0.05f, RimOpacity = 0.5f, Specular = false });
                });
            part.PivotX = cx - 0.08f * u; part.PivotY = cy + 0.1f * u;
            return part;
        }

        // ================================================================== Motifs

        /// <summary>Motifs qui remplissent tout le tissu jusqu'au contour (un cadre uni autour se verrait).</summary>
        static bool MotifFull(Motif m) => m == Motif.Zigzag || m == Motif.Camo || m == Motif.Flames;

        static Shape MotifArea(Shape cloth, Motif m) => MotifFull(m) ? Full(cloth) : cloth;

        /// <summary>D'où partent les flammes du buste : l'ourlet, ou le haut du bord côtelé.</summary>
        static float FlameFoot(Top top, float cy, float hemY) =>
            cy + (hemY + (top == Top.Sweater || top == Top.Hoodie || top == Top.Jacket ? 0.1f : -0.04f)) * U;

        /// <summary>Chevrons : de larges zigzags en travers du vêtement, centrés, chacun souligné d'un trait foncé.</summary>
        static void Zigzag(Raster img, Shape clip, Rgba main, Rgba accent, bool limb)
        {
            float u = U, tooth = (limb ? 0.17f : 0.23f) * u, amp = (limb ? 0.05f : 0.075f) * u, gap = 0.31f * u, half = 0.042f * u;
            float w = img.Width, h = img.Height, c0 = (limb ? h : w) * 0.5f, o0 = limb ? 0.04f * u : h * 0.5f;
            float slope = 4f * amp / tooth / 2f, norm = 1f / (float)Math.Sqrt(1f + slope * slope);
            // Distance à la ligne brisée la plus proche ; shift décale la bande.
            Shape Band(float shift, float thick) => new Shape((x, y) =>
            {
                float a = limb ? y : x, b = limb ? x : y;                       // a : le long du zigzag ; b : en travers
                float s = Math.Abs(a - c0) / tooth; s -= (float)Math.Floor(s);
                float tri = (Math.Abs(s - 0.5f) * 4f - 1f) * amp;                // pointe au centre du vêtement
                float v = (b - o0 - (limb ? -tri : tri) - shift) / gap;
                v = (v - (float)Math.Round(v)) * gap;
                return Math.Abs(v) * norm - thick;
            }, 0, 0, w, h);
            img.FillClipped(clip, Band((limb ? 1f : -1f) * 0.078f * u, 0.016f * u), Luma(main) > 0.75f ? main.Shade(0.72f) : main.Shade(0.6f), 1f, 0.9f);
            img.FillClipped(clip, Band(0f, half), accent, 1f);
        }

        /// <summary>Camouflage ton sur ton : trois couches de grandes taches arrondies, tirées de la couleur du vêtement.</summary>
        static void Camo(Raster img, Shape clip, Rgba main)
        {
            float u = U, l = Luma(main);
            // Un vêtement très sombre s'éclaircit, un vêtement clair s'assombrit : les taches se lisent toujours.
            Rgba light = Rgba.Lerp(main, Rgba.White, l > 0.75f ? 0.6f : l < 0.25f ? 0.3f : 0.34f);
            Rgba mid = l < 0.25f ? Rgba.Lerp(main, Rgba.White, 0.14f) : main.Shade(0.76f);
            Rgba dark = l < 0.25f ? main.Shade(0.45f) : main.Shade(0.5f);
            Blobs(img, clip, light, 3.7f, 0.555f, 11.3f, 4.7f);
            Blobs(img, clip, mid, 3.4f, 0.55f, 27.1f, 15.9f);
            Blobs(img, clip, dark, 4.1f, 0.6f, 41.7f, 33.3f);
        }

        /// <summary>Taches arrondies : là où un bruit lisse dépasse un seuil (bord net, distance estimée par la pente du bruit).</summary>
        static void Blobs(Raster img, Shape clip, Rgba color, float freq, float level, float ox, float oy)
        {
            float u = U;
            float N(float x, float y)
            {
                // Deux bruits tournés l'un par rapport à l'autre : aucune trace de grille.
                float a = x / u * freq, b = y / u * freq * 1.25f;
                float n1 = Noise.Value(a * 0.8f - b * 0.6f + ox, a * 0.6f + b * 0.8f + oy);
                float n2 = Noise.Value(a * 1.1f + b * 0.45f + oy, b * 1.1f - a * 0.45f + ox);
                return n1 * 0.62f + n2 * 0.38f;
            }
            img.FillClipped(clip, new Shape((x, y) =>
            {
                float n = N(x, y);
                if (n < level - 0.12f) return 9f;
                float gx = N(x + 0.7f, y) - N(x - 0.7f, y), gy = N(x, y + 0.7f) - N(x, y - 0.7f);
                float g = (float)Math.Sqrt(gx * gx + gy * gy) / 1.4f;
                return (level - n) / Math.Max(g, 1e-4f);
            }, 0, 0, img.Width, img.Height), color, 1f);
        }

        // ------------------------------------------------------------------ Vestiaire 2.0 : motifs

        /// <summary>Damier : une case sur deux de la couleur d'accent.</summary>
        static void Checker(Raster img, Shape clip, Rgba accent)
        {
            float q = 0.17f * U;
            img.FillClipped(clip, new Shape((x, y) =>
            {
                float fx = x / q, fy = y / q;
                int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy);
                float edge = Math.Min(Math.Min(fx - ix, ix + 1 - fx), Math.Min(fy - iy, iy + 1 - fy)) * q;
                return ((ix + iy) & 1) == 0 ? -edge : edge;
            }, 0, 0, img.Width, img.Height), accent, 1f);
        }

        /// <summary>Cœur plein, pointe vers le bas (ou vers la main sur un membre, dessiné à l'horizontale).</summary>
        static Shape HeartShape(float x, float y, float r, bool limb) => limb
            ? Shape.Smooth(Shape.Union(Shape.Circle(x - 0.14f * r, y - 0.28f * r, 0.32f * r), Shape.Circle(x - 0.14f * r, y + 0.28f * r, 0.32f * r)),
                Shape.Poly(x - 0.04f * r, y - 0.56f * r, x + 0.6f * r, y, x - 0.04f * r, y + 0.56f * r), 0.06f * r)
            : Shape.Smooth(Shape.Union(Shape.Circle(x - 0.28f * r, y + 0.14f * r, 0.32f * r), Shape.Circle(x + 0.28f * r, y + 0.14f * r, 0.32f * r)),
                Shape.Poly(x - 0.56f * r, y + 0.04f * r, x + 0.56f * r, y + 0.04f * r, x, y - 0.6f * r), 0.06f * r);

        /// <summary>Semis de petits cœurs en quinconce.</summary>
        static void Hearts(Raster img, Shape clip, Rgba accent, bool limb)
        {
            float u = U;
            int row = 0;
            for (float y = 0.14f * u; y < img.Height; y += 0.27f * u, row++)
                for (float x = (row % 2) * 0.16f * u + 0.1f * u; x < img.Width; x += 0.32f * u)
                    img.FillClipped(clip, HeartShape(x, y, 0.1f * u, limb), accent, 1f);
        }

        /// <summary>Vagues : des lignes ondulées en travers du vêtement (en travers du membre aussi).</summary>
        static void Waves(Raster img, Shape clip, Rgba accent, bool limb)
        {
            float u = U, gap = 0.25f * u, amp = 0.04f * u, len = 0.34f * u, half = 0.024f * u;
            float k = (float)(2 * Math.PI) / len, norm = 1f / (float)Math.Sqrt(1f + amp * k * amp * k * 0.5f);
            img.FillClipped(clip, new Shape((x, y) =>
            {
                float a = limb ? y : x, b = limb ? x : y;
                float v = (b - amp * (float)Math.Sin(a * k)) / gap;
                v = (v - (float)Math.Round(v)) * gap;
                return Math.Abs(v) * norm - half;
            }, 0, 0, img.Width, img.Height), accent, 1f);
        }

        /// <summary>Jacquard à losanges : un losange sur deux plein, et de fines diagonales qui les croisent.</summary>
        static void Argyle(Raster img, Shape clip, Rgba main, Rgba accent, bool limb)
        {
            float u = U, cw = (limb ? 0.5f : 0.36f) * u, ch = (limb ? 0.36f : 0.5f) * u, k = Math.Min(cw, ch) * 0.7f;
            float w = img.Width, h = img.Height, ox = w * 0.5f, oy = h * 0.5f;
            float P(float v) { v -= (float)Math.Floor(v); return Math.Abs(v - 0.5f); }
            img.FillClipped(clip, new Shape((x, y) => (P((x - ox) / cw + 0.5f) + P((y - oy) / ch + 0.5f) - 0.5f) * k, 0, 0, w, h), accent, 1f, 0.9f);
            var line = Luma(main) > 0.6f ? main.Shade(0.45f) : Rgba.White;
            img.FillClipped(clip, new Shape((x, y) => Math.Abs(P((x - ox) / cw) - P((y - oy) / ch)) * k - 0.007f * u, 0, 0, w, h), line, 1f, 0.7f);
        }

        /// <summary>Léopard : des taches sombres avec un cœur plus clair, tirées de la couleur du vêtement.</summary>
        static void Leopard(Raster img, Shape clip, Rgba main)
        {
            float l = Luma(main);
            Rgba dark = l < 0.3f ? Rgba.Lerp(main, Rgba.White, 0.5f) : main.Shade(0.3f);
            Rgba heart = l < 0.3f ? Rgba.Lerp(main, Rgba.White, 0.22f) : main.Shade(0.72f);
            Blobs(img, clip, dark, 6.4f, 0.6f, 7.9f, 21.3f);
            Blobs(img, clip, heart, 6.4f, 0.69f, 7.9f, 21.3f);
        }

        /// <summary>Chemise à fleurs : des fleurs à cinq pétales, semées en quinconce, cœur jaune.</summary>
        static void Flowers(Raster img, Shape clip, Rgba main, Rgba accent)
        {
            float u = U;
            var core = ColorDistance(accent, Gold) < 0.25f ? Rgba.FromHex("#E63946") : Rgba.FromHex("#FFD45A");
            var leaf = Luma(main) > 0.5f ? Rgba.FromHex("#2E9E5B") : Rgba.FromHex("#8FE3A7");
            int row = 0;
            for (float y = 0.16f * u; y < img.Height; y += 0.31f * u, row++)
                for (float x = (row % 2) * 0.2f * u + 0.12f * u; x < img.Width; x += 0.4f * u)
                {
                    float turn = (row * 37 + (int)(x / u * 10) * 53) % 72;
                    img.FillClipped(clip, Shape.Ellipse(x + 0.12f * u, y - 0.1f * u, 0.06f * u, 0.028f * u, -35f), leaf, 1f);
                    for (int i = 0; i < 5; i++)
                    {
                        double a = (turn + i * 72) * Math.PI / 180;
                        img.FillClipped(clip, Shape.Circle(x + (float)Math.Cos(a) * 0.058f * u, y + (float)Math.Sin(a) * 0.058f * u, 0.046f * u), accent, 1f);
                    }
                    img.FillClipped(clip, Shape.Circle(x, y, 0.034f * u), core, 1f);
                }
        }

        static readonly Rgba[] RainbowColors = { Rgba.FromHex("#E63946"), Rgba.FromHex("#F77F00"), Rgba.FromHex("#FFD45A"), Rgba.FromHex("#06D6A0"), Rgba.FromHex("#3A86FF"), Rgba.FromHex("#8338EC") };

        /// <summary>Bandes arc-en-ciel : six bandes de couleur qui reviennent, en travers du vêtement.</summary>
        static void Rainbow(Raster img, Shape clip, bool limb)
        {
            float u = U, band = 0.062f * u, period = 6 * band + 0.42f * u;
            float w = img.Width, h = img.Height, start = (limb ? w : h) * 0.5f + 0.02f * u;
            for (float p = start - 8 * period; p < (limb ? w : h) + period; p += period)
                for (int i = 0; i < 6; i++)
                {
                    // Sur le buste, le rouge est en haut ; sur un membre, il est du côté de l'épaule.
                    float c = limb ? p + (i + 0.5f) * band : p - (i + 0.5f) * band;
                    img.FillClipped(clip, limb ? Shape.Box(c, h * 0.5f, band * 0.52f, h) : Shape.Box(w * 0.5f, c, w, band * 0.52f), RainbowColors[i], 1f);
                }
        }

        // ------------------------------------------------------------------ Vestiaire 2.0 : écussons

        /// <summary>Symbole d'un écusson, d'une seule couleur, dans un rond de rayon r.</summary>
        static Shape SymbolShape(Emblem e, float x, float y, float r)
        {
            switch (e)
            {
                case Emblem.Smiley:
                    return Shape.Subtract(Shape.Circle(x, y, 0.68f * r), Shape.Union(
                        Shape.Ellipse(x - 0.23f * r, y + 0.2f * r, 0.085f * r, 0.13f * r), Shape.Ellipse(x + 0.23f * r, y + 0.2f * r, 0.085f * r, 0.13f * r),
                        Shape.Arc(x, y + 0.02f * r, 0.36f * r, 205f, 335f, 0.065f * r)));
                case Emblem.Paw:
                    return Shape.Union(Shape.Ellipse(x, y - 0.22f * r, 0.36f * r, 0.29f * r),
                        Shape.Circle(x - 0.45f * r, y + 0.1f * r, 0.15f * r), Shape.Circle(x - 0.17f * r, y + 0.4f * r, 0.16f * r),
                        Shape.Circle(x + 0.17f * r, y + 0.4f * r, 0.16f * r), Shape.Circle(x + 0.45f * r, y + 0.1f * r, 0.15f * r));
                case Emblem.Note:
                    return Shape.Union(Shape.Ellipse(x - 0.17f * r, y - 0.38f * r, 0.25f * r, 0.18f * r, 20f),
                        Shape.Capsule(x + 0.04f * r, y - 0.36f * r, x + 0.04f * r, y + 0.52f * r, 0.055f * r),
                        Shape.Poly(x + 0.04f * r, y + 0.58f * r, x + 0.46f * r, y + 0.32f * r, x + 0.46f * r, y + 0.06f * r, x + 0.04f * r, y + 0.3f * r));
                case Emblem.Sun:
                {
                    var parts = new Shape[9];
                    parts[0] = Shape.Circle(x, y, 0.34f * r);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                        parts[i + 1] = Shape.Capsule(x + c * 0.47f * r, y + sn * 0.47f * r, x + c * 0.66f * r, y + sn * 0.66f * r, 0.06f * r);
                    }
                    return Shape.Union(parts);
                }
                case Emblem.Anchor:
                {
                    float ex = 0.42f * (float)Math.Cos(200 * Math.PI / 180) * r, ey = 0.42f * (float)Math.Sin(200 * Math.PI / 180) * r - 0.08f * r;
                    return Shape.Union(
                        Shape.Subtract(Shape.Circle(x, y + 0.52f * r, 0.17f * r), Shape.Circle(x, y + 0.52f * r, 0.075f * r)),
                        Shape.Capsule(x, y + 0.36f * r, x, y - 0.5f * r, 0.06f * r),
                        Shape.Capsule(x - 0.28f * r, y + 0.2f * r, x + 0.28f * r, y + 0.2f * r, 0.055f * r),
                        Shape.Arc(x, y - 0.08f * r, 0.42f * r, 200f, 340f, 0.06f * r),
                        Shape.Poly(x + ex - 0.15f * r, y + ey - 0.04f * r, x + ex + 0.13f * r, y + ey - 0.02f * r, x + ex - 0.06f * r, y + ey + 0.24f * r),
                        Shape.Poly(x - ex + 0.15f * r, y + ey - 0.04f * r, x - ex - 0.13f * r, y + ey - 0.02f * r, x - ex + 0.06f * r, y + ey + 0.24f * r));
                }
                case Emblem.Ball:
                {
                    // Ballon : un disque plein, où l'on creuse le tour du pentagone central et les cinq coutures.
                    var cuts = new Shape[6];
                    var pent = new float[10];
                    for (int i = 0; i < 5; i++)
                    {
                        double a = Math.PI / 2 + i * 2 * Math.PI / 5;
                        float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                        pent[i * 2] = x + c * 0.27f * r; pent[i * 2 + 1] = y + sn * 0.27f * r;
                        cuts[i + 1] = Shape.Capsule(x + c * 0.3f * r, y + sn * 0.3f * r, x + c * 0.7f * r, y + sn * 0.7f * r, 0.04f * r);
                    }
                    var p5 = Shape.Poly(pent);
                    cuts[0] = Shape.Subtract(p5.Grow(0.075f * r), p5);
                    return Shape.Subtract(Shape.Circle(x, y, 0.66f * r), Shape.Union(cuts));
                }
                case Emblem.Clover:
                    return Shape.Union(Shape.Circle(x - 0.25f * r, y + 0.36f * r, 0.26f * r), Shape.Circle(x + 0.25f * r, y + 0.36f * r, 0.26f * r),
                        Shape.Circle(x - 0.25f * r, y - 0.06f * r, 0.26f * r), Shape.Circle(x + 0.25f * r, y - 0.06f * r, 0.26f * r),
                        Shape.Tapered(x, y + 0.1f * r, 0.07f * r, x + 0.2f * r, y - 0.66f * r, 0.045f * r));
                default: // Rocket
                    return Shape.Union(
                        Shape.Subtract(Shape.Ellipse(x, y + 0.1f * r, 0.23f * r, 0.52f * r), Shape.Circle(x, y + 0.24f * r, 0.095f * r)),
                        Shape.Poly(x - 0.19f * r, y - 0.02f * r, x - 0.48f * r, y - 0.46f * r, x - 0.12f * r, y - 0.34f * r),
                        Shape.Poly(x + 0.19f * r, y - 0.02f * r, x + 0.48f * r, y - 0.46f * r, x + 0.12f * r, y - 0.34f * r),
                        Shape.Poly(x - 0.1f * r, y - 0.44f * r, x + 0.1f * r, y - 0.44f * r, x, y - 0.74f * r));
            }
        }

        /// <summary>Couleurs des flammes : du feu orangé, ou des flammes qui tranchent si le vêtement est déjà de cette couleur.</summary>
        static void FlameColors(Rgba main, out Rgba outer, out Rgba mid, out Rgba core)
        {
            bool hot = main.r > 200 && main.b < 110;   // rouge, orange ou jaune
            if (!hot) { outer = Rgba.FromHex("#F4511E"); mid = Rgba.FromHex("#FF9F1C"); core = Rgba.FromHex("#FFE14D"); return; }
            if (main.g > 90) { outer = Rgba.FromHex("#B3121D"); mid = Rgba.FromHex("#E8391C"); core = Rgba.FromHex("#FFF0B8"); return; }
            outer = Rgba.FromHex("#7A0F1C"); mid = Rgba.FromHex("#FF9F1C"); core = Rgba.FromHex("#FFE98A");
        }

        /// <summary>
        /// Flammes : des langues de feu qui montent du bas du vêtement (de l'ourlet de la manche, du poignet), en trois
        /// couches de plus en plus claires. foot : ligne de départ (ordonnée sur le buste, abscisse sur un membre).
        /// </summary>
        static void Flames(Raster img, Shape clip, Rgba main, bool limb, float foot)
        {
            float u = U, c0 = (limb ? img.Height : img.Width) * 0.5f, k = limb ? 0.62f : 1f;
            FlameColors(main, out var outer, out var mid, out var core);
            // Langues : décalage depuis le centre, hauteur, penché de la pointe, largeur (unités).
            var tongues = new[]
            {
                (-1.06f, 0.42f, 0.05f, 0.15f), (-0.8f, 0.62f, -0.07f, 0.16f), (-0.53f, 0.46f, 0.07f, 0.145f), (-0.27f, 0.78f, 0.06f, 0.165f), (0.0f, 0.5f, -0.06f, 0.145f),
                (0.26f, 0.7f, -0.08f, 0.16f), (0.53f, 0.44f, 0.05f, 0.145f), (0.8f, 0.66f, 0.08f, 0.16f), (1.06f, 0.44f, -0.05f, 0.15f),
            };
            // Un point du vêtement vu dans le repère des flammes : a en travers, b vers la pointe.
            Shape Place(Func<float, float, float> f) => new Shape((x, y) => limb ? f(y - c0, foot - x) : f(x - c0, y - foot), 0, 0, img.Width, img.Height);
            Shape Layer(float tall, float wide, float bed)
            {
                Shape all = Shape.HalfPlane(0, 1, bed * k * u);
                foreach (var (x, h, lean, r) in tongues)
                {
                    float px = x * k * u, ph = h * k * tall * u, pl = lean * k * u, pr = r * k * wide * u;
                    // Un ventre rond, une pointe qui s'enroule : la silhouette d'une vraie flamme.
                    var t = Shape.Smooth(Shape.Tapered(px, 0, pr, px - pl * 0.7f, ph * 0.45f, pr * 0.62f),
                        Shape.Tapered(px - pl * 0.7f, ph * 0.45f, pr * 0.62f, px + pl, ph, 0.004f * u), 0.03f * k * u);
                    all = Shape.Smooth(all, t, 0.05f * k * u);
                }
                return Place(all.D);
            }
            var fire = Layer(1f, 1f, 0.1f);
            img.FillClipped(clip, fire.Grow(0.018f * u), main.Outline(), 1f, 0.55f);
            img.FillClipped(clip, fire, outer, 1f);
            img.FillClipped(clip, Layer(0.72f, 0.72f, 0.045f), mid, 1f);
            img.FillClipped(clip, Layer(0.42f, 0.46f, -0.01f), core, 1f);
            // Étincelles détachées au-dessus des langues les plus hautes.
            foreach (var (x, y, r) in new[] { (-0.14f, 0.72f, 0.026f), (0.36f, 0.82f, 0.022f), (-0.47f, 0.7f, 0.02f), (0.62f, 0.66f, 0.018f) })
                if (!limb) img.FillClipped(clip, Place(Shape.Smooth(Shape.Circle(x * u, y * u, r * u), Shape.Tapered(x * u, y * u, r * 0.7f * u, (x + 0.012f) * u, (y + r * 2.6f / 1f) * u, 0.002f * u), 0.01f * u).D), mid, 1f);
        }

        // ================================================================== Écussons

        /// <summary>Flamme : une goutte de feu à trois pointes, le cœur évidé.</summary>
        static void FlameEmblem(Raster img, float x, float y, float r, Rgba badge, Rgba symbol)
        {
            var body = Shape.Smooth(Shape.Circle(x, y - 0.24f * r, 0.42f * r),
                Shape.Smooth(Shape.Tapered(x - 0.02f * r, y - 0.1f * r, 0.34f * r, x - 0.1f * r, y + 0.3f * r, 0.17f * r), Shape.Tapered(x - 0.1f * r, y + 0.3f * r, 0.17f * r, x + 0.1f * r, y + 0.76f * r, 0.005f * r), 0.06f * r), 0.1f * r);
            body = Shape.Smooth(body, Shape.Tapered(x + 0.27f * r, y - 0.12f * r, 0.15f * r, x + 0.4f * r, y + 0.36f * r, 0.005f * r), 0.05f * r);
            body = Shape.Smooth(body, Shape.Tapered(x - 0.28f * r, y - 0.14f * r, 0.14f * r, x - 0.44f * r, y + 0.2f * r, 0.005f * r), 0.05f * r);
            img.Fill(body, symbol.Shade(0.95f));
            var heart = Shape.Smooth(Shape.Circle(x + 0.01f * r, y - 0.36f * r, 0.2f * r), Shape.Tapered(x + 0.01f * r, y - 0.3f * r, 0.17f * r, x + 0.05f * r, y + 0.12f * r, 0.005f * r), 0.05f * r);
            img.Fill(heart, badge);
        }

        /// <summary>Diamant taillé : table, couronne et culasse en facettes de trois tons.</summary>
        static void DiamondEmblem(Raster img, float x, float y, float r, Rgba badge, Rgba symbol)
        {
            float[] P(params float[] v) { var o = new float[v.Length]; for (int i = 0; i < v.Length; i += 2) { o[i] = x + v[i] * r; o[i + 1] = y + v[i + 1] * r; } return o; }
            const float g = 0.14f, t = 0.5f, b = -0.66f, w = 0.68f, tw = 0.4f, m = 0.27f;
            var gem = Shape.Poly(P(-tw, t, tw, t, w, g, 0f, b, -w, g));
            Rgba baseC = symbol.Shade(0.95f);
            bool pale = Luma(symbol) > 0.8f, inky = Luma(symbol) < 0.2f;
            Rgba lit = Rgba.Lerp(baseC, Rgba.White, pale ? 0.7f : inky ? 0.34f : 0.42f), deep = pale ? baseC.Shade(0.82f) : baseC.Shade(0.74f);
            img.Fill(gem, baseC);
            void Facet(Rgba c, params float[] v) => img.FillClipped(gem, Shape.Poly(P(v)), c, 1f);
            Facet(lit, -tw, t, -m, g, -w, g);
            Facet(lit, -tw, t, 0f, t, -m, g);
            Facet(deep, tw, t, m, g, w, g);
            Facet(lit, -w, g, -m, g, 0f, b);
            Facet(deep, w, g, m, g, 0f, b);
            // Arêtes claires, de la couleur du rond.
            float e = 0.028f * r;
            var edges = Shape.Union(Shape.Capsule(x - w * r, y + g * r, x + w * r, y + g * r, e), Shape.Capsule(x - m * r, y + g * r, x, y + b * r, e), Shape.Capsule(x + m * r, y + g * r, x, y + b * r, e),
                Shape.Capsule(x - tw * r, y + t * r, x - m * r, y + g * r, e), Shape.Capsule(x - m * r, y + g * r, x, y + t * r, e), Shape.Capsule(x, y + t * r, x + m * r, y + g * r, e), Shape.Capsule(x + m * r, y + g * r, x + tw * r, y + t * r, e));
            img.FillClipped(gem, edges, badge, 1f);
        }

        /// <summary>Planète rayée et son anneau penché : il passe derrière elle en haut, devant en bas.</summary>
        static void PlanetEmblem(Raster img, float x, float y, float r, Rgba badge, Rgba symbol)
        {
            const float tilt = 20f;
            var c = symbol.Shade(0.95f);
            var ring = Shape.Subtract(Shape.Oval(x, y, 0.84f * r, 0.26f * r, tilt), Shape.Oval(x, y, 0.64f * r, 0.13f * r, tilt));
            var globe = Shape.Circle(x, y, 0.47f * r);
            float nx = -(float)Math.Sin(tilt * Math.PI / 180), ny = (float)Math.Cos(tilt * Math.PI / 180);
            var front = Shape.HalfPlane(nx, ny, nx * x + ny * y);
            img.Fill(ring, c);
            img.Fill(globe.Grow(0.07f * r), badge);
            img.Fill(globe, c);
            // Bandes de nuages et reflet.
            Rgba light = Rgba.Lerp(c, Rgba.White, Luma(symbol) > 0.8f ? 0.6f : 0.4f), dark = c.Shade(0.72f);
            img.FillClipped(globe, Shape.Box(x - 0.08f * r, y + 0.26f * r, r, 0.055f * r, 0f, tilt), light, 1f);
            img.FillClipped(globe, Shape.Box(x + 0.1f * r, y - 0.3f * r, r, 0.06f * r, 0f, tilt), dark, 1f);
            img.FillClipped(globe, Shape.Circle(x - 0.16f * r, y + 0.1f * r, 0.055f * r), light, 1f);
            // Le devant de l'anneau, détaché de la planète par un filet clair.
            img.FillClipped(front, Shape.Intersect(ring.Grow(0.06f * r), globe.Grow(0.07f * r)), badge, 1f);
            img.FillClipped(front, ring, c, 1f);
        }
    }
}
