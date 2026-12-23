using System;

namespace Bascule.Core
{
    /// <summary>
    /// Coiffes du passe de saison : lauriers d'or, heaume, capuche de dragon, couronne de glace, bandeau ninja, bonnet de
    /// bouffon. Même repère que HatArt.cs. Le heaume et la capuche enveloppent toute la tête (oreilles comprises) : les
    /// cheveux sont rentrés dedans, sauf la grande mèche sur l'œil (HoodLock).
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>Or chaud des pièces du passe, et son ombre ambrée (l'ombre commune, bleutée, le rendrait olive).</summary>
        static readonly Rgba PassGold = Rgba.FromHex("#FFC233"), PassAmber = Rgba.FromHex("#C9730F");

        /// <summary>Coiffe qui enferme la tête et ne laisse voir que le visage.</summary>
        static bool IsHood(Accessory hat) => hat == Accessory.Knight || hat == Accessory.DragonHood;

        /// <summary>Seule zone où une grande mèche reste visible sous une coiffe fermée : le côté gauche du front, sur l'œil.</summary>
        static Shape HoodLock(float cx, float cy, float r) => Shape.Oval(cx - 0.45f * r, cy + 0.5f * r, 0.78f * r, 0.8f * r);

        /// <summary>Dessine une coiffe du passe. Renvoie faux si ce n'en est pas une.</summary>
        static bool DrawPassHat(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba? tint, Toon.Style acc)
        {
            switch (which)
            {
                case Accessory.Laurel: DrawLaurel(img, h, cx, cy, r); return true;
                case Accessory.Knight: DrawKnight(img, h, cx, cy, r); return true;
                case Accessory.DragonHood: DrawDragonHood(img, h, cx, cy, r, tint); return true;
                case Accessory.IceCrown: DrawIceCrown(img, h, cx, cy, r); return true;
                case Accessory.Ninja: DrawNinja(img, h, cx, cy, r, tint); return true;
                case Accessory.Jester: DrawJester(img, h, cx, cy, r, tint); return true;
            }
            return false;
        }

        // ================================================================== Vestiaire 2.0 : objets posés sur la tête

        /// <summary>Dessine un serre-tête ou un objet du vestiaire 2.0. Renvoie faux si ce n'en est pas un.</summary>
        static bool DrawWardrobeHat(Raster img, HeadDef h, Accessory which, float cx, float cy, float r, Rgba? tint, Toon.Style acc)
        {
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            float R(float a) => a * r;
            float sz = 2f * r;
            switch (which)
            {
                case Accessory.Antlers:
                {
                    // Bois de renne : une branche maîtresse et deux andouillers de chaque côté.
                    var wood = Rgba.FromHex("#B98A5A");
                    Hoop(img, h, cx, cy, r, wood.Shade(0.7f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var beam = Shape.Smooth(Shape.Tapered(X(sd * 0.42f), Y(0.98f), R(0.085f), X(sd * 0.6f), Y(1.34f), R(0.065f)),
                            Shape.Tapered(X(sd * 0.6f), Y(1.34f), R(0.065f), X(sd * 0.72f), Y(1.72f), R(0.035f)), R(0.04f));
                        var tines = Shape.Union(Shape.Tapered(X(sd * 0.5f), Y(1.18f), R(0.055f), X(sd * 0.24f), Y(1.48f), R(0.03f)),
                            Shape.Tapered(X(sd * 0.62f), Y(1.42f), R(0.05f), X(sd * 0.96f), Y(1.6f), R(0.028f)));
                        Piece(img, Shape.Smooth(beam, tines, R(0.04f)), wood, r, 0.5f, 0.05f, false);
                    }
                    return true;
                }
                case Accessory.DogEars:
                {
                    // Oreilles tombantes, de chaque côté de la tête.
                    var fur = Rgba.FromHex("#A0673A");
                    Hoop(img, h, cx, cy, r, fur.Shade(0.75f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var ear = Shape.Smooth(Shape.Circle(X(sd * 0.86f), Y(0.84f), R(0.2f)), Shape.Oval(X(sd * 1.04f), Y(0.34f), R(0.2f), R(0.44f), sd * 9f), R(0.12f));
                        HeadShadow(img, h, cx, cy, r, ear.Move(-sd * R(0.04f), -R(0.05f)), 0.25f);
                        Piece(img, ear, fur, r, 0.6f, 0.05f, false);
                        Detail(img, ear, Shape.Oval(X(sd * 1.05f), Y(0.26f), R(0.1f), R(0.3f), sd * 9f), fur.Light(1.28f), R(0.04f), 0.8f);
                    }
                    return true;
                }
                case Accessory.Sprout:
                {
                    // Petite pousse : une tige et deux feuilles, plantées au sommet du crâne.
                    var green = Rgba.FromHex("#4CB944");
                    var stem = Shape.Tapered(X(0f), Y(0.96f), R(0.045f), X(0.04f), Y(1.34f), R(0.03f));
                    HeadShadow(img, h, cx, cy, r, Shape.Circle(X(0.02f), Y(0.95f), R(0.1f)), 0.25f);
                    Piece(img, stem, green.Shade(0.8f), r, 0.3f, 0.045f, false);
                    foreach (var (deg, len, wid) in new[] { (28f, 0.52f, 0.26f), (152f, 0.44f, 0.22f) })
                    {
                        var leaf = Leaf(X(0.04f), Y(1.32f), deg, R(len), R(wid));
                        Piece(img, leaf, green, r, 0.4f, 0.045f);
                        double a = deg * Math.PI / 180;
                        Detail(img, leaf, Shape.Capsule(X(0.04f), Y(1.32f), X(0.04f) + (float)Math.Cos(a) * R(len * 0.8f), Y(1.32f) + (float)Math.Sin(a) * R(len * 0.8f), R(0.012f)), green.Shade(0.65f));
                    }
                    return true;
                }
                case Accessory.Duck:
                {
                    // Canard de bain posé sur la tête.
                    var yellow = Rgba.FromHex("#FFD23F");
                    var body = Shape.Smooth(Shape.Oval(X(-0.02f), Y(1.2f), R(0.4f), R(0.25f)), Shape.Poly(X(-0.3f), Y(1.26f), X(-0.52f), Y(1.5f), X(-0.2f), Y(1.38f)), R(0.08f));
                    HeadShadow(img, h, cx, cy, r, Shape.Oval(X(0f), Y(1.0f), R(0.42f), R(0.14f)), 0.28f);
                    Piece(img, body, yellow, r, 0.7f, 0.045f);
                    var head = Shape.Circle(X(0.22f), Y(1.52f), R(0.21f));
                    Piece(img, Shape.Oval(X(0.47f), Y(1.47f), R(0.14f), R(0.065f), -6f), Rgba.FromHex("#F77F00"), r, 0.3f, 0.045f, false);
                    Piece(img, head, yellow, r, 0.5f, 0.045f);
                    Detail(img, body, Shape.Oval(X(-0.08f), Y(1.2f), R(0.19f), R(0.11f), 14f), yellow.Shade(0.82f), R(0.02f));
                    img.Fill(Shape.Circle(X(0.29f), Y(1.57f), R(0.04f)), Ink);
                    img.Fill(Shape.Circle(X(0.303f), Y(1.584f), R(0.014f)), Rgba.White);
                    return true;
                }
                case Accessory.Cherries:
                {
                    // Deux cerises sur le côté de la tête, leurs queues réunies sous une feuille.
                    var red = Rgba.FromHex("#E5383B");
                    float jx = X(0.46f), jy = Y(1.56f);
                    var stems = Shape.Union(Shape.Tapered(X(0.34f), Y(1.16f), R(0.02f), jx, jy, R(0.026f)), Shape.Tapered(X(0.68f), Y(1.08f), R(0.02f), jx, jy, R(0.026f)));
                    HeadShadow(img, h, cx, cy, r, Shape.Union(Shape.Circle(X(0.34f), Y(0.98f), R(0.18f)), Shape.Circle(X(0.68f), Y(0.9f), R(0.17f))), 0.26f);
                    Piece(img, stems, Rgba.FromHex("#6A994E"), r, 0.2f, 0.04f, false);
                    Piece(img, Leaf(jx, jy, 195f, R(0.36f), R(0.18f)), Rgba.FromHex("#4CB944"), r, 0.35f, 0.045f);
                    Piece(img, Shape.Circle(X(0.68f), Y(0.98f), R(0.17f)), red, r, 0.34f, 0.045f);
                    Piece(img, Shape.Circle(X(0.34f), Y(1.06f), R(0.19f)), red, r, 0.38f, 0.045f);
                    return true;
                }
                case Accessory.Pompoms:
                {
                    // Deux gros pompons sur un serre-tête.
                    var c = tint ?? Pink;
                    Hoop(img, h, cx, cy, r, c.Shade(0.7f));
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        HeadShadow(img, h, cx, cy, r, Shape.Circle(X(sd * 0.6f), Y(1.02f), R(0.28f)), 0.24f);
                        Fluff(img, X(sd * 0.62f), Y(1.14f), R(0.3f), c, sz * 0.3f, acc, (uint)(sd + 7));
                    }
                    return true;
                }
            }
            return false;
        }

        // ================================================================== Vestiaire 2.0 : maquillages

        /// <summary>Maquillage ou dessin sur les joues (même calque que les autres détails du visage).</summary>
        static void DrawWardrobeMark(Raster img, Shape face, float cx, float cy, float r, Accessory mark)
        {
            switch (mark)
            {
                case Accessory.RainbowPaint:
                {
                    // Petit arc-en-ciel sur la joue, posé sur deux nuages.
                    float x = cx - 0.66f * r, y = cy - 0.4f * r;
                    string[] cols = { "#E63946", "#F77F00", "#FFD45A", "#06D6A0", "#3A86FF" };
                    img.FillClipped(face, Shape.Arc(x, y, 0.135f * r, 0f, 180f, 0.082f * r), Ink.WithAlpha(0.85f), 1f);
                    for (int i = 0; i < cols.Length; i++)
                        img.FillClipped(face, Shape.Arc(x, y, (0.195f - i * 0.03f) * r, 0f, 180f, 0.016f * r), Rgba.FromHex(cols[i]), 1f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var cloud = Shape.Union(Shape.Circle(x + s * 0.135f * r, y, 0.055f * r), Shape.Circle(x + s * 0.19f * r, y - 0.012f * r, 0.042f * r), Shape.Circle(x + s * 0.085f * r, y - 0.012f * r, 0.042f * r));
                        img.FillClipped(face, cloud.Grow(0.016f * r), Ink.WithAlpha(0.85f), 1f);
                        img.FillClipped(face, cloud, Rgba.White, 1f);
                    }
                    break;
                }
                case Accessory.FlowerPaint:
                {
                    float x = cx + 0.68f * r, y = cy - 0.29f * r;
                    var petals = new Shape[5];
                    for (int i = 0; i < 5; i++)
                    {
                        double a = Math.PI / 2 + i * 2 * Math.PI / 5;
                        petals[i] = Shape.Circle(x + (float)Math.Cos(a) * 0.085f * r, y + (float)Math.Sin(a) * 0.085f * r, 0.07f * r);
                    }
                    var all = Shape.Union(petals);
                    img.FillClipped(face, all.Grow(0.02f * r), Ink.WithAlpha(0.85f), 1f);
                    img.FillClipped(face, all, Rgba.FromHex("#FF8FC7"), 1f);
                    img.FillClipped(face, Shape.Circle(x, y, 0.062f * r), Pink.Shade(0.7f), 1f);
                    img.FillClipped(face, Shape.Circle(x, y, 0.05f * r), Gold, 1f);
                    break;
                }
                case Accessory.Kiss:
                {
                    // Trace de rouge à lèvres : deux lèvres entrouvertes, un peu de travers.
                    float x = cx - 0.67f * r, y = cy - 0.3f * r, k = 1.55f;
                    var lips = Shape.Union(
                        Shape.Ellipse(x - 0.048f * k * r, y + 0.03f * k * r, 0.07f * k * r, 0.04f * k * r, 14f),
                        Shape.Ellipse(x + 0.052f * k * r, y + 0.05f * k * r, 0.07f * k * r, 0.04f * k * r, 34f),
                        Shape.Ellipse(x + 0.012f * k * r, y - 0.028f * k * r, 0.1f * k * r, 0.05f * k * r, 22f));
                    lips = Shape.Subtract(lips, Shape.Capsule(x - 0.1f * k * r, y - 0.028f * k * r, x + 0.11f * k * r, y + 0.058f * k * r, 0.009f * k * r));
                    img.FillClipped(face, lips, Rgba.FromHex("#E0245E").WithAlpha(0.92f), 1.2f);
                    img.FillClipped(face, Shape.Intersect(lips, Shape.Ellipse(x + 0.015f * k * r, y - 0.04f * k * r, 0.05f * k * r, 0.016f * k * r, 22f)), Rgba.White.WithAlpha(0.35f), 1.2f);
                    break;
                }
                case Accessory.TigerStripes:
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; i++)
                        {
                            float y = cy + (-0.1f - i * 0.16f) * r, len = (0.4f - i * 0.05f) * r;
                            img.FillClipped(face, Shape.Tapered(cx + s * 0.98f * r, y, 0.055f * r, cx + s * 0.98f * r - s * len, y - 0.04f * r, 0.006f * r), Rgba.FromHex("#3A2418"), 1.2f);
                        }
                    break;
                case Accessory.FlagPaint:
                {
                    // Maquillage de supporter : trois traits de couleur sur chaque joue.
                    string[] cols = { "#2F6FED", "#FFFFFF", "#E63946" };
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var bars = new Shape[3];
                        for (int i = 0; i < 3; i++)
                            bars[i] = Shape.Box(cx + s * (0.53f + i * 0.105f) * r, cy + (-0.27f + i * 0.012f) * r, 0.04f * r, 0.095f * r, 0.03f * r, -s * 10f);
                        img.FillClipped(face, Shape.Union(bars).Grow(0.018f * r), Ink.WithAlpha(0.85f), 1f);
                        for (int i = 0; i < 3; i++) img.FillClipped(face, bars[i], Rgba.FromHex(cols[s < 0 ? i : 2 - i]), 1f);
                    }
                    break;
                }
            }
        }

        /// <summary>Pièce de la taille d'un chapeau : même épaisseur de trait que les autres, ombre et liseré réglables.</summary>
        static Toon.Style HatStyle(float shade = 0.13f, float rim = 0.045f, float rimOpacity = 0.6f) =>
            new Toon.Style { Outline = 0.03f, Shade = shade, Soft = 0.1f, Rim = rim, RimOpacity = rimOpacity, Specular = false };

        /// <summary>Ombre du bord d'une coiffe sur le visage.</summary>
        static void HoodShadow(Raster img, HeadDef h, float cx, float cy, float r, Shape opening)
        {
            if (HatShadowOff) return;
            var face = FaceOutline(cx, cy, r, h.Shape);
            img.FillClipped(face, opening.Move(0.03f * r, -0.13f * r).Not(), Rgba.FromHex("#2A1836").WithAlpha(0.34f), 0.12f * r);
        }

        /// <summary>Feuille : deux arcs qui se rejoignent en pointe, du pied (x, y) dans la direction deg.</summary>
        static Shape Leaf(float x, float y, float deg, float len, float wid)
        {
            double a = deg * Math.PI / 180;
            float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a), mx = x + ux * len * 0.5f, my = y + uy * len * 0.5f;
            float half = len * 0.5f, w = wid * 0.5f, rad = (half * half + w * w) / (2f * w), off = rad - w;
            return new Shape((px, py) =>
            {
                float dx = px - mx, dy = py - my, u = dx * ux + dy * uy, v = Math.Abs(-dx * uy + dy * ux) + off;
                return (float)Math.Sqrt(u * u + v * v) - rad;
            }, mx - half, my - half, mx + half, my + half);
        }

        // ================================================================== Lauriers d'or

        static void DrawLaurel(Raster img, HeadDef h, float cx, float cy, float r)
        {
            bool bare = BareSkull(h.Hair);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            // Les deux branches partent des tempes et se rejoignent au-dessus du front.
            float rx = bare ? 0.97f : 1.06f, ry = bare ? 0.6f : 0.68f, y0 = 0.36f;
            void At(float t, int sd, out float px, out float py, out float dir)
            {
                double a = (6f + 76f * t) * Math.PI / 180;
                px = sd * rx * (float)Math.Cos(a); py = y0 + ry * (float)Math.Sin(a);
                double tx = -rx * Math.Sin(a) * sd, ty = ry * Math.Cos(a);
                dir = (float)(Math.Atan2(ty, tx) * 180 / Math.PI);
            }
            var gold = PassGold;
            const int n = 7;
            Shape shadow = null;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < n; i++)
                {
                    At(i / (float)n, sd, out float px, out float py, out _);
                    var c = Shape.Circle(X(px), Y(py - 0.1f), 0.12f * r);
                    shadow = shadow == null ? c : Shape.Smooth(shadow, c, 0.1f * r);
                }
            HeadShadow(img, h, cx, cy, r, shadow, 0.34f);
            void OneLeaf(float px, float py, float deg, float len, float wid, Rgba c)
            {
                var leaf = Leaf(X(px), Y(py), deg, len * r, wid * r).Grow(0.012f * r);
                Piece(img, leaf, c, r, 0.42f, 0.042f, false);
                // Nervure : une moitié dans l'ombre, l'autre dans la lumière, un filet net entre les deux.
                double a = deg * Math.PI / 180;
                float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a), nx = -uy, ny = ux;
                // La moitié tournée vers le bas est la plus sombre.
                if (ny > 0) { nx = -nx; ny = -ny; }
                var low = Shape.HalfPlane(-nx, -ny, -(nx * X(px) + ny * Y(py)));
                Detail(img, leaf, low, PassAmber.WithAlpha(0.62f), 0.012f * r);
                Detail(img, leaf, Shape.Tapered(X(px), Y(py), 0.017f * r, X(px) + ux * len * 0.86f * r, Y(py) + uy * len * 0.86f * r, 0.005f * r), PassAmber.Shade(0.6f).WithAlpha(0.85f));
                float hx = X(px) - nx * wid * 0.2f * r, hy = Y(py) - ny * wid * 0.2f * r;
                Detail(img, leaf, Shape.Tapered(hx + ux * len * 0.25f * r, hy + uy * len * 0.25f * r, 0.02f * r, hx + ux * len * 0.68f * r, hy + uy * len * 0.68f * r, 0.008f * r), Rgba.White.WithAlpha(0.7f), 0.012f * r);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // Rameau.
                Shape stem = null;
                for (int i = 0; i < 12; i++)
                {
                    At(i / 12f, sd, out float ax, out float ay, out _);
                    At((i + 1) / 12f, sd, out float bx, out float by, out _);
                    var seg = Shape.Capsule(X(ax), Y(ay), X(bx), Y(by), 0.03f * r);
                    stem = stem == null ? seg : Shape.Union(stem, seg);
                }
                Piece(img, stem, PassAmber, r, 0.3f, 0.042f, false);
                // Feuilles, de la pointe vers la tempe : chacune recouvre le pied de la suivante.
                for (int i = n - 1; i >= 0; i--)
                {
                    float t = i / (float)n, k = 0.86f + 0.2f * (float)Math.Sin(Math.PI * (t + 0.12f));
                    At(t, sd, out float px, out float py, out float dir);
                    OneLeaf(px, py, dir - sd * -30f, 0.3f * k, 0.135f * k, gold.Shade(0.93f));
                    OneLeaf(px, py, dir - sd * 34f, 0.38f * k, 0.165f * k, gold.Light(1.08f));
                }
                // Baies rouges, une feuille sur deux.
                for (int i = 1; i < n; i += 2)
                {
                    At(i / (float)n - 0.02f, sd, out float px, out float py, out _);
                    var berry = Shape.Circle(X(px), Y(py), 0.047f * r);
                    Piece(img, berry, Accent, r, 0.14f, 0.036f, false);
                    Detail(img, berry, Shape.Circle(X(px - 0.014f), Y(py + 0.016f), 0.014f * r), Rgba.White.WithAlpha(0.9f));
                }
            }
            // Médaillon au milieu : un soleil d'or serti d'un rubis.
            float my = y0 + ry + 0.02f;
            var sun = Shape.Circle(X(0), Y(my), 0.105f * r);
            for (int i = 0; i < 10; i++)
            {
                double a = i * Math.PI / 5 + 0.157;
                sun = Shape.Union(sun, Shape.Circle(X((float)Math.Cos(a) * 0.115f), Y(my + (float)Math.Sin(a) * 0.115f), 0.038f * r));
            }
            Piece(img, sun, gold.Light(1.1f), r, 0.3f, 0.045f, false);
            var ruby = Shape.Circle(X(0), Y(my), 0.078f * r);
            Piece(img, ruby, Accent, r, 0.2f, 0.03f, false);
            Detail(img, ruby, Shape.Arc(X(0), Y(my), 0.05f * r, 290f, 350f, 0.014f * r), Rgba.White.WithAlpha(0.45f));
            Detail(img, ruby, Shape.Oval(X(-0.022f), Y(my + 0.03f), 0.026f * r, 0.018f * r, 25f), Rgba.White.WithAlpha(0.95f));
        }

        // ================================================================== Heaume

        static void DrawKnight(Raster img, HeadDef h, float cx, float cy, float r)
        {
            var p = new HairPen(img, cx, cy, r, Gold, null);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            var steel = Rgba.FromHex("#AEB9CC");
            var brass = Gold.Shade(0.95f);
            var plume = Rgba.FromHex("#E02B3C");
            // Ouverture du visage, ouverte vers le bas, et coque avec ses protège-joues.
            var opening = p.Bake(p.Blob(-0.62f, -1.3f, -0.62f, -1.3f, -0.68f, -0.7f, -0.8f, -0.3f, -0.85f, 0.1f, -0.8f, 0.46f, -0.5f, 0.68f, 0f, 0.73f,
                0.5f, 0.68f, 0.8f, 0.46f, 0.85f, 0.1f, 0.8f, -0.3f, 0.68f, -0.7f, 0.62f, -1.3f, 0.62f, -1.3f));
            var full = p.Blob(0f, 1.4f, 0.55f, 1.3f, 1.0f, 0.94f, 1.23f, 0.42f, 1.25f, -0.1f, 1.18f, -0.52f, 0.98f, -0.78f, 0.6f, -0.96f, 0.6f, -0.96f, 0f, -0.9f,
                -0.6f, -0.96f, -0.6f, -0.96f, -0.98f, -0.78f, -1.18f, -0.52f, -1.25f, -0.1f, -1.23f, 0.42f, -1.0f, 0.94f, -0.55f, 1.3f);
            var shell = p.Bake(Shape.Subtract(full, opening));
            HoodShadow(img, h, cx, cy, r, opening);

            // Plumet : des barbes couchées vers l'arrière, de la pointe jusqu'au porte-plume.
            var spine = new (float x, float y, float dx, float dy, float len, float w)[]
            {
                (1.14f, 1.2f, 0.32f, -1f, 0.34f, 0.1f), (0.98f, 1.42f, 0.62f, -0.8f, 0.4f, 0.13f), (0.76f, 1.58f, 0.85f, -0.35f, 0.44f, 0.15f),
                (0.52f, 1.66f, 0.95f, 0.02f, 0.44f, 0.155f), (0.3f, 1.66f, 0.9f, 0.3f, 0.4f, 0.15f), (0.12f, 1.58f, 0.62f, 0.62f, 0.34f, 0.13f), (0.02f, 1.5f, 0.05f, 0.9f, 0.27f, 0.105f),
            };
            Shape mass = Shape.Smooth(Shape.Tapered(X(0f), Y(1.36f), 0.07f * r, X(0.3f), Y(1.62f), 0.15f * r), Shape.Tapered(X(0.3f), Y(1.62f), 0.15f * r, X(1.05f), Y(1.3f), 0.1f * r), 0.08f * r);
            foreach (var s in spine) mass = Shape.Union(mass, Barb(s));
            Shape Barb((float x, float y, float dx, float dy, float len, float w) s)
            {
                float l = (float)Math.Sqrt(s.dx * s.dx + s.dy * s.dy), ex = s.x + s.dx / l * s.len, ey = s.y + s.dy / l * s.len;
                return Shape.Tapered(X(s.x), Y(s.y), s.w * r, X(ex), Y(ey), 0.03f * r);
            }
            Toon.Part(img, mass, plume, 2f * r, HatStyle(0.08f));
            for (int i = 0; i < spine.Length; i++)
            {
                var s = spine[i];
                var barb = Shape.Intersect(Barb(s), mass);
                img.FillClipped(mass, Barb(s).Grow(0.016f * r), plume.Shadow(0.5f).WithAlpha(0.8f), 0.01f * r);
                img.Fill(barb, Paint.Linear(plume.Light(1.22f), X(s.x - 0.1f), Y(s.y + 0.16f), plume.Shadow(0.72f), X(s.x + 0.1f), Y(s.y - 0.16f)));
                float l = (float)Math.Sqrt(s.dx * s.dx + s.dy * s.dy), qx = s.dx / l, qy = s.dy / l;
                Detail(img, barb, Shape.Tapered(X(s.x + qx * 0.02f - qy * 0.04f), Y(s.y + qy * 0.02f + qx * 0.04f), 0.024f * r, X(s.x + qx * s.len * 0.72f), Y(s.y + qy * s.len * 0.72f + 0.01f), 0.007f * r), Rgba.White.WithAlpha(0.42f), 0.012f * r);
            }

            // Coque d'acier : dégradé de métal poli, reflets, crête du milieu.
            Toon.Part(img, shell, steel, 2f * r, HatStyle(0.16f, 0.05f, 0.8f));
            Detail(img, shell, p.Lock(-0.98f, 0.62f, 0.03f, -0.92f, 1.02f, -0.5f, 1.2f, 0.06f), Rgba.White.WithAlpha(0.65f), 0.03f * r);
            Detail(img, shell, p.Lock(-1.13f, -0.3f, 0.02f, -1.17f, 0.1f, -1.12f, 0.36f, 0.045f), Rgba.White.WithAlpha(0.55f), 0.025f * r);
            Detail(img, shell, p.Lock(1.14f, -0.35f, 0.03f, 1.19f, 0.1f, 1.1f, 0.5f, 0.04f), Rgba.FromHex("#8FD3FF").WithAlpha(0.4f), 0.03f * r);
            // Plaque de joue : couture et rivets.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Detail(img, shell, p.Lock(sd * 1.24f, 0.08f, 0.012f, sd * 1.05f, -0.02f, sd * 0.84f, 0.02f, 0.012f), steel.Shadow(0.45f).WithAlpha(0.8f));
                Detail(img, shell, p.Lock(sd * 1.24f, 0.055f, 0.01f, sd * 1.05f, -0.045f, sd * 0.84f, -0.005f, 0.01f), Rgba.White.WithAlpha(0.6f));
            }
            // Bordure dorée de l'ouverture et du bas.
            var trim = p.Bake(Shape.Intersect(shell, opening.Grow(0.1f * r)));
            Toon.Part(img, trim, brass, 0.8f * r, new Toon.Style { Outline = 0.045f, Shade = 0.07f, Soft = 0.06f, Rim = 0.045f, RimOpacity = 0.8f, Specular = false });
            for (int sd = -1; sd <= 1; sd += 2)
                foreach (var (vx, vy) in new[] { (0.88f, -0.22f), (0.8f, -0.52f), (0.74f, -0.78f) })
                    Rivet(sd * vx, vy, 0.026f);
            void Rivet(float vx, float vy, float k)
            {
                img.Fill(Shape.Circle(X(vx), Y(vy), (k + 0.012f) * r), brass.Shadow(0.45f));
                img.Fill(Shape.Circle(X(vx), Y(vy), k * r), Gold.Light(1.2f));
                img.Fill(Shape.Circle(X(vx - k * 0.3f), Y(vy + k * 0.35f), k * 0.35f * r), Rgba.White.WithAlpha(0.9f));
            }

            // Visière relevée : une plaque bombée qui tourne sur ses deux pivots, posée au-dessus du front.
            var visor = p.Bake(p.Blob(-1.17f, 0.36f, -1.19f, 0.62f, -0.9f, 1.02f, -0.45f, 1.2f, 0f, 1.33f, 0f, 1.33f, 0.45f, 1.2f, 0.9f, 1.02f, 1.19f, 0.62f, 1.17f, 0.36f,
                1.0f, 0.42f, 0.78f, 0.64f, 0.42f, 0.78f, 0f, 0.8f, 0f, 0.8f, -0.42f, 0.78f, -0.78f, 0.64f, -1.0f, 0.42f));
            Detail(img, shell, visor.Move(0.02f * r, -0.09f * r).Grow(0.02f * r), Rgba.FromHex("#2A1F4A").WithAlpha(0.45f), 0.06f * r);
            var plate = steel.Light(1.12f);
            Toon.Part(img, visor, plate, 2f * r, HatStyle(0.1f, 0.05f, 0.9f));
            // Arête du milieu : la joue droite de la plaque est dans l'ombre.
            Detail(img, visor, Shape.HalfPlane(-1, 0, -X(0f)), plate.Shadow(0.72f).WithAlpha(0.45f), 0.02f * r);
            Detail(img, visor, Shape.Capsule(X(-0.008f), Y(0.7f), X(-0.008f), Y(1.36f), 0.014f * r), Rgba.White.WithAlpha(0.85f));
            // Fentes de vue et trous d'air.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var slit = p.Lock(sd * 0.13f, 1.08f, 0.036f, sd * 0.5f, 1.05f, sd * 0.86f, 0.76f, 0.022f);
                Detail(img, visor, slit.Move(0f, -0.022f * r), Rgba.White.WithAlpha(0.75f));
                Detail(img, visor, slit, Rgba.FromHex("#252840"));
                foreach (var (hx, hy) in new[] { (0.17f, 0.92f), (0.33f, 0.895f), (0.49f, 0.85f) })
                {
                    Detail(img, visor, Shape.Circle(X(sd * hx), Y(hy - 0.012f), 0.03f * r), Rgba.White.WithAlpha(0.7f));
                    Detail(img, visor, Shape.Circle(X(sd * hx), Y(hy), 0.028f * r), Rgba.FromHex("#252840"));
                }
                // Pivot : une rosace dorée.
                var pivot = Shape.Circle(X(sd * 1.12f), Y(0.44f), 0.125f * r);
                Piece(img, pivot, brass, r, 0.35f, 0.045f, false);
                Detail(img, pivot, Shape.Subtract(Shape.Circle(X(sd * 1.12f), Y(0.44f), 0.075f * r), Shape.Circle(X(sd * 1.12f), Y(0.44f), 0.055f * r)), brass.Shadow(0.55f).WithAlpha(0.9f));
                Detail(img, pivot, Shape.Circle(X(sd * 1.12f - 0.03f), Y(0.475f), 0.022f * r), Rgba.White.WithAlpha(0.9f));
            }
            Detail(img, visor, p.Lock(-0.98f, 0.72f, 0.02f, -0.78f, 1.02f, -0.4f, 1.13f, 0.035f), Rgba.White.WithAlpha(0.8f), 0.02f * r);
            // Porte-plume.
            Piece(img, Shape.Box(X(0f), Y(1.4f), 0.1f * r, 0.075f * r, 0.04f * r), brass, r, 0.3f, 0.045f, false);
            Detail(img, Shape.Box(X(0f), Y(1.4f), 0.1f * r, 0.075f * r, 0.04f * r), Shape.Box(X(-0.045f), Y(1.4f), 0.015f * r, 0.05f * r, 0.012f * r), Rgba.White.WithAlpha(0.7f));
        }

        // ================================================================== Capuche de dragon

        static void DrawDragonHood(Raster img, HeadDef h, float cx, float cy, float r, Rgba? tint)
        {
            var p = new HairPen(img, cx, cy, r, Gold, null);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            var hide = tint ?? Rgba.FromHex("#E23B34");
            var cream = Rgba.FromHex("#FFE9B8");
            var orange = Rgba.FromHex("#FFA62B");
            var ivory = Rgba.FromHex("#FFF3DC");
            var opening = p.Bake(p.Blob(-0.6f, -1.3f, -0.6f, -1.3f, -0.68f, -0.72f, -0.8f, -0.32f, -0.85f, 0.08f, -0.79f, 0.44f, -0.5f, 0.66f, 0f, 0.7f,
                0.5f, 0.66f, 0.79f, 0.44f, 0.85f, 0.08f, 0.8f, -0.32f, 0.68f, -0.72f, 0.6f, -1.3f, 0.6f, -1.3f));
            var full = p.Blob(0f, 1.42f, 0.6f, 1.33f, 1.07f, 0.96f, 1.28f, 0.42f, 1.3f, -0.1f, 1.24f, -0.55f, 1.04f, -0.86f, 0.74f, -0.93f, 0.55f, -0.7f, 0f, -0.6f,
                -0.55f, -0.7f, -0.74f, -0.93f, -1.04f, -0.86f, -1.24f, -0.55f, -1.3f, -0.1f, -1.28f, 0.42f, -1.07f, 0.96f, -0.6f, 1.33f);
            var shell = p.Bake(Shape.Subtract(full, opening));
            HoodShadow(img, h, cx, cy, r, opening);

            for (int sd = -1; sd <= 1; sd += 2)
            {
                // Nageoires des tempes : trois rayons et leur membrane.
                var fin = p.Blob(sd * 1.1f, 0.62f, sd * 1.36f, 0.86f, sd * 1.61f, 1.0f, sd * 1.61f, 1.0f, sd * 1.48f, 0.7f, sd * 1.48f, 0.7f, sd * 1.63f, 0.5f, sd * 1.63f, 0.5f,
                    sd * 1.45f, 0.38f, sd * 1.45f, 0.38f, sd * 1.52f, 0.12f, sd * 1.52f, 0.12f, sd * 1.3f, 0.12f, sd * 1.14f, 0.2f);
                Toon.Part(img, fin, orange, 1.1f * r, HatStyle(0.1f, 0.05f).With(0.054f));
                foreach (var (fx, fy) in new[] { (1.57f, 0.95f), (1.59f, 0.5f), (1.49f, 0.16f) })
                    Detail(img, fin, Shape.Tapered(X(sd * 1.12f), Y(0.45f), 0.03f * r, X(sd * fx), Y(fy), 0.01f * r), orange.Shadow(0.62f).WithAlpha(0.75f), 0.012f * r);
                // Corne annelée, recourbée vers l'arrière.
                var horn = Shape.Smooth(Shape.Tapered(X(sd * 0.82f), Y(1.1f), 0.2f * r, X(sd * 1.14f), Y(1.36f), 0.135f * r),
                    Shape.Tapered(X(sd * 1.14f), Y(1.36f), 0.135f * r, X(sd * 1.2f), Y(1.82f), 0.016f * r), 0.09f * r);
                Toon.Part(img, horn, ivory, 1.1f * r, HatStyle(0.09f, 0.04f).With(0.054f));
                for (int i = 0; i < 4; i++)
                    Detail(img, horn, p.Lock(sd * (0.86f + i * 0.055f), 1.36f + i * 0.085f, 0.014f, sd * (1.08f + i * 0.02f), 1.25f + i * 0.1f, sd * 1.36f, 1.27f + i * 0.11f, 0.014f), Rgba.FromHex("#B98A5A").WithAlpha(0.85f));
                Detail(img, horn, p.Lock(sd * 0.98f - 0.05f, 1.22f, 0.03f, sd * 1.13f - 0.06f, 1.36f, sd * 1.18f - 0.03f, 1.64f, 0.008f), Rgba.White.WithAlpha(0.9f), 0.014f * r);
            }
            // Crête : trois plaques, la plus haute devant.
            foreach (var (bx, by, w, ty, tx) in new[] { (-0.2f, 1.36f, 0.14f, 1.68f, -0.24f), (0.2f, 1.36f, 0.14f, 1.68f, 0.24f), (0f, 1.36f, 0.18f, 1.86f, 0f) })
            {
                var spike = p.Blob(bx - w, by - 0.08f, bx - w * 0.72f, by + 0.13f, tx, ty, tx, ty, bx + w * 0.72f, by + 0.13f, bx + w, by - 0.08f);
                Toon.Part(img, spike, orange, 0.9f * r, HatStyle(0.1f, 0.05f).With(0.06f));
                Detail(img, spike, Shape.Tapered(X(bx), Y(by), 0.02f * r, X(tx), Y(ty - 0.06f), 0.006f * r), orange.Shadow(0.62f).WithAlpha(0.65f), 0.012f * r);
            }

            // Capuche en peluche.
            Toon.Part(img, shell, hide, 2f * r, HatStyle(0.15f, 0.05f, 0.6f));
            Detail(img, shell, p.Lock(-1.12f, 0.5f, 0.03f, -1.06f, 0.86f, -0.78f, 1.08f, 0.06f), Rgba.White.WithAlpha(0.32f), 0.035f * r);
            // Écailles : de petits arcs, sur les côtés seulement.
            for (int sd = -1; sd <= 1; sd += 2)
                foreach (var (ax, ay) in new[] { (1.08f, 0.24f), (1.17f, 0.02f), (1.05f, -0.16f), (1.13f, -0.38f), (0.99f, -0.54f), (1.05f, 0.62f) })
                {
                    Detail(img, shell, Shape.Arc(X(sd * ax), Y(ay), 0.058f * r, 200f, 340f, 0.016f * r).Move(0f, -0.02f * r), hide.Light(1.4f).WithAlpha(0.6f));
                    Detail(img, shell, Shape.Arc(X(sd * ax), Y(ay), 0.058f * r, 200f, 340f, 0.016f * r), hide.Shadow(0.6f).WithAlpha(0.8f));
                }
            // Doublure crème tout autour du visage, matelassée.
            var trim = p.Bake(Shape.Intersect(shell, opening.Grow(0.125f * r)));
            Toon.Part(img, trim, cream, 0.9f * r, new Toon.Style { Outline = 0.045f, Shade = 0.08f, Soft = 0.07f, ShadeStrength = 0.86f, Rim = 0.04f, RimOpacity = 0.6f, Specular = false });
            for (int sd = -1; sd <= 1; sd += 2)
                foreach (var (ax, ay, dg) in new[] { (0.9f, 0.27f, -8f), (0.91f, 0.0f, 6f), (0.87f, -0.27f, 16f), (0.78f, -0.54f, 24f) })
                {
                    double a = dg * Math.PI / 180;
                    float ux = (float)Math.Cos(a) * 0.05f, uy = (float)Math.Sin(a) * 0.05f;
                    Detail(img, trim, Shape.Capsule(X(sd * (ax - ux)), Y(ay - uy), X(sd * (ax + ux)), Y(ay + uy), 0.011f * r), cream.Shadow(0.66f).WithAlpha(0.8f));
                }

            // Petites dents sous le museau.
            foreach (var (tx, ty, k) in new[] { (-0.52f, 0.7f, 1f), (0.52f, 0.7f, 1f), (-0.3f, 0.745f, 0.72f), (0.3f, 0.745f, 0.72f) })
            {
                var tooth = Shape.Poly(X(tx - 0.062f * k), Y(ty + 0.05f), X(tx + 0.062f * k), Y(ty + 0.05f), X(tx), Y(ty - 0.12f * k)).Grow(0.014f * r);
                Piece(img, tooth, Rgba.White, r, 0.22f, 0.036f, false);
            }
            // Écailles en losange sur le chanfrein, entre les yeux.
            foreach (var (ly, lk) in new[] { (1.36f, 0.1f), (1.23f, 0.085f) })
            {
                var plate = Shape.Poly(X(0f), Y(ly + lk), X(lk * 0.95f), Y(ly), X(0f), Y(ly - lk), X(-lk * 0.95f), Y(ly)).Grow(0.014f * r);
                Piece(img, plate, orange, r, 0.24f, 0.034f, false);
                Detail(img, plate, Shape.Poly(X(0f), Y(ly + lk), X(-lk), Y(ly), X(0f), Y(ly)), Rgba.White.WithAlpha(0.45f));
            }
            // Yeux du dragon, en amande, sous une arcade hérissée de deux pointes.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float ex = sd * 0.47f, ey = 1.21f;
                var eye = p.Bake(Shape.Smooth(Shape.Oval(X(ex), Y(ey), 0.185f * r, 0.12f * r, sd * 16f), Leaf(X(ex - sd * 0.25f), Y(ey - 0.085f), sd > 0 ? 16f : 164f, 0.52f * r, 0.2f * r), 0.03f * r));
                img.Fill(eye.Grow(0.085f * r), hide.Shadow(0.62f));
                img.Fill(eye.Grow(0.034f * r), Ink);
                img.Fill(eye, Paint.Radial(Rgba.FromHex("#F6FF7A"), X(ex), Y(ey - 0.03f), Rgba.FromHex("#FFB01F"), 0.22f * r));
                Detail(img, eye, Leaf(X(ex), Y(ey - 0.15f), 90f, 0.3f * r, 0.095f * r), Ink);
                Detail(img, eye, eye.Move(0f, -0.045f * r).Not(), Rgba.FromHex("#7A2A08").WithAlpha(0.5f), 0.02f * r);
                Detail(img, eye, Shape.Circle(X(ex - 0.06f), Y(ey + 0.035f), 0.034f * r), Rgba.White);
                Detail(img, eye, Shape.Circle(X(ex + 0.07f), Y(ey - 0.05f), 0.016f * r), Rgba.White.WithAlpha(0.85f));
                // Arcade : elle plonge vers le museau (regard farouche) et finit en pointe vers la corne.
                var ridge = p.Bake(p.Blob(sd * 0.16f, 1.1f, sd * 0.2f, 1.24f, sd * 0.34f, 1.35f, sd * 0.4f, 1.52f, sd * 0.4f, 1.52f, sd * 0.52f, 1.42f, sd * 0.52f, 1.42f, sd * 0.68f, 1.53f, sd * 0.68f, 1.53f,
                    sd * 0.76f, 1.34f, sd * 0.78f, 1.2f, sd * 0.78f, 1.2f, sd * 0.6f, 1.31f, sd * 0.4f, 1.26f, sd * 0.25f, 1.12f));
                Toon.Part(img, ridge, hide.Light(1.06f), 0.9f * r, HatStyle(0.06f, 0.05f, 0.8f).With(0.05f));
                Detail(img, ridge, p.Lock(sd * 0.24f, 1.21f, 0.012f, sd * 0.4f, 1.35f, sd * 0.68f, 1.38f, 0.02f), Rgba.White.WithAlpha(0.35f), 0.015f * r);
            }
            // Museau, devant les arcades : lèvre large et plate, deux narines bombées, sillon et écailles.
            var snout = p.Bake(Shape.Smooth(Shape.Box(X(0f), Y(0.86f), 0.56f * r, 0.115f * r, 0.1f * r),
                Shape.Union(Shape.Oval(X(-0.21f), Y(1.0f), 0.185f * r, 0.15f * r, 12f), Shape.Oval(X(0.21f), Y(1.0f), 0.185f * r, 0.15f * r, -12f)), 0.09f * r));
            var muzzle = hide.Light(1.1f);
            Toon.Part(img, snout, muzzle, 1.6f * r, new Toon.Style { Outline = 0.0375f, Shade = 0.03f, Soft = 0.05f, Rim = 0.03f, RimOpacity = 0.7f, Specular = false });
            // Le devant du museau est dans l'ombre : seul le dessus prend la lumière.
            Detail(img, snout, Shape.HalfPlane(0, 1, Y(0.85f)), hide.Shadow(0.62f).WithAlpha(0.6f), 0.07f * r);
            Detail(img, snout, p.Lock(0f, 0.95f, 0.012f, 0f, 1.05f, 0f, 1.12f, 0.018f), hide.Shadow(0.5f).WithAlpha(0.7f), 0.012f * r);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var nostril = Leaf(X(sd * 0.115f), Y(0.965f), sd > 0 ? 24f : 156f, 0.19f * r, 0.1f * r);
                Detail(img, snout, nostril.Grow(0.022f * r).Move(0f, 0.016f * r), muzzle.Light(1.35f).WithAlpha(0.85f), 0.012f * r);
                Detail(img, snout, nostril, hide.Shadow(0.25f));
                foreach (var (ax, ay) in new[] { (0.47f, 0.9f), (0.37f, 0.84f), (0.24f, 0.85f) })
                    Detail(img, snout, Shape.Arc(X(sd * ax), Y(ay), 0.04f * r, 200f, 340f, 0.012f * r), hide.Shadow(0.5f).WithAlpha(0.75f));
            }
            Detail(img, snout, Shape.Oval(X(-0.27f), Y(1.09f), 0.07f * r, 0.025f * r, 14f), Rgba.White.WithAlpha(0.65f), 0.014f * r);
        }

        /// <summary>Même style avec un autre trait (pièces plus petites : le trait garde l'épaisseur des chapeaux).</summary>
        static Toon.Style With(this Toon.Style s, float outline) { s.Outline = outline; return s; }

        // ================================================================== Couronne de glace

        static void DrawIceCrown(Raster img, HeadDef h, float cx, float cy, float r)
        {
            bool bare = BareSkull(h.Hair);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            float yb = bare ? 0.82f : 0.98f, rx = 0.66f, ry = 0.15f, hb = 0.17f;
            float Front(float x) => yb + hb - ry * (float)Math.Sqrt(Math.Max(0f, 1f - x * x / (rx * rx)));
            float Rear(float x) => yb + hb + ry * (float)Math.Sqrt(Math.Max(0f, 1f - x * x / (rx * rx)));
            var line = Rgba.FromHex("#1C4E8C");
            var deep = Rgba.FromHex("#2F8FE0");
            var ice = Rgba.FromHex("#8EDCFF");
            var pale = Rgba.FromHex("#E9FBFF");
            HeadShadow(img, h, cx, cy, r, Shape.Oval(cx, Y(yb - 0.08f), (rx + 0.05f) * r, (ry + 0.03f) * r), 0.32f);

            // Un cristal : prisme à trois facettes, large aux épaules, translucide (plus dense au pied).
            void Crystal(float bx, float by, float tx, float ty, float w, float alpha, bool back)
            {
                float dx = tx - bx, dy = ty - by, l = (float)Math.Sqrt(dx * dx + dy * dy), ux = dx / l, uy = dy / l, nx = -uy, ny = ux;
                float sh = 0.7f;
                float Px(float u, float v) => X(bx + ux * u * l + nx * v * w);
                float Py(float u, float v) => Y(by + uy * u * l + ny * v * w);
                Shape P(params float[] uv)
                {
                    var v = new float[uv.Length];
                    for (int i = 0; i < uv.Length; i += 2) { v[i] = Px(uv[i], uv[i + 1]); v[i + 1] = Py(uv[i], uv[i + 1]); }
                    return Shape.Poly(v);
                }
                var body = P(0f, 0.72f, sh, 1f, 1f, 0.06f, 1f, -0.06f, sh * 0.92f, -1f, 0f, -0.72f);
                img.Fill(Shape.Subtract(body.Grow(0.05f * r), body.Grow(-0.004f * r)), line);
                Paint Tone(Rgba top, Rgba low) => Paint.Linear(top.WithAlpha(alpha * 0.86f), Px(1f, 0), Py(1f, 0), low.WithAlpha(alpha), Px(0f, 0), Py(0f, 0));
                img.Fill(body, Tone(pale, back ? deep : ice));
                // Facettes : gauche claire, droite bleu profond, arêtes blanches.
                var left = P(0f, 0.72f, sh, 1f, 1f, 0.06f, sh * 0.86f, 0.36f, 0f, 0.26f);
                var right = P(0f, -0.72f, sh * 0.92f, -1f, 1f, -0.06f, sh * 0.8f, -0.3f, 0f, -0.2f);
                Detail(img, body, left, Rgba.White.WithAlpha(back ? 0.18f : 0.5f));
                Detail(img, body, right, deep.WithAlpha(back ? 0.4f : 0.62f));
                void Edge2(float u0, float v0, float u1, float v1, float k, float op) =>
                    Detail(img, body, Shape.Tapered(Px(u0, v0), Py(u0, v0), k * r, Px(u1, v1), Py(u1, v1), k * 0.6f * r), Rgba.White.WithAlpha(op));
                Edge2(0f, 0.26f, sh * 0.86f, 0.36f, 0.011f, 0.85f);
                Edge2(sh * 0.86f, 0.36f, 1f, 0.03f, 0.012f, 0.95f);
                Edge2(0f, -0.2f, sh * 0.8f, -0.3f, 0.009f, 0.6f);
                Edge2(sh * 0.8f, -0.3f, 1f, -0.03f, 0.01f, 0.75f);
                Edge2(sh * 0.86f, 0.36f, sh * 0.8f, -0.3f, 0.008f, 0.55f);
                if (!back)
                {
                    Edge2(0.22f, 0.62f, 0.56f, 0.74f, 0.02f, 0.95f);
                    // Éclats pris dans la glace.
                    Edge2(0.24f, -0.02f, 0.4f, 0.12f, 0.009f, 0.5f);
                    Edge2(0.46f, -0.12f, 0.56f, 0.04f, 0.008f, 0.45f);
                }
            }
            // Arrière du cercle et ses cristaux, plus sombres.
            foreach (var (x, len, w) in new[] { (-0.46f, 0.4f, 0.1f), (0.46f, 0.4f, 0.1f), (-0.17f, 0.52f, 0.11f), (0.17f, 0.52f, 0.11f) })
                Crystal(x, Rear(x) - 0.06f, x * 1.18f, Rear(x) + len, w, 0.92f, true);
            var hole = Shape.Oval(cx, Y(yb + hb), rx * r, ry * r);
            img.Fill(hole.Grow(0.05f * r), line);
            img.Fill(hole, deep.Shade(0.62f));

            // Devant : du bord vers le milieu, le plus grand au centre.
            foreach (var (x, tx, len, w) in new[] { (-0.62f, -0.98f, 0.46f, 0.105f), (0.62f, 0.98f, 0.46f, 0.105f), (-0.5f, -0.68f, 0.62f, 0.125f), (0.5f, 0.68f, 0.62f, 0.125f),
                (-0.27f, -0.36f, 0.5f, 0.11f), (0.27f, 0.36f, 0.5f, 0.11f), (0f, 0.0f, bare ? 0.94f : 0.86f, 0.165f) })
                Crystal(x, Front(x) - 0.08f, tx, Front(x) + len, w, 0.94f, false);

            // Bandeau d'argent givré, avec ses liserés.
            var silver = Rgba.FromHex("#D5E8F7");
            var band = RingBand(cx, Y(yb), rx * r, ry * r, cx, Y(yb + hb), (rx + 0.02f) * r, ry * r).Grow(0.02f * r);
            Toon.Part(img, band, silver, 1.6f * r, new Toon.Style { Outline = 0.05f / 1.6f, OutlineColor = line, Shade = 0.05f, Soft = 0.06f, Rim = 0.03f, RimOpacity = 0.8f, Specular = false });
            Detail(img, band, Shape.HalfPlane(-1, 0, -X(0.28f)), deep.WithAlpha(0.4f), 0.3f * r);
            Detail(img, band, RingBand(cx, Y(yb + 0.02f), rx * r, ry * r, cx, Y(yb + 0.048f), rx * r, ry * r), deep.WithAlpha(0.65f));
            // Stalactites de givre qui coulent du haut du bandeau.
            for (int i = -5; i <= 5; i++)
            {
                float ix = i * 0.112f, iy = Front(ix) + 0.01f, il = (i & 1) == 0 ? 0.085f : 0.05f;
                if (i == 0) continue;
                Detail(img, band, Shape.Tapered(X(ix), Y(iy), 0.052f * r, X(ix), Y(iy - il), 0.012f * r), Rgba.White.WithAlpha(0.95f));
            }
            // Gemme de glace taillée en losange.
            float gy = Front(0f) - hb * 0.5f + 0.02f;
            var gem = Shape.Poly(X(0f), Y(gy + 0.15f), X(0.11f), Y(gy), X(0f), Y(gy - 0.15f), X(-0.11f), Y(gy)).Grow(0.012f * r);
            img.Fill(gem.Grow(0.045f * r), line);
            img.Fill(gem.Grow(0.018f * r), silver.Light(1.1f));
            img.Fill(gem, Paint.Linear(Rgba.FromHex("#6CC8FF"), 0, Y(gy + 0.15f), Rgba.FromHex("#1F5FD0"), 0, Y(gy - 0.15f)));
            Detail(img, gem, Shape.Poly(X(0f), Y(gy + 0.15f), X(-0.11f), Y(gy), X(0f), Y(gy + 0.02f)), Rgba.White.WithAlpha(0.7f));
            Detail(img, gem, Shape.Poly(X(0f), Y(gy - 0.15f), X(0.11f), Y(gy), X(0f), Y(gy + 0.02f)), Rgba.FromHex("#123E96").WithAlpha(0.55f));
            // Éclats de lumière.
            float top = Front(0f) + (bare ? 0.94f : 0.86f);
            img.Fill(Sparkle(X(-0.12f), Y(top - 0.3f), 0.085f * r), Rgba.White);
            img.Fill(Sparkle(X(0.63f), Y(Front(0.5f) + 0.47f), 0.065f * r), Rgba.White);
        }

        // ================================================================== Bandeau ninja

        /// <summary>Assise du bandeau ninja : il serre le front et descend sur les tempes, comme un vrai bandeau noué.</summary>
        const float NinjaK = 0.4f, NinjaD = -0.24f;

        static void DrawNinja(Raster img, HeadDef h, float cx, float cy, float r, Rgba? tint)
        {
            bool bare = BareSkull(h.Hair);
            var p = new HairPen(img, cx, cy, r, Gold, null);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            var c = tint ?? Rgba.FromHex("#4A3FA8");
            const float kb = NinjaK, db = NinjaD, hb = 0.28f;
            var skull = FaceOutline(cx, cy, r, h.Shape);
            var head = bare ? skull.Grow(0.035f * r) : Shape.Box(cx, cy + 0.7f * r, 1.08f * r, 0.6f * r, 0.08f * r);
            var band = p.Bake(Round(Shape.Subtract(Above(cx, cy, r, kb, db), Above(cx, cy, r, kb + hb, db)), head, 0.09f * r));
            HeadShadow(img, h, cx, cy, r, band.Move(0.01f * r, -0.07f * r), 0.3f);
            // Deux pans qui flottent au vent, derrière la tête, au bout taillé en pointe.
            float kx = bare ? 0.86f : 1.07f, ky = bare ? 0.62f : 0.57f;
            void Tail(Rgba col, params float[] v)
            {
                var pts = new float[v.Length];
                for (int i = 0; i < v.Length; i += 2) { pts[i] = kx + v[i] * (1.66f - kx) / 0.64f; pts[i + 1] = ky + v[i + 1]; }
                var tail = p.Bake(p.Blob(pts));
                Toon.Part(img, tail, col, 1.1f * r, new Toon.Style { Outline = 0.054f, Shade = 0.09f, Soft = 0.09f, Rim = 0.05f, RimOpacity = 0.6f, Specular = false });
                // Creux et bosses du tissu qui ondule.
                float S(float a) => kx + a * (1.66f - kx) / 0.64f;
                float my = (v[1] + v[v.Length - 1]) * 0.5f;
                Detail(img, tail, p.Lock(S(0.02f), ky + my, 0.012f, S(0.18f), ky + my + 0.1f, S(0.4f), ky + (v[7] + v[v.Length - 7]) * 0.5f, 0.024f), col.Shadow(0.55f).WithAlpha(0.7f), 0.02f * r);
                Detail(img, tail, Shape.Oval(X(S(0.3f)), Y(ky + v[5] - 0.04f), 0.13f * r, 0.025f * r, 12f), Rgba.White.WithAlpha(0.35f), 0.02f * r);
            }
            Tail(c.Shade(0.8f), 0f, 0.02f, 0.16f, -0.02f, 0.34f, -0.18f, 0.48f, -0.42f, 0.6f, -0.62f, 0.6f, -0.62f, 0.4f, -0.6f, 0.4f, -0.6f, 0.34f, -0.72f, 0.34f, -0.72f, 0.24f, -0.44f, 0.12f, -0.22f, -0.02f, -0.1f);
            Tail(c.Shade(0.95f), 0f, 0.06f, 0.16f, 0.2f, 0.34f, 0.23f, 0.5f, 0.15f, 0.64f, 0.18f, 0.64f, 0.18f, 0.56f, 0.05f, 0.56f, 0.05f, 0.64f, -0.09f, 0.64f, -0.09f, 0.48f, -0.08f, 0.32f, 0.0f, 0.16f, -0.02f, 0f, -0.08f);
            Toon.Part(img, band, c, 2f * r, HatStyle(0.06f, 0.03f, 0.6f));
            // Rondeur de la tête, surpiqûres et plis tirés vers le nœud.
            Detail(img, band, Shape.Ellipse(cx - 0.1f * r, cy + 0.6f * r, (bare ? 0.56f : 0.82f) * r, 0.8f * r).Not(), c.Shadow(0.5f).WithAlpha(0.6f), 0.18f * r);
            Detail(img, band, Edge(Above(cx, cy, r, kb + 0.045f, db), 0.008f * r), c.Light(1.6f).WithAlpha(0.6f));
            Detail(img, band, Edge(Above(cx, cy, r, kb + hb - 0.045f, db), 0.008f * r), c.Light(1.6f).WithAlpha(0.6f));
            foreach (var dy in new[] { -0.05f, 0.02f, 0.08f })
                Detail(img, band, p.Lock(kx - 0.04f, ky + dy, 0.018f, kx - 0.2f, ky + dy * 1.4f + 0.1f, kx - 0.4f, ky + dy * 1.6f + 0.16f, 0.004f), c.Shadow(0.5f).WithAlpha(0.6f), 0.012f * r);

            // Motif brodé sur le front : un petit soleil blanc (pas de plaque de métal : le dessin reste générique).
            float mid = kb - db + hb * 0.5f;
            var sun = Shape.Union(Shape.Circle(X(0f), Y(mid), 0.05f * r),
                Shape.Union(Leaf(X(-0.105f), Y(mid), 0f, 0.21f * r, 0.05f * r), Leaf(X(0f), Y(mid - 0.105f), 90f, 0.21f * r, 0.05f * r)));
            Detail(img, band, sun.Move(0.006f * r, -0.01f * r), c.Shadow(0.45f).WithAlpha(0.7f));
            Detail(img, band, sun, Rgba.White.WithAlpha(0.95f));
            // Nœud, au bord de la tête.
            Piece(img, Shape.Oval(X(kx), Y(ky - 0.01f), 0.09f * r, 0.13f * r, 8f), c.Shade(0.88f), r, 0.4f, 0.05f, false);
            Detail(img, Shape.Oval(X(kx), Y(ky - 0.01f), 0.09f * r, 0.13f * r, 8f), Shape.Oval(X(kx - 0.03f), Y(ky + 0.045f), 0.03f * r, 0.04f * r, 8f), Rgba.White.WithAlpha(0.4f), 0.015f * r);
        }

        // ================================================================== Bonnet de bouffon

        static void DrawJester(Raster img, HeadDef h, float cx, float cy, float r, Rgba? tint)
        {
            var p = new HairPen(img, cx, cy, r, Gold, null);
            float X(float a) => cx + a * r;
            float Y(float b) => cy + b * r;
            HatSeat(Accessory.Jester, BareSkull(h.Hair), out float k, out float d, out float w);
            Shape Seat(float lift) => Above(cx, cy, r, k + lift, d, w);
            float Rim(float x) { float u = Math.Min(1f, Math.Abs(x) / w); return k - d * (1f - u * u); }
            var a0 = tint ?? Rgba.FromHex("#7A3FE0");
            var b0 = Rgba.FromHex("#FF3D7F");
            if (!HatShadowOff)
                img.FillClipped(FaceOutline(cx, cy, r, h.Shape), Seat(-0.2f), Rgba.FromHex("#3A2A50").WithAlpha(0.24f), 0.1f * r);

            // Les deux pointes : elles montent, se couchent et laissent pendre leur grelot.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var c = sd < 0 ? a0 : b0;
                var horn = p.Bake(p.Blob(sd * -0.02f, 1.2f, sd * 0.12f, 1.42f, sd * 0.42f, 1.72f, sd * 0.86f, 1.8f, sd * 1.26f, 1.6f, sd * 1.46f, 1.2f, sd * 1.47f, 0.92f, sd * 1.47f, 0.92f,
                    sd * 1.38f, 0.92f, sd * 1.38f, 0.92f, sd * 1.24f, 1.16f, sd * 1.02f, 1.28f, sd * 0.95f, 1.12f, sd * (w - 0.02f), 0.7f, sd * 0.6f, 0.7f, sd * -0.02f, 0.8f));
                Toon.Part(img, horn, c, 2f * r, HatStyle(0.085f, 0.045f, 0.55f));
                // Rayures larges près de la pointe, plis à la courbure.
                                foreach (var (x0, y0, x1, y1) in new[] { (1.2f, 1.12f, 1.56f, 1.3f), (0.98f, 1.22f, 1.22f, 1.72f) })
                {
                    var stripe = Shape.Capsule(X(sd * x0), Y(y0), X(sd * x1), Y(y1), 0.05f * r);
    Detail(img, horn, stripe, PassGold);
                }
                Relight(img, horn, r, 0.4f);
                Detail(img, horn, p.Lock(sd * 0.95f, 1.14f, 0.022f, sd * 0.86f, 1.32f, sd * 0.68f, 1.44f, 0.005f), c.Shadow(0.5f).WithAlpha(0.7f), 0.015f * r);
                Detail(img, horn, p.Lock(sd * 0.82f, 1.04f, 0.018f, sd * 0.7f, 1.2f, sd * 0.5f, 1.3f, 0.005f), c.Shadow(0.5f).WithAlpha(0.6f), 0.015f * r);
                Detail(img, horn, p.Lock(sd * 0.4f - 0.06f, 1.5f, 0.025f, sd * 0.62f, 1.7f, sd * 0.92f, 1.69f, 0.04f), Rgba.White.WithAlpha(0.42f), 0.03f * r);
            }
            // Couture du milieu.
            var seam = p.Lock(0f, 0.72f, 0.014f, 0.02f, 1.1f, 0f, 1.32f, 0.014f);
            img.Fill(seam, a0.Outline());

            // Collerette dorée en festons, un grelot au bout de chacun... sur le front seulement.
            var gold = PassGold;
            Shape scallop = Round(Shape.Subtract(Seat(0.06f), Seat(0.24f)), Shape.Box(cx, Y(k), (w + 0.03f) * r, 1.2f * r), 0.06f * r);
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                float t = (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f), sx = (w - 0.09f) * (float)Math.Sin(t * 1.36f);
                scallop = Shape.Union(scallop, Shape.Oval(X(sx), Y(Rim(sx) + 0.1f), (0.17f - 0.075f * t * t) * r, 0.135f * r));
            }
            scallop = p.Bake(scallop);
            Toon.Part(img, scallop, gold, 2f * r, HatStyle(0.045f, 0.03f, 0.8f));
            Detail(img, scallop, Edge(Seat(0.18f), 0.01f * r), gold.Shadow(0.6f).WithAlpha(0.8f));
            for (int i = 0; i < n; i++)
            {
                float t = (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f), sx = (w - 0.09f) * (float)Math.Sin(t * 1.36f);
                var dot = Shape.Circle(X(sx), Y(Rim(sx) + 0.075f), 0.04f * r);
                Detail(img, scallop, dot.Grow(0.014f * r), gold.Shadow(0.5f));
                Detail(img, scallop, dot, i % 2 == 0 ? b0 : a0);
                Detail(img, scallop, Shape.Circle(X(sx - 0.013f), Y(Rim(sx) + 0.09f), 0.012f * r), Rgba.White.WithAlpha(0.9f));
            }
            // Grelots.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float gx = sd * 1.44f, gy = 0.76f;
                Piece(img, Shape.Box(X(gx), Y(gy + 0.16f), 0.06f * r, 0.045f * r, 0.03f * r), gold.Shade(0.85f), r, 0.2f, 0.045f, false);
                var bell = Shape.Circle(X(gx), Y(gy), 0.165f * r);
                Piece(img, bell, gold, r, 0.42f, 0.05f, false);
                Detail(img, bell, Shape.Box(X(gx), Y(gy + 0.01f), 0.2f * r, 0.02f * r), gold.Shadow(0.5f).WithAlpha(0.85f));
                Detail(img, bell, Shape.Box(X(gx), Y(gy - 0.016f), 0.2f * r, 0.01f * r), Rgba.White.WithAlpha(0.5f));
                Detail(img, bell, Shape.Union(Shape.Circle(X(gx), Y(gy - 0.065f), 0.03f * r), Shape.Capsule(X(gx), Y(gy - 0.065f), X(gx), Y(gy - 0.2f), 0.013f * r)), Rgba.FromHex("#5A3410"));
                Detail(img, bell, Shape.Oval(X(gx - 0.06f), Y(gy + 0.085f), 0.045f * r, 0.03f * r, 30f), Rgba.White.WithAlpha(0.9f));
            }
        }
    }
}
