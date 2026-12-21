using System;

namespace Bascule.Core
{
    /// <summary>
    /// Barbes et moustaches de Mon Basile. Une barbe n'est pas un aplat : c'est une pièce au bord en mèches, avec son
    /// dégradé (plus sombre vers le bas), l'ombre qu'elle porte sur la peau et des poils fins, clairs et sombres, qui
    /// partent de la bouche vers l'extérieur. Elle suit la forme du visage choisie et laisse la bouche libre pour toutes
    /// les expressions.
    /// Repère : centre (cx, cy), rayon r, y vers le haut ; nez vers −0,15 r, haut de la bouche −0,38 r, menton −0,98 r.
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>Poils fins dessinés dans une barbe : ils partent du point (fx, fy), avec un peu de désordre.</summary>
        static void Strands(Raster img, Shape s, Rgba c, float r, uint seed, float fx, float fy, int n, float len, float w, float mess = 0.5f)
        {
            var rng = new GameRng(seed);
            float bx0 = Math.Max(s.X0, 0f), by0 = Math.Max(s.Y0, 0f), bx1 = Math.Min(s.X1, img.Width), by1 = Math.Min(s.Y1, img.Height);
            if (bx1 <= bx0 || by1 <= by0) return;
            var light = c.Light(1.3f).WithAlpha(0.3f);
            var dark = c.Shadow(0.62f).WithAlpha(0.34f);
            for (int i = 0, tries = 0; i < n && tries < n * 14; tries++)
            {
                float px = bx0 + rng.NextFloat() * (bx1 - bx0), py = by0 + rng.NextFloat() * (by1 - by0);
                float turn = (rng.NextFloat() - 0.5f) * mess, grow = 0.6f + 0.8f * rng.NextFloat();
                if (s.D(px, py) > -w) continue;
                float dx = px - fx, dy = py - fy, dl = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-3f;
                dx /= dl; dy /= dl;
                float co = (float)Math.Cos(turn), si = (float)Math.Sin(turn);
                float ux = dx * co - dy * si, uy = dx * si + dy * co, l = len * grow;
                Detail(img, s, Shape.Tapered(px, py, w, px + ux * l, py + uy * l, w * 0.25f), i % 3 == 0 ? dark : light);
                i++;
            }
        }

        /// <summary>
        /// Bord en mèches : ajoute de petites pointes le long du bord extérieur de la barbe, entre deux angles vus du point
        /// (fx, fy). 0° = vers la droite, −90° = vers le bas.
        /// </summary>
        static Shape Tufted(Shape s, float r, float fx, float fy, float a0, float a1, int n, float len, float w, uint seed, float down = 0.45f)
        {
            var rng = new GameRng(seed);
            Shape res = s;
            for (int i = 0; i < n; i++)
            {
                double a = (a0 + (a1 - a0) * (i + 0.25f + 0.5f * rng.NextFloat()) / n) * Math.PI / 180;
                float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a), grow = 0.6f + 0.8f * rng.NextFloat();
                // On vient de l'extérieur vers le point de départ : le premier point dans la forme est son bord extérieur.
                float t = 2.4f * r;
                while (t > 0f && s.D(fx + ux * t, fy + uy * t) > 0f) t -= 0.012f * r;
                if (t <= 0f) continue;
                float bx = fx + ux * t, by = fy + uy * t;
                // La mèche part un peu vers le bas, comme un poil qui tombe.
                float vx = ux * (1f - down), vy = uy * (1f - down) - down, vl = (float)Math.Sqrt(vx * vx + vy * vy) + 1e-3f;
                vx /= vl; vy /= vl;
                res = Shape.Smooth(res, Shape.Tapered(bx - ux * w, by - uy * w, w, bx + vx * len * grow, by + vy * len * grow, w * 0.5f), w * 0.9f);
            }
            return res;
        }

        /// <summary>Peint une pièce de barbe : ombre portée, contour fin, dégradé, puis les poils.</summary>
        static void Fur(Raster img, Shape s, Shape skin, Rgba c, float r, uint seed, float fx, float fy, int strands, float len, float w, float mess = 0.5f)
        {
            // Ombre portée sur la peau, juste sous la pièce.
            if (skin != null)
                img.FillClipped(Shape.Intersect(skin, s.Grow(0.12f * r)), s.Move(0.012f * r, -0.035f * r), Rgba.FromHex("#3A2A50").WithAlpha(0.2f), 0.05f * r);
            Toon.Part(img, s, c, r * 2f, new Toon.Style { Outline = 0.021f, Shade = 0.05f, Soft = 0.06f, ShadeStrength = 0.6f, Rim = 0.025f, RimOpacity = 0.35f, Specular = false });
            float top = Math.Min(s.Y1, img.Height), bottom = Math.Max(s.Y0, 0f);
            img.FillClipped(s, s, Paint.Linear(Rgba.White.WithAlpha(0.1f), 0, top, Rgba.FromHex("#160E2A").WithAlpha(0.24f), 0, bottom), 1f);
            Strands(img, s, c, r, seed, fx, fy, strands, len, w, mess);
        }

        /// <summary>Les deux moitiés d'une moustache : pleines au milieu, effilées vers les coins de la bouche.</summary>
        static Shape MustacheShape(float cx, float cy, float r, float wide, float thick, float droop)
        {
            Shape m = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var half = Shape.Smooth(
                    Shape.Oval(cx + sd * 0.17f * wide * r, cy - 0.285f * r, 0.2f * wide * r, thick * r, -sd * 13f),
                    Shape.Tapered(cx + sd * 0.1f * r, cy - 0.3f * r, thick * 0.9f * r, cx + sd * 0.47f * wide * r, cy - (0.33f + droop) * r, 0.028f * r), 0.05f * r);
                m = m == null ? half : Shape.Smooth(m, half, 0.035f * r);
            }
            // Petit creux sous le nez.
            return Shape.Subtract(m, Shape.Circle(cx, cy - 0.175f * r, 0.05f * r));
        }

        /// <summary>Moustache posée par-dessus tout : poils qui partent du dessous du nez, raie au milieu.</summary>
        static void DrawMustache(Raster img, Shape skin, Shape m, Rgba c, float cx, float cy, float r, uint seed, int strands = 46)
        {
            Fur(img, m, skin, c, r, seed, cx, cy - 0.02f * r, strands, 0.1f * r, 0.01f * r, 0.3f);
            Detail(img, m, Shape.Tapered(cx, cy - 0.2f * r, 0.011f * r, cx, cy - 0.38f * r, 0.004f * r), c.Shadow(0.5f).WithAlpha(0.55f));
        }

        /// <summary>Les joues qu'une barbe complète laisse nues.</summary>
        static Shape BeardCheeks(float cx, float cy, float r) => Shape.Oval(cx, cy + 0.22f * r, 0.8f * r, 0.66f * r);

        /// <summary>Barbes qui couvrent le bas des joues (le rose des joues s'arrête à leur bord).</summary>
        public static bool CoversCheeks(Accessory beard) => beard == Accessory.FullBeard || beard == Accessory.LongBeard;

        /// <summary>Largeur de la bouche choisie (1 = normale) : la barbe s'écarte d'autant.</summary>
        static float MouthScale(HeadDef h) =>
            h.Look == null ? 1f : h.Look.Mouth == MouthShape.Small ? 0.8f : h.Look.Mouth == MouthShape.Big ? 1.17f : 1f;

        /// <summary>
        /// Dessine une barbe ou une moustache. Renvoie faux si l'accessoire n'en est pas une.
        /// Elle se dessine en deux fois : la barbe des joues et du menton sous la bouche (back, calque du fond, pour que
        /// la bouche de chaque expression passe par-dessus), la moustache par-dessus la bouche (calque de devant).
        /// </summary>
        static bool DrawBeard(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba hair, bool back)
        {
            if (Accessories.SlotOf(which) != AccessorySlot.Beard || which == Accessory.None) return false;
            // Une barbe est un peu plus sombre que les cheveux.
            var c = hair.Shade(0.86f);
            var face = FaceOutline(cx, cy, r, h.Shape);
            float my = cy - 0.43f * r, ms = MouthScale(h);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            float R(float a) => a * r;
            var below = Shape.HalfPlane(0, 1, cy + 0.3f * r);
            var cheeks = BeardCheeks(cx, cy, r);

            if (!back)
            {
                switch (which)
                {
                    case Accessory.Mustache:
                        DrawMustache(img, face, MustacheShape(cx, cy, r, 1f, 0.085f, 0.02f), c, cx, cy, r, 21);
                        break;
                    case Accessory.ThinMustache:
                    {
                        // Moustache fine, taillée au cordeau, les pointes à peine relevées.
                        Shape m = null;
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            var half = Shape.Smooth(Shape.Tapered(X(sd * 0.03f), Y(-0.295f), R(0.045f), X(sd * 0.3f), Y(-0.345f), R(0.03f)),
                                Shape.Tapered(X(sd * 0.3f), Y(-0.345f), R(0.03f), X(sd * 0.43f), Y(-0.31f), R(0.008f)), R(0.03f));
                            m = m == null ? half : Shape.Union(m, half);
                        }
                        m = Shape.Subtract(m, Shape.Circle(cx, Y(-0.225f), R(0.04f)));
                        DrawMustache(img, face, m, c, cx, cy, r, 22, 26);
                        break;
                    }
                    case Accessory.Handlebar:
                    {
                        // Moustache en guidon : pleine au milieu, les pointes relevées en crochet.
                        var m = MustacheShape(cx, cy, r, 0.86f, 0.09f, 0.01f);
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            var hook = Shape.Smooth(Shape.Tapered(X(sd * 0.36f), Y(-0.335f), R(0.05f), X(sd * 0.55f), Y(-0.31f), R(0.04f)),
                                Shape.Tapered(X(sd * 0.55f), Y(-0.31f), R(0.04f), X(sd * 0.63f), Y(-0.15f), R(0.012f)), R(0.05f));
                            m = Shape.Smooth(m, hook, R(0.03f));
                        }
                        DrawMustache(img, face, m, c, cx, cy, r, 23, 54);
                        break;
                    }
                    case Accessory.Goatee:
                        DrawMustache(img, null, MustacheShape(cx, cy, r, 1.05f, 0.085f, 0.07f), c, cx, cy, r, 26);
                        break;
                    case Accessory.FullBeard:
                    case Accessory.LongBeard:
                        DrawMustache(img, null, MustacheShape(cx, cy, r, 1.12f, 0.09f, 0.08f), c, cx, cy, r, 30, 56);
                        break;
                }
                return true;
            }

            switch (which)
            {
                case Accessory.SoulPatch:
                {
                    // Mouche : une petite touffe en pointe sous la lèvre.
                    var p = Shape.Smooth(Shape.Oval(cx, Y(-0.84f), R(0.12f), R(0.085f)), Shape.Tapered(cx, Y(-0.84f), R(0.09f), cx, Y(-1.0f), R(0.025f)), R(0.03f));
                    Fur(img, p, face, c, r, 24, cx, Y(-0.6f), 18, R(0.07f), R(0.01f), 0.3f);
                    break;
                }
                case Accessory.Goatee:
                {
                    // Bouc : la barbe du menton entoure la bouche et rejoint la moustache, en pointe au menton.
                    var ring = Shape.Smooth(Shape.Oval(cx, my - 0.04f * r, 0.6f * Math.Max(1f, ms) * r, 0.42f * r), Shape.Oval(cx, Y(-0.9f), R(0.4f), R(0.24f)), R(0.1f));
                    ring = Shape.Intersect(ring, Shape.HalfPlane(0, 1, Y(-0.27f)));
                    ring = Shape.Smooth(Shape.Intersect(ring, face.Grow(R(0.05f))), Shape.Tapered(cx, Y(-0.92f), R(0.2f), cx, Y(-1.14f), R(0.06f)), R(0.05f));
                    ring = Tufted(ring, r, cx, Y(-0.5f), -135f, -45f, 5, R(0.05f), R(0.06f), 31);
                    Fur(img, ring, face, c, r, 25, cx, Y(-0.4f), 80, R(0.12f), R(0.01f));
                    break;
                }
                case Accessory.ChinStrap:
                {
                    // Collier : une bande nette qui suit la mâchoire, d'une oreille à l'autre, plus large au menton.
                    var band = Shape.Subtract(Shape.Intersect(face.Grow(R(0.045f)), below), face.Grow(-R(0.14f)));
                    band = Shape.Smooth(band, Shape.Intersect(face.Grow(R(0.045f)), Shape.Oval(cx, Y(-0.98f), R(0.36f), R(0.19f))), R(0.06f));
                    Fur(img, band, face, c, r, 27, cx, Y(0.1f), 100, R(0.08f), R(0.01f), 0.4f);
                    break;
                }
                case Accessory.Sideburns:
                {
                    // Favoris : ils descendent de l'oreille le long de la joue, coupés net.
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var chop = Shape.Tapered(X(sd * 0.95f), Y(0.36f), R(0.1f), X(sd * 0.84f), Y(-0.34f), R(0.17f));
                        chop = Shape.Intersect(Shape.Intersect(chop, face.Grow(R(0.045f))), Shape.HalfPlane(sd * 0.25f, -1f, -(Y(-0.36f)) + sd * 0.25f * X(sd * 0.8f)));
                        Fur(img, chop, face, c, r, (uint)(28 + sd), X(sd * 0.6f), Y(0.7f), 30, R(0.09f), R(0.01f), 0.35f);
                    }
                    break;
                }
                case Accessory.Stubble:
                {
                    // Barbe de trois jours : une ombre douce et des poils très courts, sans contour.
                    var jaw = Shape.Subtract(Shape.Intersect(face, Shape.HalfPlane(0, 1, cy + 0.12f * r)), cheeks);
                    var all = Shape.Union(jaw, MustacheShape(cx, cy, r, 1.1f, 0.1f, 0.06f).Grow(R(0.02f)));
                    var tone = hair.Shade(0.5f);
                    img.FillClipped(face, all, tone.WithAlpha(0.3f), R(0.08f));
                    var rng = new GameRng(7);
                    for (int i = 0, tries = 0; i < 460 && tries < 6000; tries++)
                    {
                        float px = cx + (rng.NextFloat() * 2f - 1f) * 1.05f * r, py = cy + (0.15f - rng.NextFloat() * 1.2f) * r, tilt = (rng.NextFloat() - 0.5f) * 0.7f;
                        if (all.D(px, py) > 0f || face.D(px, py) > -R(0.03f)) continue;
                        Detail(img, face, Shape.Capsule(px, py, px + tilt * R(0.02f), py - R(0.022f), R(0.0055f)), tone.WithAlpha(0.55f));
                        i++;
                    }
                    break;
                }
                case Accessory.FullBeard:
                case Accessory.LongBeard:
                {
                    // Barbe complète : des pattes au menton ; la bouche et la moustache passent par-dessus.
                    bool longB = which == Accessory.LongBeard;
                    var jaw = Shape.Subtract(Shape.Intersect(face.Grow(R(longB ? 0.09f : 0.07f)), below), cheeks);
                    if (longB)
                        jaw = Shape.Smooth(jaw, Shape.Smooth(Shape.Oval(cx, Y(-0.92f), R(0.62f), R(0.3f)), Shape.Tapered(cx, Y(-0.98f), R(0.42f), cx, Y(-1.17f), R(0.15f)), R(0.1f)), R(0.08f));
                    jaw = Tufted(jaw, r, cx, Y(-0.2f), -158f, -22f, longB ? 11 : 10, R(longB ? 0.07f : 0.05f), R(0.075f), 34, longB ? 0.6f : 0.4f);
                    Fur(img, jaw, face, c, r, 29, cx, Y(-0.2f), longB ? 230 : 170, R(longB ? 0.15f : 0.12f), R(0.01f), longB ? 0.3f : 0.45f);
                    // Reflets sur les joues.
                    for (int sd = -1; sd <= 1; sd += 2)
                        Detail(img, jaw, Shape.Oval(X(sd * 0.76f), Y(-0.48f), R(0.06f), R(0.2f), sd * 28f), c.Light(1.35f).WithAlpha(0.22f), R(0.06f));
                    break;
                }
            }
            return true;
        }
    }
}
