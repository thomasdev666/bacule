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

        /// <summary>Nez de clown : une boule rouge brillante, posée devant les yeux (calque des objets).</summary>
        static void DrawRedNose(Raster img, float cx, float cy, float r)
        {
            float x = cx + 0.02f * r, y = cy - 0.12f * r, k = 0.19f * r;
            var ball = Shape.Circle(x, y, k);
            Toon.Part(img, ball, Rgba.FromHex("#E63946"), k * 2f, new Toon.Style { Outline = 0.09f, Shade = 0.16f, Soft = 0.18f, Rim = 0.05f, RimOpacity = 0.5f, Specular = false });
            img.FillClipped(ball, Shape.Ellipse(x - 0.4f * k, y + 0.42f * k, 0.27f * k, 0.18f * k, 35f), Rgba.White.WithAlpha(0.85f), 0.08f * k + 1f);
            img.FillClipped(ball, Shape.Circle(x - 0.02f * k, y + 0.62f * k, 0.07f * k), Rgba.White.WithAlpha(0.6f), 1f);
        }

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
                    img.Fill(Shape.Circle(cx + 0.56f * r, cy - 0.46f * r, 0.056f * r), Rgba.FromHex("#4A2C1A"));
                    img.Fill(Shape.Circle(cx + 0.543f * r, cy - 0.442f * r, 0.017f * r), Rgba.FromHex("#A9775A"));
                    break;
                case Accessory.Bandage:
                {
                    // Pansement bleu (il tranche sur toutes les peaux), compresse blanche : sur la joue, entre l'œil et la bouche.
                    const float rot = 58f;
                    float bx = cx - 0.655f * r, by = cy - 0.36f * r;
                    double ar = rot * Math.PI / 180;
                    float ux = (float)Math.Cos(ar), uy = (float)Math.Sin(ar);
                    var strip = Shape.Box(bx, by, 0.185f * r, 0.088f * r, 0.075f * r, rot);
                    img.Fill(strip.Grow(0.036f * r), Ink);
                    img.Fill(strip, Paint.Linear(Rgba.FromHex("#6FD3FF"), bx - 0.1f * r, by + 0.12f * r, Rgba.FromHex("#2F9BE8"), bx + 0.1f * r, by - 0.12f * r));
                    var pad = Shape.Box(bx, by, 0.078f * r, 0.1f * r, 0.012f * r, rot);
                    img.FillClipped(strip, pad.Grow(0.016f * r), Rgba.FromHex("#1E6FB8"), 1f);
                    img.FillClipped(strip, pad, Rgba.FromHex("#FFFDF5"), 1f);
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = -1; k <= 1; k += 2)
                        {
                            float u = s * 0.128f * r, v = k * 0.034f * r;
                            img.FillClipped(strip, Shape.Circle(bx + u * ux - v * uy, by + u * uy + v * ux, 0.015f * r), Rgba.FromHex("#1E6FB8"), 1f);
                        }
                    break;
                }
                case Accessory.StarPaint:
                    Toon.Part(img, StarShape(cx + 0.68f * r, cy - 0.29f * r, 0.17f * r, 0.085f * r, 10f).Grow(0.01f * r), Gold, sz * 0.25f, acc);
                    break;
                case Accessory.Lightning: DrawLightningMark(img, cx, cy, r); break;
                case Accessory.RainbowPaint: case Accessory.FlowerPaint: case Accessory.Kiss: case Accessory.TigerStripes: case Accessory.FlagPaint:
                    DrawWardrobeMark(img, face, cx, cy, r, mark); break;
                case Accessory.StarFreckles: DrawStarFreckles(img, cx, cy, r); break;
                case Accessory.HeartPaint:
                    Toon.Part(img, Heart(cx - 0.69f * r, cy - 0.27f * r, 0.145f * r), Accent, sz * 0.25f, acc);
                    break;
                case Accessory.WarPaint:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        img.FillClipped(face, Shape.Capsule(cx + s * 0.53f * r, cy - 0.2f * r, cx + s * 0.82f * r, cy - 0.15f * r, 0.045f * r), Accent, 1.5f);
                        img.FillClipped(face, Shape.Capsule(cx + s * 0.56f * r, cy - 0.34f * r, cx + s * 0.8f * r, cy - 0.29f * r, 0.045f * r), Blue, 1.5f);
                    }
                    break;
                case Accessory.Scar:
                {
                    var c = skin.Shadow(0.5f);
                    float ax = cx + 0.6f * r, ay = cy - 0.13f * r, bx = cx + 0.76f * r, by = cy - 0.45f * r;
                    // Peau plus claire autour de la cicatrice, puis les points de suture.
                    img.Fill(Shape.Capsule(ax, ay, bx, by, 0.045f * r), skin.Light(1.2f).WithAlpha(0.6f), 0.02f * r + 1f);
                    img.Fill(Shape.Capsule(ax, ay, bx, by, 0.024f * r), c);
                    for (int i = 0; i < 3; i++)
                    {
                        float t = 0.2f + i * 0.3f, px = ax + (bx - ax) * t, py = ay + (by - ay) * t;
                        img.Fill(Shape.Capsule(px - 0.075f * r, py - 0.037f * r, px + 0.075f * r, py + 0.037f * r, 0.018f * r), c);
                    }
                    break;
                }
                case Accessory.RedNose:
                    // Dessiné dans le calque des objets (DrawRedNose) : devant les yeux.
                    break;
                case Accessory.Glitter:
                    // Paillettes : chaque éclat a un fin liseré foncé et un cœur blanc, pour ressortir sur toutes les peaux.
                    foreach (var (gx, gy, gs, col) in new[] { (-0.64f, -0.21f, 0.115f, 0), (-0.45f, -0.34f, 0.075f, 1), (-0.8f, -0.36f, 0.065f, 2), (0.64f, -0.21f, 0.115f, 1), (0.45f, -0.34f, 0.075f, 2), (0.8f, -0.36f, 0.065f, 0) })
                    {
                        var c = col == 0 ? Gold : col == 1 ? Pink : Rgba.White;
                        var sp = Sparkle(cx + gx * r, cy + gy * r, gs * r);
                        img.Fill(sp.Grow(0.014f * r), (col == 2 ? Pink : c).Shade(0.6f).WithAlpha(0.75f));
                        img.Fill(sp, c);
                        img.Fill(Shape.Circle(cx + gx * r, cy + gy * r, gs * 0.2f * r), Rgba.White.WithAlpha(0.9f));
                    }
                    break;
                case Accessory.Whiskers:
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int k = -1; k <= 1; k++)
                            img.Fill(Shape.Capsule(cx + sd * 0.42f * r, cy - 0.2f * r + k * 0.06f * r, cx + sd * 0.9f * r, cy - 0.16f * r + k * 0.14f * r, 0.012f * r), Ink.WithAlpha(0.8f));
                    img.Fill(Shape.Ellipse(cx + 0.03f * r, cy - 0.11f * r, 0.085f * r, 0.06f * r), Pink);
                    break;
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
                    // Verre cerclé d'or et vraie chaînette : elle part de l'anneau, retombe sur la joue et remonte vers l'oreille.
                    float lx = cx + ex + 0.01f * r, ring = 0.36f * r;
                    var lens = Shape.Circle(lx, ey, 0.3f * r);
                    UnderHair(img, h, back =>
                    {
                        float ax = lx + ring * 0.62f, ay = ey - ring * 0.82f, bx = cx + 0.8f * r, by = cy - 0.66f * r, ex2 = cx + 0.92f * r, ey2 = cy - 0.1f * r;
                        var cord = Ribbon(ax, ay, bx, by, ex2, ey2, 0.02f * r);
                        const int links = 9;
                        var beads = new Shape[links + 1];
                        for (int i = 0; i <= links; i++)
                        {
                            float t = i / (float)links, u = 1f - t;
                            beads[i] = Shape.Circle(u * u * ax + 2f * u * t * bx + t * t * ex2, u * u * ay + 2f * u * t * by + t * t * ey2, (i == links ? 0.05f : 0.036f) * r);
                        }
                        var chain = Shape.Union(cord, Shape.Union(beads));
                        back.Fill(chain.Grow(0.022f * r), Ink);
                        back.Fill(cord, Gold.Shade(0.72f));
                        for (int i = 0; i <= links; i++)
                        {
                            back.Fill(beads[i], Gold);
                            back.FillClipped(beads[i], beads[i].Move(-0.012f * r, 0.012f * r).Not(), Gold.Shade(0.72f), 1f);
                        }
                    });
                    img.Fill(lens, Rgba.FromHex("#CFE8FF").WithAlpha(0.25f));
                    img.Fill(Shape.Subtract(lens.Grow(0.085f * r), lens.Grow(-0.012f * r)), Ink);
                    var rim = Shape.Subtract(lens.Grow(0.065f * r), lens.Grow(0.006f * r));
                    img.Fill(rim, Paint.Linear(Gold.Light(1.2f), 0, ey + ring, Gold.Shade(0.76f), 0, ey - ring));
                    img.FillClipped(rim, Shape.Arc(lx, ey, 0.342f * r, 100f, 170f, 0.02f * r), Rgba.White.WithAlpha(0.7f), 1f);
                    Glint(lens, lx, ey);
                    break;
                }
                case Accessory.EyePatch:
                {
                    // Cache-œil : un ruban de cuir qui suit l'arrondi du crâne d'un bord à l'autre, sous les mèches, et un écusson
                    // bombé, assez grand pour couvrir l'œil le plus écarquillé.
                    var leather = Rgba.FromHex("#3A3348");
                    var edge = face.Grow(0.03f * r);
                    UnderHair(img, h, back =>
                    {
                        float ax = cx + 1.05f * r, ay = cy + 0.24f * r, bx = cx + 0.05f * r, by = cy + 0.86f * r, dx = cx - 1.0f * r, dy = cy + 0.5f * r;
                        var strap = Ribbon(ax, ay, bx, by, dx, dy, 0.045f * r);
                        back.FillClipped(edge, strap.Grow(0.022f * r), Ink, 1f);
                        back.FillClipped(edge, strap, leather.Light(1.35f), 1f);
                        back.FillClipped(Shape.Intersect(strap, edge), Ribbon(ax, ay + 0.018f * r, bx, by + 0.018f * r, dx, dy + 0.018f * r, 0.01f * r), Rgba.White.WithAlpha(0.3f), 1f);
                    });
                    float px = cx + ex + 0.035f * r;
                    var patch = Shape.Smooth(Shape.Box(px, ey + 0.14f * r, 0.37f * r, 0.2f * r, 0.13f * r), Shape.Oval(px, ey - 0.06f * r, 0.31f * r, 0.3f * r), 0.08f * r);
                    img.Fill(patch.Grow(0.05f * r), Ink);
                    img.Fill(patch, Paint.Radial(leather.Light(1.75f), px - 0.1f * r, ey + 0.12f * r, leather, 0.42f * r));
                    // Couture tout autour, puis un reflet.
                    img.FillClipped(patch, Shape.Subtract(patch.Grow(-0.04f * r), patch.Grow(-0.062f * r)), leather.Light(2.2f).WithAlpha(0.55f), 1f);
                    img.FillClipped(patch.Grow(-0.08f * r), Shape.Ellipse(px - 0.11f * r, ey + 0.17f * r, 0.09f * r, 0.045f * r, 25f), Rgba.White.WithAlpha(0.4f), 0.03f * r);
                    break;
                }
                case Accessory.SkiGoggles:
                {
                    // Sangle élastique : elle part des charnières, monte vers l'arrière et fait le tour de la tête (sous les mèches).
                    var elastic = Rgba.FromHex("#4A4E78");
                    var around = face.Grow(0.075f * r);
                    UnderHair(img, h, back =>
                    {
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            float ax = cx + sd * 0.6f * r, ay = ey + 0.02f * r, bx = cx + sd * 0.92f * r, by = ey + 0.04f * r, dx = cx + sd * 1.2f * r, dy = ey + 0.16f * r;
                            var band = Shape.Intersect(Ribbon(ax, ay, bx, by, dx, dy, 0.125f * r), around);
                            back.Fill(band.Grow(0.035f * r), Ink);
                            back.Fill(band, Paint.Linear(elastic.Light(1.3f), 0, ey + 0.2f * r, elastic.Shade(0.75f), 0, ey - 0.1f * r));
                            for (int k = -1; k <= 1; k += 2)
                                back.FillClipped(band, Ribbon(ax, ay + k * 0.07f * r, bx, by + k * 0.07f * r, dx, dy + k * 0.07f * r, 0.012f * r), Rgba.FromHex("#FFB703"), 1f);
                        }
                    });
                    var shell = Shape.Subtract(Shape.Box(cx, ey - 0.01f * r, 0.78f * r, 0.385f * r, 0.25f * r), Shape.Circle(cx, ey - 0.53f * r, 0.17f * r));
                    Toon.Part(img, shell, Rgba.FromHex("#FFFDF7"), r, acc);
                    var lens = Shape.Subtract(Shape.Box(cx, ey + 0.01f * r, 0.685f * r, 0.265f * r, 0.19f * r), Shape.Circle(cx, ey - 0.46f * r, 0.23f * r));
                    img.Fill(lens.Grow(0.025f * r), Ink);
                    img.Fill(lens, Paint.Linear(Rgba.FromHex("#FFC21A"), cx - 0.6f * r, ey + 0.25f * r, Rgba.FromHex("#F01E86"), cx + 0.6f * r, ey - 0.25f * r));
                    img.FillClipped(lens, lens.Move(0.02f * r, 0.05f * r).Not(), Rgba.FromHex("#8A0F5E").WithAlpha(0.45f), 0.05f * r);
                    img.FillClipped(lens, Shape.Capsule(cx - 0.5f * r, ey + 0.0f * r, cx - 0.26f * r, ey + 0.18f * r, 0.05f * r), Rgba.White.WithAlpha(0.65f), 1f);
                    img.FillClipped(lens, Shape.Capsule(cx - 0.3f * r, ey - 0.02f * r, cx - 0.1f * r, ey + 0.15f * r, 0.022f * r), Rgba.White.WithAlpha(0.5f), 1f);
                    break;
                }
                case Accessory.Visor:
                {
                    // Visière : une coque sombre galbée (bouts affinés, encoche pour le nez), deux branches de métal, une bande de lumière.
                    var light = Rgba.FromHex("#22E3FF");
                    Arms(img, h, cx, cy, ey, r, Rgba.FromHex("#6E7396"), 0.8f, 0.06f, 0.075f);
                    var shell = Shape.Intersect(Shape.Box(cx, ey, 0.86f * r, 0.4f * r, 0.16f * r), Shape.Oval(cx, ey, 1.12f * r, 0.42f * r));
                    shell = Shape.Subtract(shell, Shape.Circle(cx, ey - 0.5f * r, 0.18f * r));
                    img.Fill(shell.Grow(0.045f * r), Ink);
                    img.Fill(shell, Paint.Linear(Rgba.FromHex("#8B90B8"), 0, ey + 0.4f * r, Rgba.FromHex("#3B3E5E"), 0, ey - 0.38f * r));
                    var glass = Shape.Subtract(shell.Grow(-0.075f * r), Shape.Circle(cx, ey - 0.5f * r, 0.27f * r));
                    img.Fill(glass.Grow(0.018f * r), Ink);
                    img.Fill(glass, Paint.Linear(Rgba.FromHex("#3A3F78"), 0, ey + 0.3f * r, Rgba.FromHex("#0E0F26"), 0, ey - 0.2f * r));
                    var strip = Ribbon(cx - 0.6f * r, ey - 0.005f * r, cx, ey + 0.03f * r, cx + 0.6f * r, ey - 0.005f * r, 0.05f * r);
                    var glow = new Raster(img.Width, img.Height);
                    glow.FillClipped(glass, strip.Grow(0.06f * r), light.WithAlpha(0.75f), 0.12f * r);
                    img.Composite(glow);
                    img.Fill(strip, Paint.Linear(Rgba.White, 0, ey + 0.07f * r, light, 0, ey - 0.05f * r));
                    // Reflet en biais sur le verre et liseré clair sur l'arête du haut.
                    img.FillClipped(glass, Shape.Capsule(cx - 0.56f * r, ey + 0.12f * r, cx - 0.36f * r, ey + 0.3f * r, 0.045f * r), Rgba.White.WithAlpha(0.35f), 1f);
                    img.FillClipped(shell, Shape.Subtract(shell.Grow(-0.018f * r), shell.Grow(-0.018f * r).Move(0, -0.03f * r)), Rgba.White.WithAlpha(0.55f), 1f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        img.Fill(Shape.Ellipse(cx + sd * 0.805f * r, ey + 0.0f * r, 0.018f * r, 0.06f * r), light);
                    break;
                }

            }
        }
    }
}
