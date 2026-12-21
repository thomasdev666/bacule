using System;

namespace Bascule.Core
{
    /// <summary>
    /// Éléments de la direction graphique « premium » (docs/DIRECTION_GRAPHIQUE.md, maquettes docs/maquettes/da) :
    /// panneaux bleu nuit en relief, puits creusés, puces sombres, barre de navigation du bas et son onglet ouvert,
    /// pastille ronde teintable, coupe et drapeau. Les couleurs sont celles des maquettes (Tools/maquettes_da/build.py).
    /// Sauf mention contraire, les images ont leurs propres couleurs : à afficher sans teinte (blanc).
    /// </summary>
    public static class DeepArtist
    {
        /// <summary>Bleu nuit des contours et des ombres (jamais du noir).</summary>
        public static readonly Rgba Navy = Rgba.FromHex("#14104A");

        /// <summary>Dégradé vertical à plusieurs arrêts : t = 0 en haut de la zone [y0, y1], 1 en bas (y vers le haut).</summary>
        public static Paint Vertical(float yTop, float yBottom, params (float t, Rgba c)[] stops)
        {
            return Paint.Custom((x, y) =>
            {
                float t = Clamp01((yTop - y) / Math.Max(1e-3f, yTop - yBottom));
                if (t <= stops[0].t) return stops[0].c;
                for (int i = 1; i < stops.Length; i++)
                    if (t <= stops[i].t) return Rgba.Lerp(stops[i - 1].c, stops[i].c, (t - stops[i - 1].t) / Math.Max(1e-3f, stops[i].t - stops[i - 1].t));
                return stops[stops.Length - 1].c;
            });
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>
        /// Panneau bleu nuit en relief (fenêtres, cartes de l'écran) : dégradé #3D44C0 → #2C3098, liseré clair en haut,
        /// ombre intérieure en bas, contour bleu nuit et tranche dessous. Texture 200 × 200, 9-slice de 72 px.
        /// </summary>
        public static Raster Panel(int n = 200, float k = 1f)
        {
            n = (int)(n * k);
            var img = new Raster(n, n);
            float o = 4f * k, lip = 12f * k, r = 48f * k, m = 3f * k;
            var card = Shape.Box(n * 0.5f, n * 0.5f + lip * 0.5f, n * 0.5f - o - m, n * 0.5f - o - m - lip * 0.5f, r);
            float top = n * 0.5f + lip * 0.5f + (n * 0.5f - o - m - lip * 0.5f), bottom = top - 2 * (n * 0.5f - o - m - lip * 0.5f);
            img.Fill(card.Move(0, -lip).Grow(o), new Rgba(13, 10, 60, 130));
            img.Fill(card.Grow(o), Navy);
            img.Fill(card, Vertical(top, bottom, (0f, Rgba.FromHex("#3D44C0")), (1f, Rgba.FromHex("#2C3098"))));
            img.FillClipped(card, card.Move(0, 8f * k).Not(), new Rgba(10, 8, 60, 77), 2f * k);
            img.FillClipped(card, card.Move(0, -4f * k).Not(), Rgba.White.WithAlpha(0.26f), 1.5f * k);
            return img;
        }

        /// <summary>
        /// Puits : creux sombre dans un panneau (rangée de couleurs, liste, réglage) : dégradé #1F2279 → #262A8C, ombre
        /// intérieure en haut, filet clair dessous. Texture 160 × 128, 9-slice de 48 px.
        /// </summary>
        public static Raster Well(int w = 160, int h = 128, float k = 1f)
        {
            w = (int)(w * k); h = (int)(h * k);
            var img = new Raster(w, h);
            float r = 34f * k, m = 4f * k;
            var well = Shape.Box(w * 0.5f, h * 0.5f + 1.5f * k, w * 0.5f - m, h * 0.5f - m - 1.5f * k, r);
            float top = h - m, bottom = m + 3f * k;
            img.Fill(well.Move(0, -3f * k), Rgba.White.WithAlpha(0.16f));
            img.Fill(well, Vertical(top, bottom, (0f, Rgba.FromHex("#1F2279")), (1f, Rgba.FromHex("#262A8C"))));
            img.FillClipped(well, well.Move(0, -6f * k).Not(), new Rgba(8, 6, 50, 107), 2f * k);
            img.FillClipped(well, well.Grow(-3f * k).Not(), new Rgba(8, 6, 50, 56), 1f * k);
            return img;
        }

        /// <summary>
        /// Puce sombre (pièces, minuteur, barre de progression) : pilule #15115A → #1D1970, ombre intérieure en haut,
        /// cerne #0D0A3C et filet clair dessous. Texture 160 × 96, 9-slice de 46 px (bouts toujours ronds).
        /// </summary>
        public static Raster Chip(int w = 160, int h = 96, float k = 1f)
        {
            w = (int)(w * k); h = (int)(h * k);
            var img = new Raster(w, h);
            float m = 5f * k, rr = h * 0.5f - m;
            var pill = Shape.Box(w * 0.5f, h * 0.5f + 1.5f * k, w * 0.5f - m, rr - 1.5f * k, rr - 1.5f * k);
            img.Fill(pill.Move(0, -3f * k).Grow(3f * k), Rgba.White.WithAlpha(0.2f));
            img.Fill(pill.Grow(3f * k), Rgba.FromHex("#0D0A3C"));
            img.Fill(pill, Vertical(h - m, m, (0f, Rgba.FromHex("#15115A")), (1f, Rgba.FromHex("#1D1970"))));
            img.FillClipped(pill, pill.Move(0, -5f * k).Not(), new Rgba(4, 3, 30, 128), 2f * k);
            return img;
        }

        /// <summary>
        /// Barre de navigation du bas : dégradé #3A41BC → #262A8E → #1C1F72, filet clair en haut, trait bleu nuit
        /// au-dessus. Texture 32 × 200, étirée en largeur (9-slice sans bord à gauche ni à droite).
        /// </summary>
        public static Raster NavBar(int w = 32, int h = 200, float k = 1f)
        {
            w = (int)(w * k); h = (int)(h * k);
            var img = new Raster(w, h);
            float line = 4f * k;
            img.Fill(Shape.Box(w * 0.5f, h * 0.5f, w, h * 0.5f), Navy);
            var body = Shape.Box(w * 0.5f, (h - line) * 0.5f, w, (h - line) * 0.5f);
            img.Fill(body, Vertical(h - line, 0, (0f, Rgba.FromHex("#3A41BC")), (0.55f, Rgba.FromHex("#262A8E")), (1f, Rgba.FromHex("#1C1F72"))), 0f);
            img.Fill(Shape.Box(w * 0.5f, h - line - 2.5f * k, w, 2.5f * k), Rgba.White.WithAlpha(0.22f), 0f);
            return img;
        }

        /// <summary>
        /// Onglet ouvert de la barre du bas : bleu clair #6FA2FF → #4069EA → #2E45C4, haut arrondi, contour bleu nuit,
        /// liseré lumineux. Texture 208 × 220, 9-slice de 60 px en haut et sur les côtés, rien en bas.
        /// </summary>
        public static Raster NavTab(int w = 208, int h = 220, float k = 1f)
        {
            w = (int)(w * k); h = (int)(h * k);
            var img = new Raster(w, h);
            float o = 4f * k, r = 36f * k, m = 2f * k;
            // La forme descend sous l'image : bas coupé net (il rejoint la barre), haut arrondi.
            var tab = Shape.Box(w * 0.5f, h * 0.5f - r, w * 0.5f - o - m, h * 0.5f - o - m + r, r);
            float top = h - o - m;
            img.Fill(tab.Grow(o), Navy);
            img.Fill(tab, Vertical(top, 0, (0f, Rgba.FromHex("#6FA2FF")), (0.46f, Rgba.FromHex("#4069EA")), (1f, Rgba.FromHex("#2E45C4"))));
            img.FillClipped(tab, tab.Move(0, -5f * k).Not(), Rgba.White.WithAlpha(0.45f), 1.5f * k);
            return img;
        }

        /// <summary>Fondu vertical blanc (opaque en haut, transparent en bas), à teinter : voiles du ciel et du sol.</summary>
        public static Raster Fade(int w = 8, int h = 128)
        {
            var img = new Raster(w, h);
            img.Fill(Shape.Box(w * 0.5f, h * 0.5f, w, h * 0.5f), Paint.Custom((x, y) =>
            {
                float t = Clamp01(y / h);
                return Rgba.White.WithAlpha(t * t * (3f - 2f * t));
            }), 0f);
            return img;
        }

        /// <summary>
        /// Pastille ronde en relief, en niveaux de gris (teintée par l'Image) : niveau du joueur, pastilles de rareté.
        /// Contour foncé, reflet en haut. Texture 128 × 128.
        /// </summary>
        public static Raster Orb(int n = 128)
        {
            var img = new Raster(n, n);
            float c = n * 0.5f, o = n * 0.06f, r = c - o - 2;
            var disc = Shape.Circle(c, c, r);
            img.Fill(disc.Grow(o), new Rgba(60, 60, 60));
            img.Fill(disc, Paint.Linear(Rgba.White, 0, c + r, new Rgba(196, 196, 196), 0, c - r));
            img.Fill(Shape.Intersect(disc.Grow(-n * 0.05f), Shape.Ellipse(c, c + r * 0.55f, r * 0.7f, r * 0.42f)), Rgba.White.WithAlpha(0.5f), 2f);
            return img;
        }

        /// <summary>Coupe dorée (Classement, événement de la semaine), au trait comme les autres images de l'interface.</summary>
        public static Raster Trophy(int n = 256)
        {
            var img = new Raster(n, n);
            float c = n * 0.5f, size = n * 0.8f;
            var gold = Rgba.FromHex("#FFC629");
            // Coupe : le bas d'une ellipse (coupée à hauteur du bord), et le bord.
            var cup = Shape.Union(Shape.Intersect(Shape.Ellipse(c, n * 0.7f, n * 0.25f, n * 0.32f), Shape.HalfPlane(0, 1, n * 0.84f)),
                Shape.Box(c, n * 0.84f, n * 0.26f, n * 0.035f, n * 0.03f));
            var handles = Shape.Union(Shape.Arc(c - n * 0.25f, n * 0.68f, n * 0.1f, 90f, 270f, n * 0.04f), Shape.Arc(c + n * 0.25f, n * 0.68f, n * 0.1f, -90f, 90f, n * 0.04f));
            var stem = Shape.Tapered(c, n * 0.4f, n * 0.05f, c, n * 0.24f, n * 0.08f);
            var foot = Shape.Box(c, n * 0.17f, n * 0.2f, n * 0.06f, n * 0.03f);
            Toon.Part(img, handles, gold, size, UiArtist.BadgeStyle);
            Toon.Part(img, Shape.Union(stem, foot), Rgba.FromHex("#E99A12"), size, UiArtist.BadgeStyle);
            Toon.Part(img, cup, gold, size, UiArtist.BadgeStyle);
            img.Fill(UiArtist.StarShape(c, n * 0.64f, n * 0.11f), Rgba.FromHex("#FFF3B0"), 1.2f);
            Toon.DropShadow(img, 0, -(int)(n * 0.02f), (int)(n * 0.02f) + 1, 0.3f);
            img = UiArtist.CenterContent(img);
            UiArtist.FadeBorder(img, Math.Max(2, n / 64));
            return img;
        }

        /// <summary>Fanion vert sur son mât (quête du débutant : le départ), au trait.</summary>
        public static Raster Flag(int n = 256)
        {
            var img = new Raster(n, n);
            float size = n * 0.8f;
            var pole = Shape.Capsule(n * 0.3f, n * 0.12f, n * 0.3f, n * 0.88f, n * 0.035f);
            var cloth = Shape.Poly(n * 0.32f, n * 0.86f, n * 0.82f, n * 0.74f, n * 0.62f, n * 0.62f, n * 0.8f, n * 0.48f, n * 0.32f, n * 0.5f);
            Toon.Part(img, pole, Rgba.FromHex("#AEB8C6"), size, UiArtist.BadgeStyle);
            Toon.Part(img, cloth, Rgba.FromHex("#3BB54A"), size, UiArtist.BadgeStyle);
            img.Fill(UiArtist.StarShape(n * 0.5f, n * 0.67f, n * 0.08f), Rgba.FromHex("#FFF3B0"), 1.2f);
            Toon.Part(img, Shape.Circle(n * 0.3f, n * 0.9f, n * 0.05f), Rgba.FromHex("#FFC629"), size, UiArtist.BadgeStyle);
            Toon.DropShadow(img, 0, -(int)(n * 0.02f), (int)(n * 0.02f) + 1, 0.3f);
            img = UiArtist.CenterContent(img);
            UiArtist.FadeBorder(img, Math.Max(2, n / 64));
            return img;
        }
    }
}
