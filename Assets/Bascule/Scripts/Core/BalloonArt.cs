using System;

namespace Bascule.Core
{
    /// <summary>
    /// La montgolfière du 128 : enveloppe à fuseaux bicolores, frise dorée, jupe festonnée, brûleur, cordages et nacelle
    /// en osier avec ses sacs de lest. Dessinée en trois images superposables (même cadre) pour que le jeu les anime
    /// séparément : l'enveloppe, la nacelle qui se balance sous elle, et la flamme du brûleur.
    /// </summary>
    public static class BalloonArtist
    {
        public enum Piece { All, Envelope, Basket, Flame }

        /// <summary>Hauteur du col de l'enveloppe dans le cadre (0 en bas, 1 en haut) : là où la nacelle est accrochée.</summary>
        public const float ThroatY = 0.335f;
        /// <summary>Hauteur du brûleur dans le cadre : la flamme part de là.</summary>
        public const float BurnerY = 0.252f;

        static readonly Rgba Ink = Rgba.FromHex("#3A2440");
        static readonly Rgba Cream = Rgba.FromHex("#FFF1D0");
        static readonly Rgba Gold = Rgba.FromHex("#FFC93C");

        static Shape Envelope(float n, float grow)
        {
            float cx = n * 0.5f;
            return Shape.Smooth(Shape.Circle(cx, n * 0.67f, n * 0.295f + grow),
                Shape.Tapered(cx, n * 0.56f, n * 0.2f + grow, cx, n * (ThroatY + 0.045f), n * 0.062f + grow), n * 0.11f);
        }

        public static Raster Draw(int n, Rgba color, Piece piece = Piece.All)
        {
            var img = new Raster(n, n);
            float cx = n * 0.5f;
            if (piece == Piece.All || piece == Piece.Basket) Basket(img, n, cx);
            if (piece == Piece.All || piece == Piece.Flame) Flame(img, n, cx);
            if (piece == Piece.All || piece == Piece.Envelope) Canopy(img, n, cx, color);
            return img;
        }

        static void Canopy(Raster img, float n, float cx, Rgba color)
        {
            float line = n * 0.012f;
            var env = Envelope(n, 0f);
            img.Fill(Envelope(n, line), Ink);

            // Fuseaux : des ellipses de plus en plus étroites, comme les méridiens d'une sphère vue de face.
            var dark = color.Shade(0.86f);
            float[] widths = { 1f, 0.9f, 0.7f, 0.42f, 0.14f };
            for (int i = 0; i < widths.Length; i++)
            {
                var c = i % 2 == 0 ? color : Cream;
                if (i == 0) { img.Fill(env, c); continue; }
                img.FillClipped(env, Shape.Ellipse(cx, n * 0.6f, n * 0.3f * widths[i], n * 0.5f), c, 1.5f);
            }
            // Fines coutures entre les fuseaux.
            for (int i = 1; i < widths.Length; i++)
            {
                float rx = n * 0.3f * widths[i];
                img.FillClipped(env, Shape.Subtract(Shape.Ellipse(cx, n * 0.6f, rx + n * 0.004f, n * 0.5f), Shape.Ellipse(cx, n * 0.6f, rx - n * 0.004f, n * 0.5f)),
                    Ink.WithAlpha(0.28f), 1.5f);
            }

            // Frise dorée qui suit le galbe, avec ses losanges crème.
            var band = Shape.Subtract(Shape.Ellipse(cx, n * 0.69f, n * 0.5f, n * 0.2f), Shape.Ellipse(cx, n * 0.745f, n * 0.5f, n * 0.2f));
            img.FillClipped(env, Shape.Subtract(Shape.Ellipse(cx, n * 0.683f, n * 0.5f, n * 0.2f), Shape.Ellipse(cx, n * 0.751f, n * 0.5f, n * 0.2f)), Ink.WithAlpha(0.55f), 1.5f);
            img.FillClipped(env, band, Gold, 1.5f);
            for (int i = -3; i <= 3; i++)
            {
                float a = i * 0.36f, x = cx + (float)Math.Sin(a) * n * 0.3f, y = n * (0.517f + 0.03f * (1f - (float)Math.Cos(a)) * 2.2f);
                float w = n * 0.02f * (float)Math.Cos(a);
                img.FillClipped(env, Shape.Poly(x, y + n * 0.02f, x + w, y, x, y - n * 0.02f, x - w, y), Cream, 1.2f);
            }
            // Calotte du sommet.
            img.FillClipped(env, Shape.Ellipse(cx, n * 0.985f, n * 0.2f, n * 0.07f), dark, n * 0.01f);
            img.FillClipped(env, Shape.Ellipse(cx, n * 0.992f, n * 0.11f, n * 0.045f), Gold, n * 0.008f);

            // Volume : ombre à gauche et en bas, reflet en haut à droite.
            var shadow = Shape.Subtract(env, Shape.Ellipse(cx + n * 0.06f, n * 0.7f, n * 0.29f, n * 0.34f));
            img.FillClipped(env, shadow, new Rgba(70, 40, 110, 255), n * 0.05f, 0.3f);
            img.FillClipped(env, Shape.Ellipse(cx, n * 0.4f, n * 0.16f, n * 0.08f), new Rgba(70, 40, 110, 255), n * 0.05f, 0.25f);
            img.FillClipped(env, Shape.Ellipse(cx + n * 0.13f, n * 0.82f, n * 0.05f, n * 0.1f, -28f), Rgba.White, n * 0.03f, 0.5f);
            img.FillClipped(env, Shape.Ellipse(cx + n * 0.19f, n * 0.69f, n * 0.018f, n * 0.035f, -20f), Rgba.White, n * 0.012f, 0.45f);
            // Lueur du brûleur dans le col.
            img.FillClipped(env, Shape.Ellipse(cx, n * (ThroatY + 0.04f), n * 0.09f, n * 0.08f), Rgba.FromHex("#FFD36B"), n * 0.05f, 0.55f);

            // Jupe festonnée au col.
            float sy = n * (ThroatY + 0.012f);
            Shape skirt = Shape.Box(cx, sy + n * 0.012f, n * 0.07f, n * 0.014f, n * 0.004f);
            for (int i = -2; i <= 2; i++) skirt = Shape.Union(skirt, Shape.Circle(cx + i * n * 0.028f, sy, n * 0.015f));
            Shape skirtInk = Shape.Box(cx, sy + n * 0.012f, n * 0.07f + line * 0.8f, n * 0.014f + line * 0.8f, n * 0.004f);
            for (int i = -2; i <= 2; i++) skirtInk = Shape.Union(skirtInk, Shape.Circle(cx + i * n * 0.028f, sy, n * 0.015f + line * 0.8f));
            img.Fill(skirtInk, Ink);
            img.Fill(skirt, Paint.Linear(Gold.Light(1.1f), 0, sy + n * 0.026f, Gold.Shade(0.82f), 0, sy - n * 0.015f));
        }

        static void Flame(Raster img, float n, float cx)
        {
            float y0 = n * (BurnerY + 0.012f);
            var outer = Shape.Smooth(Shape.Circle(cx, y0 + n * 0.022f, n * 0.024f), Shape.Tapered(cx, y0 + n * 0.03f, n * 0.018f, cx, y0 + n * 0.082f, n * 0.002f), n * 0.02f);
            var inner = Shape.Smooth(Shape.Circle(cx, y0 + n * 0.018f, n * 0.013f), Shape.Tapered(cx, y0 + n * 0.022f, n * 0.01f, cx, y0 + n * 0.05f, n * 0.001f), n * 0.012f);
            img.Fill(Shape.Circle(cx, y0 + n * 0.035f, n * 0.07f), Rgba.FromHex("#FFB03A"), n * 0.06f, 0.35f);
            img.Fill(outer, Paint.Linear(Rgba.FromHex("#FF7A1A"), 0, y0, Rgba.FromHex("#FFD23F"), 0, y0 + n * 0.1f), 1.5f);
            img.Fill(inner, Rgba.FromHex("#FFF7C2"), 1.5f);
        }

        static void Basket(Raster img, float n, float cx)
        {
            float line = n * 0.011f, top = n * 0.185f, by = n * 0.118f, hw = n * 0.092f, hh = n * 0.064f;
            // Cordages : du col aux quatre coins de la nacelle.
            float ry = n * (ThroatY + 0.004f);
            float[] fromX = { -0.062f, -0.022f, 0.022f, 0.062f }, toX = { -0.086f, -0.03f, 0.03f, 0.086f };
            for (int i = 0; i < 4; i++)
                img.Fill(Shape.Capsule(cx + fromX[i] * n, ry, cx + toX[i] * n, top, n * 0.0045f), Rgba.FromHex("#5B3A2A"));

            // Brûleur : un bloc de métal porté par les cordages, au-dessus de la nacelle.
            float bu = n * BurnerY;
            img.Fill(Shape.Box(cx, bu, n * 0.034f + line, n * 0.014f + line, n * 0.008f), Ink);
            img.Fill(Shape.Box(cx, bu, n * 0.034f, n * 0.014f, n * 0.006f),
                Paint.Linear(Rgba.FromHex("#D5DAE3"), 0, bu + n * 0.014f, Rgba.FromHex("#6E7686"), 0, bu - n * 0.014f));
            img.Fill(Shape.Box(cx, bu + n * 0.016f, n * 0.012f, n * 0.006f, n * 0.003f), Ink);

            var body = Shape.Tapered(cx, by + hh * 0.55f, hw, cx, by - hh * 0.62f, hw * 0.86f);
            body = Shape.Intersect(Shape.Smooth(body, Shape.Box(cx, by, hw * 0.9f, hh, n * 0.02f), n * 0.02f), Shape.Box(cx, by, hw * 1.2f, hh, n * 0.018f));
            var bodyInk = Shape.Box(cx, by, hw + line, hh + line, n * 0.024f);
            img.Fill(Shape.Intersect(bodyInk, Shape.Tapered(cx, by + hh, hw + line * 1.6f, cx, by - hh, hw * 0.86f + line * 1.6f)), Ink);
            var wicker = Rgba.FromHex("#C98B4A");
            img.Fill(body, Paint.Linear(wicker.Light(1.12f), cx + hw, 0, wicker.Shade(0.74f), cx - hw, 0));
            // Tressage : rangs horizontaux décalés.
            for (int r = 0; r < 6; r++)
            {
                float y = by - hh + (r + 0.5f) * (2f * hh / 6f);
                img.FillClipped(body, Shape.Box(cx, y - hh / 6f, hw * 1.3f, n * 0.0028f), Ink.WithAlpha(0.3f), 1f);
                for (int k = -5; k <= 5; k++)
                {
                    float x = cx + (k + (r % 2) * 0.5f) * hw * 0.24f;
                    img.FillClipped(body, Shape.Capsule(x, y - hh / 9f, x, y + hh / 9f, n * 0.0026f), Ink.WithAlpha(0.22f), 1f);
                    img.FillClipped(body, Shape.Ellipse(x + hw * 0.06f, y, hw * 0.035f, hh / 12f), Rgba.White, 1f, 0.16f);
                }
            }
            // Rebord rembourré.
            img.Fill(Shape.Capsule(cx - hw - n * 0.004f, top, cx + hw + n * 0.004f, top, n * 0.017f + line * 0.8f), Ink);
            var rim = Rgba.FromHex("#8A4B2A");
            img.Fill(Shape.Capsule(cx - hw - n * 0.004f, top, cx + hw + n * 0.004f, top, n * 0.017f), Paint.Linear(rim.Light(1.25f), 0, top + n * 0.017f, rim.Shade(0.8f), 0, top - n * 0.017f));
            img.Fill(Shape.Capsule(cx - hw * 0.6f, top + n * 0.007f, cx + hw * 0.5f, top + n * 0.007f, n * 0.003f), Rgba.White, 1f, 0.4f);
            // Sacs de lest pendus de chaque côté.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = cx + s * (hw + n * 0.012f), y = by - n * 0.012f;
                img.Fill(Shape.Capsule(x, top - n * 0.01f, x, y + n * 0.03f, n * 0.003f), Rgba.FromHex("#5B3A2A"));
                var bag = Shape.Smooth(Shape.Circle(x, y, n * 0.026f), Shape.Circle(x, y + n * 0.03f, n * 0.012f), n * 0.012f);
                img.Fill(Shape.Smooth(Shape.Circle(x, y, n * 0.026f + line * 0.8f), Shape.Circle(x, y + n * 0.03f, n * 0.012f + line * 0.8f), n * 0.012f), Ink);
                img.Fill(bag, Paint.Radial(Rgba.FromHex("#F1DDB0"), x + n * 0.008f, y + n * 0.008f, Rgba.FromHex("#B99A63"), n * 0.04f));
                img.Fill(Shape.Box(x, y + n * 0.027f, n * 0.014f, n * 0.004f, n * 0.002f), Rgba.FromHex("#D9483B"));
            }
        }
    }
}
