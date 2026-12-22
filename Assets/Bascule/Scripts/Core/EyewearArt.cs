using System;

namespace Bascule.Core
{
    /// <summary>
    /// Lunettes de Mon Basile : une vraie monture (cerclage, pont, branches jusqu'aux oreilles), des verres teintés ou
    /// transparents avec leurs reflets. L'intérieur d'un verre clair reste transparent : les yeux sont sur un autre calque.
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>Verre teinté ou transparent, avec ses deux reflets en biais et un reflet doux en bas.</summary>
        static void Glass(Raster img, Shape lens, float lx, float ly, float r, Paint tint, float glint)
        {
            img.Fill(lens, tint);
            img.FillClipped(lens, lens.Move(0.05f * r, 0.1f * r).Not(), Rgba.White.WithAlpha(glint * 0.22f), 0.05f * r);
            img.FillClipped(lens, Shape.Capsule(lx - 0.17f * r, ly + 0.01f * r, lx - 0.05f * r, ly + 0.16f * r, 0.032f * r), Rgba.White.WithAlpha(glint), 1f);
            img.FillClipped(lens, Shape.Capsule(lx - 0.07f * r, ly - 0.02f * r, lx + 0.0f * r, ly + 0.07f * r, 0.015f * r), Rgba.White.WithAlpha(glint * 0.7f), 1f);
        }

        /// <summary>Couche « derrière » : branches et sangles. Elles s'arrêtent au bord du visage (elles passent derrière la
        /// tête) et se glissent sous les mèches de devant.</summary>
        static void UnderHair(Raster img, HeadDef h, Action<Raster> draw)
        {
            var part = new Raster(img.Width, img.Height);
            draw(part);
            if (h.Hair != HairStyle.None && h.Hair != HairStyle.Mohawk)
            {
                var hair = Front(h, img.Width, 1);
                for (int i = 0; i < part.Pixels.Length; i++)
                    if (part.Pixels[i].a > 0 && hair.Pixels[i].a > 0)
                        part.Pixels[i].a = (byte)(part.Pixels[i].a * (255 - hair.Pixels[i].a) / 255);
            }
            img.Composite(part);
        }

        /// <summary>Ruban d'épaisseur constante qui suit une courbe (point de départ, point qui attire, point d'arrivée).</summary>
        static Shape Ribbon(float ax, float ay, float bx, float by, float cx, float cy, float half, int steps = 14)
        {
            Shape s = null;
            float px = ax, py = ay;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                float x = u * u * ax + 2f * u * t * bx + t * t * cx, y = u * u * ay + 2f * u * t * by + t * t * cy;
                var seg = Shape.Capsule(px, py, x, y, half);
                s = s == null ? seg : Shape.Union(s, seg);
                px = x; py = y;
            }
            return s;
        }

        /// <summary>Une branche, de la charnière (outer) à l'oreille : contour, couleur, filet clair sur l'arête du haut.</summary>
        static void Arms(Raster img, HeadDef h, float cx, float cy, float ey, float r, Rgba frame, float outer, float armY, float half)
        {
            var face = FaceOutline(cx, cy, r, h.Shape).Grow(0.03f * r);
            float o = 0.02f * r;
            UnderHair(img, h, back =>
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float ax = cx + sd * (outer - 0.06f) * r, ay = ey + armY * r, bx = cx + sd * 1.12f * r, by = ey + (armY + 0.07f) * r;
                    var arm = Shape.Capsule(ax, ay, bx, by, half * r);
                    back.FillClipped(face, arm.Grow(o), Ink, 1f);
                    back.FillClipped(face, arm, frame.Shade(0.86f), 1f);
                    back.FillClipped(face, Shape.Capsule(ax, ay + half * 0.45f * r, bx, by + half * 0.45f * r, half * 0.3f * r), Rgba.White.WithAlpha(0.28f), 1f);
                }
            });
        }

        /// <summary>
        /// Une paire de lunettes : branches, pont, puis pour chaque œil le cerclage (contour, couleur, filet) et le verre.
        /// lensOf(côté) donne la forme du verre ; outer = bord extérieur de la monture, en rayons depuis le milieu.
        /// Les yeux sont sur un autre calque : un verre opaque, sa monture comprise, doit couvrir l'œil le plus grand
        /// (0,33 r de large et 0,40 r de haut de part et d'autre : yeux « Big », surpris). Contrôle : RevueDessins, « couverture ».
        /// </summary>
        static void Frames(Raster img, HeadDef h, float cx, float cy, float ey, float r, Func<int, Shape> lensOf, Rgba frame, float thick, Func<int, Paint> glass,
            float glint, float outer, bool doubleBridge = false, float armY = 0.07f, float lensX = 0.36f, float arm = 0f, float bridgeY = -0.02f)
        {
            float o = 0.02f * r, t = thick * r;
            Shape left = lensOf(-1), right = lensOf(1);
            var both = Shape.Union(left.Grow(t * 0.5f), right.Grow(t * 0.5f));
            var metal = Paint.Linear(frame.Light(1.25f), 0, ey + 0.34f * r, frame.Shade(0.78f), 0, ey - 0.34f * r);
            // Branches, de la monture jusqu'à l'oreille.
            Arms(img, h, cx, cy, ey, r, frame, outer, armY, Math.Max(arm, Math.Max(0.024f, thick * 0.5f)));
            // Pont sur le nez (double sur les lunettes d'aviateur).
            var bridge = Shape.Arc(cx, ey + bridgeY * r, 0.115f * r, 35f, 145f, Math.Max(0.04f * r, t * 0.85f));
            if (doubleBridge) bridge = Shape.Union(bridge, Shape.Box(cx, ey + 0.2f * r, 0.14f * r, 0.02f * r, 0.015f * r));
            bridge = Shape.Subtract(bridge, both);
            img.Fill(bridge.Grow(o), Ink);
            img.Fill(bridge, metal);
            // Cerclages : les deux contours d'abord, pour que de grands verres qui se touchent partagent la même monture.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var lens = sd < 0 ? left : right;
                img.Fill(Shape.Subtract(lens.Grow(t + o), lens.Grow(-o * 0.7f)), Ink);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var lens = sd < 0 ? left : right;
                img.Fill(Shape.Subtract(lens.Grow(t), lens), metal);
                // Filet clair sur le haut du cerclage.
                img.FillClipped(Shape.Subtract(lens.Grow(t), lens), Shape.Subtract(lens.Grow(t * 0.78f), lens.Grow(t * 0.42f)).Move(-0.012f * r, 0.014f * r), Rgba.White.WithAlpha(0.3f), 1f);
            }
            for (int sd = -1; sd <= 1; sd += 2)
                Glass(img, sd < 0 ? left : right, cx + sd * lensX * r, ey, r, glass(sd), glint);
        }

        /// <summary>
        /// Verre opaque : fond plein (l'œil disparaît), liseré sombre contre la monture, large reflet en biais et croissant de
        /// lumière en bas. Plus grand que les verres clairs : il faut cacher les yeux écarquillés.
        /// </summary>
        static void DarkGlass(Raster img, Shape lens, float lx, float ly, float r, Rgba top, Rgba bottom, float glint = 0.6f)
        {
            float o = 0.02f * r;
            img.Fill(lens.Grow(o * 0.5f), Ink);
            img.Fill(lens, Paint.Linear(top, 0, ly + 0.3f * r, bottom, 0, ly - 0.3f * r));
            img.FillClipped(lens, lens.Grow(-0.035f * r).Move(0f, -0.02f * r).Not(), bottom.Shade(0.55f).WithAlpha(0.55f), 0.05f * r);
            img.FillClipped(lens, Shape.Subtract(lens.Grow(-0.035f * r), lens.Grow(-0.035f * r).Move(-0.03f * r, 0.06f * r)), Rgba.White.WithAlpha(0.22f), 0.03f * r);
            img.FillClipped(lens, Shape.Capsule(lx - 0.18f * r, ly + 0.02f * r, lx - 0.04f * r, ly + 0.19f * r, 0.04f * r), Rgba.White.WithAlpha(glint), 1f);
            img.FillClipped(lens, Shape.Capsule(lx - 0.06f * r, ly + 0.0f * r, lx + 0.03f * r, ly + 0.11f * r, 0.017f * r), Rgba.White.WithAlpha(glint * 0.7f), 1f);
        }

        /// <summary>Dessine une paire de lunettes de la garde-robe. Renvoie faux si l'ancien code doit s'en charger.</summary>
        static bool DrawEyewear(Raster img, HeadDef h, Accessory which, float cx, float cy, float r)
        {
            float ex = 0.36f * r, ey = cy + 0.12f * r;
            float LX(int sd) => cx + sd * ex;
            // Grands verres opaques : un peu plus écartés, ils se rejoignent juste au-dessus du nez.
            const float wideX = 0.395f;
            float WX(int sd) => cx + sd * wideX * r;
            Shape Side(int sd, Shape lens, float gap) => Shape.Intersect(lens, Shape.HalfPlane(-sd, 0, -sd * cx - gap * r));
            Paint clear = Rgba.FromHex("#CFE8FF").WithAlpha(0.2f);
            switch (which)
            {
                // Passe de saison (PassEyewearArt.cs).
                case Accessory.NeonShades: DrawNeonShades(img, h, cx, cy, ey, r); return true;
                case Accessory.HeroMask: DrawHeroMask(img, h, cx, cy, ey, r); return true;
                case Accessory.Pixel: DrawPixelGlasses(img, h, cx, cy, ey, r); return true;
                case Accessory.Glasses:
                    // Rondes et fines, monture sombre.
                    Frames(img, h, cx, cy, ey, r, sd => Shape.Circle(LX(sd), ey, 0.275f * r), Rgba.FromHex("#3B3550"), 0.036f, sd => clear, 0.6f, 0.68f);
                    return true;
                case Accessory.RoundGlasses:
                    // Grandes rondes dorées.
                    Frames(img, h, cx, cy, ey, r, sd => Shape.Circle(LX(sd), ey, 0.29f * r), Gold, 0.04f, sd => clear, 0.6f, 0.7f);
                    return true;
                case Accessory.SquareGlasses:
                    // Monture épaisse et carrée.
                    Frames(img, h, cx, cy, ey, r, sd => Shape.Box(LX(sd), ey, 0.28f * r, 0.235f * r, 0.08f * r), Rgba.FromHex("#2B3A67"), 0.06f, sd => clear, 0.6f, 0.72f);
                    return true;
                case Accessory.CatEyeGlasses:
                {
                    // Papillon : le coin extérieur remonte en pointe, un strass sur chaque pointe.
                    var frame = Rgba.FromHex("#C2185B");
                    Shape Lens(int sd) => Shape.Smooth(Shape.Oval(LX(sd), ey - 0.01f * r, 0.275f * r, 0.21f * r),
                        Shape.Tapered(LX(sd) + sd * 0.12f * r, ey + 0.1f * r, 0.1f * r, LX(sd) + sd * 0.33f * r, ey + 0.25f * r, 0.03f * r), 0.07f * r);
                    Frames(img, h, cx, cy, ey, r, Lens, frame, 0.05f, sd => clear, 0.6f, 0.72f, false, 0.14f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        img.Fill(Shape.Circle(LX(sd) + sd * 0.35f * r, ey + 0.27f * r, 0.03f * r), Rgba.White);
                        img.Fill(Shape.Circle(LX(sd) + sd * 0.35f * r, ey + 0.27f * r, 0.016f * r), Gold.Light(1.2f));
                    }
                    return true;
                }
                case Accessory.Sunglasses:
                {
                    // Lunettes de soleil : grosse monture noire, haut presque droit, bas arrondi, un rivet argenté à chaque charnière.
                    Shape Lens(int sd) => Shape.Smooth(Shape.Box(WX(sd), ey + 0.14f * r, 0.325f * r, 0.18f * r, 0.09f * r), Shape.Oval(WX(sd) - sd * 0.02f * r, ey - 0.06f * r, 0.3f * r, 0.31f * r), 0.06f * r);
                    var frame = Rgba.FromHex("#2A2A42");
                    Frames(img, h, cx, cy, ey, r, Lens, frame, 0.055f, sd => frame, 0f, 0.76f, false, 0.14f, wideX, 0.045f, 0.1f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        DarkGlass(img, Lens(sd), WX(sd), ey, r, Rgba.FromHex("#6A6FA8"), Rgba.FromHex("#14152E"));
                        img.Fill(Shape.Ellipse(WX(sd) + sd * 0.352f * r, ey + 0.2f * r, 0.02f * r, 0.03f * r), Rgba.FromHex("#E6EAF5"));
                    }
                    return true;
                }
                case Accessory.Aviators:
                {
                    // Aviateur : verres en goutte qui tombent vers les joues, fine monture dorée, double pont.
                    Shape Lens(int sd) => Side(sd, Shape.Smooth(Shape.Box(WX(sd), ey + 0.15f * r, 0.365f * r, 0.245f * r, 0.21f * r), Shape.Oval(WX(sd) - sd * 0.015f * r, ey - 0.12f * r, 0.305f * r, 0.275f * r), 0.22f * r), 0.03f);
                    Frames(img, h, cx, cy, ey, r, Lens, Gold, 0.034f, sd => Gold, 0f, 0.76f, true, 0.15f, wideX, 0.03f, 0.0f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        DarkGlass(img, Lens(sd), WX(sd), ey, r, Rgba.FromHex("#2F7D5B"), Rgba.FromHex("#C9A24C"));
                    return true;
                }
                case Accessory.HeartGlasses:
                {
                    // Cœurs : deux gros cœurs dodus qui partagent leur monture au-dessus du nez.
                    Shape Lens(int sd)
                    {
                        float x = WX(sd) - sd * 0.02f * r, y = ey;
                        var lobes = Shape.Smooth(Shape.Circle(x - 0.165f * r, y + 0.2f * r, 0.225f * r), Shape.Circle(x + 0.165f * r, y + 0.2f * r, 0.225f * r), 0.05f * r);
                        var belly = Shape.Oval(x, y - 0.03f * r, 0.35f * r, 0.3f * r);
                        var tip = Shape.Poly(x - 0.24f * r, y - 0.18f * r, x + 0.24f * r, y - 0.18f * r, x + 0.02f * r, y - 0.44f * r, x - 0.02f * r, y - 0.44f * r).Grow(0.04f * r);
                        return Side(sd, Shape.Smooth(Shape.Smooth(lobes, belly, 0.2f * r), tip, 0.1f * r), 0.028f);
                    }
                    var frame = Rgba.FromHex("#E63946");
                    Frames(img, h, cx, cy, ey, r, Lens, frame, 0.055f, sd => frame, 0f, 0.78f, false, 0.14f, wideX, 0.036f, 0.04f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        DarkGlass(img, Lens(sd), WX(sd), ey + 0.06f * r, r, Rgba.FromHex("#FF8DBB"), Rgba.FromHex("#D11C55"), 0.75f);
                    return true;
                }
                case Accessory.StarGlasses:
                {
                    // Superstar : deux grosses étoiles rondes, monture rose, verres violet nuit, une étincelle dorée au coin.
                    Shape Lens(int sd) => Side(sd, StarShape(WX(sd) + sd * 0.03f * r, ey - 0.01f * r, 0.5f * r, 0.275f * r, -sd * 4f).Grow(0.055f * r), 0.028f);
                    var frame = Rgba.FromHex("#FF4FA3");
                    Frames(img, h, cx, cy, ey, r, Lens, frame, 0.058f, sd => frame, 0f, 0.86f, false, 0.14f, wideX, 0.036f, 0.04f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        DarkGlass(img, Lens(sd), WX(sd), ey, r, Rgba.FromHex("#A65BE8"), Rgba.FromHex("#2B0752"), 0.75f);
                    var spark = Sparkle(cx + 0.72f * r, ey + 0.42f * r, 0.13f * r);
                    img.Fill(spark.Grow(0.018f * r), Ink);
                    img.Fill(spark, Rgba.FromHex("#FFD60A"));
                    return true;
                }
                case Accessory.Glasses3D:
                {
                    // Lunettes en carton : une seule pièce blanche, un verre rouge et un verre bleu.
                    var paper = Rgba.FromHex("#F3EEE2");
                    Arms(img, h, cx, cy, ey, r, paper, 0.76f, 0.13f, 0.05f);
                    var card = Shape.Box(cx, ey, 0.77f * r, 0.375f * r, 0.08f * r);
                    card = Shape.Subtract(card, Shape.Circle(cx, ey - 0.42f * r, 0.15f * r));
                    img.Fill(card.Grow(0.022f * r), Ink);
                    img.Fill(card, Paint.Linear(Rgba.White, 0, ey + 0.36f * r, Rgba.FromHex("#DDD5C3"), 0, ey - 0.38f * r));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var lens = Shape.Box(cx + sd * 0.39f * r, ey + 0.01f * r, 0.285f * r, 0.245f * r, 0.06f * r);
                        // Pli du carton autour du verre.
                        img.Fill(Shape.Subtract(lens.Grow(0.05f * r), lens), Rgba.FromHex("#B9AF9A").WithAlpha(0.45f));
                        var col = sd < 0 ? Rgba.FromHex("#E63946") : Rgba.FromHex("#22B8E8");
                        DarkGlass(img, lens, cx + sd * 0.39f * r, ey, r, col.Light(1.2f), col.Shade(0.72f));
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
