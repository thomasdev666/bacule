using System;

namespace Bascule.Core
{
    /// <summary>
    /// Mon Basile détaillé (saison 1) : formes de visage, nez, détails de peau, nouvelles coiffures, barbes, lunettes et
    /// chapeaux. Même repère que le reste de la tête (HeadArtist.Geometry) : centre (cx, cy), rayon r, y vers le haut.
    /// Yeux en (±0,36 r ; +0,12 r), bouche vers -0,43 r, sommet du crâne à +1,02 r, menton vers -0,98 r.
    /// </summary>
    public static partial class HeadArtist
    {
        // ================================================================== Visage

        /// <summary>Contour du visage. Le crâne ne change pas (les cheveux et les chapeaux s'y posent) : seule la mâchoire varie.</summary>
        static Shape FaceOutline(float cx, float cy, float r, FaceShape s = FaceShape.Round)
        {
            var skull = Shape.Circle(cx, cy + 0.04f * r, r * 0.98f);
            switch (s)
            {
                case FaceShape.Oval: return Shape.Smooth(skull, Shape.Ellipse(cx, cy - 0.44f * r, 0.62f * r, 0.64f * r), 0.3f * r);
                // Mâchoire aussi large que les pommettes : côtés presque droits de l'oreille au menton, deux angles nets.
                case FaceShape.Square: return Shape.Smooth(skull, Shape.Box(cx, cy - 0.47f * r, 0.91f * r, 0.5f * r, 0.27f * r), 0.12f * r);
                case FaceShape.Heart: return Shape.Smooth(skull, Shape.Ellipse(cx, cy - 0.56f * r, 0.4f * r, 0.56f * r), 0.36f * r);
                case FaceShape.Chubby: return Shape.Smooth(skull, Shape.Ellipse(cx, cy - 0.34f * r, 1.05f * r, 0.62f * r), 0.25f * r);
                default: return Shape.Smooth(skull, Shape.Ellipse(cx, cy - 0.36f * r, 0.84f * r, 0.62f * r), 0.25f * r);
            }
        }

        /// <summary>
        /// Le nez seul, en gros plan sur un rond de peau (icône de l'onglet Nez) : rien d'autre ne lui vole la vedette.
        /// Centre (c, c) ; rr = rayon qu'aurait la tête à cette échelle.
        /// </summary>
        internal static void NoseCloseUp(Raster img, float c, float rad, Rgba skin, NoseShape kind)
        {
            float rr = rad * 3.1f, cx = c - 0.03f * rr, cy = c + 0.17f * rr;
            var disc = Shape.Circle(c, c, rad);
            img.Fill(disc, skin);
            // Volume de la joue : lumière en haut à gauche, ombre douce en bas, un peu de rose sur les côtés.
            img.FillClipped(disc, Shape.Circle(c - 0.3f * rad, c + 0.35f * rad, 0.75f * rad), skin.Light(1.06f).WithAlpha(0.6f), 0.6f * rad);
            img.FillClipped(disc, Shape.HalfPlane(0, 1, c - 0.55f * rad), skin.Shadow(0.8f).WithAlpha(0.45f), 0.5f * rad);
            for (int sd = -1; sd <= 1; sd += 2)
                img.FillClipped(disc, Shape.Ellipse(c + sd * 1.0f * rad, c - 0.25f * rad, 0.26f * rad, 0.24f * rad), Blush.WithAlpha(0.3f), 0.45f * rad);
            // Ombre portée du nez sur la peau, puis le nez, puis un petit sourire dessous.
            if (kind != NoseShape.Line)
                img.FillClipped(disc, NoseSpace(cx, cy, rr, kind).Move(0.022f * rr, -0.035f * rr), skin.Shadow(0.62f).WithAlpha(0.55f), 0.06f * rr);
            DrawNose(img, cx, cy, rr, rr / 0.29f, skin, kind);
            img.Fill(Shape.Arc(c, c - 0.38f * rad, 0.34f * rad, 222f, 318f, 0.055f * rad), Ink.WithAlpha(0.85f));
        }

        static void DrawNose(Raster img, float cx, float cy, float r, float sz, Rgba skin, NoseShape kind)
        {
            var soft = new Toon.Style { Outline = 0f, Shade = 0.35f, Soft = 0.3f, ShadeStrength = 0.82f, Rim = 0f, SpecSize = 0.12f };
            var under = skin.Shadow(0.7f).WithAlpha(0.6f);
            switch (kind)
            {
                case NoseShape.Small:
                    img.Fill(Shape.Ellipse(cx + 0.04f * r, cy - 0.18f * r, 0.09f * r, 0.045f * r), under, r * 0.05f);
                    Toon.Part(img, Shape.Ellipse(cx + 0.02f * r, cy - 0.13f * r, 0.1f * r, 0.085f * r), skin.Shade(1.03f), sz * 0.22f, soft);
                    break;
                case NoseShape.Button:
                    img.Fill(Shape.Ellipse(cx + 0.04f * r, cy - 0.21f * r, 0.11f * r, 0.05f * r), under, r * 0.05f);
                    Toon.Part(img, Shape.Circle(cx + 0.02f * r, cy - 0.12f * r, 0.115f * r), skin.Shade(1.05f), sz * 0.25f, soft);
                    img.Fill(Shape.Circle(cx - 0.02f * r, cy - 0.08f * r, 0.035f * r), Rgba.White.WithAlpha(0.5f), r * 0.03f);
                    for (int s = -1; s <= 1; s += 2)
                        img.Fill(Shape.Ellipse(cx + 0.02f * r + s * 0.05f * r, cy - 0.19f * r, 0.02f * r, 0.013f * r), skin.Shadow(0.55f));
                    break;
                case NoseShape.Wide:
                    img.Fill(Shape.Ellipse(cx + 0.05f * r, cy - 0.21f * r, 0.19f * r, 0.06f * r), under, r * 0.06f);
                    Toon.Part(img, Shape.Ellipse(cx + 0.02f * r, cy - 0.13f * r, 0.21f * r, 0.12f * r), skin.Shade(1.03f), sz * 0.34f, soft);
                    break;
                case NoseShape.Pointed:
                {
                    // Nez pointu : une arête courte qui finit en vraie pointe, tournée d'un côté, son ombre dessous.
                    var tip = Shape.Poly(cx - 0.035f * r, cy + 0.0f * r, cx + 0.115f * r, cy - 0.17f * r, cx - 0.05f * r, cy - 0.165f * r).Grow(0.04f * r);
                    img.Fill(Shape.Ellipse(cx + 0.06f * r, cy - 0.225f * r, 0.12f * r, 0.04f * r), under, r * 0.05f);
                    Toon.Part(img, tip, skin.Shade(1.03f), sz * 0.3f, soft);
                    img.Fill(Shape.Capsule(cx - 0.045f * r, cy - 0.2f * r, cx + 0.1f * r, cy - 0.205f * r, 0.012f * r), skin.Shadow(0.6f).WithAlpha(0.5f), r * 0.03f);
                    break;
                }
                case NoseShape.Long:
                    img.Fill(Shape.Ellipse(cx + 0.05f * r, cy - 0.27f * r, 0.11f * r, 0.05f * r), under, r * 0.05f);
                    Toon.Part(img, Shape.Ellipse(cx + 0.03f * r, cy - 0.1f * r, 0.105f * r, 0.19f * r), skin.Shade(1.03f), sz * 0.3f, soft);
                    break;
                case NoseShape.Line:
                    // Un simple trait de dessin animé.
                    img.Fill(Shape.Arc(cx - 0.05f * r, cy - 0.1f * r, 0.11f * r, -75f, 25f, 0.035f * r), skin.Shadow(0.5f));
                    break;
                default:
                    img.Fill(Shape.Ellipse(cx + 0.06f * r, cy - 0.2f * r, 0.13f * r, 0.06f * r), under, r * 0.06f);
                    Toon.Part(img, Shape.Ellipse(cx + 0.03f * r, cy - 0.13f * r, 0.15f * r, 0.12f * r), skin.Shade(1.03f), sz * 0.3f, soft);
                    break;
            }
        }

        /// <summary>Cœur de demi-largeur s, pointe en bas.</summary>
        static Shape Heart(float x, float y, float s) =>
            Shape.Union(Shape.Circle(x - 0.5f * s, y + 0.32f * s, 0.52f * s), Shape.Circle(x + 0.5f * s, y + 0.32f * s, 0.52f * s),
                Shape.Poly(x - 0.98f * s, y + 0.18f * s, x + 0.98f * s, y + 0.18f * s, x, y - 0.95f * s));

        /// <summary>Éclat à quatre branches.</summary>
        static Shape Sparkle(float x, float y, float k) =>
            Shape.Union(Shape.Poly(x, y - k, x + k * 0.26f, y, x, y + k, x - k * 0.26f, y), Shape.Poly(x - k, y, x, y + k * 0.26f, x + k, y, x, y - k * 0.26f));

        /// <summary>Détail posé sur la peau (calque arrière, sous les yeux et la bouche).</summary>
        static void DrawMark(Raster img, Shape face, float cx, float cy, float r, float sz, Accessory mark, Rgba skin)
        {
            var acc = new Toon.Style { Outline = 0.03f, Shade = 0.15f, Soft = 0.1f, Rim = 0.04f, RimOpacity = 0.5f, Specular = true, SpecSize = 0.08f };
            switch (mark)
            {
                case Accessory.Freckles:
                    foreach (var (fx, fy) in new[] { (-0.6f, -0.12f), (-0.48f, -0.24f), (-0.7f, -0.28f), (0.6f, -0.12f), (0.48f, -0.24f), (0.7f, -0.28f) })
                        img.Fill(Shape.Circle(cx + fx * r, cy + fy * r, 0.035f * r), Rgba.FromHex("#B5653A").WithAlpha(0.8f));
                    break;
                case Accessory.RosyCheeks:
                    for (int s = -1; s <= 1; s += 2)
                        img.FillClipped(face, Shape.Circle(cx + s * 0.6f * r, cy - 0.25f * r, 0.19f * r), Blush.WithAlpha(0.8f), r * 0.09f);
                    break;
                case Accessory.Mole:
                    img.Fill(Shape.Circle(cx + 0.52f * r, cy - 0.44f * r, 0.042f * r), Rgba.FromHex("#4A2C1A"));
                    break;
                case Accessory.Bandage:
                {
                    float bx = cx - 0.58f * r, by = cy - 0.27f * r;
                    var strip = Shape.Box(bx, by, 0.22f * r, 0.085f * r, 0.07f * r, 18f);
                    Toon.Part(img, strip, Rgba.FromHex("#F2C9A1"), sz * 0.3f, acc);
                    img.FillClipped(strip, Shape.Box(bx, by, 0.085f * r, 0.1f * r, 0f, 18f), Rgba.FromHex("#FBE6CF"), 1f);
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = -1; k <= 1; k += 2)
                            img.FillClipped(strip, Shape.Circle(bx + s * 0.15f * r + k * 0.012f * r, by + s * 0.048f * r + k * 0.035f * r, 0.012f * r), Rgba.FromHex("#C99A6B"), 1f);
                    break;
                }
                case Accessory.StarPaint:
                    Toon.Part(img, StarShape(cx + 0.6f * r, cy - 0.24f * r, 0.17f * r, 0.075f * r, 10f), Gold, sz * 0.2f, acc);
                    break;
                case Accessory.HeartPaint:
                    Toon.Part(img, Heart(cx - 0.6f * r, cy - 0.22f * r, 0.14f * r), Accent, sz * 0.2f, acc);
                    break;
                case Accessory.WarPaint:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        img.FillClipped(face, Shape.Capsule(cx + s * 0.44f * r, cy - 0.2f * r, cx + s * 0.78f * r, cy - 0.15f * r, 0.038f * r), Accent, 1.5f);
                        img.FillClipped(face, Shape.Capsule(cx + s * 0.46f * r, cy - 0.32f * r, cx + s * 0.76f * r, cy - 0.27f * r, 0.038f * r), Blue, 1.5f);
                    }
                    break;
                case Accessory.Scar:
                {
                    var c = skin.Shadow(0.55f);
                    float ax = cx + 0.5f * r, ay = cy - 0.14f * r, bx = cx + 0.7f * r, by = cy - 0.42f * r;
                    img.Fill(Shape.Capsule(ax, ay, bx, by, 0.02f * r), c);
                    for (int i = 0; i < 3; i++)
                    {
                        float t = 0.2f + i * 0.3f, px = ax + (bx - ax) * t, py = ay + (by - ay) * t;
                        img.Fill(Shape.Capsule(px - 0.06f * r, py - 0.04f * r, px + 0.06f * r, py + 0.04f * r, 0.014f * r), c);
                    }
                    break;
                }
                case Accessory.RedNose:
                    Toon.Part(img, Shape.Circle(cx + 0.03f * r, cy - 0.13f * r, 0.2f * r), Rgba.FromHex("#E63946"), sz * 0.3f,
                        new Toon.Style { Outline = 0.05f, Shade = 0.25f, Soft = 0.2f, Rim = 0.05f, RimOpacity = 0.5f, Specular = true, SpecSize = 0.16f });
                    break;
                case Accessory.Glitter:
                    foreach (var (gx, gy, gs, col) in new[] { (-0.62f, -0.17f, 0.085f, 0), (-0.46f, -0.31f, 0.06f, 1), (-0.76f, -0.32f, 0.05f, 2), (0.62f, -0.17f, 0.085f, 1), (0.46f, -0.31f, 0.06f, 2), (0.76f, -0.32f, 0.05f, 0) })
                        img.Fill(Sparkle(cx + gx * r, cy + gy * r, gs * r), col == 0 ? Gold : col == 1 ? Pink : Rgba.White);
                    break;
                case Accessory.Whiskers:
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int k = -1; k <= 1; k++)
                            img.Fill(Shape.Capsule(cx + sd * 0.42f * r, cy - 0.2f * r + k * 0.06f * r, cx + sd * 0.9f * r, cy - 0.16f * r + k * 0.14f * r, 0.012f * r), Ink.WithAlpha(0.8f));
                    img.Fill(Shape.Ellipse(cx + 0.03f * r, cy - 0.11f * r, 0.085f * r, 0.06f * r), Pink);
                    break;
            }
        }

        // ================================================================== Coiffures de la saison

        static Shape HairCap(float cx, float cy, float r, float drop = 0f) =>
            Shape.Smooth(Shape.Ellipse(cx, cy + (0.9f - drop) * r, 1.04f * r, 0.42f * r), Shape.Box(cx, cy + (1.02f - drop) * r, 0.88f * r, 0.24f * r, 0.22f * r), 0.2f * r);

        /// <summary>Pattes devant les oreilles, jusqu'à la hauteur <paramref name="to"/>.</summary>
        static Shape Temples(Shape s, float cx, float cy, float r, float to = 0.2f, float w = 0.13f)
        {
            for (int sd = -1; sd <= 1; sd += 2)
                s = Shape.Union(s, Shape.Tapered(cx + sd * 0.97f * r, cy + 0.62f * r, w * r, cx + sd * 0.97f * r, cy + to * r, w * 0.55f * r));
            return s;
        }

        /// <summary>Cheveux derrière la tête (calque arrière) pour les coiffures de la saison.</summary>
        static void HairBackExtra(Raster img, HeadDef h, float cx, float cy, float r, Rgba hair, Shape cut)
        {
            float sz = r * 2f;
            switch (h.Hair)
            {
                case HairStyle.Bangs:
                    HairPart(img, Shape.Smooth(Shape.Box(cx, cy - 0.2f * r, 1.12f * r, 0.95f * r, 0.55f * r), Shape.Circle(cx, cy + 0.2f * r, 1.12f * r), 0.2f * r), hair, sz, Line(), cut);
                    break;
                case HairStyle.Bob:
                case HairStyle.Emo:
                    HairPart(img, Shape.Smooth(Shape.Box(cx, cy - 0.14f * r, 1.14f * r, 0.7f * r, 0.32f * r), Shape.Circle(cx, cy + 0.2f * r, 1.14f * r), 0.2f * r), hair, sz, Line(), cut);
                    break;
                case HairStyle.Wavy:
                {
                    var s = Shape.Smooth(Shape.Box(cx, cy - 0.2f * r, 1.02f * r, 0.9f * r, 0.5f * r), Shape.Circle(cx, cy + 0.2f * r, 1.12f * r), 0.2f * r);
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int i = 0; i < 4; i++)
                            s = Shape.Smooth(s, Shape.Circle(cx + sd * (1.02f + (i % 2) * 0.13f) * r, cy + (0.2f - i * 0.36f) * r, 0.3f * r), 0.08f * r);
                    HairPart(img, s, hair, sz, Line(), cut);
                    break;
                }
                case HairStyle.Ponytail:
                {
                    var tail = Shape.Smooth(Shape.Tapered(cx + 0.7f * r, cy + 0.98f * r, 0.26f * r, cx + 1.3f * r, cy + 0.62f * r, 0.27f * r),
                        Shape.Tapered(cx + 1.3f * r, cy + 0.62f * r, 0.27f * r, cx + 1.18f * r, cy - 0.5f * r, 0.07f * r), 0.12f * r);
                    HairPart(img, tail, hair, sz * 0.6f, Line(0.05f, 0.2f), cut);
                    HairPart(img, Shape.Circle(cx + 0.93f * r, cy + 0.9f * r, 0.11f * r), Pink, sz * 0.15f, Line(0.12f, 0.2f), cut);
                    break;
                }
                case HairStyle.Braids:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        HairPart(img, Shape.Tapered(cx + s * 1.14f * r, cy - 1.2f * r, 0.09f * r, cx + s * 1.16f * r, cy - 1.42f * r, 0.03f * r), hair, sz * 0.2f, Line(0.08f, 0.22f), cut);
                        for (int i = 4; i >= 0; i--)
                            HairPart(img, Shape.Ellipse(cx + s * (1.0f + 0.03f * i) * r, cy - (0.02f + i * 0.27f) * r, (0.21f - i * 0.018f) * r, 0.17f * r, s * (i % 2 == 0 ? 18f : -18f)), hair, sz * 0.3f, Line(0.07f, 0.22f), cut);
                        HairPart(img, Shape.Circle(cx + s * 1.13f * r, cy - 1.2f * r, 0.085f * r), Pink, sz * 0.15f, Line(0.12f, 0.2f), cut);
                    }
                    break;
                case HairStyle.SpaceBuns:
                    for (int s = -1; s <= 1; s += 2)
                        HairPart(img, Puff(cx + s * 0.8f * r, cy + 1.22f * r, 0.36f * r, 8, 0.09f * r), hair, sz * 0.45f, Line(0.06f, 0.22f), cut);
                    break;
                case HairStyle.Dreads:
                    for (int i = 0; i < 7; i++)
                    {
                        float fx = (i - 3) / 3f; // de -1 à 1
                        HairPart(img, Shape.Tapered(cx + fx * 0.95f * r, cy + 0.5f * r, 0.16f * r, cx + fx * 1.3f * r, cy - (1.2f - 0.3f * Math.Abs(fx)) * r, 0.11f * r), hair, sz * 0.3f, Line(0.07f, 0.22f), cut);
                    }
                    break;
            }
        }

        /// <summary>Cheveux devant la tête (calque avant) pour les coiffures de la saison.</summary>
        static void HairFrontExtra(Raster img, HeadDef h, float cx, float cy, float r, Rgba hair, Toon.Style style, Shape cut)
        {
            float sz = r * 2f;
            void Fringe(Shape s) => HairPart(img, s, hair, sz, style, cut);
            var dark = hair.Shade(0.6f).WithAlpha(0.7f);
            switch (h.Hair)
            {
                case HairStyle.Wavy:
                {
                    // Raie au milieu, deux vagues qui encadrent le visage.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.02f), Shape.Tapered(cx + 0.1f * r, cy + 1.0f * r, 0.3f * r, cx + 0.8f * r, cy + 0.52f * r, 0.14f * r), 0.12f * r);
                    s = Shape.Smooth(s, Shape.Tapered(cx - 0.1f * r, cy + 1.0f * r, 0.3f * r, cx - 0.8f * r, cy + 0.52f * r, 0.14f * r), 0.12f * r);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        s = Shape.Smooth(s, Shape.Circle(cx + sd * 0.99f * r, cy + 0.3f * r, 0.17f * r), 0.08f * r);
                        s = Shape.Smooth(s, Shape.Circle(cx + sd * 1.05f * r, cy - 0.02f * r, 0.15f * r), 0.06f * r);
                    }
                    Fringe(s);
                    break;
                }
                case HairStyle.Bob:
                {
                    // Carré : frange balayée, deux pans droits qui couvrent les oreilles jusqu'à la mâchoire.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.02f), Shape.Tapered(cx - 0.5f * r, cy + 1.0f * r, 0.3f * r, cx + 0.62f * r, cy + 0.6f * r, 0.16f * r), 0.12f * r);
                    for (int sd = -1; sd <= 1; sd += 2)
                        s = Shape.Smooth(s, Shape.Tapered(cx + sd * 0.99f * r, cy + 0.6f * r, 0.17f * r, cx + sd * 1.01f * r, cy - 0.54f * r, 0.15f * r), 0.08f * r);
                    Fringe(s);
                    break;
                }
                case HairStyle.Bangs:
                {
                    // Frange droite, coupée net au-dessus des sourcils.
                    var s = Temples(Shape.Union(HairCap(cx, cy, r, 0.02f), Shape.Box(cx, cy + 0.71f * r, 0.85f * r, 0.17f * r, 0.07f * r)), cx, cy, r, 0.0f);
                    Fringe(s);
                    for (int i = -3; i <= 3; i++)
                        img.FillClipped(s, Shape.Capsule(cx + i * 0.23f * r, cy + 0.57f * r, cx + i * 0.23f * r, cy + 0.76f * r, 0.012f * r), dark, 1f);
                    break;
                }
                case HairStyle.Buzz:
                {
                    // Tondu : une calotte rase, tout près du crâne, avec une ligne de front nette.
                    var skull = Shape.Circle(cx, cy + 0.04f * r, 1.0f * r);
                    var s = Shape.Subtract(Shape.Intersect(skull, Shape.HalfPlane(0, -1, -(cy + 0.48f * r))), Shape.Ellipse(cx, cy + 0.44f * r, 0.8f * r, 0.4f * r));
                    HairPart(img, s, hair, sz, new Toon.Style { Outline = 0.022f, Shade = 0.12f, Soft = 0.1f, Rim = 0f, Specular = false }, cut);
                    var rng = new GameRng(11);
                    for (int i = 0; i < 90; i++)
                    {
                        float px = cx + (rng.NextFloat() * 2f - 1f) * r, py = cy + (0.5f + rng.NextFloat() * 0.56f) * r;
                        img.FillClipped(s, Shape.Circle(px, py, 0.012f * r), hair.Light(1.6f).WithAlpha(0.4f), 1f);
                    }
                    break;
                }
                case HairStyle.SidePart:
                {
                    // Raie sur le côté : une grande mèche lisse balayée en travers du front.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.03f), Shape.Tapered(cx - 0.42f * r, cy + 1.02f * r, 0.3f * r, cx + 0.76f * r, cy + 0.64f * r, 0.17f * r), 0.14f * r);
                    s = Temples(s, cx, cy, r);
                    Fringe(s);
                    img.FillClipped(s, Shape.Capsule(cx - 0.54f * r, cy + 1.32f * r, cx - 0.62f * r, cy + 0.72f * r, 0.018f * r), dark, 1.5f);
                    break;
                }
                case HairStyle.Quiff:
                {
                    // Banane : un gros volume relevé au-dessus du front, côtés courts.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.02f), Shape.Ellipse(cx + 0.1f * r, cy + 1.26f * r, 0.64f * r, 0.36f * r, 12f), 0.14f * r);
                    s = Shape.Smooth(s, Shape.Circle(cx + 0.5f * r, cy + 1.12f * r, 0.3f * r), 0.1f * r);
                    s = Temples(s, cx, cy, r);
                    Fringe(s);
                    img.FillClipped(s, Shape.Arc(cx + 0.12f * r, cy + 0.98f * r, 0.5f * r, 35f, 135f, 0.03f * r), dark, 1.5f);
                    break;
                }
                case HairStyle.FlatTop:
                {
                    // Brosse : dessus bien plat, côtés courts.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.05f), Shape.Box(cx, cy + 1.1f * r, 0.8f * r, 0.3f * r, 0.07f * r), 0.06f * r);
                    s = Temples(s, cx, cy, r);
                    Fringe(s);
                    for (int i = -4; i <= 4; i++)
                        img.FillClipped(s, Shape.Capsule(cx + i * 0.17f * r, cy + 1.2f * r, cx + i * 0.17f * r, cy + 1.38f * r, 0.01f * r), dark, 1f);
                    break;
                }
                case HairStyle.Dreads:
                {
                    // Locks : des mèches épaisses sur le front et devant les oreilles.
                    var s = HairCap(cx, cy, r, 0.02f);
                    for (int i = 0; i < 5; i++)
                    {
                        float fx = (i - 2) / 2f;
                        s = Shape.Smooth(s, Shape.Tapered(cx + fx * 0.62f * r, cy + 0.98f * r, 0.17f * r, cx + fx * 0.8f * r, cy + 0.58f * r, 0.11f * r), 0.06f * r);
                    }
                    for (int sd = -1; sd <= 1; sd += 2)
                        s = Shape.Union(s, Shape.Tapered(cx + sd * 0.98f * r, cy + 0.62f * r, 0.14f * r, cx + sd * 1.08f * r, cy - 0.6f * r, 0.11f * r));
                    Fringe(s);
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int k = 0; k < 3; k++)
                            img.FillClipped(s, Shape.Box(cx + sd * (1.0f + k * 0.025f) * r, cy + (0.2f - k * 0.3f) * r, 0.2f * r, 0.014f * r), dark, 1f);
                    break;
                }
                case HairStyle.Emo:
                {
                    // Mèche sur l'œil : une longue frange en biais qui cache le sourcil et le haut de l'œil gauche.
                    var s = Shape.Smooth(HairCap(cx, cy, r, 0.02f), Shape.Tapered(cx + 0.55f * r, cy + 1.02f * r, 0.36f * r, cx - 0.6f * r, cy + 0.38f * r, 0.2f * r), 0.14f * r);
                    s = Shape.Smooth(s, Shape.Tapered(cx - 0.6f * r, cy + 0.38f * r, 0.2f * r, cx - 0.94f * r, cy - 0.2f * r, 0.08f * r), 0.08f * r);
                    s = Shape.Union(s, Shape.Tapered(cx + 0.98f * r, cy + 0.6f * r, 0.14f * r, cx + 1.0f * r, cy - 0.3f * r, 0.09f * r));
                    Fringe(s);
                    img.FillClipped(s, Shape.Capsule(cx + 0.5f * r, cy + 1.3f * r, cx - 0.55f * r, cy + 0.62f * r, 0.016f * r), dark, 1.5f);
                    break;
                }
            }
        }

        // ================================================================== Barbes, lunettes et chapeaux de la saison

        static void DrawAccessoryExtra(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba hair, Rgba? tint, Toon.Style acc)
        {
            float sz = r * 2f;
            float ex = 0.36f * r, ey = cy + 0.12f * r, my = cy - 0.43f * r;
            var beard = hair.Shade(0.85f);
            var face = FaceOutline(cx, cy, r, h.Shape);
            void Glint(Shape lens, float lx, float ly) =>
                img.FillClipped(lens, Shape.Capsule(lx - 0.13f * r, ly + 0.03f * r, lx - 0.03f * r, ly + 0.14f * r, 0.032f * r), Rgba.White.WithAlpha(0.65f), 1f);
            switch (which)
            {
                // ---------------------------------------------------------- Barbes (couleur des cheveux)
                // ---------------------------------------------------------- Lunettes
                case Accessory.Monocle:
                {
                    var lens = Shape.Circle(cx + ex, ey, 0.28f * r);
                    for (int i = 0; i < 9; i++)
                        img.Fill(Shape.Circle(cx + ex + (0.3f + i * 0.04f) * r, ey - (0.18f + i * i * 0.014f) * r, 0.024f * r), Gold.Shade(0.85f));
                    img.Fill(lens, Rgba.FromHex("#CFE8FF").WithAlpha(0.25f));
                    img.Fill(Shape.Subtract(lens.Grow(0.085f * r), lens), Ink);
                    img.Fill(Shape.Subtract(lens.Grow(0.065f * r), lens.Grow(0.014f * r)), Gold);
                    Glint(lens, cx + ex, ey);
                    break;
                }
                case Accessory.EyePatch:
                    img.Fill(Shape.Capsule(cx - 0.95f * r, cy + 0.5f * r, cx + 0.92f * r, cy + 0.05f * r, 0.035f * r), Ink);
                    Toon.Part(img, Shape.Ellipse(cx + ex, ey - 0.01f * r, 0.27f * r, 0.23f * r), Ink.Light(1.2f), sz * 0.3f, acc);
                    break;
                case Accessory.SkiGoggles:
                {
                    var strap = Shape.Intersect(Shape.Circle(cx, cy + 0.04f * r, 1.03f * r), Shape.Box(cx, ey, 1.2f * r, 0.13f * r));
                    Toon.Part(img, strap, Ink.Light(1.5f), sz, acc);
                    Toon.Part(img, Shape.Box(cx, ey, 0.75f * r, 0.31f * r, 0.23f * r), Rgba.FromHex("#FFFDF7"), sz, acc);
                    var lens = Shape.Box(cx, ey, 0.66f * r, 0.22f * r, 0.17f * r);
                    img.Fill(lens.Grow(0.02f * r), Ink);
                    img.Fill(lens, Paint.Linear(Rgba.FromHex("#FFB703"), cx - 0.6f * r, ey + 0.2f * r, Rgba.FromHex("#F72585"), cx + 0.6f * r, ey - 0.2f * r));
                    img.FillClipped(lens, Shape.Capsule(cx - 0.5f * r, ey + 0.02f * r, cx - 0.2f * r, ey + 0.15f * r, 0.04f * r), Rgba.White.WithAlpha(0.6f), 1f);
                    img.FillClipped(lens, Shape.Capsule(cx - 0.1f * r, ey + 0.1f * r, cx - 0.02f * r, ey + 0.15f * r, 0.03f * r), Rgba.White.WithAlpha(0.5f), 1f);
                    break;
                }
                case Accessory.Visor:
                {
                    // Visière : une barre sombre et une bande de lumière.
                    Toon.Part(img, Shape.Box(cx, ey, 0.84f * r, 0.31f * r, 0.2f * r), Rgba.FromHex("#34364F"), sz, acc);
                    var light = Rgba.FromHex("#22E3FF");
                    var strip = Shape.Box(cx, ey, 0.66f * r, 0.07f * r, 0.07f * r);
                    var glow = new Raster(img.Width, img.Height);
                    glow.Fill(strip.Grow(0.05f * r), light.WithAlpha(0.7f));
                    glow.Blur((int)(0.05f * r) + 1, 2);
                    img.Composite(glow);
                    img.Fill(strip, Paint.Linear(Rgba.White, 0, ey + 0.07f * r, light, 0, ey - 0.07f * r));
                    break;
                }

            }
        }
    }
}
