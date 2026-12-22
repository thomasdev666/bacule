using System;

namespace Bascule.Core
{
    /// <summary>
    /// Lunettes et détails du visage du passe de saison : lamelles néon, loup de héros, lunettes en pixels ; éclair peint et
    /// taches de rousseur en étoiles. Même repère que EyewearArt.cs (ey : hauteur des yeux).
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>Lunettes à lamelles : grands verres noirs opaques, lamelles lumineuses du rose au bleu.</summary>
        static void DrawNeonShades(Raster img, HeadDef h, float cx, float cy, float ey, float r)
        {
            const float wideX = 0.4f;
            Shape Lens(int sd) => Shape.Box(cx + sd * wideX * r, ey + 0.015f * r, 0.35f * r, 0.385f * r, 0.13f * r);
            var frame = Rgba.FromHex("#FF2E93");
            Rgba pink = Rgba.FromHex("#FF4FA8"), violet = Rgba.FromHex("#B45CFF"), cyan = Rgba.FromHex("#2DE2FF");
            Frames(img, h, cx, cy, ey, r, Lens, frame, 0.05f, sd => frame, 0f, 0.78f, false, 0.12f, wideX, 0.045f, 0.12f);
            Rgba Neon(float t) => t < 0.5f ? Rgba.Lerp(pink, violet, t * 2f) : Rgba.Lerp(violet, cyan, t * 2f - 1f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var lens = Lens(sd);
                float lx = cx + sd * wideX * r;
                img.Fill(lens.Grow(0.01f * r), Ink);
                img.Fill(lens, Paint.Linear(Rgba.FromHex("#3B2266"), 0, ey + 0.4f * r, Rgba.FromHex("#0F0B26"), 0, ey - 0.4f * r));
                const int n = 5;
                for (int i = 0; i < n; i++)
                {
                    float y = ey + (0.3f - i * 0.1425f) * r, half = 0.036f * r;
                    var c = Neon(i / (float)(n - 1));
                    var bar = Shape.Box(lx, y, 0.4f * r, half);
                    // Lueur sur le verre, dessous de la lamelle, lamelle, filet de lumière.
                    img.FillClipped(lens, bar.Grow(0.012f * r), c.WithAlpha(0.6f), 0.06f * r);
                    img.FillClipped(lens, Shape.Box(lx, y - 0.026f * r, 0.4f * r, half), c.Shadow(0.45f), 1f);
                    img.FillClipped(lens, bar, c, 1f);
                    img.FillClipped(lens, Shape.Box(lx, y + 0.014f * r, 0.4f * r, 0.011f * r), Rgba.White.WithAlpha(0.8f), 1f);
                }
                // Grand reflet en biais, par-dessus les lamelles.
                img.FillClipped(lens, Shape.Box(lx - 0.13f * r, ey, 0.05f * r, 0.6f * r, 0f, -24f), Rgba.White.WithAlpha(0.3f), 1f);
                img.FillClipped(lens, Shape.Box(lx - 0.02f * r, ey, 0.016f * r, 0.6f * r, 0f, -24f), Rgba.White.WithAlpha(0.24f), 1f);
            }
        }

        /// <summary>Loup de héros : il couvre les sourcils et le haut des joues, les yeux sont libres dans deux grands trous.</summary>
        static void DrawHeroMask(Raster img, HeadDef h, float cx, float cy, float ey, float r)
        {
            // Grande mèche sur l'œil : elle retombe devant le masque (sinon on ne verrait que des cheveux dans le trou).
            if (CoveredBrow(h.Hair) != 0) UnderHair(img, h, back => HeroMaskPiece(back, h, cx, cy, ey, r));
            else HeroMaskPiece(img, h, cx, cy, ey, r);
        }

        static void HeroMaskPiece(Raster img, HeadDef h, float cx, float cy, float ey, float r)
        {
            var p = new HairPen(img, cx, cy, r, Gold, null);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            var blue = Rgba.FromHex("#2468F2");
            // Ruban noué derrière la tête (il passe sous les mèches).
            var edge = FaceOutline(cx, cy, r, h.Shape).Grow(0.03f * r);
            UnderHair(img, h, back =>
            {
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var strap = Ribbon(X(sd * 0.7f), Y(0.34f), X(sd * 0.9f), Y(0.36f), X(sd * 1.2f), Y(0.3f), 0.055f * r);
                    back.FillClipped(edge, strap.Grow(0.022f * r), Ink, 1f);
                    back.FillClipped(edge, strap, blue.Shadow(0.6f), 1f);
                }
            });
            // Trous à la taille de l'œil de tous les jours, étirés vers la tempe : les grands yeux passent derrière le masque.
            Shape Hole(int sd) => Shape.Smooth(Shape.Oval(X(sd * 0.36f), ey - 0.005f * r, 0.232f * r, 0.285f * r), Shape.Oval(X(sd * 0.42f), ey + 0.09f * r, 0.195f * r, 0.165f * r, sd * 28f), 0.1f * r);
            var holes = p.Bake(Shape.Union(Hole(-1), Hole(1)));
            var full = p.Bake(p.Blob(0f, 0.65f, 0.18f, 0.8f, 0.44f, 0.85f, 0.7f, 0.75f, 0.96f, 0.78f, 0.96f, 0.78f, 0.94f, 0.46f, 0.9f, 0.1f, 0.77f, -0.2f, 0.52f, -0.35f, 0.29f, -0.3f, 0.17f, -0.1f, 0f, -0.01f,
                -0.17f, -0.1f, -0.29f, -0.3f, -0.52f, -0.35f, -0.77f, -0.2f, -0.9f, 0.1f, -0.94f, 0.46f, -0.96f, 0.78f, -0.96f, 0.78f, -0.7f, 0.75f, -0.44f, 0.85f, -0.18f, 0.8f));
            var mask = p.Bake(Shape.Subtract(full, holes));
            if (!HatShadowOff)
                img.FillClipped(Shape.Intersect(FaceOutline(cx, cy, r, h.Shape), full.Not()), full.Move(0.02f * r, -0.07f * r), Rgba.FromHex("#2A1836").WithAlpha(0.3f), 0.05f * r);
            Toon.Part(img, mask, blue, 1.6f * r, new Toon.Style { Outline = 0.028f, Shade = 0.07f, Soft = 0.08f, Rim = 0.035f, RimOpacity = 0.7f, Specular = false });
            // Liseré doré autour du masque et des yeux.
            var gold = Gold;
            Detail(img, mask, Shape.Subtract(Shape.Subtract(full.Grow(-0.03f * r), full.Grow(-0.06f * r)), holes.Grow(0.055f * r)), gold);
            // Bord des trous : biseau clair vers le haut, foncé vers le bas, puis le trait.
            img.Fill(Shape.Subtract(holes.Grow(0.04f * r), holes), Paint.Linear(blue.Light(1.45f), 0, ey - 0.33f * r, blue.Shadow(0.55f), 0, ey + 0.2f * r));
            img.Fill(Shape.Subtract(holes.Grow(0.006f * r), holes.Grow(-0.02f * r)), Ink);
            // Arcades relevées : le regard d'un héros, même quand les vrais sourcils sont dessous.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Detail(img, mask, p.Lock(sd * 0.14f, 0.5f, 0.03f, sd * 0.42f, 0.62f, sd * 0.8f, 0.58f, 0.012f), blue.Shadow(0.5f).WithAlpha(0.75f), 0.015f * r);
                Detail(img, mask, p.Lock(sd * 0.16f, 0.54f, 0.02f, sd * 0.44f, 0.67f, sd * 0.79f, 0.63f, 0.008f), blue.Light(1.7f).WithAlpha(0.85f), 0.012f * r);
            }
            Detail(img, mask, p.Lock(-0.84f, 0.3f, 0.012f, -0.82f, 0.02f, -0.62f, -0.17f, 0.028f), Rgba.White.WithAlpha(0.4f), 0.016f * r);
        }

        /// <summary>Lunettes en gros pixels noirs : verres opaques, bas en escalier, reflet en pixels blancs.</summary>
        static void DrawPixelGlasses(Raster img, HeadDef h, float cx, float cy, float ey, float r)
        {
            float q = 0.105f * r, top = ey + 0.44f * r;
            var dark = Rgba.FromHex("#23233A");
            Arms(img, h, cx, cy, ey, r, dark, 0.86f, 0.33f, 0.052f);
            // Rangées de haut en bas : bord intérieur et extérieur de chaque verre, en pixels depuis le milieu.
            var rows = new (float a, float b)[] { (0f, 8f), (0f, 8f), (0f, 8f), (0f, 7f), (0f, 7f), (0.5f, 7f), (0.5f, 6.5f), (1f, 5.5f) };
            Shape Cell(float x0, float x1, int row, int count = 1) =>
                Shape.Box(cx + (x0 + x1) * 0.5f * q, top - (row + count * 0.5f) * q, (x1 - x0) * 0.5f * q, count * 0.5f * q).Grow(0.5f);
            var parts = new System.Collections.Generic.List<Shape>();
            for (int i = 0; i < rows.Length; i++)
                foreach (int sd in new[] { -1, 1 })
                    parts.Add(sd < 0 ? Cell(-rows[i].b, -rows[i].a, i) : Cell(rows[i].a, rows[i].b, i));
            var body = Shape.Union(parts.ToArray());
            // Le trait reste carré : la même forme, élargie rangée par rangée.
            float o = 0.03f * r;
            var wide = new Shape[parts.Count];
            for (int i = 0; i < wide.Length; i++) { var s = parts[i]; wide[i] = Shape.Box((s.X0 + s.X1) * 0.5f, (s.Y0 + s.Y1) * 0.5f, (s.X1 - s.X0) * 0.5f + o, (s.Y1 - s.Y0) * 0.5f + o); }
            img.Fill(Shape.Union(wide), Rgba.FromHex("#0B0B16"));
            img.Fill(body, dark);
            void Px(float x, int row, float wd, int ht, Rgba c) => img.FillClipped(body, Cell(x, x + wd, row, ht), c, 1f);
            // Monture : une rangée claire en haut ; verres : dégradé en trois tons.
            Px(-8f, 0, 16f, 1, Rgba.FromHex("#4B4C72"));
            foreach (float l in new[] { -7f, 1f })
            {
                Px(l, 2, 6f, 2, Rgba.FromHex("#2C2D4C"));
                Px(l, 5, 6f, 3, Rgba.FromHex("#17172A"));
                // Reflet : un escalier blanc et son écho.
                var white = Rgba.White;
                Px(l + 2f, 2, 1f, 1, white); Px(l + 1f, 3, 1f, 1, white); Px(l + 0f, 4, 1f, 1, white);
                Px(l + 3f, 2, 1f, 1, white); Px(l + 2f, 3, 1f, 1, white); Px(l + 1f, 4, 1f, 1, white);
                var echo = Rgba.FromHex("#8C90C8");
                Px(l + 5f, 2, 1f, 1, echo); Px(l + 4f, 3, 1f, 1, echo); Px(l + 3f, 4, 1f, 1, echo);
            }
        }

        /// <summary>Éclair peint sur la joue gauche : jaune vif, cerné, avec sa moitié dans l'ombre.</summary>
        static void DrawLightningMark(Raster img, float cx, float cy, float r)
        {
            float x = cx - 0.635f * r, y = cy - 0.37f * r, k = 0.205f * r;
            var bolt = Shape.Poly(x + 0.28f * k, y + 1.0f * k, x - 0.62f * k, y - 0.12f * k, x - 0.08f * k, y - 0.12f * k, x - 0.34f * k, y - 1.02f * k,
                x + 0.64f * k, y + 0.24f * k, x + 0.1f * k, y + 0.24f * k, x + 0.58f * k, y + 1.0f * k).Grow(0.014f * r);
            img.Fill(bolt.Grow(0.034f * r), Ink);
            img.Fill(bolt, Paint.Linear(Rgba.FromHex("#FFF07A"), 0, y + k, Rgba.FromHex("#FF9F1C"), 0, y - k));
            img.FillClipped(bolt, bolt.Move(-0.035f * r, 0.03f * r).Not(), Rgba.FromHex("#E8720C").WithAlpha(0.75f), 1f);
            img.FillClipped(bolt, bolt.Move(0.024f * r, -0.02f * r).Not(), Rgba.White.WithAlpha(0.8f), 1f);
        }

        /// <summary>Taches de rousseur en petites étoiles dorées, trois par joue.</summary>
        static void DrawStarFreckles(Raster img, float cx, float cy, float r)
        {
            foreach (var (x, y, k, rot) in new[] { (-0.665f, -0.23f, 0.094f, 8f), (-0.5f, -0.335f, 0.072f, -14f), (-0.655f, -0.45f, 0.066f, 20f), (0.665f, -0.23f, 0.094f, -8f), (0.5f, -0.335f, 0.072f, 14f), (0.655f, -0.45f, 0.066f, -20f) })
            {
                var star = StarShape(cx + x * r, cy + y * r, k * r, k * 0.52f * r, rot).Grow(0.008f * r);
                img.Fill(star.Grow(0.022f * r), Rgba.FromHex("#8A4B12"));
                img.Fill(star, Paint.Linear(Rgba.FromHex("#FFE873"), 0, cy + (y + k) * r, Rgba.FromHex("#FFAE2B"), 0, cy + (y - k) * r));
                img.Fill(Shape.Circle(cx + (x - k * 0.18f) * r, cy + (y + k * 0.22f) * r, k * 0.17f * r), Rgba.White.WithAlpha(0.95f));
            }
        }
    }
}
