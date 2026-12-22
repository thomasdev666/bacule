using System;

namespace Bascule.Core
{
    /// <summary>
    /// Coiffures. Même repère que le reste de la tête (HeadArtist.Geometry) : centre (cx, cy), rayon r, y vers le haut ;
    /// crâne = cercle de rayon 0,98 r centré en +0,04 r (sommet à +1,02 r), yeux en (±0,36 r ; +0,12 r), sourcils vers
    /// +0,5 à +0,65 r, oreilles en ±0,97 r de −0,29 r à +0,25 r.
    /// Règles communes : la chevelure suit la rondeur du crâne (un dôme, jamais une galette posée dessus), la ligne de
    /// front reste au-dessus des sourcils (vers +0,78 r), chaque coiffure a sa silhouette, ses mèches dessinées et ses
    /// pattes devant les oreilles. Volume habituel : demi-largeur 1,04 r, sommet entre +1,3 r et +1,39 r (les chapeaux
    /// comptent dessus).
    /// Calque arrière (HairBack) : ce qui passe derrière la tête. Calque avant (HairFront) : ce qui passe devant le
    /// visage ; il ne dépend que de la coiffure, de sa couleur et du chapeau (clé « cheveux » d'AvatarCatalog.ToHead).
    /// </summary>
    public static partial class HeadArtist
    {
        /// <summary>Plume d'une coiffure : le repère de la tête en rayons, la couleur, la coupe sous le chapeau.</summary>
        sealed class HairPen
        {
            public readonly Raster Img;
            public readonly float Cx, Cy, R;
            public readonly Rgba Hair;
            public readonly Shape Cut;
            /// <summary>Style des grandes masses : contour régulier, ombre douce en bas à droite, pas de reflet automatique.</summary>
            public readonly Toon.Style Mass = new Toon.Style { Outline = 0.03f, Shade = 0.11f, Soft = 0.1f, Rim = 0.045f, RimOpacity = 0.5f, Specular = false };
            /// <summary>Style des mèches posées sur une masse : trait plus fin.</summary>
            public readonly Toon.Style Tuft = new Toon.Style { Outline = 0.02f, Shade = 0.07f, Soft = 0.06f, Rim = 0.03f, RimOpacity = 0.5f, Specular = false };

            public HairPen(Raster img, float cx, float cy, float r, Rgba hair, Shape cut)
            {
                Img = img; Cx = cx; Cy = cy; R = r; Hair = hair; Cut = cut;
            }

            public float X(float a) => Cx + a * R;
            public float Y(float b) => Cy + b * R;
            public float L(float a) => a * R;

            /// <summary>Ton sombre des creux entre les mèches et ton clair des reflets, lisibles du noir au blond.</summary>
            public Rgba Dark => Rgba.Lerp(Hair.Shade(0.55f), new Rgba(40, 25, 60), 0.2f);
            public Rgba Glow => Rgba.Lerp(Hair.Light(1.5f), new Rgba(255, 250, 235), Hair.Luminance() < 0.08f ? 0.3f : 0.18f);

            /// <summary>Le crâne (la peau), un peu agrandi de <paramref name="grow"/> rayons.</summary>
            public Shape Skull(float grow = 0f) => Shape.Circle(Cx, Y(0.04f), L(0.98f + grow));

            /// <summary>Dôme de cheveux qui suit le crâne : sommet à <paramref name="top"/>, demi-largeur <paramref name="w"/>.</summary>
            public Shape Dome(float top = 1.34f, float w = 1.04f, float ry = 0.68f) => Shape.Oval(Cx, Y(top - ry), L(w), L(ry));

            /// <summary>Fenêtre du visage : tout ce qui est sous la ligne de front (à <paramref name="top"/> au milieu), qui redescend aux tempes.</summary>
            public Shape Window(float top = 0.78f, float hw = 0.8f, float round = 0.42f, float dx = 0f) =>
                Shape.Box(X(dx), Y(top - 0.9f), L(hw), L(0.9f), L(round));

            /// <summary>Mèche courbe (Bézier à un point de contrôle), de rayon r0 au départ et r1 à la pointe.</summary>
            public Shape Lock(float x0, float y0, float r0, float xc, float yc, float x1, float y1, float r1, int n = 7)
            {
                Shape s = null;
                float px = X(x0), py = Y(y0), pr = L(r0);
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n, u = 1f - t;
                    float qx = X(u * u * x0 + 2f * u * t * xc + t * t * x1), qy = Y(u * u * y0 + 2f * u * t * yc + t * t * y1), qr = L(r0 + (r1 - r0) * t);
                    var seg = Shape.Tapered(px, py, pr, qx, qy, qr);
                    s = s == null ? seg : Shape.Union(s, seg);
                    px = qx; py = qy; pr = qr;
                }
                return s;
            }

            /// <summary>
            /// Silhouette fermée qui passe par les points donnés (en rayons), lissée ; un point répété deux fois de suite
            /// fait un angle vif (pointe de mèche).
            /// </summary>
            public Shape Blob(params float[] v)
            {
                int n = v.Length / 2;
                const int sub = 6;
                var pts = new System.Collections.Generic.List<float>(n * sub * 2);
                for (int i = 0; i < n; i++)
                {
                    int i0 = (i - 1 + n) % n, i2 = (i + 1) % n, i3 = (i + 2) % n;
                    float ax = v[2 * i0], ay = v[2 * i0 + 1], bx = v[2 * i], by = v[2 * i + 1], cx = v[2 * i2], cy = v[2 * i2 + 1], dx = v[2 * i3], dy = v[2 * i3 + 1];
                    if (bx == cx && by == cy) continue;
                    for (int k = 0; k < sub; k++)
                    {
                        float t = k / (float)sub, t2 = t * t, t3 = t2 * t;
                        float x = 0.5f * (2f * bx + (cx - ax) * t + (2f * ax - 5f * bx + 4f * cx - dx) * t2 + (3f * bx - ax - 3f * cx + dx) * t3);
                        float y = 0.5f * (2f * by + (cy - ay) * t + (2f * ay - 5f * by + 4f * cy - dy) * t2 + (3f * by - ay - 3f * cy + dy) * t3);
                        pts.Add(X(x)); pts.Add(Y(y));
                    }
                }
                return Shape.Poly(pts.ToArray());
            }

            /// <summary>Pattes devant les oreilles, de la tempe jusqu'à la hauteur <paramref name="to"/>.</summary>
            public Shape Sideburns(Shape s, float to = 0.2f, float w = 0.1f, float from = 0.5f)
            {
                for (int sd = -1; sd <= 1; sd += 2)
                    s = Shape.Union(s, Shape.Tapered(X(sd * 0.9f), Y(from), L(w), X(sd * 0.885f), Y(to), L(w * 0.45f)));
                return s;
            }

            /// <summary>Dessine une masse de cheveux (coupée sous le chapeau) et renvoie sa forme visible, pour y poser les détails.</summary>
            public Shape Part(Shape s, Toon.Style st = null, float size = 2f, Rgba? color = null)
            {
                var c = Bake(Cut == null ? s : Shape.Subtract(s, Cut));
                Toon.Part(Img, c, color ?? Hair, size * R, st ?? Mass);
                return c;
            }

            /// <summary>
            /// Distance de la forme calculée une fois par pixel, puis relue (contour, ombre, reflets et mèches la consultent
            /// une dizaine de fois) : une silhouette à cent sommets ne coûte pas plus cher qu'un cercle.
            /// </summary>
            public Shape Bake(Shape s)
            {
                float m = L(0.3f);
                int x0 = (int)Math.Floor(Math.Max(-m, s.X0 - m)), y0 = (int)Math.Floor(Math.Max(-m, s.Y0 - m));
                int w = (int)Math.Ceiling(Math.Min(Img.Width + m, s.X1 + m)) - x0 + 1, h = (int)Math.Ceiling(Math.Min(Img.Height + m, s.Y1 + m)) - y0 + 1;
                if (w < 2 || h < 2) return s;
                var grid = new float[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++) grid[y * w + x] = s.D(x0 + x + 0.5f, y0 + y + 0.5f);
                return new Shape((px, py) =>
                {
                    float fx = px - 0.5f - x0, fy = py - 0.5f - y0, off = 0f;
                    if (fx < 0f) { off -= fx; fx = 0f; } else if (fx > w - 1.001f) { off += fx - (w - 1.001f); fx = w - 1.001f; }
                    if (fy < 0f) { off -= fy; fy = 0f; } else if (fy > h - 1.001f) { off += fy - (h - 1.001f); fy = h - 1.001f; }
                    int ix = (int)fx, iy = (int)fy, i = iy * w + ix;
                    float tx = fx - ix, ty = fy - iy;
                    float a = grid[i] + (grid[i + 1] - grid[i]) * tx, b = grid[i + w] + (grid[i + w + 1] - grid[i + w]) * tx;
                    return a + (b - a) * ty + off;
                }, s.X0, s.Y0, s.X1, s.Y1);
            }

            /// <summary>Ligne brisée lissée (spirale, vague) : union de segments d'épaisseur w0 à w1, points en rayons.</summary>
            public Shape Line(float w0, float w1, params float[] v)
            {
                int n = v.Length / 2;
                Shape s = null;
                for (int i = 1; i < n; i++)
                {
                    float ta = (i - 1) / (float)(n - 1), tb = i / (float)(n - 1);
                    var seg = Shape.Tapered(X(v[2 * i - 2]), Y(v[2 * i - 1]), L(w0 + (w1 - w0) * ta), X(v[2 * i]), Y(v[2 * i + 1]), L(w0 + (w1 - w0) * tb));
                    s = s == null ? seg : Shape.Union(s, seg);
                }
                return s;
            }

            /// <summary>Points d'une spirale : centre, rayon de départ et d'arrivée, angle de départ et tours (signe = sens).</summary>
            public static float[] Spiral(float x, float y, float r0, float r1, float deg, float turns, int n = 14)
            {
                var v = new float[n * 2];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1), rr = r0 + (r1 - r0) * t;
                    double a = (deg + 360.0 * turns * t) * Math.PI / 180;
                    v[2 * i] = x + (float)Math.Cos(a) * rr; v[2 * i + 1] = y + (float)Math.Sin(a) * rr;
                }
                return v;
            }

            /// <summary>Une boucle : boule cernée, spirale sombre et éclat de lumière en haut à gauche.</summary>
            public void Curl(float x, float y, float rad, float deg, int dir = 1, float squash = 1f)
            {
                var c = Part(Shape.Oval(X(x), Y(y), L(rad), L(rad * squash)), new Toon.Style { Outline = 0.05f, Shade = 0.1f, Soft = 0.1f, Rim = 0.05f, RimOpacity = 0.4f, Specular = false }, rad * 2.6f);
                Detail(Img, c, Line(rad * 0.11f, rad * 0.05f, Spiral(x, y, rad * 0.62f, rad * 0.12f, deg, 1.15f * dir)), Dark.WithAlpha(0.7f));
                Detail(Img, c, Shape.Arc(X(x), Y(y), L(rad * 0.76f), 105f, 160f, L(rad * 0.16f)), Glow.WithAlpha(0.65f));
            }

            /// <summary>Élastique : rose, ou turquoise si les cheveux sont déjà roses.</summary>
            public Rgba Band
            {
                get
                {
                    int d = Math.Abs(Hair.r - Pink.r) + Math.Abs(Hair.g - Pink.g) + Math.Abs(Hair.b - Pink.b);
                    return d < 150 ? Teal : Pink;
                }
            }

            /// <summary>Élastique ou chouchou : un anneau de tissu plissé, tourné de rot degrés.</summary>
            public void Tie(float x, float y, float rx, float ry, float rot = 0f)
            {
                var c = Part(Shape.Oval(X(x), Y(y), L(rx), L(ry), rot), new Toon.Style { Outline = 0.07f, Shade = 0.14f, Soft = 0.1f, Rim = 0.08f, RimOpacity = 0.6f, Specular = false }, 0.55f, Band);
                double a = rot * Math.PI / 180;
                for (int i = -1; i <= 1; i++)
                {
                    float px = x + (float)Math.Cos(a) * i * rx * 0.45f, py = y + (float)Math.Sin(a) * i * rx * 0.45f;
                    float vx = -(float)Math.Sin(a) * ry * 0.6f, vy = (float)Math.Cos(a) * ry * 0.6f;
                    Detail(Img, c, Shape.Capsule(X(px - vx), Y(py - vy), X(px + vx), Y(py + vy), L(0.013f)), Band.Shadow(0.6f).WithAlpha(0.7f));
                }
            }

            /// <summary>Creux entre deux mèches : un trait sombre effilé, doublé d'un filet clair du côté de la lumière.</summary>
            public void Strand(Shape clip, float x0, float y0, float xc, float yc, float x1, float y1, float w = 0.024f, float alpha = 0.75f)
            {
                var line = Lock(x0, y0, w * 0.35f, 0.5f * (x0 + xc), 0.5f * (y0 + yc), 0.25f * x0 + 0.5f * xc + 0.25f * x1, 0.25f * y0 + 0.5f * yc + 0.25f * y1, w, 4);
                line = Shape.Union(line, Lock(0.25f * x0 + 0.5f * xc + 0.25f * x1, 0.25f * y0 + 0.5f * yc + 0.25f * y1, w, 0.5f * (x1 + xc), 0.5f * (y1 + yc), x1, y1, w * 0.3f, 4));
                Detail(Img, clip, line.Move(-L(w * 1.3f), L(w * 0.9f)), Glow.WithAlpha(0.3f));
                Detail(Img, clip, line, Dark.WithAlpha(alpha));
            }

            /// <summary>Reflet : une bande claire nette qui suit le sens des cheveux.</summary>
            public void Sheen(Shape clip, float x0, float y0, float xc, float yc, float x1, float y1, float w = 0.045f, float alpha = 0.6f)
            {
                var band = Lock(x0, y0, w * 0.55f, xc, yc, x1, y1, w);
                Detail(Img, clip, band, Glow.WithAlpha(alpha), L(0.012f) + 1f);
            }

            /// <summary>Ombre douce posée sur une masse (sous une mèche, vers la nuque).</summary>
            public void Shadow(Shape clip, Shape region, float alpha = 0.5f, float soft = 0.08f) =>
                Img.FillClipped(clip, region, Hair.Shadow(0.62f).WithAlpha(alpha), L(soft));
        }

        // ================================================================== Aiguillage

        /// <summary>
        /// Sourcil entièrement recouvert par la coiffure (−1 : celui de gauche à l'image, +1 : celui de droite, 0 : aucun).
        /// Les sourcils sont un calque posé par-dessus les cheveux : celui-là ne doit pas être dessiné.
        /// </summary>
        public static int CoveredBrow(HairStyle hair) => hair == HairStyle.Emo ? -1 : 0;

        /// <summary>Cheveux derrière la tête (calque arrière, avant les oreilles et le visage).</summary>
        static void DrawHairBack(Raster img, HeadDef h, float cx, float cy, float r, Rgba hair, Shape cut)
        {
            var p = new HairPen(img, cx, cy, r, hair, cut);
            switch (h.Hair)
            {
                case HairStyle.Bun: BunBack(p); break;
                case HairStyle.Long: LongBack(p); break;
                case HairStyle.Bangs: BangsBack(p); break;
                case HairStyle.Afro: AfroBack(p); break;
                case HairStyle.Pigtails: PigtailsBack(p); break;
                case HairStyle.Cascade: CascadeBack(img, cx, cy, r, hair, cut); break;
                case HairStyle.Bob: BobBack(p); break;
                case HairStyle.Ponytail: PonytailBack(p); break;
                case HairStyle.SpaceBuns: SpaceBunsBack(p); break;
                case HairStyle.Wavy: WavyBack(p); break;
                case HairStyle.Dreads: DreadsBack(p); break;
                case HairStyle.Emo: EmoBack(p); break;
            }
        }

        /// <summary>Cheveux devant le visage (calque avant).</summary>
        static void DrawHairFront(Raster img, HeadDef h, float cx, float cy, float r, Rgba hair, Shape cut)
        {
            var p = new HairPen(img, cx, cy, r, hair, cut);
            switch (h.Hair)
            {
                case HairStyle.Short: ShortFront(p); break;
                case HairStyle.Spiky: SpikyFront(p); break;
                case HairStyle.Curly: CurlyFront(p); break;
                case HairStyle.Bun: BunFront(p); break;
                case HairStyle.Mohawk: MohawkFront(p); break;
                case HairStyle.Long: LongFront(p); break;
                case HairStyle.Afro: AfroFront(p); break;
                case HairStyle.Pigtails: PigtailsFront(p); break;
                case HairStyle.Swoosh: SwooshFront(p); break;
                case HairStyle.Curls: CurlsFront(p); break;
                case HairStyle.Cascade: CascadeFront(p); break;
                case HairStyle.Bob: BobFront(p); break;
                case HairStyle.Ponytail: PonytailFront(p); break;
                case HairStyle.Buzz: BuzzFront(p); break;
                case HairStyle.SidePart: SidePartFront(p); break;
                case HairStyle.Braids: BraidsFront(p); break;
                case HairStyle.SpaceBuns: SpaceBunsFront(p); break;
                case HairStyle.Bangs: BangsFront(p); break;
                case HairStyle.Wavy: WavyFront(p); break;
                case HairStyle.Quiff: QuiffFront(p); break;
                case HairStyle.Dreads: DreadsFront(p); break;
                case HairStyle.FlatTop: FlatTopFront(p); break;
                case HairStyle.Emo: EmoFront(p); break;
            }
        }

        // ================================================================== Coupes courtes

        /// <summary>Court : coupe de garçon, petite frange en trois mèches balayées vers la droite, épi sur le dessus.</summary>
        static void ShortFront(HairPen p)
        {
            var s = Shape.Subtract(p.Dome(), p.Window(0.82f));
            // Frange : trois mèches pointues qui partent de la raie (à gauche) et retombent sur le front.
            s = Shape.Smooth(s, p.Lock(-0.62f, 0.98f, 0.2f, -0.5f, 0.86f, -0.3f, 0.77f, 0.035f), p.L(0.06f));
            s = Shape.Smooth(s, p.Lock(-0.3f, 1.0f, 0.22f, -0.1f, 0.86f, 0.12f, 0.755f, 0.035f), p.L(0.06f));
            s = Shape.Smooth(s, p.Lock(0.12f, 0.98f, 0.2f, 0.36f, 0.88f, 0.5f, 0.78f, 0.035f), p.L(0.06f));
            // Épi.
            s = Shape.Smooth(s, p.Lock(0.1f, 1.2f, 0.16f, 0.3f, 1.4f, 0.52f, 1.42f, 0.03f), p.L(0.08f));
            s = Shape.Smooth(s, p.Lock(0.3f, 1.14f, 0.16f, 0.52f, 1.3f, 0.72f, 1.27f, 0.03f), p.L(0.08f));
            s = p.Sideburns(s, 0.2f);
            var c = p.Part(s);
            p.Strand(c, -0.5f, 1.22f, -0.56f, 1.0f, -0.42f, 0.84f);
            p.Strand(c, -0.1f, 1.2f, -0.12f, 1.0f, 0.02f, 0.82f);
            p.Strand(c, 0.3f, 1.12f, 0.34f, 0.98f, 0.42f, 0.86f);
            p.Sheen(c, -0.82f, 0.86f, -0.7f, 1.16f, -0.36f, 1.26f);
        }

        /// <summary>Mèche : raie à gauche, une grande mèche balayée qui traverse le front et finit en pointe relevée à droite.</summary>
        static void SwooshFront(HairPen p)
        {
            // Côté gauche, court et plaqué sous la raie.
            var side = p.Blob(-0.9f, 0.14f, -0.9f, 0.14f, -1.0f, 0.42f, -1.03f, 0.78f, -0.88f, 1.1f, -0.4f, 1.28f, -0.3f, 1.0f, -0.52f, 0.94f, -0.72f, 0.74f, -0.8f, 0.48f);
            var c0 = p.Part(side, null, 2f, p.Hair.Shade(0.9f));
            p.Strand(c0, -0.6f, 1.1f, -0.84f, 0.94f, -0.9f, 0.56f, 0.02f);
            // Patte droite.
            p.Part(p.Blob(0.72f, 0.95f, 0.8f, 0.5f, 0.89f, 0.14f, 0.89f, 0.14f, 1.0f, 0.44f, 1.02f, 0.9f), null, 2f, p.Hair.Shade(0.9f));
            // La grande mèche.
            var s = p.Blob(-0.56f, 0.95f, -0.56f, 0.95f, -0.62f, 1.18f, -0.42f, 1.38f, 0.0f, 1.47f, 0.46f, 1.42f, 0.86f, 1.22f, 1.12f, 1.06f, 1.42f, 1.12f, 1.42f, 1.12f,
                1.28f, 0.84f, 1.02f, 0.63f, 0.7f, 0.6f, 0.34f, 0.67f, -0.04f, 0.79f);
            // Sous un chapeau, la pointe relevée est rentrée : rien ne dépasse du bord.
            if (p.Cut != null) s = Shape.Intersect(s, p.Skull(0.07f));
            var c = p.Part(s);
            p.Strand(c, -0.44f, 1.08f, 0.2f, 1.12f, 1.1f, 0.88f, 0.026f);
            p.Strand(c, -0.3f, 0.97f, 0.24f, 0.86f, 0.86f, 0.75f, 0.022f);
            p.Strand(c, -0.3f, 1.26f, 0.3f, 1.34f, 0.92f, 1.06f, 0.022f);
            p.Sheen(c, -0.38f, 1.2f, -0.12f, 1.36f, 0.24f, 1.33f, 0.05f);
        }

        /// <summary>Hérissé : une couronne de pics inégaux tournés vers le haut, un second rang devant, petite frange en pointes.</summary>
        static void SpikyFront(HairPen p)
        {
            var s = p.Blob(-0.89f, 0.3f, -0.89f, 0.3f, -1.0f, 0.5f, -1.02f, 0.8f, -1.2f, 1.2f, -1.2f, 1.2f, -0.94f, 1.14f, -1.0f, 1.5f, -1.0f, 1.5f, -0.64f, 1.32f,
                -0.5f, 1.7f, -0.5f, 1.7f, -0.2f, 1.42f, 0.06f, 1.8f, 0.06f, 1.8f, 0.26f, 1.4f, 0.62f, 1.66f, 0.62f, 1.66f, 0.66f, 1.3f, 1.06f, 1.44f, 1.06f, 1.44f, 0.95f, 1.1f,
                1.2f, 1.14f, 1.2f, 1.14f, 1.02f, 0.78f, 1.0f, 0.5f, 0.89f, 0.3f, 0.89f, 0.3f, 0.81f, 0.58f, 0.74f, 0.84f, 0.52f, 0.77f, 0.52f, 0.77f, 0.36f, 0.92f,
                0.1f, 0.75f, 0.1f, 0.75f, -0.04f, 0.93f, -0.28f, 0.76f, -0.28f, 0.76f, -0.38f, 0.92f, -0.6f, 0.78f, -0.6f, 0.78f, -0.74f, 0.84f, -0.81f, 0.58f);
            // Sous un chapeau, les pics des côtés sont plaqués : rien ne dépasse du bord.
            if (p.Cut != null) s = Shape.Intersect(s, p.Skull(0.07f));
            var c = p.Part(s);
            // Chaque pic a sa nervure, du pied à la pointe.
            p.Strand(c, -0.8f, 1.06f, -0.9f, 1.22f, -0.96f, 1.4f, 0.02f, 0.6f);
            p.Strand(c, -0.46f, 1.26f, -0.5f, 1.42f, -0.5f, 1.6f, 0.02f, 0.6f);
            p.Strand(c, 0.02f, 1.3f, 0.04f, 1.5f, 0.06f, 1.7f, 0.02f, 0.6f);
            p.Strand(c, 0.5f, 1.26f, 0.56f, 1.42f, 0.6f, 1.56f, 0.02f, 0.6f);
            p.Strand(c, 0.84f, 1.06f, 0.94f, 1.2f, 1.02f, 1.36f, 0.02f, 0.6f);
            // Second rang, devant : des pics dessinés par leurs deux arêtes, face éclairée à gauche (pas de pièce rapportée).
            void Pic(float x, float w, float tx, float ty)
            {
                var face = p.Blob(x - w, 0.98f, tx, ty, tx, ty, x + w * 0.1f, 1.0f, x - w * 0.4f, 0.94f);
                Detail(p.Img, c, face, Paint.Linear(p.Glow.WithAlpha(0f), 0, p.Y(0.98f), p.Glow.WithAlpha(0.5f), 0, p.Y(ty)), p.L(0.015f) + 1f);
                var back = p.Blob(x + w * 0.1f, 1.0f, tx, ty, tx, ty, x + w, 0.98f, x + w * 0.5f, 0.94f);
                Detail(p.Img, c, back, Paint.Linear(p.Dark.WithAlpha(0f), 0, p.Y(0.98f), p.Dark.WithAlpha(0.3f), 0, p.Y(ty)), p.L(0.015f) + 1f);
                Detail(p.Img, c, Shape.Union(p.Lock(x - w, 1.0f, 0.008f, x - w * 0.7f, 1.0f + (ty - 1.0f) * 0.5f, tx, ty, 0.02f, 5), p.Lock(tx, ty, 0.02f, x + w * 0.7f, 1.0f + (ty - 1.0f) * 0.5f, x + w, 0.98f, 0.008f, 5)), p.Dark.WithAlpha(0.8f));
            }
            Pic(-0.68f, 0.2f, -0.8f, 1.3f);
            Pic(0.7f, 0.2f, 0.8f, 1.28f);
            Pic(-0.24f, 0.22f, -0.28f, 1.44f);
            Pic(0.24f, 0.22f, 0.32f, 1.42f);
            p.Sheen(c, -0.9f, 0.8f, -0.96f, 0.96f, -0.9f, 1.1f, 0.035f, 0.5f);
        }

        /// <summary>
        /// Tondeuse : la forme commune des coupes rases. La ligne de front (à <paramref name="front"/> au milieu) suit
        /// l'arrondi du crâne, tourne aux tempes et descend en patte effilée devant l'oreille jusqu'à <paramref name="to"/>.
        /// </summary>
        static Shape Shaved(HairPen p, float front, float to = 0.22f)
        {
            float f = front;
            var face = p.Blob(0f, f, 0.3f, f - 0.005f, 0.55f, f - 0.04f, 0.72f, f - 0.14f, 0.8f, f - 0.32f, 0.84f, to + 0.12f, 0.9f, to - 0.04f, 0.9f, to - 0.04f, 1.3f, to - 0.1f, 1.3f, -1f, -1.3f, -1f,
                -1.3f, to - 0.1f, -0.9f, to - 0.04f, -0.9f, to - 0.04f, -0.84f, to + 0.12f, -0.8f, f - 0.32f, -0.72f, f - 0.14f, -0.55f, f - 0.04f, -0.3f, f - 0.005f);
            return Shape.Subtract(p.Skull(0.035f), face);
        }

        /// <summary>Grain du rasé : pointillé de deux tons, régulier, assez gros pour rester lisible en petit.</summary>
        static void Stipple(HairPen p, Shape c, float alpha, uint seed)
        {
            var rng = new GameRng(seed);
            for (int row = 0; row < 10; row++)
                for (int i = -11; i <= 11; i++)
                {
                    float x = (i + (row % 2) * 0.5f) * 0.092f + (rng.NextFloat() - 0.5f) * 0.035f, y = 0.22f + row * 0.09f + (rng.NextFloat() - 0.5f) * 0.03f;
                    bool light = (i + row) % 3 == 0;
                    Detail(p.Img, c, Shape.Circle(p.X(x), p.Y(y), p.L(light ? 0.015f : 0.017f)), (light ? p.Glow : p.Dark).WithAlpha(light ? alpha * 0.8f : alpha));
                }
        }

        /// <summary>Très court : le crâne tondu, ligne de front nette et arrondie, pattes rases devant les oreilles.</summary>
        static void BuzzFront(HairPen p)
        {
            var c = p.Part(Shaved(p, 0.78f), new Toon.Style { Outline = 0.024f, Shade = 0.1f, Soft = 0.12f, Rim = 0f, Specular = false }, 2f, p.Hair.Shade(0.88f));
            Detail(p.Img, c, Shape.Ellipse(p.X(-0.34f), p.Y(0.98f), p.L(0.34f), p.L(0.13f), 24f), p.Glow.WithAlpha(0.4f), p.L(0.14f));
            Stipple(p, c, 0.4f, 11);
        }

        /// <summary>Iroquoise : côtés rasés (la peau se devine), et une crête haute et droite plantée au sommet du crâne.</summary>
        static void MohawkFront(HairPen p)
        {
            var sides = p.Bake(p.Cut == null ? Shaved(p, 0.8f) : Shape.Subtract(Shaved(p, 0.8f), p.Cut));
            Detail(p.Img, sides.Grow(p.L(0.03f)), Shape.Subtract(sides.Grow(p.L(0.03f)), sides), p.Hair.Outline().WithAlpha(0.75f));
            p.Img.Fill(sides, p.Hair.Shade(0.72f).WithAlpha(0.6f));
            Stipple(p, sides, 0.45f, 5);
            if (p.Cut != null) return; // toute la crête est rentrée sous le chapeau
            // La crête : une bande dressée, plus large en haut, aux mèches taillées en pointes qui penchent un peu à droite.
            var s = p.Blob(0f, 0.84f, -0.25f, 0.9f, -0.35f, 1.1f, -0.4f, 1.28f, -0.5f, 1.5f, -0.5f, 1.5f, -0.3f, 1.48f, -0.3f, 1.7f, -0.3f, 1.7f, -0.12f, 1.56f, 0.04f, 1.82f, 0.04f, 1.82f,
                0.16f, 1.58f, 0.38f, 1.73f, 0.38f, 1.73f, 0.36f, 1.5f, 0.58f, 1.52f, 0.58f, 1.52f, 0.43f, 1.28f, 0.36f, 1.1f, 0.25f, 0.9f);
            var c = p.Part(s);
            p.Shadow(c, Shape.Oval(p.X(0f), p.Y(0.86f), p.L(0.4f), p.L(0.2f)), 0.45f, 0.14f);
            p.Strand(c, -0.14f, 0.96f, -0.2f, 1.26f, -0.26f, 1.56f, 0.026f);
            p.Strand(c, -0.02f, 0.96f, -0.02f, 1.3f, 0.02f, 1.68f, 0.026f);
            p.Strand(c, 0.12f, 0.96f, 0.18f, 1.26f, 0.3f, 1.6f, 0.026f);
            p.Sheen(c, -0.24f, 1.04f, -0.3f, 1.24f, -0.4f, 1.42f, 0.04f);
            p.Sheen(c, -0.12f, 1.42f, -0.15f, 1.52f, -0.22f, 1.62f, 0.026f, 0.5f);
        }

        /// <summary>Côtés courts et dégradés, sous un gros volume (raie sur le côté, banane, brosse).</summary>
        static void FadedSides(HairPen p, float to = 0.18f)
        {
            var s = Shape.Subtract(Shape.Intersect(p.Skull(0.05f), Shape.HalfPlane(0, -1, -p.Y(0.42f))), p.Window(0.86f, 0.79f, 0.3f));
            s = p.Sideburns(s, to, 0.095f);
            var c = p.Part(s, null, 2f, p.Hair.Shade(0.8f));
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 4; i++)
                    Detail(p.Img, c, Shape.Tapered(p.X(sd * (0.9f - i * 0.012f)), p.Y(0.46f + i * 0.12f), p.L(0.012f), p.X(sd * (0.99f - i * 0.05f)), p.Y(0.42f + i * 0.12f), p.L(0.005f)), p.Dark.WithAlpha(0.45f));
        }

        /// <summary>Raie sur le côté : coupe soignée, volume lisse peigné vers la droite, raie nette à gauche.</summary>
        static void SidePartFront(HairPen p)
        {
            FadedSides(p);
            // Petit pan à gauche de la raie.
            var left = p.Part(p.Blob(-0.5f, 0.92f, -0.5f, 0.92f, -0.74f, 0.82f, -0.88f, 0.62f, -1.0f, 0.68f, -1.03f, 0.92f, -0.86f, 1.16f, -0.5f, 1.3f, -0.4f, 1.2f));
            p.Strand(left, -0.56f, 1.16f, -0.8f, 1.06f, -0.93f, 0.8f, 0.02f);
            // Grand volume à droite.
            var s = p.Blob(-0.5f, 0.9f, -0.5f, 0.9f, -0.5f, 1.16f, -0.36f, 1.36f, 0.06f, 1.46f, 0.52f, 1.4f, 0.88f, 1.18f, 1.05f, 0.86f, 0.98f, 0.62f, 0.8f, 0.66f, 0.5f, 0.76f, 0.1f, 0.79f, -0.24f, 0.8f);
            var c = p.Part(s);
            p.Strand(c, -0.36f, 1.0f, 0.2f, 1.08f, 0.88f, 0.78f, 0.024f);
            p.Strand(c, -0.34f, 1.16f, 0.36f, 1.28f, 0.92f, 0.96f, 0.024f);
            p.Strand(c, -0.26f, 0.88f, 0.14f, 0.92f, 0.54f, 0.84f, 0.018f);
            p.Sheen(c, -0.3f, 1.25f, 0.02f, 1.4f, 0.42f, 1.31f, 0.05f);
        }

        /// <summary>Banane : un gros rouleau de cheveux relevé au-dessus du front, côtés courts.</summary>
        static void QuiffFront(HairPen p)
        {
            FadedSides(p);
            var s = p.Blob(-0.7f, 0.82f, -0.86f, 0.98f, -0.94f, 1.24f, -0.78f, 1.52f, -0.4f, 1.7f, 0.1f, 1.78f, 0.56f, 1.72f, 0.92f, 1.5f, 1.0f, 1.2f, 0.9f, 0.94f, 0.72f, 0.8f,
                0.4f, 0.8f, 0f, 0.84f, -0.4f, 0.8f);
            var c = p.Part(s);
            // Le rouleau : une grande mèche qui monte du front et s'enroule vers la droite.
            Detail(p.Img, c, p.Blob(-0.62f, 0.84f, -0.72f, 1.06f, -0.42f, 1.3f, 0.1f, 1.38f, 0.56f, 1.3f, 0.78f, 1.08f, 0.7f, 0.84f, 0.3f, 0.84f, -0.2f, 0.86f), p.Dark.WithAlpha(0.28f), p.L(0.1f));
            p.Strand(c, -0.74f, 1.02f, -0.5f, 1.5f, 0.2f, 1.52f, 0.028f);
            p.Strand(c, -0.5f, 0.92f, -0.34f, 1.28f, 0.24f, 1.31f, 0.028f);
            p.Strand(c, -0.2f, 0.9f, -0.08f, 1.1f, 0.24f, 1.12f, 0.026f);
            Detail(p.Img, c, p.Line(0.012f, 0.03f, HairPen.Spiral(0.44f, 1.26f, 0.42f, 0.12f, 60f, -1.1f, 18)), p.Dark.WithAlpha(0.75f));
            p.Sheen(c, -0.8f, 1.2f, -0.66f, 1.52f, -0.24f, 1.63f, 0.055f);
            p.Sheen(c, -0.52f, 1.14f, -0.42f, 1.32f, -0.12f, 1.4f, 0.03f, 0.45f);
        }

        /// <summary>Brosse : dessus taillé bien plat, arêtes nettes, côtés courts dégradés.</summary>
        static void FlatTopFront(HairPen p)
        {
            FadedSides(p);
            // Dessus : une surface plate vue légèrement par-dessus, puis la face avant.
            var s = p.Blob(-0.82f, 0.8f, -0.9f, 1.0f, -0.94f, 1.3f, -0.95f, 1.5f, -0.95f, 1.5f, -0.5f, 1.56f, 0f, 1.58f, 0.5f, 1.56f, 0.95f, 1.5f, 0.95f, 1.5f, 0.94f, 1.3f, 0.9f, 1.0f, 0.82f, 0.8f,
                0.4f, 0.86f, 0f, 0.88f, -0.4f, 0.86f);
            var c = p.Part(s);
            var top = Shape.Subtract(c, Shape.Oval(p.X(0f), p.Y(0.5f), p.L(1.9f), p.L(0.93f)));
            Detail(p.Img, c, top, p.Glow.WithAlpha(0.4f));
            // Poils dressés : traits verticaux courts, serrés, qui partent du dessus et de la ligne de front.
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 0.165f, len = i % 2 == 0 ? 0.22f : 0.14f, lean = x * 0.1f;
                Detail(p.Img, c, Shape.Tapered(p.X(x + lean), p.Y(1.4f), p.L(0.016f), p.X(x), p.Y(1.4f - len), p.L(0.005f)), p.Dark.WithAlpha(0.6f));
                Detail(p.Img, c, Shape.Tapered(p.X(x * 0.92f + 0.07f), p.Y(0.88f), p.L(0.016f), p.X(x * 0.95f + 0.07f + lean * 0.4f), p.Y(0.9f + len * 0.9f), p.L(0.005f)), p.Dark.WithAlpha(0.45f));
            }
            p.Sheen(c, -0.8f, 1.02f, -0.86f, 1.2f, -0.86f, 1.38f, 0.045f);
        }

        // ================================================================== Boucles

        /// <summary>Frisé : un nuage de cheveux serrés, haut sur la tête, aux bords ronds et réguliers.</summary>
        static void CurlyFront(HairPen p)
        {
            var s = Shape.Union(Shape.Oval(p.X(0f), p.Y(1.12f), p.L(0.86f), p.L(0.5f)), Shape.Box(p.X(0f), p.Y(0.92f), p.L(0.8f), p.L(0.1f), p.L(0.06f)));
            void B(float x, float y, float rad) => s = Shape.Union(s, Shape.Circle(p.X(x), p.Y(y), p.L(rad)));
            for (int i = 0; i < 9; i++)
            {
                double a = (188 - i * 24.5) * Math.PI / 180;
                B((float)Math.Cos(a) * 0.86f, 1.08f + (float)Math.Sin(a) * 0.5f, 0.24f);
            }
            for (int i = -3; i <= 3; i++) B(i * 0.235f, 0.89f - 0.008f * i * i, 0.13f);
            for (int sd = -1; sd <= 1; sd += 2) { B(sd * 0.92f, 0.72f, 0.18f); B(sd * 0.95f, 0.46f, 0.14f); B(sd * 0.92f, 0.25f, 0.09f); }
            var c = p.Part(s);
            // Frisettes : petits crochets sombres et leur reflet, en quinconce.
            for (int row = 0; row < 4; row++)
                for (int i = -3; i <= 3; i++)
                {
                    float x = (i + (row % 2) * 0.5f) * (0.27f - row * 0.018f), y = 0.92f + row * 0.18f - 0.02f * i * i;
                    if (Math.Abs(x) > 0.86f) continue;
                    float rot = 40f * ((i + row) % 3);
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.06f), 190f + rot, 385f + rot, p.L(0.034f)), p.Dark.WithAlpha(0.6f));
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.075f), 80f + rot * 0.5f, 165f + rot * 0.5f, p.L(0.026f)), p.Glow.WithAlpha(0.45f));
                }
            p.Sheen(c, -0.88f, 1.16f, -0.74f, 1.44f, -0.42f, 1.55f, 0.05f, 0.5f);
        }

        /// <summary>Boucles : de grosses boucles rondes et brillantes, une par une, jusque devant les oreilles.</summary>
        static void CurlsFront(HairPen p)
        {
            // Fond sombre entre les boucles.
            p.Part(Shape.Subtract(Shape.Oval(p.X(0f), p.Y(0.92f), p.L(0.98f), p.L(0.46f)), p.Window(0.84f, 0.78f, 0.3f)), null, 2f, p.Hair.Shade(0.6f));
            var set = new[]
            {
                (-0.4f, 1.34f, 0.22f), (0.04f, 1.42f, 0.24f), (0.46f, 1.32f, 0.22f), (-0.76f, 1.1f, 0.22f), (0.8f, 1.08f, 0.22f),
                (-0.93f, 0.76f, 0.2f), (0.94f, 0.74f, 0.2f), (-0.18f, 1.14f, 0.24f), (0.28f, 1.12f, 0.24f), (-0.96f, 0.44f, 0.16f), (0.96f, 0.42f, 0.16f),
                (-0.58f, 0.9f, 0.2f), (0.6f, 0.9f, 0.2f), (-0.2f, 0.87f, 0.18f), (0.2f, 0.85f, 0.2f), (-0.93f, 0.2f, 0.11f), (0.93f, 0.18f, 0.11f),
            };
            for (int i = 0; i < set.Length; i++)
                p.Curl(set[i].Item1, set[i].Item2, set[i].Item3, 40f + i * 70f, i % 2 == 0 ? 1 : -1);
        }

        /// <summary>Afro : une grande boule derrière la tête…</summary>
        static void AfroBack(HairPen p)
        {
            var s = Shape.Circle(p.X(0f), p.Y(0.42f), p.L(1.24f));
            for (int i = 0; i < 22; i++)
            {
                double a = i * 2 * Math.PI / 22;
                s = Shape.Union(s, Shape.Circle(p.X((float)Math.Cos(a) * 1.22f), p.Y(0.42f + (float)Math.Sin(a) * 1.22f), p.L(0.17f)));
            }
            var c = p.Part(s, new Toon.Style { Outline = 0.03f, Shade = 0.11f, Soft = 0.1f, Rim = 0.035f, RimOpacity = 0.3f, Specular = false });
            // Texture : petites boucles en couronne.
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 18; i++)
                {
                    double a = (i + ring * 0.5) * 2 * Math.PI / 18;
                    float d = 1.22f - ring * 0.2f, x = (float)Math.Cos(a) * d, y = 0.42f + (float)Math.Sin(a) * d;
                    float deg = (float)(a * 180 / Math.PI);
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.06f), deg + 100f, deg + 290f, p.L(0.032f)), p.Dark.WithAlpha(0.5f));
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.078f), 90f, 165f, p.L(0.024f)), p.Glow.WithAlpha(0.35f));
                }
        }

        /// <summary>… et, devant, la ligne de front arrondie qui se fond dans la boule.</summary>
        static void AfroFront(HairPen p)
        {
            Shape s = Shape.Subtract(Shape.Oval(p.X(0f), p.Y(1.02f), p.L(1.0f), p.L(0.56f)), p.Window(0.84f, 0.8f, 0.5f));
            for (int i = -4; i <= 4; i++)
            {
                double a = (90 - i * 19) * Math.PI / 180;
                s = Shape.Union(s, Shape.Circle(p.X((float)Math.Cos(a) * 0.88f), p.Y(0.1f + (float)Math.Sin(a) * 0.82f), p.L(0.125f)));
            }
            var ends = new System.Collections.Generic.List<(float, float)>();
            for (int i = -4; i <= 4; i++)
            {
                if (Math.Abs(i) < 3) continue;
                double a = (90 - i * 19) * Math.PI / 180;
                ends.Add(((float)Math.Cos(a) * 0.88f, 0.1f + (float)Math.Sin(a) * 0.82f));
            }
            // Pas de trait en haut : seul le bord du front est cerné, le dessus se fond dans la boule de derrière.
            var c = p.Bake(p.Cut == null ? s : Shape.Subtract(s, p.Cut));
            var low = Shape.HalfPlane(0, 1, p.Y(1.02f));
            p.Img.Fill(Shape.Intersect(c.Grow(p.L(0.055f)), low), p.Hair.Outline());
            // Opaque sur le front, la couleur s'efface vers le haut : aucune limite visible avec la boule.
            p.Img.Fill(c, Paint.Linear(p.Hair, 0, p.Y(1.0f), p.Hair.WithAlpha(0f), 0, p.Y(1.4f)));
            p.Shadow(c, Shape.Box(p.X(0f), p.Y(0.74f), p.L(1.2f), p.L(0.1f), 0f), 0.35f, 0.1f);
            // Les boucles des tempes ont leur frisette et leur éclat, comme les autres.
            foreach (var (bx, by) in ends)
            {
                Detail(p.Img, c, Shape.Arc(p.X(bx), p.Y(by), p.L(0.055f), 200f, 400f, p.L(0.03f)), p.Dark.WithAlpha(0.5f));
                Detail(p.Img, c, Shape.Arc(p.X(bx), p.Y(by), p.L(0.085f), 95f, 165f, p.L(0.024f)), p.Glow.WithAlpha(0.45f));
            }
            for (int row = 0; row < 3; row++)
                for (int i = -3; i <= 3; i++)
                {
                    float x = (i + (row % 2) * 0.5f) * 0.26f, y = 0.98f + row * 0.18f - 0.025f * i * i;
                    if (Math.Abs(x) > 0.82f) continue;
                    float rot = 50f * ((i + row + 9) % 3);
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.06f), 190f + rot, 380f + rot, p.L(0.032f)), p.Dark.WithAlpha(0.5f));
                    Detail(p.Img, c, Shape.Arc(p.X(x), p.Y(y), p.L(0.078f), 90f, 165f, p.L(0.024f)), p.Glow.WithAlpha(0.35f));
                }
        }

        // ================================================================== Cheveux attachés

        /// <summary>Cheveux tirés : ils épousent le crâne, front dégagé en arc, petites pattes fines.</summary>
        static Shape Slick(HairPen p, float front = 0.84f, float top = 1.24f, float peak = 0f)
        {
            var s = Shape.Subtract(p.Dome(top, 1.02f, 0.62f), p.Window(front, 0.82f, 0.52f));
            if (peak > 0f) s = Shape.Smooth(s, p.Lock(0f, front + 0.12f, 0.16f, 0f, front, 0f, front - peak, 0.02f), p.L(0.1f));
            return p.Sideburns(s, 0.16f, 0.07f);
        }

        /// <summary>Chignon : la boule enroulée, haut derrière la tête.</summary>
        static void BunBack(HairPen p)
        {
            var c = p.Part(Shape.Oval(p.X(0f), p.Y(1.42f), p.L(0.42f), p.L(0.39f)), new Toon.Style { Outline = 0.055f, Shade = 0.14f, Soft = 0.14f, Rim = 0.06f, RimOpacity = 0.5f, Specular = false }, 1f);
            Detail(p.Img, c, p.Line(0.014f, 0.028f, HairPen.Spiral(0.02f, 1.44f, 0.36f, 0.08f, 215f, -1.35f, 22)), p.Dark.WithAlpha(0.75f));
            p.Sheen(c, -0.3f, 1.42f, -0.28f, 1.62f, -0.06f, 1.72f, 0.04f);
        }

        static void BunFront(HairPen p)
        {
            var c = p.Part(Slick(p));
            // Toutes les mèches montent vers le chignon.
            p.Strand(c, -0.94f, 0.56f, -0.86f, 0.98f, -0.22f, 1.18f);
            p.Strand(c, -0.6f, 0.82f, -0.46f, 1.0f, -0.12f, 1.18f, 0.022f);
            p.Strand(c, 0.0f, 0.88f, 0.0f, 1.0f, 0f, 1.16f, 0.02f);
            p.Strand(c, 0.6f, 0.82f, 0.46f, 1.0f, 0.12f, 1.18f, 0.022f);
            p.Strand(c, 0.94f, 0.56f, 0.86f, 0.98f, 0.22f, 1.18f);
            p.Sheen(c, -0.8f, 0.84f, -0.66f, 1.02f, -0.36f, 1.12f, 0.045f);
            if (p.Cut == null) p.Tie(0f, 1.2f, 0.3f, 0.09f);
        }

        /// <summary>Queue de cheval : haute, elle part du sommet, s'arrondit à droite et finit en pointe souple.</summary>
        static void PonytailBack(HairPen p)
        {
            Shape s;
            if (p.Cut != null)
            {
                // Sous un chapeau : la queue est basse et passe derrière l'oreille.
                s = p.Blob(0.7f, 0.5f, 0.96f, 0.62f, 1.24f, 0.4f, 1.42f, 0.0f, 1.42f, -0.4f, 1.24f, -0.78f, 1.24f, -0.78f, 1.18f, -0.42f, 1.0f, -0.1f, 0.76f, 0.1f);
                var b = p.Part(s);
                p.Strand(b, 0.96f, 0.42f, 1.24f, 0.2f, 1.26f, -0.5f);
                p.Sheen(b, 1.2f, 0.32f, 1.34f, 0.1f, 1.34f, -0.2f, 0.035f);
                return;
            }
            s = p.Blob(0.34f, 1.18f, 0.44f, 1.5f, 0.8f, 1.66f, 1.2f, 1.52f, 1.46f, 1.12f, 1.5f, 0.6f, 1.38f, 0.12f, 1.42f, -0.3f, 1.5f, -0.5f, 1.5f, -0.5f, 1.2f, -0.34f, 1.02f, 0.02f, 1.06f, 0.44f, 1.02f, 0.86f, 0.74f, 1.06f);
            var c = p.Part(s);
            p.Strand(c, 0.62f, 1.3f, 1.2f, 1.34f, 1.24f, 0.5f, 0.028f);
            p.Strand(c, 1.24f, 0.62f, 1.18f, 0.1f, 1.36f, -0.36f, 0.026f);
            p.Strand(c, 0.7f, 1.46f, 1.36f, 1.5f, 1.38f, 0.68f, 0.024f);
            p.Sheen(c, 0.62f, 1.54f, 0.86f, 1.62f, 1.1f, 1.46f, 0.04f);
        }

        static void PonytailFront(HairPen p)
        {
            var c = p.Part(Slick(p, 0.84f, 1.26f));
            p.Strand(c, -0.92f, 0.54f, -0.86f, 1.02f, 0.2f, 1.2f);
            p.Strand(c, -0.64f, 0.84f, -0.3f, 1.06f, 0.26f, 1.14f, 0.022f);
            p.Strand(c, -0.1f, 0.88f, 0.1f, 1.0f, 0.34f, 1.08f, 0.02f);
            p.Strand(c, 0.94f, 0.56f, 0.86f, 0.86f, 0.62f, 1.04f, 0.022f);
            p.Sheen(c, -0.76f, 0.92f, -0.54f, 1.1f, -0.14f, 1.17f, 0.045f);
            if (p.Cut == null) p.Tie(0.5f, 1.17f, 0.23f, 0.11f, -34f);
        }

        /// <summary>Raie au milieu, dessinée du front au sommet.</summary>
        static void CentrePart(HairPen p, Shape c, float from = 0.8f, float to = 1.26f)
        {
            Detail(p.Img, c, Shape.Tapered(p.X(0f), p.Y(from), p.L(0.03f), p.X(0f), p.Y(to), p.L(0.012f)), p.Dark.WithAlpha(0.8f));
        }

        /// <summary>Cheveux partagés au milieu et tirés de chaque côté vers une attache en (±ax, ay).</summary>
        static Shape Parted(HairPen p, float ax, float ay, float top = 1.26f)
        {
            // Deux pans bombés, la raie creuse un petit V au sommet et remonte sur le front.
            Shape s = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var pan = p.Blob(0f, 0.94f, 0f, 0.94f, sd * 0.36f, 0.8f, sd * 0.68f, 0.64f, sd * 0.82f, 0.36f, sd * 0.86f, 0.16f, sd * 0.86f, 0.16f, sd * 0.98f, 0.4f, sd * 1.04f, 0.72f,
                    sd * 0.88f, 1.04f, sd * 0.5f, top, sd * 0.14f, top + 0.02f, 0f, top - 0.04f, 0f, top - 0.04f);
                s = s == null ? pan : Shape.Union(s, pan);
            }
            var c = p.Part(s);
            CentrePart(p, c, 0.92f, top - 0.05f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                p.Strand(c, sd * 0.12f, 1.16f, sd * 0.6f, 1.12f, sd * ax, ay + 0.06f, 0.024f);
                p.Strand(c, sd * 0.16f, 0.98f, sd * 0.56f, 0.88f, sd * (ax - 0.04f), ay, 0.022f);
            }
            p.Sheen(c, -0.8f, 0.92f, -0.62f, 1.1f, -0.28f, 1.17f, 0.045f);
            p.Sheen(c, 0.2f, 1.1f, 0.36f, 1.1f, 0.5f, 1.02f, 0.03f, 0.45f);
            return c;
        }

        /// <summary>Couettes : deux grosses couettes bombées, attachées au-dessus des oreilles.</summary>
        static void PigtailsBack(HairPen p)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var c = p.Part(p.Blob(sd * 0.86f, 0.62f, sd * 1.04f, 0.92f, sd * 1.36f, 0.94f, sd * 1.56f, 0.6f, sd * 1.54f, 0.12f, sd * 1.36f, -0.26f, sd * 1.12f, -0.58f, sd * 1.12f, -0.58f,
                    sd * 1.1f, -0.2f, sd * 0.98f, 0.1f, sd * 0.96f, 0.36f));
                p.Strand(c, sd * 1.06f, 0.66f, sd * 1.36f, 0.5f, sd * 1.24f, -0.26f, 0.028f);
                p.Strand(c, sd * 1.12f, 0.76f, sd * 1.52f, 0.62f, sd * 1.42f, 0.02f, 0.024f);
                p.Sheen(c, sd * 1.2f - 0.02f, 0.8f, sd * 1.36f - 0.02f, 0.78f, sd * 1.44f - 0.04f, 0.5f, 0.04f);
            }
        }

        static void PigtailsFront(HairPen p)
        {
            Parted(p, 0.92f, 0.66f);
            for (int sd = -1; sd <= 1; sd += 2) p.Tie(sd * 1.0f, 0.66f, 0.1f, 0.18f, sd * -12f);
        }

        /// <summary>Nattes : deux tresses qui partent des tempes et descendent devant les oreilles.</summary>
        static void BraidsFront(HairPen p)
        {
            var c = Parted(p, 0.94f, 0.3f);
            var knot = new Toon.Style { Outline = 0.045f, Shade = 0.12f, Soft = 0.1f, Rim = 0.05f, RimOpacity = 0.5f, Specular = false };
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // Pointe sous l'élastique.
                p.Part(p.Blob(sd * 1.04f, -1.12f, sd * 0.94f, -1.3f, sd * 1.06f, -1.46f, sd * 1.06f, -1.46f, sd * 1.2f, -1.3f, sd * 1.13f, -1.12f), knot, 0.8f);
                // Maillons en V : une moitié à gauche, une moitié à droite, de haut en bas.
                const int links = 6;
                for (int i = links - 1; i >= 0; i--)
                {
                    float t = i / (float)(links - 1), y = 0.34f - i * 0.262f, x = sd * (0.99f + 0.09f * t), w = 0.2f - 0.045f * t;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        if (k * sd < 0 == (i % 2 == 0)) continue;
                        Knot(k);
                    }
                    Knot(sd * (i % 2 == 0 ? -1 : 1));
                    void Knot(int k)
                    {
                        var m = p.Part(Shape.Oval(p.X(x + k * w * 0.42f), p.Y(y), p.L(w * 0.78f), p.L(0.155f), k * 34f), knot, 0.8f);
                        p.Strand(m, x + k * w * 0.95f, y + 0.09f, x + k * w * 0.4f, y + 0.02f, x - k * w * 0.05f, y - 0.09f, 0.014f, 0.55f);
                    }
                }
                p.Tie(sd * 1.085f, -1.13f, 0.12f, 0.08f, 0f);
            }
        }

        /// <summary>Macarons : deux chignons ronds enroulés en haut de la tête, deux mèches fines qui encadrent le visage.</summary>
        static void SpaceBunsBack(HairPen p)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var c = p.Part(Shape.Circle(p.X(sd * 0.78f), p.Y(1.34f), p.L(0.37f)), new Toon.Style { Outline = 0.055f, Shade = 0.14f, Soft = 0.14f, Rim = 0.06f, RimOpacity = 0.5f, Specular = false }, 1f);
                Detail(p.Img, c, p.Line(0.014f, 0.028f, HairPen.Spiral(sd * 0.79f, 1.35f, 0.32f, 0.07f, sd > 0 ? 250f : -70f, 1.35f * -sd, 22)), p.Dark.WithAlpha(0.75f));
                p.Sheen(c, sd * 0.78f - 0.27f, 1.36f, sd * 0.78f - 0.24f, 1.54f, sd * 0.78f - 0.04f, 1.61f, 0.036f);
            }
        }

        static void SpaceBunsFront(HairPen p)
        {
            Parted(p, 0.62f, 1.0f);
            if (p.Cut == null) for (int sd = -1; sd <= 1; sd += 2) p.Tie(sd * 0.64f, 1.13f, 0.21f, 0.075f, sd * -38f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var m = p.Part(p.Blob(sd * 0.7f, 0.68f, sd * 0.86f, 0.74f, sd * 1.0f, 0.5f, sd * 1.02f, 0.14f, sd * 0.92f, -0.2f, sd * 0.84f, -0.32f, sd * 0.84f, -0.32f, sd * 0.86f, 0.0f, sd * 0.8f, 0.34f), p.Tuft);
                p.Strand(m, sd * 0.84f, 0.56f, sd * 0.96f, 0.26f, sd * 0.89f, -0.1f, 0.018f);
            }
        }

        // ================================================================== Cheveux longs

        /// <summary>Longs : une masse lisse qui descend sous le menton.</summary>
        static void LongBack(HairPen p)
        {
            var c = p.Part(p.Blob(-1.1f, 0.6f, -0.7f, 1.16f, 0f, 1.3f, 0.7f, 1.16f, 1.1f, 0.6f, 1.2f, 0f, 1.24f, -0.6f, 1.22f, -1.12f, 1.0f, -1.26f, 0.5f, -1.2f, 0f, -1.24f, -0.5f, -1.2f, -1.0f, -1.26f, -1.22f, -1.12f, -1.24f, -0.6f, -1.2f, 0f),
                null, 2f, p.Hair.Shade(0.8f));
            for (int i = -3; i <= 3; i++) p.Strand(c, i * 0.24f, -0.8f, i * 0.26f, -1.0f, i * 0.27f, -1.18f, 0.018f, 0.5f);
        }

        static void LongFront(HairPen p)
        {
            Shape s = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var pan = p.Blob(0f, 1.0f, 0f, 1.0f, sd * 0.32f, 0.84f, sd * 0.62f, 0.62f, sd * 0.8f, 0.28f, sd * 0.85f, -0.2f, sd * 0.84f, -0.66f, sd * 0.94f, -1.14f, sd * 0.94f, -1.14f,
                    sd * 1.16f, -0.98f, sd * 1.24f, -0.5f, sd * 1.21f, 0.06f, sd * 1.12f, 0.6f, sd * 0.88f, 1.06f, sd * 0.48f, 1.32f, sd * 0.12f, 1.36f, 0f, 1.3f, 0f, 1.3f);
                s = s == null ? pan : Shape.Union(s, pan);
            }
            var c = p.Part(s);
            CentrePart(p, c, 0.98f, 1.28f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                p.Strand(c, sd * 0.1f, 1.18f, sd * 0.96f, 1.06f, sd * 1.05f, 0.1f, 0.026f);
                p.Strand(c, sd * 0.2f, 1.0f, sd * 0.8f, 0.72f, sd * 0.93f, 0.0f, 0.022f);
                p.Strand(c, sd * 1.12f, 0.2f, sd * 1.14f, -0.4f, sd * 1.06f, -0.9f, 0.022f);
                p.Strand(c, sd * 0.95f, -0.2f, sd * 0.94f, -0.6f, sd * 0.98f, -1.0f, 0.02f);
            }
            p.Sheen(c, -0.98f, 0.64f, -0.8f, 1.06f, -0.36f, 1.23f, 0.05f);
            p.Sheen(c, 0.26f, 1.2f, 0.5f, 1.17f, 0.68f, 1.02f, 0.035f, 0.5f);
        }

        /// <summary>Frange : cheveux raides et longs, coupés net.</summary>
        static void BangsBack(HairPen p)
        {
            var c = p.Part(p.Blob(-1.12f, 0.6f, -0.7f, 1.16f, 0f, 1.3f, 0.7f, 1.16f, 1.12f, 0.6f, 1.2f, 0f, 1.22f, -0.6f, 1.22f, -1.06f, 1.22f, -1.06f, 0.6f, -1.14f, 0f, -1.16f, -0.6f, -1.14f, -1.22f, -1.06f, -1.22f, -1.06f, -1.22f, -0.6f, -1.2f, 0f),
                null, 2f, p.Hair.Shade(0.8f));
            for (int i = -3; i <= 3; i++) p.Strand(c, i * 0.25f, -0.8f, i * 0.255f, -1.0f, i * 0.26f, -1.12f, 0.018f, 0.5f);
        }

        static void BangsFront(HairPen p)
        {
            // Pans raides devant les oreilles.
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var m = p.Part(p.Blob(sd * 0.74f, 0.9f, sd * 0.8f, 0.4f, sd * 0.84f, -0.1f, sd * 0.84f, -0.72f, sd * 0.84f, -0.72f, sd * 1.02f, -0.78f, sd * 1.21f, -0.72f, sd * 1.21f, -0.72f, sd * 1.2f, 0f, sd * 1.12f, 0.6f, sd * 0.94f, 1.0f));
                p.Strand(m, sd * 0.94f, 0.6f, sd * 0.98f, 0.0f, sd * 0.97f, -0.66f, 0.02f);
                p.Strand(m, sd * 1.06f, 0.5f, sd * 1.11f, 0.0f, sd * 1.1f, -0.66f, 0.02f);
            }
            // Dôme et frange droite, au ras des sourcils.
            var s = p.Blob(-0.86f, 0.7f, -0.86f, 0.7f, -1.02f, 0.76f, -0.96f, 1.0f, -0.6f, 1.28f, 0f, 1.37f, 0.6f, 1.28f, 0.96f, 1.0f, 1.02f, 0.76f, 0.86f, 0.7f, 0.86f, 0.7f, 0.45f, 0.765f, 0f, 0.78f, -0.45f, 0.765f);
            var c = p.Part(s);
            for (int i = -3; i <= 3; i++)
                p.Strand(c, i * 0.09f, 1.22f - 0.012f * i * i, i * 0.24f, 1.06f, i * 0.235f, 0.78f, 0.02f, 0.65f);
            // Anneau de lumière des cheveux raides.
            for (int i = -3; i <= 2; i++)
                p.Sheen(c, (i + 0.28f) * 0.245f, 1.0f - 0.012f * i * i, (i + 0.5f) * 0.245f, 1.03f - 0.012f * i * i, (i + 0.72f) * 0.245f, 1.0f - 0.012f * i * i, 0.05f, 0.5f);
        }

        /// <summary>Carré : une cloche ronde qui rentre sous la mâchoire.</summary>
        static void BobBack(HairPen p)
        {
            var c = p.Part(p.Blob(-1.14f, 0.5f, -0.7f, 1.16f, 0f, 1.3f, 0.7f, 1.16f, 1.14f, 0.5f, 1.26f, 0f, 1.2f, -0.44f, 0.9f, -0.72f, 0.4f, -0.78f, 0f, -0.8f, -0.4f, -0.78f, -0.9f, -0.72f, -1.2f, -0.44f, -1.26f, 0f),
                null, 2f, p.Hair.Shade(0.72f));
        }

        static void BobFront(HairPen p)
        {
            // Pan gauche, puis pan droit avec la frange balayée depuis la raie (à gauche).
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var m = p.Part(p.Blob(sd * 0.7f, 0.94f, sd * 0.82f, 0.42f, sd * 0.88f, 0.0f, sd * 0.84f, -0.4f, sd * 0.7f, -0.7f, sd * 0.7f, -0.7f, sd * 1.0f, -0.72f, sd * 1.22f, -0.46f, sd * 1.29f, 0f, sd * 1.2f, 0.5f, sd * 0.96f, 0.98f));
                p.Strand(m, sd * 0.98f, 0.66f, sd * 1.12f, 0.0f, sd * 0.92f, -0.6f, 0.024f);
                p.Strand(m, sd * 1.08f, 0.6f, sd * 1.26f, 0.0f, sd * 1.08f, -0.54f, 0.02f);
                p.Sheen(m, sd * 1.06f, 0.18f, sd * 1.11f, 0.04f, sd * 1.09f, -0.12f, 0.045f, 0.45f);
            }
            var left = p.Part(p.Blob(-0.44f, 1.0f, -0.44f, 1.0f, -0.62f, 0.86f, -0.8f, 0.56f, -0.92f, 0.36f, -0.92f, 0.36f, -1.1f, 0.62f, -1.0f, 0.98f, -0.72f, 1.24f, -0.36f, 1.33f, -0.34f, 1.1f));
            p.Strand(left, -0.5f, 1.16f, -0.86f, 1.04f, -0.94f, 0.6f, 0.022f);
            p.Sheen(left, -0.94f, 0.78f, -0.86f, 1.04f, -0.6f, 1.17f, 0.045f);
            var s = p.Blob(-0.46f, 0.98f, -0.46f, 0.98f, -0.46f, 1.2f, -0.3f, 1.36f, 0.1f, 1.4f, 0.56f, 1.3f, 0.94f, 1.02f, 1.12f, 0.6f, 0.94f, 0.3f, 0.94f, 0.3f, 0.82f, 0.52f, 0.54f, 0.68f, 0.16f, 0.78f, -0.18f, 0.88f);
            var c = p.Part(s);
            p.Strand(c, -0.32f, 1.06f, 0.36f, 1.06f, 0.92f, 0.52f, 0.024f);
            p.Strand(c, -0.28f, 1.22f, 0.58f, 1.24f, 1.0f, 0.7f, 0.022f);
            p.Strand(c, -0.26f, 0.96f, 0.22f, 0.92f, 0.62f, 0.72f, 0.018f);
            p.Sheen(c, -0.22f, 1.29f, 0.12f, 1.34f, 0.46f, 1.22f, 0.045f);
        }

        /// <summary>Ondulés : une crinière souple aux bords en vagues.</summary>
        static void WavyBack(HairPen p)
        {
            var c = p.Part(p.Blob(-1.08f, 0.7f, -0.7f, 1.16f, 0f, 1.3f, 0.7f, 1.16f, 1.08f, 0.7f, 1.26f, 0.3f, 1.2f, -0.02f, 1.42f, -0.4f, 1.34f, -0.74f, 1.42f, -1.1f, 1.42f, -1.1f, 1.0f, -1.2f, 0.72f, -1.1f, 0.36f, -1.24f, 0f, -1.12f,
                -0.36f, -1.24f, -0.72f, -1.1f, -1.0f, -1.2f, -1.42f, -1.1f, -1.42f, -1.1f, -1.34f, -0.74f, -1.42f, -0.4f, -1.2f, -0.02f, -1.26f, 0.3f), null, 2f, p.Hair.Shade(0.82f));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Detail(p.Img, c, p.Line(0.01f, 0.022f, sd * 1.1f, 0.0f, sd * 1.24f, -0.26f, sd * 1.2f, -0.54f, sd * 1.14f, -0.78f, sd * 1.24f, -1.02f), p.Dark.WithAlpha(0.6f));
                Detail(p.Img, c, p.Line(0.01f, 0.02f, sd * 0.6f, -0.86f, sd * 0.56f, -0.98f, sd * 0.62f, -1.1f), p.Dark.WithAlpha(0.55f));
            }
        }

        static void WavyFront(HairPen p)
        {
            Shape s = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                // Chaque pan descend en deux vagues le long du visage et se retourne en pointe.
                var pan = p.Blob(0f, 1.02f, 0f, 1.02f, sd * 0.3f, 0.86f, sd * 0.62f, 0.7f, sd * 0.76f, 0.46f, sd * 0.86f, 0.22f, sd * 0.8f, -0.06f, sd * 0.88f, -0.36f, sd * 0.98f, -0.6f, sd * 0.9f, -0.86f, sd * 0.9f, -0.86f,
                    sd * 1.2f, -0.76f, sd * 1.28f, -0.44f, sd * 1.14f, -0.12f, sd * 1.22f, 0.22f, sd * 1.12f, 0.52f, sd * 1.1f, 0.84f, sd * 0.86f, 1.16f, sd * 0.46f, 1.34f, sd * 0.12f, 1.38f, 0f, 1.32f, 0f, 1.32f);
                s = s == null ? pan : Shape.Union(s, pan);
            }
            var c = p.Part(s);
            CentrePart(p, c, 1.0f, 1.3f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                p.Strand(c, sd * 0.1f, 1.2f, sd * 0.86f, 1.14f, sd * 0.96f, 0.56f, 0.026f);
                Detail(p.Img, c, p.Line(0.02f, 0.012f, sd * 0.96f, 0.58f, sd * 1.03f, 0.34f, sd * 1.0f, 0.08f, sd * 0.97f, -0.12f, sd * 1.05f, -0.34f, sd * 1.12f, -0.56f), p.Dark.WithAlpha(0.7f));
                p.Strand(c, sd * 0.2f, 1.0f, sd * 0.72f, 0.86f, sd * 0.9f, 0.42f, 0.022f);
                p.Sheen(c, sd * 1.1f - 0.02f, 0.32f, sd * 1.13f - 0.02f, 0.2f, sd * 1.09f - 0.02f, 0.06f, 0.035f, 0.5f);
            }
            p.Sheen(c, -0.96f, 0.82f, -0.8f, 1.14f, -0.38f, 1.26f, 0.05f);
            p.Sheen(c, 0.26f, 1.23f, 0.5f, 1.2f, 0.68f, 1.07f, 0.035f, 0.5f);
        }

        /// <summary>Une locks : corde torsadée, des maillons légèrement bombés et des anneaux en biais.</summary>
        static void Lock(HairPen p, float x0, float y0, float x1, float y1, float w, float bend = 0f)
        {
            Shape s = null;
            const int n = 6;
            float len = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)), nx = -(y1 - y0) / len, ny = (x1 - x0) / len;
            float Px(float t) => x0 + (x1 - x0) * t + nx * bend * 4f * t * (1f - t);
            float Py(float t) => y0 + (y1 - y0) * t + ny * bend * 4f * t * (1f - t);
            for (int i = 0; i < n; i++)
            {
                float ta = i / (float)n, tb = (i + 1f) / n, k = w * (1f - 0.22f * ta);
                var seg = Shape.Capsule(p.X(Px(ta)), p.Y(Py(ta)), p.X(Px(tb)), p.Y(Py(tb)), p.L(k));
                s = s == null ? seg : Shape.Union(s, seg);
            }
            var c = p.Part(s, new Toon.Style { Outline = 0.05f, Shade = 0.1f, Soft = 0.08f, Rim = 0.05f, RimOpacity = 0.55f, Specular = false }, 0.8f);
            int rings = Math.Max(3, (int)(len / 0.17f));
            for (int i = 1; i < rings; i++)
            {
                float t = i / (float)rings, x = Px(t), y = Py(t), dx = -nx * 0f + ny, dy = -nx;
                Detail(p.Img, c, Shape.Capsule(p.X(x - w), p.Y(y - w * 0.35f), p.X(x + w), p.Y(y + w * 0.35f), p.L(0.013f)), p.Dark.WithAlpha(0.6f));
            }
        }

        /// <summary>Locks : de longues mèches torsadées derrière la tête…</summary>
        static void DreadsBack(HairPen p)
        {
            foreach (var (x0, x1, y1) in new[] { (-0.3f, -0.4f, -1.22f), (0.3f, 0.4f, -1.22f), (0f, 0f, -1.28f), (-0.62f, -0.8f, -1.14f), (0.62f, 0.8f, -1.14f), (-0.98f, -1.36f, -0.7f), (0.98f, 1.36f, -0.7f), (-0.86f, -1.12f, -1.0f), (0.86f, 1.12f, -1.0f) })
                Lock(p, x0, 0.6f, x1, y1, 0.135f, x0 * -0.06f);
        }

        /// <summary>… et, devant, des rangs qui partent du front, deux mèches de chaque côté du visage.</summary>
        static void DreadsFront(HairPen p)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Lock(p, sd * 0.98f, 0.72f, sd * 1.18f, -0.62f, 0.13f, sd * 0.07f);
                Lock(p, sd * 0.86f, 0.7f, sd * 0.96f, -0.34f, 0.12f, sd * 0.04f);
            }
            Shape s = Shape.Subtract(p.Dome(1.34f, 1.05f, 0.64f), p.Window(0.86f, 0.82f, 0.5f));
            for (int i = -3; i <= 3; i++)
            {
                double a = (90 - i * 24) * Math.PI / 180;
                s = Shape.Smooth(s, Shape.Circle(p.X((float)Math.Cos(a) * 0.9f), p.Y(0.66f + (float)Math.Sin(a) * 0.62f), p.L(0.14f)), p.L(0.04f));
            }
            for (int i = -3; i <= 3; i++)
                s = Shape.Smooth(s, Shape.Circle(p.X(i * 0.225f), p.Y(0.86f - 0.012f * i * i), p.L(0.11f)), p.L(0.03f));
            var c = p.Part(s);
            // Séparations entre les rangs, du front vers le sommet, puis les torsades.
            for (int i = -3; i <= 2; i++)
            {
                float x = (i + 0.5f) * 0.225f, tx = (i + 0.5f) * 0.3f;
                p.Strand(c, x, 0.8f, x * 1.3f, 1.04f, tx * 1.1f, 1.32f - 0.03f * i * i, 0.026f, 0.8f);
            }
            for (int i = -3; i <= 3; i++)
                for (int k = 0; k < 2; k++)
                {
                    float x = i * 0.225f * (1.08f + k * 0.12f), y = 0.94f + k * 0.17f - 0.02f * i * i;
                    Detail(p.Img, c, Shape.Capsule(p.X(x - 0.06f), p.Y(y - 0.03f), p.X(x + 0.06f), p.Y(y + 0.03f), p.L(0.012f)), p.Dark.WithAlpha(0.5f));
                    Detail(p.Img, c, Shape.Capsule(p.X(x - 0.045f), p.Y(y + 0.045f), p.X(x + 0.035f), p.Y(y + 0.085f), p.L(0.016f)), p.Glow.WithAlpha(0.4f));
                }
        }

        /// <summary>Mèche longue : cheveux mi-longs effilés, coupés en pointes.</summary>
        static void EmoBack(HairPen p)
        {
            p.Part(p.Blob(-1.08f, 0.6f, -0.7f, 1.16f, 0f, 1.3f, 0.7f, 1.16f, 1.08f, 0.6f, 1.18f, 0.1f, 1.18f, -0.4f, 1.36f, -0.78f, 1.36f, -0.78f, 1.04f, -0.7f, 1.0f, -0.98f, 1.0f, -0.98f, 0.66f, -0.76f, 0.2f, -0.8f,
                -0.2f, -0.8f, -0.66f, -0.76f, -1.0f, -0.98f, -1.0f, -0.98f, -1.04f, -0.7f, -1.36f, -0.78f, -1.36f, -0.78f, -1.18f, -0.4f, -1.18f, 0.1f), null, 2f, p.Hair.Shade(0.75f));
        }

        static void EmoFront(HairPen p)
        {
            // Pan droit effilé.
            var right = p.Part(p.Blob(0.6f, 1.0f, 0.8f, 0.6f, 0.86f, 0.2f, 0.84f, -0.2f, 0.92f, -0.62f, 0.92f, -0.62f, 1.1f, -0.3f, 1.18f, 0.1f, 1.1f, 0.66f, 0.92f, 1.04f));
            p.Strand(right, 0.96f, 0.7f, 1.04f, 0.2f, 0.95f, -0.36f, 0.022f);
            // Pan gauche.
            var left = p.Part(p.Blob(-0.7f, 0.94f, -0.8f, 0.4f, -0.84f, -0.2f, -0.98f, -0.68f, -0.98f, -0.68f, -1.14f, -0.3f, -1.18f, 0.16f, -1.1f, 0.66f, -0.92f, 1.04f));
            p.Strand(left, -1.02f, 0.4f, -1.06f, 0.0f, -1.0f, -0.46f, 0.02f);
            // La grande mèche : raie à droite, elle barre le front et couvre l'œil gauche.
            var s = p.Blob(0.46f, 0.98f, 0.46f, 0.98f, 0.72f, 0.82f, 0.88f, 0.56f, 0.88f, 0.56f, 1.06f, 0.72f, 0.96f, 1.08f, 0.62f, 1.32f, 0.1f, 1.42f, -0.46f, 1.34f, -0.9f, 1.06f, -1.12f, 0.6f, -1.1f, 0.16f, -0.86f, -0.22f, -0.86f, -0.22f,
                -0.84f, -0.02f, -0.62f, -0.14f, -0.62f, -0.14f, -0.54f, 0.06f, -0.3f, 0.0f, -0.3f, 0.0f, -0.06f, 0.42f, 0.2f, 0.72f);
            var c = p.Part(s);
            p.Strand(c, 0.36f, 1.12f, -0.52f, 1.0f, -0.78f, 0.06f, 0.026f);
            p.Strand(c, 0.4f, 1.02f, -0.22f, 0.86f, -0.5f, 0.14f, 0.024f);
            p.Strand(c, 0.3f, 1.26f, -0.8f, 1.16f, -0.96f, 0.3f, 0.024f);
            p.Strand(c, 0.52f, 1.06f, 0.78f, 1.0f, 0.9f, 0.72f, 0.02f);
            p.Sheen(c, -0.88f, 0.86f, -0.66f, 1.18f, -0.22f, 1.29f, 0.05f);
        }

        /// <summary>Tresse (devant) : raie profonde à gauche, une grande vague balayée vers la tresse, à droite.</summary>
        static void CascadeFront(HairPen p)
        {
            var left = p.Part(p.Blob(-0.48f, 0.98f, -0.48f, 0.98f, -0.66f, 0.8f, -0.8f, 0.5f, -0.9f, 0.2f, -0.9f, 0.2f, -1.02f, 0.44f, -1.05f, 0.78f, -0.88f, 1.12f, -0.5f, 1.3f, -0.36f, 1.2f));
            p.Strand(left, -0.52f, 1.14f, -0.84f, 1.04f, -0.93f, 0.6f, 0.022f);
            p.Sheen(left, -0.93f, 0.8f, -0.84f, 1.02f, -0.62f, 1.14f, 0.04f);
            var s = p.Blob(-0.5f, 0.96f, -0.5f, 0.96f, -0.5f, 1.2f, -0.3f, 1.38f, 0.14f, 1.42f, 0.6f, 1.32f, 0.98f, 1.04f, 1.18f, 0.66f, 1.16f, 0.32f, 1.0f, 0.24f, 0.86f, 0.42f, 0.6f, 0.62f, 0.2f, 0.74f, -0.16f, 0.86f);
            var c = p.Part(s);
            p.Strand(c, -0.36f, 1.04f, 0.34f, 1.04f, 1.0f, 0.46f, 0.026f);
            p.Strand(c, -0.32f, 1.2f, 0.62f, 1.26f, 1.1f, 0.58f, 0.024f);
            p.Strand(c, -0.24f, 0.93f, 0.26f, 0.88f, 0.72f, 0.62f, 0.02f);
            p.Sheen(c, -0.26f, 1.3f, 0.12f, 1.37f, 0.52f, 1.23f, 0.05f);
            // Une mèche fine qui s'échappe et encadre le visage à droite.
            var tip = Sunlit(p.Hair);
            var m = p.Part(p.Blob(0.76f, 0.56f, 0.92f, 0.5f, 0.99f, 0.16f, 0.93f, -0.2f, 0.82f, -0.42f, 0.82f, -0.42f, 0.85f, -0.1f, 0.82f, 0.22f), p.Tuft);
            Detail(p.Img, m, m, Paint.Linear(tip.WithAlpha(0f), 0, p.Y(0.3f), tip.WithAlpha(0.8f), 0, p.Y(-0.4f)));
        }

        // ================================================================== Perruque (icône de l'onglet Cheveux)

        /// <summary>
        /// La coiffure seule, sans visage : une perruque pleine. L'intérieur (là où serait le visage) montre l'envers des
        /// cheveux de derrière, dans l'ombre : pas de trou, pas d'oreilles, pas de morceau détaché.
        /// </summary>
        public static Raster Wig(HeadDef h, int n)
        {
            var img = new Raster(n, n);
            Geometry(n, out float cx, out float cy, out float r);
            var hair = Rgba.FromHex(h.HairColor);
            DrawHairBack(img, h, cx, cy, r, hair, null);
            var p = new HairPen(img, cx, cy, r, hair, null);
            var dark = Rgba.Lerp(hair.Shade(0.46f), new Rgba(40, 25, 60), 0.12f);
            var lower = Rgba.Lerp(hair.Shade(0.64f), new Rgba(40, 25, 60), 0.08f);
            // Sans cheveux longs derrière, l'envers s'arrête à la nuque.
            var inside = p.Blob(-0.92f, 0.3f, -0.92f, 0.86f, 0f, 1.1f, 0.92f, 0.86f, 0.92f, 0.3f, 0.6f, 0.12f, 0f, 0.06f, -0.6f, 0.12f);
            int ix = (int)cx, iy = (int)p.Y(-0.6f);
            if (img.Get(ix, iy).a > 200) inside = p.Bake(FaceOutline(cx, cy, r, h.Shape));
            else img.Fill(inside.Grow(p.L(0.06f)), hair.Outline());
            var paint = Paint.Linear(dark, 0, p.Y(0.7f), lower, 0, p.Y(-0.9f));
            img.Fill(inside, paint, p.L(0.04f));
            DrawHairFront(img, h, cx, cy, r, hair, null);
            return img;
        }
    }
}
