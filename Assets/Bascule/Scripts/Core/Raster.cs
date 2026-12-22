using System;

namespace Bascule.Core
{
    /// <summary>Couleur RGBA 8 bits, indépendante de Unity (convertie en Color32 côté Unity).</summary>
    public struct Rgba
    {
        public byte r, g, b, a;

        public Rgba(byte r, byte g, byte b, byte a = 255) { this.r = r; this.g = g; this.b = b; this.a = a; }

        public static readonly Rgba Clear = new Rgba(0, 0, 0, 0);
        public static readonly Rgba White = new Rgba(255, 255, 255);

        public static Rgba FromHex(string hex, byte alpha = 255)
        {
            if (string.IsNullOrEmpty(hex)) return new Rgba(255, 0, 255, alpha);
            string h = hex.TrimStart('#');
            if (h.Length < 6) return new Rgba(255, 0, 255, alpha);
            byte P(int i) => Convert.ToByte(h.Substring(i, 2), 16);
            return new Rgba(P(0), P(2), P(4), h.Length >= 8 ? P(6) : alpha);
        }

        public Rgba WithAlpha(byte alpha) => new Rgba(r, g, b, alpha);

        public Rgba WithAlpha(float alpha) => new Rgba(r, g, b, B(alpha * 255f));

        public static Rgba Lerp(Rgba x, Rgba y, float t)
        {
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            return new Rgba(B(x.r + (y.r - x.r) * t), B(x.g + (y.g - x.g) * t), B(x.b + (y.b - x.b) * t), B(x.a + (y.a - x.a) * t));
        }

        /// <summary>Ombre « froide » : plus sombre et légèrement bleutée, comme en illustration.</summary>
        public Rgba Shadow(float k = 0.78f) => Lerp(Shade(k), new Rgba(70, 60, 130, a), 0.12f);

        /// <summary>Lumière « chaude ».</summary>
        public Rgba Light(float k = 1.28f) => Lerp(Shade(k), new Rgba(255, 245, 220, a), 0.1f);

        /// <summary>Contour : version très sombre et saturée de la couleur.</summary>
        public Rgba Outline() => Lerp(Shade(0.42f), new Rgba(40, 25, 60, a), 0.35f);

        /// <summary>Assombrit (k &lt; 1) ou éclaircit vers le blanc (k &gt; 1).</summary>
        public Rgba Shade(float k)
        {
            if (k <= 1f) return new Rgba(B(r * k), B(g * k), B(b * k), a);
            float t = k - 1f;
            return new Rgba(B(r + (255 - r) * t), B(g + (255 - g) * t), B(b + (255 - b) * t), a);
        }

        public Rgba Grey()
        {
            byte l = B(0.3f * r + 0.59f * g + 0.11f * b);
            return new Rgba(l, l, l, a);
        }

        /// <summary>Luminance relative (WCAG), pour choisir un texte lisible.</summary>
        public float Luminance()
        {
            float C(byte c) { float v = c / 255f; return v <= 0.03928f ? v / 12.92f : (float)Math.Pow((v + 0.055f) / 1.055f, 2.4f); }
            return 0.2126f * C(r) + 0.7152f * C(g) + 0.0722f * C(b);
        }

        public static float Contrast(Rgba x, Rgba y)
        {
            float a = x.Luminance() + 0.05f, b = y.Luminance() + 0.05f;
            return a > b ? a / b : b / a;
        }

        static byte B(float v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v + 0.5f);
    }

    /// <summary>
    /// Petit moteur de dessin vectoriel anticrénelé (formes rondes, traits nets, aplats : la DA demandée).
    /// Sert à fabriquer au lancement tous les visuels (mascotte, 40 têtes, poids, boutons) sans fichier image.
    /// Coordonnées en pixels, origine en bas à gauche (convention des textures Unity).
    /// </summary>
    public sealed class Raster
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Rgba[] Pixels;

        public Raster(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Pixels = new Rgba[Width * Height];
        }

        public Rgba Get(int x, int y) => Pixels[y * Width + x];

        public void Fill(Rgba c) { for (int i = 0; i < Pixels.Length; i++) Pixels[i] = c; }

        // ---------- Formes ----------

        public void Circle(float cx, float cy, float r, Rgba c) =>
            DrawShape(cx - r, cy - r, cx + r, cy + r, c, (x, y) => Len(x - cx, y - cy) - r);

        public void Ellipse(float cx, float cy, float rx, float ry, Rgba c)
        {
            float m = Math.Min(rx, ry);
            DrawShape(cx - rx, cy - ry, cx + rx, cy + ry, c, (x, y) => (Len((x - cx) / rx, (y - cy) / ry) - 1f) * m);
        }

        public void Ring(float cx, float cy, float r, float thickness, Rgba c) =>
            DrawShape(cx - r - thickness, cy - r - thickness, cx + r + thickness, cy + r + thickness, c,
                (x, y) => Math.Abs(Len(x - cx, y - cy) - r) - thickness * 0.5f);

        /// <summary>Rectangle aux coins arrondis, centré, éventuellement tourné (degrés).</summary>
        public void RoundRect(float cx, float cy, float halfW, float halfH, float radius, Rgba c, float rotationDeg = 0f)
        {
            radius = Math.Min(radius, Math.Min(halfW, halfH));
            float cos = (float)Math.Cos(-rotationDeg * Math.PI / 180), sin = (float)Math.Sin(-rotationDeg * Math.PI / 180);
            float ext = Len(halfW, halfH);
            DrawShape(cx - ext, cy - ext, cx + ext, cy + ext, c, (x, y) =>
            {
                float px = x - cx, py = y - cy;
                float lx = px * cos - py * sin, ly = px * sin + py * cos;
                float qx = Math.Abs(lx) - (halfW - radius), qy = Math.Abs(ly) - (halfH - radius);
                return Len(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - radius;
            });
        }

        /// <summary>Segment épais aux bouts ronds (bras, jambes, traits).</summary>
        public void Capsule(float ax, float ay, float bx, float by, float r, Rgba c) =>
            DrawShape(Math.Min(ax, bx) - r, Math.Min(ay, by) - r, Math.Max(ax, bx) + r, Math.Max(ay, by) + r, c,
                (x, y) => SegmentDistance(x, y, ax, ay, bx, by) - r);

        /// <summary>Arc de cercle épais. Angles en degrés, 0 = droite, sens trigonométrique.</summary>
        public void Arc(float cx, float cy, float radius, float startDeg, float endDeg, float thickness, Rgba c)
        {
            float a0 = (float)(startDeg * Math.PI / 180), a1 = (float)(endDeg * Math.PI / 180);
            if (a1 < a0) { var t = a0; a0 = a1; a1 = t; }
            float half = thickness * 0.5f;
            float e0x = cx + radius * (float)Math.Cos(a0), e0y = cy + radius * (float)Math.Sin(a0);
            float e1x = cx + radius * (float)Math.Cos(a1), e1y = cy + radius * (float)Math.Sin(a1);
            float ext = radius + thickness;
            DrawShape(cx - ext, cy - ext, cx + ext, cy + ext, c, (x, y) =>
            {
                float ang = (float)Math.Atan2(y - cy, x - cx);
                while (ang < a0) ang += (float)(2 * Math.PI);
                if (ang <= a1) return Math.Abs(Len(x - cx, y - cy) - radius) - half;
                return Math.Min(Len(x - e0x, y - e0y), Len(x - e1x, y - e1y)) - half;
            });
        }

        /// <summary>Polygone convexe (sommets dans un sens quelconque).</summary>
        public void Polygon(Rgba c, params float[] xy)
        {
            int n = xy.Length / 2;
            if (n < 3) return;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                float x0 = xy[2 * i], y0 = xy[2 * i + 1], x1 = xy[2 * ((i + 1) % n)], y1 = xy[2 * ((i + 1) % n) + 1];
                area += x0 * y1 - x1 * y0;
                minX = Math.Min(minX, x0); maxX = Math.Max(maxX, x0); minY = Math.Min(minY, y0); maxY = Math.Max(maxY, y0);
            }
            float sign = area >= 0 ? 1f : -1f;
            DrawShape(minX, minY, maxX, maxY, c, (x, y) =>
            {
                float d = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    float x0 = xy[2 * i], y0 = xy[2 * i + 1], x1 = xy[2 * ((i + 1) % n)], y1 = xy[2 * ((i + 1) % n) + 1];
                    float ex = x1 - x0, ey = y1 - y0, len = Len(ex, ey);
                    if (len < 1e-5f) continue;
                    // Distance signée à la droite (positive à l'extérieur).
                    float side = -sign * (ex * (y - y0) - ey * (x - x0)) / len;
                    d = Math.Max(d, side);
                }
                return d;
            });
        }

        /// <summary>Superpose une autre image de même taille (fusion « par-dessus »).</summary>
        public void Composite(Raster top)
        {
            if (top.Width != Width || top.Height != Height) throw new ArgumentException("Taille différente");
            for (int i = 0; i < Pixels.Length; i++)
            {
                var s = top.Pixels[i];
                if (s.a == 0) continue;
                Pixels[i] = Blend(Pixels[i], s, s.a / 255f);
            }
        }

        /// <summary>Copie retournée de gauche à droite (rebord droit de la planche).</summary>
        public Raster FlippedX()
        {
            var r = new Raster(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    r.Pixels[y * Width + x] = Pixels[y * Width + (Width - 1 - x)];
            return r;
        }

        /// <summary>Superpose une image plus petite, son coin bas-gauche posé en (dx, dy).</summary>
        public void CompositeAt(Raster top, int dx, int dy)
        {
            for (int y = 0; y < top.Height; y++)
            {
                int ty = y + dy;
                if (ty < 0 || ty >= Height) continue;
                for (int x = 0; x < top.Width; x++)
                {
                    int tx = x + dx;
                    if (tx < 0 || tx >= Width) continue;
                    var s = top.Pixels[y * top.Width + x];
                    if (s.a == 0) continue;
                    int i = ty * Width + tx;
                    Pixels[i] = Blend(Pixels[i], s, s.a / 255f);
                }
            }
        }

        /// <summary>
        /// Superpose <paramref name="src"/> tourné et mis à l'échelle : son point (<paramref name="pivotX"/>,
        /// <paramref name="pivotY"/>) (pixels de src) arrive en (<paramref name="dx"/>, <paramref name="dy"/>), tourné de
        /// <paramref name="angleDeg"/> (sens inverse des aiguilles d'une montre, y vers le haut). Échantillonnage bilinéaire.
        /// </summary>
        public void CompositeTransformed(Raster src, float pivotX, float pivotY, float dx, float dy, float angleDeg, float scale = 1f)
        {
            float rad = angleDeg * (float)Math.PI / 180f, c = (float)Math.Cos(rad), sn = (float)Math.Sin(rad);
            // Boîte englobante des quatre coins une fois posés.
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int k = 0; k < 4; k++)
            {
                float lx = ((k & 1) == 0 ? 0 : src.Width) - pivotX, ly = ((k >> 1) == 0 ? 0 : src.Height) - pivotY;
                float x = dx + (lx * c - ly * sn) * scale, y = dy + (lx * sn + ly * c) * scale;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            int x0 = Math.Max(0, (int)Math.Floor(minX)), x1 = Math.Min(Width - 1, (int)Math.Ceiling(maxX));
            int y0 = Math.Max(0, (int)Math.Floor(minY)), y1 = Math.Min(Height - 1, (int)Math.Ceiling(maxY));
            float inv = 1f / Math.Max(0.0001f, scale);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float vx = (x + 0.5f - dx) * inv, vy = (y + 0.5f - dy) * inv;
                    float sx = vx * c + vy * sn + pivotX - 0.5f, sy = -vx * sn + vy * c + pivotY - 0.5f;
                    if (sx < -1f || sy < -1f || sx > src.Width || sy > src.Height) continue;
                    var col = src.SampleClear(sx, sy);
                    if (col.a == 0) continue;
                    int i = y * Width + x;
                    Pixels[i] = Blend(Pixels[i], col, col.a / 255f);
                }
        }

        /// <summary>Comme Sample, mais transparent hors de l'image (au lieu de prolonger les bords).</summary>
        public Rgba SampleClear(float x, float y)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float tx = x - x0, ty = y - y0;
            double pr = 0, pg = 0, pb = 0, pa = 0;
            for (int k = 0; k < 4; k++)
            {
                int xi = x0 + (k & 1), yi = y0 + (k >> 1);
                if (xi < 0 || yi < 0 || xi >= Width || yi >= Height) continue;
                double wgt = ((k & 1) == 1 ? tx : 1 - tx) * ((k >> 1) == 1 ? ty : 1 - ty);
                var c = Pixels[yi * Width + xi];
                double al = c.a / 255.0 * wgt;
                pr += c.r * al; pg += c.g * al; pb += c.b * al; pa += al;
            }
            if (pa <= 0) return Rgba.Clear;
            return new Rgba((byte)Math.Min(255, pr / pa + 0.5), (byte)Math.Min(255, pg / pa + 0.5), (byte)Math.Min(255, pb / pa + 0.5), (byte)Math.Min(255, pa * 255 + 0.5));
        }

        /// <summary>Copie retournée de haut en bas (côté gauche du haut du bras).</summary>
        public Raster FlippedY()
        {
            var r = new Raster(Width, Height);
            for (int y = 0; y < Height; y++) Array.Copy(Pixels, (Height - 1 - y) * Width, r.Pixels, y * Width, Width);
            return r;
        }

        /// <summary>
        /// Recadre sur ce qui est dessiné et le pose au centre d'un carré de <paramref name="n"/> pixels, avec une marge
        /// (part de n) : une icône d'objet de la même taille, quel que soit l'objet.
        /// </summary>
        /// <summary>
        /// Trait autour d'une forme : une image agrandie de <paramref name="pad"/> pixels de chaque côté, où chaque point à
        /// moins de <paramref name="width"/> pixels de la forme prend la couleur de son bord le plus proche, assombrie
        /// (<see cref="Rgba.Outline"/>). La forme elle-même est remplie de la même couleur sombre : l'image se pose dessous.
        /// Distance approchée en deux passes (rapide, sans calcul pixel par pixel sur tout le voisinage).
        /// </summary>
        /// <param name="tint">Assombrit le trait (1 : couleur de contour habituelle) ; 0 : garde la couleur du bord tel quel
        /// (pièce qui a déjà son propre contour, que le trait ne fait qu'épaissir).</param>
        public Raster OutlineLayer(float width, int pad, float tint = 1f)
        {
            int w = Width + pad * 2, h = Height + pad * 2;
            // Le bord est mesuré plus fin qu'un pixel (un point à moitié couvert avance le bord d'un demi-pixel) : sur un
            // bord en biais, le trait ne monte pas en escalier.
            var near = new int[w * h];          // indice (dans this) du point plein le plus proche, -1 si aucun
            var dist = new float[w * h];
            const float Inf = 1e9f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = x - pad, sy = y - pad, i = y * w + x;
                    bool solid = sx >= 0 && sy >= 0 && sx < Width && sy < Height && Pixels[sy * Width + sx].a > 24;
                    near[i] = solid ? sy * Width + sx : -1;
                    dist[i] = solid ? 1f - Pixels[sy * Width + sx].a / 255f : Inf;
                }
            void Relax(int i, int x, int y, int j)
            {
                int n = near[j];
                if (n < 0) return;
                float dx = x - (n % Width + pad), dy = y - (n / Width + pad);
                float d = (float)Math.Sqrt(dx * dx + dy * dy) + 1f - Pixels[n].a / 255f;
                if (d < dist[i]) { dist[i] = d; near[i] = n; }
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (x > 0) Relax(i, x, y, i - 1);
                    if (y > 0) { Relax(i, x, y, i - w); if (x > 0) Relax(i, x, y, i - w - 1); if (x < w - 1) Relax(i, x, y, i - w + 1); }
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    if (x < w - 1) Relax(i, x, y, i + 1);
                    if (y < h - 1) { Relax(i, x, y, i + w); if (x < w - 1) Relax(i, x, y, i + w + 1); if (x > 0) Relax(i, x, y, i + w - 1); }
                }
            var o = new Raster(w, h);
            for (int i = 0; i < o.Pixels.Length; i++)
            {
                if (near[i] < 0) continue;
                float k = Math.Min(1f, Math.Max(0f, width + 0.5f - dist[i]));
                if (k <= 0f) continue;
                var c = Pixels[near[i]];
                if (tint > 0f) c = c.WithAlpha((byte)255).Outline().Shade(tint);
                c.a = (byte)(255 * k + 0.5f);
                o.Pixels[i] = c;
            }
            return o;
        }

        public Raster FitSquare(int n, float margin = 0.08f)
        {
            int minX = Width, minY = Height, maxX = -1, maxY = -1;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (Pixels[y * Width + x].a > 8) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
            var outR = new Raster(n, n);
            if (maxX < 0) return outR;
            int w = maxX - minX + 1, h = maxY - minY + 1;
            var crop = new Raster(w, h);
            for (int y = 0; y < h; y++) Array.Copy(Pixels, (y + minY) * Width + minX, crop.Pixels, y * w, w);
            float box = n * (1f - 2f * margin), k = Math.Min(box / w, box / h);
            int rw = Math.Max(1, (int)Math.Round(w * k)), rh = Math.Max(1, (int)Math.Round(h * k));
            outR.CompositeAt(crop.Resized(rw, rh), (n - rw) / 2, (n - rh) / 2);
            return outR;
        }

        /// <summary>Recopie la couleur des bords dans les pixels transparents voisins pour éviter les liserés sombres au filtrage.</summary>
        public void BleedEdges(int passes = 2)
        {
            var filled = new bool[Pixels.Length];
            for (int i = 0; i < Pixels.Length; i++) filled[i] = Pixels[i].a != 0;
            for (int p = 0; p < passes; p++)
            {
                var src = (Rgba[])Pixels.Clone();
                var was = (bool[])filled.Clone();
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    if (was[i]) continue;
                    int rs = 0, gs = 0, bs = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                        int j = ny * Width + nx;
                        if (!was[j]) continue;
                        rs += src[j].r; gs += src[j].g; bs += src[j].b; n++;
                    }
                    if (n == 0) continue;
                    Pixels[i] = new Rgba((byte)(rs / n), (byte)(gs / n), (byte)(bs / n), 0);
                    filled[i] = true;
                }
            }
        }

        /// <summary>Version grisée (têtes verrouillées de la collection).</summary>
        public Raster Silhouette(Rgba color)
        {
            var r = new Raster(Width, Height);
            for (int i = 0; i < Pixels.Length; i++)
                r.Pixels[i] = Pixels[i].a == 0 ? Rgba.Clear : color.WithAlpha(Pixels[i].a);
            return r;
        }

        // ---------- Formes composées (Shape) ----------

        /// <summary>Remplit une forme. feather = largeur du fondu de bord en pixels (1 = net, anticrénelé).</summary>
        public void Fill(Shape s, Paint p, float feather = 1f, float opacity = 1f)
        {
            DrawShape(s.X0 - feather, s.Y0 - feather, s.X1 + feather, s.Y1 + feather, (x, y) =>
            {
                float d = s.D(x, y);
                return Coverage(d, feather);
            }, p, opacity);
        }

        /// <summary>Remplit la zone « region » (bord adouci de feather px) en restant strictement dans « clip » (bord net).</summary>
        public void FillClipped(Shape clip, Shape region, Paint p, float feather, float opacity = 1f)
        {
            DrawShape(clip.X0, clip.Y0, clip.X1, clip.Y1, (x, y) =>
            {
                float c = Coverage(clip.D(x, y), 1f);
                if (c <= 0f) return 0f;
                return c * Coverage(region.D(x, y), feather);
            }, p, opacity);
        }

        /// <summary>Efface ce qui est dans la forme (cheveux rentrés sous un chapeau).</summary>
        public void Erase(Shape s, float feather = 1f)
        {
            int x0 = (int)Math.Max(0f, Math.Min(Width, s.X0 - feather - 1)), x1 = (int)Math.Max(0f, Math.Min(Width - 1, s.X1 + feather + 1));
            int y0 = (int)Math.Max(0f, Math.Min(Height, s.Y0 - feather - 1)), y1 = (int)Math.Max(0f, Math.Min(Height - 1, s.Y1 + feather + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * Width + x;
                if (Pixels[i].a == 0) continue;
                float cov = Coverage(s.D(x + 0.5f, y + 0.5f), feather);
                if (cov <= 0f) continue;
                Pixels[i].a = (byte)(Pixels[i].a * (1f - cov) + 0.5f);
            }
        }

        static float Coverage(float d, float feather)
        {
            if (feather <= 1f) { float c = 0.5f - d; return c < 0 ? 0 : c > 1 ? 1 : c; }
            float t = 0.5f - d / feather;
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            return t * t * (3 - 2 * t);
        }

        void DrawShape(float minX, float minY, float maxX, float maxY, Func<float, float, float> coverage, Paint p, float opacity)
        {
            int x0 = Math.Max(0, (int)Math.Floor(minX - 1)), y0 = Math.Max(0, (int)Math.Floor(minY - 1));
            int x1 = Math.Min(Width - 1, (int)Math.Ceiling(maxX + 1)), y1 = Math.Min(Height - 1, (int)Math.Ceiling(maxY + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cov = coverage(px, py);
                if (cov <= 0f) continue;
                var c = p.At(px, py);
                int i = y * Width + x;
                Pixels[i] = Blend(Pixels[i], c, cov * opacity * c.a / 255f);
            }
        }

        /// <summary>Flou (boîte, plusieurs passes ≈ gaussien) : ombres portées, halos.</summary>
        public void Blur(int radius, int passes = 3)
        {
            if (radius <= 0) return;
            var buf = new float[Pixels.Length * 4];
            for (int i = 0; i < Pixels.Length; i++)
            {
                float a = Pixels[i].a / 255f;
                buf[i * 4] = Pixels[i].r * a; buf[i * 4 + 1] = Pixels[i].g * a; buf[i * 4 + 2] = Pixels[i].b * a; buf[i * 4 + 3] = a;
            }
            var tmp = new float[buf.Length];
            for (int p = 0; p < passes; p++)
            {
                BoxPass(buf, tmp, Width, Height, radius, true);
                BoxPass(tmp, buf, Width, Height, radius, false);
            }
            for (int i = 0; i < Pixels.Length; i++)
            {
                float a = buf[i * 4 + 3];
                if (a <= 0.0001f) { Pixels[i] = Rgba.Clear; continue; }
                Pixels[i] = new Rgba(ToByte(buf[i * 4] / a), ToByte(buf[i * 4 + 1] / a), ToByte(buf[i * 4 + 2] / a), ToByte(a * 255f));
            }
        }

        static void BoxPass(float[] src, float[] dst, int w, int h, int r, bool horizontal)
        {
            int len = horizontal ? w : h, lines = horizontal ? h : w;
            float inv = 1f / (2 * r + 1);
            for (int l = 0; l < lines; l++)
            {
                for (int ch = 0; ch < 4; ch++)
                {
                    float acc = 0;
                    for (int k = -r; k <= r; k++) acc += src[Idx(Clamp(k, len), l, horizontal, w) * 4 + ch];
                    for (int k = 0; k < len; k++)
                    {
                        dst[Idx(k, l, horizontal, w) * 4 + ch] = acc * inv;
                        acc += src[Idx(Clamp(k + r + 1, len), l, horizontal, w) * 4 + ch] - src[Idx(Clamp(k - r, len), l, horizontal, w) * 4 + ch];
                    }
                }
            }
        }

        static int Clamp(int v, int len) => v < 0 ? 0 : v >= len ? len - 1 : v;
        static int Idx(int k, int l, bool horizontal, int w) => horizontal ? l * w + k : k * w + l;
        static byte ToByte(float v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v + 0.5f);

        public Raster Clone()
        {
            var r = new Raster(Width, Height);
            Array.Copy(Pixels, r.Pixels, Pixels.Length);
            return r;
        }

        /// <summary>Copie décalée (en pixels) de l'image, pour les ombres portées.</summary>
        public Raster Offset(int dx, int dy)
        {
            var r = new Raster(Width, Height);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int sx = x - dx, sy = y - dy;
                if (sx < 0 || sy < 0 || sx >= Width || sy >= Height) continue;
                r.Pixels[y * Width + x] = Pixels[sy * Width + sx];
            }
            return r;
        }

        /// <summary>Remplace toutes les couleurs par une seule en gardant l'opacité (multipliée par opacity).</summary>
        public Raster Colorize(Rgba c, float opacity = 1f)
        {
            var r = new Raster(Width, Height);
            for (int i = 0; i < Pixels.Length; i++)
                r.Pixels[i] = c.WithAlpha((byte)Math.Min(255, Pixels[i].a * opacity * c.a / 255f));
            return r;
        }

        /// <summary>Pose cette image sous une autre (pour glisser une ombre portée dessous).</summary>
        public void Underlay(Raster below)
        {
            for (int i = 0; i < Pixels.Length; i++)
            {
                var top = Pixels[i];
                var bottom = below.Pixels[i];
                if (bottom.a == 0) continue;
                Pixels[i] = Blend(bottom, top, top.a / 255f);
            }
        }

        // ---------- Images (logos de partenaires) ----------

        /// <summary>
        /// Copie redimensionnée. En réduction, chaque pixel est la moyenne exacte de la zone qu'il couvre (aucun
        /// crénelage sur un logo plein de détails) ; en agrandissement, interpolation bilinéaire.
        /// Moyennes faites en couleurs prémultipliées : pas de liseré sombre au bord des zones transparentes.
        /// </summary>
        public Raster Resized(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            var r = new Raster(w, h);
            float sx = Width / (float)w, sy = Height / (float)h;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (sx <= 1f && sy <= 1f) { r.Pixels[y * w + x] = Sample((x + 0.5f) * sx - 0.5f, (y + 0.5f) * sy - 0.5f); continue; }
                float fx0 = x * sx, fx1 = fx0 + sx, fy0 = y * sy, fy1 = fy0 + sy;
                double pr = 0, pg = 0, pb = 0, pa = 0, area = 0;
                for (int j = (int)fy0; j < Math.Min(Height, (int)Math.Ceiling(fy1)); j++)
                {
                    float wy = Math.Min(fy1, j + 1) - Math.Max(fy0, j);
                    if (wy <= 0f) continue;
                    for (int i = (int)fx0; i < Math.Min(Width, (int)Math.Ceiling(fx1)); i++)
                    {
                        float wx = Math.Min(fx1, i + 1) - Math.Max(fx0, i);
                        if (wx <= 0f) continue;
                        var c = Pixels[j * Width + i];
                        double k = wx * wy, al = c.a / 255.0 * k;
                        pr += c.r * al; pg += c.g * al; pb += c.b * al; pa += al; area += k;
                    }
                }
                r.Pixels[y * w + x] = pa <= 0 ? Rgba.Clear : new Rgba((byte)Math.Min(255, pr / pa + 0.5), (byte)Math.Min(255, pg / pa + 0.5),
                    (byte)Math.Min(255, pb / pa + 0.5), (byte)Math.Min(255, pa / area * 255 + 0.5));
            }
            return r;
        }

        /// <summary>Couleur interpolée (bilinéaire, prémultipliée) au point (x, y) en pixels ; bords prolongés.</summary>
        public Rgba Sample(float x, float y)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float tx = x - x0, ty = y - y0;
            double pr = 0, pg = 0, pb = 0, pa = 0;
            for (int k = 0; k < 4; k++)
            {
                int xi = Math.Max(0, Math.Min(Width - 1, x0 + (k & 1))), yi = Math.Max(0, Math.Min(Height - 1, y0 + (k >> 1)));
                double wgt = ((k & 1) == 1 ? tx : 1 - tx) * ((k >> 1) == 1 ? ty : 1 - ty);
                var c = Pixels[yi * Width + xi];
                double al = c.a / 255.0 * wgt;
                pr += c.r * al; pg += c.g * al; pb += c.b * al; pa += al;
            }
            if (pa <= 0) return Rgba.Clear;
            return new Rgba((byte)Math.Min(255, pr / pa + 0.5), (byte)Math.Min(255, pg / pa + 0.5), (byte)Math.Min(255, pb / pa + 0.5), (byte)Math.Min(255, pa * 255 + 0.5));
        }

        /// <summary>
        /// Pose l'image <paramref name="src"/> en carré de côté <paramref name="size"/> centré en (cx, cy), découpée
        /// par <paramref name="clip"/> (bord anticrénelé). L'image est d'abord réduite à sa taille d'affichage.
        /// </summary>
        public void DrawImage(Raster src, float cx, float cy, float size, Shape clip)
        {
            int n = Math.Max(1, (int)Math.Round(size));
            var s = src.Width == n && src.Height == n ? src : src.Resized(n, n);
            float x0 = cx - size * 0.5f, y0 = cy - size * 0.5f, k = n / size;
            DrawShape(clip.X0, clip.Y0, clip.X1, clip.Y1, (px, py) => Coverage(clip.D(px, py), 1f),
                Paint.Custom((px, py) => s.Sample((px - x0) * k - 0.5f, (py - y0) * k - 0.5f)), 1f);
        }

        // ---------- Interne ----------

        void DrawShape(float minX, float minY, float maxX, float maxY, Rgba c, Func<float, float, float> sdf)
        {
            int x0 = Math.Max(0, (int)Math.Floor(minX - 1)), y0 = Math.Max(0, (int)Math.Floor(minY - 1));
            int x1 = Math.Min(Width - 1, (int)Math.Ceiling(maxX + 1)), y1 = Math.Min(Height - 1, (int)Math.Ceiling(maxY + 1));
            float alpha = c.a / 255f;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = sdf(x + 0.5f, y + 0.5f);
                float cov = 0.5f - d;
                if (cov <= 0f) continue;
                if (cov > 1f) cov = 1f;
                int i = y * Width + x;
                Pixels[i] = Blend(Pixels[i], c, cov * alpha);
            }
        }

        static Rgba Blend(Rgba dst, Rgba src, float sa)
        {
            if (sa <= 0f) return dst;
            float da = dst.a / 255f;
            float oa = sa + da * (1f - sa);
            if (oa <= 0f) return Rgba.Clear;
            float k = da * (1f - sa);
            byte Ch(byte s, byte d) => (byte)Math.Min(255, (s * sa + d * k) / oa + 0.5f);
            return new Rgba(Ch(src.r, dst.r), Ch(src.g, dst.g), Ch(src.b, dst.b), (byte)Math.Min(255, oa * 255f + 0.5f));
        }

        static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float l2 = abx * abx + aby * aby;
            float t = l2 > 0 ? ((px - ax) * abx + (py - ay) * aby) / l2 : 0;
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            return Len(px - (ax + t * abx), py - (ay + t * aby));
        }
    }
}
