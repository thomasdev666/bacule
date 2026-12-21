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

        /// <summary>
        /// Une paire de lunettes : branches, pont, puis pour chaque œil le cerclage (contour, couleur, filet) et le verre.
        /// lensOf(côté) donne la forme du verre ; outer = bord extérieur de la monture, en rayons depuis le milieu.
        /// </summary>
        static void Frames(Raster img, float cx, float ey, float r, Func<int, Shape> lensOf, Rgba frame, float thick, Func<int, Paint> glass,
            float glint, float outer, bool doubleBridge = false, float armY = 0.07f)
        {
            float ex = 0.36f * r, o = 0.02f * r, t = thick * r;
            Shape left = lensOf(-1), right = lensOf(1);
            var both = Shape.Union(left.Grow(t * 0.5f), right.Grow(t * 0.5f));
            var metal = Paint.Linear(frame.Light(1.25f), 0, ey + 0.34f * r, frame.Shade(0.78f), 0, ey - 0.34f * r);
            // Branches, de la monture jusqu'à l'oreille.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var arm = Shape.Subtract(Shape.Capsule(cx + sd * outer * r, ey + armY * r, cx + sd * 1.0f * r, ey + (armY + 0.05f) * r, Math.Max(0.024f * r, t * 0.5f)), both);
                img.Fill(arm.Grow(o), Ink);
                img.Fill(arm, frame.Shade(0.86f));
            }
            // Pont sur le nez (double sur les lunettes d'aviateur).
            var bridge = Shape.Arc(cx, ey - 0.02f * r, 0.115f * r, 35f, 145f, Math.Max(0.04f * r, t * 0.85f));
            if (doubleBridge) bridge = Shape.Union(bridge, Shape.Box(cx, ey + 0.16f * r, 0.14f * r, 0.016f * r, 0.012f * r));
            bridge = Shape.Subtract(bridge, both);
            img.Fill(bridge.Grow(o), Ink);
            img.Fill(bridge, metal);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var lens = sd < 0 ? left : right;
                img.Fill(Shape.Subtract(lens.Grow(t + o), lens.Grow(-o * 0.7f)), Ink);
                img.Fill(Shape.Subtract(lens.Grow(t), lens), metal);
                // Filet clair sur le haut du cerclage.
                img.FillClipped(Shape.Subtract(lens.Grow(t), lens), Shape.Subtract(lens.Grow(t * 0.78f), lens.Grow(t * 0.42f)).Move(-0.012f * r, 0.014f * r), Rgba.White.WithAlpha(0.3f), 1f);
                Glass(img, lens, cx + sd * ex, ey, r, glass(sd), glint);
            }
        }

        /// <summary>Dessine une paire de lunettes de la garde-robe. Renvoie faux si l'ancien code doit s'en charger.</summary>
        static bool DrawEyewear(Raster img, Accessory which, float cx, float cy, float r)
        {
            float ex = 0.36f * r, ey = cy + 0.12f * r;
            float LX(int sd) => cx + sd * ex;
            Paint clear = Rgba.FromHex("#CFE8FF").WithAlpha(0.2f);
            switch (which)
            {
                case Accessory.Glasses:
                    // Rondes et fines, monture sombre.
                    Frames(img, cx, ey, r, sd => Shape.Circle(LX(sd), ey, 0.275f * r), Rgba.FromHex("#3B3550"), 0.036f, sd => clear, 0.6f, 0.68f);
                    return true;
                case Accessory.RoundGlasses:
                    // Grandes rondes dorées.
                    Frames(img, cx, ey, r, sd => Shape.Circle(LX(sd), ey, 0.29f * r), Gold, 0.04f, sd => clear, 0.6f, 0.7f);
                    return true;
                case Accessory.SquareGlasses:
                    // Monture épaisse et carrée.
                    Frames(img, cx, ey, r, sd => Shape.Box(LX(sd), ey, 0.28f * r, 0.235f * r, 0.08f * r), Rgba.FromHex("#2B3A67"), 0.06f, sd => clear, 0.6f, 0.72f);
                    return true;
                case Accessory.CatEyeGlasses:
                {
                    // Papillon : le coin extérieur remonte en pointe, un strass sur chaque pointe.
                    var frame = Rgba.FromHex("#C2185B");
                    Shape Lens(int sd) => Shape.Smooth(Shape.Oval(LX(sd), ey - 0.01f * r, 0.275f * r, 0.21f * r),
                        Shape.Tapered(LX(sd) + sd * 0.12f * r, ey + 0.1f * r, 0.1f * r, LX(sd) + sd * 0.33f * r, ey + 0.25f * r, 0.03f * r), 0.07f * r);
                    Frames(img, cx, ey, r, Lens, frame, 0.05f, sd => clear, 0.6f, 0.72f, false, 0.14f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        img.Fill(Shape.Circle(LX(sd) + sd * 0.35f * r, ey + 0.27f * r, 0.03f * r), Rgba.White);
                        img.Fill(Shape.Circle(LX(sd) + sd * 0.35f * r, ey + 0.27f * r, 0.016f * r), Gold.Light(1.2f));
                    }
                    return true;
                }
                case Accessory.Sunglasses:
                {
                    // Lunettes de soleil : monture noire large, verres fumés.
                    Paint dark = Paint.Linear(Rgba.FromHex("#565B8C"), 0, ey + 0.24f * r, Rgba.FromHex("#12132A"), 0, ey - 0.2f * r);
                    Shape Lens(int sd) => Shape.Smooth(Shape.Box(LX(sd), ey + 0.04f * r, 0.285f * r, 0.17f * r, 0.07f * r), Shape.Oval(LX(sd), ey - 0.06f * r, 0.25f * r, 0.19f * r), 0.06f * r);
                    Frames(img, cx, ey, r, Lens, Rgba.FromHex("#24243A"), 0.05f, sd => dark, 0.55f, 0.72f, false, 0.12f);
                    return true;
                }
                case Accessory.Aviators:
                {
                    // Aviateur : verres en goutte, fine monture dorée, double pont.
                    Paint green = Paint.Linear(Rgba.FromHex("#3E7C59").WithAlpha(0.95f), 0, ey + 0.24f * r, Rgba.FromHex("#E0A44A").WithAlpha(0.9f), 0, ey - 0.3f * r);
                    Shape Lens(int sd) => Shape.Smooth(Shape.Oval(LX(sd) + sd * 0.02f * r, ey + 0.05f * r, 0.3f * r, 0.18f * r), Shape.Oval(LX(sd) - sd * 0.05f * r, ey - 0.09f * r, 0.21f * r, 0.18f * r), 0.12f * r);
                    Frames(img, cx, ey, r, Lens, Gold, 0.028f, sd => green, 0.6f, 0.7f, true, 0.13f);
                    return true;
                }
                case Accessory.HeartGlasses:
                {
                    Paint pink = Paint.Linear(Rgba.FromHex("#FF9EC4"), 0, ey + 0.3f * r, Rgba.FromHex("#C9184A"), 0, ey - 0.3f * r);
                    Frames(img, cx, ey, r, sd => Heart(LX(sd), ey + 0.0f * r, 0.3f * r), Rgba.FromHex("#E63946"), 0.045f, sd => pink, 0.7f, 0.7f, false, 0.12f);
                    return true;
                }
                case Accessory.Glasses3D:
                {
                    // Lunettes en carton : une seule pièce blanche, un verre rouge et un verre bleu.
                    var card = Shape.Box(cx, ey, 0.72f * r, 0.26f * r, 0.07f * r);
                    card = Shape.Subtract(card, Shape.Circle(cx, ey - 0.3f * r, 0.13f * r));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var arm = Shape.Capsule(cx + sd * 0.7f * r, ey + 0.1f * r, cx + sd * 1.0f * r, ey + 0.14f * r, 0.05f * r);
                        img.Fill(arm.Grow(0.02f * r), Ink);
                        img.Fill(arm, Rgba.FromHex("#E9E4DA"));
                    }
                    img.Fill(card.Grow(0.022f * r), Ink);
                    img.Fill(card, Paint.Linear(Rgba.White, 0, ey + 0.26f * r, Rgba.FromHex("#E4DECF"), 0, ey - 0.26f * r));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var lens = Shape.Box(LX(sd), ey, 0.26f * r, 0.17f * r, 0.045f * r);
                        img.Erase(lens);
                        img.Fill(Shape.Subtract(lens.Grow(0.018f * r), lens), Ink);
                        var col = sd < 0 ? Rgba.FromHex("#E63946") : Rgba.FromHex("#22C7E8");
                        Glass(img, lens, LX(sd), ey, r, Paint.Linear(col.Light(1.15f).WithAlpha(0.9f), 0, ey + 0.2f * r, col.Shade(0.8f).WithAlpha(0.9f), 0, ey - 0.2f * r), 0.6f);
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
